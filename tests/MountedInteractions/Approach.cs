// One legitimate click brings the pair to what the rider was told to use, and the rider uses it once.
static class Approach
{
    [Scenario("Out of reach: the mount goes there and the rider uses it once", Table.Chest, Table.OldChest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse)]
    static void OutOfReach(string kind)
    {
        var table = new Table();
        var target = table.Place(kind, 10, 0);
        table.Click(target);
        table.UntilUsed(target);
        // A trap is disarmed from outside the ground that sets it off.
        table.Check(table.Distance(target) <= (kind == Table.Trap ? 3.5f : 2.5f), "the pair stands at the " + kind);
        table.UsedOnce(target);
        table.Check(table.Warnings.Count == 0, "the player is told nothing");
    }

    [Scenario("The same on every animal there is a saddle for, in peace and in a turn", "Mammoth", "Horse", "Bear", "Boar",
        "Dog", "Wolf", "Ekundayo's Wolf", "Elk", "Smilodon", "Leopard", "Monitor Lizard")]
    static void OnEveryMount(string animal)
    {
        var table = new Table(true, animal);
        table.Check(table.Riding, "the rider sits on the " + animal);
        var enemy = table.World.Enemy("Enemy", 60, 60);
        foreach (var kind in new[] { Table.Chest, Table.Door, Table.SkillCheck })
        {
            var target = table.Place(kind, table.Mount.Position.x + 9, 0);
            table.Click(target);
            table.UntilUsed(target);
            table.UsedOnce(target);
            table.WalkAndArrive(table.Mount.Position.x, 4);
        }
        table.Fight(table.Rider, table.Mount, enemy);
        var last = table.Place(Table.Door, table.Mount.Position.x + 7, 4, "Last");
        table.Click(last);
        table.UntilUsed(last);
        table.UsedOnce(last);
        table.Check(table.Riding, "the rider still sits on the " + animal);
    }

    [Scenario("Within reach: the rider uses it and the mount stays where it is", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse)]
    static void WithinReach(string kind)
    {
        var table = new Table();
        var target = table.Place(kind, 1.7f, 0);
        var place = table.Mount.Position;
        table.Click(target);
        table.UntilUsed(target, 2);
        table.UsedOnce(target);
        table.Check((table.Mount.Position - place).magnitude < 0.01f, "the mount did not move");
    }

    [Scenario("The icon above an object gives the same order as the object itself", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap)]
    static void ByIcon(string kind)
    {
        var table = new Table();
        var target = table.Place(kind, 10, 0);
        table.ClickIcon(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
    }

    [Scenario("The gamepad gives the same order as the mouse", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse)]
    static void ByGamepad(string kind)
    {
        var table = new Table();
        var target = table.Place(kind, 10, 0);
        table.PressPad(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
    }

    [Scenario("The gamepad's label gives the same order as the object itself", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap)]
    static void ByGamepadLabel(string kind)
    {
        var table = new Table();
        var target = table.Place(kind, 10, 0);
        table.PressPadLabel(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
    }

    [Scenario("The way leads around a wall: the pair takes it and the rider uses the target once", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Person, Table.Corpse)]
    static void AroundAWall(string kind)
    {
        var table = new Table();
        table.Wall(5, endsAt: 7);
        var target = table.Place(kind, 10, 0);
        table.Click(target);
        var furthest = 0f;
        table.Watch = () => furthest = System.Math.Max(furthest, table.Mount.Position.z);
        table.UntilUsed(target, 12);
        table.UsedOnce(target);
        table.Check(furthest > 6, "the pair went around the wall");
    }

    [Scenario("Near enough but out of sight: the pair goes on until the rider sees it", Table.Chest, Table.Door, Table.Button, AlsoOnFoot = true)]
    static void OutOfSight(string kind)
    {
        var table = Table.For(ref kind);
        Ground.Hidden = (eye, thing) => eye.x < 8.9f;
        var target = table.Place(kind, 10, 0);
        table.Click(target);
        table.UntilUsed(target, 10);
        table.Check(table.Walker.Position.x > 8.5f, "from where it can be seen");
        table.UsedOnce(target);
    }

    [Scenario("On foot the same click has the same effect", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse)]
    static void OnFoot(string kind)
    {
        var table = new Table(false);
        var target = table.Place(kind, 10, 0);
        table.Click(target);
        table.UntilUsed(target, 12);
        table.UsedOnce(target);
        table.Check(table.Mount.Position.x == 1 && table.Mount.Position.z == 0, "the animal stays where it is");
    }
}
