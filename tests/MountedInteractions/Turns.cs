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

    static void Paid(Table table)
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
        var straight = table.CostOf(table.Came(table.Mount));
        table.UsedOnce(target);
        table.Check(Table.Standard(table.Rider) == 6 && Table.Walked(table.Mount) > straight + 0.5f && Table.Walked(table.Mount) <= 3, "the detour was paid, " + Table.Walked(table.Mount) + " s");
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
