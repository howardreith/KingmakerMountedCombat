using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.UI.LevelUp;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Class.LevelUp.Actions;
using Kingmaker.UnitLogic.FactLogic;
using UnityEngine;

// Call of the Wild's feat Animal Ally, as that mod leaves it or as a third one has changed it: Mounted Combat's own registration runs from its
// first line to its last, with the feat in both registries of the game, and its own switch turns it off and on again. Who writes the feat's list,
// what stands in it in which order, and that a list which cannot be taken is never written by anybody. The feat itself is a stand-in here: its
// prerequisites, its rank and the level-up belong to Call of the Wild and are judged in the game.
static class AnimalAlly
{
    private const string AllyId = "cdf20424f0ed4e70bc80fd35bfc8a65e", HorseId = "7db7c50677e39f09feef56f3831fc723", DogId = "5c8e2b9a417f4d63a1d07e3bf26c9184", StockDogId = "f894e003d31461f48a02f5caec4e3359";
    private static GameWorld world;
    private static BlueprintFeatureSelection ranger, druid, ally, namesake;
    // Every list as the other mods left it.
    private static Dictionary<BlueprintFeatureSelection, BlueprintFeature[]> lists;
    private static BlueprintFeature[] features;
    private static BlueprintComponent[] components;

    private static object Animals => world.Service("horseCompanion");
    private static BlueprintFeature Horse => world.Find<BlueprintFeature>(HorseId);
    private static BlueprintFeature Dog => world.Find<BlueprintFeature>(DogId);
    private static BlueprintFeature StockDog => world.Find<BlueprintFeature>(StockDogId);
    private static List<BlueprintScriptableObject> All => ResourcesLibrary.LibraryObject.GetAllBlueprints();

    private static void Check(bool condition, string what) { if (!condition) throw new CheckFailed(what + " [" + Animals.Get("State") + "; " + Failure + "]"); }

    // A build without the feat's own step fails on what it offers, not on a field it does not have.
    private static object Failure { get { try { return Animals.Get("animalAllyFailure") ?? "no Animal Ally failure"; } catch (MissingFieldException) { return "a build without the feat's own step"; } } }

    private static bool Same(BlueprintFeature[] left, IEnumerable<BlueprintFeature> right) =>
        left != null && left.Length == right.Count() && !left.Where((item, at) => !ReferenceEquals(item, right.ElementAt(at))).Any();

    private static BlueprintFeature Companion(string id, bool shipped = true)
    {
        var pet = ScriptableObject.CreateInstance<AddPet>();
        pet.Pet = ScriptableObject.CreateInstance<BlueprintUnit>();
        var feature = shipped ? world.Shipped<BlueprintFeature>(id, id) : ScriptableObject.CreateInstance<BlueprintFeature>();
        feature.AssetGuid = id;
        feature.ComponentsArray = new BlueprintComponent[] { pet };
        return feature;
    }

    // "Continue", Dog, Ekundayo's, Leopard, Wolf: the five of Call of the Wild 1.144c, in its order.
    private static BlueprintFeature[] Five() => new[] { 0, 4, 5, 7, 11 }.Select(at => lists == null ? ranger.AllFeatures[at] : lists[ranger][at]).ToArray();

    private static void ShipAlly(BlueprintFeature[] options)
    {
        ally = world.Shipped<BlueprintFeatureSelection>(AllyId, "AnimalAllyFeatureSelection", made =>
        {
            made.AllFeatures = options;
            made.Features = features = new[] { options?.FirstOrDefault() };
            made.ComponentsArray = components = new BlueprintComponent[] { ScriptableObject.CreateInstance<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteCharacterLevel>() };
        });
    }

    // The game's blueprints, the other mods' work, then Mounted Combat's own registration.
    private static void Register(Action others)
    {
        world = new GameWorld(Table.ModPath);
        lists = null; ally = null; features = null;
        Stock.Ship(world);
        ranger = world.Find<BlueprintFeatureSelection>("ee63330662126374e8785cc901941ac7");
        druid = world.Shipped<BlueprintFeatureSelection>("druid-companions", "AnimalCompanionSelectionDruid", made => made.AllFeatures = (BlueprintFeature[])ranger.AllFeatures.Clone());
        // The feat's name under another id: an ordinary list with the game's Dog.
        namesake = world.Shipped<BlueprintFeatureSelection>("another-ally", "AnimalAllyFeatureSelection", made => made.AllFeatures = Five());
        others();
        lists = All.OfType<BlueprintFeatureSelection>().GroupBy(list => list).ToDictionary(list => list.Key, list => (BlueprintFeature[])list.Key.AllFeatures?.Clone());
        Animals.Call("Update");
    }

    private static void Untouched(string when)
    {
        foreach (var list in lists)
            Check(list.Value == null ? list.Key.AllFeatures == null : Same(list.Key.AllFeatures, list.Value), when + ": " + list.Key.name + " holds what it held before the mod registered");
    }

    // The lists beside the feat's own.
    private static void OthersServed(bool dog = true)
    {
        Check(Same(ranger.AllFeatures, lists[ranger].Concat(dog ? new[] { Horse, Dog } : new[] { Horse })), "the Ranger's list: what was there, then this mod's");
        foreach (var list in new[] { druid, namesake })
            Check(Same(list.AllFeatures, lists[list].Concat(dog ? new[] { Dog } : new BlueprintFeature[0])), list.AssetGuid + ": what was there, then the Riding Dog");
    }

    private static void Reported(string text)
    {
        var found = ErrorLog.Errors.Where(error => error.Contains(text)).ToArray();
        Check(found.Length == 1, "'" + text + "' is reported " + found.Length + " time(s), not once");
        Runner.Trace("reported: " + found[0].Split('\n')[0]);
        ErrorLog.Errors.Remove(found[0]);
    }

    private static int Said(string text) => ErrorLog.Lines.Count(line => line.Contains(text));
    private const string LeftAlone = "Animal Ally is left as it was found";

    [Scenario("Animal Ally offers the Riding Dog and the Horse behind everything that was there, once each; switched off it is the list that was there, and on again it offers them again",
        "Call of the Wild's five", "Sir Maximus behind the five", "another mod's companion in front", "the Leopard gone")]
    private static void Offered(string found)
    {
        Register(() =>
        {
            var five = Five();
            ShipAlly(found.StartsWith("Sir") ? five.Concat(new[] { Companion("85e2ff1ed2c64084863a39eadc9baf2c") }).ToArray() :
                found.EndsWith("front") ? new[] { Companion("another-companion") }.Concat(five).ToArray() : found.EndsWith("gone") ? five.Where((item, at) => at != 3).ToArray() : five);
        });
        for (var turn = 1; turn <= 2; turn++)
        {
            Stock.Registered(world);
            OthersServed();
            Check(Same(ally.AllFeatures, lists[ally].Concat(new[] { Dog, Horse })), "the feat's list: what was there, the Riding Dog, the Horse");
            Check(Same(ally.Items.Cast<BlueprintFeature>().ToArray(), ally.AllFeatures), "the game itself offers these options");
            Check(ReferenceEquals(ally.Features, features) && ReferenceEquals(ally.ComponentsArray, components) && components.Length == 1, "the other list and the prerequisites are not written");
            Check(world.Switch(true) && Same(ally.AllFeatures, lists[ally].Concat(new[] { Dog, Horse })), "switching on again adds nothing");
            Check(world.Switch(false), "the mod switches off");
            Untouched("switched off");
            Check(world.Switch(true), "the mod switches on again");
        }
        Check(Said("Animal Ally options: ") == 1 && Said(LeftAlone) == 0, "the log names what was found and what was added, once");
        var snapshot = Animals.Call("CaptureSnapshot");
        Check((string)snapshot.Get("AnimalAllySelectionGuid") == AllyId && (bool)snapshot.Get("AnimalAllyAppendOwned") && snapshot.Get("AnimalAllyFailure") == null &&
            ((string[])snapshot.Get("AnimalAllyOriginalOptionGuids")).SequenceEqual(lists[ally].Select(option => option.AssetGuid)) &&
            ((string[])snapshot.Get("AnimalAllyCurrentOptionGuids")).SequenceEqual(lists[ally].Concat(new[] { Dog, Horse }).Select(option => option.AssetGuid)) &&
            !((string[])snapshot.Get("RidingDogSelectionGuids")).Contains(AllyId), "the snapshot tells the list before and after, and the general Dog lists do not include it");
    }

    [Scenario("Without Call of the Wild there is no feat: nothing is added for it, and nothing is missing either")]
    private static void Alone()
    {
        Register(() => { });
        Stock.Registered(world);
        OthersServed();
        Check(world.Find<BlueprintScriptableObject>(AllyId) == null && Said("the feat is not in this game") == 1 && Said(LeftAlone) == 0, "no feat is made, and the log says so once");
        Check(world.Switch(false), "the mod switches off");
        Untouched("switched off");
    }

    [Scenario("The Riding Dog could not be registered: Animal Ally still offers the Horse")]
    private static void HorseAlone()
    {
        Register(() => { ShipAlly(Five()); world.Shipped<BlueprintFeature>("e31d6f08a95c47b2b8c4f27a6d10e5c7", "AnotherModsBlueprint"); });
        Reported("Reserved KMC blueprint GUID collision");
        for (var turn = 1; turn <= 2; turn++)
        {
            OthersServed(false);
            Check(Dog == null && Same(ally.AllFeatures, lists[ally].Concat(new[] { Horse })), "what was there, then the Horse");
            Check(world.Switch(false), "the mod switches off");
            Untouched("switched off");
            Check(world.Switch(true), "the mod switches on again");
        }
    }

    [Scenario("Animal Ally's list cannot be taken: nobody writes it, not even the general step for lists with the game's Dog; the log says why once, and everything else is offered",
        "no list", "an empty place", "one option twice", "two objects with one id", "another object with the Horse's id", "another object with the Riding Dog's id", "no Dog", "combat feats and no Dog", "a blank id",
        "only in the library", "only among all blueprints", "two blueprints with the feat's id", "the library holds another list", "not a list")]
    private static void Refused(string fault)
    {
        BlueprintFeature[] found = null;
        BlueprintFeatureSelection second = null;
        Register(() =>
        {
            var five = Five();
            found = fault == "no list" ? null : fault == "an empty place" ? five.Concat(new BlueprintFeature[] { null }).ToArray() : fault == "one option twice" ? five.Concat(new[] { five[3] }).ToArray() :
                fault == "two objects with one id" ? five.Concat(new[] { Companion(five[3].AssetGuid, false) }).ToArray() : fault == "no Dog" ? five.Where((item, at) => at != 1).ToArray() :
                // What the mod's own combat feats look for: a list with these two.
                fault == "combat feats and no Dog" ? five.Where((item, at) => at != 1).Concat(new[] { world.Find<BlueprintFeature>("power-attack"), world.Find<BlueprintFeature>("dodge") }).ToArray() :
                fault == "a blank id" ? five.Concat(new[] { Companion("", false) }).ToArray() : fault.StartsWith("another object") ? five.Concat(new[] { Companion(fault.Contains("Horse") ? HorseId : DogId, false) }).ToArray() : five;
            if (fault == "not a list") { world.Shipped<BlueprintFeature>(AllyId, "AnimalAllyFeatureSelection"); return; }
            ShipAlly(found);
            if (fault == "only in the library") All.Remove(ally);
            if (fault == "only among all blueprints") ResourcesLibrary.LibraryObject.BlueprintsByAssetId.Remove(AllyId);
            if (fault == "two blueprints with the feat's id") { var first = ally; ShipAlly(Five()); second = ally; ally = first; ResourcesLibrary.LibraryObject.BlueprintsByAssetId[AllyId] = first; }
            if (fault == "the library holds another list") { second = ScriptableObject.CreateInstance<BlueprintFeatureSelection>(); second.AssetGuid = "a-third-id"; second.AllFeatures = Five(); All.Add(second); ResourcesLibrary.LibraryObject.BlueprintsByAssetId[AllyId] = second; }
        });
        var others = second == null ? null : second.AllFeatures;
        Check(Said(LeftAlone) == 1, "the log says once why the feat is left alone");
        Runner.Trace("said: " + ErrorLog.Lines.First(line => line.Contains(LeftAlone)));
        for (var turn = 1; turn <= 2; turn++)
        {
            Stock.Registered(world);
            OthersServed();
            if (ally != null) Check(ReferenceEquals(ally.AllFeatures, found) && (found == null || Same(found, lists.ContainsKey(ally) ? lists[ally] : found)), "the feat's list is the very one that was there");
            if (second != null) Check(ReferenceEquals(second.AllFeatures, others) && Same(others, Five()), "the other claimant's list is the very one that was there");
            Check(world.Switch(false), "the mod switches off");
            if (ally != null) Check(ReferenceEquals(ally.AllFeatures, found), "the feat's list is still the very one that was there");
            Check(world.Switch(true), "the mod switches on again");
        }
    }

    // The feat is put into a game whose animals are registered already, and the step is asked again: the only way a list can hold this mod's own objects
    // before its lease. Nothing of the mod is made a second time.
    [Scenario("Companions of this mod that stood in Animal Ally's list before its lease keep their places, are never added twice and never taken out; asking again keeps the lease",
        "neither", "the Riding Dog", "the Horse", "both")]
    private static void AlreadyThere(string had)
    {
        Register(() => { });
        var horse = Horse; var dog = Dog;
        var five = Five();
        var before = had == "neither" ? five : had == "the Riding Dog" ? new[] { dog }.Concat(five).ToArray() : had == "the Horse" ? five.Take(2).Concat(new[] { horse }).Concat(five.Skip(2)).ToArray() :
            new[] { horse }.Concat(five).Concat(new[] { dog }).ToArray();
        ShipAlly(before);
        var was = before.ToArray();
        var after = was.Concat(had == "neither" ? new[] { dog, horse } : had == "the Riding Dog" ? new[] { horse } : had == "the Horse" ? new[] { dog } : new BlueprintFeature[0]).ToArray();
        Animals.Call("LeaseAnimalAllySelection", ResourcesLibrary.LibraryObject, StockDog);
        Check(ReferenceEquals(ally.AllFeatures, before), "the step itself writes nothing");
        var lease = Animals.Get("animalAllyLease");
        Check(lease == null == (had == "both"), "a lease exists exactly when something is to be added");
        for (var turn = 1; turn <= 2; turn++)
        {
            Check(world.Switch(false) && Same(ally.AllFeatures, was), "switched off: what was there, this mod's own included");
            Check(world.Switch(true) && Same(ally.AllFeatures, after), "switched on: only what was missing is added, the Riding Dog first");
            Animals.Call("LeaseAnimalAllySelection", ResourcesLibrary.LibraryObject, StockDog);
            Check(ReferenceEquals(Animals.Get("animalAllyLease"), lease) && Same(ally.AllFeatures, after), "asked again: the same lease, the same list");
        }
        Check(ReferenceEquals(horse, Horse) && ReferenceEquals(dog, Dog) && All.Count(item => item.AssetGuid == HorseId) == 1 && All.Count(item => item.AssetGuid == DogId) == 1, "no blueprint is made a second time");
    }

    [Scenario("Another mod changes Animal Ally's list after registration: its edit is never overwritten, the log names what is left of this mod's, the mod still switches, and with the edit gone the list is cleaned",
        "a companion behind", "the Horse taken out", "a list of its own", "no list")]
    private static void ChangedLater(string edit)
    {
        Register(() => ShipAlly(Five()));
        Stock.Registered(world);
        var offered = ally.AllFeatures;
        var later = edit == "no list" ? null : edit == "a companion behind" ? offered.Concat(new[] { Companion("another-companion") }).ToArray() : edit == "the Horse taken out" ? offered.Where(option => !ReferenceEquals(option, Horse)).ToArray() : Five();
        if (edit == "a list of its own") later = new[] { later[1], later[0] };
        ally.AllFeatures = later;
        var was = later?.ToArray();
        for (var turn = 1; turn <= 2; turn++)
        {
            Check(world.Switch(false), "the mod switches off all the same");
            Reported("Animal Ally's list changed outside KMC; no overwrite was attempted. Of this mod's companions it offers now: " +
                (edit == "a companion behind" ? DogId + "," + HorseId : edit == "the Horse taken out" ? DogId : "") + ".");
            Check(ReferenceEquals(ally.AllFeatures, later) && (was == null || Same(later, was)), "the other mod's list stays");
            Check(Same(druid.AllFeatures, lists[druid]) && Same(namesake.AllFeatures, lists[namesake]) && Same(ranger.AllFeatures, lists[ranger]), "every other list is the one that was there");
            Check(world.Switch(true), "the mod switches on again");
            Reported("Animal Ally's list changed outside KMC");
            Check(ReferenceEquals(ally.AllFeatures, later), "the other mod's list still stays");
            OthersServed();
        }
        ally.AllFeatures = offered;
        Check(world.Switch(false), "the mod switches off");
        Untouched("with the edit gone, switched off");
    }

    [Scenario("The Ranger's list refuses a switch: Animal Ally's list, like every other, is the one it was", "off", "on")]
    private static void RangerRefuses(string switched)
    {
        Register(() => ShipAlly(Five()));
        if (switched == "on") Check(world.Switch(false), "the mod switches off first");
        var rangers = ranger.AllFeatures; var allies = ally.AllFeatures; var druids = druid.AllFeatures;
        ranger.AllFeatures = new[] { Companion("another-companion") }.Concat(rangers).ToArray();
        for (var turn = 1; turn <= 2; turn++)
        {
            Check(!world.Switch(switched == "on"), "the switch is refused");
            Check(ReferenceEquals(ally.AllFeatures, allies) && ReferenceEquals(druid.AllFeatures, druids), "no list was written");
            Check(ErrorLog.Errors.Count > 0 && ErrorLog.Errors.All(error => !error.Contains("Animal Ally")), "the Ranger is the reason, not Animal Ally");
            ErrorLog.Errors.Clear();
        }
        ranger.AllFeatures = rangers;
        Check(world.Switch(switched == "on"), "with the Ranger's list back the switch succeeds");
        Check(Same(ally.AllFeatures, switched == "on" ? lists[ally].Concat(new[] { Dog, Horse }) : lists[ally]), "and Animal Ally follows it");
    }

    [Scenario("The registration is undone, or the mod is torn down: Animal Ally's list is the one that was there, and another mod's later edit stays", "undone", "undone after an edit", "torn down", "torn down after an edit")]
    private static void Withdrawn(string how)
    {
        Register(() => ShipAlly(Five()));
        // Registration is one call from its first line to its last, so in the game no other mod can write between this mod's entry and its withdrawal: the edit here only
        // shows that the withdrawal, too, overwrites nobody. What it leaves of this mod's in such a list would name blueprints that are gone.
        var horse = Horse; var dog = Dog; var edited = how.EndsWith("edit");
        if (edited) ally.AllFeatures = ally.AllFeatures.Concat(new[] { Companion("another-companion") }).ToArray();
        var later = ally.AllFeatures;
        if (how.StartsWith("undone")) Animals.Call("RollBackPartialRegistration", ResourcesLibrary.LibraryObject); else Animals.Call("Dispose");
        if (edited) { Reported("Animal Ally's list changed outside KMC"); Check(ReferenceEquals(ally.AllFeatures, later), "the other mod's list stays"); }
        else Untouched(how);
        Check(Same(druid.AllFeatures, lists[druid]) && Same(namesake.AllFeatures, lists[namesake]), "the other lists are the ones that were there");
        // A torn down mod keeps its definitions for the characters of the running game.
        Check(All.Contains(horse) != how.StartsWith("undone") && All.Contains(dog) != how.StartsWith("undone"), "its blueprints are " + (how.StartsWith("undone") ? "gone" : "still known"));
        if (how.StartsWith("undone")) Check(Animals.Get("animalAllySelection") == null && Animals.Get("animalAllyLease") == null, "nothing is held any more");
    }

    // The level-up window holds a choice that is not yet completed. The level is a shell with the one action: what is asked is whether the mod waits for it.
    [Scenario("A wizard has chosen this mod's companion for Animal Ally and not completed the level: the mod does not switch off; with another companion, or the level gone, it does",
        "the Horse", "the Riding Dog", "the Wolf", "nobody's level")]
    private static void OpenLevel(string chosen)
    {
        Register(() => ShipAlly(Five()));
        var option = chosen == "the Horse" ? Horse : chosen == "the Riding Dog" ? Dog : lists[ally].Last();
        var level = (LevelUpController)FormatterServices.GetUninitializedObject(typeof(LevelUpController));
        level.LevelUpActions = new List<ILevelUpAction>();
        if (chosen != "nobody's level") level.LevelUpActions.Add(new SelectFeature().Set("Selection", ally).Set("Item", option));
        var window = UnityStandIn.AddAsleep<CharacterBuildController>(new GameObject("level-up"));
        window.Set("LevelUpController", level);
        Game.Instance.UI.CharacterBuildController = window;
        var offered = ally.AllFeatures;
        if (chosen == "the Horse" || chosen == "the Riding Dog")
        {
            for (var turn = 1; turn <= 2; turn++)
            {
                Check(!world.Switch(false), "the mod waits for the level");
                Check(ReferenceEquals(ally.AllFeatures, offered), "the choice is still offered");
                ErrorLog.Errors.Clear();
            }
            window.Set("LevelUpController", null);
        }
        Check(world.Switch(false), "the mod switches off");
        Untouched("switched off");
    }
}
