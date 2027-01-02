using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;
using Newtonsoft.Json;
using UnityEngine;
using Kingmaker.Blueprints.Classes.Selection;

namespace KingmakerMountedCombat.Integration
{
    // The stock AddFeatureToCompanion writes through a level-up preview to the real pet, and a cancelled level-up leaves
    // that write behind. A preview has no holding state (the test stock AddPet uses to not spawn from one). It also misses
    // a pet that spawns after the owner's fact (a hired owner's pet arrives when the owner enters the world), so the live
    // companion sync calls TryApply when an owner's pet changes.
    internal sealed class DivineMountPetBenefit : OwnedGameLogicComponent<UnitDescriptor>
    {
        public BlueprintFeature Feature;
        // Set on the celestial link: Feature is then the lowest tier, and the pet's actual Hit Dice choose among the three.
        public BlueprintFeature StandardTier, GreaterTier;

        // The same world write gate as the Cavalier bond's benefits (closed while loading or while a save worker runs); an apply
        // that does not settle marks the owner for the synchronization (BondPetBenefits.Attempt).
        public override void OnFactActivate()
        {
            // A new fact records claims from the start (only a fact loaded from an older save is a legacy one).
            if (!loadedWithoutClaims) ownershipRecorded = true;
            BondPetBenefits.Attempt(Owner, TryApply);
        }

        public override void OnTurnOn()
        {
            base.OnTurnOn();
            if (!loadedWithoutClaims) ownershipRecorded = true;
            BondPetBenefits.Attempt(Owner, TryApply);
        }

        public override void PostLoad()
        {
            base.PostLoad();
            if (!ownershipRecorded) loadedWithoutClaims = true;
        }

        // The claim on the untiered stock benefit (Feature, when there are no tiers), with the shared rules of BondPetBenefits
        // (Cavalier Sprint 01 bond follow-up). Saved with the owner's fact. A fact loaded from a save made before claims were
        // recorded holds the benefit it finds as its own, as the Divine Mount always treated it, so existing saves keep their
        // behaviour; a new fact claims only what it adds or a hold the other bond already claims.
        [JsonProperty]
        private string addedTo;
        [JsonProperty]
        private bool ownershipRecorded;
        private bool loadedWithoutClaims;

        private bool Legacy => !ownershipRecorded && loadedWithoutClaims;

        private bool Untiered => GreaterTier == null && Feature != null;

        private bool Claims(string petId) => BondPetBenefits.ClaimHas(addedTo, petId);

        internal bool ClaimsShared(BlueprintFeature feature, string petId) => Untiered && ReferenceEquals(Feature, feature) && Claims(petId);

        // Diagnostics only: whether this is an untiered benefit (the only kind shared with the Cavalier bond) and its saved claim.
        internal bool IsUntiered => Untiered;
        internal bool ClaimsPet(string petId) => Claims(petId);

        internal void ClearShared(BlueprintFeature feature, string petId)
        {
            if (Untiered && ReferenceEquals(Feature, feature)) addedTo = BondPetBenefits.ClaimRemove(addedTo, petId);
        }

        internal bool TakesShared(BlueprintFeature feature, string petId)
        {
            if (!Untiered || !ReferenceEquals(Feature, feature)) return false;
            addedTo = BondPetBenefits.ClaimAdd(addedTo, petId);
            ownershipRecorded = true;
            return true;
        }

        public override void OnFactDeactivate()
        {
            var petId = Owner.Pet?.UniqueId;
            var features = RealPetFeatures();
            if (features == null) return;
            if (Untiered)
            {
                var claimed = Legacy || Claims(petId);
                if (claimed && features.HasFact(Feature))
                {
                    // Another bond that grants it now holds it; a native grantor keeps it; a benefit the pet earns on its own stays;
                    // otherwise the last claim takes it away.
                    var handed = BondPetBenefits.HandOver(Owner, Fact, Feature, petId);
                    if (!handed && !BondPetBenefits.NativeGrants(Owner, Fact, Feature) && !BondPetBenefits.PetEarns(Owner.Pet.Descriptor, Feature))
                        BondPetBenefits.RemoveFromPet(features, Feature);
                }
                addedTo = BondPetBenefits.ClaimRemove(addedTo, petId);
                return;
            }
            foreach (var feature in new[] { Feature, StandardTier, GreaterTier })
                // A tier another owner source still grants stays (the tiers are the Divine Mount's own).
                if (feature != null && features.HasFact(feature) && !CavalierPetBenefit.OtherSourceGrants(Owner, Fact, feature)) BondPetBenefits.RemoveFromPet(features, feature);
        }

        // True when nothing is left to do (a preview, no pet, or the benefit settled); false while the linked pet's saved master is
        // not this owner (another character's animal is never touched; the synchronization tries again).
        internal bool TryApply()
        {
            if (Owner.Unit?.HoldingState == null || Owner.Pet == null) return true;
            var features = RealPetFeatures();
            if (features == null) return false;
            var petId = Owner.Pet.UniqueId;
            if (!Untiered)
            {
                var wanted = Wanted(Owner.Pet.Descriptor.Progression.CharacterLevel);
                foreach (var feature in new[] { Feature, StandardTier, GreaterTier })
                    if (feature != null && !ReferenceEquals(feature, wanted) && features.HasFact(feature)) BondPetBenefits.RemoveFromPet(features, feature);
                if (!features.HasFact(wanted)) BondPetBenefits.AddToPet(features, wanted);
                return true;
            }
            if (features.HasFact(Feature))
            {
                if (Legacy) addedTo = BondPetBenefits.ClaimAdd(addedTo, petId);
                else if (!Claims(petId) && BondPetBenefits.OtherBondClaims(Owner, Fact, Feature, petId)) addedTo = BondPetBenefits.ClaimAdd(addedTo, petId);
                ownershipRecorded = true;
                return true;
            }
            // Claimed before the write (saved with the fact), and released if the write throws before adding it, as the Cavalier
            // bond does.
            ownershipRecorded = true;
            BondPetBenefits.ClaimedAdd(features, Feature, () => addedTo = BondPetBenefits.ClaimAdd(addedTo, petId),
                () => { addedTo = BondPetBenefits.ClaimRemove(addedTo, petId); BondPetBenefits.ClearStaleClaims(Owner, Feature, petId); });
            return true;
        }

        // The benefit this bond keeps on a pet of these Hit Dice (the settled synchronization checks it is still there).
        internal BlueprintFeature Expected(int hitDice) => Untiered ? Feature : Wanted(hitDice);

        private BlueprintFeature Wanted(int hitDice)
        {
            if (GreaterTier == null) return Feature;
            switch (DivineMountPolicy.CelestialTier(hitDice))
            {
                case DivineMountCelestialTier.Greater: return GreaterTier;
                case DivineMountCelestialTier.Standard: return StandardTier;
                default: return Feature;
            }
        }

        // Only the owner's own pet (its saved master is this owner), as the Cavalier bond's benefits require.
        private FeatureCollection RealPetFeatures()
        {
            if (Owner.Unit?.HoldingState == null) return null;
            var pet = Owner.Pet;
            if (pet?.Descriptor == null || !ReferenceEquals(pet.Descriptor.Master.Value, Owner.Unit)) return null;
            return pet.Descriptor.Progression?.Features;
        }
    }

    // Spell resistance follows the master's current paladin level, so it cannot be a fixed native value.
    internal sealed class DivineMountSpellResistance : OwnedGameLogicComponent<UnitDescriptor>, IUnitGainLevelHandler, IGlobalSubscriber
    {
        public BlueprintCharacterClass PaladinClass;
        [JsonProperty]
        private int? appliedId;

        public override void OnTurnOn()
        {
            base.OnTurnOn();
            Refresh();
        }

        public override void OnTurnOff()
        {
            base.OnTurnOff();
            Clear();
        }

        public void HandleUnitGainLevel(UnitDescriptor unit, BlueprintCharacterClass @class)
        {
            if (ReferenceEquals(unit, Owner.Master.Value?.Descriptor)) Refresh();
        }

        private void Refresh()
        {
            Clear();
            var value = DivineMountPolicy.SpellResistance(Owner.Master.Value?.Descriptor?.Progression?.GetClassLevel(PaladinClass) ?? 0);
            if (value > 0) appliedId = Owner.Ensure<UnitPartSpellResistance>().AddResistance(value, null, null);
        }

        private void Clear()
        {
            if (!appliedId.HasValue) return;
            Owner.Get<UnitPartSpellResistance>()?.Remove(appliedId.Value);
            appliedId = null;
        }
    }

    internal sealed class DivineMountRiderSizePrerequisite : Prerequisite
    {
        public override bool Check(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state) =>
            unit.OriginalSize <= Size.Small;

        public override string GetUIText() => "Small rider";
    }

    // The celestial template's smite: Charisma to attack and Hit Dice to damage against this mount's own marked evil target.
    // A mark's source is its buff's native context; the current target travels with this fact.
    // Each number belongs to one attack's own calculation, never to the attacker for as long as that attack lasts: another attack made
    // before the first is over (native Bashing Finish and the like) asks for itself, and nothing has to be taken back afterwards.
    internal sealed class DivineMountSmiteBonus : RuleInitiatorLogicComponent<RuleCalculateAttackBonus>, IInitiatorRulebookHandler<RuleCalculateWeaponStats>
    {
        public BlueprintBuff Mark;

        [JsonProperty]
        private UnitReference currentTarget;

        internal static IEnumerable<UnitEntityData> MarkSources(UnitEntityData target, BlueprintBuff mark) =>
            target.Descriptor.Buffs.Enumerable.Where(buff => ReferenceEquals(buff.Blueprint, mark)).Select(buff => buff.MaybeContext?.MaybeCaster);

        private bool Applies(UnitEntityData target) => target != null &&
            DivineMountPolicy.SmiteApplies(MarkSources(target, Mark), Owner.Unit, currentTarget.Value, target);

        internal bool MayMark(UnitEntityData target) =>
            DivineMountPolicy.MayMark(MarkSources(target, Mark), Owner.Unit, currentTarget.Value, target);

        // Only this mount's own relation ends. Another mount's mark on the same target is its own buff.
        private void Retire(UnitEntityData target)
        {
            if (target == null) return;
            foreach (var buff in target.Descriptor.Buffs.Enumerable.Where(value => ReferenceEquals(value.Blueprint, Mark) && ReferenceEquals(value.MaybeContext?.MaybeCaster, Owner.Unit)).ToArray())
                buff.Remove();
        }

        internal void BeginMark(UnitEntityData target, Kingmaker.UnitLogic.Mechanics.MechanicsContext context)
        {
            Retire(currentTarget.Value);
            Retire(target);
            currentTarget = target.Descriptor.AddBuff(Mark, context, TimeSpan.FromDays(1)) != null ? target : null;
        }

        public override void OnFactDeactivate()
        {
            base.OnFactDeactivate();
            if (Owner.Unit?.HoldingState == null) return;
            Retire(currentTarget.Value);
            currentTarget = null;
        }

        public override void OnEventAboutToTrigger(RuleCalculateAttackBonus evt)
        {
            if (evt.Weapon == null || !Applies(evt.Target)) return;
            var bonus = Math.Max(0, Owner.Stats.Charisma.Bonus);
            if (bonus > 0) evt.AddBonus(bonus, Fact);
        }

        public override void OnEventDidTrigger(RuleCalculateAttackBonus evt) { }

        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            if (evt.Weapon == null || !Applies(evt.AttackWithWeapon?.Target)) return;
            evt.AddBonusDamage(Owner.Progression.CharacterLevel);
        }

        public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }
    }

    internal sealed class DivineMountSmiteLogic : AbilityCustomLogic, IAbilityTargetChecker
    {
        private static DivineMountSmiteBonus BonusOf(UnitEntityData caster) =>
            caster?.Descriptor?.Progression?.Features.SelectFactComponents<DivineMountSmiteBonus>().FirstOrDefault();

        public bool CanTarget(UnitEntityData caster, TargetWrapper target) => IsLegalTarget(caster, target?.Unit) && !NeedsApproach(caster, target.Unit);

        internal bool IsLegalTarget(UnitEntityData caster, UnitEntityData unit)
        {
            var bonus = BonusOf(caster);
            return unit != null && bonus != null && unit != caster && unit.Descriptor.State.IsConscious &&
                unit.Descriptor.Alignment.Value.HasComponent(AlignmentComponent.Evil) && bonus.MayMark(unit);
        }

        // Set by the composition root: tells the player a committed Smite found its target gone from reach at delivery.
        internal static Action<UnitEntityData> ReportLateRefusal;

        // Set by the composition root: the actor is the mount of a pair that is mounted now.
        internal static Func<UnitEntityData, bool> IsMountedMount;
        internal const string NeedsApproachMessage = "Celestial Smite: move the pair into range first. A ridden mount smites from where it stands.";

        // The same facts native UnitCommand.IsUnitEnoughClose reads for this ability: its approach distance, mechanics distance and line of sight.
        internal bool NeedsApproach(UnitEntityData caster, UnitEntityData unit)
        {
            if (IsMountedMount?.Invoke(caster) != true) return false;
            var data = caster.Descriptor.Abilities.Enumerable.FirstOrDefault(fact => fact.Blueprint.GetComponent<DivineMountSmiteLogic>() == this)?.Data;
            if (data == null) return true;
            return DivineMountPolicy.MountedSmiteNeedsApproach(true, GeometryUtils.SqrMechanicsDistance(unit.Position, caster.Position), data.GetApproachDistance(unit),
                Kingmaker.Visual.FogOfWar.LineOfSightGeometry.Instance.HasObstacle(caster.EyePosition, unit.Position, 0));
        }

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            var unit = target?.Unit;
            var bonus = BonusOf(context?.Caster);
            if (unit == null || bonus == null) yield break;
            // Native has committed by now and its cost stands, as for any ability whose effect finds nothing. A target that moved away takes no mark.
            if (NeedsApproach(context.Caster, unit)) { ReportLateRefusal?.Invoke(context.Caster); yield break; }
            bonus.BeginMark(unit, context);
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context) { }
    }

    internal sealed class DivineMountCallLogic : AbilityCustomLogic, IAbilityAvailabilityProvider
    {
        private string lastReason = "Your Divine Mount cannot answer the call.";

        // Set by the composition root: a mounted pair's two actors move as the relationship says, never by a teleport.
        internal static Func<UnitEntityData, bool> IsMountedPairMember;

        public bool IsAvailableFor(AbilityData ability)
        {
            var caster = ability?.Caster?.Unit;
            var pet = ability?.Caster?.Pet;
            lastReason = pet == null ? "You have no mount to call." :
                !pet.IsInGame || !pet.Descriptor.State.CanAct ? "Your mount cannot answer the call." :
                IsMountedPairMember == null || IsMountedPairMember(caster) || IsMountedPairMember(pet) ? "Your mount is already with you." : null;
            return lastReason == null;
        }

        public string GetReason() => lastReason ?? string.Empty;

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            var caster = context?.Caster;
            var pet = caster?.Descriptor.Pet;
            if (pet == null || IsMountedPairMember == null || IsMountedPairMember(caster) || IsMountedPairMember(pet)) yield break;
            var place = SetDownPlace.Beside(caster, pet, 1, 0.5f);
            pet.Commands.InterruptAll();
            pet.Translocate(place, caster.Orientation);
            yield return new AbilityDeliveryTarget(new TargetWrapper(pet));
        }

        public override void Cleanup(AbilityExecutionContext context) { }
    }
}
