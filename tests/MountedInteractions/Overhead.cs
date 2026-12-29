using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.UnitSettings;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using UnityEngine;

// What the mod's own update costs while nothing changes, and that it costs nothing where it promises that. The bytes are this
// thread's allocation counter on the desktop runtime, not the game's: they compare two builds, they are no statement about a
// frame of the game. Unlike the other scenarios this one names the mod's services: it measures them one by one.
// Only this scenario:  scripts\Test-MountedInteractionBehavior.ps1 -Scenario "=Overhead.Unchanged:peace" [-DllPath <another build>]
static partial class Overhead
{
    private static readonly Func<long> Allocated = (Func<long>)Delegate.CreateDelegate(typeof(Func<long>),
        typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic));

    [Scenario("While nothing changes the action bar, the shield and the lookups allocate nothing and replace nothing", "peace", "fight", "turns", "two pairs")]
    private static void Unchanged(string what)
    {
        List<UnitEntityData> party; UnitEntityData stranger;
        var table = Roster(out party, out stranger);
        var world = table.World;
        object root = Root(world), controls = root.Get("nativeControls");
        foreach (var unit in party) FillBar(unit);

        if (what == "two pairs")
        {
            var bear = world.Animal("Bear", 6, 4, Table.Mounts["Bear"][0], Table.Mounts["Bear"].Skip(1).ToArray());
            Rename(bear, Guid.NewGuid().ToString());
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
        // Every state is measured before any is judged.
        table.Check(tooMuch.Count == 0, "nothing is allocated here:\n    " + string.Join("\n    ", tooMuch.ToArray()));
    }

    private static object Root(GameWorld world) => Engine.Field(((Assembly)world.Get("modAssembly")).GetType("KingmakerMountedCombat.Main", true), "root").GetValue(null);

    // Six in the party with the first one's own Horse, six companions elsewhere and twenty townsmen: 33 units, on foot. The mod
    // has registered its animals and feats by itself, and the first one holds the Horse companion feature.
    private static Table Roster(out List<UnitEntityData> party, out UnitEntityData stranger, Action<GameWorld> before = null)
    {
        var table = new Table(false, "Horse", before ?? Stock.Register);
        var world = table.World;
        party = new List<UnitEntityData> { table.Rider };
        foreach (var name in new[] { "Second", "Third", "Fourth", "Fifth", "Sixth" }) party.Add(table.Companion(name, party.Count * 2, 4));
        for (var i = 0; i < 6; i++) Game.Instance.Player.RemoteCompanions.Add(world.Person("Reserve" + i, 60 + i * 2, 60, false));
        stranger = null;
        for (var i = 0; i < 20; i++) stranger = world.Person("Townsman" + i, 30 + i * 2, 30, false);
        table.Frames(10);
        // The ids the game gives: Guids, in either notation. Names, as this world has them, would be compared without parsing.
        Rename(table.Rider, Guid.NewGuid().ToString());
        Rename(table.Mount, Guid.NewGuid().ToString("N"));
        Rename(stranger, Guid.NewGuid().ToString());
        foreach (var unit in party.Skip(1)) Rename(unit, Guid.NewGuid().ToString());
        foreach (var unit in Game.Instance.Player.RemoteCompanions.Select(reference => reference.Value).ToArray()) Rename(unit, Guid.NewGuid().ToString());

        Controls(Root(world).Get("nativeControls"));
        table.Mount.Descriptor.SetMaster(table.Rider);
        table.Rider.Descriptor.Progression.Features.AddFeature((Kingmaker.Blueprints.Classes.BlueprintFeature)Root(world).Get("horseCompanion").Get("horseFeature"));
        return table;
    }

    [Scenario("A failing or nested reading is handled as it always was", "a broken queue", "a report inside a report", "a failed teardown")]
    private static void Failing(string what)
    {
        var table = new Table(false, "Horse", Stock.Register);
        table.Frames(10);
        var root = Root(table.World);
        var controls = root.Get("nativeControls");
        Controls(controls);
        table.Mount.Descriptor.SetMaster(table.Rider);
        table.GetOn();
        table.Frames(10);
        if (what == "a failed teardown")
        {
            controls.Call("Update");
            var view = controls.GetType().GetField("toolbarRoster", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (var teardown in new[] { "SuspendAreaControls", "SetEnabled", "Dispose" })
            {
                if (view != null) table.Check((bool)view.GetValue(controls).Get("Holds"), teardown + ": the riders are known before");
                var commands = table.Rider.Commands.Get("m_Commands");
                table.Rider.Commands.Set("m_Commands", null);
                var failed = false;
                try { if (teardown == "SetEnabled") controls.Call(teardown, false); else controls.Call(teardown); }
                catch (TargetInvocationException) { failed = true; }
                table.Rider.Commands.Set("m_Commands", commands);
                table.Check(failed, teardown + ": fails when a rider's commands cannot be read");
                if (view != null) table.Check(!(bool)view.GetValue(controls).Get("Holds"), teardown + ": the new roster cache is released after the failure");
                if (teardown == "SuspendAreaControls") controls.Call("ResumeAreaControls"); else if (teardown == "SetEnabled") controls.Call("SetEnabled", true);
            }
            return;
        }
        var observer = root.Get("explorationObserver");
        var lines = new List<string>();
        Action<string> heard = null;
        observer.Set("logger", new Listener(Engine.Field(observer.GetType(), "logger").FieldType, (line, error) => { lines.Add(line + (error == null ? "" : " " + error.GetType().Name)); heard?.Invoke(line); }).GetTransparentProxy());
        Action sample = () => { UnityStandIn.Advance(0.3f); observer.Call("Update"); };
        Func<string, int> count = start => lines.Count(line => line.StartsWith(start));
        // An order nobody gave: a move that asks for a marker of its own.
        table.Send(table.Mount, 20, 0);
        table.Check(table.Mount.Commands.Move != null, "the mount has a move");
        Kingmaker.UI.ClickPointerManager.Instance.UnitMarks[table.Mount].IsVisible = true;
        if (what == "a report inside a report") heard = line => { if (!line.StartsWith("Mounted marker observation: ")) return; heard = null; sample(); };
        sample();
        sample();
        table.Check(count("Mounted marker observation: ") == 1, "one line for one state, not " + string.Join(" / ", lines.ToArray()));
        if (what != "a broken queue") return;
        // The mount has a move of its own, the rider has none: the queue is asked in different places.
        foreach (var unit in new[] { table.Mount, table.Rider })
        {
            lines.Clear();
            var queue = unit.Commands.Get("m_Queue");
            unit.Commands.Set("m_Queue", null);
            sample();
            unit.Commands.Set("m_Queue", queue);
            var all = string.Join(" / ", lines.ToArray());
            if (unit == table.Mount) table.Check(all == "Mounted marker observation skipped one pair NullReferenceException", "the mount's queue cannot be read: " + all);
            else table.Check(all == "Mounted marker observation skipped one pair ArgumentNullException / Mounted exploration observer stopped one sample ArgumentNullException", "the rider's queue cannot be read: " + all);
        }
    }

    // Stands in for the mod's logger, whose type is not public.
    private sealed class Listener : System.Runtime.Remoting.Proxies.RealProxy
    {
        private readonly Action<string, Exception> heard;
        internal Listener(Type type, Action<string, Exception> heard) : base(type) { this.heard = heard; }
        public override System.Runtime.Remoting.Messaging.IMessage Invoke(System.Runtime.Remoting.Messaging.IMessage message)
        {
            var call = (System.Runtime.Remoting.Messaging.IMethodCallMessage)message;
            if (call.ArgCount > 0 && call.GetArg(0) is string line) heard(line, call.ArgCount > 1 ? call.GetArg(1) as Exception : null);
            return new System.Runtime.Remoting.Messaging.ReturnMessage(null, null, 0, call.LogicalCallContext, call);
        }
    }

    private static readonly List<string> tooMuch = new List<string>();

    private static void Rename(UnitEntityData unit, string id)
    {
        var byId = (Dictionary<string, UnitEntityData>)Game.Instance.State.Units.Get("m_EntitiesById");
        byId.Remove(unit.UniqueId);
        ((Kingmaker.EntitySystem.EntityDataBase)unit).Set("UniqueId", id);
        unit.View.UniqueId = id;
        byId[id] = unit;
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
        // The lookups that cost nothing also find the right pair.
        var riding = !state.Contains("dismounted");
        object ofRider = world.Call("ForActor", table.Rider), ofMount = world.Call("ForActor", table.Mount);
        table.Check(riding ? ofRider != null && ofRider == ofMount && ofRider.Get("Relationship").Get("Rider") == table.Rider && ofRider.Get("Relationship").Get("Mount") == table.Mount :
            ofRider == null || ofRider.Get("Relationship").Get("State").ToString() != "Mounted", state + ": the pair of rider and mount is found");
        table.Check(world.Call("ForActor", stranger) == null && Owner(bridge, stranger.Commands) == null && (!riding || Owner(bridge, table.Rider.Commands) == ofRider.Get("Relationship")), state + ": only the pair's own units and commands lead to it");

        Free(state, "nothing (the empty control)", () => { });
        Free(state, "action bar", Bind(controls, "Update"));
        Free(state, "shield, both passes, nobody has the feat", () => { stale(); ordinary(); });
        Free(state, "pair of an unrelated unit", Bind(world, "ForActor", stranger));
        Free(state, "pair of the rider", Bind(world, "ForActor", table.Rider));
        Free(state, "pair of the mount", Bind(world, "ForActor", table.Mount));
        Free(state, "pair of an unrelated command list", BindOwner(bridge, stranger.Commands));
        // Reported, not judged. The parts overlap: they are not to be added up.
        table.Check(Stock.Unhealthy(table.World) == null, state + ": " + Stock.Unhealthy(table.World));
        var animals = root.Get("horseCompanion");
        // The mod's ordinary update looks at the first one's Horse feature, and finds this very animal behind it.
        var seen = (System.Collections.IDictionary)animals.Get("observedActivationByOwner");
        seen.Clear();
        table.World.Frame();
        var looked = seen.Contains(table.Rider.UniqueId) ? (string)seen[table.Rider.UniqueId].Get("Signature") : null;
        table.Check(looked == "rank=1;addPet=True;pet=" + table.Mount.UniqueId + ";blueprint=" + Table.Mounts["Horse"][0] + ";master=" + table.Rider.UniqueId, state + ": the companion is looked at in an ordinary update: " + looked);
        Cost(state, "companions, feats and progression", Bind(animals, "Update"));
        Cost(state, "companions: feat lists only", Bind(animals, "RefreshMountedArcheryPublicationReported"));
        Cost(state, "companions: progression only", Bind(animals, "SynchronizeLiveHorseCompanionProgression"));
        Cost(state, "observer, one sample", () => { UnityStandIn.Now += 0.3f; observer(); });
        Cost(state, "defense service, a frame", defense);
        Cost(state, "saddles, a frame", saddles);
        Cost(state, "pair updates", Bind(world, "UpdatePairs"));
        Cost(state, "turn", update("unifiedTurn"));
        Cost(state, "saves", update("persistence"));
        Cost(state, "the whole update, a frame, WITHOUT the Cavalier class", whole);

        for (var at = 0; at < party.Count; at++)
            table.Check(party[at].Descriptor.Abilities.Enumerable.SequenceEqual(facts[at]) && party[at].UISettings.Slots.SequenceEqual(bars[at]), state + ": every ability and every slot of " + party[at].UniqueId + " is the same object");

        // And a change is seen at once, though the number of abilities stays the same.
        var lost = Own(table.Rider).Last();
        abilities.RemoveFact(lost);
        var other = abilities.AddFact(Ordinary("in its place"), null);
        controls.Call("Update");
        table.Check(Own(table.Rider).Count(fact => fact.Blueprint == lost.Blueprint && fact.Active) == 1 && abilities.Enumerable.Contains(other), state + ": a control that was taken away comes back in the next update");
        abilities.RemoveFact(other);

        // An entry that is no ability at all was never passed over in silence.
        var odd = (Kingmaker.Blueprints.Facts.Fact)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.UnitLogic.Buffs.Buff));
        abilities.RawFacts.Add(odd);
        var refused = false;
        try { controls.Call("Update"); }
        catch (TargetInvocationException error) { refused = error.InnerException is InvalidCastException; }
        abilities.RawFacts.Remove(odd);
        table.Check(refused, state + ": a list of abilities with something else in it is refused as before");
    }

    // Not one of the five trials may allocate.
    private static void Free(string state, string path, Action action)
    {
        var most = Cost(state, path, action);
        if (most != 0) tooMuch.Add(state + ": " + path + ": " + most.ToString("F1") + " bytes");
    }

    // Five trials after a warm-up; bytes and microseconds for one call. The most bytes of any trial are returned.
    // Every call is a frame of its own, so that nothing is free only because it was already done in this frame.
    private const int Calls = 500, WarmUp = 100, Trials = 5;
    private static double Cost(string state, string path, Action once)
    {
        const int calls = Calls;
        Action action = () => { UnityStandIn.Advance(GameWorld.FrameSeconds); once(); };
        for (var i = 0; i < WarmUp; i++) action();
        double[] bytes = new double[Trials], times = new double[Trials];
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
        return bytes[4];
    }

    private static Ability[] Own(UnitEntityData unit) => unit.Descriptor.Abilities.Enumerable.Where(fact => fact.Blueprint.name.StartsWith("KMC_")).ToArray();
    private static bool OwnSlot(MechanicActionBarSlot slot) => slot is MechanicActionBarSlotAbility ability && ability.Ability.Blueprint.name.StartsWith("KMC_");

    // The mod's animals and feats are registered by the mod itself (Stock); now it registers its controls the same way.
    private static void Controls(object controls)
    {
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

    private static MethodInfo OwnerOf(Type bridge) => bridge.GetMethod("Owner", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(UnitCommands) }, null);
    private static object Owner(Type bridge, UnitCommands commands) => OwnerOf(bridge).Invoke(null, new object[] { commands });
    private static Action BindOwner(Type bridge, UnitCommands commands) => Compile(Expression.Call(OwnerOf(bridge), Expression.Constant(commands)));

    private static Action Compile(Expression call) => Expression.Lambda<Action>(Expression.Block(call, Expression.Empty())).Compile();
}
