using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using UnityEngine;

// The four cases that the change to the mod's own updates (#172, 0.3.8) left without a test. Each is played as the mod is, and
// then with one fault put into the mod for this one process: the same checks have to notice it.
static partial class Overhead
{
    private const string AsItIs = "as it is";

    // Plays the case. With a fault it must fail, and with exactly the check that is meant to notice.
    private static void Judge(string fault, string noticed, Action play)
    {
        if (fault == AsItIs) { play(); return; }
        try { play(); }
        catch (CheckFailed found)
        {
            Runner.Trace("noticed: " + found.Message);
            if (!found.Message.Contains(noticed)) throw new CheckFailed("the fault was noticed by another check than '" + noticed + "': " + found.Message);
            ErrorLog.Errors.Clear();
            return;
        }
        throw new CheckFailed("the fault passed unnoticed: " + fault);
    }

    private static void Fault(MethodInfo method, string with)
    {
        if (method == null) throw new CheckFailed("the mod has no such method to spoil: " + with);
        HarmonyInstance.Create("kmc.tests.deferred." + with).Patch(method, new HarmonyMethod(typeof(Overhead).GetMethod(with, BindingFlags.Static | BindingFlags.NonPublic)));
    }

    private static MethodInfo Method(Type type, string name, int parameters = -1) =>
        type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(method => method.Name == name && (parameters < 0 || method.GetParameters().Length == parameters));

    // ---- KI12B1: the rider and the pet are other objects under the same ids -------------------------------------------------

    [Scenario("Rider and pet are replaced together under the same ids: pair, action bar and button follow the new ones",
        "on foot", "riding", "on foot, a load", "riding, a load")]
    private static void SameIds(string when) => PlaySameIds(when);

    [Scenario("A fault in following replaced units is noticed", "a roster compared by ids", "a departure that is missed", "an end nobody hears of")]
    private static void SameIdsFault(string fault)
    {
        var roster = fault == "a roster compared by ids";
        Judge(fault, roster ? "the new rider has the button" : fault == "a departure that is missed" ? "the old rider keeps no button" : "the mod reports no error", () => PlaySameIds(fault == "an end nobody hears of" ? "riding" : "on foot", () =>
        {
            object root = Root(world0);
            if (roster) Fault(Method(ModType(root, "ToolbarRoster"), "Same"), nameof(SameById));
            else if (fault == "a departure that is missed") foreach (var write in new[] { "ClearSlot", "RemoveManagedFacts" }) Fault(Method(ModType(root, "ToolbarHost"), write), nameof(Skipped));
            else Fault(Method(ModType(root, "MountedLifecycleSubscriber"), "HandleUnitDestroyed"), nameof(Skipped));
        }));
    }

    private static GameWorld world0;
    private static bool SameById(List<object> one, List<object> other, ref bool __result)
    {
        Func<object, object> id = entry => entry is UnitEntityData unit ? unit.UniqueId : entry;
        __result = one.Select(id).SequenceEqual(other.Select(id));
        return false;
    }
    private static bool Skipped() => false;

    private static readonly List<UnitUISettings> written = new List<UnitUISettings>();
    private static void WroteTo(UnitUISettings __instance) => written.Add(__instance);

    private static void PlaySameIds(string when, Action spoil = null)
    {
        List<UnitEntityData> party; UnitEntityData stranger;
        var table = Roster(out party, out stranger);
        var world = world0 = table.World;
        object root = Root(world), controls = root.Get("nativeControls"), pairs = root.Get("world");
        var button = (BlueprintAbility)controls.Get("mountStateAbility");
        UnitEntityData rider = table.Rider, pet = table.Mount;
        FillBar(rider);
        Pass(world, 5);
        // The player keeps the button in a place of their own choice.
        const int place = 30;
        var was = Array.FindIndex(rider.UISettings.Slots, OwnSlot);
        table.Check(was >= 0, "the first rider has the button");
        rider.UISettings.SetSlot(rider.UISettings.Slots[was], place);
        rider.UISettings.SetSlot(null, was);
        Pass(world, 3);
        table.Check(Buttons(rider, button).SequenceEqual(new[] { place }), "it is where the player put it: " + string.Join(",", Buttons(rider, button)));
        if (when.StartsWith("riding")) Press(table, rider, button, true, pairs);
        Pass(world, 3);
        var rows = controls.Call("CapturePersistentSlots", false, true);
        var known = (int)pairs.Get("PairCount");
        spoil?.Invoke();

        world.End(rider);
        world.End(pet);
        UnitEntityData newRider = world.Again(rider), newPet = world.Again(pet, Table.Mounts["Horse"].Skip(1).ToArray());
        table.Check(newRider != rider && newPet != pet && newRider.UniqueId == rider.UniqueId && newPet.UniqueId == pet.UniqueId, "both are other objects under the same ids");
        if (when.EndsWith("a load")) world.AnotherPlayer(); else Game.Instance.Player.InvalidateCharacterLists();
        newPet.Descriptor.SetMaster(newRider);
        newRider.Descriptor.Progression.Features.AddFeature((Kingmaker.Blueprints.Classes.BlueprintFeature)root.Get("horseCompanion").Get("horseFeature"));
        // A save holds no button, only the mod's own rows about it; without one the bar comes along as it was, bound to the old unit's abilities.
        FillBar(newRider);
        if (!when.EndsWith("a load")) newRider.UISettings.Slots[place] = new MechanicActionBarSlotAbility { Ability = ((MechanicActionBarSlotAbility)rider.UISettings.Slots[place]).Ability, Unit = newRider };
        table.Check(newRider.Descriptor.Pet == newPet && new[] { newRider, newPet }.All(unit => Game.Instance.Player.PartyCharacters.Any(member => member.Value == unit)), "the party holds the new two");

        // The mod takes its own button and abilities off the old two once, in its next update, and leaves everything else on them.
        // After that nothing may be written to them.
        var old = new[] { rider, pet }.ToDictionary(unit => unit, Kept);
        HarmonyInstance.Create("kmc.tests.written").Patch(typeof(UnitUISettings).GetMethod("SetSlot"), new HarmonyMethod(typeof(Overhead).GetMethod(nameof(WroteTo), BindingFlags.Static | BindingFlags.NonPublic)));
        if (when.EndsWith("a load")) controls.Call("RestorePersistentSlots", rows, true);
        Pass(world, 5);
        table.Check(Facts(newRider, button) == 1 && Buttons(newRider, button).SequenceEqual(new[] { place }), "the new rider has the button once, in its place: " + Facts(newRider, button) + " in " + string.Join(",", Buttons(newRider, button)));
        table.Check(Facts(newPet, button) == 0, "the pet has none");
        table.Check(ErrorLog.Errors.Count == 0, "the mod reports no error: " + ErrorLog.Errors.FirstOrDefault());
        foreach (var unit in old.Keys.ToArray())
        {
            var now = Kept(unit);
            table.Check(unit.UISettings.Slots == null || !unit.UISettings.Slots.Any(OwnSlot), "the old rider keeps no button");
            table.Check(Own(unit).Length == 0 && now.SequenceEqual(old[unit]), "the old one loses nothing else");
            old[unit] = now;
        }
        written.Clear();
        Action<string> pairsHold = at =>
        {
            var everywhere = Enumerable.Range(0, (int)pairs.Get("PairCount")).Select(index => pairs.Call("PairAt", index).Get("Relationship")).ToArray();
            table.Check(everywhere.All(pair => !old.Keys.Any(unit => unit == (UnitEntityData)pair.Get("Rider") || unit == (UnitEntityData)pair.Get("Mount"))), at + ": no pair keeps an old unit");
            table.Check(old.Keys.All(unit => pairs.Call("ForActor", unit) == null), at + ": the old units lead to no pair");
        };
        pairsHold("after the replacement");
        Press(table, newRider, button, true, pairs);
        object riderPair = pairs.Call("ForActor", newRider), petPair = pairs.Call("ForActor", newPet);
        table.Check(riderPair != null && riderPair == petPair && riderPair.Get("Relationship").Get("Rider") == newRider && riderPair.Get("Relationship").Get("Mount") == newPet, "the live pair is the new two");
        var mounted = Enumerable.Range(0, (int)pairs.Get("PairCount")).Count(index => pairs.Call("PairAt", index).Get("Relationship").Get("State").ToString() == "Mounted");
        table.Check(mounted == 1, "there is one mounted pair, not " + mounted);
        pairsHold("riding again");
        Pass(world, 20);
        table.Check(Facts(newRider, button) == 1 && Buttons(newRider, button).SequenceEqual(new[] { place }), "the button is still there once");
        Press(table, newRider, button, false, pairs);
        table.Check(!written.Contains(rider.UISettings) && !written.Contains(pet.UISettings), "no slot of an old unit is written");
        foreach (var unit in old) table.Check(Kept(unit.Key).SequenceEqual(unit.Value), "nothing is written to the old " + (unit.Key == rider ? "rider" : "pet"));
        Runner.Trace("pairs known before " + known + ", now " + pairs.Get("PairCount"));
    }

    private static int Facts(UnitEntityData unit, BlueprintAbility button) => unit.Descriptor.Abilities.Enumerable.Count(fact => fact.Blueprint == button);

    // The places where the unit's bar holds the button with the unit's own live ability.
    private static int[] Buttons(UnitEntityData unit, BlueprintAbility button)
    {
        var fact = unit.Descriptor.Abilities.GetAbility(button);
        return unit.UISettings.Slots.Select((slot, at) => new { slot, at }).Where(entry => entry.slot is MechanicActionBarSlotAbility held && held.Ability != null && held.Ability.Blueprint == button)
            .Select(entry => { var held = (MechanicActionBarSlotAbility)entry.slot; return fact != null && ReferenceEquals(held.Ability, fact.Data) && held.Unit == unit && held.Ability.Caster.Unit == unit ? entry.at : -1 - entry.at; }).ToArray();
    }

    // Time goes on. The table watches its first rider, who may be gone here.
    private static void Pass(GameWorld world, int frames)
    {
        for (var frame = 0; frame < frames; frame++) { world.Frame(); Game.Instance.AbilityExecutor.Tick(); }
    }
    private static void Pass(Table table, Func<bool> reached, double seconds, string what)
    {
        for (var left = seconds; !reached(); left -= GameWorld.FrameSeconds) { table.Check(left > 0, "not within " + seconds + " s: " + what); Pass(table.World, 1); }
    }

    // What a unit consists of as far as the mod ever writes to one.
    private static List<object> Kept(UnitEntityData unit)
    {
        var all = new List<object>();
        foreach (System.Collections.IEnumerable part in new System.Collections.IEnumerable[] { unit.UISettings.Slots, unit.Descriptor.Abilities.RawFacts, unit.Descriptor.Buffs.RawFacts, unit.Commands.Raw, unit.Commands.Queue, unit.Stats.AC.Modifiers })
        {
            all.Add(part == null);
            // Without the mod's own: a button of the mod counts as the empty place it leaves.
            if (part != null) all.AddRange(part.Cast<object>().Where(entry => !(entry is Ability own && own.Blueprint.name.StartsWith("KMC_")))
                .Select(entry => entry is MechanicActionBarSlotEmpty || entry is MechanicActionBarSlot slot && OwnSlot(slot) ? "empty" : entry));
        }
        all.Add(unit.AutoUseAbility);
        all.Add(unit.Position);
        all.Add(unit.Descriptor.PetUniqueId);
        all.Add(unit.Descriptor.Master.UniqueId);
        return all;
    }

    // The player presses the button on this unit's bar; its use ends with the pair mounted or not.
    private static void Press(Table table, UnitEntityData unit, BlueprintAbility button, bool up, object pairs)
    {
        var slot = unit.UISettings.Slots.OfType<MechanicActionBarSlotAbility>().First(held => held.Ability != null && held.Ability.Blueprint == button);
        var game = Game.Instance;
        if (game.SelectedAbilityHandler == null) game.Set("SelectedAbilityHandler", game.DefaultPointerController.GetHandler<Kingmaker.Controllers.Clicks.Handlers.ClickWithSelectedAbilityHandler>());
        // Empty hands: casting puts away what is in them.
        if (unit.View.HandsEquipment == null) unit.View.Set("HandsEquipment", new Kingmaker.View.Equipment.UnitViewHandsEquipment(unit, null));
        slot.OnClick();
        // A button that asks for a target gets the rider's own animal.
        var on = unit.Descriptor.Pet;
        if (game.SelectedAbilityHandler.Ability != null) game.SelectedAbilityHandler.OnClick(on.View.gameObject, on.Position, 0);
        Pass(table, () => (pairs.Call("ForActor", unit)?.Get("Relationship").Get("State").ToString() == "Mounted") == up, 10, "the button " + (up ? "puts the rider on" : "takes the rider off"));
    }

    // ---- KI12B2: the pet's link breaks in the middle of a repair of the bar ------------------------------------------------

    [Scenario("The link to the pet breaks while the mod puts its button back: no button for another animal, and the player's bar stays as it is",
        "no pet", "the pet has another master", "the link names a stranger", "no pet, its place is taken")]
    private static void BrokenLink(string how) => PlayBrokenLink(how);

    [Scenario("A fault in repairing the bar is noticed", "the master is not asked", "the wrong place is cleared")]
    private static void BrokenLinkFault(string fault)
    {
        var master = fault == "the master is not asked";
        Judge(fault, master ? "no control is left for an animal that is not the rider's" : "the player's own arrangement stays", () => PlayBrokenLink(master ? "the pet has another master" : "no pet", root =>
        {
            if (master) Fault(Method(ModType(root, "NativeMountedControlService"), "ShouldLease"), nameof(Always));
            else Fault(Method(ModType(root, "ToolbarHost"), "ClearSlot"), nameof(AnotherPlace));
        }));
    }

    private const int Place = 30;
    private static bool Always(ref bool __result) { __result = true; return false; }
    private static void AnotherPlace(ref int index) => index = 9;

    private static void PlayBrokenLink(string how, Action<object> spoil = null)
    {
        List<UnitEntityData> party; UnitEntityData stranger;
        var table = Roster(out party, out stranger);
        var world = table.World;
        object root = Root(world), controls = root.Get("nativeControls"), pairs = root.Get("world");
        var button = (BlueprintAbility)controls.Get("mountStateAbility");
        UnitEntityData rider = table.Rider, pet = table.Mount;
        FillBar(rider);
        Pass(world, 5);
        PutButton(rider, Place);
        Pass(world, 3);
        table.Check(Buttons(rider, button).SequenceEqual(new[] { Place }), "the button is where the player put it");
        spoil?.Invoke(root);

        // The mod's abilities are gone, as another mod's clean-up leaves them. While the mod gives them back, one after the other,
        // the link breaks: right after the first of them.
        var link = rider.Descriptor.Get("m_Pet");
        var master = pet.Descriptor.Master;
        var broken = false;
        var logger = Engine.Field(controls.GetType(), "logger");
        var usual = logger.GetValue(controls);
        logger.SetValue(controls, new Listener(logger.FieldType, (line, error) =>
        {
            if (broken || !line.StartsWith("Native mounted control fact leased")) return;
            broken = true;
            if (how.StartsWith("no pet")) rider.Descriptor.Set("m_Pet", default(Kingmaker.EntitySystem.Entities.UnitReference));
            else if (how == "the pet has another master") pet.Descriptor.Set("Master", (Kingmaker.EntitySystem.Entities.UnitReference)party[1]);
            else rider.Descriptor.Set("m_Pet", (Kingmaker.EntitySystem.Entities.UnitReference)stranger);
        }).GetTransparentProxy());
        var before = rider.UISettings.Slots.ToArray();
        foreach (var own in Own(rider)) rider.Descriptor.Abilities.RemoveFact(own);
        Pass(world, 1);
        table.Check(broken, "the link broke in the middle of the repair");
        logger.SetValue(controls, usual);
        Pass(world, 1);
        Action<string> none = when =>
        {
            // A button may keep its place, but only its own place, and it does nothing.
            var held = Buttons(rider, button);
            table.Check(Own(rider).Length == 0 && held.All(at => at == ~Place), when + ": no control is left for an animal that is not the rider's: " + string.Join(",", Own(rider).Select(fact => fact.Blueprint.name)) + " in " + string.Join(",", held));
            if (held.Length > 0)
            {
                rider.UISettings.Slots[Place].OnClick();
                table.Check(Game.Instance.SelectedAbilityHandler?.Ability == null && rider.Commands.Empty, when + ": the button left in its place does nothing");
            }
            table.Check(new[] { pet, stranger }.All(unit => Own(unit).Length == 0) && pairs.Call("ForActor", rider) == null && pairs.Call("ForActor", stranger) == null, when + ": and nobody is in a pair");
        };
        none("while the link is broken");
        var spared = rider.UISettings.Slots;
        table.Check(Enumerable.Range(0, before.Length).All(at => at == Place || ReferenceEquals(before[at], spared[at]) || before[at] is MechanicActionBarSlotEmpty && spared[at] is MechanicActionBarSlotEmpty), "the player's own arrangement stays while the link breaks");

        // The player arranges the bar meanwhile: one ability moves, one goes, and in one case one takes the button's place.
        var slots = rider.UISettings.Slots;
        rider.UISettings.SetSlot(slots[5], 41);
        rider.UISettings.SetSlot(new MechanicActionBarSlotEmpty { Unit = rider }, 5);
        rider.UISettings.SetSlot(null, 7);
        if (how.EndsWith("taken")) rider.UISettings.SetSlot(slots[9], Place);
        Pass(world, 5);
        none("after the player's changes");
        var arranged = rider.UISettings.Slots.ToArray();

        rider.Descriptor.Set("m_Pet", link);
        pet.Descriptor.Set("Master", master);
        table.Check(rider.Descriptor.Pet == pet && pet.Descriptor.Master.Value == rider, "the link is whole again");
        Pass(world, 5);
        var now = Buttons(rider, button);
        Runner.Trace("the button is back in " + string.Join(",", now));
        table.Check(rider.UISettings.Slots.Where((slot, at) => arranged[at] is MechanicActionBarSlotAbility && !OwnSlot(arranged[at]) && !ReferenceEquals(slot, arranged[at])).Count() == 0, "the player's own arrangement stays");
        table.Check(Facts(rider, button) == 1 && now.Length <= 1 && now.All(at => at >= 0), "the control is there once and live");
        // Without its animal the rider gave the button up for good, or the player took its place. The player can put it on the bar again.
        table.Check(now.Length == 1 || how != "the pet has another master", "the button that kept its place works again");
        if (now.Length == 0)
        {
            rider.UISettings.SetSlot(new MechanicActionBarSlotAbility { Unit = rider, Ability = rider.Descriptor.Abilities.GetAbility(button).Data }, 45);
            Pass(world, 5);
            table.Check(Buttons(rider, button).SequenceEqual(new[] { 45 }), "it stays where the player puts it now");
        }
        Press(table, rider, button, true, pairs);
        var pair = pairs.Call("ForActor", rider).Get("Relationship");
        table.Check(pair.Get("Rider") == rider && pair.Get("Mount") == pet, "the button leads to the rider's own animal");
    }

    // The player moves the button there.
    private static void PutButton(UnitEntityData rider, int place)
    {
        var was = Array.FindIndex(rider.UISettings.Slots, OwnSlot);
        if (was < 0) throw new CheckFailed("the rider has no button to move");
        rider.UISettings.SetSlot(rider.UISettings.Slots[was], place);
        rider.UISettings.SetSlot(null, was);
    }

    // ---- KI12B3: markers in a fight ----------------------------------------------------------------------------------------

    [Scenario("In a fight the pair has one marker, for its own order and as long as that lasts; the others keep theirs", "in turns", "in real time", "in real time, stopped")]
    private static void MarkersInAFight(string how) => PlayMarkersInAFight(how);

    [Scenario("A fault in the markers of a fight is noticed", "another one's marker goes, too", "the rider gets a marker, too")]
    private static void MarkersInAFightFault(string fault)
    {
        var another = fault == "another one's marker goes, too";
        Judge(fault, another ? "the friend keeps the marker" : "the rider's marker is not shown", () => PlayMarkersInAFight("in real time, stopped", () =>
            Fault(typeof(Kingmaker.UI.ClickPointerPrefab).GetMethod("SetVisible"), another ? nameof(AllGo) : nameof(BothCome))));
    }

    private static Kingmaker.UI.ClickPointerPrefab ofMount, ofRider, ofFriend;
    private static bool within, gone;
    private static void AllGo(Kingmaker.UI.ClickPointerPrefab __instance, ref bool __0)
    {
        gone |= __instance == ofMount && !__0 && __instance.IsVisible;
        if (gone && __instance == ofFriend) __0 = false;
    }
    private static void BothCome(Kingmaker.UI.ClickPointerPrefab __instance, bool __0) { if (__instance == ofMount && __0) Along(ofRider, true); }
    private static void Along(Kingmaker.UI.ClickPointerPrefab other, bool visible)
    {
        if (within) return;
        within = true;
        other.SetVisible(visible);
        within = false;
    }

    private static void PlayMarkersInAFight(string how, Action spoil = null)
    {
        var table = new Table();
        var root = Root(table.World);
        var friend = table.Companion("Friend", 0, 6);
        var enemy = table.World.Enemy("Enemy", 60, 60);
        var manager = Kingmaker.UI.ClickPointerManager.Instance;
        ofMount = manager.UnitMarks[table.Mount]; ofRider = manager.UnitMarks[table.Rider]; ofFriend = manager.UnitMarks[friend];
        var all = manager.UnitMarks.ToArray();
        HarmonyInstance.Create("kmc.tests.shown").Patch(typeof(Kingmaker.UI.ClickPointerPrefab).GetMethod("SetVisible"), new HarmonyMethod(typeof(Overhead).GetMethod(nameof(Shows), BindingFlags.Static | BindingFlags.NonPublic)));
        spoil?.Invoke();
        table.Watch = () => UnityStandIn.Message(manager, "Update");
        var markers = ModType(root, "MountedDestinationMarkers");
        Func<UnitEntityData, UnitCommand> owed = unit => (UnitCommand)Method(markers, "QualifyingCommand").Invoke(null, new object[] { unit });
        Func<UnitEntityData, UnitCommand, bool> placedFor = (unit, command) => (bool)Method(markers, "PlacedFor").Invoke(null, new object[] { unit, command, 0 });
        var turns = how == "in turns";
        if (turns) table.Fight(table.Rider, table.Mount, friend, enemy); else table.World.FightInRealTime(table.Rider, table.Mount, friend, enemy);
        shown.Clear();
        UnitCommand ofTheirs = null;
        if (!turns)
        {
            // Long enough to outlast the pair's order.
            table.Select(friend);
            table.Walk(0, 40);
            table.Seconds(0.5);
            ofTheirs = friend.Commands.Move;
            table.Check(ofTheirs != null && ofFriend.IsVisible && placedFor(friend, ofTheirs), "the friend's own order has its marker");
            table.Select(table.Rider);
        }
        if (turns) table.ClickGround(7, 0); else table.Walk(7, 0);
        table.Until(() => table.Mount.Commands.Move != null && table.Mount.Position.x > 1.5f, 5, "the mount walks");
        var order = table.Mount.Commands.Move;
        table.Check(ofMount.IsVisible && owed(table.Mount) == order && placedFor(table.Mount, order), "the mount's marker stands for the pair's order");
        table.Check(!ofRider.IsVisible && owed(table.Rider) == null, "the rider's marker is not shown");
        if (how == "in real time, stopped") table.Stop(); else table.Until(() => order.IsFinished, 8, "the mount arrives");
        table.Frames(3);
        table.Check(!ofMount.IsVisible && owed(table.Mount) == null, "the marker goes with the order");
        table.Check(turns ? !ofFriend.IsVisible : ofFriend.IsVisible && owed(friend) == ofTheirs && placedFor(friend, ofTheirs), "the friend keeps the marker of an order of their own");
        table.Seconds(1);
        table.Check(shown.Count(line => line.StartsWith(ofMount.name)) == 2, "the pair's marker came once and went once: " + string.Join(", ", shown.ToArray()));
        table.Check(!shown.Any(line => line.StartsWith(ofRider.name)), "the rider's marker is not shown at any time");
        table.Check(manager.UnitMarks.Count == all.Length && all.All(entry => ReferenceEquals(manager.UnitMarks[entry.Key], entry.Value)), "every marker is still the unit's own object, the enemy's included");
    }

    // The same fight, written down frame by frame, with the observer as it is, switched off, and spoiled.
    [Scenario("One written fight", "with the observer", "without the observer", "with an observer that meddles")]
    private static void Written(string observer)
    {
        // Before the mod loads: what it hooks is compiled then.
        Restart.Install();
        var table = new Table();
        var root = Root(table.World);
        var enemy = table.World.Enemy("Enemy", 12, 0);
        Restart.Rolls rolls;
        Restart.Meet(table, enemy, out rolls);
        var update = Method(ModType(root, "MountedExplorationObserver"), "Update");
        watchedMount = table.Mount;
        if (observer != "with the observer") Fault(update, observer == "without the observer" ? nameof(Skipped) : nameof(Meddles));
        table.Watch = () =>
        {
            UnityStandIn.Message(Kingmaker.UI.ClickPointerManager.Instance, "Update");
            var line = "ORDER|" + UnityStandIn.Frame + "|" + (table.Turn == null ? "nobody" : table.Turn.Unit.UniqueId + " " + table.Turn.Status);
            foreach (var unit in new[] { table.Rider, table.Mount, enemy })
            {
                var spent = unit.CombatState.Cooldown;
                line += "|" + unit.UniqueId + " " + unit.Position.x.ToString("F3") + " " + unit.Position.z.ToString("F3") + " " + spent.StandardAction.ToString("F3") + "/" + spent.MoveAction.ToString("F3") + "/" + spent.SwiftAction.ToString("F3") + "/" + unit.CombatState.AttackOfOpportunityCount + " " +
                    string.Join("+", Table.Orders(unit).Select(command => command.GetType().Name + (command.IsStarted ? "*" : "")).ToArray());
            }
            Runner.Trace(line);
        };
        table.Fight(table.Rider, table.Mount, enemy);
        var taken = table.ClickGround(4, 2);
        table.Seconds(2);
        table.Check(taken(), "the walk is ordered");
        table.Attack(enemy);
        table.Seconds(4);
        table.Check(Table.Walked(table.Mount) > 0 && rolls.Of(table.Rider, enemy) > 0, "the mount paid for its walk and the rider for the attack");
    }

    private static UnitEntityData watchedMount;
    private static bool Meddles() { watchedMount.CombatState.Cooldown.MoveAction += 0.002f; return false; }

    [Scenario("The observer changes neither the order of a fight nor what it costs", AsItIs, "an observer that meddles")]
    private static void ObserverChangesNothing(string fault) => Judge(fault, "both fights are the same", () =>
    {
        Func<string, string[]> fight = observer => Runner.Child("Overhead.Written:" + observer).Split('\n').Where(line => line.Contains("ORDER|")).Select(line => line.Trim()).ToArray();
        string[] with = fight("with the observer"), other = fight(fault == AsItIs ? "without the observer" : "with an observer that meddles");
        if (with.Length < 100) throw new CheckFailed("too little was written: " + with.Length + " frames");
        var at = Enumerable.Range(0, Math.Min(with.Length, other.Length)).Where(frame => with[frame] != other[frame]).Select(frame => (int?)frame).FirstOrDefault();
        if (at != null || with.Length != other.Length) throw new CheckFailed("both fights are the same, frame " + at + ":\n    " + (at == null ? with.Length + " and " + other.Length + " frames" : with[at.Value] + "\n    " + other[at.Value]));
        Runner.Trace("the same in " + with.Length + " frames");
    });

    // ---- KI12B4: a marked move waits behind an unmarked one ----------------------------------------------------------------

    [Scenario("A marked move waits behind an unmarked one: its marker comes with it, belongs to it and goes once",
        "it gets its turn", "it is taken back while it waits", "it is taken back on its way")]
    private static void MarkerWaits(string what) => PlayMarkerWaits(what);

    [Scenario("A fault in telling whose marker it is is noticed", "the waiting move is taken for the one under way", "a placement is not written down")]
    private static void MarkerWaitsFault(string fault)
    {
        var waiting = fault == "the waiting move is taken for the one under way";
        Judge(fault, waiting ? "no marker is owed while the unmarked move is under way" : "the marker was placed for this very move", () => PlayMarkerWaits("it gets its turn", root =>
        {
            var markers = ModType(root, "MountedDestinationMarkers");
            Fault(Method(markers, waiting ? "QualifyingCommand" : "RecordPlacement"), waiting ? nameof(TheWaitingOne) : nameof(Skipped));
        }));
    }

    private static bool TheWaitingOne(UnitEntityData unit, ref UnitCommand __result)
    {
        __result = unit?.Commands.Queue.OfType<UnitMoveTo>().FirstOrDefault(move => move.ShowTargetMarker) ?? (unit?.Commands.Move is UnitMoveTo now && now.ShowTargetMarker && !now.IsFinished ? now : null);
        return false;
    }

    private static readonly List<string> shown = new List<string>();
    private static void Shows(Kingmaker.UI.ClickPointerPrefab __instance, bool __0)
    {
        if (__instance.IsVisible != __0) shown.Add(__instance.name + (__0 ? " on" : " off"));
    }

    private static void PlayMarkerWaits(string what, Action<object> spoil = null)
    {
        var table = new Table();
        var root = Root(table.World);
        var observer = root.Get("explorationObserver");
        var markers = ModType(root, "MountedDestinationMarkers");
        Func<UnitCommand> owed = () => (UnitCommand)Method(markers, "QualifyingCommand").Invoke(null, new object[] { table.Mount });
        Func<UnitCommand, bool> placedFor = command => (bool)Method(markers, "PlacedFor").Invoke(null, new object[] { table.Mount, command, 0 });
        var seen = (System.Collections.IDictionary)observer.Get("markerSeen");
        var manager = Kingmaker.UI.ClickPointerManager.Instance;
        var pointer = manager.UnitMarks[table.Mount];
        var other = manager.UnitMarks[table.Rider];
        HarmonyInstance.Create("kmc.tests.shown").Patch(typeof(Kingmaker.UI.ClickPointerPrefab).GetMethod("SetVisible"), new HarmonyMethod(typeof(Overhead).GetMethod(nameof(Shows), BindingFlags.Static | BindingFlags.NonPublic)));
        // The game's own look at its markers, each frame.
        table.Watch = () => UnityStandIn.Message(manager, "Update");
        spoil?.Invoke(root);

        UnitMoveTo unmarked = new UnitMoveTo(new Vector3(8, 0, 0), 0.3f) { ShowTargetMarker = false }, marked = new UnitMoveTo(new Vector3(8, 0, 8), 0.3f) { CreatedByPlayer = true };
        table.Mount.Commands.Run(unmarked);
        marked.Init(table.Mount);
        table.Mount.Commands.Queue.AddLast(marked);
        shown.Clear();
        table.Seconds(0.6);
        table.Check(table.Mount.Commands.Move == unmarked && table.Mount.Commands.Queue.Single() == marked && table.Mount.Position.x > 1.2f, "the unmarked move is under way and the marked one waits");
        table.Check(owed() == null && !placedFor(marked) && !seen.Contains(marked), "no marker is owed while the unmarked move is under way");
        table.Check(!pointer.IsVisible && shown.Count == 0, "and none is shown: " + string.Join(", ", shown.ToArray()));
        if (what == "it is taken back while it waits")
        {
            table.Mount.Commands.Queue.Remove(marked);
            marked.Interrupt();
            table.Until(() => unmarked.IsFinished, 10, "the unmarked move ends");
            table.Seconds(1);
            table.Check(!pointer.IsVisible && shown.Count == 0 && !placedFor(marked) && !seen.Contains(marked) && table.Mount.Position.z < 1, "the marker never appears: " + string.Join(", ", shown.ToArray()));
            table.Check(!other.IsVisible, "the rider's is not shown either");
            return;
        }
        table.Until(() => table.Mount.Commands.Move == marked, 10, "the marked move gets its turn");
        table.Seconds(0.6);
        table.Check(!marked.IsFinished && owed() == marked && pointer.IsVisible, "its marker is shown");
        table.Check(placedFor(marked) && !placedFor(unmarked), "the marker was placed for this very move");
        table.Check((pointer.transform.position - new Vector3(8, 0, 8)).magnitude < 0.5f, "where it goes: " + pointer.transform.position);
        table.Check(seen.Count == 1 && seen.Contains(marked), "the mod remembers this move and no other");
        if (what == "it is taken back on its way") table.Mount.Commands.InterruptAll();
        else table.Until(() => marked.IsFinished, 10, "the marked move ends");
        table.Seconds(1);
        table.Check(!pointer.IsVisible && shown.SequenceEqual(new[] { pointer.name + " on", pointer.name + " off" }), "it is shown once and goes once: " + string.Join(", ", shown.ToArray()));
        table.Check(seen.Count == 0 && owed() == null, "and nothing of it is remembered");
        table.Check(!other.IsVisible, "the rider's is not shown at all");
        table.NextOrderWorks();
    }
}
