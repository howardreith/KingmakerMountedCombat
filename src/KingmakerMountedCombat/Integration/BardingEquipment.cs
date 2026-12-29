using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Puts a suit on an animal and takes it off, by the game's own armor slot and nothing else. Every order is judged again at the moment it is
    // carried out; a refusal says why and has changed nothing.
    internal static class BardingEquipment
    {
        internal static bool IsSuit(ItemEntity item) => item is ItemEntityArmor && BardingBlueprintIds.All.Any(identity => identity.Guid == item.Blueprint.AssetGuid);

        // The party's suits that nobody wears.
        internal static ItemEntityArmor[] Spare() => Game.Instance.Player.Inventory.Items.OfType<ItemEntityArmor>().Where(item => item.HoldingSlot == null && IsSuit(item)).ToArray();

        internal static ItemEntityArmor Worn(UnitEntityData unit) => unit.Body.Armor.MaybeArmor;

        internal static string PutOnRefusal(UnitEntityData unit, ItemEntityArmor suit)
        {
            var wearer = BardingWearerRestriction.Refusal(unit);
            if (wearer != null) return wearer;
            if (suit == null || !IsSuit(suit) || suit.HoldingSlot != null || !ReferenceEquals(suit.Collection, Game.Instance.Player.Inventory)) return "the suit is no longer at hand";
            var slot = unit.Body.Armor;
            if (Fighting(unit)) return "not during a fight";
            if (unit.Body.IsPolymorphed) return "not in another shape";
            if (!slot.IsPossibleInsertItems()) return "its armor cannot be changed now";
            if (slot.HasItem && !slot.CanRemoveItem()) return "what it wears cannot be taken off";
            if (!unit.Descriptor.Proficiencies.Contains(suit.Blueprint.ProficiencyGroup)) return "not trained for " + suit.Blueprint.ProficiencyGroup.ToString().ToLowerInvariant() + " armor";
            return slot.CanInsertItem(suit) ? null : "the suit does not fit";
        }

        internal static string TakeOffRefusal(UnitEntityData unit, ItemEntityArmor worn)
        {
            var wearer = BardingWearerRestriction.Refusal(unit);
            if (wearer != null) return wearer;
            if (worn == null || !ReferenceEquals(Worn(unit), worn)) return "it no longer wears that";
            if (Fighting(unit)) return "not during a fight";
            if (unit.Body.IsPolymorphed) return "not in another shape";
            return unit.Body.Armor.CanRemoveItem() ? null : "its armor cannot be changed now";
        }

        // "Replacing" is what the animal wore when the order was given: whoever agreed to give up one suit has not agreed to give up another.
        internal static string PutOn(UnitEntityData unit, ItemEntityArmor suit, ItemEntityArmor replacing)
        {
            var refusal = PutOnRefusal(unit, suit);
            if (refusal == null && !ReferenceEquals(Worn(unit), replacing)) refusal = "it wears something else now";
            if (refusal == null) unit.Body.Armor.InsertItem(suit);
            return refusal;
        }

        internal static string TakeOff(UnitEntityData unit, ItemEntityArmor worn)
        {
            var refusal = TakeOffRefusal(unit, worn);
            if (refusal == null && !unit.Body.Armor.RemoveItem()) refusal = "its armor cannot be changed now";
            return refusal;
        }

        private static bool Fighting(UnitEntityData unit) => unit.IsInCombat || Game.Instance.Player.IsInCombat;
    }
}
