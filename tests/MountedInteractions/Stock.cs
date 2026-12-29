using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Enums;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.Utility;
using UnityEngine;

// Stand-ins for the shipped blueprints the mod's own registration reads: empty ones, with the game's ids where the mod looks by id
// and with made-up ids where it looks by name (the seven feat lists, the animal class, two feats, one bite, the filling). With them the mod
// registers its Horse, its Riding Dog, the Divine Mount and its three feats by itself, and publishes them to the seven feat lists
// it finds in the game. The lists have about the game's length; what stands in them beside the two feats the mod looks for does
// not matter to it. Not here: what the Cavalier class needs. That service waits, as it does before the game's root is loaded.
static class Stock
{
    private static readonly string[] RangerOptions =
    {
        "472091361cf118049a2b4339c4ea836a", "f6f1cdcc404f10c4493dc1e51208fd6f", "afb817d80b843cc4fa7b12289e6ebe3d", "f9ef7717531f5914a9b6ecacfad63f46",
        "f894e003d31461f48a02f5caec4e3359", "e992949eba096644784592dc7f51a5c7", "aa92fea676be33d4dafd176d699d7996", "2ee2ba60850dd064e8b98bf5c2c946ba",
        "6adc3aab7cde56b40aa189a797254271", "ece6bde3dfc76ba4791376428e70621a", "126712ef923ab204983d6f107629c895", "67a9dc42b15d0954ca4689b13e8dedea"
    };

    public static readonly Dictionary<string, int> FeatLists = new Dictionary<string, int>
    {
        { "BasicFeatSelection", 120 }, { "FighterFeatSelection", 80 }, { "WarDomainGreaterFeatSelection", 80 }, { "EldritchKnightFeatSelection", 80 },
        { "MagusFeatSelection", 80 }, { "CombatTrick", 80 }, { "BloodlineElementalFeatSelection", 10 }
    };

    // Before the first unit: afterwards the mod's animals are registered, and a unit made with such an id is one of them.
    public static void Register(GameWorld world)
    {
        Ship(world);
        world.Service("horseCompanion").Call("Update");
        Registered(world);
    }

    // What the game ships. The mod registers its own in its next update.
    public static void Ship(GameWorld world)
    {
        Func<string, string, BlueprintFeature> feature = (id, name) => world.Shipped<BlueprintFeature>(id, name, made => made.Groups = new FeatureGroup[0]);
        var animalClass = world.Shipped<BlueprintCharacterClass>("animal-class", "AnimalCompanionClass");
        Func<string, string, Size, BlueprintUnit> animal = (id, name, size) => world.Shipped<BlueprintUnit>(id, name, made =>
        {
            made.Faction = world.PlayerFaction;
            made.Size = size;
            made.Speed = new Feet(50);
            var levels = ScriptableObject.CreateInstance<AddClassLevels>();
            levels.CharacterClass = animalClass;
            made.ComponentsArray = new BlueprintComponent[] { levels, ScriptableObject.CreateInstance<AllowDyingCondition>() };
        });
        animal("9e9e75c484e68734487e609714565202", "CR1_HorseRiding", Size.Large);
        animal("e7aa96d15a45238438ae4cfb476f6bb9", "AnimalCompanionUnitMammoth", Size.Large);
        var dog = animal("918939943bf32ba4a95470ea696c2ba5", "AnimalCompanionUnitDog", Size.Small);
        feature("6a23d16a4476af644af89d91f9f96790", "AnimalCompanionUpgradeMammoth");
        feature("1670990255e4fe948a863bafd5dbda5d", "AnimalCompanionRank").Ranks = 20;
        var options = RangerOptions.Select(id => feature(id, "AnimalCompanionFeature " + id)).ToArray();
        options[0].name = "AnimalCompanionEmptyCompanion";
        options[4].name = "AnimalCompanionFeatureDog";
        options[8].name = "AnimalCompanionFeatureMammoth";
        var pet = ScriptableObject.CreateInstance<AddPet>();
        pet.Pet = dog;
        options[4].ComponentsArray = new BlueprintComponent[] { pet };
        world.Shipped<BlueprintFeatureSelection>("ee63330662126374e8785cc901941ac7", "AnimalCompanionSelectionRanger", made => made.AllFeatures = options);

        var club = world.Club();
        foreach (var limb in new[] { new[] { "b0e472a49ff2a294f93faa3ab757a4a5", "Hoof1d4" }, new[] { "bite", "Bite1d4" } })
            world.Shipped<BlueprintItemWeapon>(limb[0], limb[1], made => made.Set("m_Type", club).Set("m_VisualParameters", new WeaponVisualParameters()));

        Action<BlueprintFeature> combat = made => { made.Groups = new[] { FeatureGroup.Feat, FeatureGroup.CombatFeat }; made.Ranks = 1; made.IsClassFeature = true; };
        var powerAttack = world.Shipped("power-attack", "PowerAttackFeature", combat);
        var dodge = world.Shipped("dodge", "Dodge", combat);
        world.Shipped("ac57069b6bf8c904086171683992a92a", "ShieldFocus", combat);
        world.Shipped("afd05ca5363036c44817c071189b67e1", "ShieldFocusGreater", combat);
        var others = Enumerable.Range(0, FeatLists.Values.Max()).Select(index => world.Shipped("feat-" + index, "Feat" + index, combat)).ToArray();
        foreach (var list in FeatLists)
            world.Shipped<BlueprintFeatureSelection>(list.Key, list.Key, made => made.AllFeatures = others.Take(list.Value - 2).Concat(new[] { powerAttack, dodge }).ToArray());

        // The Paladin's bond, for the Divine Mount.
        world.Shipped<BlueprintCharacterClass>("bfa11238e7ae3544bbeb4d0b92e897ec", "PaladinClass");
        var bond = feature("1c7cdc1605554954f838d85bbdd22d90", "WeaponBondFeature");
        foreach (var id in new[] { "c8db0772b7059ec4eabe55b7e0e79824", "d2f45a2034d4f7643ba1a450bc5c4c06", "6d73f49b602e29a43a6faa2ea1e4a425",
            "f17c3ba33bb44d44782cb3851d823011", "b936ee90c070edb46bd76025dc1c5936", "5a64de5435667da4eae2e4c95ec87917" }) feature(id, "WeaponBondUpgrade " + id);
        world.Shipped<BlueprintProgression>("fd325cbba872e5f40b618970678db002", "PaladinProgression", made =>
        {
            var five = new LevelEntry { Level = 5 };
            five.Features.Add(bond);
            made.LevelEntries = new[] { five };
        });
        world.Shipped<BlueprintFeatureSelection>("b705c5184a96a84428eeb35ae2517a14", "HuntersBondSelection", made => made.AllFeatures = new BlueprintFeature[0]);

        world.Speak();
    }

    public static void Registered(GameWorld world)
    {
        var animals = world.Service("horseCompanion");
        if (animals.Get("State").ToString() != "Registered") throw new InvalidOperationException("The mod did not register its animals: " + animals.Get("Failure"));
        foreach (var part in new[] { "ridingDogFailure", "mountedCombatFailure", "mountedArcheryFailure", "mountedShieldFailure", "divineMountFailure" })
            if (animals.Get(part) is string failure) throw new InvalidOperationException(part + ": " + failure);
        if (Unhealthy(world) is string missing) throw new InvalidOperationException("registered, but " + missing);
    }

    // What Register promised, asked again whenever something is measured: everything is published in every list, nothing withdrawn.
    public static string Unhealthy(GameWorld world)
    {
        var animals = world.Service("horseCompanion");
        if (animals.Get("State").ToString() != "Registered") return "the animals are " + animals.Get("State");
        foreach (var id in new[] { "4016c7db400ab721ff125aef9e65e202", "7db7c50677e39f09feef56f3831fc723", "5c8e2b9a417f4d63a1d07e3bf26c9184", "d97c20e5a84b4f16b3e87a1604cd2f95", "47ea1f96b0c24d38a6f5d2c83e917b04" })
            if (world.Find<BlueprintScriptableObject>(id) == null) return "the Horse, the Riding Dog or a Divine Mount is not in the library: " + id;
        foreach (var unit in new Dictionary<string, string> { { "horseUnit", "4016c7db400ab721ff125aef9e65e202" }, { "ridingDogUnit", "b7a14f25d3c94e0d8e6f1a2c5d90e431" } })
            if (animals.Get(unit.Key) == null || !ReferenceEquals(animals.Get(unit.Key), world.Find<BlueprintUnit>(unit.Value))) return unit.Key + " is not the one in the library";
        // The one part of an ordinary game that is missing here: every number of this fixture is one without the Cavalier class.
        if (world.Service("cavalierClass").Get("State").ToString() != "Pending") return "the Cavalier class is no longer missing: say so where the numbers are reported";
        var feats = new[] { "mountedCombatFeature", "mountedArcheryFeature", "mountedShieldFeature" }.Select(name => (BlueprintFeature)animals.Get(name)).ToArray();
        foreach (var list in FeatLists.Keys)
        {
            var offered = world.Find<BlueprintFeatureSelection>(list).AllFeatures;
            if (offered.Length != FeatLists[list] + 3 || feats.Any(feat => feat == null || offered.Count(entry => ReferenceEquals(entry, feat)) != 1)) return list + " does not offer the three feats";
        }
        var publication = animals.Get("mountedCombatPublication");
        return (bool)publication.Get("published") && !(bool)publication.Get("MountedArcheryWithdrawn") && !(bool)publication.Get("MountedShieldWithdrawn") ? null : "a feat is withdrawn";
    }
}
