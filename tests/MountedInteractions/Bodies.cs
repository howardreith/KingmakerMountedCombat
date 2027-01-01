using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using UnityEngine;

// KI08B: another body for the rider or the mount ends the ride. The rider stands on the ground afterwards, once, and takes orders.
static class Bodies
{
    // Where the mod sets a rider down beside the largest of these animals: 3.1 m from its middle.
    private const float Beside = 3.5f;
    private static Table Stage()
    {
        Restart.Install();
        // Drawing, sound and effects of a new model; its bones, its agent and its animator are there already (GameWorld.Body).
        const System.Reflection.BindingFlags own = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
        Harmony12.HarmonyInstance.Create("kmc.tests.bodies").Patch(typeof(Kingmaker.View.UnitEntityView).GetMethod("OnDataAttached", own),
            new Harmony12.HarmonyMethod(typeof(Bodies).GetMethod(nameof(Undrawn), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
        return new Table();
    }
    private static bool Undrawn() => false;
    private static bool OnTheGround(UnitEntityData unit) => Mathf.Abs(unit.Position.y) < 0.05f && Mathf.Abs(unit.View.transform.position.y) < 0.05f;
    private static float Apart(Table table) => new Vector2(table.Rider.Position.x - table.Mount.Position.x, table.Rider.Position.z - table.Mount.Position.z).magnitude;
    private static void Say(Table table, string when) => Runner.Measured(when + ": rider " + table.Rider.Position + ", model at " + table.Rider.View.transform.position.y + ", mount " + table.Mount.Position + ", riding " + table.Riding);

    private static void Obeys(Table table)
    {
        table.Select(table.Rider); table.Walk(-6, 0);
        table.Until(() => new Vector2(table.Rider.Position.x + 6, table.Rider.Position.z).magnitude < 1, 20, "the next order of the player is carried out");
        table.Check(OnTheGround(table.Rider), "on the ground there too: " + table.Rider.Position);
    }

    [Scenario("Getting off, for comparison: beside the mount, on the ground")]
    static void GettingOff()
    {
        var table = Stage();
        table.Seconds(1); var stood = table.Mount.Position;
        table.GetOff(); table.Frames(2); Say(table, "off");
        table.Check(OnTheGround(table.Rider) && Apart(table) < Beside && table.Mount.Position == stood, "on the ground beside the mount: " + table.Rider.Position);
        Obeys(table);
    }

    [Scenario("Another body during a ride: the rider is set down beside the mount, as after getting off, and stays off", "rider", "mount", "rider, on the way", "mount, on the way", "rider, twice", "both")]
    static void AnotherBody(string kind)
    {
        var table = Stage();
        table.Seconds(1);
        if (kind.EndsWith("on the way")) { table.Walk(1, 20); table.Seconds(1); }
        var stood = table.Mount.Position;
        table.LosesSeat();
        if (!kind.StartsWith("mount")) table.World.ChangeBody(table.Rider);
        if (kind.StartsWith("mount") || kind == "both") table.World.ChangeBody(table.Mount);
        Say(table, "changed");
        table.Frames(2); Say(table, "2 frames later");
        table.Check(OnTheGround(table.Rider), "the rider stands on the ground: " + table.Rider.Position + ", the model at " + table.Rider.View.transform.position.y);
        table.Check(!table.Riding && Apart(table) > 0.3f && Apart(table) < Beside, "beside the mount: " + Apart(table));
        table.Check((table.Mount.Position - stood).magnitude < 0.5f, "the mount was not put anywhere: " + stood + " to " + table.Mount.Position);
        if (kind == "rider, twice") { var here = table.Rider.Position; table.World.ChangeBody(table.Rider); table.Frames(3); table.Check((table.Rider.Position - here).magnitude < 0.05f, "a further change moves nobody"); }
        var at = table.Rider.Position;
        table.Seconds(5);
        table.Check(!table.Riding && (table.Rider.Position - at).magnitude < 0.1f, "nothing remounts or moves the rider again");
        table.Check(table.Rider.View.AgentASP.enabled, "the rider walks on their own feet");
        Obeys(table);
    }

    [Scenario("The same in the rider's turn: it costs and grants nothing", "rider", "mount")]
    static void InATurn(string kind)
    {
        var table = Stage();
        var enemy = table.World.Enemy("Enemy", 80, 0);
        table.Fight(table.Rider, table.Mount, enemy);
        table.Until(() => table.Turn != null && table.Turn.Unit == table.Rider, 5, "the rider's turn");
        table.Seconds(1);
        var turn = table.Turn; var round = Game.Instance.TurnBasedCombatController.RoundNumber; var stood = table.Mount.Position;
        var paid = Table.Standard(table.Rider) + table.Rider.CombatState.Cooldown.MoveAction + table.Rider.CombatState.Cooldown.SwiftAction;
        table.LosesSeat();
        table.World.ChangeBody(kind == "rider" ? table.Rider : table.Mount);
        table.Frames(3); Say(table, "3 frames later");
        table.Check(OnTheGround(table.Rider) && !table.Riding && Apart(table) < Beside, "the rider stands on the ground beside the mount: " + table.Rider.Position);
        table.Check(table.Mount.Position == stood, "the mount was not moved");
        table.Check(ReferenceEquals(table.Turn, turn) && Game.Instance.TurnBasedCombatController.RoundNumber == round, "the same turn goes on");
        table.Check(Mathf.Abs(Table.Standard(table.Rider) + table.Rider.CombatState.Cooldown.MoveAction + table.Rider.CombatState.Cooldown.SwiftAction - paid) < 0.01f, "nothing is paid or given back");
        table.Check(Game.Instance.Player.IsInCombat && table.Rider.IsInCombat, "the fight goes on");
    }

    [Scenario("The mount is taken out of the world: the rider stands where it stood")]
    static void MountTakenAway()
    {
        var table = Stage();
        table.Seconds(1); var stood = table.Mount.Position;
        table.LosesSeat();
        table.Mount.IsInGame = false;
        EventBus.RaiseEvent<IUnitHandler>(handler => handler.HandleUnitDestroyed(table.Mount));
        table.Frames(3); Say(table, "gone");
        table.Check(OnTheGround(table.Rider) && (table.Rider.Position - stood).magnitude < Beside, "the rider stands on the ground: " + table.Rider.Position);
        Obeys(table);
    }

    [Scenario("The mount dies under its rider: one fall, on the ground; what the game saves of a rider lying there lets them lie, falls no second time and hurts nobody again",
        "lands hard", "lands hard, saved", "lands hard, immune to being knocked down", "lands on their feet")]
    static void MountDies(string kind)
    {
        var table = Stage();
        table.Rider.Stats.HitPoints.BaseValue = 100;
        table.Rider.Stats.SkillMobility.BaseValue = kind == "lands on their feet" ? 100 : -100;
        var state = table.Rider.Descriptor.State; var prone = state.Prone;
        if (kind.EndsWith("knocked down")) state.AddConditionImmunity(Kingmaker.UnitLogic.UnitCondition.Prone);
        // Empty hands, and the body's collider that follows a unit getting up.
        table.Rider.View.Set("HandsEquipment", new Kingmaker.View.Equipment.UnitViewHandsEquipment(table.Rider, null));
        table.Rider.View.Set("m_CoreCollider", new GameObject("collider of the rider").AddComponent<MeshCollider>());
        table.Seconds(1);
        // The controller of the game that lays units down and lets them stand up again.
        table.Watch = () => Kingmaker.Controllers.Units.UnitProneController.Tick(table.Rider);
        table.MountDies();
        table.Mount.Descriptor.State.Set("LifeState", Kingmaker.UnitLogic.UnitLifeState.Dead);
        EventBus.RaiseEvent<IUnitHandler>(handler => handler.HandleUnitDeath(table.Mount));
        table.Frames(4); Say(table, "the mount is dead");
        var hurt = table.Rider.Damage; var hard = kind != "lands on their feet"; var down = hard && !kind.EndsWith("knocked down");
        table.Check(OnTheGround(table.Rider) && !table.Riding, "the rider is on the ground: " + table.Rider.Position);
        table.Check(hard ? hurt >= 1 && hurt <= 6 : hurt == 0, "hurt by one fall: " + hurt);
        table.Check(prone.Active == down, down ? "the rider lies there" : "the rider stands");
        table.Seconds(1);
        table.Check(prone.Active == down, down ? "and is not made to stand up early" : "and goes on standing");
        if (kind.EndsWith("saved"))
        {
            // All the game keeps of it (UnitState.Prone), written and read by its own library.
            var saved = Newtonsoft.Json.JsonConvert.SerializeObject(prone); Runner.Measured("saved " + saved);
            prone.Active = false; prone.Duration = System.TimeSpan.Zero;
            Newtonsoft.Json.JsonConvert.PopulateObject(saved, prone);
            table.Check(prone.Active && prone.Duration.TotalSeconds > 0.9 && prone.Duration.TotalSeconds < 1.5, "it lies there as saved: " + prone.Duration);
            table.Seconds(1);
            table.Check(prone.Active, "still down after the load");
        }
        if (down) table.Until(() => !prone.Active, 3, "the game lets the rider stand up in its own time");
        table.Seconds(3);
        table.Check(table.Rider.Damage == hurt && !prone.Active, "no second fall");
        table.Check(OnTheGround(table.Rider), "on the ground: " + table.Rider.Position);
        Obeys(table);
    }
}
