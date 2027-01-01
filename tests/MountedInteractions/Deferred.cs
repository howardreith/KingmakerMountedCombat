using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using UnityEngine;

// The four cases that the change to the mod's own updates (#172, 0.3.8) left without a test. Each is played as the mod is, and
// then with one fault put into the mod or the game for this one process: the check that names the fault has to notice it.
static partial class Overhead
{
    private const string AsItIs = "as it is";
    // A planted fault and the case it is planted in.
    private const string In = " - ";

    // Plays the case. With a fault it must fail, and with exactly the check that is meant to notice. An error that the fault
    // causes by itself is named here; any other one fails the case as always.
    private static void Judge(string fault, string noticed, Action play, string itsError = null)
    {
        if (fault == AsItIs) { play(); return; }
        try { play(); }
        catch (CheckFailed found)
        {
            Runner.Trace("noticed: " + found.Message);
            if (!found.Message.Contains(noticed)) throw new CheckFailed("the fault was noticed by another check than '" + noticed + "': " + found.Message);
            if (itsError != null) ErrorLog.Errors.RemoveAll(error => error.Contains(itsError));
            return;
        }
        throw new CheckFailed("the fault passed unnoticed: " + fault);
    }

    // The test's own look at a method, or a fault in it: before the method runs, or after it.
    private static void Hook(MethodInfo method, string before, string after = null, Type of = null)
    {
        if (method == null) throw new CheckFailed("there is no such method for " + (before ?? after));
        Func<string, HarmonyMethod> own = name =>
        {
            if (name == null) return null;
            var hook = typeof(Overhead).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
            return new HarmonyMethod(of == null ? hook : hook.MakeGenericMethod(of));
        };
        HarmonyInstance.Create("kmc.tests.deferred." + (before ?? after)).Patch(method, own(before), own(after));
    }

    private static MethodInfo Method(Type type, string name, int parameters = -1) =>
        type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(method => method.Name == name && (parameters < 0 || method.GetParameters().Length == parameters));

    private static bool Skipped() => false;

    // ---- KI12B1: the rider and the pet are other objects under the same ids -------------------------------------------------

    [Scenario("Rider and pet are replaced together under the same ids: pair, action bar and button follow the new ones",
        "on foot", "riding", "on foot, a load", "riding, a load")]
    private static void SameIds(string when) => PlaySameIds(when);

    private const string ByIds = "a roster compared by ids", Missed = "a departure that is missed", Unheard = "an end nobody hears of", Lost = "the saved places are lost",
        LateWrite = "a late write", LateAbility = "a late ability", Twice = "the two are registered twice";

    [Scenario("A fault in following replaced units is noticed", ByIds + In + "on foot", Missed + In + "on foot", Unheard + In + "riding", Unheard + In + "riding, a load",
        Lost + In + "on foot, a load", Lost + In + "riding, a load", LateWrite + In + "riding", LateAbility + In + "on foot, a load", Twice + In + "on foot")]
    private static void SameIdsFault(string item)
    {
        string fault = item.Substring(0, item.IndexOf(In)), when = item.Substring(item.IndexOf(In) + In.Length);
        var noticed = fault == ByIds ? "the new rider has the button once, in its place" : fault == Missed || fault == Unheard ? "the old two keep nothing of the mod" :
            fault == Lost ? "the new rider has the button once, in its place" : fault == Twice ? "one pair knows the new two" : "nothing more is written to the old two";
        var itsError = fault == Unheard ? "Mounted pair update failed" : null;
        Judge(fault, noticed, () => PlaySameIds(when, (root, old) =>
        {
            var host = ModType(root, "ToolbarHost");
            if (fault == ByIds) Hook(Method(ModType(root, "ToolbarRoster"), "Same"), nameof(SameById));
            else if (fault == Missed) foreach (var write in new[] { "ClearSlot", "RemoveManagedFacts" }) Hook(Method(host, write), nameof(Skipped));
            else if (fault == Unheard) Hook(Method(ModType(root, "MountedLifecycleSubscriber"), "HandleUnitDestroyed"), nameof(Skipped));
            else if (fault == Lost) Hook(Method(ModType(root, "NativeMountedControlService"), "RestorePersistentSlots"), nameof(Skipped));
            else if (fault == Twice) Hook(Method(ModType(root, "MountedWorldService"), "UpdatePairs"), null, nameof(RegistersAgain));
            else
            {
                // By the mod's own hand, in its update, once the new two ride; and it leaves no trace on the unit.
                var hand = Activator.CreateInstance(host, BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { root.Get("nativeControls") }, null);
                var button = (BlueprintAbility)root.Get("nativeControls").Get("mountStateAbility");
                late = fault == LateWrite ? () => hand.Call("ClearSlot", old, 50) : (Action)(() => { old.Descriptor.Abilities.AddFact(button, null); hand.Call("RemoveManagedFacts", old); });
                Hook(Method(ModType(root, "NativeMountedControlService"), "Update"), null, nameof(Late));
            }
        }), itsError);
    }

    private static bool SameById(List<object> one, List<object> other, ref bool __result)
    {
        Func<object, object> id = entry => entry is UnitEntityData unit ? unit.UniqueId : entry;
        __result = one.Select(id).SequenceEqual(other.Select(id));
        return false;
    }

    private static Action late;
    private static void Late()
    {
        if (late == null || !transitions.Contains("on")) return;
        var write = late;
        late = null;
        write();
    }

    private static void RegistersAgain(object __instance)
    {
        object first = __instance.Call("PairAt", 0).Get("Relationship"), rider = first.Get("Rider");
        if (!transitions.Contains("on") || rider == null) return;
        var second = (int)__instance.Get("PairCount") > 1 ? __instance.Call("PairAt", 1) : __instance.Call("ConstructPair");
        second.Set("AdmissionSession", Game.Instance.Player).Set("AdmissionRider", rider).Set("AdmissionMount", first.Get("Mount"));
    }

    // Everything that is written to a unit that is over, in the order it happens: its bar and its abilities, buffs and features.
    private static readonly Dictionary<object, string> over = new Dictionary<object, string>();
    private static readonly List<string> written = new List<string>();
    private static void Write(object part, string what) { if (over.TryGetValue(part, out var whose)) written.Add(whose + " " + what); }
    private static void WroteSlot(UnitUISettings __instance, MechanicActionBarSlot slot, int index) => Write(__instance, "slot " + index + (slot == null || slot is MechanicActionBarSlotEmpty ? " emptied" : " filled"));
    private static void GaveFact(FactCollection __instance, BlueprintFact blueprint) => Write(__instance, "is given " + blueprint.name);
    private static void TookFact(FactCollection __instance, Fact fact) => Write(__instance, "loses " + fact.Blueprint.name);
    private static void TookFacts(FactCollection __instance, BlueprintFact blueprint) => Write(__instance, "loses every " + blueprint.name);

    private static void PlaySameIds(string when, Action<object, UnitEntityData> spoil = null)
    {
        // Before the mod loads: a method as small as SetSlot is built into whoever is compiled first.
        Hook(typeof(UnitUISettings).GetMethod("SetSlot"), nameof(WroteSlot));
        Hook(typeof(FactCollection).GetMethod("AddFact"), nameof(GaveFact));
        Hook(typeof(FactCollection).GetMethod("RemoveFact", new[] { typeof(Fact) }), nameof(TookFact));
        Hook(typeof(FactCollection).GetMethod("RemoveFact", new[] { typeof(BlueprintFact) }), nameof(TookFacts));
        List<UnitEntityData> party; UnitEntityData stranger;
        var table = Roster(out party, out stranger);
        var world = table.World;
        object root = Root(world), controls = root.Get("nativeControls"), pairs = root.Get("world");
        var button = (BlueprintAbility)controls.Get("mountStateAbility");
        UnitEntityData rider = table.Rider, pet = table.Mount;
        FillBar(rider);
        Pass(world, 5);
        // The player keeps the button in a place of their own choice.
        PutButton(rider, Place);
        Pass(world, 3);
        table.Check(Buttons(rider, button).SequenceEqual(new[] { Place }), "the button is where the player put it: " + string.Join(",", Buttons(rider, button)));
        if (when.StartsWith("riding")) Press(table, rider, button, true, pairs);
        var rows = controls.Call("CapturePersistentSlots", false, true);
        spoil?.Invoke(root, rider);

        var old = new[] { rider, pet };
        foreach (var unit in old)
            foreach (var part in new object[] { unit.UISettings, unit.Descriptor.Abilities, unit.Descriptor.Buffs, unit.Descriptor.Progression.Features }) over[part] = unit == rider ? "rider" : "pet";
        transitions.Clear();
        world.End(rider);
        world.End(pet);
        UnitEntityData newRider = world.Again(rider), newPet = world.Again(pet, Table.Mounts["Horse"].Skip(1).ToArray());
        table.Check(newRider != rider && newPet != pet && newRider.UniqueId == rider.UniqueId && newPet.UniqueId == pet.UniqueId, "both are other objects under the same ids");
        if (when.EndsWith("a load")) world.AnotherPlayer(); else Game.Instance.Player.InvalidateCharacterLists();
        newPet.Descriptor.SetMaster(newRider);
        newRider.Descriptor.Progression.Features.AddFeature((Kingmaker.Blueprints.Classes.BlueprintFeature)root.Get("horseCompanion").Get("horseFeature"));
        // A save holds no button, only the mod's own rows about it; without one the bar comes along as it was, bound to the old unit's abilities.
        FillBar(newRider);
        if (!when.EndsWith("a load")) newRider.UISettings.Slots[Place] = new MechanicActionBarSlotAbility { Ability = ((MechanicActionBarSlotAbility)rider.UISettings.Slots[Place]).Ability, Unit = newRider };
        table.Check(newRider.Descriptor.Pet == newPet && new[] { newRider, newPet }.All(unit => Game.Instance.Player.PartyCharacters.Any(member => member.Value == unit)), "the party holds the new two");

        Action paired = () =>
        {
            for (var index = 0; index < (int)pairs.Get("PairCount"); index++)
            {
                object pair = pairs.Call("PairAt", index), relationship = pair.Get("Relationship");
                table.Check(!new[] { relationship.Get("Rider"), relationship.Get("Mount"), pair.Get("AdmissionRider"), pair.Get("AdmissionMount") }.Any(old.Contains), "no pair keeps an old unit");
            }
            table.Check(old.All(unit => pairs.Call("ForActor", unit) == null && pairs.Call("ForCommands", unit.Commands) == null), "nothing of the old two leads to a pair");
        };
        Action<string> bound = at => table.Check(Facts(newRider, button) == 1 && Facts(newPet, button) == 0 && Buttons(newRider, button).SequenceEqual(new[] { Place }), at + ": the new rider has the button once, in its place, and the pet none: " + Facts(newRider, button) + " in " + string.Join(",", Buttons(newRider, button)));

        // With the units the game ended their abilities. What is left of the mod on them, the button on the bar, goes in its next update: the last that is written to them.
        var kept = old.Select(unit => Kept(unit, false)).ToArray();
        if (when.EndsWith("a load")) controls.Call("RestorePersistentSlots", rows, true);
        Pass(world, 1);
        Runner.Trace("taken off the old two: " + string.Join(", ", written.ToArray()));
        paired();
        bound("in the next update");
        table.Check(old.All(unit => Own(unit).Length == 0 && (unit.UISettings.Slots == null || !unit.UISettings.Slots.Any(OwnSlot))), "the old two keep nothing of the mod");
        table.Check(written.SequenceEqual(new[] { "rider slot " + Place + " emptied" }), "the button is taken off once, and nothing else is written: " + string.Join(", ", written.ToArray()));
        table.Check(old.Select(unit => Kept(unit, false)).Zip(kept, Enumerable.SequenceEqual).All(same => same), "the old two lose nothing else");
        var last = written.Count;
        kept = old.Select(unit => Kept(unit, true)).ToArray();
        eachFrame = () =>
        {
            table.Check(written.Count == last, "nothing more is written to the old two: " + string.Join(", ", written.Skip(last).ToArray()));
            table.Check(old.Select(unit => Kept(unit, true)).Zip(kept, Enumerable.SequenceEqual).All(same => same), "the old two stay as they are");
            paired();
        };
        Pass(world, 5);
        bound("before the ride");

        Press(table, newRider, button, true, pairs);
        OnePair(table, pairs, newRider, newPet);
        Pass(world, 20);
        OnePair(table, pairs, newRider, newPet);
        bound("riding");
        Press(table, newRider, button, false, pairs);
        Pass(world, 20);
        NoPair(table, pairs);
        bound("on foot again");
        table.Check(newRider.View.transform.parent != newPet.View.transform && !newRider.View.transform.IsChildOf(newPet.View.transform), "the new rider stands on the ground");
        eachFrame = () => { };
    }

    // One owner in the mod's register, and one pair that knows these two: by their objects and by their lists of commands.
    private static void OnePair(Table table, object pairs, UnitEntityData rider, UnitEntityData mount)
    {
        object register = pairs.Get("Registry"), pair = pairs.Call("ForActor", rider);
        var all = Enumerable.Range(0, (int)pairs.Get("PairCount")).Select(index => pairs.Call("PairAt", index)).ToArray();
        table.Check(pair != null && pair == pairs.Call("ForActor", mount) && pair == pairs.Call("ForCommands", rider.Commands) && pair == pairs.Call("ForCommands", mount.Commands), "both lead to the same pair");
        object relationship = pair.Get("Relationship"), owner = relationship.Get("PairOwner");
        table.Check(relationship.Get("State").ToString() == "Mounted" && relationship.Get("Rider") == rider && relationship.Get("Mount") == mount, "the live pair is these two");
        table.Check((int)register.Get("OwnerCount") == 1 && owner != null && register.Call("OwnerAt", 0) == owner && owner.Get("Rider") == rider && owner.Get("Mount") == mount && register.Call("FindOwner", rider) == owner && register.Call("FindOwner", mount) == owner, "the register holds them once");
        // A pair's place that was used before may be kept empty for the next one.
        table.Check(all.Where(other => other != pair).All(Empty) && all.Count(one => one.Get("AdmissionRider") == rider || one.Get("AdmissionMount") == mount) == 1, "one pair knows the new two");
    }

    private static bool Empty(object pair) => pair.Get("AdmissionSession") == null && pair.Get("AdmissionRider") == null && pair.Get("AdmissionMount") == null && pair.Get("Relationship").Get("PairOwner") == null &&
        pair.Get("Relationship").Get("State").ToString() == "Unmounted" && (bool)pair.Get("Relationship").Get("Runtime").Get("NoPreparedPairResidue");

    // Nobody rides, nothing of a pair is left to do, and every place of a pair is free again.
    private static void NoPair(Table table, object pairs)
    {
        var all = Enumerable.Range(0, (int)pairs.Get("PairCount")).Select(index => pairs.Call("PairAt", index)).ToArray();
        table.Check((int)pairs.Get("Registry").Get("OwnerCount") == 0 && all.All(Empty), "no pair is left: " + string.Join(", ", all.Select(pair => pair.Get("Relationship").Get("State").ToString()).ToArray()));
    }

    private static int Facts(UnitEntityData unit, BlueprintAbility button) => unit.Descriptor.Abilities.Enumerable.Count(fact => fact.Blueprint == button);

    // The places where the unit's bar holds the button; one that is not bound to the unit's own live ability counts as -1 - place.
    private static int[] Buttons(UnitEntityData unit, BlueprintAbility button)
    {
        var fact = unit.Descriptor.Abilities.GetAbility(button);
        return unit.UISettings.Slots.Select((slot, at) => new { slot, at }).Where(entry => entry.slot is MechanicActionBarSlotAbility held && held.Ability != null && held.Ability.Blueprint == button)
            .Select(entry => { var held = (MechanicActionBarSlotAbility)entry.slot; return fact != null && ReferenceEquals(held.Ability, fact.Data) && held.Unit == unit && held.Ability.Caster.Unit == unit ? entry.at : -1 - entry.at; }).ToArray();
    }

    private const int Place = 30;

    // The player moves the button there.
    private static void PutButton(UnitEntityData rider, int place)
    {
        var was = Array.FindIndex(rider.UISettings.Slots, OwnSlot);
        if (was < 0) throw new CheckFailed("the rider has no button to move");
        rider.UISettings.SetSlot(rider.UISettings.Slots[was], place);
        rider.UISettings.SetSlot(null, was);
    }

    // Time goes on. The table watches its first rider, who may be gone here.
    private static Action eachFrame = () => { };
    private static void Pass(GameWorld world, int frames)
    {
        for (var frame = 0; frame < frames; frame++) { world.Frame(); Game.Instance.AbilityExecutor.Tick(); eachFrame(); }
    }

    // What a unit consists of as far as the mod ever writes to one; without the mod's own, a button of the mod counts as the empty place it leaves.
    private static List<object> Kept(UnitEntityData unit, bool withTheMods)
    {
        var all = new List<object>();
        foreach (System.Collections.IEnumerable part in new System.Collections.IEnumerable[] { unit.UISettings.Slots, unit.Descriptor.Abilities.RawFacts, unit.Descriptor.Buffs.RawFacts, unit.Descriptor.Progression.Features.RawFacts, unit.Commands.Raw, unit.Commands.Queue, unit.Stats.AC.Modifiers })
        {
            all.Add(part == null);
            if (part != null) all.AddRange(part.Cast<object>().Where(entry => withTheMods || !(entry is Ability own && own.Blueprint.name.StartsWith("KMC_")))
                .Select(entry => entry is MechanicActionBarSlotEmpty || !withTheMods && entry is MechanicActionBarSlot slot && OwnSlot(slot) ? "empty" : entry));
        }
        all.Add(unit.AutoUseAbility);
        all.Add(unit.Position);
        all.Add(unit.Descriptor.PetUniqueId);
        all.Add(unit.Descriptor.Master.UniqueId);
        return all;
    }

    // Every time the mod puts a rider on a mount or takes one off: "on" and "off", or what came of it instead.
    private static readonly List<string> transitions = new List<string>();
    private static bool followed;
    private static void WentOn(object __result) => transitions.Add((bool)__result.Get("Succeeded") ? "on" : "on, refused");
    private static void WentOff(object __result) => transitions.Add((bool)__result.Get("Succeeded") ? "off" : "off, refused");

    private static Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler Choice(UnitEntityData unit)
    {
        var game = Game.Instance;
        if (game.SelectedAbilityHandler == null) game.Set("SelectedAbilityHandler", game.DefaultPointerController.GetHandler<Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler>());
        // Empty hands: casting puts away what is in them.
        if (unit.View.HandsEquipment == null) unit.View.Set("HandsEquipment", new Kingmaker.View.Equipment.UnitViewHandsEquipment(unit, null));
        return game.SelectedAbilityHandler;
    }

    // The player presses the button on this unit's bar: the rider, who was off, is on, or the other way round, by one transition.
    private static void Press(Table table, UnitEntityData unit, BlueprintAbility button, bool up, object pairs)
    {
        if (!followed)
        {
            followed = true;
            Hook(Method(ModType(pairs, "GameMountedRelationshipService"), "MountRiderOn", 3), null, nameof(WentOn));
            Hook(Method(ModType(pairs, "GameMountedRelationshipService"), "Dismount", 1), null, nameof(WentOff));
        }
        Func<string> state = () => pairs.Call("ForActor", unit)?.Get("Relationship").Get("State").ToString() ?? "Unmounted";
        string from = up ? "Unmounted" : "Mounted", to = up ? "Mounted" : "Unmounted";
        table.Check(state() == from, "the unit is " + from + " before the click, not " + state());
        transitions.Clear();
        var choice = Choice(unit);
        unit.UISettings.Slots.OfType<MechanicActionBarSlotAbility>().First(held => held.Ability != null && held.Ability.Blueprint == button).OnClick();
        // A button that asks for a target gets the rider's own animal.
        var on = unit.Descriptor.Pet;
        if (choice.Ability != null) choice.OnClick(on.View.gameObject, on.Position, 0);
        for (var left = 200; state() != to; left--) { table.Check(left > 0, "the button " + (up ? "puts the rider on" : "takes the rider off") + ", and not " + state()); Pass(table.World, 1); }
        Pass(table.World, 10);
        table.Check(state() == to && transitions.SequenceEqual(new[] { up ? "on" : "off" }), "one click is one transition: " + string.Join(", ", transitions.ToArray()));
    }

    // ---- KI12B2: the pet's link breaks in the middle of a repair of the bar ------------------------------------------------

    private const string NoPet = "no pet", OtherMaster = "the pet has another master", Stray = "the link names a stray", Taken = "no pet, its place is taken";

    [Scenario("The link to the pet breaks while the mod puts its button back: no button for another animal, and the player's bar stays as it is", NoPet, OtherMaster, Stray, Taken)]
    private static void BrokenLink(string how) => PlayBrokenLink(how);

    private const string Stale = "the repair goes on with the old link", Masterless = "the master is not asked", Wrong = "the wrong place is cleared", Forgotten = "the button's place is forgotten", Over = "a taken place is not seen";

    [Scenario("A fault in repairing the bar is noticed", Stale + In + NoPet, Stale + In + OtherMaster, Stale + In + Stray, Stale + In + Taken, Masterless + In + OtherMaster, Masterless + In + Stray,
        Wrong + In + NoPet, Wrong + In + Stray, Forgotten + In + OtherMaster, Over + In + Taken)]
    private static void BrokenLinkFault(string item)
    {
        string fault = item.Substring(0, item.IndexOf(In)), how = item.Substring(item.IndexOf(In) + In.Length);
        Judge(fault, fault == Stale || fault == Masterless ? "right after the repair: at most the ability given back before" : fault == Forgotten ? "the button is back in its place" : "the player's own arrangement stays",
            () => PlayBrokenLink(how, root =>
            {
                var host = ModType(root, "ToolbarHost");
                if (fault == Stale || fault == Masterless) Hook(Method(ModType(root, "NativeMountedControlService"), "ShouldLease"), fault == Stale ? nameof(AsBefore) : nameof(AsIfItsMaster), nameof(AsItWas));
                else if (fault == Wrong) Hook(Method(host, "ClearSlot"), nameof(AnotherPlace));
                else if (fault == Forgotten) Hook(Method(host, "BindControl"), nameof(Skipped));
                else Hook(Method(host, "ReadSlot"), null, nameof(SeemsToBeTheButton), Method(host, "ReadSlot").ReturnType);
            }));
    }

    // The link while it was whole, the frame it broke in, and the two it joined.
    private static UnitEntityData linkRider, linkPet;
    private static object petLink, masterLink;
    private static int brokeAt = -1;

    private static void SetLink(object pet, object master) { linkRider.Descriptor.Set("m_Pet", pet); linkPet.Descriptor.Set("Master", master); }
    // For the rest of the frame in which it broke, the mod decides by the link as it was.
    private static void AsBefore(UnitEntityData unit, ref Action __state)
    {
        if (unit != linkRider || brokeAt != UnityStandIn.Frame) return;
        object pet = linkRider.Descriptor.Get("m_Pet"), master = linkPet.Descriptor.Master;
        __state = () => SetLink(pet, master);
        SetLink(petLink, masterLink);
    }
    // Whoever the rider's link names counts as an animal of the rider's.
    private static void AsIfItsMaster(UnitEntityData unit, ref Action __state)
    {
        var pet = unit == linkRider ? unit.Descriptor.Pet : null;
        if (pet == null) return;
        object master = pet.Descriptor.Master;
        __state = () => pet.Descriptor.Set("Master", master);
        pet.Descriptor.Set("Master", (UnitReference)unit);
    }
    private static void AsItWas(Action __state) => __state?.Invoke();
    private static void AnotherPlace(ref int index) => index = 9;
    private static void SeemsToBeTheButton<T>(UnitEntityData unit, int index, ref T __result) { if (unit == linkRider && index == Place && brokeAt >= 0) __result = (T)Enum.Parse(typeof(T), "PublicControl"); }

    private static void PlayBrokenLink(string how, Action<object> spoil = null)
    {
        List<UnitEntityData> party; UnitEntityData stranger;
        var table = Roster(out party, out stranger);
        var world = table.World;
        // An animal the rider could ride, but not the rider's: nobody's.
        var stray = world.Animal("Stray", 4, 8, Table.Mounts["Horse"][0], Table.Mounts["Horse"].Skip(1).ToArray());
        object root = Root(world), controls = root.Get("nativeControls"), pairs = root.Get("world");
        var button = (BlueprintAbility)controls.Get("mountStateAbility");
        UnitEntityData rider = linkRider = table.Rider, pet = linkPet = table.Mount;
        FillBar(rider);
        Pass(world, 5);
        PutButton(rider, Place);
        Pass(world, 3);
        table.Check(Buttons(rider, button).SequenceEqual(new[] { Place }), "the button is where the player put it");
        petLink = rider.Descriptor.Get("m_Pet");
        masterLink = pet.Descriptor.Master;
        spoil?.Invoke(root);

        // The bar as the player wants it: every place but the button's own has to hold that very entry, or to be as empty as it was.
        var wanted = rider.UISettings.Slots.ToArray();
        var buttonAt = Place;
        Func<MechanicActionBarSlot, bool> nothing = slot => slot == null || slot is MechanicActionBarSlotEmpty;
        eachFrame = () =>
        {
            var now = rider.UISettings.Slots;
            var wrong = Enumerable.Range(0, wanted.Length).Where(at => !(at == buttonAt && nothing(wanted[at]) && OwnSlot(now[at])) && !ReferenceEquals(wanted[at], now[at]) && !(nothing(wanted[at]) && nothing(now[at]))).ToArray();
            table.Check(now.Length == wanted.Length && wrong.Length == 0, "the player's own arrangement stays, and not otherwise in " + string.Join(",", wrong));
        };
        wanted[Place] = null;
        // The mod's abilities are gone, as another mod's clean-up leaves them. While the mod gives them back, one after the other,
        // the link breaks: right after the first of them.
        string first = null;
        var logger = Engine.Field(controls.GetType(), "logger");
        var usual = logger.GetValue(controls);
        logger.SetValue(controls, new Listener(logger.FieldType, (line, error) =>
        {
            const string leased = "Native mounted control fact leased: ability=";
            if (first != null || !line.StartsWith(leased)) return;
            first = line.Substring(leased.Length).Split(';')[0];
            brokeAt = UnityStandIn.Frame;
            SetLink(how == OtherMaster ? petLink : how == Stray ? (object)(UnitReference)stray : default(UnitReference), how == OtherMaster ? (UnitReference)party[1] : masterLink);
        }).GetTransparentProxy());
        foreach (var own in Own(rider)) rider.Descriptor.Abilities.RemoveFact(own);

        // Nobody rides, has an order or has paid, whatever is left of the button and the mod's abilities and whichever animal it is tried on.
        Action<string> useless = when =>
        {
            var choice = Choice(rider);
            var ways = Own(rider).Select(fact => (Action)(() => choice.SetAbility(fact.Data))).ToList();
            if (OwnSlot(rider.UISettings.Slots[Place])) ways.Add(rider.UISettings.Slots[Place].OnClick);
            foreach (var way in ways)
                foreach (var animal in new[] { pet, stray })
                {
                    way();
                    table.Check(choice.Ability == null || !choice.OnClick(animal.View.gameObject, animal.Position, 0), when + ": nothing can be used on " + animal.UniqueId);
                    choice.DropAbility();
                }
            foreach (var unit in new[] { rider, pet, stray })
            {
                var paid = unit.CombatState.Cooldown;
                table.Check(!Table.Orders(unit).Any() && paid.StandardAction == 0 && paid.MoveAction == 0 && paid.SwiftAction == 0, when + ": " + unit.UniqueId + " has no order and paid nothing");
            }
            table.Check((int)pairs.Get("Registry").Get("OwnerCount") == 0 && Enumerable.Range(0, (int)pairs.Get("PairCount")).All(index => pairs.Call("PairAt", index).Get("Relationship").Get("State").ToString() == "Unmounted"), when + ": nobody is in a pair");
            table.Check(new[] { pet, stray }.All(unit => Own(unit).Length == 0), when + ": neither animal has a control");
            Runner.Trace(when + ": " + ways.Count + " way(s) tried, abilities " + string.Join(",", Own(rider).Select(fact => fact.Blueprint.name).ToArray()) + ", button in " + string.Join(",", Buttons(rider, button)));
        };
        // With another master the button keeps its place, unbound. Without an animal of its own the rider gives it up.
        var keeps = how == OtherMaster ? new[] { ~Place } : new int[0];

        Pass(world, 1);
        table.Check(first != null, "the link broke in the middle of the repair");
        logger.SetValue(controls, usual);
        table.Check(Own(rider).All(fact => fact.Blueprint.name == first && fact.Blueprint != button), "right after the repair: at most the ability given back before the link broke is there: " + string.Join(", ", Own(rider).Select(fact => fact.Blueprint.name).ToArray()));
        table.Check(Buttons(rider, button).All(at => at == ~Place), "right after the repair: no button is bound: " + string.Join(",", Buttons(rider, button)));
        useless("right after the repair");

        Action<string> settled = when =>
        {
            table.Check(Own(rider).Length == 0, when + ": no control is left for an animal that is not the rider's: " + string.Join(", ", Own(rider).Select(fact => fact.Blueprint.name).ToArray()));
            table.Check(Buttons(rider, button).SequenceEqual(keeps), when + ": the button " + (keeps.Length > 0 ? "keeps its place, unbound" : "is given up") + ": " + string.Join(",", Buttons(rider, button)));
            // To try an ability is to ask for a pair; the place kept for the answer is free again in the next update.
            NoPair(table, pairs);
            useless(when);
        };
        Pass(world, 1);
        settled("in the next update");

        // The player arranges the bar meanwhile: one ability moves, one goes, and in one case one takes the button's place.
        Action<int, MechanicActionBarSlot> puts = (at, slot) => { rider.UISettings.SetSlot(slot, at); wanted[at] = slot; };
        puts(41, rider.UISettings.Slots[5]);
        puts(5, new MechanicActionBarSlotEmpty { Unit = rider });
        puts(7, null);
        if (how == Taken) puts(Place, rider.UISettings.Slots[9]);
        Pass(world, 5);
        settled("after the player's changes");

        SetLink(petLink, masterLink);
        table.Check(rider.Descriptor.Pet == pet && pet.Descriptor.Master.Value == rider, "the link is whole again");
        Pass(world, 5);
        table.Check(Facts(rider, button) == 1, "the control is there once: " + Facts(rider, button));
        if (keeps.Length > 0) table.Check(Buttons(rider, button).SequenceEqual(new[] { Place }), "the button is back in its place, bound to the live control: " + string.Join(",", Buttons(rider, button)));
        else
        {
            table.Check(Buttons(rider, button).Length == 0, "the button given up stays away: " + string.Join(",", Buttons(rider, button)));
            buttonAt = 45;
            rider.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = rider, Ability = rider.Descriptor.Abilities.GetAbility(button).Data }, buttonAt);
            Pass(world, 5);
            table.Check(Buttons(rider, button).SequenceEqual(new[] { buttonAt }), "it stays where the player puts it now");
        }
        Press(table, rider, button, true, pairs);
        OnePair(table, pairs, rider, pet);
        eachFrame = () => { };
    }

    // ---- The game's markers ------------------------------------------------------------------------------------------------

    // The markers of some units, from before the first one exists: every placement by the game, and what is to be seen after each frame.
    private sealed class Markers
    {
        private sealed class Sight
        {
            public UnitEntityData Unit;
            public UnitMoveTo Order;
            public ClickPointerPrefab Marker;
            public Vector3 At;
            public int Frame;
            public bool Visible;
        }

        private static readonly List<Sight> placed = new List<Sight>();
        private readonly List<Sight> seen = new List<Sight>();
        private readonly UnitEntityData[] units;
        private static ClickPointerManager Game => ClickPointerManager.Instance;

        public Markers(params UnitEntityData[] units)
        {
            this.units = units;
            foreach (var unit in units) Game.UnitMarks.Remove(unit);
            Game.PointerPrefab = UnityStandIn.AddAsleep<ClickPointerPrefab>(new GameObject("a marker"));
            Hook(typeof(ClickPointerManager).GetMethod("AddPointer"), null, nameof(WasPlaced));
        }

        // The order whose marker the game shows for the unit: the move under way, or the first one that waits.
        private static UnitMoveTo Current(UnitEntityData unit) => unit.Commands.Move ?? unit.Commands.Queue.OfType<UnitMoveTo>().FirstOrDefault();

        private static Sight Now(UnitEntityData unit)
        {
            Game.UnitMarks.TryGetValue(unit, out var marker);
            return new Sight { Unit = unit, Order = Current(unit), Marker = marker, At = marker == null ? Vector3.zero : marker.transform.position, Frame = UnityStandIn.Frame, Visible = marker != null && marker.IsVisible };
        }

        public static void Place(UnitEntityData unit) => placed.Add(Now(unit));

        // The game's own look at its markers, each frame, and then the player's.
        public void Look()
        {
            UnityStandIn.Message(Game, "Update");
            foreach (var unit in units) seen.Add(Now(unit));
        }

        // The one marker of this order, or of several to the same place: put there for these alone (again each time the game plans the way
        // anew), and from then on seen there in every frame in which one of them is the unit's order, and in no other.
        public void Belongs(Table table, UnitEntityData unit, params UnitMoveTo[] orders)
        {
            var whose = unit.UniqueId + "'s marker ";
            var mine = placed.Where(place => place.Unit == unit).ToArray();
            table.Check(mine.Length > 0 && mine.All(place => orders.Contains(place.Order) && place.Marker == mine[0].Marker && (place.At - orders[0].Target).magnitude < 0.01f), whose + "is placed for its own order alone: " + string.Join("; ", mine.Select(place => "frame " + place.Frame + " at " + place.At + (orders.Contains(place.Order) ? "" : " for another")).ToArray()));
            var all = seen.Where(sight => sight.Unit == unit).ToArray();
            var wrong = all.FirstOrDefault(sight => sight.Visible != (sight.Frame >= mine[0].Frame && orders.Contains(sight.Order)) || sight.Visible && (sight.Marker != mine[0].Marker || sight.At != mine[0].At));
            table.Check(wrong == null, whose + "is seen at its place exactly while its order lasts" + (wrong == null ? "" : ", not in frame " + wrong.Frame + ": " + wrong.Visible + " at " + wrong.At));
            var shown = all.Where(sight => sight.Visible).ToArray();
            table.Check(shown.Length > 5, whose + "is seen at all");
            Runner.Trace(whose + "was placed in frame " + string.Join(", ", mine.Select(place => place.Frame.ToString()).ToArray()) + " and seen in " + shown.First().Frame + " to " + shown.Last().Frame + " of " + all.First().Frame + " to " + all.Last().Frame);
        }

        public void Never(Table table, UnitEntityData unit)
        {
            table.Check(!placed.Any(place => place.Unit == unit) && !seen.Any(sight => sight.Unit == unit && sight.Visible), unit.UniqueId + "'s marker is never placed nor seen");
        }
    }

    private static void WasPlaced(UnitEntityData unit) => Markers.Place(unit);
    private static Func<UnitEntityData, UnitCommand> Owed(object root) => unit => (UnitCommand)Method(ModType(root, "MountedDestinationMarkers"), "QualifyingCommand").Invoke(null, new object[] { unit });
    private static Func<UnitEntityData, UnitCommand, bool> PlacedFor(object root) => (unit, command) => (bool)Method(ModType(root, "MountedDestinationMarkers"), "PlacedFor").Invoke(null, new object[] { unit, command, 0 });

    // Faults in what the game shows, after its own look: of whose marker, and when.
    private static UnitEntityData spoiled;
    private static Func<bool> spoils;
    private static bool spoiledTo;
    private static void Spoils()
    {
        if (spoils != null && ClickPointerManager.Instance.UnitMarks.TryGetValue(spoiled, out var marker) && spoils()) marker.SetVisible(spoiledTo);
    }
    private static void Spoil(UnitEntityData unit, bool visible, Func<bool> when)
    {
        spoiled = unit; spoiledTo = visible; spoils = when;
        Hook(Method(typeof(ClickPointerManager), "Update", 0), null, nameof(Spoils));
    }

    // ---- KI12B3: markers in a fight ----------------------------------------------------------------------------------------

    private const string InTurns = "in turns", RealTime = "in real time", Stopped = "in real time, stopped";

    [Scenario("In a fight the pair has one marker, for its own order and as long as that lasts; the others keep theirs", InTurns, RealTime, Stopped)]
    private static void MarkersInAFight(string how) => PlayMarkersInAFight(how);

    private const string Flickers = "another one's marker is gone for a frame", Both = "the rider gets a marker, too", Stays = "the marker stays when the order is over";

    [Scenario("A fault in the markers of a fight is noticed", Flickers + In + InTurns, Flickers + In + RealTime, Flickers + In + Stopped, Both + In + InTurns, Both + In + RealTime, Stays + In + InTurns, Stays + In + RealTime, Stays + In + Stopped)]
    private static void MarkersInAFightFault(string item)
    {
        string fault = item.Substring(0, item.IndexOf(In)), how = item.Substring(item.IndexOf(In) + In.Length);
        Judge(fault, fault == Flickers ? "Friend's marker is seen at its place exactly while" : fault == Both ? "Rider's marker is never placed nor seen" : "Mount's marker is seen at its place exactly while", () => PlayMarkersInAFight(how, (table, friend) =>
        {
            var frames = 0;
            if (fault == Flickers) Spoil(friend, false, () => table.Mount.Commands.Move != null && ++frames == 4);
            else if (fault == Stays) Spoil(table.Mount, true, () => true);
            else Hook(typeof(ClickPointerManager).GetMethod("AddPointer"), null, nameof(AlsoForTheRider));
        }));
    }

    private static void AlsoForTheRider(ClickPointerManager __instance, Vector3 clickEventWorldPosition, UnitEntityData unit)
    {
        if (unit.UniqueId == "Mount") __instance.AddPointer(clickEventWorldPosition, Game.Instance.State.Units.First(other => other.UniqueId == "Rider"));
    }

    private static void PlayMarkersInAFight(string how, Action<Table, UnitEntityData> spoil = null)
    {
        var table = new Table();
        var root = Root(table.World);
        var friend = table.Companion("Friend", 0, 6);
        var enemy = table.World.Enemy("Enemy", 60, 60);
        var markers = new Markers(table.Rider, table.Mount, friend, enemy);
        var fights = false;
        spoil?.Invoke(table, friend);
        table.Watch = () =>
        {
            markers.Look();
            table.Check(!fights || Game.Instance.Player.IsInCombat && TurnBased.Controllers.CombatController.IsInTurnBasedCombat() == (how == InTurns), "the fight goes on");
        };
        // The friend is on a way of their own that outlasts the pair's.
        table.Select(friend);
        table.Walk(0, 40);
        table.Seconds(0.5);
        UnitMoveTo before = friend.Commands.Move, theirs = before;
        table.Check(theirs != null, "the friend walks");
        if (how == InTurns)
        {
            // A fight in turns ends that walk. The same order once more waits for the friend's turn, and the game shows its marker meanwhile.
            table.Fight(table.Rider, table.Mount, friend, enemy);
            table.Check(before.IsFinished, "the friend's walk ends with the beginning of the turns");
            table.Gives(friend, theirs = new UnitMoveTo(new Vector3(0, 0, 40), 0.3f) { CreatedByPlayer = true });
        }
        else table.World.FightInRealTime(table.Rider, table.Mount, friend, enemy);
        fights = true;
        table.Select(table.Rider);
        table.Frames(1);
        if (how == InTurns) table.ClickGround(7, 0); else table.Walk(7, 0);
        table.Until(() => table.Mount.Commands.Move != null && table.Mount.Position.x > 3, 5, "the mount walks");
        var order = table.Mount.Commands.Move;
        table.Check(Owed(root)(table.Mount) == order && PlacedFor(root)(table.Mount, order) && Owed(root)(table.Rider) == null && Owed(root)(friend) == theirs && PlacedFor(root)(friend, before), "the mod knows whose markers these are");
        if (how == Stopped) table.Stop(); else table.Until(() => order.IsFinished, 8, "the mount's order ends");
        table.Seconds(1);
        // Stopped is not the same as there.
        table.Check(order.IsFinished && (order.Result == UnitCommand.ResultType.Success) == (how != Stopped) && (table.DistanceTo(7, 0) < 0.6f) == (how != Stopped), "the order ends " + (how == Stopped ? "on its way" : "at its destination") + ": " + order.Result);
        table.Check(friend.Commands.Move == theirs && Owed(root)(table.Mount) == null, "the friend's order still lasts, the pair's does not");
        markers.Belongs(table, friend, before, theirs);
        markers.Belongs(table, table.Mount, order);
        markers.Never(table, table.Rider);
        markers.Never(table, enemy);
        table.Check(!ErrorLog.Lines.Any(line => line.Contains(Told)), "the mod has nothing to tell about the markers: " + ErrorLog.Lines.FirstOrDefault(line => line.Contains(Told)));
    }

    // ---- KI12B3: the observer in a fight -----------------------------------------------------------------------------------

    private const string Told = "Mounted marker observation";
    private const string Rests = "the observer rests in a fight", Repeats = "each look tells it again";

    [Scenario("In a fight the observer tells of a marker nobody ordered: once, of the right order, and no longer when that is over", RealTime, InTurns)]
    private static void ObserverTells(string how) => PlayObserverTells(how);

    [Scenario("A fault in the observer of a fight is noticed", Rests + In + RealTime, Rests + In + InTurns, Repeats + In + RealTime, Repeats + In + InTurns)]
    private static void ObserverTellsFault(string item)
    {
        string fault = item.Substring(0, item.IndexOf(In)), how = item.Substring(item.IndexOf(In) + In.Length);
        Judge(fault, fault == Rests ? "the observer tells of it: 0" : "and does not repeat it", () => PlayObserverTells(how, observer => Hook(Method(observer.GetType(), "Observe", 0), fault == Rests ? nameof(NotInAFight) : nameof(ForgetsWhatItTold))));
    }

    private static bool NotInAFight() => !Game.Instance.Player.IsInCombat;
    private static void ForgetsWhatItTold(object __instance) => ((System.Collections.IDictionary)__instance.Get("markerReported")).Clear();

    private static void PlayObserverTells(string how, Action<object> spoil = null)
    {
        var table = new Table();
        var observer = Root(table.World).Get("explorationObserver");
        var enemy = table.World.Enemy("Enemy", 60, 60);
        var markers = new Markers(table.Rider, table.Mount);
        var fights = false;
        table.Watch = () => { markers.Look(); table.Check(!fights || Game.Instance.Player.IsInCombat, "the fight goes on"); };
        if (how == InTurns) table.Fight(table.Rider, table.Mount, enemy); else table.World.FightInRealTime(table.Rider, table.Mount, enemy);
        fights = true;
        if (how == InTurns)
        {
            // In the rider's turn such a move only waits: it shows the marker of the pair's last walk.
            table.ClickGround(3, 0);
            table.Until(() => table.Came(table.Mount) > 1 && table.Idle, 5, "the pair walks first");
        }
        spoil?.Invoke(observer);
        System.Collections.IDictionary seen = (System.Collections.IDictionary)observer.Get("markerSeen"), reported = (System.Collections.IDictionary)observer.Get("markerReported");
        Func<string[]> told = () => ErrorLog.Lines.Where(line => line.Contains(Told)).ToArray();
        table.Seconds(1);
        table.Check(told().Length == 0, "there is nothing to tell yet");
        for (var time = 1; time <= 2; time++)
        {
            // A move that no player ordered and that asks for a marker all the same: what the mod itself never gives its mount.
            table.Send(table.Mount, 30, time * 10);
            var order = table.Mount.Commands.Move;
            table.Seconds(0.5);
            table.Check(!order.IsFinished && Table.Orders(table.Mount).Contains(order), "the mount has the order");
            table.Check(told().Length >= time, "the observer tells of it: " + (told().Length - time + 1) + " new line(s)");
            var line = told().Last();
            var mount = line.Substring(line.IndexOf("; mount={")).Split('}')[0];
            table.Check(line.Contains(Told + ": InternalMoveRequestsMarker; ") && line.Contains("; riderId=Rider; mountId=Mount; ") && line.Contains("; combat=True; ") && line.Contains("; rider={entry=False;") &&
                mount.Contains(";visible=True;") && mount.Contains(";command=UnitMoveTo#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(order).ToString("x") + ";executor=Mount;target=(30.00,0.00," + time + "0.00);") && mount.Contains(";placedForCommand=" + (how == RealTime) + ";"), "of this very order: " + line);
            var looked = (float)observer.Get("nextSample");
            table.Seconds(2);
            table.Check((float)observer.Get("nextSample") > looked + 1 && !order.IsFinished && seen.Contains(order) && seen.Count == 1, "it still looks, and the order still lasts");
            table.Check(told().Length == time, "and does not repeat it: " + told().Length + " lines");
            table.Check(reported.Count == 1, "because it remembers the line");
            table.Mount.Commands.InterruptAll(command => command == order);
            table.Seconds(0.5);
            table.Check(seen.Count == 0 && reported.Count == 0 && told().Length == time, "when the order is over nothing of it is kept, and nothing is told");
        }
    }

    // The same fight, written down frame by frame, with the observer as it is, switched off, and spoiled.
    private const string With = "with the observer", Without = "without the observer", Meddling = "with an observer that makes the mount pay", Striking = "with an observer that strikes";

    [Scenario("One written fight", With, Without, Meddling, Striking)]
    private static void Written(string observer) => PlayWritten(observer, observer == With || observer == Without);

    [Scenario("The same wrong payment or blow in both fights is noticed", Meddling, Striking)]
    private static void WrittenFault(string observer) => Judge(observer, observer == Meddling ? "the mount pays for its way and nothing else" : "the rider strikes once and nobody else does", () => PlayWritten(observer, true));

    private static void PlayWritten(string observer, bool judged)
    {
        // Before the mod loads: what it hooks is compiled then.
        Restart.Install();
        var table = new Table();
        var root = Root(table.World);
        var enemy = table.World.Enemy("Enemy", 12, 0);
        Restart.Rolls rolls;
        Restart.Meet(table, enemy, out rolls);
        writtenTable = table;
        struck = () => rolls.All.Count > 0;
        victim = enemy;
        if (observer != With) Hook(Method(ModType(root, "MountedExplorationObserver"), "Update", 0), observer == Without ? nameof(Skipped) : observer == Meddling ? nameof(Meddles) : nameof(Strikes));
        var seen = (System.Collections.IDictionary)root.Get("explorationObserver").Get("markerSeen");
        // An order is named by its place in the order of their appearance: that is the same in two processes.
        var orders = new List<UnitCommand>();
        Func<UnitCommand, string> named = order =>
        {
            if (!orders.Any(known => ReferenceEquals(known, order))) orders.Add(order);
            return "#" + orders.FindIndex(known => ReferenceEquals(known, order)) + " " + order.GetType().Name + (order.IsStarted ? "*" : "") + " " + (order.TargetUnit?.UniqueId ?? order.Target?.Point.ToString());
        };
        table.Watch = () =>
        {
            UnityStandIn.Message(ClickPointerManager.Instance, "Update");
            var line = "ORDER|" + UnityStandIn.Frame + "|" + (table.Turn == null ? "nobody" : table.Turn.Unit.UniqueId + " " + table.Turn.Status);
            foreach (var unit in new[] { table.Rider, table.Mount, enemy })
            {
                var spent = unit.CombatState.Cooldown;
                line += "|" + unit.UniqueId + " " + unit.Position.x.ToString("F3") + " " + unit.Position.z.ToString("F3") + " " + spent.StandardAction.ToString("F3") + "/" + spent.MoveAction.ToString("F3") + "/" + spent.SwiftAction.ToString("F3") + "/" + unit.CombatState.AttackOfOpportunityCount + " " +
                    string.Join("+", Table.Orders(unit).Select(named).ToArray());
            }
            Runner.Trace(line + "|" + string.Join(",", rolls.All.ToArray()));
            sampled |= table.Mount.Commands.Move is UnitMoveTo walking && seen.Contains(walking);
        };
        table.Fight(table.Rider, table.Mount, enemy);
        Action<string, int> paid = (when, blows) =>
        {
            if (!judged) return;
            float way = Table.Walked(table.Mount), owes = table.CostOf(table.Came(table.Mount));
            table.Check(Math.Abs(way - owes) < 0.03f && Table.Standard(table.Mount) == 0, when + ": the mount pays for its way and nothing else: " + way + " for " + owes);
            table.Check(rolls.All.SequenceEqual(Enumerable.Repeat("Rider>Enemy", blows)), when + ": the rider strikes once and nobody else does: " + string.Join(", ", rolls.All.ToArray()));
            table.Check(Table.Standard(table.Rider) == blows * 6 && Table.Walked(table.Rider) == 0, when + ": the rider pays for the blow: " + Table.Standard(table.Rider) + " and " + Table.Walked(table.Rider));
        };
        var taken = table.ClickGround(4, 2);
        table.Frames(5);
        var walk = table.Mount.Commands.Move;
        table.Check(taken() && walk != null, "the walk is ordered");
        table.Until(() => walk.IsFinished && table.Idle, 5, "the walk ends");
        table.Check(walk.Result == UnitCommand.ResultType.Success && table.DistanceTo(4, 2) < 0.6f, "the walk leads there: " + walk.Result);
        table.Check(observer == With == sampled, "the observer saw the walk, or did not look");
        paid("after the walk", 0);
        table.Attack(enemy);
        table.Until(() => rolls.All.Count > 0, 5, "the rider strikes");
        table.Seconds(3);
        paid("after the blow", 1);
    }

    private static Table writtenTable;
    private static Func<bool> struck;
    private static UnitEntityData victim;
    private static bool sampled, twice;
    private static bool Meddles() { writtenTable.Mount.CombatState.Cooldown.MoveAction += 0.002f; return false; }
    private static bool Strikes()
    {
        if (!struck() || twice) return false;
        twice = true;
        Kingmaker.RuleSystem.Rulebook.Trigger(new Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon(writtenTable.Rider, victim, writtenTable.Rider.Body.PrimaryHand.Weapon, 0));
        return false;
    }

    [Scenario("The observer changes neither the order of a fight nor what it costs", AsItIs, Meddling, Striking)]
    private static void ObserverChangesNothing(string fault) => Judge(fault, "both fights are the same", () =>
    {
        Func<string, string[]> fight = observer => Runner.Child("Overhead.Written:" + observer).Split('\n').Where(line => line.Contains("ORDER|")).Select(line => line.Trim()).ToArray();
        string[] with = fight(With), other = fight(fault == AsItIs ? Without : fault);
        if (with.Length < 100) throw new CheckFailed("too little was written: " + with.Length + " frames");
        var at = Enumerable.Range(0, Math.Min(with.Length, other.Length)).Where(frame => with[frame] != other[frame]).Select(frame => (int?)frame).FirstOrDefault();
        if (at != null || with.Length != other.Length) throw new CheckFailed("both fights are the same, frame " + at + ":\n    " + (at == null ? with.Length + " and " + other.Length + " frames" : with[at.Value] + "\n    " + other[at.Value]));
        Runner.Trace("the same in " + with.Length + " frames");
    });

    // ---- KI12B4: a marked move waits behind an unmarked one ----------------------------------------------------------------

    private const string Turn = "it gets its turn", Waiting = "it is taken back while it waits", OnItsWay = "it is taken back on its way";

    [Scenario("A marked move waits behind an unmarked one: its marker comes with it, belongs to it and goes once", Turn, Waiting, OnItsWay)]
    private static void MarkerWaits(string what) => PlayMarkerWaits(what);

    private const string Early = "the waiting move gets its marker at once", Mistaken = "the waiting move is taken for the one under way", Unwritten = "a placement is not written down", Deaf = "the taking back is not heard";

    [Scenario("A fault in the marker of a waiting move is noticed", Early + In + Turn, Early + In + Waiting, Early + In + OnItsWay, Mistaken + In + Turn, Unwritten + In + Turn, Deaf + In + Waiting, Stays + In + Turn, Stays + In + OnItsWay)]
    private static void MarkerWaitsFault(string item)
    {
        string fault = item.Substring(0, item.IndexOf(In)), what = item.Substring(item.IndexOf(In) + In.Length);
        var noticed = fault == Mistaken ? "no marker is owed while the unmarked move is under way" : fault == Unwritten ? "the mod knows the marker for this very move" : fault == Deaf ? "the move taken back is gone" :
            fault == Stays ? "Mount's marker is seen at its place exactly while" : what == Waiting ? "Mount's marker is never placed nor seen" : "Mount's marker is placed for its own order alone";
        Judge(fault, noticed, () => PlayMarkerWaits(what, (root, mount) =>
        {
            var markers = ModType(root, "MountedDestinationMarkers");
            if (fault == Early) Hook(Method(typeof(UnitCommands), "AddToQueueInternal"), null, nameof(MarkedAtOnce));
            else if (fault == Mistaken) Hook(Method(markers, "QualifyingCommand"), nameof(TheWaitingOne));
            else if (fault == Unwritten) Hook(Method(markers, "RecordPlacement"), nameof(Skipped));
            else if (fault == Deaf) Hook(typeof(UnitCommands).GetMethod("InterruptAll", new[] { typeof(Func<UnitCommand, bool>) }), nameof(Skipped));
            else Spoil(mount, true, () => true);
        }));
    }

    private static void MarkedAtOnce(UnitCommand cmd) { if (cmd is UnitMoveTo move) ClickPointerManager.Instance.AddPointer(move.Target, cmd.Executor); }
    private static bool TheWaitingOne(UnitEntityData unit, ref UnitCommand __result)
    {
        __result = unit?.Commands.Queue.OfType<UnitMoveTo>().FirstOrDefault(move => move.ShowTargetMarker) ?? (unit?.Commands.Move is UnitMoveTo now && now.ShowTargetMarker && !now.IsFinished ? now : null);
        return false;
    }

    private static void PlayMarkerWaits(string what, Action<object, UnitEntityData> spoil = null)
    {
        var table = new Table();
        var root = Root(table.World);
        var seen = (System.Collections.IDictionary)root.Get("explorationObserver").Get("markerSeen");
        var owed = Owed(root);
        var placedFor = PlacedFor(root);
        var mount = table.Mount;
        var markers = new Markers(table.Rider, mount);
        table.Watch = markers.Look;
        spoil?.Invoke(root, mount);

        UnitMoveTo unmarked = new UnitMoveTo(new Vector3(8, 0, 0), 0.3f) { ShowTargetMarker = false }, marked = new UnitMoveTo(new Vector3(8, 0, 8), 0.3f) { CreatedByPlayer = true };
        mount.Commands.Run(unmarked);
        table.Until(() => mount.Position.x > 1.5f, 3, "the unmarked move is under way");
        // The game's own way into the queue, and out of it below: both pass the mod's hooks.
        mount.Commands.AddToQueue(marked);
        table.Seconds(0.3);
        table.Check(mount.Commands.Move == unmarked && !unmarked.IsFinished && mount.Commands.Queue.Count == 1 && mount.Commands.Queue.Single() == marked && marked.Executor == mount && !marked.IsStarted, "the unmarked move goes on and the marked one waits");
        table.Check(owed(mount) == null && !placedFor(mount, marked) && !seen.Contains(marked), "no marker is owed while the unmarked move is under way");
        Action takeBack = () => mount.Commands.InterruptAll(command => command == marked);
        if (what == Waiting)
        {
            takeBack();
            table.Frames(1);
            table.Check(marked.IsFinished && marked.Result == UnitCommand.ResultType.Interrupt && mount.Commands.Queue.Count == 0 && mount.Commands.Move == unmarked && !unmarked.IsFinished, "the move taken back is gone, and the first one goes on");
            table.Until(() => unmarked.IsFinished, 10, "the unmarked move ends");
            table.Seconds(1);
            table.Check(unmarked.Result == UnitCommand.ResultType.Success && table.DistanceTo(8, 0) < 0.6f && !marked.IsStarted && !placedFor(mount, marked), "the first one arrives, and the other never begins");
            markers.Never(table, mount);
        }
        else
        {
            table.Until(() => mount.Commands.Move == marked, 10, "the marked move gets its turn");
            table.Check(unmarked.IsFinished && unmarked.Result == UnitCommand.ResultType.Success && mount.Commands.Queue.Count == 0, "after the unmarked one has arrived");
            table.Until(() => mount.Position.z > 2, 3, "the marked move is under way");
            table.Check(owed(mount) == marked && placedFor(mount, marked) && !placedFor(mount, unmarked) && seen.Count == 1 && seen.Contains(marked), "the mod knows the marker for this very move");
            if (what == OnItsWay) takeBack(); else table.Until(() => marked.IsFinished, 10, "the marked move ends");
            table.Seconds(1);
            table.Check(marked.Result == (what == OnItsWay ? UnitCommand.ResultType.Interrupt : UnitCommand.ResultType.Success) && (table.DistanceTo(8, 8) < 0.6f) == (what != OnItsWay), "it ends " + (what == OnItsWay ? "on its way" : "at its destination") + ": " + marked.Result);
            markers.Belongs(table, mount, marked);
        }
        table.Check(seen.Count == 0 && owed(mount) == null, "and nothing of it is remembered");
        markers.Never(table, table.Rider);
        table.Watch = () => { };
        table.NextOrderWorks();
    }
}
