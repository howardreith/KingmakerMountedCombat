using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.UnitLogic;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // What a suit changes on the sheet, in two places: the speed the game gives a worn suit, and the comparison in the list. Armor class, the limit on
    // dexterity and the check penalty are the game's own work and stay so.
    internal static class BardingNumbers
    {
        private static readonly FieldInfo WornModifiers = Exact(typeof(ItemEntityArmor).GetField("m_Modifiers", BindingFlags.Instance | BindingFlags.NonPublic), 0x04004FFC);
        private static readonly FieldInfo DexterityLimits = Exact(typeof(ModifiableValueArmorClass).GetField("m_DexBonusLimiters", BindingFlags.Instance | BindingFlags.NonPublic), 0x0400537D);

        // The game takes 10 feet from everybody who is not slower than 30; the tabletop table takes 15 from 50 and 20 from 60. The suit's own penalty is
        // exchanged for the right one where the game keeps it, so it comes and goes with the suit, and only when the game gave one at all.
        internal static void CorrectSpeed(ItemEntityArmor suit)
        {
            var wearer = suit?.Wielder;
            if (wearer == null || !BardingEquipment.IsSuit(suit) || !ReferenceEquals(wearer.Body.Armor.MaybeArmor, suit)) return;
            var speed = wearer.Stats.Speed;
            var kept = WornModifiers?.GetValue(suit) as List<ModifiableValue.Modifier>;
            var given = kept?.FirstOrDefault(modifier => ReferenceEquals(modifier.AppliedTo, speed));
            var right = BardingComparison.SpeedPenalty(speed.Racial);
            if (given == null || given.ModValue == right) return;
            kept.Remove(given);
            given.Remove();
            kept.Add(speed.AddItemModifier(right, suit, given.ModDescriptor));
        }

        // The change a suit would make, or null where it cannot be told without putting it on.
        internal sealed class Change
        {
            internal int ArmorClass, NewArmorClass, Speed, NewSpeed, Attack;
            internal string Text => BardingComparison.Text(NewArmorClass - ArmorClass, NewSpeed - Speed, Attack);
        }

        internal static Change Compare(UnitEntityData unit, ItemEntityArmor suit)
        {
            var stats = unit?.Descriptor?.Stats;
            if (stats == null || suit == null || DexterityLimits == null || !BardingEquipment.IsSuit(suit)) return null;
            var worn = BardingEquipment.Worn(unit);
            // A trait of the animal that eases every armor has its say only once the armor is worn.
            if (unit.Descriptor.Progression.Features.Enumerable.Any(Eases) || unit.Buffs.Enumerable.Any(Eases)) return null;

            var limits = (DexterityLimits.GetValue(stats.AC) as List<ModifiableValueArmorClass.DexBonusLimiter> ?? new List<ModifiableValueArmorClass.DexBonusLimiter>()).ToArray();
            // The suit weighs on the animal itself: from the game's next look on, that may be another load than now.
            var load = LoadIn(unit.Descriptor, worn, suit);
            var other = limits.Where(limit => limit.Source != ModifiableValueArmorClass.DexBonusLimiter.SourceType.Armor && (load == null || limit.Source != ModifiableValueArmorClass.DexBonusLimiter.SourceType.Encumbrance)).Select(limit => limit.Value).ToArray();
            if (load != null) { var limited = Kingmaker.UnitLogic.Parts.UnitPartEncumbrance.GetMaxDexterityBonus(unit.Descriptor, load.Value); if (limited != null) other = other.Concat(new[] { limited.Value }).ToArray(); }
            var fixedPart = stats.AC.Modifiers.Where(modifier => modifier.ModDescriptor != ModifierDescriptor.DexterityBonus && !Of(modifier, worn)).Select(Plain).ToList();
            var dexterity = stats.Dexterity.Bonus;
            var protection = new BardingModifier { Descriptor = ModifierDescriptor.Armor.ToString(), Kind = BardingModifier.Kinds.Armor, Value = suit.Blueprint.ArmorBonus + Kingmaker.Designers.GameHelper.GetItemEnhancementBonus(suit) };
            var newLimits = suit.Blueprint.HasDexterityBonusLimit ? other.Concat(new[] { suit.Blueprint.MaxDexterityBonus + Shift(suit, true) }) : other;

            var pace = stats.Speed.Modifiers.Where(modifier => !Of(modifier, worn)).Select(Plain).ToList();
            if (load != null)
            {
                pace.RemoveAll(modifier => modifier.Kind == BardingModifier.Kinds.Load);
                if (load.Value != Encumbrance.Light)
                    pace.Add(new BardingModifier { Descriptor = ModifierDescriptor.Encumbrance.ToString(), Kind = BardingModifier.Kinds.Load, Value = Kingmaker.UnitLogic.Parts.UnitPartEncumbrance.GetSpeedPenalty(unit.Descriptor, load.Value) });
            }
            var slows = Slows(unit.Descriptor, suit);
            var drag = new BardingModifier { Descriptor = ModifierDescriptor.Armor.ToString(), Kind = BardingModifier.Kinds.Armor, Value = slows ? BardingComparison.SpeedPenalty(stats.Speed.Racial) : 0 };

            var change = new Change
            {
                ArmorClass = stats.AC.ModifiedValue, Speed = stats.Speed.ModifiedValue,
                NewArmorClass = Math.Max(1, BardingComparison.Sum(stats.AC.BaseValue + newLimits.Concat(new[] { dexterity }).Min(), fixedPart.Concat(new[] { protection }))),
                NewSpeed = Math.Max(5, BardingComparison.Sum(stats.Speed.BaseValue, slows ? pace.Concat(new[] { drag }) : pace)),
                // Only another mod lets an untrained animal wear a suit; it then takes the check penalty from the attacks, as the rules say.
                Attack = (BardingEquipment.Trained(unit, suit) ? 0 : Math.Min(0, suit.Blueprint.ArmorChecksPenalty + Shift(suit, false))) - stats.AdditionalAttackBonus.Modifiers.Where(modifier => Of(modifier, worn)).Sum(modifier => modifier.ModValue)
            };
            // The same sum over what is there now has to give what is there now; if it does not, something counts that this one does not know.
            var asIs = Math.Max(1, BardingComparison.Sum(stats.AC.BaseValue, stats.AC.Modifiers.Select(Plain)));
            var paceAsIs = Math.Max(5, BardingComparison.Sum(stats.Speed.BaseValue, stats.Speed.Modifiers.Select(Plain)));
            var bonusAsIs = limits.Select(limit => limit.Value).Concat(new[] { dexterity }).Min();
            return asIs == change.ArmorClass && paceAsIs == change.Speed && bonusAsIs == stats.AC.DexterityBonus ? change : null;
        }

        // The load of the animal in the other suit, or null where it stays as it is. In the capital the game counts no load.
        private static Encumbrance? LoadIn(UnitDescriptor wearer, ItemEntityArmor worn, ItemEntityArmor suit)
        {
            if (Kingmaker.Game.Instance?.CurrentlyLoadedArea?.IsCapital == true) return null;
            var able = EncumbranceHelper.GetCarryingCapacity(wearer);
            var then = able.GetEncumbrance(able.CurrentWeight - (worn?.TotalWeight ?? 0f) + suit.TotalWeight);
            return then == able.GetEncumbrance() ? (Encumbrance?)null : then;
        }

        private static bool Slows(UnitDescriptor wearer, ItemEntityArmor suit)
        {
            var kind = suit.ArmorType(); var features = wearer.State.Features;
            return !features.ImmuneToArmorSpeedPenalty && (kind == Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup.Heavy || kind == Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup.Medium && !features.ImmunToMediumArmorSpeedPenalty);
        }

        // Magic armor eases its own check penalty.
        private static int Shift(ItemEntityArmor suit, bool dexterity) => suit.Enchantments == null ? 0
            : suit.Enchantments.SelectMany(enchantment => enchantment.SelectComponents<Kingmaker.Designers.Mechanics.Facts.AdvanceArmorStats>()).Sum(part => dexterity ? part.MaxDexBonusShift : part.ArmorCheckPenaltyShift);

        private static bool Eases(Fact fact) => fact.Active && fact.Components.Any(component => component is Kingmaker.Designers.Mechanics.Facts.MaxDexBonusIncrease || component is Kingmaker.Designers.Mechanics.Facts.ArmorCheckPenaltyIncrease);

        private static bool Of(ModifiableValue.Modifier modifier, ItemEntityArmor worn) => worn != null &&
            (ReferenceEquals(modifier.ItemSource, worn) || modifier.Source is Kingmaker.Blueprints.Items.Ecnchantments.ItemEnchantment enchantment && ReferenceEquals(enchantment.Owner, worn));

        private static BardingModifier Plain(ModifiableValue.Modifier modifier) => new BardingModifier
        {
            Descriptor = modifier.ModDescriptor.ToString(), Value = modifier.ModValue, Stacks = modifier.Stacks,
            Kind = modifier.ModDescriptor == ModifierDescriptor.Armor ? BardingModifier.Kinds.Armor : modifier.ModDescriptor == ModifierDescriptor.Encumbrance ? BardingModifier.Kinds.Load : BardingModifier.Kinds.Other
        };

        private static FieldInfo Exact(FieldInfo field, int token) => field != null && field.MetadataToken == token ? field : null;
    }
}
