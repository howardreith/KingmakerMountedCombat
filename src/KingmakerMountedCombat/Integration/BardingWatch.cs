using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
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
        private sealed class Seen { internal ItemEntityArmor Armor; internal bool Suit, Trained, Counted, Settled, Doubted, Reported; internal int Wait, Racial; internal uint Pass; }
        // A training may be away for a moment while the game lays a character's features out again; what failed or was refused is not tried on every update either.
        private const int Patience = 30;

        // The game's own answers and count; replaceable only for tests without the game.
        internal static Func<ItemEntityArmor, UnitDescriptor, bool> MayWear = (armor, wearer) => armor.CanBeEquippedBy(wearer);
        internal static Action<ItemEntityArmor> Recount = armor => armor.RecalculateStats();

        private readonly IModLogger logger;
        private readonly Func<bool> writeAllowed;
        private readonly Dictionary<string, Seen> seen = new Dictionary<string, Seen>(StringComparer.Ordinal);
        // Armor whose last count failed. It is known for as long as the armor itself is, and keeps neither it nor its wearer.
        private readonly ConditionalWeakTable<ItemEntityArmor, object> owing = new ConditionalWeakTable<ItemEntityArmor, object>();
        private const BindingFlags Own = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo Given = typeof(ItemEntityArmor).GetField("m_Modifiers", Own), Limit = typeof(ItemEntityArmor).GetField("m_DexBonusLimeterAC", Own),
            Limits = typeof(ModifiableValueArmorClass).GetField("m_DexBonusLimiters", Own), Lists = typeof(ModifiableValue).GetField("m_ModifierList", Own);

        internal BardingWatch(IModLogger logger, Func<bool> writeAllowed) { this.logger = logger; this.writeAllowed = writeAllowed; }

        // Once before the animals of an update are looked at. One that was not looked at in the update before has been away, in another shape, switched off or on another side: whatever
        // counted its armor meanwhile may have done so by other rules (Call of the Wild leaves its penalty out for whoever is not in the party), so it is counted once more.
        // One that stays away is forgotten, and its armor with it.
        internal void Begin()
        {
            string gone = null;
            foreach (var one in seen) if (pass - one.Value.Pass > Patience) { gone = one.Key; break; }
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
            if (armor == null)
            {
                // The game counts armor by itself when it is put on again; somebody else who wears it by now may still be owed a count.
                if (seen.TryGetValue(animal.UniqueId, out var off)) { if (off.Armor.Wielder == null) owing.Remove(off.Armor); seen.Remove(animal.UniqueId); }
                return;
            }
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
            if (!known) seen[animal.UniqueId] = now = new Seen { Armor = armor, Suit = suit, Trained = trained, Racial = -1, Reported = now != null && now.Reported && ReferenceEquals(now.Armor, armor) && now.Trained == trained };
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
                if (owing.TryGetValue(armor, out _) || Owed(armor, wearer, trained)) Count(armor, wearer);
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

        private void Count(ItemEntityArmor armor, UnitDescriptor wearer)
        {
            owing.Remove(armor); owing.Add(armor, armor.Blueprint);
            var others = Others(armor, wearer);
            try { try { Recount(armor); } finally { Return(others); } }
            catch { if (Worn(armor, wearer)) Adopt(armor, wearer); else Strip(armor, wearer); throw; }
            if (!Worn(armor, wearer)) Strip(armor, wearer);
            owing.Remove(armor);
        }

        // Of two equal modifiers without a source the game keeps the one that came last, whichever item it is of: making the armor's numbers anew would so take another item's away for good. Those are put
        // back beside the armor's. They are told by what they still say: one that somebody took off belongs to no stat any more, one that was only pushed out still does.
        private static List<ModifiableValue.Modifier> Others(ItemEntityArmor armor, UnitDescriptor wearer)
        {
            var others = new List<ModifiableValue.Modifier>();
            foreach (var stat in wearer.Stats.GetList())
                foreach (var modifier in stat.Modifiers)
                    if (modifier.Source == null && !ReferenceEquals(modifier.ItemSource, armor) && ReferenceEquals(modifier.AppliedTo, stat)) others.Add(modifier);
            return others;
        }

        private static void Return(List<ModifiableValue.Modifier> others)
        {
            foreach (var modifier in others)
            {
                var stat = modifier.AppliedTo;
                if (stat == null || !(Lists?.GetValue(stat) is Dictionary<ModifierDescriptor, List<ModifiableValue.Modifier>> lists)) continue;
                if (!lists.TryGetValue(modifier.ModDescriptor, out var list)) lists.Add(modifier.ModDescriptor, list = new List<ModifiableValue.Modifier>());
                if (list.Contains(modifier)) continue;
                list.Add(modifier); list.Sort(ModifiableValue.Modifier.ValueComparer);
                stat.UpdateValue();
            }
        }

        private static bool Worn(ItemEntityArmor armor, UnitDescriptor wearer) => ReferenceEquals(armor.Wielder, wearer) && ReferenceEquals(wearer.Body.Armor.MaybeArmor, armor);

        // A listener took the armor off, or put on another, while it was counted: what the rest of that count gave its former wearer goes.
        private static void Strip(ItemEntityArmor armor, UnitDescriptor wearer)
        {
            foreach (var stat in wearer.Stats.GetList())
                foreach (var modifier in new List<ModifiableValue.Modifier>(stat.Modifiers))
                    if (modifier.Source == null && ReferenceEquals(modifier.ItemSource, armor)) try { stat.RemoveModifier(modifier); } catch (Exception) { }
            // The limit on Dexterity of a wearer who wears nothing now, by the game's own look for such ones.
            try { wearer.Stats.AC.RemoveInvalidMaxDexBonuses(); } catch (Exception) { }
        }

        // The game puts a modifier on a stat, tells everybody, and only then notes it down for the armor. When a listener fails in between, the modifier is on the stat and the armor does not know
        // it: neither the next count nor taking the armor off would ever take it away. It is noted down here as the game would have done, and so is the limit on Dexterity.
        private static void Adopt(ItemEntityArmor armor, UnitDescriptor wearer)
        {
            if (Given == null) return;
            var given = (List<ModifiableValue.Modifier>)Given.GetValue(armor);
            foreach (var stat in wearer.Stats.GetList())
                foreach (var modifier in stat.Modifiers)
                {
                    if (modifier.AppliedTo != null || modifier.Source != null || !ReferenceEquals(modifier.ItemSource, armor)) continue;
                    modifier.AppliedTo = stat;
                    if (given == null) Given.SetValue(armor, given = new List<ModifiableValue.Modifier>());
                    if (!given.Contains(modifier)) given.Add(modifier);
                }
            if (Limit == null || Limits == null || Limit.GetValue(armor) != null) return;
            var limit = (Limits.GetValue(wearer.Stats.AC) as List<ModifiableValueArmorClass.DexBonusLimiter>)?.Find(one => one.Source == ModifiableValueArmorClass.DexBonusLimiter.SourceType.Armor);
            if (limit != null) Limit.SetValue(armor, limit);
        }

        // The penalty for an untrained wearer is one of the armor's own modifiers on the attack: there without a reason, or missing with one. Where the game refuses an untrained wearer there
        // is no such penalty, and nothing to count for one who forgets. Whatever else armor of any author does to attacks is not that penalty: a bonus, or what one of its enchantments gives.
        private static bool Owed(ItemEntityArmor armor, UnitDescriptor wearer, bool trained)
        {
            var lowered = false;
            foreach (var modifier in wearer.Stats.AdditionalAttackBonus.Modifiers) lowered |= modifier.ModValue < 0 && modifier.Source == null && modifier.ModDescriptor == ModifierDescriptor.Armor && ReferenceEquals(modifier.ItemSource, armor);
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
