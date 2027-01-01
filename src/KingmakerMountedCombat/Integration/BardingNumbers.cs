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

        // The game takes 10 feet from everybody who is not slower than 30; the tabletop table takes 15 from 50 and 20 from 60. The one penalty the game has just given for this suit is
        // set to the right number and stays the game's own: it comes and goes with the suit, whatever else happens while the speed is counted again, and nothing is given where the game gave none.
        // It may be nothing for a while (an animal as slow as ten feet) and is still the same penalty.
        internal static void CorrectSpeed(ItemEntityArmor suit)
        {
            var wearer = suit?.Wielder;
            if (wearer == null || !BardingEquipment.IsSuit(suit) || !ReferenceEquals(wearer.Body.Armor.MaybeArmor, suit)) return;
            var speed = wearer.Stats.Speed;
            var kept = WornModifiers?.GetValue(suit) as List<ModifiableValue.Modifier>;
            var given = kept?.FirstOrDefault(modifier => ReferenceEquals(modifier.AppliedTo, speed) && ReferenceEquals(modifier.ItemSource, suit) && modifier.ModDescriptor == ModifierDescriptor.Armor);
            var right = BardingComparison.SpeedPenalty(speed.Racial);
            if (given == null || given.ModValue == right || !speed.Modifiers.Contains(given)) return;
            given.ModValue = right;
            speed.UpdateValue();
        }

        // Everything the comparison starts from, in one number: when it is another, the list on the page is out of date. Asked in every frame of an open list and never of a closed one.
        // Each modifier counts by itself, because one that does not count now (Mage Armor under plate) may count in another suit; and each trait and effect, because it may wait for armor.
        internal static int Stamp(UnitEntityData unit)
        {
            var wearer = unit?.Descriptor; var stats = wearer?.Stats; if (stats == null) return 0;
            unchecked
            {
                var stamp = stats.AC.ModifiedValue; stamp = stamp * 397 + stats.Speed.Racial; stamp = stamp * 397 + stats.Dexterity.Bonus; stamp = stamp * 397 + stats.Strength.ModifiedValue; stamp = stamp * 397 + stats.AC.DexterityBonus; stamp = stamp * 397 + (int)wearer.Encumbrance;
                foreach (var modifier in stats.AC.Modifiers) stamp = Of(stamp, modifier);
                foreach (var modifier in stats.Speed.Modifiers) stamp = Of(stamp, modifier);
                foreach (var modifier in stats.AdditionalAttackBonus.Modifiers) stamp = Of(stamp, modifier);
                foreach (var skill in Skills(stats)) { stamp = stamp * 397 + skill.ModifiedValue; foreach (var modifier in skill.Modifiers) stamp = Of(stamp, modifier); }
                foreach (Fact fact in wearer.Progression.Features.Enumerable) stamp = Of(stamp, fact);
                foreach (Fact fact in wearer.Buffs.Enumerable) stamp = Of(stamp, fact);
                return stamp;
            }
        }
        private static int Of(int stamp, ModifiableValue.Modifier modifier) { unchecked { return (stamp * 397 + modifier.ModValue) * 397 + (int)modifier.ModDescriptor + (modifier.Stacks ? 1000 : 0); } }
        private static int Of(int stamp, Fact fact) { unchecked { return stamp * 397 + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(fact) + (fact.Active ? 1 : 0); } }

        // The change a suit would make, or null where it cannot be told without putting it on.
        internal sealed class Change
        {
            internal int ArmorClass, NewArmorClass, Speed, NewSpeed, Attack;
            // Mobility, Athletics and Stealth, by the check penalty; null where one of them has a value nobody can add up. What a suit's own magic gives to them is one of its gifts.
            internal int[] Checks;
        }

        // What the list says of a suit that can go on: the numbers, and the magic they do not show. The magic is told even where the numbers cannot be.
        internal static string Text(UnitEntityData unit, ItemEntityArmor suit)
        {
            var change = Compare(unit, suit); var gifts = Gifts(unit, suit);
            return change == null ? "effect shown once worn" + (gifts.Length == 0 ? "" : ", " + gifts) : BardingComparison.Text(change.NewArmorClass - change.ArmorClass, change.NewSpeed - change.Speed, change.Attack, gifts, Checks(change, false) ?? "armor checks shown once worn");
        }

        // Empty where they stay, null where it cannot be told.
        internal static string Checks(Change change, bool whole) => change.Checks == null ? null : BardingComparison.Checks(change.Checks[0], change.Checks[1], change.Checks[2], whole) ?? "";

        private static ModifiableValueSkill[] Skills(CharacterStats stats) => new[] { stats.SkillMobility, stats.SkillAthletics, stats.SkillStealth };

        // The armor's penalty and that of the load do not add up; the larger one counts, whoever gives it.
        private static int[] Hinders(UnitEntityData unit, ItemEntityArmor worn, Encumbrance? load, int penalty)
        {
            var skills = Skills(unit.Descriptor.Stats); var changes = new int[skills.Length];
            for (var i = 0; i < skills.Length; i++)
            {
                var skill = skills[i]; var now = skill.Modifiers.Select(Plain).ToList();
                if (skill.ModifiedValue != BardingComparison.Sum(skill.BaseValue + (skill.ClassSkill && skill.BaseValue > 0 ? ModifiableValueSkill.ClassSkillBonus : 0) + skill.BaseStat.Bonus, now)) return null;
                // The magic of a suit goes with it, but has its own name in the list.
                var then = skill.Modifiers.Where(modifier => !Of(modifier, worn) || modifier.Source != null).Select(Plain).ToList();
                if (load != null)
                {
                    then.RemoveAll(modifier => modifier.Kind == BardingModifier.Kinds.Load);
                    then.Add(new BardingModifier { Descriptor = ModifierDescriptor.Encumbrance.ToString(), Kind = BardingModifier.Kinds.Load, Value = Kingmaker.UnitLogic.Parts.UnitPartEncumbrance.GetArmorCheckPenalty(unit.Descriptor, load.Value) });
                }
                then.Add(new BardingModifier { Descriptor = ModifierDescriptor.Armor.ToString(), Kind = BardingModifier.Kinds.Armor, Value = penalty });
                changes[i] = BardingComparison.Sum(0, then) - BardingComparison.Sum(0, now);
            }
            return changes;
        }

        internal static string Gifts(UnitEntityData unit, ItemEntityArmor suit) => BardingComparison.Gifts(Magic(BardingEquipment.Worn(unit)), Magic(suit));

        // The plain enhancement shows in the armor class. Whatever else is on it has a name of ours, the game's own name, or none.
        private static IEnumerable<string> Magic(ItemEntityArmor suit) => suit?.Enchantments == null ? Enumerable.Empty<string>()
            : suit.Enchantments.Where(magic => magic?.Blueprint != null && !magic.Blueprint.ComponentsArray.Any(part => part is Kingmaker.Blueprints.Items.Ecnchantments.ArmorEnhancementBonus)).Select(magic => Named(magic.Blueprint)).ToArray();
        private static string Named(Kingmaker.Blueprints.Items.Ecnchantments.BlueprintItemEnchantment magic) =>
            BardingSuits.Named.FirstOrDefault(suit => suit.GiftEnchantmentGuid == magic.AssetGuid)?.GiftInShort ?? (string.IsNullOrEmpty(magic.Name) ? "other magic" : magic.Name);

        internal static Change Compare(UnitEntityData unit, ItemEntityArmor suit)
        {
            var stats = unit?.Descriptor?.Stats;
            if (stats == null || suit == null || DexterityLimits == null || !BardingEquipment.IsSuit(suit)) return null;
            var worn = BardingEquipment.Worn(unit);
            // A trait of the animal that looks at what it wears has its say only once the armor is worn.
            if (unit.Descriptor.Progression.Features.Enumerable.Any(Depends) || unit.Buffs.Enumerable.Any(Depends)) return null;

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

            var penalty = Math.Min(0, suit.Blueprint.ArmorChecksPenalty + Shift(suit, false));
            var change = new Change
            {
                ArmorClass = stats.AC.ModifiedValue, Speed = stats.Speed.ModifiedValue,
                NewArmorClass = Math.Max(1, BardingComparison.Sum(stats.AC.BaseValue + newLimits.Concat(new[] { dexterity }).Min(), fixedPart.Concat(new[] { protection }))),
                NewSpeed = Math.Max(5, BardingComparison.Sum(stats.Speed.BaseValue, slows ? pace.Concat(new[] { drag }) : pace)),
                // Only another mod lets an untrained animal wear a suit; it then takes the check penalty from the attacks, as the rules say.
                Attack = (BardingEquipment.Trained(unit, suit) ? 0 : penalty) - stats.AdditionalAttackBonus.Modifiers.Where(modifier => Of(modifier, worn)).Sum(modifier => modifier.ModValue),
                Checks = Hinders(unit, worn, load, penalty)
            };
            // The same sum over what is there now has to give what is there now; if it does not, something counts that this one does not know.
            var asIs = Math.Max(1, BardingComparison.Sum(stats.AC.BaseValue, stats.AC.Modifiers.Select(Plain)));
            var paceAsIs = Math.Max(5, BardingComparison.Sum(stats.Speed.BaseValue, stats.Speed.Modifiers.Select(Plain)));
            var bonusAsIs = limits.Select(limit => limit.Value).Concat(new[] { dexterity }).Min();
            var attackAsIs = BardingComparison.Sum(stats.AdditionalAttackBonus.BaseValue, stats.AdditionalAttackBonus.Modifiers.Select(Plain));
            return asIs == change.ArmorClass && paceAsIs == change.Speed && bonusAsIs == stats.AC.DexterityBonus && attackAsIs == stats.AdditionalAttackBonus.ModifiedValue ? change : null;
        }

        // The load of the animal in the other suit, or null where that is the one its numbers have now. In the capital the game counts no load.
        private static Encumbrance? LoadIn(UnitDescriptor wearer, ItemEntityArmor worn, ItemEntityArmor suit)
        {
            if (Kingmaker.Game.Instance?.CurrentlyLoadedArea?.IsCapital == true) return null;
            var able = EncumbranceHelper.GetCarryingCapacity(wearer);
            var then = able.GetEncumbrance(able.CurrentWeight - (worn?.TotalWeight ?? 0f) + suit.TotalWeight);
            return then == wearer.Encumbrance ? (Encumbrance?)null : then;
        }

        private static bool Slows(UnitDescriptor wearer, ItemEntityArmor suit)
        {
            var kind = suit.ArmorType(); var features = wearer.State.Features;
            return !features.ImmuneToArmorSpeedPenalty && (kind == Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup.Heavy || kind == Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup.Medium && !features.ImmunToMediumArmorSpeedPenalty);
        }

        // Magic armor eases its own check penalty.
        private static int Shift(ItemEntityArmor suit, bool dexterity) => suit.Enchantments == null ? 0
            : suit.Enchantments.SelectMany(enchantment => enchantment.SelectComponents<Kingmaker.Designers.Mechanics.Facts.AdvanceArmorStats>()).Sum(part => dexterity ? part.MaxDexBonusShift : part.ArmorCheckPenaltyShift);

        // By what it listens to, so that another mod's own traits count as well: the two rules about an armor's limits, and any change of equipment.
        private static bool Depends(Fact fact) => fact.Active && fact.Components.Any(component => component is Kingmaker.PubSubSystem.IUnitEquipmentHandler || component is Kingmaker.PubSubSystem.IUnitActiveEquipmentSetHandler ||
            component is Kingmaker.PubSubSystem.IRulebookHandler<Kingmaker.RuleSystem.Rules.RuleCalculateArmorCheckPenalty> || component is Kingmaker.PubSubSystem.IRulebookHandler<Kingmaker.RuleSystem.Rules.RuleCalculateArmorMaxDexBonusLimit>);

        internal static bool Of(ModifiableValue.Modifier modifier, ItemEntityArmor worn) => worn != null &&
            (ReferenceEquals(modifier.ItemSource, worn) || modifier.Source is Kingmaker.Blueprints.Items.Ecnchantments.ItemEnchantment enchantment && ReferenceEquals(enchantment.Owner, worn));

        private static BardingModifier Plain(ModifiableValue.Modifier modifier) => new BardingModifier
        {
            Descriptor = modifier.ModDescriptor.ToString(), Value = modifier.ModValue, Stacks = modifier.Stacks,
            Kind = modifier.ModDescriptor == ModifierDescriptor.Armor ? BardingModifier.Kinds.Armor : modifier.ModDescriptor == ModifierDescriptor.Encumbrance ? BardingModifier.Kinds.Load : BardingModifier.Kinds.Other
        };

        private static FieldInfo Exact(FieldInfo field, int token) => field != null && field.MetadataToken == token ? field : null;
    }
}
