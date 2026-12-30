using System;
using System.Linq;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerMountedCombat.Domain;
using Newtonsoft.Json;

namespace KingmakerMountedCombat.Integration
{
    // The feat's own logic: gives the owner's current companion the game's own armor proficiencies, one for each rank, by the claim rules the
    // bonds use (BondPetBenefits): only what this feat added is ever taken away again.
    internal sealed class BardingTrainingBenefit : OwnedGameLogicComponent<UnitDescriptor>
    {
        // Light, medium, heavy.
        public BlueprintFeature[] Kinds;

        // The pets (by unique id) this feat taught each kind to.
        [JsonProperty] private string light;
        [JsonProperty] private string medium;
        [JsonProperty] private string heavy;

        public override void OnFactActivate() => BondPetBenefits.Attempt(Owner, TryApply);

        public override void OnTurnOn()
        {
            base.OnTurnOn();
            BondPetBenefits.Attempt(Owner, TryApply);
        }

        // The game takes a fact down and up again to add a rank; what it taught stays meanwhile.
        public override void OnFactDeactivate()
        {
            if (Fact is Feature feature && feature.IsReapplying) return;
            var pet = Pet(Owner);
            if (pet == null) return;
            var otherwise = Otherwise(Owner, pet, this);
            for (var kind = 0; kind < BardingTrainingPolicy.Kinds; kind++) Withdraw(pet, kind, otherwise[kind]);
        }

        // False while the pet is linked but not settled, so the synchronization tries again.
        internal bool TryApply()
        {
            if (Owner.Unit?.HoldingState == null || Owner.Pet == null) return true;
            var pet = Pet(Owner);
            if (pet?.Progression?.Features == null) return false;
            var otherwise = Otherwise(Owner, pet, this);
            var taught = BardingTrainingPolicy.Taught(otherwise, Fact.GetRank());
            for (var kind = 0; kind < BardingTrainingPolicy.Kinds; kind++)
            {
                if (!taught[kind]) { Withdraw(pet, kind, otherwise[kind]); continue; }
                var feature = Kinds[kind]; var features = pet.Progression.Features; var id = pet.Unit.UniqueId; var held = kind;
                if (features.HasFact(feature)) continue;
                BondPetBenefits.ClaimedAdd(features, feature, () => this[held] = BondPetBenefits.ClaimAdd(this[held], id),
                    () => { this[held] = BondPetBenefits.ClaimRemove(this[held], id); BondPetBenefits.ClearStaleClaims(Owner, feature, id); });
            }
            return true;
        }

        // What the pet must hold for this owner to count as settled.
        internal BlueprintFeature[] Expected()
        {
            var pet = Pet(Owner);
            if (pet == null) return new BlueprintFeature[0];
            var id = pet.Unit.UniqueId;
            return Kinds.Where((feature, kind) => BondPetBenefits.ClaimHas(this[kind], id)).ToArray();
        }

        internal bool Claims(BlueprintFeature feature, string petId) => BondPetBenefits.ClaimHas(this[Array.IndexOf(Kinds, feature)], petId);

        internal void ReleaseClaim(BlueprintFeature feature, string petId)
        {
            var kind = Array.IndexOf(Kinds, feature);
            if (kind >= 0) this[kind] = BondPetBenefits.ClaimRemove(this[kind], petId);
        }

        // Which kinds the pet can wear without this feat: a claim of this feat alone does not count, anybody else's grant does.
        internal static bool[] Otherwise(UnitDescriptor owner, UnitDescriptor pet, BardingTrainingBenefit own)
        {
            var id = pet.Unit.UniqueId; var features = pet.Progression.Features;
            return own.Kinds.Select((feature, kind) => features.HasFact(feature) ? !own.Claims(feature, id) || BondPetBenefits.OtherBondClaims(owner, own.Fact, feature, id) ||
                BondPetBenefits.NativeGrants(owner, own.Fact, feature) || BondPetBenefits.PetEarns(pet, feature) : Proficient(pet, kind)).ToArray();
        }

        // The game asks for the armor's group when a suit goes on; anything may have given it, not only the stock features.
        internal static bool Proficient(UnitDescriptor pet, int kind) => pet?.Proficiencies?.Contains((Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup)(kind + 1)) == true;

        // What the pet has of each kind now, one bit for the feature and one for the group: another answer than at the last settlement means that somebody
        // else gave or took one, and the ranks are laid out again. Asked on every update, so it allocates nothing.
        internal static int Known(UnitDescriptor pet, BlueprintFeature[] kinds)
        {
            var known = 0;
            for (var kind = 0; kind < kinds.Length; kind++)
                known |= (pet.Progression.Features.HasFact(kinds[kind]) ? 1 : 0) << 2 * kind | (Proficient(pet, kind) ? 2 : 0) << 2 * kind;
            return known;
        }

        // Only the owner's own pet: an animal whose master is another character is never touched.
        private static UnitDescriptor Pet(UnitDescriptor owner)
        {
            if (owner.Unit?.HoldingState == null) return null;
            var pet = owner.Pet;
            return pet?.Descriptor != null && ReferenceEquals(pet.Descriptor.Master.Value, owner.Unit) ? pet.Descriptor : null;
        }

        private void Withdraw(UnitDescriptor pet, int kind, bool otherwise)
        {
            var id = pet.Unit.UniqueId;
            if (!BondPetBenefits.ClaimHas(this[kind], id)) return;
            if (!otherwise && pet.Progression.Features.HasFact(Kinds[kind])) BondPetBenefits.Withdrawn(pet.Progression.Features, Kinds[kind]);
            this[kind] = BondPetBenefits.ClaimRemove(this[kind], id);
        }

        private string this[int kind]
        {
            get => kind == 0 ? light : kind == 1 ? medium : kind == 2 ? heavy : null;
            set { if (kind == 0) light = value; else if (kind == 1) medium = value; else heavy = value; }
        }
    }

    // Offered to the owner of a companion that barding fits, as long as there is a kind of armor left to teach it.
    internal sealed class BardingTrainingPrerequisite : Prerequisite
    {
        public BlueprintFeature Training;
        public BlueprintFeature[] Kinds;
        public Kingmaker.Localization.LocalizedString Text;

        public override bool Check(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            // The one companion this character has or has just chosen, by the rule the Cavalier's bond uses; a companion that rule cannot tell gets no feat.
            var source = CavalierExistingPetPrerequisite.CurrentSource(unit, selectionState, out _);
            if (source == null || !BardingWearerPolicy.IsSupportedAnimal(source.Pet?.AssetGuid)) return false;
            return BardingTrainingPolicy.HasMore(Known(unit, state), unit.Progression.Features.GetRank(Training));
        }

        // During a level-up "unit" is a copy of the owner with the choices made so far; what the feat has taught already stands with the owner himself.
        private bool[] Known(UnitDescriptor unit, LevelUpState state)
        {
            UnitDescriptor pet = unit.Pet?.Descriptor, owner = pet?.Master.Value?.Descriptor;
            var taught = owner?.Progression.Features.GetFact(Training)?.Get<BardingTrainingBenefit>();
            var known = taught != null ? BardingTrainingBenefit.Otherwise(owner, pet, taught)
                : Kinds.Select((feature, kind) => pet != null && (pet.Progression.Features.HasFact(feature) || BardingTrainingBenefit.Proficient(pet, kind))).ToArray();
            // A first level of Cavalier always brings the bond, and the bond light armor, also while the order is still to be chosen.
            if (state != null && state.NextClassLevel == 1 && state.SelectedClass?.AssetGuid == CavalierBlueprintIds.Guid("Class")) known[0] = true;
            // A bond chosen in this very level gives its animal what it gives.
            for (var kind = 0; kind < Kinds.Length; kind++)
                known[kind] = known[kind] || unit.Progression.Features.Enumerable.Any(fact => fact.Components.OfType<CavalierPetBenefit>().Any(benefit => ReferenceEquals(benefit.Feature, Kinds[kind])));
            return known;
        }

        public override string GetUIText() => Text == null ? "Animal companion" : (string)Text;
    }
}
