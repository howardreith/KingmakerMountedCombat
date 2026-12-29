// Whose order it is, and who carries it out.
static class Authority
{
    [Scenario("A click given during a pause is carried out after it", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse, AlsoOnFoot = true)]
    static void DuringPause(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 10, 0);
        var place = table.Walker.Position;
        table.Pause(true);
        table.Click(target);
        table.Seconds(1);
        table.Check(table.Walker.Position == place && table.Used.Count == 0 && table.Warnings.Count == 0, "nothing happens during the pause");
        table.Pause(false);
        table.UntilUsed(target);
        table.UsedOnce(target);
    }

    [Scenario("A long pause on the way changes nothing", Table.Chest, Table.Door, Table.SkillCheck, Table.Trap, Table.Person, Table.Corpse, AlsoOnFoot = true)]
    static void PauseOnTheWay(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 14, 0);
        table.Click(target);
        table.OnTheWay(target);
        table.Pause(true);
        table.Frames(1);
        var place = table.Walker.Position;
        table.Seconds(10);
        table.Check(table.Walker.Position == place && table.Used.Count == 0 && table.Warnings.Count == 0, "nothing happens during the pause");
        table.Pause(false);
        table.UntilUsed(target);
        table.UsedOnce(target);
        table.Check(table.Warnings.Count == 0, "no complaint");
    }

    [Scenario("During a pause the last of two clicks counts", "Chest-Door", "Door-Chest", "Door-Door", "Person-Chest", "Trap-Chest", "SkillCheck-Button", AlsoOnFoot = true)]
    static void TwoClicksDuringPause(string kind)
    {
        var table = Table.For(ref kind);
        var kinds = kind.Split('-');
        var first = table.Place(kinds[0], 10, 0, "First");
        var second = table.Place(kinds[1], 0, 10, "Second");
        table.Pause(true);
        table.Click(first);
        table.Frames(3);
        table.Click(second);
        table.Frames(3);
        table.Check(table.Used.Count == 0, "nothing happens during the pause");
        table.Pause(false);
        table.UntilUsed(second);
        table.UsedOnce(second);
        table.NotUsed(first);
    }

    [Scenario("With a group selected one member uses the target and the others keep their orders", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Person, Table.Corpse)]
    static void Group(string kind)
    {
        var table = new Table();
        var friend = table.Companion("Friend", -20, 0);
        table.Select(table.Rider, friend);
        table.Walk(-10, 30);
        table.Seconds(1);
        var target = table.Place(kind, 9, 3);
        table.Click(target);
        var before = friend.Position.z;
        table.UntilUsed(target);
        table.UsedOnce(target);
        table.Until(() => friend.Position.z > before + 10, 15, "the friend goes on walking");
    }

    [Scenario("With a group selected and a friend at the target, the friend uses it and the pair keeps its order", Table.Chest, Table.Door, Table.Button, Table.Person, Table.Corpse)]
    static void FriendIsNearer(string kind)
    {
        var table = new Table();
        var friend = table.Companion("Friend", 18, 0);
        var target = table.Place(kind, 20, 5);
        table.Select(table.Rider, friend);
        table.Walk(1, 20);
        table.Frames(10);
        table.Click(target);
        table.UntilUsed(target);
        table.Seconds(3);
        table.Check(table.Used.Count == 1 && table.Used[0] == "Friend:" + kind, "the friend uses it once");
        table.Check(table.Mount.Position.z > 12, "the pair goes on walking");
    }

    [Scenario("With a group selected the friend who is better at it makes the skill check and the pair keeps its order", Table.SkillCheck)]
    static void FriendIsBetter(string kind)
    {
        var table = new Table();
        var friend = table.Companion("Friend", 24, 0);
        friend.Stats.SkillAthletics.BaseValue = 15;
        var target = table.Place(kind, 12, 0);
        table.Select(table.Rider, friend);
        table.Walk(1, 20);
        table.Seconds(1);
        table.Click(target);
        table.UntilUsed(target, 12);
        table.Seconds(3.5);
        table.Check(table.Used.Count == 1 && table.Used[0] == "Friend:" + kind && table.Rolls.Count == 1, "the friend makes it, once");
        table.Check(table.Mount.Position.z > 12, "the pair goes on walking");
    }

    [Scenario("A trap stops everyone selected and nobody else")]
    static void TrapStopsTheGroup()
    {
        var table = new Table();
        var friend = table.Companion("Friend", -20, 0);
        var other = table.Companion("Other", -40, 0);
        var trap = table.Place(Table.Trap, 9, 0);
        table.Send(other, -40, 40);
        table.Select(table.Rider, friend);
        table.Walk(-10, 40);
        table.Seconds(1);
        var place = friend.Position;
        table.Click(trap);
        table.Until(() => table.Uses(trap) > 0, 8, "the trap is disarmed");
        table.Check(table.Used[0] == "Rider:Trap", "by the rider");
        table.Check((friend.Position - place).magnitude < 0.6f, "the selected friend stops");
        var passed = other.Position.z;
        table.Seconds(1);
        table.Check(other.Position.z > passed + 2, "the friend who was not selected goes on");
    }

    [Scenario("Two pairs do not disturb each other", Table.Chest, Table.Door, Table.SkillCheck, Table.Person, Table.Trap)]
    static void TwoPairs(string kind)
    {
        var table = new Table();
        var friend = table.Companion("Friend", 0, 40);
        var horse = table.World.Animal("Horse", 1, 40, Table.Horse);
        table.World.Join(horse);
        table.World.Mount(friend, horse);
        var first = table.Place(kind, 14, 0, "First");
        var second = table.Place(kind, 14, 40, "Second");
        table.Click(first);
        table.Select(friend);
        table.Click(second);
        table.OnTheWay(first);
        table.Check(horse.Position.x > 2, "both pairs are on their way");
        table.Select(table.Rider);
        table.Stop();
        table.UntilUsed(second);
        table.Seconds(3);
        table.Check(table.Used.Count == 1 && table.Used[0] == "Friend:Second", "only the friend uses the second target, once");
    }

    [Scenario("Where the first pair's mount is sent does not matter to the second pair", Table.Chest, Table.Door)]
    static void OtherPairGoesOn(string kind)
    {
        var table = new Table();
        var friend = table.Companion("Friend", 0, 40);
        var horse = table.World.Animal("Horse", 1, 40, Table.Horse);
        table.World.Join(horse);
        table.World.Mount(friend, horse);
        var first = table.Place(kind, 14, 0, "First");
        var second = table.Place(kind, 14, 40, "Second");
        table.Click(first);
        table.Select(friend);
        table.Click(second);
        table.OnTheWay(first);
        table.Check(horse.Position.x > 2, "both pairs are on their way");
        table.Select(table.Mount);
        table.WalkByMap(2, 3);
        table.UntilUsed(second);
        table.Seconds(4);
        table.Check(table.Used.Count == 1 && table.Used[0] == "Friend:Second", "only the friend uses the second target, once");
        table.Check(table.DistanceTo(2, 3) < 0.7f, "the first mount is where it was sent");
    }

    [Scenario("With only the mount selected the order is the rider's", Table.Chest, Table.Door, Table.SkillCheck, Table.Trap, Table.Person, Table.Corpse)]
    static void MountSelected(string kind)
    {
        var table = new Table();
        table.Select(table.Mount);
        var target = table.Place(kind, 10, 0);
        table.Click(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
    }

    [Scenario("What somebody else ordered the mount to do is finished first", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Person, Table.Corpse)]
    static void MountIsBusy(string kind)
    {
        var table = new Table();
        var target = table.Place(kind, 12, 0);
        table.Send(table.Mount, 1, 6);
        table.Frames(3);
        var arrived = false;
        table.Watch = () => arrived |= table.DistanceTo(1, 6) < 0.7f;
        table.Click(target);
        table.UntilUsed(target, 12);
        table.Check(arrived, "the mount got where it was sent");
        table.UsedOnce(target);
    }

    [Scenario("With rider and mount selected together the rider uses the target", Table.Chest, Table.Door, Table.SkillCheck, Table.Trap, Table.Person, Table.Corpse)]
    static void BothSelected(string kind)
    {
        var table = new Table();
        table.Select(table.Rider, table.Mount);
        var target = table.Place(kind, 10, 0);
        table.Click(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
    }
}
