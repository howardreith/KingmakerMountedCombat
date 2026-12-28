using System.Linq;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.View.MapObjects;
using Kingmaker.View.MapObjects.InteractionRestrictions;
using UnityEngine;

// What the objects themselves decide: locks, keys, traps, doorways and things that act at once.
static class Objects
{
    [Scenario("Something that acts at once does so from any distance and nobody moves for it", Table.Chest, Table.SkillCheck, Table.Button, AlsoOnFoot = true)]
    static void Direct(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 30, 0);
        target.Part.Type = InteractionType.Direct;
        var place = table.Walker.Position;
        table.Click(target);
        table.Frames(1);
        table.Check(table.Uses(target) == 1, "it is used at once");
        table.UsedOnce(target);
        table.Check(table.Walker.Position == place, "nobody moves");
    }

    [Scenario("Something that acts at once does not end a walk", Table.Chest, Table.SkillCheck, Table.Button, AlsoOnFoot = true)]
    static void DirectDuringWalk(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 30, 0);
        target.Part.Type = InteractionType.Direct;
        table.Walk(1, 20);
        table.Seconds(1);
        table.Click(target);
        table.Frames(1);
        table.Check(table.Uses(target) == 1, "it is used at once");
        table.Until(() => table.DistanceTo(1, 20) < 0.6f, 10, "the walk goes on to its end");
        table.UsedOnce(target);
    }

    // Shut until somebody of the party has this key.
    private static System.Action<GameObject> Locked(Kingmaker.Blueprints.Items.BlueprintItem key) =>
        body => body.AddComponent<KeyRestriction>().Set("m_Key", new Kingmaker.Blueprints.DirectSerialization.BlueprintReference(key));

    [Scenario("Without the key it stays shut after one refusal; with the key it opens and the key is spent once", Table.Chest, Table.Door, AlsoOnFoot = true)]
    static void Key(string kind)
    {
        var table = Table.For(ref kind);
        var key = table.NewItem("Key");
        var target = table.Place(kind, 10, 0, kind, lockedBy: Locked(key));
        table.Click(target);
        table.Until(() => table.Refused.Count > 0, 8, "the lock refuses");
        table.Seconds(3);
        table.Check(table.Refused.Count == 1 && table.Uses(target) == 0, "one refusal, no effect");
        table.Check(table.Idle, "nothing is left to do");
        table.WalkAndArrive(1, 0);
        table.Rider.Inventory.Add(key);
        table.Rider.Inventory.Add(key);
        table.Click(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
        table.Check(table.Rider.Inventory.Count(key) == 1, "one of two keys is spent");
    }

    [Scenario("A lock is tried once per order", Table.Chest, Table.Door, AlsoOnFoot = true)]
    static void Lock(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 10, 0, kind, lockedBy: body => { var device = body.AddComponent<DisableDeviceRestriction>(); device.DC = 100; device.Exact = true; });
        table.Click(target);
        table.Until(() => table.Refused.Count > 0, 8, "the lock refuses");
        table.Seconds(5);
        table.Check(table.Refused.Count == 1 && table.Uses(target) == 0, "one attempt, no effect");
        table.Check(table.Rolls.Count(roll => roll == "Rider:SkillThievery") == 1, "one roll, by the rider");
        table.NextOrderWorks();
    }

    [Scenario("A skill check rolls once", Table.SkillCheck, AlsoOnFoot = true)]
    static void OneRoll(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 10, 0);
        table.Click(target);
        table.UntilUsed(target);
        table.Seconds(3);
        table.Check(table.Rolls.Count == 1 && table.Rolls[0] == "Rider:SkillAthletics", "one roll, by the rider");
    }

    // A ford or a fallen trunk: the check itself brings the party to the other bank.
    [Scenario("A crossing takes the whole party over once, and back with the check on the other side", "from afar", "from beside it", "after a walk", AlsoOnFoot = true)]
    static void Crossing(string how)
    {
        var table = Table.For(ref how);
        var friend = table.Companion("Friend", 0, 5);
        var there = table.Place(Table.SkillCheck, 12, 0, "Ford there");
        var back = table.Place(Table.SkillCheck, 48, 0, "Ford back");
        table.LeadsTo(there, 50, 0);
        table.LeadsTo(back, 10, 0);
        if (how == "from beside it") table.WalkAndArrive(11, 0);
        if (how == "after a walk")
        {
            table.Walk(0, 14);
            table.Seconds(1);
        }
        table.Click(there);
        table.Until(() => table.Uses(there) > 0, 8, "the ford is tried");
        table.Seconds(3.5);
        table.Check(table.Uses(there) == 1 && table.Rolls.Count == 1 && table.Rolls[0] == "Rider:SkillAthletics", "one attempt, by the rider");
        table.Check(table.DistanceTo(50, 0) < 5 && friend.Position.x > 40, "the whole party is on the other side");
        table.Check(table.Idle, "nothing is left to do");
        table.Click(back);
        table.Until(() => table.Uses(back) > 0, 8, "the ford is tried from the other side");
        table.Seconds(3.5);
        table.Check(table.Uses(back) == 1 && table.Uses(there) == 1 && table.DistanceTo(10, 0) < 5 && friend.Position.x < 20, "everybody is back, after one attempt");
        table.NextOrderWorks();
    }

    [Scenario("What the use sets off right then does not disturb the pair, and the use counts once", "everybody is put elsewhere", "a scene sends the rider away", "it is gone", AlsoOnFoot = true)]
    static void SetsSomethingOff(string what)
    {
        var table = Table.For(ref what);
        var target = table.Place(Table.SkillCheck, 12, 0);
        table.SetsOff(target,
            what == "everybody is put elsewhere" ? table.PartyGoesTo(40, 0) :
            what == "a scene sends the rider away" ? (System.Action)(() => table.Rider.Commands.Run(new Kingmaker.UnitLogic.Commands.UnitMoveTo(new UnityEngine.Vector3(20, 0, 8), 0.3f).Set("Cutscene", true))) :
            () => target.Body.SetActive(false), what != "it is gone");
        table.Click(target);
        table.Until(() => table.Uses(target) > 0, 8, "it is used");
        // Long enough for the scene's errand and for the mount to follow.
        table.Seconds(15);
        table.Check(table.Uses(target) == 1 && table.Rolls.Count == 1, "one use, one roll");
        table.Check(table.Idle, "nothing is left to do");
        if (what == "a scene sends the rider away") table.Check((table.Rider.Position - new UnityEngine.Vector3(20, table.Rider.Position.y, 8)).magnitude < 4, "the scene's order was carried out");
        if (what == "everybody is put elsewhere") table.Check(table.Rider.Position.x > 35 && table.Mount.Position.x > 35, "the pair is where it was put");
        table.NextOrderWorks();
    }

    [Scenario("A trap is disarmed from outside the ground that sets it off", "mounted", AlsoOnFoot = true)]
    static void TrapGround(string kind)
    {
        var table = Table.For(ref kind);
        var trap = table.Place(Table.Trap, 14, 0);
        table.Click(trap);
        var closest = float.MaxValue;
        table.Check(trap.Effects() == 0, "the trap is set");
        table.Watch = () => { if (table.Uses(trap) == 0 || closest == float.MaxValue || trap.Effects() == 1 && !table.Idle) closest = System.Math.Min(closest, table.Distance(trap)); };
        table.UntilUsed(trap);
        table.UsedOnce(trap);
        table.Check(closest >= Table.TrapReach + table.Walker.View.Corpulence * 0.9f, "the whole body stayed outside until then");
        table.Check(table.Rolls.Count == 1 && table.Rolls[0] == "Rider:SkillThievery", "one roll, by the rider");
    }

    [Scenario("A trapped object is disarmed by the first order and used by the second", Table.Chest, Table.Door, AlsoOnFoot = true)]
    static void Trapped(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 10, 0);
        var trap = table.TrapOn(target);
        table.Walk(1, 30);
        table.Seconds(1);
        table.Check(trap.TrapActive, "the trap is set");
        table.Click(target);
        table.Until(() => !trap.TrapActive, 10, "the trap is disarmed");
        table.Seconds(2);
        table.Check(table.Uses(target) == 0, "the object itself is not used yet");
        table.Check(table.Idle, "nothing is left to do");
        table.Click(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
    }

    [Scenario("A door opens with one order and closes with the next", "mounted", AlsoOnFoot = true)]
    static void DoorOpensAndCloses(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(Table.Door, 10, 0);
        var door = (StandardDoor)target.Part;
        table.Click(target);
        table.UntilUsed(target);
        table.Seconds(2);
        table.Check(door.GetState(), "the door is open");
        table.WalkAndArrive(1, 5);
        table.Click(target);
        table.Until(() => table.Uses(target) == 2, 8, "it is used again");
        table.Seconds(2);
        table.Check(!door.GetState() && table.Uses(target) == 2, "the door is shut, once");
    }

    [Scenario("A door that opens onto the pair: the mount steps out of its way, or obeys the player who is quicker", "left alone", "sent away", "sent away while it steps aside", "sent to another door while it steps aside", "told to use a chest beside it")]
    static void DoorOntoThePair(string kind)
    {
        var table = new Table();
        var target = table.Place(Table.Door, 10, 0);
        table.Click(target);
        table.UntilUsed(target);
        var leaf = table.Mount.Position;
        Ground.Open = place => (place - leaf).magnitude > 0.7f;
        if (kind.EndsWith("while it steps aside")) table.Until(() => (table.Mount.Position - leaf).magnitude > 0.2f, 4, "the mount steps aside");
        if (kind.StartsWith("sent away")) table.WalkAndArrive(1, 8);
        else if (kind == "left alone") table.Seconds(4);
        else
        {
            var other = kind.StartsWith("sent") ? table.Place(Table.Door, 1, 8, "Other") : table.Place(Table.Chest, leaf.x, 0.7f, "Other");
            table.Click(other);
            if (other.Part is StandardDoor)
            {
                var away = table.Distance(other);
                table.Seconds(0.7);
                table.Check(table.Distance(other) < away - 1.5f, "the pair turns to the other door at once");
            }
            table.UntilUsed(other);
            table.UsedOnce(other);
        }
        for (var side = 0; side < 8; side++)
            table.Check(Ground.Open(table.Mount.Position + UnityEngine.Quaternion.AngleAxis(side * 45, UnityEngine.Vector3.up) * UnityEngine.Vector3.forward * table.Mount.View.Corpulence), "the whole mount left the place the door takes");
        table.UsedOnce(target);
        if (kind.StartsWith("sent away")) table.Check(table.DistanceTo(1, 8) < 0.6f, "the pair is where the player sent it");
        table.NextOrderWorks();
    }

    [Scenario("The pair does not shut a door on itself: it is refused in the doorway and done from beside it")]
    static void Doorway()
    {
        var table = new Table();
        var target = table.Place(Table.Door, 10, 0);
        var door = (StandardDoor)target.Part;
        table.Doorway(door, 2, 0.4f);
        target.Part.ProximityRadius = 3;
        table.Click(target);
        table.UntilUsed(target);
        table.WalkAndArrive(10, 0);
        table.Click(target);
        table.Seconds(3);
        table.Check(door.GetState(), "the door stays open");
        table.Check(table.Idle, "nothing is left to do");
        table.Check(table.Warnings.Count == 1, "the player is told why");
        table.WalkAndArrive(15, 0);
        table.Click(target);
        table.Until(() => !door.GetState(), 8, "the door shuts");
        table.Seconds(2);
        table.Check(table.Uses(target) == 2, "once");
    }

    [Scenario("Nor does it while the mount is busy with something else")]
    static void DoorwayWhileTheMountIsBusy()
    {
        var table = new Table();
        var target = table.Place(Table.Door, 10, 0);
        var door = (StandardDoor)target.Part;
        table.Doorway(door, 2, 0.4f);
        table.Click(target);
        table.UntilUsed(target);
        table.WalkAndArrive(10, 0);
        var busy = table.Occupy();
        table.Click(target);
        table.Seconds(3);
        table.Check(door.GetState() && table.Uses(target) == 1, "the door stays open");
        table.Check(table.Warnings.Count == 1, "the player is told why");
        table.Check(!busy.IsFinished, "the mount is still busy");
        busy.Over();
        table.Seconds(2);
        table.Check(table.Idle && door.GetState(), "nothing is left to do");
    }

    [Scenario("A door used while the mount is busy with something else still finds the pair out of its way in the end", "at once", "after a chest", "after a door that is locked", "after something else again", "after a far chest given up for a near one")]
    static void DoorOntoABusyMount(string then)
    {
        var table = new Table();
        var target = table.Place(Table.Door, 2.5f, 0);
        var leaf = table.Mount.Position;
        var busy = table.Occupy();
        table.Click(target);
        table.UntilUsed(target);
        table.Seconds(1);
        table.Check(table.Mount.Position == leaf && !busy.IsFinished, "the mount is still busy and did not move for it");
        Ground.Open = place => (place - leaf).magnitude > 0.7f;
        if (then == "after a door that is locked")
        {
            var locked = table.Place(Table.Door, 0, 1.5f, "Locked", lockedBy: Locked(table.NewItem("Key")));
            table.Click(locked);
            table.Until(() => table.Refused.Count > 0, 4, "the other door stays shut");
        }
        if (then.StartsWith("after a far chest"))
        {
            table.Click(table.Place(Table.Chest, 0, 30, "Far chest"));
            table.Seconds(0.5);
            table.Click(table.Place(Table.Chest, 0, 1.5f, "Chest beside"));
        }
        busy.Over();
        if (then == "after a chest") table.Click(table.Place(Table.Chest, 0, 1.5f, "Chest beside"));
        if (then == "after something else again")
        {
            table.Until(() => busy.IsFinished, 1, "the mount is free");
            busy = table.Occupy();
            table.Seconds(2);
            table.Check(table.Mount.Position == leaf, "it does the other thing first");
            busy.Over();
        }
        table.Until(() => (table.Mount.Position - leaf).magnitude > 0.7f, 10, "the mount steps out of its way");
        table.UsedOnce(target);
        table.Check(!then.Contains("chest") || table.Used.Contains("Rider:Chest beside"), "the chest was used too");
    }

    [Scenario("A fault in the middle of the use neither leaves the pair in the door's way nor blocks it for good", "the use throws", "the order is lost with it")]
    static void DoorThatFails(string how)
    {
        var table = new Table();
        var target = table.Place(Table.Door, 2.5f, 0);
        var door = (StandardDoor)target.Part;
        var leaf = table.Mount.Position;
        table.FailsDuringUse(target, how != "the use throws");
        table.Click(target);
        table.Until(() => door.GetState(), 4, "the door moves");
        Ground.Open = place => (place - leaf).magnitude > 0.7f;
        table.Until(() => (table.Mount.Position - leaf).magnitude > 0.7f, 6, "the mount steps out of its way");
        // The game itself gives an order nine seconds that threw in its middle.
        table.Seconds(how == "the use throws" ? 11 : 3);
        table.CheckFault();
        table.Check(table.Idle && table.Riding, "nothing is left to do");
        table.NextOrderWorks();
    }

    [Scenario("After a use that throws the next order is carried out at once", "mounted", AlsoOnFoot = true)]
    static void NextOrderAfterAFault(string how)
    {
        var table = Table.For(ref how);
        var target = table.Place(Table.Door, 2.5f, 0);
        var chest = table.Place(Table.Chest, -10, 0);
        var door = (StandardDoor)target.Part;
        table.FailsDuringUse(target, false);
        table.Click(target);
        table.Until(() => door.GetState(), 4, "the door moves");
        table.Seconds(0.5);
        table.CheckFault();
        table.Click(chest);
        table.Until(() => table.Uses(chest) == 1, 6, "the chest is used long before the game gives the old order up");
        table.Seconds(1);
        table.Check(table.Idle, "nothing is left to do");
    }

    [Scenario("The mount is done with a use that throws, while the game still keeps the order", Table.Door, Table.Chest, Table.SkillCheck)]
    static void MountIsDoneWithAFault(string kind)
    {
        var table = new Table();
        var target = table.Place(kind, 2.5f, 0);
        table.FailsDuringUse(target, false);
        table.Click(target);
        var waits = table.CheckWaits<Kingmaker.UnitLogic.Commands.UnitInteractWithObject>();
        table.Until(() => ErrorLog.Errors.Count > 0, 4, "the use throws");
        table.Frames(2);
        table.CheckFault();
        table.Check(Table.Orders(table.Rider).Contains(waits()) && waits().IsStarted, "the game keeps the order");
        table.Check(ErrorLog.Lines.Exists(line => line.Contains("carried approach terminal") && line.Contains("the use threw")), "the walk to it is written off");
    }

    [Scenario("An order that somebody takes out of the rider's hands leaves nothing behind", Table.Door, Table.Chest, Table.SkillCheck)]
    static void LostOrder(string kind)
    {
        var table = new Table();
        var target = table.Place(kind, 2.5f, 0);
        table.RiderCannotAct(true);
        table.Click(target);
        var waits = table.CheckWaits<Kingmaker.UnitLogic.Commands.UnitInteractWithObject>();
        table.Seconds(0.3);
        Table.Loses(table.Rider);
        table.Frames(2);
        table.RiderCannotAct(false);
        table.Seconds(2);
        table.Check(!waits().IsFinished && table.Uses(target) == 0 && table.Idle, "the order never ended and was not carried out");
        table.Check(ErrorLog.Lines.Exists(line => line.Contains("interaction terminal") && line.Contains("outcome=dropped")), "the log tells what became of it");
        table.NextOrderWorks();
    }

    [Scenario("A stick that the mount cannot follow yet does not make the pair forget the door it used")]
    static void DoorAndARefusedStick()
    {
        var table = new Table();
        var target = table.Place(Table.Door, 2.5f, 0);
        var leaf = table.Mount.Position;
        var busy = table.Occupy(table.Mount, Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Standard);
        table.Click(target);
        table.UntilUsed(target);
        Ground.Open = place => (place - leaf).magnitude > 0.7f;
        table.HoldStick(0, 1, 0.3);
        table.Check(table.Mount.Position == leaf, "the mount has not moved");
        busy.Over();
        table.Until(() => (table.Mount.Position - leaf).magnitude > 0.7f, 6, "the mount steps out of the door's way");
        table.Until(() => table.Idle && table.Riding, 4, "and stands");
    }

    [Scenario("The pair settles nowhere for a door that is gone, or once the mount has left", "the door is gone", "the mount has left", "a friend shut it")]
    static void DoorNoLongerInTheWay(string why)
    {
        var table = new Table();
        var target = table.Place(Table.Door, 2.5f, 0);
        var leaf = table.Mount.Position;
        var busy = table.Occupy();
        table.Click(target);
        table.UntilUsed(target);
        if (why == "the door is gone") UnityEngine.Object.DestroyImmediate(target.Body);
        else if (why == "a friend shut it")
        {
            table.Seconds(1);
            ((StandardDoor)target.Part).Interact(table.Companion("Friend", 3, 1));
            table.Check(!((StandardDoor)target.Part).GetState(), "the friend has shut it");
        }
        else
        {
            busy.Over();
            table.Send(table.Mount, 6, 4);
            table.Until(() => (table.Mount.Position - leaf).magnitude > 6, 5, "the mount is elsewhere");
            table.Until(() => table.Idle, 5, "and stands");
        }
        var place = table.Mount.Position;
        Ground.Open = spot => (spot - place).magnitude > 0.7f;
        busy.Over();
        table.Seconds(3);
        table.Check(table.Mount.Position == place && table.Idle && table.Riding, "the pair stays where it is");
        if (why != "a friend shut it") return;
        // Far longer than the pair waits for the door it used; the same door opens again later, and nobody acts on the old use.
        table.Seconds(12);
        ((StandardDoor)target.Part).Interact(table.Companion("Other friend", 3, -1));
        table.Check(((StandardDoor)target.Part).GetState(), "it is open again");
        table.Seconds(4);
        table.Check(table.Mount.Position == place && table.Idle && table.Riding, "nor does it move much later");
    }

    [Scenario("Without a reach of its own an object is used from four metres", Table.Chest, Table.Door, Table.SkillCheck, Table.Button, AlsoOnFoot = true)]
    static void NoReachOfItsOwn(string kind)
    {
        var table = Table.For(ref kind);
        var target = table.Place(kind, 17, 0);
        target.Part.ProximityRadius = 0;
        table.Click(target);
        table.UntilUsed(target);
        table.Check(table.Distance(target) > 3 && table.Distance(target) < 4.3f, "used from about four metres, not " + table.Distance(target));
        table.UsedOnce(target);
    }
}
