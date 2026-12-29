using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerMountedCombat.Domain
{
    // Who may wear barding: the player's own permanent companion of one of the eleven supported kinds, or Ekundayo's own wolf. Size does not
    // count: an animal too small to carry its owner wears its suit all the same, and so does one nobody rides.
    internal static class BardingWearerPolicy
    {
        // The exact pet unit decides. A wild animal, a summon and a lookalike have other blueprints; the Giant Centipede is left out on purpose.
        internal static readonly IReadOnlyList<string> UnitGuids = Array.AsReadOnly(
            CavalierMounts.All.Select(mount => mount.UnitGuid).Concat(new[] { StockCompanionMounts.EkundayoWolfBlueprintGuid }).ToArray());

        internal static bool IsSupportedAnimal(string unitBlueprintGuid) =>
            !string.IsNullOrEmpty(unitBlueprintGuid) && UnitGuids.Contains(unitBlueprintGuid, StringComparer.Ordinal);

        // Null when the unit may wear barding; otherwise the reason. The kind is asked first: it is what a humanoid is told.
        internal static string Refusal(CompanionRenameSubject subject, string unitBlueprintGuid, bool masterLeftTheParty)
        {
            if (subject == null || string.IsNullOrEmpty(subject.UnitId)) return "no unit";
            if (!IsSupportedAnimal(unitBlueprintGuid)) return "not an animal that barding fits";
            var owned = CompanionRenameEligibility.Refusal(subject);
            if (owned != null) return owned;
            return masterLeftTheParty ? "not the player's companion" : null;
        }
    }
}
