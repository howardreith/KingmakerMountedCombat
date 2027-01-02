using System.Linq;
using Kingmaker.EntitySystem.Entities;

// A fight in turns. The rider uses things in the rider's turn: the mount walks and pays for the walk, the rider pays for the use what it
// costs on foot, and nobody gets an action for nothing.
static class Turns
{
    static Table Fight(ref string kind, out UnitEntityData enemy, bool mountFirst = false)
    {
        var table = Table.For(ref kind);
        enemy = table.World.Enemy("Enemy", 80, 0);
        if (mountFirst) table.Fight(table.Mount, table.Rider, enemy);
        else table.Fight(table.Rider, table.Mount, enemy);
        return table;
    }

    internal static void Paid(Table table)
    {
        table.Check(Table.Standard(table.Rider) == 6, "the rider paid a standard action");
        // On foot the use ends the move action the walk began; the mount pays for what it walked.
        var cost = table.Walker == table.Rider ? 3 : table.CostOf(table.Came(table.Walker));
        table.Check(cost > 0 && System.Math.Abs(Table.Walked(table.Walker) - cost) < 0.1f, "the walk of " + table.Came(table.Walker) + " m cost " + cost + " s, not " + Table.Walked(table.Walker));
        if (table.Walker != table.Rider) table.Check(Table.Walked(table.Rider) == 0 && Table.Standard(table.Mount) == 0, "each paid for their own part only");
    }

    static void PaidNothing(Table table) => table.Check(Table.Standard(table.Rider) == 0 && Table.Walked(table.Rider) == 0 && Table.Standard(table.Walker) == 0 && Table.Walked(table.Walker) == 0, "nobody paid anything");

    [Scenario("In the rider's turn: there and used, each paying their part", Table.Chest, Table.OldChest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Corpse, AlsoOnFoot = true)]
    static void Use(string kind)
    {
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        var target = table.Place(kind, 7, 0);
        table.Click(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
        Paid(table);
    }

    [Scenario("The same when the mount acts before the rider", Table.Chest, Table.Door, Table.SkillCheck, Table.Trap)]
    static void MountActsFirst(string kind)
    {
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy, true);
        var target = table.Place(kind, 7, 0);
        table.Click(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
        Paid(table);
    }

    [Scenario("Within reach nobody walks and nobody pays for a walk", Table.Chest, Table.Door, Table.SkillCheck, AlsoOnFoot = true)]
    static void WithinReach(string kind)
    {
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        var target = table.Place(kind, 1.5f, 0.5f);
        table.Click(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
        table.Check(Table.Standard(table.Rider) == 6 && Table.Walked(table.Mount) == 0 && Table.Walked(table.Rider) == 0, "only the use was paid");
    }

    [Scenario("Resting the mouse on something orders and costs nothing", Table.Chest, Table.OldChest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Corpse, AlsoOnFoot = true)]
    static void Hover(string kind)
    {
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        var target = table.Place(kind, 7, 0);
        table.Hover(target);
        table.Seconds(3);
        table.NotUsed(target);
        table.Check(table.Idle, "nobody has an order");
        PaidNothing(table);
        table.Click(target);
        table.Frames(5);
        table.Hover(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
        Paid(table);
    }

    [Scenario("Without an action left nothing is used", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Corpse, AlsoOnFoot = true)]
    static void NoActionLeft(string kind)
    {
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        var first = table.Place(kind, 7, 0, "First");
        table.Click(first);
        table.UntilUsed(first);
        table.Seconds(3.5);
        var second = table.Place(kind, 9, 0, "Second");
        table.Click(second);
        table.Seconds(6);
        table.NotUsed(second);
        table.TurnOf(enemy);
        table.TurnOf(table.Rider);
        table.Seconds(3);
        table.NotUsed(second);
        table.Click(second);
        table.UntilUsed(second);
        table.Seconds(3.5);
        table.Check(table.Uses(second) == 1 && table.Uses(first) == 1, "each was used once");
    }

    [Scenario("Too far for one turn: the walk ends with the turn's movement; the next turn starts with a full budget and no old order", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Corpse, AlsoOnFoot = true)]
    static void TooFar(string kind)
    {
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        var target = table.Place(kind, 45, 0);
        table.Click(target);
        table.Seconds(14);
        table.NotUsed(target);
        table.Check(System.Math.Abs(table.CostOf(table.Came(table.Walker)) - 6) < 0.1f && Table.Walked(table.Walker) == 6, "two moves were walked and paid, not " + table.Came(table.Walker) + " m for " + Table.Walked(table.Walker) + " s");
        table.Check(Table.Standard(table.Rider) == 0 && Table.Standard(table.Mount) == 0 && (table.Walker == table.Rider || Table.Walked(table.Rider) == 0), "nothing was paid for a use");
        table.TurnOf(enemy);
        var place = table.Walker.Position;
        table.TurnOf(table.Rider);
        table.Seconds(3);
        table.Check(table.Walker.Position == place && table.Idle, "the new turn waits for an order");
        PaidNothing(table);
    }

    [Scenario("An order in an enemy's turn does nothing, then or later", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Corpse, AlsoOnFoot = true)]
    static void EnemysTurn(string kind)
    {
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        var target = table.Place(kind, 7, 0);
        table.TurnOf(enemy);
        table.Select(table.Rider);
        table.TryClick(target);
        table.Frames(1);
        // On foot the game takes the order and drops it when the turn comes, without a word; the pair is told at once.
        if (table.Riding) table.Check(table.Warnings.Count == 1 && table.Idle, "the order is refused in words, at once");
        table.Seconds(3);
        table.NotUsed(target);
        table.TurnOf(table.Rider);
        table.Seconds(3);
        table.NotUsed(target);
        PaidNothing(table);
        table.Click(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
        Paid(table);
    }

    [Scenario("The turn ends on the way: the order ends with it", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Corpse, AlsoOnFoot = true)]
    static void TurnEnds(string kind)
    {
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        var target = table.Place(kind, 11.5f, 0);
        table.Click(target);
        table.OnTheWay(target);
        table.TurnOf(enemy);
        table.Seconds(3);
        table.TurnOf(table.Rider);
        table.Seconds(3);
        table.NotUsed(target);
        table.Click(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
        Paid(table);
    }

    [Scenario("The way in a turn leads around a wall and costs what it is long", Table.Chest, Table.Door, Table.SkillCheck)]
    static void AroundAWall(string kind)
    {
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        table.Wall(4, endsAt: 4);
        var target = table.Place(kind, 7, 0);
        table.Click(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
        table.Check(table.Came(table.Mount) > table.Away(table.Mount) + 2, "the way was a detour, " + table.Came(table.Mount) + " m");
        table.Check(Table.Walked(table.Mount) <= 3, "one move was enough for it, not " + Table.Walked(table.Mount) + " s");
        Paid(table);
    }

    [Scenario("Stop while the mount is selected ends the rider's order, too", Table.Chest, Table.Door, Table.SkillCheck, Table.Trap)]
    static void StopByTheMount(string kind)
    {
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        var target = table.Place(kind, 11.5f, 0);
        table.Click(target);
        table.OnTheWay(target);
        table.Select(table.Mount);
        table.CheckSelected(table.Mount);
        table.Stop();
        table.Frames(3);
        var place = table.Mount.Position;
        table.Seconds(3);
        table.Check(table.Mount.Position == place && table.Idle, "the pair stands and nothing is left to do");
        table.NotUsed(target);
        table.Check(Table.Standard(table.Rider) == 0, "the use was not paid");
    }

    // The player redirects the walk to something on the local map with only this one of the pair selected, and the pair goes there instead.
    static UnitEntityData Redirect(Table table, UnitEntityData selected, Target target, float x, float z)
    {
        table.Click(target);
        table.OnTheWay(target);
        table.Select(selected);
        table.CheckSelected(selected);
        table.WalkByMap(x, z);
        table.Until(() => table.DistanceTo(x, z) < 0.6f, 6, "the redirect is accepted and walked to " + x + ", " + z);
        return selected;
    }

    static void NothingLeft(Table table, Target target)
    {
        var place = table.Walker.Position;
        table.Seconds(3);
        table.NotUsed(target);
        // On foot the mount stands by with a clock of its own.
        table.Check(Table.Standard(table.Rider) == 0 && Table.Standard(table.Walker) == 0, "no use was paid");
        table.Check((table.Walker.Position - place).magnitude < 0.7f, "nobody walks back to " + target.Name);
        table.Check(table.Idle, "no older order is left");
    }

    static void RedirectedAway(string kind, bool byMount)
    {
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        var target = table.Place(kind, 11.5f, 0);
        Redirect(table, byMount ? table.Mount : table.Rider, target, 2, 3);
        NothingLeft(table, target);
        table.TurnOf(enemy);
        table.TurnOf(table.Rider);
        NothingLeft(table, target);
    }

    // The new way ends within reach of the thing, with movement left: the old order does not come back, and a new one works once.
    static void RedirectedBeside(string kind, bool byMount)
    {
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        var target = table.Place(kind, 9, 0);
        Redirect(table, byMount ? table.Mount : table.Rider, target, 8.2f, 0.6f);
        table.Check(Table.Walked(table.Walker) < 6, "there is movement left, " + Table.Walked(table.Walker) + " s are spent");
        NothingLeft(table, target);
        table.Select(table.Rider);
        table.Click(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
        table.Check(Table.Standard(table.Rider) == 6, "the one use was paid");
    }

    [Scenario("A walk ordered with the rider selected ends the approach", Table.Door, Table.Chest, Table.SkillCheck, Table.Trap, Table.Button, Table.Corpse, AlsoOnFoot = true)]
    static void RedirectByTheRider(string kind) => RedirectedAway(kind, false);

    [Scenario("A walk ordered with only the mount selected ends the approach, too", Table.Door, Table.Chest, Table.SkillCheck, Table.Trap, Table.Button, Table.Corpse)]
    static void RedirectByTheMount(string kind) => RedirectedAway(kind, true);

    [Scenario("The new way ends beside the thing: it stays untouched until it is clicked again", Table.Door, Table.Chest, Table.SkillCheck, Table.Corpse, AlsoOnFoot = true)]
    static void RedirectBesideByTheRider(string kind) => RedirectedBeside(kind, false);

    [Scenario("The same with only the mount selected", Table.Door, Table.Chest, Table.SkillCheck, Table.Corpse)]
    static void RedirectBesideByTheMount(string kind) => RedirectedBeside(kind, true);

    [Scenario("The same outside a turn", "peace, Door", "peace, Chest", "peace, SkillCheck", "peace, Corpse", "a fight, Door", "a fight, Chest")]
    static void RedirectOutsideTurns(string how)
    {
        var table = new Table();
        if (how.StartsWith("a fight")) table.World.Enemy("Enemy", 40, 40);
        var target = table.Place(how.Substring(how.IndexOf(", ") + 2), 11.5f, 0);
        table.Click(target);
        table.OnTheWay(target);
        table.Select(table.Mount);
        table.WalkByMap(2, 6);
        table.Until(() => table.DistanceTo(2, 6) < 0.6f, 8, "the mount goes where it is sent");
        table.Seconds(4);
        table.NotUsed(target);
        table.Check(table.Idle && table.DistanceTo(2, 6) < 0.7f, "nothing is left to do");
        table.NextOrderWorks();
    }

    [Scenario("The mount alone is sent elsewhere while the rider is busy: the use of a thing that waits behind it is forgotten, an ability in reach is not", "Chest", "Door", "ability")]
    static void RedirectWhileBusy(string what)
    {
        var table = new Table();
        var enemy = table.World.Enemy("Enemy", 40, 40);
        var friend = table.Companion("Friend", 6, 0);
        var help = table.Teach("Help", 15, Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Free);
        table.Fight(table.Rider, table.Mount, friend, enemy);
        var busy = table.Occupy(table.Rider, what == "ability" ? Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Free : Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Standard);
        var target = what == "ability" ? null : table.Place(what, 8, 0);
        if (target == null) table.Cast(help, friend); else table.ClickIcon(target);
        table.Frames(2);
        table.Check(table.Rider.Commands.Queue.Count == 1, "it waits: " + table.State());
        table.Select(table.Mount);
        table.CheckSelected(table.Mount);
        table.WalkByMap(2, 4);
        table.Until(() => table.DistanceTo(2, 4) < 0.6f, 6, "the mount goes where it is sent");
        table.Check(table.Rider.Commands.Queue.Count == (target == null ? 1 : 0), "still waiting: " + table.State());
        busy.Over();
        table.Seconds(4);
        if (target == null) table.Check(table.Casts(help) == 1, "it is used once"); else table.NotUsed(target);
        table.Check(table.Idle && table.DistanceTo(2, 4) < 0.7f, "nobody walks back");
    }

    // On its way to the thing the mount is held up by something that cannot be interrupted, and is sent elsewhere meanwhile. The game can only
    // queue that walk, behind anything of the kind, begun or not, and in the rider's turn the mod refuses it.
    static Target RefusedWalk(Table table, string kind, bool byMount, string how = "")
    {
        var target = table.Place(kind, 8, 0);
        table.Click(target);
        table.OnTheWay(target);
        var waits = table.CheckWaits<Kingmaker.UnitLogic.Commands.Base.UnitCommand>();
        var busy = new Table.Occupation(Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Free);
        table.Mount.Commands.Run(busy);
        table.Frames(1);
        var selected = byMount ? table.Mount : table.Rider;
        table.Select(selected);
        table.CheckSelected(selected);
        var place = table.Mount.Position;
        if (how.StartsWith("a fault")) table.WalkByMapWithAFault(2, 4, how == "a fault and again"); else table.WalkByMap(2, 4);
        table.Frames(1);
        if (byMount) table.Check(waits() != null && Table.Orders(table.Rider).Contains(waits()), "the rider's order still waits: " + table.State());
        table.Seconds(1);
        table.Check((table.Mount.Position - place).magnitude < 0.1f, "the mount is held up");
        table.Check(Table.Orders(table.Mount).Count() == 1 && Table.Orders(table.Mount).Single() == busy, "it goes on, and nothing waits behind it");
        busy.Over();
        return target;
    }

    static void WalkWasRefused(Table table, int times = 1)
    {
        table.Check(ErrorLog.Lines.Count(line => line.Contains("Mounted ground movement rejected")) == times, "each walk was refused, once");
    }

    [Scenario("A walk that the game can only queue, because the mount is busy, is refused in the rider's turn: it ends nothing and never comes later", Table.Chest, Table.Door, "Chest, a fault", "Door, a fault", "Chest, a fault and again")]
    static void RedirectRefused(string kind)
    {
        var how = kind.Contains(", ") ? kind.Substring(kind.IndexOf(", ") + 2) : "";
        if (how != "") kind = kind.Substring(0, kind.IndexOf(", "));
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        var target = RefusedWalk(table, kind, true, how);
        // Every frame from here to the use: the mount goes straight on, never towards the point it was refused.
        table.Until(() =>
        {
            table.Check(System.Math.Abs(table.Mount.Position.z) < 0.7f, "no detour");
            return table.Uses(target) > 0;
        }, 6, "it goes on to the thing");
        table.UsedOnce(target);
        Paid(table);
        WalkWasRefused(table, how == "a fault and again" ? 2 : 1);
        var place = table.Mount.Position;
        table.TurnOf(enemy);
        table.Seconds(2);
        table.TurnOf(table.Rider);
        table.Seconds(2);
        table.Check((table.Mount.Position - place).magnitude < 0.1f && table.Idle, "the refused walk does not come in a later turn");
        table.NextOrderWorks();
        table.Check(table.Uses(target) == 1, "the first thing stays used once");
    }

    // The game marks what the mount does in the place of a walk to end early when it queues one behind it.
    [Scenario("A refused walk does not cut short what the mount is doing", "the mount", "the rider")]
    static void RefusedBehindAnAttack(string selected)
    {
        var kind = Table.Chest;
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        var busy = new Table.Occupation(Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Standard);
        table.Mount.Commands.Run(busy);
        table.Frames(1);
        var place = table.Mount.Position;
        table.Select(selected == "the mount" ? table.Mount : table.Rider);
        table.WalkByMap(2, 4);
        table.Seconds(1);
        WalkWasRefused(table);
        table.Check(Table.Orders(table.Mount).Count() == 1 && Table.Orders(table.Mount).Single() == busy && !busy.InterruptAsSoonAsPossible, "what the mount does goes on as before");
        busy.Over();
        table.Seconds(2);
        table.Check((table.Mount.Position - place).magnitude < 0.1f && table.Idle, "and the refused walk does not come after it");
        table.NextOrderWorks();
    }

    [Scenario("The same with the rider selected: the newer order ends the older one, is refused itself, and the pair is free", Table.Chest, Table.Door)]
    static void RedirectOfTheRiderRefused(string kind)
    {
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        var target = RefusedWalk(table, kind, false);
        NothingLeft(table, target);
        WalkWasRefused(table);
        table.NextOrderWorks();
        table.NotUsed(target);
    }

    static void MouseOnTheWay(string kind, bool byMount)
    {
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        // On foot the way is still within one move, so that there is an action left for the use.
        var target = table.Place(kind, 8, 0);
        table.Click(target);
        table.OnTheWay(target);
        var selected = byMount ? table.Mount : table.Rider;
        table.Select(selected);
        table.CheckSelected(selected);
        var taken = table.ClickGround(2, 3);
        table.UntilUsed(target);
        table.Check(!taken(), "the game takes no click in the world while somebody is on the way");
        table.UsedOnce(target);
        Paid(table);
    }

    [Scenario("In a turn a click on the ground does not reach a unit that is on its way: what it was told is done", Table.Door, Table.Chest, AlsoOnFoot = true)]
    static void MouseByTheRider(string kind) => MouseOnTheWay(kind, false);

    [Scenario("The same with only the mount selected", Table.Door, Table.Chest)]
    static void MouseByTheMount(string kind) => MouseOnTheWay(kind, true);

    [Scenario("To select the mount is no order: what the rider was told is done", Table.Door, Table.Chest, Table.SkillCheck, Table.Trap)]
    static void SelectionAlone(string kind)
    {
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        var target = table.Place(kind, 11.5f, 0);
        table.Click(target);
        table.OnTheWay(target);
        table.Select(table.Mount);
        table.CheckSelected(table.Mount);
        table.UntilUsed(target);
        table.UsedOnce(target);
        Paid(table);
    }

    [Scenario("The rider falls sick on the way: the door they no longer open is none of the pair's doing")]
    static void SickOnTheWay()
    {
        var kind = Table.Door;
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        var target = table.Place(kind, 11.5f, 0);
        table.Click(target);
        table.OnTheWay(target);
        var order = Table.Orders(table.Rider).Single();
        table.Rider.Descriptor.State.AddCondition(Kingmaker.UnitLogic.UnitCondition.Nauseated);
        ((Kingmaker.View.MapObjects.StandardDoor)target.Part).Open();
        table.Until(() => !Table.Orders(table.Rider).Any(), 6, "the order is over");
        var leaf = table.Mount.Position;
        Ground.Open = place => (place - leaf).magnitude > 0.7f;
        table.Seconds(4);
        table.NotUsed(target);
        table.Check(order.Result == Kingmaker.UnitLogic.Commands.Base.UnitCommand.ResultType.Success, "the game calls the order a success, although nothing was used");
        table.Check(table.Idle && table.Mount.Position == leaf, "the mount stays where it is");
    }

    [Scenario("What cannot be used in a fight is not used", Table.Chest, Table.Door, Table.Button, AlsoOnFoot = true)]
    static void NotInAFight(string kind)
    {
        UnitEntityData enemy;
        var table = Fight(ref kind, out enemy);
        var target = table.Place(kind, 7, 0);
        target.Part.NotInCombat = true;
        table.TryClick(target);
        table.Seconds(6);
        table.NotUsed(target);
        table.Check(table.Idle, "the order is over");
    }

    [Scenario("In a turn, too, the pair does not shut a door on itself, and the refusal costs no action")]
    static void Doorway()
    {
        var kind = Table.Door;
        UnitEntityData enemy;
        var table = Table.For(ref kind);
        enemy = table.World.Enemy("Enemy", 80, 0);
        var target = table.Place(kind, 10, 0);
        var door = (Kingmaker.View.MapObjects.StandardDoor)target.Part;
        table.Doorway(door, 2, 0.4f);
        table.Click(target);
        table.UntilUsed(target);
        table.WalkAndArrive(10, 0);
        table.Fight(table.Rider, table.Mount, enemy);
        table.Click(target);
        table.Seconds(3);
        table.Check(door.GetState() && table.Uses(target) == 1, "the door stays open");
        table.Check(table.Idle && table.Warnings.Count == 1, "the player is told why");
        PaidNothing(table);
    }
}
