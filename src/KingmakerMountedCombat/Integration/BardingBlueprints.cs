using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Blueprints.Items.Components;
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Blueprints.Loot;
using Kingmaker.Designers.Mechanics.EquipmentEnchants;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Localization;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.Visual.CharacterSystem;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // On every suit: the game asks this wherever an item is about to be put on, so its inventory, a script and this mod follow one rule.
    // Tooltips and highlights ask it too, a load that ties a worn suit to its slot again does not: that one stays on, though the animal's master may not be there yet. The game asks no
    // restriction at all for a unit outside the player's faction or in another shape (ItemEntity.CanBeEquippedBy); this mod's own orders refuse those too.
    // Nor does a suit go on an animal that is not with the party: another mod may show the slot of one that waits with its owner elsewhere.
    internal sealed class BardingWearerRestriction : EquipmentRestriction
    {
        public override bool CanBeEquippedBy(UnitDescriptor unit) => Refusal(unit?.Unit) == null && BardingEquipment.Present(unit.Unit);

        internal static string Refusal(UnitEntityData unit)
        {
            var player = Game.Instance?.Player;
            var owner = unit?.Descriptor?.Master.Value;
            return BardingWearerPolicy.Refusal(CompanionNameService.Subject(unit), unit?.Blueprint?.AssetGuid,
                owner != null && player != null && player.ExCompanions.Exists(reference => ReferenceEquals(reference.Value, owner)));
        }
    }

    internal sealed class BardingGraph
    {
        internal readonly Dictionary<string, BlueprintArmorType> Types = new Dictionary<string, BlueprintArmorType>(StringComparer.Ordinal);
        internal readonly Dictionary<string, BlueprintItemArmor> Items = new Dictionary<string, BlueprintItemArmor>(StringComparer.Ordinal);
        internal readonly Dictionary<string, BlueprintUnitLoot> Deliveries = new Dictionary<string, BlueprintUnitLoot>(StringComparer.Ordinal);
        // Each delivery's rows, suit by suit: what of them a campaign gets is decided by campaign.
        internal readonly Dictionary<BlueprintUnitLoot, Dictionary<string, BlueprintComponent>> Rows = new Dictionary<BlueprintUnitLoot, Dictionary<string, BlueprintComponent>>();
        // The enchantment of the mod's own, if there is one.
        internal BlueprintArmorEnchantment Gift;
        // Why the later part of the catalog is not offered: no merchant and no place gets anything of it then, and everything else is as ever.
        internal string Missing;
        // Its suits all the same, as far as they can be made, so that a save that holds one loads and keeps it.
        internal readonly Dictionary<string, BlueprintItemArmor> Held = new Dictionary<string, BlueprintItemArmor>(StringComparer.Ordinal);
        internal BlueprintItemArmor Suit(string key) => Items.TryGetValue(key, out var suit) || Held.TryGetValue(key, out suit) ? suit : null;
        internal IEnumerable<BlueprintScriptableObject> All => Types.Values.Cast<BlueprintScriptableObject>().Concat(Gift == null ? new BlueprintScriptableObject[0] : new BlueprintScriptableObject[] { Gift }).Concat(Items.Values).Concat(Held.Values).Concat(Deliveries.Values);
    }

    // Each suit is an ordinary native armor item with a type of its own: a copy of the native item of that kind with this mod's identity, numbers,
    // texts and wearer rule. No native blueprint is written to. A suit has no appearance: a humanoid armor model does not fit an animal.
    internal static class BardingBlueprints
    {
        private static readonly Type Text = typeof(LocalizedString), Entity = typeof(KingmakerEquipmentEntity), Entities = typeof(KingmakerEquipmentEntity[]);
        private static readonly FieldInfo
            TypeName = Field(typeof(BlueprintArmorType), "m_TypeNameText", 0x04006924, Text),
            TypeDefaultName = Field(typeof(BlueprintArmorType), "m_DefaultNameText", 0x04006925, Text),
            TypeDescription = Field(typeof(BlueprintArmorType), "m_DescriptionText", 0x04006926, Text),
            TypeMagicDescription = Field(typeof(BlueprintArmorType), "m_MagicDescriptionText", 0x04006927, Text),
            TypeBonus = Field(typeof(BlueprintArmorType), "m_ArmorBonus", 0x0400692A, typeof(int)),
            TypePenalty = Field(typeof(BlueprintArmorType), "m_ArmorChecksPenalty", 0x0400692B, typeof(int)),
            TypeHasLimit = Field(typeof(BlueprintArmorType), "m_HasDexterityBonusLimit", 0x0400692C, typeof(bool)),
            TypeLimit = Field(typeof(BlueprintArmorType), "m_MaxDexterityBonus", 0x0400692D, typeof(int)),
            TypeGroup = Field(typeof(BlueprintArmorType), "m_ProficiencyGroup", 0x0400692E, typeof(ArmorProficiencyGroup)),
            TypeWeight = Field(typeof(BlueprintArmorType), "m_Weight", 0x04006930, typeof(float)),
            TypeEntity = Field(typeof(BlueprintArmorType), "m_EquipmentEntity", 0x04006933, Entity),
            TypeEntities = Field(typeof(BlueprintArmorType), "m_EquipmentEntityAlternatives", 0x04006934, Entities),
            TypeEnchantments = Field(typeof(BlueprintArmorType), "m_Enchantments", 0x04006935, typeof(BlueprintArmorEnchantment[])),
            ItemName = Field(typeof(BlueprintItem), "m_DisplayNameText", 0x0400687C, Text),
            ItemDescription = Field(typeof(BlueprintItem), "m_DescriptionText", 0x0400687D, Text),
            ItemFlavor = Field(typeof(BlueprintItem), "m_FlavorText", 0x0400687E, Text),
            ItemUnidentifiedName = Field(typeof(BlueprintItem), "m_NonIdentifiedNameText", 0x0400687F, Text),
            ItemUnidentifiedDescription = Field(typeof(BlueprintItem), "m_NonIdentifiedDescriptionText", 0x04006880, Text),
            ItemIcon = Field(typeof(BlueprintItem), "m_Icon", 0x04006881, typeof(UnityEngine.Sprite)),
            ItemCost = Field(typeof(BlueprintItem), "m_Cost", 0x04006883, typeof(int)),
            ItemWeight = Field(typeof(BlueprintItem), "m_Weight", 0x04006884, typeof(float)),
            ItemEnchantmentsCollected = Field(typeof(BlueprintItem), "m_EnchantmentsCollected", 0x0400688B, typeof(bool)),
            ItemCachedEnchantments = Field(typeof(BlueprintItem), "m_CachedEnchantments", 0x0400688C, typeof(List<BlueprintItemEnchantment>)),
            ItemEntity = Field(typeof(BlueprintItemEquipment), "m_EquipmentEntity", 0x040068E6, Entity),
            ItemEntities = Field(typeof(BlueprintItemEquipment), "m_EquipmentEntityAlternatives", 0x040068E7, Entities),
            GiftName = Field(typeof(BlueprintItemEnchantment), "m_EnchantName", 0x040068F7, Text),
            GiftDescription = Field(typeof(BlueprintItemEnchantment), "m_Description", 0x040068F8, Text),
            GiftPrefix = Field(typeof(BlueprintItemEnchantment), "m_Prefix", 0x040068F9, Text),
            GiftSuffix = Field(typeof(BlueprintItemEnchantment), "m_Suffix", 0x040068FA, Text),
            ItemType = Field(typeof(BlueprintItemArmor), "m_Type", 0x04006936, typeof(BlueprintArmorType)),
            ItemEnchantments = Field(typeof(BlueprintItemArmor), "m_Enchantments", 0x04006939, typeof(BlueprintEquipmentEnchantment[]));

        internal static string NameKey(BardingSuit suit) => "KMC.Barding." + suit.Key + ".Name";
        internal static string TypeKey(BardingSuit suit) => "KMC.Barding." + suit.Kind + ".Type";
        internal static string DescriptionKey(BardingSuit suit) => "KMC.Barding." + suit.Key + ".Description";
        internal static IEnumerable<KeyValuePair<string, string>> EnglishText => BardingSuits.All.SelectMany(suit => new[]
            { new KeyValuePair<string, string>(NameKey(suit), suit.Name), new KeyValuePair<string, string>(DescriptionKey(suit), suit.Text) })
            .Concat(BardingSuits.Basic.Select(suit => new KeyValuePair<string, string>(TypeKey(suit), suit.TypeName)))
            .Concat(BardingSuits.Named.Where(suit => suit.OwnGift).SelectMany(suit => new[] { new KeyValuePair<string, string>(GiftNameKey, "Freedom of Movement"), new KeyValuePair<string, string>(GiftNameKey + ".Text", suit.Gift) }));
        private const string GiftNameKey = "KMC.Barding.Gift.Freedom";

        // The graphs of this process, one for each library: a reloaded mod takes its own back, because a loaded game may already hold its items.
        internal static readonly List<BardingGraph> Retained = new List<BardingGraph>();

        // One transaction: every check comes before the first write, and a failure takes back exactly what was added.
        internal static BardingGraph Register(IDictionary<string, BlueprintScriptableObject> byId, IList<BlueprintScriptableObject> all, CavalierBlueprintHost host)
        {
            if (byId == null || all == null || host == null) throw new InvalidOperationException("the blueprint library is unavailable");
            foreach (var retained in Retained) if (Holds(retained, byId)) return retained;
            var own = new HashSet<string>(BardingBlueprintIds.Suits, StringComparer.Ordinal);
            var graph = new BardingGraph(); var gone = new HashSet<string>(StringComparer.Ordinal);
            // Named by the identity that is taken, which need not be the one its holder gives itself.
            foreach (var entry in byId.Where(entry => own.Contains(entry.Key)).Concat(all.Where(item => !ReferenceEquals(item, null) && item.AssetGuid != null && own.Contains(item.AssetGuid))
                .Select(item => new KeyValuePair<string, BlueprintScriptableObject>(item.AssetGuid, item))))
            {
                var taken = "the identity " + entry.Key + " is already held by '" + (ReferenceEquals(entry.Value, null) ? "nothing" : host.NameOf(entry.Value)) + "'";
                if (!Later.Contains(entry.Key)) throw new InvalidOperationException(taken);
                graph.Missing = graph.Missing ?? taken; gone.Add(entry.Key);
            }

            foreach (var suit in BardingSuits.All.Where(suit => !suit.IsLater)) graph.Items.Add(suit.Key, Build(graph, suit, byId, host));
            // All of it or nothing: half a catalog would be sold as if it were the whole one.
            if (graph.Missing == null)
                try
                {
                    var later = BardingSuits.All.Where(suit => suit.IsLater).ToDictionary(suit => suit.Key, suit => Build(graph, suit, byId, host));
                    foreach (var suit in later) graph.Items.Add(suit.Key, suit.Value);
                }
                catch (InvalidOperationException exception) { graph.Gift = null; graph.Missing = exception.Message; }
            // A save may hold one from a better day, and the game cannot load a save with an unknown thing in it: whoever has one keeps it, without the magic that is not there.
            // Its save names the enchantment too: that stands then even with nothing in it to lay on anybody, and no suit that is made from now on has it. (One of the game's own that is missing is the game's to miss.)
            if (graph.Missing != null && !gone.Contains(BardingBlueprintIds.Guid("Gift.Freedom")))
            {
                BlueprintBuff effect = null; try { effect = Donor<BlueprintBuff>(byId, BardingSuits.All.Single(suit => suit.OwnGift).GiftGuid); } catch (InvalidOperationException) { }
                graph.Gift = BuildGift(effect, host);
            }
            if (graph.Missing != null)
                foreach (var suit in BardingSuits.All.Where(suit => suit.IsLater && !gone.Contains(BardingBlueprintIds.Guid(suit.Key)))) graph.Held.Add(suit.Key, Build(graph, suit, byId, host, gone));
            foreach (var delivery in BardingStock.Deliveries.Where(delivery => !gone.Contains(BardingBlueprintIds.Guid(delivery.Key))))
            {
                // With every suit of it that exists; what of it a campaign gets is decided by campaign (BardingMerchants.Publish).
                var suits = delivery.Suits.Where(key => graph.Suit(key) != null).ToArray(); if (suits.Length == 0) continue;
                var loot = host.Create<BlueprintUnitLoot>("KMC_Barding" + delivery.Key.Replace(".", ""));
                loot.AssetGuid = BardingBlueprintIds.Guid(delivery.Key);
                var rows = suits.ToDictionary(suit => suit, suit => BardingMerchants.Row(graph.Suit(suit), 1, host.Create<LootItemsPackFixed>));
                graph.Rows.Add(loot, rows); loot.ComponentsArray = suits.Select(suit => rows[suit]).ToArray();
                graph.Deliveries.Add(delivery.Key, loot);
            }
            var added = new List<BlueprintScriptableObject>();
            try
            {
                foreach (var blueprint in graph.All)
                {
                    added.Add(blueprint);
                    byId.Add(blueprint.AssetGuid, blueprint);
                    all.Add(blueprint);
                }
                Retained.Add(graph);
            }
            catch
            {
                CavalierClassBlueprints.Remove(byId, all, added);
                throw;
            }
            return graph;
        }

        private static readonly HashSet<string> Later = new HashSet<string>(BardingSuits.All.Where(suit => suit.IsLater).Select(suit => suit.Key).Concat(new[] { "Gift.Freedom" })
            .Concat(BardingStock.Deliveries.Where(delivery => delivery.Suits.All(key => BardingSuits.All.Single(suit => suit.Key == key).IsLater)).Select(delivery => delivery.Key)).Select(BardingBlueprintIds.Guid), StringComparer.Ordinal);

        // With "gone" only what is there: the identities somebody else holds are left to them, and a missing enchantment is left out.
        private static BlueprintItemArmor Build(BardingGraph graph, BardingSuit suit, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host, ICollection<string> gone = null)
        {
            if (!graph.Types.TryGetValue(suit.Kind, out var type)) graph.Types.Add(suit.Kind, type = BuildType(suit, Donor<BlueprintArmorType>(byId, suit.NativeTypeGuid), host));
            // The game's own enhancement, by its identity: an armor bonus and an eased check penalty, once each.
            Func<Func<BlueprintArmorEnchantment>, BlueprintArmorEnchantment> there = find => { try { return find(); } catch (InvalidOperationException) when (gone != null) { return null; } };
            var magic = suit.EnchantmentGuid == null ? null : there(() =>
            {
                var own = Donor<BlueprintArmorEnchantment>(byId, suit.EnchantmentGuid);
                if (own.GetComponent<ArmorEnhancementBonus>()?.EnhancementValue != suit.Enhancement) throw new InvalidOperationException("the native enhancement " + suit.EnchantmentGuid + " is not +" + suit.Enhancement);
                return own;
            });
            var gift = suit.GiftGuid == null ? null : there(() => !suit.OwnGift ? Donor<BlueprintArmorEnchantment>(byId, suit.GiftGuid) : gone != null ? (graph.Gift?.ComponentsArray.Length > 0 ? graph.Gift : null) : graph.Gift = BuildGift(Donor<BlueprintBuff>(byId, suit.GiftGuid), host));
            return BuildItem(suit, type, new[] { magic, gift }.Where(one => one != null).ToArray(), Donor<BlueprintItemArmor>(byId, suit.NativeItemGuid), host);
        }

        // As the game's Scepter has it: an enchantment that lays the game's own lasting effect on whoever wears the item, and takes it off again with the item.
        private static BlueprintArmorEnchantment BuildGift(BlueprintBuff effect, CavalierBlueprintHost host)
        {
            var gift = host.Create<BlueprintArmorEnchantment>("KMC_BardingGiftFreedom");
            gift.AssetGuid = BardingBlueprintIds.Guid("Gift.Freedom");
            gift.ComponentsArray = new BlueprintComponent[0];
            if (effect != null)
            {
                var lays = host.Create<AddUnitFactEquipment>("$KMC_BardingGiftFreedom");
                lays.Blueprint = effect;
                gift.ComponentsArray = new BlueprintComponent[] { lays };
            }
            GiftName.SetValue(gift, host.Text(GiftNameKey));
            GiftDescription.SetValue(gift, host.Text(GiftNameKey + ".Text"));
            foreach (var none in new[] { GiftPrefix, GiftSuffix }) none.SetValue(gift, new LocalizedString());
            return gift;
        }

        internal static bool IsOwn(BlueprintItem item) => Origin(item, graph => true) != null;

        // The registered suit an item is, or was made from. A suit that was enchanted with Craft Magic Items is a copy of ours that names it, with the very armor type and the very
        // wearer rule this mod made. Something that has the name alone, or only looks like it, is none.
        internal static BlueprintItem Origin(BlueprintItem item) => Origin(item, graph => true);

        private static BlueprintItem Origin(BlueprintItem item, Func<BardingGraph, bool> among)
        {
            if (!(item is BlueprintItemArmor armor)) return null;
            foreach (var graph in Retained)
                foreach (var own in graph.Items.Values.Concat(graph.Held.Values))
                    if (ReferenceEquals(own, item) || BardingBlueprintIds.IsCopy(item.AssetGuid, own.AssetGuid) && ReferenceEquals(own.Type, armor.Type) &&
                        armor.ComponentsArray != null && armor.ComponentsArray.Contains(own.ComponentsArray[0])) return among(graph) ? own : null;
            return null;
        }

        // One of ours whose whole graph stands in the library the game uses now.
        internal static bool IsHeld(BlueprintItem item)
        {
            var active = ResourcesLibrary.LibraryObject?.BlueprintsByAssetId;
            return active != null && Origin(item, graph => Holds(graph, active)) != null;
        }

        internal static bool Holds(BardingGraph graph, IDictionary<string, BlueprintScriptableObject> byId) =>
            graph.All.All(blueprint => blueprint != null && byId.TryGetValue(blueprint.AssetGuid, out var held) && ReferenceEquals(held, blueprint));

        private static BlueprintArmorType BuildType(BardingSuit suit, BlueprintArmorType donor, CavalierBlueprintHost host)
        {
            var type = Copy(donor, host.Create<BlueprintArmorType>("KMC_BardingType_" + suit.Kind));
            type.AssetGuid = BardingBlueprintIds.Guid("Type." + suit.Kind);
            type.ComponentsArray = new BlueprintComponent[0];
            foreach (var name in new[] { TypeName, TypeDefaultName }) name.SetValue(type, host.Text(TypeKey(suit)));
            foreach (var description in new[] { TypeDescription, TypeMagicDescription }) description.SetValue(type, host.Text(DescriptionKey(suit)));
            TypeBonus.SetValue(type, suit.ArmorBonus);
            TypePenalty.SetValue(type, suit.CheckPenalty);
            TypeHasLimit.SetValue(type, true);
            TypeLimit.SetValue(type, suit.MaxDexterity);
            TypeGroup.SetValue(type, (ArmorProficiencyGroup)suit.Group);
            TypeWeight.SetValue(type, suit.Weight);
            TypeEntity.SetValue(type, null);
            TypeEntities.SetValue(type, new KingmakerEquipmentEntity[0]);
            TypeEnchantments.SetValue(type, new BlueprintArmorEnchantment[0]);
            return type;
        }

        private static BlueprintItemArmor BuildItem(BardingSuit suit, BlueprintArmorType type, BlueprintEquipmentEnchantment[] magic, BlueprintItemArmor donor, CavalierBlueprintHost host)
        {
            var item = Copy(donor, host.Create<BlueprintItemArmor>("KMC_Barding_" + suit.Key));
            item.AssetGuid = BardingBlueprintIds.Guid(suit.Key);
            item.ComponentsArray = new BlueprintComponent[] { host.Create<BardingWearerRestriction>("$BardingWearerRestriction") };
            // Never part of the random loot the game fills containers with.
            item.TrashLootTypes = new Kingmaker.Enums.TrashLootType[0];
            ItemType.SetValue(item, type);
            foreach (var name in new[] { ItemName, ItemUnidentifiedName }) name.SetValue(item, host.Text(NameKey(suit)));
            foreach (var description in new[] { ItemDescription, ItemUnidentifiedDescription }) description.SetValue(item, host.Text(DescriptionKey(suit)));
            ItemFlavor.SetValue(item, new LocalizedString());
            // Its own picture; without it (a lost resource, the detached tests) the suit keeps that of its kind.
            if (suit.Picture != null && host.OwnPicture != null)
            {
                var picture = host.OwnPicture("KingmakerMountedCombat.Assets.Barding" + suit.Picture + ".png");
                if (picture != null) ItemIcon.SetValue(item, picture);
            }
            ItemCost.SetValue(item, suit.Cost);
            ItemWeight.SetValue(item, suit.Weight);
            ItemEntity.SetValue(item, null);
            ItemEntities.SetValue(item, new KingmakerEquipmentEntity[0]);
            ItemEnchantments.SetValue(item, magic);
            ItemEnchantmentsCollected.SetValue(item, false);
            ItemCachedEnchantments.SetValue(item, null);
            return item;
        }

        // Everything the game's own classes declare below the common blueprint base, so a field nobody thought of has the native value.
        private static T Copy<T>(T donor, T target) where T : BlueprintScriptableObject
        {
            for (var type = typeof(T); type != typeof(BlueprintScriptableObject); type = type.BaseType)
                foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)) field.SetValue(target, field.GetValue(donor));
            return target;
        }

        private static T Donor<T>(IDictionary<string, BlueprintScriptableObject> byId, string guid) where T : BlueprintScriptableObject
        {
            if (byId.TryGetValue(guid, out var value) && !ReferenceEquals(value, null) && value.GetType() == typeof(T) && value.AssetGuid == guid) return (T)value;
            throw new InvalidOperationException("the native " + typeof(T).Name + " " + guid + " is missing, or another thing stands there");
        }

        private static FieldInfo Field(Type type, string name, int token, Type fieldType)
        {
            var field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null || field.MetadataToken != token || field.FieldType != fieldType) throw new MissingFieldException(type.FullName, name + " exact token " + token.ToString("X8"));
            return field;
        }
    }
}
