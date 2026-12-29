using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.GameModes;
using Kingmaker.Items;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using TurnBased.Controllers;
using UnityEngine;

// The services that need the mod's own registered blueprints, each first proven to do its work and then measured.
static partial class Overhead
{
    [Scenario("The mod registers its animals and feats by itself, publishes them, and still sees a list that is changed in place", "Horse", "Mammoth")]
    private static void Registration(string animal)
    {
        var table = new Table(true, animal, Stock.Register);
        table.Frames(20);
        table.Check(Stock.Unhealthy(table.World) == null, "registered: " + Stock.Unhealthy(table.World));
        var animals = table.World.Service("horseCompanion");
        var shield = (BlueprintFeature)animals.Get("mountedShieldFeature");
        // Another mod writes into the very array the mod published: the same object, as long as before, only one entry is another.
        // Nobody asks for the feat here, so only the mod's ordinary update can notice, and it has to look into the array.
        var list = table.World.Find<BlueprintFeatureSelection>("MagusFeatSelection");
        list.AllFeatures[0] = shield;
        // The first copy stays; every other entry, the mod's and foreign ones, stays where it was.
        var copies = 0;
        var wanted = list.AllFeatures.Where(entry => !ReferenceEquals(entry, shield) || copies++ == 0).ToArray();
        table.Check(copies == 2, "there are two of it");
        table.Frames(1);
        table.Check(list.AllFeatures.Length == wanted.Length && !wanted.Where((entry, at) => !ReferenceEquals(entry, list.AllFeatures[at])).Any(), "the second copy in the same array is gone in the next frame, and nothing else");
        var basic = table.World.Find<BlueprintFeatureSelection>("BasicFeatSelection").AllFeatures;
        basic[Array.IndexOf(basic, shield)] = basic[0];
        table.Frames(1);
        table.Check((bool)animals.Get("mountedCombatPublication").Get("MountedShieldWithdrawn"), "a feat that is missing from the same array is withdrawn in the next frame");
        foreach (var name in Stock.FeatLists.Keys)
            table.Check(!table.World.Find<BlueprintFeatureSelection>(name).AllFeatures.Contains(shield), name + " no longer offers it");
        // Asked last: the question itself puts lists in order.
        table.Check(!(bool)animals.Call("IsMountedShieldAvailable"), "and it stays unavailable");
    }

    [Scenario("The defense service's scan finds a spent use in real time and not in turns, and what the scan costs", "no buffs", "twenty buffs each", "turns")]
    private static void Scan(string what)
    {
        List<UnitEntityData> party; UnitEntityData stranger;
        var table = Roster(out party, out stranger);
        var root = Root(table.World);
        object defense = root.Get("mountedCombatDefense"), animals = root.Get("horseCompanion");
        table.GetOn();
        if (what == "turns") table.Fight(new[] { table.Rider, table.Mount }.Concat(party.Skip(1)).Concat(new[] { table.World.Enemy("Enemy", 14, 0) }).ToArray());
        var units = Game.Instance.State.Units.ToArray();
        if (what == "twenty buffs each")
        {
            var ordinary = Enumerable.Range(0, 20).Select(index => table.World.Shipped<BlueprintBuff>("buff-" + index, "Buff" + index, made => made.Stacking = StackingType.Replace)).ToArray();
            foreach (var unit in units) foreach (var buff in ordinary) unit.Descriptor.Buffs.AddBuff(buff, unit, null);
        }
        table.Frames(40);
        table.Check(Stock.Unhealthy(table.World) == null && (bool)defense.Get("Ready"), "the service is ready");
        table.Check(Game.Instance.CurrentMode == GameModeType.Default && CombatController.IsInTurnBasedCombat() == (what == "turns"), "the game runs in the mode that is measured");
        BlueprintBuff spent = Marker(table, animals, "Spent", "58f4c1e7a0d94b26973ae6b12d08c7f1"), owed = Marker(table, animals, "Owed", "0bd7e3926c5f41a8b164d8f3e27a9c50"), window = Marker(table, animals, "Window", "c2a65f18d7e3490bb8f4167e0a3dc952");
        table.Check(spent != owed && owed != window && window != spent, "the three markers are three");
        var facts = units.Sum(unit => unit.Descriptor.Buffs.RawFacts.Count);
        table.Check(facts == (what == "twenty buffs each" ? units.Length * 20 : 0), "the roster holds the buffs it should: " + facts);

        // A known change: a unit the service has nothing else to do with holds a spent or an owed use. Only the scan starts its
        // window. Where nothing scans, the marker has to be there still.
        var update = Bind(defense, "Update");
        Func<BlueprintBuff, bool> answers = marker =>
        {
            var marked = Game.Instance.State.Units.First(unit => unit.UniqueId == stranger.UniqueId).Descriptor.Buffs;
            table.Check(marked.AddBuff(marker, stranger, null) != null && marked.GetBuff(marker) != null && marked.GetBuff(window) == null, "the unit holds " + marker.name);
            for (var frame = 0; frame < 31; frame++) { UnityStandIn.Advance(GameWorld.FrameSeconds); update(); }
            var started = marked.GetBuff(window) != null;
            // Outside a fight a spent use becomes its window, and an owed one stays owed beside it, now with an end.
            var left = marked.GetBuff(marker);
            table.Check(!started ? left != null && left.IsPermanent : marker == spent ? left == null : left != null && !left.IsPermanent, marker.name + " follows its rule, and is untouched where nothing scans");
            marked.RemoveFact(marker);
            marked.RemoveFact(window);
            table.Check(marked.GetBuff(marker) == null && marked.GetBuff(window) == null, "nothing of it is left");
            return started;
        };
        Func<bool> scans = () => { bool one = answers(spent), other = answers(owed); table.Check(one == other, "a spent and an owed use are found alike"); return one; };
        table.Check(scans() == (what != "turns"), "the scan answers before the measurement");

        var due = Engine.Field(defense.GetType(), "nextObservationFrame");
        // Between two scans: the next one is far away. Then every call is due: the frame of the next scan moves on with each.
        due.SetValue(defense, int.MaxValue);
        Cost(what, "defense, a frame between two scans", update);
        table.Check((int)due.GetValue(defense) == int.MaxValue, "no scan was among them");
        due.SetValue(defense, 0);
        int from = UnityStandIn.Frame;
        Cost(what, "defense, one " + (what == "turns" ? "due frame, no scan in turns" : "scan") + " over " + units.Length + " units with " + facts + " buffs", () => { UnityStandIn.Frame += 29; update(); });
        table.Check(UnityStandIn.Frame == from + 30 * (WarmUp + Trials * Calls) && (int)due.GetValue(defense) == UnityStandIn.Frame + 30, "every call was due");
        Cost(what, "defense, an ordinary frame (one in thirty is due)", update);
        table.Check(scans() == (what != "turns"), "the scan answers after the measurement");
        table.Check(units.Sum(unit => unit.Descriptor.Buffs.RawFacts.Count) == facts, "the buffs are the same as before");

        // How often the units are really gone through, counted after the measurement because the counter itself costs time.
        var walk = defense.GetType().GetMethod("ObserveUnits", BindingFlags.Instance | BindingFlags.NonPublic);
        HarmonyInstance.Create("kmc.tests.scan").Patch(walk, new HarmonyMethod(typeof(Overhead).GetMethod(nameof(Walked), BindingFlags.Static | BindingFlags.NonPublic)));
        walks = 0;
        walk.Invoke(defense, null);
        table.Check(walks == 1, "the counter counts");
        due.SetValue(defense, 0);
        walks = 0;
        for (var frame = 0; frame < 90; frame++) { UnityStandIn.Advance(GameWorld.FrameSeconds); update(); }
        table.Check(walks == (what == "turns" ? 0 : 3), "the units are gone through " + walks + " times in ninety frames");

        // The same question to a service that is switched off, or that lost its feat: this is what a skipped scan looks like.
        if (what == "turns") return;
        defense.Set("Enabled", false);
        table.Check(!scans(), "a disabled scan does not pass for one");
        defense.Set("Enabled", true);
        var feat = animals.Get("mountedCombatFeature");
        animals.Set("mountedCombatFeature", null);
        table.Check(!scans(), "a scan without the registered feat does not pass for one");
        animals.Set("mountedCombatFeature", feat);
        table.Check(scans(), "and it answers again");
    }

    private static int walks;
    private static void Walked() { walks++; }

    // One of the mod's markers, and that it is registered under its id.
    private static BlueprintBuff Marker(Table table, object animals, string name, string id)
    {
        var marker = (BlueprintBuff)animals.Get("mountedCombat" + name + "Buff");
        table.Check(marker != null && marker.AssetGuid == id && ReferenceEquals(table.World.Find<BlueprintBuff>(id), marker), "the marker " + name + " is registered");
        return marker;
    }

    [Scenario("A rider with Mounted Shield and a real shield covers the mount, for as long as the shield is worn, and what that costs", "with Shield Focus", "with both focus feats")]
    private static void Shield(string what)
    {
        List<UnitEntityData> party; UnitEntityData stranger;
        var table = Roster(out party, out stranger);
        var world = table.World;
        object root = Root(world), animals = root.Get("horseCompanion"), service = root.Get("mountedShield");
        // Shield Focus is what the feat asks for. The shield's own 2, and 1 for each focus feat.
        foreach (var feat in new[] { "mountedCombatFeature", "shieldFocusFeature", "mountedShieldFeature" }) table.Rider.Descriptor.Progression.Features.AddFeature((BlueprintFeature)animals.Get(feat));
        if (what == "with both focus feats") table.Rider.Descriptor.Progression.Features.AddFeature((BlueprintFeature)animals.Get("greaterShieldFocusFeature"));
        var amount = what == "with both focus feats" ? 4 : 3;
        table.GetOn();
        table.Frames(5);
        Func<int> ac = () => table.Mount.Stats.AC.ModifiedValue;
        var bare = ac();
        world.Shield(table.Rider);
        table.Check(table.Rider.Stats.AC.GetDescriptorBonus(ModifierDescriptor.Shield) == 2, "the shield protects the rider");
        table.Frames(1);
        table.Check(ac() == bare + amount, "the mount's AC is " + bare + " + " + amount + " in the next frame: " + ac());
        table.Frames(60);
        table.Check(ac() == bare + amount && (int)service.Get("AppliedCount") == 1, "and it is written only once");
        Action stale = Bind(service, "Update", false), ordinary = Bind(service, "Update", true);
        table.Check(Stock.Unhealthy(world) == null, "registered and published when it is measured: " + Stock.Unhealthy(world));
        Cost(what, "shield, both passes, one rider with the feat and a shield", () => { stale(); ordinary(); });
        table.Check(ac() == bare + amount && (int)service.Get("AppliedCount") == 1, "nothing was written while it was measured");
        table.Check(Stock.Unhealthy(world) == null, "and it still is: " + Stock.Unhealthy(world));
        var worn = table.Rider.Body.SecondaryHand.MaybeItem;
        table.Rider.Body.SecondaryHand.RemoveItem();
        table.Frames(1);
        table.Check(ac() == bare, "without the shield the mount's AC is as before");
        Cost(what, "shield, both passes, the same rider without the shield", () => { stale(); ordinary(); });
        table.Rider.Body.SecondaryHand.InsertItem(worn);
        table.Frames(1);
        table.Check(ac() == bare + amount, "with it, it comes back");
        table.GetOff();
        table.Frames(1);
        table.Check(ac() == bare, "a mount without its rider is not covered");
        table.GetOn();
        table.Frames(1);
        table.Check(ac() == bare + amount, "and is again after mounting");
        // The two passes apart: the one that runs while ordinary updates wait writes nothing new, but takes off what is stale.
        service.Get("ledger").Call("Release", table.Rider);
        table.Check(ac() == bare, "the bonus is taken off while the rider still earns it");
        stale();
        table.Check(ac() == bare, "the removing pass adds nothing");
        ordinary();
        table.Check(ac() == bare + amount, "the ordinary pass does");
        // Another mod takes the feat out of the very array the mod published.
        var basic = world.Find<BlueprintFeatureSelection>("BasicFeatSelection").AllFeatures;
        basic[Array.IndexOf(basic, (BlueprintFeature)animals.Get("mountedShieldFeature"))] = basic[0];
        table.Check((int)service.Call("Amount", table.Rider, table.Mount) == 0, "the feat gives nothing from the same frame on");
        table.Check(ac() == bare + amount, "the bonus is still written");
        stale();
        table.Check(ac() == bare, "the removing pass alone takes it off");
        table.Frames(1);
        table.Check(ac() == bare, "and it stays off in the next");
    }

    // What changes is not free, and is not meant to be: reported by phase, so that the settled numbers are not taken for these.
    [Scenario("What the mod's update costs while something happens, by phase", "Horse")]
    private static void Phases(string animal)
    {
        Restart.Install();
        List<UnitEntityData> party; UnitEntityData stranger;
        long bytes = 0, most = 0; var frames = 0;
        Action<string, Action> phase = (name, act) =>
        {
            bytes = most = 0; frames = 0;
            act();
            if (frames == 0) throw new CheckFailed(name + ": no update of the mod was measured");
            Runner.Trace("PHASE | " + name + " | " + frames + " frames | " + bytes / frames + " bytes a frame | " + most + " at most");
        };
        // Mounting and dismounting happen in the call itself, before the next update: the game's part and the stand-in's are in it.
        Action<string, Action> transition = (name, act) =>
        {
            var before = Allocated();
            act();
            var used = Allocated() - before;
            Runner.Trace("CALL | " + name + " | " + used + " bytes, the game's own work included");
        };
        // Every update of the mod is measured from the one in which it registers its animals and feats.
        var table = Roster(out party, out stranger, world =>
        {
            Stock.Ship(world);
            var mod = world.Get("mod");
            var call = (Action<UnityModManagerNet.UnityModManager.ModEntry, float>)mod.Get("OnUpdate");
            mod.Set("OnUpdate", (Action<UnityModManagerNet.UnityModManager.ModEntry, float>)((entry, delta) =>
            {
                var before = Allocated();
                call(entry, delta);
                var used = Allocated() - before;
                bytes += used; most = Math.Max(most, used); frames++;
            }));
            if (world.Service("horseCompanion").Get("State").ToString() != "Pending") throw new CheckFailed("the animals are registered before they are measured");
            phase("the update that registers the animals and feats", world.Frame);
            Stock.Registered(world);
            bytes = most = 0; frames = 0;
        });
        Runner.Trace("PHASE | the first updates while the party arrives | " + frames + " frames | " + bytes / frames + " bytes a frame | " + most + " at most");
        phase("the first 30 frames of the full party", () => table.Frames(30));
        phase("30 frames unchanged, on foot", () => table.Frames(30));
        transition("mounting", table.GetOn);
        phase("5 frames after mounting", () => table.Frames(5));
        phase("60 frames unchanged, mounted", () => table.Frames(60));
        phase("the pair and five others walk", () =>
        {
            table.Select(party.ToArray());
            var walkers = new[] { table.Mount }.Concat(party.Skip(1)).ToArray();
            var from = walkers.Select(unit => unit.Position).ToArray();
            table.Walk(12, 8);
            table.Until(() => walkers.Select((unit, at) => (unit.Position - from[at]).magnitude).All(way => way > 1) && (table.Mount.Position - from[0]).magnitude > 6, 10, "the mount and all five others walk");
        });
        table.Seconds(6);
        transition("dismounting", table.GetOff);
        phase("5 frames after dismounting", () => table.Frames(5));
        transition("mounting again", table.GetOn);
        phase("5 frames after mounting again", () => table.Frames(5));
        var enemy = table.World.Enemy("Enemy", table.Mount.Position.x + 2.6f, table.Mount.Position.z);
        Restart.Rolls rolls;
        Restart.Meet(table, enemy, out rolls, party.Skip(1).ToArray());
        table.Select(table.Rider);
        phase("a fight in turns begins", () => table.Fight(new[] { table.Rider, table.Mount }.Concat(party.Skip(1)).Concat(new[] { enemy }).ToArray()));
        phase("the rider attacks", () =>
        {
            var blows = rolls.Of(table.Rider, enemy);
            table.Attack(enemy);
            table.Until(() => rolls.Of(table.Rider, enemy) > blows, 8, "a new blow falls");
        });
        table.Check(Stock.Unhealthy(table.World) == null, "registered to the end");
    }
}
