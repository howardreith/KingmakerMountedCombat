using System;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using TurnBased.Controllers;
using UnityEngine;

// The five-foot step of a mounted pair on the ground: the rider's turn, the step key held, a click. The animal walks it with the game's own
// movement tick, and the mod's bound of a step decides how much of each tick it may take.
static class FiveFoot
{
    private static float Step => TurnController.MetersOfFiveFootStep;

    private static Table Fight(bool mounted, out UnitEntityData enemy)
    {
        var table = new Table(mounted);
        enemy = table.World.Enemy("Enemy", 80, 0);
        table.Fight(table.Rider, table.Mount, enemy);
        return table;
    }

    // The game takes the key over where it is next asked for while nobody moves; its path preview asks in every frame.
    private static void Key(Table table, bool held)
    {
        // The key reaches the game here; with the animal selected it is the animal's.
        Table.Input(() => Game.Instance.TurnBasedCombatController.Call(held ? "ModifyMovementLimitOn" : "ModifyMovementLimitOff"));
        table.Frames(1);
        table.Check(Game.Instance.UI.SelectionManager.SelectedUnits.Single() == table.Mount || table.Turn.EnabledFiveFootStep == held, "the step key is " + (held ? "held" : "released"));
    }

    // One click on the ground with the step key held; the walk ends by itself.
    private static bool StepTo(Table table, float x, float z)
    {
        Key(table, true);
        var taken = table.ClickGround(x, z);
        table.Frames(2);
        table.Seconds(3);
        return taken();
    }

    private static void Stepped(Table table, float metres, string what)
    {
        table.Check(Math.Abs(table.Came(table.Walker) - metres) < 0.06f, what + ": the step is " + metres + " m, not " + table.Came(table.Walker));
        table.Check(Table.Walked(table.Walker) == 0 && Table.Standard(table.Walker) == 0 && Table.Walked(table.Rider) == 0 && Table.Standard(table.Rider) == 0, what + ": it costs no action");
        table.Check(table.Idle, what + ": no order is left: " + table.State());
    }

    [Scenario("A five-foot step is walked to its end, costs no action and leaves no order, also when the way names the place it starts from twice or leads around something",
        "short", "whole", "too far", "short, its start twice", "whole, its start twice", "around a corner", "blocked", AlsoOnFoot = false)]
    static void Walks(string kind) => Walk(kind, true);

    [Scenario("The same step of a character on foot", "short", "whole", "too far", "short, its start twice", "whole, its start twice", "around a corner", "blocked")]
    static void OnFoot(string kind) => Walk(kind, false);

    private static void Walk(string kind, bool mounted)
    {
        UnitEntityData enemy;
        var table = Fight(mounted, out enemy);
        Ground.StartTwice = kind.EndsWith("twice");
        // The animal stands a metre ahead of a character on foot.
        var x0 = table.Walker.Position.x;
        var far = x0 + (kind.StartsWith("whole") ? 2.2f : kind == "too far" ? 6 : 1.4f);
        if (kind == "around a corner") { Ground.Barrier = (from, to) => (from.x < x0 + 0.7f) != (to.x < x0 + 0.7f) && Math.Abs(from.z) + Math.Abs(to.z) < 0.5f ? 0.6f : (float?)null; Ground.Around = new Vector3(x0 + 0.7f, 0, 0.6f); }
        if (kind == "blocked") Ground.Barrier = (from, to) => to.x > x0 + 1 ? (x0 + 1 - from.x) / (to.x - from.x) : (float?)null;
        Runner.Measured("taken " + StepTo(table, far, 0) + " came " + table.Came(table.Walker) + " step " + table.Turn.MetersMovedByFiveFootStep + " " + table.State());
        // The game spends a tick of the step on standing still and part of another on coming up to speed, on foot and mounted.
        if (kind == "whole, its start twice") { table.Check(table.Came(table.Walker) > far - x0 - 0.35f && table.Idle, "it goes on: " + table.Came(table.Walker) + " m"); return; }
        Stepped(table, kind == "too far" ? Step : kind == "blocked" ? 1 : kind == "around a corner" ? table.Came(table.Walker) : far - x0, kind);
        if (kind == "around a corner") table.Check(table.DistanceTo(far, 0) < 0.06f && table.Came(table.Walker) > far - x0 + 0.2f, "it leads around the corner: " + table.Came(table.Walker) + " m, " + table.State());
        // The step is a unit's one step of the turn; what is left of it stays usable.
        Ground.StartTwice = false;
        var before = table.Came(table.Walker);
        StepTo(table, x0 + 9, 0);
        if (kind != "blocked") table.Check(table.Came(table.Walker) <= Step + (mounted ? 0.001f : 0.06f), "both together are one step: " + before + " m, then " + table.Came(table.Walker) + " m");
        // The next turn begins with a whole one.
        table.NoWall();
        Ground.Around = null;
        table.TurnOf(enemy);
        table.TurnOf(table.Rider);
        var x = table.Walker.Position.x;
        StepTo(table, x - 1.5f, 0);
        Stepped(table, 1.5f, "the next turn");
    }

    // ---- An attack: what the cursor promises and what is made ----

    private static Table table;
    private static UnitEntityData enemy;
    private static Target foe;
    private static Restart.Rolls rolls;

    // The enemy stands this much farther away than the rider's weapon reaches from where the walker is. The rider has three attacks by right,
    // the animal two bites.
    private static void Meet(bool mounted, float gap)
    {
        Restart.Install();
        table = new Table(mounted);
        // An animal wider than its rider, as in the game: the pair reaches as far as the animal is wide, the cursor's way as the rider is.
        table.Mount.View.Set("m_Corpulence", 0.9f / (float)table.Mount.View.Call("GetSizeScale"));
        enemy = table.World.Enemy("Enemy", 30, 0);
        Restart.Meet(table, enemy, out rolls);
        table.Rider.Stats.BaseAttackBonus.BaseValue = 11;
        var club = table.Rider.Body.PrimaryHand.Weapon.Blueprint;
        table.Mount.Body.AdditionalLimbs.Clear();
        foreach (var name in new[] { "bite", "gore" })
        {
            var type = UnityEngine.Object.Instantiate(club.Type); type.name = name; type.Set("m_IsNatural", true);
            var weapon = UnityEngine.Object.Instantiate(club); weapon.name = name; weapon.Set("m_Type", type);
            var limb = new Kingmaker.Items.Slots.WeaponSlot(table.Mount.Descriptor);
            table.Mount.Body.AdditionalLimbs.Add(limb);
            limb.InsertItem(new Kingmaker.Items.ItemEntityWeapon(weapon));
        }
        table.Fight(table.Rider, table.Mount, enemy);
        table.Moves(enemy, table.Walker.Position.x + Reach + gap, 0);
        table.Frames(2);
        foe = new Target(enemy.View.gameObject) { Unit = enemy };
    }

    // How near the one who walks must come for the rider's weapon.
    private static float Reach => table.Walker.View.Corpulence + enemy.View.Corpulence + table.Rider.GetFirstWeapon().AttackRange.Meters;
    private static bool Taken;
    private static int Struck(UnitEntityData by) => rolls.Of(by, enemy);

    // The mouse rests on the enemy, what it promises is read, something may happen, and then the click.
    private static bool Attack(UnitEntityData by, Action meanwhile = null)
    {
        table.Select(by);
        table.Hover(foe);
        var promised = table.Turn.EnabledFullAttack;
        if (meanwhile != null)
        {
            meanwhile();
            // As the game asks before it takes a click.
            Taken = false;
            Table.Input(() => { if (table.Turn.IgnoreClick()) return; Taken = true; new Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler().OnClick(enemy.View.gameObject, enemy.Position, 0); });
        }
        else table.Click(foe);
        table.Seconds(6);
        Runner.Measured(by.UniqueId + ": promised full " + promised + ", rider " + Struck(table.Rider) + ", mount " + Struck(table.Mount) + ", came " + table.Came(table.Walker) + ", walker paid " + Table.Walked(table.Walker) +
            "/" + Table.Standard(table.Walker) + ", rider paid " + Table.Walked(table.Rider) + "/" + Table.Standard(table.Rider) + " " + table.State());
        return promised;
    }

    [Scenario("The cursor promises the rider's attacks as they are made", "in reach", "a short step away", "nearly a whole step away", "farther than a step", "far away", "after a step", "after a ride", "after a ride, a step away")]
    static void Promise(string kind) => Promised(kind, true);

    [Scenario("The same on foot", "in reach", "a short step away", "nearly a whole step away", "farther than a step", "far away")]
    static void PromiseOnFoot(string kind) => Promised(kind, false);

    private static float Gap(string kind) => kind.StartsWith("in reach") || kind == "after a step" || kind == "after a ride" ? -0.3f :
        kind == "a short step away" || kind.EndsWith(", a step away") ? 1 : kind == "nearly a whole step away" ? 2.1f : kind == "farther than a step" ? 2.6f : 8;

    private static void Promised(string kind, bool mounted)
    {
        Meet(mounted, Gap(kind));
        if (kind.StartsWith("after a step")) { Key(table, true); StepTo(table, table.Walker.Position.x, 1); Key(table, false); }
        else if (kind.StartsWith("after a ride")) { var x = table.Walker.Position.x; table.WalkByMap(x, 4); table.Seconds(2); table.WalkByMap(x, 0); table.Seconds(2); }
        var promised = Attack(table.Rider);
        table.Check(Struck(table.Rider) == (promised ? 3 : 1), "promised a full attack: " + promised + ", made " + Struck(table.Rider));
        if (!mounted) return;
        Attack(table.Mount);
    }

    [Scenario("Something changes between the cursor's promise and the click: what is made and paid follows from the way really walked", "the enemy goes a step farther", "the enemy goes far", "the enemy comes near", "a wall with a way around", "a wall")]
    static void Changed(string kind) => Changes(kind, true);

    [Scenario("The same on foot", "the enemy goes a step farther", "the enemy goes far", "the enemy comes near", "a wall with a way around", "a wall")]
    static void ChangedOnFoot(string kind) => Changes(kind, false);

    private static void Changes(string kind, bool mounted)
    {
        Meet(mounted, 1);
        var x = table.Walker.Position.x;
        var promised = Attack(table.Rider, () =>
        {
            if (kind.StartsWith("the enemy")) table.Moves(enemy, enemy.Position.x + (kind.EndsWith("farther") ? 2.4f : kind.EndsWith("far") ? 25 : -0.8f), 0);
            else if (kind == "a wall") Ground.Barrier = (from, to) => to.x > x + 0.3f ? (x + 0.3f - from.x) / (to.x - from.x) : (float?)null;
            else table.Wall(x + 0.4f, 1.5f);
            table.Frames(1);
        });
        Runner.Measured("taken " + Taken);
        var walked = table.Came(table.Walker); var struck = Struck(table.Rider);
        table.Check(promised, "a full attack was promised");
        table.Check(struck == 0 || struck == (walked <= Step + 0.3f ? 3 : 1), "after " + walked + " m the rider strikes " + struck + " times");
        table.Check((struck > 0) == (Table.Standard(table.Rider) == 6), "the attack is paid once it is made, " + struck + " blows for " + Table.Standard(table.Rider));
        table.Check(table.Idle, "no order is left");
        table.Check(Taken == !kind.Contains("goes"), "a click whose shown way no longer leads into reach is dropped, any other is taken");
        if (kind.Contains("goes") || kind == "a wall" && mounted) table.Check(struck == 0 && Table.Walked(table.Walker) == 0, "nobody strikes or pays");
        // On foot the game walks the way it showed, wall or not; the pair looks for its own.
        else table.Check(struck > 0, "the rider strikes");
        if (kind == "a wall with a way around" && mounted)
            table.Check(walked > Step + 0.5f && struck == 1 && Struck(table.Mount) == 1 && Table.Walked(table.Mount) > 0, "the animal rides around the wall and pays for it, and each strikes once: " + walked + " m");
    }

    [Scenario("The step cursor after an attack: over the ground the pair rides again, also when the mouse crossed somebody during the attack", "straight back to the ground", "over somebody else during the attack", "from the ground over somebody during the attack")]
    static void Cursor(string kind) => Cursors(kind, true);

    [Scenario("The same on foot", "straight back to the ground", "over somebody else during the attack", "from the ground over somebody during the attack")]
    static void CursorOnFoot(string kind) => Cursors(kind, false);

    private static void Over(UnitEntityData unit) => Table.Input(() =>
    {
        Game.Instance.DefaultPointerController.Set("PointerOn", unit?.View.gameObject).Set("WorldPosition", unit == null ? new Vector3(table.Walker.Position.x, 0, 5) : unit.Position);
        table.Turn.OnHoverObjectChanged(null, unit?.View.gameObject);
    });

    private static void Cursors(string kind, bool mounted)
    {
        Meet(mounted, -0.3f);
        // One attack each: both keep their moves.
        table.Mount.Body.AdditionalLimbs.RemoveAt(1);
        table.Rider.Stats.BaseAttackBonus.BaseValue = 1;
        var other = table.World.Enemy("Other", 0, 9);
        Ground.OverWindow = false;
        Over(enemy); table.Frames(3);
        var during = table.Turn.CurrentMovementLimit;
        Table.Input(() => { table.Check(!table.Turn.IgnoreClick(), "the click is taken"); new Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler().OnClick(enemy.View.gameObject, enemy.Position, 0); });
        // While the attack is still being made.
        Table.Input(() => table.Check(!table.Rider.Commands.Empty, "the order runs"));
        if (kind.StartsWith("from the ground")) Over(null);
        if (!kind.StartsWith("straight")) Over(other);
        Table.Input(() => table.Check(!table.Rider.Commands.Empty, "the order still runs"));
        Over(null);
        table.Seconds(5);
        Runner.Measured("limit over the enemy " + during + ", then " + table.Turn.CurrentMovementLimit + ", rider " + Struck(table.Rider) + " " + Table.Walked(table.Rider) + "/" + Table.Standard(table.Rider) + ", mount " + Struck(table.Mount) + " " + Table.Walked(table.Mount) + "/" + Table.Standard(table.Mount));
        var taken = table.ClickGround(table.Walker.Position.x, 5);
        table.Seconds(4);
        Runner.Measured("taken " + taken() + " came " + table.Came(table.Walker) + " walker paid " + Table.Walked(table.Walker) + " " + table.State());
        // On foot the game takes the attacked enemy's step for the player's choice here. A right-click changes it.
        if (!mounted && kind.StartsWith("from the ground")) table.Check(Math.Abs(table.Came(table.Walker) - Step) < 0.01f, "the game's own limit: " + table.Came(table.Walker) + " m");
        else table.Check(table.Came(table.Walker) > 4.5f && Table.Walked(table.Walker) > 0, "the ride goes all the way: " + table.Came(table.Walker) + " m");
    }

    [Scenario("A step limit the player chose for the ground stays through an attack, also when the mouse crosses somebody during it", "mounted", "on foot")]
    static void ChosenStep(string kind)
    {
        Meet(kind == "mounted", -0.3f);
        table.Rider.Stats.BaseAttackBonus.BaseValue = 1;
        table.Mount.Body.AdditionalLimbs.RemoveAt(1);
        var other = table.World.Enemy("Other", 0, 9);
        Ground.OverWindow = false;
        Over(null); table.Frames(2);
        for (var click = 0; click < 3 && table.Turn.CurrentMovementLimit != TurnController.MovementLimit.FiveFootStep; click++) { Table.Input(() => Game.Instance.TurnBasedCombatController.ChangeCursorAction()); table.Frames(2); }
        table.Check(table.Turn.CurrentMovementLimit == TurnController.MovementLimit.FiveFootStep, "right-clicks on the ground choose the step");
        Over(enemy); table.Frames(3);
        Table.Input(() => { table.Check(!table.Turn.IgnoreClick(), "the click is taken"); new Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler().OnClick(enemy.View.gameObject, enemy.Position, 0); });
        Over(null); Over(other); Over(null);
        table.Seconds(5);
        table.Check(Struck(table.Rider) == 1, "the rider strikes");
        table.ClickGround(table.Walker.Position.x, 5);
        table.Seconds(4);
        table.Check(Math.Abs(table.Came(table.Walker) - Step) < 0.01f && Table.Walked(table.Walker) == 0, "it is a step: " + table.Came(table.Walker) + " m, " + Table.Walked(table.Walker) + " s");
    }

    [Scenario("Stop in the middle of a step leaves no order; what is left of the step can still be used, and no more", "the rider selected", "the animal selected", "on foot")]
    static void Stopped(string kind)
    {
        var table = Fight(kind != "on foot", out _);
        var x = table.Walker.Position.x;
        if (kind == "the animal selected") { table.Select(table.Mount); table.Frames(1); }
        Key(table, true);
        table.ClickGround(x + 2.2f, 0);
        table.Until(() => table.Came(table.Walker) > 0.7f, 2, "on the way");
        table.Stop(); table.Seconds(1);
        var half = table.Came(table.Walker);
        table.Check(table.Idle && half < 1.8f && Table.Walked(table.Walker) == 0, "it stands after " + half + " m, " + table.State());
        table.ClickGround(x + 9, 0); table.Seconds(2);
        var whole = table.Came(table.Walker);
        table.Check(whole > half + 0.2f && whole <= Step + 0.06f, "the rest of the step is walked: " + whole + " m");
        table.ClickGround(x + 9, 0); table.Seconds(2);
        table.Check(table.Came(table.Walker) - whole < 0.001f && table.Idle, "then the step is spent: " + table.Came(table.Walker) + " m");
        table.Check(Table.Walked(table.Walker) == 0 && Table.Standard(table.Walker) == 0, "no action was paid");
    }

    [Scenario("At the outer edge of a step the rider's attack stays full; an animal that has to ride there makes one attack", "1.6", "1.9", "2.1", "2.25", "2.35")]
    static void Edge(string gap)
    {
        Meet(true, float.Parse(gap, System.Globalization.CultureInfo.InvariantCulture));
        var promised = Attack(table.Rider);
        // The cursor's way leads to the rider's own reach, shorter than the pair's. In the last stretch before a step's end it is longer than a
        // step, so the animal rides, less than a step perhaps, and has one attack left (docs/STEP-PREVIEW-AND-EXECUTION.md).
        table.Check(promised == (Struck(table.Rider) == 3) && promised == !(gap == "2.25" || gap == "2.35"), "the rider strikes as promised: " + Struck(table.Rider));
        table.Check(Struck(table.Mount) == (gap == "1.6" ? 2 : 1), "the animal strikes " + Struck(table.Mount));
    }

    [Scenario("After the whole step no more of it is offered, whichever of the two is selected, also far from the middle of a map", "the rider selected", "the animal selected", "the rider selected, 500 m out", "the rider selected, 3000 m out", "the animal selected, 3000 m out", "the rider selected, 9000 m out")]
    static void Spent(string kind)
    {
        UnitEntityData enemy;
        var table = Fight(true, out enemy);
        var x = kind.Contains("9000") ? 9000.37f : kind.Contains("3000") ? 3000.37f : kind.Contains("500") ? 500.37f : 1;
        if (x > 1) { table.Moves(table.Mount, x, 0); table.Frames(3); table.TurnOf(enemy); table.TurnOf(table.Rider); }
        StepTo(table, x + 9, 0);
        var came = table.Came(table.Mount);
        if (kind.StartsWith("the animal")) table.Select(table.Mount);
        table.Frames(1);
        var taken = StepTo(table, x + 18, 0);
        Runner.Measured(kind + ": came " + came + " then " + (table.Came(table.Mount) - came) + ", taken " + taken);
        table.Check(came > Step - 0.002f && came <= Step + 0.0005f, "a whole step: " + came);
        table.Check(table.Came(table.Mount) == came && table.Idle && Table.Walked(table.Mount) == 0, "then nobody moves, waits or pays: " + table.State());
    }
}
