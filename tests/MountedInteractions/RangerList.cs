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
    private static BlueprintFeature[] features;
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
        // The Ranger's other list, which the game does not offer from: nobody is asked to write it.
        ranger.Features = features = new[] { ranger.AllFeatures[0], ranger.AllFeatures[5] };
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

    // What the log says of the Ranger's list, or keeps to itself when nothing was put there.
    private static void Told(bool added) => Check(ErrorLog.Lines.Count(line => line.Contains("exact Ranger append")) == (added ? 1 : 0) && ErrorLog.Lines.Count(line => line.Contains("Riding Dog selections: Ranger + ")) == (added ? 1 : 0) &&
        ErrorLog.Lines.Count(line => line.Contains("Registered the original KMC horse companion blueprint trio")) == 1, "the log names the Ranger among those who are offered the two" + (added ? "" : ", though he is not"));

    // An error the mod has to report: once, and it is no fault of the scenario.
    private static void Reported(string text, int times = 1)
    {
        var found = ErrorLog.Errors.Where(error => error.Contains(text)).ToArray();
        Check(found.Length == times, "'" + text + "' is reported " + found.Length + " time(s), not " + times);
        foreach (var error in found) { Runner.Trace("reported: " + error.Split('\n')[0]); ErrorLog.Errors.Remove(error); }
    }

    private static void OtherList(string when) => Check(ReferenceEquals(ranger.Features, features) && Same(features, new[] { lists[druid][0], lists[druid][5] }), when + ": the Ranger's list Features is the very one that was there");

    private static List<BlueprintFeatureBase> Bond => world.Find<BlueprintProgression>("fd325cbba872e5f40b618970678db002").LevelEntries.Single().Features;

    // The Paladin's choice at level 5: the weapon bond, or that and the Divine Mounts that there are.
    private static void DivineBond(bool on, bool dog, string when)
    {
        var weapon = world.Find<BlueprintFeature>("1c7cdc1605554954f838d85bbdd22d90");
        var choice = Bond.Single() as BlueprintFeatureSelection;
        if (!on) { Check(ReferenceEquals(Bond.Single(), weapon), when + ": the Paladin has the weapon bond alone at level 5"); return; }
        Check(choice != null && ReferenceEquals(choice, world.Find<BlueprintFeatureSelection>("6e0f3b7ac1d94f2e8a51c7d0294be163")) && choice.AllFeatures.Count(item => ReferenceEquals(item, weapon)) == 1,
            when + ": the Paladin chooses at level 5, and the weapon bond is one choice");
        var mounts = world.Find<BlueprintFeatureSelection>("b14c9d27e6a3480fa97e03d5c18f6a42");
        var horse = world.Find<BlueprintFeature>("d97c20e5a84b4f16b3e87a1604cd2f95");
        var pup = world.Find<BlueprintFeature>("47ea1f96b0c24d38a6f5d2c83e917b04");
        var none = lists[druid][0];
        Check(horse != null && mounts != null && Same(mounts.AllFeatures, dog ? new[] { none, horse, pup } : new[] { none, horse }) && (dog || pup == null), when + ": the Divine Mounts are the Horse" + (dog ? " and the Riding Dog" : " alone"));
    }

    private static void Untouched(string when)
    {
        OtherList(when);
        DivineBond(false, false, when);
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
        { "the Paladin's weapon bond among them", found => found.Concat(new[] { world.Find<BlueprintFeature>("1c7cdc1605554954f838d85bbdd22d90") }).ToArray() },
        { "Power Attack and Dodge among them", found => found.Concat(new[] { world.Find<BlueprintFeature>("power-attack"), world.Find<BlueprintFeature>("dodge") }).ToArray() },
    };

    [Scenario("Another mod changed the Ranger's companions: the list is kept as found, the Horse and the Riding Dog stand behind it, everything else registers, and the switch takes both out and puts them back",
        "the game's twelve", "Call of the Wild's seven", "Sir Maximus behind the twelve", "two options have changed places", "one option gone", "a companion before the others", "one option twice",
        "no option at all", "the Paladin's weapon bond among them", "Power Attack and Dodge among them")]
    private static void Kept(string change)
    {
        Register(() => ranger.AllFeatures = Changes[change](ranger.AllFeatures));
        var known = change.Contains("twelve") || change.Contains("seven");
        Check(ErrorLog.Lines.Count(line => line.Contains("is not one that Mounted Combat knows")) == (known ? 0 : 1), "the log names a strange list once, and no known one");
        Told(true);
        for (var turn = 1; turn <= 2; turn++)
        {
            // The Horse, the Riding Dog, the Divine Mounts and the three feats in their seven lists.
            Stock.Registered(world);
            Check(Same(ranger.AllFeatures, lists[ranger].Concat(new[] { Horse, Dog })), "the Ranger's list: what was there, then the two");
            OtherList("switched on");
            DivineBond(true, true, "switched on");
            Check(Same(druid.AllFeatures, lists[druid].Concat(new[] { Dog })), "the Druid's list: what was there, then the Riding Dog");
            Check(world.Switch(false), "the mod switches off");
            Untouched("switched off");
            Check(world.Switch(true), "the mod switches on again");
        }
    }

    [Scenario("Nothing can be added to the Ranger's companions: that list is left alone, and only the Ranger goes without the two; the rest registers and is switched off and on",
        "no list", "an empty place", "an empty place, and the Paladin's weapon bond beside it", "an option with the Horse's id", "an option with the id of the Riding Dog's growth", "an option with Mounted Combat's id", "an option with a Divine Mount's id")]
    private static void LeftAlone(string change)
    {
        BlueprintFeature[] found = null;
        Register(() =>
        {
            // The other mod's object stands in the list alone, not in the game's library: see Taken for that.
            var id = change.EndsWith("Horse's id") ? HorseId : change.EndsWith("growth") ? "e31d6f08a95c47b2b8c4f27a6d10e5c7" : change.EndsWith("Combat's id") ? "a7d2e94c6f1b4830b5c9e28d17f3a604" : "d97c20e5a84b4f16b3e87a1604cd2f95";
            found = change == "no list" ? null : ranger.AllFeatures.Concat(new[] { change.StartsWith("an empty place") ? null : Companion(id, false) }).ToArray();
            if (change.EndsWith("beside it")) found = found.Concat(new[] { world.Find<BlueprintFeature>("1c7cdc1605554954f838d85bbdd22d90") }).ToArray();
            ranger.AllFeatures = found;
        });
        Reported("Rangers are not offered the Horse and the Riding Dog");
        Told(false);
        for (var turn = 1; turn <= 2; turn++)
        {
            Stock.Registered(world);
            Check(ReferenceEquals(ranger.AllFeatures, found) && (found == null || Same(found, lists[ranger])), "the Ranger's list is the very one that was there");
            Check(Same(druid.AllFeatures, lists[druid].Concat(new[] { Dog })), "a Druid is offered the Riding Dog");
            OtherList("switched on");
            DivineBond(true, true, "switched on");
            Check(world.Switch(false), "the mod switches off");
            Untouched("switched off");
            Check(ReferenceEquals(ranger.AllFeatures, found), "the Ranger's list is still the very one that was there");
            Check(world.Switch(true), "the mod switches on again");
        }
    }

    [Scenario("The Ranger had no usable list, and another mod then copies one in: with an animal of Mounted Combat in it the mod stays on and writes nothing, without one it switches off",
        "the Druid's options", "the Druid's own list", "the Horse alone", "the Cavalier's Horse", "the Cavalier's Riding Dog", "the Cavalier's choice of a mount", "options without an animal of Mounted Combat", "the Druid's options into a list with an empty place")]
    private static void CopiedLater(string copy)
    {
        Register(() => ranger.AllFeatures = copy.EndsWith("place") ? new BlueprintFeature[] { null } : null);
        Reported("Rangers are not offered the Horse and the Riding Dog");
        Stock.Registered(world);
        // The Cavalier's mounts, as his registration hands them over at its end.
        var mounts = new[] { Companion("2d4b0000000000000000000000000001", false), Companion("2d4b0000000000000000000000000002", false) };
        var choice = ScriptableObject.CreateInstance<BlueprintFeatureSelection>();
        choice.AssetGuid = "2d4b0000000000000000000000000003";
        choice.AllFeatures = mounts;
        Animals.Call("AttachCavalierBond", mounts, new[] { choice }, null, null, null);
        var later = copy.StartsWith("the Cavalier's") ? lists[druid].Concat(new[] { copy.EndsWith("Horse") ? mounts[0] : copy.EndsWith("Dog") ? mounts[1] : choice }).ToArray() : copy == "the Druid's own list" ? druid.AllFeatures : copy == "the Horse alone" ? new[] { Horse } :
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

    // Asked before anything is taken down, and nothing is: the pair stays mounted, the class is not withdrawn, every list stays as it is.
    [Scenario("The Ranger's list forbids that the mod goes away: while a rider is mounted, a switch-off and an unloading change nothing at all",
        "switched off: the Riding Dog copied into no list", "switched off: another companion behind the two", "unloaded: the Riding Dog copied into no list", "unloaded: another companion behind the two")]
    private static void Refused(string how)
    {
        var copied = how.EndsWith("no list");
        Register(() => { if (copied) ranger.AllFeatures = null; });
        if (copied) Reported("Rangers are not offered the Horse and the Riding Dog");
        var rider = world.Person("rider", 0, 0, true);
        world.Mount(rider, world.Animal("horse", 1, 0, "4016c7db400ab721ff125aef9e65e202", "Chest", "UpperTorso"));
        Check(world.Rides(rider), "the rider is mounted");
        ranger.AllFeatures = copied ? druid.AllFeatures.ToArray() : ranger.AllFeatures.Concat(new[] { Companion("another-companion") }).ToArray();
        var all = All.OfType<BlueprintFeatureSelection>().ToDictionary(list => list, list => list.AllFeatures);
        var cavalier = world.Service("cavalierClass");
        var withdrawals = cavalier.Get("WithdrawCalls");
        for (var turn = 1; turn <= 2; turn++)
        {
            Check(!(how.StartsWith("unloaded") ? world.Unload() : world.Switch(false)), "the mod does not go away");
            Reported(copied ? "The Ranger companion list offers" : "compare-before-restore rejected overwrite");
            if (!how.StartsWith("unloaded")) Reported("could not disable without overwriting");
            Check(world.Rides(rider), "the rider is still mounted");
            Check(Equals(cavalier.Get("WithdrawCalls"), withdrawals), "the Cavalier is not withdrawn");
            Check(all.All(list => ReferenceEquals(list.Key.AllFeatures, list.Value)), "no list is written");
            Stock.Registered(world);
            DivineBond(true, true, "refused");
        }
        world.Dismount(rider);
        Check(world.Switch(true), "it stays on");
    }

    // The game leaves no time for it: a registration and its rollback are one call. Should a list hold an animal of the mod's all the same, the
    // animal stays in the library, as after an unloading, and is not destroyed under that list.
    [Scenario("A registration is taken back while another mod's list holds the mod's animals: the list is not written, its animals stay whole, and nothing else offers them", "another companion behind the two", "the Riding Dog copied into no list")]
    private static void TakenBack(string how)
    {
        var copied = how.EndsWith("no list");
        Register(() => { if (copied) ranger.AllFeatures = null; });
        if (copied) Reported("Rangers are not offered the Horse and the Riding Dog");
        var later = ranger.AllFeatures = copied ? druid.AllFeatures.ToArray() : ranger.AllFeatures.Concat(new[] { Companion("another-companion") }).ToArray();
        var was = later.ToArray();
        BlueprintFeature horse = Horse, dog = Dog;
        Animals.Call("RollBackPartialRegistration", ResourcesLibrary.LibraryObject);
        Reported("stay in the library");
        Check(ReferenceEquals(ranger.AllFeatures, later) && Same(later, was), "the other mod's list is not written");
        Check(horse != null && dog != null && ReferenceEquals(Horse, horse) && ReferenceEquals(Dog, dog) && All.Contains(horse) && All.Contains(dog), "its animals are in the library still, and not destroyed");
        foreach (var list in lists.Where(list => !ReferenceEquals(list.Key, ranger))) Check(Same(list.Key.AllFeatures, list.Value), list.Key.name + " holds what it held before the mod registered");
        DivineBond(false, false, "taken back");
    }

    [Scenario("Another selection of the game's offers the weapon bond already: the Paladin's choice is left to that mod, and everything else registers")]
    private static void AnotherBond()
    {
        Register(() => world.Shipped<BlueprintFeatureSelection>("another-bond", "AnotherBond", made => made.AllFeatures = new[] { world.Find<BlueprintFeature>("1c7cdc1605554954f838d85bbdd22d90") }));
        Reported("Another selection already offers the weapon bond: AnotherBond");
        DivineBond(false, false, "another mod's choice");
        Check(Same(ranger.AllFeatures, lists[ranger].Concat(new[] { Horse, Dog })) && world.Find<BlueprintFeature>("d97c20e5a84b4f16b3e87a1604cd2f95") == null, "the Ranger has the two, and there is no Divine Mount");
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
            DivineBond(true, dog, "switched on");
            OtherList("switched on");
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
