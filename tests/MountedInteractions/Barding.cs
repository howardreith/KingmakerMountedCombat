using System;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.Localization;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Parts;
using LootData = Kingmaker.View.MapObjects.LootComponent.LootPersistentData;

// Barding in the game's own armor slot, decided by the game's own slot, item and stat code. The native armors lend their data only: here they
// are stand-ins with absurd numbers, so a number taken from one would show.
static class Barding
{
    private const string Leather = "14a227093a21b7f73c8b5fe05329c937", Breastplate = "290dad4a3d51c1b1b7a1226f6fccf2ad", FullPlate = "9ed54d2df18439da00c29efdca719e9a", RidingDog = "Riding Dog";

    private const System.Reflection.BindingFlags Static = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
    private static readonly string[] Magic = { "a9ea95c5e02f9b7468447bc1010fe152", "758b77a97640fd747abf149f5bf538d0", "9448d3026111d6d49b31fc85e7f3745a" };
    private const string Studded = "1a933910cf6030989a79e3e27a467754", Oleg = "f720440559fc00949900bfa1575196ac", Smith = "7de959347266092448d8a72089ef9778", Wares = "0123456789abcdef0123456789abcde1";

    private const string Shadow = "d64d7aa52626bc24da3906dce17dbc7d", Courage = "b278f7e92319eb74389cbb801480a45d", Warmth = "71aaf33acc890ea4283d8868afbe56df";
    private static readonly string[] Named = { "9f02805c56462ebf2ee3a783439e6c66", "9b5900e0cc020332de6430ac46ee0509", "df4f8d2cd280e075d5b3c6e307d66731" };

    private sealed class Stable
    {
        public readonly GameWorld World = new GameWorld(Table.ModPath);
        public readonly BlueprintArmorType[] NativeTypes;

        public Stable()
        {
            // Closed until a test opens it: an ordinary game offers the suits by itself.
            Orders.Assembly.GetType("KingmakerMountedCombat.Integration.BardingOffer").GetProperty("Open", Static).SetValue(null, false);
            NativeTypes = new[] { Native("c850ba40ed3a61b489b438a5ffa71de9", "9f76e9a3353e914479c5ddb4b4a82fb4"), Native("d326c3c61a84c6f40977c84fab41503d", "9809987cc12d94545a64ff20e6fdb216"),
                Native("afd9065539b3ac5499eddca923654c4b", "559b0b6f194656c428c403a000ceee78"), Native("aae2cb63162d6334b9a9150398124d46", "afbe88d27a0eb544583e00fa78ffb2c7"),
                Native("7467b0ab8641d8f43af7fc46f2108a1a", "c65f6fc979d5556489b20e478189cbdd") };
            for (var bonus = 1; bonus <= 3; bonus++) { var parts = Enhancement(bonus).ComponentsArray; World.Blueprint<Kingmaker.Blueprints.Items.Ecnchantments.BlueprintArmorEnchantment>(Magic[bonus - 1], e => e.ComponentsArray = parts); }
            // What the three named suits have of the game's own: a bonus on the wearer itself, and two that come as a feature.
            Gift<Kingmaker.Designers.Mechanics.EquipmentEnchants.AddStatBonusEquipment>(Shadow, part => { part.Descriptor = Kingmaker.Enums.ModifierDescriptor.Competence; part.Stat = StatType.SkillStealth; part.Value = 5; });
            foreach (var pair in new[] { new[] { "35c2191e8fb0e1749b79fdb5a4b5e5ed", Courage }, new[] { "c872314ecfab32949ad2e0eebd834919", Warmth } })
            {
                var feature = World.Blueprint<Kingmaker.Blueprints.Classes.BlueprintFeature>(pair[1], f => { f.name = "Gift " + pair[1]; f.Ranks = 10; });
                Gift<Kingmaker.Designers.Mechanics.EquipmentEnchants.AddUnitFeatureEquipment>(pair[0], part => part.Feature = feature);
            }
            // The game keeps the places the party left as files; here it left none.
            typeof(Game).Assembly.GetType("Kingmaker.EntitySystem.Persistence.AreaDataStash").GetField("s_Folder", Static).SetValue(null, System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kmc-no-places"));
            // As in the game: the mod's own feat is in the library before the suits.
            World.Blueprint<Kingmaker.Blueprints.Classes.BlueprintFeature>("9f3393cb3f9c5c7504be719aab878698", feat => feat.name = "KMC_BardingTraining");
            // The registration waits for the texts; the other services of the mod need far more of the library and are not asked.
            LocalizationManager.CurrentPack = new LocalizationPack { Strings = new System.Collections.Generic.Dictionary<string, string>() };
            Root.Get("barding").Call("Update");
            Check(Root.Get("barding").Get("Graph") != null, "the suits are registered");
        }

        public object Root => Engine.Field(Mod.GetType("KingmakerMountedCombat.Main"), "root").GetValue(null);
        private static System.Reflection.Assembly Mod => AppDomain.CurrentDomain.GetAssemblies().Last(assembly => assembly.GetName().Name == "KingmakerMountedCombat");

        private void Gift<T>(string guid, Action<T> fill) where T : BlueprintComponent
        {
            var part = UnityEngine.ScriptableObject.CreateInstance<T>(); part.name = "$Gift"; fill(part);
            World.Blueprint<Kingmaker.Blueprints.Items.Ecnchantments.BlueprintArmorEnchantment>(guid, e => e.ComponentsArray = new BlueprintComponent[] { part });
        }

        private BlueprintArmorType Native(string typeGuid, string itemGuid)
        {
            var type = World.Blueprint<BlueprintArmorType>(typeGuid, t => t.Set("m_ArmorBonus", 77).Set("m_ArmorChecksPenalty", -77).Set("m_ProficiencyGroup", ArmorProficiencyGroup.TowerShield)
                .Set("m_VisualParameters", new ArmorVisualParameters()).Set("m_Weight", 777f));
            World.Blueprint<BlueprintItemArmor>(itemGuid, i => i.Set("m_Type", type).Set("m_VisualParameters", new ArmorVisualParameters()).Set("m_Enchantments", new Kingmaker.Blueprints.Items.Ecnchantments.BlueprintEquipmentEnchantment[0]).Set("m_Cost", 7777));
            return type;
        }

        public UnitEntityData Owner(string name)
        {
            var owner = World.Person(name, 0, 0, true);
            World.Join(owner);
            return owner;
        }

        public UnitEntityData Pet(UnitEntityData owner, string blueprint, params ArmorProficiencyGroup[] training)
        {
            var pet = World.Animal("pet of " + owner.UniqueId, 1, 0, blueprint);
            pet.Descriptor.SetMaster(owner);
            // The party's animals travel with it: the game's row of portraits asks for them there.
            if (!GameWorld.Game.Player.CrossSceneState.AllEntityData.Contains(pet)) GameWorld.Game.Player.CrossSceneState.AddEntityData(pet);
            GameWorld.Game.Player.InvalidateCharacterLists();
            foreach (var group in training) pet.Descriptor.Proficiencies.Add(group);
            return pet;
        }

        // One bought suit in the party's inventory.
        public ItemEntityArmor Suit(string guid) => (ItemEntityArmor)GameWorld.Game.Player.Inventory.Add(ResourcesLibrary.TryGetBlueprint<BlueprintItemArmor>(guid));
        public int Suits => GameWorld.Game.Player.Inventory.Items.Count(item => item is ItemEntityArmor);
        public string[] Guarded => ((System.Collections.Generic.IEnumerable<string>)Mod.GetType("KingmakerMountedCombat.Integration.MountedRemovalPreparation").Call("BardingReferences", GameWorld.Game)).ToArray();
    }

    private static void Check(bool value, string what) { if (!value) throw new CheckFailed(what); }
    private static void Same(int wanted, int found, string what) => Check(wanted == found, what + ": wanted " + wanted + ", found " + found);
    // The mod's own order, which has to agree with what the game's slot answers; and what a double click in the game's inventory would do.
    private static Type Orders => AppDomain.CurrentDomain.GetAssemblies().Last(assembly => assembly.GetName().Name == "KingmakerMountedCombat").GetType("KingmakerMountedCombat.Integration.BardingEquipment");
    private static bool PutOn(UnitEntityData unit, ItemEntity item)
    {
        var may = unit.Body.Armor.CanInsertItem(item);
        var refusal = (string)Orders.Call("PutOn", unit, item, unit.Body.Armor.MaybeArmor);
        Check(may == (refusal == null), "the mod's answer is the game's: " + (refusal ?? "put on") + ", the game says " + may);
        return may;
    }
    private static bool TakeOff(UnitEntityData unit) => (string)Orders.Call("TakeOff", unit, unit.Body.Armor.MaybeArmor) == null;
    private static int[] Numbers(UnitEntityData unit) => new[] { unit.Stats.AC.ModifiedValue, unit.Stats.Speed.ModifiedValue, unit.Stats.SkillMobility.ModifiedValue, unit.Stats.SkillAthletics.ModifiedValue, unit.Stats.SkillStealth.ModifiedValue };
    private static string Wearer(UnitEntityData unit) => (string)Orders.Assembly.GetType("KingmakerMountedCombat.Integration.BardingWearerRestriction").Call("Refusal", unit);
    // As the game leaves a companion behind (Player.RemoveCompanion): no longer one of the travelling party, but still the player's, and so is its animal.
    private static void Reserve(UnitEntityData owner)
    {
        var player = GameWorld.Game.Player;
        if (!player.CrossSceneState.AllEntityData.Contains(owner)) player.CrossSceneState.AddEntityData(owner);
        player.PartyCharacters.RemoveAll(reference => reference.Value == owner); player.RemoteCompanions.Add(owner); player.InvalidateCharacterLists();
        var pet = owner.Descriptor.Pet;
        Check(player.AllCharacters.Contains(owner) && ReferenceEquals(pet.Descriptor.Master.Value, owner) && Wearer(pet) == null, "the two are still the player's and belong together");
        var row = Kingmaker.UI.Common.UIUtility.GetGroup(false, true);
        Check(!row.Contains(owner), "their owner is not in the row of portraits");
    }
    private static string Animal(string kind) => Table.Mounts[kind][0];

    [Scenario("A trained companion puts on a leather suit and takes the same one off again", "Horse", "Mammoth", "Bear", "Boar", "Dog", "Wolf", "Ekundayo's Wolf", "Elk", "Smilodon", "Leopard", "Monitor Lizard", RidingDog)]
    static void Leathers(string kind)
    {
        var stable = new Stable();
        var pet = stable.Pet(stable.Owner("Rider"), kind == RidingDog ? "b7a14f25d3c94e0d8e6f1a2c5d90e431" : Animal(kind), ArmorProficiencyGroup.Light);
        var before = Numbers(pet);
        var suit = stable.Suit(Leather);
        Check(suit.Blueprint.EquipmentEntity == null && suit.Blueprint.Cost == 40 && !suit.IsStackable, "a suit has no humanoid model, its own price, and never merges with another");
        Check(PutOn(pet, suit), "the suit goes on");
        Check(pet.Body.Armor.MaybeArmor == suit && suit.Wielder == pet.Descriptor && stable.Suits == 1, "one suit, worn");
        var worn = Numbers(pet);
        Same(before[0] + 2, worn[0], "armor class");
        for (var index = 1; index < before.Length; index++) Same(before[index], worn[index], "leather costs nothing else, number " + index);
        Check(TakeOff(pet), "it comes off");
        Check(!pet.Body.Armor.HasArmor && suit.HoldingSlot == null && suit.Collection == GameWorld.Game.Player.Inventory && stable.Suits == 1, "the same suit is back in the inventory");
        Check(Numbers(pet).SequenceEqual(before), "nothing of it stays behind");
    }

    [Scenario("Heavier barding is refused without its training and has its full numbers with it", "Breastplate", "Full Plate")]
    static void Trained(string which)
    {
        bool heavy = which == "Full Plate"; int more = heavy ? 7 : 4, check = heavy ? 6 : 4;
        var stable = new Stable();
        var pet = stable.Pet(stable.Owner("Rider"), Animal("Horse"), ArmorProficiencyGroup.Light);
        ItemEntityArmor leather = stable.Suit(Leather), plate = stable.Suit(heavy ? FullPlate : Breastplate);
        pet.Stats.Dexterity.BaseValue = 12;
        if (heavy) pet.Descriptor.Proficiencies.Add(ArmorProficiencyGroup.Medium);
        Check(PutOn(pet, leather), "leather goes on");
        var before = Numbers(pet);
        Check(!PutOn(pet, plate), "the heavier suit is refused");
        Check(pet.Body.Armor.MaybeArmor == leather && plate.HoldingSlot == null && stable.Suits == 2 && Numbers(pet).SequenceEqual(before), "the refusal changes nothing");
        pet.Descriptor.Proficiencies.Add(heavy ? ArmorProficiencyGroup.Heavy : ArmorProficiencyGroup.Medium);
        Check(PutOn(pet, plate), "trained, it goes on over the other");
        Check(pet.Body.Armor.MaybeArmor == plate && leather.HoldingSlot == null && leather.Collection == GameWorld.Game.Player.Inventory && stable.Suits == 2, "the other is back in the inventory");
        var worn = Numbers(pet);
        Same(before[0] + more, worn[0], "armor class");
        Same(before[1] - Slowed(before[1]), worn[1], "speed");
        for (var index = 2; index < before.Length; index++) Same(before[index] - check, worn[index], "check penalty, number " + index);
    }

    // By the tabletop table: 30 feet to 20, 40 to 30, 50 to 35, 60 to 40.
    private static int Slowed(int speed) => speed >= 60 ? 20 : speed >= 50 ? 15 : speed >= 30 ? 10 : 5;
    private static Type NumbersOf => Orders.Assembly.GetType("KingmakerMountedCombat.Integration.BardingNumbers");

    private static Kingmaker.Blueprints.Items.Ecnchantments.BlueprintArmorEnchantment Enhancement(int bonus)
    {
        var better = UnityEngine.ScriptableObject.CreateInstance<Kingmaker.Blueprints.Items.Ecnchantments.ArmorEnhancementBonus>(); better.EnhancementValue = bonus; better.name = "$Enhancement";
        var eases = UnityEngine.ScriptableObject.CreateInstance<Kingmaker.Designers.Mechanics.Facts.AdvanceArmorStats>(); eases.ArmorCheckPenaltyShift = 1; eases.name = "$Eases";
        var made = UnityEngine.ScriptableObject.CreateInstance<Kingmaker.Blueprints.Items.Ecnchantments.BlueprintArmorEnchantment>(); made.ComponentsArray = new BlueprintComponent[] { better, eases };
        return made;
    }

    [Scenario("The list foretells what a suit does, whatever else counts", "nothing else", "slow", "fast", "agile", "clumsy", "mage armor", "greater mage armor", "barkskin", "haste", "loaded", "marked", "in leather", "immune", "in plate", "agile in plate", "weak", "agile and weak", "weak in leather", "agile and weak in plate", "in magic")]
    static void Foretold(string how)
    {
        var stable = new Stable();
        var pet = stable.Pet(stable.Owner("Rider"), Animal("Horse"), ArmorProficiencyGroup.Light, ArmorProficiencyGroup.Medium, ArmorProficiencyGroup.Heavy);
        ItemEntityArmor leather = stable.Suit(Leather), plate = stable.Suit(how.EndsWith("in plate") ? FullPlate : how == "in magic" ? "b13fcc277e2441a5ffb36d003bf9ea1b" : Breastplate);
        var stats = pet.Descriptor.Stats;
        pet.Stats.Speed.BaseValue = how == "slow" ? 20 : how == "fast" ? 60 : 50;
        pet.Stats.Dexterity.BaseValue = how.StartsWith("agile") ? 24 : how == "clumsy" ? 6 : 14;
        if (how == "mage armor") stats.AC.AddModifier(4, (Kingmaker.Blueprints.GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.Armor);
        if (how == "greater mage armor") stats.AC.AddModifier(8, (Kingmaker.Blueprints.GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.Armor);
        if (how == "barkskin") stats.AC.AddModifier(3, (Kingmaker.Blueprints.GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.NaturalArmorEnhancement);
        if (how == "haste") { stats.Speed.AddModifier(30, (Kingmaker.Blueprints.GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.Enhancement); stats.AC.AddModifier(1, (Kingmaker.Blueprints.GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.Dodge); }
        if (how == "loaded") pet.Descriptor.Ensure<UnitPartEncumbrance>().Init(Kingmaker.UnitLogic.Encumbrance.Heavy);
        // What the game's own look at every load does on each frame, also behind the open inventory.
        // The others carry any suit lightly, so that only what they are named for counts.
        pet.Stats.Strength.BaseValue = how.Contains("weak") ? 7 : 24;
        Action loads = () => { var load = Kingmaker.UnitLogic.EncumbranceHelper.GetEncumbrance(pet.Descriptor); pet.Descriptor.Encumbrance = load; if (load == Kingmaker.UnitLogic.Encumbrance.Light) pet.Descriptor.Remove<UnitPartEncumbrance>(); else pet.Descriptor.Ensure<UnitPartEncumbrance>().Init(load); };
        if (how.Contains("weak")) loads();
        if (how == "marked") plate.AddEnchantment(Enhancement(2), new Kingmaker.UnitLogic.Mechanics.MechanicsContext(null, pet.Descriptor, plate.Blueprint));
        if (how == "immune") pet.Descriptor.State.Features.ImmuneToArmorSpeedPenalty.Retain();
        if (how.EndsWith("in leather")) { Check(PutOn(pet, leather), "leather goes on"); if (how.Contains("weak")) loads(); }
        var before = Numbers(pet);
        foreach (var suit in new[] { plate, leather })
        {
            if (pet.Body.Armor.MaybeArmor == suit) continue;
            var was = Numbers(pet); var change = NumbersOf.Call("Compare", pet, suit);
            Check(change != null, "the change can be told");
            Same(was[0], (int)change.Get("ArmorClass"), "armor class now"); Same(was[1], (int)change.Get("Speed"), "speed now");
            Check(Numbers(pet).SequenceEqual(was), "looking changes nothing");
            Check(PutOn(pet, suit), "the suit goes on"); if (how.Contains("weak")) loads();
            var worn = Numbers(pet);
            Same(worn[0], (int)change.Get("NewArmorClass"), "the foretold armor class"); Same(worn[1], (int)change.Get("NewSpeed"), "the foretold speed"); Same(0, (int)change.Get("Attack"), "the attack of a trained animal");
            var bare = pet.Stats.Speed.BaseValue;
            if (suit == plate && how != "haste") Same(how == "immune" ? bare : bare - Slowed(bare), worn[1], "speed in the breastplate");
        }
        for (var again = 0; again < 3; again++) pet.Body.Armor.MaybeArmor.RecalculateStats();
        Check(PutOn(pet, plate) || pet.Body.Armor.MaybeArmor == plate, "the breastplate again");
        var last = Numbers(pet); for (var again = 0; again < 3; again++) plate.RecalculateStats();
        Check(Numbers(pet).SequenceEqual(last), "counting again counts nothing twice"); Once(pet, plate);
        Check(TakeOff(pet), "it comes off");
        if (how.EndsWith("in leather")) Check(PutOn(pet, leather), "back into the leather");
        if (how.Contains("weak")) loads();
        Check(Numbers(pet).SequenceEqual(before), "nothing of it stays behind");
    }

    [Scenario("The question before an exchange is known to the test host for what it is", "no gift", "one that goes", "one that comes", "one for another")]
    static void Asked(string how)
    {
        var stable = new Stable(); var pet = stable.Pet(stable.Owner("Rider"), Animal("Horse"), ArmorProficiencyGroup.Light, ArmorProficiencyGroup.Medium, ArmorProficiencyGroup.Heavy);
        const string stag = "9f02805c56462ebf2ee3a783439e6c66", cart = "9b5900e0cc020332de6430ac46ee0509";
        ItemEntityArmor old = stable.Suit(how == "one that goes" || how == "one for another" ? stag : Leather), suit = stable.Suit(how == "one that comes" || how == "one for another" ? cart : Breastplate);
        Check(PutOn(pet, old), "the first suit goes on");
        var asked = (string)Orders.Assembly.GetType("KingmakerMountedCombat.Integration.BardingInventoryPanel").Call("Question", pet, suit, old);
        Check(asked.Contains("Armor Class ") && asked.Contains("Stealth +5") == (old.Blueprint.AssetGuid == stag) && asked.Contains("saves against fear") == (suit.Blueprint.AssetGuid == cart), "what it says: " + asked);
        var host = Orders.Assembly.GetType("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost");
        string plain = "Put " + suit.Name + " on " + pet.CharacterName + " instead of " + old.Name + "? " + old.Name + " goes back to your inventory.", boxed = "<size=140%>" + asked[0] + "</size>" + asked.Substring(1);
        var bare = (string)host.Call("BardingBareQuestion", boxed); Check(bare == plain, "known by the host: " + bare);
        // Another sentence in the same box is another question.
        Check((string)host.Call("BardingBareQuestion", boxed + " Sell it?") != plain && (string)host.Call("BardingBareQuestion", boxed.Replace("goes back", "never goes back")) != plain, "another question");
    }

    // Each number the suit changes, changed by one modifier of its own, and none when it is off.
    private static ModifiableValue.Modifier[] Gives(UnitEntityData unit, ItemEntity suit, ModifiableValue stat) => stat.Modifiers.Where(modifier => ReferenceEquals(modifier.ItemSource, suit)).ToArray();
    private static void Once(UnitEntityData unit, ItemEntityArmor suit)
    {
        var on = ReferenceEquals(unit.Body.Armor.MaybeArmor, suit); var check = suit.Blueprint.ArmorChecksPenalty < 0;
        foreach (var stat in new ModifiableValue[] { unit.Stats.AC, unit.Stats.SkillMobility, unit.Stats.SkillAthletics, unit.Stats.SkillStealth }) Check(Gives(unit, suit, stat).Length <= (on && (check || stat == unit.Stats.AC) ? 1 : 0), "the suit counts once in " + stat.Type);
        Check(Gives(unit, suit, unit.Stats.Speed).Length <= (on ? 1 : 0), "the suit counts once in the speed");
    }

    [Scenario("The one speed penalty of a suit is the right one and goes with it", "taken off while it is set", "counted again while it is set", "beside another armor's penalty", "beside a load", "another own speed", "another own speed for a while", "another own speed under haste", "another own speed beside another item's penalty", "a look left out beside another item's penalty", "nearly no speed for a while", "another own speed, taken back at once", "another own speed while nobody looked")]
    static void Slows(string how)
    {
        var stable = new Stable(); var pet = stable.Pet(stable.Owner("Rider"), Animal("Horse"), ArmorProficiencyGroup.Light, ArmorProficiencyGroup.Medium, ArmorProficiencyGroup.Heavy);
        var suit = stable.Suit(Breastplate); var speed = pet.Stats.Speed; speed.BaseValue = 50; pet.Stats.Strength.BaseValue = 24;
        var naked = Numbers(pet);
        if (how.EndsWith("while it is set"))
        {
            // The game tells everybody of the new speed while the mod is still at it. At that very moment somebody else takes the suit off, or has it counted again.
            var heard = 0; Action<ModifiableValue, int> meddle = null;
            meddle = (stat, was) => { if (stat.ModifiedValue != 35 || heard++ != 0) return; if (how.StartsWith("taken")) Check(pet.Body.Armor.RemoveItem(), "it comes off"); else suit.RecalculateStats(); };
            speed.OnChanged += meddle; try { Orders.Call("PutOn", pet, suit, null); } finally { speed.OnChanged -= meddle; }
            Check(heard > 0, "somebody heard of it");
            if (how.StartsWith("taken")) { Check(!pet.Body.Armor.HasArmor && suit.HoldingSlot == null, "the suit is off"); Once(pet, suit); Check(Numbers(pet).SequenceEqual(naked), "and nothing of it stays"); return; }
            Same(35, speed.ModifiedValue, "speed"); Once(pet, suit);
        }
        else
        {
            // Not ten feet: the game takes two that are alike and have no source for one and the same.
            var other = how == "beside another armor's penalty" ? speed.AddModifier(-5, (Kingmaker.Blueprints.GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.Armor) : how == "beside a load" ? speed.AddModifier(-10, (Kingmaker.Blueprints.GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.Encumbrance) : null;
            if (how.EndsWith("haste")) speed.AddModifier(30, (Kingmaker.Blueprints.GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.Enhancement);
            var fast = how.EndsWith("haste") ? 30 : 0; Check(PutOn(pet, suit), "the suit goes on"); Same(35 + fast, speed.ModifiedValue, "speed"); Once(pet, suit);
            if (other != null) { Check(other.ModValue == (how == "beside a load" ? -10 : -5) && ReferenceEquals(other.AppliedTo, speed), "the other penalty is untouched"); Check(TakeOff(pet), "it comes off"); Same(50 + other.ModValue, speed.ModifiedValue, "the other penalty alone"); other.Remove(); }
            else
            {
                var open = true; var watch = Activator.CreateInstance(Orders.Assembly.GetType("KingmakerMountedCombat.Integration.BardingWatch"), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, new object[] { null, (Func<bool>)(() => open) }, null);
                Action<int> look = times => { for (var i = 0; i < times; i++) { watch.Call("Begin"); watch.Call("Look", pet); } };
                look(40);
                if (how.StartsWith("nearly")) { speed.BaseValue = 10; look(2); Same(10, speed.ModifiedValue, "speed of an animal that can hardly walk"); speed.BaseValue = 50; look(2); Same(35, speed.ModifiedValue, "speed when that is over"); Once(pet, suit); Check(TakeOff(pet), "it comes off"); Same(50, speed.ModifiedValue, "speed without it"); return; }
                if (how.EndsWith("taken back at once"))
                {
                    var heard = 0; Action<ModifiableValue, int> undo = (stat, was) => { if (stat.ModifiedValue == 40 && heard++ == 0) stat.BaseValue = 50; };
                    speed.BaseValue = 60; speed.OnChanged += undo; try { look(2); } finally { speed.OnChanged -= undo; }
                    Check(heard > 0, "somebody heard of it"); look(2); Same(35, speed.ModifiedValue, "speed by what the animal has in the end"); Once(pet, suit); Check(TakeOff(pet), "it comes off"); Same(50, speed.ModifiedValue, "speed without it"); return;
                }
                if (how.EndsWith("nobody looked")) { open = false; look(1); speed.BaseValue = 60; look(1); open = true; look(2); Same(40, speed.ModifiedValue, "speed once somebody looks again"); Once(pet, suit); Check(TakeOff(pet), "it comes off"); Same(60, speed.ModifiedValue, "speed without it"); return; }
                if (how.StartsWith("a look left out"))
                {
                    var foreign = speed.AddModifier(-10, (Kingmaker.Blueprints.GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.Armor); open = false; look(1); open = true; look(40);
                    Check(speed.Modifiers.Contains(foreign) && foreign.ModValue == -10, "the other item's penalty is still there"); Same(35, speed.ModifiedValue, "speed, by the larger of the two"); Once(pet, suit);
                    Check(TakeOff(pet), "it comes off"); Same(40, speed.ModifiedValue, "speed under the other item's penalty"); return;
                }
                if (how.EndsWith("item's penalty"))
                {
                    // As large as the game's own for this suit, and like it without a source: the game would take the two for one if it counted the suit again.
                    var foreign = speed.AddModifier(-10, (Kingmaker.Blueprints.GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.Armor); look(2); speed.BaseValue = 60; look(2);
                    Same(40, speed.ModifiedValue, "speed, by the larger of the two"); Check(speed.Modifiers.Contains(foreign) && foreign.ModValue == -10, "the other item's penalty is still there"); Once(pet, suit);
                    Check(TakeOff(pet), "it comes off"); Same(50, speed.ModifiedValue, "speed under the other item's penalty"); Once(pet, suit); return;
                }
                speed.BaseValue = 60; look(2); Same(40 + fast, speed.ModifiedValue, "speed of an animal that became faster"); Once(pet, suit);
                if (how.EndsWith("for a while")) { speed.BaseValue = 50; look(2); Same(35, speed.ModifiedValue, "speed when that is over"); Once(pet, suit); }
                Check(TakeOff(pet), "it comes off"); Same((how.EndsWith("for a while") ? 50 : 60) + fast, speed.ModifiedValue, "speed without it"); Once(pet, suit); return;
            }
        }
        if (pet.Body.Armor.HasArmor) Check(TakeOff(pet), "it comes off"); Once(pet, suit); Check(Numbers(pet).SequenceEqual(naked), "nothing of it stays behind");
    }

    [Scenario("An open list is out of date as soon as something counts that shows nothing now", "a spell under plate", "a spell that ends under plate", "a trait", "a load", "nothing")]
    static void Dated(string how)
    {
        var stable = new Stable(); var pet = stable.Pet(stable.Owner("Rider"), Animal("Horse"), ArmorProficiencyGroup.Light, ArmorProficiencyGroup.Medium, ArmorProficiencyGroup.Heavy);
        ItemEntityArmor plate = stable.Suit(FullPlate), leather = stable.Suit(Leather); pet.Stats.Strength.BaseValue = 24; pet.Stats.Dexterity.BaseValue = 24; Check(PutOn(pet, plate), "plate goes on");
        Func<int> stamp = () => (int)NumbersOf.Call("Stamp", pet); Func<int> loses = () => (int)NumbersOf.Call("Compare", pet, leather).Get("NewArmorClass"); Func<ModifiableValue.Modifier> spell = () => pet.Stats.AC.AddModifier(4, (Kingmaker.Blueprints.GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.Armor);
        var ends = how.Contains("ends") ? spell() : null; int was = stamp(), then = loses(); var sheet = Numbers(pet);
        Same(was, stamp(), "asked twice, the same answer");
        if (how == "a spell under plate") spell(); else if (ends != null) ends.Remove(); else if (how == "a load") pet.Descriptor.Encumbrance = Kingmaker.UnitLogic.Encumbrance.Medium;
        else if (how == "a trait") { var trait = UnityEngine.ScriptableObject.CreateInstance<Kingmaker.Blueprints.Classes.BlueprintFeature>(); trait.name = "KMC_TestTrait"; trait.ComponentsArray = new BlueprintComponent[0]; pet.Descriptor.Progression.Features.AddFeature(trait); }
        Check(Numbers(pet).SequenceEqual(sheet), "the sheet shows no difference"); Check(stamp() == was == (how == "nothing"), "the list is made again when it has to be");
        if (how.Contains("spell")) Same(ends == null ? 2 : -2, loses() - then, "what leather would be worth instead");
    }

    // Another mod's own trait: it eases the limits of what is worn, by the game's rule and not by the game's classes.
    private sealed class ForeignTrait : RuleInitiatorLogicComponent<Kingmaker.RuleSystem.Rules.RuleCalculateArmorCheckPenalty>
    {
        public override void OnEventAboutToTrigger(Kingmaker.RuleSystem.Rules.RuleCalculateArmorCheckPenalty rule) { }
        public override void OnEventDidTrigger(Kingmaker.RuleSystem.Rules.RuleCalculateArmorCheckPenalty rule) { }
    }

    [Scenario("What a suit does is not foretold where something waits for it", "a bonus for one kind of armor", "a pace for one kind of armor", "another mod's own trait", "something nobody can add up in the attack", "untrained")]
    static void Untold(string how)
    {
        var stable = new Stable(); var pet = stable.Pet(stable.Owner("Rider"), Animal("Horse"), ArmorProficiencyGroup.Light);
        ItemEntityArmor suit = stable.Suit(Breastplate), leather = stable.Suit(Leather); pet.Stats.Strength.BaseValue = 24;
        Check(NumbersOf.Call("Compare", pet, suit) != null, "before that it is foretold");
        if (how == "untrained")
        {
            // What Call of the Wild takes from an untrained wearer's attacks: the check penalty, once; leather has none.
            Same(-4, (int)NumbersOf.Call("Compare", pet, suit).Get("Attack"), "the attack in it"); Same(0, (int)NumbersOf.Call("Compare", pet, leather).Get("Attack"), "the attack in leather");
            pet.Descriptor.Proficiencies.Add(ArmorProficiencyGroup.Medium); Check(PutOn(pet, suit), "it goes on"); pet.Descriptor.Proficiencies.Remove(ArmorProficiencyGroup.Medium); suit.Call("AddModifier", pet.Stats.AdditionalAttackBonus, -4);
            Same(4, (int)NumbersOf.Call("Compare", pet, leather).Get("Attack"), "the attack in leather instead"); return;
        }
        if (how == "something nobody can add up in the attack") { typeof(ModifiableValue).GetProperty("ModifiedValue").GetSetMethod(true).Invoke(pet.Stats.AdditionalAttackBonus, new object[] { 7 }); Check(NumbersOf.Call("Compare", pet, suit) == null, "it says that it cannot tell"); return; }
        var part = how == "another mod's own trait" ? (BlueprintComponent)UnityEngine.ScriptableObject.CreateInstance<ForeignTrait>() : how == "a bonus for one kind of armor" ? UnityEngine.ScriptableObject.CreateInstance<Kingmaker.Designers.Mechanics.Buffs.ArmorFocus>() : (BlueprintComponent)UnityEngine.ScriptableObject.CreateInstance<Kingmaker.Designers.Mechanics.Buffs.SpeedBonusInArmorCategory>();
        part.name = "$Waits"; var trait = UnityEngine.ScriptableObject.CreateInstance<Kingmaker.Blueprints.Classes.BlueprintFeature>(); trait.name = "KMC_TestTrait"; trait.ComponentsArray = new[] { part };
        pet.Descriptor.Progression.Features.AddFeature(trait); Check(NumbersOf.Call("Compare", pet, suit) == null && NumbersOf.Call("Compare", pet, leather) == null, "it says that it cannot tell");
    }

    [Scenario("A suit that is on follows what its wearer can wear", "learns beside another mod", "forgets beside another mod", "forgets", "forgets for a moment", "forgets in a fight", "forgets while the game saves", "forgets while switched off",
        "forgets in another shape", "armor of the game's own", "wears nothing", "goes away untrained beside another mod", "forgets while its count fails beside another mod", "learns while its count fails beside another mod", "kept by nobody beside another mod", "a listener takes it off beside another mod", "a listener takes it off for its speed beside another mod", "a listener puts on leather beside another mod", "a listener takes it off for its limit beside another mod", "a listener puts on leather at once beside another mod", "worn by another animal by now beside another mod", "a listener fails before its penalty is noted beside another mod", "a listener fails before its penalty is noted, taken off beside another mod", "a listener fails before its armor bonus is noted beside another mod", "a listener fails before its armor bonus is noted, taken off beside another mod", "a listener fails before its speed is noted beside another mod", "a listener fails before its speed is noted, taken off beside another mod", "a listener fails before its limit is noted beside another mod", "a listener fails before its limit is noted, taken off beside another mod", "forgets for a moment beside another item's penalty", "forgets on another side", "forgets on another side with a locked slot", "taken off after a lock on another side", "kept after a lock on another side", "kept after a lock and a moment on another side", "exchanged after a lock on another side", "exchanged while somebody locks the slot after another side", "the gate was closed meanwhile beside another mod", "the question fails", "gone for long")]
    static void CountedAgain(string what)
    {
        var stable = new Stable();
        var pet = stable.Pet(stable.Owner("Rider"), Animal("Horse"), ArmorProficiencyGroup.Medium, ArmorProficiencyGroup.TowerShield);
        int attack = pet.Stats.AdditionalAttackBonus.ModifiedValue; var naked = Numbers(pet);
        var suit = what == "armor of the game's own" ? stable.Suit("9f76e9a3353e914479c5ddb4b4a82fb4") : stable.Suit(Breastplate); var group = suit.Blueprint.ProficiencyGroup;
        if (what != "wears nothing") Check(pet.Body.Armor.CanInsertItem(suit), "it may go on");
        if (what != "wears nothing") pet.Body.Armor.InsertItem(suit);
        var worn = Numbers(pet); var trained = pet.Descriptor.Proficiencies; bool beside = what.EndsWith("beside another mod"), foreigner = what.EndsWith("another item's penalty"), open = true, broken = false, listened = what.StartsWith("a listener fails"), inParty = true; var counts = 0;
        var type = Orders.Assembly.GetType("KingmakerMountedCombat.Integration.BardingWatch"); const System.Reflection.BindingFlags own = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
        System.Reflection.FieldInfo mayWear = type.GetField("MayWear", own), recount = type.GetField("Recount", own); object savedMay = mayWear.GetValue(null), savedCount = recount.GetValue(null);
        // As Call of the Wild has it: an untrained animal may wear armor, and a modifier of the armor's own hinders it, made when the armor is counted.
        if (beside) mayWear.SetValue(null, new Func<ItemEntityArmor, UnitDescriptor, bool>((armor, wearer) => true));
        recount.SetValue(null, new Action<ItemEntityArmor>(armor =>
        {
            counts++; armor.RecalculateStats(); if (broken && !listened) throw new InvalidOperationException("the other mod's count"); if (beside && inParty && !trained.Contains(group)) armor.Call("AddModifier", pet.Stats.AdditionalAttackBonus, -4);
        }));
        Action<ItemEntityArmor> recountNow = armor => ((Action<ItemEntityArmor>)recount.GetValue(null))(armor);
        var watch = Activator.CreateInstance(type, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, new object[] { null, (Func<bool>)(() => open) }, null);
        Action<int> look = times => { for (var i = 0; i < times; i++) { watch.Call("Begin"); try { watch.Call("Look", pet); } catch (Exception thrown) when (broken) { Check(thrown.ToString().Contains("the other mod's count"), "that very fault: " + thrown); } } };
        try
        {
            if (what.StartsWith("learns") || what == "goes away untrained beside another mod" || what.StartsWith("the gate")) trained.Remove(group);
            var untrained = what.StartsWith("learns") || what == "goes away untrained beside another mod" || what.StartsWith("the gate");
            look(100); Same(untrained ? 1 : 0, counts, "counted when it is first seen, only where a penalty is missing");
            Same(untrained ? attack - 4 : attack, pet.Stats.AdditionalAttackBonus.ModifiedValue, "attack before");
            if (what == "the gate was closed meanwhile beside another mod")
            {
                // The training stays gone, and while nothing may be written somebody counts the armor by the rule for whoever is not in the party.
                open = false; look(1); inParty = false; recountNow(suit); inParty = true; look(10); Same(2, counts, "not counted while the gate is closed");
                open = true; look(50); Same(attack - 4, pet.Stats.AdditionalAttackBonus.ModifiedValue, "the penalty is there again"); Same(3, counts, "counted once more"); return;
            }
            if (what == "the question fails")
            {
                var asked = 0; mayWear.SetValue(null, new Func<ItemEntityArmor, UnitDescriptor, bool>((armor, wearer) => { asked++; throw new InvalidOperationException("the other mod's count"); }));
                broken = true; trained.Remove(group); recount.SetValue(null, new Action<ItemEntityArmor>(armor => { counts++; armor.RecalculateStats(); }));
                look(10); Same(1, asked, "a question that fails is not asked on every update"); Check(ReferenceEquals(pet.Body.Armor.MaybeArmor, suit), "it stays on");
                mayWear.SetValue(null, savedMay); broken = false; look(100); Check(pet.Body.Armor.MaybeArmor == null && ReferenceEquals(suit.Collection, GameWorld.Game.Player.Inventory), "answered again, it comes off"); return;
            }
            if (what == "gone for long")
            {
                Func<int> kept = () => ((System.Collections.IDictionary)watch.Get("seen")).Count; Same(1, kept(), "known");
                for (var i = 0; i < 100; i++) watch.Call("Begin"); Same(0, kept(), "forgotten, and its armor with it"); look(5); Same(0, counts, "back, there is nothing to count"); return;
            }
            if (what == "goes away untrained beside another mod")
            {
                // Its owner is detached: nobody looks, and a save counts the armor by the other mod's rule for whoever is not in the party.
                inParty = false; watch.Call("Begin"); recountNow(suit); Same(attack, pet.Stats.AdditionalAttackBonus.ModifiedValue, "away, the other mod takes nothing");
                inParty = true; look(1); Same(attack - 4, pet.Stats.AdditionalAttackBonus.ModifiedValue, "back with its owner, the penalty is there again"); look(50); Same(3, counts, "counted once more, not on every update"); return;
            }
            if (what == "forgets while its count fails beside another mod")
            {
                broken = true; trained.Remove(group); look(10); Same(1, counts, "a count that fails is not tried on every update"); broken = false; look(100);
                Same(attack - 4, pet.Stats.AdditionalAttackBonus.ModifiedValue, "counted again after the fault"); Same(2, counts, "once"); return;
            }
            if (what.StartsWith("learns while"))
            {
                // Somebody who hears of the lost penalty fails, when the suit's other numbers are already gone.
                Action<ModifiableValue, int> fails = (stat, was) => { throw new InvalidOperationException("the other mod's count"); };
                broken = true; trained.Add(group); pet.Stats.AdditionalAttackBonus.OnChanged += fails; try { look(10); } finally { pet.Stats.AdditionalAttackBonus.OnChanged -= fails; }
                broken = false; look(100); Check(Numbers(pet).SequenceEqual(worn), "counted again after the fault, whole"); Same(3, counts, "once when first seen, once in vain, once more"); return;
            }
            if (listened)
            {
                // The game tells everybody of a number before the armor has noted down where it comes from. (The bonus goes and comes back; the limit on Dexterity makes the armor class fall for the second time.)
                var falls = 0; ModifiableValue heard = what.Contains("bonus") || what.Contains("limit") ? pet.Stats.AC : what.Contains("speed") ? pet.Stats.Speed : pet.Stats.AdditionalAttackBonus;
                if (what.Contains("limit")) { Check(TakeOff(pet), "off for a moment"); pet.Stats.Dexterity.BaseValue = 30; naked = Numbers(pet); pet.Body.Armor.InsertItem(suit); worn = Numbers(pet); look(1); }
                Action<ModifiableValue, int> fails = (stat, was) =>
                {
                    var fell = stat.ModifiedValue < was; if (fell) falls++;
                    if (what.Contains("bonus") ? !fell : falls == (what.Contains("limit") ? 2 : 1)) throw new InvalidOperationException("the other mod's count");
                };
                broken = true; trained.Remove(group); heard.OnChanged += fails; try { look(10); } finally { heard.OnChanged -= fails; }
                broken = false; Same(1, counts, "counted in vain"); trained.Add(group);
                if (what.Contains("taken off")) { Check(TakeOff(pet), "it comes off"); look(100); Check(Numbers(pet).SequenceEqual(naked), "nothing of it is left"); Same(1, counts, "nothing to count"); }
                else { look(100); Check(Numbers(pet).SequenceEqual(worn), "counted again after the fault, whole"); Same(2, counts, "once in vain, once more"); }
                Same(attack, pet.Stats.AdditionalAttackBonus.ModifiedValue, "attack without the penalty"); return;
            }
            if (what == "kept by nobody beside another mod")
            {
                broken = true; trained.Remove(group); look(10); broken = false; trained.Add(group); for (var i = 0; i < 100; i++) watch.Call("Begin");
                Same(0, ((System.Collections.IDictionary)watch.Get("seen")).Count, "forgotten, though a count is due"); look(1); Same(2, counts, "and counted as soon as it is seen again"); return;
            }
            if (what.StartsWith("a listener takes") || what.StartsWith("a listener puts"))
            {
                // In the middle of the count somebody changes the armor: at the penalty on the attack, at the speed, or when the limit on Dexterity makes the armor class fall for the second time.
                var leather = what.Contains("puts") ? stable.Suit(Leather) : null; var falls = 0; ModifiableValue heard = pet.Stats.AC; var at = what.Contains("limit") || leather != null && !what.Contains("at once") ? 2 : 1;
                if (what.Contains("limit")) { Check(TakeOff(pet), "off for a moment"); pet.Stats.Dexterity.BaseValue = 30; naked = Numbers(pet); pet.Body.Armor.InsertItem(suit); look(1); }
                else if (leather != null) { Check(TakeOff(pet), "off for a moment"); pet.Stats.Dexterity.BaseValue = 30; naked = Numbers(pet); pet.Body.Armor.InsertItem(leather); worn = Numbers(pet); Check(TakeOff(pet), "leather off"); pet.Body.Armor.InsertItem(suit); look(1); }
                else if (what.Contains("speed")) heard = pet.Stats.Speed; else heard = pet.Stats.AdditionalAttackBonus;
                Action<ModifiableValue, int> meddles = (stat, was) => { if (stat.ModifiedValue < was && ++falls == at) { if (leather != null) pet.Body.Armor.InsertItem(leather); else TakeOff(pet); } };
                trained.Remove(group); heard.OnChanged += meddles; try { for (var i = 0; i < 10; i++) { watch.Call("Begin"); try { watch.Call("Look", pet); } catch (Exception) { } } } finally { heard.OnChanged -= meddles; }
                Check(falls > 0 && suit.HoldingSlot == null && suit.Wielder == null, "the breastplate is off"); look(100); Check(Numbers(pet).SequenceEqual(leather != null ? worn : naked), "nothing of the breastplate is left"); Same(attack, pet.Stats.AdditionalAttackBonus.ModifiedValue, "attack without it");
                var heir = stable.Pet(stable.Owner("Heir"), Animal("Bear"), ArmorProficiencyGroup.Medium); heir.Body.Armor.InsertItem(suit); Check(heir.Body.Armor.MaybeArmor == suit, "another animal wears it");
                Check(Numbers(pet).SequenceEqual(leather != null ? worn : naked), "which changes nothing here"); return;
            }
            if (what == "worn by another animal by now beside another mod")
            {
                // The former wearer is looked at after the new one, whose count has just failed.
                var heir = stable.Pet(stable.Owner("Heir"), Animal("Bear"), ArmorProficiencyGroup.Medium); Check(TakeOff(pet), "off the Horse"); heir.Body.Armor.InsertItem(suit); var whole = Numbers(heir); heir.Descriptor.Proficiencies.Remove(group);
                broken = true; watch.Call("Begin"); try { watch.Call("Look", heir); } catch (Exception) { } broken = false; Same(1, counts, "in vain"); watch.Call("Look", pet); heir.Descriptor.Proficiencies.Add(group);
                for (var i = 0; i < 100; i++) { watch.Call("Begin"); watch.Call("Look", heir); watch.Call("Look", pet); } Same(2, counts, "the new wearer's count is made again"); Check(Numbers(heir).SequenceEqual(whole), "whole"); return;
            }
            if (foreigner)
            {
                var other = pet.Stats.Speed.AddModifier(-10, (Kingmaker.Blueprints.GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.Armor);
                trained.Remove(group); look(1); trained.Add(group); look(100); Same(0, counts, "nothing to count"); Check(pet.Stats.Speed.Modifiers.Contains(other), "the other item's penalty is still there");
                Check(TakeOff(pet), "it comes off"); Same(naked[1] - 10, pet.Stats.Speed.ModifiedValue, "speed under the other item's penalty"); return;
            }
            if (what.Contains("another side"))
            {
                var bags = GameWorld.Game.Player.Inventory; var locked = what.Contains("lock");
                var faction = pet.Descriptor.Faction; pet.Descriptor.SwitchFactions(stable.World.Enemy("Bandit", 5, 0).Descriptor.Faction, false); Check(!pet.Descriptor.IsPlayerFaction, "it is on another side");
                Check(!ReferenceEquals(suit.Collection, bags), "and its suit in a bag of its own"); if (locked) pet.Body.Armor.Lock.Retain();
                if (what.StartsWith("forgets")) trained.Remove(group); if (!what.Contains("moment")) look(100); Check(ReferenceEquals(pet.Body.Armor.MaybeArmor, suit), "nothing is decided there");
                pet.Descriptor.SwitchFactions(faction, false); Check(pet.Descriptor.IsPlayerFaction, "it is back");
                if (locked)
                {
                    look(5); Check(ReferenceEquals(pet.Body.Armor.MaybeArmor, suit) && !ReferenceEquals(suit.Collection, bags), "the lock keeps it on, and out of the party's bags");
                    pet.Body.Armor.Lock.Release(); if (what.StartsWith("taken")) Check(TakeOff(pet), "the player takes it off");
                    if (what.StartsWith("kept"))
                    {
                        look(1); Check(ReferenceEquals(pet.Body.Armor.MaybeArmor, suit) && ReferenceEquals(suit.Wielder, pet.Descriptor), "it stays on"); Check(ReferenceEquals(suit.Collection, bags), "in the party's bags again");
                        Check(Numbers(pet).SequenceEqual(worn), "with the same numbers"); Check(pet.Body.Armor.RemoveItem(), "the game's own slot lets it go");
                    }
                    if (what.StartsWith("exchanged"))
                    {
                        var leather = stable.Suit(Leather); trained.Add(ArmorProficiencyGroup.Light); var meddler = new Listener { Heard = item => { if (ReferenceEquals(item, suit)) pet.Body.Armor.Lock.Retain(); } };
                        if (what.Contains("somebody")) EventBus.Subscribe(meddler);
                        string refusal; try { refusal = (string)Orders.Call("PutOn", pet, leather, suit); } finally { EventBus.Unsubscribe(meddler); }
                        var on = what.Contains("somebody") ? suit : leather; var off = on == suit ? leather : suit;
                        Check(refusal == (on == suit ? "its armor cannot be changed now" : null), "the answer: " + refusal); Check(ReferenceEquals(pet.Body.Armor.MaybeArmor, on) && ReferenceEquals(on.Wielder, pet.Descriptor) && off.HoldingSlot == null && off.Wielder == null, "one of them is on");
                        Check(new[] { suit, leather }.All(one => ReferenceEquals(one.Collection, bags) && bags.Items.Count(item => ReferenceEquals(item, one)) == 1), "both are the party's, once"); if (on == suit) Check(Numbers(pet).SequenceEqual(worn), "and nothing has changed"); return;
                    }
                }
                look(100); Check(pet.Body.Armor.MaybeArmor == null && suit.HoldingSlot == null, "back on the player's side it comes off");
                Check(ReferenceEquals(suit.Collection, bags) && bags.Items.Count(item => ReferenceEquals(item, suit)) == 1 && stable.Suits == 1, "it is the party's, once");
                trained.Add(group); Check(PutOn(pet, suit) && Numbers(pet).SequenceEqual(worn), "and goes on again as before"); return;
            }
            if (what == "learns beside another mod") trained.Add(group); else trained.Remove(group);
            if (what == "forgets in a fight") stable.World.Fight(pet.Descriptor.Master.Value, pet, stable.World.Enemy("Bandit", 5, 0));
            if (what == "forgets while the game saves") open = false;
            if (what == "forgets while switched off") typeof(UnitDescriptor).GetProperty("IsTurnedOn").GetSetMethod(true).Invoke(pet.Descriptor, new object[] { false });
            if (what == "forgets in another shape") typeof(UnitBody).GetProperty("IsPolymorphed").GetSetMethod(true).Invoke(pet.Body, new object[] { true });
            look(10); if (what != "wears nothing") Check(ReferenceEquals(pet.Body.Armor.MaybeArmor, suit), "nothing comes off at once");
            if (what == "forgets for a moment") { trained.Add(group); look(10); trained.Remove(group); look(10); trained.Add(group); }
            look(100);
            var gone = what == "forgets"; var idle = what == "forgets while the game saves" || what == "forgets while switched off" || what == "forgets in another shape";
            if (idle) { Same(0, counts, "not counted meanwhile"); Check(ReferenceEquals(pet.Body.Armor.MaybeArmor, suit), "it stays on meanwhile"); }
            if (what == "forgets while the game saves") { open = true; look(100); gone = true; }
            Same(what == "forgets beside another mod" ? attack - 4 : attack, pet.Stats.AdditionalAttackBonus.ModifiedValue, "attack afterwards");
            if (what == "wears nothing") { Same(0, counts, "nothing to count"); return; }
            Check(ReferenceEquals(pet.Body.Armor.MaybeArmor, gone ? null : suit) && ReferenceEquals(suit.Wielder, gone ? null : pet.Descriptor), gone ? "it came off" : "it stays on");
            Check(ReferenceEquals(suit.Collection, GameWorld.Game.Player.Inventory) && GameWorld.Game.Player.Inventory.Items.Count(item => ReferenceEquals(item, suit)) == 1, "it is the party's, once");
            Check(Numbers(pet).SequenceEqual(gone ? naked : worn), "armor class, speed and checks are those of what it wears");
            if (gone) { trained.Add(group); Check(PutOn(pet, suit), "it goes on again once the animal is trained"); }
        }
        finally { mayWear.SetValue(null, savedMay); recount.SetValue(null, savedCount); }
    }

    [Scenario("The suit of a companion that is gone for good is back in the inventory", "retrained away", "the animal is destroyed", "the owner is destroyed", "the game dismisses the owner", "released in a fight", "released with a locked slot")]
    static void Returned(string how)
    {
        var stable = new Stable();
        UnitEntityData owner = stable.Owner("Rider"), other = stable.Owner("Second");
        UnitEntityData pet = stable.Pet(owner, Animal("Horse"), ArmorProficiencyGroup.Light), kept = stable.Pet(other, Animal("Horse"), ArmorProficiencyGroup.Light);
        ItemEntityArmor spare = stable.Suit(Leather), suit = stable.Suit(Leather), others = stable.Suit(Leather);
        var before = Numbers(pet);
        Check(PutOn(pet, suit) && PutOn(kept, others), "both suits go on");
        if (how == "released in a fight") stable.World.Fight(owner, pet, stable.World.Enemy("Bandit", 5, 0));
        if (how == "released with a locked slot") pet.Body.Armor.Lock.Retain();
        if (how == "the animal is destroyed") EventBus.RaiseEvent<IUnitHandler>(handler => handler.HandleUnitDestroyed(pet));
        else if (how == "the game dismisses the owner")
        {
            // A hire can be sent away; the game empties the owner's own slots and marks the owner, whom its next tick destroys.
            owner.Descriptor.State.CanRemoveFromParty = true;
            // It starts a coroutine for the row of portraits then, and there is no engine here to run one.
            EventBus.Unsubscribe(Kingmaker.UI.Selection.SelectionManager.Instance);
            GameWorld.Game.Player.DismissCompanion(owner);
            Check(!GameWorld.Game.Player.AllCharacters.Contains(owner) && owner.ShouldBeDestroyed, "the owner is gone");
            EventBus.RaiseEvent<IUnitHandler>(handler => handler.HandleUnitDestroyed(owner));
        }
        else if (how == "the owner is destroyed") EventBus.RaiseEvent<IUnitHandler>(handler => handler.HandleUnitDestroyed(owner));
        else pet.Descriptor.SetMaster(null);
        Check(!pet.Body.Armor.HasArmor && suit.HoldingSlot == null && suit.Collection == GameWorld.Game.Player.Inventory, "the very suit is within reach");
        Check(Numbers(pet).SequenceEqual(before), "nothing of it stays on the animal");
        Check(stable.Suits == 3 && spare.HoldingSlot == null && kept.Body.Armor.MaybeArmor == others, "no suit is lost, doubled or taken from another animal");
        if (pet.Descriptor.IsPet) pet.Descriptor.SetMaster(null);
        Check(stable.Suits == 3 && !ItemSlot.IgnoreLock, "a second release does nothing and the locks hold again");
    }

    [Scenario("A companion that stays keeps its suit", "a preview lets go of it", "an owner it has already is offered", "it dies", "its owner leaves the story with it")]
    static void Kept(string what)
    {
        var stable = new Stable();
        UnitEntityData owner = stable.Owner("Rider"), other = stable.Owner("Second");
        var pet = stable.Pet(owner, Animal("Horse"), ArmorProficiencyGroup.Light);
        var suit = stable.Suit(Leather);
        Check(PutOn(pet, suit), "the suit goes on");
        var worn = Numbers(pet);
        if (what == "a preview lets go of it") pet.Descriptor.RemoveMaster(other.Descriptor);
        if (what == "an owner it has already is offered") pet.Descriptor.SetMaster(owner);
        if (what == "it dies") EventBus.RaiseEvent<IUnitHandler>(handler => handler.HandleUnitDeath(pet));
        if (what == "its owner leaves the story with it")
        {
            foreach (var gone in new[] { owner, pet }) GameWorld.Game.Player.ExCompanions.Add(gone);
            EventBus.RaiseEvent<ICompanionChangeHandler>(handler => handler.HandleUnrecruit(owner));
        }
        Check(pet.Body.Armor.MaybeArmor == suit && Numbers(pet).SequenceEqual(worn) && stable.Suits == 1, "it is still worn");
    }

    private static object Custody => Orders.Assembly.GetType("KingmakerMountedCombat.Integration.BardingCustody").GetProperty("Current", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).GetValue(null, null);

    // The feature that grants the companion, as the game gives it to an owner, with this very animal.
    private static Kingmaker.UnitLogic.Feature Grant(Stable stable, UnitEntityData owner, UnitEntityData pet)
    {
        var part = UnityEngine.ScriptableObject.CreateInstance<Kingmaker.UnitLogic.FactLogic.AddPet>(); part.name = "$AddPet"; part.Pet = pet.Blueprint; part.UpgradeLevel = 99;
        var granting = stable.World.Blueprint<Kingmaker.Blueprints.Classes.BlueprintFeature>("0123456789abcdef0123456789abcde7", f => { f.name = "Companion"; f.Ranks = 10; f.ReapplyOnLevelUp = true; f.ComponentsArray = new BlueprintComponent[] { part }; });
        var feature = owner.Descriptor.Progression.Features.AddFeature(granting);
        feature.CallComponents<Kingmaker.UnitLogic.FactLogic.AddPet>(held => held.Set("m_SpawnedPetRef", (Kingmaker.EntitySystem.Entities.UnitReference)pet));
        return feature;
    }

    [Scenario("The game renews the feature of a companion with every level and rank, and the suit stays on", "another rank", "a rank less", "a level", "a saved rank", "the feature is lost")]
    static void Renewed(string how)
    {
        var stable = new Stable(); var owner = stable.Owner("Rider"); var pet = stable.Pet(owner, Animal("Horse"), ArmorProficiencyGroup.Light);
        var feature = Grant(stable, owner, pet); var suit = stable.Suit(Leather); Check(PutOn(pet, suit), "the Horse wears it"); var numbers = Numbers(pet);
        var custody = Custody;
        if (how == "another rank") feature.AddRank();
        if (how == "a rank less") { feature.AddRank(); feature.RemoveRank(); }
        if (how == "a level") owner.Descriptor.Progression.ReapplyFeaturesOnLevelUp();
        if (how == "a saved rank") feature.SetRankForce(3);
        if (how == "the feature is lost")
        {
            owner.Descriptor.Progression.Features.RemoveFact(feature);
            Check(!pet.Descriptor.IsPet && suit.HoldingSlot == null && pet.Body.Armor.MaybeArmor == null && ReferenceEquals(suit.Collection, GameWorld.Game.Player.Inventory), "a real farewell gives it back"); Same(1, (int)custody.Get("Returned"), "suits returned"); return;
        }
        Check(ReferenceEquals(owner.Descriptor.Pet, pet) && ReferenceEquals(pet.Descriptor.Master.Value, owner), "the same Horse is his again");
        Check(ReferenceEquals(pet.Body.Armor.MaybeArmor, suit) && ReferenceEquals(suit.HoldingSlot, pet.Body.Armor) && ReferenceEquals(suit.Wielder, pet.Descriptor), "it wears the same suit");
        Same(0, (int)custody.Get("Returned"), "suits returned"); Check(Numbers(pet).SequenceEqual(numbers), "with the same numbers, once");
    }

    // Somebody listens to armor that is taken off, and puts it elsewhere.
    private sealed class Listener : IItemsCollectionHandler { public Action<ItemEntity> Heard; public void HandleItemsAdded(ItemsCollection collection, ItemEntity item, int count) => Heard(item); public void HandleItemsRemoved(ItemsCollection collection, ItemEntity item, int count) { } }
    private sealed class Meddler : IUnitEquipmentHandler, IGlobalSubscriber { public Action<ItemSlot> Do; public void HandleEquipmentSlotUpdated(ItemSlot slot, ItemEntity previous) => Do(slot); }

    [Scenario("A suit is said to be back only when it is", "an effect cannot be taken off", "its magic cannot be read", "somebody puts it on another animal", "an effect cannot be taken off and somebody puts it on another animal", "its magic cannot be read and somebody puts it on another animal",
        "an effect cannot be taken off, its slot off", "its magic cannot be read, its slot off", "an effect cannot be taken off, its slot off and somebody puts it on another animal", "its magic cannot be read, its slot off and somebody puts it on another animal")]
    static void Hindered(string how)
    {
        var stable = new Stable(); var owner = stable.Owner("Rider"); var pet = stable.Pet(owner, Animal("Horse"), ArmorProficiencyGroup.Light); var other = stable.Pet(stable.Owner("Second"), Animal("Dog"), ArmorProficiencyGroup.Light);
        var suit = stable.Suit(Leather); Check(PutOn(pet, suit), "the Horse wears it");
        var custody = Custody;
        // Each makes the game's own OnWillUnequip fail, every time it is called, before it has let go of its wearer.
        var elsewhere = how.EndsWith("somebody puts it on another animal"); var effect = how.StartsWith("an effect"); var unread = how.StartsWith("its magic");
        if (effect) ((System.Collections.Generic.List<Kingmaker.EntitySystem.Stats.ModifiableValue.Modifier>)suit.Get("m_Modifiers")).Insert(0, null);
        var magic = new Kingmaker.Blueprints.Items.Ecnchantments.ItemEnchantmentCollection(suit); Kingmaker.Blueprints.Facts.Fact plus = null;
        if (unread) { suit.Set("m_Enchantments", magic); var kind = UnityEngine.ScriptableObject.CreateInstance<Kingmaker.Blueprints.Items.Ecnchantments.BlueprintArmorEnchantment>(); kind.ComponentsArray = new BlueprintComponent[0]; plus = magic.AddEnchantment(kind, new Kingmaker.UnitLogic.Mechanics.MechanicsContext(owner, owner.Descriptor, kind)); magic.RawFacts.Add(null); Same(2, suit.Enchantments.Count, "the list the game keeps of them"); }
        if (effect || unread) { var fails = false; try { suit.OnWillUnequip(); } catch (Exception) { fails = true; } Check(fails && ReferenceEquals(suit.Wielder, pet.Descriptor), "the game's own call fails and the wearer stays"); }
        var off = how.Contains("its slot off"); if (off) { try { pet.Body.Armor.RetainDeactivateFlag(); } catch (Exception) { } Check(!pet.Body.Armor.Active && ReferenceEquals(suit.Wielder, pet.Descriptor), "the slot is off and the wearer stays"); }
        var meddler = new Meddler { Do = slot => { if (slot != pet.Body.Armor || slot.HasItem) return; if (elsewhere) other.Body.Armor.InsertItem(suit); } };
        using (EventBus.Subscribe(meddler)) pet.Descriptor.SetMaster(null);
        var bags = GameWorld.Game.Player.Inventory;
        Check(!pet.Descriptor.IsPet, "the Horse is let go"); Check(pet.Body.Armor.MaybeArmor == null, "its slot is empty"); Same(1, bags.Items.Count(item => ReferenceEquals(item, suit)), "the suit in the bags");
        Check(ReferenceEquals(suit.HoldingSlot, elsewhere ? other.Body.Armor : null) && ReferenceEquals(other.Body.Armor.MaybeArmor, elsewhere ? suit : null), "held by whom it is on"); Same(elsewhere ? 0 : 1, (int)custody.Get("Returned"), "suits returned");
        Check(ReferenceEquals(suit.Wielder, elsewhere ? other.Descriptor : null), "and whose it is"); Same(0, pet.Stats.AC.Modifiers.Count(m => m.ModDescriptor == Kingmaker.Enums.ModifierDescriptor.Armor), "bonuses left on the Horse");
        if (unread) { Check(magic.RawFacts.Count == 1 && ReferenceEquals(magic.RawFacts[0], plus), "its real enchantment stays, and only that"); Check(suit.Enchantments.Count == 1 && ReferenceEquals(suit.Enchantments[0], plus), "in the list the game keeps as well"); }
        Check(pet.Body.Armor.Active != off, "the slot is switched as it was");
        if (!elsewhere) Check(PutOn(other, suit), "and another animal can wear it, just as it came back");
        { Same(1, other.Stats.AC.Modifiers.Count(m => m.ModDescriptor == Kingmaker.Enums.ModifierDescriptor.Armor), "with one bonus"); Check(((System.Collections.Generic.List<Kingmaker.EntitySystem.Stats.ModifiableValue.Modifier>)suit.Get("m_Modifiers")).All(m => m != null), "and a finished fitting"); }
    }

    [Scenario("Armor of another kind on a companion that leaves is left to the game")]
    static void NotOurs()
    {
        var stable = new Stable();
        var pet = stable.Pet(stable.Owner("Rider"), Animal("Horse"), ArmorProficiencyGroup.Light, ArmorProficiencyGroup.TowerShield);
        var armor = stable.Suit("9f76e9a3353e914479c5ddb4b4a82fb4");
        pet.Body.Armor.InsertItem(armor);
        Check(pet.Body.Armor.MaybeArmor == armor, "the armor is on");
        pet.Descriptor.SetMaster(null);
        Check(pet.Body.Armor.MaybeArmor == armor && armor.HoldingSlot == pet.Body.Armor, "it is not touched");
    }

    [Scenario("Nobody but the player's own companion can wear a suit", "a person", "a wild animal", "a summon", "another kind of animal", "a companion whose owner left", "in combat", "with a locked slot", "with a slot that is switched off", "a companion in the reserve", "while the game saves")]
    static void Refused(string who)
    {
        var stable = new Stable();
        var owner = stable.Owner("Rider");
        var unit = who == "a person" ? owner : who == "a wild animal" ? stable.World.Animal("wild", 1, 0, Animal("Horse")) : stable.Pet(owner, who == "another kind of animal" ? "0123456789abcdef0123456789abcdef" : Animal("Horse"));
        unit.Descriptor.Proficiencies.Add(ArmorProficiencyGroup.Light);
        var suit = stable.Suit(Leather);
        var before = Numbers(unit);
        if (who == "a summon") unit.Ensure<UnitPartSummonedMonster>();
        if (who == "a companion whose owner left") GameWorld.Game.Player.ExCompanions.Add(owner);
        if (who == "in combat") stable.World.Fight(owner, unit, stable.World.Enemy("Bandit", 5, 0));
        if (who == "with a locked slot") unit.Body.Armor.Lock.Retain();
        if (who == "a companion in the reserve") Reserve(owner);
        if (who == "while the game saves") Engine.Field(Orders, "WriteAllowed").SetValue(null, (Func<bool>)(() => false));
        if (who == "while the game saves") Check(Orders.Call("PutOn", unit, suit, null) != null, "only the mod refuses");
        // Another mod may show the game's own slot of an animal that is elsewhere: the slot itself has to say no.
        else if (who == "a companion in the reserve") Check(!unit.Body.Armor.CanInsertItem(suit) && (string)Orders.Call("PutOn", unit, suit, null) == "it is not with the party", "the game's slot and the mod refuse");
        else if (who == "with a slot that is switched off")
        {
            // The game's slot would take the suit and give nothing for it.
            unit.Body.Armor.RetainDeactivateFlag();
            Check(unit.Body.Armor.CanInsertItem(suit) && Orders.Call("PutOn", unit, suit, null) != null, "only the mod refuses");
        }
        else Check(!PutOn(unit, suit), "the suit is refused");
        Check(suit.HoldingSlot == null && stable.Suits == 1 && !unit.Body.Armor.HasArmor && Numbers(unit).SequenceEqual(before), "the refusal changes nothing");
    }

    [Scenario("An animal whose owner waits in the capital can be fitted there, and what it wears stays on elsewhere and through a load")]
    static void Capital()
    {
        var stable = new Stable(); var owner = stable.Owner("Rider"); var pet = stable.Pet(owner, Animal("Horse"), ArmorProficiencyGroup.Light); var suit = stable.Suit(Leather); var spare = stable.Suit(Leather);
        Check(PutOn(pet, suit), "the suit goes on");
        Reserve(owner);
        Check(!pet.Body.Armor.CanInsertItem(spare) && Orders.Call("TakeOff", pet, suit) != null, "elsewhere nothing goes on or off");
        suit.PreSave(); pet.Body.Armor.PreSave(); pet.Body.Armor.PostLoad();
        Check(pet.Body.Armor.MaybeArmor == suit && suit.HoldingSlot == pet.Body.Armor, "what it wears stays on through a load");
        // What makes an area the capital for the game: this one part of it.
        GameWorld.Game.CurrentlyLoadedArea.Set("m_CapitalCompanion", UnityEngine.ScriptableObject.CreateInstance<Kingmaker.Designers.TempMapCode.Capital.CapitalCompanionLogic>());
        Check(GameWorld.Game.CurrentlyLoadedArea.IsCapital, "the party is in the capital");
        Check(TakeOff(pet) && PutOn(pet, spare) && pet.Body.Armor.MaybeArmor == spare && suit.HoldingSlot == null && stable.Suits == 2, "in the capital it changes suits");
    }

    [Scenario("The game asks no wearer rule of a stranger's animal, so the mod's own order has to")]
    static void Stranger()
    {
        var stable = new Stable(); stable.Owner("Rider");
        var wild = stable.World.Enemy(Animal("Horse"), 1, 0);
        wild.Descriptor.Proficiencies.Add(ArmorProficiencyGroup.Light);
        var suit = stable.Suit(Leather);
        Check(wild.Body.Armor.CanInsertItem(suit), "the game's slot takes it");
        Check(Orders.Call("PutOn", wild, suit, null) != null && suit.HoldingSlot == null && !wild.Body.Armor.HasArmor, "the mod does not");
    }

    [Scenario("The list takes off no armor but a suit, and leaves on what was put on since", "another mod's armor", "a changed suit")]
    static void Foreign(string what)
    {
        var stable = new Stable();
        var pet = stable.Pet(stable.Owner("Rider"), Animal("Horse"), ArmorProficiencyGroup.Light, ArmorProficiencyGroup.TowerShield);
        ItemEntityArmor suit = stable.Suit(Leather), other = stable.Suit(what == "a changed suit" ? Leather : "9f76e9a3353e914479c5ddb4b4a82fb4");
        pet.Body.Armor.InsertItem(other);
        if (what == "another mod's armor")
        {
            Check(!TakeOff(pet), "it cannot be taken off here");
            Check((string)Orders.Call("PutOn", pet, suit, other) == "it wears other armor" && pet.Body.Armor.MaybeArmor == other && suit.HoldingSlot == null, "nor exchanged for a suit");
            // On the game's own page, where it can go back on, and after the question that names it.
            Check(Orders.Call("Exchange", pet, suit, null) != null && pet.Body.Armor.MaybeArmor == other, "an order given for a bare animal does not replace it there either");
            Check(Orders.Call("Exchange", pet, suit, other) == null && pet.Body.Armor.MaybeArmor == suit && other.HoldingSlot == null && other.Collection == GameWorld.Game.Player.Inventory && stable.Suits == 2, "it is exchanged and kept");
            Check(pet.Body.Armor.CanInsertItem(other), "and the game's own slot takes it back"); pet.Body.Armor.InsertItem(other);
            Check(pet.Body.Armor.MaybeArmor == other && suit.HoldingSlot == null && suit.Collection == GameWorld.Game.Player.Inventory && stable.Suits == 2, "with the suit in the bags");
            return;
        }
        Check(Orders.Call("PutOn", pet, suit, null) != null && pet.Body.Armor.MaybeArmor == other && suit.HoldingSlot == null, "an order given for a bare animal does not replace it");
        Check(PutOn(pet, suit) && other.HoldingSlot == null && other.Collection == GameWorld.Game.Player.Inventory, "one given for this suit does, and the suit is kept");
    }

    [Scenario("A suit whose place in the library somebody else took is noticed, whichever it is", "Leather", "Breastplate", "Full Plate")]
    static void Replaced(string which)
    {
        var stable = new Stable(); var service = stable.Root.Get("barding"); var id = which == "Leather" ? Leather : which == "Breastplate" ? Breastplate : FullPlate;
        var byId = ResourcesLibrary.LibraryObject.BlueprintsByAssetId; var ours = byId[id];
        var stranger = UnityEngine.ScriptableObject.CreateInstance<BlueprintItemArmor>().Set("m_Type", stable.NativeTypes[0]).Set("m_Enchantments", new Kingmaker.Blueprints.Items.Ecnchantments.BlueprintEquipmentEnchantment[0]); stranger.AssetGuid = id;
        // One that was bought while all was well, on a trained animal, and one that is worn already.
        var pet = stable.Pet(stable.Owner("Rider"), Animal("Horse"), ArmorProficiencyGroup.Light, ArmorProficiencyGroup.Medium, ArmorProficiencyGroup.Heavy); var other = stable.Pet(stable.Owner("Second"), Animal("Bear"), ArmorProficiencyGroup.Light, ArmorProficiencyGroup.Medium, ArmorProficiencyGroup.Heavy);
        ItemEntityArmor bought = stable.Suit(id), worn = stable.Suit(id);
        Check(PutOn(other, worn), "a suit goes on while all is well");
        byId[id] = stranger;
        service.Set("nextLook", 0f); service.Call("Update");
        Check(service.Get("Graph") == null, "the suits count as not registered");
        Check((string)Orders.Call("PutOn", pet, bought, null) == "barding is not available" && !pet.Body.Armor.HasArmor && bought.HoldingSlot == null, "the bought suit goes on nobody");
        Check(TakeOff(other) && worn.HoldingSlot == null && worn.Collection == GameWorld.Game.Player.Inventory, "the worn one still comes off");
        Check(!(bool)Orders.Call("IsSuit", new ItemEntityArmor(stranger)), "the stranger's armor is no suit");
        byId[id] = ours; service.Set("nextTry", 0f); service.Call("Update");
        Check(service.Get("Graph") != null, "with ours back they are registered again");
        Check(PutOn(pet, bought), "and the bought suit goes on");
    }

    [Scenario("Two animals wear a suit each: one's suit never changes the other", "Dog and Riding Dog", "two Dogs")]
    static void Two(string which)
    {
        var stable = new Stable(); stable.World.SharedBody = new BlueprintUnit.UnitBody();
        var first = stable.Pet(stable.Owner("Rider"), Animal("Dog"), ArmorProficiencyGroup.Light);
        var second = stable.Pet(stable.Owner("Second"), which == "two Dogs" ? Animal("Dog") : "b7a14f25d3c94e0d8e6f1a2c5d90e431", ArmorProficiencyGroup.Light);
        Check(ReferenceEquals(first.Blueprint.Body, second.Blueprint.Body), "both are made from the same body data");
        Check(!ReferenceEquals(first.Body, second.Body) && !ReferenceEquals(first.Body.Armor, second.Body.Armor), "each has its own slot");
        ItemEntityArmor one = stable.Suit(Leather), two = stable.Suit(Leather);
        Check(!ReferenceEquals(one, two) && stable.Suits == 2, "two suits are two items");
        var bare = Numbers(second);
        Check(PutOn(first, one), "the first animal's suit goes on");
        Check(!second.Body.Armor.HasArmor && Numbers(second).SequenceEqual(bare), "the second animal wears nothing");
        Check(PutOn(second, two) && first.Body.Armor.MaybeArmor == one && second.Body.Armor.MaybeArmor == two, "each wears its own");
        Check(TakeOff(first) && !TakeOff(first), "it comes off once");
        Check(second.Body.Armor.MaybeArmor == two && one.HoldingSlot == null, "taking one off leaves the other");
    }

    [Scenario("An order is judged again when it is carried out", "another suit was put on meanwhile", "the suit went to another animal", "the suit was sold", "the suit was taken off meanwhile", "the owner left", "the owner went to the reserve", "a fight began", "the slot was locked", "the game began to save")]
    static void Late(string what)
    {
        var stable = new Stable();
        var owner = stable.Owner("Rider");
        var pet = stable.Pet(owner, Animal("Horse"), ArmorProficiencyGroup.Light);
        var other = stable.Pet(stable.Owner("Second"), Animal("Bear"), ArmorProficiencyGroup.Light);
        ItemEntityArmor worn = stable.Suit(Leather), wanted = stable.Suit(Leather), third = stable.Suit(Leather);
        Check(PutOn(pet, worn), "the first suit goes on");
        if (what == "another suit was put on meanwhile") Check(PutOn(pet, third), "the third goes on");
        if (what == "the suit went to another animal") Check(PutOn(other, wanted), "the other animal has it");
        if (what == "the suit was sold") GameWorld.Game.Player.Inventory.Remove(wanted);
        if (what == "the suit was taken off meanwhile") Check(TakeOff(pet), "it comes off");
        if (what == "the owner left") GameWorld.Game.Player.ExCompanions.Add(owner);
        if (what == "the owner went to the reserve") Reserve(owner);
        if (what == "the game began to save") Engine.Field(Orders, "WriteAllowed").SetValue(null, (Func<bool>)(() => false));
        if (what == "a fight began") stable.World.Fight(owner, pet, stable.World.Enemy("Bandit", 5, 0));
        if (what == "the slot was locked") pet.Body.Armor.Lock.Retain();
        var held = pet.Body.Armor.MaybeArmor; var suits = stable.Suits; var numbers = Numbers(pet);
        Check((string)Orders.Call("PutOn", pet, wanted, worn) != null, "the exchange agreed to is refused");
        if (what == "the owner went to the reserve" || what == "the game began to save") Check(!TakeOff(pet), "nor does what it wears come off");
        Check(pet.Body.Armor.MaybeArmor == held && stable.Suits == suits && Numbers(pet).SequenceEqual(numbers) && (what == "the suit went to another animal") == (wanted.HoldingSlot != null), "the refusal changes nothing");
    }

    // ---- the merchants

    // The mod says once what is wrong, and says it to the player's log as an error.
    private static void Reported(string cause)
    {
        Check(ErrorLog.Errors.Count == 1 && ErrorLog.Errors[0].Contains(cause), "one report that names the cause " + cause + ": " + string.Join(" | ", ErrorLog.Errors));
        ErrorLog.Errors.Clear();
    }

    private static BlueprintItemArmor Kind(string guid) => ResourcesLibrary.TryGetBlueprint<BlueprintItemArmor>(guid);
    private static Kingmaker.Blueprints.Loot.LootItemsPackFixed Row(Kingmaker.Blueprints.Items.BlueprintItem item, int count)
    {
        var loot = new Kingmaker.Blueprints.Loot.LootItem().Set("m_Item", item); // of the kind "item", its first
        return UnityEngine.ScriptableObject.CreateInstance<Kingmaker.Blueprints.Loot.LootItemsPackFixed>().Set("m_Item", loot).Set("m_Count", count);
    }

    // Oleg with goods of somebody else, and the mod told to offer its suits.
    private sealed class Post
    {
        public readonly Stable Stable = new Stable();
        public readonly Kingmaker.Blueprints.Items.BlueprintSharedVendorTable Table;
        public readonly BlueprintItemArmor Goods;
        public readonly BlueprintComponent Theirs;
        public readonly Kingmaker.Blueprints.Items.BlueprintSharedVendorTable Smithy;
        public readonly System.Collections.Generic.List<Kingmaker.Blueprints.Loot.BlueprintLoot> Lists = new System.Collections.Generic.List<Kingmaker.Blueprints.Loot.BlueprintLoot>();
        public SharedVendorTables Shared => GameWorld.Game.Player.SharedVendorTables;

        public Post(bool open = true)
        {
            Goods = Stable.World.Blueprint<BlueprintItemArmor>(Wares, i => i.Set("m_Type", Stable.NativeTypes[0]).Set("m_VisualParameters", new ArmorVisualParameters()).Set("m_Enchantments", new Kingmaker.Blueprints.Items.Ecnchantments.BlueprintEquipmentEnchantment[0]));
            Theirs = Row(Goods, 5);
            Table = Stable.World.Blueprint<Kingmaker.Blueprints.Items.BlueprintSharedVendorTable>(Oleg, t => { t.name = "C11_OlegVendorTable"; t.ComponentsArray = new[] { Theirs }; });
            Smithy = Stable.World.Blueprint<Kingmaker.Blueprints.Items.BlueprintSharedVendorTable>(Smith, t => { t.name = "SmithVendorTable"; t.ComponentsArray = new[] { Theirs }; });
            foreach (var row in Sites)
            {
                var area = Stable.World.Blueprint<Kingmaker.Blueprints.Area.BlueprintArea>(row[3]);
                Lists.Add(Stable.World.Blueprint<Kingmaker.Blueprints.Loot.BlueprintLoot>(row[1], l => { l.name = row[2]; l.Area = area; l.Items = new[] { new Kingmaker.Blueprints.Loot.LootEntry { Item = Goods, Count = 4 } }; }));
            }
            if (open) Offer(true);
        }

        public object Service => Stable.Root.Get("barding");
        public void Offer(bool open) { Orders.Assembly.GetType("KingmakerMountedCombat.Integration.BardingOffer").GetProperty("Open", Static).SetValue(null, open); Again(); }
        public void Again() { Service.Set("nextLook", 0f); Service.Call("Update"); }
        // What a save and a load do to the tables: only the rows stay, and the game compares them with the table when it is next opened.
        public void Reload() { Shared.PreSave(); ((System.Collections.IDictionary)Shared.Get("m_Dictionary")).Clear(); }
        public int Has(BlueprintItemArmor item) => Shared.GetTable(Table).Count(item);
        public void Stock(int leather, int studded, int goods, string when) { Same(leather, Has(Kind(Leather)), when + ", leather"); Same(studded, Has(Kind(Studded)), when + ", studded leather"); Same(goods, Has(Goods), when + ", the goods of somebody else"); }
    }

    [Scenario("Switching the mod off and on reaches the merchants in the same call")]
    static void MerchantsAtOnce()
    {
        // The two bodies the switch runs; the rest of it needs the Horse of the installed game.
        var post = new Post(); var root = post.Stable.Root;
        try
        {
            Same(3, post.Table.ComponentsArray.Length, "offered"); root.Call("DisableRemainingServices"); Same(1, post.Table.ComponentsArray.Length, "off, a merchant nobody has met");
            root.Call("EnableRemainingServices"); Same(3, post.Table.ComponentsArray.Length, "on");
        }
        finally { root.Call("EnableRemainingServices"); post.Offer(false); }
    }

    [Scenario("Oleg's suits enter a campaign once and stay as the player left them", "a new campaign", "a campaign that knew him before the mod", "bought out", "one bought", "sold back", "the mod does not offer them for a while")]
    static void Offered(string how)
    {
        var post = new Post(how != "a campaign that knew him before the mod");
        try
        {
            if (how == "a campaign that knew him before the mod")
            {
                post.Stock(0, 0, 5, "before the mod"); post.Shared.GetTable(post.Table).Remove(post.Goods, 1); post.Reload();
                post.Offer(true); post.Stock(2, 2, 4, "after the mod"); post.Reload(); post.Stock(2, 2, 4, "loaded again"); return;
            }
            post.Stock(2, 2, 5, "the first visit");
            var table = post.Shared.GetTable(post.Table);
            if (how == "bought out") table.Remove(Kind(Leather), 2);
            if (how == "one bought") table.Remove(Kind(Leather), 1);
            if (how == "sold back") { table.Add(Kind(Leather)); table.Add(Kind("140991e7f20188d0db5b06a721749c8d")); }
            var leather = how == "bought out" ? 0 : how == "one bought" ? 1 : how == "sold back" ? 3 : 2;
            for (var visit = 0; visit < 3; visit++)
            {
                post.Again(); post.Reload(); post.Stock(leather, 2, 5, "visit " + visit);
                if (how == "sold back") Same(1, post.Has(Kind("140991e7f20188d0db5b06a721749c8d")), "the magic suit that was sold");
            }
            if (how != "the mod does not offer them for a while") return;
            // Without the rows the game takes its unsold ones back, and with them it puts the same number there again: never more than were there.
            post.Service.Get("merchants").Call("Withdraw"); post.Reload(); post.Stock(0, 0, 5, "not offered");
            post.Again(); post.Reload(); post.Stock(2, 2, 5, "offered again");
        }
        finally { post.Offer(false); }
    }

    [Scenario("At a merchant the mod touches nothing but its own rows", "again and again", "another mod adds a row", "another mod puts its list there", "withdrawn", "his table is missing", "his table is something else", "not offered")]
    static void Rows(string how)
    {
        var post = new Post(false); var table = post.Table; var byId = ResourcesLibrary.LibraryObject.BlueprintsByAssetId;
        try
        {
            if (how == "his table is missing") byId.Remove(Oleg);
            if (how == "his table is something else") byId[Oleg] = post.Goods;
            if (how != "not offered") post.Offer(true); else post.Again();
            Check(post.Service.Get("Graph") != null, "the suits are there whatever the merchant is");
            if (how == "his table is missing" || how == "his table is something else") { post.Again(); Reported(Oleg); }
            if (how == "his table is missing" || how == "his table is something else" || how == "not offered") { Check(table.ComponentsArray.SequenceEqual(new[] { post.Theirs }), "his table is as it was"); return; }
            Check(table.ComponentsArray.Length == 3 && table.ComponentsArray[0] == post.Theirs, "two rows behind the others");
            var ours = table.ComponentsArray.Skip(1).ToArray(); var added = Row(post.Goods, 1);
            if (how == "another mod adds a row") table.ComponentsArray = table.ComponentsArray.Concat(new[] { added }).ToArray();
            if (how == "another mod puts its list there") table.ComponentsArray = new BlueprintComponent[] { post.Theirs, added };
            if (how == "withdrawn") { post.Service.Get("merchants").Call("Withdraw"); Check(table.ComponentsArray.SequenceEqual(new[] { post.Theirs }), "only his rows are left"); return; }
            for (var again = 0; again < 3; again++) post.Again();
            Check(ours.All(row => table.ComponentsArray.Count(held => held == row) == 1), "each of our rows is there once");
            Check(table.ComponentsArray.Contains(post.Theirs) && (how == "again and again" || table.ComponentsArray.Contains(added)), "the others are all there");
        }
        finally { post.Offer(false); }
    }

    // The capital's smith: his own rows, and what a chapter brings.
    private static readonly string[] Second = { "53e859268b33afad169a1474b1aa0653", "b13fcc277e2441a5ffb36d003bf9ea1b", "db33640e24e63539be9ec990739c9dc5" },
        Third = { "b2f8995b1ea94be4f526dbb7b4ea383a", "da97c92b5073976ad9e2037611d7c348", "41578dd782d10d293291e378b8a222cc" };
    private const string Varnhold = "d17bf30b5c2e33544be4524d3b43c4ff", Warlord = "d0b158c96db81964f91208edc540cd6b";

    [Scenario("The capital's smith gets each delivery once, when its chapter has begun, and keeps what the player left",
        "chapter by chapter", "a campaign that is far on", "a chapter that is over", "bought out and sold back", "a campaign that knew him before the mod", "a table whose memory is gone",
        "outside the capital", "while the mod is switched off", "while he trades", "while a cleanup save is written", "the cleanup save", "his table is missing", "a quest is missing")]
    static void Delivered(string how)
    {
        var post = new Post(false); var player = GameWorld.Game.Player; var area = GameWorld.Game.CurrentlyLoadedArea; var byId = ResourcesLibrary.LibraryObject.BlueprintsByAssetId;
        var quests = new[] { Varnhold, Warlord }.ToDictionary(id => id, id => post.Stable.World.Blueprint<Kingmaker.Blueprints.Quests.BlueprintQuest>(id, q => q.name = "Quest " + id.Substring(0, 4)));
        if (player.QuestBook == null) player.Set("m_QuestBook", new Kingmaker.AreaLogic.QuestSystem.QuestBook());
        var book = (System.Collections.IDictionary)player.QuestBook.Get("m_Quests");
        Action<string, Kingmaker.AreaLogic.QuestSystem.QuestState> quest = (id, state) =>
            book[quests[id]] = ((Kingmaker.AreaLogic.QuestSystem.Quest)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.AreaLogic.QuestSystem.Quest))).Set("m_State", state);
        Func<string, int> has = guid => post.Shared.GetTable(post.Smithy).Count(Kind(guid));
        Action<int, int, string> stands = (second, third, when) =>
        {
            foreach (var guid in Second) Same(second, has(guid), when + ", +2 " + guid); foreach (var guid in Third) Same(third, has(guid), when + ", +3 " + guid);
            Same(5, post.Shared.GetTable(post.Smithy).Count(post.Goods), when + ", his own goods");
        };
        var started = Kingmaker.AreaLogic.QuestSystem.QuestState.Started; var over = Kingmaker.AreaLogic.QuestSystem.QuestState.Completed; var memory = Orders.Assembly.GetType("KingmakerMountedCombat.Integration.BardingMerchantMemory");
        try
        {
            if (how != "outside the capital") area.Set("m_CapitalCompanion", UnityEngine.ScriptableObject.CreateInstance<Kingmaker.Designers.TempMapCode.Capital.CapitalCompanionLogic>());
            if (how == "a campaign that knew him before the mod") { stands(0, 0, "before the mod"); post.Reload(); }
            if (how == "a table whose memory is gone") { stands(0, 0, "before the mod"); post.Reload(); ((System.Collections.IEnumerable)post.Shared.Get("m_PersistentTables")).Cast<object>().Single().Set("KnownItems", null); }
            if (how == "his table is missing") byId.Remove(Smith); if (how == "a quest is missing") byId.Remove(Varnhold);
            if (how != "chapter by chapter" && how != "bought out and sold back") { quest(Varnhold, how == "a chapter that is over" ? over : started); if (how != "a chapter that is over") quest(Warlord, started); }
            var modes = (System.Collections.Generic.Stack<Kingmaker.GameModes.GameMode>)GameWorld.Game.Get("m_GameModes");
            if (how == "while the mod is switched off")
            {
                stands(0, 0, "met before the mod offers anything"); post.Service.Call("Watch", false);
                try { post.Offer(true); stands(0, 0, "off"); post.Reload(); stands(0, 0, "off, and loaded again"); } finally { post.Service.Call("Watch", true); }
                post.Again(); stands(0, 0, "on again, not before his own rows"); post.Reload(); Same(2, has(Leather), "his own rows after the next load"); post.Again(); stands(1, 1, "and the deliveries"); post.Reload(); post.Again(); stands(1, 1, "once"); Same(2, has(Leather), "both"); return;
            }
            if (how == "while he trades")
            {
                modes.Push(new Kingmaker.GameModes.GameMode(Kingmaker.GameModes.GameModeType.FullScreenUi, new Kingmaker.Controllers.IController[0]));
                try { post.Offer(true); stands(0, 0, "in his window"); } finally { modes.Pop(); }
                post.Again(); stands(1, 1, "after it"); return;
            }
            post.Offer(true);
            if (how == "his table is missing") { post.Again(); Reported(Smith); Same(2, post.Has(Kind(Leather)), "Oleg has his leather all the same"); return; }
            if (how == "a quest is missing") { post.Again(); Reported(Varnhold); foreach (var guid in Third) Same(1, has(guid), "the other delivery"); foreach (var guid in Second) Same(0, has(guid), "the delivery without its quest"); return; }
            if (how == "outside the capital") { stands(0, 0, "elsewhere"); return; }
            if (how == "chapter by chapter")
            {
                Same(2, has(Leather), "leather"); Same(2, has("78d27fca6e096596e89cf22056b5d743"), "chain shirts"); Same(2, has("9ed54d2df18439da00c29efdca719e9a"), "full plate"); Same(1, has("464f3a69800f5f1fc8ce193608eca1e1"), "full plate +1"); stands(0, 0, "the first two chapters");
                quest(Varnhold, started); post.Again(); stands(1, 0, "the third chapter"); post.Again(); post.Reload(); post.Again(); stands(1, 0, "a later visit");
                quest(Varnhold, over); quest(Warlord, started); post.Again(); stands(1, 1, "the fourth chapter"); post.Reload(); post.Again(); post.Again(); stands(1, 1, "at the end"); return;
            }
            if (how == "bought out and sold back")
            {
                quest(Varnhold, started); post.Again(); var table = post.Shared.GetTable(post.Smithy); foreach (var guid in Second) table.Remove(Kind(guid), 1); table.Remove(Kind(Leather), 2);
                post.Again(); post.Reload(); post.Again(); stands(0, 0, "bought out"); Same(0, has(Leather), "leather"); table = post.Shared.GetTable(post.Smithy); table.Add(Kind(Second[0])); table.Add(Kind(Second[0]));
                quest(Warlord, started); post.Again(); post.Reload(); post.Again(); Same(2, has(Second[0]), "two sold back"); Same(0, has(Second[1]), "one that was not"); foreach (var guid in Third) Same(1, has(guid), "the next delivery"); return;
            }
            if (how == "a table whose memory is gone")
            {
                // The game takes a table without a memory as it stands, whoever added a row: the rows stay away, the deliveries come.
                Same(0, has(Leather), "rows the game does not make up for"); stands(1, 1, "deliveries"); post.Reload(); post.Again(); Same(0, has(Leather), "rows at the next load"); stands(1, 1, "deliveries at the next load"); return;
            }
            if (how == "while a cleanup save is written")
            {
                stands(1, 1, "before"); var own = Activator.CreateInstance(memory, true); own.Call("Withhold", post.Shared); post.Again(); stands(0, 0, "in the save"); own.Call("Restore"); post.Again(); stands(1, 1, "afterwards"); return;
            }
            if (how == "the cleanup save")
            {
                var own = Activator.CreateInstance(memory, true); own.Call("Withhold", post.Shared); post.Shared.PreSave(); Same(0, ((System.Collections.Generic.IEnumerable<string>)memory.Call("Held", post.Shared)).Count(), "names in the save"); own.Call("Restore");
                Same(0, post.Stable.Guarded.Length, "a delivery nobody bought is not in the way"); return;
            }
            var third = how == "a chapter that is over" ? 0 : 1; stands(1, third, "the first visit"); post.Again(); post.Reload(); post.Again(); stands(1, third, "the next");
            Same(2, has(Leather), "his own rows"); Same(1, has("464f3a69800f5f1fc8ce193608eca1e1"), "full plate +1");
        }
        finally { post.Offer(false); }
    }

    [Scenario("The cleanup save knows nothing of what a merchant still offers, and the campaign keeps it", "opened in this session", "saved earlier", "bought out", "unreadable", "no tables")]
    static void Withheld(string how)
    {
        var post = new Post();
        try
        {
            var memory = Orders.Assembly.GetType("KingmakerMountedCombat.Integration.BardingMerchantMemory"); var table = post.Shared.GetTable(post.Table);
            Func<string[]> held = () => ((System.Collections.Generic.IEnumerable<string>)memory.Call("Held", post.Shared)).ToArray();
            if (how == "bought out") { table.Remove(Kind(Leather), 2); table.Remove(Kind(Studded), 2); }
            if (how != "opened in this session") post.Reload();
            var saved = ((System.Collections.IEnumerable)post.Shared.Get("m_PersistentTables")).Cast<object>().Single();
            if (how == "no tables")
            {
                var player = GameWorld.Game.Player; var tables = post.Shared; player.Set("SharedVendorTables", null);
                try { Check(post.Stable.Guarded.Length == 1 && post.Stable.Guarded[0].Contains("could not be read"), "tables that are not there cannot be read"); } finally { player.Set("SharedVendorTables", tables); }
                return;
            }
            if (how == "unreadable")
            {
                saved.Set("Entries", null);
                Check(post.Stable.Guarded.Length == 1 && post.Stable.Guarded[0].Contains("could not be read"), "a stock that cannot be read is in the way"); return;
            }
            Same(0, post.Stable.Guarded.Length, "what nobody bought is not in the way");
            var before = held(); Check(before.Count(line => line.Contains("remembers")) == 2, "the game remembers both rows, also when they are sold out: " + string.Join("; ", before));
            var own = Activator.CreateInstance(memory, true);
            own.Call("Withhold", post.Shared);
            Same(0, held().Length, "names in the save"); post.Shared.PreSave(); Same(0, held().Length, "names in the save as it is written");
            own.Call("Restore"); own.Call("Restore");
            Check(held().OrderBy(line => line).SequenceEqual(before.OrderBy(line => line)), "all of it is back");
            var left = how == "bought out" ? 0 : 2; post.Stock(left, left, 5, "afterwards"); post.Reload(); post.Stock(left, left, 5, "after another load");
        }
        finally { post.Offer(false); }
    }

    [Scenario("A suit that was sold is still at the merchant after a week, loaded in between or not, and other plain things go as ever", "sold out before", "beside others of its kind", "loaded in between", "sold to another merchant", "sold while the mod is switched off", "and switched on again")]
    static void SoldForGood(string how)
    {
        var post = new Post(); var game = GameWorld.Game; var player = game.Player; var root = Kingmaker.Blueprints.Root.BlueprintRoot.Instance;
        post.Stable.Owner("Rider"); game.Set("Vendor", new VendorLogic()); player.UISettings.Set("ItemsForSell", new ItemsCollection()).Set("ItemsForBuy", new ItemsCollection { IsVendorTable = true });
        root.Set("Vendors", Activator.CreateInstance(root.GetType().GetField("Vendors").FieldType).Set("SellModifier", .25f));
        try
        {
            var trader = post.Stable.World.Enemy("Trader", 5, 0); trader.Descriptor.Ensure<Kingmaker.UnitLogic.Parts.UnitPartVendor>(); if (how != "sold to another merchant") trader.Descriptor.Get<Kingmaker.UnitLogic.Parts.UnitPartVendor>().SetSharedInventory(post.Table);
            Func<BlueprintItemArmor, int> there = kind => trader.VendorInventory.Count(kind); if (how == "sold out before" || how.EndsWith("switched off") || how.EndsWith("switched on again")) trader.VendorInventory.Remove(Kind(Leather), 2);
            var suits = there(Kind(Leather)); var goods = there(post.Goods); if (goods > 0) trader.VendorInventory.Remove(post.Goods, goods);
            var suit = post.Stable.Suit(Leather); var other = post.Stable.Suit(Wares);
            // Nobody asks the mod for an update while he trades, and none at all while it is switched off.
            var off = how == "sold while the mod is switched off" || how == "and switched on again"; if (off) post.Service.Call("Watch", false);
            game.Vendor.BeginTrading(trader); game.Vendor.AddForSell(suit, 1); game.Vendor.AddForSell(other, 1); game.Vendor.Deal(); game.Vendor.EndTraiding();
            if (how == "and switched on again") { post.Service.Call("Watch", true); post.Again(); }
            Same(suits + 1, there(Kind(Leather)), "sold"); Same(1, there(post.Goods), "and the other thing with it");
            if (how == "loaded in between") post.Reload();
            for (var week = 1; week < 4; week++) { player.GameTime += TimeSpan.FromDays(8); game.Vendor.BeginTrading(trader); game.Vendor.EndTraiding(); Same(suits + 1, there(Kind(Leather)), "suits after week " + week); }
            Same(how == "loaded in between" ? 1 : 0, there(post.Goods), "the game's own way with the other thing");
        }
        finally { post.Service.Call("Watch", true); post.Offer(false); }
    }

    [Scenario("While the mod is switched off no merchant the campaign has not met gets a suit, and one it has met keeps what is there", "not met", "met", "met and bought out", "another campaign")]
    static void SwitchedOff(string how)
    {
        var post = new Post(); Action<bool> turn = on => { post.Service.Call("Watch", on); if (on) post.Service.Call("Update"); };
        // As the game and the mod manager do it: a mod that is switched off is asked for no update, and the game says when it is about to make an area.
        Action area = () => Kingmaker.PubSubSystem.EventBus.RaiseEvent<Kingmaker.PubSubSystem.IResourcePreloadHandler>(handler => { if (ReferenceEquals(handler, post.Service)) handler.OnPreloadResources(); });
        try
        {
            if (how != "not met") { post.Stock(2, 2, 5, "met"); if (how == "met and bought out") post.Shared.GetTable(post.Table).Remove(Kind(Leather), 2); }
            var leather = how == "met and bought out" ? 0 : 2; turn(false);
            if (how == "another campaign")
            {
                var player = GameWorld.Game.Player; var first = post.Shared; player.Set("SharedVendorTables", new SharedVendorTables()); area(); Check(post.Table.ComponentsArray.SequenceEqual(new[] { post.Theirs }), "nothing for the new one"); post.Stock(0, 0, 5, "the new one");
                player.Set("SharedVendorTables", first); post.Reload(); area(); post.Stock(2, 2, 5, "back in the first"); return;
            }
            if (how == "not met") { Check(post.Table.ComponentsArray.SequenceEqual(new[] { post.Theirs }), "only his own rows"); post.Stock(0, 0, 5, "met while it is off"); post.Reload(); area(); post.Stock(0, 0, 5, "loaded again"); }
            else { post.Reload(); area(); post.Stock(leather, 2, 5, "off"); post.Reload(); area(); post.Stock(leather, 2, 5, "off, and loaded again"); }
            turn(true); post.Reload(); post.Stock(leather, 2, 5, "on again"); post.Again(); post.Reload(); post.Stock(leather, 2, 5, "and loaded again");
        }
        finally { turn(true); post.Offer(false); }
    }

    [Scenario("A suit that Craft Magic Items enchanted is still a suit, and nothing else that has its name is", "a copy of ours", "its name alone", "its name and its kind, for everybody", "another name", "the library was replaced")]
    static void Crafted(string how)
    {
        // As that mod does it: an instance of the blueprint with another list of enchantments, under a longer name that begins with the first one.
        var stable = new Stable(); var kind = Kind(Studded); var byId = ResourcesLibrary.LibraryObject.BlueprintsByAssetId; var more = Enhancement(4);
        var copy = stable.World.Blueprint<BlueprintItemArmor>(how == "another name" ? "0" + Studded.Substring(1) + "#CraftMagicItems(enchantments=(x))" : Studded + "#CraftMagicItems(enchantments=(x))", item =>
        {
            foreach (var type in new[] { typeof(BlueprintItemArmor), typeof(Kingmaker.Blueprints.Items.Equipment.BlueprintItemEquipment), typeof(Kingmaker.Blueprints.Items.BlueprintItem) })
                foreach (var field in type.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly)) field.SetValue(item, field.GetValue(kind));
            item.ComponentsArray = how == "its name and its kind, for everybody" ? new BlueprintComponent[0] : kind.ComponentsArray; item.Set("m_Enchantments", new Kingmaker.Blueprints.Items.Ecnchantments.BlueprintEquipmentEnchantment[] { more }).Set("m_EnchantmentsCollected", false).Set("m_CachedEnchantments", null);
            if (how == "its name alone") item.Set("m_Type", stable.NativeTypes[0]);
        });
        var ours = how == "a copy of ours" || how == "the library was replaced";
        var pet = stable.Pet(stable.Owner("Rider"), Animal("Horse"), ArmorProficiencyGroup.Light); var bare = Numbers(pet); var suit = (ItemEntityArmor)GameWorld.Game.Player.Inventory.Add(copy);
        Check((bool)Orders.Call("IsSuit", suit) == ours, "a suit or not"); Same(ours ? 1 : 0, ((ItemEntityArmor[])Orders.Call("Spare")).Length, "in the list");
        Same(how == "another name" ? 0 : 1, stable.Guarded.Length, "whatever has the name is in the way of removing the mod");
        if (how == "the library was replaced") { byId.Remove(Leather); Check(((string)Orders.Call("PutOnRefusal", pet, suit, false) ?? "").Contains("not available"), "not while its original is not there"); return; }
        if (!ours) return;
        Check(PutOn(pet, suit), "it goes on"); Same(bare[0] + 3 + 4, Numbers(pet)[0], "armor class");
        object drawn = Orders.Assembly.GetType("KingmakerMountedCombat.Integration.BardingAppearanceService").Call("LookOf", pet), look = Orders.Assembly.GetType("KingmakerMountedCombat.Domain.BardingLook").Call("Of", Studded);
        Check(drawn != null && ReferenceEquals(drawn, look), "and is drawn as what it was made from");
        Check(TakeOff(pet) && Numbers(pet).SequenceEqual(bare), "and off without a trace"); Same(1, stable.Suits, "and is in the bags");
    }

    [Scenario("The seventeen suits are the game's own armor items with their own numbers, and a failed registration leaves nothing", "sound", "a missing donor", "another enhancement", "a taken identity")]
    static void Catalog(string how)
    {
        var stable = new Stable(); var byId = ResourcesLibrary.LibraryObject.BlueprintsByAssetId; var service = stable.Root.Get("barding");
        var suits = ((System.Collections.IDictionary)service.Get("Graph").Get("Items")).Values.Cast<BlueprintItemArmor>().ToArray();
        if (how == "sound")
        {
            Same(17, suits.Length, "suits"); Check(suits.Select(s => s.AssetGuid).Distinct().Count() == 17 && suits.Select(s => s.Cost).Distinct().Count() == 17 && suits.Select(s => s.Name).Distinct().Count() == 17, "all are different");
            Check(suits.Select(s => s.Type).Distinct().Count() == 5 && suits.All(s => s.Type.ArmorBonus != 77 && s.Weight > 0 && s.Weight < 777 && !s.IsNonRemovable && s.TrashLootTypes.Length == 0), "own kinds, own weight, removable, no random loot");
            // Better Vendors fills this same table from every armor of the library with one enhancement and neither description nor flavor text (its 2.0.8, GetFilterArmors).
            Check(suits.All(s => !string.IsNullOrEmpty(s.Description)), "each has a description, so that no mod takes it for a plain magic armor");
            var named = suits.Where(s => Named.Contains(s.AssetGuid)).ToArray(); var ordinary = suits.Except(named).ToArray();
            Check(ordinary.All(s => s.Enchantments.Count <= 1 && s.IsMagic == (s.Enchantments.Count == 1)) && ordinary.Count(s => s.IsMagic) == 9, "nine have the game's enhancement, once");
            Check(named.Length == 3 && named.All(s => s.IsMagic && s.Enchantments.Count == 2 && s.Enchantments.Distinct().Count() == 2 && !s.IsNotable), "three have it and one gift more");
            Check(suits.All(s => s.GetComponents<Kingmaker.Blueprints.Items.Components.EquipmentRestriction>().Count() == 1), "each has the wearer rule and no other");
            Check(string.Join("|", suits.Select(s => s.SubtypeName).Distinct().OrderBy(name => name, StringComparer.Ordinal).ToArray()) == "Heavy Barding \u2014 Full Plate|Light Barding \u2014 Chain Shirt|Light Barding \u2014 Leather|Light Barding \u2014 Studded Leather|Medium Barding \u2014 Breastplate", "each says what armor it is: " + suits[0].SubtypeName);
            var pet = stable.Pet(stable.Owner("Rider"), Animal("Horse"), ArmorProficiencyGroup.Light, ArmorProficiencyGroup.Medium, ArmorProficiencyGroup.Heavy); pet.Stats.Dexterity.BaseValue = 12;
            var bare = Numbers(pet);
            foreach (var kind in suits)
            {
                var suit = stable.Suit(kind.AssetGuid); var plus = Named.Contains(kind.AssetGuid) ? kind.AssetGuid == Named[2] ? 3 : 1 : kind.IsMagic ? int.Parse(kind.name.Substring(kind.name.Length - 1)) : 0;
                Check(PutOn(pet, suit), kind.name + " goes on"); var worn = Numbers(pet);
                Same(bare[0] + kind.ArmorBonus + plus, worn[0], kind.name + ", armor class"); var eased = Math.Min(0, kind.ArmorChecksPenalty + (plus > 0 ? 1 : 0)); Same(bare[2] + eased, worn[2], kind.name + ", check penalty"); Same(bare[4] + eased + (kind.AssetGuid == Named[0] ? 5 : 0), worn[4], kind.name + ", stealth");
                Check(TakeOff(pet) && Numbers(pet).SequenceEqual(bare), kind.name + " comes off without a trace");
            }
            return;
        }
        var ids = ((System.Collections.IEnumerable)service.Get("Graph").Get("All")).Cast<BlueprintScriptableObject>().Select(own => own.AssetGuid).ToArray();
        foreach (var id in ids) byId.Remove(id);
        ResourcesLibrary.LibraryObject.GetAllBlueprints().RemoveAll(b => ids.Contains(b.AssetGuid));
        ((System.Collections.IList)Orders.Assembly.GetType("KingmakerMountedCombat.Integration.BardingBlueprints").GetField("Retained", Static).GetValue(null)).Clear();
        if (how == "a missing donor") byId.Remove("c65f6fc979d5556489b20e478189cbdd");
        if (how == "another enhancement") ((Kingmaker.Blueprints.Items.Ecnchantments.BlueprintArmorEnchantment)byId[Magic[1]]).ComponentsArray = Enhancement(4).ComponentsArray;
        if (how == "a taken identity") byId["41578dd782d10d293291e378b8a222cc"] = stable.NativeTypes[0];
        service.Set("nextTry", 0f); service.Set("nextLook", 0f); service.Call("Update");
        Check(service.Get("Graph") == null && byId.Keys.Count(ids.Contains) == (how == "a taken identity" ? 1 : 0) && !ResourcesLibrary.LibraryObject.GetAllBlueprints().Any(b => ids.Contains(b.AssetGuid)), "nothing is half registered");
        Reported(how == "a missing donor" ? "c65f6fc979d5556489b20e478189cbdd" : how == "another enhancement" ? Magic[1] : "41578dd782d10d293291e378b8a222cc");
    }

    // Of the wearer: the bonus of the shadows on its Stealth, and how often it has each of the two features. An item's feature is among the facts of the unit itself, not of its levels.
    private static int Has(UnitEntityData unit, string feature) => unit.Descriptor.Logic.RawFacts.Count(f => f.Blueprint.AssetGuid == feature && f.Active);
    private static string Gifts(UnitEntityData unit) => string.Join(",", unit.Stats.SkillStealth.Modifiers.Where(m => m.ModDescriptor == Kingmaker.Enums.ModifierDescriptor.Competence).Sum(m => m.ModValue),
        Has(unit, Courage), Has(unit, Warmth));

    [Scenario("The gift of a named suit is with its wearer alone, once, and goes with the suit", "Stagrunner", "Cartguard", "The Last Outrider")]
    static void Gifted(string name)
    {
        var stable = new Stable(); var which = name == "Stagrunner" ? 0 : name == "Cartguard" ? 1 : 2; var wanted = new[] { "5,0,0", "0,1,0", "0,0,1" }[which]; const string none = "0,0,0";
        var owner = stable.Owner("Rider"); var all = new[] { ArmorProficiencyGroup.Light, ArmorProficiencyGroup.Medium, ArmorProficiencyGroup.Heavy };
        var horse = stable.Pet(owner, Animal("Horse"), all); var bear = stable.Pet(stable.Owner("Second"), Animal("Bear"), all); var bare = Numbers(horse);
        ItemEntityArmor suit = stable.Suit(Named[which]), plain = stable.Suit(new[] { "5be12256ce91e8322911a0c8d7a3d1b9", "140991e7f20188d0db5b06a721749c8d", "41578dd782d10d293291e378b8a222cc" }[which]);
        Check(suit.Blueprint.Name == name && suit.Blueprint.Cost > plain.Blueprint.Cost && suit.Blueprint.Type == plain.Blueprint.Type && Gifts(horse) == none, "a suit of its kind, dearer, in the bags for nothing");
        Check(PutOn(horse, plain) && Gifts(horse) == none, "the like of it gives no gift"); var like = Numbers(horse);
        Check(PutOn(horse, suit), "the named one goes on"); Check(Gifts(horse) == wanted && Gifts(owner) == none && Gifts(bear) == none, "the gift is with the Horse alone: " + Gifts(horse));
        var worn = Numbers(horse); for (var n = 0; n < 4; n++) Same(like[n], worn[n], "as its like, number " + n); Same(like[4] + (which == 0 ? 5 : 0), worn[4], "stealth");
        Check(!PutOn(owner, suit) && Gifts(owner) == none, "nobody else can wear it");
        horse.Body.Armor.PreSave(); suit.PreSave(); suit.PostLoad(); horse.Body.Armor.PostLoad(); Check(Gifts(horse) == wanted && Numbers(horse).SequenceEqual(worn), "once after a load: " + Gifts(horse));
        Check(PutOn(horse, plain) && Gifts(horse) == none && Numbers(horse).SequenceEqual(like), "it goes with the suit: " + Gifts(horse));
        Check(PutOn(bear, suit) && Gifts(bear) == wanted && Gifts(horse) == none, "to the Bear"); Check(TakeOff(bear) && Gifts(bear) == none && TakeOff(horse) && Numbers(horse).SequenceEqual(bare), "and nothing stays");
    }

    [Scenario("Of a sold suit a save keeps its kind and number on the merchant's table, and nothing of the item", "bought in this session", "worn when it was loaded")]
    static void Sold(string how)
    {
        // What a later save and load can still get wrong about a suit that was sold is therefore the same, whether an earlier load had made the item or not.
        var saved = typeof(Kingmaker.Blueprints.Loot.LootEntry).GetMembers(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
            .Where(member => member.GetCustomAttributes(true).Any(mark => mark.GetType().Name == "JsonPropertyAttribute")).Select(member => member.Name).OrderBy(name => name).ToArray();
        Check(saved.SequenceEqual(new[] { "Count", "Item" }), "the saved row is a kind and a number: " + string.Join(", ", saved));
        var stable = new Stable(); var game = GameWorld.Game;
        var horse = stable.Pet(stable.Owner("Rider"), Animal("Horse"), ArmorProficiencyGroup.Light); var bear = stable.Pet(stable.Owner("Second"), Animal("Bear"), ArmorProficiencyGroup.Light);
        var table = stable.World.Blueprint<Kingmaker.Blueprints.Items.BlueprintSharedVendorTable>("a merchant's table", t => t.ComponentsArray = new Kingmaker.Blueprints.BlueprintComponent[0]);
        var suit = stable.Suit(Leather); Check(PutOn(horse, suit), "the Horse wears it");
        if (how == "worn when it was loaded") { suit.PreSave(); horse.Body.Armor.PreSave(); horse.Body.Armor.PostLoad(); }
        Check(TakeOff(horse) && PutOn(bear, suit) && TakeOff(bear), "over to the Bear and off");
        game.Player.Inventory.Transfer(suit, 1, game.Player.SharedVendorTables.GetTable(table));
        game.Player.SharedVendorTables.PreSave();
        var row = ((System.Collections.IEnumerable)game.Player.SharedVendorTables.Get("m_PersistentTables")).Cast<object>().Single();
        var entries = (System.Collections.Generic.List<Kingmaker.Blueprints.Loot.LootEntry>)row.Get("Entries");
        Check(entries.Count == 1 && entries[0].Count == 1 && entries[0].Item.AssetGuid == Leather, "one leather suit is saved on the table");
        Check(stable.Suits == 0 && horse.Body.Armor.MaybeItem == null && bear.Body.Armor.MaybeItem == null && suit.HoldingSlot == null && suit.Wielder == null, "nobody else holds it");
    }

    // One of the three containers as the game fills it, with goods of its own, and the mod told to offer its suits.
    private sealed class Place
    {
        public readonly Post Post = new Post(false);
        public System.Collections.Generic.List<Kingmaker.Blueprints.Loot.BlueprintLoot> Lists => Post.Lists;
        public readonly BlueprintItemArmor Suit;
        private readonly int which;

        public Place(string suit)
        {
            which = Array.FindIndex(Sites, row => row[0] == suit);
            Suit = Kind(Named[which]);
        }

        public Kingmaker.Blueprints.Loot.BlueprintLoot List => Lists[which];
        public LootData Fill() => new LootData(List.Items);
        // What entering the place again does: the game compares its memory of the list with the list.
        public void Enter(LootData data) => data.Call("UpdateLoot", (System.Collections.Generic.IEnumerable<Kingmaker.Blueprints.Loot.LootEntry>)List.Items);
        public void Holds(LootData data, int suits, int goods, string when) { Same(suits, data.Loot.Count(Suit), when + ", the suit"); Same(goods, data.Loot.Count(Post.Goods), when + ", the goods of the place"); }
    }

    private static readonly string[][] Sites =
    {
        new[] { "Stagrunner", "666567493e164a441abe48a38f06957b", "Forest_BarrikadedChest2#2", "083fa331576e43047b3159d32c3474e5" },
        new[] { "Cartguard", "da9b19f85f722ea41bf67489b01c35ed", "Forest_LootPoor", "b73e04776eac5e7499b1dbfd1690f4cd" },
        new[] { "The Last Outrider", "2d63e87d70f79884ab344b2487ff511a", "Barbarians_PoorLootLockedRoot", "f0e41714d8f2bc14bb604bc0d4cfe40d" }
    };

    [Scenario("A find lies in its own container once, among what was there", "Stagrunner", "Cartguard", "The Last Outrider")]
    static void Placed(string suit)
    {
        var place = new Place(suit); var goods = place.List.Items[0];
        try
        {
            place.Post.Again(); Check(place.Lists.All(list => list.Items.Length == 1), "nothing lies there while the mod offers nothing");
            for (var again = 0; again < 3; again++) place.Post.Offer(true);
            for (var index = 0; index < 3; index++) Check(place.Lists[index].Items.Length == 2 && ReferenceEquals(place.Lists[index].Items[1].Item, Kind(Named[index])) && place.Lists[index].Items[1].Count == 1, "each has its own suit behind the rest");
            Check(ReferenceEquals(place.List.Items[0], goods), "the goods of the place are the same");
            // Another mod puts its list there, with a thing of its own and without ours.
            var added = new Kingmaker.Blueprints.Loot.LootEntry { Item = Kind(Leather), Count = 1 };
            place.List.Items = new[] { goods, added, null }; place.Post.Again(); place.Post.Again();
            Check(place.List.Items.Length == 4 && place.List.Items[1] == added && place.List.Items[2] == null && place.List.Items.Count(entry => entry?.Item == place.Suit) == 1, "another mod's thing stays and the suit is there once");
            place.List.Items = place.List.Items.Concat(new[] { new Kingmaker.Blueprints.Loot.LootEntry { Item = place.Suit, Count = 1 } }).ToArray(); place.Post.Again();
            Same(1, place.List.Items.Count(entry => entry?.Item == place.Suit), "a second one of it");
        }
        finally { place.Post.Offer(false); }
    }

    [Scenario("A container that is not the expected one gets nothing, and the others get theirs", "missing", "something else", "another area", "another name", "no list")]
    static void Misplaced(string how)
    {
        var place = new Place("Cartguard"); var byId = ResourcesLibrary.LibraryObject.BlueprintsByAssetId; var list = place.List;
        if (how == "missing") byId.Remove(Sites[1][1]);
        if (how == "something else") byId[Sites[1][1]] = place.Post.Goods;
        if (how == "another area") list.Area = place.Lists[0].Area;
        if (how == "another name") list.name = "Forest_LootPoor#2";
        if (how == "no list") list.Items = null;
        try
        {
            place.Post.Offer(true); place.Post.Again(); Reported(Sites[1][1]);
            Check(place.Post.Service.Get("Graph") != null, "the suits are there");
            Check(how == "no list" ? list.Items == null : list.Items.Length == 1, "the container is as it was");
            Check(place.Lists[0].Items.Length == 2 && place.Lists[2].Items.Length == 2, "the other two have theirs");
        }
        finally { place.Post.Offer(false); }
    }

    [Scenario("A campaign gets a find once, however far it is", "never been there", "been there before the mod", "looted before the mod", "taken", "taken and put back", "taken and sold", "left there", "a place without a memory", "the mod does not offer it for a while")]
    static void Found(string how)
    {
        var place = new Place("Stagrunner"); place.Post.Stable.Owner("Finder"); var bags = GameWorld.Game.Player.Inventory; var old = how == "been there before the mod" || how == "looted before the mod" || how == "a place without a memory";
        LootData data = null;
        try
        {
            if (old)
            {
                data = place.Fill(); place.Holds(data, 0, 4, "before the mod");
                if (how == "looted before the mod") data.Loot.Remove(place.Post.Goods, 4);
                if (how == "a place without a memory") data.Set("m_KnownItems", null);
            }
            place.Post.Offer(true);
            var goods = how == "looted before the mod" ? 0 : 4;
            if (!old) data = place.Fill(); else place.Enter(data);
            if (how == "a place without a memory") { place.Holds(data, 0, 4, "a place without a memory"); place.Enter(data); place.Holds(data, 0, 4, "again"); return; }
            place.Holds(data, 1, goods, "the first visit with the mod");
            if (how.StartsWith("taken"))
            {
                var suit = data.Loot.Single(item => item.Blueprint == place.Suit); data.Loot.Transfer(suit, bags); place.Holds(data, 0, 4, "taken"); Same(1, bags.Count(place.Suit), "in the bags");
                if (how == "taken and put back") bags.Transfer(suit, data.Loot);
                if (how == "taken and sold") bags.Remove(suit);
            }
            var left = how == "taken" || how == "taken and sold" ? 0 : 1;
            for (var visit = 0; visit < 3; visit++) { place.Post.Again(); place.Enter(data); place.Holds(data, left, goods, "visit " + visit); }
            Same(how == "taken" ? 1 : 0, bags.Count(place.Suit), "in the bags at the end");
            // Not offered any more in this session: the row stays, or a suit that was taken would come again with it.
            if (how == "the mod does not offer it for a while") { place.Post.Offer(false); place.Enter(data); place.Holds(data, 1, 4, "not offered"); place.Post.Offer(true); place.Enter(data); place.Holds(data, 1, 4, "offered again"); }
        }
        finally { place.Post.Offer(false); }
    }

    // As the game does it: the state of the place is there, then the word that it is about to be made.
    private static void Preload(Place place, Kingmaker.EntitySystem.AreaPersistentState state)
    {
        GameWorld.Game.State.Set("LoadedAreaState", state); var sites = place.Post.Service.Get("sites");
        Kingmaker.PubSubSystem.EventBus.RaiseEvent<Kingmaker.PubSubSystem.IResourcePreloadHandler>(handler => { if (ReferenceEquals(handler, place.Post.Service) || ReferenceEquals(handler, sites)) handler.OnPreloadResources(); });
    }

    // The party comes to a place: the word before it is made, the container filled or compared with its list, and the word after that, all as the game does it.
    private static LootData Come(Place place, Kingmaker.Blueprints.Area.BlueprintArea area, string container, LootData kept, bool mod = true)
    {
        var visited = GameWorld.Game.Player.VisitedAreasData; var data = kept;
        if (mod) Preload(place, KeptArea(area, kept == null ? "somebody" : container, kept)); else GameWorld.Game.State.Set("LoadedAreaState", KeptArea(area, container, kept));
        if (area == place.List.Area) { if (data == null) data = place.Fill(); else place.Enter(data); }
        GameWorld.Game.State.Set("LoadedAreaState", KeptArea(area, container, data)); if (!visited.ContainsKey(area)) visited[area] = new System.Collections.Generic.List<string> { "Scene" };
        var sites = place.Post.Service.Get("sites");
        if (mod) Kingmaker.PubSubSystem.EventBus.RaiseEvent<Kingmaker.PubSubSystem.IAreaLoadingStagesHandler>(handler => { if (ReferenceEquals(handler, sites)) handler.OnAreaLoadingComplete(); });
        return data;
    }

    [Scenario("A place the game throws away and makes again has no second find", "the mod switched on", "the mod switched off", "without the mod", "without the mod, and the suit was left there", "an ordinary suit laid into the new one", "the find laid into the new one", "the place kept without the mod", "thrown away before the mod", "never been there")]
    static void MadeAgain(string how)
    {
        var place = new Place("Stagrunner"); place.Post.Stable.Owner("Finder"); var game = GameWorld.Game; var bags = game.Player.Inventory; var visited = game.Player.VisitedAreasData;
        const string chest = "ef1ca02a-1fc3-4a2c-a3c6-b5197e038469"; var area = place.List.Area; var elsewhere = place.Lists[1].Area; var before = game.State.LoadedAreaState; var known = visited.ToDictionary(row => row.Key, row => row.Value);
        // Without the mod its rows are not there either.
        Action<Action> bare = act => { var rows = place.List.Items; place.List.Items = rows.Where(row => row.Item != place.Suit).ToArray(); act(); place.List.Items = rows; };
        try
        {
            visited.Clear();
            if (how == "thrown away before the mod" || how == "never been there")
            {
                if (how != "never been there") Come(place, area, chest, null, false);
                place.Post.Offer(true); var first = Come(place, area, chest, null); place.Holds(first, 1, 4, "its first visit with the mod"); Same(2, visited[area].Count, "the note, beside the game's own");
                for (var visit = 0; visit < 2; visit++) { Come(place, elsewhere, "somebody", null); Come(place, area, chest, first); place.Holds(first, 1, 4, "visit " + visit); }
                Same(2, visited[area].Count, "one note"); return;
            }
            place.Post.Offer(true); var data = Come(place, area, chest, null); place.Holds(data, 1, 4, "the first visit"); Check(!string.Join(" ", visited[area]).Contains("KMC") && visited[area].All(line => Named.All(suit => !line.Contains(suit))), "the note names nothing of the mod");
            if (!how.EndsWith("left there")) data.Loot.Transfer(data.Loot.Single(item => item.Blueprint == place.Suit), bags); var mine = bags.Count(place.Suit);
            LootData fresh = null;
            if (how == "the mod switched off") place.Post.Service.Call("Watch", false);
            // What the game keeps of the container without the mod no longer knows a thing the game cannot find.
            if (how == "the place kept without the mod") { fresh = data; ((System.Collections.IDictionary)fresh.Get("m_KnownItems")).Remove(place.Suit); bare(() => Come(place, area, chest, fresh, false)); }
            else if (how.StartsWith("without")) bare(() => fresh = Come(place, area, chest, null, false));
            else fresh = Come(place, area, chest, null);
            place.Holds(fresh, 0, 4, "made again"); if (how != "the place kept without the mod") Check(!((System.Collections.Generic.IEnumerable<string>)Orders.Assembly.GetType("KingmakerMountedCombat.Integration.BardingSites").Call("Names", fresh)).Any(), "nothing of the mod in it");
            // What the player lays into the new container stays what it is: a thing of the player's, and no word that this container had its suit.
            var there = 0; if (how == "an ordinary suit laid into the new one") fresh.Loot.Add(Kind(Leather), 1); if (how == "the find laid into the new one") { bags.Transfer(bags.Single(item => item.Blueprint == place.Suit), fresh.Loot); there = 1; mine = 0; }
            // Whatever the player does with the switch after that, and if the story throws the place away once more.
            foreach (var on in new[] { false, true, true, false, true })
            {
                place.Post.Service.Call("Watch", on); place.Post.Again(); Come(place, elsewhere, "somebody", null); if (on) place.Post.Again(); Come(place, area, chest, fresh); place.Holds(fresh, there, 4, "a later visit"); Same(1, place.List.Items.Length, "the list"); Same(how.StartsWith("an ordinary") ? 1 : 0, fresh.Loot.Count(Kind(Leather)), "the ordinary suit");
            }
            place.Holds(Come(place, area, chest, null), 0, 4, "once more"); Same(mine, bags.Count(place.Suit), "in the bags"); Same(2, visited[area].Count, "one note");
        }
        finally { visited.Clear(); foreach (var row in known) visited[row.Key] = row.Value; game.State.Set("LoadedAreaState", before); place.Post.Service.Call("Watch", true); Preload(place, before); place.Post.Offer(false); }
    }

    [Scenario("Switching the mod off and on reaches the merchants and the places in the same call")]
    static void SwitchedAtOnce()
    {
        // The two bodies the switch runs; the rest of it needs the Horse of the installed game.
        var place = new Place("Stagrunner"); var root = place.Post.Stable.Root;
        try
        {
            place.Post.Offer(true); Same(2, place.List.Items.Length, "offered");
            root.Call("DisableRemainingServices"); Same(1, place.List.Items.Length, "off, a place nobody has seen"); Same(1, place.Post.Table.ComponentsArray.Length, "off, a merchant nobody has met");
            root.Call("EnableRemainingServices"); Same(2, place.List.Items.Length, "on, the place"); Same(3, place.Post.Table.ComponentsArray.Length, "on, the merchant");
        }
        finally { root.Call("EnableRemainingServices"); place.Post.Offer(false); }
    }

    // What the game kept of a place: one container with what it holds and remembers, or none.
    private static Kingmaker.EntitySystem.AreaPersistentState KeptArea(Kingmaker.Blueprints.Area.BlueprintArea area, string container, LootData data)
    {
        var place = (Kingmaker.AreaLogic.Area)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.AreaLogic.Area)); place.Set("Blueprint", area);
        var kept = new Kingmaker.EntitySystem.AreaPersistentState(area.AssetGuid).Set("m_Area", place);
        if (data == null) return kept;
        var kind = typeof(Kingmaker.EntitySystem.Entities.MapObjectEntityData); var part = kind.GetNestedType("ComponentData", System.Reflection.BindingFlags.NonPublic);
        var parts = (System.Collections.IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(part)); var one = Activator.CreateInstance(part, true); one.Set("Data", data); parts.Add(one);
        var thing = (Kingmaker.EntitySystem.Entities.MapObjectEntityData)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(kind); thing.Set("UniqueId", container).Set("m_ComponentsData", parts);
        kept.MainState.AllEntityData.Add(thing); return kept;
    }

    [Scenario("While the mod is switched off, only a container that had a find before has it on its list", "had one", "had one that was taken", "seen before the mod", "never seen", "had one, and another place is entered")]
    static void PlacesSwitchedOff(string how)
    {
        // As the game does it: the state of the place is there, then the word that it is about to be made, then the container is compared with its list. The mod is asked for no update.
        var place = new Place("Stagrunner"); var game = GameWorld.Game; var state = game.State; var before = state.LoadedAreaState; var visited = game.Player.VisitedAreasData; var area = place.List.Area;
        var here = how.EndsWith("another place is entered") ? place.Lists[1].Area : area;
        try
        {
            if (how != "seen before the mod") place.Post.Offer(true);
            var data = place.Fill(); var had = how.StartsWith("had one"); if (how != "never seen") visited[area] = new System.Collections.Generic.List<string>();
            if (how == "seen before the mod") place.Post.Offer(true); if (how == "had one that was taken") data.Loot.Remove(place.Suit, 1);
            place.Post.Service.Call("Watch", false);
            for (var visit = 0; visit < 3; visit++)
            {
                Preload(place, KeptArea(here, "ef1ca02a-1fc3-4a2c-a3c6-b5197e038469", how == "never seen" ? null : data));
                var there = had && here == area; Same(there ? 2 : 1, place.List.Items.Length, "the list, visit " + visit); Check(place.List.Items[0].Item == place.Post.Goods, "the goods of the place are the same");
                if (here == area && how != "never seen") { place.Enter(data); place.Holds(data, had && how != "had one that was taken" ? 1 : 0, 4, "visit " + visit); }
            }
            if (how == "never seen") place.Holds(place.Fill(), 0, 4, "made while it is off");
            place.Post.Service.Call("Watch", true); Same(2, place.List.Items.Length, "switched on again");
            if (here == area && how != "never seen") { place.Enter(data); place.Holds(data, how == "had one that was taken" ? 0 : 1, 4, "with the mod on again"); }
        }
        finally { state.Set("LoadedAreaState", before); visited.Remove(area); place.Post.Service.Call("Watch", true); place.Post.Offer(false); }
    }

    [Scenario("The removal check names a container that has or had a find, here and in a place the party left")]
    static void Remembered()
    {
        var place = new Place("Stagrunner"); var sites = Orders.Assembly.GetType("KingmakerMountedCombat.Integration.BardingSites");
        Func<LootData, string> names = held => string.Join(", ", ((System.Collections.Generic.IEnumerable<string>)sites.Call("Names", held)).ToArray());
        var kept = new System.Collections.Generic.Dictionary<string, string[]> { { Sites[0][3], new string[0] }, { Sites[2][3], new[] { "ArmagsTomb_Other", null } } };
        Func<string, string> left = folder => string.Join(", ", ((System.Collections.Generic.IEnumerable<string>)sites.Call("Left", folder, kept)).ToArray());
        var away = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kmc-places-" + Guid.NewGuid().ToString("N"));
        try
        {
            var data = place.Fill(); Check(names(data) == "", "nothing before the mod");
            place.Post.Offer(true); place.Enter(data); var name = place.Suit.Name;
            Check(names(data) == "holds " + name + ", remembers " + name, "a suit that lies there: " + names(data));
            data.Loot.Remove(place.Suit, 1); Check(names(data) == "remembers " + name, "one that was taken: " + names(data));
            Check(left(away) == "", "no place was left yet"); Check(left(null).Contains("could not be read"), "an unreadable folder is not clean");
            System.IO.Directory.CreateDirectory(away);
            System.IO.File.WriteAllText(System.IO.Path.Combine(away, Sites[0][3] + ".json"), "{\"m_KnownItems\":[]}"); System.IO.File.WriteAllText(System.IO.Path.Combine(away, Sites[2][3] + "armagstomb_other.json"), "{\"Key\":\"" + Named[2] + "\"}");
            Check(left(away).StartsWith("Armag's Tomb [") && left(away).EndsWith("remembers The Last Outrider"), "a place that was left: " + left(away));
            // The game leaves the files of a place it has done with where they are, and never saves them again.
            kept[Sites[2][3]] = new string[0]; Check(left(away) == "", "a part of the place the game does not keep: " + left(away)); kept.Remove(Sites[2][3]); Check(left(away) == "", "a place it does not keep: " + left(away));
        }
        finally { place.Post.Offer(false); if (System.IO.Directory.Exists(away)) System.IO.Directory.Delete(away, true); }
    }

    [Scenario("The removal check names a suit in the shared chest, and the scan of the written save one that is anywhere in it", "nowhere", "in the shared chest", "in an area that is not loaded", "in the party's own part")]
    static void Written(string where)
    {
        var stable = new Stable(); stable.Owner("Rider"); var suit = stable.Suit(Leather); GameWorld.Game.Player.Inventory.Remove(suit);
        if (where == "in the shared chest") GameWorld.Game.Player.SharedStash.Add(suit);
        var named = stable.Guarded; Same(where == "in the shared chest" ? 1 : 0, named.Length, "what is loaded"); if (named.Length == 1) Check(named[0].StartsWith("shared stash [stash] holds"), named[0]);
        // The save as the game's own writer makes it, one part for the party and one for each area that was ever visited.
        var file = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kmc-barding-" + Guid.NewGuid().ToString("N") + ".zks"); var row = "{\"m_Blueprint\":\"" + Leather + "\"}";
        try
        {
            using (var saver = (IDisposable)Activator.CreateInstance(typeof(Player).Assembly.GetType("Kingmaker.EntitySystem.Persistence.ZipSaver"), file))
            {
                saver.Call("SaveJson", "party", where.StartsWith("in the party") || where == "in the shared chest" ? row : "{}"); saver.Call("SaveJson", "OtherArea", where == "in an area that is not loaded" ? row : "{\"m_Blueprint\":\"" + Leather.Substring(1) + "0\"}"); saver.Call("Save");
            }
            using (var saver = (IDisposable)Activator.CreateInstance(typeof(Player).Assembly.GetType("Kingmaker.EntitySystem.Persistence.ZipSaver"), file))
            {
                var tokens = Orders.Assembly.GetType("KingmakerMountedCombat.Integration.MountedRemovalPreparation").GetProperty("RegisteredBlueprintGuids", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null, null);
                var given = new object[] { saver, tokens, 0, 0L };
                var hits = (System.Collections.Generic.List<string>)Orders.Assembly.GetType("KingmakerMountedCombat.Integration.NativeMountedSaveStorage").GetMethod("FindReferences", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, given);
                Same(2, (int)given[2], "parts read"); Same(where == "nowhere" ? 0 : 1, hits.Count, "what is written");
                if (hits.Count == 1) Check(hits[0].Contains(where == "in an area that is not loaded" ? "OtherArea" : "party") && hits[0].Contains(Leather), hits[0]);
            }
        }
        finally { if (System.IO.File.Exists(file)) System.IO.File.Delete(file); }
    }

    [Scenario("The native armors keep their data, and the removal check names a suit that is worn or carried")]
    static void Surroundings()
    {
        var stable = new Stable();
        Check(stable.NativeTypes.All(type => type.ArmorBonus == 77 && type.ArmorChecksPenalty == -77 && type.Weight == 777f && type.ProficiencyGroup == ArmorProficiencyGroup.TowerShield), "no native armor type was written to");
        Same(0, stable.Guarded.Length, "nothing to name yet");
        var pet = stable.Pet(stable.Owner("Rider"), Animal("Horse"), ArmorProficiencyGroup.Light);
        var suit = stable.Suit(Leather);
        Same(1, stable.Guarded.Length, "carried");
        PutOn(pet, suit);
        Check(stable.Guarded.Length == 1 && stable.Guarded[0].Contains("worn by"), "worn");
        GameWorld.Game.Player.Inventory.Remove(suit);
        Same(0, stable.Guarded.Length, "gone");
    }
}
