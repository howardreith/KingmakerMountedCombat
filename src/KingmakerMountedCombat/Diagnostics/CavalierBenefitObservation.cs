using System.Linq;
using Kingmaker.UnitLogic;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // A read-only observation of the bond's copied stock pet benefits on one owner, as the game holds them: for every
    // CavalierPetBenefit component on the owner's facts, the benefit feature, the bond's saved claim (whether it names the current
    // pet), whether the pet holds the feature and at what rank, and whether the pet earns it itself or a native grantor grants it.
    // Compared before the save and after the cold reload; it certifies nothing on its own.
    internal static class CavalierBenefitObservation
    {
        internal static JArray Observe(UnitDescriptor owner)
        {
            var rows = new JArray();
            if (owner?.Progression?.Features == null) return rows;
            var pet = owner.Pet;
            var petId = pet?.UniqueId;
            foreach (var fact in owner.Progression.Features.RawFacts)
            {
                foreach (var component in fact.Components)
                {
                    var benefit = component as CavalierPetBenefit;
                    if (benefit == null || ReferenceEquals(benefit.Feature, null)) continue;
                    var held = pet?.Descriptor?.GetFact(benefit.Feature) as Feature;
                    rows.Add(new JObject {
                        ["fact"] = fact.Blueprint?.name, ["feature"] = benefit.Feature.name, ["featureGuid"] = benefit.Feature.AssetGuid,
                        ["claimsPet"] = !string.IsNullOrEmpty(petId) && benefit.Claims(petId), ["claimCount"] = (benefit.ClaimSet ?? "").Split('|').Count(id => id.Length != 0),
                        ["petHolds"] = held != null, ["petRank"] = held?.GetRank() ?? 0, ["petSource"] = held?.Source?.AssetGuid,
                        ["petEarns"] = pet != null && BondPetBenefits.PetEarns(pet.Descriptor, benefit.Feature),
                        ["nativeGrants"] = BondPetBenefits.NativeGrants(owner, fact, benefit.Feature) });
                }
            }
            return rows;
        }

        // The Divine Mount's own pet benefits on the same owner, read the same way (diagnostics only): the untiered ones are the
        // benefits a Cavalier bond may share by joining their claim.
        internal static JArray ObserveDivine(UnitDescriptor owner)
        {
            var rows = new JArray();
            if (owner?.Progression?.Features == null) return rows;
            var pet = owner.Pet;
            var petId = pet?.UniqueId;
            foreach (var fact in owner.Progression.Features.RawFacts)
            {
                foreach (var component in fact.Components)
                {
                    var benefit = component as DivineMountPetBenefit;
                    if (benefit == null || ReferenceEquals(benefit.Feature, null)) continue;
                    var held = pet?.Descriptor?.GetFact(benefit.Feature) as Feature;
                    rows.Add(new JObject {
                        ["fact"] = fact.Blueprint?.name, ["feature"] = benefit.Feature.name, ["featureGuid"] = benefit.Feature.AssetGuid, ["untiered"] = benefit.IsUntiered,
                        ["claimsPet"] = !string.IsNullOrEmpty(petId) && benefit.ClaimsPet(petId), ["petHolds"] = held != null, ["petRank"] = held?.GetRank() ?? 0 });
                }
            }
            return rows;
        }
    }
}
