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
        private sealed class Seen { internal ItemEntityArmor Armor; internal bool Suit, Trained, Owing, Counted, Settled, Doubted, Reported; internal int Wait, Racial; internal uint Pass; }
        // A training may be away for a moment while the game lays a character's features out again; what failed or was refused is not tried on every update either.
        private const int Patience = 30;

        // The game's own answers and count; replaceable only for tests without the game.
        internal static Func<ItemEntityArmor, UnitDescriptor, bool> MayWear = (armor, wearer) => armor.CanBeEquippedBy(wearer);
        internal static Action<ItemEntityArmor> Recount = armor => armor.RecalculateStats();

        private readonly IModLogger logger;
        private readonly Func<bool> writeAllowed;
        private readonly Dictionary<string, Seen> seen = new Dictionary<string, Seen>(StringComparer.Ordinal);

        internal BardingWatch(IModLogger logger, Func<bool> writeAllowed) { this.logger = logger; this.writeAllowed = writeAllowed; }

        // Once before the animals of an update are looked at. One that was not looked at in the update before has been away, in another shape, switched off or on another side: whatever
        // counted its armor meanwhile may have done so by other rules (Call of the Wild leaves its penalty out for whoever is not in the party), so it is counted once more.
        // One that stays away is forgotten, and its armor with it, unless a count of it is still due.
        internal void Begin()
        {
            string gone = null;
            foreach (var one in seen) if (pass - one.Value.Pass > Patience && !one.Value.Owing) { gone = one.Key; break; }
            if (gone != null) seen.Remove(gone);
            pass++;
        }
        private uint pass;

        // Nothing is allocated for an animal whose armor and training are what they were.
        internal void Look(UnitEntityData animal)
        {
            // While the game saves or changes the area it switches a unit off, and with it everything the unit knows. Of a unit on another side it asks no training at all.
            var wearer = animal?.Descriptor; if (wearer == null || !wearer.IsTurnedOn || !wearer.IsPlayerFaction) return;
            var armor = wearer.Body?.Armor?.MaybeArmor;
            if (armor == null) { seen.Remove(animal.UniqueId); return; }
            // Another shape has the armor switched off; it is counted again when it is on.
            if (!ReferenceEquals(armor.Wielder, wearer) || wearer.Body.IsPolymorphed) return;
            var trained = wearer.Proficiencies.Contains(armor.Blueprint.ProficiencyGroup);
            var known = seen.TryGetValue(animal.UniqueId, out var now) && ReferenceEquals(now.Armor, armor) && now.Trained == trained && now.Pass == pass - 1;
            // While nothing may be written an animal counts as not looked at, whatever is known of it.
            if (!writeAllowed()) return;
            // One of this mod's suits that a stay on another side left out of the party's bags comes back to them while it is worn, at the first moment the slot allows it: the game's own
            // slot would let it go into nobody's hands. Until then nothing about it is settled.
            var suit = now != null && ReferenceEquals(now.Armor, armor) ? now.Suit : BardingEquipment.IsSuit(armor);
            if (suit && BardingEquipment.Home(animal, armor) != null) return;
            if (!known) seen[animal.UniqueId] = now = new Seen { Armor = armor, Suit = suit, Trained = trained, Racial = -1, Owing = now != null && ReferenceEquals(now.Armor, armor) && now.Owing, Reported = now != null && now.Reported && ReferenceEquals(now.Armor, armor) && now.Trained == trained };
            // The tabletop table goes by the animal's own speed. When that changes, the one penalty the suit has is set anew; the rest of its numbers do not depend on it, and counting them all again
            // could take an equal penalty of another item along (the game knows two such modifiers without a source as one). The speed is remembered before it is set: whoever hears of the
            // change may change the animal's own speed once more, and then it is set again on the next look. An animal seen for the first time may have changed while nobody looked.
            var racial = wearer.Stats.Speed.Racial;
            if (suit && now.Racial != racial) { now.Racial = racial; BardingNumbers.CorrectSpeed(armor); }
            if (known && now.Settled) { now.Pass = pass; return; }
            now.Pass = pass;
            if (now.Wait > 0) { now.Wait--; return; }
            // A count that throws has not been done: it may have left the armor without half of its numbers, so it is done again after a while whatever they say then. Armor whose numbers already say what its wearer's training asks for is left alone: counting makes every number
            // of the armor anew, and the game takes an equal one of another item away with it.
            if (!now.Counted)
            {
                now.Wait = Patience;
                if (now.Owing || Owed(armor, wearer, trained)) { now.Owing = true; Recount(armor); now.Owing = false; }
                now.Counted = true;
            }
            now.Wait = Patience;
            // Only this mod's suits, and only what the game itself would refuse to put on: with Call of the Wild an untrained animal may go on wearing its suit, at its penalty.
            if (trained || !suit || MayWear(armor, wearer)) { now.Settled = true; now.Wait = 0; return; }
            if (!now.Doubted) { now.Doubted = true; return; }
            // Not in a fight and not while the animal is elsewhere: then it is asked again after as many updates more.
            var refusal = BardingEquipment.TakeOff(animal, armor);
            if (refusal != null)
            {
                if (!now.Reported) logger?.Info(armor.Name + " of " + animal.CharacterName + ", no longer trained for it, stays on for now: " + refusal + ".");
                now.Reported = true; return;
            }
            seen.Remove(animal.UniqueId);
            logger?.Info(armor.Name + " came off " + animal.CharacterName + ", no longer trained for it.");
            Tell(armor.Name + " is back in your inventory: " + animal.CharacterName + " is no longer trained for " + armor.Blueprint.ProficiencyGroup.ToString().ToLowerInvariant() + " armor.");
        }

        // The penalty for an untrained wearer is one of the armor's own modifiers on the attack: there without a reason, or missing with one. Where the game refuses an untrained wearer there
        // is no such penalty, and nothing to count for one who forgets.
        private static bool Owed(ItemEntityArmor armor, UnitDescriptor wearer, bool trained)
        {
            var lowered = false;
            foreach (var modifier in wearer.Stats.AdditionalAttackBonus.Modifiers) lowered |= ReferenceEquals(modifier.ItemSource, armor);
            return trained ? lowered : !lowered && armor.Blueprint.ArmorChecksPenalty < 0 && MayWear(armor, wearer);
        }

        // By itself, so that a look that has nothing to say makes nothing.
        private void Tell(string message)
        {
            try { EventBus.RaiseEvent<IWarningNotificationUIHandler>(handler => handler.HandleWarning(message, true)); }
            catch (Exception exception) { logger?.Warning("The message about a suit that came off failed: " + exception.Message); }
        }
    }
}
