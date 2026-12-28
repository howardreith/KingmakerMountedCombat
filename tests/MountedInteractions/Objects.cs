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

    [Scenario("Without the key it stays shut after one refusal; with the key it opens and the key is spent once", Table.Chest, Table.Door, AlsoOnFoot = true)]
    static void Key(string kind)
    {
        var table = Table.For(ref kind);
        var key = table.NewItem("Key");
        var target = table.Place(kind, 10, 0, kind, lockedBy: body => body.AddComponent<KeyRestriction>().Set("m_Key", new Kingmaker.Blueprints.DirectSerialization.BlueprintReference(key)));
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
        table.Mount.Commands.Run(new Kingmaker.UnitLogic.Commands.UnitDoNothing());
        table.Frames(3);
        table.Click(target);
        table.Seconds(3);
        table.Check(door.GetState() && table.Uses(target) == 1, "the door stays open");
        table.Check(table.Warnings.Count == 1, "the player is told why");
        table.Seconds(5);
        table.Check(table.Idle && door.GetState(), "nothing is left to do");
    }

    [Scenario("A door used while the mount is busy with something else still finds the pair out of its way in the end")]
    static void DoorOntoABusyMount()
    {
        var table = new Table();
        var target = table.Place(Table.Door, 2.5f, 0);
        var leaf = table.Mount.Position;
        table.Mount.Commands.Run(new Kingmaker.UnitLogic.Commands.UnitDoNothing());
        table.Frames(3);
        table.Click(target);
        table.UntilUsed(target);
        table.Check(table.Mount.Position == leaf, "the mount did not move for it");
        Ground.Open = place => (place - leaf).magnitude > 0.7f;
        table.Until(() => (table.Mount.Position - leaf).magnitude > 0.7f, 10, "the mount steps out of its way");
        table.UsedOnce(target);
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
