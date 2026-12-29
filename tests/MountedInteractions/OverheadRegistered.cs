using System;
using System.Collections.Generic;
using System.Linq;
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
        var list = table.World.Find<BlueprintFeatureSelection>("MagusFeatSelection");
        // Another mod writes a second copy into the very array the mod published, or into one of its own.
        list.AllFeatures = list.AllFeatures.Concat(new[] { shield }).ToArray();
        table.Frames(1);
        table.Check(Stock.Unhealthy(table.World) == null, "a second copy is gone in the next frame: " + Stock.Unhealthy(table.World));
        // The array stays the same object and as long; only the entry is another one. Every frame has to look into it.
        var basic = table.World.Find<BlueprintFeatureSelection>("BasicFeatSelection").AllFeatures;
        basic[Array.IndexOf(basic, shield)] = basic[0];
        table.Check(!(bool)animals.Call("IsMountedShieldAvailable"), "the feat is unavailable in the same frame");
        table.Frames(1);
        table.Check((bool)animals.Get("mountedCombatPublication").Get("MountedShieldWithdrawn"), "the feat is withdrawn");
        foreach (var name in Stock.FeatLists.Keys)
            table.Check(!table.World.Find<BlueprintFeatureSelection>(name).AllFeatures.Contains(shield), name + " no longer offers it");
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
        BlueprintBuff spent = (BlueprintBuff)animals.Get("mountedCombatSpentBuff"), window = (BlueprintBuff)animals.Get("mountedCombatWindowBuff");
        var facts = units.Sum(unit => unit.Descriptor.Buffs.RawFacts.Count);
        table.Check(facts == (what == "twenty buffs each" ? units.Length * 20 : 0), "the roster holds the buffs it should: " + facts);

        // A known change: a unit the service has nothing else to do with holds a spent use. Only the scan starts its window.
        var update = Bind(defense, "Update");
        Func<bool> scans = () =>
        {
            var marked = Game.Instance.State.Units.First(unit => unit.UniqueId == stranger.UniqueId).Descriptor.Buffs;
            table.Check(marked.AddBuff(spent, stranger, null) != null && marked.GetBuff(window) == null, "the use is spent");
            for (var frame = 0; frame < 31; frame++) { UnityStandIn.Advance(GameWorld.FrameSeconds); update(); }
            var started = marked.GetBuff(window) != null && marked.GetBuff(spent) == null;
            marked.RemoveFact(spent);
            marked.RemoveFact(window);
            return started;
        };
        table.Check(scans() == (what != "turns"), "the scan answers before the measurement");

        var due = Engine.Field(defense.GetType(), "nextObservationFrame");
        Action between = () => { UnityStandIn.Now += GameWorld.FrameSeconds; update(); };
        Action sweep = () => { UnityStandIn.Frame += 30; update(); };
        // The frame of the next scan moves on once for each call, and not once in the frames between.
        int first = (int)due.GetValue(defense), started30 = UnityStandIn.Frame;
        UnityStandIn.Frame = Math.Max(UnityStandIn.Frame, first);
        update();
        started30 = UnityStandIn.Frame;
        table.Check((int)due.GetValue(defense) == started30 + 30, "a scan every thirty frames");
        Cost(what, "defense, a frame between two scans", between);
        table.Check((int)due.GetValue(defense) == started30 + 30, "no scan was among them");
        const int calls = 100 + 5 * 500;
        Cost(what, "defense, one " + (what == "turns" ? "due frame, no scan in turns" : "scan") + " over " + units.Length + " units with " + facts + " buffs", sweep);
        table.Check((int)due.GetValue(defense) == started30 + 30 * calls + 30, "every call was due");
        Cost(what, "defense, an ordinary frame (one in thirty is due)", () => { UnityStandIn.Advance(GameWorld.FrameSeconds); update(); });
        table.Check(scans() == (what != "turns"), "the scan answers after the measurement");
        table.Check(units.Sum(unit => unit.Descriptor.Buffs.RawFacts.Count) == facts, "the buffs are the same as before");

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

    [Scenario("A rider with Mounted Shield and a real shield covers the mount, for as long as the shield is worn, and what that costs", "heavy shield", "with both focus feats")]
    private static void Shield(string what)
    {
        List<UnitEntityData> party; UnitEntityData stranger;
        var table = Roster(out party, out stranger);
        var world = table.World;
        object root = Root(world), animals = root.Get("horseCompanion"), service = root.Get("mountedShield");
        foreach (var feat in new[] { "mountedCombatFeature", "mountedShieldFeature" }) table.Rider.Descriptor.Progression.Features.AddFeature((BlueprintFeature)animals.Get(feat));
        var amount = 2;
        if (what == "with both focus feats") foreach (var feat in new[] { "shieldFocusFeature", "greaterShieldFocusFeature" }) { table.Rider.Descriptor.Progression.Features.AddFeature((BlueprintFeature)animals.Get(feat)); amount++; }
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
        Cost(what, "shield, both passes, one rider with the feat and a shield", () => { stale(); ordinary(); });
        table.Check(ac() == bare + amount && (int)service.Get("AppliedCount") == 1, "nothing was written while it was measured");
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
    }

    // What changes is not free, and is not meant to be: reported by phase, so that the settled numbers are not taken for these.
    [Scenario("What the mod's update costs while something happens, by phase", "Horse")]
    private static void Phases(string animal)
    {
        Restart.Install();
        List<UnitEntityData> party; UnitEntityData stranger;
        var table = Roster(out party, out stranger);
        var mod = table.World.Get("mod");
        var update = (Delegate)mod.Get("OnUpdate");
        long bytes = 0, most = 0; var frames = 0;
        var call = (Action<UnityModManagerNet.UnityModManager.ModEntry, float>)update;
        mod.Set("OnUpdate", (Action<UnityModManagerNet.UnityModManager.ModEntry, float>)((entry, delta) =>
        {
            var before = Allocated();
            call(entry, delta);
            var used = Allocated() - before;
            bytes += used; most = Math.Max(most, used); frames++;
        }));
        Action<string, Action> phase = (name, act) =>
        {
            bytes = most = 0; frames = 0;
            act();
            Runner.Trace("PHASE | " + name + " | " + frames + " frames | " + (frames == 0 ? 0 : bytes / frames) + " bytes a frame | " + most + " at most");
        };
        phase("the first 30 frames of the full party", () => table.Frames(30));
        phase("30 frames unchanged, on foot", () => table.Frames(30));
        phase("mounting and 5 frames", () => { table.GetOn(); table.Frames(5); });
        phase("60 frames unchanged, mounted", () => table.Frames(60));
        phase("the pair and five others walk", () =>
        {
            table.Select(party.ToArray());
            var from = table.Mount.Position; var others = party.Skip(1).Select(unit => unit.Position).ToArray();
            table.Walk(12, 8);
            table.Until(() => (table.Mount.Position - from).magnitude > 6, 10, "the mount walks");
            table.Check(party.Skip(1).Where((unit, at) => (unit.Position - others[at]).magnitude > 1).Any(), "others walk as well");
        });
        table.Seconds(6);
        phase("dismounting and 5 frames", () => { table.GetOff(); table.Frames(5); });
        phase("mounting again and 5 frames", () => { table.GetOn(); table.Frames(5); });
        var enemy = table.World.Enemy("Enemy", table.Mount.Position.x + 2.6f, table.Mount.Position.z);
        Restart.Rolls rolls;
        Restart.Meet(table, enemy, out rolls, party.Skip(1).ToArray());
        table.Select(table.Rider);
        phase("a fight in turns begins", () => table.Fight(new[] { table.Rider, table.Mount }.Concat(party.Skip(1)).Concat(new[] { enemy }).ToArray()));
        phase("the rider attacks", () =>
        {
            table.Attack(enemy);
            table.Until(() => rolls.Of(table.Rider, enemy) > 0, 8, "the blow falls");
        });
        table.Check(Stock.Unhealthy(table.World) == null, "registered to the end");
    }
}
