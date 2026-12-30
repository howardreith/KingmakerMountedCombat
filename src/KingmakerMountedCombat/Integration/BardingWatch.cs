using System;
using System.Collections.Generic;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using KingmakerMountedCombat.Logging;

namespace KingmakerMountedCombat.Integration
{
    // What an animal can wear may change while its armor is on: a feat is retrained, a bond goes, another mod gives or takes a training. The game asks for the training only when a
    // suit goes on, and Call of the Wild adds its penalty for an untrained wearer only when the armor's numbers are made. So worn armor is looked at on every update of the companions,
    // long after whatever changed is done: its numbers are made again by the game's own count, and a suit its wearer may no longer wear goes back to the bags.
    internal sealed class BardingWatch
    {
        private struct Seen { internal ItemEntityArmor Armor; internal bool Trained, Reported; internal int Untrained; }
        // A training may be away for a moment while the game lays a character's features out again.
        private const int Patience = 30;

        // The game's own answers and count; replaceable only for tests without the game.
        internal static Func<ItemEntityArmor, UnitDescriptor, bool> MayWear = (armor, wearer) => armor.CanBeEquippedBy(wearer);
        internal static Action<ItemEntityArmor> Recount = armor => armor.RecalculateStats();

        private readonly IModLogger logger;
        private readonly Func<bool> writeAllowed;
        private readonly Dictionary<string, Seen> seen = new Dictionary<string, Seen>(StringComparer.Ordinal);

        internal BardingWatch(IModLogger logger, Func<bool> writeAllowed) { this.logger = logger; this.writeAllowed = writeAllowed; }

        // Nothing is allocated for an animal whose armor and training are what they were.
        internal void Look(UnitEntityData animal)
        {
            // While the game saves or changes the area it switches a unit off, and with it everything the unit knows.
            var wearer = animal?.Descriptor; if (wearer == null || !wearer.IsTurnedOn) return;
            var armor = wearer.Body?.Armor?.MaybeArmor;
            if (armor == null) { seen.Remove(animal.UniqueId); return; }
            // Another shape has the armor switched off; it is counted again when it is on.
            if (!ReferenceEquals(armor.Wielder, wearer) || wearer.Body.IsPolymorphed) return;
            var trained = wearer.Proficiencies.Contains(armor.Blueprint.ProficiencyGroup);
            var known = seen.TryGetValue(animal.UniqueId, out var before) && ReferenceEquals(before.Armor, armor);
            if (known && before.Trained == trained && (trained || before.Untrained < 0)) return;
            if (!writeAllowed()) return;
            var now = known ? before : new Seen { Armor = armor };
            if (!known || before.Trained != trained) { now.Untrained = 0; now.Reported = false; now.Trained = trained; seen[animal.UniqueId] = now; Recount(armor); }
            // Only this mod's suits, and only what the game itself would refuse to put on: with Call of the Wild an untrained animal may go on wearing its suit, at its penalty.
            if (trained || !BardingEquipment.IsSuit(armor) || MayWear(armor, wearer)) { now.Untrained = trained ? 0 : -1; seen[animal.UniqueId] = now; return; }
            if (now.Untrained < Patience) { now.Untrained++; seen[animal.UniqueId] = now; return; }
            // Not in a fight and not while the animal is elsewhere: then it is asked again after as many updates more.
            var refusal = BardingEquipment.TakeOff(animal, armor);
            if (refusal != null)
            {
                var told = now.Reported; now.Reported = true; now.Untrained = 0; seen[animal.UniqueId] = now;
                if (!told) logger?.Info(armor.Name + " of " + animal.CharacterName + ", no longer trained for it, stays on for now: " + refusal + ".");
                return;
            }
            seen.Remove(animal.UniqueId);
            logger?.Info(armor.Name + " came off " + animal.CharacterName + ", no longer trained for it.");
            var message = armor.Name + " is back in your inventory: " + animal.CharacterName + " is no longer trained for " + armor.Blueprint.ProficiencyGroup.ToString().ToLowerInvariant() + " armor.";
            try { EventBus.RaiseEvent<IWarningNotificationUIHandler>(handler => handler.HandleWarning(message, true)); }
            catch (Exception exception) { logger?.Warning("The message about a suit that came off failed: " + exception.Message); }
        }
    }
}
