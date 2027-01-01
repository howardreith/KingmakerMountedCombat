using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.View.MapObjects;
using Newtonsoft.Json.Linq;

// WORLD-02: a party on the move and an armed trap (docs/MOUNTED-INTERACTIONS.md). The same story as the native plan trap-use.
static class Traps
{
    private sealed class Mouse : Kingmaker.PubSubSystem.IMouseHoverHandler
    {
        internal UnityEngine.GameObject On; internal int Count;
        public void OnHoverObjectChanged(UnityEngine.GameObject from, UnityEngine.GameObject to) { On = to; Count++; }
    }

    [Scenario("A walking party and a trap: only an order that somebody can carry out stops those selected; one attempt, one roll", "disarmed", "failed", AlsoOnFoot = true)]
    static void Tried(string ending)
    {
        var table = Table.For(ref ending);
        var friend = table.Companion("Friend", 0, 6);
        var other = table.Companion("Other", 0, -8);
        var trap = table.Place(Table.Trap, 14, 0);
        var view = trap.Body.GetComponent<TrapObjectView>();
        table.Rider.Stats.SkillThievery.BaseValue = 5;
        friend.Stats.SkillThievery.BaseValue = 0;
        // Nobody's twenty is enough, and a one is still no disaster.
        view.Data.DisableDC = ending == "failed" ? 60 : 1;
        view.Blueprint.DisableTriggerMargin = 100;
        table.Send(other, -40, -8);
        table.Select(table.Rider, friend);
        table.Walk(-30, 0);
        table.Seconds(.5);
        var place = table.Walker.Position;

        // The mouse rests on it.
        // As the game's pointer does it when the object under it changes: the trap and everybody who listens hear of it.
        var pointer = Kingmaker.Game.Instance.ClickEventsController;
        var change = typeof(Kingmaker.Controllers.Clicks.PointerController).GetMethod("OnHoverChanged", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var mouse = new Mouse();
        Kingmaker.PubSubSystem.EventBus.Subscribe(mouse);
        change.Invoke(pointer, new object[] { null, trap.Body });
        table.Check(mouse.On == trap.Body && mouse.Count == 1, "the game says that the mouse is on the trap");
        table.Check(new ClickMapObjectHandler().GetPriority(trap.Body, trap.Position) == 1f, "the game would take a click there");
        table.Frames(3);
        change.Invoke(pointer, new object[] { trap.Body, null });
        Kingmaker.PubSubSystem.EventBus.Unsubscribe(mouse);
        table.Check(mouse.On == null && mouse.Count == 2, "and that it has left");
        // The friend alone cannot do it.
        table.Select(friend);
        table.Frames(1);
        Runner.Measured("walker at " + At(table.Walker) + ", friend at " + At(friend) + ", other at " + At(other) + "; rolls " + table.Rolls.Count + " after resting the mouse on it");
        table.Check(!new ClickMapObjectHandler().OnClick(trap.Body, trap.Position, 0), "without Trickery the game refuses");
        table.Frames(3);
        table.Check(table.Walker.Position.x < place.x - 1 && table.Rolls.Count == 0 && friend.Commands.Raw.Any(one => one != null), "so far everybody goes on and nothing is rolled");

        table.Select(table.Rider, friend);
        table.Click(trap);
        var stopped = friend.Position;
        table.Until(() => table.Rolls.Count > 0, 12, "the rider tries it");
        table.Seconds(4);
        Runner.Measured("rolls " + string.Join(" ", table.Rolls.ToArray()) + ", trap " + (view.TrapActive ? "still armed" : "disarmed") + "; walker at " + At(table.Walker) + ", friend from " + stopped.x.ToString("0.0") + " to " + At(friend) + ", other on to " + At(other));
        table.Check(table.Rolls.Count == 1 && table.Rolls[0] == "Rider:" + StatType.SkillThievery && table.Used.Count == 1, "once, with their own Trickery");
        table.Check(view.TrapActive == (ending == "failed"), "the game's own result: " + ending);
        table.Check((friend.Position - stopped).magnitude < .6f, "the friend stopped there");
        table.Check(other.Position.x < -20, "whoever was not selected went on");
        if (ending != "failed") return;

        // A failure ends the order. Another click is another attempt.
        table.Select(table.Rider);
        table.Click(trap);
        table.Until(() => table.Rolls.Count > 1, 6, "the next click tries again");
        table.Seconds(3);
        table.Check(table.Rolls.Count == 2, "and once only");
    }

    [Scenario("A trap order that was called off is never tried later", "walk", "Hold", "Stop", AlsoOnFoot = true)]
    static void CalledOff(string by)
    {
        var table = Table.For(ref by);
        var friend = table.Companion("Friend", 0, 6);
        var trap = table.Place(Table.Trap, 16, 0);
        table.Rider.Stats.SkillThievery.BaseValue = 5;
        friend.Stats.SkillThievery.BaseValue = 0;
        table.Select(table.Rider, friend);
        table.Click(trap);
        table.OnTheWay(trap);
        table.Select(table.Rider);
        if (by == "walk") table.Walk(-6, 0); else if (by == "Hold") table.Hold(); else table.Stop();
        table.Seconds(6);
        Runner.Measured("six seconds after " + by + ": rolls " + table.Rolls.Count + ", uses " + table.Uses(trap) + ", walker at " + At(table.Walker));
        table.Check(table.Rolls.Count == 0 && table.Uses(trap) == 0, "nobody tries it any more");
        table.Click(trap);
        table.Until(() => table.Uses(trap) > 0, 14, "the next order works");
        table.Seconds(3);
        Runner.Measured("after the next click: rolls " + string.Join(" ", table.Rolls.ToArray()) + ", uses " + table.Uses(trap));
        table.Check(table.Rolls.Count == 1, "once");
    }

    // What the game says of a walk, and what it does not. The reader of the native plan (scripts/runtime/cavalier-plans/trap-use.assert.ps1) rests on this.
    private sealed class Told : Kingmaker.PubSubSystem.IUnitCommandStartHandler, Kingmaker.PubSubSystem.IUnitCommandActHandler, Kingmaker.PubSubSystem.IUnitCommandEndHandler
    {
        private readonly List<KeyValuePair<UnitCommand, string>> said = new List<KeyValuePair<UnitCommand, string>>();
        public void HandleUnitCommandDidStart(UnitCommand command) => said.Add(new KeyValuePair<UnitCommand, string>(command, "start"));
        public void HandleUnitCommandDidAct(UnitCommand command) => said.Add(new KeyValuePair<UnitCommand, string>(command, "act"));
        public void HandleUnitCommandDidEnd(UnitCommand command) => said.Add(new KeyValuePair<UnitCommand, string>(command, "end " + command.Result));
        internal string Of(UnitCommand command) => string.Join(", ", said.Where(one => ReferenceEquals(one.Key, command)).Select(one => one.Value).ToArray());
    }

    [Scenario("The game's word on a walk comes with its arrival, and the mount's way ends without one: the plan's observer follows the live move", "tried", "Hold")]
    static void Observed(string ending)
    {
        var table = Table.For(ref ending);
        var friend = table.Companion("Friend", 0, 6);
        var other = table.Companion("Other", 0, -8);
        var trap = table.Place(Table.Trap, 14, 0);
        table.Rider.Stats.SkillThievery.BaseValue = 5;
        friend.Stats.SkillThievery.BaseValue = 0;
        trap.Body.GetComponent<TrapObjectView>().Data.DisableDC = 1;
        var told = new Told();
        Kingmaker.PubSubSystem.EventBus.Subscribe(told);
        try
        {
            table.Send(other, -12, -8);
            table.Select(table.Rider, friend);
            table.Walk(-30, 0);
            table.Seconds(.5);
            UnitMoveTo Walk(UnitEntityData unit) => unit.Commands.Raw.OfType<UnitMoveTo>().FirstOrDefault(order => !order.IsFinished);
            UnitMoveTo pair = Walk(table.Walker), beside = Walk(friend), apart = Walk(other);
            table.Check(pair != null && beside != null && apart != null && new[] { table.Walker, friend, other }.All(unit => unit.View.AgentASP.IsReallyMoving), "all three are walking");
            table.Check(told.Of(pair) + told.Of(beside) + told.Of(apart) == "", "and the game has not said that any of them started");

            var director = table.World.Service("world").Call("ForActor", table.Rider).Get("Combat").Get("Interactions");
            Func<UnitMoveTo> current = () => (UnitMoveTo)director.Get("ApproachMove");
            Func<UnitMoveTo, UnitCommand> carries = move => (UnitCommand)director.Call("CommandCarriedBy", move);
            Func<UnitEntityData, string> name = unit => unit.UniqueId;
            var watch = Activator.CreateInstance(director.GetType().Assembly.GetType("KingmakerMountedCombat.Diagnostics.PlanWayWatch", true),
                BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { current, carries, name }, null);
            var ways = new JArray();
            var frame = 0;
            bool Look(bool reached) { watch.Call("Look", ways, ++frame); return reached; }
            var began = (long)director.Get("BindCount");
            var service = table.World.Service("world").Call("ForActor", table.Rider).Get("Relationship");
            long stops = (long)service.Get("TrapGroupStopForwardCount"), replaced = (long)director.Get("ReplacedTravelCount");
            new ClickMapObjectHandler().OnClick(trap.Body, trap.Position, 0);
            // The game stops those selected within the click. The mount's walk ends by that stop and not later, when the order needs the mount.
            table.Check(pair.IsFinished && beside.IsFinished && !apart.IsFinished && told.Of(pair) == "end Interrupt" && told.Of(beside) == "end Interrupt", "within the click the two selected stop and the third walks on");
            table.Check((long)service.Get("TrapGroupStopForwardCount") - stops == 1, "the rider's stop reaches the mount");
            table.Until(() => Look(ways.Count > 0), 2, "the mount sets off with the rider");
            var way = current();
            table.Check((int)watch.Get("Live") == (int)ways[0]["move"] && ways[0]["released"] == null && ReferenceEquals(way.Executor, table.Mount), "the observer sees the mount's live way");
            if (ending == "Hold")
            {
                table.Seconds(.5);
                Look(true);
                table.Check(ways[0]["released"] == null, "until it is called off");
                table.Select(table.Rider);
                table.Hold();
                var held = frame;
                table.Until(() => Look(ways[0]["released"] != null), .2, "the way ends with Hold");
                table.Check((int)ways[0]["released"] - held <= 3, "within the three frames that the plan's reader allows, in " + ((int)ways[0]["released"] - held));
            }
            else table.Until(() => Look(table.Rolls.Count > 0), 12, "the rider tries it");
            table.Check((int)watch.Get("Live") == 0 && way.IsFinished && ways[0]["released"] != null && (bool)ways[0]["finished"] && (string)ways[0]["result"] == "Interrupt", "then the way is over, and the observer has seen that");
            table.Until(() => Look(apart.IsFinished), 20, "the one who was not selected arrives");
            table.Seconds(2);
            Look(true);
            Runner.Measured("the game said of the pair's walk '" + told.Of(pair) + "', of the friend's '" + told.Of(beside) + "', of the other's '" + told.Of(apart) + "', of the mount's way to the trap '" + told.Of(way) + "'; the observer: " + ways.ToString(Newtonsoft.Json.Formatting.None));
            table.Check(told.Of(pair) == "end Interrupt" && told.Of(beside) == "end Interrupt", "the two walks that were cut short only ended");
            table.Check(told.Of(apart) == "start, act, end Success", "the other walk started when it had arrived");
            table.Check(told.Of(way) == "", "the game said nothing of the mount's way");
            table.Check(ways.Count == 1 && (long)director.Get("BindCount") - began == 1, "it was one way for one click");
            table.Check((long)director.Get("ReplacedTravelCount") == replaced, "the order found no travel of the mount that it had to end");
        }
        finally { Kingmaker.PubSubSystem.EventBus.Unsubscribe(told); }
    }

    // What the game says of the rider's own order when the trap is gone before the hand has finished moving, and when it is not.
    [Scenario("A disarmed trap ends its order early, a failed attempt lets it finish: both are the game's own", "disarmed", "failed", AlsoOnFoot = true)]
    static void OwnEnd(string ending)
    {
        var table = Table.For(ref ending);
        var trap = table.Place(Table.Trap, 8, 0);
        var view = trap.Body.GetComponent<TrapObjectView>();
        table.Rider.Stats.SkillThievery.BaseValue = 5;
        view.Data.DisableDC = ending == "failed" ? 60 : 1;
        view.Blueprint.DisableTriggerMargin = 100;
        var told = new Told();
        Kingmaker.PubSubSystem.EventBus.Subscribe(told);
        try
        {
            table.Select(table.Rider);
            new ClickMapObjectHandler().OnClick(trap.Body, trap.Position, 0);
            var order = table.Rider.Commands.Raw.OfType<UnitInteractWithObject>().Single(one => !one.IsFinished);
            table.Until(() => table.Rolls.Count > 0, 12, "the rider tries it");
            table.Check(order.Result == UnitCommand.ResultType.Success, "the attempt itself is a success of the order, whatever the roll");
            table.Until(() => order.IsFinished, 6, "the order ends");
            Runner.Measured(ending + ": the game said of the order '" + told.Of(order) + "'");
            table.Check(told.Of(order) == "start, act, end Success" || ending == "disarmed" && told.Of(order) == "start, act, end Interrupt", "in one of the two ways that the plan's reader knows");
            // A hand that is still moving when the game asks again whether the trap can be used.
            if (ending == "disarmed") table.Check(order.ShouldBeInterrupted, "and from that moment the game would cut the order short");
            else table.Check(!order.ShouldBeInterrupted, "and the game has no reason to cut it short");
        }
        finally { Kingmaker.PubSubSystem.EventBus.Unsubscribe(told); }
    }

    [Scenario("The plan's watch of a trap: it hears the game, it lets go before the trap does, and it tells its own failures")]
    static void Watched()
    {
        var table = new Table(true);
        var trap = table.Place(Table.Trap, 8, 0);
        var view = trap.Body.GetComponent<TrapObjectView>();
        List<string> seen = new List<string>(), failed = new List<string>();
        var breaks = false;
        Action<UnitEntityData, string> row = (unit, what) => { if (breaks) throw new InvalidOperationException("no row"); seen.Add(unit.UniqueId + " " + what); };
        var watch = Activator.CreateInstance(table.World.Service("world").GetType().Assembly.GetType("KingmakerMountedCombat.Diagnostics.PlanTrapWatch", true),
            BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { view, row, (Action<string>)failed.Add }, null);
        var hovers = (JArray)watch.Get("Hovers");
        void Mouse(UnityEngine.GameObject from, UnityEngine.GameObject to) => Kingmaker.PubSubSystem.EventBus.RaiseEvent<Kingmaker.PubSubSystem.IMouseHoverHandler>(h => h.OnHoverObjectChanged(from, to));
        void Refuse() => Kingmaker.PubSubSystem.EventBus.RaiseEvent<Kingmaker.PubSubSystem.IInteractionRestrictionHandler>(h => h.HandleMissingTheiverySkill(table.Rider, view));
        Refuse();
        table.Check(seen.Count == 0, "nothing before it begins");
        watch.Call("Begin"); watch.Call("Begin");
        Mouse(null, trap.Body); Mouse(trap.Body, null); Refuse();
        table.Check(hovers.Count == 2 && (string)hovers[0]["what"] == "on" && (string)hovers[1]["what"] == "off" && seen.Count == 1 && failed.Count == 0, "once each, although it was told to begin twice");
        breaks = true; Refuse(); breaks = false;
        table.Check(failed.Count == 1 && failed[0].Contains("no row"), "a failure of its own is told, where the game would have swallowed it");
        watch.Call("End"); watch.Call("End");
        Mouse(null, trap.Body); Refuse();
        table.Check(hovers.Count == 2 && seen.Count == 1 && failed.Count == 1, "and after the end it hears nothing");
    }

    static string At(Kingmaker.EntitySystem.Entities.UnitEntityData unit) => unit.Position.x.ToString("0.0");
}
