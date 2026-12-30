using System;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UI.Common;

namespace KingmakerMountedCombat.Integration
{
    // Puts a suit on an animal and takes it off, by the game's own armor slot and nothing else. Every order is judged again at the moment it is
    // carried out; a refusal says why and has changed nothing.
    internal static class BardingEquipment
    {
        // The write gate of the composition root: closed while the game saves, loads or changes the area, and while the mod is switched off. None means closed.
        internal static Func<bool> WriteAllowed;
        private static string Closed => WriteAllowed?.Invoke() == true ? null : "not now";

        // The game's own row of portraits, with the companions who wait in the capital while the party is there. An animal elsewhere would take a suit out of reach.
        internal static bool Present(UnitEntityData unit)
        {
            var group = UIUtility.GetGroup(Game.Instance.CurrentlyLoadedArea?.IsCapital == true, true);
            return group.Contains(unit) && group.Contains(unit.Descriptor.Master.Value);
        }

        // By the very object this mod registered, or a copy made of it: an item of another mod under one of our identities is none.
        internal static bool IsSuit(ItemEntity item) => item is ItemEntityArmor && BardingBlueprints.IsOwn(item.Blueprint);

        // The party's suits that nobody wears.
        internal static ItemEntityArmor[] Spare() => Game.Instance.Player.Inventory.Items.OfType<ItemEntityArmor>().Where(item => item.HoldingSlot == null && IsSuit(item)).ToArray();

        internal static ItemEntityArmor Worn(UnitEntityData unit) => unit.Body.Armor.MaybeArmor;

        // "Open" says that the game's own equipment page can be used: only there can armor that is not barding be put back on.
        internal static string PutOnRefusal(UnitEntityData unit, ItemEntityArmor suit, bool open = false)
        {
            var wearer = BardingWearerRestriction.Refusal(unit);
            if (wearer != null) return wearer;
            if (!Present(unit)) return "it is not with the party";
            if (suit == null || !IsSuit(suit) || suit.HoldingSlot != null || !ReferenceEquals(suit.Collection, Game.Instance.Player.Inventory)) return "the suit is no longer at hand";
            // Its place in the library may have been taken since; what an animal already wears can still come off.
            if (!BardingBlueprints.IsHeld(suit.Blueprint)) return "barding is not available";
            var slot = unit.Body.Armor;
            if (Fighting(unit)) return "not during a fight";
            if (unit.Body.IsPolymorphed) return "not in another shape";
            // An inactive slot would hold the suit without any of its numbers.
            if (!slot.Active || !slot.IsPossibleInsertItems()) return "its armor cannot be changed now";
            // Armor of the game or of another mod stays on where the list could not put it back.
            if (slot.HasItem && !open && !IsSuit(slot.MaybeItem)) return "it wears other armor";
            if (slot.HasItem && !slot.CanRemoveItem()) return "what it wears cannot be taken off";
            // The game's own answer decides, also where another mod lets an untrained animal wear it: the list and the slot never disagree.
            if (slot.CanInsertItem(suit)) return null;
            return Trained(unit, suit) ? "the suit does not fit" : "not trained for " + suit.Blueprint.ProficiencyGroup.ToString().ToLowerInvariant() + " armor";
        }

        internal static bool Trained(UnitEntityData unit, ItemEntityArmor suit) => unit.Descriptor.Proficiencies.Contains(suit.Blueprint.ProficiencyGroup);

        internal static string TakeOffRefusal(UnitEntityData unit, ItemEntityArmor worn)
        {
            var wearer = BardingWearerRestriction.Refusal(unit);
            if (wearer != null) return wearer;
            if (!Present(unit)) return "it is not with the party";
            if (worn == null || !ReferenceEquals(Worn(unit), worn)) return "it no longer wears that";
            // Armor of the game or of another mod: the list could not put it back on.
            if (!IsSuit(worn)) return "not barding";
            if (Fighting(unit)) return "not during a fight";
            if (unit.Body.IsPolymorphed) return "not in another shape";
            return unit.Body.Armor.Active && unit.Body.Armor.CanRemoveItem() ? null : "its armor cannot be changed now";
        }

        // "Replacing" is what the animal wore when the order was given: anything else it wears by now stays on.
        internal static string PutOn(UnitEntityData unit, ItemEntityArmor suit, ItemEntityArmor replacing) => Insert(unit, suit, replacing, false);

        // The same for a player who was asked about the worn armor by its name, on a page where the game's own slot is at hand.
        internal static string Exchange(UnitEntityData unit, ItemEntityArmor suit, ItemEntityArmor replacing) => Insert(unit, suit, replacing, true);

        private static string Insert(UnitEntityData unit, ItemEntityArmor suit, ItemEntityArmor replacing, bool open)
        {
            // The game tells everybody of a transfer, and whoever hears of it may lock the slot; its own exchange would then put the suit over one that never came off.
            Func<string> judged = () => Closed ?? PutOnRefusal(unit, suit, open) ?? (ReferenceEquals(Worn(unit), replacing) ? null : "it wears something else now");
            var refusal = judged() ?? Home(unit, replacing) ?? judged();
            if (refusal == null) unit.Body.Armor.InsertItem(suit);
            return refusal;
        }

        internal static string TakeOff(UnitEntityData unit, ItemEntityArmor worn)
        {
            var refusal = Closed ?? TakeOffRefusal(unit, worn) ?? Home(unit, worn) ?? Closed ?? TakeOffRefusal(unit, worn);
            if (refusal == null && !unit.Body.Armor.RemoveItem()) refusal = "its armor cannot be changed now";
            return refusal;
        }

        // While a companion is on another side the game keeps what it wears in a bag of the animal's own; a lock on the slot then stops the game from bringing it back. Taken off
        // there, also by the game's own slot, it would be in nobody's hands, so it comes to the party's bags first, by the game's own way and still worn.
        internal static string Home(UnitEntityData unit, ItemEntityArmor worn)
        {
            var bags = Game.Instance.Player.Inventory;
            if (worn == null || ReferenceEquals(worn.Collection, bags)) return null;
            if (worn.Collection == null || !ReferenceEquals(worn.Collection.Owner, unit.Descriptor)) return "what it wears is not the party's";
            var kept = ItemsCollection.DoNotRemoveFromSlot;
            ItemsCollection.DoNotRemoveFromSlot = true;
            try { worn.Collection.Transfer(worn, bags); }
            finally { ItemsCollection.DoNotRemoveFromSlot = kept; }
            return ReferenceEquals(worn.Collection, bags) && ReferenceEquals(Worn(unit), worn) ? null : "its armor cannot be changed now";
        }

        private static bool Fighting(UnitEntityData unit) => unit.IsInCombat || Game.Instance.Player.IsInCombat;
    }
}
