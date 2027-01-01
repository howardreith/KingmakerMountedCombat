using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerMountedCombat.Logging;

namespace KingmakerMountedCombat.Integration
{
    // A suit belongs to the party, not to the animal. The game empties the slots of a companion it retrains or dismisses, but not those of the
    // companion's animal, and a suit still held by an animal that is gone cannot be reached any more. So the very suit goes back to the inventory
    // when the game lets the animal go: when its master is taken from it for good, and when it or its master is destroyed. Level-ups, reserve, detachment,
    // death, other shapes and area changes release nobody, and nothing is done then. A story companion who leaves takes the animal and both their
    // gear along, and has it all if they come back: that is the game's own transfer and stays so.
    internal sealed class BardingCustody : IDisposable
    {
        private readonly IModLogger logger;
        private bool disposed;

        internal BardingCustody(IModLogger logger)
        {
            this.logger = logger;
            Current = this;
        }

        internal static BardingCustody Current { get; private set; }
        internal int Returned { get; private set; }

        // UnitDescriptor.SetMaster(null), before the game cuts the two apart. Nothing that goes wrong here may keep the game from doing so.
        internal void Releasing(UnitDescriptor animal, UnitEntityData master)
        {
            if (master != null || disposed) return;
            try { if (animal != null && animal.IsPet && !Renewed(animal)) Return(animal.Unit); }
            catch (Exception exception) { Failed(exception); }
        }

        // From MountedLifecycleSubscriber, which hears it before the unit leaves the world. An error here must not keep the pair from its own cleanup.
        internal void Destroyed(UnitEntityData unit)
        {
            try
            {
                Return(unit);
                Return(unit?.Descriptor?.Pet);
            }
            catch (Exception exception) { Failed(exception); }
        }

        private void Failed(Exception exception) => logger?.Error("A suit of a companion that is gone was not returned: " + exception.GetType().Name + ": " + exception.Message);

        // With a level, or another rank, the game takes each such feature off its owner and puts it on again in the same call; the one that grants the companion lets the animal go and
        // takes the same one back. That is no farewell.
        private static bool Renewed(UnitDescriptor animal) => animal.Master.Value?.Descriptor?.Progression?.Features?.Enumerable
            .Any(feature => feature.IsReapplying && feature.Blueprint.GetComponent<AddPet>() != null) == true;

        // Only a suit of this mod, and only one out of the party's own inventory, or out of the bag the animal got while it was on another side (Mine). It never leaves the inventory: what ends is that somebody holds it.
        private void Return(UnitEntityData animal)
        {
            if (disposed) return;
            var slot = animal?.Descriptor?.Body?.Armor;
            var suit = slot?.MaybeArmor;
            var bags = Game.Instance?.Player?.Inventory;
            if (suit == null || bags == null || !BardingEquipment.IsSuit(suit)) return;
            if (!ReferenceEquals(suit.Collection, bags) && !(Mine(animal, suit) && Bring(suit, bags) && ReferenceEquals(slot.MaybeArmor, suit))) return;
            // The game's own way for a dismissed companion, which neither a lock nor a fight may stop: the animal does not come back. Where taking the suit's effects off the animal
            // fails, the slot is switched off and the rest of them is taken off here. Only then is it emptied: whoever hears of that may put the suit on another animal at once.
            ItemSlot.IgnoreLock.Retain();
            try
            {
                // A slot that is switched off already lets go of the suit without that call, whatever is left of it.
                if (!slot.Active && ReferenceEquals(suit.Wielder, animal.Descriptor)) Loosen(suit);
                if (!Emptied(slot, suit))
                {
                    try { slot.RetainDeactivateFlag(); } catch (Exception exception) { Warn(suit, exception); }
                    if (ReferenceEquals(suit.Wielder, animal.Descriptor)) Loosen(suit);
                    Emptied(slot, suit);
                    try { slot.ReleaseDeactivateFlag(); } catch (Exception exception) { Warn(suit, exception); }
                }
            }
            finally { ItemSlot.IgnoreLock.Release(); }
            if (ReferenceEquals(slot.MaybeArmor, suit)) { logger?.Error(suit.Name + " could not be taken off " + animal.CharacterName + "."); return; }
            if (ReferenceEquals(suit.HoldingSlot, slot)) suit.HoldingSlot = null;
            if (ReferenceEquals(suit.Wielder, animal.Descriptor)) { logger?.Error(suit.Name + " is off " + animal.CharacterName + " and still tied to it."); return; }
            // Somebody who heard of it may have put it on another animal, or taken it out of the bags: then it is there.
            if (suit.HoldingSlot != null || !ReferenceEquals(suit.Collection, bags)) return;
            Returned++;
            logger?.Info(suit.Name + " of " + animal.CharacterName + " is back in the inventory.");
            var message = suit.Name + " is back in your inventory: " + animal.CharacterName + " is no longer your companion.";
            try { EventBus.RaiseEvent<IWarningNotificationUIHandler>(handler => handler.HandleWarning(message, true)); }
            catch (Exception exception) { logger?.Warning("The message about a returned suit failed: " + exception.Message); }
        }

        // A companion that was on another side for a while has its suit in a bag of its own, and a lock on the slot kept the game from bringing it back (BardingEquipment.Home). The animal is the player's
        // again, so the suit is too. One that is still on another side, or a bag that is somebody else's, is left to the game.
        private static bool Mine(UnitEntityData animal, ItemEntity suit) => animal.Descriptor.IsPlayerFaction && suit.Collection != null && ReferenceEquals(suit.Collection.Owner, animal.Descriptor);

        // The very suit, still worn, from there into the party's bags. The game's own transfer would ask the slot, which a lock or a fight has say no; here the animal does not come back, and no lock is lifted for it.
        private bool Bring(ItemEntityArmor suit, ItemsCollection bags)
        {
            var kept = ItemsCollection.DoNotRemoveFromSlot; ItemsCollection.DoNotRemoveFromSlot = true;
            try { suit.Collection.Remove(suit); bags.Add(suit, true); }
            catch (Exception exception) { Warn(suit, exception); }
            // Whatever failed on the way, it is in one place.
            finally { if (suit.Collection == null) bags.Insert(suit); ItemsCollection.DoNotRemoveFromSlot = kept; }
            return ReferenceEquals(suit.Collection, bags);
        }

        private bool Emptied(ItemSlot slot, ItemEntity suit)
        {
            try { slot.RemoveItem(false); }
            catch (Exception exception) { Warn(suit, exception); }
            return !ReferenceEquals(slot.MaybeItem, suit);
        }

        // What the game's own OnWillUnequip did not get done, because something in it failed each time: every effect is taken off for itself, then the game finishes what is left.
        private void Loosen(ItemEntityArmor suit)
        {
            const BindingFlags Own = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            var modifiers = typeof(ItemEntityArmor).GetField("m_Modifiers", Own); var facts = typeof(ItemEntity).GetField("m_FactsAppliedToWielder", Own);
            var limit = typeof(ItemEntityArmor).GetField("m_DexBonusLimeterAC", Own); var wielder = suit.Wielder;
            foreach (var modifier in (modifiers?.GetValue(suit) as IEnumerable<ModifiableValue.Modifier>)?.ToArray() ?? new ModifiableValue.Modifier[0]) Try(suit, () => modifier?.Remove());
            Try(suit, () => (limit?.GetValue(suit) as ModifiableValueArmorClass.DexBonusLimiter)?.Remove());
            foreach (var fact in facts?.GetValue(suit) as Fact[] ?? new Fact[0]) Try(suit, () => { if (fact != null) wielder.RemoveFact(fact); });
            foreach (var field in new[] { modifiers, limit, facts }) field?.SetValue(suit, null);
            // An enchantment that is none would fail every later fitting as well; the real ones stay.
            suit.EnchantmentsCollection?.RawFacts.RemoveAll(fact => fact == null);
            // The game answers with a list it keeps beside them.
            suit.Enchantments.RemoveAll(mark => mark == null);
            Try(suit, suit.OnWillUnequip);
            if (suit.Wielder == null) return;
            Try(suit, () => suit.EnchantmentsCollection?.SetActive(false));
            Try(suit, () => typeof(ItemEntity).GetProperty("Wielder")?.GetSetMethod(true)?.Invoke(suit, new object[] { null }));
        }

        private void Try(ItemEntity suit, Action part)
        {
            try { part(); }
            catch (Exception exception) { Warn(suit, exception); }
        }

        private void Warn(ItemEntity suit, Exception exception) => logger?.Warning(suit.Name + " came off a companion that left with an error: " + exception.GetType().Name + ": " + exception.Message);

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (ReferenceEquals(Current, this)) Current = null;
        }
    }
}
