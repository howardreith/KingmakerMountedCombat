using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Localization;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using UnityEngine;

// What the mod's own update costs while nothing changes, and that it costs nothing where it promises that. The bytes are this
// thread's allocation counter on the desktop runtime, not the game's: they compare two builds, they are no statement about a
// frame of the game. Unlike the other scenarios this one names the mod's services: it measures them one by one.
// Only this scenario:  scripts\Test-MountedInteractionBehavior.ps1 -Scenario "=Overhead.Unchanged:peace" [-DllPath <another build>]
static class Overhead
{
    private static readonly Func<long> Allocated = (Func<long>)Delegate.CreateDelegate(typeof(Func<long>),
        typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic));

    [Scenario("While nothing changes the action bar, the shield and the lookups allocate nothing and replace nothing", "peace", "fight", "turns", "two pairs")]
    private static void Unchanged(string what)
    {
        var table = new Table(false);
        var world = table.World;
        var party = new List<UnitEntityData> { table.Rider };
        foreach (var name in new[] { "Second", "Third", "Fourth", "Fifth", "Sixth" }) party.Add(table.Companion(name, party.Count * 2, 4));
        for (var i = 0; i < 6; i++) Game.Instance.Player.RemoteCompanions.Add(world.Person("Reserve" + i, 60 + i * 2, 60, false));
        UnitEntityData stranger = null;
        for (var i = 0; i < 20; i++) stranger = world.Person("Townsman" + i, 30 + i * 2, 30, false);
        table.Frames(10);

        var modAssembly = (Assembly)world.Get("modAssembly");
        var root = Engine.Field(modAssembly.GetType("KingmakerMountedCombat.Main", true), "root").GetValue(null);
        var controls = root.Get("nativeControls");
        Register(root, controls);
        table.Mount.Descriptor.SetMaster(table.Rider);
        foreach (var unit in party) FillBar(unit);

        if (what == "two pairs")
        {
            var bear = world.Animal("Bear", 6, 4, Table.Mounts["Bear"][0], Table.Mounts["Bear"].Skip(1).ToArray());
            world.Join(bear);
            world.Mount(party[1], bear);
        }
        if (what == "peace") Settled(what + ", dismounted", table, root, controls, party, stranger);
        table.GetOn();
        if (what == "fight" || what == "turns")
        {
            var fighters = new[] { table.Rider, table.Mount }.Concat(party.Skip(1)).Concat(new[] { world.Enemy("Enemy", 14, 0) }).ToArray();
            if (what == "fight") world.FightInRealTime(fighters); else table.Fight(fighters);
        }
        Settled(what + ", mounted", table, root, controls, party, stranger);
        if (what == "peace") { table.GetOff(); Settled(what + ", dismounted again", table, root, controls, party, stranger); }
    }

    private static void Settled(string state, Table table, object root, object controls, List<UnitEntityData> party, UnitEntityData stranger)
    {
        for (var i = 0; i < 30; i++) table.World.Frame();
        var abilities = table.Rider.Descriptor.Abilities;
        table.Check(Own(table.Rider).Length > 0 && table.Rider.UISettings.Slots.Count(OwnSlot) == 1, "the rider has the mod's controls and one shortcut");
        var facts = party.Select(unit => unit.Descriptor.Abilities.Enumerable.ToArray()).ToArray();
        var bars = party.Select(unit => unit.UISettings.Slots.ToArray()).ToArray();

        var world = root.Get("world");
        Func<string, Action> update = service => Bind(root.Get(service), "Update");
        Action stale = Bind(root.Get("mountedShield"), "Update", false), ordinary = Bind(root.Get("mountedShield"), "Update", true);
        Action observer = update("explorationObserver"), defense = update("mountedCombatDefense"), saddles = update("mountSaddles"), whole = Bind(root, "Update", GameWorld.FrameSeconds);
        var bridge = ModType(root, "PatchBridge");
        var none = new Dictionary<string, double>
        {
            { "nothing (the empty control)", Cost(state, "nothing (the empty control)", () => { }) },
            { "action bar", Cost(state, "action bar", Bind(controls, "Update")) },
            { "shield, both passes", Cost(state, "shield, both passes", () => { stale(); ordinary(); }) },
            { "pair of an unrelated unit", Cost(state, "pair of an unrelated unit", Bind(world, "ForActor", stranger)) },
            { "pair of the rider", Cost(state, "pair of the rider", Bind(world, "ForActor", table.Rider)) },
            { "pair of an unrelated command list", Cost(state, "pair of an unrelated command list", BindOwner(bridge, stranger.Commands)) }
        };
        // Reported, not judged.
        Cost(state, "observer, one sample", () => { UnityStandIn.Advance(0.3f); observer(); });
        Cost(state, "defense service, a frame", () => { UnityStandIn.Advance(GameWorld.FrameSeconds); defense(); });
        Cost(state, "saddles, a frame", () => { UnityStandIn.Advance(GameWorld.FrameSeconds); saddles(); });
        Cost(state, "pair updates", Bind(world, "UpdatePairs"));
        Cost(state, "turn", update("unifiedTurn"));
        Cost(state, "saves", update("persistence"));
        Cost(state, "the whole update, a frame", () => { UnityStandIn.Advance(GameWorld.FrameSeconds); whole(); });

        for (var at = 0; at < party.Count; at++)
            table.Check(party[at].Descriptor.Abilities.Enumerable.SequenceEqual(facts[at]) && party[at].UISettings.Slots.SequenceEqual(bars[at]), state + ": every ability and every slot of " + party[at].UniqueId + " is the same object");
        foreach (var path in none) table.Check(path.Value == 0, state + ": " + path.Key + " allocates nothing, not " + path.Value.ToString("F1") + " bytes");

        // And a change is seen at once, though the number of abilities stays the same.
        var lost = Own(table.Rider).Last();
        abilities.RemoveFact(lost);
        var other = abilities.AddFact(Ordinary("in its place"), null);
        controls.Call("Update");
        table.Check(Own(table.Rider).Count(fact => fact.Blueprint == lost.Blueprint && fact.Active) == 1 && abilities.Enumerable.Contains(other), state + ": a control that was taken away comes back in the next update");
        abilities.RemoveFact(other);
    }

    // The middle of five trials after a warm-up; bytes and microseconds for one call.
    private static double Cost(string state, string path, Action action)
    {
        const int calls = 500;
        for (var i = 0; i < 100; i++) action();
        double[] bytes = new double[5], times = new double[5];
        for (var trial = 0; trial < bytes.Length; trial++)
        {
            GC.Collect();
            var clock = Stopwatch.StartNew();
            var before = Allocated();
            for (var i = 0; i < calls; i++) action();
            var after = Allocated();
            times[trial] = clock.Elapsed.TotalMilliseconds * 1000 / calls;
            bytes[trial] = (after - before) / (double)calls;
        }
        Array.Sort(bytes);
        Array.Sort(times);
        Runner.Trace("COST | " + state + " | " + path + " | " + bytes[2].ToString("F1") + " bytes (" + bytes[0].ToString("F1") + " to " + bytes[4].ToString("F1") + ") | " + times[2].ToString("F2") + " us");
        return bytes[2];
    }

    private static Ability[] Own(UnitEntityData unit) => unit.Descriptor.Abilities.Enumerable.Where(fact => fact.Blueprint.name.StartsWith("KMC_")).ToArray();
    private static bool OwnSlot(MechanicActionBarSlot slot) => slot is MechanicActionBarSlotAbility ability && ability.Ability.Blueprint.name.StartsWith("KMC_");

    // What the shipped game supplies and this world lacks: a language pack and the icons. Then the mod registers its controls by
    // itself. The registration of its animals needs the shipped Ranger; it is told not to try.
    private static void Register(object root, object controls)
    {
        var pack = new LocalizationPack();
        pack.Set("Strings", new Dictionary<string, string>());
        typeof(LocalizationManager).GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).First(field => field.FieldType == typeof(LocalizationPack)).SetValue(null, pack);
        var icon = (Sprite)UnityStandIn.Create(typeof(Sprite));
        var animals = root.Get("horseCompanion");
        animals.Set("mountSaddleIcon", icon).Set("dismountSaddleIcon", icon).Set("mountStateIcon", icon)
            .Set("horseFeature", ScriptableObject.CreateInstance<Kingmaker.Blueprints.Classes.BlueprintFeature>().Set("m_Icon", icon));
        animals.Set("state", Enum.Parse(Engine.Field(animals.GetType(), "state").FieldType, "Faulted"));
        Kingmaker.UI.SettingsUI.SettingsRoot.Instance.AutofillActionbarSlots.CurrentValue = true;
        controls.Call("Update");
    }

    // An ordinary character: two dozen abilities, eighteen of them on the bar.
    private static void FillBar(UnitEntityData unit)
    {
        unit.UISettings.Slots = Enumerable.Range(0, 60).Select(index => (MechanicActionBarSlot)new MechanicActionBarSlotEmpty()).ToArray();
        for (var i = 0; i < 24; i++)
        {
            var fact = (Ability)unit.Descriptor.Abilities.AddFact(Ordinary("ordinary " + i), null);
            if (i < 18) unit.UISettings.Slots[i + 3] = new MechanicActionBarSlotAbility { Ability = fact.Data, Unit = unit };
        }
    }

    private static BlueprintAbility Ordinary(string name)
    {
        var blueprint = ScriptableObject.CreateInstance<BlueprintAbility>();
        blueprint.name = name;
        blueprint.AssetGuid = Guid.NewGuid().ToString("N");
        blueprint.ComponentsArray = new BlueprintComponent[0];
        return blueprint;
    }

    private static Type ModType(object root, string name) => root.GetType().Assembly.GetTypes().First(type => type.Name == name);

    // A call without reflection in it, so that only the service's own work is counted.
    private static Action Bind(object target, string name, params object[] arguments)
    {
        for (var type = target.GetType(); type != null; type = type.BaseType)
            foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                if (method.Name == name && method.GetParameters().Length == arguments.Length && method.GetParameters().Select((wanted, at) => wanted.ParameterType.IsInstanceOfType(arguments[at])).All(fits => fits))
                    return Compile(Expression.Call(Expression.Constant(target, type), method, method.GetParameters().Select((wanted, at) => (Expression)Expression.Constant(arguments[at], wanted.ParameterType))));
        throw new MissingMethodException(target.GetType().Name, name);
    }

    private static Action BindOwner(Type bridge, UnitCommands commands) => Compile(Expression.Call(
        bridge.GetMethod("Owner", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(UnitCommands) }, null), Expression.Constant(commands)));

    private static Action Compile(Expression call) => Expression.Lambda<Action>(Expression.Block(call, Expression.Empty())).Compile();
}
