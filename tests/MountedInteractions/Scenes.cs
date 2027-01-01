using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.AreaLogic.Cutscenes;
using Kingmaker.AreaLogic.Cutscenes.Commands;
using Kingmaker.Controllers;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using UnityEngine;

// KI08A: a scene and a pair that is in a fight, or that is put somewhere else.
static class Scenes
{
    private static Table table;

    private sealed class Who : UnitEvaluator { public UnitEntityData Unit; public override UnitEntityData GetValue() => Unit; public override string GetCaption() => "who"; }
    private sealed class Where : PositionEvaluator { public Vector3 Place; public override Vector3 GetValue() => Place; public override string GetCaption() => "where"; }

    // The game's own scripted walk, run as a cutscene's track runs it: start, time and end in every frame.
    private sealed class Walk
    {
        private readonly CommandMoveUnit command = ScriptableObject.CreateInstance<CommandMoveUnit>();
        private readonly CutscenePlayerData player = (CutscenePlayerData)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(CutscenePlayerData));
        private double time;
        public bool Over;
        public double Time => time;
        public Walk(UnitEntityData unit, Vector3 to)
        {
            var who = ScriptableObject.CreateInstance<Who>(); who.Unit = unit;
            var where = ScriptableObject.CreateInstance<Where>(); where.Place = to;
            command.Unit = who; command.Target = where;
            player.Set("m_CommandData", new Dictionary<CommandBase, object>());
            player.Parameters = new CutsceneParametersContext();
            using (player.Parameters.Data) command.Run(player);
        }
        public void Tick()
        {
            if (Over) return;
            time += GameWorld.FrameSeconds;
            command.SetTime(time, player);
            if (!command.IsFinished(player)) return;
            command.Stop(player);
            Over = true;
        }
    }

    // The game's own action that puts one unit somewhere, as a dialogue or a scene runs it.
    static void Put(UnitEntityData unit, float x, float z)
    {
        var action = ScriptableObject.CreateInstance<Kingmaker.Designers.EventConditionActionSystem.Actions.TranslocateUnit>();
        var who = ScriptableObject.CreateInstance<Who>(); who.Unit = unit;
        var where = ScriptableObject.CreateInstance<Where>(); where.Place = new Vector3(x, 0, z);
        action.Unit = who; action.translocatePositionEvaluator = where;
        action.RunAction();
    }

    static void Scene()
    {
        var mode = table.World.Get("mode");
        Restart.SceneStarts(table, ((IController[])mode.Get("m_Controllers")).Where(one => !(one is Kingmaker.Controllers.Clicks.PointerController)).ToArray());
        table.Frames(5);
    }

    // How often the rider was somewhere else in the next frame, a metre or more away.
    private sealed class Steps
    {
        public int Jumps;
        private Vector3 last = table.Rider.Position;
        public void Look()
        {
            var now = table.Rider.Position;
            if ((now - last).magnitude > 1) { Jumps++; Runner.Measured("the rider jumps from " + last + " to " + now); }
            last = now;
        }
        public void Look(double seconds) { for (var frame = 0; frame < seconds / GameWorld.FrameSeconds; frame++) { table.Frames(1); Look(); } }
    }

    static void Say(string when) => Runner.Measured(when + ": rider " + table.Rider.Position + ", mount " + table.Mount.Position + ", riding " + table.Riding);
    static int Said(string part) => ErrorLog.Lines.Count(line => line.Contains(part));
    static bool Near(UnitEntityData unit, float x, float z, float within = 0.5f) => new Vector2(unit.Position.x - x, unit.Position.z - z).magnitude < within;
    static void StandsOnTheGround() => table.Check(Mathf.Abs(table.Rider.Position.y) < 0.05f && table.Rider.View.AgentASP.enabled, "the rider stands on the ground: " + table.Rider.Position);

    // The next order of the player, given as always.
    static void Obeys()
    {
        table.Select(table.Rider); table.Walk(-6, 0);
        table.Until(() => Near(table.Rider, -6, 0, 1), 20, "the next order of the player is carried out");
    }

    static UnitEntityData[] Everybody(bool turns)
    {
        // As in the game, turns are on or off before any scene.
        Game.Instance.TurnBasedCombatController.Set("m_Enabled", turns);
        var friend = table.Companion("Friend", -4, 4);
        var enemy = table.World.Enemy("Enemy", 80, 0);
        foreach (var unit in new[] { table.Rider, table.Mount, friend, enemy })
            unit.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
        return new[] { table.Rider, table.Mount, friend, enemy };
    }

    static void Fight(UnitEntityData[] everybody, bool turns)
    {
        // Whoever knows of an enemy is in combat with it.
        foreach (var unit in everybody.Take(3)) Restart.Knows(unit, everybody[3]);
        if (turns) { table.Fight(everybody); return; }
        table.World.FightInRealTime(everybody);
        table.Seconds(1);
    }

    [Scenario("In a fight something orders the seated rider to walk away: the order ends by the game's own limit, moves nobody else, and the rider is put back into the saddle once",
        "a scene, real time", "a scene, turns", "no scene, real time", "no scene, turns", AlsoOnFoot = true)]
    static void SentAwayInAFight(string kind)
    {
        Restart.Install();
        table = Table.For(ref kind);
        var turns = kind.EndsWith("turns"); var riding = table.Riding;
        var everybody = Everybody(turns);
        Fight(everybody, turns);
        var stood = everybody.Skip(1).Select(unit => unit.Position).ToArray(); var from = table.Rider.Position;
        if (kind.StartsWith("a scene")) Scene();
        var steps = new Steps();
        var walk = new Walk(table.Rider, new Vector3(from.x, 0, from.z + 8));
        while (!walk.Over && walk.Time < 30) { table.Frames(1); walk.Tick(); steps.Look(); }
        Say("the order is over after " + walk.Time + " s");
        table.Check(walk.Over && walk.Time < 20.5, "the order ends within the game's 20 seconds: " + walk.Time);
        steps.Look(3);
        if (kind.StartsWith("a scene")) { Restart.SceneEnds(table); steps.Look(3); }
        Say("later");
        for (var i = 0; i < stood.Length; i++) table.Check((everybody[i + 1].Position - stood[i]).magnitude < 0.1f, everybody[i + 1].UniqueId + " was not moved: " + everybody[i + 1].Position);
        table.Check(Game.Instance.Player.IsInCombat && table.Rider.IsInCombat, "the fight goes on");
        if (riding) table.Check(table.Riding && steps.Jumps == 2, "put there by the game once, back in the saddle once: " + steps.Jumps);
        else table.Check(Near(table.Rider, from.x, from.z + 8) && steps.Jumps == 0, "on foot the rider walks there");
        table.Check(table.Rider.Commands.Raw.All(one => one == null || one.IsFinished), "no order is left over");
        if (!turns) Obeys();
    }

    [Scenario("Outside a fight a scene orders the seated rider to walk away: the rider gets off, walks there, and the mount follows once the scene is over")]
    static void SentAwayInPeace()
    {
        Restart.Install();
        table = new Table();
        table.Seconds(1); Scene();
        var steps = new Steps();
        var walk = new Walk(table.Rider, new Vector3(1, 0, 8));
        while (!walk.Over && walk.Time < 30) { table.Frames(1); walk.Tick(); steps.Look(); }
        Say("the order is over after " + walk.Time + " s");
        table.Check(walk.Over && walk.Time < 5 && Near(table.Rider, 1, 8) && Near(table.Mount, 1, 0), "the rider walks there alone");
        StandsOnTheGround();
        Restart.SceneEnds(table);
        table.Until(() => table.Riding, 15, "the pair rides again");
        table.Check(Near(table.Mount, 1, 8, 2.5f), "the mount came to its rider: " + table.Mount.Position);
        Obeys();
    }

    [Scenario("Outside a fight a scene puts the rider somewhere: there the rider stands during the scene, then the mount walks up, or nobody is moved when it is too far",
        "2 m", "8 m", "40 m", "8 m, then 12 m", "8 m, later 12 m")]
    static void RiderPutElsewhere(string kind)
    {
        Restart.Install();
        table = Table.For(ref kind);
        table.Seconds(1); Scene();
        var at = kind.StartsWith("2 m") ? 2 : kind.StartsWith("40") ? 40 : 8;
        Put(table.Rider, 1, at);
        if (kind.EndsWith("then 12 m")) Put(table.Rider, 1, at = 12);
        table.Frames(3);
        if (kind.EndsWith("later 12 m")) { table.Seconds(3); table.Check(Near(table.Rider, 1, 8, 0.1f), "it stays there meanwhile"); Put(table.Rider, 1, at = 12); }
        table.Seconds(3); Say("in the scene");
        table.Check(Near(table.Rider, 1, at, 0.1f) && Near(table.Mount, 1, 0, 0.1f), "the scene's place stands, the mount waits");
        StandsOnTheGround();
        var steps = new Steps();
        Restart.SceneEnds(table);
        steps.Look(12); Say("12 s later");
        if (at == 40)
        {
            table.Check(!table.Riding && Near(table.Rider, 1, 40, 0.1f) && Near(table.Mount, 1, 0, 0.1f), "too far apart: nobody is moved");
            StandsOnTheGround();
        }
        else table.Check(table.Riding && Near(table.Mount, 1, at, 2.5f), "the mount came to its rider and carries it");
        Runner.Measured("jumps " + steps.Jumps);
        table.Check(steps.Jumps <= 1, "at most the one step up into the saddle");
        Obeys();
    }

    [Scenario("Outside a fight a scene puts the whole pair somewhere: both are there, and the pair rides on after it", "rider first", "mount first", "mount alone")]
    static void PairPutElsewhere(string kind)
    {
        Restart.Install();
        table = Table.For(ref kind);
        table.Seconds(1); Scene();
        if (kind == "rider first") Put(table.Rider, 1, 8);
        Put(table.Mount, 1, 8);
        if (kind == "mount first") Put(table.Rider, 0, 8);
        table.Seconds(3); Say("in the scene");
        table.Check(Near(table.Mount, 1, 8, 0.1f) && Near(table.Rider, kind == "mount first" ? 0 : 1, 8), "both are where the scene wants them");
        table.Check(table.Riding == (kind == "mount alone"), "a rider the scene did not touch stays in the saddle");
        Restart.SceneEnds(table);
        table.Until(() => table.Riding, 12, "the pair rides again");
        table.Check(Near(table.Mount, 1, 8, 0.1f), "the mount did not have to move");
        Obeys();
    }

    [Scenario("In a fight a scene puts the rider somewhere: the rider is back in the saddle at once, once", "real time", "turns")]
    static void RiderPutElsewhereInAFight(string kind)
    {
        Restart.Install();
        table = Table.For(ref kind);
        var everybody = Everybody(kind == "turns");
        Fight(everybody, kind == "turns");
        Scene();
        var steps = new Steps();
        Put(table.Rider, 1, 8); steps.Look(); steps.Look(3);
        Restart.SceneEnds(table); steps.Look(3); Say("later");
        table.Check(table.Riding && steps.Jumps == 2 && Near(table.Mount, 1, 0, 0.1f), "there and back, once: " + steps.Jumps);
        table.Check(Said("handed to native scene staging") == 0 && Game.Instance.Player.IsInCombat, "the pair stays in the fight");
    }

    [Scenario("After the scene the mount cannot come: a bounded number of walks, then both stay where they are, on foot", "a wall", "a wall that opens")]
    static void NoWayBack(string kind)
    {
        Restart.Install();
        table = Table.For(ref kind);
        table.Seconds(1); Scene();
        Put(table.Rider, 9, 0); table.Seconds(1);
        table.Wall(5);
        Restart.SceneEnds(table);
        if (kind == "a wall") table.Seconds(90); else table.Until(() => Said("regroups natively") == 1, 5, "the mount sets out");
        Say("later");
        if (kind == "a wall")
        {
            table.Check(Said("regroups natively") == 2, "two walks at the most: " + Said("regroups natively"));
            table.Check(!table.Riding && Near(table.Rider, 9, 0, 0.1f) && table.Mount.Position.x < 5.1f, "nobody is put through the wall");
            StandsOnTheGround();
            table.NoWall(); table.Seconds(30);
            table.Check(!table.Riding, "nothing is remounted by surprise much later");
        }
        else
        {
            // The first walk ends at the wall, and by then there is a way.
            table.NoWall();
            table.Until(() => table.Riding, 60, "the second walk brings the mount");
        }
        Obeys();
    }

    // A scene in the background that keeps the rider to itself while the player plays on.
    static CutscenePlayerView Owner()
    {
        var view = UnityStandIn.AddAsleep<CutscenePlayerView>(new GameObject("background scene"));
        view.Cutscene = ScriptableObject.CreateInstance<Cutscene>();
        var data = (CutscenePlayerData)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(CutscenePlayerData));
        view.Set("m_Data", data);
        CutsceneControlledUnit.MarkUnit(table.Rider, view);
        return view;
    }

    [Scenario("A scene in the background keeps the rider for itself: the pair waits a minute and no longer", "20 s", "for good")]
    static void KeptByAScene(string kind)
    {
        Restart.Install();
        table = Table.For(ref kind);
        table.Seconds(1); Scene();
        Put(table.Rider, 1, 4); table.Seconds(1);
        var owner = Owner();
        Restart.SceneEnds(table);
        table.Seconds(kind == "20 s" ? 20 : 90); Say("later");
        table.Check(!table.Riding && Near(table.Rider, 1, 4, 0.1f) && Near(table.Mount, 1, 0, 0.1f), "nobody is moved while the scene has the rider");
        CutsceneControlledUnit.ReleaseUnit(table.Rider, owner);
        if (kind == "20 s") table.Until(() => table.Riding, 15, "released in time: the pair rides again");
        else { table.Seconds(20); table.Check(!table.Riding, "released too late: the rider stays on foot"); StandsOnTheGround(); }
        Obeys();
    }

    [Scenario("A fight begins before the mount has reached its rider: both fight on foot, nobody gets a turn for it, and the pair rides again afterwards", "real time", "turns")]
    static void FightBeforeTheyMeet(string kind)
    {
        Restart.Install();
        table = Table.For(ref kind);
        var turns = kind == "turns";
        var everybody = Everybody(turns);
        table.Seconds(1); Scene();
        Put(table.Rider, 1, 12); table.Seconds(1);
        Restart.SceneEnds(table);
        table.Until(() => Said("regroups natively") == 1, 5, "the mount sets out");
        table.Seconds(0.5);
        Fight(everybody, turns);
        table.Seconds(5); Say("in the fight");
        table.Check(!table.Riding && Near(table.Rider, 1, 12, 0.1f), "the rider fights on foot, unmoved");
        StandsOnTheGround();
        if (turns) table.Check(table.Turn != null && table.Turn.Unit == table.Rider && Game.Instance.TurnBasedCombatController.RoundNumber <= 1, "it is the rider's first turn still");
        // The enemy is gone and forgotten.
        foreach (var unit in everybody.Take(3)) { unit.Memory.Remove(everybody[3]); everybody[3].Memory.Remove(unit); }
        foreach (var unit in everybody) unit.LeaveCombat();
        Game.Instance.Player.UpdateIsInCombat();
        Kingmaker.PubSubSystem.EventBus.RaiseEvent<Kingmaker.PubSubSystem.IPartyCombatHandler>(handler => handler.HandlePartyCombatStateChanged(false));
        table.Until(() => table.Riding, 30, "after the fight the pair rides again");
        Obeys();
    }
}
