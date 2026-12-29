// The pair comes apart while an order is under way. The order may go on on foot, but it never acts twice, never moves the
// mount any more and never blocks the next one.
static class Lifecycle
{
    [Scenario("Dismounting on the way", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse)]
    static void Dismount(string kind) => ComesApart(kind, table => table.GetOff());

    [Scenario("The mount falls on the way", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse)]
    static void MountFalls(string kind) => ComesApart(kind, table => table.MountDies());

    [Scenario("The mod is switched off on the way", Table.Chest, Table.Door, Table.SkillCheck, Table.Trap, Table.Person)]
    static void ModSwitchedOff(string kind) => ComesApart(kind, table => table.SwitchOff());

    private static void ComesApart(string kind, System.Action<Table> happens)
    {
        var table = new Table();
        var target = table.Place(kind, 14, 0);
        table.Click(target);
        table.OnTheWay(target);
        happens(table);
        table.Frames(5);
        var place = table.Mount.Position;
        table.Seconds(6);
        table.Check((table.Mount.Position - place).magnitude < 0.3f, "the mount stands still");
        table.Check(table.Uses(target) <= 1, "the target is not used twice");
        table.Check(table.Idle, "nothing is left to do");
        table.NextOrderWorks();
    }

    [Scenario("A scene gives the rider an order: they get off and carry it out alone", Table.Chest, Table.Door, Table.Trap, Table.SkillCheck, Table.Button, Table.Person, Table.Corpse)]
    static void SceneOrder(string kind)
    {
        var table = new Table();
        var target = table.Place(kind, 10, 0);
        table.OrderFromAScene(target);
        table.UntilUsed(target);
        table.Check(table.Rider.Position.x > 7 && table.Mount.Position.x < 4, "the rider went there without the mount");
        table.Seconds(3.5);
        table.Check(table.Uses(target) == 1 && table.Idle, "once, and nothing is left to do");
    }

    [Scenario("An order given on foot survives getting on, or ends; it never blocks the pair", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse)]
    static void GettingOnOnTheWay(string kind)
    {
        var table = new Table(false);
        var target = table.Place(kind, 12, 0);
        table.Click(target);
        table.Frames(4);
        table.GetOn();
        table.Seconds(8);
        table.Check(table.Uses(target) <= 1, "the target is not used twice");
        table.Check(table.Idle, "nothing is left to do");
        table.NextOrderWorks();
    }
}
