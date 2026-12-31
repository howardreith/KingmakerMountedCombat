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
using Kingmaker.UnitLogic.Commands.Base;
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
        // Every pair that rides, for the lookups; nobody else is in one.
        var riding = new List<KeyValuePair<UnitEntityData, UnitEntityData>>();

        if (what == "two pairs")
        {
            var bear = world.Animal("Bear", 6, 4, Table.Mounts["Bear"][0], Table.Mounts["Bear"].Skip(1).ToArray());
            Rename(bear, Guid.NewGuid().ToString());
            world.Join(bear);
            world.Mount(party[1], bear);
            riding.Add(new KeyValuePair<UnitEntityData, UnitEntityData>(party[1], bear));
        }
        if (what == "peace") Settled(what + ", dismounted", table, root, controls, party, stranger, riding);
        table.GetOn();
        riding.Add(new KeyValuePair<UnitEntityData, UnitEntityData>(table.Rider, table.Mount));
        var fighters = new UnitEntityData[0];
        if (what == "fight" || what == "turns")
        {
            fighters = new[] { table.Rider, table.Mount }.Concat(party.Skip(1)).Concat(new[] { world.Enemy("Enemy", 14, 0) }).ToArray();
            if (what == "fight") world.FightInRealTime(fighters); else table.Fight(fighters);
        }
        Settled(what + ", mounted", table, root, controls, party, stranger, riding, fighters);
        if (what == "two pairs")
        {
            // A unit gets another list of commands: the old one leads nowhere from that moment on.
            var bridge = ModType(root, "PatchBridge");
            foreach (var unit in riding.SelectMany(pair => new[] { pair.Key, pair.Value }))
            {
                UnitCommands before = unit.Commands, now = new UnitCommands(unit);
                var owner = Owner(bridge, before);
                unit.Set("Commands", now);
                table.Check(owner != null && Owner(bridge, now) == owner && Owner(bridge, before) == null, unit.UniqueId + ": only the list the unit has now leads to its pair");
                unit.Set("Commands", before);
                table.Check(Owner(bridge, before) == owner && Owner(bridge, now) == null, unit.UniqueId + ": and the first one again when it is back");
            }
        }
        if (what == "peace") { table.GetOff(); riding.Clear(); Settled(what + ", dismounted again", table, root, controls, party, stranger, riding); }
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

    [Scenario("A failing or nested reading is handled as it always was", "a broken queue", "a report inside a report", "a finished command", "two pairs", "a failed teardown")]
    private static void Failing(string what)
    {
        var table = new Table(false, "Horse", Stock.Register);
        table.Frames(10);
        var root = Root(table.World);
        var controls = root.Get("nativeControls");
        Controls(controls);
        table.Mount.Descriptor.SetMaster(table.Rider);
        table.GetOn();
        UnitEntityData partner = null, bear = null;
        if (what == "two pairs")
        {
            partner = table.Companion("Second", 2, 4);
            bear = table.World.Animal("Bear", 6, 4, Table.Mounts["Bear"][0], Table.Mounts["Bear"].Skip(1).ToArray());
            table.World.Join(bear);
            table.World.Mount(partner, bear);
        }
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
        // The sets a sample works with (0.3.6 has none of its own) hold nothing between two samples.
        Action<string> empty = when =>
        {
            foreach (var name in new[] { "liveScratch", "qualifyingScratch" })
            {
                var field = observer.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
                if (field != null) table.Check(field.GetValue(observer) is object set && (int)set.Get("Count") == 0, when + ": " + name + " is empty");
            }
        };
        // An order nobody gave: a move that asks for a marker of its own.
        table.Send(table.Mount, 20, 0);
        table.Check(table.Mount.Commands.Move != null, "the mount has a move");
        Kingmaker.UI.ClickPointerManager.Instance.UnitMarks[table.Mount].IsVisible = true;
        if (what == "two pairs")
        {
            // The first pair's mount has a move under way; the second pair's rider one that only waits. Each is seen and told by itself.
            System.Collections.IDictionary seen = (System.Collections.IDictionary)observer.Get("markerSeen"), started = (System.Collections.IDictionary)observer.Get("started"), reported = (System.Collections.IDictionary)observer.Get("markerReported");
            var world = root.Get("world");
            var ofFirst = table.Mount.Commands.Move;
            var waits = new UnitMoveTo(new Vector3(24, 0, 0), 0.3f) { ShowTargetMarker = true };
            waits.Set("Executor", partner);
            partner.Commands.Queue.AddLast(waits);
            table.Check(partner.Commands.Move == null && Kingmaker.UI.ClickPointerManager.Instance.UnitMarks.ContainsKey(partner), "the second rider's move waits, and there is a pointer for it");
            Kingmaker.UI.ClickPointerManager.Instance.UnitMarks[partner].IsVisible = true;
            object firstPair = world.Call("ForActor", table.Rider).Get("Relationship"), secondPair = world.Call("ForActor", partner).Get("Relationship");
            Func<UnitCommand, string> named = command => "command=UnitMoveTo#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(command).ToString("x") + ";executor=" + command.Executor.UniqueId + ";";
            sample();
            var at = Time.unscaledTime;
            var said = string.Join(" / ", lines.ToArray());
            table.Check(lines.Count == 2 && count("Mounted marker observation: ") == 2, "one line for each pair: " + said);
            table.Check(lines[0].Contains(named(ofFirst)) && !lines[0].Contains(named(waits)) && !lines[0].Contains("queued=True"), "the first is about the first pair's command: " + said);
            table.Check(lines[1].Contains(named(waits)) && !lines[1].Contains(named(ofFirst)) && lines[1].Contains("queued=True"), "the second about the one that waits: " + said);
            table.Check(seen.Count == 2 && seen.Contains(ofFirst) && (float)seen[waits] == at && started.Count == 1 && (float)started[waits] == at, "both are remembered from this sample on: " + seen.Count + ", " + started.Count);
            table.Check(reported.Count == 2 && reported.Contains(firstPair) && reported.Contains(secondPair), "and so is each pair's line");
            table.GetOff();
            sample();
            table.Check(seen.Count == 1 && (float)seen[waits] == at && started.Contains(waits) && reported.Count == 1 && reported.Contains(secondPair), "without the first pair only what belonged to it is gone");
            table.Check(lines.Count == 2, "and nothing is told twice: " + string.Join(" / ", lines.ToArray()));
            empty("two pairs");
            // The rest of what a line can say: a pointer that is gone, an order of a cutscene, one of the game's own play.
            table.Send(bear, 20, 8);
            var ofBear = bear.Commands.Move;
            ofBear.Set("Cutscene", true);
            ofBear.Set("AiAction", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(UnitCommand).Assembly.GetTypes().First(type => !type.IsAbstract && typeof(UnitCommand).GetProperty("AiAction").PropertyType.IsAssignableFrom(type))));
            var pointers = Kingmaker.UI.ClickPointerManager.Instance.UnitMarks;
            var ofBears = pointers[bear];
            pointers[bear] = null;
            sample();
            table.Check(lines.Count == 3 && lines[2].Contains("; mount={entry=True;destroyed=True;visible=False;at=none;" + named(ofBear)) && lines[2].Contains(named(waits)), "another command is another line: " + lines.Last());
            Func<string, string> of = name => lines[2].Substring(lines[2].IndexOf("; " + name + "={")).Split('}')[0];
            table.Check(of("rider").Contains(";marker=True;queued=True;cutscene=False;ai=False;") && of("mount").Contains(";marker=True;queued=False;cutscene=True;ai=True;"), "each with its own origin: " + lines[2]);
            // A unit that has no pointer at all is not one whose pointer was destroyed.
            bear.Commands.InterruptAll();
            table.Send(bear, 24, 8);
            pointers[bear] = ofBears;
            ofBears.IsVisible = true;
            pointers.Remove(partner);
            sample();
            table.Check(lines.Count == 4 && lines[3].Contains("; rider={entry=False;destroyed=False;visible=False;at=none;" + named(waits)) && lines[3].Contains("; mount={entry=True;destroyed=False;visible=True;at=(") && lines[3].Contains(named(bear.Commands.Move)), "no pointer is told as none: " + lines.Last());
            bear.Commands.InterruptAll();
            table.World.Dismount(partner);
            sample();
            table.Check(seen.Count == 0 && reported.Count == 0, "without the second one nothing is left of the markers");
            return;
        }
        if (what == "a report inside a report")
        {
            var first = table.Mount.Commands.Move;
            UnitCommand second = null;
            var seen = (System.Collections.IDictionary)observer.Get("markerSeen");
            var inside = 0;
            heard = line =>
            {
                if (!line.StartsWith("Mounted marker observation: ")) return;
                heard = null;
                // Another command of the rider's: a state of its own, which only a sample that really looks can report.
                table.Send(table.Rider, 24, 0);
                second = table.Rider.Commands.Move;
                second.CreatedByPlayer = true;
                // The two pointers stand in different places, and were put there in different frames.
                var marks = Kingmaker.UI.ClickPointerManager.Instance.UnitMarks;
                var placed = ModType(root, "MountedDestinationMarkers").GetMethod("RecordPlacement", BindingFlags.Static | BindingFlags.NonPublic);
                marks[table.Rider].transform.position = new Vector3(1, 2, 3);
                marks[table.Mount].transform.position = new Vector3(4, 5, 6);
                placed.Invoke(null, new object[] { table.Rider, 71 });
                placed.Invoke(null, new object[] { table.Mount, 72 });
                sample();
                inside = lines.Count;
            };
            UnityStandIn.Advance(0.3f);
            var began = Time.unscaledTime;
            observer.Call("Update");
            var said = string.Join(" / ", lines.ToArray());
            table.Check(heard == null && second != null && second != first, "the rider got a command while the first line was written");
            table.Check(inside == 2 && lines.Count == 2 && lines.All(line => line.StartsWith("Mounted marker observation: ")) && lines[0] != lines[1], "the sample inside wrote a line of its own, and nothing failed: " + said);
            table.Check(lines[1].Contains("command=UnitMoveTo#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(second).ToString("x")), "about the command it was given: " + said);
            // Each of the two is described with its own command, its own way and its own pointer, and with nothing of the other's.
            Func<UnitEntityData, UnitCommand, bool, string, string, string, string> own = (unit, command, shown, at, way, rest) => "{entry=True;destroyed=False;visible=" + shown + ";at=" + at + ";command=UnitMoveTo#" +
                System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(command).ToString("x") + ";executor=" + unit.UniqueId + ";target=" + way + ";finished=False;createdByPlayer=" + command.CreatedByPlayer +
                ";marker=True;queued=False;cutscene=False;ai=False;placedForCommand=True;placementFrame=" + rest;
            Func<string, string> part = name => lines[1].Substring(lines[1].IndexOf("; " + name + "={") + name.Length + 3).Split('}')[0];
            string ofRider = own(table.Rider, second, false, "(1.00,2.00,3.00)", "(24.00,0.00,0.00)", "71;seenSeconds=0.00;class=HiddenPointer"),
                ofMount = own(table.Mount, first, true, "(4.00,5.00,6.00)", "(20.00,0.00,0.00)", "72;seenSeconds=0.30;class=InternalMoveRequestsMarker");
            table.Check(part("rider") == ofRider, "the rider's part is " + ofRider + ", not " + part("rider"));
            table.Check(part("mount") == ofMount, "the mount's part is " + ofMount + ", not " + part("mount"));
            // The outer sample still knows its own commands when it ends: the mount's is remembered since the outer sample began.
            table.Check(seen.Contains(first) && (float)seen[first] == began, "the outer sample keeps the time it first saw the mount's command");
            sample();
            table.Check(lines.Count == 2, "and one line for one state: " + string.Join(" / ", lines.ToArray()));
            return;
        }
        if (what == "a finished command")
        {
            System.Collections.IDictionary seen = (System.Collections.IDictionary)observer.Get("markerSeen"), started = (System.Collections.IDictionary)observer.Get("started");
            table.Send(table.Rider, 24, 0);
            UnitCommand ofMount = table.Mount.Commands.Move, ofRider = table.Rider.Commands.Move;
            sample();
            table.Check(ofRider != null && seen.Contains(ofMount) && seen.Contains(ofRider) && started.Contains(ofRider), "both commands are remembered while they run");
            empty("an ordinary sample");
            foreach (var unit in new[] { table.Rider, table.Mount }) unit.Commands.InterruptAll();
            table.Frames(2);
            table.Check(table.Rider.Commands.Move == null && table.Rider.Commands.Queue.Count == 0 && table.Mount.Commands.Move == null && ofMount.IsFinished && ofRider.IsFinished, "both are over, long before the rider's would be reported");
            sample();
            table.Check(!seen.Contains(ofMount) && !seen.Contains(ofRider) && seen.Count == 0 && started.Count == 0, "and forgotten in the next sample: " + seen.Count + ", " + started.Count);
            empty("a sample without commands");
            // A way to another area stands in a slot of its own: with nothing else to see, it is seen.
            var way = (UnitCommand)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(UnitAreaTransition));
            way.Set("Executor", table.Rider);
            var slots = table.Rider.Commands.Raw;
            var free = Array.IndexOf(slots, null);
            table.Check(free >= 0 && table.Rider.Commands.Move == null, "the rider has a free slot and no move");
            slots[free] = way;
            sample();
            slots[free] = null;
            // Two lookups of their own: the command whose marker the game shows, and the commands a rider holds.
            table.Check(started.Contains(way) && started.Count == 1, "the rider's way to another area is noticed");
            table.Check(seen.Contains(way) && seen.Count == 1, "and is the command that the rider's marker stands for");
            sample();
            table.Check(started.Count == 0 && seen.Count == 0, "and both are forgotten when it is gone");
            // A move that waits in the rider's queue behind something else, with nothing under way: the game shows its marker, so it is seen as well.
            var ahead = (UnitCommand)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(UnitInteractWithObject));
            ahead.Set("Executor", table.Rider);
            table.Rider.Commands.Queue.AddLast(ahead);
            var waits = new UnitMoveTo(new Vector3(24, 0, 0), 0.3f) { ShowTargetMarker = true };
            waits.Set("Executor", table.Rider);
            table.Rider.Commands.Queue.AddLast(waits);
            var after = new UnitMoveTo(new Vector3(24, 0, 9), 0.3f) { ShowTargetMarker = true };
            after.Set("Executor", table.Rider);
            table.Rider.Commands.Queue.AddLast(after);
            table.Check(table.Rider.Commands.Move == null && table.Rider.Commands.Queue.SequenceEqual(new[] { ahead, waits, after }), "two moves wait behind another order and none is under way");
            sample();
            table.Check(seen.Contains(waits) && seen.Count == 1 && started.Contains(waits) && started.Contains(after) && started.Count == 2, "both waiting moves are seen, and the marker stands for the first: " + seen.Count + ", " + started.Count);
            table.Rider.Commands.Queue.Remove(waits);
            sample();
            table.Check(seen.Contains(after) && seen.Count == 1 && started.Contains(after) && started.Count == 1, "then for the second: " + seen.Count + ", " + started.Count);
            table.Rider.Commands.Queue.Remove(after);
            sample();
            table.Check(seen.Count == 0 && started.Count == 0, "and forgotten when it waits no longer");
            table.Rider.Commands.Queue.Remove(ahead);
            lines.Clear();
            // What is remembered of a pair goes when the pair does: the leg of its walk, and the line that was written about it.
            System.Collections.IDictionary legs = (System.Collections.IDictionary)observer.Get("legs"), reported = (System.Collections.IDictionary)observer.Get("markerReported");
            table.Select(table.Rider);
            table.Send(table.Mount, 12, 8);
            table.Mount.Commands.Move.CreatedByPlayer = true;
            sample();
            table.Check(legs.Count == 1, "the player's walk is followed: " + string.Join(" / ", lines.ToArray()));
            table.GetOff();
            sample();
            table.Check(legs.Count == 0, "and no longer once the rider is off");
            table.GetOn();
            table.Send(table.Mount, 20, 0);
            Kingmaker.UI.ClickPointerManager.Instance.UnitMarks[table.Mount].IsVisible = true;
            sample();
            table.Check(reported.Count == 1, "the marker is reported");
            table.GetOff();
            sample();
            table.Check(reported.Count == 0, "and nothing of it is kept for a pair that is no more");
            table.Check(!lines.Any(line => line.Contains("skipped") || line.Contains("stopped")), "no sample failed: " + string.Join(" / ", lines.ToArray()));
            return;
        }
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
            empty("a failed sample");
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
        var old = unit.UniqueId;
        ((Kingmaker.EntitySystem.EntityDataBase)unit).Set("UniqueId", id);
        unit.View.UniqueId = id;
        byId[id] = unit;
        // Whoever names the unit names it by the new id: the party's lists, the leader and its group.
        var player = Game.Instance.Player;
        foreach (var list in new[] { player.PartyCharacters, player.RemoteCompanions, player.DetachedPartyCharacters, (List<UnitReference>)unit.Group.Get("m_Units") })
            for (var at = 0; at < list.Count; at++) if (list[at].UniqueId == old) list[at] = unit;
        if (((UnitReference)player.Get("m_MainCharacter")).UniqueId == old) player.Set("m_MainCharacter", (UnitReference)unit);
    }

    private static void Settled(string state, Table table, object root, object controls, List<UnitEntityData> party, UnitEntityData stranger, List<KeyValuePair<UnitEntityData, UnitEntityData>> riding, params UnitEntityData[] fighters)
    {
        for (var i = 0; i < 30; i++) table.World.Frame();
        var abilities = table.Rider.Descriptor.Abilities;
        table.Check(Own(table.Rider).Length > 0 && table.Rider.UISettings.Slots.Count(OwnSlot) == 1, "the rider has the mod's controls and one shortcut");
        // Everybody there: the party, its animals, the reserve, the townsmen and an enemy.
        var everybody = Game.Instance.State.Units.Concat(party).Concat(riding.Select(pair => pair.Value)).Concat(new[] { table.Mount }).Distinct().ToArray();
        Func<UnitEntityData, MechanicActionBarSlot[]> bar = unit => unit.UISettings?.Slots?.ToArray() ?? new MechanicActionBarSlot[0];
        var facts = everybody.Select(unit => unit.Descriptor.Abilities.Enumerable.ToArray()).ToArray();
        var bars = everybody.Select(bar).ToArray();

        var world = root.Get("world");
        Func<string, Action> update = service => Bind(root.Get(service), "Update");
        Action stale = Bind(root.Get("mountedShield"), "Update", false), ordinary = Bind(root.Get("mountedShield"), "Update", true);
        Action observer = update("explorationObserver"), defense = update("mountedCombatDefense"), saddles = update("mountSaddles"), whole = Bind(root, "Update", GameWorld.FrameSeconds);
        var bridge = ModType(root, "PatchBridge");
        // The lookups that cost nothing also find the right pair.
        Action<string> found = when =>
        {
            var owners = new List<object>();
            foreach (var pair in riding)
            {
                object ofRider = world.Call("ForActor", pair.Key), ofMount = world.Call("ForActor", pair.Value), owner = ofRider?.Get("Relationship");
                table.Check(owner != null && ofRider == ofMount && owner.Get("Rider") == pair.Key && owner.Get("Mount") == pair.Value && owner.Get("State").ToString() == "Mounted", state + when + ": the pair of " + pair.Key.UniqueId + " and its mount is found from both");
                table.Check(Owner(bridge, pair.Key.Commands) == owner && Owner(bridge, pair.Value.Commands) == owner, state + when + ": and from the commands of both");
                owners.Add(owner);
            }
            table.Check(owners.Distinct().Count() == riding.Count, state + when + ": each pair is one of its own");
            foreach (var unit in party.Concat(new[] { table.Mount, stranger }).Where(unit => !riding.Any(pair => pair.Key == unit || pair.Value == unit)))
            {
                var none = world.Call("ForActor", unit);
                table.Check((none == null || none.Get("Relationship").Get("State").ToString() != "Mounted") && (unit == table.Rider || unit == table.Mount || none == null && Owner(bridge, unit.Commands) == null), state + when + ": " + unit.UniqueId + " rides in no pair");
            }
        };
        // The state that is measured, asked for before and after: who fights how, whose turn it is, and that nobody does anything.
        Action<string> still = when =>
        {
            bool fight = state.StartsWith("fight"), turns = state.StartsWith("turns");
            table.Check(Game.Instance.Player.IsInCombat == (fight || turns) && TurnBased.Controllers.CombatController.IsInTurnBasedCombat() == turns, state + when + ": the party is in the state that is measured");
            table.Check(fighters.Length == (fight || turns ? party.Count + 2 : 0), state + when + ": the pair, five others and an enemy fight, or nobody");
            foreach (var unit in everybody) table.Check(unit.CombatState.IsInCombat == fighters.Contains(unit), state + when + ": " + unit.UniqueId + " fights or not, as it should");
            table.Check(!turns || table.Turn != null && table.Turn.Unit == table.Rider && (table.Turn.Status == TurnBased.Controllers.TurnController.TurnStatus.Preparing || table.Turn.Status == TurnBased.Controllers.TurnController.TurnStatus.Acting), state + when + ": it is the rider's turn");
            foreach (var unit in everybody) table.Check(!Table.Orders(unit).Any(), state + when + ": " + unit.UniqueId + " does nothing");
        };
        found("");
        still("");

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
        found(" after the measurement");
        still(" after the measurement");

        for (var at = 0; at < everybody.Length; at++)
            table.Check(everybody[at].Descriptor.Abilities.Enumerable.SequenceEqual(facts[at]) && bar(everybody[at]).SequenceEqual(bars[at]), state + ": every ability and every slot of " + everybody[at].UniqueId + " is the same object");

        // And a change is seen at once, though the number of abilities stays the same.
        // Each of the mod's six controls by itself: one that belongs to the unit comes back, one that does not is taken away.
        var had = new List<string>();
        foreach (var unit in new[] { table.Rider, table.Mount })
            foreach (var name in new[] { "mountAbility", "dismountAbility", "riderPrimaryAbility", "mountPrimaryAbility", "mountedChargeAbility", "mountStateAbility" })
            {
                var control = (BlueprintAbility)controls.Get(name);
                table.Check(control != null, name + " is registered");
                var all = unit.Descriptor.Abilities;
                Func<Ability[]> held = () => all.Enumerable.Where(fact => fact.Blueprint == control).ToArray();
                var held0 = held();
                table.Check(held0.Length <= 1, state + ": " + name + " is there once or not at all");
                Ability other = null;
                if (held0.Length == 1)
                {
                    if (unit == table.Rider) had.Add(name);
                    all.RemoveFact(held0[0]);
                    other = (Ability)all.AddFact(Ordinary("in its place"), null);
                }
                else all.AddFact(control, null);
                table.Check(held().Length == 1 - held0.Length, state + ": " + name + " of " + unit.UniqueId + " was changed");
                controls.Call("Update");
                table.Check(held().Length == held0.Length && held().All(fact => fact.Active) && (other == null || all.Enumerable.Contains(other)), state + ": " + name + " of " + unit.UniqueId + " is put right in the next update");
                if (other != null) all.RemoveFact(other);
            }
        table.Check(had.Contains("mountStateAbility") && had.Contains("dismountAbility") == riding.Any(pair => pair.Key == table.Rider), state + ": the rider holds the shortcut's control, and the one for getting off while riding: " + string.Join(", ", had.ToArray()));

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
