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
    [Scenario("An unchanged feat publication allocates nothing and still repairs changes in the same frame", "Horse")]
    private static void FeatBudget(string animal)
    {
        var table = new Table(true, animal, Stock.Register);
        table.Frames(20);
        var world = table.World;
        var animals = world.Service("horseCompanion");
        var refresh = Bind(animals, "RefreshMountedArcheryPublicationReported");
        table.Check(Stock.Unhealthy(world) == null, "registered and offered before measurement: " + Stock.Unhealthy(world));
        var lists = Stock.FeatLists.Keys.Select(name => world.Find<BlueprintFeatureSelection>(name)).ToArray();
        var arrays = lists.Select(list => list.AllFeatures).ToArray();
        var entries = arrays.Select(array => array.ToArray()).ToArray();

        // Only the direct, bound service call is inside the measured action.
        var worst = Cost(animal, "companions: settled full feat verification", refresh);
        table.Check(Stock.Unhealthy(world) == null, "still offered after measurement: " + Stock.Unhealthy(world));
        for (var i = 0; i < lists.Length; i++)
        {
            var actual = lists[i].AllFeatures;
            table.Check(ReferenceEquals(actual, arrays[i]) && actual.Length == entries[i].Length &&
                !actual.Where((item, at) => !ReferenceEquals(item, entries[i][at])).Any(), "a settled selection retains its array and entries");
        }

        // The same delegate sees two edits with no frame advance or availability query between them.
        var shield = (BlueprintFeature)animals.Get("mountedShieldFeature");
        var magus = world.Find<BlueprintFeatureSelection>("MagusFeatSelection");
        magus.AllFeatures[0] = shield;
        var copies = 0;
        var wanted = magus.AllFeatures.Where(item => !ReferenceEquals(item, shield) || copies++ == 0).ToArray();
        table.Check(copies == 2, "the optional selection has a duplicate");
        refresh();
        table.Check(magus.AllFeatures.Length == wanted.Length &&
            !wanted.Where((item, at) => !ReferenceEquals(item, magus.AllFeatures[at])).Any(), "the first copy and foreign order survive");

        var basic = world.Find<BlueprintFeatureSelection>("BasicFeatSelection").AllFeatures;
        var atShield = Array.FindIndex(basic, feat => ReferenceEquals(feat, shield));
        table.Check(atShield >= 0 && !ReferenceEquals(basic[0], shield), "the required selection can lose Shield");
        basic[atShield] = basic[0];
        refresh();
        var publication = animals.Get("mountedCombatPublication");
        table.Check((bool)publication.Get("MountedShieldWithdrawn") && !(bool)publication.Get("MountedArcheryWithdrawn"),
            "the next read in the same frame withdraws only Shield");
        foreach (var list in lists)
            table.Check(!list.AllFeatures.Any(item => ReferenceEquals(item, shield)), "Shield was removed everywhere");

        // A withdrawn feat, and then a suspended one beside it, are settled states as well.
        var archery = (BlueprintFeature)animals.Get("mountedArcheryFeature");
        Action<BlueprintFeature> comesBack = feat =>
        {
            foreach (var list in lists) table.Check(!list.AllFeatures.Any(item => ReferenceEquals(item, feat)), feat.name + " is in no list");
            magus.AllFeatures[0] = feat;
            refresh();
            table.Check(!magus.AllFeatures.Any(item => ReferenceEquals(item, feat)), feat.name + " put back in place is gone in the next call");
        };
        var suspend = publication.GetType().GetMethod("Suspend");
        worst = Math.Max(worst, Cost(animal, "companions: settled, Shield withdrawn", refresh));
        comesBack(shield);
        table.Check(lists.Any(list => list.AllFeatures.Any(item => ReferenceEquals(item, archery))), "Archery is offered until it is suspended");
        suspend.Invoke(publication, new[] { Enum.ToObject(suspend.GetParameters()[0].ParameterType, 0) });
        refresh();
        worst = Math.Max(worst, Cost(animal, "companions: settled, Shield withdrawn and Archery suspended", refresh));
        table.Check(!(bool)publication.Get("MountedArcheryWithdrawn"), "Archery is suspended, not withdrawn");
        comesBack(archery);
        comesBack(shield);
        table.Check(worst == 0, "settled full feat verification allocated up to " + worst + " bytes per call");
    }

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
        // The terms are read into one object again and again: a reading that ends early leaves nothing of the one before.
        table.Check((int)service.Call("Amount", table.Rider, table.Mount) == amount, "the rider earns it");
        service.Set("enabled", false);
        table.Check((int)service.Call("Amount", table.Rider, table.Mount) == 0, "a service that is off gives nothing");
        service.Set("enabled", true);
        table.Check((int)service.Call("Amount", table.Rider, table.Mount) == amount, "and gives it again");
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

    [Scenario("An attack on the second of two mounts counts its rider's shield as it is at that moment, before the next update", "Bear")]
    private static void Attacked(string animal)
    {
        List<UnitEntityData> party; UnitEntityData stranger;
        var table = Roster(out party, out stranger);
        var world = table.World;
        object root = Root(world), animals = root.Get("horseCompanion"), ledger = root.Get("mountedShield").Get("ledger");
        var second = party[1];
        var other = world.Animal(animal, 6, 4, Table.Mounts[animal][0], Table.Mounts[animal].Skip(1).ToArray());
        Rename(other, Guid.NewGuid().ToString());
        world.Join(other);
        foreach (var rider in new[] { table.Rider, second })
            foreach (var feat in new[] { "mountedCombatFeature", "shieldFocusFeature", "mountedShieldFeature" }) rider.Descriptor.Progression.Features.AddFeature((BlueprintFeature)animals.Get(feat));
        table.GetOn();
        world.Mount(second, other);
        table.Frames(5);
        var enemy = world.Enemy("Enemy", 14, 0);
        Func<UnitEntityData, int> sheet = unit => unit.Stats.AC.ModifiedValue;
        Func<UnitEntityData, int> attacked = unit => Kingmaker.RuleSystem.Rulebook.Trigger(new Kingmaker.RuleSystem.Rules.RuleCalculateAC(enemy, unit, Kingmaker.RuleSystem.AttackType.Melee)).TargetAC;
        Func<UnitEntityData, UnitEntityData, bool> covered = (rider, mount) => { var asked = new object[] { rider, null, 0 }; return (bool)ledger.GetType().GetMethod("TryGet").Invoke(ledger, asked) && asked[1] == mount && (int)asked[2] == 3; };
        int first = sheet(table.Mount), bare = sheet(other), hit = attacked(other);
        world.Shield(table.Rider);
        world.Shield(second);
        table.Frames(2);
        table.Check(sheet(table.Mount) == first + 3 && sheet(other) == bare + 3 && covered(table.Rider, table.Mount) && covered(second, other), "both mounts are covered");
        table.Check(attacked(other) == hit + 3, "an attack on the second counts it");
        // Another value of the same size is not taken for this one.
        var foreign = other.Stats.AC.AddModifier(3, null, "somebody else", ModifierDescriptor.Dodge);
        other.Stats.AC.RemoveModifier(other.Stats.AC.Modifiers.Single(value => value.ModDescriptor == ModifierDescriptor.Shield));
        table.Check(sheet(other) == bare + 3, "only the other value is left");
        table.Frames(1);
        table.Check(sheet(other) == bare + 6 && covered(second, other), "the lost one is written again beside it");
        other.Stats.AC.RemoveModifier(foreign);
        table.Check(sheet(other) == bare + 3, "as before");
        // The attacked mount belongs to the last pair the mod knows, and there are only the two: a search that ends too early misses it.
        var every = root.Get("world");
        table.Check((int)every.Get("PairCount") == 2 && every.Call("PairAt", 1) == every.Call("ForActor", second), "the second pair is the last of two");
        // From here on no update runs: only the attack itself can notice.
        ledger.Call("Release", second);
        ledger.Call("Release", table.Rider);
        table.Check(sheet(other) == bare && sheet(table.Mount) == first, "neither is covered for the moment");
        table.Check(attacked(other) == hit + 3 && covered(second, other) && sheet(other) == bare + 3, "the attack brings the second one's back and counts it");
        table.Check(!covered(table.Rider, table.Mount) && sheet(table.Mount) == first, "and touches nothing of the first pair");
        attacked(table.Mount);
        table.Check(covered(table.Rider, table.Mount) && sheet(table.Mount) == first + 3, "an attack on the first does the same for that one");
        // The lists that are used again (0.3.6 has none) hold no unit between two updates.
        var service = root.Get("mountedShield");
        Action<string> released = when =>
        {
            foreach (var list in new[] { new KeyValuePair<object, string>(service, "desireScratch"), new KeyValuePair<object, string>(ledger, "wantedScratch") })
            {
                var field = list.Key.GetType().GetField(list.Value, BindingFlags.Instance | BindingFlags.NonPublic);
                if (field != null) table.Check(field.GetValue(list.Key) is System.Collections.ICollection left && left.Count == 0, when + ": " + list.Value + " holds nobody");
            }
        };
        released("after an ordinary update");
        // An update that fails at the second pair, after the first was asked: what it had noted for the first is not left for the next.
        Action ordinary = Bind(service, "Update", true);
        ledger.Call("Release", table.Rider);
        object armor = second.Stats.Get("AC");
        second.Stats.Set("AC", null);
        ordinary();
        second.Stats.Set("AC", armor);
        table.Check(ErrorLog.Errors.Count == 1 && ErrorLog.Errors[0].ToString().Contains("Mounted Shield reconcile: System.NullReferenceException"), "the update failed and said so: " + string.Join(" / ", ErrorLog.Errors.Select(error => error.ToString()).ToArray()));
        ErrorLog.Errors.Clear();
        released("after a failed update");
        table.Check(!covered(table.Rider, table.Mount) && covered(second, other), "before it wrote anything");
        var worn = table.Rider.Body.SecondaryHand.MaybeItem;
        table.Rider.Body.SecondaryHand.RemoveItem();
        ordinary();
        table.Check(!covered(table.Rider, table.Mount) && sheet(table.Mount) == first && covered(second, other) && sheet(other) == bare + 3, "the first rider has no shield any more and gives nothing");
        table.Rider.Body.SecondaryHand.InsertItem(worn);
        ordinary();
        table.Check(covered(table.Rider, table.Mount) && sheet(table.Mount) == first + 3, "with the shield it is back");
        table.Check((bool)service.Call("Disable", "test") && sheet(table.Mount) == first && sheet(other) == bare, "switched off, it covers nobody");
        released("switched off");
        service.Call("Enable");
        ordinary();
        table.Check(sheet(table.Mount) == first + 3 && sheet(other) == bare + 3, "and both again when it is on");
        released("on again");
        // The feat is withdrawn in the very array the mod published: nobody was told.
        var basic = world.Find<BlueprintFeatureSelection>("BasicFeatSelection").AllFeatures;
        basic[Array.IndexOf(basic, (BlueprintFeature)animals.Get("mountedShieldFeature"))] = basic[0];
        table.Check(sheet(other) == bare + 3, "the bonus is still written");
        table.Check(attacked(other) == hit && sheet(other) == bare && !covered(second, other), "the attack does not count what is no longer earned");
        table.Check(sheet(table.Mount) == first + 3 && covered(table.Rider, table.Mount), "the first pair is as it was");
        attacked(stranger);
        table.Check(sheet(table.Mount) == first + 3, "an attack on somebody without a rider changes nobody");
        table.Frames(1);
        table.Check(sheet(table.Mount) == first && sheet(other) == bare, "the next update does the rest");
    }

    [Scenario("A pair that is only admitted, and one unit left of a pair, are found by exactly their own units", "Bear")]
    private static void Admitted(string animal)
    {
        List<UnitEntityData> party; UnitEntityData stranger;
        var table = Roster(out party, out stranger);
        var root = Root(table.World);
        var second = party[1];
        var other = table.World.Animal(animal, 6, 4, Table.Mounts[animal][0], Table.Mounts[animal].Skip(1).ToArray());
        Rename(other, Guid.NewGuid().ToString());
        table.World.Join(other);
        table.GetOn();
        table.World.Mount(second, other);
        table.Frames(5);
        // A pair that is only admitted yet, not owned: found from both its units, in its own session alone.
        var pairs = root.Get("world");
        var bridge = ModType(root, "PatchBridge");
        var admitted = pairs.Call("GetOrCreateAdmissionForSession", Game.Instance.Player, party[3], stranger);
        var pair = pairs.Call("ForActor", party[3]);
        table.Check(admitted != null && pair != null && pair.Get("Relationship") == admitted && admitted.Get("PairOwner") == null && pair != pairs.Call("ForActor", second) && pair != pairs.Call("ForActor", table.Rider), "a pair of its own is admitted and has no owner yet");
        table.Check(pairs.Call("ForActor", stranger) == pair && pairs.Call("ForActor", party[4]) == null, "both units lead to the admitted pair, nobody else does");
        table.Check(Owner(bridge, party[3].Commands) == null && Owner(bridge, stranger.Commands) == null, "their commands lead nowhere before it is owned");
        pair.Set("AdmissionSession", new object());
        table.Check(pairs.Call("ForActor", party[3]) == null && pairs.Call("ForActor", stranger) == null, "but not in another session");
        pair.Set("AdmissionSession", Game.Instance.Player);
        pairs.Call("ReleaseSettledAdmissions");
        table.Check(pairs.Call("ForActor", party[3]) == null && pairs.Call("ForActor", stranger) == null, "and is released when nothing came of it");
        // One unit alone, as an old save can leave it: a mount without a rider, or a rider without a mount. Its commands lead to
        // what is still kept of the pair; everybody else's are looked up past it.
        foreach (var riderLeft in new[] { false, true })
        {
            var left = riderLeft ? party[3] : stranger;
            var kept = pairs.Call("CreateRestoredBoundary").Get("Relationship");
            kept.Call("ImportSavedOwnership", riderLeft ? left : null, riderLeft ? null : left, Guid.NewGuid().ToString(), 7L, false);
            object owned = kept.Get("PairOwner");
            table.Check(owned != null && owned.Get("Rider") == (riderLeft ? left : null) && owned.Get("Mount") == (riderLeft ? null : left), "one unit is kept alone, rider=" + riderLeft);
            table.Check(Owner(bridge, left.Commands) == kept && pairs.Call("ForActor", left)?.Get("Relationship") == kept, "it is found by its commands and by itself, rider=" + riderLeft);
            table.Check(Owner(bridge, party[4].Commands) == null && pairs.Call("ForActor", party[4]) == null, "somebody else is not, and nothing fails, rider=" + riderLeft);
            table.Check(Owner(bridge, second.Commands) != null && Owner(bridge, other.Commands) == Owner(bridge, second.Commands) && Owner(bridge, table.Mount.Commands) != Owner(bridge, second.Commands), "both pairs are, as before, rider=" + riderLeft);
            kept.Call("CompleteSavedParticipationImport");
            pairs.Call("ReleaseSettledAdmissions");
            table.Check(kept.Get("PairOwner") == null && Owner(bridge, left.Commands) == null && pairs.Call("ForActor", left) == null, "and leads nowhere once nothing is owed, rider=" + riderLeft);
        }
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
