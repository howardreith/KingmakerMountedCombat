// Orders that cannot be carried out end cleanly: the player learns it, nothing happens later, and the next order works.
static class Refusal
{
    [Scenario("No way to the target: the order ends without effect, the player is told once, and an open way later changes nothing",
        Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse)]
    static void NoWay(string kind)
    {
        var table = new Table();
        var target = table.Place(kind, 14, 0);
        table.Wall(5);
        table.Click(target);
        table.Until(() => table.Idle, 15, "the order ends");
        table.NotUsed(target);
        table.Check(table.Warnings.Count == 1, "the player is told once that the mount cannot reach it");
        table.NoWall();
        table.Seconds(5);
        table.NotUsed(target);
        table.NextOrderWorks();
    }

    [Scenario("The way opens while the pair still tries: the rider uses the target after all", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Person, Table.Corpse)]
    static void WayOpens(string kind)
    {
        var table = new Table();
        var target = table.Place(kind, 12, 0);
        table.Wall(5);
        table.Click(target);
        table.Seconds(1.2);
        table.NoWall();
        table.UntilUsed(target, 10);
        table.UsedOnce(target);
        table.Check(table.Warnings.Count == 0, "no complaint");
    }

    [Scenario("A map object that can no longer be used on arrival is not used", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, AlsoOnFoot = true)]
    static void NoLongerUsable(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 14, 0);
        table.Click(target);
        table.Seconds(0.7);
        target.Part.Enabled = false;
        table.Seconds(6);
        table.NotUsed(target);
        table.Check(table.Idle, "nothing is left to do");
        table.NextOrderWorks();
    }

    [Scenario("A person who walks away is followed and spoken to once", Table.Person, AlsoOnFoot = true)]
    static void MovingPerson(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 9, 0);
        table.Click(target);
        table.Send(target.Unit, 9, 6);
        table.UntilUsed(target, 15);
        table.UsedOnce(target);
    }
}
