using System.Linq;

// Abilities the rider uses on somebody out of reach, and how they and the use of things replace each other.
static class Abilities
{
    [Scenario("An ability is used once, from its own reach", "mounted", AlsoOnFoot = true)]
    static void FromAfar(string how)
    {
        var table = Table.For(ref how);
        var friend = table.Companion("Friend", 20, 0);
        var help = table.Teach("Help", 15);
        table.Cast(help, friend);
        table.Until(() => table.Casts(help) > 0, 10, "it is used");
        table.Check(table.Walker.Position.x < 7 && table.Walker.Position.x > 2, "from its reach");
        table.Seconds(3.5);
        table.Check(table.Casts(help) == 1 && table.Idle, "once, and nothing is left to do");
        table.NextOrderWorks();
    }

    [Scenario("Of an ability and the use of a thing the newer order counts", "ability, then Chest", "ability, then Door", "ability, then Trap", "ability, then Person",
        "Chest, then ability", "Door, then ability", "Trap, then ability", "Person, then ability", AlsoOnFoot = true)]
    static void NewerOrder(string order)
    {
        var table = Table.For(ref order);
        var friend = table.Companion("Friend", 24, 0);
        var help = table.Teach("Help", 15);
        var first = order.StartsWith("ability");
        var target = table.Place(order.Replace("ability", "").Replace(", then ", ""), 0, 14);
        if (first) table.Cast(help, friend);
        else table.Click(target);
        table.Seconds(1);
        table.Check(table.Casts(help) == 0 && table.Uses(target) == 0, "the first order is still under way");
        if (first) table.Click(target);
        else table.Cast(help, friend);
        table.Until(() => table.Casts(help) + table.Uses(target) > 0, 12, "one of them is carried out");
        table.Seconds(4);
        table.Check(table.Casts(help) == (first ? 0 : 1) && table.Uses(target) == (first ? 1 : 0), "only the newer one, once");
        table.Check(table.Idle, "nothing is left to do");
        table.NextOrderWorks();
    }

    [Scenario("An ability on its way ends with a walk, the stick, Hold or Stop", "walk", "stick", "Hold", "Stop", AlsoOnFoot = true)]
    static void Ends(string how)
    {
        var table = Table.For(ref how);
        var friend = table.Companion("Friend", 34, 0);
        var help = table.Teach("Help", 15);
        table.Cast(help, friend);
        table.Seconds(1);
        table.Check(table.Casts(help) == 0 && !table.Idle, "it is under way");
        if (how == "walk") table.Walk(0, 10);
        else if (how == "stick") table.HoldStick(0, 1, 1);
        else if (how == "Hold") table.Hold();
        else table.Stop();
        table.Seconds(6);
        table.Check(table.Casts(help) == 0 && table.Idle, "it is not used, and nothing is left to do");
        if (how == "walk") table.Check(table.DistanceTo(0, 10) < 1, "the walk was carried out");
        table.WalkAndArrive(28, 2);
        table.Seconds(3);
        table.Check(table.Casts(help) == 0, "being in reach later does not bring it back");
        table.NextOrderWorks();
    }

    [Scenario("With the mount selected Stop and Hold end the rider's ability, too", "Stop on the way", "Hold on the way", "Stop in a pause")]
    static void EndsByTheMount(string how)
    {
        var table = new Table();
        var friend = table.Companion("Friend", 34, 0);
        var help = table.Teach("Help", 15);
        table.Pause(how == "Stop in a pause");
        table.Cast(help, friend);
        table.Frames(20);
        table.Check(table.Casts(help) == 0 && Table.Orders(table.Rider).Any(), "it is under way");
        table.Select(table.Mount);
        if (how.StartsWith("Stop")) table.Stop(); else table.Hold();
        table.Frames(3);
        table.Pause(false);
        table.Seconds(1);
        var place = table.Mount.Position;
        table.Seconds(5);
        table.Check(table.Casts(help) == 0 && table.Idle && table.Mount.Position == place, "it is not used, and nothing is left to do");
        table.NextOrderWorks();
    }

    [Scenario("The same in the rider's turn, however early it comes", "at once", "on the way")]
    static void StopInATurn(string when)
    {
        var table = new Table();
        var friend = table.Companion("Friend", 24, 0);
        var enemy = table.World.Enemy("Enemy", 40, 40);
        var help = table.Teach("Help", 15);
        table.Fight(table.Rider, table.Mount, friend, enemy);
        table.Cast(help, friend);
        if (when == "on the way") table.Until(() => table.Came(table.Mount) > 1, 3, "the mount walks");
        table.Select(table.Mount);
        table.CheckSelected(table.Mount);
        table.Stop();
        table.Frames(3);
        var place = table.Mount.Position;
        table.Seconds(3);
        table.Check(table.Casts(help) == 0 && table.Idle && table.Mount.Position == place, "it is not used, and nothing is left to do");
        table.Check(Table.Standard(table.Rider) == 0, "the use was not paid");
    }

    [Scenario("An ability in reach is used from the saddle while the mount walks on")]
    static void WhileRiding()
    {
        var table = new Table();
        var friend = table.Companion("Friend", 6, 6);
        var help = table.Teach("Help", 15);
        table.Cast(help, friend);
        table.Walk(20, 0);
        table.Seconds(1);
        table.Check(table.Casts(help) == 1, "it is used at once");
        table.Until(() => table.DistanceTo(20, 0) < 1 && table.Idle, 8, "the walk is carried out");
        table.Check(table.Casts(help) == 1 && table.Riding, "once");
        table.NextOrderWorks();
    }
}
