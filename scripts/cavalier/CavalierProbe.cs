using System.Globalization;
using System.Text;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Blueprints.Items.Armors;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Localization;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Controllers.Combat;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.EntitySystem.Persistence.JsonUtility;

public static partial class CavalierChassisProbe
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static int passed;
    static readonly List<string> failures = new List<string>();
    static readonly Dictionary<object, string> names = new Dictionary<object, string>();
    static FieldInfo cachedPtr;
    static Assembly kmc;

    static void Check(bool ok, string text) { if (ok) { passed++; Console.WriteLine("PASS " + text); } else { failures.Add(text); Console.WriteLine("FAIL " + text); } }

    static object NewNative(Type type, string name)
    {
        object value = FormatterServices.GetUninitializedObject(type);
        IntPtr block = Marshal.AllocHGlobal(64);
        Marshal.Copy(new byte[64], 0, block, 64);
        cachedPtr.SetValue(value, block);
        if (name != null) names[value] = name;
        return value;
    }
    static T New<T>(string name) where T : class { return (T)NewNative(typeof(T), name); }
    // The native teamwork feats (2.1.7b). Shield Wall and Seize the Moment stand in this library as donors of their icons already.
    static readonly Dictionary<string, string> TeamworkGuids = new Dictionary<string, string> { { "AlliedSpellcaster", "9093ceeefe9b84746a5993d619d7c86f" }, { "BackToBack", "c920f2cd2244d284aa69a146aeefcb2c" }, { "CoordinatedDefense", "992fd59da1783de49b135ad89142c6d7" }, { "CoordinatedManeuvers", "b186cea78dce3a04aacff0a81786008c" },
        { "Outflank", "422dab7309e1ad343935f33a4d6e9f11" }, { "PreciseStrike", "5662d1b793db90c4b9ba68037fd2a768" }, { "ShakeItOff", "6337b37f2a7c11b4ab0831d6780bce2a" }, { "ShieldedCaster", "0b707584fc2ea724aa72c396c2230dc7" }, { "TandemTrip", "d26eb8ab2aabd0e45a4d7eec0340bbce" } };
    static Type K(string name) { return kmc.GetType(name, true); }
    static object Get(object target, string member)
    {
        Type type = target as Type ?? target.GetType();
        object instance = target is Type ? null : target;
        FieldInfo field = type.GetField(member, F);
        if (field != null) return field.GetValue(instance);
        return type.GetProperty(member, F).GetValue(instance, null);
    }
    static void SetMember(object target, string member, object value)
    {
        FieldInfo field = target.GetType().GetField(member, F);
        if (field != null) { field.SetValue(target, value); return; }
        PropertyInfo property = target.GetType().GetProperty(member, F);
        property.GetSetMethod(true).Invoke(target, new object[] { value });
    }
    static object InvokeOn(object target, string method, params object[] args)
    {
        try { return target.GetType().GetMethods(F).Single(m => m.Name == method && m.GetParameters().Length == args.Length).Invoke(target, args); }
        catch (TargetInvocationException error) { throw error.InnerException; }
    }
    static object Invoke(Type type, string method, params object[] args)
    {
        try { return type.GetMethods(F).Single(m => m.Name == method && m.GetParameters().Length == args.Length).Invoke(null, args); }
        catch (TargetInvocationException error) { throw error.InnerException; }
    }

    // The library pair the builder writes: a dictionary that can fail its nth Add (a write fault part-way through).
    sealed class FaultingDictionary : IDictionary<string, BlueprintScriptableObject>
    {
        readonly Dictionary<string, BlueprintScriptableObject> inner;
        public int FailOnAdd = -1; int adds;
        public FaultingDictionary(Dictionary<string, BlueprintScriptableObject> inner) { this.inner = inner; }
        public BlueprintScriptableObject this[string key] { get { return inner[key]; } set { inner[key] = value; } }
        public ICollection<string> Keys { get { return inner.Keys; } }
        public ICollection<BlueprintScriptableObject> Values { get { return inner.Values; } }
        public int Count { get { return inner.Count; } }
        public bool IsReadOnly { get { return false; } }
        public void Add(string key, BlueprintScriptableObject value) { adds++; if (adds == FailOnAdd) throw new InvalidOperationException("injected library write fault"); inner.Add(key, value); }
        public void Add(KeyValuePair<string, BlueprintScriptableObject> item) { Add(item.Key, item.Value); }
        public void Clear() { inner.Clear(); }
        public bool Contains(KeyValuePair<string, BlueprintScriptableObject> item) { return ((IDictionary<string, BlueprintScriptableObject>)inner).Contains(item); }
        public bool ContainsKey(string key) { return inner.ContainsKey(key); }
        public void CopyTo(KeyValuePair<string, BlueprintScriptableObject>[] array, int index) { ((IDictionary<string, BlueprintScriptableObject>)inner).CopyTo(array, index); }
        public IEnumerator<KeyValuePair<string, BlueprintScriptableObject>> GetEnumerator() { return inner.GetEnumerator(); }
        public bool Remove(string key) { return inner.Remove(key); }
        public bool Remove(KeyValuePair<string, BlueprintScriptableObject> item) { return ((IDictionary<string, BlueprintScriptableObject>)inner).Remove(item); }
        public bool TryGetValue(string key, out BlueprintScriptableObject value) { return inner.TryGetValue(key, out value); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }

    sealed class FaultingList : IList<BlueprintScriptableObject>
    {
        readonly List<BlueprintScriptableObject> inner; public int FailOnAdd = -1; int adds;
        public FaultingList(List<BlueprintScriptableObject> inner) { this.inner = inner; }
        public BlueprintScriptableObject this[int index] { get { return inner[index]; } set { inner[index] = value; } }
        public int Count { get { return inner.Count; } }
        public bool IsReadOnly { get { return false; } }
        public void Add(BlueprintScriptableObject item) { adds++; if (adds == FailOnAdd) throw new InvalidOperationException("injected list write fault"); inner.Add(item); }
        public void Clear() { inner.Clear(); }
        public bool Contains(BlueprintScriptableObject item) { return inner.Contains(item); }
        public void CopyTo(BlueprintScriptableObject[] array, int index) { inner.CopyTo(array, index); }
        public IEnumerator<BlueprintScriptableObject> GetEnumerator() { return inner.GetEnumerator(); }
        public int IndexOf(BlueprintScriptableObject item) { return inner.IndexOf(item); }
        public void Insert(int index, BlueprintScriptableObject item) { inner.Insert(index, item); }
        public bool Remove(BlueprintScriptableObject item) { return inner.Remove(item); }
        public void RemoveAt(int index) { inner.RemoveAt(index); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }

    sealed class Natives
    {
        public BlueprintCharacterClass Fighter, Animal, Wizard; public BlueprintStatProgression Bab, Good, Poor;
        public BlueprintFeature Simple, Martial, Light, Medium, Heavy, Shields; public BlueprintFeatureSelection CombatPick;
        public BlueprintRace Halfling, Human, Gnome; public BlueprintItemWeapon Longsword;
        // The Mounted Combat companions the bond binds to, and other companions a character may already own.
        public BlueprintUnit HorseUnit, DogUnit, StockDogUnit, WolfUnit; public BlueprintFeature HorseUpgrade, DogUpgrade, LevelRank, StockBenefit;
        public BlueprintFeatureSelection StockSelection;
        // The game's own nine companions by their key: the companion feature, its pet unit and its growth.
        public Dictionary<string, StockAnimal> Stock = new Dictionary<string, StockAnimal>();
        // Sprint 03A: the native Vanguard Tactician as 2.1.7b has it: twelve variants, eleven naming one rank-1 teamwork feat each and
        // the twelfth (Volley Fire) naming VolleyFireFeature, which has no feature group, carries an aura and is in no feat selection.
        // The native TeamworkFeat selection lists exactly the eleven.
        public BlueprintAbility Vanguard; public BlueprintAbility[] VanguardVariants; public BlueprintFeature[] Teamwork; public BlueprintBuff IconDonor;
        public BlueprintAbility VolleyFireVariant; public BlueprintFeature VolleyFire; public BlueprintFeatureSelection TeamworkSelection;
        public BlueprintFeature[] MountedFeats; public BlueprintFeature ShieldFocus; public UnityEngine.Sprite HorseIcon = NewIcon(), DogIcon = NewIcon();
        public Dictionary<string, BlueprintScriptableObject> ById = new Dictionary<string, BlueprintScriptableObject>();
        public List<BlueprintScriptableObject> All = new List<BlueprintScriptableObject>();
        public void Add(string guid, BlueprintScriptableObject value) { value.AssetGuid = guid; ById.Add(guid, value); All.Add(value); }
    }

    sealed class StockAnimal { public BlueprintFeature Donor, Growth; public BlueprintUnit Unit; public AddPet Pet; }
    // The companions a Cavalier can choose, written out here independently of the product: key, name, the game's companion feature, the pet
    // unit, the Cavalier's own granting feature; then growth rank and first size in the game alone.
    static readonly string[][] Animals =
    {
        new[] { "Horse", "Horse", "", "4016c7db400ab721ff125aef9e65e202", "b9cfcda10883b8e6a33f85f7ba829127" },
        new[] { "RidingDog", "Riding Dog", "", "b7a14f25d3c94e0d8e6f1a2c5d90e431", "ddc68d9a8dd9645929f41037a8efdb9d" },
        new[] { "Bear", "Bear", "f6f1cdcc404f10c4493dc1e51208fd6f", "a207eff7953731b44acf1a3fa4354c2d", "9f772604f5d5fc5ac5bd052b28afaadb", "7", "Medium" },
        new[] { "Boar", "Boar", "afb817d80b843cc4fa7b12289e6ebe3d", "3eb6ad60c8b9fe34fafa32e1f429ff5b", "17e365de9078c473392d059f50a0baa2", "7", "Medium" },
        new[] { "Mammoth", "Mammoth", "6adc3aab7cde56b40aa189a797254271", "e7aa96d15a45238438ae4cfb476f6bb9", "f9de2a269c46d5f29903dc6149ac7c2d", "7", "Medium" },
        new[] { "Dog", "Dog", "f894e003d31461f48a02f5caec4e3359", "918939943bf32ba4a95470ea696c2ba5", "b094085febe29674a35cfcbe383cda93", "7", "Medium" },
        new[] { "Wolf", "Wolf", "67a9dc42b15d0954ca4689b13e8dedea", "eab864d9ca3415644a792792fd81bf87", "0c3c515e4886f2d570d2586595f5e702", "7", "Medium" },
        new[] { "Elk", "Elk", "aa92fea676be33d4dafd176d699d7996", "8e43d402ca1a2ad44ac9d2c9fe99f32c", "9e37cc7b3780d082d251f28f5aa6e6fe", "7", "Medium" },
        new[] { "Smilodon", "Smilodon", "126712ef923ab204983d6f107629c895", "8a6986e17799d7d4b90f0c158b31c5b9", "3fb4702cf3c22f2284c87c2a00cb171c", "7", "Medium" },
        new[] { "Leopard", "Leopard", "2ee2ba60850dd064e8b98bf5c2c946ba", "54cf380dee486ff42b803174d1b9da1b", "d79b344b21cc4ad545ec6ded6a3f290b", "4", "Small" },
        new[] { "MonitorLizard", "Monitor Lizard", "ece6bde3dfc76ba4791376428e70621a", "57381165c3f4b4740a872e54f62c3a14", "ac3ac1ec160a7f74b9e647e541d2a345", "7", "Medium" }
    };
    // As in the installed 2.1.7b data: one AddPet and one native pet prerequisite, and a growth of one step.
    static StockAnimal NewStock(string[] row, BlueprintFeature rank)
    {
        StockAnimal made = new StockAnimal { Donor = New<BlueprintFeature>("AnimalCompanionFeature" + row[0]), Growth = New<BlueprintFeature>("AnimalCompanionUpgrade" + row[0]), Unit = New<BlueprintUnit>("AnimalCompanionUnit" + row[0]) };
        made.Unit.Size = (Size)Enum.Parse(typeof(Size), row[6]); made.Unit.AddFacts = new BlueprintUnitFact[0];
        Advancing(made.Unit);
        made.Growth.ComponentsArray = new BlueprintComponent[] { Growing(1) };
        made.Pet = New<AddPet>("$Pet" + row[0]); made.Pet.Pet = made.Unit; made.Pet.LevelRank = rank; made.Pet.UpgradeFeature = made.Growth; made.Pet.UpgradeLevel = int.Parse(row[5]);
        PrerequisitePet none = New<PrerequisitePet>("$None" + row[0]); none.NoCompanion = true;
        made.Donor.ComponentsArray = new BlueprintComponent[] { made.Pet, none }; made.Donor.Ranks = 1; made.Donor.ReapplyOnLevelUp = true; SetIcon(made.Donor);
        return made;
    }
    static ChangeUnitSize Growing(int steps) { ChangeUnitSize grow = New<ChangeUnitSize>("$Grow"); grow.SizeDelta = steps; return grow; }
    // Call of the Wild 1.14.4c-2.1: its lasting size component by name and field; the Boar and the Dog start Small and grow at 4, the Monitor stays Medium.
    public sealed class PermanentSizeOverride : OwnedGameLogicComponent<UnitDescriptor> { public Size size; }
    static BlueprintComponent Lasting(Size size) { PermanentSizeOverride made = New<PermanentSizeOverride>("$Lasting"); made.size = size; return made; }
    static void AsCallOfTheWild(Natives n)
    {
        BlueprintFeature small = New<BlueprintFeature>("AnimalCompanionSmallSizeFeature"); small.ComponentsArray = new BlueprintComponent[] { Lasting(Size.Small) };
        foreach (KeyValuePair<string, StockAnimal> animal in n.Stock)
        {
            bool late = animal.Key == "Boar" || animal.Key == "Dog", medium = late || animal.Key == "Leopard" || animal.Key == "MonitorLizard";
            animal.Value.Growth.ComponentsArray = new BlueprintComponent[] { Lasting(medium ? Size.Medium : Size.Large) };
            if (late) { animal.Value.Unit.AddFacts = new BlueprintUnitFact[] { small }; animal.Value.Pet.UpgradeLevel = 4; }
        }
    }

    static BlueprintStatProgression Table(string name, Func<int, int> value)
    {
        BlueprintStatProgression table = New<BlueprintStatProgression>(name);
        table.Bonuses = Enumerable.Range(0, 21).Select(level => level == 0 ? 0 : value(level)).ToArray();
        return table;
    }
    static BlueprintFeature Proficiency(string name, ArmorProficiencyGroup[] armor, WeaponCategory[] weapons)
    {
        BlueprintFeature feature = New<BlueprintFeature>(name);
        AddProficiencies grant = New<AddProficiencies>("$" + name);
        grant.ArmorProficiencies = armor; grant.WeaponProficiencies = weapons;
        feature.ComponentsArray = new BlueprintComponent[] { grant };
        return feature;
    }

    // Other mods' proficiency extensions, built from stub assemblies the chassis gate compiles at run time with the installed
    // mods' assembly names, type names and field shapes only (TweakOrTreat, CallOfTheWild, and an impostor). Null when absent.
    public static Assembly[] ForeignStubs;
    const string Tot = "TweakOrTreat", Cotw = "CallOfTheWild";
    // The first assembly of each name is the faithful stub; a second "TweakOrTreat" (ForeignStubs[3]) has a retyped and a renamed field.
    static BlueprintComponent Foreign(string assembly, string type, string name, params object[] fields)
    {
        return ForeignFrom(ForeignStubs.First(a => a.GetName().Name == assembly), type, name, fields);
    }
    static BlueprintComponent ForeignFrom(Assembly stub, string type, string name, params object[] fields)
    {
        Type t = stub.GetType(type, true);
        BlueprintComponent component = (BlueprintComponent)NewNative(t, name);
        for (int i = 0; i < fields.Length; i += 2) t.GetField((string)fields[i]).SetValue(component, fields[i + 1]);
        return component;
    }
    static BlueprintFeature FullProficiencyFeature(string name, WeaponCategory category)
    {
        BlueprintFeature feature = New<BlueprintFeature>(name);
        feature.ComponentsArray = new BlueprintComponent[] { Foreign(Cotw, "CallOfTheWild.WeaponsFix+FullProficiency", "$" + name, "category", category) };
        return feature;
    }
    static BlueprintFeature PrerequisiteOnlyFeature()
    {
        BlueprintFeature feature = New<BlueprintFeature>("PrerequisiteOnlyFact");
        feature.ComponentsArray = new BlueprintComponent[] { New<PrerequisiteNotProficient>("$OnlyPrerequisite") };
        return feature;
    }
    // A progression is a feature subtype that carries level entries beside its components: never an accepted conditional fact.
    static BlueprintProgression MarkerProgression()
    {
        BlueprintProgression progression = New<BlueprintProgression>("MarkerProgression");
        progression.ComponentsArray = new BlueprintComponent[] { Foreign(Cotw, "CallOfTheWild.WeaponsFix+FullProficiency", "$ProgressionMarker", "category", WeaponCategory.Longsword) };
        progression.LevelEntries = new LevelEntry[0];
        return progression;
    }
    // The martial proficiency as the owner's installation extends it (2026-12-13 run): an extra martial category, a not-proficient
    // prerequisite, Call of the Wild's one-handed hold, and TweakOrTreat's conditional racial grants (or, without TweakOrTreat,
    // Call of the Wild's own full-proficiency marker).
    static void ExtendMartial(Natives x, bool callOfTheWildOnly)
    {
        AddProficiencies grant = x.Martial.ComponentsArray.OfType<AddProficiencies>().Single();
        grant.WeaponProficiencies = grant.WeaponProficiencies.Concat(new[] { (WeaponCategory)4934986 }).ToArray();
        BlueprintFeature familiarity = New<BlueprintFeature>("DwarvenWeaponFamiliarity");
        List<BlueprintComponent> extra = new List<BlueprintComponent> { New<PrerequisiteNotProficient>("$NotProficient"),
            Foreign(Cotw, "CallOfTheWild.HoldingItemsMechanics.CanHoldIn1Hand", "$HoldIn1Hand", "category", WeaponCategory.BastardSword, "except_types", new Kingmaker.Blueprints.Items.Weapons.BlueprintWeaponType[0]) };
        if (callOfTheWildOnly) extra.Add(Foreign(Cotw, "CallOfTheWild.WeaponsFix+FullProficiency", "$WaraxeFull", "category", WeaponCategory.DwarvenWaraxe));
        else
        {
            extra.Add(Foreign(Tot, "TweakOrTreat.AddFactIfFeature", "$WaraxeIfFamiliar", "feature", familiarity, "fact", FullProficiencyFeature("DwarvenWaraxeFullProfFeature", WeaponCategory.DwarvenWaraxe)));
            extra.Add(Foreign(Tot, "TweakOrTreat.AddProficienciesIfFeature", "$RacialIfFamiliar", "feature", familiarity, "WeaponProficiencies", new[] { WeaponCategory.DwarvenWaraxe }, "ArmorProficiencies", new ArmorProficiencyGroup[0]));
        }
        x.Martial.ComponentsArray = x.Martial.ComponentsArray.Concat(extra).ToArray();
    }

    const string VolleyFireVariantGuid = "53f4d8597163db24f8309462aadc4348", VolleyFireFeatureGuid = "c4b555225f565bb40a855c1bfeeff07e";
    const string TeamworkSelectionGuid = "90b882830b3988446ae681c6596460cc";
    // Sprint 05C: Dazzling Display as 2.1.7b has it (the feat grants the full-round ability, whose one action demoralizes all enemies
    // within 30 feet), the native Shaken buff, and the facts whose icons the Order of the Cockatrice borrows.
    static void CockatriceNatives(Natives n)
    {
        Type order = K("KingmakerMountedCombat.Integration.CavalierCockatriceBlueprints");
        Func<string, string> guid = name => (string)Get(order, name);
        BlueprintBuff shaken = New<BlueprintBuff>("Shaken"); shaken.Stacking = StackingType.Summ;
        AddCondition condition = New<AddCondition>("$Shaken"); condition.Condition = UnitCondition.Shaken;
        shaken.ComponentsArray = new BlueprintComponent[] { condition };
        BlueprintAbility display = New<BlueprintAbility>("DazzlingDisplayAction"); display.NeedEquipWeapons = true; display.ResourceAssetIds = new[] { "d80d51c0a08f35140b10dd1526e540c4" };
        typeof(BlueprintAbility).GetField("m_IsFullRoundAction", F).SetValue(display, true);
        Kingmaker.UnitLogic.Mechanics.Actions.Demoralize demoralize = New<Kingmaker.UnitLogic.Mechanics.Actions.Demoralize>("$Demoralize"); demoralize.Buff = shaken; demoralize.DazzlingDisplay = true;
        AbilityEffectRunAction run = New<AbilityEffectRunAction>("$DisplayRun"); run.Actions = new Kingmaker.ElementsSystem.ActionList { Actions = new Kingmaker.ElementsSystem.GameAction[] { demoralize } };
        display.ComponentsArray = new BlueprintComponent[] { New<Kingmaker.UnitLogic.Abilities.Components.Base.AbilitySpawnFx>("$DisplayFx"), run, New<AbilityTargetsAround>("$DisplayAround") };
        BlueprintFeature feat = New<BlueprintFeature>("DazzlingDisplayFeature"); feat.Ranks = 1; feat.IsClassFeature = true; feat.Groups = new[] { FeatureGroup.Feat, FeatureGroup.CombatFeat };
        AddFacts grant = New<AddFacts>("$DisplayFacts"); grant.Facts = new BlueprintUnitFact[] { display };
        feat.ComponentsArray = new BlueprintComponent[] { grant };
        n.Add(guid("ShakenGuid"), shaken); n.Add(guid("DazzlingDisplayActionGuid"), display); n.Add(guid("DazzlingDisplayGuid"), feat);
        Action<BlueprintUnitFact> icon = fact => typeof(BlueprintUnitFact).GetField("m_Icon", F).SetValue(fact, FormatterServices.GetUninitializedObject(typeof(UnityEngine.Sprite)));
        icon(feat);
        foreach (string donor in new[] { "ChallengeIconGuid", "DemoralizedIconGuid", "StealGloryIconGuid", "TriumphIconGuid" })
        {
            // Two orders may borrow one native icon.
            if (n.ById.ContainsKey(guid(donor))) continue;
            BlueprintFeature fact = New<BlueprintFeature>(donor); icon(fact); n.Add(guid(donor), fact);
        }
    }
    static UnityEngine.Sprite NewIcon() { return (UnityEngine.Sprite)FormatterServices.GetUninitializedObject(typeof(UnityEngine.Sprite)); }
    static void SetIcon(BlueprintUnitFact fact) { typeof(BlueprintUnitFact).GetField("m_Icon", F).SetValue(fact, NewIcon()); }
    static Natives NativeLibrary()
    {
        Natives n = new Natives();
        current = n;
        n.Fighter = New<BlueprintCharacterClass>("FighterClass"); n.Fighter.StartingGold = 411; n.Fighter.PrimaryColor = 7; n.Fighter.SecondaryColor = 9;
        // As in 2.1.7b: no class has an icon; the Aura of Courage effect has one.
        n.IconDonor = New<BlueprintBuff>("AuraOfCourageEffectBuff");
        typeof(BlueprintUnitFact).GetField("m_Icon", F).SetValue(n.IconDonor, FormatterServices.GetUninitializedObject(typeof(UnityEngine.Sprite)));
        n.Add((string)Get(K("KingmakerMountedCombat.Integration.CavalierBannerBlueprints"), "IconDonorGuid"), n.IconDonor);
        foreach (string donor in new[] { "ChargeIconGuid", "TripIconGuid", "BullRushIconGuid" })
        {
            BlueprintAbility iconAbility = New<BlueprintAbility>(donor);
            typeof(BlueprintUnitFact).GetField("m_Icon", F).SetValue(iconAbility, FormatterServices.GetUninitializedObject(typeof(UnityEngine.Sprite)));
            n.Add((string)Get(K("KingmakerMountedCombat.Integration.CavalierMightyBlueprints"), donor), iconAbility);
        }
        // Sprint 08A: Smite Evil (Challenge) and Burst of Glory (the order choice).
        foreach (string donor in new[] { (string)Get(K("KingmakerMountedCombat.Integration.CavalierChallengeBlueprints"), "IconGuid"), (string)Get(K("KingmakerMountedCombat.Integration.CavalierClassBlueprints"), "OrderIconGuid") })
        {
            BlueprintAbility iconAbility = New<BlueprintAbility>(donor); iconAbility.ComponentsArray = new BlueprintComponent[0]; SetIcon(iconAbility); n.Add(donor, iconAbility);
        }
        foreach (string condition in new[] { "StunnedGuid", "StaggeredGuid" })
            n.Add((string)Get(K("KingmakerMountedCombat.Integration.CavalierCapstoneBlueprints"), condition), New<BlueprintBuff>(condition));
        // Sprint 05A: the Sword's icon donors, and the three Mounted Combat feats with their own prerequisites, as the companion service registers them.
        Type swordOrder = K("KingmakerMountedCombat.Integration.CavalierSwordBlueprints");
        foreach (string donor in new[] { "ChallengeIconGuid", "HonorIconGuid", "MasteryIconGuid", "KnightsIconGuid" }.Select(x => (string)Get(swordOrder, x)).Concat((string[])Get(swordOrder, "SaveIconGuids"))
            .Concat(new[] { (string)Get(K("KingmakerMountedCombat.Integration.CavalierCombatSelection"), "IconGuid") }))
        {
            BlueprintFeature iconFeature = New<BlueprintFeature>("IconDonor" + donor);
            typeof(BlueprintUnitFact).GetField("m_Icon", F).SetValue(iconFeature, FormatterServices.GetUninitializedObject(typeof(UnityEngine.Sprite)));
            n.Add(donor, iconFeature);
        }
        n.ShieldFocus = New<BlueprintFeature>("ShieldFocus"); n.ShieldFocus.Ranks = 1;
        n.MountedFeats = new[] { "MountedCombat", "MountedArchery", "MountedShield" }.Select(name =>
        {
            BlueprintFeature feat = New<BlueprintFeature>(name + "Feature"); feat.Groups = new[] { FeatureGroup.Feat, FeatureGroup.CombatFeat }; feat.Ranks = 1;
            n.Add((string)Get(K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService"), name + "FeatureGuid"), feat);
            return feat;
        }).ToArray();
        PrerequisiteStatValue trained = New<PrerequisiteStatValue>("$MobilityRank"); trained.Stat = StatType.SkillMobility; trained.Value = 1;
        n.MountedFeats[0].ComponentsArray = new BlueprintComponent[] { trained };
        Func<BlueprintFeature, BlueprintComponent> needs = feat => { PrerequisiteFeature need = New<PrerequisiteFeature>("$Needs"); need.Feature = feat; return need; };
        n.MountedFeats[1].ComponentsArray = new[] { trained, needs(n.MountedFeats[0]) };
        n.MountedFeats[2].ComponentsArray = new[] { needs(n.MountedFeats[0]), needs(n.ShieldFocus) };
        n.Longsword = New<BlueprintItemWeapon>("ColdIronLongsword");
        n.Fighter.StartingItems = new Kingmaker.Blueprints.Items.BlueprintItem[] { n.Longsword };
        n.Fighter.MaleEquipmentEntities = new Kingmaker.ResourceLinks.EquipmentEntityLink[0]; n.Fighter.FemaleEquipmentEntities = new Kingmaker.ResourceLinks.EquipmentEntityLink[0];
        n.Animal = New<BlueprintCharacterClass>("AnimalClass");
        n.Wizard = New<BlueprintCharacterClass>("WizardClass");
        n.Bab = Table("BABFull", l => l); n.Good = Table("SavesHigh", l => 2 + l / 2); n.Poor = Table("SavesLow", l => l / 3);
        n.Fighter.BaseAttackBonus = n.Bab; n.Fighter.FortitudeSave = n.Good; n.Fighter.ReflexSave = n.Poor; n.Fighter.WillSave = n.Poor;
        n.Simple = Proficiency("SimpleWeaponProficiency", new ArmorProficiencyGroup[0], new[] { WeaponCategory.Dagger, WeaponCategory.Club, WeaponCategory.Quarterstaff, WeaponCategory.Spear, WeaponCategory.LightCrossbow, WeaponCategory.HeavyCrossbow, WeaponCategory.LightMace });
        n.Martial = Proficiency("MartialWeaponProficiency", new ArmorProficiencyGroup[0], new[] { WeaponCategory.Longsword, WeaponCategory.Greatsword, WeaponCategory.Scimitar, WeaponCategory.Longbow, WeaponCategory.Shortbow, WeaponCategory.Greataxe }); SetIcon(n.Martial);
        n.Light = Proficiency("LightArmorProficiency", new[] { ArmorProficiencyGroup.Light }, new WeaponCategory[0]);
        n.Medium = Proficiency("MediumArmorProficiency", new[] { ArmorProficiencyGroup.Medium }, new WeaponCategory[0]);
        n.Heavy = Proficiency("HeavyArmorProficiency", new[] { ArmorProficiencyGroup.Heavy }, new WeaponCategory[0]);
        n.Shields = Proficiency("ShieldsProficiency", new[] { ArmorProficiencyGroup.Buckler, ArmorProficiencyGroup.LightShield, ArmorProficiencyGroup.HeavyShield }, new WeaponCategory[0]);
        n.CombatPick = New<BlueprintFeatureSelection>("FighterFeatSelection"); n.CombatPick.Group = FeatureGroup.CombatFeat; n.CombatPick.Group2 = FeatureGroup.None;
        BlueprintFeature powerAttack = New<BlueprintFeature>("PowerAttackFeature"); powerAttack.Groups = new[] { FeatureGroup.Feat, FeatureGroup.CombatFeat };
        n.CombatPick.AllFeatures = new[] { powerAttack };
        n.Halfling = New<BlueprintRace>("HalflingRace"); n.Human = New<BlueprintRace>("HumanRace"); n.Gnome = New<BlueprintRace>("GnomeRace");
        n.Halfling.RaceId = Race.Halfling; n.Human.RaceId = Race.Human; n.Gnome.RaceId = Race.Gnome;
        Type b = K("KingmakerMountedCombat.Integration.CavalierClassBlueprints");
        n.Add((string)Get(b, "FighterClassGuid"), n.Fighter); n.Add((string)Get(b, "AnimalClassGuid"), n.Animal);
        n.Add((string)Get(b, "FullBabGuid"), n.Bab); n.Add((string)Get(b, "GoodSaveGuid"), n.Good); n.Add((string)Get(b, "PoorSaveGuid"), n.Poor);
        n.Add((string)Get(b, "SimpleWeaponsGuid"), n.Simple); n.Add((string)Get(b, "MartialWeaponsGuid"), n.Martial); n.Add((string)Get(b, "LightArmorGuid"), n.Light);
        n.Add((string)Get(b, "MediumArmorGuid"), n.Medium); n.Add((string)Get(b, "HeavyArmorGuid"), n.Heavy); n.Add((string)Get(b, "ShieldsGuid"), n.Shields);
        n.Add((string)Get(b, "CombatPickGuid"), n.CombatPick); n.Add((string)Get(b, "HalflingRaceGuid"), n.Halfling);
        n.Add("0000000000000000000000000000a001", n.Human); n.Add("0000000000000000000000000000a002", n.Gnome);
        n.HorseUnit = New<BlueprintUnit>("AnimalCompanionUnitHorse"); n.DogUnit = New<BlueprintUnit>("AnimalCompanionUnitRidingDog"); Advancing(n.HorseUnit); Advancing(n.DogUnit);
        n.HorseUpgrade = New<BlueprintFeature>("AnimalCompanionUpgradeHorse"); n.DogUpgrade = New<BlueprintFeature>("AnimalCompanionUpgradeRidingDog");
        n.LevelRank = New<BlueprintFeature>("AnimalCompanionRank"); n.LevelRank.Ranks = 20;
        foreach (string[] row in Animals.Where(x => x[2] != "")) { StockAnimal animal = NewStock(row, n.LevelRank); n.Stock.Add(row[0], animal); n.Add(row[2], animal.Donor); n.Add(row[3], animal.Unit); n.Add("5" + row[2].Substring(1), animal.Growth); }
        n.HorseUnit.AssetGuid = Animals[0][3]; n.DogUnit.AssetGuid = Animals[1][3];
        n.StockDogUnit = n.Stock["Dog"].Unit; n.WolfUnit = n.Stock["Wolf"].Unit;
        n.StockBenefit = New<BlueprintFeature>("StockCompanionBenefit");
        n.StockSelection = New<BlueprintFeatureSelection>("AnimalCompanionSelectionRanger");
        AddFeatureToCompanion toPet = New<AddFeatureToCompanion>("$StockToPet"); toPet.Feature = n.StockBenefit;
        n.StockSelection.ComponentsArray = new BlueprintComponent[] { toPet };
        n.StockSelection.Group = FeatureGroup.AnimalCompanion; n.StockSelection.Mode = SelectionMode.Default;
        Type horseService = K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService");
        n.Add((string)Get(horseService, "LevelRankGuid"), n.LevelRank); n.Add((string)Get(horseService, "RangerSelectionGuid"), n.StockSelection);
        n.Add("0000000000000000000000000000a003", n.Longsword);
        n.Add("0000000000000000000000000000a004", n.CombatPick.AllFeatures[0]);
        Type tactician = K("KingmakerMountedCombat.Integration.CavalierTacticianBlueprints");
        KeyValuePair<string, string>[] vanguardMap = (KeyValuePair<string, string>[])Get(tactician, "VanguardVariants");
        n.Vanguard = New<BlueprintAbility>("VanguardTacticianBaseAbility"); SetIcon(n.Vanguard);
        n.VanguardVariants = new BlueprintAbility[vanguardMap.Length + 1]; n.Teamwork = new BlueprintFeature[vanguardMap.Length];
        for (int i = 0; i < vanguardMap.Length; i++)
        {
            BlueprintFeature feat = New<BlueprintFeature>(vanguardMap[i].Value); feat.Groups = new[] { FeatureGroup.Feat, FeatureGroup.CombatFeat, FeatureGroup.TeamworkFeat }; feat.Ranks = 1; SetIcon(feat);
            feat.ComponentsArray = new BlueprintComponent[0];
            BlueprintAbility variant = New<BlueprintAbility>("VanguardTactician" + vanguardMap[i].Value + "Ability");
            AbilityShowIfCasterHasFact show = New<AbilityShowIfCasterHasFact>("$VanguardShow" + i); show.UnitFact = feat;
            variant.ComponentsArray = new BlueprintComponent[] { show }; variant.Parent = n.Vanguard;
            n.VanguardVariants[i] = variant; n.Teamwork[i] = feat;
            n.Add(vanguardMap[i].Key, variant); string teamwork; n.Add(TeamworkGuids.TryGetValue(vanguardMap[i].Value, out teamwork) ? teamwork : "f000000000000000000000000000b" + (100 + i).ToString("D3"), feat);
        }
        // Volley Fire exactly as native: the base lists its variant (last, as 2.1.7b does), whose visibility names a rank-1 feature
        // with no group and an aura (the aura's buff is not modeled), in no selection.
        n.VolleyFire = New<BlueprintFeature>("VolleyFireFeature"); n.VolleyFire.Groups = new FeatureGroup[0]; n.VolleyFire.Ranks = 1;
        n.VolleyFire.ComponentsArray = new BlueprintComponent[] { New<AuraFeatureComponent>("$VolleyFireAura") };
        n.VolleyFireVariant = New<BlueprintAbility>("VanguardTacticianVolleyFireAbility");
        AbilityShowIfCasterHasFact volleyShow = New<AbilityShowIfCasterHasFact>("$VanguardShowVolleyFire"); volleyShow.UnitFact = n.VolleyFire;
        n.VolleyFireVariant.ComponentsArray = new BlueprintComponent[] { volleyShow }; n.VolleyFireVariant.Parent = n.Vanguard;
        n.VanguardVariants[vanguardMap.Length] = n.VolleyFireVariant;
        n.Add(VolleyFireVariantGuid, n.VolleyFireVariant); n.Add(VolleyFireFeatureGuid, n.VolleyFire);
        n.TeamworkSelection = New<BlueprintFeatureSelection>("TeamworkFeat"); n.TeamworkSelection.Group = FeatureGroup.TeamworkFeat; n.TeamworkSelection.Group2 = FeatureGroup.None;
        n.TeamworkSelection.AllFeatures = n.Teamwork.ToArray(); n.TeamworkSelection.Features = n.Teamwork.ToArray();
        n.Add(TeamworkSelectionGuid, n.TeamworkSelection);
        AbilityVariants listed = New<AbilityVariants>("$VanguardVariants"); listed.Variants = n.VanguardVariants;
        n.Vanguard.ComponentsArray = new BlueprintComponent[] { listed };
        n.Add((string)Get(tactician, "VanguardBaseGuid"), n.Vanguard);
        // The effect donors: each buff shows one effect on its bearer; each ability one on its caster and one on each unit it reaches.
        foreach (string donor in new[] { "Challenge/FlashFxGuid", "Challenge/MarkFxGuid", "Lion/KingFxGuid", "Cockatrice/TriumphFxGuid", "Flame/BlazeFxGuid", "Tactician/ShareFxGuid", "Lion/CallFxGuid", "Paw/WardFxGuid" })
        {
            string fxGuid = (string)Get(K("KingmakerMountedCombat.Integration.Cavalier" + donor.Split('/')[0] + "Blueprints"), donor.Split('/')[1]);
            if (donor == "Tactician/ShareFxGuid" || donor == "Lion/CallFxGuid" || donor == "Paw/WardFxGuid")
            {
                BlueprintAbility shows = New<BlueprintAbility>(donor);
                shows.ComponentsArray = new[] { AbilitySpawnFxAnchor.SelectedTarget, AbilitySpawnFxAnchor.Caster }.Select(anchor =>
                {
                    AbilitySpawnFx spawn = New<AbilitySpawnFx>("$" + donor + anchor); spawn.Anchor = anchor; spawn.PositionAnchor = spawn.OrientationAnchor = AbilitySpawnFxAnchor.None;
                    spawn.PrefabLink = new PrefabLink { AssetId = "fx-" + donor + "-" + anchor }; return (BlueprintComponent)spawn;
                }).ToArray();
                n.Add(fxGuid, shows);
            }
            else { BlueprintBuff shows = New<BlueprintBuff>(donor); shows.FxOnStart = new PrefabLink { AssetId = "fx-" + donor }; n.Add(fxGuid, shows); }
        }
        // Sprint 05B: the Order of the Lion's icon donors.
        foreach (string donor in new[] { "ChallengeIconGuid", "CallIconGuid", "KingIconGuid", "LiegeIconGuid" })
        {
            BlueprintFeature lionIcon = New<BlueprintFeature>("Lion" + donor);
            typeof(BlueprintUnitFact).GetField("m_Icon", F).SetValue(lionIcon, FormatterServices.GetUninitializedObject(typeof(UnityEngine.Sprite)));
            n.Add((string)Get(K("KingmakerMountedCombat.Integration.CavalierLionBlueprints"), donor), lionIcon);
        }
        CockatriceNatives(n);
        foreach (string donor in new[] { "ChallengeIconGuid", "ShieldIconGuid", "DestroyerIconGuid", "StandIconGuid" })
        {
            if (n.ById.ContainsKey((string)Get(K("KingmakerMountedCombat.Integration.CavalierShroudBlueprints"), donor))) continue;
            BlueprintFeature iconFact = New<BlueprintFeature>(donor);
            typeof(BlueprintUnitFact).GetField("m_Icon", F).SetValue(iconFact, FormatterServices.GetUninitializedObject(typeof(UnityEngine.Sprite)));
            n.Add((string)Get(K("KingmakerMountedCombat.Integration.CavalierShroudBlueprints"), donor), iconFact);
        }
        foreach (string donor in new[] { "GloriousIconGuid", "RushIconGuid", "BlazeIconGuid", "DemoralizeGuid" })
        {
            if (n.ById.ContainsKey((string)Get(K("KingmakerMountedCombat.Integration.CavalierFlameBlueprints"), donor))) continue;
            BlueprintAbility iconFact = New<BlueprintAbility>(donor); iconFact.ComponentsArray = new BlueprintComponent[0];
            typeof(BlueprintUnitFact).GetField("m_Icon", F).SetValue(iconFact, FormatterServices.GetUninitializedObject(typeof(UnityEngine.Sprite)));
            if (donor == "DemoralizeGuid")
            {
                // The native Persuasion ability holds exactly one Demoralize action.
                var act = New<Kingmaker.UnitLogic.Mechanics.Actions.Demoralize>("$Demoralize"); act.Buff = New<BlueprintBuff>("Shaken"); act.GreaterBuff = New<BlueprintBuff>("Frightened");
                foreach (BlueprintBuff fear in new[] { act.Buff, act.GreaterBuff }) fear.ComponentsArray = new BlueprintComponent[0];
                var run = New<AbilityEffectRunAction>("$DemoralizeRun"); run.Actions = new Kingmaker.ElementsSystem.ActionList { Actions = new Kingmaker.ElementsSystem.GameAction[] { act } };
                iconFact.ComponentsArray = new BlueprintComponent[] { run };
            }
            n.Add((string)Get(K("KingmakerMountedCombat.Integration.CavalierFlameBlueprints"), donor), iconFact);
        }
        // Sprint 06B: the Paw's icon donors that no order before it brought.
        Type pawOrder = K("KingmakerMountedCombat.Integration.CavalierPawBlueprints");
        foreach (string donor in new[] { "ChallengeIconGuid", "WardIconGuid", "FerocityIconGuid", "SlayerIconGuid" }.Select(x => (string)Get(pawOrder, x)).Concat((string[])Get(pawOrder, "SaveIconGuids")))
        {
            if (n.ById.ContainsKey(donor)) continue;
            BlueprintFeature iconFeature = New<BlueprintFeature>("IconDonor" + donor);
            typeof(BlueprintUnitFact).GetField("m_Icon", F).SetValue(iconFeature, FormatterServices.GetUninitializedObject(typeof(UnityEngine.Sprite)));
            n.Add(donor, iconFeature);
        }
        return n;
    }

    // A host whose created objects are owned by the given service, as the production host's are.
    // Records every creation independently; the service's own tracking (CavalierBlueprintHost.Tracking) owns them.
    sealed class OwnedRecorder
    {
        public readonly IList Owned; public readonly List<object> Created;
        public OwnedRecorder(IList owned, List<object> created) { Owned = owned; Created = created; }
        public void Add(object value) { Created.Add(value); }
    }
    static object OwningHost(OwnedRecorder owned)
    {
        Func<Type, string, UnityEngine.ScriptableObject> create = (type, name) => { UnityEngine.ScriptableObject value = (UnityEngine.ScriptableObject)NewNative(type, name); owned.Add(value); return value; };
        Func<UnityEngine.Object, string> nameOf = value => { string name; return names.TryGetValue(value, out name) ? name : "<unnamed>"; };
        FieldInfo key = typeof(LocalizedString).GetField("m_Key", F);
        Func<string, LocalizedString> text = k => { LocalizedString s = new LocalizedString(); key.SetValue(s, k); return s; };
        return K("KingmakerMountedCombat.Integration.CavalierBlueprintHost").GetConstructors(F).Single(x => !x.IsStatic).Invoke(new object[] { create, nameOf, text });
    }
    // The offer gate: a fresh service registers the library and tries the private publication; null when offered.
    // Requires registration (or adoption) to succeed with every active identity resolving, then a refused offer that leaves
    // the class list as it was; returns the refusal, or a "NOT REFUSED"/"NOT REGISTERED" marker the callers' checks reject.
    static object lastOfferGraph;
    static string OfferRefusal(Natives x)
    {
        object offerService = NewService(false);
        InvokeOn(offerService, "TryRegister", x.ById, x.All, Host(), x.Animal, BondInputs(x));
        lastOfferGraph = Get(offerService, "Graph");
        if (Get(offerService, "State").ToString() != "Registered" ||
            !((IEnumerable<string>)Invoke(K("KingmakerMountedCombat.Integration.CavalierClassBlueprints"), "ExpectedActive", lastOfferGraph)).All(g => x.ById.ContainsKey(g)))
            return "NOT REGISTERED " + Get(offerService, "Failure");
        BlueprintCharacterClass[] list = { x.Fighter }; BlueprintCharacterClass[] before = list;
        string refusal = Publish(offerService, () => list, v => list = v);
        if (refusal == null) return null;
        return ReferenceEquals(list, before) && list.Length == 1 && ReferenceEquals(list[0], x.Fighter) ? refusal : "LIST CHANGED " + refusal;
    }
    static string Problems(object graph, Natives n)
    {
        List<string> found = (List<string>)Invoke(K("KingmakerMountedCombat.Integration.CavalierClassBlueprints"), "DonorProblems", graph, n.ById);
        return found.Count == 0 ? null : string.Join("; ", found.ToArray());
    }
    static object Host()
    {
        Func<Type, string, UnityEngine.ScriptableObject> create = (type, name) => (UnityEngine.ScriptableObject)NewNative(type, name);
        Func<UnityEngine.Object, string> nameOf = value => { string name; return names.TryGetValue(value, out name) ? name : "<unnamed>"; };
        FieldInfo key = typeof(LocalizedString).GetField("m_Key", F);
        Func<string, LocalizedString> text = k => { LocalizedString s = new LocalizedString(); key.SetValue(s, k); return s; };
        Type hostType = K("KingmakerMountedCombat.Integration.CavalierBlueprintHost");
        return hostType.GetConstructors(F).Single(x => !x.IsStatic).Invoke(new object[] { create, nameOf, text });
    }

    // The root's animal companion class follows the library being registered into, as the service passes the native root's.
    static Natives current;
    static object rootAnimalOverride;
    static object Register(IDictionary<string, BlueprintScriptableObject> byId, IList<BlueprintScriptableObject> all)
    {
        return Invoke(K("KingmakerMountedCombat.Integration.CavalierClassBlueprints"), "Register", byId, all, Host(), rootAnimalOverride ?? current.Animal, BondInputs(current));
    }
    // The Mounted Combat companions as the Horse service hands them over (a missing Riding Dog stays null).
    static object BondInputs(Natives n)
    {
        if (n == null) return null;
        object inputs = K("KingmakerMountedCombat.Integration.CavalierBondInputs").GetConstructors(F).Single(x => !x.IsStatic).Invoke(new object[0]);
        SetMember(inputs, "HorseUnit", n.HorseUnit); SetMember(inputs, "HorseUpgrade", n.HorseUpgrade); SetMember(inputs, "RidingDogUnit", n.DogUnit);
        SetMember(inputs, "RidingDogUpgrade", n.DogUpgrade); SetMember(inputs, "LevelRank", n.LevelRank); SetMember(inputs, "StockSelection", n.StockSelection);
        string[] mounted = { "MountedCombat", "MountedArchery", "MountedShield" };
        for (int i = 0; i < mounted.Length; i++) SetMember(inputs, mounted[i], n.MountedFeats[i]);
        SetMember(inputs, "HorseReapplyOnLevelUp", true); SetMember(inputs, "RidingDogReapplyOnLevelUp", false);
        SetMember(inputs, "HorseIcon", n.HorseIcon); SetMember(inputs, "RidingDogIcon", n.DogIcon);
        return inputs;
    }
    static bool loggerThrew;
    // The game reads a name through its engine, which is not here: the pack's text for the name's key, a gate's own name, or none.
    static Func<BlueprintCharacterClass, string> classNames = null; static bool classNamed;
    public static bool ClassName(BlueprintCharacterClass __instance, ref string __result)
    {
        string key = __instance.LocalizedName == null ? null : __instance.LocalizedName.Key, text; var pack = Kingmaker.Localization.LocalizationManager.CurrentPack;
        __result = classNames != null ? classNames(__instance) : pack != null && key != null && pack.Strings.TryGetValue(key, out text) ? text : ""; return false;
    }
    static object NewService(bool throwingReport)
    {
        if (!classNamed) { Harmony12.HarmonyInstance.Create("probe.cavalier.names").Patch(typeof(BlueprintCharacterClass).GetMethod("get_Name", F), new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("ClassName", F)), null, null); classNamed = true; }
        object companions = K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService").GetConstructors(F).Single(x => !x.IsStatic).Invoke(new object[] { Recorder() });
        object created = K("KingmakerMountedCombat.Integration.CavalierClassService").GetConstructors(F).Single(x => !x.IsStatic).Invoke(new object[] { Recorder(throwingReport), companions });
        // No engine here: the service's destruction of a failed attempt's objects is recorded, not performed.
        SetMember(created, "DestroyObject", new Action<UnityEngine.Object>(value => { }));
        // Nor a level-up window; the case about an open level sets its own answer.
        SetMember(created, "LevelIsOpen", new Func<bool>(() => false));
        return created;
    }
    static string Publish(object service, Func<BlueprintCharacterClass[]> read, Action<BlueprintCharacterClass[]> write)
    {
        // The list's identity is its read accessor: the same delegate is the same list.
        MethodInfo method = service.GetType().GetMethods(F).Single(m => m.Name == "PublishPrivately" && m.GetParameters().Length == 5);
        object[] args = { read, write, read, null, null };
        return (bool)method.Invoke(service, args) ? null : (string)args[3];
    }
    static string Withdraw(object service)
    {
        object[] args = { null };
        return (bool)service.GetType().GetMethod("WithdrawPrivatePublication", F).Invoke(service, args) ? null : (string)args[0];
    }

    static string Refusal(IDictionary<string, BlueprintScriptableObject> byId, IList<BlueprintScriptableObject> all)
    {
        try { Register(byId, all); return null; } catch (InvalidOperationException error) { return error.Message; }
    }

    // The active identities a library without another mod's favored classes gets: those two entries stand only beside that mod.
    static string[] AloneIds() { return Ids(true).Where(g => !new[] { "FavoredClass.Progression", "FavoredClass.Selection" }.Any(k => g == (string)Invoke(K("KingmakerMountedCombat.Domain.CavalierBlueprintIds"), "Guid", k))).ToArray(); }
    static string[] Ids(bool? active)
    {
        IEnumerable all = (IEnumerable)Get(K("KingmakerMountedCombat.Domain.CavalierBlueprintIds"), "All");
        List<string> result = new List<string>();
        foreach (object id in all) if (active == null || (bool)Get(id, "Active") == active.Value) result.Add((string)Get(id, "Guid"));
        return result.ToArray();
    }

    static string Snapshot(Natives n)
    {
        return string.Join(",", n.ById.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Key + "=" + RuntimeHelpers(p.Value)).ToArray()) + "|" + string.Join(",", n.All.Select(RuntimeHelpers).ToArray());
    }
    static string RuntimeHelpers(object value) { return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(value).ToString(); }

    // A unit with a race fact, other facts and class levels; a pet when it has a master.
    static UnitDescriptor Unit(BlueprintRace race, bool pet, BlueprintCharacterClass levelClass, int levels, params BlueprintFact[] facts)
    {
        UnitDescriptor unit = (UnitDescriptor)FormatterServices.GetUninitializedObject(typeof(UnitDescriptor));
        UnitProgressionData progression = (UnitProgressionData)FormatterServices.GetUninitializedObject(typeof(UnitProgressionData));
        List<ClassData> classes = new List<ClassData>();
        if (levelClass != null) { ClassData data = new ClassData(levelClass); data.Level = levels; classes.Add(data); }
        typeof(UnitProgressionData).GetField("Classes", F).SetValue(progression, classes);
        FeatureCollection features = new FeatureCollection(unit);
        typeof(UnitProgressionData).GetField("Features", F).SetValue(progression, features);
        typeof(UnitDescriptor).GetField("Progression", F).SetValue(unit, progression);
        typeof(UnitDescriptor).GetField("Logic", F).SetValue(unit, new UnitLogicCollection(unit));
        List<Fact> raw = features.RawFacts;
        foreach (BlueprintFact blueprint in new BlueprintFact[] { race }.Concat(facts).Where(f => f != null))
        {
            Feature feature = (Feature)FormatterServices.GetUninitializedObject(typeof(Feature));
            typeof(Fact).GetField("Blueprint", F).SetValue(feature, blueprint);
            // The fact's bound components, as a live fact holds them (native PrerequisitePet reads them through Fact.Get).
            typeof(Fact).GetField("m_Components", F).SetValue(feature, blueprint.ComponentsArray.OfType<GameLogicComponent>().ToList());
            raw.Add(feature);
        }
        if (pet)
        {
            UnitReference reference = (UnitReference)typeof(UnitReference).GetConstructors(F).First(c => c.GetParameters().Length == 1 && c.GetParameters()[0].ParameterType == typeof(string)).Invoke(new object[] { "probe-master" });
            typeof(UnitDescriptor).GetField("Master", F).SetValue(unit, reference);
        }
        return unit;
    }

    static bool Admits(BlueprintFeature feature, UnitDescriptor unit)
    {
        return feature.ComponentsArray.OfType<Prerequisite>().Where(p => p.Group == Prerequisite.GroupType.All).All(p => p.Check(null, unit, null));
    }

    // Sprint 02A: the Challenge blueprints as the registration builds them. Offline structure only: no unit, combat or spend is observed.
    static void ChargeArchiveChecks()
    {
        Type request = K("KingmakerMountedCombat.Diagnostics.RuntimeRequest");
        MethodInfo admission = request.GetMethod("ValidateLegacyNoSaveRequest", F);
        var host = K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost");
        Check((bool)Invoke(host, "RangerFresh",0,0,false,false) &&
            !(bool)Invoke(host, "RangerFresh",1,0,false,false) && !(bool)Invoke(host, "RangerFresh",0,1,true,true) &&
            !(bool)Invoke(host, "RangerFresh",0,0,true,false) && !(bool)Invoke(host, "RangerFresh",0,0,false,true),
            "Only an unregistered, off-field Ranger can receive initial placement");
        // Measured Ranger-05 geometry. Its original 7.86 m proposal became
        // 9.29 m after ground placement. Both mirrored arcs must be sampled.
        double dx05=1.589653, dz05=5.642203;
        double left=(double)Invoke(host,"RangerBearing",0,8d,dx05,dz05);
        double right=(double)Invoke(host,"RangerBearing",1,8d,dx05,dz05);
        Func<double,double> range = a => Math.Sqrt(Math.Pow(8*Math.Sin(a)-dx05,2)+Math.Pow(8*Math.Cos(a)-dz05,2));
        double steepLeft=(double)Invoke(host,"RangerBearing",18,8d,dx05,dz05);
        double steepRight=(double)Invoke(host,"RangerBearing",19,8d,dx05,dz05);
        Func<double,float> surfaceRange = angle => (float)Math.Sqrt(Math.Pow(range(angle),2)+Math.Pow(6.757164-1.774159,2));
        Check(Math.Sin(steepLeft)*Math.Sin(steepRight)<0 && Math.Abs(range(steepLeft)-6.65)<.001 && Math.Abs(range(steepRight)-6.65)<.001 &&
            (string)Invoke(host,"RangerRejection",surfaceRange(left),8f,true,true,true,3f)=="caster" &&
            (string)Invoke(host,"RangerRejection",surfaceRange(steepLeft),8f,true,true,true,3f)=="clear" &&
            (string)Invoke(host,"RangerRejection",surfaceRange(steepRight),8f,true,true,true,3f)=="clear",
            "C02B a five-metre slope retains a mirrored in-range pair at eight metres of travel");
        Check(Math.Sin(left)*Math.Sin(right)<0 && Math.Abs(range(left)-8.2)<.001 && Math.Abs(range(right)-8.2)<.001 &&
            (string)Invoke(host,"RangerRejection",7.861317f,9f,true,true,true,3.6385f)=="clear" &&
            (string)Invoke(host,"RangerRejection",9.288028f,9f,true,true,true,3.6385f)=="caster",
            "C02B terrain displacement and both independent Ranger arcs");
        double blocked = (double)Invoke(host, "RangerGap", 8d,0d,-.25d,0d,1d);
        double free = (double)Invoke(host, "RangerGap", 8d,0d,2d,3d,1d);
        Check(blocked < 0 && (string)Invoke(host, "RangerRejection",8f,8f,true,true,true,(float)blocked) == "body" &&
            free == 2 && (string)Invoke(host, "RangerRejection",8f,8f,true,true,true,(float)free) == "clear" &&
            (string)Invoke(host, "RangerRejection",7.49f,8f,true,true,true,(float)free) == "caster" &&
            (string)Invoke(host, "RangerRejection",8f,6.99f,true,true,true,(float)free) == "travel",
            "C02B blocked start, clear sweep and single-distance exclusions");
        foreach (string suffix in new[] { "05", "06", "07", "08", "09" })
        {
            var id = "cav02-strike-ranger-" + suffix;
            Check((bool)Invoke(request, "RangerGround", id) == (suffix != "05" && suffix != "09") &&
                (bool)Invoke(request, "RangerFlanks", id) == (suffix == "07" || suffix == "08") &&
                (bool)Invoke(request, "RangerCorridor", id) == (suffix != "09"), "C02B Ranger screening " + id);
        }
        foreach (string suffix in new[] { "01", "02", "03", "04", "05", "06" })
        {
            string save = "cav02-strike-save-" + suffix;
            string cold = "cav02-strike-cold-" + suffix;
            Check((bool)Invoke(request, "ChargeWriter", save) && !(bool)Invoke(request, "ChargeWriter", cold) &&
                (bool)Invoke(request, "ObserveOrigin", cold) == (suffix == "05" || suffix == "06") &&
                (bool)Invoke(request, "UnpausedChargeLoad", cold) == (suffix != "01") &&
                !(bool)Invoke(request, "UnpausedChargeLoad", "cav02-strike-cold-07") &&
                !(bool)Invoke(request, "ChargeWriter", "cav02-strike-save-07") &&
                !(bool)Invoke(request, "ChargeWriter", "cav02-challenge-spent-01"),
                "Only declared charge producers can request the charge checkpoint authority " + suffix);
            const string victim = "c720d987-8286-4ab2-9d18-346802bf7521";
            const string foundation = "eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba";
            foreach (bool reload in new[] { false, true })
            {
                string slot = reload ? "KMC_CAV_CHARGE" : "KMC_CAV";
                string name = reload ? "Manual_2_" : "Manual_1_";
                var input = new {
                    Scenario = reload ? "cavalier-strike-cold" : "cavalier-strike-save",
                    RunId = reload ? cold : save,
                    CavalierCold = new {
                        ProducerRunId = reload ? save : "cav02-foundation-horse-01",
                        MainId = "main", OwnerId = "owner", PetId = "horse", ChargeTargetId = reload ? victim : null,
                        Manual = new { FileName = name + slot + ".zks", InternalName = slot, Length = 13,
                            GameName = "private", GameId = "c720d987-8286-4ab2-9d18-346802bf7522",
                            Area = new string('f', 32), Sha256 = reload ? new string('d', 64) : foundation }
                    }
                };
                Func<string, bool> accept = json => {
                    List<string> errors = new List<string>();
                    admission.Invoke(JsonConvert.DeserializeObject(json, request), new object[] { errors });
                    return errors.Count == 0;
                };
                string valid = JsonConvert.SerializeObject(input);
                Check(accept(valid) && !accept(valid.Replace(input.RunId, input.RunId.Replace("-" + suffix, "-07"))) &&
                    (!reload || new[] { "01", "02", "03", "04", "05", "06", "07" }.Where(id => id != suffix).All(id => !accept(valid.Replace(save, "cav02-strike-save-" + id)))) &&
                    !accept(valid.Replace(input.Scenario, reload ? "cavalier-strike-save" : "cavalier-strike-cold")) &&
                    !accept(valid.Replace(input.CavalierCold.ProducerRunId, "cav02-challenge-spent-01")) &&
                    !accept(valid.Replace(slot, "KMC_CAV_SPENT")) &&
                    (reload ? !accept(valid.Replace(victim, "horse")) && !accept(valid.Replace(victim, Guid.Empty.ToString()))
                            : !accept(valid.Replace(foundation, new string('a', 64)))),
                    "C02B compiled scenario, source, target, attempt, slot and archive " + input.RunId);
            }
        }
    }

    static void ChallengeChecks(object graph, BlueprintCharacterClass c, Type blueprints)
    {
        Type sampleType = K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost+ChallengeArmorSamples");
        object samples = Activator.CreateInstance(sampleType, true);
        Type ruleType = typeof(Kingmaker.RuleSystem.Rules.RuleCalculateAC);
        var attacker = (UnitEntityData)FormatterServices.GetUninitializedObject(typeof(UnitEntityData));
        var victim = (UnitEntityData)FormatterServices.GetUninitializedObject(typeof(UnitEntityData));
        Func<Kingmaker.RuleSystem.Rules.RuleCalculateAC> samePair = () =>
            new Kingmaker.RuleSystem.Rules.RuleCalculateAC(attacker, victim, default(AttackType));
        var rollAc = samePair();
        var laterAc = samePair();
        var unrelatedAc = samePair();
        var primaryThreat = Newtonsoft.Json.Linq.JArray.Parse("[{ 'id':'A', 'engaged':true },{ 'id':'B', 'engaged':true }]");
        var laterThreat = Newtonsoft.Json.Linq.JArray.Parse("[{ 'id':'A', 'engaged':false },{ 'id':'B', 'engaged':true }]");
        Check((string)InvokeOn(samples, "Status", rollAc) == "no-matching-ac-callback", "absent AC events distinguished");
        InvokeOn(samples, "Add", rollAc, primaryThreat);
        InvokeOn(samples, "Add", laterAc, laterThreat);
        Check(ReferenceEquals(InvokeOn(samples, "Find", rollAc), primaryThreat) &&
            ReferenceEquals(InvokeOn(samples, "Find", laterAc), laterThreat) &&
            InvokeOn(samples, "Find", unrelatedAc) == null, "AC samples survive interleaving without supplying an unrelated event");
        Check(ReferenceEquals(rollAc.Initiator, laterAc.Initiator) && ReferenceEquals(rollAc.Target, laterAc.Target) &&
            (string)InvokeOn(samples, "Status", unrelatedAc) == "different-ac-reference", "same actor and victim cannot supply missing AC");
        object rejected = Activator.CreateInstance(sampleType, true);
        InvokeOn(rejected, "Reject", rollAc, "command-not-active");
        Check((string)InvokeOn(rejected, "Status", rollAc) == "command-not-active" && InvokeOn(rejected, "Find", rollAc) == null &&
            (string)InvokeOn(rejected, "Status", laterAc) == "different-rejected-ac-reference",
            "filtered AC events do not supply threat observations");
        bool duplicateRefused = false;
        try { InvokeOn(samples, "Add", rollAc, laterThreat); }
        catch (InvalidOperationException) { duplicateRefused = true; }
        Check(duplicateRefused && ReferenceEquals(InvokeOn(samples, "Find", rollAc), primaryThreat), "duplicate AC never replaces the original source observation");
        object last = null;
        for (int index = 2; index < 32; index++)
        {
            last = FormatterServices.GetUninitializedObject(ruleType);
            InvokeOn(samples, "Add", last, laterThreat);
        }
        bool overflowRefused = false;
        try { InvokeOn(samples, "Add", unrelatedAc, primaryThreat); }
        catch (InvalidOperationException) { overflowRefused = true; }
        Check(overflowRefused && ReferenceEquals(InvokeOn(samples, "Find", last), laterThreat) &&
            ReferenceEquals(InvokeOn(samples, "Find", rollAc), primaryThreat) &&
            InvokeOn(samples, "Find", unrelatedAc) == null, "32 AC objects retained, 33rd refused without eviction");

        // Exercise the compiled final-control path, including its two distinct failures.
        var recordControl = K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost").GetMethod("RecordChallengeControl", F);
        foreach (var outcome in new[] { "hit", "miss", "changed" })
        {
            var beforeControl = Newtonsoft.Json.Linq.JObject.Parse("{'id':'main','features':['armour'],'featureIdentities':['aa|1||armour'],'featureCount':1,'cavalierLevel':0,'hasPet':false}");
            var afterControl = (Newtonsoft.Json.Linq.JObject)beforeControl.DeepClone();
            if (outcome == "changed") afterControl["featureIdentities"][0] = "bb|1||armour";
            var sample = new Newtonsoft.Json.Linq.JObject();
            sample["controlIdentityBefore"] = beforeControl;
            string refusal = null;
            try { recordControl.Invoke(null, new object[] { sample, afterControl, outcome != "hit" }); }
            catch (TargetInvocationException ex)
            {
                if (!(ex.InnerException is InvalidOperationException)) throw;
                refusal = ex.InnerException.Message;
            }
            Check(ReferenceEquals(sample["controlIdentityAfter"], afterControl) &&
                refusal == (outcome == "hit" ? null : outcome == "miss" ? "No secondary splash after payment" : "Main character identity changed"),
                "C02A compiled full control snapshot and deferred failure " + outcome);
        }
        Check(CavalierReceiptProbe.Fingerprint(kmc, "Lifecycle") == "14/160/6AA84AB1F6957C0A50C824313AAD3D6DCF980C99621F5296F25854E2B1268AF4",
            "Lifecycle default and populated diagnostic JSON match 341d2562");
        Check(CavalierReceiptProbe.Fingerprint(kmc, "Boundary") == "13/200/EF92CC6C28E84DA114CB7FD459BA2A76EBC3B9A23F1F028800937BC837F08EAB",
            "Boundary default and populated diagnostic JSON match 341d2562");
        Check(CavalierReceiptProbe.Fingerprint(kmc) == "28/498/15CE366035C80BBC29293E9CA808B61E4CFD279853B95D7F3A5B4E1D8FBF6059",
            "Private combat JSON names, types, ordering, null policy and populated bytes match 9a0c46d6");
        // Build the actual Harmony12 replacements against the two installed
        // selector loops. Never run a spell or a Unity frame from this detached check.
        var splash = K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost+ChallengeSplashObservation");
        var hook = (Harmony12.HarmonyInstance)splash.GetField("hooks", F).GetValue(null);
        var hookId = (string)splash.GetField("HookId", F).GetRawConstantValue();
        var apply = new[] { 0x06008FDC, 0x06008FDD }.Select(t => typeof(UnitEntityData).Module.ResolveMethod(t)).ToArray();
        try
        {
            splash.GetMethod("Install", F).Invoke(null, null);
            Check(apply.All(m => m.IsStatic && m.Name == "ApplyEffect" &&
                hook.GetPatchInfo(m).Transpilers.Count(p => p.owner == hookId) == 1) &&
                hook.GetPatchInfo(apply[0]).Prefixes.Count(p => p.owner == hookId) == 1,
                "C02A compiled projectile and actual selector enumeration observers");
        }
        finally { hook.UnpatchAll(hookId); }
        Check(apply.All(m => hook.GetPatchInfo(m) == null ||
            !hook.GetPatchInfo(m).Transpilers.Concat(hook.GetPatchInfo(m).Prefixes).Any(p => p.owner == hookId)),
            "C02A both delivery loops released");

        ChargeArchiveChecks();
        MethodInfo declared = K("KingmakerMountedCombat.Diagnostics.RuntimeRequest").GetMethod(
            "IsDeclaredCavalierCombat", BindingFlags.Static | BindingFlags.NonPublic);
        Func<string, string, bool> admits = (scenario, id) => (bool)declared.Invoke(null, new object[] { scenario, id });
        const string life = "cavalier-challenge-life";
        const string third = "cav02-challenge-life-03";
        Check(admits(life, third) && !admits(life, "cav02-challenge-life-05") &&
            !admits(life, "cav02-challenge-rules-03") && !admits("cavalier-challenge-rules", third) &&
            !admits("cavalier-challenge-fixture", third) && !admits("cavalier-challenge-fixture", "cav02-challenge-fixture-03"),
            "PRO-02A-02 historical admission and cross-selection isolation");
        foreach (var attempt in new[] {
            new[] { "cavalier-demanding-overlap", "cav02-demanding-overlap-03", "cav02-demanding-overlap-05" },
            new[] { "cavalier-demanding-overlap", "cav02-demanding-overlap-04", "cav02-demanding-overlap-05" },
            new[] { "cavalier-strike-low", "cav08-strike-low-01", "cav08-strike-low-03" },
            new[] { "cavalier-strike-low", "cav08-strike-low-02", "cav08-strike-low-03" },
            new[] { "cavalier-strike-stop", "cav08-strike-stop-01", "cav08-strike-stop-03" },
            new[] { "cavalier-strike-stop", "cav08-strike-stop-02", "cav08-strike-stop-03" },
            new[] { "cavalier-strike-ranger", "cav08-strike-ranger-01", "cav08-strike-ranger-02" },
            new[] { "cavalier-tactician-life", "cav08-tactician-life-01", "cav08-tactician-life-05" },
            new[] { "cavalier-tactician-life", "cav08-tactician-life-02", "cav08-tactician-life-05" },
            new[] { "cavalier-tactician-life", "cav08-tactician-life-03", "cav08-tactician-life-05" },
            new[] { "cavalier-tactician-life", "cav08-tactician-life-04", "cav08-tactician-life-05" },
            new[] { "cavalier-banner-aura", "cav08-banner-aura-01", "cav08-banner-aura-04" },
            new[] { "cavalier-banner-aura", "cav08-banner-aura-02", "cav08-banner-aura-04" },
            new[] { "cavalier-banner-aura", "cav08-banner-aura-03", "cav08-banner-aura-04" },
            new[] { "cavalier-strike-low", "cav02-strike-low-01", "cav02-strike-low-02" },
            new[] { "cavalier-strike-base", "cav02-strike-base-01", "cav02-strike-base-02" },
            new[] { "cavalier-strike-high", "cav02-strike-high-01", "cav02-strike-high-02" },
            new[] { "cavalier-strike-rider", "cav02-strike-rider-01", "cav02-strike-rider-03" },
            new[] { "cavalier-strike-rider", "cav02-strike-rider-02", "cav02-strike-rider-03" },
            new[] { "cavalier-strike-stop", "cav02-strike-stop-01", "cav02-strike-stop-02" },
            new[] { "cavalier-strike-pounce", "cav02-strike-pounce-01", "cav02-strike-pounce-02" },
            new[] { "cavalier-strike-save", "cav02-strike-save-01", "cav02-strike-save-07" },
            new[] { "cavalier-strike-save", "cav02-strike-save-02", "cav02-strike-save-07" },
            new[] { "cavalier-strike-save", "cav02-strike-save-03", "cav02-strike-save-07" },
            new[] { "cavalier-strike-save", "cav02-strike-save-04", "cav02-strike-save-07" },
            new[] { "cavalier-strike-save", "cav02-strike-save-05", "cav02-strike-save-07" },
            new[] { "cavalier-strike-save", "cav02-strike-save-06", "cav02-strike-save-07" },
            new[] { "cavalier-strike-miss", "cav02-strike-miss-01", "cav02-strike-miss-02" },
            new[] { "cavalier-strike-dual", "cav02-strike-dual-01", "cav02-strike-dual-02" },
            new[] { "cavalier-strike-company", "cav02-strike-company-01", "cav02-strike-company-02" },
            new[] { "cavalier-strike-ranger", "cav02-strike-ranger-01", "cav02-strike-ranger-09" },
            new[] { "cavalier-strike-ranger", "cav02-strike-ranger-02", "cav02-strike-ranger-09" },
            new[] { "cavalier-strike-ranger", "cav02-strike-ranger-03", "cav02-strike-ranger-09" },
            new[] { "cavalier-strike-ranger", "cav02-strike-ranger-04", "cav02-strike-ranger-09" },
            new[] { "cavalier-strike-ranger", "cav02-strike-ranger-05", "cav02-strike-ranger-09" },
            new[] { "cavalier-strike-ranger", "cav02-strike-ranger-06", "cav02-strike-ranger-09" },
            new[] { "cavalier-strike-ranger", "cav02-strike-ranger-07", "cav02-strike-ranger-09" },
            new[] { "cavalier-strike-ranger", "cav02-strike-ranger-08", "cav02-strike-ranger-09" },
            new[] { "cavalier-strike-foot", "cav02-strike-foot-01", "cav02-strike-foot-03" },
            new[] { "cavalier-strike-foot", "cav02-strike-foot-02", "cav02-strike-foot-03" },
            new[] { "cavalier-strike-horse", "cav02-strike-horse-01", "cav02-strike-horse-02" },
            new[] { "cavalier-challenge-mounted", "cav02-challenge-mounted-03", "cav02-challenge-mounted-05" },
            new[] { "cavalier-challenge-mounted", "cav02-challenge-mounted-04", "cav02-challenge-mounted-05" },
            new[] { "cavalier-challenge-types", "cav02-challenge-types-03", "cav02-challenge-types-08" },
            new[] { "cavalier-challenge-types", "cav02-challenge-types-04", "cav02-challenge-types-08" },
            new[] { "cavalier-challenge-types", "cav02-challenge-types-05", "cav02-challenge-types-08" },
            new[] { "cavalier-challenge-types", "cav02-challenge-types-06", "cav02-challenge-types-08" },
            new[] { "cavalier-challenge-types", "cav02-challenge-types-07", "cav02-challenge-types-08" },
            new[] { "cavalier-tactician-share", "cav03-tactician-share-01", "cav03-tactician-share-05" },
            new[] { "cavalier-tactician-share", "cav03-tactician-share-02", "cav03-tactician-share-05" },
            new[] { "cavalier-tactician-share", "cav03-tactician-share-03", "cav03-tactician-share-05" },
            new[] { "cavalier-tactician-share", "cav03-tactician-share-04", "cav03-tactician-share-05" },
            new[] { "cavalier-tactician-swift", "cav03-tactician-swift-01", "cav03-tactician-swift-03" },
            new[] { "cavalier-tactician-swift", "cav03-tactician-swift-02", "cav03-tactician-swift-03" },
            new[] { "cavalier-tactician-life", "cav03-tactician-life-01", "cav03-tactician-life-03" },
            new[] { "cavalier-tactician-life", "cav03-tactician-life-02", "cav03-tactician-life-03" },
            new[] { "cavalier-tactician-combat", "cav03-tactician-combat-01", "cav03-tactician-combat-03" },
            new[] { "cavalier-tactician-combat", "cav03-tactician-combat-02", "cav03-tactician-combat-03" },
            new[] { "cavalier-banner-aura", "cav03-banner-aura-01", "cav03-banner-aura-03" },
            new[] { "cavalier-banner-aura", "cav03-banner-aura-02", "cav03-banner-aura-03" },
            new[] { "cavalier-banner-charge", "cav03-banner-charge-01", "cav03-banner-charge-03" },
            new[] { "cavalier-banner-charge", "cav03-banner-charge-02", "cav03-banner-charge-03" },
            new[] { "cavalier-party-save", "cav03-party-save-01", "cav03-party-save-03" },
            new[] { "cavalier-party-save", "cav03-party-save-02", "cav03-party-save-03" },
            new[] { life, "cav02-challenge-life-04", "cav02-challenge-life-05" }
        })
            Check(admits(attempt[0], attempt[1]) && !admits(attempt[0], attempt[2]) &&
                !admits("cavalier-challenge-rules", attempt[1]) && !admits(attempt[0], "cav02-challenge-rules-01"),
                "exact compiled correction admission " + attempt[1]);

        BlueprintFeature feature = (BlueprintFeature)Get(graph, "Challenge");
        BlueprintAbility ability = (BlueprintAbility)Get(graph, "ChallengeAbility");
        BlueprintAbilityResource resource = (BlueprintAbilityResource)Get(graph, "ChallengeResource");
        BlueprintBuff mark = (BlueprintBuff)Get(graph, "ChallengeMark");
        BlueprintFeature demanding = (BlueprintFeature)Get(graph, "DemandingChallenge");
        Type ids = K("KingmakerMountedCombat.Domain.CavalierBlueprintIds");
        Func<string, string> guid = key => (string)ids.GetMethod("Guid", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).Invoke(null, new object[] { key });
        Check(feature.AssetGuid == guid("Challenge.Feature") && ability.AssetGuid == guid("Challenge.Ability") && resource.AssetGuid == guid("Challenge.Resource") && mark.AssetGuid == guid("Challenge.Buff"),
            "C02A-1 the four reserved Challenge identities are the registered feature, ability, resource and mark");
        MethodInfo shape = blueprints.GetMethod("ChallengeShape", BindingFlags.Static | BindingFlags.NonPublic);
        Check((bool)shape.Invoke(null, new[] { graph }), "C02A-1 the Challenge shape: L1 feature grants the ability and restores the resource; the ability spends exactly one use; one mark buff per source");
        Check(ability.ActionType == Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Swift && ability.Type == AbilityType.Extraordinary && ability.CanTargetEnemies && !ability.CanTargetFriends && !ability.CanTargetSelf,
            "C02A-1 a swift, extraordinary, enemies-only ability (the engine owns the swift action)");
        AbilityResourceLogic spend = ability.ComponentsArray.OfType<AbilityResourceLogic>().Single();
        spend.Amount = 2;
        bool refusedTwo = !(bool)shape.Invoke(null, new[] { graph });
        spend.Amount = 1;
        spend.ResourceCostIncreasingFacts.Add(ability);
        bool refusedIncrease = !(bool)shape.Invoke(null, new[] { graph });
        spend.ResourceCostIncreasingFacts.Clear();
        spend.CostIsCustom = true;
        bool refusedCustom = !(bool)shape.Invoke(null, new[] { graph });
        spend.CostIsCustom = false;
        Check(refusedTwo && refusedIncrease && refusedCustom && (bool)shape.Invoke(null, new[] { graph }),
            "C02A-1 the shape refuses an ability that would spend two uses, a cost-increasing fact or a custom cost (and accepts it restored)");
        var markHandler = mark.ComponentsArray.Single(x => x.GetType().Name == "CavalierChallengeMark");
        var demandingField = markHandler.GetType().GetField("DemandingFeature");
        Check(demanding.AssetGuid == guid("DemandingChallenge.Feature") && ReferenceEquals(demandingField.GetValue(markHandler), demanding) &&
            ReferenceEquals(Get(markHandler, "CavalierClass"), c) && markHandler.GetType().GetInterfaces().Any(i => i.IsGenericType &&
            i.Name == "ITargetRulebookHandler`1" && i.GetGenericArguments()[0].Name == "RuleCalculateAC"),
            "C02A-3 the actual target mark handles incoming AC and carries its exact level-12 feature and class");
        demandingField.SetValue(markHandler, feature);
        bool refusedWrongSource = !(bool)shape.Invoke(null, new[] { graph });
        demandingField.SetValue(markHandler, demanding);
        c.Progression.LevelEntries[10].Features.Add(demanding);
        bool refusedEarly = !(bool)shape.Invoke(null, new[] { graph });
        c.Progression.LevelEntries[10].Features.Remove(demanding);
        Check(refusedWrongSource && refusedEarly && (bool)shape.Invoke(null, new[] { graph }),
            "C02A-3 the built graph refuses an unrelated source or an extra grant at level 11");
        Check(mark.Stacking == StackingType.Stack, "C02A-1 the mark stacks per source: a second cavalier's mark never replaces the first");
        FieldInfo amountField = typeof(BlueprintAbilityResource).GetField("m_MaxAmount", F);
        object amount = amountField.GetValue(resource);
        Func<string, object> field = name => amount.GetType().GetField(name).GetValue(amount);
        BlueprintCharacterClass[] classDiv = (BlueprintCharacterClass[])field("ClassDiv");
        bool formula = (int)field("BaseValue") == 1 && (bool)field("IncreasedByLevelStartPlusDivStep") && !(bool)field("IncreasedByLevel") && !(bool)field("IncreasedByStat") &&
            (int)field("StartingLevel") == 4 && (int)field("StartingIncrease") == 1 && (int)field("LevelStep") == 3 && (int)field("PerStepIncrease") == 1 &&
            (int)field("MinClassLevelIncrease") == 0 && (float)field("OtherClassesModifier") == 0f && classDiv.Length == 1 && ReferenceEquals(classDiv[0], c) &&
            ((BlueprintArchetype[])field("ArchetypesDiv")).Length == 0 && ((BlueprintCharacterClass[])field("Class")).Length == 0 &&
            !(bool)typeof(BlueprintAbilityResource).GetField("m_UseMax", F).GetValue(resource);
        Check(formula, "C02A-1 the resource is the native class-level step formula over the Cavalier class alone (1 + max(1 + (L - 4) / 3, 0) from L4), unclamped");
        Type rules = K("KingmakerMountedCombat.Domain.CavalierChallengeRules");
        MethodInfo daily = rules.GetMethod("DailyUses", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        bool table = true;
        for (int level = 1; level <= 20; level++)
        {
            int native = (int)field("BaseValue");
            if ((int)field("StartingLevel") <= level)
                native += Math.Max((int)field("StartingIncrease") + (int)field("PerStepIncrease") * (level - (int)field("StartingLevel")) / (int)field("LevelStep"), (int)field("MinClassLevelIncrease"));
            table &= native == (int)daily.Invoke(null, new object[] { level });
        }
        Check(table, "C02A-1 that formula read from the built resource yields the charter's daily uses at every level 1-20 (1, 2 at 4, 3 at 7, 7 at 19)");
        IDictionary<string, string> text = (IDictionary<string, string>)Get(K("KingmakerMountedCombat.Integration.CavalierChallengeBlueprints"), "EnglishText");
        Check(text.ContainsKey("KMC.Cavalier.Challenge.Name") && text.ContainsKey("KMC.Cavalier.Challenge.Description"), "C02A-1 the Challenge has its own text");
    }

    // The engine session, entity enumeration and removal queue are process-local substitutes. The compiled
    // service and the live fact callbacks execute in their normal order on genuine native Buff objects.
    static GameLogicComponent ChallengeMarkInstance(BlueprintBuff blueprint, UnitEntityData caster, UnitEntityData target)
    {
        var context = (MechanicsContext)FormatterServices.GetUninitializedObject(typeof(MechanicsContext));
        typeof(MechanicsContext).GetField("m_CasterReference", F).SetValue(context, Ref(caster, caster.UniqueId));
        var buff = (Buff)FormatterServices.GetUninitializedObject(typeof(Buff));
        typeof(Buff).GetField("m_Context", F).SetValue(buff, context);
        typeof(Fact).GetField("Blueprint", F).SetValue(buff, blueprint);
        typeof(OwnedFact<UnitDescriptor>).GetProperty("Owner", F).GetSetMethod(true).Invoke(buff, new object[] { target.Descriptor });
        var component = (GameLogicComponent)NewNative(blueprint.ComponentsArray.Single().GetType(), null);
        component.Fact = buff;
        SetMember(component, "Owner", target.Descriptor);
        typeof(Fact).GetField("m_Components", F).SetValue(buff, new List<GameLogicComponent> { component });
        target.Descriptor.Buffs.RawFacts.Add(buff);
        return component;
    }

    // The detached process has no fog renderer, unit groups, turn controller or service caster.
    // Narrow adapters for those engine reads leave the compiled Challenge target checker, registered
    // native resource-cost provider and swift cooldown predicate on the accepted path.
    static UnitEntityData guardCaster, guardFoe;
    static bool guardVisible;
    public static bool GuardVisible(Kingmaker.EntitySystem.EntityDataBase __instance, ref bool __result)
    { __result = ReferenceEquals(__instance, guardFoe) && guardVisible; return false; }
    public static bool GuardHostile(UnitEntityData __instance, ref bool __result)
    { __result = ReferenceEquals(__instance, guardCaster); return false; }
    public static bool GuardPlayer(UnitEntityData __instance, ref bool __result)
    { __result = ReferenceEquals(__instance, guardCaster); return false; }
    public static bool GuardRealtime(ref bool __result) { __result = false; return false; }
    public static bool GuardCastAvailability(AbilityData __instance, ref bool __result)
    {
        __result = __instance.Blueprint.AvailabilityProviders.All(provider => provider.IsAvailableFor(__instance));
        return false;
    }

    static void GuardEngineRead(Harmony12.HarmonyInstance harmony, MethodInfo method, string adapter)
    {
        if (method == null) throw new MissingMethodException(adapter);
        harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod(adapter, F)), null, null);
    }

    // Execute both installed cooldown writers on detached native objects. Only the diagnostic
    // frame clock is supplied here. GuardChecks already selected native real-time mode.
    static void DebitWriterChecks(UnitUseAbility command, BlueprintAbilityResource resource, UnitEntityData caster, UnitEntityData target)
    {
        var controllerType = typeof(Kingmaker.Controllers.Units.UnitActionController);
        var controller = FormatterServices.GetUninitializedObject(controllerType);
        var realtime = controllerType.GetMethod("UpdateCooldowns", F, null, new[] { typeof(UnitCommand) }, null);
        var actorWriter = typeof(UnitEntityData).GetMethod("UpdateCooldowns", F, null, new[] { typeof(UnitCommand) }, null);
        var cooldown = caster.CombatState.Cooldown;
        var other = (UnitUseAbility)typeof(object).GetMethod("MemberwiseClone", F).Invoke(command, null);
        var probeType = K("KingmakerMountedCombat.Diagnostics.CavalierChallengeDebitObservation");
        typeof(UnitCombatState).GetField("m_InCombat", F).SetValue(caster.CombatState, true);
        var observer = (IDisposable)Activator.CreateInstance(probeType, F, null,
            new object[] { command, resource, (Func<int>)(() => 91) }, null);
        var rows = (Newtonsoft.Json.Linq.JArray)Get(observer, "Boundaries");
        try
        {
            cooldown.SwiftAction = 0;
            realtime.Invoke(controller, new object[] { other });
            Check(cooldown.SwiftAction > 0 && rows.Count == 0, "C02A an unrelated swift on the same actor writes its own cooldown without producing a Challenge debit");
            foreach (var writer in new[] { realtime, actorWriter })
            {
                cooldown.SwiftAction = 0;
                int count = rows.Count;
                writer.Invoke(writer == realtime ? controller : caster, new object[] { command });
                var row = rows.Last;
                Check(rows.Count == count + 1 && (string)row["kind"] == "swift" && (string)row["token"] == "0600c3bb" &&
                    (string)row["writer"] == writer.MetadataToken.ToString("x8") && (float)row["before"] == 0 &&
                    (float)row["value"] == cooldown.SwiftAction && (float)row["after"] == cooldown.SwiftAction && cooldown.SwiftAction > 0 &&
                    (int)row["command"] == System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(command) &&
                    (string)row["actor"] == caster.UniqueId && (string)row["target"] == target.UniqueId && (int)row["frame"] == 91,
                    "C02A the installed " + writer.DeclaringType.Name + " writer records exactly its original swift setter and returned value");
            }
            Check(((Newtonsoft.Json.Linq.JArray)Get(observer, "Errors")).Count == 0, "C02A the attached debit observer reports no boundary faults");
        }
        finally { observer.Dispose(); }
        cooldown.SwiftAction = 0;
        realtime.Invoke(controller, new object[] { command });
        Check(cooldown.SwiftAction > 0 && rows.Count == 2, "C02A observer disposal leaves the native swift write active without collecting later commands");
        cooldown.SwiftAction = 0;
        typeof(UnitCombatState).GetField("m_InCombat", F).SetValue(caster.CombatState, false);
    }

    static void GuardChecks(object graph, UnitEntityData caster, UnitEntityData target)
    {
        var ability = (BlueprintAbility)Get(graph, "ChallengeAbility");
        var mark = (BlueprintBuff)Get(graph, "ChallengeMark");
        var resource = (BlueprintAbilityResource)Get(graph, "ChallengeResource");
        var cast = (AbilityData)FormatterServices.GetUninitializedObject(typeof(AbilityData));
        typeof(AbilityData).GetField("Blueprint", F).SetValue(cast, ability);
        typeof(AbilityData).GetField("Caster", F).SetValue(cast, caster.Descriptor);
        var cmd = (UnitUseAbility)FormatterServices.GetUninitializedObject(typeof(UnitUseAbility));
        typeof(UnitUseAbility).GetField("Spell", F).SetValue(cmd, cast);
        typeof(UnitCommand).GetProperty("Executor", F).GetSetMethod(true).Invoke(cmd, new object[] { caster });
        typeof(UnitCommand).GetField("<Type>k__BackingField", F).SetValue(cmd, UnitCommand.CommandType.Swift);
        typeof(UnitCommand).GetProperty("Target", F).GetSetMethod(true).Invoke(cmd, new object[] { new Kingmaker.Utility.TargetWrapper(target) });
        typeof(Kingmaker.EntitySystem.EntityDataBase).GetField("m_IsInGame", F).SetValue(target, true);
        var resources = new UnitAbilityResourceCollection(caster.Descriptor);
        typeof(UnitDescriptor).GetField("Resources", F).SetValue(caster.Descriptor, resources);
        var entry = new UnitAbilityResource(resource);
        ((IDictionary)Get(resources, "m_Resources")).Add(resource, entry);
        SetMember(entry, "Amount", 1);
        var combat = (UnitCombatState)FormatterServices.GetUninitializedObject(typeof(UnitCombatState));
        var cooldown = new UnitCombatState.Cooldowns();
        typeof(UnitCombatState).GetField("Cooldown", F).SetValue(combat, cooldown);
        typeof(UnitCombatState).GetField("Unit", F).SetValue(combat, caster);
        typeof(UnitEntityData).GetProperty("CombatState", F).GetSetMethod(true).Invoke(caster, new object[] { combat });
        var postfix = K("KingmakerMountedCombat.Integration.MountedPatchController").GetNestedType("PatchMethods", F)
            .GetMethod("CavalierChallengeShouldInterruptPostfix", F);
        Func<bool, bool> interrupted = native => {
            var args = new object[] { cmd, native };
            postfix.Invoke(null, args);
            return (bool)args[1];
        };
        guardCaster = caster; guardFoe = target; guardVisible = true;
        var patches = Harmony12.HarmonyInstance.Create("probe.cavalier.guard");
        try
        {
            GuardEngineRead(patches, typeof(Kingmaker.EntitySystem.EntityDataBase).GetProperty("IsVisibleForPlayer", F).GetGetMethod(true), "GuardVisible");
            GuardEngineRead(patches, typeof(UnitEntityData).GetMethod("IsEnemy", new[] { typeof(UnitEntityData) }), "GuardHostile");
            GuardEngineRead(patches, typeof(UnitEntityData).GetMethod("CanAttack", new[] { typeof(UnitEntityData) }), "GuardHostile");
            GuardEngineRead(patches, typeof(UnitEntityData).GetProperty("IsPlayerFaction", F).GetGetMethod(true), "GuardPlayer");
            GuardEngineRead(patches, typeof(AbilityData).GetProperty("IsAvailableForCast", F).GetGetMethod(true), "GuardCastAvailability");
            GuardEngineRead(patches, typeof(TurnBased.Controllers.CombatController).GetMethod("IsInTurnBasedCombat", F), "GuardRealtime");
            Check(!interrupted(false), "C02A-1 postfix admits a legal exact Challenge with a matching executor, visible foe, one use and a ready swift");
            Check(interrupted(true), "C02A-1 postfix preserves an existing native interruption on the legal Challenge");
            guardVisible = false;
            Check(interrupted(false), "C02A-1 losing visibility makes the actual target checker refuse the admitted command");
            guardVisible = true;
            var activeMark = ChallengeMarkInstance(mark, caster, target);
            InvokeOn(activeMark, "OnFactActivate");
            Check(interrupted(false), "C02A-1 the active native mark prevents a second Challenge at the guard");
            InvokeOn(activeMark, "OnFactDeactivate");
            target.Descriptor.Buffs.RawFacts.Remove(activeMark.Fact);
            SetMember(entry, "Amount", 0);
            Check(interrupted(false), "C02A-1 zero native uses makes the registered cost provider refuse the same command");
            SetMember(entry, "Amount", 1);
            cooldown.SwiftAction = 6f;
            Check(interrupted(false), "C02A-1 the native swift cooldown refuses the otherwise available command");
            typeof(UnitCommand).GetProperty("IsActed", F).GetSetMethod(true).Invoke(cmd, new object[] { true });
            Check(!interrupted(false), "C02A-1 a command already acted keeps its native result despite the spent swift");
            typeof(UnitCommand).GetProperty("IsActed", F).GetSetMethod(true).Invoke(cmd, new object[] { false });
            typeof(AbilityData).GetField("Blueprint", F).SetValue(cast, New<BlueprintAbility>("UnrelatedAbility"));
            Check(!interrupted(false), "C02A-1 an unrelated ability with the same unavailable swift keeps its native result");
            typeof(AbilityData).GetField("Blueprint", F).SetValue(cast, ability);
            cooldown.SwiftAction = 0f;
            Check(!interrupted(false), "C02A-1 removing the invalidations admits the original exact command again");
            DebitWriterChecks(cmd, resource, caster, target);
        }
        finally { patches.UnpatchAll("probe.cavalier.guard"); guardCaster = null; guardFoe = null; }
    }

    static Func<T> GraphReader<T>(T graph) { return () => graph; }

    // Sprint 03A: the Tactician blueprints as registration builds them, refusal of malformed native teamwork inputs, and which share
    // variants and forms a caster sees. Offline: detached units with the native feature collection and selection data, no engine.
    static UnitDescriptor Picked(UnitDescriptor unit, BlueprintFeatureSelection selection, int level, BlueprintFeature feat)
    {
        FieldInfo map = typeof(UnitProgressionData).GetField("m_Selections", F);
        if (map.GetValue(unit.Progression) == null) map.SetValue(unit.Progression, new Dictionary<BlueprintFeatureSelection, FeatureSelectionData>());
        unit.Progression.AddSelection(selection, level, feat);
        return unit;
    }

    public static int RunTactician(Assembly product)
    {
        kmc = product;
        Type unity = typeof(BlueprintFeature);
        while (unity.FullName != "UnityEngine.Object") unity = unity.BaseType;
        cachedPtr = unity.GetField("m_CachedPtr", F);
        Type ids = K("KingmakerMountedCombat.Domain.CavalierBlueprintIds");
        Type keys = K("KingmakerMountedCombat.Domain.CavalierTacticianFeats");
        string[] featKeys = (string[])Get(keys, "Keys");

        // Malformed native teamwork inputs never refuse registration (a save that names the class must load): the class registers,
        // the affected feat is not offered, and the private publication is refused with the problem named.
        Func<Action<Natives>, string, string> malformed = (mutate, problem) =>
        {
            Natives m = NativeLibrary(); mutate(m);
            string offer = OfferRefusal(m);
            object g = lastOfferGraph;
            BlueprintFeature[] derived = g == null ? null : (BlueprintFeature[])Get(g, "TeamworkFeats");
            BlueprintFeatureSelection pick = g == null ? null : (BlueprintFeatureSelection)Get(g, "TacticianSelection");
            return offer != null && !offer.StartsWith("NOT REGISTERED") && offer.Contains(problem) && derived != null && derived.Count(f => f == null) == 1 &&
                pick.AllFeatures.Length == 10 ? null : (offer ?? "OFFERED");
        };
        string bad = malformed(m => m.Vanguard.ComponentsArray.OfType<AbilityVariants>().Single().Variants = m.VanguardVariants.Skip(1).ToArray(), "no longer lists its Outflank variant");
        Check(bad == null, "C03A-1 a Vanguard list missing a native variant still registers the class, offers the other ten feats and refuses publication (" + bad + ")");
        bad = malformed(m => m.Teamwork[3].Groups = new[] { FeatureGroup.Feat, FeatureGroup.CombatFeat }, "ShieldedCaster variant does not name one rank-1 native teamwork feat");
        Check(bad == null, "C03A-1 a variant naming a non-teamwork feat leaves that feat unoffered and refuses publication (" + bad + ")");
        bad = malformed(m => m.VanguardVariants[1].ComponentsArray.OfType<AbilityShowIfCasterHasFact>().Single().UnitFact = m.Teamwork[0], "names the same teamwork feat");
        Check(bad == null, "C03A-1 two variants naming one feat leave the duplicate unoffered and refuse publication (" + bad + ")");
        bad = malformed(m => m.Teamwork[Array.IndexOf(featKeys, "ShakeItOff")].Ranks = 2, "ShakeItOff variant does not name one rank-1");
        Check(bad == null, "C03A-3 a teamwork feat with more than one rank is not offered and refuses publication (" + bad + ")");
        bad = malformed(m => m.Teamwork[Array.IndexOf(featKeys, "AlliedSpellcaster")].Groups = new FeatureGroup[0], "AlliedSpellcaster variant does not name one rank-1 native teamwork feat");
        Check(bad == null, "C03A-1 one of the eleven shaped like Volley Fire (no feature group) is not offered and refuses publication (" + bad + ")");

        // The native 2.1.7b shape: the base lists twelve variants and the twelfth names VolleyFireFeature, which is no teamwork feat.
        // Publication succeeds with exactly the eleven; the Volley Fire variant is never read, offered or shared.
        Natives shaped = NativeLibrary();
        AbilityVariants shapedList = shaped.Vanguard.ComponentsArray.OfType<AbilityVariants>().Single();
        string shapedOffer = OfferRefusal(shaped);
        object shapedGraph = lastOfferGraph;
        BlueprintFeature[] shapedFeats = shapedGraph == null ? null : (BlueprintFeature[])Get(shapedGraph, "TeamworkFeats");
        Check(featKeys.Length == 11 && !featKeys.Contains("VolleyFire") && shapedList.Variants.Length == 12 && ReferenceEquals(shapedList.Variants[11], shaped.VolleyFireVariant) &&
            shaped.VolleyFire.Groups.Length == 0 && shaped.VolleyFire.Ranks == 1 && shaped.VolleyFire.ComponentsArray.OfType<AuraFeatureComponent>().Count() == 1 &&
            !shaped.TeamworkSelection.AllFeatures.Contains(shaped.VolleyFire) && shaped.TeamworkSelection.AllFeatures.SequenceEqual(shaped.Teamwork),
            "C03A-1 the synthetic natives model 2.1.7b: twelve Vanguard variants, Volley Fire's feat ungrouped with an aura and outside the teamwork selection of eleven");
        Check(shapedOffer == null && shapedFeats != null && shapedFeats.SequenceEqual(shaped.Teamwork),
            "C03A-1 with the native Volley Fire shape the Tactician publishes with exactly the eleven native teamwork feats (" + (shapedOffer ?? "published") + ")");
        Natives withoutVolley = NativeLibrary();
        withoutVolley.Vanguard.ComponentsArray.OfType<AbilityVariants>().Single().Variants = withoutVolley.VanguardVariants.Take(11).ToArray();
        string withoutVolleyOffer = OfferRefusal(withoutVolley);
        Check(withoutVolleyOffer == null, "C03A-1 the Volley Fire variant is never read: a base without it publishes the same eleven (" + (withoutVolleyOffer ?? "published") + ")");

        Natives n = NativeLibrary();
        object graph = Register(n.ById, n.All);
        var cls = (BlueprintCharacterClass)Get(graph, "Class");
        var tactician = (BlueprintFeature)Get(graph, "Tactician");
        var greater = (BlueprintFeature)Get(graph, "GreaterTactician");
        var master = (BlueprintFeature)Get(graph, "MasterTactician");
        var selection = (BlueprintFeatureSelection)Get(graph, "TacticianSelection");
        var standard = (BlueprintAbility)Get(graph, "TacticianAbility");
        var swift = (BlueprintAbility)Get(graph, "TacticianSwiftAbility");
        var shares = (BlueprintBuff[])Get(graph, "TacticianShares");
        var resource = (BlueprintAbilityResource)Get(graph, "TacticianResource");
        Check(selection.AllFeatures.SequenceEqual(n.Teamwork) && selection.Features.SequenceEqual(n.Teamwork) && selection.AllFeatures.Length == 11 && selection.Obligatory && !selection.IgnorePrerequisites &&
            selection.Mode == SelectionMode.Default, "C03A-1 the Tactician selection offers exactly the eleven native teamwork feats, honouring their prerequisites, one pick each");
        LevelEntry[] entries = ((BlueprintProgression)Get(graph, "Progression")).LevelEntries;
        Check(new[] { 1, 9, 17 }.All(level => entries[level - 1].Features.Count(f => ReferenceEquals(f, selection)) == 1) &&
            entries.Sum(e => e.Features.Count(f => ReferenceEquals(f, selection))) == 3 && entries[0].Features.Contains(tactician) &&
            entries[8].Features.Contains(greater) && entries[16].Features.Contains(master), "C03A-1 picks at 1, 9 and 17 (1, 2 and 3 in total) with Tactician, Greater and Master Tactician");
        string[] expectedIds = featKeys.SelectMany(k => new[] { "Tactician." + k + ".Standard", "Tactician." + k + ".Swift", "Tactician." + k + ".Buff" }).ToArray();
        var variants = standard.ComponentsArray.OfType<AbilityVariants>().Single().Variants.Concat(swift.ComponentsArray.OfType<AbilityVariants>().Single().Variants).ToArray();
        Check(variants.Length == 22 && shares.Length == 11 && variants.Select(v => v.AssetGuid).Concat(shares.Select(b => b.AssetGuid)).OrderBy(g => g, StringComparer.Ordinal)
            .SequenceEqual(expectedIds.Select(k => (string)Invoke(ids, "Guid", k)).OrderBy(g => g, StringComparer.Ordinal)), "C03A-1 every share variant and share buff carries its own stable identity");
        Check(standard.ActionType == UnitCommandType(standard) && standard.ActionType == Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Standard &&
            swift.ActionType == Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Swift && variants.Take(11).All(v => v.ActionType == standard.ActionType) && variants.Skip(11).All(v => v.ActionType == swift.ActionType),
            "C03A-2 the standard form and its variants are standard actions; the swift form and its variants are swift");
        Check(shares.All(b => b.Stacking == StackingType.Stack && b.IsClassFeature), "C03A-3 one share buff per source (stacking by source, never replacing another caster's share)");
        Check(variants.All(v => v.ComponentsArray.OfType<AbilityResourceLogic>().Single().IsSpendResource && ReferenceEquals(v.ComponentsArray.OfType<AbilityResourceLogic>().Single().RequiredResource, resource)),
            "C03A-2 every variant spends one use of the one common pool");
        string[] volleyIds = { "Tactician.VolleyFire.Standard", "Tactician.VolleyFire.Swift", "Tactician.VolleyFire.Buff" };
        Check(!selection.AllFeatures.Contains(n.VolleyFire) && !selection.Features.Contains(n.VolleyFire) &&
            variants.All(v => v.ComponentsArray.All(c => !c.GetType().GetFields(F).Any(f => !f.IsStatic && ReferenceEquals(f.GetValue(c), n.VolleyFire)))) &&
            shares.All(b => b.ComponentsArray.All(c => !c.GetType().GetFields(F).Any(f => !f.IsStatic && ReferenceEquals(f.GetValue(c), n.VolleyFire)))) &&
            volleyIds.All(k => !Ids(true).Contains((string)Invoke(ids, "Guid", k)) && Ids(false).Contains((string)Invoke(ids, "Guid", k)) && !n.ById.ContainsKey((string)Invoke(ids, "Guid", k))),
            "C03A-1 Volley Fire is neither offered nor shared: no pick, variant or share buff names it, and its three retired identities stay reserved and unregistered");

        var service = K("KingmakerMountedCombat.Integration.CavalierChallengeService");
        var readGraph = typeof(CavalierChassisProbe).GetMethod("GraphReader", F).MakeGenericMethod(graph.GetType()).Invoke(null, new[] { graph });
        Invoke(service, "Start", new object[] { new Action<string>(Console.WriteLine), readGraph, new Func<object>(() => null),
            new Func<IEnumerable<UnitEntityData>>(() => new UnitEntityData[0]), new Action<Buff>(b => { }) });
        try
        {
            Type earned = K("KingmakerMountedCombat.Integration.CavalierTacticianEarned");
            Func<BlueprintAbility, UnitEntityData, bool> sees = (variant, caster) => (bool)earned.GetMethod("CorrectCaster").Invoke(variant.ComponentsArray.First(c => c.GetType() == earned), new object[] { caster });
            Type form = K("KingmakerMountedCombat.Integration.CavalierTacticianForm");
            Func<bool, UnitDescriptor, bool> inForm = (isSwift, unit) => (bool)form.GetMethod("InForm", F).Invoke(null, new object[] { unit, isSwift, greater });
            BlueprintFeature outflank = n.Teamwork[0], precise = n.Teamwork[Array.IndexOf(featKeys, "PreciseStrike")];
            BlueprintAbility stdOutflank = variants[0], swiftOutflank = variants[featKeys.Length], stdPrecise = variants[Array.IndexOf(featKeys, "PreciseStrike")];

            UnitEntityData l1 = Entity(Picked(Unit(n.Human, false, cls, 1, tactician, outflank), selection, 1, outflank), "tactician-l1");
            Check(sees(stdOutflank, l1) && !sees(stdPrecise, l1), "C03A-1 an L1 Cavalier sees the variant of the feat it earned and no other");
            Check(inForm(false, l1.Descriptor) && !inForm(true, l1.Descriptor) && !sees(swiftOutflank, l1), "C03A-2 through level 8 only the standard form is offered");
            UnitEntityData l9 = Entity(Picked(Picked(Unit(n.Human, false, cls, 9, tactician, greater, outflank, precise), selection, 1, outflank), selection, 9, precise), "tactician-l9");
            Check(sees(swiftOutflank, l9) && !sees(stdOutflank, l9) && inForm(true, l9.Descriptor) && !inForm(false, l9.Descriptor), "C03A-2 from Greater Tactician only the swift form is offered, never both");
            Check(sees(variants[featKeys.Length + Array.IndexOf(featKeys, "PreciseStrike")], l9), "C03A-1 the second earned pick (level 9) has its own swift variant");
            UnitEntityData other = Entity(Picked(Unit(n.Human, false, cls, 1, tactician, outflank), n.CombatPick, 1, outflank), "tactician-other-source");
            Check(!sees(stdOutflank, other), "C03A-1 a teamwork feat learned through another selection alone confers no share variant");
            UnitEntityData lost = Entity(Picked(Unit(n.Human, false, cls, 1, tactician), selection, 1, outflank), "tactician-lost-pick");
            Check(!sees(stdOutflank, lost), "C03A-1 a pick whose feat is gone (level loss or respec) removes its variant");
            UnitDescriptor plain = Unit(n.Human, false, null, 0, outflank);
            typeof(UnitProgressionData).GetField("m_Selections", F).SetValue(plain.Progression, new Dictionary<BlueprintFeatureSelection, FeatureSelectionData>());
            UnitEntityData stranger = Entity(plain, "tactician-not-cavalier");
            Check(!sees(stdOutflank, stranger), "C03A-1 a non-Cavalier holding the feat sees no share variant");
            IndependentGrantChecks(K("KingmakerMountedCombat.Integration.CavalierTacticianService"), n.Human, outflank, precise);
            PersistenceChecks(K("KingmakerMountedCombat.Integration.CavalierTacticianService"), n, shares[0], outflank, "$KMC_Cavalier_Tactician_Share_" + featKeys[0]);
        }
        finally { Invoke(service, "Stop", (BlueprintBuff)Get(graph, "ChallengeMark")); }
        Console.WriteLine("CAVALIER TACTICIAN REGISTRATION PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }
    static Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType UnitCommandType(BlueprintAbility ability) { return ability.ActionType; }

    // Sprint 03B: the Banner chain as registration builds it, the level entries, and the borrowed native ring (present or absent).
    public static int RunBanner(Assembly product)
    {
        kmc = product;
        Type unity = typeof(BlueprintFeature);
        while (unity.FullName != "UnityEngine.Object") unity = unity.BaseType;
        cachedPtr = unity.GetField("m_CachedPtr", F);
        Type ids = K("KingmakerMountedCombat.Domain.CavalierBlueprintIds");
        Type banner = K("KingmakerMountedCombat.Integration.CavalierBannerBlueprints");
        Natives n = NativeLibrary();
        object graph = Register(n.ById, n.All);
        var cls = (BlueprintCharacterClass)Get(graph, "Class");
        var feature = (BlueprintFeature)Get(graph, "Banner");
        var greater = (BlueprintFeature)Get(graph, "GreaterBanner");
        var aura = (BlueprintBuff)Get(graph, "BannerAura");
        var area = (Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbilityAreaEffect)Get(graph, "BannerArea");
        var effect = (BlueprintBuff)Get(graph, "BannerEffect");
        Check(feature.AssetGuid == (string)Invoke(ids, "Guid", "Banner.Feature") && greater.AssetGuid == (string)Invoke(ids, "Guid", "GreaterBanner.Feature") &&
            aura.AssetGuid == (string)Invoke(ids, "Guid", "Banner.AuraBuff") && area.AssetGuid == (string)Invoke(ids, "Guid", "Banner.Area") &&
            effect.AssetGuid == (string)Invoke(ids, "Guid", "Banner.EffectBuff"), "C03B-1 every Banner blueprint carries its own stable identity");
        var keep = feature.ComponentsArray.OfType<AuraFeatureComponent>().Single();
        var spawn = aura.ComponentsArray.OfType<Kingmaker.UnitLogic.Buffs.Components.AddAreaEffect>().Single();
        var member = area.ComponentsArray.OfType<Kingmaker.UnitLogic.Abilities.Components.AreaEffects.AbilityAreaEffectBuff>().Single();
        Check(ReferenceEquals(keep.Buff, aura) && ReferenceEquals(spawn.AreaEffect, area) && ReferenceEquals(member.Buff, effect),
            "C03B-2 the feature keeps the aura on its conscious owner (native AuraFeatureComponent), the aura spawns the area, the area gives the effect");
        Check(area.Shape == Kingmaker.UnitLogic.Abilities.Blueprints.AreaEffectShape.Cylinder && Math.Abs(area.Size.Value - 60f) < 0.001f && !area.AffectEnemies && !area.AggroEnemies,
            "C03B-2 a 60-foot native area that never affects or aggroes enemies (native footprint and line-of-sight membership)");
        Check(effect.Stacking == StackingType.Stack && ReferenceEquals(effect.ComponentsArray.Single().GetType().GetField("CavalierClass").GetValue(effect.ComponentsArray.Single()), cls),
            "C03B-2 one member effect per source (two Banners stay separate; native morale applies the higher)");
        Check(greater.ComponentsArray.Length == 0 && ReferenceEquals(effect.ComponentsArray.Single().GetType().GetField("GreaterBanner").GetValue(effect.ComponentsArray.Single()), greater),
            "C03B-1 Greater Banner is passive: the effect reads the source's level and its actual Greater Banner feature");
        Check(member.Condition.Conditions.Length == 1 && member.Condition.Conditions[0] is Kingmaker.UnitLogic.Mechanics.Conditions.ContextConditionIsAlly,
            "C03B-2 only the source's allies (the source included) enter as members; hostiles and neutrals receive no Banner buff");
        LevelEntry[] entries = ((BlueprintProgression)Get(graph, "Progression")).LevelEntries;
        Check(entries.Sum(e => e.Features.Count(f => ReferenceEquals(f, feature))) == 1 && entries[4].Features.Contains(feature) &&
            entries.Sum(e => e.Features.Count(f => ReferenceEquals(f, greater))) == 1 && entries[13].Features.Contains(greater) && !entries[3].Features.Contains(feature),
            "C03B-1 the Banner at 5 (not 4) and Greater Banner at 14, each once");
        var warnings = (List<string>)Get(graph, "Warnings");
        Check(string.IsNullOrEmpty(area.Fx.AssetId) && !warnings.Any(w => w.IndexOf("Banner", StringComparison.Ordinal) >= 0) &&
            K("KingmakerMountedCombat.Integration.CavalierBannerBlueprints").GetField("AuraFxDonorBuffGuid", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public) == null,
            "C03B-2 the Banner area draws no ring and borrows no native asset (2.1.7b has no native 60-foot ring; its Aura of Greater Courage area has none)");
        // C03B-3, offline: the native components the product carries, run on detached objects (real native IL, no engine).
        // Area exit and the end of the aura buff (death, dismissal, respec) both end the area the aura holds and forget it.
        FieldInfo held = typeof(Kingmaker.UnitLogic.Buffs.Components.AddAreaEffect).GetField("m_AreaEffectInstance", F);
        foreach (string end in new[] { "OnAreaBeginUnloading", "OnFactDeactivate" })
        {
            var live = (AreaEffectEntityData)FormatterServices.GetUninitializedObject(typeof(AreaEffectEntityData));
            bool open = !live.IsEnded;
            held.SetValue(spawn, live);
            InvokeOn(spawn, end);
            Check(open && live.IsEnded && held.GetValue(spawn) == null, "C03B-3 offline: the Banner aura's native " + end + " ends its area and keeps no reference (a later area load spawns a new one)");
        }
        Check(!effect.StayOnDeath && !aura.StayOnDeath && feature.IsClassFeature && greater.IsClassFeature,
            "C03B-3 offline: neither Banner buff stays on a dead unit, and the features are class features (the native respec never copies them)");
        // The bonus component on the real native rulebook bus: subscribed once however often it starts, gone once stopped; counted by
        // the driver's own listener census.
        var rules = effect.ComponentsArray.OfType<GameLogicComponent>().Single();
        var bearer = (UnitEntityData)FormatterServices.GetUninitializedObject(typeof(UnitEntityData));
        var bearerDescriptor = (UnitDescriptor)FormatterServices.GetUninitializedObject(typeof(UnitDescriptor));
        typeof(UnitDescriptor).GetProperty("Unit", F).GetSetMethod(true).Invoke(bearerDescriptor, new object[] { bearer });
        var worn = (Buff)FormatterServices.GetUninitializedObject(typeof(Buff));
        typeof(OwnedFact<UnitDescriptor>).GetProperty("Owner", F).GetSetMethod(true).Invoke(worn, new object[] { bearerDescriptor });
        SetMember(rules, "Fact", worn);
        Type runtimeHost = K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost");
        Func<string> census = () => { var c = (JObject)Invoke(runtimeHost, "BannerListeners", bearer); return (int)c["save"] + "/" + (int)c["attack"]; };
        string none = census();
        rules.StartListenEvents(); rules.StartListenEvents();
        string once = census();
        rules.StopListenEvents();
        Check(none == "0/0" && once == "1/1" && census() == "0/0", "C03B-3 offline: one Banner listener per rule on the native bus after a repeated start, none after the stop (" + none + ", " + once + ")");
        // Native dispels of magic take only buffs from spells (m_BuffType FromSpells); neither Banner buff nor any Tactician share is one.
        Check(!effect.IsFromSpell && !aura.IsFromSpell && ((IEnumerable<BlueprintBuff>)Get(graph, "TacticianShares")).All(b => !b.IsFromSpell),
            "C03B-3 offline: the Banner buffs and the Tactician shares are not from spells (no native targeted dispel takes them)");
        Func<BlueprintUnitFact, object> iconOf = fact => typeof(BlueprintUnitFact).GetField("m_Icon", F).GetValue(fact);
        object nativeIcon = iconOf(n.IconDonor);
        Check(nativeIcon != null && new BlueprintUnitFact[] { feature, greater, aura, effect }.All(fact => ReferenceEquals(iconOf(fact), nativeIcon)) &&
            typeof(BlueprintCharacterClass).GetField("m_Icon", F).GetValue(n.Fighter) == null && !effect.IsHiddenInUI && aura.IsHiddenInUI && !aura.StayOnDeath,
            "life-01: the Banner, its aura and its member effect carry the native Aura of Courage icon (a native class has none to borrow); only the member effect is shown, so its source shows one");
        Natives bare = NativeLibrary();
        bare.ById.Remove((string)Get(banner, "IconDonorGuid")); bare.All.Remove(bare.IconDonor);
        object without = Register(bare.ById, bare.All);
        Check(iconOf((BlueprintBuff)Get(without, "BannerEffect")) == null && ((List<string>)Get(without, "Warnings")).Any(w => w.Contains((string)Get(banner, "IconDonorGuid"))),
            "a missing icon donor is reported and never refuses the class");
        BannerAreaChecks(n, cls, area, effect, rules);
        Console.WriteLine("CAVALIER BANNER REGISTRATION PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }

    // R3.2: the production bonus on a genuine member effect, with the native game state's own area pool. The effect counts only while
    // the area that gave it is present, live, the Banner's own and its source's; nothing else about source or bearer changes here.
    static AreaEffectEntityData BannerAreaEntity(string id, Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbilityAreaEffect blueprint, UnitEntityData caster)
    {
        var made = (AreaEffectEntityData)FormatterServices.GetUninitializedObject(typeof(AreaEffectEntityData));
        typeof(Kingmaker.EntitySystem.EntityDataBase).GetProperty("UniqueId", F).GetSetMethod(true).Invoke(made, new object[] { id });
        typeof(AreaEffectEntityData).GetField("m_Blueprint", F).SetValue(made, blueprint);
        typeof(AreaEffectEntityData).GetField("m_Context", F).SetValue(made, BannerContext(caster));
        return made;
    }
    static MechanicsContext BannerContext(UnitEntityData caster)
    {
        var context = (MechanicsContext)FormatterServices.GetUninitializedObject(typeof(MechanicsContext));
        typeof(MechanicsContext).GetField("m_CasterReference", F).SetValue(context, Ref(caster, caster.UniqueId));
        return context;
    }
    static void BannerAreaChecks(Natives n, BlueprintCharacterClass cls, Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbilityAreaEffect blueprint, BlueprintBuff effect, GameLogicComponent rules)
    {
        UnitDescriptor source = Unit(n.Human, false, cls, 20), other = Unit(n.Human, false, cls, 5);
        foreach (UnitDescriptor d in new[] { source, other })
        {
            typeof(UnitDescriptor).GetField("Buffs", F).SetValue(d, new BuffCollection(d));
            typeof(UnitDescriptor).GetField("State", F).SetValue(d, FormatterServices.GetUninitializedObject(typeof(UnitState)));
            foreach (string counts in new[] { "m_Conditions", "m_ConditionsImmunity" })
                typeof(UnitState).GetField(counts, F).SetValue(d.State, new sbyte[Enum.GetValues(typeof(UnitCondition)).Cast<int>().Max() + 1]);
            d.State.LifeState = UnitLifeState.Conscious;
        }
        UnitEntityData unit = Entity(source, "banner-r32-source"), second = Entity(other, "banner-r32-second");
        Buff worn = SourceFact<Buff>(effect, source, rules);
        typeof(Buff).GetField("m_Context", F).SetValue(worn, BannerContext(unit));
        source.Buffs.RawFacts.Add(worn);
        MethodInfo level = rules.GetType().GetMethod("SourceLevel", F);
        Func<int> value = () => (int)level.Invoke(rules, new object[] { null });
        FieldInfo gameField = typeof(Kingmaker.Game).GetField("s_Instance", F);
        object prior = null;
        var harmony = new HarmonyLib.Harmony("probe.cavalier.r32");
        try
        {
            harmony.Patch(typeof(Kingmaker.Game).GetConstructors(F).Single(c => !c.IsStatic), new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("PartyNoGame", F)));
            prior = gameField.GetValue(null);
            var game = (Kingmaker.Game)FormatterServices.GetUninitializedObject(typeof(Kingmaker.Game));
            typeof(Kingmaker.Game).GetField("State", F).SetValue(game, FormatterServices.GetUninitializedObject(typeof(Kingmaker.EntitySystem.PersistentState)));
            var pool = new Kingmaker.EntitySystem.EntityPool<AreaEffectEntityData>(true);
            typeof(Kingmaker.EntitySystem.PersistentState).GetField("AreaEffects", F).SetValue(game.State, pool);
            gameField.SetValue(null, game);
            var byId = (Dictionary<string, AreaEffectEntityData>)typeof(Kingmaker.EntitySystem.EntityPool<AreaEffectEntityData>).GetField("m_EntitiesById", F).GetValue(pool);
            AreaEffectEntityData live = BannerAreaEntity("area-live", blueprint, unit);
            byId["area-live"] = live;
            worn.SourceAreaEffectId = "area-live";
            Check(value() == 20, "R3.2 a member effect of its source's live Banner area counts (" + value() + ")");
            live.ForceEnd();
            Check(value() == 0, "R3.2 the effect of an ended area gives nothing, before native cleanup too (" + value() + ")");
            byId.Clear();
            Check(value() == 0, "R3.2 the effect of an area no longer in the game state gives nothing (" + value() + ")");
            byId["area-new"] = BannerAreaEntity("area-new", blueprint, unit);
            Check(value() == 0, "R3.2 the source's new area never revives the effect of its old one (" + value() + ")");
            worn.SourceAreaEffectId = "area-new";
            Check(value() == 20, "R3.2 the new area's own effect counts");
            byId["area-new"] = BannerAreaEntity("area-new", blueprint, second);
            Check(value() == 0, "R3.2 an area of another source does not carry this source's effect (" + value() + ")");
            byId["area-new"] = BannerAreaEntity("area-new", New<Kingmaker.UnitLogic.Abilities.Blueprints.BlueprintAbilityAreaEffect>("probe-r32-foreign-area"), unit);
            Check(value() == 0, "R3.2 an area that is not the Banner's does not carry its effect (" + value() + ")");
            worn.SourceAreaEffectId = null;
            Check(value() == 0, "R3.2 an effect that names no area gives nothing (" + value() + ")");
            // A cold load restores the area under its saved id as a new object, and the effect with its saved id.
            byId.Clear(); byId["area-live"] = BannerAreaEntity("area-live", blueprint, unit);
            worn.SourceAreaEffectId = "area-live";
            Check(value() == 20, "R3.2 an effect and its area restored under their saved identity count again");
            foreach (var saved in new[] { typeof(Kingmaker.EntitySystem.EntityDataBase).GetProperty("UniqueId", F), typeof(Buff).GetProperty("SourceAreaEffectId", F) })
                Check(saved.GetCustomAttributes(typeof(JsonPropertyAttribute), true).Length == 1, "R3.2 the native save keeps " + saved.DeclaringType.Name + "." + saved.Name);
        }
        finally { harmony.UnpatchAll("probe.cavalier.r32"); if (prior != null) gameField.SetValue(null, prior); }
    }

    // The Banner driver's own pure evidence writers (RuntimeAutomationHost.CavalierBanner.cs) called with fixed inputs and
    // serialized with the driver's own JSON settings: the complete geometry record (search, plan, hires) and the three edge
    // records, exactly as a live run writes them. The reader self-test embeds them in a complete record and reads it back.
    public static string BannerWriterRecords(Assembly product)
    {
        kmc = product;
        Type host = K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost");
        Type planType = host.GetNestedType("BannerPlan", BindingFlags.NonPublic);
        object plan = Activator.CreateInstance(planType, true);
        Func<float, float, float, UnityEngine.Vector3> v = (x, y, z) => new UnityEngine.Vector3(x, y, z);
        float limit = 60f * 0.3048f;
        Action<string, object> set = (name, value) => planType.GetField(name, F).SetValue(plan, value);
        set("Origin", v(0f, 0f, 0f)); set("OwnerIn", v(-8.8f, 0f, 15.3f)); set("HorseOn", v(9.4f, 0f, 16.3f)); set("S5Horse", v(1.5f, 0f, -2.6f));
        set("Far", v(-23f, 0f, -5f)); set("S20Horse", v(-24.5f, 0f, -7.6f)); set("Main", v(0f, 0f, -29f)); set("Near", v(0.2f, 0f, 2f));
        set("OwnerOut", v(-11f, 0f, 19f)); set("S5End", v(-25.6f, 0f, -3.5f)); set("S5HorseEnd", v(-20.4f, 0f, -6.5f));
        set("Limit", limit); set("Away", limit + 4.5f); set("EdgeBearing", 45f);
        float horse = 0.9f;
        // The 45-degree bearing as the driver computes it (Quaternion.Euler(0, 45, 0) * forward), without the native Quaternion call.
        UnityEngine.Vector3 direction = v((float)Math.Sin(Math.PI / 4), 0f, (float)Math.Cos(Math.PI / 4));
        float[] aims = { 0.01f, 0f, -0.01f };
        var edges = aims.Select(a => direction * (limit + horse - a)).ToArray();
        set("Edges", edges);
        var geometry = (JObject)Invoke(host, "BannerGeometryRecord", 0.5f, horse, 0.5f);
        var search = new JObject();
        geometry["search"] = search;
        Invoke(host, "BannerSearchRecord", search, 65, 0, 1, 0, new string[0]);
        Invoke(host, "BannerGeometryPlanned", geometry, plan);
        Invoke(host, "BannerGeometryHires", geometry, new[] { 0.5f, 0.5f, 0.9f, 0.9f });
        var records = new JArray();
        string[] classes = { "in", "on", "out" };
        for (int k = 0; k < 3; k++)
        {
            UnityEngine.Vector3 at = edges[k];
            // The native float32 cylinder test (ScriptZoneCylinder.Contains) on these exact coordinates.
            float sqr = at.x * at.x + at.z * at.z;
            bool contains = sqr <= (limit + horse) * (limit + horse);
            records.Add((JToken)Invoke(host, "BannerEdgeRecord", classes[k], aims[k], 1, "horse", "s5", "area-s5", v(0f, 0f, 0f), at, horse, limit, contains, true, contains));
        }
        var settings = (JsonSerializerSettings)host.GetField("JsonSettings", F).GetValue(null);
        var both = new JObject();
        both.Add("geometry", geometry);
        both.Add("edges", records);
        return JsonConvert.SerializeObject(both, settings);
    }

    // The Sprint 03 party pair's evidence as the production Tactician writers make it (RuntimeAutomationHost.CavalierTactician.cs:
    // TacticianWorld, TacticianEveryShare, TacticianCast and TacticianExpiries, the compiled iterators themselves), serialized with the
    // driver's own JSON settings. Eight detached units (S5, S20, the untrained main character, the foundation owner, three Horses and
    // the hostile) hold native facts, buffs, resources and abilities. Stood in, because the engine is absent: the command's native run
    // (it finishes with Success, spends one use through the native resource collection and delivers one production share per ally), the
    // frame clock, the cast-availability read, the native buff end (each share ends in the first frame whose game time reaches its end
    // time; the production holder hands the fact over) and the native fact add and remove the other probes already stand in for.
    static UnitEntityData[] partyUnits; static int partyFrame; static TimeSpan partyShare; static object partyGraph;
    static int PartyFrame() { return partyFrame; }
    static int partyFrameReads;
    static IEnumerable<HarmonyLib.CodeInstruction> PartyFrames(IEnumerable<HarmonyLib.CodeInstruction> instructions)
    {
        foreach (HarmonyLib.CodeInstruction instruction in instructions)
        {
            MethodInfo called = instruction.operand as MethodInfo;
            if (called != null && called.Name == "get_frameCount") { instruction.operand = typeof(CavalierChassisProbe).GetMethod("PartyFrame", F); partyFrameReads++; }
            yield return instruction;
        }
    }
    static bool PartyRun(UnitCommands __instance, UnitCommand cmd)
    {
        var caster = (UnitEntityData)typeof(UnitCommands).GetField("m_Owner", F).GetValue(__instance);
        var variant = ((UnitUseAbility)cmd).Spell.Blueprint;
        typeof(UnitCommand).GetProperty("Executor", F).GetSetMethod(true).Invoke(cmd, new object[] { caster });
        caster.Descriptor.Resources.Spend((BlueprintScriptableObject)Get(partyGraph, "TacticianResource"), 1);
        foreach (UnitEntityData unit in partyUnits)
            if (!ReferenceEquals(unit, caster) && unit.UniqueId != "foe")
                typeof(Buff).GetField("m_EndTime", F).SetValue(BuffOf(PersistShare(unit.Descriptor, caster)), (TimeSpan?)(Kingmaker.Game.Instance.Player.GameTime + partyShare));
        cmd.SetIsActed(true);
        typeof(UnitCommand).GetProperty("Result", F).GetSetMethod(true).Invoke(cmd, new object[] { UnitCommand.ResultType.Success });
        typeof(UnitCommand).GetProperty("IsFinished", F).GetSetMethod(true).Invoke(cmd, new object[] { true });
        return false;
    }
    // Game's static initializer constructs a Game (engine reads); its constructor is skipped and the members the writers read are set.
    static bool PartyNoGame() { return false; }
    static void PartyTick(double seconds)
    {
        partyFrame++;
        var player = Kingmaker.Game.Instance.Player;
        player.GameTime += TimeSpan.FromSeconds(seconds);
        foreach (UnitEntityData unit in partyUnits)
            foreach (object holder in HoldersOn(unit.Descriptor))
                if (BuffOf(holder).EndTime <= player.GameTime) EndShare(holder);
    }
    static UnitEntityData PartyUnit(Natives n, object graph, string id, int level, int uses, params BlueprintFeature[] picks)
    {
        var cls = (BlueprintCharacterClass)Get(graph, "Class");
        var selection = (BlueprintFeatureSelection)Get(graph, "TacticianSelection");
        var own = new List<BlueprintFact>(picks);
        if (level > 1) own.Add((BlueprintFact)Get(graph, "Tactician"));
        if (level >= 9) own.Add((BlueprintFact)Get(graph, "GreaterTactician"));
        if (level >= 17) own.Add((BlueprintFact)Get(graph, "MasterTactician"));
        UnitDescriptor unit = Unit(n.Human, false, level > 0 ? cls : null, level, own.ToArray());
        typeof(UnitProgressionData).GetField("m_Selections", F).SetValue(unit.Progression, new Dictionary<BlueprintFeatureSelection, FeatureSelectionData>());
        int[] levels = { 1, 9, 17 };
        for (int i = 0; i < picks.Length; i++) Picked(unit, selection, levels[i], picks[i]);
        foreach (Feature feature in unit.Progression.Features.RawFacts.OfType<Feature>())
        {
            Ranked(feature);
            typeof(OwnedFact<UnitDescriptor>).GetProperty("Owner", F).GetSetMethod(true).Invoke(feature, new object[] { unit });
            SourceState(feature, true, false, true);
        }
        typeof(UnitProgressionData).GetProperty("CharacterLevel", F).GetSetMethod(true).Invoke(unit.Progression, new object[] { Math.Max(level, 1) });
        typeof(UnitDescriptor).GetField("Buffs", F).SetValue(unit, new BuffCollection(unit));
        typeof(UnitDescriptor).GetField("State", F).SetValue(unit, FormatterServices.GetUninitializedObject(typeof(UnitState)));
        typeof(UnitDescriptor).GetField("Abilities", F).SetValue(unit, new AbilityCollection(unit));
        typeof(UnitDescriptor).GetField("m_Parts", F).SetValue(unit, new UnitPartsManager(unit));
        typeof(UnitDescriptor).GetField("Resources", F).SetValue(unit, new UnitAbilityResourceCollection(unit));
        UnitEntityData entity = Entity(unit, id);
        typeof(Kingmaker.EntitySystem.EntityDataBase).GetField("m_IsInGame", F).SetValue(entity, true);
        var combat = (UnitCombatState)FormatterServices.GetUninitializedObject(typeof(UnitCombatState));
        typeof(UnitCombatState).GetField("Cooldown", F).SetValue(combat, new UnitCombatState.Cooldowns());
        typeof(UnitCombatState).GetField("Unit", F).SetValue(combat, entity);
        typeof(UnitEntityData).GetProperty("CombatState", F).GetSetMethod(true).Invoke(entity, new object[] { combat });
        var commands = FormatterServices.GetUninitializedObject(typeof(UnitCommands));
        typeof(UnitCommands).GetField("m_Owner", F).SetValue(commands, entity);
        typeof(UnitEntityData).GetProperty("Commands", F).GetSetMethod(true).Invoke(entity, new object[] { commands });
        if (level <= 1) return entity;
        var resource = (BlueprintAbilityResource)Get(graph, "TacticianResource");
        var amount = new UnitAbilityResource(resource);
        SetMember(amount, "Amount", uses);
        ((IDictionary)Get(unit.Resources, "m_Resources")).Add(resource, amount);
        var parent = (BlueprintAbility)Get(graph, level >= 9 ? "TacticianSwiftAbility" : "TacticianAbility");
        Ability held = SourceFact<Ability>(parent, unit);
        typeof(Ability).GetField("Data", F).SetValue(held, new AbilityData(parent, unit, held, null));
        unit.Abilities.RawFacts.Add(held);
        return entity;
    }
    // The reverse-patch target: a copy of the compiled TacticianExpiries iterator's MoveNext with only its frame-clock reads rewritten.
    static bool PartyExpiryNext(object iterator) { throw new NotImplementedException("probe: TacticianExpiries copy missing"); }
    public static string PartyWriterRecords(Assembly product, string[] featGuids)
    {
        kmc = product;
        Type unity = typeof(BlueprintFeature);
        while (unity.FullName != "UnityEngine.Object") unity = unity.BaseType;
        cachedPtr = unity.GetField("m_CachedPtr", F);
        Natives n = NativeLibrary();
        object graph = Register(n.ById, n.All);
        partyGraph = graph;
        string[] featKeys = (string[])Get(K("KingmakerMountedCombat.Domain.CavalierTacticianFeats"), "Keys");
        for (int i = 0; i < featKeys.Length; i++) n.Teamwork[i].AssetGuid = featGuids[i];
        Type host = K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost");
        Type service = K("KingmakerMountedCombat.Integration.CavalierTacticianService");
        var share = ((BlueprintBuff[])Get(graph, "TacticianShares"))[0];
        var variants = (BlueprintAbility[])Get(graph, "TacticianVariants");
        persistShare = share; standInFeat = n.Teamwork[0];
        componentNames[share.ComponentsArray.OfType<GameLogicComponent>().Single()] = "party-share";
        var challenge = K("KingmakerMountedCombat.Integration.CavalierChallengeService");
        var readGraph = typeof(CavalierChassisProbe).GetMethod("GraphReader", F).MakeGenericMethod(graph.GetType()).Invoke(null, new[] { graph });
        Invoke(challenge, "Start", new object[] { new Action<string>(text => { }), readGraph, new Func<object>(() => null), new Func<IEnumerable<UnitEntityData>>(() => new UnitEntityData[0]), new Action<Buff>(b => { }) });
        FieldInfo presence = service.GetField("StatePresence", F);
        object present = presence.GetValue(null);
        FieldInfo gameField = typeof(Kingmaker.Game).GetField("s_Instance", F);
        object priorGame = null;
        var harmony = new HarmonyLib.Harmony("probe.cavalier.party");
        try
        {
            Func<string, HarmonyLib.HarmonyMethod> mine = name => new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod(name, F));
            harmony.Patch(typeof(Kingmaker.Game).GetConstructors(F).Single(c => !c.IsStatic), mine("PartyNoGame"));
            priorGame = gameField.GetValue(null);
            harmony.Patch(typeof(FactCollection).GetMethod("AddFact", new[] { typeof(BlueprintFact), typeof(MechanicsContext) }), mine("AddFactStandIn"));
            harmony.Patch(typeof(FactCollection).GetMethod("RemoveFact", new[] { typeof(Fact) }), mine("RemoveFactStandIn"));
            harmony.Patch(typeof(AbilityData).GetProperty("IsAvailableForCast", F).GetGetMethod(true), mine("GuardCastAvailability"));
            harmony.Patch(typeof(UnitCommands).GetMethod("Run", F, null, new[] { typeof(UnitCommand) }, null), mine("PartyRun"));
            Type expiries = host.GetNestedTypes(F).Single(t => t.Name.StartsWith("<TacticianExpiries>"));
            partyFrameReads = 0;
            HarmonyLib.Harmony.ReversePatch(expiries.GetMethod("MoveNext", F), mine("PartyExpiryNext"), typeof(CavalierChassisProbe).GetMethod("PartyFrames", F));
            if (partyFrameReads < 4) throw new InvalidOperationException("the production expiry writer no longer reads the frame clock");
            presence.SetValue(null, new Func<UnitEntityData, bool>(u => true));
            var game = (Kingmaker.Game)FormatterServices.GetUninitializedObject(typeof(Kingmaker.Game));
            typeof(Kingmaker.Game).GetField("State", F).SetValue(game, FormatterServices.GetUninitializedObject(typeof(Kingmaker.EntitySystem.PersistentState)));
            typeof(Kingmaker.EntitySystem.PersistentState).GetField("Units", F).SetValue(game.State, new Kingmaker.EntitySystem.EntityPool<UnitEntityData>(true));
            SetMember(game, "TimeController", FormatterServices.GetUninitializedObject(typeof(Kingmaker.Controllers.TimeController)));
            SetMember(game.State, "PlayerState", FormatterServices.GetUninitializedObject(typeof(Kingmaker.Player)));
            game.Player.GameTime = TimeSpan.FromSeconds(95);
            gameField.SetValue(null, game);
            BlueprintFeature feat = n.Teamwork[0], second = n.Teamwork[1], third = n.Teamwork[2];
            UnitEntityData s5 = PartyUnit(n, graph, "s5", 5, 2, feat), s20 = PartyUnit(n, graph, "s20", 20, 5, feat, second, third);
            partyUnits = new[] { s5, s20, PartyUnit(n, graph, "main", 0, 0), PartyUnit(n, graph, "rider", 1, 0), PartyUnit(n, graph, "horse", 0, 0),
                PartyUnit(n, graph, "s5h", 0, 0), PartyUnit(n, graph, "s20h", 0, 0), PartyUnit(n, graph, "foe", 0, 0) };
            foreach (UnitEntityData unit in partyUnits) game.State.Units.All.Add(unit);
            partyFrame = 1000;
            object driver = FormatterServices.GetUninitializedObject(host);
            JObject castS5 = new JObject(), castS20 = new JObject();
            partyShare = TimeSpan.FromSeconds(30);
            for (var step = (IEnumerator)InvokeOn(driver, "TacticianCast", game, s5, variants[0], graph, castS5); step.MoveNext();) PartyTick(0.05);
            PartyTick(1.0);
            partyShare = TimeSpan.FromSeconds(78);
            for (var step = (IEnumerator)InvokeOn(driver, "TacticianCast", game, s20, variants[11], graph, castS20); step.MoveNext();) PartyTick(0.05);
            PartyTick(1.0);
            Func<JObject> sample = () => new JObject { { "frame", partyFrame }, { "gameSeconds", game.TimeController.GameTime.TotalSeconds },
                { "tactician", (JArray)Invoke(host, "TacticianWorld", graph, partyUnits) }, { "everyShare", (JArray)Invoke(host, "TacticianEveryShare") } };
            JObject initial = sample();
            var rows = new JArray(); var calm = new JArray();
            object world = Invoke(host, "PartyWorld", game, graph, calm);
            for (object step = InvokeOn(driver, "TacticianExpiries", game, graph, partyUnits, rows, world); PartyExpiryNext(step);) PartyTick(0.05);
            PartyTick(0.05);
            var both = new JObject { { "castS5", castS5 }, { "castS20", castS20 }, { "initial", initial }, { "expiries", rows }, { "expiryCalm", calm }, { "final", sample() } };
            return JsonConvert.SerializeObject(both, (JsonSerializerSettings)host.GetField("JsonSettings", F).GetValue(null));
        }
        finally
        {
            harmony.UnpatchAll("probe.cavalier.party");
            if (priorGame != null) gameField.SetValue(null, priorGame);
            presence.SetValue(null, present);
            Invoke(challenge, "Stop", (BlueprintBuff)Get(graph, "ChallengeMark"));
        }
    }

    // R3: the production reading of the genuine native add-if-absent sources (CavalierTacticianService.Entitlements) on detached units.
    // The native components are the 2.1.7b types themselves (AddTemporaryFeat, AddFeatureToCompanion, ShareFeaturesWithCompanion);
    // their native grant and removal order is exercised against the production holder algorithm in Test-CavalierTactician.ps1.
    static T SourceFact<T>(BlueprintFact blueprint, UnitDescriptor owner, params GameLogicComponent[] components) where T : Fact
    {
        T fact = (T)FormatterServices.GetUninitializedObject(typeof(T));
        typeof(Fact).GetField("Blueprint", F).SetValue(fact, blueprint);
        typeof(Fact).GetField("m_Components", F).SetValue(fact, components.ToList());
        if (fact is OwnedFact<UnitDescriptor>) typeof(OwnedFact<UnitDescriptor>).GetProperty("Owner", F).GetSetMethod(true).Invoke(fact, new object[] { owner });
        foreach (GameLogicComponent component in components)
        {
            component.Fact = fact;
            ((OwnedGameLogicComponent<UnitDescriptor>)component).Owner = owner;
        }
        SourceState(fact, true, false, true);
        return fact;
    }
    static void SourceState(Fact fact, bool active, bool deactivating, bool turnedOn)
    {
        typeof(Fact).GetField("<Active>k__BackingField", F).SetValue(fact, active);
        typeof(Fact).GetField("m_Deactivating", F).SetValue(fact, deactivating);
        typeof(Fact).GetField("m_TurnedOn", F).SetValue(fact, turnedOn);
    }
    static string Kinds(Type service, UnitDescriptor recipient, BlueprintFeature feat)
    {
        var found = (IEnumerable)Invoke(service, "Entitlements", recipient, feat);
        return string.Join(",", found.Cast<object>().Select(g => Get(g, "Kind").ToString()).ToArray());
    }
    static void IndependentGrantChecks(Type service, BlueprintRace race, BlueprintFeature outflank, BlueprintFeature precise)
    {
        Check(Get(service, "TemporaryFeatApplied") != null, "R3 the native AddTemporaryFeat still records its grant in m_AppliedFeat (the reconciliation's contract)");
        UnitDescriptor recipient = Unit(race, false, null, 0);
        typeof(UnitDescriptor).GetField("Buffs", F).SetValue(recipient, new BuffCollection(recipient));
        Entity(recipient, "tactician-r3-recipient");
        AddTemporaryFeat temporary = New<AddTemporaryFeat>("probe-r3-temporary");
        temporary.Feat = outflank;
        Buff buff = SourceFact<Buff>(New<BlueprintBuff>("probe-r3-temporary-buff"), recipient, temporary);
        recipient.Buffs.RawFacts.Add(buff);
        Check(Kinds(service, recipient, outflank) == "TemporaryFeat", "R3 an active native AddTemporaryFeat buff that skipped its grant entitles its owner (" + Kinds(service, recipient, outflank) + ")");
        Check(Kinds(service, recipient, precise) == "", "R3 an AddTemporaryFeat naming another feat entitles nothing");
        Feature held = SourceFact<Feature>(outflank, recipient);
        recipient.Progression.Features.RawFacts.Add(held);
        FieldInfo applied = typeof(AddTemporaryFeat).GetField("m_AppliedFeat", F);
        applied.SetValue(temporary, held);
        Check(Kinds(service, recipient, outflank) == "", "R3 an AddTemporaryFeat whose own recorded grant is still held needs no reconciliation");
        recipient.Progression.Features.RawFacts.Remove(held);
        Check(Kinds(service, recipient, outflank) == "TemporaryFeat", "R3 an AddTemporaryFeat whose recorded grant is gone is entitled again");
        applied.SetValue(temporary, null);
        SourceState(buff, false, false, false);
        Check(Kinds(service, recipient, outflank) == "", "R3 an inactive AddTemporaryFeat buff entitles nothing");
        SourceState(buff, true, true, true);
        Check(Kinds(service, recipient, outflank) == "", "R3 an AddTemporaryFeat buff in its own deactivation entitles nothing");

        UnitDescriptor master = Unit(race, false, null, 0, outflank);
        // As native level-up leaves a pick: Feature.Source names the progression it came from.
        Feature picked = (Feature)master.Progression.Features.RawFacts.First(f => ReferenceEquals(f.Blueprint, outflank));
        picked.Source = New<BlueprintProgression>("probe-r3-progression");
        UnitDescriptor pet = Unit(race, false, null, 0);
        typeof(UnitDescriptor).GetField("Buffs", F).SetValue(master, new BuffCollection(master));
        typeof(UnitDescriptor).GetField("Buffs", F).SetValue(pet, new BuffCollection(pet));
        UnitEntityData masterUnit = Entity(master, "tactician-r3-master"), petUnit = Entity(pet, "tactician-r3-pet");
        UnitEntityData otherPet = Entity(Unit(race, false, null, 0), "tactician-r3-other-pet");
        typeof(UnitDescriptor).GetField("Master", F).SetValue(pet, Ref(masterUnit, masterUnit.UniqueId));
        typeof(UnitDescriptor).GetField("m_Pet", F).SetValue(master, Ref(petUnit, petUnit.UniqueId));
        ShareFeaturesWithCompanion shared = New<ShareFeaturesWithCompanion>("probe-r3-shared");
        shared.Features = new[] { outflank };
        AddFeatureToCompanion single = New<AddFeatureToCompanion>("probe-r3-single");
        single.Feature = outflank;
        Feature source = SourceFact<Feature>(New<BlueprintFeature>("probe-r3-companion-source"), master, shared, single);
        master.Progression.Features.RawFacts.Add(source);
        Check(Kinds(service, pet, outflank) == "FeatureToCompanion,FeaturesSharedWithCompanion", "R3 the master's native AddFeatureToCompanion and ShareFeaturesWithCompanion (turned on, master holding the feat) entitle its current pet (" + Kinds(service, pet, outflank) + ")");
        Check(Kinds(service, pet, precise) == "", "R3 companion sources entitle only the feats they name");
        SourceState(source, true, false, false);
        Check(Kinds(service, pet, outflank) == "FeatureToCompanion", "R3 a turned-off ShareFeaturesWithCompanion entitles nothing; AddFeatureToCompanion grants on activation and still does");
        SourceState(source, true, false, true);
        Fact masterOwn = master.Progression.Features.RawFacts.First(f => ReferenceEquals(f.Blueprint, outflank));
        master.Progression.Features.RawFacts.Remove(masterOwn);
        Check(Kinds(service, pet, outflank) == "FeatureToCompanion", "R3 ShareFeaturesWithCompanion entitles nothing once the master no longer holds the feat");
        master.Progression.Features.RawFacts.Add(masterOwn);
        // F1: the master's fact is now carried by a live share of the production component, so it entitles the pet to nothing; the same
        // fact without a carrier, or a second independent one in Logic, entitles again.
        GameLogicComponent masterShare = (GameLogicComponent)NewNative(K("KingmakerMountedCombat.Integration.CavalierTacticianShare"), "probe-f1-master-share");
        masterShare.GetType().GetField("Feat", F).SetValue(masterShare, outflank);
        FieldInfo carried = masterShare.GetType().GetField("m_Created", F);
        Buff masterBuff = SourceFact<Buff>(New<BlueprintBuff>("probe-f1-master-buff"), master, masterShare);
        master.Buffs.RawFacts.Add(masterBuff);
        carried.SetValue(masterShare, masterOwn);
        Check(master.HasFact(outflank) && Kinds(service, pet, outflank) == "FeatureToCompanion", "F1 production: a master whose only fact is a share's passes nothing on through ShareFeaturesWithCompanion (" + Kinds(service, pet, outflank) + ")");
        Feature logicOwn = SourceFact<Feature>(outflank, master);
        master.Logic.RawFacts.Add(logicOwn);
        Check(Kinds(service, pet, outflank) == "FeatureToCompanion", "R3.1 production: a temporary fact in Logic (a Vanguard's grant) beside the share's entitles the pet to no lasting feature (" + Kinds(service, pet, outflank) + ")");
        master.Logic.RawFacts.Remove(logicOwn);
        carried.SetValue(masterShare, null);
        Check(Kinds(service, pet, outflank) == "FeatureToCompanion,FeaturesSharedWithCompanion", "F1 production: a pick no share carries is the master's own");
        var origin = picked.Source;
        picked.Source = null;
        Check(Kinds(service, pet, outflank) == "FeatureToCompanion", "R3.1 production: a feature no progression gave (a temporary AddFacts grant) entitles the pet to no lasting feature");
        picked.Source = origin;
        Check(typeof(Feature).GetProperty("Source", F).GetCustomAttributes(typeof(JsonPropertyAttribute), true).Length == 1, "R3.1 production: the native save keeps Feature.Source, so a pick stays lasting after a load");
        TemporaryMasterChecks(service, master, pet, petUnit, source, single, picked);
        // The native OnTurnOn itself, between the production prefix and postfix: what it copied of a share-only feat is withdrawn, exactly.
        try
        {
            Array offered = (Array)Get(service.GetProperty("Graph", F).GetValue(null, null), "TeamworkFeats");
            BlueprintFeature listed = offered.Cast<BlueprintFeature>().First(f => !ReferenceEquals(f, outflank) && !ReferenceEquals(f, precise));
            shared.Features = new[] { listed };
            masterShare.GetType().GetField("Feat", F).SetValue(masterShare, listed);
            Feature temporary1 = Ranked(SourceFact<Feature>(listed, master));
            master.Progression.Features.RawFacts.Add(temporary1);
            Func<IList> withheld = () => (IList)Invoke(service, "WithheldFromCompanion", shared);
            Check(withheld() == null, "F1 production: an independent master withholds nothing from the native source");
            carried.SetValue(masterShare, temporary1);
            IList kept = withheld();
            Check(kept != null && kept.Count == 1 && ReferenceEquals(kept[0], listed), "F1 production: the native source turned on over a share-only feat has exactly that feat withheld");
            Feature bystander = Ranked(SourceFact<Feature>(precise, pet)), copied = Ranked(SourceFact<Feature>(listed, pet));
            pet.Progression.Features.RawFacts.Add(bystander);
            pet.Progression.Features.RawFacts.Add(copied);
            // The native removal needs the engine; the persistence checks' confined stand-in for it removes exactly the given fact.
            var removal = Harmony12.HarmonyInstance.Create("probe.cavalier.f1withdraw");
            removal.Patch(typeof(FactCollection).GetMethod("RemoveFact", new[] { typeof(Fact) }), new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("RemoveFactStandIn", F)), null, null);
            try { standInFeat = listed; Invoke(service, "WithdrawFromCompanion", shared, kept); }
            finally { removal.UnpatchAll("probe.cavalier.f1withdraw"); standInFeat = null; }
            Check(!pet.Progression.Features.RawFacts.Contains(copied) && pet.Progression.Features.RawFacts.Contains(bystander), "F1 production: exactly the fact the native call added is removed");
            pet.Progression.Features.RawFacts.Add(copied);
            Check(withheld() == null, "F1 production: a pet that already holds the feat is never touched");
            pet.Progression.Features.RawFacts.Remove(copied);
            CompanionWiringChecks(master, pet, petUnit, shared, listed, temporary1, carried, masterShare);
            pet.Progression.Features.RawFacts.Remove(bystander); master.Progression.Features.RawFacts.Remove(temporary1);
        }
        finally { shared.Features = new[] { outflank }; master.Buffs.RawFacts.Remove(masterBuff); }
        typeof(UnitDescriptor).GetField("m_Pet", F).SetValue(master, Ref(otherPet, otherPet.UniqueId));
        Check(Kinds(service, pet, outflank) == "", "R3 a master whose current pet is another unit entitles nothing to this one");
        typeof(UnitDescriptor).GetField("m_Pet", F).SetValue(master, Ref(petUnit, petUnit.UniqueId));
        SourceState(source, false, false, false);
        Check(Kinds(service, pet, outflank) == "", "R3 an inactive companion source entitles nothing");
        Check(Kinds(service, master, outflank) == "", "R3 a unit that is no pet has no companion source");
        ReconcileChecks(service, race);
        LiveShareChecks(service, race, outflank, precise);
    }

    // R3.1 through the production reconciliation: the pet's share has just ended while the native companion source is on. The master's
    // temporary grant alone leaves the pet nothing, a genuine pick gives it the native feature, and the master's facts are untouched.
    static void TemporaryMasterChecks(Type service, UnitDescriptor master, UnitDescriptor pet, UnitEntityData petUnit, Feature source, AddFeatureToCompanion single, Feature picked)
    {
        BlueprintFeature feat = picked.Blueprint;
        var components = (List<GameLogicComponent>)typeof(Fact).GetField("m_Components", F).GetValue(source);
        FieldInfo state = typeof(UnitDescriptor).GetField("State", F), presence = service.GetField("StatePresence", F);
        object before = state.GetValue(pet);
        Func<int> held = () => pet.Progression.Features.RawFacts.Concat(pet.Logic.RawFacts).Count(f => ReferenceEquals(f.Blueprint, feat));
        Func<int> reconcile = () => (int)Invoke(service, "Reconcile", pet, feat);
        var harmony = Harmony12.HarmonyInstance.Create("probe.cavalier.r31");
        Feature temporary = SourceFact<Feature>(feat, master);
        standInFeat = feat;
        try
        {
            components.Remove(single);
            state.SetValue(pet, FormatterServices.GetUninitializedObject(typeof(UnitState)));
            presence.SetValue(null, new Func<UnitEntityData, bool>(u => ReferenceEquals(u, petUnit)));
            harmony.Patch(typeof(FactCollection).GetMethod("AddFact", new[] { typeof(BlueprintFact), typeof(MechanicsContext) }),
                new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("AddFactStandIn", F)), null, null);
            master.Progression.Features.RawFacts.Remove(picked);
            master.Logic.RawFacts.Add(temporary);
            int granted = reconcile();
            Check(granted == 0 && held() == 0 && master.Logic.RawFacts.Contains(temporary), "R3.1 production: a share ending on the pet during the master's temporary grant gives the pet nothing and leaves the master's grant (" + granted + ", " + held() + ")");
            master.Logic.RawFacts.Remove(temporary);
            Check(reconcile() == 0 && held() == 0, "R3.1 production: nothing once the temporary grant has ended either");
            master.Progression.Features.RawFacts.Add(picked);
            master.Logic.RawFacts.Add(temporary);
            granted = reconcile();
            Check(granted == 1 && held() == 1 && pet.Progression.Features.HasFact(feat), "R3.1 production: a trained master, also under a temporary grant, still passes its native feature to the pet (" + granted + ", " + held() + ")");
        }
        finally
        {
            harmony.UnpatchAll("probe.cavalier.r31"); standInFeat = null; presence.SetValue(null, null); state.SetValue(pet, before);
            pet.Progression.Features.RawFacts.RemoveAll(f => ReferenceEquals(f.Blueprint, feat)); master.Logic.RawFacts.Remove(temporary);
            if (!master.Progression.Features.RawFacts.Contains(picked)) master.Progression.Features.RawFacts.Add(picked);
            components.Add(single);
        }
    }

    // The genuine native ShareFeaturesWithCompanion.OnTurnOn under the production prefix and postfix: for the master itself and for a
    // level-up copy of it (its own fact, no buffs, the real pet). The native add and remove are the confined stand-ins for this one feat.
    static void CompanionWiringChecks(UnitDescriptor master, UnitDescriptor pet, UnitEntityData petUnit, ShareFeaturesWithCompanion source, BlueprintFeature listed, Feature carriedFact, FieldInfo carried, object share)
    {
        Type patches = K("KingmakerMountedCombat.Integration.MountedPatchController").GetNestedTypes(F).First(t => t.GetMethod("TacticianCompanionSharePrefix", F) != null);
        MethodInfo turnOn = typeof(ShareFeaturesWithCompanion).GetMethod("OnTurnOn", F | BindingFlags.DeclaredOnly);
        Check(turnOn.MetadataToken == 0x060088DF, "F1 wiring: the patched native method is ShareFeaturesWithCompanion.OnTurnOn (0x060088DF)");
        UnitDescriptor copy = Unit(null, false, null, 0);
        typeof(UnitDescriptor).GetField("Buffs", F).SetValue(copy, new BuffCollection(copy));
        Entity(copy, "tactician-f1-preview-copy");
        typeof(UnitDescriptor).GetField("m_Pet", F).SetValue(copy, Ref(petUnit, petUnit.UniqueId));
        copy.Progression.Features.RawFacts.Add(Ranked(SourceFact<Feature>(listed, copy)));
        ShareFeaturesWithCompanion copied = New<ShareFeaturesWithCompanion>("probe-f1-copy-shared");
        copied.Features = new[] { listed };
        copy.Progression.Features.RawFacts.Add(SourceFact<Feature>(New<BlueprintFeature>("probe-f1-copy-source"), copy, copied));
        Func<int> held = () => pet.Progression.Features.RawFacts.Count(f => ReferenceEquals(f.Blueprint, listed));
        Action clear = () => pet.Progression.Features.RawFacts.RemoveAll(f => ReferenceEquals(f.Blueprint, listed));
        var harmony = Harmony12.HarmonyInstance.Create("probe.cavalier.f1wiring");
        standInFeat = listed;
        try
        {
            harmony.Patch(typeof(FactCollection).GetMethod("AddFact", new[] { typeof(BlueprintFact), typeof(MechanicsContext) }), new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("AddFactStandIn", F)), null, null);
            harmony.Patch(typeof(FactCollection).GetMethod("RemoveFact", new[] { typeof(Fact) }), new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("RemoveFactStandIn", F)), null, null);
            source.OnTurnOn(); int direct = held(); clear();
            copied.OnTurnOn(); int preview = held(); clear();
            Check(direct == 1 && preview == 1, "F1 wiring baseline: unpatched, the native source copies the share's feat to the real pet, from the master and from a preview copy (" + direct + ", " + preview + ")");
            harmony.Patch(turnOn, new Harmony12.HarmonyMethod(patches.GetMethod("TacticianCompanionSharePrefix", F)), new Harmony12.HarmonyMethod(patches.GetMethod("TacticianCompanionSharePostfix", F)), null);
            source.OnTurnOn(); direct = held(); clear();
            copied.OnTurnOn(); preview = held(); clear();
            Check(direct == 0 && preview == 0, "F1 wiring: under the production patch neither the share-only master nor its preview copy leaves the feat on the pet (" + direct + ", " + preview + ")");
            carried.SetValue(share, null);
            source.OnTurnOn(); direct = held(); clear();
            copied.OnTurnOn(); preview = held(); clear();
            Check(direct == 1 && preview == 1, "F1 wiring: an independent master keeps the native behaviour under the patch (" + direct + ", " + preview + ")");
            carried.SetValue(share, carriedFact);
        }
        finally { harmony.UnpatchAll("probe.cavalier.f1wiring"); standInFeat = null; }
    }

    // The production reconciliation (CavalierTacticianService.Reconcile through CavalierTacticianReconciliation) on genuine native
    // AddTemporaryFeat components and the native UnitLogicCollection. The game-state membership is the probe seam StatePresence.
    // Offline, the native fact constructor needs the engine (Unity internal calls) and FactCollection.AddFact reads Game.Instance, so
    // for this probe's own feat only, a Harmony prefix stands in for the base FactCollection.AddFact: it inserts one detached, active
    // feature into the collection the production code called and returns it, as the native add does (the native OwnedFactCollection
    // override and its gain event still run).
    static BlueprintFeature standInFeat;
    static Feature Ranked(Feature feature) { typeof(Feature).GetProperty("Rank", F).GetSetMethod(true).Invoke(feature, new object[] { 1 }); return feature; }
    static bool AddFactStandIn(FactCollection __instance, BlueprintFact blueprint, ref Fact __result)
    {
        if (blueprint == null || !ReferenceEquals(blueprint, standInFeat)) return true;
        // Rank 1, as the native Feature constructor sets it.
        Feature made = Ranked(SourceFact<Feature>(blueprint, (UnitDescriptor)typeof(OwnedFactCollection<UnitDescriptor>).GetProperty("Owner", F).GetValue(__instance, null)));
        __instance.RawFacts.Add(made);
        __result = made;
        return false;
    }
    static void ReconcileChecks(Type service, BlueprintRace race)
    {
        BlueprintFeature feat = New<BlueprintFeature>("probe-r3-reconciled-feat");
        feat.ComponentsArray = new BlueprintComponent[0];
        feat.Ranks = 1;
        UnitDescriptor recipient = Unit(race, false, null, 0);
        typeof(UnitDescriptor).GetField("Buffs", F).SetValue(recipient, new BuffCollection(recipient));
        typeof(UnitDescriptor).GetField("State", F).SetValue(recipient, FormatterServices.GetUninitializedObject(typeof(UnitState)));
        UnitEntityData unit = Entity(recipient, "tactician-r3-reconcile");
        FieldInfo applied = typeof(AddTemporaryFeat).GetField("m_AppliedFeat", F);
        AddTemporaryFeat first = New<AddTemporaryFeat>("probe-r3-first"), second = New<AddTemporaryFeat>("probe-r3-second");
        first.Feat = feat; second.Feat = feat;
        recipient.Buffs.RawFacts.Add(SourceFact<Buff>(New<BlueprintBuff>("probe-r3-first-buff"), recipient, first));
        recipient.Buffs.RawFacts.Add(SourceFact<Buff>(New<BlueprintBuff>("probe-r3-second-buff"), recipient, second));
        Invoke(service, "Start", new Action<string>(Console.WriteLine));
        FieldInfo presence = service.GetField("StatePresence", F);
        Func<int> reconcile = () => (int)Invoke(service, "Reconcile", recipient, feat);
        var harmony = Harmony12.HarmonyInstance.Create("probe.cavalier.r3reconcile");
        standInFeat = feat;
        harmony.Patch(typeof(FactCollection).GetMethod("AddFact", new[] { typeof(BlueprintFact), typeof(MechanicsContext) }),
            new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("AddFactStandIn", F)), null, null);
        Action reset = () => { recipient.Logic.RawFacts.RemoveAll(f => ReferenceEquals(f.Blueprint, feat)); applied.SetValue(first, null); applied.SetValue(second, null); };
        try
        {
            presence.SetValue(null, new Func<UnitEntityData, bool>(u => ReferenceEquals(u, unit)));
            int granted = reconcile();
            Fact made = applied.GetValue(first) as Fact;
            Check(granted == 1 && made != null && recipient.Logic.RawFacts.Contains(made) && ReferenceEquals(made.Blueprint, feat) && recipient.Logic.RawFacts.Count(f => ReferenceEquals(f.Blueprint, feat)) == 1 &&
                !recipient.Progression.Features.HasFact(feat), "R3 production reconciliation: the first native AddTemporaryFeat grants in Logic through its own call and records it in m_AppliedFeat (granted " + granted + ")");
            Check(applied.GetValue(second) == null, "R3 production reconciliation: the second valid AddTemporaryFeat skips, as its native activation would");
            Check(reconcile() == 0 && recipient.Logic.RawFacts.Count(f => ReferenceEquals(f.Blueprint, feat)) == 1, "R3 production reconciliation: nothing more while the recipient holds the feat");
            reset();
            presence.SetValue(null, new Func<UnitEntityData, bool>(u => false));
            Check(reconcile() == 0 && applied.GetValue(first) == null && !recipient.Logic.HasFact(feat), "R3 production reconciliation: nothing for a recipient outside the game state");
            presence.SetValue(null, new Func<UnitEntityData, bool>(u => ReferenceEquals(u, unit)));
            recipient.State.LifeState = UnitLifeState.Dead;
            Check(reconcile() == 0 && applied.GetValue(first) == null && !recipient.Logic.HasFact(feat), "R3 production reconciliation: nothing for a dead recipient");
            recipient.State.LifeState = UnitLifeState.Conscious;
            unit.Destroyed = true;
            Check(reconcile() == 0 && applied.GetValue(first) == null && !recipient.Logic.HasFact(feat), "R3 production reconciliation: nothing for a recipient being destroyed or disposed (Destroyed is set before its descriptor disposes Logic and Buffs)");
            unit.Destroyed = false;
            Check(reconcile() == 1 && applied.GetValue(first) != null, "R3 production reconciliation: the same recipient present and alive is reconciled again");
        }
        finally { presence.SetValue(null, null); harmony.UnpatchAll("probe.cavalier.r3reconcile"); standInFeat = null; }
    }

    // The production validation of a staged share (CavalierTacticianService.LiveShare) and the prior-set scan (AllSharesFrom) on
    // genuine native buffs carrying the product's share component.
    static void LiveShareChecks(Type service, BlueprintRace race, BlueprintFeature outflank, BlueprintFeature precise)
    {
        UnitDescriptor recipient = Unit(race, false, null, 0, outflank);
        typeof(UnitDescriptor).GetField("Buffs", F).SetValue(recipient, new BuffCollection(recipient));
        UnitEntityData recipientUnit = Entity(recipient, "tactician-r3-live-recipient");
        UnitEntityData caster = Entity(Unit(race, false, null, 0), "tactician-r3-live-caster"), other = Entity(Unit(race, false, null, 0), "tactician-r3-live-other");
        GameLogicComponent holder = (GameLogicComponent)NewNative(K("KingmakerMountedCombat.Integration.CavalierTacticianShare"), "probe-r3-holder");
        holder.GetType().GetField("Feat", F).SetValue(holder, outflank);
        Buff grant = SourceFact<Buff>(New<BlueprintBuff>("probe-r3-share-buff"), recipient, holder);
        MechanicsContext context = (MechanicsContext)FormatterServices.GetUninitializedObject(typeof(MechanicsContext));
        typeof(MechanicsContext).GetField("m_CasterReference", F).SetValue(context, Ref(caster, caster.UniqueId));
        typeof(Buff).GetField("m_Context", F).SetValue(grant, context);
        recipient.Buffs.RawFacts.Add(grant);
        Func<UnitEntityData, BlueprintFeature, bool> live = (who, feat) => (bool)Invoke(service, "LiveShare", recipient, grant, who, feat);
        Check(live(caster, outflank), "R3 LiveShare: an active share of this caster naming the feat the recipient holds is valid");
        Check(!live(other, outflank), "R3 LiveShare: a share of another caster is not this cast's grant");
        Check(!live(caster, precise), "R3 LiveShare: a share naming another feat is invalid");
        SourceState(grant, false, false, false);
        Check(!live(caster, outflank), "R3 LiveShare: an inactive share is invalid");
        SourceState(grant, true, true, true);
        Check(!live(caster, outflank), "R3 LiveShare: a share in its own deactivation is invalid");
        SourceState(grant, true, false, true);
        Fact own = recipient.Progression.Features.RawFacts.First(f => ReferenceEquals(f.Blueprint, outflank));
        recipient.Progression.Features.RawFacts.Remove(own);
        Check(!live(caster, outflank), "R3 LiveShare: a recipient that does not hold the feat (and waits for no level-up) is invalid");
        recipient.Progression.Features.RawFacts.Add(own);
        recipient.Buffs.RawFacts.Remove(grant);
        Check(!live(caster, outflank), "R3 LiveShare: a share no longer in the recipient's buffs is invalid");
        recipient.Buffs.RawFacts.Add(grant);
        var units = new[] { recipientUnit, caster, other };
        var mine = (IList)Invoke(service, "AllSharesFrom", caster, units);
        var theirs = (IList)Invoke(service, "AllSharesFrom", other, units);
        SourceState(grant, false, false, false);
        var inactive = (IList)Invoke(service, "AllSharesFrom", caster, units);
        Check(mine.Count == 1 && ReferenceEquals(mine[0], grant) && theirs.Count == 0 && inactive.Count == 1,
            "R3 AllSharesFrom: the prior set holds exactly this caster's shares, in any state, never another caster's");
    }

    // Persistence of a Tactician share (C03A-3): the production share component's saved state (m_Created, m_Suspended) through the
    // game's own save and load path, offline. Native 2.1.7b order (decompiled Assembly-CSharp):
    //  - Save: UnitDescriptor.PreSave runs Buffs.PreSave before Progression.PreSave; Fact.PreSave copies every [JsonProperty] field of
    //    each component into m_ComponentsData (LogicComponentData: ComponentName and the [JsonExtensionData] Data); SaveManager writes
    //    with JsonSerializer.Create(GameSaveSettings()) (Kingmaker.EntitySystem.Persistence.JsonUtility/
    //    DefaultJsonSettings.cs: OptInContractResolver, TypeNameHandling.Auto, PreserveReferencesHandling.Objects).
    //  - Load: ThreadedGameLoader reads every fact with the same settings; UnitDescriptor.PostLoad then runs Buffs.PostLoad before
    //    Progression.PostLoad (whose first step is Features.PostLoad); Fact.PostLoad re-creates the components from the blueprint
    //    (InitializeLogicInternal), writes the saved fields back by name and calls each component's PostLoad; UnitDescriptor.TurnOn
    //    later turns the features on before the buffs, and Fact.TurnOn calls each component's OnTurnOn. A loaded component's
    //    OnFactActivate is not called.
    // UnitDescriptor declares Buffs before Progression, so a save writes the carried feature in full inside the share's component data
    // and the feature collection names it by $ref; the reverse order is checked as well. The slice: the unit's genuine buff and
    // feature collections in an envelope written and read with the genuine DefaultSettings. In a real save the unit encloses its facts
    // and is written first, so every Owner is a $ref to it; the slice's reference resolver binds that one id to the unit (the saved
    // unit when writing, the loading unit when reading) and numbers every other object as the default resolver does.
    // Probe-only stand-ins (removed afterwards; nothing in the product). On the desktop runtime a native method that reads a component's
    // name cannot even be compiled (UnityEngine.Object.name inlines an engine call), so: Fact.PreSave runs as a Harmony reverse-patched
    // copy of its native IL with only the name read rewritten to the probe's name table (Buff.PreSave adds only a cleanup of
    // m_StoredFacts, which a share never has); Fact.PostLoad runs natively through a transpiler that rewrites two calls only, the
    // component rebuild InitializeLogicInternal (Object.Instantiate is an engine call; the stand-in clones each blueprint component and
    // runs the native OnInitialized) and the by-name component lookup (the same SingleOrDefault over the probe's names); ResourcesLibrary.
    // TryGetBlueprint answers the probe library's identities; and the base FactCollection.AddFact (existing) and RemoveFact(Fact) stand
    // in for the probe's feat only (the native fact constructor and the collection's update event need the engine; the native
    // FeatureCollection overrides still run).
    sealed class ByReference : IEqualityComparer<object>
    {
        bool IEqualityComparer<object>.Equals(object a, object b) { return ReferenceEquals(a, b); }
        int IEqualityComparer<object>.GetHashCode(object value) { return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(value); }
    }
    sealed class SliceReferences : IReferenceResolver
    {
        readonly Dictionary<string, object> byId = new Dictionary<string, object>();
        readonly Dictionary<object, string> byObject = new Dictionary<object, string>(new ByReference());
        int next;
        public SliceReferences(object unit) { byId["unit"] = unit; byObject[unit] = "unit"; }
        public object ResolveReference(object context, string reference) { object value; return byId.TryGetValue(reference, out value) ? value : null; }
        public string GetReference(object context, object value)
        {
            string id;
            if (!byObject.TryGetValue(value, out id)) { id = (++next).ToString(CultureInfo.InvariantCulture); byObject[value] = id; byId[id] = value; }
            return id;
        }
        public bool IsReferenced(object context, object value) { return byObject.ContainsKey(value); }
        public void AddReference(object context, string reference, object value) { byId[reference] = value; byObject[value] = reference; }
    }
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class SavedShareUnit
    {
        [JsonProperty] public BuffCollection Buffs;
        [JsonProperty] public FeatureCollection Features;
    }
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class SavedShareUnitFeaturesFirst
    {
        [JsonProperty] public FeatureCollection Features;
        [JsonProperty] public BuffCollection Buffs;
    }

    static BlueprintBuff persistShare;
    static Dictionary<string, BlueprintScriptableObject> persistLibrary;
    static readonly Dictionary<object, string> componentNames = new Dictionary<object, string>(new ByReference());
    static int nameReads, rebuildCalls, lookupCalls;
    static bool preSaveCopied;

    static string ComponentName(UnityEngine.Object value)
    {
        string name;
        if ((object)value != null && componentNames.TryGetValue(value, out name)) return name;
        throw new InvalidOperationException("probe: a component outside the persistence checks was named: " +
            ((object)value == null ? "null" : value.GetType().Name + " " + (names.TryGetValue(value, out name) ? name : "unnamed")));
    }
    static IEnumerable<HarmonyLib.CodeInstruction> PreSaveNames(IEnumerable<HarmonyLib.CodeInstruction> instructions)
    {
        MethodInfo standIn = typeof(CavalierChassisProbe).GetMethod("ComponentName", F);
        foreach (HarmonyLib.CodeInstruction instruction in instructions)
        {
            MethodInfo called = instruction.operand as MethodInfo;
            if (called != null && called.Name == "get_name" && called.DeclaringType == typeof(UnityEngine.Object))
            {
                instruction.opcode = System.Reflection.Emit.OpCodes.Call;
                instruction.operand = standIn;
                nameReads++;
            }
            yield return instruction;
        }
    }
    // The reverse-patch target: replaced by a copy of the native Fact.PreSave (with the name read rewritten) before any call.
    static void NativePreSave(Fact fact) { throw new NotImplementedException("probe: Fact.PreSave copy missing"); }
    // The reverse-patch target for the native Fact.ActivateNewComponents (its warning for a component new since the save reads the
    // component's name; that read is rewritten), which FactCollection.TurnOn and Fact.TurnOn call through TurnOnSeams.
    static void NativeActivateNewComponents(Fact fact) { throw new NotImplementedException("probe: Fact.ActivateNewComponents copy missing"); }
    static int activationCalls;
    static IEnumerable<HarmonyLib.CodeInstruction> TurnOnSeams(IEnumerable<HarmonyLib.CodeInstruction> instructions)
    {
        MethodInfo copy = typeof(CavalierChassisProbe).GetMethod("NativeActivateNewComponents", F);
        foreach (HarmonyLib.CodeInstruction instruction in instructions)
        {
            MethodInfo called = instruction.operand as MethodInfo;
            if (called != null && called.Name == "ActivateNewComponents" && called.DeclaringType == typeof(Fact)) { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = copy; activationCalls++; }
            yield return instruction;
        }
    }
    static IEnumerable<HarmonyLib.CodeInstruction> PostLoadSeams(IEnumerable<HarmonyLib.CodeInstruction> instructions)
    {
        MethodInfo rebuild = typeof(CavalierChassisProbe).GetMethod("RebuildComponents", F), lookup = typeof(CavalierChassisProbe).GetMethod("ComponentNamed", F);
        foreach (HarmonyLib.CodeInstruction instruction in instructions)
        {
            MethodInfo called = instruction.operand as MethodInfo;
            if (called != null && called.Name == "InitializeLogicInternal" && called.DeclaringType == typeof(Fact)) { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = rebuild; rebuildCalls++; }
            else if (called != null && called.Name == "SingleOrDefault" && called.DeclaringType == typeof(Enumerable) && called.GetParameters().Length == 2) { instruction.operand = lookup; lookupCalls++; }
            yield return instruction;
        }
    }
    // The native lookup's own closure names the saved component (its captured LogicComponentData); the match is by the probe's names.
    static GameLogicComponent ComponentNamed(IEnumerable<GameLogicComponent> components, Func<GameLogicComponent, bool> nativeLookup)
    {
        object closure = nativeLookup.Target;
        object saved = closure.GetType().GetFields(F).Single(f => f.FieldType.Name == "LogicComponentData").GetValue(closure);
        string wanted = (string)saved.GetType().GetField("ComponentName", F).GetValue(saved);
        return components.SingleOrDefault(c => ComponentName(c) == wanted);
    }
    // InitializeLogicInternal's native steps with Object.Instantiate replaced by a clone (the clone takes the blueprint component's name).
    static void RebuildComponents(Fact fact, bool isPostLoad)
    {
        if (fact.Components.Count > 0) return;
        MethodInfo clone = typeof(object).GetMethod("MemberwiseClone", F);
        foreach (GameLogicComponent item in ((IEnumerable<GameLogicComponent>)typeof(Fact).GetMethod("ExtractComponents", F).Invoke(fact, null)).ToArray())
        {
            GameLogicComponent copy = (GameLogicComponent)clone.Invoke(item, null);
            IntPtr block = Marshal.AllocHGlobal(64);
            Marshal.Copy(new byte[64], 0, block, 64);
            cachedPtr.SetValue(copy, block);
            componentNames[copy] = ComponentName(item);
            copy.Fact = fact;
            fact.Components.Add(copy);
        }
        typeof(Fact).GetMethod("OnInitialized", F).Invoke(fact, null);
        typeof(Fact).GetProperty("Initialized", F).GetSetMethod(true).Invoke(fact, new object[] { true });
    }
    static bool BlueprintStandIn(string assetId, ref BlueprintScriptableObject __result)
    {
        BlueprintScriptableObject found;
        if (persistLibrary == null || assetId == null || !persistLibrary.TryGetValue(assetId, out found)) return true;
        __result = found;
        return false;
    }
    static bool RemoveFactStandIn(FactCollection __instance, Fact fact)
    {
        if (fact == null || standInFeat == null || !ReferenceEquals(fact.Blueprint, standInFeat)) return true;
        if (__instance.RawFacts.Remove(fact)) SourceState(fact, false, false, false);
        return false;
    }

    // DefaultJsonSettings' static constructor cannot run offline (its CollectionsConverter reads the command line through
    // BuildModeUtility, and Initialize reads Application.isEditor: engine calls), so the probe builds the same settings by the same
    // rule: CommonConverters over the loaded assemblies (every non-abstract, non-generic JsonConverter with a parameterless constructor
    // outside the Newtonsoft namespaces, WanzyeeStudio's last, then StringEnumConverter and VersionConverter), the
    // OptInContractResolver, Auto type names, preserved object references, included defaults and serialized reference loops. A
    // converter whose constructor needs the engine is left out and named; Initialize only adds an editor-only reference resolver.
    // The native BlueprintConverter writes through a reverse-patched copy of its own WriteJson (its error branch reads the blueprint's
    // name, an engine call, rewritten like Fact.PreSave's) and reads through its own ReadJson.
    static void NativeBlueprintWrite(object converter, JsonWriter writer, object value, JsonSerializer serializer) { throw new NotImplementedException("probe: BlueprintConverter.WriteJson copy missing"); }
    sealed class SaveBlueprintConverter : JsonConverter
    {
        public readonly JsonConverter Native;
        public SaveBlueprintConverter(JsonConverter native) { Native = native; }
        public override bool CanConvert(Type objectType) { return Native.CanConvert(objectType); }
        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer) { return Native.ReadJson(reader, objectType, existingValue, serializer); }
        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer) { NativeBlueprintWrite(Native, writer, value, serializer); }
    }
    // BlueprintScriptableObject names BlueprintConverter in its own [JsonConverter] attribute, so the type's contract carries it (ahead of
    // the settings' converters); the probe's resolver is the native OptInContractResolver with that contract converter routed through
    // SaveBlueprintConverter.
    sealed class SaveContractResolver : OptInContractResolver
    {
        protected override JsonContract CreateContract(Type objectType)
        {
            JsonContract contract = base.CreateContract(objectType);
            if (contract.Converter != null && contract.Converter.GetType().FullName == "Kingmaker.EntitySystem.Persistence.JsonUtility.BlueprintConverter") contract.Converter = new SaveBlueprintConverter(contract.Converter);
            return contract;
        }
    }
    static JsonSerializerSettings saveSettings;
    static readonly List<string> omittedConverters = new List<string>();
    static JsonSerializerSettings GameSaveSettings()
    {
        if (saveSettings != null) return saveSettings;
        List<JsonConverter> converters = new List<JsonConverter>();
        IEnumerable<Type> candidates = AppDomain.CurrentDomain.GetAssemblies().SelectMany(assembly => { try { return assembly.GetTypes(); } catch (Exception) { return new Type[0]; } })
            .Where(v => typeof(JsonConverter).IsAssignableFrom(v)).Where(v => !v.IsAbstract && !v.IsGenericTypeDefinition).Where(v => v.GetConstructor(new Type[0]) != null)
            .Where(v => v.Namespace == null || !v.Namespace.StartsWith("Newtonsoft.Json")).OrderBy(v => v.Namespace != null && v.Namespace.StartsWith("WanzyeeStudio"))
            .Union(new[] { typeof(Newtonsoft.Json.Converters.StringEnumConverter), typeof(Newtonsoft.Json.Converters.VersionConverter) });
        foreach (Type type in candidates.ToArray())
        {
            try { converters.Add((JsonConverter)Activator.CreateInstance(type)); }
            catch (Exception) { omittedConverters.Add(type.FullName); }
        }
        saveSettings = new JsonSerializerSettings
        {
            Converters = converters,
            ContractResolver = new SaveContractResolver(),
            TypeNameHandling = TypeNameHandling.Auto,
            PreserveReferencesHandling = PreserveReferencesHandling.Objects,
            DefaultValueHandling = DefaultValueHandling.Include,
            ReferenceLoopHandling = ReferenceLoopHandling.Serialize
        };
        return saveSettings;
    }
    static UnitDescriptor PersistUnit(string id)
    {
        UnitDescriptor unit = Unit(null, false, null, 0);
        typeof(UnitDescriptor).GetField("Buffs", F).SetValue(unit, new BuffCollection(unit));
        typeof(UnitDescriptor).GetField("State", F).SetValue(unit, FormatterServices.GetUninitializedObject(typeof(UnitState)));
        Entity(unit, id);
        return unit;
    }
    // One share as the native AddBuff makes it: the buff's components from its registered blueprint, then the production activation.
    static object PersistShare(UnitDescriptor recipient, UnitEntityData caster)
    {
        Buff buff = (Buff)FormatterServices.GetUninitializedObject(typeof(Buff));
        typeof(Fact).GetField("Blueprint", F).SetValue(buff, persistShare);
        typeof(Fact).GetField("m_Components", F).SetValue(buff, new List<GameLogicComponent>());
        typeof(OwnedFact<UnitDescriptor>).GetProperty("Owner", F).GetSetMethod(true).Invoke(buff, new object[] { recipient });
        MechanicsContext context = (MechanicsContext)FormatterServices.GetUninitializedObject(typeof(MechanicsContext));
        typeof(MechanicsContext).GetField("m_CasterReference", F).SetValue(context, Ref(caster, caster.UniqueId));
        typeof(Buff).GetField("m_Context", F).SetValue(buff, context);
        RebuildComponents(buff, false);
        SourceState(buff, true, false, true);
        recipient.Buffs.RawFacts.Add(buff);
        object holder = buff.Components.Single(c => c.GetType().Name == "CavalierTacticianShare");
        InvokeOn(holder, "OnFactActivate");
        return holder;
    }
    static Fact CreatedOf(object holder) { return (Fact)Get(holder, "Created"); }
    static bool SuspendedOf(object holder) { return (bool)Get(holder, "IsSuspended"); }
    static Buff BuffOf(object holder) { return (Buff)((GameLogicComponent)holder).Fact; }
    static object[] HoldersOn(UnitDescriptor unit)
    {
        return unit.Buffs.RawFacts.OfType<Buff>().SelectMany(b => b.Components.Where(c => c.GetType().Name == "CavalierTacticianShare")).Cast<object>().ToArray();
    }
    static int FeatCount(UnitDescriptor unit, BlueprintFeature feat) { return unit.Progression.Features.RawFacts.Count(f => ReferenceEquals(f.Blueprint, feat)); }
    // The native end of a share (Buff.Remove: deactivation runs the component's OnFactDeactivate, then the buff leaves the collection).
    static void EndShare(object holder)
    {
        Buff buff = BuffOf(holder);
        SourceState(buff, true, true, true);
        InvokeOn(holder, "OnFactDeactivate");
        SourceState(buff, false, false, false);
        buff.Owner.Buffs.RawFacts.Remove(buff);
    }
    static string SaveUnit(UnitDescriptor unit, bool featuresFirst)
    {
        foreach (Fact fact in unit.Buffs.RawFacts.Concat(unit.Progression.Features.RawFacts).ToArray()) NativePreSave(fact);
        JsonSerializer serializer = JsonSerializer.Create(GameSaveSettings());
        serializer.ReferenceResolver = new SliceReferences(unit);
        System.IO.StringWriter text = new System.IO.StringWriter(CultureInfo.InvariantCulture);
        using (JsonTextWriter writer = new JsonTextWriter(text))
        {
            if (featuresFirst) serializer.Serialize(writer, new SavedShareUnitFeaturesFirst { Features = unit.Progression.Features, Buffs = unit.Buffs });
            else serializer.Serialize(writer, new SavedShareUnit { Buffs = unit.Buffs, Features = unit.Progression.Features });
        }
        return text.ToString();
    }
    // Deserialization only (ThreadedGameLoader): the collections come back as saved, before any PostLoad.
    static UnitDescriptor LoadUnit(string json, string id, bool featuresFirst)
    {
        UnitDescriptor loaded = Unit(null, false, null, 0);
        typeof(UnitDescriptor).GetField("State", F).SetValue(loaded, FormatterServices.GetUninitializedObject(typeof(UnitState)));
        Entity(loaded, id);
        JsonSerializer serializer = JsonSerializer.Create(GameSaveSettings());
        serializer.ReferenceResolver = new SliceReferences(loaded);
        BuffCollection buffs; FeatureCollection features;
        using (JsonTextReader reader = new JsonTextReader(new System.IO.StringReader(json)))
        {
            if (featuresFirst) { SavedShareUnitFeaturesFirst slice = serializer.Deserialize<SavedShareUnitFeaturesFirst>(reader); buffs = slice.Buffs; features = slice.Features; }
            else { SavedShareUnit slice = serializer.Deserialize<SavedShareUnit>(reader); buffs = slice.Buffs; features = slice.Features; }
        }
        typeof(UnitDescriptor).GetField("Buffs", F).SetValue(loaded, buffs);
        typeof(UnitProgressionData).GetField("Features", F).SetValue(loaded.Progression, features);
        return loaded;
    }
    static void PostLoadUnit(UnitDescriptor loaded) { loaded.Buffs.PostLoad(loaded); loaded.Progression.Features.PostLoad(loaded); }
    static void TurnOnUnit(UnitDescriptor loaded) { loaded.Progression.Features.TurnOn(); loaded.Buffs.TurnOn(); }
    static UnitDescriptor RoundTrip(UnitDescriptor unit, string id, bool featuresFirst)
    {
        UnitDescriptor loaded = LoadUnit(SaveUnit(unit, featuresFirst), id, featuresFirst);
        PostLoadUnit(loaded);
        TurnOnUnit(loaded);
        return loaded;
    }

    static void PersistenceChecks(Type service, Natives n, BlueprintBuff share, BlueprintFeature outflank, string componentName)
    {
        GameLogicComponent prototype = share.ComponentsArray.OfType<GameLogicComponent>().Single();
        Check(prototype.GetType().Name == "CavalierTacticianShare" && ReferenceEquals(prototype.GetType().GetField("Feat").GetValue(prototype), outflank) &&
            prototype.GetType().GetField("m_Created", F).GetValue(prototype) == null && !(bool)prototype.GetType().GetField("m_Suspended", F).GetValue(prototype),
            "C03A-3 persistence: the registered share buff carries one production share component naming its feat, with no saved state of its own");
        var harmony = new HarmonyLib.Harmony("probe.cavalier.persistence");
        FieldInfo presence = service.GetField("StatePresence", F);
        persistShare = share;
        standInFeat = outflank;
        persistLibrary = new Dictionary<string, BlueprintScriptableObject>(n.ById);
        persistLibrary[share.AssetGuid] = share;
        persistLibrary[outflank.AssetGuid] = outflank;
        componentNames[prototype] = componentName;
        UnitEntityData caster = Entity(Unit(null, false, null, 0), "tactician-persist-caster"), second = Entity(Unit(null, false, null, 0), "tactician-persist-caster-2");
        try
        {
            if (!preSaveCopied)
            {
                nameReads = 0;
                HarmonyLib.Harmony.ReversePatch(typeof(Fact).GetMethod("PreSave", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly),
                    new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("NativePreSave", F)), typeof(CavalierChassisProbe).GetMethod("PreSaveNames", F));
                Check(nameReads == 1, "C03A-3 persistence: the native Fact.PreSave copy differs from the game's only in its one component-name read (" + nameReads + ")");
                nameReads = 0;
                HarmonyLib.Harmony.ReversePatch(typeof(Fact).GetMethod("ActivateNewComponents"), new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("NativeActivateNewComponents", F)),
                    typeof(CavalierChassisProbe).GetMethod("PreSaveNames", F));
                Check(nameReads == 1, "C03A-3 persistence: the native Fact.ActivateNewComponents copy differs from the game's only in its warning's component-name read (" + nameReads + ")");
                preSaveCopied = true;
                nameReads = 0;
                HarmonyLib.Harmony.ReversePatch(typeof(Fact).Assembly.GetType("Kingmaker.EntitySystem.Persistence.JsonUtility.BlueprintConverter", true).GetMethod("WriteJson"),
                    new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("NativeBlueprintWrite", F)), typeof(CavalierChassisProbe).GetMethod("PreSaveNames", F));
                Check(nameReads == 1, "C03A-3 persistence: the native BlueprintConverter.WriteJson copy differs from the game's only in its error branch's blueprint-name read (" + nameReads + ")");
            }
            rebuildCalls = 0; lookupCalls = 0;
            harmony.Patch(typeof(Fact).GetMethod("PostLoad", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly), null, null, new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("PostLoadSeams", F)));
            Check(rebuildCalls == 1 && lookupCalls == 1, "C03A-3 persistence: the native Fact.PostLoad runs with exactly its component rebuild and its by-name lookup rewritten (" + rebuildCalls + "/" + lookupCalls + ")");
            harmony.Patch(typeof(ResourcesLibrary).GetMethods(BindingFlags.Static | BindingFlags.Public).Single(m => m.Name == "TryGetBlueprint" && !m.IsGenericMethodDefinition), new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("BlueprintStandIn", F)));
            activationCalls = 0;
            harmony.Patch(typeof(FactCollection).GetMethod("TurnOn"), null, null, new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("TurnOnSeams", F)));
            harmony.Patch(typeof(Fact).GetMethod("TurnOn"), null, null, new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("TurnOnSeams", F)));
            Check(activationCalls == 2, "C03A-3 persistence: the native FactCollection.TurnOn and Fact.TurnOn run with only their ActivateNewComponents call routed to the copy (" + activationCalls + ")");
            harmony.Patch(typeof(FactCollection).GetMethod("AddFact", new[] { typeof(BlueprintFact), typeof(MechanicsContext) }), new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("AddFactStandIn", F)));
            harmony.Patch(typeof(FactCollection).GetMethod("RemoveFact", new[] { typeof(Fact) }), new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("RemoveFactStandIn", F)));
            presence.SetValue(null, new Func<UnitEntityData, bool>(u => true));
            JsonSerializerSettings settings = GameSaveSettings();
            Check(settings.ContractResolver is OptInContractResolver && settings.TypeNameHandling == TypeNameHandling.Auto && settings.PreserveReferencesHandling == PreserveReferencesHandling.Objects &&
                settings.Converters.Count(conv => conv.GetType().FullName == "Kingmaker.EntitySystem.Persistence.JsonUtility.BlueprintConverter") == 1 &&
                settings.ContractResolver.ResolveContract(typeof(BlueprintFeature)).Converter is SaveBlueprintConverter &&
                omittedConverters.SequenceEqual(new[] { "Kingmaker.EntitySystem.Persistence.JsonUtility.CollectionConverters.CollectionsConverter" }),
                "C03A-3 persistence: the slice is written and read with the game's save settings built by DefaultJsonSettings' own rule (opt-in resolver, Auto type names, preserved object references, the blueprint converter); only CollectionsConverter is left out, inert without the saves-support argument (" + string.Join(",", omittedConverters.ToArray()) + ")");

            // A carrier, saved as UnitDescriptor orders it (buffs before features).
            UnitDescriptor a = PersistUnit("tactician-persist-a");
            object holderA = PersistShare(a, caster);
            Fact createdA = CreatedOf(holderA);
            Check(createdA != null && a.Progression.Features.RawFacts.Contains(createdA) && FeatCount(a, outflank) == 1, "C03A-3 persistence: the production activation creates and carries the feat on an untrained recipient");
            string jsonA = SaveUnit(a, false);
            JObject savedA = JObject.Parse(jsonA);
            JObject dataA = (JObject)savedA["Buffs"]["m_Facts"][0]["m_ComponentsData"][0];
            string[] keysA = dataA.Properties().Select(p => p.Name).Where(k => !k.StartsWith("$")).OrderBy(k => k, StringComparer.Ordinal).ToArray();
            JToken featureEntry = savedA["Features"]["m_Facts"][0];
            Check((string)dataA["ComponentName"] == componentName && keysA.SequenceEqual(new[] { "ComponentName", "m_Created", "m_Suspended" }) && (bool)dataA["m_Suspended"] == false &&
                typeof(Buff).GetField("m_StoredFacts", F).GetValue(BuffOf(holderA)) == null,
                "C03A-3 persistence: Fact.PreSave saves exactly the component's two [JsonProperty] fields under its name; the feat itself is not saved (it comes from the registered blueprint); a share stores no facts, so Buff.PreSave's own cleanup has nothing to do (" + string.Join(",", keysA) + ")");
            Check(dataA["m_Created"]["$id"] != null && ((string)dataA["m_Created"]["$type"]).StartsWith("Kingmaker.UnitLogic.Feature,") && (string)dataA["m_Created"]["Blueprint"] == outflank.AssetGuid &&
                (string)dataA["m_Created"]["Owner"]["$ref"] == "unit" && featureEntry["$ref"] != null && (string)featureEntry["$ref"] == (string)dataA["m_Created"]["$id"],
                "C03A-3 persistence: buffs first, the carried feature is written once in full inside the share's data (typed, by its feat's stable id) and the feature collection names it by reference");
            UnitDescriptor loadedA = LoadUnit(jsonA, "tactician-persist-a", false);
            Buff loadedBuffA = loadedA.Buffs.RawFacts.OfType<Buff>().Single();
            Fact loadedFeatA = loadedA.Progression.Features.RawFacts.Single();
            Check(ReferenceEquals(loadedBuffA.Blueprint, share) && loadedBuffA.Components.Count == 0 && ReferenceEquals(loadedBuffA.Owner, loadedA) && loadedFeatA is Feature &&
                ReferenceEquals(loadedFeatA.Blueprint, outflank) && ReferenceEquals(((Feature)loadedFeatA).Owner, loadedA) && !ReferenceEquals(loadedFeatA, createdA),
                "C03A-3 persistence: deserialized, the share buff and the carried feature come back on the loading unit by their stable identities, the share's components not yet rebuilt");
            loadedA.Buffs.PostLoad(loadedA);
            object loadedHolderA = HoldersOn(loadedA).Single();
            Check(ReferenceEquals(CreatedOf(loadedHolderA), loadedFeatA) && !SuspendedOf(loadedHolderA) && ReferenceEquals(loadedHolderA.GetType().GetField("Feat").GetValue(loadedHolderA), outflank) &&
                ReferenceEquals(((OwnedGameLogicComponent<UnitDescriptor>)loadedHolderA).Owner, loadedA),
                "C03A-3 cold load: at Buffs.PostLoad, before Progression.PostLoad, the rebuilt holder's carried fact is the very object in the loaded feature collection and its PostLoad keeps it");
            loadedA.Progression.Features.PostLoad(loadedA);
            TurnOnUnit(loadedA);
            Check(ReferenceEquals(CreatedOf(loadedHolderA), loadedFeatA) && FeatCount(loadedA, outflank) == 1 && !SuspendedOf(loadedHolderA),
                "C03A-3 cold load: features then buffs turned on, the carrier keeps exactly the one restored fact; nothing is added or removed on load");
            EndShare(loadedHolderA);
            Check(FeatCount(loadedA, outflank) == 0 && CreatedOf(loadedHolderA) == null,
                "C03A-3 persistence: a loaded carrier whose share then ends (native expiry) removes the restored fact by reference, leaving no feat behind");

            // Review r02 of 08A: a Tactician patch is lost, and the recipient is a Sacred Huntsmaster whose native class feature, turned on
            // before any buff, copies the feat to the pet. No companion patch stands here.
            Type patchPolicy = K("KingmakerMountedCombat.Integration.CavalierPatchPolicy"); Func<string, bool, UnitDescriptor[]> hunter = (id, owned) =>
            {
                UnitDescriptor master = LoadUnit(jsonA, id, false), beast = PersistUnit(id + "-pet"); typeof(UnitDescriptor).GetField("Master", F).SetValue(beast, Ref(Entity(master, id), id)); typeof(UnitDescriptor).GetField("m_Pet", F).SetValue(master, Ref(beast.Unit, beast.Unit.UniqueId));
                ShareFeaturesWithCompanion tactics = New<ShareFeaturesWithCompanion>("probe-r2-tactics"); tactics.Features = new[] { outflank }; Feature hunt = SourceFact<Feature>(New<BlueprintFeature>("probe-r2-hunter-tactics"), master, tactics); SourceState(hunt, true, false, false);
                master.Buffs.PostLoad(master); if (owned) master.Progression.Features.RawFacts.Add(SourceFact<Feature>(outflank, master)); foreach (Fact fact in master.Progression.Features.RawFacts.Where(item => !ReferenceEquals(item, hunt)).ToArray()) fact.PostLoad();
                master.Progression.Features.RawFacts.Insert(0, hunt); TurnOnUnit(master); return new[] { master, beast };
            };
            UnitDescriptor[] passed = hunter("tactician-hunter-open", false); Check(FeatCount(passed[1], outflank) == 1, "control: without the companion patch the native class feature copies a lent feat to the pet on load");
            foreach (string lost in new[] { "LevelUpController.ApplyLevelup", "ShareFeaturesWithCompanion.OnTurnOn", "FeatureCollection.AddFact" })
            {
                Invoke(patchPolicy, "Start", null, null); Invoke(patchPolicy, "Apply", "Tactician", lost, (Action)(() => { throw new InvalidOperationException("changed"); }), null);
                try
                {
                    UnitDescriptor[] pair = hunter("tactician-hunter-lost", false); object holder = HoldersOn(pair[0]).Single(); bool away = FeatCount(pair[0], outflank) == 0 && FeatCount(pair[1], outflank) == 0 && CreatedOf(holder) == null && SuspendedOf(holder); EndShare(holder);
                    UnitDescriptor[] ownPair = hunter("tactician-hunter-own", true); object second2 = HoldersOn(ownPair[0]).Single(); bool kept = FeatCount(ownPair[0], outflank) == 1 && FeatCount(ownPair[1], outflank) == 1; EndShare(second2);
                    Check(away && FeatCount(pair[0], outflank) == 0 && FeatCount(pair[1], outflank) == 0 && kept && FeatCount(ownPair[0], outflank) == 1 && FeatCount(ownPair[1], outflank) == 1,
                        "C08A-3 with " + lost + " lost a saved share is inert before any feature turns on: nothing reaches the pet, also after the share ends, while a master's own feat stays and is passed on as the game does");
                    UnitDescriptor back = hunter("tactician-hunter-back", false)[0]; back.Progression.Features.RawFacts.RemoveAt(0); string resaved = SaveUnit(back, false); Invoke(patchPolicy, "Start", null, null); UnitDescriptor healthy = LoadUnit(resaved, "tactician-hunter-back", false); PostLoadUnit(healthy); TurnOnUnit(healthy);
                    Check(FeatCount(healthy, outflank) == 1, "C08A-3 saved so and loaded with every patch in place, the running share lends again");
                }
                finally { Invoke(patchPolicy, "Start", null, null); }
            }

            // The reverse order: the feature collection first, the share's data naming the feature by reference.
            UnitDescriptor b = PersistUnit("tactician-persist-b");
            object holderB = PersistShare(b, caster);
            string jsonB = SaveUnit(b, true);
            JObject savedB = JObject.Parse(jsonB);
            JToken dataB = savedB["Buffs"]["m_Facts"][0]["m_ComponentsData"][0];
            Check(dataB["m_Created"]["$ref"] != null && (string)dataB["m_Created"]["$ref"] == (string)savedB["Features"]["m_Facts"][0]["$id"],
                "C03A-3 persistence: features first, the share's data names the carried feature by reference");
            UnitDescriptor loadedB = RoundTrip(b, "tactician-persist-b", true);
            object loadedHolderB = HoldersOn(loadedB).Single();
            Check(CreatedOf(holderB) != null && ReferenceEquals(CreatedOf(loadedHolderB), loadedB.Progression.Features.RawFacts.Single()) && FeatCount(loadedB, outflank) == 1,
                "C03A-3 persistence: either order restores the carried reference to the loaded feature itself");

            // The carried fact gone at save time (removed while the holder was not listening): the saved reference is an orphan.
            UnitDescriptor c = PersistUnit("tactician-persist-c");
            object holderC = PersistShare(c, caster);
            c.Progression.Features.RawFacts.Remove(CreatedOf(holderC));
            string jsonC = SaveUnit(c, false);
            JObject savedC = JObject.Parse(jsonC);
            Check(savedC["Buffs"]["m_Facts"][0]["m_ComponentsData"][0]["m_Created"]["$id"] != null && ((JArray)savedC["Features"]["m_Facts"]).Count == 0,
                "C03A-3 persistence: a carried fact already gone from the unit is saved only as the share's orphan reference");
            UnitDescriptor loadedC = LoadUnit(jsonC, "tactician-persist-c", false);
            loadedC.Buffs.PostLoad(loadedC);
            object loadedHolderC = HoldersOn(loadedC).Single();
            Check(CreatedOf(loadedHolderC) == null && !SuspendedOf(loadedHolderC), "C03A-3 persistence: PostLoad drops a carried reference whose fact is gone");
            loadedC.Progression.Features.PostLoad(loadedC);
            TurnOnUnit(loadedC);
            Fact restoredC = CreatedOf(loadedHolderC);
            Check(restoredC != null && loadedC.Progression.Features.RawFacts.Contains(restoredC) && FeatCount(loadedC, outflank) == 1,
                "C03A-3 cold load: a live share whose carried fact was dropped recreates it at TurnOn when no source holds the feat (as for a fact lost while the share lasts)");
            EndShare(loadedHolderC);
            Check(FeatCount(loadedC, outflank) == 0, "C03A-3 persistence: the recreated fact ends with its share");
            // The same orphan on a recipient that now holds the feat independently: nothing is recreated and nothing adopted.
            UnitDescriptor loadedC2 = LoadUnit(jsonC, "tactician-persist-c2", false);
            Feature independentC2 = SourceFact<Feature>(outflank, loadedC2);
            loadedC2.Progression.Features.RawFacts.Add(independentC2);
            PostLoadUnit(loadedC2);
            TurnOnUnit(loadedC2);
            object loadedHolderC2 = HoldersOn(loadedC2).Single();
            Check(CreatedOf(loadedHolderC2) == null && FeatCount(loadedC2, outflank) == 1 && loadedC2.Progression.Features.RawFacts.Contains(independentC2),
                "C03A-3 cold load: a dropped carried reference on a recipient holding the feat from another source recreates nothing and adopts nothing");

            // A suspended holder saved (a level-up that threw before its resume): the suspension survives the save and the load's
            // TurnOn resumes it.
            UnitDescriptor d = PersistUnit("tactician-persist-d");
            object holderD = PersistShare(d, caster);
            InvokeOn(holderD, "SuspendCarrier");
            Check(SuspendedOf(holderD) && CreatedOf(holderD) == null && FeatCount(d, outflank) == 0, "C03A-3 persistence: a suspended holder carries nothing and the feat is off the unit");
            string jsonD = SaveUnit(d, false);
            JToken dataD = JObject.Parse(jsonD)["Buffs"]["m_Facts"][0]["m_ComponentsData"][0];
            UnitDescriptor loadedD = LoadUnit(jsonD, "tactician-persist-d", false);
            loadedD.Buffs.PostLoad(loadedD);
            object loadedHolderD = HoldersOn(loadedD).Single();
            Check((bool)dataD["m_Suspended"] && dataD["m_Created"].Type == JTokenType.Null && SuspendedOf(loadedHolderD) && CreatedOf(loadedHolderD) == null,
                "C03A-3 persistence: the suspension and the empty carried reference round-trip");
            loadedD.Progression.Features.PostLoad(loadedD);
            TurnOnUnit(loadedD);
            Check(!SuspendedOf(loadedHolderD) && CreatedOf(loadedHolderD) != null && FeatCount(loadedD, outflank) == 1,
                "C03A-3 cold load: TurnOn resumes a saved stale suspension and recreates the fact the share still owes");

            // A save that already holds the debt (written before the load rule, or between a load and its TurnOn): a live share that
            // carries nothing while no other holder carries and the feat is absent. The first TurnOn after the load repays it.
            UnitDescriptor h = PersistUnit("tactician-persist-h");
            object holderH = PersistShare(h, caster);
            h.Progression.Features.RawFacts.Remove(CreatedOf(holderH));
            holderH.GetType().GetField("m_Created", F).SetValue(holderH, null);
            string jsonH = SaveUnit(h, false);
            UnitDescriptor loadedH = LoadUnit(jsonH, "tactician-persist-h", false);
            PostLoadUnit(loadedH);
            object loadedHolderH = HoldersOn(loadedH).Single();
            Check(JObject.Parse(jsonH)["Buffs"]["m_Facts"][0]["m_ComponentsData"][0]["m_Created"].Type == JTokenType.Null && CreatedOf(loadedHolderH) == null && FeatCount(loadedH, outflank) == 0,
                "C03A-3 persistence: a save holding a live share that carries nothing beside an absent feat loads with that debt");
            TurnOnUnit(loadedH);
            Check(CreatedOf(loadedHolderH) != null && loadedH.Progression.Features.RawFacts.Contains(CreatedOf(loadedHolderH)) && FeatCount(loadedH, outflank) == 1,
                "C03A-3 cold load: the first TurnOn after the load repays a saved debt (no reference was dropped at this load)");

            // An independent owner: the share carries nothing, and nothing is adopted through the save.
            UnitDescriptor e = PersistUnit("tactician-persist-e");
            Feature own = SourceFact<Feature>(outflank, e);
            e.Progression.Features.RawFacts.Add(own);
            object holderE = PersistShare(e, caster);
            Check(CreatedOf(holderE) == null && FeatCount(e, outflank) == 1, "C03A-3 persistence: on a trained recipient the share carries nothing");
            UnitDescriptor loadedE = RoundTrip(e, "tactician-persist-e", false);
            object loadedHolderE = HoldersOn(loadedE).Single();
            Fact loadedOwn = loadedE.Progression.Features.RawFacts.Single();
            Check(CreatedOf(loadedHolderE) == null && FeatCount(loadedE, outflank) == 1, "C03A-3 persistence: after the load the trained recipient's own fact is still independent and not duplicated");
            EndShare(loadedHolderE);
            Check(FeatCount(loadedE, outflank) == 1 && loadedE.Progression.Features.RawFacts.Contains(loadedOwn), "C03A-3 persistence: the loaded share ends without touching the independent owner");

            // Two casters' shares on one recipient: exactly one carries after the load, and ending it hands the restored fact on.
            UnitDescriptor f = PersistUnit("tactician-persist-f");
            object firstF = PersistShare(f, caster), secondF = PersistShare(f, second);
            Check(CreatedOf(firstF) != null && CreatedOf(secondF) == null && FeatCount(f, outflank) == 1, "C03A-3 persistence: of two shares only the first carries");
            UnitDescriptor loadedF = RoundTrip(f, "tactician-persist-f", false);
            object[] loadedHoldersF = HoldersOn(loadedF);
            Fact loadedFeatF = loadedF.Progression.Features.RawFacts.Single();
            Check(loadedHoldersF.Length == 2 && ReferenceEquals(CreatedOf(loadedHoldersF[0]), loadedFeatF) && CreatedOf(loadedHoldersF[1]) == null && FeatCount(loadedF, outflank) == 1,
                "C03A-3 persistence: after the load exactly one of two shares carries the one restored fact");
            EndShare(loadedHoldersF[0]);
            Check(ReferenceEquals(CreatedOf(loadedHoldersF[1]), loadedFeatF) && FeatCount(loadedF, outflank) == 1, "C03A-3 persistence: the loaded carrier's end hands the restored fact to the other share");
            EndShare(loadedHoldersF[1]);
            Check(FeatCount(loadedF, outflank) == 0, "C03A-3 persistence: the last loaded share's end removes it");

            // A share that ended before the save: nothing of it is saved or restored.
            UnitDescriptor g = PersistUnit("tactician-persist-g");
            object holderG = PersistShare(g, caster);
            EndShare(holderG);
            UnitDescriptor loadedG = RoundTrip(g, "tactician-persist-g", false);
            Check(loadedG.Buffs.RawFacts.Count == 0 && FeatCount(loadedG, outflank) == 0, "C03A-3 persistence: a share that ended before the save leaves no buff and no feat to restore");

            // Level-up copies (native): LevelUpController.RequestPreview and LevelUpPlanUnitHolder.RequestPlan deserialize
            // UnitSerialization.Serialize(real unit), during which UnitStripConverter (UnitSerialization.Active) writes the buff
            // collection as {}; the copy then gets Buffs.SetupPreview, PostLoad and TurnOn. The slice is written with UnitSerialization
            // active and the game's converters, read back, set up and turned on the same way.
            BlueprintFeature otherFeat = n.Teamwork[1];
            UnitDescriptor real = PersistUnit("tactician-copy-real");
            Feature otherOwn = Ranked(SourceFact<Feature>(otherFeat, real));
            real.Progression.Features.RawFacts.Add(otherOwn);
            object carrierReal = PersistShare(real, caster);
            FieldInfo serializing = typeof(UnitSerialization).GetField("s_Count", F);
            string copyJson;
            serializing.SetValue(null, 1);
            try { copyJson = SaveUnit(real, false); }
            finally { serializing.SetValue(null, 0); }
            UnitDescriptor copy = LoadUnit(copyJson, "tactician-copy", false);
            copy.Buffs.SetupPreview(copy);
            PostLoadUnit(copy);
            TurnOnUnit(copy);
            PrerequisiteFeature needsOutflank = New<PrerequisiteFeature>("probe-copy-prerequisite");
            needsOutflank.Feature = outflank;
            Check(((JObject)JObject.Parse(copyJson)["Buffs"]).Count == 0 && copy.Buffs.RawFacts.Count == 0 && HoldersOn(copy).Length == 0 && FeatCount(copy, outflank) == 1 &&
                copy.Progression.Features.GetRank(outflank) >= outflank.Ranks && needsOutflank.Check(null, copy, null),
                "C03A-1 level-up copy (native shape): UnitStripConverter writes the buffs as {}, so the copy has no share but holds the temporary feat; natively its rank refuses a permanent pick and it satisfies a prerequisite");
            Invoke(service, "StripPreview", real, copy);
            Check(FeatCount(copy, outflank) == 0 && copy.Progression.Features.GetRank(outflank) < outflank.Ranks && !needsOutflank.Check(null, copy, null),
                "C03A-1 level-up copy: the real unit's carrier removes the temporary feat from the copy; a permanent pick of it is allowed and a prerequisite it alone met is not met");
            Check(FeatCount(copy, otherFeat) == 1 && ReferenceEquals(CreatedOf(carrierReal), real.Progression.Features.RawFacts.Single(fact => ReferenceEquals(fact.Blueprint, outflank))) && real.Progression.Features.RawFacts.Contains(otherOwn),
                "C03A-1 level-up copy: an independently owned feat stays in the copy and the real unit keeps its share's fact");
            Feature pickedInCopy = Ranked(SourceFact<Feature>(outflank, copy));
            copy.Progression.Features.RawFacts.Add(pickedInCopy);
            Invoke(service, "StripPreview", real, copy);
            Check(copy.Progression.Features.RawFacts.Contains(pickedInCopy) && FeatCount(copy, outflank) == 1,
                "C03A-1 level-up copy: the same copy requested again (the plan unit) is not stripped twice, so a pick applied to it stays");
            UnitDescriptor trained = PersistUnit("tactician-copy-trained");
            trained.Progression.Features.RawFacts.Add(Ranked(SourceFact<Feature>(outflank, trained)));
            object nonCarrier = PersistShare(trained, caster);
            serializing.SetValue(null, 1);
            try { copyJson = SaveUnit(trained, false); }
            finally { serializing.SetValue(null, 0); }
            UnitDescriptor trainedCopy = LoadUnit(copyJson, "tactician-copy-trained-copy", false);
            trainedCopy.Buffs.SetupPreview(trainedCopy);
            PostLoadUnit(trainedCopy);
            TurnOnUnit(trainedCopy);
            Invoke(service, "StripPreview", trained, trainedCopy);
            Check(CreatedOf(nonCarrier) == null && FeatCount(trainedCopy, outflank) == 1 && needsOutflank.Check(null, trainedCopy, null),
                "C03A-1 level-up copy: a feat the recipient owns independently (its share carries nothing) stays in the copy");
        }
        finally
        {
            presence.SetValue(null, null);
            harmony.UnpatchAll("probe.cavalier.persistence");
            persistShare = null; persistLibrary = null; standInFeat = null; componentNames.Clear();
        }
    }

    // Cavalier Sprint 04A registration: the level 11 feature and its two preference toggles in the compiled product.
    public static int RunMightyRegistration(Assembly product)
    {
        kmc = product; passed = 0; failures.Clear();
        Type unity = typeof(BlueprintFeature);
        while (unity.FullName != "UnityEngine.Object") unity = unity.BaseType;
        cachedPtr = unity.GetField("m_CachedPtr", F);
        Type ids = K("KingmakerMountedCombat.Domain.CavalierBlueprintIds");
        Natives n = NativeLibrary();
        object graph = Register(n.ById, n.All);
        var feature = (BlueprintFeature)Get(graph, "MightyCharge");
        var trip = (Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility)Get(graph, "MightyTrip");
        var push = (Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility)Get(graph, "MightyBullRush");
        Check(feature.AssetGuid == (string)Invoke(ids, "Guid", "MightyCharge.Feature") && trip.AssetGuid == (string)Invoke(ids, "Guid", "MightyCharge.TripToggle") && trip.Buff.AssetGuid == (string)Invoke(ids, "Guid", "MightyCharge.TripBuff") &&
            push.AssetGuid == (string)Invoke(ids, "Guid", "MightyCharge.BullRushToggle") && push.Buff.AssetGuid == (string)Invoke(ids, "Guid", "MightyCharge.BullRushBuff") &&
            new BlueprintScriptableObject[] { feature, trip, push, trip.Buff, push.Buff }.All(b => n.ById.ContainsKey(b.AssetGuid) && ReferenceEquals(n.ById[b.AssetGuid], b)), "C04A-3 the feature, toggles and preference buffs are registered under their own stable identities");
        LevelEntry[] entries = ((BlueprintProgression)Get(graph, "Progression")).LevelEntries;
        Check(entries.Sum(e => e.Features.Count(f => ReferenceEquals(f, feature))) == 1 && entries[10].Features.Contains(feature) && !entries[9].Features.Contains(feature), "C04A-1 Mighty Charge at 11, not 10, once");
        Check(feature.ComponentsArray.OfType<AddFacts>().Single().Facts.SequenceEqual(new BlueprintUnitFact[] { trip, push }) && feature.ComponentsArray.Length == 1, "C04A-3 the feature grants both toggles, so retraining removes them");
        foreach (var toggle in new[] { trip, push })
            Check(!toggle.IsOnByDefault && toggle.ActivateImmediately && toggle.DeactivateImmediately && !toggle.DeactivateIfCombatEnded && !toggle.OnlyInCombat && toggle.ComponentsArray.Length == 0 &&
                toggle.Group == Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbilityGroup.None && !ReferenceEquals(toggle.Icon, null) && toggle.Buff.IsHiddenInUI,
                "C04A-2 " + names[toggle] + " starts off, costs no action or resource, stays set outside combat, has an icon and hides its own buff");
        Check(!ReferenceEquals(feature.Icon, null) && !((List<string>)Get(graph, "Warnings")).Any(w => w.IndexOf("Mighty", StringComparison.Ordinal) >= 0), "Mighty Charge has an icon and registers without a warning");
        Natives bare = NativeLibrary(); foreach (string donor in new[] { "ChargeIconGuid", "TripIconGuid", "BullRushIconGuid" }) bare.ById.Remove((string)Get(K("KingmakerMountedCombat.Integration.CavalierMightyBlueprints"), donor));
        object plain = Register(bare.ById, bare.All);
        Check(((List<string>)Get(plain, "Warnings")).Count(w => w.IndexOf("no icon to borrow; Mighty Charge", StringComparison.Ordinal) >= 0) == 3, "missing icon donors are reported and never stop registration");
        Console.WriteLine("  Mighty Charge registration probe: PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }

    // Cavalier Sprint 04B registration: Supreme Charge at 20 on the base path, with the native Stunned and Staggered conditions.
    public static int RunSupremeRegistration(Assembly product)
    {
        kmc = product; passed = 0; failures.Clear();
        Type unity = typeof(BlueprintFeature);
        while (unity.FullName != "UnityEngine.Object") unity = unity.BaseType;
        cachedPtr = unity.GetField("m_CachedPtr", F);
        Natives n = NativeLibrary();
        object graph = Register(n.ById, n.All);
        var feature = (BlueprintFeature)Get(graph, "SupremeCharge");
        Check(feature.AssetGuid == (string)Invoke(K("KingmakerMountedCombat.Domain.CavalierBlueprintIds"), "Guid", "SupremeCharge.Feature") && ReferenceEquals(n.ById[feature.AssetGuid], feature), "C04B-1 Supreme Charge is registered under its reserved identity");
        LevelEntry[] entries = ((BlueprintProgression)Get(graph, "Progression")).LevelEntries;
        Check(entries.Sum(e => e.Features.Count(f => ReferenceEquals(f, feature))) == 1 && entries[19].Features.Contains(feature) && !entries[18].Features.Contains(feature), "C04B-1 Supreme Charge at 20, not 19, once");
        Type holder = K("KingmakerMountedCombat.Integration.CavalierCapstoneBlueprints");
        Check(ReferenceEquals(Get(graph, "Stunned"), n.ById[(string)Get(holder, "StunnedGuid")]) && ReferenceEquals(Get(graph, "Staggered"), n.ById[(string)Get(holder, "StaggeredGuid")]), "C04B-2 the native Stunned and Staggered conditions, unchanged");
        Check(!ReferenceEquals(feature.Icon, null) && feature.ComponentsArray.Length == 1 && feature.ComponentsArray[0].GetType().Name == "CavalierCapstoneCharge", "C04B-1 one damage component and an icon");
        Natives bare = NativeLibrary(); bare.ById.Remove((string)Get(holder, "StunnedGuid")); string refused = null;
        try { Register(bare.ById, bare.All); } catch (Exception e) { refused = (e.InnerException ?? e).Message; }
        Check(refused != null && refused.Contains("stunned condition") && !bare.ById.ContainsKey(feature.AssetGuid), "a missing native condition refuses registration by name and changes nothing");
        Console.WriteLine("  Supreme Charge registration probe: PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }

    // Cavalier Sprint 04C registration: the one archetype, applied by the genuine native progression data.
    public static int RunGendarmeRegistration(Assembly product)
    {
        kmc = product; passed = 0; failures.Clear();
        Type unity = typeof(BlueprintFeature);
        while (unity.FullName != "UnityEngine.Object") unity = unity.BaseType;
        cachedPtr = unity.GetField("m_CachedPtr", F);
        Natives n = NativeLibrary();
        object graph = Register(n.ById, n.All);
        var c = (BlueprintCharacterClass)Get(graph, "Class"); var progression = (BlueprintProgression)Get(graph, "Progression");
        var archetype = (BlueprintArchetype)Get(graph, "Gendarme");
        Check(c.Archetypes.Length == 1 && ReferenceEquals(c.Archetypes[0], archetype) && archetype.AssetGuid == (string)Invoke(K("KingmakerMountedCombat.Domain.CavalierBlueprintIds"), "Guid", "Archetype.Gendarme") &&
            ReferenceEquals(n.ById[archetype.AssetGuid], archetype) && ReferenceEquals(archetype.GetParentClass(), c), "C04C-1 one archetype of the one Cavalier class, which resolves its class while the class is not offered");
        var applied = new ProgressionData(progression);
        LevelEntry[] plain = applied.LevelEntries.ToArray();
        Check(applied.CanAddArchetype(archetype), "C04C-1 the native progression accepts the archetype's removals");
        applied.AddArchetype(archetype);
        Func<string, int[]> levels = key => Enumerable.Range(1, 20).SelectMany(level => applied.GetLevelEntry(level).Features.Where(f => names.ContainsKey(f) && names[f] == key).Select(f => level)).ToArray();
        Func<string, int[]> before = key => plain.SelectMany(entry => entry.Features.Where(f => names.ContainsKey(f) && names[f] == key).Select(f => entry.Level)).ToArray();
        Check(levels("CavalierCombatFeatSelection").SequenceEqual(new[] { 1, 3, 6, 9, 12, 15, 18, 20 }) && before("CavalierCombatFeatSelection").SequenceEqual(new[] { 6, 12, 18 }), "C04C-1 exactly eight combat picks at 1, 3, 6, 9, 12, 15, 18 and 20, one each (the base path keeps 6, 12 and 18)");
        foreach (string gone in new[] { "CavalierTacticianFeature", "CavalierGreaterTacticianFeature", "CavalierMasterTacticianFeature", "CavalierTacticianSelection", "CavalierSupremeChargeFeature" })
            Check(before(gone).Length > 0 && levels(gone).Length == 0, "C04C-1 the gendarme never gains " + gone + " (its resource, commands and choices come only with it)");
        Check(levels("CavalierTransfixingChargeFeature").SequenceEqual(new[] { 20 }) && before("CavalierTransfixingChargeFeature").Length == 0, "C04C-3 Transfixing Charge at 20, on the gendarme path only");
        foreach (var kept in new Dictionary<string, int> { { "CavalierProficiencies", 1 }, { "CavalierOrderSelection", 1 }, { "CavalierMountFeature", 1 }, { "CavalierChallengeFeature", 1 }, { "CavalierChargeFeature", 3 }, { "CavalierBannerFeature", 5 }, { "CavalierMightyChargeFeature", 11 }, { "CavalierDemandingChallengeFeature", 12 }, { "CavalierGreaterBannerFeature", 14 } })
            Check(levels(kept.Key).SequenceEqual(new[] { kept.Value }), "C04C-2 the gendarme keeps " + kept.Key + " at " + kept.Value + ", once");
        Check(applied.LevelEntries.Sum(e => e.Features.Count) == 8 + 9 + 1, "C04C-1 nothing else is added or left over");
        Check(ReferenceEquals(progression.LevelEntries[0], plain[0]) && progression.LevelEntries[0].Features.Count == 6, "C04C-2 the base path's own entries are untouched");
        var orders = (IDictionary)Get(graph, "Orders");
        Check(orders.Values.Cast<BlueprintProgression>().All(o => o.Classes.Single() == c && o.Archetypes.Length == 0) && ((BlueprintProgression)Get(graph, "BondProgression")).Archetypes.Length == 0,
            "C04C-2 all six orders and the mount progression follow the class, so both paths keep them");
        Check(!archetype.ReplaceStartingEquipment && !archetype.ReplaceClassSkills && archetype.AddSkillPoints == 0 && archetype.BaseAttackBonus == null && archetype.WillSave == null && !archetype.RemoveSpellbook && archetype.ReplaceSpellbook == null,
            "C04C-1 same kit, skills, skill points, base attack and saves");
        Console.WriteLine("  Gendarme registration probe: PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }

    public static int RunChallenge(Assembly product)
    {
        kmc = product;
        Type unity = typeof(BlueprintFeature);
        while (unity.FullName != "UnityEngine.Object") unity = unity.BaseType;
        cachedPtr = unity.GetField("m_CachedPtr", F);
        Natives n = NativeLibrary();
        object graph = Register(n.ById, n.All);
        var blueprint = (BlueprintBuff)Get(graph, "ChallengeMark");
        var cls = (BlueprintCharacterClass)Get(graph, "Class");
        ChallengeChecks(graph, cls, K("KingmakerMountedCombat.Integration.CavalierClassBlueprints"));
        var probeType = K("KingmakerMountedCombat.Diagnostics.CavalierCreationProbe");
        var probe = Activator.CreateInstance(probeType, F, null, new object[] { new Func<UnitDescriptor>(() => { throw new Exception("final read failed"); }), graph }, null);
        var active = probeType.GetField("active", F);
        if (active.GetValue(null) != null) throw new InvalidOperationException("Creation observer already active in detached test");
        try
        {
            active.SetValue(null, probe);
            Invoke(probeType, "Logged", new Exception("earlier observed exception"));
            var trace = (Newtonsoft.Json.Linq.JObject)InvokeOn(probe, "Capture");
            Check((int)trace["exceptionCount"] == 1 && (string)trace["uberExceptions"][0]["exception"] == "System.Exception: earlier observed exception" &&
                ((string)trace["finalSnapshotError"]).Contains("final read failed"),
                "creation trace retains the observed exception and the separate failure of the final owner read");
        }
        finally { active.SetValue(null, null); }
        var service = K("KingmakerMountedCombat.Integration.CavalierChallengeService");
        var player = new object();
        var deferred = new List<Buff>();
        var readGraph = typeof(CavalierChassisProbe).GetMethod("GraphReader", F).MakeGenericMethod(graph.GetType()).Invoke(null, new[] { graph });
        var start = new object[] { new Action<string>(Console.WriteLine), readGraph, new Func<object>(() => player),
            new Func<IEnumerable<UnitEntityData>>(() => new UnitEntityData[0]), new Action<Buff>(deferred.Add) };
        try
        {
            Invoke(service, "Start", start);
            var ledger = Get(service, "Current");
            var cmdType = typeof(Kingmaker.UnitLogic.Commands.UnitUseAbility);
            var cmd = FormatterServices.GetUninitializedObject(cmdType);
            var cast = (Kingmaker.UnitLogic.Abilities.AbilityData)FormatterServices.GetUninitializedObject(typeof(Kingmaker.UnitLogic.Abilities.AbilityData));
            typeof(Kingmaker.UnitLogic.Abilities.AbilityData).GetField("Blueprint", F).SetValue(cast, Get(graph, "ChallengeAbility"));
            cmdType.GetField("Spell", F).SetValue(cmd, cast);
            Check((bool)Invoke(service, "ShouldInterrupt", cmd), "C02A-1 a queued Challenge that lost its executor is rejected before the native Act boundary");
            typeof(Kingmaker.UnitLogic.Abilities.AbilityData).GetField("Blueprint", F).SetValue(cast, New<BlueprintAbility>("unrelated-ability"));
            Check(!(bool)Invoke(service, "ShouldInterrupt", cmd), "C02A-1 the same command with an unrelated ability keeps its native result");
            var caster = Entity(Unit(n.Human, false, cls, 5), "challenge-caster");
            var target = Entity(Unit(n.Human, false, null, 0), "challenge-target");
            typeof(UnitDescriptor).GetField("Buffs", F).SetValue(target.Descriptor, new BuffCollection(target.Descriptor));
            typeof(UnitDescriptor).GetField("State", F).SetValue(target.Descriptor, FormatterServices.GetUninitializedObject(typeof(UnitState)));
            GuardChecks(graph, caster, target);
            var first = ChallengeMarkInstance(blueprint, caster, target);
            InvokeOn(first, "OnFactActivate");
            var firstBuff = (Buff)first.Fact;
            Check(firstBuff.IsPermanent && firstBuff.EndTime > TimeSpan.FromDays(2) && ReferenceEquals(InvokeOn(ledger, "SourceOf", caster.UniqueId), firstBuff),
                "C02A-2 the active permanent native buff has no expiry at the two-day boundary");
            InvokeOn(first, "HandlePartyCombatStateChanged", false);
            Check(deferred.Count == 1 && ReferenceEquals(firstBuff, deferred[0]) && ReferenceEquals(InvokeOn(ledger, "SourceOf", caster.UniqueId), null),
                "C02A-2 combat end releases the source and passes its exact buff to the removal queue");
            var second = ChallengeMarkInstance(blueprint, caster, target);
            InvokeOn(second, "OnFactActivate");
            InvokeOn(first, "OnFactDeactivate");
            Check(ReferenceEquals(InvokeOn(ledger, "SourceOf", caster.UniqueId), second.Fact),
                "C02A-2 late native deactivation of the first buff preserves the same caster's successor on the same target");
            InvokeOn(second, "OnAreaBeginUnloading");
            InvokeOn(second, "OnAreaBeginUnloading");
            Check((int)Get(ledger, "Count") == 0 && deferred.Count == 2 && ReferenceEquals(deferred[1], second.Fact),
                "C02A-2 area invalidation closes the successor and queues its native removal once");
            InvokeOn(second, "OnFactDeactivate");
            Check((int)Get(ledger, "Count") == 0, "C02A-2 later deactivation leaves the successor closed");
            Invoke(service, "Stop", blueprint);
            Check(!(bool)Get(service, "Enabled") && Get(ledger, "ReportHookFault") == null, "C02A-2 stop clears the reporter and closes admission");
            Invoke(service, "Start", start);
            Check((bool)Get(service, "Enabled") && (int)Get(Get(service, "Current"), "Count") == 0,
                "C02A-2 re-enable starts with an empty session");
        }
        finally
        {
            Invoke(service, "Stop", blueprint);
        }
        Console.WriteLine("CAVALIER CHALLENGE ADAPTER PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }

    // The class's own clothes: the owner's outfit B, or the Fighter's clothes when the game lacks one of its parts.
    static void OutfitChecks()
    {
        string[] man = { "551682302c6f9b146b7657c52b5cabac", "ee223a40b07047d49af833d7b37fa1a5", "8fb44557ca06c51449fbcd3ba57f9f6e", "535419869ab5ff2448556c6bf320cc6a", "cd93b3f182d542d4d8a4b46a7da87e4f" };
        string[] woman = { "d771acb96d986484dbd006a78a65cdba", "3375e29a9cb86694ab03ec85d6f980f7", "c4bebdc17f1fa9f4b969e90565941e8f", "b6ddd325cc180834e91007d8f6f0b07e", "c54f49e75f8c9a34891349b2761ce701" };
        FieldInfo library = typeof(ResourcesLibrary).GetField("s_LibraryObject", F); object heldLibrary = library.GetValue(null);
        Func<string, EquipmentEntityLink> link = id => new EquipmentEntityLink { AssetId = id };
        Func<string, object[]> register = absent =>
        {
            LibraryScriptableObject books = (LibraryScriptableObject)FormatterServices.GetUninitializedObject(typeof(LibraryScriptableObject));
            typeof(LibraryScriptableObject).GetProperty("ResourceNamesByAssetId").GetSetMethod(true).Invoke(books, new object[] { man.Concat(woman).Where(id => id != absent).ToDictionary(id => id, id => "resource_" + id) });
            library.SetValue(null, books);
            Natives n = NativeLibrary();
            // The Fighter as in 2.1.7b: the tunic and his own belts. Another class holds one more part of the outfit; the animal class holds no lists at all.
            n.Fighter.EquipmentEntities = new Kingmaker.Visual.CharacterSystem.KingmakerEquipmentEntity[1];
            n.Fighter.MaleEquipmentEntities = new[] { link(man[0]), link("67b5adfbb99269b43bb3ca00438626c8") }; n.Fighter.FemaleEquipmentEntities = new[] { link(woman[0]), link("8061ab0f406f7f84e8d36eada05f97a7") };
            n.Wizard.MaleEquipmentEntities = new[] { null, link(man[4]) }; n.Wizard.FemaleEquipmentEntities = new EquipmentEntityLink[0];
            n.Animal.MaleEquipmentEntities = null; n.Animal.FemaleEquipmentEntities = null;
            if (!n.ById.Values.Contains(n.Wizard)) n.Add("0000000000000000000000000000a0f1", n.Wizard);
            object[] before = Links(n);
            object graph = Register(n.ById, n.All);
            Check(Links(n).SequenceEqual(before) && n.Fighter.PrimaryColor == 7 && n.Fighter.SecondaryColor == 9, "C08A outfit: every other class keeps its own lists, link objects and colors");
            return new object[] { n, Get(graph, "Class"), string.Join("; ", ((IEnumerable<string>)Get(graph, "NativeInputs")).ToArray()) };
        };
        try
        {
            object[] row = register(null); Natives all = (Natives)row[0]; BlueprintCharacterClass c = (BlueprintCharacterClass)row[1];
            Check(c.GetClothesLinks(Gender.Male, Race.Human).Select(x => x.AssetId).SequenceEqual(man) && c.GetClothesLinks(Gender.Female, Race.Human).Select(x => x.AssetId).SequenceEqual(woman) &&
                c.PrimaryColor == 22 && c.SecondaryColor == 18 && c.EquipmentEntities.Length == 0 && c.HasEquipmentEntities(), "C08A outfit: the class wears exactly outfit B, as a man and as a woman, in 22 / 18, without the Fighter's shared pieces");
            Check(Enum.GetValues(typeof(Race)).Cast<Race>().All(race => c.GetClothesLinks(Gender.Male, race).Count == 5 && c.GetClothesLinks(Gender.Female, race).Count == 5), "C08A outfit: every race gets the same five parts");
            Check(ReferenceEquals(c.MaleEquipmentEntities[0], all.Fighter.MaleEquipmentEntities[0]) && ReferenceEquals(c.FemaleEquipmentEntities[0], all.Fighter.FemaleEquipmentEntities[0]) &&
                ReferenceEquals(c.MaleEquipmentEntities[4], all.Wizard.MaleEquipmentEntities[1]), "C08A outfit: a part that a class already holds is that class's own link object");
            Check(((string)row[2]).Contains("; outfit=B harness;"), "C08A outfit: the registration log names the outfit");
            foreach (string absent in new[] { man[2], woman[4] })
            {
                row = register(absent); all = (Natives)row[0]; c = (BlueprintCharacterClass)row[1];
                Check(c.MaleEquipmentEntities.SequenceEqual(all.Fighter.MaleEquipmentEntities) && c.FemaleEquipmentEntities.SequenceEqual(all.Fighter.FemaleEquipmentEntities) && !ReferenceEquals(c.MaleEquipmentEntities, all.Fighter.MaleEquipmentEntities) &&
                    c.EquipmentEntities.Length == 1 && c.PrimaryColor == 7 && c.SecondaryColor == 9 && ((string)row[2]).Contains("the game has no equipment entity " + absent), "C08A outfit: without part " + absent + " the class keeps all of the Fighter's clothes and colors, and the log says why");
            }
        }
        finally { library.SetValue(null, heldLibrary); }
    }
    static object[] Links(Natives n)
    {
        return new[] { n.Fighter, n.Wizard, n.Animal }.SelectMany(item => new object[] { item.EquipmentEntities, item.MaleEquipmentEntities, item.FemaleEquipmentEntities }
            .Concat((item.MaleEquipmentEntities ?? new EquipmentEntityLink[0]).Concat(item.FemaleEquipmentEntities ?? new EquipmentEntityLink[0]).Cast<object>())).ToArray();
    }

    public static int RunChassis(Assembly product, string[] writers, string[] publicationCallers, int serviceCalls, int classAssignments, bool updateTouchesClasses)
    {
        kmc = product;
        Type unityObject = typeof(BlueprintFeature); while (unityObject.FullName != "UnityEngine.Object") unityObject = unityObject.BaseType;
        cachedPtr = unityObject.GetField("m_CachedPtr", F);
        Type blueprints = K("KingmakerMountedCombat.Integration.CavalierClassBlueprints");

        // C01A-1: the actual graph, twice.
        Natives a = NativeLibrary();
        int before = a.All.Count;
        object graph = Register(a.ById, a.All);
        BlueprintCharacterClass c = (BlueprintCharacterClass)Get(graph, "Class");
        BlueprintProgression progression = (BlueprintProgression)Get(graph, "Progression");
        BlueprintFeatureSelection orderSelection = (BlueprintFeatureSelection)Get(graph, "OrderSelection");
        BlueprintFeature proficiencies = (BlueprintFeature)Get(graph, "Proficiencies");
        IDictionary orders = (IDictionary)Get(graph, "Orders");
        Check(a.All.Count == before + AloneIds().Length && AloneIds().All(g => a.ById.ContainsKey(g)) && Ids(false).All(g => !a.ById.ContainsKey(g)), "C01A-1 registration adds the " + AloneIds().Length + " active identities and no reserved one");
        Check(AloneIds().Count(g => ReferenceEquals(a.ById[g], c)) == 1 && a.All.Count(x => ReferenceEquals(x, c)) == 1, "C01A-1 one class");
        Check(c.HitDie == DiceType.D10 && c.SkillPoints == 4 && !c.PrestigeClass && !c.HideIfRestricted && c.Spellbook == null && !c.IsArcaneCaster && !c.IsDivineCaster, "C01A-1 d10, 4 + Int ranks, no spellbook");
        Check(ReferenceEquals(c.BaseAttackBonus, a.Bab) && ReferenceEquals(c.FortitudeSave, a.Good) && ReferenceEquals(c.ReflexSave, a.Poor) && ReferenceEquals(c.WillSave, a.Poor), "C01A-1 full BAB, good Fortitude, poor Reflex and Will (native tables)");
        bool tables = true;
        for (int level = 1; level <= 20; level++) tables &= c.BaseAttackBonus.GetBonus(level) == level && c.FortitudeSave.GetBonus(level) == 2 + level / 2 && c.ReflexSave.GetBonus(level) == level / 3 && c.WillSave.GetBonus(level) == level / 3;
        Check(tables && c.BaseAttackBonus.GetBonus(20) == 20 && c.FortitudeSave.GetBonus(20) == 12 && c.ReflexSave.GetBonus(20) == 6 && c.WillSave.GetBonus(20) == 6, "C01A-1 BAB and saves at levels 1-20 through the native GetBonus, +20/+12/+6/+6 at 20");
        Check(c.ClassSkills.SequenceEqual(new[] { StatType.SkillAthletics, StatType.SkillMobility, StatType.SkillPersuasion }), "C01A-1 class skills Athletics, Mobility, Persuasion");
        BlueprintUnitFact[] granted = proficiencies.ComponentsArray.OfType<AddFacts>().Single().Facts;
        Check(granted.Length == 6 && granted.SequenceEqual(new BlueprintUnitFact[] { a.Simple, a.Martial, a.Light, a.Medium, a.Heavy, a.Shields }), "C01A-1 simple and martial weapons, light, medium and heavy armor, shields (no tower shield)");
        Check(c.StartingGold == 411 && c.StartingItems.Length == 1 && ReferenceEquals(c.StartingItems[0], a.Longsword) && !ReferenceEquals(c.StartingItems, a.Fighter.StartingItems) && c.PrimaryColor == 7, "C01A-1 the fighter's ordinary melee kit and gold, copied (the fighter's arrays untouched), and his colors while no game library is there");
        Check(progression.LevelEntries.Length == 20 && ReferenceEquals(progression.Classes.Single(), c), "C01A-1 a twenty-level progression of this class");
        string[] layout = progression.LevelEntries.Select(entry => entry.Level + ":" + string.Join("+", entry.Features.Select(f => names.ContainsKey(f) ? names[f] : "?").ToArray())).ToArray();
        Check(layout[0] == "1:CavalierProficiencies+CavalierOrderSelection+CavalierMountFeature+CavalierChallengeFeature+CavalierTacticianFeature+CavalierTacticianSelection" && layout[2] == "3:CavalierChargeFeature" && layout[5] == "6:CavalierCombatFeatSelection" &&
            layout[8] == "9:CavalierGreaterTacticianFeature+CavalierTacticianSelection" && layout[11] == "12:CavalierDemandingChallengeFeature+CavalierCombatFeatSelection" &&
            layout[16] == "17:CavalierMasterTacticianFeature+CavalierTacticianSelection" && layout[17] == "18:CavalierCombatFeatSelection" &&
            layout[4] == "5:CavalierBannerFeature" && layout[13] == "14:CavalierGreaterBannerFeature" && layout[10] == "11:CavalierMightyChargeFeature" && layout[19] == "20:CavalierSupremeChargeFeature" &&
            layout.Where((x, i) => i != 0 && i != 2 && i != 4 && i != 5 && i != 8 && i != 10 && i != 11 && i != 13 && i != 16 && i != 17 && i != 19).All(x => x.EndsWith(":")), "C01A-1 L1 proficiencies, one order choice, the mount, Challenge and Tactician with its pick (bound once: later Challenge rows are resource increases); Cavalier’s Charge at 3, Greater Tactician and a pick at 9, Demanding Challenge at 12, Master Tactician and a pick at 17, base combat picks at 6, 12, 18; no inert entry (" + string.Join(" ", layout) + ")");
        ChallengeChecks(graph, c, blueprints);
        string[] menuOrder = { "Sword", "Lion", "Cockatrice", "Shroud", "Paw", "Flame" };
        Check(orderSelection.AllFeatures.Select((f, i) => ReferenceEquals(f, orders[Enum.Parse(K("KingmakerMountedCombat.Domain.CavalierOrder"), menuOrder[i])])).All(x => x) &&
            orderSelection.Features.SequenceEqual(orderSelection.AllFeatures), "C01A-1 the order menu holds exactly the six order progressions (Paw included), by reference");
        Check(orderSelection.Obligatory && orderSelection.AllFeatures.Length == 6 && orderSelection.AllFeatures.Distinct().Count() == 6 && orders.Count == 6 &&
            progression.LevelEntries.Sum(e => e.Features.Count(f => ReferenceEquals(f, orderSelection))) == 1, "C01A-1 six orders, offered once, one pick at level 1");
        Check(c.ComponentsArray.Length == 3 && c.ComponentsArray[2].GetType().Name == "CavalierExistingPetPrerequisite" && c.ComponentsArray[0] is PrerequisiteNoClassLevel && ReferenceEquals(((PrerequisiteNoClassLevel)c.ComponentsArray[0]).CharacterClass, a.Animal), "C01A-1 the vanilla player-class animal exclusion (with the bond's order-path rule third)");
        OutfitChecks();
        // The second inspection: a fresh library gives the same identities and the same layout.
        Natives b = NativeLibrary();
        object graph2 = Register(b.ById, b.All);
        Invoke(blueprints, "Validate", graph2, b.ById, b.All);
        Invoke(blueprints, "Validate", graph, a.ById, a.All);
        BlueprintProgression progression2 = (BlueprintProgression)Get(graph2, "Progression");
        string[] layout2 = progression2.LevelEntries.Select(entry => entry.Level + ":" + string.Join("+", entry.Features.Select(f => names.ContainsKey(f) ? names[f] : "?").ToArray())).ToArray();
        Check(layout.SequenceEqual(layout2) && AloneIds().All(g => b.ById.ContainsKey(g)) && ((BlueprintCharacterClass)Get(graph2, "Class")).AssetGuid == c.AssetGuid, "C01A-1 second inspection: same identities and layout in a fresh library, both graphs self-validate");

        // The documented native identities, pinned literally (the fixture keys its stand-ins by the product's constants).
        string[][] pins = {
            new[] { "FighterClassGuid", "48ac8db94d5de7645906c7d0ad3bcfbd" }, new[] { "AnimalClassGuid", "4cd1757a0eea7694ba5c933729a53920" },
            new[] { "FullBabGuid", "b3057560ffff3514299e8b93e7648a9d" }, new[] { "GoodSaveGuid", "ff4662bde9e75f145853417313842751" },
            new[] { "PoorSaveGuid", "dc0c7c1aba755c54f96c089cdf7d14a3" }, new[] { "SimpleWeaponsGuid", "e70ecf1ed95ca2f40b754f1adb22bbdd" },
            new[] { "MartialWeaponsGuid", "203992ef5b35c864390b4e4a1e200629" }, new[] { "LightArmorGuid", "6d3728d4e9c9898458fe5e9532951132" },
            new[] { "MediumArmorGuid", "46f4fb320f35704488ba3d513397789d" }, new[] { "HeavyArmorGuid", "1b0f68188dcc435429fb87a022239681" },
            new[] { "ShieldsGuid", "cb8686e7357a68c42bdd9d4e65334633" }, new[] { "CombatPickGuid", "41c8486641f7d6d4283ca9dae4147a9f" },
            new[] { "HalflingRaceGuid", "b0c3ef2729c498f47970bb50fa1acd30" } };
        Check(pins.All(pin => (string)Get(blueprints, pin[0]) == pin[1]), "C01A-3 the native identities are the documented ones (handoff table)");

        // C01A-2: order skills, exclusivity, Paw and pets, decided by the native prerequisites.
        string[] orderNames = { "Sword", "Lion", "Cockatrice", "Shroud", "Paw", "Flame" };
        Dictionary<string, StatType[]> expectedSkills = new Dictionary<string, StatType[]>
        {
            { "Sword", new[] { StatType.SkillKnowledgeWorld, StatType.SkillLoreReligion } }, { "Lion", new[] { StatType.SkillKnowledgeWorld } }, { "Cockatrice", new StatType[0] },
            { "Shroud", new[] { StatType.SkillKnowledgeWorld, StatType.SkillLoreReligion } }, { "Paw", new[] { StatType.SkillLoreNature } }, { "Flame", new[] { StatType.SkillKnowledgeWorld, StatType.SkillLoreNature } }
        };
        Dictionary<string, BlueprintProgression> byName = new Dictionary<string, BlueprintProgression>();
        foreach (DictionaryEntry entry in orders) byName[entry.Key.ToString()] = (BlueprintProgression)entry.Value;
        foreach (string order in orderNames)
        {
            BlueprintProgression o = byName[order];
            Check(o.ComponentsArray.OfType<AddClassSkill>().Select(s => s.Skill).SequenceEqual(expectedSkills[order]) && o.ComponentsArray.OfType<AddClassSkill>().Count() == expectedSkills[order].Length,
                "C01A-2 (structure) " + order + " carries its class skills once, on its own fact (native AddClassSkill releases them with the fact)");
        }
        Check(c.ClassSkills.Intersect(new[] { StatType.SkillLoreReligion, StatType.SkillLoreNature, StatType.SkillKnowledgeWorld }).Count() == 0, "C01A-2 the class itself carries no order skill");
        UnitDescriptor halfling = Unit(a.Halfling, false, null, 0);
        UnitDescriptor human = Unit(a.Human, false, null, 0);
        UnitDescriptor gnome = Unit(a.Gnome, false, null, 0);
        UnitDescriptor reducedHuman = Unit(a.Human, false, null, 0); // Reduce Person changes size, never the race fact; the rule reads only the race fact.
        UnitDescriptor pet = Unit(null, true, a.Animal, 2);
        UnitDescriptor petWithoutAnimalLevels = Unit(null, true, null, 0); // a companion levelled by another route.
        foreach (string order in orderNames)
        {
            bool paw = order == "Paw";
            Check(Admits(byName[order], halfling), "C01A-2 " + order + " open to a halfling");
            Check(Admits(byName[order], human) == !paw && Admits(byName[order], gnome) == !paw && Admits(byName[order], reducedHuman) == !paw, "C01A-2 " + order + (paw ? " refused to a human, a gnome and a reduced human" : " open to a human, a gnome and a reduced human"));
        }
        PrerequisiteFeature pawRule = byName["Paw"].ComponentsArray.OfType<PrerequisiteFeature>().Single();
        Check(!pawRule.HideInUI && ReferenceEquals(pawRule.Feature, a.Halfling), "C01A-2 Paw shows its native halfling requirement");
        Check(!c.MeetsPrerequisites(pet, null) && !c.MeetsPrerequisites(petWithoutAnimalLevels, null), "C01A-2 a pet cannot take Cavalier, with or without animal levels (native MeetsPrerequisites)");
        Check(((PrerequisiteNoClassLevel)c.ComponentsArray[0]).Check(null, petWithoutAnimalLevels, null), "C01A-2 control: the animal-level rule alone would admit a companion levelled by another route (Call of the Wild's pet level-up)");
        Check(c.MeetsPrerequisites(human, null) && c.MeetsPrerequisites(halfling, null), "C01A-2 a character can take Cavalier");
        foreach (string order in orderNames)
        {
            UnitDescriptor sworn = Unit(a.Halfling, false, null, 0, byName[order]);
            Check(orderNames.Where(x => x != order).All(x => !Admits(byName[x], sworn)), "C01A-2 a " + order + " cavalier can take no second order");
        }
        Check(orderSelection.AllFeatures.All(f => f.Ranks == 1) && !orderSelection.IgnorePrerequisites && orderSelection.Mode == SelectionMode.Default, "C01A-2 (structure) rank 1 orders, prerequisites honored; the preview transition itself is a native check");

        // C01A-3: a second initialization, a missing reference, a preoccupied identity, a corrupted native table, a write fault.
        string snapshot = Snapshot(b);
        object adopted = Register(b.ById, b.All);
        Check(ReferenceEquals(adopted, graph2) && Snapshot(b) == snapshot, "C01A-3 a second initialization in the same process adopts its retained graph and changes nothing");
        string snapshotA = Snapshot(a);
        rootAnimalOverride = a.Animal;
        Check(ReferenceEquals(Register(a.ById, a.All), graph) && Snapshot(a) == snapshotA, "C01A-3 initializing the first library again after a second one still adopts the first graph");
        rootAnimalOverride = b.Animal;
        string wrongRoot = Refusal(a.ById, a.All);
        rootAnimalOverride = a.Animal;
        Check(wrongRoot != null && Snapshot(a) == snapshotA, "C01A-3 a retained graph is not adopted under another root animal class: " + wrongRoot);
        BlueprintStatProgression keptBab = c.BaseAttackBonus; c.BaseAttackBonus = a.Poor;
        string brokenBab = OfferRefusal(a); bool brokenBabAdopted = ReferenceEquals(lastOfferGraph, graph); c.BaseAttackBonus = keptBab;
        Check(brokenBabAdopted && brokenBab != null && brokenBab.StartsWith("The Cavalier class is not offered") && brokenBab.Contains("table"), "C01A-3 a retained graph with a changed BAB table is adopted (its identities stay registered for saves; registration evidence, not a load) but listed as unfit to offer: " + brokenBab);
        orderSelection.IgnorePrerequisites = true; string ignoring = Refusal(a.ById, a.All); orderSelection.IgnorePrerequisites = false;
        Check(ignoring != null && ignoring.Contains("prerequisites"), "C01A-3 a retained graph whose order menu ignores prerequisites is not adopted: " + ignoring);
        BlueprintFeature[] menu = orderSelection.AllFeatures;
        BlueprintFeature toughness = New<BlueprintFeature>("ToughnessFeature");
        orderSelection.AllFeatures = menu.Select(f => ReferenceEquals(f, orders[Enum.Parse(K("KingmakerMountedCombat.Domain.CavalierOrder"), "Paw")]) ? toughness : f).ToArray();
        string tampered = Refusal(a.ById, a.All);
        orderSelection.AllFeatures = menu;
        Check(tampered != null && tampered.Contains("six orders"), "C01A-3 a retained graph whose order menu was changed is not adopted: " + tampered);
        BlueprintCharacterClass shadow = New<BlueprintCharacterClass>("ShadowClass"); shadow.AssetGuid = c.AssetGuid; a.All.Add(shadow);
        string shadowed = Refusal(a.ById, a.All);
        a.All.Remove(shadow);
        BlueprintProgression sword = (BlueprintProgression)orders[Enum.Parse(K("KingmakerMountedCombat.Domain.CavalierOrder"), "Sword")];
        PrerequisiteNoFeature exclusion = sword.ComponentsArray.OfType<PrerequisiteNoFeature>().First(); BlueprintFeature keptTarget = exclusion.Feature;
        exclusion.Feature = New<BlueprintFeature>("DodgeFeature"); string lostExclusion = Refusal(a.ById, a.All); exclusion.Feature = keptTarget;
        Check(lostExclusion != null && lostExclusion.Contains("excludes exactly the other five orders"), "C01A-3 a retained order whose exclusion was retargeted is not adopted: " + lostExclusion);
        BlueprintFeature lateReserved = New<BlueprintFeature>("LateReservedFeature"); a.Add(Ids(false)[1], lateReserved);
        object readopted = Register(a.ById, a.All);
        Check(ReferenceEquals(readopted, graph) && ((List<string>)Get(readopted, "Warnings")).Any(warning => warning.Contains(Ids(false)[1])), "C01A-3 a later adoption reports a reserved identity claimed since registration");
        a.ById.Remove(Ids(false)[1]); a.All.Remove(lateReserved); Register(a.ById, a.All);
        string keptSimpleGuid = a.Simple.AssetGuid; a.Simple.AssetGuid = "00000000000000000000000000000bad";
        string movedDonor = Refusal(a.ById, a.All); a.Simple.AssetGuid = keptSimpleGuid;
        Check(movedDonor != null && movedDonor.Contains("resolves to itself"), "C01A-3 a retained graph whose borrowed donor no longer carries its own identity is not adopted: " + movedDonor);
        BlueprintUnitFact[] keptFacts = proficiencies.ComponentsArray.OfType<AddFacts>().Single().Facts;
        proficiencies.ComponentsArray.OfType<AddFacts>().Single().Facts = keptFacts.Select(f => ReferenceEquals(f, a.Shields) ? (BlueprintUnitFact)a.Simple : f).ToArray();
        string noShields = Refusal(a.ById, a.All); proficiencies.ComponentsArray.OfType<AddFacts>().Single().Facts = keptFacts;
        Check(noShields != null && noShields.Contains("six donors"), "C01A-3 a retained graph whose proficiency grant lost the shields is not adopted: " + noShields);
        proficiencies.ComponentsArray.OfType<AddFacts>().Single().Facts = null;
        string nullFacts = Refusal(a.ById, a.All); proficiencies.ComponentsArray.OfType<AddFacts>().Single().Facts = keptFacts;
        Check(nullFacts != null, "C01A-3 a malformed proficiency grant is refused, not thrown: " + nullFacts);
        AddProficiencies shieldGrant = a.Shields.ComponentsArray.OfType<AddProficiencies>().Single(); ArmorProficiencyGroup[] keptShields = shieldGrant.ArmorProficiencies;
        shieldGrant.ArmorProficiencies = keptShields.Concat(new[] { ArmorProficiencyGroup.TowerShield }).ToArray();
        string towerLater = OfferRefusal(a); bool towerLaterAdopted = ReferenceEquals(lastOfferGraph, graph) &&
            ((List<string>)Get(lastOfferGraph, "DonorWarnings")).Any(warning => warning.Contains("TowerShield")); shieldGrant.ArmorProficiencies = keptShields;
        Check(towerLaterAdopted && towerLater != null && towerLater.StartsWith("The Cavalier class is not offered") && towerLater.Contains("TowerShield"), "C01A-3 a shared shield donor edited to grant tower shields after registration is adopted (its identities stay registered for saves; registration evidence, not a load) but listed as unfit to offer: " + towerLater);
        FeatureGroup keptGroup = a.CombatPick.Group; a.CombatPick.Group = FeatureGroup.Feat;
        string featGroup = OfferRefusal(a); bool featGroupAdopted = ReferenceEquals(lastOfferGraph, graph); a.CombatPick.Group = keptGroup;
        Check(featGroupAdopted && featGroup != null && featGroup.StartsWith("The Cavalier class is not offered") && featGroup.Contains("combat pick"), "C01A-3 a fighter selection moved out of the combat feat group after registration is adopted (its identities stay registered for saves; registration evidence, not a load) but listed as unfit to offer: " + featGroup);
        BlueprintFeature[] keptOptions = a.CombatPick.AllFeatures; a.CombatPick.AllFeatures = new BlueprintFeature[0];
        string noOptions = OfferRefusal(a); bool noOptionsAdopted = ReferenceEquals(lastOfferGraph, graph); a.CombatPick.AllFeatures = keptOptions;
        Check(noOptionsAdopted && noOptions != null && noOptions.StartsWith("The Cavalier class is not offered") && noOptions.Contains("combat pick"), "C01A-3 a retained graph whose combat pick was emptied is adopted (its identities stay registered for saves; registration evidence, not a load) but listed as unfit to offer: " + noOptions);
        Kingmaker.Blueprints.Items.BlueprintItem[] keptKit = c.StartingItems; c.StartingItems = new Kingmaker.Blueprints.Items.BlueprintItem[0];
        string noKit = OfferRefusal(a); bool noKitAdopted = ReferenceEquals(lastOfferGraph, graph); c.StartingItems = keptKit;
        Check(noKitAdopted && noKit != null && noKit.StartsWith("The Cavalier class is not offered") && noKit.Contains("starting kit"), "C01A-3 a retained graph whose starting kit was emptied is adopted (its identities stay registered for saves; registration evidence, not a load) but listed as unfit to offer: " + noKit);
        rootAnimalOverride = null;
        Check(shadowed != null && shadowed.Contains("nothing else carries that identity"), "C01A-3 a retained graph is not adopted while another object carries its identity in the canonical list: " + shadowed);
        foreach (string missing in new[] { "FullBabGuid", "HalflingRaceGuid", "ShieldsGuid" })
        {
            Natives m = NativeLibrary(); string guid = (string)Get(blueprints, missing); m.All.Remove(m.ById[guid]); m.ById.Remove(guid);
            string s = Snapshot(m); string message = Refusal(m.ById, m.All);
            Check(message != null && message.Contains(guid) && message.Contains("missing") && Snapshot(m) == s && Ids(null).All(g => !m.ById.ContainsKey(g)), "C01A-3 missing " + missing + ": refused, nothing published: " + message);
        }
        foreach (string active in new[] { AloneIds().First(), AloneIds().Last() })
        {
            Natives p = NativeLibrary(); string guid = active;
            BlueprintFeature foreign = New<BlueprintFeature>("ForeignModFeature"); p.Add(guid, foreign);
            string s = Snapshot(p); string message = Refusal(p.ById, p.All);
            Check(message != null && message.Contains(guid) && message.Contains("ForeignModFeature") && ReferenceEquals(p.ById[guid], foreign) && Snapshot(p) == s &&
                Ids(null).Where(g => g != guid).All(g => !p.ById.ContainsKey(g)), "C01A-3 a preoccupied active identity: no foreign replacement, no half-published class: " + message);
        }
        Natives r = NativeLibrary(); string reservedGuid = Ids(false).Last(); BlueprintFeature squatter = New<BlueprintFeature>("ForeignModFeature"); r.Add(reservedGuid, squatter);
        object reservedGraph = Register(r.ById, r.All);
        Check(ReferenceEquals(r.ById[reservedGuid], squatter) && AloneIds().All(g => r.ById.ContainsKey(g)) && ((List<string>)Get(reservedGraph, "Warnings")).Single().Contains(reservedGuid),
            "C01A-3 a reserved identity held by another mod is reported, never fatal: the active graph (and the identities saves name) stays registered (registration evidence, not a load)");
        foreach (string[] corrupt in new[] { new[] { "donorSkill", "a shield donor that also grants a class skill" }, new[] { "pickIgnores", "a combat pick that ignores feat prerequisites" }, new[] { "pickDlc", "a combat pick whose only combat feat needs a DLC" }, new[] { "armorWeapon", "a shield donor that also grants an exotic weapon" }, new[] { "extraFact", "a shield donor that also grants another fact (tower shield proficiency)" }, new[] { "pickUnresolved", "a combat pick option that does not resolve in the library" }, new[] { "kitItem", "a starting item that does not resolve in the library" }, new[] { "identity", "a donor carrying another identity than the one it is found under" }, new[] { "animal", "the animal GUID resolves to another class than the root's companion class" },
            new[] { "kit", "a fighter donor with an empty starting kit" }, new[] { "pickNull", "a combat selection holding a null entry" },
            new[] { "pickNonCombat", "a combat selection with no combat feat" }, new[] { "race", "the halfling GUID resolves to a gnome" }, new[] { "pick", "an empty combat feat selection" }, new[] { "simple", "a simple proficiency with only a dagger" },
            new[] { "buckler", "a shield proficiency without the buckler" }, new[] { "martial", "a martial proficiency missing the greatsword" } })
        {
            Natives x = NativeLibrary();
            if (corrupt[0] == "race") x.Halfling.RaceId = Race.Gnome;
            if (corrupt[0] == "identity") x.Simple.AssetGuid = "00000000000000000000000000000bad";
            if (corrupt[0] == "extraFact") { BlueprintFeature tower = Proficiency("TowerShieldProficiency", new[] { ArmorProficiencyGroup.TowerShield }, new WeaponCategory[0]); x.Add("0000000000000000000000000000a006", tower);
                AddFacts towerFact = New<AddFacts>("$TowerShieldGrant"); towerFact.Facts = new BlueprintUnitFact[] { tower };
                x.Shields.ComponentsArray = x.Shields.ComponentsArray.Concat(new BlueprintComponent[] { towerFact }).ToArray(); }
            if (corrupt[0] == "donorSkill") { AddClassSkill extraSkill = New<AddClassSkill>("$DonorSkill"); extraSkill.Skill = StatType.SkillLoreNature;
                x.Shields.ComponentsArray = x.Shields.ComponentsArray.Concat(new BlueprintComponent[] { extraSkill }).ToArray(); }
            if (corrupt[0] == "pickIgnores") x.CombatPick.IgnorePrerequisites = true;
            if (corrupt[0] == "pickDlc") x.CombatPick.AllFeatures[0].DlcType = (Kingmaker.Blueprints.Root.DlcType)Enum.GetValues(typeof(Kingmaker.Blueprints.Root.DlcType)).Cast<object>().Last();
            if (corrupt[0] == "armorWeapon") x.Shields.ComponentsArray.OfType<AddProficiencies>().Single().WeaponProficiencies = new[] { WeaponCategory.Fauchard };
            if (corrupt[0] == "kitItem") { x.ById.Remove(x.Longsword.AssetGuid); x.All.Remove(x.Longsword); }
            if (corrupt[0] == "pickUnresolved") { BlueprintFeature option = x.CombatPick.AllFeatures[0]; x.ById.Remove(option.AssetGuid); x.All.Remove(option); }
            rootAnimalOverride = corrupt[0] == "animal" ? x.Wizard : null;
            if (corrupt[0] == "kit") x.Fighter.StartingItems = new Kingmaker.Blueprints.Items.BlueprintItem[0];
            if (corrupt[0] == "pickNull") x.CombatPick.AllFeatures = new BlueprintFeature[] { x.CombatPick.AllFeatures[0], null };
            if (corrupt[0] == "pickNonCombat") { BlueprintFeature nonCombat = New<BlueprintFeature>("ToughnessFeature"); nonCombat.Groups = new[] { FeatureGroup.Feat }; x.Add("0000000000000000000000000000a005", nonCombat); x.CombatPick.AllFeatures = new[] { nonCombat }; }
            if (corrupt[0] == "pick") x.CombatPick.AllFeatures = new BlueprintFeature[0];
            if (corrupt[0] == "simple") x.Simple.ComponentsArray.OfType<AddProficiencies>().Single().WeaponProficiencies = new[] { WeaponCategory.Dagger };
            if (corrupt[0] == "buckler") x.Shields.ComponentsArray.OfType<AddProficiencies>().Single().ArmorProficiencies = new[] { ArmorProficiencyGroup.LightShield, ArmorProficiencyGroup.HeavyShield };
            if (corrupt[0] == "martial") { AddProficiencies martialGrant = x.Martial.ComponentsArray.OfType<AddProficiencies>().Single(); martialGrant.WeaponProficiencies = martialGrant.WeaponProficiencies.Where(weapon => weapon != WeaponCategory.Greatsword).ToArray(); }
            string xs = Snapshot(x); string xm = Refusal(x.ById, x.All);
            rootAnimalOverride = null;
            if (corrupt[0] == "identity" || corrupt[0] == "animal")
                Check(xm != null && xm.Contains("nothing was changed") && Snapshot(x) == xs && Ids(null).All(g => !x.ById.ContainsKey(g)), "C01A-3 a wrong native identity is refused at registration (" + corrupt[1] + "): " + xm);
            else
            {
                // Content problems never stop registration (a saved Cavalier must still load); they refuse the offer.
                string offer = OfferRefusal(x);
                Check(xm == null && AloneIds().All(g => x.ById.ContainsKey(g)) && offer != null && offer.StartsWith("The Cavalier class is not offered") && offer.Contains("do not fit"),
                    "C01A-3 a native donor that does not fit is registered (registration evidence, not a load) but the class is not offered (" + corrupt[1] + "): " + offer);
            }
        }
        Natives withPrerequisite = NativeLibrary(); PrerequisiteFeature needsMedium = New<PrerequisiteFeature>("$NeedsMedium"); needsMedium.Feature = withPrerequisite.Medium;
        withPrerequisite.Heavy.ComponentsArray = withPrerequisite.Heavy.ComponentsArray.Concat(new BlueprintComponent[] { needsMedium }).ToArray();
        string prerequisiteMessage = Refusal(withPrerequisite.ById, withPrerequisite.All);
        Check(prerequisiteMessage == null, "C01A-3 a donor carrying its own feat prerequisite (heavy armor needs medium) still registers: " + prerequisiteMessage);
        Natives empty = NativeLibrary(); AddFacts emptyGrant = New<AddFacts>("$EmptyGrant"); emptyGrant.Facts = new BlueprintUnitFact[0];
        empty.Shields.ComponentsArray = empty.Shields.ComponentsArray.Concat(new BlueprintComponent[] { emptyGrant }).ToArray();
        string emptyMessage = Refusal(empty.ById, empty.All);
        Check(emptyMessage == null && AloneIds().All(g => empty.ById.ContainsKey(g)), "C01A-3 a donor carrying an AddFacts that grants nothing still registers: " + emptyMessage);
        if (ForeignStubs != null)
        {
            // The owner's 2026-12-13 run: the shared martial proficiency carried TweakOrTreat's and Call of the Wild's extensions and
            // the class was not offered. Verified proficiency extensions are accepted; anything else still refuses the offer.
            Natives extModded = NativeLibrary(); ExtendMartial(extModded, false); string extModdedOffer = OfferRefusal(extModded);
            Check(extModdedOffer == null, "C01A-3 the observed modded martial proficiency (extra category, CanHoldIn1Hand, AddFactIfFeature to a full-proficiency marker, AddProficienciesIfFeature) is offered: " + extModdedOffer);
            List<string> extInputs = (List<string>)Get(lastOfferGraph, "NativeInputs");
            Check(extInputs.Any(line => line.Contains("extensions [") && line.Contains("TweakOrTreat.AddFactIfFeature(") && line.Contains("CallOfTheWild.WeaponsFix+FullProficiency(")),
                "C01A-3 the registration log records each accepted extension with its contents");
            // Self-referencing prerequisites (the native "cannot take twice" pattern) on the conditional fact and on the condition:
            // registration and the log stay bounded, and the class is still offered.
            Natives extCycle = NativeLibrary(); ExtendMartial(extCycle, false);
            BlueprintComponent cycleIf = extCycle.Martial.ComponentsArray.Single(component => component.GetType().FullName == "TweakOrTreat.AddFactIfFeature");
            BlueprintFeature cycleFact = (BlueprintFeature)cycleIf.GetType().GetField("fact").GetValue(cycleIf);
            BlueprintFeature cycleCondition = (BlueprintFeature)cycleIf.GetType().GetField("feature").GetValue(cycleIf);
            PrerequisiteNoFeature onceFact = New<PrerequisiteNoFeature>("$OnceFact"); onceFact.Feature = cycleFact;
            cycleFact.ComponentsArray = cycleFact.ComponentsArray.Concat(new BlueprintComponent[] { onceFact }).ToArray();
            PrerequisiteNoFeature onceCondition = New<PrerequisiteNoFeature>("$OnceCondition"); onceCondition.Feature = cycleCondition;
            cycleCondition.ComponentsArray = new BlueprintComponent[] { onceCondition };
            string cycleOffer = OfferRefusal(extCycle);
            Check(cycleOffer == null && ((List<string>)Get(lastOfferGraph, "NativeInputs")).All(line => line.Length < 4000),
                "C01A-3 self-referencing prerequisites on the conditional fact and its condition register with a bounded log and are offered: " + cycleOffer);
            Natives extCotw = NativeLibrary(); ExtendMartial(extCotw, true); string extCotwOffer = OfferRefusal(extCotw);
            Check(extCotwOffer == null, "C01A-3 a Call of the Wild extension without TweakOrTreat (CanHoldIn1Hand, FullProficiency) is offered: " + extCotwOffer);
            Natives extBuckler = NativeLibrary(); BlueprintFeature extCondition = New<BlueprintFeature>("ShieldTraining");
            extBuckler.Shields.ComponentsArray = extBuckler.Shields.ComponentsArray.Concat(new[] { Foreign(Tot, "TweakOrTreat.AddProficienciesIfFeature", "$BucklerIf", "feature", extCondition, "ArmorProficiencies", new[] { ArmorProficiencyGroup.Buckler }, "WeaponProficiencies", new WeaponCategory[0]) }).ToArray();
            string extBucklerOffer = OfferRefusal(extBuckler);
            Check(extBucklerOffer == null, "C01A-3 a conditional grant inside an armor donor's own role (a buckler on the shield donor) is offered: " + extBucklerOffer);
            // Genuine publication and withdrawal with the extModded shape: the exact list gains the Cavalier at its end, then returns.
            Natives extLive = NativeLibrary(); ExtendMartial(extLive, false);
            object extLiveService = NewService(false); InvokeOn(extLiveService, "TryRegister", extLive.ById, extLive.All, Host(), extLive.Animal, BondInputs(extLive));
            BlueprintCharacterClass[] extLiveList = { extLive.Fighter };
            string extLivePublish = Publish(extLiveService, () => extLiveList, v => extLiveList = v);
            object extLiveGraph = Get(extLiveService, "Graph");
            bool extAppended = extLivePublish == null && extLiveList.Length == 2 && ReferenceEquals(extLiveList[0], extLive.Fighter) && ReferenceEquals(extLiveList[1], Get(extLiveGraph, "Class"));
            string extLiveWithdraw = Withdraw(extLiveService);
            Check(extAppended && extLiveWithdraw == null && extLiveList.Length == 1 && ReferenceEquals(extLiveList[0], extLive.Fighter),
                "C01A-3 with the modded donor the private publication appends exactly the Cavalier and its withdrawal restores the exact list: " + extLivePublish + " / " + extLiveWithdraw);
            BlueprintFeature extStatGrant = New<BlueprintFeature>("NotAProficiency"); AddStatBonus extStat = New<AddStatBonus>("$NotAProficiencyStat"); extStat.Stat = StatType.Strength; extStat.Value = 2;
            extStatGrant.ComponentsArray = new BlueprintComponent[] { Foreign(Cotw, "CallOfTheWild.WeaponsFix+FullProficiency", "$MarkerBeside", "category", WeaponCategory.Longsword), extStat };
            BlueprintFeature extEmptyFact = New<BlueprintFeature>("EmptyConditionalFact"); extEmptyFact.ComponentsArray = new BlueprintComponent[0];
            foreach (object[] extBad in new[] {
                new object[] { "a conditional fact that also grants a stat bonus", "Martial", Foreign(Tot, "TweakOrTreat.AddFactIfFeature", "$StatIf", "feature", extCondition, "fact", extStatGrant) },
                new object[] { "a conditional fact with no component", "Martial", Foreign(Tot, "TweakOrTreat.AddFactIfFeature", "$EmptyIf", "feature", extCondition, "fact", extEmptyFact) },
                new object[] { "a conditional fact on an armor donor", "Shields", Foreign(Tot, "TweakOrTreat.AddFactIfFeature", "$ShieldFactIf", "feature", extCondition, "fact", FullProficiencyFeature("ShieldMarker", WeaponCategory.Longsword)) },
                new object[] { "a conditional armor grant on the martial weapon donor", "Martial", Foreign(Tot, "TweakOrTreat.AddProficienciesIfFeature", "$ArmorIf", "feature", extCondition, "ArmorProficiencies", new[] { ArmorProficiencyGroup.Light }, "WeaponProficiencies", new WeaponCategory[0]) },
                new object[] { "a conditional tower shield grant on the shield donor", "Shields", Foreign(Tot, "TweakOrTreat.AddProficienciesIfFeature", "$TowerIf", "feature", extCondition, "ArmorProficiencies", new[] { ArmorProficiencyGroup.TowerShield }, "WeaponProficiencies", new WeaponCategory[0]) },
                new object[] { "a conditional grant with no condition feature", "Martial", Foreign(Tot, "TweakOrTreat.AddProficienciesIfFeature", "$NoConditionIf", "feature", null, "ArmorProficiencies", new ArmorProficiencyGroup[0], "WeaponProficiencies", new[] { WeaponCategory.Longsword }) },
                new object[] { "a one-handed hold on an armor donor", "Heavy", Foreign(Cotw, "CallOfTheWild.HoldingItemsMechanics.CanHoldIn1Hand", "$HoldOnArmor", "category", WeaponCategory.BastardSword, "except_types", new Kingmaker.Blueprints.Items.Weapons.BlueprintWeaponType[0]) },
                new object[] { "the same type name from another assembly", "Martial", Foreign("Impostor", "TweakOrTreat.AddFactIfFeature", "$Impostor", "feature", extCondition, "fact", FullProficiencyFeature("ImpostorMarker", WeaponCategory.Longsword)) },
                new object[] { "a conditional weapon grant on an armor donor", "Light", Foreign(Tot, "TweakOrTreat.AddProficienciesIfFeature", "$WeaponOnArmorIf", "feature", extCondition, "ArmorProficiencies", new ArmorProficiencyGroup[0], "WeaponProficiencies", new[] { WeaponCategory.Longsword }) },
                new object[] { "a conditional armor grant outside the armor donor's role", "Light", Foreign(Tot, "TweakOrTreat.AddProficienciesIfFeature", "$HeavyOnLightIf", "feature", extCondition, "ArmorProficiencies", new[] { ArmorProficiencyGroup.Heavy }, "WeaponProficiencies", new WeaponCategory[0]) },
                new object[] { "a full-proficiency marker placed directly on an armor donor", "Medium", Foreign(Cotw, "CallOfTheWild.WeaponsFix+FullProficiency", "$MarkerOnArmor", "category", WeaponCategory.Longsword) },
                new object[] { "a conditional grant whose condition field is retyped", "Martial", ForeignFrom(ForeignStubs[3], "TweakOrTreat.AddProficienciesIfFeature", "$RetypedIf", "feature", extCondition, "ArmorProficiencies", new ArmorProficiencyGroup[0], "WeaponProficiencies", new[] { WeaponCategory.Longsword }) },
                new object[] { "a conditional fact whose fact field is renamed", "Martial", ForeignFrom(ForeignStubs[3], "TweakOrTreat.AddFactIfFeature", "$RenamedIf", "feature", extCondition, "grantedFact", FullProficiencyFeature("RenamedMarker", WeaponCategory.Longsword)) },
                new object[] { "a conditional fact made only of prerequisites", "Martial", Foreign(Tot, "TweakOrTreat.AddFactIfFeature", "$PrerequisiteOnlyIf", "feature", extCondition, "fact", PrerequisiteOnlyFeature()) },
                new object[] { "a conditional progression carrying only the marker", "Martial", Foreign(Tot, "TweakOrTreat.AddFactIfFeature", "$ProgressionIf", "feature", extCondition, "fact", MarkerProgression()) } })
            {
                Natives extX = NativeLibrary(); ExtendMartial(extX, false);
                string role = (string)extBad[1];
                BlueprintFeature extDonor = role == "Martial" ? extX.Martial : role == "Shields" ? extX.Shields : role == "Light" ? extX.Light : role == "Medium" ? extX.Medium : extX.Heavy;
                extDonor.ComponentsArray = extDonor.ComponentsArray.Concat(new[] { (BlueprintComponent)extBad[2] }).ToArray();
                string extRefused = OfferRefusal(extX);
                Check(extRefused != null && extRefused.StartsWith("The Cavalier class is not offered") && extRefused.Contains("do not fit"), "C01A-3 a foreign component outside the verified proficiency extensions refuses the offer (" + extBad[0] + "): " + extRefused);
            }
            // Late modification: the shared extDonor is extended after registration; the publication checks it again at that moment.
            Natives extLate = NativeLibrary();
            object extLateService = NewService(false); InvokeOn(extLateService, "TryRegister", extLate.ById, extLate.All, Host(), extLate.Animal, BondInputs(extLate));
            extLate.Martial.ComponentsArray = extLate.Martial.ComponentsArray.Concat(new[] { Foreign(Tot, "TweakOrTreat.AddFactIfFeature", "$LateStatIf", "feature", extCondition, "fact", extStatGrant) }).ToArray();
            BlueprintCharacterClass[] extLateList = { extLate.Fighter };
            string extLateBad = Publish(extLateService, () => extLateList, v => extLateList = v);
            extLate.Martial.ComponentsArray = extLate.Martial.ComponentsArray.Take(extLate.Martial.ComponentsArray.Length - 1).ToArray(); ExtendMartial(extLate, false);
            string extLateGood = Publish(extLateService, () => extLateList, v => extLateList = v);
            Check(extLateBad != null && extLateBad.Contains("do not fit") && extLateList.Length >= 1 && extLateGood == null && extLateList.Length == 2 && Withdraw(extLateService) == null && extLateList.Length == 1,
                "C01A-3 a donor extended after registration is checked at publication: an unrelated grant refuses it, verified extensions publish: " + extLateBad + " / " + extLateGood);
        }
        else Check(false, "C01A-3 the foreign proficiency stubs were not supplied to the probe");
        Natives t = NativeLibrary(); t.Good.Bonuses[20] = 11; string tm = OfferRefusal(t);
        Check(tm != null && tm.StartsWith("The Cavalier class is not offered") && tm.Contains("do not fit") && tm.Contains("save table"), "C01A-3 a changed native save table registers but refuses the offer: " + tm);
        Natives w = NativeLibrary(); w.Shields.ComponentsArray.OfType<AddProficiencies>().Single().ArmorProficiencies = new[] { ArmorProficiencyGroup.Buckler, ArmorProficiencyGroup.LightShield, ArmorProficiencyGroup.HeavyShield, ArmorProficiencyGroup.TowerShield };
        string wm = OfferRefusal(w);
        Check(wm != null && wm.StartsWith("The Cavalier class is not offered") && wm.Contains("do not fit") && wm.Contains("TowerShield"), "C01A-3 a shield proficiency that grants tower shields registers but refuses the offer: " + wm);
        Natives fl = NativeLibrary(); FaultingDictionary faulting = new FaultingDictionary(fl.ById); faulting.FailOnAdd = 6; string fs = Snapshot(fl);
        string fm = Refusal(faulting, fl.All);
        Check(fm != null && fm.Contains("injected") && Snapshot(fl) == fs && Ids(null).All(g => !fl.ById.ContainsKey(g)), "C01A-3 a fault at the sixth dictionary write removes the five already written");
        Natives ll = NativeLibrary(); FaultingList faultingList = new FaultingList(ll.All); faultingList.FailOnAdd = 1; string ls = Snapshot(ll);
        string lm = Refusal(ll.ById, faultingList);
        Check(lm != null && lm.Contains("injected") && Snapshot(ll) == ls && Ids(null).All(g => !ll.ById.ContainsKey(g)), "C01A-3 a fault at the first list write after its dictionary write leaves neither collection holding the class");

        // Registration never touches the class list; only the lease does, exactly (the public switch is Test-CavalierCatalog's subject).
        Check(writers.Length == 1 && writers[0] == "CavalierClassService.cs", "C01A-3 one writer of the native class list: " + string.Join(",", writers));
        Check(publicationCallers.Length == 0, "C01A-3 no ordinary path outside the service calls the private publication (the public offer is the service's own, behind its switch; the one diagnostic caller is the lab-only no-save runtime scenario, checked as a source pattern): " + string.Join(",", publicationCallers));
        Check(serviceCalls == 4 && classAssignments == 1 && !updateTouchesClasses, "C01A-3 the publication is named only by its own two overloads and the public offer, one assignment writes the class list, and registration touches no class list (" + serviceCalls + ", " + classAssignments + ")");
        // The service's own lifecycle: a registration through TryRegister (a report that throws cannot undo it), publication
        // binding its list, withdrawal and Dispose acting on that list only.
        Natives z = NativeLibrary();
        BlueprintCharacterClass[] roster = { z.Fighter, z.Animal };
        BlueprintCharacterClass[] original = roster;
        object service = NewService(true);
        InvokeOn(service, "TryRegister", z.ById, z.All, Host(), z.Animal, BondInputs(z));
        BlueprintCharacterClass c2 = (BlueprintCharacterClass)Get(Get(service, "Graph"), "Class");
        Check(Get(service, "State").ToString() == "Registered" && ReferenceEquals(z.ById[c2.AssetGuid], c2) && loggerThrew, "C01A-3 a registration report that throws leaves the committed graph registered and kept");
        Func<BlueprintCharacterClass[]> read = () => roster;
        Action<BlueprintCharacterClass[]> write = value => roster = value;
        Check(ReferenceEquals(roster, original) && roster.Length == 2 && !roster.Contains(c2), "C01A-3 registered and unpublished: registration has no access to a class list (the source pin covers Update and TryRegister); the list is unchanged");
        Check(Publish(service, read, write) == null && roster.Length == 3 && ReferenceEquals(roster[2], c2) && roster.Take(2).SequenceEqual(original), "C01A-3 private test publication appends the class once");
        Check(Publish(service, read, write) == null && roster.Count(x => ReferenceEquals(x, c2)) == 1, "C01A-3 a repeated private publication adds nothing");
        BlueprintCharacterClass impostorInList = New<BlueprintCharacterClass>("ImpostorInList"); impostorInList.AssetGuid = c2.AssetGuid;
        roster = roster.Concat(new[] { impostorInList }).ToArray();
        string impostorRepublish = Publish(service, read, write);
        Check(impostorRepublish != null && roster.SequenceEqual(original.Concat(new[] { impostorInList })) && (bool)Get(service, "PrivatelyPublished") == false, "C01A-3 another class with the Cavalier identity in the published list withdraws the Cavalier: " + impostorRepublish);
        roster = original; Publish(service, read, write);
        BlueprintCharacterClass[] other = { z.Fighter, z.Animal }; BlueprintCharacterClass[] otherOriginal = other;
        Check(Publish(service, () => other, v => other = v) != null && ReferenceEquals(other, otherOriginal), "C01A-3 a second list cannot take a publication while one is held");
        BlueprintCharacterClass foreignClass = New<BlueprintCharacterClass>("ForeignClass");
        roster = roster.Concat(new[] { foreignClass }).ToArray();
        Check((bool)Get(service, "PrivatelyPublished"), "C01A-3 a held publication still reports as held after another mod changed the list");
        string withdrawn = Withdraw(service);
        Check(withdrawn != null && withdrawn.Contains("only the Cavalier entry") && roster.SequenceEqual(original.Concat(new[] { foreignClass })),
            "C01A-3 after a foreign edit, withdrawal keeps the other mod's change and still removes the Cavalier: " + withdrawn);
        Publish(service, read, write);
        BlueprintCharacterClass foreignClass2 = New<BlueprintCharacterClass>("ForeignClass2");
        roster = roster.Concat(new[] { foreignClass2 }).ToArray();
        ((IDisposable)service).Dispose();
        Check(roster.SequenceEqual(original.Concat(new[] { foreignClass, foreignClass2 })) && Get(service, "State").ToString() == "Disposed",
            "C01A-3 Dispose withdraws the publication from the list it was made in, and completes even when its report throws");
        object failing = NewService(false); Natives zf = NativeLibrary(); InvokeOn(failing, "TryRegister", zf.ById, zf.All, Host(), zf.Animal, BondInputs(zf));
        BlueprintCharacterClass[] faulty = { zf.Fighter }; BlueprintCharacterClass cf = (BlueprintCharacterClass)Get(Get(failing, "Graph"), "Class");
        int faultyWrites = 0;
        string thrown = Publish(failing, () => faulty, v => { faulty = v; if (faultyWrites++ == 0) throw new InvalidOperationException("roster write fault"); });
        Check(thrown != null && thrown.Contains("roster write fault") && !faulty.Contains(cf) && faulty.Length == 1 && (bool)Get(failing, "PrivatelyPublished") == false,
            "C01A-3 a publication whose write threw after assigning is taken back at once: " + thrown);
        BlueprintCharacterClass impostor = New<BlueprintCharacterClass>("ImpostorClass"); impostor.AssetGuid = cf.AssetGuid; BlueprintCharacterClass[] imp = { zf.Fighter, impostor };
        string impMessage = Publish(failing, () => imp, v => imp = v);
        Check(impMessage != null && impMessage.Contains("identity") && !imp.Contains(cf), "C01A-3 publication refuses a list already holding another class with the Cavalier identity");
        object driftService = NewService(false); Natives zd = NativeLibrary(); InvokeOn(driftService, "TryRegister", zd.ById, zd.All, Host(), zd.Animal, BondInputs(zd));
        string lion = Ids(true).Single(g => g == ((BlueprintScriptableObject)((IDictionary)Get(Get(driftService, "Graph"), "Orders"))[Enum.Parse(K("KingmakerMountedCombat.Domain.CavalierOrder"), "Lion")]).AssetGuid);
        zd.ById[lion] = New<BlueprintFeature>("ForeignLionFeature");
        BlueprintCharacterClass[] dr = { zd.Fighter }; string driftMessage = Publish(driftService, () => dr, v => dr = v);
        Check(driftMessage != null && driftMessage.Contains(lion) && dr.Length == 1, "C01A-3 an identity claimed by another mod after registration refuses publication: " + driftMessage);
        object lateService = NewService(false); Natives zl = NativeLibrary(); InvokeOn(lateService, "TryRegister", zl.ById, zl.All, Host(), zl.Animal, BondInputs(zl));
        zl.Add(Ids(false).First(), New<BlueprintFeature>("LateForeignFeature"));
        BlueprintCharacterClass[] lr = { zl.Fighter }; string lateMessage = Publish(lateService, () => lr, v => lr = v);
        Check(lateMessage != null && lateMessage.Contains("reserved") && lr.Length == 1, "C01A-3 a reserved identity claimed after registration refuses publication: " + lateMessage);
        object listOnlyService = NewService(false); Natives zo = NativeLibrary(); InvokeOn(listOnlyService, "TryRegister", zo.ById, zo.All, Host(), zo.Animal, BondInputs(zo));
        BlueprintFeature listOnly = New<BlueprintFeature>("ListOnlyFeature"); listOnly.AssetGuid = Ids(false)[2]; zo.All.Add(listOnly);
        BlueprintCharacterClass[] lo = { zo.Fighter }; string listOnlyMessage = Publish(listOnlyService, () => lo, v => lo = v);
        Check(listOnlyMessage != null && listOnlyMessage.Contains(Ids(false)[2]) && lo.Length == 1, "C01A-3 a reserved identity held only in the canonical list (not the dictionary) refuses publication: " + listOnlyMessage);
        object sentinelService = NewService(false);
        IList owned = (IList)Get(sentinelService, "ownedObjects"); object sentinel = NewNative(typeof(BlueprintFeature), "EarlierCommittedObject"); owned.Add(sentinel);
        Natives zbad = NativeLibrary(); zbad.All.Remove(zbad.ById[(string)Get(blueprints, "ShieldsGuid")]); zbad.ById.Remove((string)Get(blueprints, "ShieldsGuid"));
        List<UnityEngine.Object> destroyed = new List<UnityEngine.Object>();
        SetMember(sentinelService, "DestroyObject", new Action<UnityEngine.Object>(value => destroyed.Add(value)));
        Natives zfault = NativeLibrary(); FaultingDictionary late = new FaultingDictionary(zfault.ById); late.FailOnAdd = 6;
        List<object> created = new List<object>();
        OwnedRecorder recorder = new OwnedRecorder(owned, created);
        InvokeOn(sentinelService, "TryRegister", late, zfault.All, OwningHost(recorder), zfault.Animal, BondInputs(zfault));
        Check(Get(sentinelService, "State").ToString() == "Faulted" && created.Count > 10 && destroyed.Count == created.Count &&
            created.All(x => destroyed.Count(d => ReferenceEquals(d, x)) == 1) && owned.Count == 1 && ReferenceEquals(owned[0], sentinel),
            "C01A-3 an attempt that fails after creating its objects destroys each of them exactly once (" + created.Count + "), never an earlier committed graph's");
        object reservedService = NewService(false); Natives zr = NativeLibrary(); zr.Add(Ids(false).First(), New<BlueprintFeature>("ForeignModFeature"));
        InvokeOn(reservedService, "TryRegister", zr.ById, zr.All, Host(), zr.Animal, BondInputs(zr));
        BlueprintCharacterClass[] rr = { zr.Fighter }; string reservedMessage = Publish(reservedService, () => rr, v => rr = v);
        Check(Get(reservedService, "State").ToString() == "Registered" && reservedMessage != null && reservedMessage.Contains("not offered") && rr.Length == 1,
            "C01A-3 with a reserved identity held by another mod, the identities a saved Cavalier names stay registered (not a load) but the class is not offered: " + reservedMessage);
        object adoptingService = NewService(false); rootAnimalOverride = zr.Animal;
        InvokeOn(adoptingService, "TryRegister", zr.ById, zr.All, Host(), zr.Animal, BondInputs(zr)); rootAnimalOverride = null;
        Check(Get(adoptingService, "State").ToString() == "Registered" && ReferenceEquals(Get(adoptingService, "Graph"), Get(reservedService, "Graph")), "C01A-3 a second service adopts the graph despite the reserved clash (repeatable)");
        BlueprintScriptableObject reservedHolder = zr.ById[Ids(false).First()]; zr.ById.Remove(Ids(false).First()); zr.All.Remove(reservedHolder);
        Func<BlueprintCharacterClass[]> rread = () => rr; string cleared = Publish(reservedService, rread, v => rr = v);
        Check(cleared == null && rr.Length == 2, "C01A-3 once the reserved identity is free again, the class can be published: " + cleared);
        zd.ById[lion] = ((IDictionary)Get(Get(driftService, "Graph"), "Orders"))[Enum.Parse(K("KingmakerMountedCombat.Domain.CavalierOrder"), "Lion")] as BlueprintScriptableObject;
        Func<BlueprintCharacterClass[]> dread = () => dr; Action<BlueprintCharacterClass[]> dwrite = v => dr = v;
        Check(Publish(driftService, dread, dwrite) == null && dr.Length == 2, "control: the drift service publishes once the Lion identity is its own again");
        zd.ById[lion] = New<BlueprintFeature>("ForeignLionFeature2");
        string republish = Publish(driftService, dread, dwrite);
        Check(republish != null && dr.Length == 1 && !(bool)Get(driftService, "PrivatelyPublished"), "C01A-3 a collision found at a repeated publication withdraws the existing one: " + republish);
        object mutatedService = NewService(false); Natives zm = NativeLibrary(); InvokeOn(mutatedService, "TryRegister", zm.ById, zm.All, Host(), zm.Animal, BondInputs(zm));
        ((BlueprintFeatureSelection)Get(Get(mutatedService, "Graph"), "OrderSelection")).IgnorePrerequisites = true;
        BlueprintCharacterClass[] mr = { zm.Fighter }; string mutated = Publish(mutatedService, () => mr, v => mr = v);
        Check(mutated != null && mutated.Contains("prerequisites") && mr.Length == 1, "C01A-3 a graph changed after registration (order menu ignoring prerequisites) is not published: " + mutated);
        object stuckService = NewService(false); Natives zs = NativeLibrary(); InvokeOn(stuckService, "TryRegister", zs.ById, zs.All, Host(), zs.Animal, BondInputs(zs));
        BlueprintCharacterClass[] sr = { zs.Fighter }; int stuckWrites = 0;
        Publish(stuckService, () => sr, v => { if (stuckWrites++ == 1) throw new InvalidOperationException("withdrawal write fault"); sr = v; });
        ((IDisposable)stuckService).Dispose();
        Check(Get(stuckService, "State").ToString() != "Disposed" && (bool)Get(stuckService, "PrivatelyPublished"), "C01A-3 a teardown whose withdrawal write failed stays undisposed with its publication held");
        ((IDisposable)stuckService).Dispose();
        Check(Get(stuckService, "State").ToString() == "Disposed" && sr.Length == 1, "C01A-3 a later teardown retries and withdraws");

        // Identities: no clash with an existing KMC blueprint identity; the removal guard knows every registered one.
        HashSet<string> cavalier = new HashSet<string>(Ids(null));
        List<string> clashes = new List<string>();
        foreach (Type type in kmc.GetTypes())
            if (type.FullName != "KingmakerMountedCombat.Domain.CavalierBlueprintIds")
                foreach (FieldInfo field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Where(x => x.IsLiteral && x.FieldType == typeof(string)))
                {
                    string value = (string)field.GetRawConstantValue();
                    if (value != null && cavalier.Contains(value) && !type.FullName.StartsWith("KingmakerMountedCombat.Integration.Cavalier")) clashes.Add(type.Name + "." + field.Name);
                }
        Check(clashes.Count == 0, "C01A-3 no Cavalier identity equals another KMC identity: " + string.Join(",", clashes.ToArray()));
        string[] guarded = (string[])Get(K("KingmakerMountedCombat.Integration.MountedRemovalPreparation"), "RegisteredBlueprintGuids");
        Check(Ids(true).All(g => guarded.Contains(g)) && Ids(false).All(g => !guarded.Contains(g)), "C01A-3 the removal guard names every registered Cavalier identity (and no reserved one)");
        MethodInfo cavalierReferences = K("KingmakerMountedCombat.Integration.MountedRemovalPreparation").GetMethod("CavalierReferences", F);
        UnitDescriptor partyCavalier = Unit(a.Human, false, c, 1, byName["Lion"]);
        string[] found = ((IEnumerable<string>)cavalierReferences.Invoke(null, new object[] { partyCavalier })).ToArray();
        Check(found.Any(x => x.Contains("class levels")) && found.Any(x => x.Contains("Order.Lion")), "C01A-3 the live removal assessment names a party Cavalier's class and order: " + string.Join("; ", found));
        Check(!((IEnumerable<string>)cavalierReferences.Invoke(null, new object[] { Unit(a.Human, false, null, 0) })).Any(), "C01A-3 a character without Cavalier content gives no reference");
        Console.WriteLine("Native inputs recorded by the builder: " + string.Join("; ", ((IEnumerable<string>)Get(graph, "NativeInputs")).ToArray()));

        Console.WriteLine("CAVALIER CHASSIS PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }

    // A companion feature as a character owns it: a native AddPet (or KMC's HorseCompanionAddPet) naming its unit.
    static BlueprintFeature petRank;
    // Every companion unit of the game names the class levels it advances by.
    static void Advancing(BlueprintUnit unit)
    {
        if (unit == null || unit.ComponentsArray != null && unit.ComponentsArray.OfType<AddClassLevels>().Any()) return;
        AddClassLevels levels = New<AddClassLevels>("$Levels"); levels.CharacterClass = New<BlueprintCharacterClass>("AnimalClass"); unit.ComponentsArray = (unit.ComponentsArray ?? new BlueprintComponent[0]).Concat(new BlueprintComponent[] { levels }).ToArray();
    }
    static BlueprintFeature PetFeature(string name, BlueprintUnit unit, bool kmc)
    {
        BlueprintFeature feature = New<BlueprintFeature>(name);
        AddPet addPet = kmc ? (AddPet)NewNative(K("KingmakerMountedCombat.Integration.HorseCompanionAddPet"), "$" + name + "_AddPet") : New<AddPet>("$" + name + "_AddPet");
        addPet.Pet = unit; addPet.LevelRank = petRank; Advancing(unit);
        feature.ComponentsArray = new BlueprintComponent[] { addPet };
        return feature;
    }

    // Links a live pet of the given unit blueprint to the owner, as another companion provider might, without any fact.
    static void LinkPet(UnitDescriptor owner, BlueprintUnit petBlueprint) { LinkPet(owner, petBlueprint, null); }
    static void LinkPet(UnitDescriptor owner, BlueprintUnit petBlueprint, string petId)
    {
        UnitDescriptor petDescriptor = (UnitDescriptor)FormatterServices.GetUninitializedObject(typeof(UnitDescriptor));
        typeof(UnitDescriptor).GetProperty("Blueprint", F).GetSetMethod(true).Invoke(petDescriptor, new object[] { petBlueprint });
        UnitEntityData pet = (UnitEntityData)FormatterServices.GetUninitializedObject(typeof(UnitEntityData));
        typeof(UnitEntityData).GetProperty("Descriptor", F).GetSetMethod(true).Invoke(pet, new object[] { petDescriptor });
        object reference = Activator.CreateInstance(typeof(UnitReference));
        typeof(UnitReference).GetField("m_Unit", F).SetValue(reference, pet);
        if (petId != null) typeof(UnitReference).GetField("m_UniqueId", F).SetValue(reference, petId);
        typeof(UnitDescriptor).GetField("m_Pet", F).SetValue(owner, reference);
        // The pet points back to its owner (a live pet's saved master), unless a case sets another master.
        SetMaster(owner, OwnerId(owner));
    }

    static int ownerIds;
    // The owner's own unit and unique id (created once per descriptor).
    static string OwnerId(UnitDescriptor owner)
    {
        if (owner.Unit == null)
        {
            UnitEntityData unit = (UnitEntityData)FormatterServices.GetUninitializedObject(typeof(UnitEntityData));
            typeof(UnitEntityData).GetProperty("Descriptor", F).GetSetMethod(true).Invoke(unit, new object[] { owner });
            typeof(Kingmaker.EntitySystem.EntityDataBase).GetProperty("UniqueId", F).GetSetMethod(true).Invoke(unit, new object[] { "owner-" + (++ownerIds) });
            typeof(UnitDescriptor).GetProperty("Unit", F).GetSetMethod(true).Invoke(owner, new object[] { unit });
        }
        return owner.Unit.UniqueId;
    }

    static void SetMaster(UnitDescriptor owner, string masterId)
    {
        object master = Activator.CreateInstance(typeof(UnitReference)); typeof(UnitReference).GetField("m_UniqueId", F).SetValue(master, masterId);
        typeof(UnitDescriptor).GetField("Master").SetValue(owner.Pet.Descriptor, master);
    }

    static bool Admits(BlueprintCharacterClass candidate, UnitDescriptor unit) { return candidate.ComponentsArray.OfType<Prerequisite>().Where(p => p.Group == Prerequisite.GroupType.All && p.GetType().Name == "CavalierExistingPetPrerequisite").All(p => p.Check(null, unit, null)); }
    // What this mount choice lets the character take, asked as the native level-up asks: with the choice itself, and what was taken in it.
    static BlueprintFeature[] Offered(BlueprintFeatureSelection selection, UnitDescriptor unit, BlueprintFeature taken = null)
    {
        FeatureSelectionState state = new FeatureSelectionState(null, null, selection, 0, 1); if (taken != null) state.Select(taken, null);
        return selection.AllFeatures.Where(choice => choice.ComponentsArray.OfType<Prerequisite>().All(p => p.Check(state, unit, null))).ToArray();
    }
    // The English text a Cavalier feature shows: from the shared table, or the graph's own.
    static string Text(object graph, BlueprintFeature feature, string kind)
    {
        LocalizedString held = (LocalizedString)typeof(BlueprintUnitFact).GetField(kind == "Name" ? "m_DisplayName" : "m_Description", F).GetValue(feature); string key = held.Key, text;
        if (((IDictionary<string, string>)Get(graph, "BondTexts")).TryGetValue(key, out text) || ((IDictionary<string, string>)Get(K("KingmakerMountedCombat.Integration.CavalierBondBlueprints"), "EnglishText")).TryGetValue(key, out text)) return text;
        return "<no text for " + key + ">";
    }
    static int Priority(BlueprintFeature choice, BlueprintFeatureSelection asking)
    {
        LevelUpState state = (LevelUpState)FormatterServices.GetUninitializedObject(typeof(LevelUpState));
        typeof(LevelUpState).GetField("Selections", F).SetValue(state, new List<FeatureSelectionState> { new FeatureSelectionState(null, null, asking, 0, 1) });
        return choice.GetRecommendationPriority(state);
    }

    // The companion choices added after 0.3.4, compared with the table above, which the product does not read.
    static void CompanionChoices(Natives a, object graph, Dictionary<string, BlueprintProgression> byName, BlueprintFeatureSelection bond, BlueprintFeatureSelection pawBond,
        Dictionary<string, BlueprintFeature> grants, BlueprintFeature keep, BlueprintFeature keepDog)
    {
        // 1. Exactly eleven, in every order, for the base class and the Gendarme (which keeps the class's own order choice).
        BlueprintArchetype gendarme = (BlueprintArchetype)Get(graph, "Gendarme"); BlueprintFeatureSelection orderChoice = (BlueprintFeatureSelection)Get(graph, "OrderSelection");
        Check(gendarme.RemoveFeatures.Concat(gendarme.AddFeatures).SelectMany(e => e.Features).All(f => !ReferenceEquals(f, orderChoice) && !ReferenceEquals(f, bond) && !ReferenceEquals(f, pawBond)) &&
            orderChoice.AllFeatures.OrderBy(x => names[x]).SequenceEqual(byName.Values.OrderBy(x => names[x])), "MC-1 the Gendarme keeps the class's order choice, so both paths meet the same six mount choices");
        UnitDescriptor fresh = Unit(a.Halfling, false, null, 0);
        foreach (KeyValuePair<string, BlueprintProgression> order in byName)
        {
            BlueprintFeatureSelection asked = (BlueprintFeatureSelection)order.Value.LevelEntries.Single(e => e.Level == 1).Features[0];
            BlueprintFeature[] open = Offered(asked, fresh);
            string wrong = string.Join(", ", Animals.Where(row => open.Count(f => f.AssetGuid == row[4] && f.ComponentsArray.OfType<AddPet>().Single().Pet.AssetGuid == row[3]) != 1).Select(row => row[0]).ToArray());
            Check(open.Length == 11 && open.Distinct().Count() == 11 && wrong == "" && asked.AllFeatures.SequenceEqual(asked.Features) && open.Last().AssetGuid == Animals[10][4] && asked.Obligatory && !asked.IgnorePrerequisites,
                "MC-1 " + order.Key + ": a halfling without a companion can take exactly eleven different animals, each its own pet unit, to the last row " + wrong);
        }
        // 2. Each grant: names, pictures, the live growth, no other parts, never the Horse in another's place.
        foreach (string[] row in Animals.Where(x => x[2] != ""))
        {
            BlueprintFeature grant = grants[row[0]]; StockAnimal animal = a.Stock[row[0]]; AddPet pet = grant.ComponentsArray.OfType<AddPet>().Single();
            Check(pet.GetType().Name == "HorseCompanionAddPet" && ReferenceEquals(pet.Pet, animal.Unit) && ReferenceEquals(pet.UpgradeFeature, animal.Growth) && pet.UpgradeLevel == int.Parse(row[5]) && ReferenceEquals(pet.LevelRank, a.LevelRank) &&
                grant.ReapplyOnLevelUp && grant.ComponentsArray.Length == 2 && ReferenceEquals(grant.Icon, animal.Donor.Icon) && Text(graph, grant, "Name") == "Mount: " + row[1] && animal.Donor.ComponentsArray.Length == 2 && ReferenceEquals(animal.Donor.ComponentsArray[0], animal.Pet),
                "MC-2 " + row[1] + ": the game's own pet, its growth at rank " + row[5] + ", its icon and its own name; the game's feature is untouched");
        }
        Check(grants.Values.Select(f => Text(graph, f, "Name")).Distinct().Count() == 11 && grants.Values.Select(f => Text(graph, f, "Description")).Distinct().Count() == 11 && !ReferenceEquals(grants["Dog"].Icon, grants["RidingDog"].Icon) &&
            Text(graph, grants["Dog"], "Description").Contains("not the riding dog") && !grants.Values.Any(f => Text(graph, f, "Description").Contains("<no text")), "MC-2 eleven names and eleven descriptions, and the two dogs differ in name, icon and description");
        // 3. The familiar first choice: the game sorts by recommendation, then by name.
        foreach (BlueprintFeatureSelection asking in new[] { bond, pawBond })
        {
            string first = asking.AllFeatures.OrderByDescending(f => Priority(f, asking)).ThenBy(f => Text(graph, f, "Name"), StringComparer.Ordinal).Select(f => f.AssetGuid).First(guid => grants.Values.Any(g => g.AssetGuid == guid));
            Check(asking.AllFeatures.Count(f => Priority(f, asking) > 0) == 1 && first == Animals[ReferenceEquals(asking, bond) ? 0 : 1][4], "MC-3 " + names[asking] + " shows its familiar mount first and takes nothing by itself");
        }
        // 4. Another animal can be taken while one is taken; the taken animal of the preview counts for nothing in the class and the orders.
        foreach (string taken in new[] { "Horse", "Wolf", "MonitorLizard" })
        {
            UnitDescriptor preview = Unit(a.Halfling, false, null, 0, grants[taken]);
            Check(Offered(bond, preview, grants[taken]).Length == 11 && Offered(pawBond, preview, grants[taken]).Length == 11 && byName.Values.All(order => Admits(order, preview)) && Admits((BlueprintCharacterClass)Get(graph, "Class"), preview) &&
                Offered(bond, preview).SequenceEqual(new[] { keep }), "MC-4 with the " + taken + " taken in the preview, every animal, every order and the class stay open; committed, only continuing it is left");
        }
        // 5. A damaged companion feature takes away that animal and nothing else; the class is still offered, and every identity stands.
        var damages = new Dictionary<string, Action<Natives, StockAnimal>> {
            { "missing", (n, x) => { n.ById.Remove(x.Donor.AssetGuid); n.All.Remove(x.Donor); } },
            { "another kind", (n, x) => { BlueprintBuff other = New<BlueprintBuff>("Impostor"); other.AssetGuid = x.Donor.AssetGuid; n.ById[x.Donor.AssetGuid] = other; n.All[n.All.IndexOf(x.Donor)] = other; } },
            { "without a pet", (n, x) => x.Donor.ComponentsArray = new BlueprintComponent[0] },
            { "without parts", (n, x) => x.Donor.ComponentsArray = null },
            { "two pets", (n, x) => x.Donor.ComponentsArray = x.Donor.ComponentsArray.Concat(new BlueprintComponent[] { New<AddPet>("$Second") }).ToArray() },
            { "the Horse's unit", (n, x) => x.Pet.Pet = n.HorseUnit },
            { "another rank", (n, x) => x.Pet.LevelRank = New<BlueprintFeature>("OtherRank") },
            { "no growth", (n, x) => x.Pet.UpgradeFeature = null },
            { "growth at no rank", (n, x) => x.Pet.UpgradeLevel = 0 },
            { "a foreign growth", (n, x) => x.Pet.UpgradeFeature = New<BlueprintFeature>("Unregistered") },
            { "listed twice", (n, x) => n.All.Add(x.Donor) },
            { "a pet that cannot advance", (n, x) => x.Unit.ComponentsArray = new BlueprintComponent[0] },
            { "its unit missing", (n, x) => { n.ById.Remove(x.Unit.AssetGuid); n.All.Remove(x.Unit); } } };
        foreach (string key in new[] { "Bear", "MonitorLizard" })
            foreach (KeyValuePair<string, Action<Natives, StockAnimal>> damage in damages)
            {
                Natives n = NativeLibrary(); damage.Value(n, n.Stock[key]);
                string refused = OfferRefusal(n); object damaged = lastOfferGraph;
                BlueprintFeature grant = (BlueprintFeature)n.ById[Animals.Single(row => row[0] == key)[4]]; AddPet left = grant.ComponentsArray.OfType<AddPet>().SingleOrDefault();
                BlueprintFeatureSelection[] both = { (BlueprintFeatureSelection)Get(damaged, "BondSelection"), (BlueprintFeatureSelection)Get(damaged, "BondPawSelection") };
                bool others = both.All(choice => Offered(choice, Unit(n.Halfling, false, null, 0)).Select(f => f.AssetGuid).OrderBy(x => x).SequenceEqual(Animals.Where(row => row[0] != key).Select(row => row[4]).OrderBy(x => x)));
                bool own = damage.Key == "its unit missing" ? left == null : left != null && ReferenceEquals(left.Pet, n.Stock[key].Unit) && left.UpgradeLevel > 20;
                string why = string.Join("; ", ((IEnumerable<string>)Invoke(K("KingmakerMountedCombat.Integration.CavalierBondBlueprints"), "StockProblems", damaged)).ToArray());
                Check(refused == null && others && own && why.Contains(Animals.Single(row => row[0] == key)[1] + " is not offered") && AloneIds().All(n.ById.ContainsKey), "MC-5 " + key + ", " + damage.Key + ": the class is offered with the ten others, and a saved choice still loads as its own animal (" + refused + why + ")");
            }
        // 6. The same after the class was offered: one animal leaves, comes back, and grows as another mod now says.
        Natives live = NativeLibrary(); object service = NewService(false); InvokeOn(service, "TryRegister", live.ById, live.All, Host(), live.Animal, BondInputs(live));
        object liveGraph = Get(service, "Graph"); BlueprintFeatureSelection liveBond = (BlueprintFeatureSelection)Get(liveGraph, "BondSelection"); BlueprintCharacterClass[] classes = { live.Fighter };
        Func<int> offeredNow = () => { string no = Publish(service, () => classes, v => classes = v); if (no != null) return -1; Withdraw(service); return Offered(liveBond, Unit(live.Halfling, false, null, 0)).Length; };
        // An open level keeps its list: an animal damaged meanwhile leaves the choice only when the level is closed.
        { bool level = true; SetMember(service, "LevelIsOpen", new Func<bool>(() => level)); BlueprintComponent[] held = live.Stock["Elk"].Donor.ComponentsArray; live.Stock["Elk"].Donor.ComponentsArray = new BlueprintComponent[0];
          int during = offeredNow(); level = false; int after = offeredNow(); live.Stock["Elk"].Donor.ComponentsArray = held; int mended = offeredNow();
          Check(during == 11 && after == 10 && mended == 11, "MC-6 an animal damaged while a level is open stays in that level's choice and leaves it afterwards (" + during + "," + after + "," + mended + ")"); }
        BlueprintFeature liveWolf = (BlueprintFeature)live.ById[Animals[6][4]], bear = (BlueprintFeature)live.ById[Animals[2][4]]; BlueprintComponent[] sound = live.Stock["Wolf"].Donor.ComponentsArray;
        int before = offeredNow(); live.Stock["Wolf"].Donor.ComponentsArray = new BlueprintComponent[0]; int broken = offeredNow(); AddPet kept = liveWolf.ComponentsArray.OfType<AddPet>().Single();
        bool grows = ReferenceEquals(kept.Pet, live.Stock["Wolf"].Unit) && ReferenceEquals(kept.UpgradeFeature, live.Stock["Wolf"].Growth) && kept.UpgradeLevel == 7;
        live.Stock["Wolf"].Donor.ComponentsArray = sound; int again = offeredNow(); string alone = Text(liveGraph, (BlueprintFeature)live.ById[Animals[5][4]], "Description"); object bearText = typeof(BlueprintUnitFact).GetField("m_Description", F).GetValue(bear);
        AsCallOfTheWild(live); int beside = offeredNow(); string changed = Text(liveGraph, (BlueprintFeature)live.ById[Animals[5][4]], "Description");
        Check(before == 11 && broken == 10 && grows && again == 11 && beside == 11 && alone.Contains("becomes Large at companion rank 7") && changed.Contains("Small at first and becomes Medium at companion rank 4") && ((AddPet)((BlueprintFeature)live.ById[Animals[5][4]]).ComponentsArray[1]).UpgradeLevel == 4,
            "MC-6 an animal another mod damages later leaves the choice, still grows for a cavalier who has it, and returns when repaired; a changed growth changes its description (" + before + "," + broken + "," + again + "," + beside + ")");
        // The frame's own look at one animal: damaged and mended in place, both are noticed; an animal still damaged is not read again and again.
        {
            Natives watched = NativeLibrary(); BlueprintFeature donor = watched.Stock["Elk"].Donor; BlueprintComponent[] whole = donor.ComponentsArray; Type reader = K("KingmakerMountedCombat.Integration.CavalierStockCompanions");
            Func<object> read = () => ((Array)Invoke(reader, "Read", watched.ById, watched.All, watched.LevelRank)).Cast<object>().Single(x => (string)Get(Get(x, "Mount"), "Key") == "Elk");
            Func<object, bool> same = x => (bool)Invoke(reader, "Unchanged", x, watched.ById, watched.All);
            object good = read(); bool quiet = same(good); donor.ComponentsArray = new BlueprintComponent[0]; bool noticed = !same(good); object bad = read(); bool still = same(bad) && Get(bad, "Problem") != null;
            donor.ComponentsArray = whole; Check(quiet && noticed && still && !same(bad) && Get(read(), "Problem") == null, "MC-6 an animal damaged in place is noticed, left alone while it stays so, and noticed again when mended");
            StockAnimal elk = watched.Stock["Elk"]; BlueprintFeature rank = elk.Pet.LevelRank, growth = elk.Pet.UpgradeFeature; BlueprintUnit pet = elk.Pet.Pet; BlueprintComponent[] grown = growth.ComponentsArray; AddClassLevels stage = elk.Unit.ComponentsArray.OfType<AddClassLevels>().Single(); BlueprintCharacterClass animalClass = stage.CharacterClass; string missed = "";
            var edits = new Dictionary<string, Action[]> {
                { "rank", new Action[] { () => elk.Pet.LevelRank = null, () => elk.Pet.LevelRank = rank } }, { "growth", new Action[] { () => elk.Pet.UpgradeFeature = null, () => elk.Pet.UpgradeFeature = growth } },
                { "pet", new Action[] { () => elk.Pet.Pet = watched.HorseUnit, () => elk.Pet.Pet = pet } }, { "growth's step", new Action[] { () => ((ChangeUnitSize)grown[0]).SizeDelta = 2, () => ((ChangeUnitSize)grown[0]).SizeDelta = 1 } },
                { "late growth", new Action[] { () => watched.ById.Remove(growth.AssetGuid), () => watched.ById[growth.AssetGuid] = growth } }, { "refresh", new Action[] { () => donor.ReapplyOnLevelUp = false, () => donor.ReapplyOnLevelUp = true } },
                { "class levels", new Action[] { () => stage.CharacterClass = null, () => stage.CharacterClass = animalClass } }, { "growth's parts", new Action[] { () => growth.ComponentsArray = new BlueprintComponent[0], () => growth.ComponentsArray = grown } } };
            foreach (var edit in edits) { object at = read(); edit.Value[0](); if (same(at)) missed += edit.Key + " changed; "; at = read(); if (!same(at)) missed += edit.Key + " read again; "; edit.Value[1](); if (same(at)) missed += edit.Key + " mended; "; }
            Check(missed == "", "MC-6 a value changed or mended inside the same component is noticed at once (" + missed + ")");
            // Call of the Wild's lasting sizes, changed inside the same component: of the growth, and of a fact the pet unit has from the start.
            Natives heavy = NativeLibrary(); AsCallOfTheWild(heavy); StockAnimal boar = heavy.Stock["Boar"]; Func<object> readBoar = () => ((Array)Invoke(reader, "Read", heavy.ById, heavy.All, heavy.LevelRank)).Cast<object>().Single(x => (string)Get(Get(x, "Mount"), "Key") == "Boar");
            string overlooked = "";
            foreach (var part in new[] { boar.Growth.ComponentsArray.OfType<PermanentSizeOverride>().Single(), boar.Unit.AddFacts[0].ComponentsArray.OfType<PermanentSizeOverride>().Single() })
            {
                object at = readBoar(); Size was = part.size; string first = Get(at, "Sizes").ToString() + (string)Get(Get(at, "Sizes"), "Key"); part.size = was + 1; bool saw = !(bool)Invoke(reader, "Unchanged", at, heavy.ById, heavy.All);
                at = readBoar(); bool settled = (bool)Invoke(reader, "Unchanged", at, heavy.ById, heavy.All) && Get(at, "Sizes").ToString() + (string)Get(Get(at, "Sizes"), "Key") != first; part.size = was;
                bool back = !(bool)Invoke(reader, "Unchanged", at, heavy.ById, heavy.All); if (!saw || !settled || !back) overlooked += was + ": seen " + saw + ", read again " + settled + ", mended " + back + "; ";
            }
            Check(overlooked == "", "MC-6 a lasting size changed inside Call of the Wild's own component is noticed at once (" + overlooked + ")");
            // The library's list and its index can hold two objects of one identity: a game list may then grant another animal than a loaded save finds.
            string accepted = "";
            foreach (bool unitSide in new[] { false, true })
            {
                Natives split = NativeLibrary(); StockAnimal wolf = split.Stock["Wolf"]; BlueprintScriptableObject listed = unitSide ? (BlueprintScriptableObject)wolf.Unit : wolf.Donor, twin = unitSide ? (BlueprintScriptableObject)New<BlueprintUnit>("AnimalCompanionUnitWolf") : New<BlueprintFeature>("AnimalCompanionFeatureWolf");
                twin.AssetGuid = listed.AssetGuid; split.All[split.All.IndexOf(listed)] = twin;
                var rows = ((Array)Invoke(reader, "Read", split.ById, split.All, split.LevelRank)).Cast<object>().ToArray();
                string problem = (string)Get(rows.Single(x => (string)Get(Get(x, "Mount"), "Key") == "Wolf"), "Problem"); if (problem == null || rows.Count(x => Get(x, "Problem") != null) != 1) accepted += (unitSide ? "pet unit" : "companion feature") + ": " + (problem ?? "offered") + "; ";
            }
            // The same after the class was offered: the frame looks at the places in the list, too, and at its length.
            foreach (bool unitSide in new[] { false, true }) foreach (bool added in new[] { false, true })
            {
                Natives split = NativeLibrary(); StockAnimal wolf = split.Stock["Wolf"]; BlueprintScriptableObject listed = unitSide ? (BlueprintScriptableObject)wolf.Unit : wolf.Donor, twin = unitSide ? (BlueprintScriptableObject)New<BlueprintUnit>("AnimalCompanionUnitWolf") : New<BlueprintFeature>("AnimalCompanionFeatureWolf");
                Func<object> readWolf = () => ((Array)Invoke(reader, "Read", split.ById, split.All, split.LevelRank)).Cast<object>().Single(x => (string)Get(Get(x, "Mount"), "Key") == "Wolf");
                Func<object, bool> stays = x => (bool)Invoke(reader, "Unchanged", x, split.ById, split.All);
                object intact = readWolf(); bool still2 = stays(intact); int place2 = split.All.IndexOf(listed); twin.AssetGuid = listed.AssetGuid; if (added) split.All.Add(twin); else split.All[place2] = twin;
                bool seen2 = !stays(intact); object broken2 = readWolf(); bool refused2 = Get(broken2, "Problem") != null && stays(broken2);
                if (added) split.All.RemoveAt(split.All.Count - 1); else split.All[place2] = listed; bool mended2 = !stays(broken2) && Get(readWolf(), "Problem") == null;
                if (!still2 || !seen2 || !refused2 || !mended2) accepted += (unitSide ? "pet unit" : "companion feature") + (added ? " added" : " replaced") + " later: " + still2 + "," + seen2 + "," + refused2 + "," + mended2 + "; ";
            }
            {
                // Put aside for something unrelated and put back: there is no place to look at, so the list is read again after a while, not on every frame.
                Natives split = NativeLibrary(); StockAnimal wolf = split.Stock["Wolf"]; int place2 = split.All.IndexOf(wolf.Donor); split.All[place2] = New<BlueprintFeature>("SomethingElse");
                Func<object> readWolf = () => ((Array)Invoke(reader, "Read", split.ById, split.All, split.LevelRank)).Cast<object>().Single(x => (string)Get(Get(x, "Mount"), "Key") == "Wolf");
                object gone2 = readWolf(); split.All[place2] = wolf.Donor; bool waits = (bool)Invoke(reader, "Unchanged", gone2, split.ById, split.All);
                SetMember(gone2, "ReadUtc", DateTime.UtcNow.AddSeconds(-11)); bool again2 = !(bool)Invoke(reader, "Unchanged", gone2, split.ById, split.All);
                if (Get(gone2, "Problem") == null || !waits || !again2 || Get(readWolf(), "Problem") != null) accepted += "put aside and back: " + waits + "," + again2 + "; ";
            }
            Check(accepted == "", "MC-6 an identity for which the library's list and index hold different objects is not offered, and only it (" + accepted + ")");
        }
        // A foreign addition to a mount choice is not taken over and refuses the offer, as before.
        liveBond.AllFeatures = liveBond.AllFeatures.Concat(new[] { New<BlueprintFeature>("ForeignMount") }).ToArray(); liveBond.Features = liveBond.AllFeatures.ToArray(); int foreign = offeredNow();
        Check(foreign == 11 && liveBond.AllFeatures.Length == 12, "MC-6 another mod's animal does not stay in the mount choice: the offer holds the eleven supported ones");
        // 7. Beside Call of the Wild, from the start: the same eleven, with its sizes in their descriptions; the Ranger's own list decides nothing.
        Natives wild = NativeLibrary(); AsCallOfTheWild(wild); wild.StockSelection.AllFeatures = new[] { wild.Stock["Wolf"].Donor, wild.Stock["Dog"].Donor }; wild.StockSelection.Features = wild.StockSelection.AllFeatures;
        string wildRefusal = OfferRefusal(wild); object wildGraph = lastOfferGraph;
        Func<Natives, object, string, string> says = (n, g, key) => Text(g, (BlueprintFeature)n.ById[Animals.Single(row => row[0] == key)[4]], "Description");
        Check(wildRefusal == null && Offered((BlueprintFeatureSelection)Get(wildGraph, "BondSelection"), Unit(wild.Human, false, null, 0)).Length == 11 && Offered((BlueprintFeatureSelection)Get(wildGraph, "BondPawSelection"), Unit(wild.Halfling, false, null, 0)).Length == 11 && wild.StockSelection.AllFeatures.Length == 2 &&
            new[] { "Boar", "Dog", "Leopard" }.All(key => says(wild, wildGraph, key).Contains("riders (halflings and gnomes) normally cannot ride it before companion rank 4") && says(wild, wildGraph, key).Contains("Medium riders can ride it only while a spell or another effect makes it Large, from companion rank 4")) &&
            says(wild, wildGraph, "MonitorLizard").Contains("Medium and does not grow") && says(wild, wildGraph, "MonitorLizard").Contains("Medium riders can ride it only while a spell or another effect makes it Large.") && says(wild, wildGraph, "Wolf") == says(a, graph, "Wolf"),
            "MC-7 beside Call of the Wild: eleven in both choices whatever the Ranger's list holds, and the Boar, Dog, Leopard and Monitor Lizard say what its sizes mean " + wildRefusal);
        Check(says(a, graph, "Leopard").Contains("Medium riders normally cannot ride it at any rank") && says(a, graph, "Mammoth").Contains("Small riders (halflings and gnomes) can never ride it") && says(a, graph, "Mammoth").Contains("Medium riders normally cannot ride it before companion rank 7") && says(a, graph, "RidingDog").Contains("Medium riders can never ride it") &&
            says(a, graph, "Horse").Contains("Medium and Small riders (halflings and gnomes) can ride it at once"), "MC-7 in the game alone: the Leopard, the Mammoth, the Riding Dog and the Horse say who can ride and when");
        // 8. The same species with two owners, and an animal that belongs to somebody else.
        UnitDescriptor one = Unit(a.Human, false, null, 0, grants["Wolf"]), two = Unit(a.Halfling, false, null, 0, grants["Wolf"]); LinkPet(two, a.WolfUnit, "wolf-of-two");
        Check(Offered(bond, one).SequenceEqual(new[] { keep }) && Offered(bond, two).Length + Offered(pawBond, two).Length == 0, "MC-8 the same species with two owners: each is judged by its own animal; a linked wolf that the owner's source never brought is continued by nobody");
    }

    static bool Offers(BlueprintFeatureSelection selection, BlueprintFeature choice, UnitDescriptor unit)
    {
        return selection.AllFeatures.Contains(choice) && Admits(choice, unit);
    }

    public static int RunBond(Assembly product, string[] scanSources)
    {
        kmc = product;
        Type unityObject = typeof(BlueprintFeature); while (unityObject.FullName != "UnityEngine.Object") unityObject = unityObject.BaseType;
        cachedPtr = unityObject.GetField("m_CachedPtr", F);
        Type blueprints = K("KingmakerMountedCombat.Integration.CavalierClassBlueprints");
        Type policy = K("KingmakerMountedCombat.Domain.CavalierBondPolicy");
        Type progressionPolicy = K("KingmakerMountedCombat.Domain.HorseCompanionProgressionPolicy");
        Natives a = NativeLibrary();
        petRank = a.LevelRank;
        object graph = Register(a.ById, a.All);
        IDictionary orders = (IDictionary)Get(graph, "Orders");
        Dictionary<string, BlueprintProgression> byName = new Dictionary<string, BlueprintProgression>();
        foreach (DictionaryEntry entry in orders) byName[entry.Key.ToString()] = (BlueprintProgression)entry.Value;
        BlueprintFeatureSelection bond = (BlueprintFeatureSelection)Get(graph, "BondSelection");
        BlueprintFeatureSelection pawBond = (BlueprintFeatureSelection)Get(graph, "BondPawSelection");
        BlueprintProgression bondProgression = (BlueprintProgression)Get(graph, "BondProgression");
        BlueprintFeature horse = (BlueprintFeature)Get(graph, "BondHorse"), dog = (BlueprintFeature)Get(graph, "BondRidingDog");
        BlueprintFeature keep = (BlueprintFeature)Get(graph, "BondContinue"), keepDog = (BlueprintFeature)Get(graph, "BondContinueDog");
        BlueprintProgression classProgression = (BlueprintProgression)Get(graph, "Progression");
        CheckHorseRetraining(a.Human, horse, dog);
        CheckHorseRetraining(a.Human, dog, horse);
        Dictionary<string, BlueprintFeature> grants = Animals.ToDictionary(row => row[0], row => (BlueprintFeature)a.ById[row[4]]);
        CheckHorseRetraining(a.Human, grants["Dog"], dog); CheckHorseRetraining(a.Human, grants["MonitorLizard"], grants["Wolf"]);
        CheckRetrainingCallback(a, graph, horse, dog); CheckRetrainingCallback(a, graph, grants["Wolf"], grants["Dog"]);
        CompanionChoices(a, graph, byName, bond, pawBond, grants, keep, keepDog);

        // C01B-1: one effective rank per Cavalier level on the shared native rank feature.
        foreach (BlueprintFeatureSelection selection in new[] { bond, pawBond })
        {
            AddFeatureOnApply[] apply = selection.ComponentsArray.OfType<AddFeatureOnApply>().ToArray();
            Check(apply.Count(x => ReferenceEquals(x.Feature, a.LevelRank)) == 1 && apply.Count(x => ReferenceEquals(x.Feature, bondProgression)) == 1 && apply.Length == 2,
                "C01B-1 " + names[selection] + " adds exactly one native companion rank and the bond progression when chosen");
        }
        Check(bondProgression.Classes.Single() == ((BlueprintCharacterClass)Get(graph, "Class")) && bondProgression.LevelEntries.Select(e => e.Level).SequenceEqual(Enumerable.Range(2, 19)) &&
            bondProgression.LevelEntries.All(e => e.Features.Count == 1 && ReferenceEquals(e.Features[0], a.LevelRank)), "C01B-1 the bond progression adds one rank at each Cavalier level 2-20, counted by Cavalier levels only");
        foreach (int level in new[] { 1, 4, 20 })
        {
            int ranks = 1 + bondProgression.LevelEntries.Count(e => e.Level <= level);
            int hitDice = (int)Invoke(progressionPolicy, "ExpectedCharacterLevel", ranks);
            int expected = level == 1 ? 2 : level == 4 ? 4 : 16;
            Check(ranks == level && hitDice == expected && (int)Invoke(policy, "ExpectedPetHitDice", level, 0, 0) == expected, "C01B-1 Cavalier " + level + ": rank " + ranks + ", pet Hit Dice " + hitDice + " (charter " + expected + ")");
        }
        Check((int)Invoke(policy, "EffectiveRank", 1, 5, 0) == 6 && (int)Invoke(policy, "EffectiveRank", 5, 5, 0) == 10 && (int)Invoke(policy, "EffectiveRank", 3, 4, 0) == 3,
            "C01B-1 Paladin 5 and Cavalier add on the same rank in either order (Paladin 5 + Cavalier 1 = 6; Paladin 4 contributes nothing yet)");
        Check((int)Invoke(policy, "EffectiveRank", 20, 20, 0) == 20 && (int)Invoke(policy, "ExpectedPetHitDice", 20, 20, 0) == 16, "C01B-1 the native cap holds (rank 20, 16 Hit Dice)");
        Check(grants.Values.All(f => f.ComponentsArray.OfType<AddPet>().Single().LevelRank == a.LevelRank), "C01B-1 all eleven companions read the same native rank feature the bond adds");
        Check(((IEnumerable<BlueprintScriptableObject>)Get(graph, "Registered")).OfType<BlueprintFeature>().All(x => x.Ranks == 1), "C01B-1 no Cavalier-owned ranked feature: the rank, its other contributors and its cap stay native");

        // C01B-2: Paw and the bond choice, decided by the native prerequisites on characters with and without companions.
        UnitDescriptor freshHalfling = Unit(a.Halfling, false, null, 0);
        UnitDescriptor halflingWithKmcDog = Unit(a.Halfling, false, null, 0, PetFeature("AnimalCompanionFeatureRidingDog", a.DogUnit, true));
        UnitDescriptor halflingWithDivineDog = Unit(a.Halfling, false, null, 0, PetFeature("DivineMountRidingDogFeature", a.DogUnit, true));
        UnitDescriptor halflingWithHorse = Unit(a.Halfling, false, null, 0, PetFeature("AnimalCompanionFeatureHorse", a.HorseUnit, true));
        UnitDescriptor halflingWithStockDog = Unit(a.Halfling, false, null, 0, PetFeature("AnimalCompanionFeatureDog", a.StockDogUnit, false));
        UnitDescriptor halflingWithWolf = Unit(a.Halfling, false, null, 0, PetFeature("AnimalCompanionFeatureWolf", a.WolfUnit, false));
        UnitDescriptor freshHuman = Unit(a.Human, false, null, 0);
        UnitDescriptor humanWithWolf = Unit(a.Human, false, null, 0, PetFeature("AnimalCompanionFeatureWolf", a.WolfUnit, false));
        BlueprintFeature eidolonEarly = PetFeature("EidolonFeatureEarly", a.WolfUnit, false); eidolonEarly.ComponentsArray.OfType<AddPet>().Single().LevelRank = New<BlueprintFeature>("OtherRankEarly");
        UnitDescriptor twoDogSourcesEarly = Unit(a.Halfling, false, null, 0, PetFeature("AnimalCompanionFeatureRidingDogE1", a.DogUnit, true), PetFeature("DivineMountRidingDogFeatureE2", a.DogUnit, true));
        UnitDescriptor otherRankOwnerEarly = Unit(a.Human, false, null, 0, eidolonEarly);
        BlueprintProgression paw = byName["Paw"];
        Check(Admits(paw, freshHalfling) && Admits(paw, halflingWithKmcDog) && Admits(paw, halflingWithDivineDog), "C01B-2 Paw accepts a fresh halfling and a halfling continuing the KMC Riding Dog (its own or the Divine Mount's)");
        foreach (string order in new[] { "Sword", "Lion", "Cockatrice", "Shroud", "Flame", "Paw" })
            Check(Admits(byName[order], halflingWithHorse) && Admits(byName[order], halflingWithStockDog) && Admits(byName[order], halflingWithWolf) && Admits(byName[order], humanWithWolf) == (order != "Paw"),
                "C01B-2 " + order + " stays open whatever the advancing companion" + (order == "Paw" ? ", to a halfling only" : ""));
        Check(!Offers(pawBond, keepDog, freshHalfling) && !Offers(pawBond, keep, freshHalfling) && !Offers(bond, keep, freshHuman), "C01B-2 without a companion there is nothing to continue");
        foreach (UnitDescriptor owner in new[] { humanWithWolf, halflingWithHorse, halflingWithStockDog, halflingWithKmcDog })
            Check(Offered(bond, owner).SequenceEqual(new[] { keep }), "C01B-2 an ordinary order with a companion: only continuing it, once; no animal is added beside it");
        foreach (UnitDescriptor owner in new[] { halflingWithKmcDog, halflingWithDivineDog })
            Check(Offered(pawBond, owner).SequenceEqual(new[] { keepDog }), "C01B-2 Paw with the Riding Dog: only continuing it, by the feature older saves name; never two rows");
        foreach (UnitDescriptor owner in new[] { halflingWithHorse, halflingWithStockDog, halflingWithWolf })
            Check(Offered(pawBond, owner).SequenceEqual(new[] { keep }), "C01B-2 Paw with another companion: only continuing it, once");
        foreach (UnitDescriptor owner in new[] { otherRankOwnerEarly, twoDogSourcesEarly })
            Check(byName.Values.All(order => !Admits(order, owner)) && !Admits((BlueprintCharacterClass)Get(graph, "Class"), owner) && Offered(bond, owner).Length + Offered(pawBond, owner).Length == 0, "C01B-2 a companion no cavalier level can advance, or two sources of one, are refused at the class and at every order, before anything is committed");
        string continues = Text(graph, keep, "Description");
        Check(Animals.All(row => continues.Contains(row[1].ToLowerInvariant())) && continues.Contains("the mammoth only Medium riders") && continues.Contains("the riding dog only halflings and gnomes") && continues.Contains("still advances") && !continues.Contains("Ekundayo"),
            "C01B-2 continuing a companion names every animal that can be ridden, and by whom, before the choice is made");

        // C01B-3: the order resolves the bond inside the same level-up; no class-level bond; removal guards.
        Check(classProgression.LevelEntries.SelectMany(e => e.Features).All(f => !ReferenceEquals(f, bond) && !ReferenceEquals(f, pawBond)), "C01B-3 structural check: the class's own level entries hold no bond choice (each order's entry holds it); switching or cancelling an order in the native preview is pending");
        foreach (KeyValuePair<string, BlueprintProgression> pair in byName)
        {
            LevelEntry[] entries = pair.Value.LevelEntries;
            // An implemented order adds its own features after the bond choice, which stays first and is the only one at any level.
            Check(entries[0].Level == 1 && entries[0].Features[0] == (pair.Key == "Paw" ? pawBond : bond) && entries.SelectMany(e => e.Features).Count(f => f == bond || f == pawBond) == 1 && pair.Value.Classes.Single() == (BlueprintCharacterClass)Get(graph, "Class"),
                "C01B-3 " + pair.Key + " resolves its own bond at Cavalier level 1 (applied by the native SelectFeature when the order is chosen)");
        }
        string[] guarded = (string[])Get(K("KingmakerMountedCombat.Integration.MountedRemovalPreparation"), "RegisteredBlueprintGuids");
        Check(new BlueprintScriptableObject[] { bond, pawBond, bondProgression, keep, keepDog }.Concat(grants.Values).All(x => guarded.Contains(x.AssetGuid)), "C01B-3 the serialized removal scan names every bond identity");
        BlueprintCharacterClass cavalierClass = (BlueprintCharacterClass)Get(graph, "Class");
        UnitDescriptor benchedCavalier = Unit(a.Human, false, cavalierClass, 3, byName["Lion"], bond, keep, PetFeature("AnimalCompanionFeatureWolf", a.WolfUnit, false));
        UnitDescriptor cleanOwner = Unit(a.Human, false, null, 0, PetFeature("AnimalCompanionFeatureWolf", a.WolfUnit, false));
        MethodInfo cavalierReferences = K("KingmakerMountedCombat.Integration.MountedRemovalPreparation").GetMethod("CavalierReferences", F);
        string[] found = ((IEnumerable<string>)cavalierReferences.Invoke(null, new object[] { benchedCavalier })).ToArray();
        Check(found.Any(x => x.Contains("class levels")) && found.Count(x => x.Contains("fact")) == 3, "C01B-3 the live removal scan reports an unmounted Cavalier's class, order and bond facts with no pair present: " + string.Join("; ", found));
        Check(!((IEnumerable<string>)cavalierReferences.Invoke(null, new object[] { cleanOwner })).Any(), "C01B-3 a character without Cavalier content stays clean (direct descriptor check; a clean older save is pending a native round trip)");
        Check(scanSources.Length == 1 && !scanSources[0].StartsWith("MISSING"), "C01B-3 source-pattern check: the live scan enumerates game.Player.AllCharacters (benched companions included) the live synchronization lookup reaches the Cavalier companions, and a faulted Horse update runs the bond-benefit step (a benched owner in a real removal is pending): " + string.Join("; ", scanSources));

        // The Call of the Wild mixed-class list and synchronization: the Horse service's exact lease grows by the two Cavalier companions.
        object service = K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService").GetConstructors(F).Single(x => !x.IsStatic).Invoke(new object[] { Recorder() });
        PrerequisiteFeaturesFromList list = New<PrerequisiteFeaturesFromList>("$EmptyCompanionList");
        BlueprintFeature stockA = New<BlueprintFeature>("StockCompanionA"), kmcHorse = New<BlueprintFeature>("AnimalCompanionFeatureHorse");
        BlueprintFeature[] original = { stockA };
        Type leaseType = K("KingmakerMountedCombat.Domain.ExactAppendOnlyArrayLease`1").MakeGenericType(typeof(BlueprintFeature));
        object lease = Activator.CreateInstance(leaseType, new object[] { original, new[] { kmcHorse } });
        SetMember(service, "emptyCompanionList", list); SetMember(service, "emptyCompanionLease", lease); SetMember(service, "emptyCompanionItems", new[] { kmcHorse });
        list.Features = (BlueprintFeature[])leaseType.GetMethod("CreateAppendedValue").Invoke(lease, null);
        MethodInfo attach = service.GetType().GetMethod("AttachCavalierBond", F);
        Check((bool)attach.Invoke(service, new object[] { new[] { horse, dog }, new[] { bond, pawBond }, null, null, null }) && list.Features.SequenceEqual(new[] { stockA, kmcHorse, horse, dog }),
            "C01B-3 an applied mixed-class list gains the Cavalier Horse and Riding Dog after the existing KMC companions");
        object grown = Get(service, "emptyCompanionLease");
        Check((bool)leaseType.GetMethod("MatchesAppended").Invoke(grown, new object[] { list.Features }) && ((BlueprintFeature[])leaseType.GetMethod("CreateOriginalValue").Invoke(grown, null)).SequenceEqual(original),
            "C01B-3 the grown lease still withdraws to the exact original list");
        object service2 = K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService").GetConstructors(F).Single(x => !x.IsStatic).Invoke(new object[] { Recorder() });
        PrerequisiteFeaturesFromList drifted = New<PrerequisiteFeaturesFromList>("$Drifted");
        object lease2 = Activator.CreateInstance(leaseType, new object[] { original, new[] { kmcHorse } });
        BlueprintFeature foreign = New<BlueprintFeature>("ForeignCompanion");
        drifted.Features = new[] { stockA, foreign };
        SetMember(service2, "emptyCompanionList", drifted); SetMember(service2, "emptyCompanionLease", lease2); SetMember(service2, "emptyCompanionItems", new[] { kmcHorse });
        Check(!(bool)attach.Invoke(service2, new object[] { new[] { horse, dog }, new[] { bond, pawBond }, null, null, null }) && drifted.Features.SequenceEqual(new[] { stockA, foreign }), "C01B-3 a list another mod changed is reported and not overwritten");

        // Chassis round 18 note 2: donors that carry their own prerequisite or an AddFacts granting nothing are offered too.
        Natives valid = NativeLibrary();
        PrerequisiteFeature needsMedium = New<PrerequisiteFeature>("$NeedsMedium"); needsMedium.Feature = valid.Medium;
        valid.Heavy.ComponentsArray = valid.Heavy.ComponentsArray.Concat(new BlueprintComponent[] { needsMedium }).ToArray();
        AddFacts emptyGrant = New<AddFacts>("$EmptyGrant"); emptyGrant.Facts = new BlueprintUnitFact[0];
        valid.Shields.ComponentsArray = valid.Shields.ComponentsArray.Concat(new BlueprintComponent[] { emptyGrant }).ToArray();
        Check(OfferRefusal(valid) == null, "chassis note: donors with a feat prerequisite or an empty AddFacts register and the class is offered");
        // The bond refuses to register without Mounted Combat's companions: no order is published without its mount.
        Natives noDog = NativeLibrary(); noDog.DogUnit = null; noDog.DogUpgrade = null;
        string noDogRegistration = Refusal(noDog.ById, noDog.All);
        string noDogOffer = OfferRefusal(noDog);
        object noDogGraph = lastOfferGraph;
        Check(noDogRegistration == null && AloneIds().Where(g => g != (string)Invoke(K("KingmakerMountedCombat.Domain.CavalierBlueprintIds"), "Guid", "Bond.RidingDog")).All(g => noDog.ById.ContainsKey(g)) &&
            noDogOffer != null && noDogOffer.Contains("Riding Dog") && ((BlueprintFeatureSelection)Get(noDogGraph, "BondPawSelection")).AllFeatures.Length == 12,
            "C01B-3 without the KMC Riding Dog the Cavalier still registers (registration evidence: the identities a saved Cavalier names stay registered), Paw offers no new dog and the class is not offered: " + noDogOffer);
        // Round 10 corrections.
        MethodInfo admits = K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService").GetMethod("FiltersAdmitEachCompanion", F);
        PrerequisiteFeaturesFromList needsTwo = New<PrerequisiteFeaturesFromList>("$NeedsTwo"); needsTwo.Features = new[] { horse, dog }; needsTwo.Amount = 2; needsTwo.Group = Prerequisite.GroupType.All;
        PrerequisiteFeaturesFromList anyOk = New<PrerequisiteFeaturesFromList>("$AnyOk"); anyOk.Features = new[] { horse, dog }; anyOk.Amount = 1; anyOk.Group = Prerequisite.GroupType.Any;
        PrerequisiteFeaturesFromList anyStock = New<PrerequisiteFeaturesFromList>("$AnyStock"); anyStock.Features = new[] { New<BlueprintFeature>("StockAny") }; anyStock.Amount = 1; anyStock.Group = Prerequisite.GroupType.Any;
        Func<PrerequisiteFeaturesFromList[], bool> admitted = filters => (bool)admits.Invoke(null, new object[] { filters, new[] { horse, dog }, new[] { a.LevelRank }, null });
        PrerequisiteFeaturesFromList twoWithRank = New<PrerequisiteFeaturesFromList>("$TwoWithRank"); twoWithRank.Features = new[] { a.LevelRank, horse, dog }; twoWithRank.Amount = 2; twoWithRank.Group = Prerequisite.GroupType.All;
        Check(!admitted(new[] { needsTwo }) && admitted(new[] { twoWithRank }) && admitted(new[] { anyOk, anyStock }) && !admitted(new[] { anyStock }),
            "C01B-3 the mixed-class filter check follows the native combination: two matches are counted over the owner's facts (companion and rank), one admitting Any alternative suffices");
        PrerequisiteFeaturesFromList rankOnly = New<PrerequisiteFeaturesFromList>("$RankOnly"); rankOnly.Features = new[] { a.LevelRank }; rankOnly.Amount = 1; rankOnly.Group = Prerequisite.GroupType.All;
        PrerequisiteFeaturesFromList species = New<PrerequisiteFeaturesFromList>("$Species"); species.Features = new[] { horse, dog }; species.Amount = 1; species.Group = Prerequisite.GroupType.All;
        PrerequisiteFeaturesFromList withPaw = New<PrerequisiteFeaturesFromList>("$WithPaw"); withPaw.Features = new BlueprintFeature[] { horse, dog, pawBond }; withPaw.Amount = 2; withPaw.Group = Prerequisite.GroupType.All;
        Func<PrerequisiteFeaturesFromList[], bool> credited = filters => (bool)admits.Invoke(null, new object[] { filters, new[] { horse, dog }, new[] { a.LevelRank }, new BlueprintFeature[] { bond, pawBond } });
        PrerequisiteFeaturesFromList bothChoices = New<PrerequisiteFeaturesFromList>("$BothChoices"); bothChoices.Features = new BlueprintFeature[] { horse, dog, bond, pawBond }; bothChoices.Amount = 2; bothChoices.Group = Prerequisite.GroupType.All;
        PrerequisiteFeaturesFromList horsePaw = New<PrerequisiteFeaturesFromList>("$HorsePaw"); horsePaw.Features = new BlueprintFeature[] { horse, pawBond }; horsePaw.Amount = 2; horsePaw.Group = Prerequisite.GroupType.All;
        // Swapped credits are caught: with the right credits the Horse owner {Horse, ordinary choice} and the Dog owner {Dog, Paw
        // choice} each meet both one-match filters [Horse, Paw choice] and [Dog, ordinary choice]; swapped, the Horse owner
        // {Horse, Paw choice} meets neither entry of [Dog, ordinary choice].
        PrerequisiteFeaturesFromList horseOrPaw = New<PrerequisiteFeaturesFromList>("$HorseOrPaw"); horseOrPaw.Features = new BlueprintFeature[] { horse, pawBond }; horseOrPaw.Amount = 1; horseOrPaw.Group = Prerequisite.GroupType.All;
        PrerequisiteFeaturesFromList dogOrOrdinary = New<PrerequisiteFeaturesFromList>("$DogOrOrdinary"); dogOrOrdinary.Features = new BlueprintFeature[] { dog, bond }; dogOrOrdinary.Amount = 1; dogOrOrdinary.Group = Prerequisite.GroupType.All;
        Func<BlueprintFeature[], PrerequisiteFeaturesFromList[], bool> creditedAs = (credits, filters) => (bool)admits.Invoke(null, new object[] { filters, new[] { horse, dog }, new[] { a.LevelRank }, credits });
        Check(creditedAs(new BlueprintFeature[] { bond, pawBond }, new[] { horseOrPaw, dogOrOrdinary }) && !creditedAs(new BlueprintFeature[] { pawBond, bond }, new[] { horseOrPaw, dogOrOrdinary }),
            "C01B-3 the correct credits meet [Horse, Paw choice] and [Dog, ordinary choice]; the swapped credits do not");
        PrerequisiteFeaturesFromList rankProgression = New<PrerequisiteFeaturesFromList>("$RankProgression"); rankProgression.Features = new BlueprintFeature[] { a.LevelRank, bondProgression }; rankProgression.Amount = 2; rankProgression.Group = Prerequisite.GroupType.All;
        Func<BlueprintFeature[], bool> withCommon = common => (bool)admits.Invoke(null, new object[] { new[] { species, rankProgression }, new[] { horse, dog }, common, new BlueprintFeature[] { bond, pawBond } });
        Check(withCommon(new BlueprintFeature[] { a.LevelRank, bondProgression }) && !withCommon(new BlueprintFeature[] { a.LevelRank }),
            "C01B-3 a two-match [rank, bond progression] filter is met when both common grants are credited (the service now credits both), and not with the rank alone");
        Check(admitted(new[] { species, rankOnly }) && !admitted(new[] { withPaw }) && credited(new[] { bothChoices }) && !credited(new[] { horsePaw }),
            "C01B-3 a rank-only second filter admits both owners; each owner is credited with its own bond choice only (Paw's never to a Horse owner)");
        // Round 6 corrections.
        BlueprintFeature dogSourceA = PetFeature("AnimalCompanionFeatureRidingDogA", a.DogUnit, true);
        object spawnedRef = Activator.CreateInstance(typeof(UnitReference)); typeof(UnitReference).GetField("m_UniqueId", F).SetValue(spawnedRef, "dog-a");
        typeof(AddPet).GetField("m_SpawnedPetRef", F).SetValue(dogSourceA.ComponentsArray.OfType<AddPet>().Single(), spawnedRef);
        UnitDescriptor relinked = Unit(a.Halfling, false, null, 0, dogSourceA); LinkPet(relinked, a.DogUnit, "dog-b");
        Check(!Admits(paw, relinked) && !Offers(pawBond, keepDog, relinked), "C01B-2 a link to another dog of the same blueprint than the one its source spawned admits neither Paw nor continuing it");
        UnitDescriptor neverSpawned = Unit(a.Halfling, false, null, 0, PetFeature("AnimalCompanionFeatureRidingDogNew", a.DogUnit, true)); LinkPet(neverSpawned, a.DogUnit, "dog-b");
        Check(!Admits(paw, neverSpawned) && !Offers(pawBond, keepDog, neverSpawned), "C01B-2 a linked dog the source never spawned (no spawned id) admits neither Paw nor continuing it");
        UnitDescriptor samelinked = Unit(a.Halfling, false, null, 0, dogSourceA); LinkPet(samelinked, a.DogUnit, "dog-a");
        // Only the external builder lookup is mocked: the builder levels "halfling" through ownMaster (its unit) with a separate
        // preview descriptor; the production comparison decides which descriptors get the builder's identity.
        FieldInfo builderField = K("KingmakerMountedCombat.Integration.CavalierExistingPetPrerequisite").GetField("BuilderLookup", F);
        object savedBuilder = builderField.GetValue(null);
        UnitDescriptor foreignMaster = Unit(a.Halfling, false, null, 0, dogSourceA); LinkPet(foreignMaster, a.DogUnit, "dog-a"); SetMaster(foreignMaster, "someone-else");
        UnitDescriptor ownMaster = Unit(a.Halfling, false, null, 0, dogSourceA); LinkPet(ownMaster, a.DogUnit, "dog-a"); SetMaster(ownMaster, "halfling");
        UnitDescriptor previewOfOwn = Unit(a.Halfling, false, null, 0, dogSourceA); LinkPet(previewOfOwn, a.DogUnit, "dog-a"); SetMaster(previewOfOwn, "halfling");
        UnitDescriptor otherPreview = Unit(a.Halfling, false, null, 0, dogSourceA); LinkPet(otherPreview, a.DogUnit, "dog-a"); SetMaster(otherPreview, "halfling");
        builderField.SetValue(null, (Func<Tuple<UnitDescriptor, UnitDescriptor, string>>)(() => Tuple.Create(ownMaster, previewOfOwn, "halfling")));
        Check(!Admits(paw, foreignMaster) && !Offers(pawBond, keepDog, foreignMaster) && Admits(paw, ownMaster) && Offers(pawBond, keepDog, ownMaster) && Admits(paw, previewOfOwn) && !Admits(paw, otherPreview),
            "C01B-2 a linked dog whose saved master is another character is refused; the builder's identity reaches its own unit and preview, never an unrelated descriptor");
        builderField.SetValue(null, savedBuilder);
        UnitDescriptor noMaster = Unit(a.Halfling, false, null, 0, dogSourceA); LinkPet(noMaster, a.DogUnit, "dog-a"); SetMaster(noMaster, null);
        UnitDescriptor ownSaved = Unit(a.Halfling, false, null, 0, dogSourceA); LinkPet(ownSaved, a.DogUnit, "dog-a");
        Check(!Admits(paw, noMaster) && !Offers(pawBond, keepDog, noMaster) && Admits(paw, ownSaved) && Offers(pawBond, keepDog, ownSaved),
            "C01B-2 a linked dog with no saved master admits neither Paw nor continuing it; one whose saved master is the owner itself does");
        Check(Admits(paw, samelinked) && Offers(pawBond, keepDog, samelinked) && !Offers(pawBond, dog, samelinked),
            "C01B-2 a halfling whose linked dog is the one its source spawned is admitted to Paw and continues it (no second dog)");
        PrerequisiteFeaturesFromList driftOnRelease = New<PrerequisiteFeaturesFromList>("$DriftOnRelease"); BlueprintFeature baseEntry = New<BlueprintFeature>("BaseEntry");
        object releaseService = K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService").GetConstructors(F).Single(x => !x.IsStatic).Invoke(new object[] { Recorder() });
        object releaseLease = Activator.CreateInstance(K("KingmakerMountedCombat.Domain.ExactAppendOnlyArrayLease`1").MakeGenericType(typeof(BlueprintFeature)), new object[] { new[] { baseEntry }, new[] { horse } });
        driftOnRelease.Features = new[] { baseEntry, horse, New<BlueprintFeature>("LateForeignEntry") };
        SetMember(releaseService, "emptyCompanionList", driftOnRelease); SetMember(releaseService, "emptyCompanionLease", releaseLease); SetMember(releaseService, "cavalierOwnsEmptyLease", true);
        releaseService.GetType().GetMethod("ReleaseCavalierEmptyLease", F).Invoke(releaseService, null);
        Check((bool)Get(releaseService, "cavalierOwnsEmptyLease") && driftOnRelease.Features.Length == 3, "C01B-3 a release refused by another mod's edit keeps the Cavalier's lease owned (reported, retried), and leaves the list as found");
        // Round 20: the teardown itself, twice: refused while the foreign edit stands, released by the repeated teardown once it is undone.
        MethodInfo teardown = releaseService.GetType().GetMethod("Dispose", F, null, Type.EmptyTypes, null);
        Exception firstTeardown = null; try { teardown.Invoke(releaseService, null); } catch (TargetInvocationException e) { firstTeardown = e.InnerException; }
        bool stillOwned = (bool)Get(releaseService, "cavalierOwnsEmptyLease") && driftOnRelease.Features.Length == 3;
        driftOnRelease.Features = new[] { baseEntry, horse };
        teardown.Invoke(releaseService, null);
        Check(firstTeardown == null && stillOwned && !(bool)Get(releaseService, "cavalierOwnsEmptyLease") && driftOnRelease.Features.SequenceEqual(new[] { baseEntry }),
            "C01B-3 a teardown refused by another mod's list edit keeps the lease; a repeated teardown, once the edit is undone, restores the exact original list");
        // Round 4 corrections.
        Check(horse.ReapplyOnLevelUp && !dog.ReapplyOnLevelUp, "C01B-1 the bond's Horse and Riding Dog each keep their own KMC companion's level-up refresh (ReapplyOnLevelUp, per species)");
        object fallbackService = NewService(false);
        object fallbackInputs = fallbackService.GetType().GetMethod("BondInputs", F).Invoke(fallbackService, new object[] { a.ById });
        Check(ReferenceEquals(Get(fallbackInputs, "LevelRank"), a.LevelRank) && ReferenceEquals(Get(fallbackInputs, "StockSelection"), a.StockSelection) && Get(fallbackInputs, "HorseUnit") == null,
            "C01B-3 with the Horse service not registered, the bond inputs read the native rank and stock selection from the library (production fallback)");
        object keepService = K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService").GetConstructors(F).Single(x => !x.IsStatic).Invoke(new object[] { Recorder() });
        SetMember(keepService, "selectionDesired", true);
        BlueprintFeature stockOnly = New<BlueprintFeature>("StockOnly"), kmcHorseOnly = New<BlueprintFeature>("AnimalCompanionFeatureHorse2");
        PrerequisiteFeaturesFromList pendingList = New<PrerequisiteFeaturesFromList>("$PendingList");
        object pendingLease = Activator.CreateInstance(K("KingmakerMountedCombat.Domain.ExactAppendOnlyArrayLease`1").MakeGenericType(typeof(BlueprintFeature)), new object[] { new[] { stockOnly }, new[] { kmcHorseOnly } });
        SetMember(keepService, "emptyCompanionList", pendingList); SetMember(keepService, "emptyCompanionLease", pendingLease); SetMember(keepService, "emptyCompanionItems", new[] { kmcHorseOnly });
        BlueprintFeature intruder = New<BlueprintFeature>("Intruder"); pendingList.Features = new[] { stockOnly, intruder };
        bool firstAttach = (bool)keepService.GetType().GetMethod("AttachCavalierBond", F).Invoke(keepService, new object[] { new[] { horse, dog }, new[] { bond, pawBond }, null, bondProgression, null });
        pendingList.Features = new[] { stockOnly, kmcHorseOnly };
        keepService.GetType().GetMethod("RetryCavalierAttach", F).Invoke(keepService, null);
        Check(!firstAttach && pendingList.Features.SequenceEqual(new[] { stockOnly, kmcHorseOnly, horse, dog }) && Get(keepService, "CavalierBondFailure") == null,
            "C01B-3 a refused first attachment is retried at the next enable once the list is exact again, and its failure clears");
        Check(ReferenceEquals(keepService.GetType().GetField("cavalierBondProgression", F).GetValue(keepService), bondProgression),
            "C01B-3 the retried attachment keeps the bond progression for the mixed-class check");
        keepService.GetType().GetMethod("AttachCavalierBond", F).Invoke(keepService, new object[] { new[] { horse, dog }, new[] { bond, pawBond }, null, null, null });
        Check(pendingList.Features.Count(x => ReferenceEquals(x, horse)) == 1 && pendingList.Features.Count(x => ReferenceEquals(x, dog)) == 1, "C01B-3 attaching again (a readoption) adds no duplicate companion to the list");
        PrerequisiteFeaturesFromList ownList = New<PrerequisiteFeaturesFromList>("$OwnList"); ownList.Features = new[] { stockOnly };
        object ownLease = Activator.CreateInstance(K("KingmakerMountedCombat.Domain.ExactAppendOnlyArrayLease`1").MakeGenericType(typeof(BlueprintFeature)), new object[] { new[] { stockOnly }, new[] { horse } });
        SetMember(keepService, "emptyCompanionList", ownList); SetMember(keepService, "emptyCompanionLease", ownLease); SetMember(keepService, "cavalierOwnsEmptyLease", true);
        SetMember(keepService, "CavalierBondFailure", "stale failure");
        keepService.GetType().GetMethod("ApplyCavalierEmptyLease", F).Invoke(keepService, new object[] { true });
        Check(Get(keepService, "CavalierBondFailure") == null, "C01B-3 a list reconciled again clears the earlier failure, so the offer is no longer refused for it");
        // Round 3 corrections.
        Natives noHorse = NativeLibrary(); noHorse.HorseUnit = null; noHorse.HorseUpgrade = null;
        string noHorseRegistration = Refusal(noHorse.ById, noHorse.All); string noHorseOffer = OfferRefusal(noHorse);
        Check(noHorseRegistration == null && noHorseOffer != null && noHorseOffer.Contains("KMC Horse") && ((BlueprintFeatureSelection)Get(lastOfferGraph, "BondSelection")).AllFeatures.Length == 11 && Get(lastOfferGraph, "BondHorse") == null &&
            noHorse.ById.ContainsKey((string)Invoke(K("KingmakerMountedCombat.Domain.CavalierBlueprintIds"), "Guid", "Bond.Continue")),
            "C01B-3 without the KMC Horse the Cavalier still registers (registration evidence for a continued stock companion, not a load), no new Horse is offered and the class is not offered: " + noHorseOffer);
        Prerequisite pawRuleOnly = paw.ComponentsArray.OfType<Prerequisite>().Single(p => p.GetType().Name == "CavalierExistingPetPrerequisite");
        Check(grants.Values.All(taken => pawRuleOnly.Check(null, Unit(a.Halfling, false, null, 0, taken), null) && !pawRuleOnly.Check(null, Unit(a.Halfling, false, null, 0, taken, eidolonEarly), null)) && pawRuleOnly.Check(null, halflingWithHorse, null),
            "C01B-2 revisiting the order in the preview, none of the bond's own provisional animals counts as an existing companion; one the character already had is judged by itself, whatever was taken in the preview");
        Check(!Admits(byName["Lion"], otherRankOwnerEarly) && Admits(byName["Lion"], humanWithWolf) && Admits(byName["Lion"], freshHuman),
            "C01B-2 an order whose bond could only fail (a companion Cavalier ranks cannot advance) is refused before commit; ordinary cases stay open");
        // Follow-up review item 1: the class carries the union of the order rules, so no admitted first-level candidate is left
        // without a legal order (Paw needs a halfling as well); a character who already has Cavalier levels passes the class.
        BlueprintCharacterClass orderPathClass = (BlueprintCharacterClass)Get(graph, "Class");
        Func<UnitDescriptor, bool> classAdmits = u => orderPathClass.ComponentsArray.OfType<Prerequisite>().All(p => p.Check(null, u, null));
        // A complete path: an order the character may take (Paw only for halflings), whose own level 1 bond choice offers at least
        // one companion the character may legally take.
        Func<UnitDescriptor, bool> completePath = u => byName.Any(pair => (pair.Key != "Paw" || u.Progression.Race == a.Halfling) && Admits(pair.Value, u) &&
            ((BlueprintFeatureSelection)pair.Value.LevelEntries.Single(e => e.Level == 1).Features[0]).AllFeatures.Any(choice => Offers((BlueprintFeatureSelection)pair.Value.LevelEntries.Single(e => e.Level == 1).Features[0], choice, u)));
        UnitDescriptor humanLinkedHorse = Unit(a.Human, false, null, 0, PetFeature("AnimalCompanionFeatureHorsePath", a.HorseUnit, true)); LinkPet(humanLinkedHorse, a.HorseUnit);
        UnitDescriptor halflingLinkedDog = Unit(a.Halfling, false, null, 0, PetFeature("AnimalCompanionFeatureRidingDogPath", a.DogUnit, true)); LinkPet(halflingLinkedDog, a.DogUnit);
        UnitDescriptor humanLinkedWolf = Unit(a.Human, false, null, 0, PetFeature("AnimalCompanionFeatureWolfPath", a.WolfUnit, false)); LinkPet(humanLinkedWolf, a.WolfUnit);
        UnitDescriptor linkedNoMaster = Unit(a.Halfling, false, null, 0, PetFeature("AnimalCompanionFeatureRidingDogNoMaster", a.DogUnit, true)); LinkPet(linkedNoMaster, a.DogUnit); SetMaster(linkedNoMaster, null);
        UnitDescriptor gnomeFresh = Unit(a.Gnome, false, null, 0);
        UnitDescriptor[] candidates = { freshHalfling, halflingWithKmcDog, halflingWithDivineDog, halflingWithHorse, halflingWithStockDog, halflingWithWolf, freshHuman, humanWithWolf,
            otherRankOwnerEarly, twoDogSourcesEarly, humanLinkedHorse, halflingLinkedDog, humanLinkedWolf, linkedNoMaster, gnomeFresh };
        int admittedCount = candidates.Count(u => classAdmits(u));
        string missing = string.Join(", ", Enumerable.Range(0, candidates.Length).Where(i => classAdmits(candidates[i]) && !completePath(candidates[i])).Select(i => i.ToString()).ToArray());
        Check(admittedCount >= 10 && missing.Length == 0 && !classAdmits(otherRankOwnerEarly) && classAdmits(freshHuman) && classAdmits(humanWithWolf) && classAdmits(halflingWithKmcDog),
            "C01B-2 every first-level candidate the class admits (" + admittedCount + " of " + candidates.Length + ") has a complete class, order and legal companion path; the human whose companion another rank advances is refused at the class" + (missing.Length == 0 ? "" : "; no path for candidates " + missing));
        // The native class phase evaluates class prerequisites before the class level is applied (SelectClass.Check runs only
        // while LevelUpState.SelectedClass is null, before AddClassLevel; the class selector checks LevelUpController.Unit, the
        // real unit): a first-level candidate is judged at Cavalier level 0. A real Cavalier 1 or 2 advancing passes the class.
        UnitDescriptor cavalierOne = Unit(a.Human, false, orderPathClass, 1, eidolonEarly), laterLevel = Unit(a.Human, false, orderPathClass, 2, eidolonEarly);
        Check(!classAdmits(otherRankOwnerEarly) && classAdmits(cavalierOne) && classAdmits(laterLevel),
            "C01B-2 at Cavalier level 0 (first level) the impossible companion is refused; a real Cavalier 1 advancing to 2, and a Cavalier 2, still pass the class (committed levels are exempt)");
        UnitDescriptor twoDogSources = Unit(a.Halfling, false, null, 0, PetFeature("AnimalCompanionFeatureRidingDog", a.DogUnit, true), PetFeature("DivineMountRidingDogFeature", a.DogUnit, true));
        Check(!Admits(paw, twoDogSources) && !Offers(pawBond, keepDog, twoDogSources), "C01B-2 two companion sources, even for the same dog, admit neither Paw nor a continue choice");
        Check(new[] { keep, keepDog, horse, dog }.All(leaf => !leaf.ComponentsArray.OfType<AddFeatureOnApply>().Any()), "C01B-1 no bond choice leaf grants a rank of its own (the selection's single grant is the only one)");
        object syncService = K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService").GetConstructors(F).Single(x => !x.IsStatic).Invoke(new object[] { Recorder() });
        UnitDescriptor horseOwnerDescriptor = Unit(a.Human, false, null, 0, horse);
        UnitEntityData horseOwner = (UnitEntityData)FormatterServices.GetUninitializedObject(typeof(UnitEntityData));
        typeof(UnitEntityData).GetProperty("Descriptor", F).GetSetMethod(true).Invoke(horseOwner, new object[] { horseOwnerDescriptor });
        MethodInfo companionFact = syncService.GetType().GetMethod("CavalierCompanionFact", F);
        bool beforeAttach = companionFact.Invoke(syncService, new object[] { horseOwner }) == null;
        syncService.GetType().GetMethod("AttachCavalierBond", F).Invoke(syncService, new object[] { new[] { horse, dog }, new[] { bond, pawBond }, null, null, null });
        object foundFact = companionFact.Invoke(syncService, new object[] { horseOwner });
        Check(beforeAttach && foundFact != null && ReferenceEquals(((Fact)foundFact).Blueprint, horse), "C01B-3 the live synchronization lookup finds an owner's Cavalier Horse once the bond is attached");
        // Round 2 corrections.
        UnitDescriptor linkedStockDog = Unit(a.Halfling, false, null, 0); LinkPet(linkedStockDog, a.StockDogUnit);
        Check(!Admits(paw, linkedStockDog) && !Offers(pawBond, dog, linkedStockDog) && !Offers(bond, horse, linkedStockDog), "C01B-2 a pet linked by another provider without a companion fact admits neither Paw nor a new mount");
        BlueprintFeature dogOtherRank = PetFeature("AnimalCompanionFeatureRidingDog", a.DogUnit, true); dogOtherRank.ComponentsArray.OfType<AddPet>().Single().LevelRank = New<BlueprintFeature>("OtherRank2");
        Check(!Admits(paw, Unit(a.Halfling, false, null, 0, dogOtherRank)), "C01B-2 Paw is refused when the existing Riding Dog is advanced by another rank (its continue choice would be impossible)");
        MethodInfo shouldRemove = K("KingmakerMountedCombat.Integration.CavalierPetBenefit").GetMethod("ShouldRemove", F);
        Func<bool, bool, bool, bool> remove = (added, has, other) => (bool)shouldRemove.Invoke(null, new object[] { added, has, other });
        Check(!remove(false, true, false) && remove(true, true, false) && !remove(true, true, true) && !remove(true, false, false),
            "C01B-3 the bond removes a pet benefit only if it added it and no other source grants it (a benefit the pet already had survives)");
        // Round 1 corrections.
        BlueprintFeature otherRank = New<BlueprintFeature>("OtherCompanionRank");
        BlueprintFeature eidolonSource = PetFeature("EidolonFeature", a.WolfUnit, false); eidolonSource.ComponentsArray.OfType<AddPet>().Single().LevelRank = otherRank;
        UnitDescriptor otherRankOwner = Unit(a.Human, false, null, 0, eidolonSource);
        Check(!Offers(bond, keep, otherRankOwner) && !Offers(bond, horse, otherRankOwner), "C01B-2 a companion advanced by another rank cannot be continued (Cavalier ranks would not advance it), and no Horse is added beside it");
        UnitDescriptor conflicting = Unit(a.Halfling, false, null, 0, PetFeature("AnimalCompanionFeatureRidingDog", a.DogUnit, true), PetFeature("AnimalCompanionFeatureHorse", a.HorseUnit, true));
        Check(!Admits(paw, conflicting) && !Offers(pawBond, keepDog, conflicting), "C01B-2 conflicting companion sources admit neither Paw nor continuing the dog");
        BlueprintFeature benefit = a.StockBenefit; // the same stock benefit the bond copies, granted by the Ranger's own selection too
        BlueprintFeature rangerSource = New<BlueprintFeature>("RangerCompanionSelectionFact"); AddFeatureToCompanion rangerGrant = New<AddFeatureToCompanion>("$RangerGrant"); rangerGrant.Feature = benefit;
        rangerSource.ComponentsArray = new BlueprintComponent[] { rangerGrant };
        UnitDescriptor ranger = Unit(a.Human, false, null, 0, rangerSource, bond);
        MethodInfo otherSource = K("KingmakerMountedCombat.Integration.CavalierPetBenefit").GetMethod("OtherSourceGrants", F);
        UnitDescriptor bondOnly = Unit(a.Human, false, null, 0, bond);
        Fact bondFact = ranger.Progression.Features.RawFacts.Single(f => ReferenceEquals(f.Blueprint, bond));
        Check((bool)otherSource.Invoke(null, new object[] { ranger, bondFact, benefit }) && !(bool)otherSource.Invoke(null, new object[] { bondOnly, bondOnly.Progression.Features.RawFacts.Single(f => ReferenceEquals(f.Blueprint, bond)), benefit }),
            "C01B-3 the bond's pet benefit is not taken away while a Ranger's own selection grants the same one");
        Check(bond.ComponentsArray.Any(c => c.GetType().Name == "CavalierPetBenefit") && !bond.ComponentsArray.Any(c => c is AddFeatureToCompanion || c.GetType().Name == "DivineMountPetBenefit"),
            "C01B-3 the bond copies stock benefits with its own ownership-aware component");
        object registeredService = NewService(false); Natives zi = NativeLibrary(); InvokeOn(registeredService, "TryRegister", zi.ById, zi.All, Host(), zi.Animal, BondInputs(zi));
        BlueprintFeatureSelection registeredBond = (BlueprintFeatureSelection)Get(Get(registeredService, "Graph"), "BondSelection");
        registeredBond.IgnorePrerequisites = true;
        BlueprintCharacterClass[] il = { zi.Fighter }; string ignoring = Publish(registeredService, () => il, v => il = v);
        Check(Get(registeredService, "State").ToString() == "Registered" && ignoring != null && ignoring.StartsWith("The Cavalier class is not offered") && ignoring.Contains("bond choice") && il.Length == 1,
            "C01B-2 on a registered service, a bond choice changed to ignore its prerequisites refuses the publication: " + ignoring);
        Feature rankFact = (Feature)FormatterServices.GetUninitializedObject(typeof(Feature)); typeof(Fact).GetField("Blueprint", F).SetValue(rankFact, a.LevelRank);
        typeof(Fact).GetField("m_Components", F).SetValue(rankFact, new List<GameLogicComponent>()); rankFact.Source = bondProgression;
        UnitDescriptor retrained = Unit(a.Human, false, null, 0); retrained.Progression.Features.RawFacts.Add(rankFact);
        string[] sourced = ((IEnumerable<string>)cavalierReferences.Invoke(null, new object[] { retrained })).ToArray();
        Check(sourced.Any(x => x.Contains("granted by the KMC Cavalier Bond.Progression")), "C01B-3 the live removal scan names a native fact whose source is a Cavalier blueprint: " + string.Join("; ", sourced));
        object leaseService = K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService").GetConstructors(F).Single(x => !x.IsStatic).Invoke(new object[] { Recorder() });
        BlueprintFeature emptyCompanion = New<BlueprintFeature>("AnimalCompanionEmptyCompanion"); PrerequisiteFeaturesFromList emptyList = New<PrerequisiteFeaturesFromList>("$EmptyList");
        BlueprintFeature stockCompanion = New<BlueprintFeature>("StockCompanionFeature"); emptyList.Features = new[] { stockCompanion }; emptyCompanion.ComponentsArray = new BlueprintComponent[] { emptyList };
        Dictionary<string, BlueprintScriptableObject> leaseLibrary = new Dictionary<string, BlueprintScriptableObject>();
        leaseLibrary.Add((string)Get(K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService"), "EmptyCompanionGuid"), emptyCompanion);
        SetMember(leaseService, "selectionDesired", true); // the services are on, as in play
        MethodInfo attachWith = leaseService.GetType().GetMethod("AttachCavalierBond", F);
        attachWith.Invoke(leaseService, new object[] { new[] { horse, dog }, new[] { bond, pawBond }, leaseLibrary, null, null });
        Check(emptyList.Features.SequenceEqual(new[] { stockCompanion, horse, dog }), "C01B-3 without the Divine Mount's lease the Cavalier leases Call of the Wild's mixed-class list itself");
        leaseService.GetType().GetMethod("ApplyCavalierEmptyLease", F).Invoke(leaseService, new object[] { false });
        Check(emptyList.Features.SequenceEqual(new[] { stockCompanion }), "C01B-3 disabling the services withdraws the Cavalier's own lease");
        leaseService.GetType().GetMethod("ApplyCavalierEmptyLease", F).Invoke(leaseService, new object[] { true });
        leaseService.GetType().GetMethod("ReleaseCavalierEmptyLease", F).Invoke(leaseService, null);
        Check(emptyList.Features.SequenceEqual(new[] { stockCompanion }), "C01B-3 the Cavalier's own lease withdraws to the exact original list");
        ProgressionLedger(a, byName, bondProgression, horse, keep, policy, progressionPolicy);
        BondLifecycle(a, bond, pawBond, horse, dog);
        TrainingLifecycle(a, bond, pawBond, horse, dog);
        CallOfTheWildThroughService();
        GuardedTransactionCheck();
        PublicationWriteGuard();
        Console.WriteLine("CAVALIER BOND PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }

    // ---- Follow-up review: the bond benefits through the components' own callbacks (activation, deactivation, PostLoad) and
    // the live synchronization. Only the two pet-fact writes are replaced (BondPetBenefits.AddToPet/RemoveFromPet: a native
    // Feature cannot be built offline); the replacements add and remove one fact per blueprint, as the native collection does
    // for an unranked benefit. Units are detached Kingmaker objects; nothing here is native lifecycle evidence.
    sealed class Seam
    {
        public bool Open = true, ThrowBefore, ThrowAfter;
        public int Adds, Removes;
        public bool Gate() { return Open; }
        public void Add(FeatureCollection c, BlueprintFeature f)
        {
            Adds++;
            if (ThrowBefore) { ThrowBefore = false; throw new InvalidOperationException("injected fault before the grant"); }
            c.RawFacts.Add(PetFact(f));
            if (ThrowAfter) { ThrowAfter = false; throw new InvalidOperationException("injected fault after the grant"); }
        }
        public void Remove(FeatureCollection c, BlueprintFeature f) { Removes++; c.RawFacts.RemoveAll(x => ReferenceEquals(x.Blueprint, f)); }
    }

    // Use actual native descriptors, references and fact components. Model the state
    // at the next frame of a completed respec to the given mount, with one lost link.
    static void CheckHorseRetraining(BlueprintRace race, BlueprintFeature mount, BlueprintFeature other)
    {
        string title = "C08 " + names[mount.ComponentsArray.OfType<AddPet>().Single().Pet] + " link repair ";
        var type = K("KingmakerMountedCombat.Integration.CavalierHorseRetraining");
        var write = K("KingmakerMountedCombat.Integration.CavalierPetBenefit").GetField("WriteAllowed", F);
        var saved = write.GetValue(null);
        var field = typeof(UnitDescriptor).GetField("m_Pet", F);
        var callback = typeof(Kingmaker.Player).GetMethod("RespecCompanion", F).GetParameters()[1];
        Check(callback.Name == "successCallback" && callback.ParameterType == typeof(Action), "native respec callback name and type match the Harmony prefix");
        try
        {
            foreach (var fault in new[] { "none", "closed", "other", "prior", "gone", "duplicate", "otherMaster", "unresolved", "state",
                "lost", "contended", "stale", "source", "second", "inactive", "preview", "claimed", "anotherOwner", "wrongBond" })
            {
                var life = NewLife(race);
                var old = Entity(Unit(race, false, null, 0), "previous");
                old.Destroyed = fault != "prior";
                if (fault == "claimed") typeof(UnitDescriptor).GetField("Master").SetValue(old.Descriptor, Ref(life.OwnerUnit, life.OwnerUnit.UniqueId));
                var add = (AddPet)NewNative(K("KingmakerMountedCombat.Integration.HorseCompanionAddPet"), null);
                add.Pet = mount.ComponentsArray.OfType<AddPet>().Single().Pet;
                typeof(UnitDescriptor).GetProperty("Blueprint", F).GetSetMethod(true).Invoke(life.PetD, new object[] { add.Pet });
                if (fault != "state") typeof(Kingmaker.EntitySystem.EntityDataBase).GetProperty("HoldingState", F).GetSetMethod(true).Invoke(life.Pet, new object[] { life.OwnerUnit.HoldingState });
                var fact = Grant(life.Owner, mount, add);
                typeof(Fact).GetField("<Active>k__BackingField", F).SetValue(fact, fault != "inactive");
                var id = life.Pet.UniqueId;
                typeof(AddPet).GetField("m_SpawnedPetRef", F).SetValue(add, Ref(life.Pet, fault == "source" ? "alien" : id));
                field.SetValue(life.Owner, fault == "other" ? Ref(old, "previous") : fault == "unresolved" ? Ref(null, "unknown") : default(UnitReference));
                if (fault == "second") Grant(life.Owner, other, New<AddPet>("other-bond"));
                if (fault == "otherMaster") Bind(life, NewLife(race).OwnerUnit);
                if (fault == "gone") life.Pet.Destroyed = true;
                var roster = new List<UnitEntityData> { life.OwnerUnit, life.Pet };
                if (fault == "lost") roster.Remove(life.Pet);
                if (fault == "duplicate") roster.Add(life.Pet);
                if (fault == "anotherOwner") { var foreign = NewLife(race); field.SetValue(foreign.Owner, Ref(life.Pet, id)); roster.Add(foreign.OwnerUnit); }
                if (fault == "contended") { var extra = NewLife(race); typeof(UnitDescriptor).GetField("Master").SetValue(extra.PetD, Ref(life.OwnerUnit, life.OwnerUnit.UniqueId)); roster.Add(extra.Pet); }
                write.SetValue(null, new Func<bool>(delegate { return fault != "closed"; }));
                string before = life.Owner.PetUniqueId;
                Action apply = delegate {
                    Invoke(type, "Restore", life.OwnerUnit, fault == "preview" ? NewLife(race).Owner : life.Owner, old,
                        fault == "wrongBond" ? other : mount, add, fault == "stale" ? "prior" : id, roster, roster);
                };
                apply();
                Check(fault == "none" ? life.Owner.PetUniqueId == id && ReferenceEquals(life.Owner.Pet, life.Pet) &&
                    ReferenceEquals(life.PetD.Master.Value, life.OwnerUnit) : life.Owner.PetUniqueId == before, title + fault);
                if (fault == "none") { apply(); Check(ReferenceEquals(life.Owner.Pet, life.Pet), title + "a second check leaves the same animal alone"); }
            }
        }
        finally { write.SetValue(null, saved); }
    }

    // The product's own callback around the native one, from the capture before the retraining to the check on the next frame.
    // The native steps between them (the old companion leaves, the new one is linked, then the old one's farewell clears the
    // owner's link) are modelled in the order of Player.RespecCompanion; only the engine's frame scheduler is replaced.
    static readonly List<Action> nextFrame = new List<Action>();
    static bool HoldNextFrame(Action action, int frames) { if (frames != 1) throw new InvalidOperationException("one frame was expected"); nextFrame.Add(action); return false; }
    static void CheckRetrainingCallback(Natives a, object graph, BlueprintFeature horse, BlueprintFeature dog)
    {
        Type type = K("KingmakerMountedCombat.Integration.CavalierHorseRetraining"), challenge = K("KingmakerMountedCombat.Integration.CavalierChallengeService");
        FieldInfo write = K("KingmakerMountedCombat.Integration.CavalierPetBenefit").GetField("WriteAllowed", F), link = typeof(UnitDescriptor).GetField("m_Pet", F), instance = typeof(Kingmaker.Game).GetField("s_Instance", F);
        FieldInfo master = typeof(UnitDescriptor).GetField("Master"), report = K("KingmakerMountedCombat.Integration.CavalierTacticianService").GetField("report", F);
        object saved = write.GetValue(null), heldReport = report.GetValue(null), heldGame = null;
        BlueprintFeature wolf = PetFeature("AnimalCompanionFeatureCentipede", New<BlueprintUnit>("AnimalCompanionUnitCentipede"), false), none = null;
        var harmony = Harmony12.HarmonyInstance.Create("probe.cavalier.retraining");
        var said = new List<string>();
        try
        {
            harmony.Patch(typeof(Kingmaker.Game).GetConstructors(F).Single(c => !c.IsStatic), new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("PartyNoGame", F)), null, null);
            harmony.Patch(typeof(Kingmaker.Utility.DelayedInvoker).GetMethod("InvokeInFrames", F), new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("HoldNextFrame", F)), null, null);
            heldGame = instance.GetValue(null);
            var game = (Kingmaker.Game)FormatterServices.GetUninitializedObject(typeof(Kingmaker.Game));
            typeof(Kingmaker.Game).GetField("State", F).SetValue(game, FormatterServices.GetUninitializedObject(typeof(Kingmaker.EntitySystem.PersistentState)));
            typeof(Kingmaker.EntitySystem.PersistentState).GetField("Units", F).SetValue(game.State, new Kingmaker.EntitySystem.EntityPool<UnitEntityData>(true));
            SetMember(game.State, "PlayerState", FormatterServices.GetUninitializedObject(typeof(Kingmaker.Player)));
            instance.SetValue(null, game);
            write.SetValue(null, new Func<bool>(() => true)); report.SetValue(null, new Action<string>(said.Add));
            var readGraph = typeof(CavalierChassisProbe).GetMethod("GraphReader", F).MakeGenericMethod(graph.GetType()).Invoke(null, new[] { graph });
            Invoke(challenge, "Start", new object[] { new Action<string>(text => { }), readGraph, new Func<object>(() => null), new Func<IEnumerable<UnitEntityData>>(() => new UnitEntityData[0]), new Action<Buff>(b => { }) });
            // before, after, what else happens, whether the owner gets the new animal, how many checks are scheduled
            foreach (var row in new[] {
                new { From = dog, To = horse, Also = "", Linked = true, Checks = 1 }, new { From = horse, To = dog, Also = "", Linked = true, Checks = 1 },
                new { From = dog, To = dog, Also = "", Linked = true, Checks = 1 }, new { From = horse, To = horse, Also = "", Linked = true, Checks = 1 },
                new { From = wolf, To = horse, Also = "", Linked = true, Checks = 1 }, new { From = wolf, To = dog, Also = "", Linked = true, Checks = 1 },
                new { From = horse, To = none, Also = "", Linked = false, Checks = 0 }, new { From = dog, To = none, Also = "", Linked = false, Checks = 0 },
                new { From = horse, To = wolf, Also = "", Linked = true, Checks = 1 }, new { From = dog, To = wolf, Also = "", Linked = true, Checks = 1 }, new { From = wolf, To = wolf, Also = "", Linked = false, Checks = 0 }, new { From = none, To = horse, Also = "", Linked = false, Checks = 0 },
                new { From = dog, To = horse, Also = "the link stood already", Linked = true, Checks = 0 }, new { From = dog, To = horse, Also = "a later level linked it", Linked = true, Checks = 1 },
                new { From = dog, To = horse, Also = "it belongs to somebody else", Linked = false, Checks = 1 }, new { From = dog, To = horse, Also = "the old animal stayed", Linked = false, Checks = 0 },
                new { From = dog, To = horse, Also = "the rider left the party", Linked = false, Checks = 1 }, new { From = horse, To = wolf, Also = "the rider waits elsewhere", Linked = true, Checks = 1 },
                new { From = horse, To = horse, Also = "a save is being written", Linked = true, Checks = 2 }, new { From = horse, To = horse, Also = "its master is not found yet", Linked = true, Checks = 2 },
                new { From = horse, To = horse, Also = "it is not among the units yet", Linked = true, Checks = 2 }, new { From = horse, To = horse, Also = "it never appears", Linked = false, Checks = 0 },
                new { From = horse, To = horse, Also = "the area changes meanwhile", Linked = false, Checks = 2 }, new { From = horse, To = horse, Also = "another game is loaded meanwhile", Linked = false, Checks = 2 },
                new { From = horse, To = horse, Also = "the rider is retrained again meanwhile", Linked = false, Checks = 2 }, new { From = horse, To = horse, Also = "somebody on the bench claims it", Linked = false, Checks = 1 },
                new { From = dog, To = horse, Also = "the rider waits elsewhere", Linked = true, Checks = 1 }, new { From = dog, To = horse, Also = "another game was loaded", Linked = false, Checks = 1 } })
            {
                string title = "C08 retraining " + (row.From == null ? "no companion" : names[row.From.ComponentsArray.OfType<AddPet>().Single().Pet]) + " to " +
                    (row.To == null ? "no companion" : names[row.To.ComponentsArray.OfType<AddPet>().Single().Pet]) + (row.Also == "" ? "" : ", " + row.Also);
                Life life = NewLife(a.Human), next = NewLife(a.Human);
                nextFrame.Clear(); said.Clear(); game.State.Units.All.Clear(); instance.SetValue(null, game);
                Func<BlueprintFeature, Life, bool> grant = (feature, animal) =>
                {
                    AddPet source = feature.ComponentsArray.OfType<AddPet>().Single(), add = (AddPet)NewNative(source.GetType(), null); add.Pet = source.Pet;
                    typeof(UnitDescriptor).GetProperty("Blueprint", F).GetSetMethod(true).Invoke(animal.PetD, new object[] { add.Pet });
                    typeof(Kingmaker.EntitySystem.EntityDataBase).GetProperty("HoldingState", F).GetSetMethod(true).Invoke(animal.Pet, new object[] { life.OwnerUnit.HoldingState });
                    typeof(Fact).GetField("<Active>k__BackingField", F).SetValue(Grant(life.Owner, feature, add), true);
                    typeof(AddPet).GetField("m_SpawnedPetRef", F).SetValue(add, Ref(animal.Pet, animal.Pet.UniqueId));
                    master.SetValue(animal.PetD, Ref(life.OwnerUnit, life.OwnerUnit.UniqueId)); link.SetValue(life.Owner, Ref(animal.Pet, animal.Pet.UniqueId));
                    return true;
                };
                if (row.From == null) link.SetValue(life.Owner, default(UnitReference)); else grant(row.From, life);
                SetMember(game.Player, "PartyCharacters", new List<UnitReference> { (UnitReference)Ref(life.OwnerUnit, life.OwnerUnit.UniqueId) });
                bool elsewhere = row.Also == "the rider waits elsewhere";
                SetMember(game.Player, "RemoteCompanions", elsewhere ? game.Player.PartyCharacters.ToList() : new List<UnitReference>()); if (elsewhere) game.Player.PartyCharacters.Clear();
                // The game's own list of units passes over everyone who is not in the game.
                foreach (var unit in new[] { life.OwnerUnit, next.Pet }) typeof(Kingmaker.EntitySystem.EntityDataBase).GetField("m_IsInGame", F).SetValue(unit, !elsewhere);
                game.State.Units.All.Add(life.OwnerUnit);
                int succeeded = 0; Action original = () => succeeded++;
                var wrapped = (Action)Invoke(type, "Wrap", life.OwnerUnit, original);
                Check(ReferenceEquals(wrapped, original) == (row.From == null), title + ": only a rider with a companion is watched");
                if (row.From != null) life.Owner.Progression.Features.RawFacts.RemoveAll(f => ReferenceEquals(f.Blueprint, row.From));
                if (row.To != null) { grant(row.To, next); game.State.Units.All.Add(next.Pet); }
                if (row.From != null && row.Also != "the old animal stayed") { life.Pet.Destroyed = true; master.SetValue(life.PetD, default(UnitReference)); }
                if (row.From != null && row.Also != "the link stood already") link.SetValue(life.Owner, default(UnitReference));
                string before = life.Owner.PetUniqueId;
                wrapped();
                bool late = row.Also == "a save is being written" || row.Also == "its master is not found yet" || row.Also == "it is not among the units yet" || row.Also == "it never appears" || row.Also.EndsWith("meanwhile");
                Check(succeeded == 1 && nextFrame.Count == (late ? 1 : row.Checks) && life.Owner.PetUniqueId == before, title + ": the native callback runs once, and the check waits for the next frame");
                if (row.Also == "a later level linked it") link.SetValue(life.Owner, Ref(next.Pet, next.Pet.UniqueId));
                if (row.Also == "it belongs to somebody else" || row.Also == "somebody on the bench claims it") { var foreign = NewLife(a.Human); link.SetValue(foreign.Owner, Ref(next.Pet, next.Pet.UniqueId)); typeof(Kingmaker.EntitySystem.EntityDataBase).GetField("m_IsInGame", F).SetValue(foreign.OwnerUnit, row.Also == "it belongs to somebody else"); game.State.Units.All.Add(foreign.OwnerUnit); }
                if (row.Also == "the rider left the party") game.Player.PartyCharacters.Clear();
                if (row.Also == "another game was loaded") instance.SetValue(null, FormatterServices.GetUninitializedObject(typeof(Kingmaker.Game)));
                if (late)
                {
                    // The first look comes too early. It links nothing and looks again on a later frame; the look has an end.
                    object wholeMaster = master.GetValue(next.PetD); if (row.Also == "a save is being written" || row.Also.EndsWith("meanwhile")) write.SetValue(null, new Func<bool>(() => false)); else if (row.Also == "its master is not found yet") master.SetValue(next.PetD, Ref(null, "elsewhere")); else game.State.Units.All.Remove(next.Pet);
                    if (row.Also == "its master is not found yet") { typeof(UnitReference).GetField("m_UniqueId", F).SetValue(wholeMaster, life.OwnerUnit.UniqueId); object lost = Ref(null, life.OwnerUnit.UniqueId); game.State.Units.All.Remove(life.OwnerUnit); master.SetValue(next.PetD, lost); }
                    nextFrame[0](); bool early = life.Owner.PetUniqueId == before;
                    if (row.Also == "it never appears")
                    {
                        int looks = 1; while (nextFrame.Count > looks && looks < 2000) nextFrame[looks++]();
                        Check(early && life.Owner.PetUniqueId == before && looks > 1 && looks < 2000 && said.Count == 0, title + ": nothing is linked and the looking ends (" + looks + ")"); continue;
                    }
                    write.SetValue(null, new Func<bool>(() => true)); master.SetValue(next.PetD, wholeMaster); if (!game.State.Units.All.Contains(next.Pet)) game.State.Units.All.Add(next.Pet); if (!game.State.Units.All.Contains(life.OwnerUnit)) game.State.Units.All.Add(life.OwnerUnit);
                    Check(early && nextFrame.Count == 2, title + ": too early nothing is linked, and it looks once more");
                    object player = game.State.PlayerState;
                    if (row.Also == "the area changes meanwhile") SetMember(game.State, "LoadedAreaState", FormatterServices.GetUninitializedObject(typeof(Kingmaker.EntitySystem.AreaPersistentState)));
                    if (row.Also == "another game is loaded meanwhile") SetMember(game.State, "PlayerState", FormatterServices.GetUninitializedObject(typeof(Kingmaker.Player)));
                    if (row.Also == "the rider is retrained again meanwhile") Invoke(type, "Wrap", life.OwnerUnit, new Action(() => { }));
                    if (nextFrame.Count == 2) nextFrame[1]();
                    SetMember(game.State, "LoadedAreaState", null); SetMember(game.State, "PlayerState", player);
                }
                else foreach (Action check in nextFrame.ToArray()) check();
                Check((row.Linked ? ReferenceEquals(life.Owner.Pet, next.Pet) : life.Owner.PetUniqueId == before) && said.Count == 0 && nextFrame.Count == row.Checks &&
                    game.State.Units.All.Contains(next.Pet) == (row.To != null) && !next.Pet.Destroyed && ReferenceEquals(next.PetD.Master.Value, row.To == null ? next.OwnerUnit : life.OwnerUnit),
                    title + (row.Linked ? ": the rider has the new animal" : ": nothing is linked") + string.Join("; ", said));
            }
            {
                // One animal retrained into another of its kind: while the owner's saved link still names the old one, or names the new one but finds no unit yet, nothing is
                // offered: neither a second animal nor Continue. Once it finds the animal its own source brought, that one is continued.
                instance.SetValue(null, game); game.State.Units.All.Clear();
                BlueprintFeatureSelection bond = (BlueprintFeatureSelection)Get(graph, "BondSelection"); BlueprintFeature keep = (BlueprintFeature)Get(graph, "BondContinue");
                UnitDescriptor owner = Unit(a.Human, false, null, 0, horse); object held = link.GetValue(owner); string own = ((UnitReference)held).UniqueId;
                bool settled = Offered(bond, owner).SequenceEqual(new[] { keep }); link.SetValue(owner, Ref(null, "the-old-one")); int oldLink = Offered(bond, owner).Length;
                link.SetValue(owner, Ref(null, own ?? "not-found-yet")); int notYet = Offered(bond, owner).Length; link.SetValue(owner, held); int after = Offered(bond, owner).Length;
                Check(settled && oldLink == 0 && notYet == 0 && after == 1, "C08 retraining into the same species: while the saved link does not find its animal nothing is offered, afterwards the one animal is continued (" + settled + "," + oldLink + "," + notYet + "," + after + ")");
            }
        }
        finally
        {
            Invoke(challenge, "Stop", new object[] { null });
            harmony.UnpatchAll("probe.cavalier.retraining");
            instance.SetValue(null, heldGame); write.SetValue(null, saved); report.SetValue(null, heldReport);
        }
    }

    sealed class Life { public UnitDescriptor Owner, PetD; public UnitEntityData OwnerUnit, Pet; }

    static int lifeIds;
    static UnitEntityData Entity(UnitDescriptor d, string id)
    {
        UnitEntityData u = (UnitEntityData)FormatterServices.GetUninitializedObject(typeof(UnitEntityData));
        typeof(UnitEntityData).GetProperty("Descriptor", F).GetSetMethod(true).Invoke(u, new object[] { d });
        typeof(Kingmaker.EntitySystem.EntityDataBase).GetProperty("UniqueId", F).GetSetMethod(true).Invoke(u, new object[] { id });
        typeof(UnitDescriptor).GetProperty("Unit", F).GetSetMethod(true).Invoke(d, new object[] { u });
        typeof(Kingmaker.EntitySystem.EntityDataBase).GetProperty("HoldingState", F).GetSetMethod(true).Invoke(u, new object[] { FormatterServices.GetUninitializedObject(typeof(Kingmaker.EntitySystem.SceneEntitiesState)) });
        return u;
    }
    static object Ref(UnitEntityData unit, string id)
    {
        object r = Activator.CreateInstance(typeof(UnitReference));
        typeof(UnitReference).GetField("m_Unit", F).SetValue(r, unit);
        typeof(UnitReference).GetField("m_UniqueId", F).SetValue(r, id);
        return r;
    }
    static Life NewLife(BlueprintRace race)
    {
        Life l = new Life();
        int n = ++lifeIds;
        l.Owner = Unit(race, false, null, 0); l.OwnerUnit = Entity(l.Owner, "life-owner-" + n);
        l.PetD = Unit(race, false, null, 0); l.Pet = Entity(l.PetD, "life-pet-" + n);
        Bind(l, l.OwnerUnit);
        typeof(UnitDescriptor).GetField("m_Pet", F).SetValue(l.Owner, Ref(l.Pet, l.Pet.UniqueId));
        return l;
    }
    // The pet's saved master link, resolved to the given unit (another unit object models a link not yet resolved to this owner).
    static void Bind(Life l, UnitEntityData master) { typeof(UnitDescriptor).GetField("Master").SetValue(l.PetD, Ref(master, l.OwnerUnit.UniqueId)); }
    static void Replace(Life l, string tag)
    {
        l.PetD = Unit((BlueprintRace)l.Owner.Progression.Features.RawFacts[0].Blueprint, false, null, 0); l.Pet = Entity(l.PetD, "life-pet-" + tag + "-" + (++lifeIds));
        Bind(l, l.OwnerUnit);
        typeof(UnitDescriptor).GetField("m_Pet", F).SetValue(l.Owner, Ref(l.Pet, l.Pet.UniqueId));
    }
    static Feature PetFact(BlueprintFeature f)
    {
        Feature fact = (Feature)FormatterServices.GetUninitializedObject(typeof(Feature));
        typeof(Fact).GetField("Blueprint", F).SetValue(fact, f);
        typeof(Fact).GetField("m_Components", F).SetValue(fact, new List<GameLogicComponent>());
        return fact;
    }
    static GameLogicComponent Benefit(Type type, BlueprintFeature feature)
    {
        GameLogicComponent c = (GameLogicComponent)NewNative(type, null);
        type.GetField("Feature", F).SetValue(c, feature);
        return c;
    }
    // An owner fact holding its own runtime component instance (as a live fact does).
    static Feature Grant(UnitDescriptor owner, BlueprintFact blueprint, GameLogicComponent component)
    {
        Feature fact = (Feature)FormatterServices.GetUninitializedObject(typeof(Feature));
        typeof(Fact).GetField("Blueprint", F).SetValue(fact, blueprint);
        typeof(Fact).GetField("m_Components", F).SetValue(fact, new List<GameLogicComponent> { component });
        component.Fact = fact;
        component.GetType().GetProperty("Owner").SetValue(component, owner, null);
        owner.Progression.Features.RawFacts.Add(fact);
        return fact;
    }
    // Only a deliberately injected fault (the seam's "injected fault ..." exceptions) is returned for the case to inspect; any
    // other exception propagates and fails the probe, so an unexpected fault can never let a case pass silently.
    static Exception Injected(TargetInvocationException e)
    {
        if (e.InnerException != null && e.InnerException.Message.StartsWith("injected fault", StringComparison.Ordinal)) return e.InnerException;
        throw new InvalidOperationException("Unexpected exception in a lifecycle case: " + e.InnerException, e.InnerException);
    }
    static Exception Call(object component, string method)
    {
        try { component.GetType().GetMethod(method, F).Invoke(component, null); return null; }
        catch (TargetInvocationException e) { return Injected(e); }
    }
    // The native removal: the fact leaves the collection and deactivates.
    static Exception Withdraw(UnitDescriptor owner, Feature fact)
    {
        owner.Progression.Features.RawFacts.Remove(fact);
        Exception e = null;
        foreach (GameLogicComponent c in fact.Components) e = e ?? Call(c, "OnFactDeactivate");
        return e;
    }
    static int Holds(Life l, BlueprintFeature f) { return l.PetD.Progression.Features.RawFacts.Count(x => ReferenceEquals(x.Blueprint, f)); }
    static object BondSync(Seam seam, BlueprintFeatureSelection bond, BlueprintFeatureSelection pawBond, BlueprintFeature horse, BlueprintFeature dog, BlueprintFeatureSelection divineSelection)
    {
        object svc = K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService").GetConstructors(F).Single(x => !x.IsStatic).Invoke(new object[] { Recorder() });
        svc.GetType().GetProperty("InheritedFactRepairAllowed", F).SetValue(svc, (Func<bool>)seam.Gate, null);
        svc.GetType().GetMethod("AttachCavalierBond", F).Invoke(svc, new object[] { new[] { horse, dog }.Where(x => x != null).ToArray(), new[] { bond, pawBond }, null, null, null });
        if (divineSelection != null) svc.GetType().GetField("divineMountSelection", F).SetValue(svc, divineSelection);
        return svc;
    }
    static Exception Sync(object svc, Life l)
    {
        try { svc.GetType().GetMethod("SynchronizeBondBenefits", F).Invoke(svc, new object[] { new[] { l.OwnerUnit } }); return null; }
        catch (TargetInvocationException e) { return Injected(e); }
    }

    // Barding Training beside the bonds, with the same two replaced writes. "Kinds" is what the pet can wear: light, medium, heavy.
    static void TrainingLifecycle(Natives a, BlueprintFeatureSelection bond, BlueprintFeatureSelection pawBond, BlueprintFeature horse, BlueprintFeature dog)
    {
        Type cav = K("KingmakerMountedCombat.Integration.CavalierPetBenefit"), tra = K("KingmakerMountedCombat.Integration.BardingTrainingBenefit"), ask = K("KingmakerMountedCombat.Integration.BardingTrainingPrerequisite");
        Type seams = K("KingmakerMountedCombat.Integration.BondPetBenefits");
        FieldInfo addField = seams.GetField("AddToPet", F), removeField = seams.GetField("RemoveFromPet", F), gateField = cav.GetField("WriteAllowed", F);
        object savedAdd = addField.GetValue(null), savedRemove = removeField.GetValue(null), savedGate = gateField.GetValue(null);
        Seam seam = new Seam();
        addField.SetValue(null, (Action<FeatureCollection, BlueprintFeature>)seam.Add);
        removeField.SetValue(null, (Action<FeatureCollection, BlueprintFeature>)seam.Remove);
        gateField.SetValue(null, (Func<bool>)seam.Gate);
        try
        {
            BlueprintFeature training = New<BlueprintFeature>("Training"); BlueprintFeature[] kinds = { New<BlueprintFeature>("Light"), New<BlueprintFeature>("Medium"), New<BlueprintFeature>("Heavy") };
            for (int k = 0; k < 3; k++) { AddProficiencies teaches = New<AddProficiencies>("teaches" + k); teaches.ArmorProficiencies = new[] { (Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup)(k + 1) }; kinds[k].ComponentsArray = new BlueprintComponent[] { teaches }; }
            // A companion as the game has it: a feature of the owner that brought this very animal, and the animal switched on.
            BlueprintUnit fits = New<BlueprintUnit>("Horse"), crawls = New<BlueprintUnit>("Centipede"); fits.AssetGuid = "4016c7db400ab721ff125aef9e65e202"; crawls.AssetGuid = "f9df16ffd0c8cec4d99a0ae6f025a3f8";
            Action<Life, BlueprintUnit, BlueprintUnit> companion = (l, named, linked) =>
            {
                AddPet add = New<AddPet>("source"); add.Pet = named; Grant(l.Owner, New<BlueprintFeature>("Companion"), add); typeof(AddPet).GetField("m_SpawnedPetRef", F).SetValue(add, Ref(l.Pet, l.Pet.UniqueId));
                typeof(UnitDescriptor).GetProperty("Blueprint", F).GetSetMethod(true).Invoke(l.PetD, new object[] { linked }); typeof(UnitDescriptor).GetProperty("IsTurnedOn", F).GetSetMethod(true).Invoke(l.PetD, new object[] { true });
            };
            Func<Life> fit = () => { Life l = NewLife(a.Human); companion(l, fits, fits); return l; };
            object svc = BondSync(seam, bond, pawBond, horse, dog, null); svc.GetType().GetField("bardingTrainingFeature", F).SetValue(svc, training);
            Func<Life, string> wears = l => string.Join("", kinds.Select(k => Holds(l, k).ToString()).ToArray());
            Func<Life, Feature> take = l => { GameLogicComponent c = (GameLogicComponent)NewNative(tra, null); tra.GetField("Kinds", F).SetValue(c, kinds); Feature f = Grant(l.Owner, training, c); Ranks(f, 1); return f; };
            Action<Feature, int> rank = (f, n) => { Reapplying(f, true); foreach (GameLogicComponent c in f.Components) Call(c, "OnFactDeactivate"); Ranks(f, n); foreach (GameLogicComponent c in f.Components) Call(c, "OnFactActivate"); Reapplying(f, false); };
            Action<Life, BlueprintFeature> has = (l, f) => l.PetD.Progression.Features.RawFacts.Add(PetFact(f));

            Life one = fit(); Feature fact = take(one); Call(fact.Components[0], "OnFactActivate"); Sync(svc, one); string first = wears(one);
            rank(fact, 2); Sync(svc, one); string second = wears(one); rank(fact, 3); Sync(svc, one); Sync(svc, one);
            Check(first == "100" && second == "110" && wears(one) == "111" && seam.Adds == 3 && seam.Removes == 0, "barding training: each rank teaches the next kind once, and a further rank takes nothing away on the way (" + first + " " + second + " " + wears(one) + ", " + seam.Adds + " writes)");
            Withdraw(one.Owner, fact); Check(wears(one) == "000", "barding training: without the feat everything it taught is gone");

            Life known = fit(); has(known, kinds[0]); fact = take(known); Sync(svc, known); string beside = wears(known); Withdraw(known.Owner, fact);
            Check(beside == "110" && wears(known) == "100", "barding training: what the animal learned by itself costs no rank and stays when the feat goes");
            Life odd = fit(); has(odd, kinds[1]); fact = take(odd); Ranks(fact, 2); Sync(svc, odd); Check(wears(odd) == "111", "barding training: a kind learned out of order is skipped");

            // Somebody else gives or takes a kind, and nothing else changes: the ranks are laid out again.
            Life lent = fit(); has(lent, kinds[0]); fact = take(lent); Sync(svc, lent); string borrowed = wears(lent); lent.PetD.Progression.Features.RawFacts.RemoveAll(f => ReferenceEquals(f.Blueprint, kinds[0])); Sync(svc, lent); string back = wears(lent);
            has(lent, kinds[1]); Sync(svc, lent); Sync(svc, lent); Check(borrowed == "110" && back == "100" && wears(lent) == "110", "barding training: a kind the animal loses or learns elsewhere lays the ranks out again (" + borrowed + " " + back + " " + wears(lent) + ")");
            Action<Life, Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup> can = (l, group) => { var all = new UnitProficiency(); all.Add(group); typeof(UnitDescriptor).GetField("Proficiencies", F).SetValue(l.PetD, all); };
            Life able = fit(); can(able, Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup.Light); fact = take(able); Sync(svc, able); Check(wears(able) == "010", "barding training: what the animal can wear without the stock feature costs no rank either");

            // The game counts every source of a group: another one beside the feat's own is seen, before the feat and after it, and so is its loss.
            Action<Life, int> sources = (l, n) => { var all = new UnitProficiency(); for (int k = 0; k < n; k++) all.Add(Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup.Light); typeof(UnitDescriptor).GetField("Proficiencies", F).SetValue(l.PetD, all); };
            Life shared = fit(); fact = take(shared); Sync(svc, shared); sources(shared, 1); Sync(svc, shared); string own = wears(shared); sources(shared, 2); Sync(svc, shared); string joined = wears(shared);
            sources(shared, 1); Sync(svc, shared); string kept = wears(shared); sources(shared, 0); Sync(svc, shared); string lost = wears(shared); sources(shared, 1); Sync(svc, shared); string last = wears(shared);
            Check(own == "100" && joined == "010" && kept == "010" && lost == "100" && last == "100", "barding training: a second source of a kind frees the rank, and its loss takes the rank back (" + own + " " + joined + " " + kept + " " + lost + " " + last + ")");
            Life leaves = fit(); fact = take(leaves); Sync(svc, leaves); sources(leaves, 2); Withdraw(leaves.Owner, fact); Check(wears(leaves) == "000", "barding training: the feat's own copy goes with the feat, whoever else gives the kind");
            Life off = fit(); fact = take(off); typeof(UnitDescriptor).GetProperty("IsTurnedOn", F).GetSetMethod(true).Invoke(off.PetD, new object[] { false }); Sync(svc, off); string asleep = wears(off);
            typeof(UnitDescriptor).GetProperty("IsTurnedOn", F).GetSetMethod(true).Invoke(off.PetD, new object[] { true }); Sync(svc, off); Check(asleep == "000" && wears(off) == "100", "barding training: an animal the game has switched off is taught once it is on");

            // Only an animal that barding fits learns armor, and only the one the owner's companion feature brought. What else a bond gives is not asked that.
            BlueprintFeature senses = New<BlueprintFeature>("Senses");
            Func<Life, Life> joins = l => { Grant(l.Owner, bond, Benefit(cav, senses)); Grant(l.Owner, bond, Benefit(cav, kinds[0])); take(l); return l; };
            Life crawler = NewLife(a.Human); companion(crawler, crawls, crawls); joins(crawler); int adds = seam.Adds; Sync(svc, crawler); Sync(svc, crawler); Sync(svc, crawler);
            Check(wears(crawler) == "000" && Holds(crawler, senses) == 1 && seam.Adds == adds + 1, "barding training: a Giant Centipede learns no armor from the bond or the feat, and is settled without it");
            var pending = (HashSet<string>)cav.GetField("SkippedOwners", F).GetValue(null); Check(!pending.Contains(crawler.OwnerUnit.UniqueId), "barding training: such an owner is not tried again on every update");
            Life standin = fit(); joins(standin); Replace(standin, "stand-in"); typeof(UnitDescriptor).GetProperty("Blueprint", F).GetSetMethod(true).Invoke(standin.PetD, new object[] { fits }); typeof(UnitDescriptor).GetProperty("IsTurnedOn", F).GetSetMethod(true).Invoke(standin.PetD, new object[] { true });
            Sync(svc, standin); string guest = wears(standin); int others = Holds(standin, senses); companion(standin, fits, fits); Sync(svc, standin);
            Check(guest == "000" && others == 1 && wears(standin) == "110", "barding training: an animal no companion feature brought learns no armor, and does once one names it (" + guest + " " + wears(standin) + ")");
            Life older = fit(); joins(older); Sync(svc, older); string taught = wears(older); typeof(UnitDescriptor).GetProperty("Blueprint", F).GetSetMethod(true).Invoke(older.PetD, new object[] { crawls });
            object fresh = BondSync(seam, bond, pawBond, horse, dog, null); fresh.GetType().GetField("bardingTrainingFeature", F).SetValue(fresh, training); Sync(fresh, older);
            Check(taught == "110" && wears(older) == "000" && Holds(older, senses) == 1, "barding training: what an older state taught such an animal goes again (" + taught + " " + wears(older) + ")");

            // The same synchronization sees it when the companion source no longer names the animal, and when it names it again.
            Life unnamed = fit(); joins(unnamed); Sync(svc, unnamed); string before = wears(unnamed); Action<Life, string> brings = (l, id) => { foreach (Fact f in l.Owner.Progression.Features.RawFacts) foreach (GameLogicComponent c in f.Components) if (c is AddPet) typeof(AddPet).GetField("m_SpawnedPetRef", F).SetValue(c, id == null ? (object)default(UnitReference) : Ref(l.Pet, id)); };
            brings(unnamed, null); Sync(svc, unnamed); string dropped = wears(unnamed); brings(unnamed, unnamed.Pet.UniqueId); Sync(svc, unnamed);
            Check(before == "110" && dropped == "000" && wears(unnamed) == "110" && Holds(unnamed, senses) == 1, "barding training: an animal its source no longer names loses the training, and gets it back when it is named again (" + before + " " + dropped + " " + wears(unnamed) + ")");
            // Another feature of the owner that brings the same stock feature adds nothing to the animal, and frees the rank all the same; without it the rank is worth light armor again.
            Life doubled = fit(); fact = take(doubled); Sync(svc, doubled); string ranked = wears(doubled); AddFeatureToCompanion native = New<AddFeatureToCompanion>("native"); native.Feature = kinds[0]; BlueprintFeature gift = New<BlueprintFeature>("Gift"); gift.ComponentsArray = new BlueprintComponent[] { native };
            Fact gifted = PetFact(gift); doubled.Owner.Progression.Features.RawFacts.Add(gifted); Sync(svc, doubled); string twice = wears(doubled);
            Check(ranked == "100" && twice == "110", "barding training: a grant the animal has already still frees the rank (" + ranked + " " + twice + ")");
            // A part of the stock feature for another race gives the animal nothing, and is not counted among its sources.
            AddProficiencies elsewhere = New<AddProficiencies>("elsewhere"); elsewhere.ArmorProficiencies = new[] { Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup.Light }; elsewhere.RaceRestriction = New<Kingmaker.Blueprints.Classes.BlueprintRace>("Elsewhere");
            BlueprintComponent[] plain = kinds[0].ComponentsArray; kinds[0].ComponentsArray = plain.Concat(new BlueprintComponent[] { elsewhere }).ToArray(); Life foreign = fit(); fact = take(foreign); Sync(svc, foreign); sources(foreign, 2); Sync(svc, foreign); string freed = wears(foreign); kinds[0].ComponentsArray = plain;
            Check(freed == "010", "barding training: a part for another race does not hide a second source (" + freed + ")");

            // The Cavalier's bond gives light armor, before the feat and after it.
            Life rider = fit(); Feature mount = Grant(rider.Owner, bond, Benefit(cav, kinds[0])); fact = take(rider); Sync(svc, rider);
            Check(wears(rider) == "110", "barding training: on a cavalier's mount the first rank teaches medium armor");
            Life later = fit(); fact = take(later); Sync(svc, later); string alone = wears(later); mount = Grant(later.Owner, bond, Benefit(cav, kinds[0])); Call(mount.Components[0], "OnFactActivate"); Sync(svc, later);
            string both = wears(later); Withdraw(later.Owner, mount); Sync(svc, later); Sync(svc, later);
            Check(alone == "100" && both == "110" && wears(later) == "100", "barding training: a bond taken later makes the rank worth medium armor, and without it the rank is worth light armor again (" + alone + " " + both + " " + wears(later) + ")");

            Life shut = fit(); seam.Open = false; fact = take(shut); Call(fact.Components[0], "OnFactActivate"); Sync(svc, shut); string closed = wears(shut); seam.Open = true; Sync(svc, shut);
            Check(closed == "000" && wears(shut) == "100", "barding training: nothing is written while the world may not be, and it is taught afterwards");
            Life other = fit(); Bind(other, Entity(Unit(a.Human, false, null, 0), "another-master")); take(other); Sync(svc, other); Check(wears(other) == "000", "barding training: another master's animal is not taught");
            Life swap = fit(); fact = take(swap); Ranks(fact, 2); Sync(svc, swap); Life old = new Life { PetD = swap.PetD }; Replace(swap, "next"); companion(swap, fits, fits); Sync(svc, swap);
            Check(wears(swap) == "110" && wears(old) == "110", "barding training: a new companion is taught the same, and the former one is left alone");
            Life armored = fit(); foreach (BlueprintFeature k in kinds) armored.Owner.Progression.Features.RawFacts.Add(PetFact(k)); Sync(svc, armored); Check(wears(armored) == "000", "barding training: the owner's own armor training is not the animal's");

            // Who is offered the feat.
            var rule = (Kingmaker.Blueprints.Classes.Prerequisites.Prerequisite)NewNative(ask, null); ask.GetField("Training", F).SetValue(rule, training); ask.GetField("Kinds", F).SetValue(rule, kinds);
            Kingmaker.UnitLogic.Class.LevelUp.LevelUpState at = null; BlueprintUnit linkedTo = null;
            Func<BlueprintUnit, bool, int, Action<Life>, bool> offered = (animal, bonded, ranks, more) =>
            {
                Life l = NewLife(a.Human);
                if (animal != null)
                {
                    companion(l, animal, linkedTo ?? animal);
                }
                if (bonded) Grant(l.Owner, bond, Benefit(cav, kinds[0])); if (ranks > 0) Ranks(take(l), ranks); if (more != null) more(l); Sync(svc, l);
                return rule.Check(null, l.Owner, at);
            };
            Check(!offered(null, false, 0, null) && !offered(crawls, false, 0, null), "barding training: not offered without a companion, nor for one that barding does not fit");
            Check(offered(fits, false, 0, null) && offered(fits, false, 1, null) && offered(fits, false, 2, null) && !offered(fits, false, 3, null), "barding training: offered three times to the owner of an untrained animal");
            Check(offered(fits, true, 1, null) && !offered(fits, true, 2, null), "barding training: offered twice to a cavalier");
            Check(!offered(fits, false, 0, l => { foreach (BlueprintFeature k in kinds) has(l, k); }) && !offered(fits, false, 1, l => { has(l, kinds[0]); has(l, kinds[1]); }), "barding training: not offered for an animal that has nothing left to learn");
            Check(!offered(fits, false, 2, l => can(l, Kingmaker.Blueprints.Items.Armors.ArmorProficiencyGroup.Light)), "barding training: not offered where the last rank would teach what the animal can already wear");
            linkedTo = crawls; Check(!offered(fits, false, 0, null), "barding training: not offered for a companion source whose animal is another one than the linked"); linkedTo = null;
            Check(!offered(fits, false, 0, l => { Feature f = l.Owner.Progression.Features.RawFacts.OfType<Feature>().First(x => x.Get<AddPet>() != null); AddPet more = New<AddPet>("more"); more.Pet = crawls; more.Fact = f; ((List<GameLogicComponent>)typeof(Fact).GetField("m_Components", F).GetValue(f)).Add(more); }), "barding training: not offered where one feature brings two companions");
            // A retraining: the game keeps the new animal out of the world until the last level is done, so the copy that is asked cannot find it.
            FieldInfo builderField = K("KingmakerMountedCombat.Integration.CavalierExistingPetPrerequisite").GetField("BuilderLookup", F), heldGame = typeof(Kingmaker.Game).GetField("s_Instance", F);
            object savedBuilder = builderField.GetValue(null), savedGame = null; var noGame = Harmony12.HarmonyInstance.Create("probe.cavalier.heldback");
            try
            {
                noGame.Patch(typeof(Kingmaker.Game).GetConstructors(F).Single(c => !c.IsStatic), new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("PartyNoGame", F)), null, null);
                savedGame = heldGame.GetValue(null); var game = (Kingmaker.Game)FormatterServices.GetUninitializedObject(typeof(Kingmaker.Game));
                typeof(Kingmaker.Game).GetField("State", F).SetValue(game, FormatterServices.GetUninitializedObject(typeof(Kingmaker.EntitySystem.PersistentState)));
                typeof(Kingmaker.EntitySystem.PersistentState).GetField("Units", F).SetValue(game.State, new Kingmaker.EntitySystem.EntityPool<UnitEntityData>(true)); heldGame.SetValue(null, game);
                FieldInfo petLink = typeof(UnitDescriptor).GetField("m_Pet", F);
                Func<string, int, bool> rebuilt = (what, ranks) =>
                {
                    BlueprintUnit animal = what == "crawls" ? crawls : fits; Life l = NewLife(a.Human); UnitDescriptor copy = Unit(a.Human, false, null, 0); Entity(copy, "a-copy");
                    BlueprintFeature newBond = New<BlueprintFeature>("Companion"); AddPet held = New<AddPet>("own"), copied = New<AddPet>("asked"); held.Pet = copied.Pet = animal; string id = l.Pet.UniqueId;
                    Grant(l.Owner, newBond, held); Grant(copy, what == "another source" ? New<BlueprintFeature>("Other") : newBond, copied); if (what == "two sources in one") { Feature f = copy.Progression.Features.RawFacts.OfType<Feature>().Last(); var parts = (List<GameLogicComponent>)typeof(Fact).GetField("m_Components", F).GetValue(f); AddPet more = New<AddPet>("more"); more.Fact = f; parts.Add(more); } if (what == "two sources") Grant(copy, New<BlueprintFeature>("Second"), New<AddPet>("second"));
                    typeof(UnitDescriptor).GetProperty("Blueprint", F).GetSetMethod(true).Invoke(l.PetD, new object[] { what == "another kind" ? crawls : animal });
                    typeof(AddPet).GetField("m_SpawnedPetRef", F).SetValue(held, Ref(l.Pet, id)); typeof(AddPet).GetField("m_SpawnedPetRef", F).SetValue(copied, Ref(null, what == "another animal" ? "other" : id));
                    // The level right after the first has lost the link; a later one has it again, by an id that leads nowhere yet.
                    if (what == "link gone") { petLink.SetValue(l.Owner, Ref(null, null)); petLink.SetValue(copy, Ref(null, null)); } else petLink.SetValue(copy, Ref(null, what == "linked to another" ? "other" : id));
                    if (what == "in the world already") { petLink.SetValue(l.Owner, Ref(null, null)); petLink.SetValue(copy, Ref(null, null)); ((Dictionary<string, UnitEntityData>)typeof(Kingmaker.EntitySystem.EntityPool<UnitEntityData>).GetField("m_EntitiesById", F).GetValue(game.State.Units)).Add(id, l.Pet); }
                    if (what == "another master") Bind(l, Entity(Unit(a.Human, false, null, 0), "another-master"));
                    if (what == "learned") foreach (BlueprintFeature k in kinds) has(l, k);
                    if (ranks > 0) { GameLogicComponent c = (GameLogicComponent)NewNative(tra, null); tra.GetField("Kinds", F).SetValue(c, kinds); Ranks(Grant(copy, training, c), ranks); }
                    UnitDescriptor shown = what == "somebody else's window" ? Unit(a.Human, false, null, 0) : copy;
                    if (what == "no window") builderField.SetValue(null, null); else builderField.SetValue(null, (Func<Tuple<UnitDescriptor, UnitDescriptor, string>>)(() => Tuple.Create(l.Owner, shown, l.OwnerUnit.UniqueId)));
                    return rule.Check(null, copy, at);
                };
                Check(rebuilt("link gone", 0) && rebuilt("not found yet", 0) && rebuilt("not found yet", 2) && !rebuilt("not found yet", 3), "barding training: offered during a retraining too, while the game still keeps the new animal out of the world");
                string wrong = string.Join(", ", new[] { "crawls", "another source", "two sources", "two sources in one", "in the world already", "another kind", "another animal", "linked to another", "another master", "learned", "somebody else's window", "no window" }.Where(what => rebuilt(what, 0)).ToArray());
                Check(wrong == "", "barding training: an animal that is not certainly the new one of who is levelled gets nobody the feat (" + wrong + ")");
            }
            finally { builderField.SetValue(null, savedBuilder); if (savedGame != null) heldGame.SetValue(null, savedGame); noGame.UnpatchAll("probe.cavalier.heldback"); }
            // A first level of Cavalier, with the feat asked for before the order (and its bond) is chosen; then a later level, and another class.
            var cavalier = New<BlueprintCharacterClass>("Cavalier"); cavalier.AssetGuid = "a6e90935699aeabbd4a3f3b15fe9f5f0"; at = (LevelUpState)FormatterServices.GetUninitializedObject(typeof(LevelUpState)); at.SelectedClass = cavalier; at.NextClassLevel = 1;
            bool early = offered(fits, false, 2, null), stillOne = offered(fits, false, 1, null), ordered = offered(fits, true, 2, null); at.NextClassLevel = 2; bool lateLevel = offered(fits, false, 2, null); at.NextClassLevel = 1; at.SelectedClass = New<BlueprintCharacterClass>("Druid"); at.SelectedClass.AssetGuid = "610d836f3a3a9ed42a4349b62f002e96";
            Check(!early && stillOne && !ordered && lateLevel && offered(fits, false, 2, null), "barding training: a first level of Cavalier counts its bond before the order is chosen, so no rank is paid for nothing"); at = null;
        }
        finally { addField.SetValue(null, savedAdd); removeField.SetValue(null, savedRemove); gateField.SetValue(null, savedGate); }
    }
    static void Ranks(Feature fact, int rank) { typeof(Feature).GetProperty("Rank", F).GetSetMethod(true).Invoke(fact, new object[] { rank }); }
    static void Reapplying(Feature fact, bool on) { typeof(Feature).GetProperty("IsReapplying", F).GetSetMethod(true).Invoke(fact, new object[] { on }); }

    static void BondLifecycle(Natives a, BlueprintFeatureSelection bond, BlueprintFeatureSelection pawBond, BlueprintFeature horse, BlueprintFeature dog)
    {
        Type cav = K("KingmakerMountedCombat.Integration.CavalierPetBenefit"), div = K("KingmakerMountedCombat.Integration.DivineMountPetBenefit");
        Type seams = K("KingmakerMountedCombat.Integration.BondPetBenefits");
        FieldInfo addField = seams.GetField("AddToPet", F), removeField = seams.GetField("RemoveFromPet", F), gateField = cav.GetField("WriteAllowed", F);
        object savedAdd = addField.GetValue(null), savedRemove = removeField.GetValue(null), savedGate = gateField.GetValue(null);
        Seam seam = new Seam();
        addField.SetValue(null, (Action<FeatureCollection, BlueprintFeature>)seam.Add);
        removeField.SetValue(null, (Action<FeatureCollection, BlueprintFeature>)seam.Remove);
        gateField.SetValue(null, (Func<bool>)seam.Gate);
        BlueprintFeatureSelection divineSelection = New<BlueprintFeatureSelection>("DivineMountSelectionLife");
        try
        {
            // 1. A settled pet, then a new benefit activated at a closed gate on the same pet at the same Hit Dice.
            Life l = NewLife(a.Human); BlueprintFeature fa = New<BlueprintFeature>("BenefitA"), fb = New<BlueprintFeature>("BenefitB");
            Grant(l.Owner, bond, Benefit(cav, fa)); object svc = BondSync(seam, bond, pawBond, horse, dog, null);
            seam.Open = true; seam.Adds = 0; Sync(svc, l); int settledAdds = seam.Adds;
            GameLogicComponent cb = Benefit(cav, fb); Grant(l.Owner, New<BlueprintFeature>("SecondBondFact"), cb);
            seam.Open = false; Exception skipped = Call(cb, "OnFactActivate"); Sync(svc, l); bool quietWhileClosed = seam.Adds == settledAdds && Holds(l, fb) == 0;
            seam.Open = true; Sync(svc, l); Sync(svc, l); Sync(svc, l);
            Check(settledAdds == 1 && skipped == null && quietWhileClosed && Holds(l, fb) == 1 && Holds(l, fa) == 1 && seam.Adds == 2,
                "C01B-3 lifecycle: after a settled synchronization, a benefit activated at a closed gate on the same pet at the same Hit Dice is granted once when the gate opens (no write while closed; repeated synchronizations write nothing more)");

            // 2. The pet's master link not yet resolved to this owner: the activation does not settle; resolved later, one grant.
            l = NewLife(a.Human); BlueprintFeature fc = New<BlueprintFeature>("BenefitC"); GameLogicComponent cc = Benefit(cav, fc);
            svc = BondSync(seam, bond, pawBond, horse, dog, null);
            Grant(l.Owner, bond, Benefit(cav, New<BlueprintFeature>("BenefitC0"))); Sync(svc, l);   // settled with another benefit first
            UnitEntityData stale = Entity(Unit(a.Human, false, null, 0), "stale-owner"); Bind(l, stale);
            seam.Adds = 0; Grant(l.Owner, New<BlueprintFeature>("BondFactC"), cc); Exception unresolved = Call(cc, "OnFactActivate"); Sync(svc, l); Sync(svc, l);
            bool none = seam.Adds == 0 && Holds(l, fc) == 0;
            Bind(l, l.OwnerUnit); Sync(svc, l); Sync(svc, l);
            Check(unresolved == null && none && Holds(l, fc) == 1 && seam.Adds == 1, "C01B-3 lifecycle: while the pet's master link is not yet this owner's, nothing is written; once resolved (same pet, same Hit Dice) the benefit is granted exactly once");

            // 3. An exception before the grant: it propagates from the callback (the native diagnostic), the owner stays marked,
            // and the synchronization grants once.
            l = NewLife(a.Human); BlueprintFeature fd = New<BlueprintFeature>("BenefitD"); GameLogicComponent cd = Benefit(cav, fd);
            svc = BondSync(seam, bond, pawBond, horse, dog, null); Grant(l.Owner, bond, Benefit(cav, New<BlueprintFeature>("BenefitD0"))); Sync(svc, l);
            Grant(l.Owner, New<BlueprintFeature>("BondFactD"), cd); seam.Adds = 0; seam.ThrowBefore = true;
            Exception before = Call(cd, "OnFactActivate"); bool marked = ((HashSet<string>)cav.GetField("SkippedOwners", F).GetValue(null)).Contains(l.OwnerUnit.UniqueId);
            Sync(svc, l); Sync(svc, l);
            Check(before != null && before.Message.Contains("before the grant") && marked && Holds(l, fd) == 1 && seam.Adds == 2,
                "C01B-3 lifecycle: an exception before the grant propagates from the activation, marks the owner, and the next synchronization grants the benefit once (no second write after)");

            // 4. An exception after a partial write: the fact is there; the next apply claims it (no second write), and the bond's
            // withdrawal takes it away (the claim is reconciled with the actual fact).
            l = NewLife(a.Human); BlueprintFeature fe = New<BlueprintFeature>("BenefitE"); GameLogicComponent ce = Benefit(cav, fe);
            svc = BondSync(seam, bond, pawBond, horse, dog, null); Grant(l.Owner, bond, Benefit(cav, New<BlueprintFeature>("BenefitE0"))); Sync(svc, l);
            Feature factE = Grant(l.Owner, New<BlueprintFeature>("BondFactE"), ce); seam.Adds = 0; seam.Removes = 0; seam.ThrowAfter = true;
            Exception after = Call(ce, "OnFactActivate"); Sync(svc, l); Sync(svc, l);
            bool once = Holds(l, fe) == 1 && seam.Adds == 1;
            Exception withdrawE = Withdraw(l.Owner, factE);
            Check(after != null && after.Message.Contains("after the grant") && once && withdrawE == null && Holds(l, fe) == 0 && seam.Removes == 1,
                "C01B-3 lifecycle: an exception after a partial write leaves one fact that the next apply claims without writing again; the bond's withdrawal then removes it");

            // 5. A fault inside the synchronization: the owner stays unsettled (reported once), and a later synchronization grants.
            l = NewLife(a.Human); BlueprintFeature ff = New<BlueprintFeature>("BenefitF");
            svc = BondSync(seam, bond, pawBond, horse, dog, null); Grant(l.Owner, bond, Benefit(cav, ff));
            seam.Adds = 0; seam.ThrowBefore = true; Exception syncFault = Sync(svc, l); seam.ThrowBefore = true; Sync(svc, l); Sync(svc, l); Sync(svc, l);
            Check(syncFault == null && Holds(l, ff) == 1 && seam.Adds == 3, "C01B-3 lifecycle: a fault inside the synchronization is contained, the owner stays unsettled, and the next synchronization grants once");

            // 6. A Paladin with no Cavalier levels (Divine Mount only): its own activation, a deferred activation, repeat
            // synchronization and its sole-grantor withdrawal.
            l = NewLife(a.Human); BlueprintFeature fg = New<BlueprintFeature>("BenefitG"), fh = New<BlueprintFeature>("BenefitH");
            object paladinSvc = BondSync(seam, bond, pawBond, horse, dog, divineSelection);
            GameLogicComponent dg = Benefit(div, fg); Feature factG = Grant(l.Owner, divineSelection, dg); seam.Adds = 0; seam.Removes = 0; seam.Open = true;
            Call(dg, "OnFactActivate"); Sync(paladinSvc, l); Sync(paladinSvc, l);
            bool applied = Holds(l, fg) == 1 && seam.Adds == 1;
            GameLogicComponent dh = Benefit(div, fh); Grant(l.Owner, New<BlueprintFeature>("DivineFactH"), dh); seam.Open = false; Call(dh, "OnFactActivate"); Sync(paladinSvc, l);
            bool deferred = Holds(l, fh) == 0; seam.Open = true; Sync(paladinSvc, l); Sync(paladinSvc, l);
            Withdraw(l.Owner, factG);
            Check(applied && deferred && Holds(l, fh) == 1 && seam.Adds == 2 && Holds(l, fg) == 0 && seam.Removes == 1,
                "C01B-3 lifecycle: a Paladin without Cavalier levels: the Divine Mount grants on activation, a deferred activation is granted once when the gate opens, repeat synchronization writes nothing, and its sole-grantor withdrawal removes its benefit");

            // 6b. A Divine Mount fact loaded from a save made before claims were recorded keeps its earlier behaviour: it holds the
            // benefit it finds and removes it on withdrawal.
            l = NewLife(a.Human); BlueprintFeature fl = New<BlueprintFeature>("BenefitLegacy"); l.PetD.Progression.Features.RawFacts.Add(PetFact(fl));
            GameLogicComponent dl = Benefit(div, fl); Feature factL = Grant(l.Owner, divineSelection, dl); Call(dl, "PostLoad"); seam.Removes = 0; seam.Adds = 0;
            Call(dl, "OnTurnOn"); Withdraw(l.Owner, factL);
            Check(seam.Adds == 0 && Holds(l, fl) == 0 && seam.Removes == 1, "C01B-3 lifecycle: a Divine Mount fact whose PostLoad finds no recorded claims (as from an older save) holds the benefit it finds (as before) and removes it on withdrawal");

            // 7. Shared ownership: one pet, the same stock benefit granted by the Divine Mount and the Cavalier bond, in both grant
            // orders and both withdrawal orders.
            string[] orders = { "DC-DC", "DC-CD", "CD-DC", "CD-CD" };
            foreach (string order in orders)
            {
                l = NewLife(a.Human); BlueprintFeature fs = New<BlueprintFeature>("Shared" + order); seam.Adds = 0; seam.Removes = 0; seam.Open = true;
                GameLogicComponent ds = Benefit(div, fs), cs = Benefit(cav, fs);
                Feature factD = null, factC = null;
                foreach (char who in order.Substring(0, 2))
                {
                    if (who == 'D') { factD = Grant(l.Owner, divineSelection, ds); Call(ds, "OnFactActivate"); }
                    else { factC = Grant(l.Owner, bond, cs); Call(cs, "OnFactActivate"); }
                }
                bool oneGrant = Holds(l, fs) == 1 && seam.Adds == 1;
                Feature first = order[3] == 'D' ? factD : factC, last = order[3] == 'D' ? factC : factD;
                Withdraw(l.Owner, first); bool stays = Holds(l, fs) == 1;
                Withdraw(l.Owner, last);
                Check(oneGrant && stays && Holds(l, fs) == 0 && seam.Removes == 1,
                    "C01B-3 ownership " + order + " (grant order, then withdrawal order): one grant; the benefit stays after the first withdrawal and disappears after the last");
            }

            // 7b. The first bond is withdrawn while the pet is away (no hand-over can reach it); the remaining bond joined the hold
            // when it activated, so its own withdrawal still removes the benefit.
            l = NewLife(a.Human); BlueprintFeature fj = New<BlueprintFeature>("SharedAway"); seam.Adds = 0; seam.Removes = 0;
            GameLogicComponent dj = Benefit(div, fj), cj = Benefit(cav, fj);
            Feature factDj = Grant(l.Owner, divineSelection, dj); Call(dj, "OnFactActivate"); Feature factCj = Grant(l.Owner, bond, cj); Call(cj, "OnFactActivate");
            object linked = typeof(UnitDescriptor).GetField("m_Pet", F).GetValue(l.Owner);
            typeof(UnitDescriptor).GetField("m_Pet", F).SetValue(l.Owner, Activator.CreateInstance(typeof(UnitReference)));
            Withdraw(l.Owner, factDj); bool untouched = Holds(l, fj) == 1 && seam.Removes == 0;
            typeof(UnitDescriptor).GetField("m_Pet", F).SetValue(l.Owner, linked); Withdraw(l.Owner, factCj);
            Check(untouched && Holds(l, fj) == 0 && seam.Removes == 1, "C01B-3 ownership: a bond that joined a shared hold removes the benefit on its own withdrawal even when the other bond was withdrawn while the pet was away");

            // 8. A benefit the pet held before either bond (independently) survives both withdrawals, in both orders.
            foreach (string order in new[] { "DC", "CD" })
            {
                l = NewLife(a.Human); BlueprintFeature fi = New<BlueprintFeature>("Independent" + order); l.PetD.Progression.Features.RawFacts.Add(PetFact(fi));
                seam.Adds = 0; seam.Removes = 0;
                GameLogicComponent di = Benefit(div, fi), ci = Benefit(cav, fi);
                Feature factD = Grant(l.Owner, divineSelection, di), factC = Grant(l.Owner, bond, ci);
                if (order == "DC") { Call(di, "OnFactActivate"); Call(ci, "OnFactActivate"); } else { Call(ci, "OnFactActivate"); Call(di, "OnFactActivate"); }
                Withdraw(l.Owner, order == "DC" ? factD : factC); Withdraw(l.Owner, order == "DC" ? factC : factD);
                Check(seam.Adds == 0 && seam.Removes == 0 && Holds(l, fi) == 1, "C01B-3 ownership: a benefit the pet held before either bond survives the withdrawal of both (" + order + ")");
            }

            // 9. A Ranger's native grant of the same benefit keeps it through both bonds' withdrawals; a replacement pet's own fact
            // is never stripped by the bond, and the replacement gets the bond's own grant only when it lacks the benefit.
            l = NewLife(a.Human); BlueprintFeature fr = New<BlueprintFeature>("RangerShared"); seam.Adds = 0; seam.Removes = 0;
            BlueprintFeature rangerFact = New<BlueprintFeature>("RangerSelectionFactLife"); AddFeatureToCompanion rangerGrant = New<AddFeatureToCompanion>("$RangerGrantLife"); rangerGrant.Feature = fr;
            rangerFact.ComponentsArray = new BlueprintComponent[] { rangerGrant }; Grant(l.Owner, rangerFact, Benefit(cav, New<BlueprintFeature>("Unrelated")));
            GameLogicComponent cr = Benefit(cav, fr), dr = Benefit(div, fr);
            Feature factCr = Grant(l.Owner, bond, cr); Call(cr, "OnFactActivate"); Feature factDr = Grant(l.Owner, divineSelection, dr); Call(dr, "OnFactActivate");
            Withdraw(l.Owner, factCr); Withdraw(l.Owner, factDr);
            bool rangerKeeps = Holds(l, fr) == 1 && seam.Removes == 0;
            l = NewLife(a.Human); BlueprintFeature fp = New<BlueprintFeature>("ReplacementPet"); seam.Adds = 0; seam.Removes = 0;
            GameLogicComponent cp = Benefit(cav, fp); Feature factP = Grant(l.Owner, bond, cp); Call(cp, "OnFactActivate");
            Replace(l, "new"); l.PetD.Progression.Features.RawFacts.Add(PetFact(fp)); Call(cp, "OnTurnOn"); Withdraw(l.Owner, factP);
            bool replacementKeeps = Holds(l, fp) == 1 && seam.Adds == 1 && seam.Removes == 0;
            Check(rangerKeeps && replacementKeeps, "C01B-3 ownership: a Ranger's native grant keeps the benefit through both bonds' withdrawals; a replacement pet's own fact is not stripped");

            // 10. Retraining (the bond fact removed and granted again) and a reload (the claim is saved with the fact: a new
            // component instance carrying the saved claim) keep exactly one benefit and remove it on the final withdrawal.
            l = NewLife(a.Human); BlueprintFeature fk = New<BlueprintFeature>("Retrain"); seam.Adds = 0; seam.Removes = 0;
            GameLogicComponent ck = Benefit(cav, fk); Feature factK = Grant(l.Owner, bond, ck); Call(ck, "OnFactActivate");
            Withdraw(l.Owner, factK); GameLogicComponent ck2 = Benefit(cav, fk); Feature factK2 = Grant(l.Owner, bond, ck2); Call(ck2, "OnFactActivate");
            GameLogicComponent ck3 = Benefit(cav, fk); cav.GetField("addedTo", F).SetValue(ck3, cav.GetField("addedTo", F).GetValue(ck2));
            l.Owner.Progression.Features.RawFacts.Remove(factK2); Feature factK3 = Grant(l.Owner, bond, ck3); Call(ck3, "PostLoad"); Call(ck3, "OnTurnOn");
            Withdraw(l.Owner, factK3);
            Check(seam.Adds == 2 && seam.Removes == 2 && Holds(l, fk) == 0, "C01B-3 ownership: retraining removes and grants again, and the claim kept in the fact's saved field survives a modelled reload (a new component instance carrying it), so the final withdrawal removes the benefit");

            // 12. Round 16: a Divine Mount never touches a pet whose saved master is another character (no grant, no claim, retried).
            l = NewLife(a.Human); BlueprintFeature fm = New<BlueprintFeature>("ForeignMasterBenefit"); seam.Adds = 0; seam.Open = true;
            object foreignSvc = BondSync(seam, bond, pawBond, horse, dog, divineSelection);
            UnitEntityData someoneElse = Entity(Unit(a.Human, false, null, 0), "someone-else"); Bind(l, someoneElse);
            GameLogicComponent dm = Benefit(div, fm); Grant(l.Owner, divineSelection, dm); Call(dm, "OnFactActivate"); Sync(foreignSvc, l); Sync(foreignSvc, l);
            bool untouchedForeign = Holds(l, fm) == 0 && seam.Adds == 0 && div.GetField("addedTo", F).GetValue(dm) == null;
            Bind(l, l.OwnerUnit); Sync(foreignSvc, l);
            Check(untouchedForeign && Holds(l, fm) == 1 && seam.Adds == 1, "C01B-3 lifecycle: a Divine Mount never grants or claims a benefit on a pet whose saved master is another character; once the pet is the owner's again it is granted once");

            // 13. Round 16: a benefit the pet earns through its own progression after the bond granted it survives the bond's withdrawal.
            l = NewLife(a.Human); BlueprintFeature fe2 = New<BlueprintFeature>("EarnedLater"); seam.Adds = 0; seam.Removes = 0;
            GameLogicComponent ce2 = Benefit(cav, fe2); Feature factE2 = Grant(l.Owner, bond, ce2); Call(ce2, "OnFactActivate");
            BlueprintProgression petProgression = New<BlueprintProgression>("PetOwnProgression"); petProgression.Classes = new BlueprintCharacterClass[0];
            petProgression.LevelEntries = new[] { new LevelEntry { Level = 2, Features = new List<BlueprintFeatureBase> { fe2 } } };
            typeof(UnitProgressionData).GetProperty("CharacterLevel", F).GetSetMethod(true).Invoke(l.PetD.Progression, new object[] { 3 });
            l.PetD.Progression.Features.RawFacts.Add(PetFact(petProgression));
            Withdraw(l.Owner, factE2);
            Check(seam.Adds == 1 && seam.Removes == 0 && Holds(l, fe2) == 1, "C01B-3 ownership: a benefit the pet earns on its own (its progression grants it at a level it has reached) survives the bond's withdrawal");

            // 14. Round 16: an exception after a partial write, then the bond withdrawn before any synchronization: the claim was
            // taken before the write, so the withdrawal removes the temporary benefit.
            l = NewLife(a.Human); BlueprintFeature fp2 = New<BlueprintFeature>("PartialThenWithdrawn"); seam.Adds = 0; seam.Removes = 0;
            GameLogicComponent cp2 = Benefit(cav, fp2); Feature factP2 = Grant(l.Owner, bond, cp2); seam.ThrowAfter = true;
            Exception partial = Call(cp2, "OnFactActivate"); Withdraw(l.Owner, factP2);
            Check(partial != null && seam.Adds == 1 && seam.Removes == 1 && Holds(l, fp2) == 0, "C01B-3 lifecycle: a write that threw after adding the fact, withdrawn before any synchronization, is removed (claimed before the write)");

            // 15. Round 16: a settled pet, a new benefit activated while the owner's pet link is away (nothing to do then), the same
            // animal linked again: the activation marked the owner, so the next synchronization grants it.
            l = NewLife(a.Human); BlueprintFeature fl2 = New<BlueprintFeature>("LinkAway"); seam.Adds = 0; seam.Open = true;
            object awaySvc = BondSync(seam, bond, pawBond, horse, dog, null); Grant(l.Owner, bond, Benefit(cav, New<BlueprintFeature>("LinkAway0"))); Sync(awaySvc, l);
            object petLink = typeof(UnitDescriptor).GetField("m_Pet", F).GetValue(l.Owner);
            typeof(UnitDescriptor).GetField("m_Pet", F).SetValue(l.Owner, Activator.CreateInstance(typeof(UnitReference)));
            GameLogicComponent cl2 = Benefit(cav, fl2); Grant(l.Owner, New<BlueprintFeature>("LinkAwayFact"), cl2); Call(cl2, "OnFactActivate");
            typeof(UnitDescriptor).GetField("m_Pet", F).SetValue(l.Owner, petLink); seam.Adds = 0; Sync(awaySvc, l); Sync(awaySvc, l);
            Check(Holds(l, fl2) == 1 && seam.Adds == 1, "C01B-3 lifecycle: a benefit activated while the pet link was away is granted once when the same animal is linked again");

            // 16. Round 16: a benefit another source removes while the pet gains an unrelated fact (same fact count) is applied again.
            l = NewLife(a.Human); BlueprintFeature fr2 = New<BlueprintFeature>("RemovedElsewhere"); seam.Adds = 0; seam.Open = true;
            object countSvc = BondSync(seam, bond, pawBond, horse, dog, null); Grant(l.Owner, bond, Benefit(cav, fr2)); Sync(countSvc, l);
            l.PetD.Progression.Features.RawFacts.RemoveAll(x => ReferenceEquals(x.Blueprint, fr2)); l.PetD.Progression.Features.RawFacts.Add(PetFact(New<BlueprintFeature>("Unrelated2")));
            Sync(countSvc, l); Sync(countSvc, l);
            Check(Holds(l, fr2) == 1 && seam.Adds == 2, "C01B-3 lifecycle: a benefit another source removed is applied again even when the pet's fact count did not change");

            // 17. Round 17: an unbound callback gate refuses writes (and marks the owner for the synchronization).
            l = NewLife(a.Human); BlueprintFeature fu = New<BlueprintFeature>("UnboundGate"); seam.Adds = 0;
            GameLogicComponent cu = Benefit(cav, fu); Grant(l.Owner, bond, cu);
            gateField.SetValue(null, null); Call(cu, "OnFactActivate"); bool unboundRefused = seam.Adds == 0 && Holds(l, fu) == 0 &&
                ((HashSet<string>)cav.GetField("SkippedOwners", F).GetValue(null)).Contains(l.OwnerUnit.UniqueId);
            gateField.SetValue(null, (Func<bool>)seam.Gate);
            Check(unboundRefused, "C01B-3 lifecycle: with the callback gate unbound, an activation writes nothing and marks the owner");

            // 18. Round 17: a benefit the pet earns through a level feature that adds it (AddFacts) survives the bond's withdrawal.
            l = NewLife(a.Human); BlueprintFeature fa2 = New<BlueprintFeature>("EarnedViaAddFacts"); seam.Adds = 0; seam.Removes = 0;
            GameLogicComponent ca2 = Benefit(cav, fa2); Feature factA2 = Grant(l.Owner, bond, ca2); Call(ca2, "OnFactActivate");
            BlueprintFeature parentFeature = New<BlueprintFeature>("PetLevelFeature"); AddFacts adds = New<AddFacts>("$PetLevelAddFacts"); adds.Facts = new BlueprintUnitFact[] { fa2 };
            parentFeature.ComponentsArray = new BlueprintComponent[] { adds };
            BlueprintProgression petProgression2 = New<BlueprintProgression>("PetOwnProgression2"); petProgression2.Classes = new BlueprintCharacterClass[0];
            petProgression2.LevelEntries = new[] { new LevelEntry { Level = 1, Features = new List<BlueprintFeatureBase> { parentFeature } } };
            typeof(UnitProgressionData).GetProperty("CharacterLevel", F).GetSetMethod(true).Invoke(l.PetD.Progression, new object[] { 2 });
            l.PetD.Progression.Features.RawFacts.Add(PetFact(petProgression2)); l.PetD.Progression.Features.RawFacts.Add(PetFact(parentFeature));
            Withdraw(l.Owner, factA2);
            Check(seam.Removes == 0 && Holds(l, fa2) == 1, "C01B-3 ownership: a benefit the pet earns through a level feature that adds it (AddFacts) survives the bond's withdrawal");

            // 19. Round 17: a write that throws before adding anything releases the claim, so a copy another effect supplies before the
            // next synchronization is not the bond's and survives its withdrawal.
            l = NewLife(a.Human); BlueprintFeature fb2 = New<BlueprintFeature>("ThrowBeforeThenIndependent"); seam.Adds = 0; seam.Removes = 0;
            GameLogicComponent cb2 = Benefit(cav, fb2); Feature factB2 = Grant(l.Owner, bond, cb2); seam.ThrowBefore = true;
            Exception beforeInsert = Call(cb2, "OnFactActivate"); bool released = cav.GetField("addedTo", F).GetValue(cb2) == null;
            l.PetD.Progression.Features.RawFacts.Add(PetFact(fb2)); Withdraw(l.Owner, factB2);
            Check(beforeInsert != null && released && seam.Removes == 0 && Holds(l, fb2) == 1,
                "C01B-3 ownership: a write that throws before adding anything releases the claim; an independent copy supplied later survives the withdrawal");

            // 20. Round 18: a benefit the pet earns through a feat it selected (a held fact whose AddFacts adds it) survives withdrawal.
            l = NewLife(a.Human); BlueprintFeature ff2 = New<BlueprintFeature>("EarnedViaSelectedFeat"); seam.Adds = 0; seam.Removes = 0;
            GameLogicComponent cf2 = Benefit(cav, ff2); Feature factF2 = Grant(l.Owner, bond, cf2); Call(cf2, "OnFactActivate");
            BlueprintFeature feat = New<BlueprintFeature>("PetSelectedFeat"); AddFacts featAdds = New<AddFacts>("$PetFeatAddFacts"); featAdds.Facts = new BlueprintUnitFact[] { ff2 };
            feat.ComponentsArray = new BlueprintComponent[] { featAdds }; l.PetD.Progression.Features.RawFacts.Add(PetFact(feat));
            Withdraw(l.Owner, factF2);
            Check(seam.Removes == 0 && Holds(l, ff2) == 1, "C01B-3 ownership: a benefit the pet earns through a feat it selected (AddFacts on a held fact) survives the bond's withdrawal");

            // 21. Round 18: a stale claim (the bond's earlier copy removed elsewhere) is cleared when the re-grant throws before adding,
            // so an independent copy supplied later survives the withdrawal.
            l = NewLife(a.Human); BlueprintFeature fs2 = New<BlueprintFeature>("StaleClaim"); seam.Adds = 0; seam.Removes = 0; seam.Open = true;
            GameLogicComponent cs2 = Benefit(cav, fs2); Feature factS2 = Grant(l.Owner, bond, cs2); Call(cs2, "OnFactActivate");
            l.PetD.Progression.Features.RawFacts.RemoveAll(x => ReferenceEquals(x.Blueprint, fs2));
            seam.ThrowBefore = true; Exception regrant = Call(cs2, "OnTurnOn"); bool cleared = cav.GetField("addedTo", F).GetValue(cs2) == null;
            l.PetD.Progression.Features.RawFacts.Add(PetFact(fs2)); Withdraw(l.Owner, factS2);
            Check(regrant != null && cleared && seam.Removes == 0 && Holds(l, fs2) == 1, "C01B-3 ownership: a stale claim is cleared when the re-grant throws before adding; an independent copy supplied later survives the withdrawal");

            // 22. Round 19: a shared stale claim (both bonds claimed the pet's copy, which is then lost) is cleared on both when a
            // re-grant throws before adding, so an independent copy supplied later survives both withdrawals.
            l = NewLife(a.Human); BlueprintFeature fz = New<BlueprintFeature>("SharedStale"); seam.Adds = 0; seam.Removes = 0; seam.Open = true;
            GameLogicComponent dz = Benefit(div, fz), cz = Benefit(cav, fz);
            Feature factDz = Grant(l.Owner, divineSelection, dz); Call(dz, "OnFactActivate"); Feature factCz = Grant(l.Owner, bond, cz); Call(cz, "OnFactActivate");
            l.PetD.Progression.Features.RawFacts.RemoveAll(x => ReferenceEquals(x.Blueprint, fz));
            seam.ThrowBefore = true; Call(cz, "OnTurnOn");
            bool bothCleared = cav.GetField("addedTo", F).GetValue(cz) == null && div.GetField("addedTo", F).GetValue(dz) == null;
            l.PetD.Progression.Features.RawFacts.Add(PetFact(fz)); Withdraw(l.Owner, factCz); Withdraw(l.Owner, factDz);
            Check(bothCleared && seam.Removes == 0 && Holds(l, fz) == 1, "C01B-3 ownership: a shared stale claim is cleared on both bonds when a re-grant throws before adding; an independent copy survives both withdrawals");

            // 23. Round 19: a failed grant to a replacement pet keeps the claim on the original pet, which still holds the bond's copy.
            l = NewLife(a.Human); BlueprintFeature fo = New<BlueprintFeature>("OriginalPetClaim"); seam.Adds = 0; seam.Removes = 0;
            GameLogicComponent do2 = Benefit(div, fo); Feature factDo = Grant(l.Owner, divineSelection, do2); Call(do2, "OnFactActivate");
            object originalLink = typeof(UnitDescriptor).GetField("m_Pet", F).GetValue(l.Owner); UnitDescriptor originalPet = l.PetD; UnitEntityData originalUnit = l.Pet;
            Replace(l, "temporary"); seam.ThrowBefore = true; Call(do2, "OnTurnOn");
            bool keptOriginal = string.Equals((string)div.GetField("addedTo", F).GetValue(do2), originalUnit.UniqueId, StringComparison.Ordinal);
            typeof(UnitDescriptor).GetField("m_Pet", F).SetValue(l.Owner, originalLink); l.PetD = originalPet; l.Pet = originalUnit;
            Withdraw(l.Owner, factDo);
            Check(keptOriginal && Holds(l, fo) == 0 && seam.Removes == 1, "C01B-3 ownership: a failed grant to a temporary replacement pet keeps the claim on the original pet, whose copy the withdrawal then removes");

            // 24. Round 20: a successful grant to a temporary replacement pet keeps the claim on the original pet (a claim set), so
            // the original's copy is still removed by the withdrawal once it is the pet again.
            l = NewLife(a.Human); BlueprintFeature ft = New<BlueprintFeature>("TemporaryPetGrant"); seam.Adds = 0; seam.Removes = 0;
            GameLogicComponent dt = Benefit(div, ft); Feature factDt = Grant(l.Owner, divineSelection, dt); Call(dt, "OnFactActivate");
            object firstLink = typeof(UnitDescriptor).GetField("m_Pet", F).GetValue(l.Owner); UnitDescriptor firstPet = l.PetD; UnitEntityData firstUnit = l.Pet;
            Replace(l, "temporary2"); Call(dt, "OnTurnOn"); bool bothGranted = seam.Adds == 2;
            typeof(UnitDescriptor).GetField("m_Pet", F).SetValue(l.Owner, firstLink); l.PetD = firstPet; l.Pet = firstUnit;
            Withdraw(l.Owner, factDt);
            Check(bothGranted && Holds(l, ft) == 0 && seam.Removes == 1, "C01B-3 ownership: a grant to a temporary replacement pet keeps the claim on the original pet, whose copy the withdrawal removes once it is the pet again");

            // 11. The faulted companion registration: the bond-benefit step runs without any KMC Horse (a continued stock
            // companion), behind the same gate.
            l = NewLife(a.Human); BlueprintFeature fw = New<BlueprintFeature>("WolfBenefit"); seam.Adds = 0;
            object faulted = BondSync(seam, bond, pawBond, null, null, null);
            faulted.GetType().GetField("state", F).SetValue(faulted, Enum.Parse(K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintState"), "Faulted"));
            GameLogicComponent cw = Benefit(cav, fw); Grant(l.Owner, bond, cw); seam.Open = false; Call(cw, "OnTurnOn"); Sync(faulted, l);
            bool waited = Holds(l, fw) == 0; seam.Open = true; Sync(faulted, l); Sync(faulted, l);
            Check(waited && Holds(l, fw) == 1 && seam.Adds == 1, "C01B-3 lifecycle: with the companion registration faulted, a continued stock companion's deferred benefit is granted once by the bond-benefit step (no KMC Horse involved)");
        }
        finally
        {
            addField.SetValue(null, savedAdd); removeField.SetValue(null, savedRemove); gateField.SetValue(null, savedGate);
        }
    }

    // ---- Follow-up review item 4: Call of the Wild's mixed-class companion filter through the service and the actual graph. Only
    // the external lookup of the live list filters is replaced (LiveEmptyCompanionListsLookup); the registration, attachment,
    // drift, retry, reattachment and the publication decision are the product's own. Not a test of an installed Call of the Wild.
    static PrerequisiteFeaturesFromList Filter(string name, int amount, params BlueprintFeature[] features)
    {
        PrerequisiteFeaturesFromList filter = New<PrerequisiteFeaturesFromList>(name); filter.Features = features; filter.Amount = amount; filter.Group = Prerequisite.GroupType.All;
        return filter;
    }
    static void CallOfTheWildThroughService()
    {
        // The services are on and the shared list is leased (stock entry, then the KMC Horse) before the class registers, so the
        // registration's own attachment (CavalierClassService.TryRegister) is the one tested.
        object service = NewService(false); Natives n = NativeLibrary(); object companions = Get(service, "companions");
        SetMember(companions, "selectionDesired", true);
        BlueprintFeature stock = New<BlueprintFeature>("CotwStock"), kmcHorse = New<BlueprintFeature>("CotwKmcHorse");
        PrerequisiteFeaturesFromList list = Filter("$CotwList", 1, stock, kmcHorse);
        object lease = Activator.CreateInstance(K("KingmakerMountedCombat.Domain.ExactAppendOnlyArrayLease`1").MakeGenericType(typeof(BlueprintFeature)), new object[] { new[] { stock }, new[] { kmcHorse } });
        SetMember(companions, "emptyCompanionList", list); SetMember(companions, "emptyCompanionLease", lease); SetMember(companions, "emptyCompanionItems", new[] { kmcHorse });
        InvokeOn(service, "TryRegister", n.ById, n.All, Host(), n.Animal, BondInputs(n));
        object graph = Get(service, "Graph");
        BlueprintFeature horse = (BlueprintFeature)Get(graph, "BondHorse"), dog = (BlueprintFeature)Get(graph, "BondRidingDog");
        BlueprintFeatureSelection bond = (BlueprintFeatureSelection)Get(graph, "BondSelection"), paw = (BlueprintFeatureSelection)Get(graph, "BondPawSelection");
        BlueprintProgression progression = (BlueprintProgression)Get(graph, "BondProgression");
        MethodInfo attach = companions.GetType().GetMethod("AttachCavalierBond", F);
        bool attached = Get(companions, "CavalierBondFailure") == null;
        PrerequisiteFeaturesFromList[] live = null;
        companions.GetType().GetField("LiveEmptyCompanionListsLookup", F).SetValue(companions, (Func<PrerequisiteFeaturesFromList[]>)(() => live));
        BlueprintCharacterClass[] classes = { n.Fighter };
        Func<string> offer = () => { string refusal = Publish(service, () => classes, v => classes = v); if (refusal == null) Withdraw(service); return refusal; };
        BlueprintFeature[] companionFeatures = (BlueprintFeature[])Get(companions, "cavalierCompanionFeatures");
        Check(attached && (bool)Get(companions, "selectionDesired") && horse != null && dog != null && companionFeatures.Length == 11 && companionFeatures.Distinct().Count() == 11 && ReferenceEquals(companionFeatures[0], horse) && ReferenceEquals(companionFeatures[1], dog) && list.Features.SequenceEqual(new[] { stock, kmcHorse }.Concat(companionFeatures)),
            "C01B-3 service: the services are enabled, and the registration's own attachment put all eleven Cavalier companions on the live list, each once (no early return can decide the cases below)");
        // Every animal can be taken in the ordinary choice and in Paw's, so each of the twenty-two owners must meet every filter.
        PrerequisiteFeaturesFromList rankProgression = Filter("$SvcRankProgression", 2, n.LevelRank, progression), rankOther = Filter("$SvcRankOther", 2, n.LevelRank, New<BlueprintFeature>("CotwOther"));
        PrerequisiteFeaturesFromList animalAndChoice = Filter("$SvcAnimalAndChoice", 2, companionFeatures.Concat(new BlueprintFeature[] { bond, paw }).Reverse().ToArray());
        live = new[] { list }; string plain = offer();
        live = new[] { animalAndChoice, list, rankProgression }; string crossed = offer();
        live = new[] { list, rankOther }; string omitted = offer();
        Check(plain == null && crossed == null && omitted != null && omitted.Contains("does not admit the Cavalier companions") && classes.Length == 1,
            "C01B-3 service: the reordered [animal, mount choice] filter and the two-match [rank, bond progression] filter are admitted; a filter needing a grant no owner has refuses the offer: " + omitted);
        List<string> passed22 = new List<string>();
        foreach (BlueprintFeature missing in companionFeatures) { live = new[] { list, Filter("$SvcWithout", 1, companionFeatures.Where(x => !ReferenceEquals(x, missing)).ToArray()) }; if (offer() == null) passed22.Add(names[missing]); }
        foreach (BlueprintFeatureSelection missing in new[] { bond, paw }) { live = new[] { list, Filter("$SvcOneChoice", 1, missing) }; if (offer() == null) passed22.Add("only " + names[missing]); }
        // One owner alone fails: the last animal, taken in Paw's choice.
        live = new[] { list, Filter("$SvcLastRow", 1, companionFeatures.Take(10).Concat(new BlueprintFeature[] { bond }).ToArray()) }; string last = offer();
        Check(passed22.Count == 0 && last != null && last.Contains("does not admit"), "C01B-3 service: a filter that leaves out any one animal, either mount choice, or only the last animal taken in Paw's, refuses the offer " + string.Join(", ", passed22.ToArray()));
        live = new[] { list }; InvokeOn(service, "AttachBond", new object[] { null }); string restored = offer();
        Check(restored == null && list.Features.SequenceEqual(new[] { stock, kmcHorse }.Concat(companionFeatures)), "C01B-3 service: attached again (a readoption), the list holds every animal once");
        // A refused first attachment (another mod's edit), the exact list restored, then the retry at the next enable: the
        // progression is kept, so the rank-plus-progression filter is still admitted.
        object retryService = NewService(false); Natives r = NativeLibrary(); object retryCompanions = Get(retryService, "companions");
        SetMember(retryCompanions, "selectionDesired", true);
        BlueprintFeature rStock = New<BlueprintFeature>("RetryStock"), rKmc = New<BlueprintFeature>("RetryKmcHorse"), rIntruder = New<BlueprintFeature>("RetryIntruder");
        PrerequisiteFeaturesFromList rList = Filter("$RetryList", 1, rStock, rIntruder);
        object rLease = Activator.CreateInstance(K("KingmakerMountedCombat.Domain.ExactAppendOnlyArrayLease`1").MakeGenericType(typeof(BlueprintFeature)), new object[] { new[] { rStock }, new[] { rKmc } });
        SetMember(retryCompanions, "emptyCompanionList", rList); SetMember(retryCompanions, "emptyCompanionLease", rLease); SetMember(retryCompanions, "emptyCompanionItems", new[] { rKmc });
        InvokeOn(retryService, "TryRegister", r.ById, r.All, Host(), r.Animal, BondInputs(r));
        object retryGraph = Get(retryService, "Graph");
        BlueprintFeature rh = (BlueprintFeature)Get(retryGraph, "BondHorse"), rd = (BlueprintFeature)Get(retryGraph, "BondRidingDog");
        BlueprintProgression rprog = (BlueprintProgression)Get(retryGraph, "BondProgression");
        bool refusedFirst = Get(retryCompanions, "CavalierBondFailure") != null && (bool)Get(retryCompanions, "cavalierAttachPending");
        PrerequisiteFeaturesFromList[] rLive = null;
        retryCompanions.GetType().GetField("LiveEmptyCompanionListsLookup", F).SetValue(retryCompanions, (Func<PrerequisiteFeaturesFromList[]>)(() => rLive));
        BlueprintCharacterClass[] rClasses = { r.Fighter };
        rLive = new[] { rList }; string whileRefused = Publish(retryService, () => rClasses, v => rClasses = v);
        rList.Features = new[] { rStock, rKmc };
        retryCompanions.GetType().GetMethod("RetryCavalierAttach", F).Invoke(retryCompanions, null);
        rLive = new[] { rList, Filter("$RetryRankProgression", 2, r.LevelRank, rprog) }; string afterRetry = Publish(retryService, () => rClasses, v => rClasses = v);
        if (afterRetry == null) Withdraw(retryService);
        Check(refusedFirst && whileRefused != null && afterRetry == null && ReferenceEquals(rList.Features[2], rh) && ReferenceEquals(rList.Features[3], rd) && rList.Features.SequenceEqual(new[] { rStock, rKmc }.Concat((BlueprintFeature[])Get(retryCompanions, "cavalierCompanionFeatures"))) && rList.Features.Length == 13,
            "C01B-3 service: a refused first attachment refuses the offer; after the exact list returns and the retry runs, the rank-plus-progression filter is admitted (the progression survived the retry): " + whileRefused);
    }

    // ---- Follow-up review, C01B-1: a grant ledger that walks the actual graph's grants level by level, in both orders. The
    // Cavalier side is the graph itself (the order's level 1 entry, the bond choice's AddFeatureOnApply grants, the bond
    // progression's entries at each later Cavalier level). The Paladin side is modelled from DivineMountPolicy (the Divine
    // Mount graph is not registered offline). A modelled native rule: a gained progression applies its entries up to its
    // class's current level, and each later class level applies that level's entries. Not a native level-up.
    sealed class Ledger { public int Rank; public readonly List<BlueprintProgression> Held = new List<BlueprintProgression>(); public int Cavalier, Paladin; public readonly HashSet<LevelEntry> Applied = new HashSet<LevelEntry>(); public readonly List<BlueprintFeature> Chosen = new List<BlueprintFeature>(); }
    static void Grant(Ledger l, BlueprintFeature feature, BlueprintFeature rank, Func<BlueprintFeatureSelection, BlueprintFeature> choose)
    {
        if (ReferenceEquals(feature, rank)) { l.Rank++; return; }
        BlueprintProgression progression = feature as BlueprintProgression;
        if (progression != null)
        {
            l.Held.Add(progression);
            foreach (LevelEntry entry in progression.LevelEntries.Where(e => e.Level <= l.Cavalier)) { l.Applied.Add(entry); foreach (BlueprintFeatureBase f in entry.Features) Grant(l, (BlueprintFeature)f, rank, choose); }
        }
        foreach (AddFeatureOnApply apply in feature.ComponentsArray.OfType<AddFeatureOnApply>()) Grant(l, apply.Feature, rank, choose);
        BlueprintFeatureSelection selection = feature as BlueprintFeatureSelection;
        if (selection != null) { BlueprintFeature choice = choose(selection); if (choice != null) { l.Chosen.Add(choice); Grant(l, choice, rank, choose); } }
    }
    static void GainCavalier(Ledger l, BlueprintProgression order, BlueprintFeature rank, Func<BlueprintFeatureSelection, BlueprintFeature> choose)
    {
        l.Cavalier++;
        if (l.Cavalier == 1) { Grant(l, order, rank, choose); return; }
        foreach (BlueprintProgression held in l.Held.ToArray())
            foreach (LevelEntry entry in held.LevelEntries.Where(e => e.Level == l.Cavalier)) { l.Applied.Add(entry); foreach (BlueprintFeatureBase f in entry.Features) Grant(l, (BlueprintFeature)f, rank, choose); }
    }
    // A second advancement pass over an already advanced owner: every held progression's entries up to the current level that were
    // not yet applied (the native update applies each entry once). It must add nothing.
    static int Reapply(Ledger l, BlueprintFeature rank, Func<BlueprintFeatureSelection, BlueprintFeature> choose)
    {
        int before = l.Rank;
        foreach (BlueprintProgression held in l.Held.ToArray())
            foreach (LevelEntry entry in held.LevelEntries.Where(e => e.Level <= l.Cavalier && !l.Applied.Contains(e)).ToArray()) { l.Applied.Add(entry); foreach (BlueprintFeatureBase f in entry.Features) Grant(l, (BlueprintFeature)f, rank, choose); }
        return l.Rank - before;
    }
    static void GainPaladin(Ledger l, int bondRanks)
    {
        l.Paladin++;
        if (l.Paladin == bondRanks) l.Rank += bondRanks; else if (l.Paladin > bondRanks) l.Rank++;
    }
    static void ProgressionLedger(Natives a, Dictionary<string, BlueprintProgression> byName, BlueprintProgression bondProgression, BlueprintFeature horse, BlueprintFeature keep, Type policy, Type progressionPolicy)
    {
        // The bond choice a character takes: continuing the companion it has (a Paladin 5 or more has the Divine Mount's), or the Horse.
        Ledger current = null;
        Func<BlueprintFeatureSelection, BlueprintFeature> chooseHorse = selection => current != null && current.Paladin >= 5
            ? selection.AllFeatures.First(f => ReferenceEquals(f, keep)) : selection.AllFeatures.First(f => ReferenceEquals(f, horse));
        BlueprintProgression lion = byName["Lion"];
        Func<int, int> hitDice = rank => (int)progressionPolicy.GetMethod("ExpectedCharacterLevel", F).Invoke(null, new object[] { rank });
        Func<string, Ledger> run = steps => { current = new Ledger(); foreach (char step in steps) { if (step == 'C') GainCavalier(current, lion, a.LevelRank, chooseHorse); else GainPaladin(current, 5); } return current; };
        Func<string, int> rankOf = steps => run(steps).Rank;
        string p5c1 = "PPPPPC", c1p5 = "CPPPPP";
        int pure1 = rankOf("C"), pure4 = rankOf("CCCC"), pure20 = rankOf(new string('C', 20));
        Ledger p5c1Ledger = run(p5c1); bool continued = p5c1Ledger.Chosen.Count == 1 && ReferenceEquals(p5c1Ledger.Chosen[0], keep);
        int secondPass = Reapply(p5c1Ledger, a.LevelRank, chooseHorse) + Reapply(p5c1Ledger, a.LevelRank, chooseHorse);
        Ledger c1p5Ledger = run(c1p5); bool newHorse = c1p5Ledger.Chosen.Count == 1 && ReferenceEquals(c1p5Ledger.Chosen[0], horse);
        int secondPassReverse = Reapply(c1p5Ledger, a.LevelRank, chooseHorse);
        Ledger pureLedger = run(new string('C', 20)); int secondPassPure = Reapply(pureLedger, a.LevelRank, chooseHorse);
        Check(continued && newHorse && secondPass == 0 && secondPassReverse == 0 && secondPassPure == 0 && p5c1Ledger.Rank == 6 && c1p5Ledger.Rank == 6 && pureLedger.Rank == 20,
            "C01B-1 ledger: a modelled replay of the held entries adds nothing (Paladin 5 then Cavalier 1 continues the Divine Mount's companion; Cavalier 1 then Paladin 5 took the Horse; rank 6, 6 and 20 stay); the native level-up applies each committed entry once, and its own second pass is pending native evidence");
        // A grant a second pass would add (an entry at a level the owner already passed, as a changed graph would bring) is caught.
        Ledger stale = run("CCC"); LevelEntry late = new LevelEntry { Level = 2, Features = new List<BlueprintFeatureBase> { a.LevelRank } };
        bondProgression.LevelEntries = bondProgression.LevelEntries.Concat(new[] { late }).ToArray();
        int caughtSecondPass = Reapply(stale, a.LevelRank, chooseHorse);
        bondProgression.LevelEntries = bondProgression.LevelEntries.Where(e => !ReferenceEquals(e, late)).ToArray();
        Check(caughtSecondPass == 1, "C01B-1 ledger: an entry the replay would grant (one at an already passed level, as a changed graph would bring) raises the rank, so the replay check would catch it");
        Check(rankOf(p5c1) == 6 && rankOf(c1p5) == 6 && pure1 == 1 && pure4 == 4 && pure20 == 20 && hitDice(pure1) == 2 && hitDice(pure4) == 4 && hitDice(pure20) == 16,
            "C01B-1 ledger: Paladin 5 then Cavalier 1, and Cavalier 1 then Paladin 5, both reach rank 6 from the graph's own grants (a replay from scratch gives the same); pure Cavalier 1, 4 and 20 give rank 1, 4 and 20 (2, 4 and 16 Hit Dice)");
        bool agrees = true;
        for (int c = 0; c <= 20; c++) for (int pl = 0; pl + c <= 20; pl++)
        {
            string steps = new string('P', pl) + new string('C', c), reverse = new string('C', c) + new string('P', pl);
            int expected = (int)policy.GetMethod("EffectiveRank", F).Invoke(null, new object[] { c, pl, 0 });
            if (rankOf(steps) != expected || rankOf(reverse) != expected) agrees = false;
        }
        Check(agrees, "C01B-1 ledger: for every split of 20 levels between Paladin and Cavalier, in both orders, the graph's grants equal the product's EffectiveRank");
        // A deliberately duplicated grant is caught: one more rank in the bond progression's level 2 entry, then one more rank on
        // the bond choice itself.
        LevelEntry second = bondProgression.LevelEntries.Single(e => e.Level == 2);
        second.Features.Add(a.LevelRank);
        bool caughtProgression = rankOf("CC") != 2 && rankOf("PPPPPCC") != 7;
        second.Features.RemoveAt(second.Features.Count - 1);
        BlueprintFeatureSelection bondChoice = (BlueprintFeatureSelection)lion.LevelEntries.Single(e => e.Level == 1).Features[0];
        BlueprintComponent[] original = bondChoice.ComponentsArray;
        AddFeatureOnApply extra = New<AddFeatureOnApply>("$DuplicatedRank"); extra.Feature = a.LevelRank;
        bondChoice.ComponentsArray = original.Concat(new BlueprintComponent[] { extra }).ToArray();
        bool caughtChoice = rankOf(c1p5) != 6;
        bondChoice.ComponentsArray = original;
        Check(caughtProgression && caughtChoice && rankOf("CC") == 2 && rankOf(c1p5) == 6, "C01B-1 ledger: a deliberately duplicated rank (in the bond progression, or on the bond choice) changes the result, so the ledger would catch it");
    }

    // ---- Follow-up review (round 18): the lab-only publication's live-transaction check on real files in a temporary lab. The
    // lock is held exclusively as the launcher holds it; the run state is written as the launcher writes it.
    static void GuardedTransactionCheck()
    {
        MethodInfo live = K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost").GetMethod("GuardedTransactionLive", F);
        string lab = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kmc-cavalier-lock-" + Guid.NewGuid().ToString("N"));
        string evidence = System.IO.Path.Combine(System.IO.Path.Combine(lab, "runtime-evidence"), "run-a");
        string state = System.IO.Path.Combine(lab, "runtime-state"), runs = System.IO.Path.Combine(state, "run-transactions");
        string token = new string('a', 64), otherToken = new string('b', 64);
        Func<string, string, bool> check = (run, tok) => (bool)live.Invoke(null, new object[] { evidence, run, tok });
        Action<string, string, string, string> writeState = (run, tok, mode, phase) => System.IO.File.WriteAllText(System.IO.Path.Combine(runs, run + ".json"),
            "{\"schemaVersion\":1,\"runId\":\"" + run + "\",\"token\":\"" + tok + "\",\"mode\":\"" + mode + "\",\"phase\":\"" + phase + "\"}");
        System.Diagnostics.Process self = System.Diagnostics.Process.GetCurrentProcess();
        string selfStart = self.StartTime.ToUniversalTime().ToString("o");
        Action<string, string, int, string> writeAuthorization = (run, tok, pid, start) => System.IO.File.WriteAllText(System.IO.Path.Combine(state, "cavalier-publication-authorization.json"),
            "{\"schemaVersion\":1,\"runId\":\"" + run + "\",\"token\":\"" + tok + "\",\"launcherProcessId\":" + pid + ",\"launcherStartedAtUtc\":\"" + start + "\"}");
        try
        {
            System.IO.Directory.CreateDirectory(evidence); System.IO.Directory.CreateDirectory(runs);
            writeState("run-a", token, "no-save-v1", "prepared"); writeAuthorization("run-a", token, self.Id, selfStart);
            bool noLock = !check("run-a", token);
            string lockPath = System.IO.Path.Combine(state, "active-transaction.lock");
            System.IO.File.WriteAllText(lockPath, "{}");
            bool unheld = !check("run-a", token);
            bool held, wrongToken, wrongRun, restored, saveBacked, otherLive, attempted, heldAgain, noAuthorization, otherAuthorization, deadLauncher, otherStart, deleteRefused, heldOpen, deletedAfter, phaseAbsent, phaseHeld, phaseReleased;
            using (new System.IO.FileStream(lockPath, System.IO.FileMode.Open, System.IO.FileAccess.ReadWrite, System.IO.FileShare.None))
            {
                held = check("run-a", token);
                wrongToken = !check("run-a", otherToken);
                writeState("run-b", otherToken, "no-save-v1", "prepared"); wrongRun = !check("run-b", token); writeState("run-b", otherToken, "no-save-v1", "restored");
                writeState("run-a", token, "no-save-v1", "restored"); restored = !check("run-a", token);
                writeState("run-a", token, "save-backed-v3-suite", "prepared"); saveBacked = !check("run-a", token);
                writeState("run-a", token, "no-save-v1", "restoration-attempted"); attempted = !check("run-a", token);
                writeState("run-a", token, "no-save-v1", "prepared");
                // A closed historical run left unrestored no longer blocks a valid run: the launcher's own authorization binds the
                // lock to this run.
                writeState("run-b", otherToken, "no-save-v1", "restoration-attempted"); otherLive = check("run-a", token);
                string authPath = System.IO.Path.Combine(state, "cavalier-publication-authorization.json");
                System.IO.File.Delete(authPath); noAuthorization = !check("run-a", token);
                writeAuthorization("run-b", otherToken, self.Id, selfStart); otherAuthorization = !check("run-a", token);
                System.Diagnostics.Process exited = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c exit") { UseShellExecute = false, CreateNoWindow = true });
                exited.WaitForExit(); writeAuthorization("run-a", token, exited.Id, selfStart); deadLauncher = !check("run-a", token);
                writeAuthorization("run-a", token, self.Id, self.StartTime.ToUniversalTime().AddMinutes(-5).ToString("o")); otherStart = !check("run-a", token);
                writeAuthorization("run-a", token, self.Id, selfStart); heldAgain = check("run-a", token);
                // While the scenario holds the authorization open, the launcher cannot delete it (no revocation mid-window); once
                // released it can.
                MethodInfo open = K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost").GetMethod("OpenGuardedAuthorization", F);
                using (IDisposable heldAuthorization = (IDisposable)open.Invoke(null, new object[] { evidence, "run-a", token }))
                {
                    deleteRefused = false;
                    try { System.IO.File.Delete(authPath); } catch (System.IO.IOException) { deleteRefused = true; } catch (UnauthorizedAccessException) { deleteRefused = true; }
                    heldOpen = heldAuthorization != null;
                }
                System.IO.File.Delete(authPath); deletedAfter = !System.IO.File.Exists(authPath);
                // The launch phase: held by the launcher with write access (detected), released (not held), absent (not held).
                MethodInfo phase = K("KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost").GetMethod("LaunchPhaseHeld", F);
                string livePath = System.IO.Path.Combine(state, "cavalier-publication-live.lock");
                phaseAbsent = !(bool)phase.Invoke(null, new object[] { evidence });
                using (System.IO.FileStream launchPhase = new System.IO.FileStream(livePath, System.IO.FileMode.OpenOrCreate, System.IO.FileAccess.ReadWrite, System.IO.FileShare.Read))
                    phaseHeld = (bool)phase.Invoke(null, new object[] { evidence });
                phaseReleased = !(bool)phase.Invoke(null, new object[] { evidence });
            }
            Check(noLock && unheld && held && wrongToken && wrongRun && restored && saveBacked && attempted && otherLive && heldAgain && noAuthorization && otherAuthorization && deadLauncher && otherStart && heldOpen && deleteRefused && deletedAfter && phaseAbsent && phaseHeld && phaseReleased,
                "lab-only publication: the live-transaction check holds only for an exclusively held lock, this run's own prepared no-save state and the launcher's own authorization (this run, this token, a running launcher with its start time); a closed historical run does not block it; while held open the authorization cannot be deleted (no revocation mid-window); the launch phase counts only while the launcher holds its live file");
        }
        finally { try { System.IO.Directory.Delete(lab, true); } catch { } }
    }

    // ---- Round 24: the publication's write guard is asked after every check, immediately before the write; false refuses it
    // and leaves the list unchanged; a refusal for drift never reaches it.
    static void PublicationWriteGuard()
    {
        object service = NewService(false); Natives n = NativeLibrary();
        InvokeOn(service, "TryRegister", n.ById, n.All, Host(), n.Animal, BondInputs(n));
        MethodInfo method = service.GetType().GetMethods(F).Single(m => m.Name == "PublishPrivately" && m.GetParameters().Length == 5);
        BlueprintCharacterClass[] classes = { n.Fighter }; int asked = 0;
        Func<BlueprintCharacterClass[]> read = () => classes; Action<BlueprintCharacterClass[]> write = v => classes = v;
        object[] refused = { read, write, read, null, (Func<bool>)(() => { asked++; return false; }) };
        bool refusedResult = (bool)method.Invoke(service, refused);
        bool unchanged = classes.Length == 1 && !(bool)Get(service, "PrivatelyPublished");
        object[] allowed = { read, write, read, null, (Func<bool>)(() => { asked++; return true; }) };
        bool allowedResult = (bool)method.Invoke(service, allowed);
        bool appended = classes.Length == 2 && (bool)Get(service, "PrivatelyPublished");
        Withdraw(service);
        // The guard is asked after the service's own read of the list: an authorization revoked during that read refuses the write
        // (the writer is never called).
        bool revoked = false; int writes = 0;
        Func<BlueprintCharacterClass[]> revokingRead = () => { revoked = true; return classes; };
        Action<BlueprintCharacterClass[]> countingWrite = v => { writes++; classes = v; };
        object[] late = { revokingRead, countingWrite, revokingRead, null, (Func<bool>)(() => !revoked) };
        bool lateResult = (bool)method.Invoke(service, late);
        Check(!refusedResult && unchanged && ((string)refused[3]).Contains("write guard") && allowedResult && appended && asked == 2 && !lateResult && writes == 0 && classes.Length == 1,
            "lab-only publication: the write guard is asked once per publication after the service's checks and its read of the list, immediately before the write; refusing it (also when revoked during that read) leaves the class list unwritten");
    }

    static object Recorder(bool throwOnInfo = false)
    {
        Type logger = K("KingmakerMountedCombat.Logging.IModLogger");
        return new LoggerProxy(logger, throwOnInfo).GetTransparentProxy();
    }

    static readonly List<string> logged = new List<string>();
    sealed class LoggerProxy : System.Runtime.Remoting.Proxies.RealProxy
    {
        readonly bool throwOnInfo;
        public LoggerProxy(Type type, bool throwOnInfo) : base(type) { this.throwOnInfo = throwOnInfo; }
        public override System.Runtime.Remoting.Messaging.IMessage Invoke(System.Runtime.Remoting.Messaging.IMessage message)
        {
            System.Runtime.Remoting.Messaging.IMethodCallMessage call = (System.Runtime.Remoting.Messaging.IMethodCallMessage)message;
            string line = call.MethodName + ": " + string.Join(" ", call.InArgs.Select(x => x == null ? "" : x.ToString()).ToArray());
            logged.Add(line); Console.WriteLine("LOG " + line);
            if (throwOnInfo && call.MethodName == "Info") { loggerThrew = true; return new System.Runtime.Remoting.Messaging.ReturnMessage(new InvalidOperationException("injected report fault"), call); }
            return new System.Runtime.Remoting.Messaging.ReturnMessage(null, null, 0, call.LogicalCallContext, call);
        }
    }
}

// Pin the private combat receipts across the storage change. This uses the actual
// serializer settings and includes null suppression, ordering and populated values.
public static class CavalierReceiptProbe
{
    private static object Sample(Type type, int index)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type == typeof(bool)) return true;
        if (type == typeof(string)) return "sample-" + index.ToString(CultureInfo.InvariantCulture);
        if (type == typeof(int)) return index;
        if (type == typeof(float)) return index + 0.25f;
        if (type == typeof(double)) return index + 0.125;
        if (type == typeof(long)) return (long)int.MaxValue + index;
        if (type == typeof(JObject)) return new JObject(new JProperty("id", index));
        if (type.IsArray || type.IsGenericType)
        {
            var element = type.IsArray ? type.GetElementType() : type.GetGenericArguments().Single();
            var array = Array.CreateInstance(element, 1);
            array.SetValue(Sample(element, index), 0);
            return array;
        }
        if (!type.IsNestedPrivate) throw new InvalidOperationException(type.FullName);
        return Activator.CreateInstance(type, true);
    }

    public static string Fingerprint(Assembly assembly, string kind = "Combat")
    {
        var engine = assembly.GetType("KingmakerMountedCombat.Diagnostics.Runtime" + kind + "ScenarioEngine", true);
        var settings = (JsonSerializerSettings)engine.GetField("EvidenceJsonSettings",
            BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        var text = new StringBuilder();
        int records = 0, members = 0;
        foreach (var t in engine.GetNestedTypes(BindingFlags.NonPublic)
            .Where(t => t.IsNestedPrivate && (t.Name.EndsWith("Evidence", StringComparison.Ordinal) ||
                t.Name == kind + "EvidenceRecord")).OrderBy(t => t.Name, StringComparer.Ordinal))
        {
            var c = (JsonObjectContract)settings.ContractResolver.ResolveContract(t);
            var value = Activator.CreateInstance(t, true);
            records++;
            text.Append(t.Name).Append('\n').Append(JsonConvert.SerializeObject(value, settings)).Append('\n');
            foreach (var member in c.Properties)
            {
                if (!member.Readable || !member.Writable || member.Ignored)
                    throw new InvalidOperationException("Changed JSON contract for " + member.PropertyName);
                text.Append(member.UnderlyingName).Append(' ').Append(member.PropertyName).Append(' ')
                    .Append(member.PropertyType.ToString()).Append('\n');
                member.ValueProvider.SetValue(value, Sample(member.PropertyType, ++members));
            }
            text.Append(JsonConvert.SerializeObject(value, settings)).Append('\n');
        }
        using (var sha = SHA256.Create())
        {
            var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text.ToString()));
            return records + "/" + members + "/" + BitConverter.ToString(hash).Replace("-", "");
        }
    }
}
