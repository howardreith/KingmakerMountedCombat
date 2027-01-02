using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using UnityEngine;

// Attacks of opportunity for leaving reach, in the game's own engagement tick: who left, who turned, who pays.
static class Leaving
{
    internal sealed class Reactions : IGlobalSubscriber, IAttackOfOpportunityHandler, IGlobalRulebookHandler<Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon>
    {
        public readonly List<string> All = new List<string>();
        public void HandleAttackOfOpportunity(UnitEntityData attacker, UnitEntityData target) { All.Add(attacker.UniqueId + ">" + target.UniqueId); if (Shown) Runner.Measured("reaction " + All.Last()); }
        // Shown from the moment that counts, not while the units are placed; of the many cases of one sweep only the sum.
        public bool Shown, Sweep;
        public void Begin() { All.Clear(); Shown = !Sweep; told = ErrorLog.Lines.Count; }
        public void OnEventAboutToTrigger(Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon rule) { }
        public void OnEventDidTrigger(Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon rule)
        {
            if (Shown && rule.IsAttackOfOpportunity && rule.AttackRoll != null) Runner.Measured("its attack, " + rule.Initiator.UniqueId + " on " + rule.Target.UniqueId + ": " + (rule.AttackRoll.IsHit ? "hit" : "miss"));
        }
        public int Of(UnitEntityData by, UnitEntityData on = null) => All.Count(one => one.StartsWith(by.UniqueId + ">") && (on == null || one.EndsWith(">" + on.UniqueId)));
    }
    private sealed class Steps : Kingmaker.Controllers.IController
    {
        public static readonly Dictionary<UnitEntityData, Vector3> Due = new Dictionary<UnitEntityData, Vector3>();
        public void Activate() { }
        public void Deactivate() { }
        public void Tick()
        {
            foreach (var one in Due) one.Key.Position = one.Key.View.transform.position = one.Key.Position + one.Value;
            Due.Clear();
        }
    }
    // What happened in the one update in which somebody lost somebody from reach, worked out here from where both stood before and after it.
    // Turn and step happen in the same moment. Whichever of them is taken first: did the foe's own step cross the edge?
    private sealed class Edge
    {
        private readonly UnitEntityData by, on;
        private Vector3 seat, at;
        private bool engaged;
        public int Lost, Crossed;
        public bool Shown = true;
        public Edge(UnitEntityData by, UnitEntityData on) { this.by = by; this.on = on; Look(); Lost = Crossed = 0; }
        public void Look()
        {
            var now = by.CombatState.IsEngage(on);
            if (engaged && !now)
            {
                var reach = Reach(by, on);
                Func<Vector3, Vector3, float> far = Kingmaker.Utility.GeometryUtils.MechanicsDistance;
                bool turnFirst = far(by.Position, at) < reach && far(by.Position, on.Position) >= reach, stepFirst = far(seat, at) < reach && far(seat, on.Position) >= reach;
                Lost++; if (turnFirst || stepFirst) Crossed++;
                if (Shown) Runner.Measured(by.UniqueId + " loses " + on.UniqueId + " from its reach of " + reach.ToString("F3") + " m: from " + Told(seat) + " to " + Told(by.Position) + ", the foe from " + Told(at) + " to " + Told(on.Position) +
                    "; apart before " + far(seat, at).ToString("F3") + ", after the turn alone " + far(by.Position, at).ToString("F3") + ", after the step alone " + far(seat, on.Position).ToString("F3") + ", after both " + far(by.Position, on.Position).ToString("F3") +
                    "; its own step crossed the edge: " + (turnFirst || stepFirst ? "yes" : "no") + "; the game's own movement: " + (on.HasMotionThisTick ? "moved" : "stood") + (on.Commands.Raw.Any(one => one is Kingmaker.UnitLogic.Commands.UnitMoveTo) ? ", under an order to walk" : ""));
            }
            engaged = now; seat = by.Position; at = on.Position;
        }
        private static string Told(Vector3 place) => "(" + place.x.ToString("F3") + ", " + place.z.ToString("F3") + ")";
    }
    private static Edge[] Watching(params Edge[] edges) { table.Watch = () => { foreach (var edge in edges) edge.Look(); }; return edges; }
    // What the mod wrote down about an attack it did not allow, since the moment that counts.
    private static int told;
    private static string[] Refusals()
    {
        var all = ErrorLog.Lines.Skip(told).Where(line => line.Contains("No attack of opportunity for leaving reach")).Select(line => line.Substring(line.IndexOf("No attack"))).ToArray();
        return all;
    }
    private static void ShowRefusals() { var all = Refusals(); foreach (var line in all.Distinct()) Runner.Measured("the mod's log: " + line); if (all.Length == 0) Runner.Measured("the mod's log: no attack was refused"); }
    private static bool Refused(UnitEntityData by, UnitEntityData on) => Refusals().Any(line => line.Contains("attacker=" + by.UniqueId + " ") && line.Contains("target=" + on.UniqueId + " ") && line.Contains("only the attacker's seat turned away") && !line.Contains("reactions left=0"));

    // Combat Reflexes, made of the same parts as the shipped feat, with the same values (docs/evidence/known-issues-2/combat-reflexes-contract.txt): Dexterity's
    // bonus is added to the unit's own number of reactions a round, again when Dexterity changes, and it may react before its first turn.
    internal static void Reflexes(UnitEntityData unit)
    {
        var feat = table.World.Find<Kingmaker.Blueprints.Classes.BlueprintFeature>("0f8939ae6f220984e8fb568abbdfba95") ?? table.World.Shipped<Kingmaker.Blueprints.Classes.BlueprintFeature>("0f8939ae6f220984e8fb568abbdfba95", "CombatReflexes", made =>
        {
            var part = ScriptableObject.CreateInstance<Kingmaker.Designers.Mechanics.Facts.DerivativeStatBonus>();
            part.BaseStat = Kingmaker.EntitySystem.Stats.StatType.Dexterity; part.DerivativeStat = Kingmaker.EntitySystem.Stats.StatType.AttackOfOpportunityCount; part.Descriptor = Kingmaker.Enums.ModifierDescriptor.Feat;
            var again = ScriptableObject.CreateInstance<Kingmaker.Designers.Mechanics.Facts.RecalculateOnStatChange>(); again.Stat = Kingmaker.EntitySystem.Stats.StatType.Dexterity;
            var early = ScriptableObject.CreateInstance<Kingmaker.UnitLogic.FactLogic.AddCondition>(); early.Condition = Kingmaker.UnitLogic.UnitCondition.AttackOfOpportunityBeforeInitiative;
            made.Groups = new Kingmaker.Blueprints.Classes.FeatureGroup[0]; made.Ranks = 1; made.ComponentsArray = new Kingmaker.Blueprints.BlueprintComponent[] { part, again, early };
        });
        unit.Stats.Dexterity.BaseValue = 14;
        unit.Descriptor.AddFact(feat);
    }
    internal static Table table;
    internal static UnitEntityData enemy;
    internal static Reactions reactions;
    private static bool Unseen() => false;

    internal static void Begin(bool mounted, bool turns, bool spear, Action before = null)
    {
        Restart.Install();
        Harmony12.HarmonyInstance.Create("kmc.tests.leaving").Patch(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment).GetMethod("HideOffWeapon"),
            new Harmony12.HarmonyMethod(typeof(Leaving).GetMethod(nameof(Unseen), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
        table = new Table(false, "Horse", Stock.Register);
        Kingmaker.Game.Instance.TurnBasedCombatController.Set("m_Enabled", turns);
        if (mounted)
        {
            table.Mount.View.Set("m_Corpulence", 0.9f / (float)table.Mount.View.Call("GetSizeScale"));
            table.GetOn();
        }
        else Stand(table.Mount, new Vector3(-20, 0, 0));
        before?.Invoke();
        table.Frames(5);
        enemy = table.World.Enemy("Enemy", 2, 0);
        Restart.Rolls rolls; Restart.Meet(table, enemy, out rolls);
        var club = table.Rider.Body.PrimaryHand.Weapon.Blueprint;
        enemy.Body.PrimaryHand.InsertItem(Like(club, "enemy's club", type => { }));
        // A step is taken where the game takes it: in the movement tick, after the old place is kept and before the engagement tick.
        var mode = table.World.Get("mode"); var all = ((Kingmaker.Controllers.IController[])mode.Get("m_Controllers")).ToList();
        all.Insert(all.FindIndex(one => one is Kingmaker.Controllers.Units.UnitMoveController) + 1, new Steps());
        mode.Set("m_Controllers", all.ToArray());
        var limb = new Kingmaker.Items.Slots.WeaponSlot(table.Mount.Descriptor);
        table.Mount.Body.AdditionalLimbs.Clear(); table.Mount.Body.AdditionalLimbs.Add(limb);
        limb.InsertItem(Like(club, "bite", type => type.Set("m_IsNatural", true)));
        if (spear)
        {
            table.Rider.Body.PrimaryHand.RemoveItem();
            table.Rider.Body.PrimaryHand.InsertItem(Like(club, "spear", type => type.Set("m_AttackRange", new Kingmaker.Utility.Feet(10))));
        }
        reactions = new Reactions(); EventBus.Subscribe(reactions);
        var fighters = mounted ? new[] { table.Rider, table.Mount, enemy } : new[] { table.Rider, enemy };
        if (turns) table.Fight(fighters);
        else
        {
            foreach (var unit in fighters) unit.JoinCombat();
            table.Frames(5);
            table.Until(() => fighters.All(unit => unit.CombatState.CanActInCombat), 12, "everybody may act");
        }
    }
    internal static Kingmaker.Items.ItemEntityWeapon Like(Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon club, string name, Action<Kingmaker.Blueprints.Items.Weapons.BlueprintWeaponType> but)
    {
        var type = Copy(club.Type, table.World.Blueprint<Kingmaker.Blueprints.Items.Weapons.BlueprintWeaponType>(name + " type")); but(type);
        return new Kingmaker.Items.ItemEntityWeapon((Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon)Copy(club, table.World.Blueprint<Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon>(name)).Set("m_Type", type));
    }
    private static T Copy<T>(T from, T to)
    {
        for (var type = typeof(T); type != typeof(Kingmaker.Blueprints.BlueprintScriptableObject) && type != null; type = type.BaseType)
            foreach (var field in type.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly)) field.SetValue(to, field.GetValue(from));
        return to;
    }

    internal static UnitEntityData Another(string name, UnitEntityData like, Vector3 at)
    {
        var made = table.World.Enemy(name, at.x, at.z);
        made.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
        made.Body.PrimaryHand.InsertItem(Like(table.Rider.Body.PrimaryHand.Weapon.Blueprint, name + "'s club", type => { }));
        made.Stats.HitPoints.BaseValue = 100000;
        foreach (var one in new[] { table.Rider, table.Mount }) Restart.Knows(one, made);
        made.JoinCombat(); table.Until(() => made.CombatState.CanActInCombat, 12, name + " may act");
        return made;
    }

    [Scenario("While the animal turns between two foes, only the one whose own step takes it out of reach provokes the rider; Combat Reflexes adds nobody. Another pair that turns beside them reacts by its own place",
        "one reaction", "reflexes", "another pair")]
    private static void Others(string kind)
    {
        UnitEntityData second = null, horse = null;
        Begin(true, false, false, kind != "another pair" ? (Action)null : () =>
        {
            second = table.Companion("Second", 0, 12);
            horse = table.World.Animal("SecondMount", 1, 12, Table.Mounts["Horse"][0], Table.Mounts["Horse"].Skip(1).ToArray());
            table.World.Join(horse); table.World.Mount(second, horse);
            foreach (var unit in new[] { second, horse }) unit.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
        });
        if (kind == "another pair")
        {
            foreach (var unit in new[] { second, horse })
            {
                Restart.Knows(unit, enemy); unit.JoinCombat();
            }
            second.Body.PrimaryHand.InsertItem(Like(table.Rider.Body.PrimaryHand.Weapon.Blueprint, "second's club", type => { }));
            table.Until(() => second.CombatState.CanActInCombat && horse.CombatState.CanActInCombat, 12, "the other pair may act");
            horse.Orientation = 270; horse.View.transform.rotation = Quaternion.Euler(0, 270, 0);
            // The other pair faces it from the far side. It walks from the first pair towards the second, whose animal then turns as well.
            Set(0.05f);
            Stand(horse, enemy.Position + new Vector3(Reach(second, enemy) + 0.45f, 0, 0)); table.Frames(4);
            Stand(horse, horse.Position + new Vector3(Reach(second, enemy) - 0.25f - second.DistanceTo(enemy), 0, 0)); table.Frames(4);
            table.Check(table.Rider.CombatState.IsEngage(enemy) && second.CombatState.IsEngage(enemy), "both riders threaten it: " + table.Rider.DistanceTo(enemy) + ", " + second.DistanceTo(enemy));
            Fresh(false, 1, new UnitEntityData[0], table.Rider, second, enemy);
            Edge first = new Edge(table.Rider, enemy), its = new Edge(second, enemy); Watching(first, its);
            var facing = 270f;
            for (var frame = 0; frame < 12; frame++)
            {
                facing = Math.Max(90, facing - 60); horse.Orientation = facing; horse.View.transform.rotation = Quaternion.Euler(0, facing, 0);
                Steps.Due[enemy] = Vector3.right * 0.06f; Faces(Math.Min(270, 90 + 60 * (frame + 1))); table.Frames(1);
            }
            table.Seconds(2); Budgets("afterwards", table.Rider, second); ShowRefusals();
            table.Check(first.Lost == 1 && first.Crossed == 1 && its.Lost == 1 && its.Crossed == 0, "the first rider lost it by its own step, the second by the turn of its animal alone");
            table.Check(reactions.Of(table.Rider) == 1 && reactions.Of(second) == 0, "it left the first rider and came to the second: " + string.Join(" ", reactions.All.ToArray()));
            table.Check(second.CombatState.AttackOfOpportunityCount == 1 && table.Rider.CombatState.AttackOfOpportunityCount == 0, "only the first rider paid");
            table.Check(Refused(second, enemy), "the second rider still had its reaction; the mod refused it because only its seat turned away");
            return;
        }
        var other = Another("Other", enemy, enemy.Position + new Vector3(0, 0, 3));
        var many = kind == "reflexes" ? 3 : 1;
        if (many > 1) Reflexes(table.Rider);
        Set(0.05f);
        // Both ahead of the rider, thirty degrees apart.
        var ahead = enemy.Position - table.Rider.Position;
        Stand(other, table.Rider.Position + Quaternion.Euler(0, 30, 0) * ahead); table.Frames(3);
        table.Check(table.Rider.CombatState.IsEngage(enemy) && table.Rider.CombatState.IsEngage(other), "the rider threatens both");
        Fresh(false, many, new[] { table.Rider }, table.Rider, enemy, other);
        Edge left = new Edge(table.Rider, enemy), lost = new Edge(table.Rider, other); Watching(left, lost);
        // In real time a unit that has long fought two strikes only the one it aims at when it leaves; the rider aims at the one that will.
        table.Rider.CombatState.LastTarget = enemy;
        Turn(60, 12, frame => { Steps.Due[other] = Level(table.Mount.Position - other.Position).normalized * 0.03f; return Outward * 0.1f; });
        table.Seconds(2); Budgets("afterwards", table.Rider); ShowRefusals();
        table.Check(left.Crossed == 1 && lost.Lost == 1 && lost.Crossed == 0, "the first left by its own step, the other was only turned away from");
        table.Check(!table.Rider.CombatState.IsEngage(enemy) && !table.Rider.CombatState.IsEngage(other), "both are out of the rider's reach");
        table.Check(reactions.Of(table.Rider, enemy) == 1 && reactions.Of(table.Rider, other) == 0, "only the one that walks away: " + string.Join(" ", reactions.All.ToArray()));
        table.Check(table.Rider.CombatState.AttackOfOpportunityCount == many - 1, "one reaction paid: " + table.Rider.CombatState.AttackOfOpportunityCount + " left");
        // With one reaction the other could not have been struck anyway; with three the mod's own refusal is what kept it safe.
        if (many > 1) table.Check(Refused(table.Rider, other), "the rider still had reactions when the mod refused the attack on the other");
    }

    internal static float Reach(UnitEntityData by, UnitEntityData on) => by.View.Corpulence + on.View.Corpulence + by.GetThreatHand().Weapon.AttackRange.Meters;
    internal static void Stand(UnitEntityData unit, Vector3 at) => table.Moves(unit, at.x, at.z);
    private static void Faces(float degrees) { table.Mount.Orientation = degrees; table.Mount.View.transform.rotation = Quaternion.Euler(0, degrees, 0); }

    // The foe this far inside the rider's reach, with the animal facing it, everybody engaged and nobody's reaction spent.
    private static void Set(float inside)
    {
        Faces(90); Stand(enemy, table.Mount.Position + new Vector3(1.2f, 0, 0)); table.Frames(4);
        Stand(enemy, table.Rider.Position + new Vector3(Reach(table.Rider, enemy) - inside, 0, 0)); table.Frames(3);
        table.Check(table.Rider.CombatState.IsEngage(enemy), "the rider threatens the enemy from " + table.Rider.DistanceTo(enemy) + " of " + Reach(table.Rider, enemy));
        foreach (var unit in new[] { table.Rider, table.Mount, enemy }) unit.Commands.InterruptAll();
        // The many places of one sweep follow each other at once; everywhere else the game itself gives the reactions back (Fresh).
        if (reactions.Sweep) foreach (var unit in new[] { table.Rider, table.Mount, enemy })
        {
            unit.CombatState.AttackOfOpportunityCount = 1; unit.CombatState.DisengageAttackTargets.Clear(); unit.CombatState.Cooldown.AttackOfOpportunity = 0;
        }
        reactions.Begin();
    }

    // Everybody stays where they are until the game has given each the whole round's reactions again: in real time when its time is over, in
    // turns at each one's own turn. Nothing is assigned here. The last turn is that of the first one named.
    private static void Fresh(bool turns, int many, UnitEntityData[] feated, params UnitEntityData[] units)
    {
        if (turns) { table.TurnOf(units[0]); foreach (var unit in units.Skip(1).Where(one => one != table.Mount)) table.TurnOf(unit); table.TurnOf(units[0]); }
        else table.Until(() => units.All(unit => unit.CombatState.Cooldown.AttackOfOpportunity <= 0 && unit.CombatState.AttackOfOpportunityCount == unit.CombatState.AttackOfOpportunityPerRound), 12, "everybody has its reactions again");
        Budgets("before", units);
        foreach (var unit in units)
        {
            var due = feated.Contains(unit) ? many : 1;
            table.Check(unit.CombatState.AttackOfOpportunityPerRound == due && unit.CombatState.AttackOfOpportunityCount == due, unit.UniqueId + " may react " + due + " time(s) a round and has all of them: " + unit.CombatState.AttackOfOpportunityCount + " of " + unit.CombatState.AttackOfOpportunityPerRound);
        }
        reactions.Begin();
    }

    // The reactions each still has this round, of those the game allows it.
    private static void Budgets(string when, params UnitEntityData[] units) => Runner.Measured("reactions " + when + ": " + string.Join(", ", units.Select(unit => unit.UniqueId + " " + unit.CombatState.AttackOfOpportunityCount + " of " + unit.CombatState.AttackOfOpportunityPerRound).ToArray()));

    // One turn on the spot, so many degrees a frame, while the foe takes one step a frame.
    private static void Turn(float perFrame, int frames, Func<int, Vector3> step)
    {
        var facing = 90f;
        for (var frame = 0; frame < frames; frame++)
        {
            facing = Math.Min(270, facing + perFrame); Faces(facing);
            var by = step(frame); if (by != Vector3.zero) Steps.Due[enemy] = by;
            table.Frames(1);
        }
    }
    private static Vector3 Outward => Level(enemy.Position - table.Mount.Position).normalized;
    private static Vector3 Level(Vector3 way) => new Vector3(way.x, 0, way.z);
    private static Vector3 Around(float metres)
    {
        var way = Level(enemy.Position - table.Mount.Position);
        return Quaternion.Euler(0, metres / way.magnitude * Mathf.Rad2Deg, 0) * way - way;
    }

    [Scenario("In real time a mount that turns on the spot takes its rider's reach away from a foe: whatever the update, the rider gets an attack of opportunity exactly when the foe's own step crossed the edge, and one that got none still provokes when it really leaves",
        "stands", "comes nearer", "circles", "walks away", "stands, spear", "comes nearer, spear", "circles, spear", "walks away, spear")]
    private static void TurnsOnTheSpot(string kind)
    {
        Begin(true, false, kind.EndsWith("spear"));
        reactions.Sweep = true;
        var place = table.Mount.Position; int gone = 0, crossed = 0, given = 0, cases = 0; var wrong = new List<string>();
        foreach (var perFrame in new[] { 5f, 20f, 60f, 180f }) foreach (var speed in new[] { 0.03f, 0.1f }) foreach (var inside in new[] { 0.005f, 0.05f, 0.15f, 0.3f })
        {
            Set(inside);
            var edge = Watching(new Edge(table.Rider, enemy) { Shown = false })[0];
            Turn(perFrame, 12, frame => kind.StartsWith("stands") ? Vector3.zero : kind.StartsWith("comes") ? Outward * -speed : kind.StartsWith("circles") ? Around(speed) : Outward * speed);
            table.Watch = () => { };
            table.Check((table.Mount.Position - place).magnitude < 0.001f, "the animal stood");
            int attacks = reactions.Of(table.Rider), due = Math.Min(1, edge.Crossed);
            cases++; if (edge.Lost > 0) gone++; crossed += due; given += attacks;
            if (kind.StartsWith("stands") && due > 0) wrong.Add("a foe that stood crossed an edge");
            if (attacks != due) wrong.Add(perFrame + " degrees and " + speed + " m a frame from " + inside + " m inside: " + attacks + " instead of " + due);
            if (due == 1) continue;
            // It comes back within reach and then walks off: that is a real exit.
            Faces(90); table.Frames(3); Stand(enemy, table.Rider.Position + new Vector3(Reach(table.Rider, enemy) - 0.3f, 0, 0)); table.Frames(3);
            if (attacks == 0) { Turn(0, 8, frame => Outward * 0.1f); if (reactions.Of(table.Rider) != 1) wrong.Add("the real exit after it: " + reactions.Of(table.Rider)); }
        }
        Runner.Measured(cases + " cases of speed and place: the rider lost the reach in " + gone + ", in " + crossed + " of them by the foe's own step; it was given " + given + " attacks of opportunity, and " + wrong.Count + " cases are wrong");
        table.Check(gone > crossed, "the turn alone took the foe out of reach in some cases");
        if (kind.StartsWith("walks")) table.Check(crossed > 0, "the foe's own step did in others");
        table.Check(wrong.Count == 0, wrong.Count + " of " + cases + " wrong: " + string.Join("; ", wrong.Take(6).ToArray()));
    }

    [Scenario("In the very update of a turn: a small step outwards that ends within the old reach provokes nobody when the turn had already lost the foe; a flat step over the edge that the turn had left does; and so with every other way of moving there",
        "steps out a little and stops", "stands", "comes nearer", "circles", "crosses the edge at a flat angle", "walks away, no turn")]
    private static void InTheUpdateOfATurn(string kind)
    {
        Begin(true, false, false);
        var flat = kind.StartsWith("crosses"); var due = flat || kind.StartsWith("walks") ? 1 : 0;
        Set(0.15f);
        Vector3 at = enemy.Position, step = kind.StartsWith("steps") ? Outward * 0.03f : kind.StartsWith("comes") ? Outward * -0.03f : kind == "circles" ? Around(0.03f) : Vector3.zero;
        // A few millimetres within the reach of the seat as it will be after twenty degrees; the step leads past the animal more than away from it.
        if (flat) { at = table.Mount.Position + new Vector3(3.255f + Reach(table.Rider, enemy) - 2.8288f, 0, 0); step = new Vector3(0.02f, 0, 0.1f); Stand(enemy, at); table.Frames(3); }
        Fresh(false, 1, new UnitEntityData[0], table.Rider, table.Mount, enemy);
        var edge = Watching(new Edge(table.Rider, enemy))[0];
        if (kind.StartsWith("walks")) Turn(0, 4, frame => Outward * 0.1f);
        else Turn(flat ? 20 : 60, 1, frame => step);
        table.Seconds(2); Budgets("afterwards", table.Rider); ShowRefusals();
        table.Check(edge.Lost == 1 && edge.Crossed == due, "the rider lost it once, " + (due == 1 ? "by its own step" : "not by its own step"));
        table.Check(reactions.Of(table.Rider) == due && table.Rider.CombatState.AttackOfOpportunityCount == 1 - due, "attacks " + reactions.Of(table.Rider) + ", reactions left " + table.Rider.CombatState.AttackOfOpportunityCount);
        if (due == 0 && !kind.StartsWith("stands")) table.Check(Refused(table.Rider, enemy), "the rider had its reaction; the mod refused it");
    }

    [Scenario("A foe ordered to walk away, by the game's own command and movement: everybody whose reach it crosses strikes it once, with a reach weapon as well, in both modes, on foot and also while the animal turns",
        "spear, real time", "spear, turns", "spear, real time, the animal turns", "club, real time", "club, turns", "on foot, spear, real time", "on foot, spear, turns", "on foot, club, real time", "on foot, club, turns")]
    private static void Retreats(string kind)
    {
        bool mounted = !kind.StartsWith("on foot"), turns = kind.Contains(", turns"), turning = kind.EndsWith("animal turns");
        Begin(mounted, turns, kind.Contains("spear"));
        var both = mounted ? new[] { table.Rider, table.Mount } : new[] { table.Rider };
        if (turns) table.TurnOf(enemy);
        Faces(90); Stand(enemy, (mounted ? table.Mount : table.Rider).Position + new Vector3(1.3f, 0, 0)); table.Frames(3);
        table.Check(both.All(unit => unit.CombatState.IsEngage(enemy)), "everybody threatens it");
        foreach (var unit in both) unit.Commands.InterruptAll();
        Fresh(turns, 1, new UnitEntityData[0], new[] { enemy }.Concat(both).ToArray());
        var edges = Watching(both.Select(unit => new Edge(unit, enemy)).ToArray());
        var from = enemy.Position; table.Send(enemy, from.x + 7, from.z);
        // The animal turns when the foe is about to leave the spear's reach. What each has left is read right after the blows: in turns the
        // next own turn gives it back.
        var facing = 90f; int[] left = null; var after = 0;
        for (var frame = 0; frame < 120 && enemy.Position.x < from.x + 5.5f; frame++)
        {
            if (turning && table.Rider.DistanceTo(enemy) > Reach(table.Rider, enemy) - 0.3f) { facing = Math.Min(150, facing + 10); Faces(facing); }
            table.Frames(1);
            if (left == null && edges.All(edge => edge.Lost > 0) && ++after == 2) { Budgets("right after it had left them all", both); left = both.Select(unit => unit.CombatState.AttackOfOpportunityCount).ToArray(); }
        }
        table.Seconds(1); ShowRefusals();
        table.Check(left != null, "it left everybody's reach");
        table.Check(enemy.Position.x > from.x + 5, "it walked " + (enemy.Position.x - from.x).ToString("F2") + " m");
        for (var one = 0; one < both.Length; one++)
        {
            table.Check(edges[one].Lost == 1 && edges[one].Crossed == 1, both[one].UniqueId + " lost it once, by its own step");
            table.Check(reactions.Of(both[one], enemy) == 1 && left[one] == 0, both[one].UniqueId + " struck once and paid: " + reactions.Of(both[one], enemy) + ", left " + left[one]);
        }
        table.Check(reactions.All.Count == both.Length, "nobody else: " + string.Join(" ", reactions.All.ToArray()));
    }

    [Scenario("A foe that really leaves provokes everybody whose reach it leaves, once each, and each pays with its own reaction; the same on foot; Combat Reflexes changes only how many more each could make",
        "mounted, real time", "mounted, turns", "mounted, real time, reflexes", "mounted, turns, reflexes", "mounted, real time, spear", "mounted, turns, spear", "on foot, real time", "on foot, turns", "on foot, real time, spear", "on foot, turns, spear")]
    private static void Leaves(string kind)
    {
        bool mounted = kind.StartsWith("mounted"), turns = kind.Contains("turns"); var many = kind.Contains("reflexes") ? 3 : 1;
        Begin(mounted, turns, kind.EndsWith("spear"));
        var both = mounted ? new[] { table.Rider, table.Mount } : new[] { table.Rider };
        if (many > 1) foreach (var unit in both) Reflexes(unit);
        if (turns) table.TurnOf(enemy);
        Set(0.1f);
        Fresh(turns, many, both, new[] { enemy }.Concat(both).ToArray());
        Watching(both.Select(unit => new Edge(unit, enemy)).ToArray());
        for (var frame = 0; frame < 40; frame++) { Steps.Due[enemy] = Vector3.right * 0.1f; table.Frames(1); }
        Budgets("afterwards", both);
        foreach (var unit in both)
        {
            table.Check(reactions.Of(unit, enemy) == 1, unit.UniqueId + " reacts once: " + reactions.Of(unit, enemy));
            table.Check(unit.CombatState.AttackOfOpportunityCount == many - 1, unit.UniqueId + " paid one: " + unit.CombatState.AttackOfOpportunityCount + " left");
        }
        table.Check(reactions.Of(enemy) == 0 && reactions.All.Count == both.Length, "nobody else: " + string.Join(" ", reactions.All.ToArray()));
    }

    [Scenario("A pair that rides off provokes a foe against each of the two while the foe has reactions; with one reaction the foe makes one attack, and neither rider nor animal gets one",
        "one reaction, real time", "one reaction, turns", "reflexes, real time", "reflexes, turns")]
    private static void RidesOff(string kind)
    {
        var turns = kind.EndsWith("turns"); var many = kind.StartsWith("one") ? 1 : 3;
        Begin(true, turns, false);
        // In the first round nobody reacts before its own first turn.
        if (turns) { table.TurnOf(enemy); table.TurnOf(table.Rider); }
        if (many > 1) Reflexes(enemy);
        Set(0.1f);
        Stand(enemy, table.Mount.Position + new Vector3(1.3f, 0, 0)); table.Frames(3);
        Fresh(turns, many, new[] { enemy }, table.Rider, enemy, table.Mount);
        table.Check(enemy.CombatState.IsEngage(table.Rider) && enemy.CombatState.IsEngage(table.Mount), "the enemy threatens both");
        reactions.Begin();
        // In turns with an order: until a unit has spent its move, the game lets it leave as a five-foot step.
        if (turns) { table.Click(table.Place(Table.Chest, table.Mount.Position.x - 6, 0)); table.Until(() => !enemy.CombatState.IsEngage(table.Rider) && !enemy.CombatState.IsEngage(table.Mount), 6, "both are gone"); table.Seconds(1); }
        else for (var frame = 0; frame < 30; frame++) { Steps.Due[table.Mount] = Vector3.left * 0.1f; table.Frames(1); }
        Budgets("afterwards", enemy);
        // In real time the game lets a unit that has long fought two strike only the one it aims at, on foot as well.
        var due = turns ? Math.Min(many, 2) : 1;
        table.Check(reactions.Of(enemy) == due && reactions.All.Count == due && reactions.All.Distinct().Count() == due, "the foe's attacks, one on each at most: " + string.Join(" ", reactions.All.ToArray()));
        table.Check(enemy.CombatState.AttackOfOpportunityCount == many - due, "each is paid: " + enemy.CombatState.AttackOfOpportunityCount + " left");
    }
}
