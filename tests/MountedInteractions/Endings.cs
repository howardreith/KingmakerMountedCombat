using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using UnityEngine;

// KI07B: what the player told the rider to use, and everything that can come between: the way, a charge, getting off, death, a fault.
static class Endings
{
    private static Table table;
    private static UnitEntityData enemy;
    private static Restart.Rolls rolls;
    private static AbilityData charge;

    private static T Part<T>(Action<T> fill = null) where T : BlueprintComponent { var part = ScriptableObject.CreateInstance<T>(); fill?.Invoke(part); return part; }
    private static bool Unseen() => false;
    // Weapons are held without being shown, and nobody's outline is coloured.
    private static void Bare()
    {
        Restart.Install();
        Harmony12.HarmonyInstance.Create("kmc.tests.endings").Patch(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment).GetMethod("HideOffWeapon"),
            new Harmony12.HarmonyMethod(typeof(Endings).GetMethod(nameof(Unseen), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
        Harmony12.HarmonyInstance.Create("kmc.tests.endings").Patch(typeof(Kingmaker.View.UnitEntityView).GetMethod("HandleUnitLifeStateChanged"),
            new Harmony12.HarmonyMethod(typeof(Endings).GetMethod(nameof(Unseen), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
    }
    private static void Tell(string what) => Runner.Measured(what + ": walker " + table.Walker.Position + ", rider paid " + Table.Standard(table.Rider) + "/" + Table.Walked(table.Rider) + ", mount " + Table.Standard(table.Mount) + "/" + Table.Walked(table.Mount) + ", blows " + (rolls == null ? "" : string.Join(" ", rolls.All.ToArray())) + ", " + table.State());

    // ---- What became of every order, and of everything that was paid ----

    // Every native order that was given to the rider, the moment the game gave it to them, and the mount's ways for it, by the objects themselves.
    private sealed class Order { public UnitCommand Native; public bool Mounted; public readonly List<Way> Ways = new List<Way>(); }
    private sealed class Way { public object Approach; public Order For; public int Begun; public readonly List<int> Ended = new List<int>(); }
    private static readonly List<Order> orders = new List<Order>();
    private static readonly List<Way> ways = new List<Way>();
    private static int moment;
    private static List<string> Lines(string start) => Restart.Lines(start);
    private static Order Known(UnitCommand native)
    {
        var order = orders.Find(known => ReferenceEquals(known.Native, native));
        if (order == null) orders.Add(order = new Order { Native = native, Mounted = table.Riding });
        return order;
    }
    private static void Given(UnitCommand __instance, UnitEntityData executor) { if (executor == table?.Rider && !Kingmaker.Controllers.Clicks.PointerController.SimulatingClick) Known(__instance); }
    private static void WayBegins(object __instance, UnitCommand command) => ways.Add(new Way { Approach = __instance, For = Known(command), Begun = ++moment });
    private static void WayEnds(object __0) => ways.Single(way => ReferenceEquals(way.Approach, __0)).Ended.Add(++moment);

    // What one unit has on one of its clocks. It falls by the time that passes and by no more, and stands in a turn of the pair. Every rise is a payment.
    private sealed class Clock
    {
        public string Name; public Func<float> Reads; public readonly List<float> Paid = new List<float>(); public string Back;
        private float last; private object turn; private bool known;
        public void Look()
        {
            var now = Reads(); var inTurns = TurnBased.Controllers.CombatController.IsInTurnBasedCombat(); var current = inTurns ? table.Turn : null;
            var stands = current != null && (current.Unit == table.Rider || current.Unit == table.Mount);
            if (known && ReferenceEquals(turn, current))
            {
                if (now > last + 0.001f) Paid.Add(now - last);
                if (now < last - (stands ? 0 : GameWorld.FrameSeconds) - 0.002f) Back = Back ?? Name + " fell from " + last + " to " + now;
            }
            last = now; turn = current; known = true;
        }
    }
    private static Clock riderActs, mountActs, riderWalks, mountWalks;

    private static void Follow()
    {
        var harmony = Harmony12.HarmonyInstance.Create("kmc.tests.history");
        const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        Func<string, Harmony12.HarmonyMethod> own = name => new Harmony12.HarmonyMethod(typeof(Endings).GetMethod(name, any));
        // Some kinds of order have an Init of their own.
        foreach (var kind in typeof(UnitCommand).Assembly.GetTypes().Where(type => typeof(UnitCommand).IsAssignableFrom(type) && !type.ContainsGenericParameters))
        {
            var init = kind.GetMethod("Init", any | System.Reflection.BindingFlags.DeclaredOnly, null, new[] { typeof(UnitEntityData) }, null);
            if (init != null && !init.IsAbstract) harmony.Patch(init, null, own(nameof(Given)));
        }
        var mod = AppDomain.CurrentDomain.GetAssemblies().Single(one => one.GetName().Name == "KingmakerMountedCombat");
        harmony.Patch(mod.GetType("KingmakerMountedCombat.Integration.MountedCarriedApproach", true).GetConstructors(any).Single(made => !made.IsStatic), null, own(nameof(WayBegins)));
        harmony.Patch(mod.GetType("KingmakerMountedCombat.Integration.MountedInteractionDirector", true).GetMethod("HandleTerminal", any), own(nameof(WayEnds)));
        riderActs = new Clock { Name = "the rider's action", Reads = () => Table.Standard(table.Rider) }; mountActs = new Clock { Name = "the mount's action", Reads = () => Table.Standard(table.Mount) };
        riderWalks = new Clock { Name = "the rider's movement", Reads = () => Table.Walked(table.Rider) }; mountWalks = new Clock { Name = "the mount's movement", Reads = () => Table.Walked(table.Mount) };
        Action look = () => { foreach (var clock in new[] { riderActs, mountActs, riderWalks, mountWalks }) clock.Look(); };
        look();
        var watch = table.Watch;
        table.Watch = () => { watch(); look(); };
    }
    private static UnitCommand Last<T>() where T : UnitCommand => orders.LastOrDefault(order => order.Native is T)?.Native;
    private static string Word(string line, string name) { var at = line.IndexOf(name + "="); return at < 0 ? "?" : line.Substring(at + name.Length + 1).Split(';')[0].TrimEnd('.'); }

    // Each order of the rider has ended. A mounted rider's order for a thing or a person had exactly one way of the mount, and so has an ability where the mount must carry it; nothing else had any.
    // Each way ended once, before the next began, and gave its place among the mount's orders back. Nothing that was paid came back.
    private static void History(int carriedAbilities = 0)
    {
        var ends = Lines("Mounted carried approach terminal: ");
        Runner.Measured("orders: " + string.Join(", ", orders.Select((order, n) => (n + 1) + " " + order.Native.GetType().Name + " " + (order.Native.IsFinished ? order.Native.Result.ToString() : Table.Orders(table.Rider).Contains(order.Native) ? "live" : "dropped")).ToArray()) +
            "; ways: " + string.Join(", ", ways.Select((way, n) => "for " + (1 + orders.IndexOf(way.For)) + " " + (n < ends.Count ? Word(ends[n], "result") + " (" + Word(ends[n], "reason") + ")" : "open")).ToArray()) +
            "; paid: " + string.Join(", ", new[] { riderActs, mountActs }.Select(clock => clock.Name + " " + (clock.Paid.Count == 0 ? "nothing" : string.Join("+", clock.Paid.Select(paid => paid.ToString("0.##")).ToArray()))).ToArray()));
        foreach (var way in ways) way.For.Ways.Add(way);
        try
        {
            foreach (var order in orders)
            {
                var ofAThing = order.Native is UnitInteractWithObject || order.Native is UnitInteractWithUnit || order.Native is UnitLootUnit;
                if (ofAThing) table.Check(order.Ways.Count == (order.Mounted ? 1 : 0), "order " + (1 + orders.IndexOf(order)) + " had " + order.Ways.Count + " ways of the mount");
                else if (!(order.Native is UnitUseAbility)) table.Check(order.Ways.Count == 0, "order " + (1 + orders.IndexOf(order)) + " needs no way of the mount");
            }
            table.Check(orders.Where(order => order.Native is UnitUseAbility).Sum(order => order.Ways.Count) == carriedAbilities && orders.All(order => order.Ways.Count <= 1), "abilities for which the mount went: " + carriedAbilities);
        }
        finally { foreach (var order in orders) order.Ways.Clear(); }
        table.Check(ways.All(way => way.Ended.Count == 1) && ways.Zip(ways.Skip(1), (one, next) => one.Ended[0] < next.Begun).All(before => before), "each way ends once, before the next begins");
        table.Check(ends.Count == ways.Count && ends.All(end => Word(end, "slotRestored") == "True"), "the mount's place for orders is given back");
        table.Check(orders.All(order => order.Native.IsFinished || !Table.Orders(table.Rider).Contains(order.Native)), "no order of the rider is left");
        foreach (var clock in new[] { riderActs, mountActs, riderWalks, mountWalks }) table.Check(clock.Back == null, "nothing that was paid comes back: " + clock.Back);
    }

    // ---- KI07B1: the way in a turn, and who makes a check ----

    [Scenario("In a turn there is no way to the thing: the game takes no click, or the order ends without cost; once the way is free, the same turn's click is carried out and paid once, and the next turn is free",
        Table.Door, Table.Chest, Table.SkillCheck, "Door, found shut", "Chest, found shut", "Door on foot", "Chest on foot", "Chest, found shut on foot")]
    static void WayOpensInTheTurn(string kind)
    {
        table = Table.For(ref kind);
        var found = kind.EndsWith("found shut"); kind = kind.Split(',')[0];
        enemy = table.World.Enemy("Enemy", 80, 0);
        table.Fight(table.Rider, table.Mount, enemy);
        Follow();
        var turn = table.Turn;
        var target = table.Place(kind, 7, 0);
        if (!found)
        {
            table.Wall(3.5f);
            table.Hover(target);
            table.Check(table.Turn.IgnoreClick(), "the game takes no click for it");
        }
        else
        {
            // The way was open when the game showed it, and is shut when the unit looks for it.
            table.Wall(3.5f, 1000);
            table.Click(target);
            table.Wall(3.5f);
            table.Seconds(5);
            table.NotUsed(target);
            if (!table.Riding)
            {
                // On foot the game itself walks along the obstacle as far as the turn allows, keeps the order and says nothing. Stop ends it.
                Tell("on foot");
                table.Check(table.Warnings.Count == 0 && Table.Standard(table.Rider) == 0 && Table.Orders(table.Rider).Single() is UnitInteractWithObject, "the order is kept, and no action is spent");
                table.Select(table.Rider); table.Stop(); table.Seconds(1);
                table.Check(table.Idle && table.Uses(target) == 0, "after Stop nobody waits for anything");
                History();
                return;
            }
            table.Check(table.Warnings.Count == 1 && table.Warnings[0].Contains("could not bring the rider within reach this turn"), "the player is told once");
            table.Check(table.Came(table.Walker) > 1, "the mount has set out");
        }
        // What was walked before the way was shut stays paid.
        var walked = Table.Walked(table.Walker);
        table.Check(Math.Abs(walked - table.CostOf(table.Came(table.Walker))) < 0.1f, "the walk of " + table.Came(table.Walker) + " m cost " + walked);
        Tell("no way");
        table.Check(Table.Standard(table.Rider) == 0 && table.Idle, "no action is spent and nobody waits for anything");
        table.NoWall();
        table.Click(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
        Tell("after it");
        table.Check(ReferenceEquals(table.Turn, turn), "it is still the same turn");
        Turns.Paid(table);
        table.Check(Table.Walked(table.Walker) >= walked, "nothing of the first walk came back");
        table.Check(Table.Standard(table.Rider) == 6 && (target.Effects == null || target.Effects() == 1), "one action, one effect");
        // Nothing holds the pair: it can still walk.
        table.TurnOf(enemy); table.TurnOf(table.Rider);
        var from = table.Walker.Position;
        table.WalkByMap(from.x, from.z + 4); table.Seconds(3);
        // After a turn with a use the game itself leaves a walk of the next one at a five-foot step.
        table.Check((table.Walker.Position - from).magnitude > 2.2f && table.Uses(target) == 1, "the next turn is free");
        History();
    }

    [Scenario("In the rider's turn the rider makes the check, though a friend is better at it; whoever else the player selects, the game leaves the rider alone selected", "selected alone", "both selected", "selected alone on foot", "both selected on foot")]
    static void OwnCheck(string who)
    {
        table = Table.For(ref who);
        var friend = table.Companion("Friend", 0, 6);
        friend.Stats.SkillAthletics.BaseValue = 15;
        enemy = table.World.Enemy("Enemy", 80, 0);
        table.Fight(table.Rider, table.Mount, friend, enemy);
        var target = table.Place(Table.SkillCheck, 6, 0);
        Follow();
        if (who.StartsWith("both")) table.Select(table.Rider, friend);
        table.Hover(target);
        Runner.Measured("selected: " + string.Join(", ", Game.Instance.UI.SelectionManager.SelectedUnits.Select(unit => unit.UniqueId).ToArray()));
        table.CheckSelected(table.Rider);
        table.Click(target);
        table.CheckSelected(table.Rider);
        table.Seconds(6);
        Tell("checked");
        table.Check(table.Rolls.Count == 1 && table.Rolls[0] == "Rider:SkillAthletics" && table.Used.Count == 1, "rolls: " + string.Join(", ", table.Rolls.ToArray()));
        table.Check(Table.Standard(table.Rider) == 6 && Table.Standard(friend) == 0 && Table.Walked(friend) == 0, "only the rider pays");
        History();
    }

    // ---- KI07B2: an ability on a long walk, and a charge ----

    [Scenario("An ability ordered during a long walk is used once: in reach at once; out of reach on foot instead of the walk, and from the saddle after it", "in reach", "out of reach", "in reach on foot", "out of reach on foot")]
    static void AbilityOnALongWalk(string where)
    {
        table = Table.For(ref where);
        var near = where == "in reach";
        var friend = table.Companion("Friend", 10, near ? 6 : 34);
        var help = table.Teach("Help", 15);
        Follow();
        var far = 0f; var watch = table.Watch;
        table.Watch = () => { watch(); far = Math.Max(far, table.Walker.Position.x); };
        table.Walk(40, 0);
        table.Seconds(1);
        var from = table.Walker.Position;
        table.Check(from.x > 2 && !table.Idle, "the long walk is under way");
        table.Cast(help, friend);
        table.Until(() => table.Casts(help) == 1, near ? 2 : 30, "it is used");
        table.Check(near || table.Walker.Position.z > 10, "after the way there");
        // The mount ends its walk first; the rider's own feet turn at once.
        table.Check(near || far > 39 == table.Riding, "the walk went as far as " + far + " m");
        Tell("used");
        table.Until(() => table.Idle, 15, "everybody is done");
        table.Seconds(7);
        Tell(where);
        table.Check(table.Casts(help) == 1 && orders.Select(order => order.Native).OfType<UnitUseAbility>().Single().Result == UnitCommand.ResultType.Success, "it is used once, by the one order");
        table.Check(table.Riding == (table.Walker == table.Mount), "the pair is as it was");
        // The walk goes on under a rider who can act from the saddle; on foot, and for a way to the friend, the newer order has taken its place.
        table.Check(table.DistanceTo(40, 0) < 1 == (near && table.Riding), "the walk of the mount is " + table.DistanceTo(40, 0) + " m short");
        History(near || !table.Riding ? 0 : 1);
        table.NextOrderWorks();
    }

    // Ridden and struck once by each, and paid once by each with a whole action, of which nothing came back.
    private static void ChargedOnce(int laterUses = 0)
    {
        table.Check(rolls.Of(table.Rider, enemy) == 1 && rolls.Of(table.Mount, enemy) == 1 && rolls.All.Count == 2, "each strikes once: " + string.Join(" ", rolls.All.ToArray()));
        table.Check(rolls.Charged.OrderBy(who => who).SequenceEqual(new[] { "Mount", "Rider" }), "both blows are the charge's: " + string.Join(" ", rolls.Charged.ToArray()));
        var turns = Game.Instance.TurnBasedCombatController.Initialized;
        table.Check(riderActs.Paid.Count == 1 + laterUses && riderActs.Paid[0] > 5.8f && riderActs.Paid[0] < 6.01f && mountActs.Paid.Count == 1 && mountActs.Paid[0] > 4.9f && mountActs.Paid[0] < 6.01f,
            "each pays one action once, which without turns stands at 5 s for the mount: " + string.Join("+", riderActs.Paid.Select(paid => paid.ToString()).ToArray()) + ", " + string.Join("+", mountActs.Paid.Select(paid => paid.ToString()).ToArray()));
        foreach (var clock in new[] { riderActs, mountActs, riderWalks, mountWalks }) table.Check(clock.Back == null, "nothing of it comes back: " + clock.Back);
        table.Check(!turns || Table.Standard(table.Rider) == 6 && Table.Standard(table.Mount) == 6, "in a turn both actions stay spent to the end");
        table.Check(!Kingmaker.Game.Instance.TurnBasedCombatController.Initialized || Table.Walked(table.Rider) == 3 && Table.Walked(table.Mount) == 3, "and in a turn the movement with it");
    }

    // A fight with one enemy this far away.
    private static void Charging(bool turns, float gap)
    {
        Bare();
        table = new Table(true, "Horse", world =>
        {
            Stock.Register(world);
            BlueprintRoot.Instance.SystemMechanics.ChargeBuff = world.Shipped<BlueprintBuff>("f36da144a379d534cad8e21667079066", "ChargeBuff", made => made.ComponentsArray = new BlueprintComponent[]
            {
                Part<Kingmaker.UnitLogic.FactLogic.AddStatBonus>(part => { part.Stat = StatType.AC; part.Value = -2; }),
                Part<Kingmaker.UnitLogic.FactLogic.AddCondition>(part => part.Condition = Kingmaker.UnitLogic.UnitCondition.StealthForbidden),
                Part<Kingmaker.Designers.Mechanics.Facts.AttackOfOpportunityAttackBonus>(part => { part.NotAttackOfOpportunity = true; part.AttackBonus = 1; part.Value = new Kingmaker.UnitLogic.Mechanics.ContextValue { ValueType = Kingmaker.UnitLogic.Mechanics.ContextValueType.Simple, Value = 2 }; })
            });
        });
        Game.Instance.TurnBasedCombatController.Set("m_Enabled", turns);
        Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = turns;
        var mode = table.World.Get("mode");
        mode.Set("m_Controllers", ((Kingmaker.Controllers.IController[])mode.Get("m_Controllers")).Concat(new Kingmaker.Controllers.IController[] { new Kingmaker.Controllers.Units.UnitBuffsController(), Game.Instance.AbilityExecutor }).ToArray());
        table.Frames(5);
        enemy = table.World.Enemy("Enemy", table.Mount.Position.x + gap, 0);
        Restart.Meet(table, enemy, out rolls);
        table.World.Arm(enemy);
        enemy.Descriptor.State.AddCondition(Kingmaker.UnitLogic.UnitCondition.DisableAttacksOfOpportunity, null);
        // The animal's one bite.
        var club = table.Rider.Body.PrimaryHand.Weapon.Blueprint;
        var type = UnityEngine.Object.Instantiate(club.Type); type.name = "bite"; type.Set("m_IsNatural", true);
        var bite = UnityEngine.Object.Instantiate(club); bite.name = "bite"; bite.Set("m_Type", type);
        var limb = new Kingmaker.Items.Slots.WeaponSlot(table.Mount.Descriptor);
        table.Mount.Body.AdditionalLimbs.Clear(); table.Mount.Body.AdditionalLimbs.Add(limb);
        limb.InsertItem(new Kingmaker.Items.ItemEntityWeapon(bite));
        var fighters = new[] { table.Rider, table.Mount, enemy };
        if (turns) table.Fight(fighters);
        else
        {
            foreach (var unit in fighters) unit.JoinCombat();
            table.Frames(5);
            table.Until(() => fighters.All(unit => unit.CombatState.CanActInCombat), 12, "everybody may act");
        }
        charge = table.Rider.Descriptor.Abilities.Enumerable.Single(one => one.Blueprint.name == "KMC_MountedChargeAbility").Data;
    }

    [Scenario("A charge ordered on the way to a thing takes its place: it is ridden and struck once, and the thing is never used", "Chest, real time", "Door, real time", "Chest, turns", "Door, turns")]
    static void ChargeInstead(string kind)
    {
        var turns = kind.EndsWith("turns");
        Charging(turns, 14);
        var target = table.Place(kind.Split(',')[0], table.Mount.Position.x + 1, turns ? 6 : 10);
        Follow();
        table.Click(target);
        table.Until(() => table.Mount.Position.z > (turns ? 1 : 1.5f), 3, "on the way");
        if (turns)
        {
            // The mount has spent of its movement: the charge is refused in words, and the older order is carried out.
            table.Check(!charge.IsAvailableForCast && charge.GetUnavailableReason() == "Charge needs a mount that has not moved this turn.", "the charge is not offered: " + charge.GetUnavailableReason());
            table.UntilUsed(target);
            table.Seconds(3);
            table.Check(table.Uses(target) == 1 && rolls.All.Count == 0 && Table.Standard(table.Rider) == 6, "the thing is used once and paid once");
            Tell("used");
            History();
            return;
        }
        table.Check(charge.IsAvailableForCast, "the charge is offered: " + charge.GetUnavailableReason());
        table.Cast(charge, enemy);
        table.Until(() => rolls.All.Count >= 2, 8, "both strike");
        Tell("struck");
        // No automatic attack of a fight that goes on may look like a second blow of the charge.
        table.World.Get("mode"); enemy.Descriptor.State.IsFinallyDead = true;
        table.Seconds(8);
        Tell("charged");
        ChargedOnce();
        table.NotUsed(target);
        table.Check(orders.Select(order => order.Native).OfType<UnitInteractWithObject>().Single().Result != UnitCommand.ResultType.Success, "the older order has failed");
        History();
    }

    [Scenario("A thing clicked while a paid charge runs waits for its end; Stop or Hold then forgets it and leaves the charge alone",
        "nothing more, real time", "Stop, real time", "Hold, real time", "a walk, real time", "nothing more, turns", "Stop, turns", "Hold, turns")]
    static void UseDuringACharge(string kind)
    {
        var turns = kind.EndsWith("turns"); var what = kind.Split(',')[0];
        Charging(turns, 12);
        var target = table.Place(Table.Chest, table.Mount.Position.x + 5, 3.5f);
        var from = table.Mount.Position;
        Follow();
        table.Cast(charge, enemy);
        table.Until(() => table.Mount.Position.x > from.x + 1.5f, 3, "the charge is under way");
        // In a turn the game itself takes no click while somebody is busy; an order that reaches the rider all the same waits like a clicked one.
        if (!turns) table.Click(target);
        else
        {
            table.Check(table.Turn.IgnoreClick(), "the game takes no click now");
            table.Gives(table.Rider, new UnitInteractWithObject(target.Part) { CreatedByPlayer = true });
        }
        table.Frames(3);
        const string waits = "Mounted charge: an order waits until the charge is over: order=UnitInteractWithObject", dropped = "Mounted charge: the waiting order was dropped: order=UnitInteractWithObject; reason=stop or hold", given = "Mounted charge: the waiting order is given: order=";
        table.Check(Lines(waits).Count == 1 && Lines("Mounted charge: the waiting order").Count == 0 && rolls.All.Count == 0, "the order waits for the charge");
        if (what == "Stop") table.Stop(); else if (what == "Hold") table.Hold(); else if (what == "a walk") table.WalkByMap(from.x, -6);
        table.Frames(3);
        var stopped = what == "Stop" || what == "Hold";
        table.Check(Lines(dropped).Count == (stopped ? 1 : 0) && Lines(given).Count == 0 && rolls.All.Count == 0, "the order is " + (stopped ? "forgotten while the charge still runs" : "not forgotten by itself"));
        var turn = turns ? table.Turn : null;
        table.Until(() => rolls.All.Count >= 2, 8, "both strike");
        Tell("struck");
        table.Check(table.Uses(target) == 0, "the thing is not used on the way");
        if (!turns) { table.World.Get("mode"); enemy.Descriptor.State.IsFinallyDead = true; }
        table.Seconds(8);
        Tell(kind);
        table.Check(!turns || ReferenceEquals(turn, table.Turn), "it is still the same turn");
        ChargedOnce(what == "nothing more" && !turns ? 1 : 0);
        // Given once after the charge, the thing or the walk that took its place, or never.
        table.Check(Lines(given).Count == (stopped ? 0 : 1) && (stopped || Lines(given)[0].Contains(what == "a walk" ? "order=ground order" : "order=UnitInteractWithObject")), "what is given after the charge");
        table.Check(table.Uses(target) == (what == "nothing more" && !turns ? 1 : 0), "the thing is used " + table.Uses(target) + " times");
        table.Check(table.Warnings.Count(line => line.Contains("could not bring the rider within reach this turn")) == (what == "nothing more" && turns ? 1 : 0), "only an order that was given can be refused");
        if (what == "a walk") table.Check(table.DistanceTo(from.x, -6) < 0.6f, "the walk arrives");
        if (turns)
        {
            table.TurnOf(enemy); table.TurnOf(table.Rider);
            table.Seconds(4);
            table.Check(table.Uses(target) == 0 && table.Idle && rolls.All.Count == 2 && Lines(given).Count == (stopped ? 0 : 1), "nothing of it comes in the next turn");
        }
        History();
    }

    // ---- KI07B3: the pair comes apart ----

    [Scenario("The rider gets off by their own ability, is knocked out by a wound, or is dead, before the mount sets out, on the way or right at the use: the mount goes nowhere, nothing is used later, and the next order works",
        "Chest, gets off", "Door, gets off", "SkillCheck, gets off", "Trap, gets off", "Person, gets off", "Chest, turns, gets off",
        "Chest, is knocked out", "Door, is knocked out", "Person, is knocked out", "Trap, is knocked out", "Chest, turns, is knocked out", "Chest, is dead for good", "Chest, turns, is dead for good",
        "Chest, before the start, gets off", "Chest, before the start, is knocked out", "Chest, at the use, gets off", "Chest, at the use, is knocked out")]
    static void ComesApart(string kind)
    {
        var turns = kind.Contains("turns"); var off = kind.EndsWith("gets off");
        table = new Table(true, "Mammoth", world => Stock.Register(world));
        // Somebody else's order is nobody's business here.
        var friend = turns ? null : table.Companion("Friend", 0, -4);
        var theirs = turns ? null : table.Place(Table.Chest, 14, -5, "Theirs");
        if (turns) { enemy = table.World.Enemy("Enemy", 80, 0); table.Fight(table.Rider, table.Mount, enemy); }
        var mode = table.World.Get("mode");
        mode.Set("m_Controllers", ((Kingmaker.Controllers.IController[])mode.Get("m_Controllers")).Concat(new Kingmaker.Controllers.IController[] { new Kingmaker.Controllers.Units.UnitLifeController(), Game.Instance.AbilityExecutor }).ToArray());
        foreach (var one in new[] { table.Rider, table.Mount, friend }.Where(one => one != null)) one.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
        Bare();
        var target = table.Place(kind.Split(',')[0], turns ? 7 : 14, 0);
        // The player's order, or one that the friend's own mind gave them.
        var byItself = kind.StartsWith("Door") || kind.StartsWith("Person") || kind.StartsWith("Trap");
        UnitCommand friendly = null;
        if (byItself) table.Gives(friend, friendly = new UnitInteractWithObject(theirs.Part) { AiAction = ScriptableObject.CreateInstance<Kingmaker.Controllers.Brain.Blueprints.BlueprintAiCastSpell>() });
        else if (!turns) { table.Select(friend); table.Click(theirs); }
        table.Select(table.Rider);
        table.Frames(1);
        if (!turns) friendly = Table.Orders(friend).Single();
        Follow();
        var start = table.Mount.Position;
        table.Click(target);
        var early = kind.Contains("before the start"); var late = kind.Contains("at the use");
        if (early)
        {
            table.Until(() => Last<UnitInteractWithObject>() != null, 1, "the rider has the order");
            table.Check(!Last<UnitInteractWithObject>().IsStarted && (table.Mount.Position - start).magnitude < 0.1f, "nobody has set out");
        }
        else if (late) table.Until(() => Last<UnitInteractWithObject>()?.IsStarted == true, 8, "the rider begins to use it");
        else table.OnTheWay(target);
        var usedBefore = table.Uses(target);
        var turn = table.Turn; var mountWalked = Table.Walked(table.Mount);
        table.Check(!turns || mountWalked > 0, "the mount has paid for its way");
        // Whom the game allows to be dying, as it does a companion, is knocked out first and dead only below the Constitution.
        table.Rider.Stats.Constitution.BaseValue = 14;
        table.Rider.Descriptor.State.AllowDyingCondition.Retain();
        // The life of a unit by the game's own controller; what a corpse looks like is not played.
        if (kind.EndsWith("out")) table.Rider.Damage = table.Rider.Stats.HitPoints.ModifiedValue + 2;
        else if (!off) table.Rider.Damage = 100000;
        else
        {
            var control = table.Rider.Descriptor.Abilities.Enumerable.Single(one => one.Blueprint.name == "KMC_DismountAbility").Data;
            table.Gives(table.Rider, new UnitUseAbility(control, table.Rider));
        }
        table.Seconds(1);
        Tell("a second later");
        table.Check(theirs == null || late || !friendly.IsFinished && Table.Orders(friend).Contains(friendly), "the friend still has the very same order");
        table.Check(!turns || !off || Table.Standard(table.Rider) == 0 && Table.Walked(table.Rider) == 3, "getting off costs the rider a move action and nothing else");
        var place = table.Mount.Position;
        table.Seconds(6);
        Tell(kind);
        table.Check(table.Uses(target) == usedBefore, "nothing is used after it");
        // The game uses a thing in the frame in which the order begins.
        table.Check(usedBefore == (late ? 1 : 0), "before it the thing was used " + usedBefore + " times");
        var state = table.Rider.Descriptor.State;
        table.Check(off ? state.IsConscious : kind.EndsWith("out") ? state.LifeState == Kingmaker.UnitLogic.UnitLifeState.Unconscious : state.IsFinallyDead || state.LifeState == Kingmaker.UnitLogic.UnitLifeState.Dead, "the rider is " + state.LifeState);
        table.Check(!table.Riding && table.Idle, "the pair is apart and nothing is left to do");
        table.Check(theirs == null || table.Used.Count(use => use == "Friend:Theirs") == 1, "the friend's own order is carried out");
        table.Check(friendly == null || friendly.Result == UnitCommand.ResultType.Success && byItself == (friendly.AiAction != null), "and it is the same one");
        table.Check((table.Mount.Position - place).magnitude < 0.3f, "the mount stands");
        History();
        if (!off)
        {
            // The rider can do nothing more; the mount, no longer theirs, obeys the next order.
            if (turns) table.TurnOf(table.Mount);
            table.Select(table.Mount);
            table.WalkByMap(place.x - 3, place.z);
            table.Seconds(3);
            table.Check((table.Mount.Position - place).magnitude > 1.4f && table.Uses(target) == usedBefore, "the mount walks where it is sent");
            return;
        }
        if (turns)
        {
            // The same turn still has the rider's standard action, for something in reach.
            table.Check(ReferenceEquals(table.Turn, turn), "it is still the rider's turn");
            var beside = table.Place(Table.Chest, table.Rider.Position.x - 1, table.Rider.Position.z, "Next");
            table.Click(beside);
            table.Until(() => table.Uses(beside) == 1, 4, "the next order is carried out");
            table.Seconds(3);
            table.Check(table.Uses(beside) == 1 && Table.Standard(table.Rider) == 6 && table.Idle, "once, and paid");
            table.Check(ReferenceEquals(table.Turn, turn) && Table.Walked(table.Rider) == 3 && Math.Abs(Table.Walked(table.Mount) - mountWalks.Paid.Sum()) < 0.1f && Table.Walked(table.Mount) >= mountWalked, "what both had walked before stays paid");
            History();
            return;
        }
        // On their own feet the rider takes the next order at once.
        var next = table.Place(Table.Chest, table.Rider.Position.x - 3, table.Rider.Position.z, "Next");
        table.Select(table.Rider);
        table.Click(next);
        table.Until(() => table.Uses(next) == 1, 6, "the next order is carried out");
    }

    // The game's own look at an order whose thing is no longer there: thrown where the order asks the thing itself, caught in the tick of its unit or when the order's end is told.
    // Every other error stays and fails the scenario.
    private static int Missed() => ErrorLog.Errors.RemoveAll(line =>
    {
        var halves = line.Split(new[] { "last thrown: " }, StringSplitOptions.None);
        if (halves.Length != 2 || !halves[0].StartsWith("Object reference not set to an instance of an object.")) return false;
        var caught = Places(halves[0]); var thrown = Places(halves[1]);
        var asked = thrown[0].Contains("UnitInteractWithObject.GetTargetPoint()") || thrown[0].Contains("DisableTrapInteractionComponent.CanInteract()") && thrown[1].Contains("UnitInteractWithObject.get_ShouldBeInterrupted()");
        return asked && (caught[0].Contains("UnitActionController.TickOnUnit(") || caught[0].Contains("SubscriptionManager`1.RaiseEvent") && caught[1].Contains("UnitCommand.OnEnded(") && caught[2].Contains("UnitInteractWithObject.OnEnded("));
    });
    private static string[] Places(string stack) => stack.Split('\n').Select(line => line.Trim()).Where(line => line.StartsWith("at ")).Concat(new[] { "", "", "" }).ToArray();

    // The game's own tick throws for a thing that is no longer there and keeps the order, on foot as well. Until Stop or the next order, that is all that may be left.
    [Scenario("The thing is taken away while the rider is on the way to it: nothing is used, no action is paid, the mount has no order to walk, Stop or the next order ends what the game keeps, and the next order works",
        "Chest", "Door", "SkillCheck", "Trap", "Chest, turns", "Door, turns", "Chest on foot", "Trap on foot", "Chest, turns on foot", "Chest, replaced", "Trap, replaced", "Trap, replaced on foot", "Chest, turns, replaced", "Chest, turns, replaced on foot")]
    static void TakenAway(string kind)
    {
        table = Table.For(ref kind);
        var turns = kind.Contains("turns"); var replaced = kind.EndsWith("replaced");
        if (turns) { enemy = table.World.Enemy("Enemy", 80, 0); table.Fight(table.Rider, table.Mount, enemy); }
        Follow();
        var what = kind.Split(',')[0];
        var target = table.Place(what, turns ? 7 : 14, 0);
        table.Click(target);
        table.OnTheWay(target);
        var gone = Last<UnitInteractWithObject>();
        UnityEngine.Object.DestroyImmediate(target.Body);
        table.Seconds(turns ? 4 : 7);
        Tell(kind);
        // Mounted and without turns the mod itself ends the order for all but a trap, with a word to the player.
        var refused = table.Riding && !turns && what != Table.Trap;
        table.Check(refused ? ErrorLog.Errors.Count == 0 : Missed() > 0, "the game misses the thing exactly where it keeps the order");
        var turn = table.Turn;
        table.Check(table.Warnings.Count == (refused ? 1 : 0), "the player is told where the mod ends it");
        table.NotUsed(target);
        table.Check(Table.Standard(table.Rider) == 0 && !Table.Orders(table.Mount).Any(), "no action is spent and the mount has nothing to do");
        table.Check(Table.Orders(table.Rider).SequenceEqual(refused ? new UnitCommand[0] : new[] { gone }), "exactly the order itself is left where the game keeps it");
        if (!replaced)
        {
            table.Select(table.Rider);
            table.Stop();
            table.Frames(2);
            if (!refused) Missed();
            table.Seconds(1);
            table.Check(table.Idle, "after Stop nobody waits for anything");
        }
        var next = table.Place(Table.Chest, table.Walker.Position.x + (turns ? 3 : -8), turns ? 0 : table.Walker.Position.z - 3, "Next");
        table.Select(table.Rider);
        // A turn takes no click while an order is kept; the order is given as the click would give it.
        if (turns && replaced) table.Gives(table.Rider, new UnitInteractWithObject(next.Part) { CreatedByPlayer = true }); else table.Click(next);
        if (replaced && !refused) { table.Frames(2); Missed(); }
        table.UntilUsed(next);
        table.UsedOnce(next);
        if (turns)
        {
            // The way to the thing that is gone stays paid beside the way to the next one.
            table.Check(ReferenceEquals(table.Turn, turn), "it is still the same turn");
            Turns.Paid(table);
        }
        table.Check(gone.IsFinished && gone.Result != UnitCommand.ResultType.Success, "the older order has failed: " + gone.Result);
        History();
    }

    // ---- KI07B4: a use that throws ----

    [Scenario("A use in a fight without turns, with and without a fault: an ordered attack comes in the normal time; the party's own comes when the game lets go of the order", "a fault", "no fault", "a fault, by itself", "no fault, by itself",
        "a fault on foot", "no fault on foot", "a fault, by itself on foot", "no fault, by itself on foot")]
    static void Delay(string kind)
    {
        Restart.Install();
        table = Table.For(ref kind);
        var alone = kind.EndsWith("by itself"); var fault = kind.StartsWith("a fault");
        Game.Instance.TurnBasedCombatController.Set("m_Enabled", false);
        Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
        enemy = table.World.Enemy("Enemy", table.Walker.Position.x, 2.2f);
        Restart.Meet(table, enemy, out rolls);
        table.World.Arm(enemy);
        enemy.Descriptor.State.AddCondition(Kingmaker.UnitLogic.UnitCondition.DisableAttacksOfOpportunity, null);
        var fighters = table.Riding ? new[] { table.Rider, table.Mount, enemy } : new[] { table.Rider, enemy };
        foreach (var unit in fighters) unit.JoinCombat();
        table.Until(() => fighters.All(unit => unit.CombatState.CanActInCombat), 12, "everybody may act");
        var target = table.Place(Table.Chest, table.Walker.Position.x + 1.5f, 0);
        if (alone)
        {
            // The game's own decision of a companion that is left to itself: attack whoever is an enemy.
            BlueprintRoot.Instance.CompanionsAI = true;
            var type = typeof(Kingmaker.Controllers.Brain.Blueprints.BlueprintAiAction);
            var attack = (Kingmaker.Controllers.Brain.Blueprints.BlueprintAiAction)ScriptableObject.CreateInstance(type.Assembly.GetType(type.Namespace + ".BlueprintAiAttack", true));
            attack.name = "attack"; attack.Set("m_AssetGuid", "attack-of-the-rider");
            attack.ActorConsiderations = attack.TargetConsiderations = new Kingmaker.Controllers.Brain.Blueprints.Considerations.Consideration[0];
            table.Rider.Brain.AvailableActions.Clear(); table.Rider.Brain.AvailableActions.Add(new Kingmaker.UnitLogic.AiAction(attack));
        }
        if (fault) table.FailsDuringUse(target, false);
        // From the frame of the use to the frame of the blow.
        int now = 0, used = 0, struck = 0; var watch = table.Watch;
        table.Watch = () => { watch(); now++; if (used == 0 && (target.Effects() > 0 || ErrorLog.Errors.Count > 0)) used = now; if (used > 0 && struck == 0 && rolls.Of(table.Rider, enemy) > 0) struck = now; };
        table.Click(target);
        table.Until(() => used > 0, 6, "it is used");
        if (fault) { table.Frames(1); table.CheckFault(); }
        Tell("used");
        if (alone)
        {
            var mode = table.World.Get("mode");
            mode.Set("m_Controllers", ((Kingmaker.Controllers.IController[])mode.Get("m_Controllers")).Concat(new Kingmaker.Controllers.IController[] { new Kingmaker.Controllers.Brain.AiBrainController() }).ToArray());
            Game.Instance.AwakeUnitGroups.Add(table.Rider.Group);
        }
        else table.Attack(enemy);
        table.Until(() => struck > 0, 20, "the rider strikes");
        var after = (struck - used) * GameWorld.FrameSeconds;
        Tell("struck after " + after + " s");
        table.Check(fault ? alone ? after > 8 && after < 11 : after < 2 : after > 5 && after < 8, "the blow comes after " + after + " s");
    }

    [Scenario("After a use that throws a corpse is looted and a person spoken to, once each", Table.Corpse, Table.Person, AlsoOnFoot = true)]
    static void OthersAfterAFault(string kind)
    {
        table = Table.For(ref kind);
        var door = table.Place(Table.Door, 2.5f, 0);
        var next = table.Place(kind, -8, 0);
        table.FailsDuringUse(door, false);
        table.Click(door);
        table.Until(() => ErrorLog.Errors.Count > 0, 4, "the use throws");
        table.Seconds(0.5);
        table.CheckFault();
        table.Click(next);
        table.UntilUsed(next);
        table.Seconds(3.5);
        table.Check(table.Uses(next) == 1 && table.Idle, "it is used once and nothing is left to do");
    }
}
