using System.Linq;

// The player's newest order counts. What it replaced is over: it neither finishes first nor comes back later.
// Every rule is the game's own for a character on foot ("on foot" cases), and holds for a mounted pair.
static class Replacement
{
    [Scenario("A click during a walk: the pair turns to the target at once", Table.Chest, Table.OldChest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse, AlsoOnFoot = true)]
    static void ClickDuringWalk(string kind) => DuringWalk(kind, (table, target) => table.Click(target));

    [Scenario("An icon click during a walk: the pair turns to the target at once", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, AlsoOnFoot = true)]
    static void IconDuringWalk(string kind) => DuringWalk(kind, (table, target) => table.ClickIcon(target));

    [Scenario("The gamepad's confirm button during a walk: the pair turns to the target at once", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, AlsoOnFoot = true)]
    static void ConfirmDuringWalk(string kind) => DuringWalk(kind, (table, target) => table.PressPad(target));

    [Scenario("The gamepad during a walk: the pair turns to the target at once", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse, AlsoOnFoot = true)]
    static void GamepadDuringWalk(string kind) => DuringWalk(kind, (table, target) => table.PressLabelOrPad(target));

    private static void DuringWalk(string kind, System.Action<Table, Target> order)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 10, 0);
        table.Walk(1, 30);
        table.Seconds(1);
        table.Check(table.Walker.Position.z > 1, "the pair is on its way");
        order(table, target);
        float turned = table.Walker.Position.z, away = table.Distance(target);
        table.Seconds(0.7);
        table.Check(table.Walker.Position.z < turned + 1.5f && table.Distance(target) < away - 1, "the pair turns to the target at once");
        table.UntilUsed(target);
        table.UsedOnce(target);
        table.Check(table.DistanceTo(1, 30) > 15, "the walk is over");
    }

    [Scenario("A walk replaces the order: the target is never used, not even in passing", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse, AlsoOnFoot = true)]
    static void WalkInstead(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 14, 0);
        table.Click(target);
        table.OnTheWay(target);
        table.WalkAndArrive(1, 8);
        table.Seconds(1);
        table.Check(table.Uses(target) == 0, "the target is not used");
        if (kind != Table.Trap) table.PassingDoesNothing(target);
        table.NextOrderWorks();
    }

    [Scenario("A walk right after the click replaces it too", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse, AlsoOnFoot = true)]
    static void WalkInTheSameFrame(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 10, 0);
        table.Click(target);
        table.WalkAndArrive(1, 8);
        table.Seconds(3);
        table.Check(table.Uses(target) == 0, "the target is not used");
        table.NextOrderWorks();
    }

    [Scenario("Stop ends the order for good", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse, AlsoOnFoot = true)]
    static void Stop(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 14, 0);
        table.Click(target);
        table.OnTheWay(target);
        table.Stop();
        table.Frames(3);
        var place = table.Walker.Position;
        table.Seconds(3);
        table.Check((table.Walker.Position - place).magnitude < 0.3f, "the pair stands still");
        table.Check(table.Idle, "nothing is left to do");
        if (kind != Table.Trap) table.PassingDoesNothing(target);
        table.Check(table.Uses(target) == 0, "the target is not used");
        table.NextOrderWorks();
    }

    [Scenario("Stop right after the click ends the order too", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse, AlsoOnFoot = true)]
    static void StopInTheSameFrame(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 10, 0);
        var place = table.Walker.Position;
        table.Click(target);
        table.Stop();
        table.Seconds(4);
        table.Check(table.Uses(target) == 0, "the target is not used");
        table.Check((table.Walker.Position - place).magnitude < 0.3f, "the pair stays");
        table.NextOrderWorks();
    }

    [Scenario("Hold ends the walk to the target", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse, AlsoOnFoot = true)]
    static void Hold(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 14, 0);
        table.Click(target);
        table.OnTheWay(target);
        table.Hold();
        table.Frames(3);
        var place = table.Walker.Position;
        table.Seconds(3);
        table.Check((table.Walker.Position - place).magnitude < 0.3f, "the pair stands still");
        table.Check(table.Idle, "nothing is left to do");
        table.NotUsed(target);
        table.NextOrderWorks();
    }

    [Scenario("Hold before the walk has begun does not end the order", Table.Chest, Table.Door, Table.SkillCheck, Table.Trap, Table.Person, Table.Corpse, AlsoOnFoot = true)]
    static void HoldInAPause(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 10, 0);
        table.Pause(true);
        table.Click(target);
        table.Frames(3);
        table.Hold();
        table.Frames(3);
        table.Pause(false);
        table.UntilUsed(target);
        table.UsedOnce(target);
    }

    [Scenario("Hold leaves what is within reach", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, AlsoOnFoot = true)]
    static void HoldWithinReach(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 1.5f, 0.5f);
        table.Click(target);
        table.Hold();
        table.UntilUsed(target);
        table.UsedOnce(target);
    }

    [Scenario("Two clicks on the same target during a pause end the walk all the same", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse, AlsoOnFoot = true)]
    static void TwiceInAPause(string kind) => DuringWalk(kind, (table, target) =>
    {
        table.Pause(true);
        table.Click(target);
        table.Frames(3);
        var first = Table.Orders(table.Rider).Single();
        table.Click(target);
        table.Frames(3);
        table.Check(Table.Orders(table.Rider).Single() != first && first.IsFinished, "the second click gave an order of its own");
        table.Pause(false);
    });

    [Scenario("The stick replaces the order", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse, AlsoOnFoot = true)]
    static void Stick(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 14, 0);
        table.Click(target);
        table.OnTheWay(target);
        table.HoldStick(0, 1, 1.5);
        table.Check(table.Walker.Position.z > 2, "the pair follows the stick");
        table.Seconds(4);
        table.Check(table.Uses(target) == 0, "the target is not used");
        table.Check(table.Idle, "nothing is left to do");
    }

    [Scenario("The stick right after the click replaces the order too", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse, AlsoOnFoot = true)]
    static void StickInTheSameFrame(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 14, 0);
        table.Click(target);
        table.HoldStick(0, 1, 1.5);
        table.Check(table.Walker.Position.z > 2, "the pair follows the stick");
        table.Seconds(4);
        table.NotUsed(target);
        table.Check(table.Idle, "nothing is left to do");
    }

    [Scenario("Something within reach is used while the stick is held", Table.Chest, Table.Door, Table.SkillCheck, Table.Button)]
    static void WithinReachUnderTheStick(string kind)
    {
        var table = new Table();
        var target = table.Place(kind, table.Walker.Position.x, 5.5f);
        target.Reach(4);
        table.HoldStick(0, 1, 1, () => table.PressLabelOrPad(target), () => table.Check(table.Uses(target) == 1, target.Name + " is used while the stick is still held"));
        table.UsedOnce(target);
    }

    // The reference for Table.Push: it is the game's own code that throws, with or without a mount.
    [Scenario("A unit that is busy follows a held stick as soon as it can", "mounted", AlsoOnFoot = true)]
    static void StickWhileBusy(string how)
    {
        var table = Table.For(ref how);
        var busy = table.Occupy(table.Walker, Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Standard);
        var from = table.Walker.Position;
        table.Later(0.5, busy.Over);
        table.HoldStick(0, 1, 2, () => { }, () => table.Check((table.Walker.Position - from).magnitude > 2, "it follows the stick"));
        table.Check(table.Stumbles >= 5, "the game's own code threw while it could not");
        table.Until(() => table.Idle, 5, "it stands when the stick is let go");
    }

    [Scenario("The same when the mount cannot follow the stick at once, but not when the stick was let go meanwhile", "held", "clicked while it cannot", "clicked with an ability", "let go", "let go while it cannot")]
    static void WithinReachUnderARefusedStick(string how)
    {
        var table = new Table();
        var target = table.Place(Table.Chest, table.Walker.Position.x, 4.5f);
        target.Reach(9);
        Table.Occupation busy = null;
        table.RiderCannotAct(true);
        System.Action occupy = () => table.Mount.Commands.Run(busy = new Table.Occupation(Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Standard));
        var help = how == "clicked with an ability" ? table.Teach("Help", 15, Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Free) : null;
        var letGo = how.StartsWith("let go");
        if (how.EndsWith("cannot") || help != null) table.Later(0.3, occupy);
        if (how == "let go while it cannot")
        {
            // Let go, a click, and the stick again, each one frame after the other.
            table.HoldStick(0, 1, 0.6, thenFrames: 0);
            table.PressLabelOrPad(target);
            table.Later(0.4, () => busy.Over());
            table.HoldStick(0, 1, 1);
        }
        else table.HoldStick(0, 1, letGo ? 0.6 : 2, () =>
        {
            table.PressLabelOrPad(target);
            if (how == "held") table.Later(0, occupy);
            if (help != null) table.Cast(help, table.Rider);
            table.Later(0.4, () => busy?.Over());
        }, () => table.Check(Table.Orders(table.Rider).Any(), "the chest waits"));
        if (how == "let go")
        {
            table.Frames(3);
            table.HoldStick(0, -1, 0.5);
        }
        table.RiderCannotAct(false);
        table.Seconds(3);
        table.Check((how == "let go") == (table.Stumbles == 0), "the mount could not follow the stick for a while");
        table.Check(table.Uses(target) == (letGo ? 0 : 1), !letGo ? "the chest is used" : "the new stick has taken its place");
    }

    [Scenario("Another target replaces the first, whatever the two are",
        "Chest-Chest", "Chest-Door", "Chest-Person", "Chest-Trap", "Door-Chest", "Door-Door", "Door-Corpse", "Door-Trap", "Door-Button", "SkillCheck-Door", "Trap-Chest", "Trap-Door",
        "Person-Door", "Person-SkillCheck", "Corpse-Door", "Corpse-Corpse", "Button-Person", AlsoOnFoot = true)]
    static void AnotherTarget(string kind)
    {
        var table = Table.For(ref kind);
        var kinds = kind.Split('-');
        var first = table.Place(kinds[0], 14, 0, "First");
        var second = table.Place(kinds[1], 0, 10, "Second");
        table.Click(first);
        table.OnTheWay(first);
        table.Click(second);
        table.UntilUsed(second);
        table.UsedOnce(second);
        table.Check(table.Uses(first) == 0, "the first target is not used");
        if (kinds[0] != Table.Trap) table.PassingDoesNothing(first);
        table.Check(table.Uses(second) == 1, "the second target is not used again");
    }

    [Scenario("The same target again on the way there: it is used once", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse, AlsoOnFoot = true)]
    static void SameTargetAgain(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 14, 0);
        table.Click(target);
        table.OnTheWay(target);
        var stood = 0;
        var last = table.Walker.Position;
        table.Watch = () => { if (table.Uses(target) == 0 && table.Walker.Position == last) stood++; last = table.Walker.Position; };
        for (var click = 0; click < 3; click++)
        {
            table.Seconds(0.4);
            table.Click(target);
        }
        table.UntilUsed(target);
        table.Check(stood < 4, "the walk went on without a stop, not " + stood + " frames of standing");
        table.UsedOnce(target);
    }

    [Scenario("An attack on the way gives way to the target", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse, AlsoOnFoot = true)]
    static void InsteadOfAnAttack(string kind)
    {
        var table = Table.For(ref kind);
        var enemy = table.World.Enemy("Enemy", 25, 0);
        table.World.Arm(table.Rider);
        table.Attack(enemy);
        table.Until(() => table.Walker.Position.x > 5, 5, "on the way to the enemy");
        var target = table.Place(kind, 3, 10);
        table.Click(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
        table.Check(table.Walker.Position.x < 8, "the attack is over");
    }

    [Scenario("An attack replaces the order", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, Table.Trap, Table.Person, Table.Corpse, AlsoOnFoot = true)]
    static void AttackInstead(string kind)
    {
        var table = Table.For(ref kind);
        table.World.Arm(table.Rider);
        var target = table.Place(kind, 14, 0);
        table.Click(target);
        table.OnTheWay(target);
        var enemy = table.World.Enemy("Enemy", 4, 30);
        table.Attack(enemy);
        table.Until(() => table.Walker.Position.z > 15, 10, "on the way to the enemy");
        table.NotUsed(target);
        table.Stop();
        table.Seconds(1);
        table.PassingDoesNothing(target);
    }

    [Scenario("What is in reach but cannot be used yet makes room for a walk and the stick, not for Hold or a trap order's group stop",
        "Chest, walk", "Chest, stick", "Chest, Hold", "Chest, group stop", "Door, walk", "Door, stick", "Door, Hold", "Door, group stop",
        "Person, walk", "Person, stick", "Person, Hold", "Person, group stop", AlsoOnFoot = true)]
    static void NotYet(string order)
    {
        var table = Table.For(ref order);
        var target = table.Place(order.Substring(0, order.IndexOf(',')), 1.5f, 0);
        table.RiderCannotAct(true);
        table.Click(target);
        table.Seconds(0.5);
        table.Check(Table.Orders(table.Rider).Count() == 1 && table.Uses(target) == 0, "it waits");
        var stays = order.EndsWith("Hold") || order.EndsWith("group stop");
        if (order.EndsWith("walk")) table.Walk(0, 3);
        else if (order.EndsWith("stick")) table.HoldStick(0, 1, 0.5);
        else if (order.EndsWith("Hold")) table.Hold();
        else
        {
            // Somebody else sees to the trap; the game stops everybody who is selected.
            var friend = table.Companion("Friend", -8, 0);
            friend.Stats.SkillThievery.BaseValue = 40;
            var trap = table.Place(Table.Trap, -12, 0);
            table.Select(table.Rider, friend);
            table.Click(trap);
            table.Until(() => table.Uses(trap) > 0, 8, "the trap is disarmed");
            table.Check(table.Used[0] == "Friend:Trap", "by the friend");
        }
        table.Seconds(1);
        table.RiderCannotAct(false);
        table.Seconds(3);
        table.Check(table.Uses(target) == (stays ? 1 : 0), stays ? "it is used once the rider can" : "it is not used any more");
    }
}
