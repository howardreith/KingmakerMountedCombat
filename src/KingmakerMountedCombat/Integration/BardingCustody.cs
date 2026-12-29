using System;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using KingmakerMountedCombat.Logging;

namespace KingmakerMountedCombat.Integration
{
    // A suit belongs to the party, not to the animal. The game empties the slots of a companion it retrains or dismisses, but not those of the
    // companion's animal, and a suit still held by an animal that is gone cannot be reached any more. So the very suit goes back to the inventory
    // when the game lets the animal go: when its master is taken from it, and when it or its master is destroyed. Level-ups, reserve, detachment,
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

        // UnitDescriptor.SetMaster(null), before the game cuts the two apart.
        internal void Releasing(UnitDescriptor animal, UnitEntityData master)
        {
            if (master == null && animal != null && animal.IsPet) Return(animal.Unit);
        }

        // From MountedLifecycleSubscriber, which hears it before the unit leaves the world. An error here must not keep the pair from its own cleanup.
        internal void Destroyed(UnitEntityData unit)
        {
            try
            {
                Return(unit);
                Return(unit?.Descriptor?.Pet);
            }
            catch (Exception exception) { logger?.Error("A suit of a companion that is gone was not returned: " + exception.GetType().Name + ": " + exception.Message); }
        }

        // Only a suit of this mod, and only one out of the party's own inventory. It never leaves that inventory: what ends is that somebody holds it.
        private void Return(UnitEntityData animal)
        {
            if (disposed) return;
            var slot = animal?.Descriptor?.Body?.Armor;
            var suit = slot?.MaybeArmor;
            if (suit == null || !BardingEquipment.IsSuit(suit) || !ReferenceEquals(suit.Collection, Game.Instance?.Player?.Inventory)) return;
            // The game's own way for a dismissed companion, which neither a lock nor a fight may stop: the animal does not come back.
            ItemSlot.IgnoreLock.Retain();
            try { slot.RemoveItem(false); }
            catch (Exception exception) { logger?.Error(suit.Name + " came off a companion that left with an error: " + exception.GetType().Name + ": " + exception.Message); }
            finally { ItemSlot.IgnoreLock.Release(); }
            // Whatever went wrong on the animal, the suit is the party's and has to be within its reach.
            if (suit.HoldingSlot != null) suit.HoldingSlot = null;
            Returned++;
            logger?.Info(suit.Name + " of " + animal.CharacterName + " is back in the inventory.");
            var message = suit.Name + " is back in your inventory: " + animal.CharacterName + " is no longer your companion.";
            try { EventBus.RaiseEvent<IWarningNotificationUIHandler>(handler => handler.HandleWarning(message, true)); }
            catch (Exception exception) { logger?.Warning("The message about a returned suit failed: " + exception.Message); }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (ReferenceEquals(Current, this)) Current = null;
        }
    }
}
