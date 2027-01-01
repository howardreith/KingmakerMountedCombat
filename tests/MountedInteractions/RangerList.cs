using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.UnitLogic.FactLogic;
using UnityEngine;

// The Ranger's companion list and the animals that Mounted Combat builds from, changed by another mod before it registers: the mod's own
// registration runs from its first line to its last, and its own switch turns it off and on again. What a change costs, and no more.
static class RangerList
{
    private const string HorseId = "7db7c50677e39f09feef56f3831fc723", DogId = "5c8e2b9a417f4d63a1d07e3bf26c9184";
    private static GameWorld world;
    private static BlueprintFeatureSelection ranger, druid;
    // Every blueprint and every list as the other mods left them.
    private static BlueprintScriptableObject[] everything;
    private static Dictionary<BlueprintFeatureSelection, BlueprintFeature[]> lists;

    private static object Animals => world.Service("horseCompanion");
    private static string State => Animals.Get("State").ToString();
    private static BlueprintFeature Horse => world.Find<BlueprintFeature>(HorseId);
    private static BlueprintFeature Dog => world.Find<BlueprintFeature>(DogId);
    private static List<BlueprintScriptableObject> All => ResourcesLibrary.LibraryObject.GetAllBlueprints();

    private static void Check(bool condition, string what) { if (!condition) throw new CheckFailed(what + " [" + State + "; " + (Animals.Get("Failure") ?? "no failure") + "]"); }

    private static bool Same(BlueprintFeature[] left, IEnumerable<BlueprintFeature> right) =>
        left != null && left.Length == right.Count() && !left.Where((item, at) => !ReferenceEquals(item, right.ElementAt(at))).Any();

    // The game's blueprints, another mod's change, then the mod's own registration.
    private static void Register(Action change)
    {
        world = new GameWorld(Table.ModPath);
        Stock.Ship(world);
        ranger = world.Find<BlueprintFeatureSelection>("ee63330662126374e8785cc901941ac7");
        druid = world.Shipped<BlueprintFeatureSelection>("druid-companions", "AnimalCompanionSelectionDruid", made => made.AllFeatures = (BlueprintFeature[])ranger.AllFeatures.Clone());
        change();
        everything = All.ToArray();
        lists = All.OfType<BlueprintFeatureSelection>().ToDictionary(list => list, list => (BlueprintFeature[])list.AllFeatures?.Clone());
        Animals.Call("Update");
    }

    private static BlueprintFeature Companion(string id, bool shipped = true)
    {
        var pet = ScriptableObject.CreateInstance<AddPet>();
        pet.Pet = shipped ? world.Shipped<BlueprintUnit>(id + "-unit", id) : ScriptableObject.CreateInstance<BlueprintUnit>();
        var feature = shipped ? world.Shipped<BlueprintFeature>(id, id) : ScriptableObject.CreateInstance<BlueprintFeature>();
        feature.AssetGuid = id;
        feature.ComponentsArray = new BlueprintComponent[] { pet };
        return feature;
    }

    // An error the mod has to report: once, and it is no fault of the scenario.
    private static void Reported(string text, int times = 1)
    {
        var found = ErrorLog.Errors.Where(error => error.Contains(text)).ToArray();
        Check(found.Length == times, "'" + text + "' is reported " + found.Length + " time(s), not " + times);
        foreach (var error in found) { Runner.Trace("reported: " + error.Split('\n')[0]); ErrorLog.Errors.Remove(error); }
    }

    private static void Untouched(string when)
    {
        foreach (var list in lists)
            Check(list.Value == null ? list.Key.AllFeatures == null : Same(list.Key.AllFeatures, list.Value), when + ": " + list.Key.name + " holds what it held before the mod registered");
    }

    private static readonly Dictionary<string, Func<BlueprintFeature[], BlueprintFeature[]>> Changes = new Dictionary<string, Func<BlueprintFeature[], BlueprintFeature[]>>
    {
        { "the game's twelve", found => found },
        { "Call of the Wild's seven", found => new[] { 0, 4, 5, 6, 7, 9, 11 }.Select(at => found[at]).ToArray() },
        { "Sir Maximus behind the twelve", found => found.Concat(new[] { Companion("85e2ff1ed2c64084863a39eadc9baf2c") }).ToArray() },
        { "two options have changed places", found => new[] { found[0], found[2], found[1] }.Concat(found.Skip(3)).ToArray() },
        { "one option gone", found => found.Where((item, at) => at != 3).ToArray() },
        { "a companion before the others", found => new[] { Companion("another-companion") }.Concat(found).ToArray() },
        { "one option twice", found => found.Concat(new[] { found[5] }).ToArray() },
        { "no option at all", found => new BlueprintFeature[0] },
        { "Power Attack and Dodge among them", found => found.Concat(new[] { world.Find<BlueprintFeature>("power-attack"), world.Find<BlueprintFeature>("dodge") }).ToArray() },
    };

    [Scenario("Another mod changed the Ranger's companions: the list is kept as found, the Horse and the Riding Dog stand behind it, everything else registers, and the switch takes both out and puts them back",
        "the game's twelve", "Call of the Wild's seven", "Sir Maximus behind the twelve", "two options have changed places", "one option gone", "a companion before the others", "one option twice",
        "no option at all", "Power Attack and Dodge among them")]
    private static void Kept(string change)
    {
        Register(() => ranger.AllFeatures = Changes[change](ranger.AllFeatures));
        var known = change.Contains("twelve") || change.Contains("seven");
        Check(ErrorLog.Lines.Count(line => line.Contains("is not one that Mounted Combat knows")) == (known ? 0 : 1), "the log names a strange list once, and no known one");
        for (var turn = 1; turn <= 2; turn++)
        {
            // The Horse, the Riding Dog, the Divine Mounts and the three feats in their seven lists.
            Stock.Registered(world);
            Check(Same(ranger.AllFeatures, lists[ranger].Concat(new[] { Horse, Dog })), "the Ranger's list: what was there, then the two");
            Check(Same(druid.AllFeatures, lists[druid].Concat(new[] { Dog })), "the Druid's list: what was there, then the Riding Dog");
            Check(world.Switch(false), "the mod switches off");
            Untouched("switched off");
            Check(world.Switch(true), "the mod switches on again");
        }
    }

    [Scenario("Nothing can be added to the Ranger's companions: that list is left alone, and only the Ranger goes without the two; the rest registers and is switched off and on",
        "no list", "an empty place", "an option with the Horse's id", "an option with the id of the Riding Dog's growth", "an option with Mounted Combat's id", "an option with a Divine Mount's id")]
    private static void LeftAlone(string change)
    {
        BlueprintFeature[] found = null;
        Register(() =>
        {
            // The other mod's object stands in the list alone, not in the game's library: see Taken for that.
            var id = change.EndsWith("Horse's id") ? HorseId : change.EndsWith("growth") ? "e31d6f08a95c47b2b8c4f27a6d10e5c7" : change.EndsWith("Combat's id") ? "a7d2e94c6f1b4830b5c9e28d17f3a604" : "d97c20e5a84b4f16b3e87a1604cd2f95";
            found = change == "no list" ? null : ranger.AllFeatures.Concat(new[] { change == "an empty place" ? null : Companion(id, false) }).ToArray();
            ranger.AllFeatures = found;
        });
        Reported("Rangers are not offered the Horse and the Riding Dog");
        for (var turn = 1; turn <= 2; turn++)
        {
            Stock.Registered(world);
            Check(ReferenceEquals(ranger.AllFeatures, found) && (found == null || Same(found, lists[ranger])), "the Ranger's list is the very one that was there");
            Check(Same(druid.AllFeatures, lists[druid].Concat(new[] { Dog })), "a Druid is offered the Riding Dog");
            Check(world.Switch(false), "the mod switches off");
            Untouched("switched off");
            Check(ReferenceEquals(ranger.AllFeatures, found), "the Ranger's list is still the very one that was there");
            Check(world.Switch(true), "the mod switches on again");
        }
    }

    [Scenario("The Ranger had no usable list, and another mod then copies one in: with an animal of Mounted Combat in it the mod stays on and writes nothing, without one it switches off",
        "the Druid's options", "the Druid's own list", "the Horse alone", "options without an animal of Mounted Combat", "the Druid's options into a list with an empty place")]
    private static void CopiedLater(string copy)
    {
        Register(() => ranger.AllFeatures = copy.EndsWith("place") ? new BlueprintFeature[] { null } : null);
        Reported("Rangers are not offered the Horse and the Riding Dog");
        Stock.Registered(world);
        var later = copy == "the Druid's own list" ? druid.AllFeatures : copy == "the Horse alone" ? new[] { Horse } :
            copy.StartsWith("options without") ? lists[druid].ToArray() : druid.AllFeatures.ToArray();
        ranger.AllFeatures = later;
        var was = later.ToArray();
        if (!copy.StartsWith("options without"))
        {
            for (var turn = 1; turn <= 2; turn++)
            {
                Check(!world.Switch(false), "the mod does not switch off while a Ranger can choose its animal");
                Reported("The Ranger companion list");
                Reported("could not disable without overwriting");
                Check(ReferenceEquals(ranger.AllFeatures, later) && Same(later, was), "the other mod's list is not written");
                Stock.Registered(world);
                Check(Same(druid.AllFeatures, lists[druid].Concat(new[] { Dog })), "all the rest is still on");
            }
            Check(world.Switch(true), "it stays on");
            // The other mod takes the animal out again.
            ranger.AllFeatures = later = lists[druid].ToArray();
        }
        Check(world.Switch(false), "the mod switches off");
        Check(ReferenceEquals(ranger.AllFeatures, later) && Same(later, lists[druid]), "the other mod's list stays");
        Check(Same(druid.AllFeatures, lists[druid]), "the Druid's list is the one that was there");
    }

    // An id of Mounted Combat's that another mod's registered blueprint holds already.
    private static readonly Dictionary<string, string> Ids = new Dictionary<string, string>
    {
        { "the Horse's animal", "4016c7db400ab721ff125aef9e65e202" }, { "the Horse's option", HorseId }, { "the Horse's growth", "98e651899e6278d938de77af1d69bd32" }, { "the Horse's portrait", "6874a165bf8bda3531ee4e2abc10c899" },
        { "the Riding Dog's animal", "b7a14f25d3c94e0d8e6f1a2c5d90e431" }, { "the Riding Dog's option", DogId }, { "the Riding Dog's growth", "e31d6f08a95c47b2b8c4f27a6d10e5c7" }, { "the Riding Dog's size", "92fb07c3d6e14a58bd23c8e1f47a0d69" },
        { "the feat Mounted Combat", "a7d2e94c6f1b4830b5c9e28d17f3a604" },
    };

    [Scenario("Another mod registered a blueprint under an id of Mounted Combat's: the Horse's stops every companion, the Riding Dog's only the Riding Dog, the feat's only the feats",
        "the Horse's animal", "the Horse's option", "the Horse's growth", "the Horse's portrait", "the Riding Dog's animal", "the Riding Dog's option", "the Riding Dog's growth", "the Riding Dog's size", "the feat Mounted Combat")]
    private static void Taken(string id)
    {
        BlueprintScriptableObject foreign = null;
        Register(() => foreign = world.Shipped<BlueprintFeature>(Ids[id], "AnotherModsBlueprint"));
        if (id.StartsWith("the Horse")) { Nothing("Reserved KMC blueprint GUID collision: " + Ids[id]); return; }
        var dog = !id.StartsWith("the Riding Dog");
        Reported("Reserved KMC blueprint GUID collision: " + Ids[id]);
        Check(State == "Registered" && Horse != null && Animals.Get("ridingDogFailure") == null == dog && Animals.Get("mountedCombatFailure") == null == !dog, "the Horse is registered, and only the one part failed");
        Check(ReferenceEquals(world.Find<BlueprintScriptableObject>(Ids[id]), foreign), "the other mod keeps its blueprint");
        for (var turn = 1; turn <= 2; turn++)
        {
            Check(Same(ranger.AllFeatures, lists[ranger].Concat(dog ? new[] { Horse, Dog } : new[] { Horse })) && Same(druid.AllFeatures, lists[druid].Concat(dog ? new[] { Dog } : new BlueprintFeature[0])),
                "the companions that registered are offered, and no other");
            foreach (var feats in Stock.FeatLists.Keys.Select(world.Find<BlueprintFeatureSelection>))
                Check(feats.AllFeatures.Length == lists[feats].Length + (dog ? 0 : 3), feats.name + (dog ? " has no feat of the mod" : " has the three feats"));
            Check(world.Switch(false), "the mod switches off");
            Untouched("switched off");
            Check(world.Switch(true), "the mod switches on again");
        }
    }

    // No companion, no feat, no Divine Mount: the library and every list are as they were.
    private static void Nothing(string reason)
    {
        Check(State == "Faulted" && ((string)Animals.Get("Failure")).Contains(reason), "the companions are refused because: " + reason);
        Reported(reason);
        Check(All.Count == everything.Length && !All.Where((item, at) => !ReferenceEquals(item, everything[at])).Any(), "the list of all blueprints is as it was");
        Check(everything.All(item => ReferenceEquals(world.Find<BlueprintScriptableObject>(item.AssetGuid), item)), "every blueprint is found under its id as before");
        Untouched("nothing is offered");
    }

    private static readonly Dictionary<string, Action<BlueprintUnit>> Damages = new Dictionary<string, Action<BlueprintUnit>>
    {
        { "no class levels", unit => unit.ComponentsArray = unit.ComponentsArray.Where(part => !(part is AddClassLevels)).ToArray() },
        { "no class", unit => unit.GetComponent<AddClassLevels>().CharacterClass = null },
        { "another class", unit => unit.GetComponent<AddClassLevels>().CharacterClass = world.Shipped<BlueprintCharacterClass>("another-class", "AnotherClass") },
        { "a level of its own", unit => unit.GetComponent<AddClassLevels>().Levels = 1 },
        { "no dying condition", unit => unit.ComponentsArray = unit.ComponentsArray.Where(part => !(part is AllowDyingCondition)).ToArray() },
        { "not in the library", unit => { All.Remove(unit); ResourcesLibrary.LibraryObject.BlueprintsByAssetId.Remove(unit.AssetGuid); } },
    };

    [Scenario("One of the game's two animals that the Horse and the Riding Dog are built from is damaged: none of the mod's companions, feats and Divine Mounts is left, and every list is as it was",
        "the Mammoth: no class levels", "the Mammoth: no class", "the Mammoth: another class", "the Mammoth: a level of its own", "the Mammoth: no dying condition", "the Mammoth: not in the library",
        "the Dog: no class levels", "the Dog: no class", "the Dog: another class", "the Dog: a level of its own", "the Dog: no dying condition", "the Dog: not in the library")]
    private static void Damaged(string damage)
    {
        var mammoth = damage.StartsWith("the Mammoth");
        Register(() => Damages[damage.Substring(damage.IndexOf(": ") + 2)](world.Find<BlueprintUnit>(mammoth ? "e7aa96d15a45238438ae4cfb476f6bb9" : "918939943bf32ba4a95470ea696c2ba5")));
        Nothing(damage.EndsWith("dying condition") ? "dying-condition component contract changed" : damage == "the Mammoth: not in the library" ? "Required blueprint e7aa96d15a45238438ae4cfb476f6bb9 is missing" :
            damage == "the Mammoth: no class levels" || damage == "the Mammoth: no class" ? "stock Mammoth companion has no usable AddClassLevels" : "zero-level AddPet bootstrap contract changed");
    }
}
