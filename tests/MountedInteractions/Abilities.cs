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

    [Scenario("The same in the rider's turn, however early it comes", "Stop at once", "Stop on the way", "Hold on the way")]
    static void StopInATurn(string how)
    {
        var table = new Table();
        var friend = table.Companion("Friend", 24, 0);
        var enemy = table.World.Enemy("Enemy", 40, 40);
        var help = table.Teach("Help", 15);
        table.Fight(table.Rider, table.Mount, friend, enemy);
        table.Cast(help, friend);
        if (how.EndsWith("on the way")) table.Until(() => table.Came(table.Mount) > 1, 3, "the mount walks");
        table.Select(table.Mount);
        table.CheckSelected(table.Mount);
        table.CheckWaits<Kingmaker.UnitLogic.Commands.UnitUseAbility>();
        if (how.StartsWith("Stop")) table.Stop(); else table.Hold();
        table.Frames(3);
        var place = table.Mount.Position;
        table.Seconds(3);
        table.Check(table.Casts(help) == 0 && table.Idle && table.Mount.Position == place, "it is not used, and nothing is left to do");
        table.Check(Table.Standard(table.Rider) == 0, "the use was not paid");
    }

    [Scenario("Stop on the mount in the rider's turn ends what the player ordered and nothing that a scene or the party AI did", "the player", "a scene", "the party AI")]
    static void StopOnTheMount(string whose)
    {
        var table = new Table();
        var friend = table.Companion("Friend", 6, 0);
        var enemy = table.World.Enemy("Enemy", 40, 40);
        var help = table.Teach("Help", 15);
        table.Fight(table.Rider, table.Mount, friend, enemy);
        var order = new Kingmaker.UnitLogic.Commands.UnitUseAbility(help, friend);
        if (whose == "a scene") order.Set("Cutscene", true);
        else if (whose == "the party AI") order.AiAction = UnityEngine.ScriptableObject.CreateInstance<Kingmaker.Controllers.Brain.Blueprints.BlueprintAiCastSpell>();
        else order.CreatedByPlayer = true;
        table.Select(table.Mount);
        table.CheckSelected(table.Mount);
        table.Gives(table.Rider, order);
        var waits = table.CheckWaits<Kingmaker.UnitLogic.Commands.UnitUseAbility>();
        table.Stop();
        if (whose == "the player") table.CheckGone(waits);
        table.Seconds(3);
        table.Check(table.Riding, "the pair stays together");
        table.Check(table.Casts(help) == (whose == "the player" ? 0 : 1), whose == "the player" ? "it is not used" : "it is used");
    }

    [Scenario("An attack or the stick right after it takes the place of an ability out of reach", "attack", "stick", AlsoOnFoot = true)]
    static void RightAfter(string what)
    {
        var table = Table.For(ref what);
        var friend = table.Companion("Friend", 34, 0);
        var help = table.Teach("Help", 15);
        var enemy = what == "attack" ? table.World.Enemy("Enemy", 0, 70) : null;
        if (enemy != null) table.World.Arm(table.Rider);
        table.Cast(help, friend);
        var waits = table.CheckWaits<Kingmaker.UnitLogic.Commands.UnitUseAbility>();
        if (enemy != null) table.Attack(enemy);
        else table.HoldStick(0, 1, 1, () => table.CheckGone(waits));
        table.CheckGone(waits);
        table.Seconds(2);
        table.Check(table.Walker.Position.z > 2 && table.Walker.Position.x < 3, "the newer order is carried out");
        table.Seconds(5);
        table.Check(table.Casts(help) == 0 && table.Walker.Position.x < 6, "the ability is not used, nor walked for");
    }

    [Scenario("An ability that waits behind something else is forgotten for a walk, however near its target is", "mounted", AlsoOnFoot = true)]
    static void Queued(string how)
    {
        var table = Table.For(ref how);
        var friend = table.Companion("Friend", 6, 0);
        var help = table.Teach("Help", 15);
        var busy = table.Occupy(table.Rider, Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Standard);
        table.Cast(help, friend);
        table.Frames(2);
        table.Check(table.Rider.Commands.Queue.Count == 1, "it waits");
        var waits = table.Rider.Commands.Queue.Single();
        table.Walk(0, 30);
        table.Frames(2);
        table.Check(!Table.Orders(table.Rider).Contains(waits), "it waits no longer");
        busy.Over();
        table.Seconds(3);
        table.Check(table.Casts(help) == 0 && table.Walker.Position.z > 5, "the walk is carried out and the ability is not");
    }

    [Scenario("The same while the mount is still walking when the ability is ordered", "stick", AlsoOnFoot = true)]
    static void NotYetDuringAWalk(string how)
    {
        var table = Table.For(ref how);
        var friend = table.Companion("Friend", 0, 9);
        var help = table.Teach("Help", 15);
        table.RiderCannotAct(true);
        table.Walk(0, 20);
        table.Seconds(0.5);
        table.Cast(help, friend);
        var waits = table.CheckWaits<Kingmaker.UnitLogic.Commands.UnitUseAbility>();
        table.HoldStick(1, 0, 0.5, () => table.CheckGone(waits));
        table.Seconds(1);
        table.RiderCannotAct(false);
        table.Seconds(3);
        table.Check(table.Casts(help) == 0, "it is not used any more");
    }

    [Scenario("The stick leaves an ability in reach alone that takes no standard action", "Swift", "Free", AlsoOnFoot = true)]
    static void NotInTheWay(string takes)
    {
        var table = Table.For(ref takes);
        var friend = table.Companion("Friend", 6, 0);
        var help = table.Teach("Help", 15, takes == "Swift" ? Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Swift : Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Free);
        table.RiderCannotAct(true);
        table.Cast(help, friend);
        table.CheckWaits<Kingmaker.UnitLogic.Commands.UnitUseAbility>();
        table.HoldStick(0, 1, 0.3);
        table.RiderCannotAct(false);
        table.Until(() => table.Casts(help) == 1, 3, "it is used once the rider can");
    }

    [Scenario("Hold leaves an ability alone that was in reach until then", "mounted", AlsoOnFoot = true)]
    static void GoesOutOfReach(string how)
    {
        var table = Table.For(ref how);
        var friend = table.Companion("Friend", 12, 0);
        var help = table.Teach("Help", 15);
        table.RiderCannotAct(true);
        table.Cast(help, friend);
        table.Seconds(0.5);
        table.Moves(friend, 24, 0);
        table.Hold();
        table.Seconds(0.2);
        table.RiderCannotAct(false);
        table.Until(() => table.Casts(help) == 1, 10, "the unit follows and uses it");
    }

    [Scenario("In a fight without turns Hold leaves an ability alone that is in reach and waits for its time, and Stop does not", "Hold", "Stop", AlsoOnFoot = true)]
    static void WaitsForItsTime(string how)
    {
        var table = Table.For(ref how);
        var friend = table.Companion("Friend", 6, 0);
        var help = table.Teach("Help", 15);
        table.World.FightInRealTime(table.Rider, table.Mount, friend, table.World.Enemy("Enemy", 0, -16));
        table.Seconds(0.5);
        table.Until(() => table.Rider.CombatState.CanActInCombat, 20, "the rider's initiative has come");
        table.Rider.CombatState.Cooldown.StandardAction = 3;
        table.Cast(help, friend);
        table.Seconds(0.5);
        table.Check(table.Casts(help) == 0 && Table.Orders(table.Rider).Any(), "it waits");
        if (how == "Hold") table.Hold(); else table.Stop();
        table.Seconds(4);
        table.Check(table.Casts(help) == (how == "Hold" ? 1 : 0), how == "Hold" ? "it is used when its time comes" : "it is not used");
    }

    [Scenario("The stick takes the place of an ability in reach that the rider cannot use yet, Hold does not", "stick", "Hold", AlsoOnFoot = true)]
    static void NotYet(string how)
    {
        var table = Table.For(ref how);
        var friend = table.Companion("Friend", 6, 0);
        var help = table.Teach("Help", 15);
        table.RiderCannotAct(true);
        table.Cast(help, friend);
        table.Seconds(0.5);
        table.Check(Table.Orders(table.Rider).Any(), "it waits");
        if (how == "stick") table.HoldStick(0, 1, 0.5); else table.Hold();
        table.Seconds(1);
        table.RiderCannotAct(false);
        table.Seconds(3);
        table.Check(table.Casts(help) == (how == "stick" ? 0 : 1), how == "stick" ? "it is not used any more" : "it is used once the rider can");
    }

    [Scenario("The mount alone is sent elsewhere in the rider's turn: an ability it was carrying the rider to is forgotten, every other is used",
        "on the way", "in reach", "a scene's in reach", "the party AI's in reach")]
    static void MountSentAway(string which)
    {
        var table = new Table();
        var far = which == "on the way";
        var friend = table.Companion("Friend", far ? 24 : 6, 0);
        var enemy = table.World.Enemy("Enemy", 40, 40);
        var help = table.Teach("Help", 15);
        table.Fight(table.Rider, table.Mount, friend, enemy);
        var order = new Kingmaker.UnitLogic.Commands.UnitUseAbility(help, friend);
        if (which.StartsWith("a scene")) order.Set("Cutscene", true);
        else if (which.StartsWith("the party AI")) order.AiAction = UnityEngine.ScriptableObject.CreateInstance<Kingmaker.Controllers.Brain.Blueprints.BlueprintAiCastSpell>();
        else order.CreatedByPlayer = true;
        if (far) table.Cast(help, friend); else table.Gives(table.Rider, order);
        if (far) table.Until(() => table.Came(table.Mount) > 1, 3, "the mount walks");
        table.Select(table.Mount);
        table.CheckSelected(table.Mount);
        table.CheckWaits<Kingmaker.UnitLogic.Commands.UnitUseAbility>();
        table.WalkByMap(2, 4);
        table.Until(() => table.DistanceTo(2, 4) < 0.6f, 6, "the mount goes where it is sent");
        table.Seconds(3);
        table.Check(table.Casts(help) == (far ? 0 : 1), far ? "it is not used" : "it is used once");
        table.Check(table.Idle && table.Riding && table.DistanceTo(2, 4) < 0.7f, "nothing is left to do");
        table.Check(Table.Standard(table.Rider) == (far ? 0 : 6), "only a use is paid");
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
