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
        var context = Game.Instance.UI.SelectionManager.SelectedUnits.Single() == table.Mount && table.Riding ? Restart.Partner : table.Turn;
        table.Check(context.EnabledFiveFootStep == held, "the step key is " + (held ? "held" : "released") + ": " + context.CurrentMovementLimit + ", a step left: " + context.HasFiveFootStep() + " (" + context.GetRemainingFiveFootStepRange() * 1000 + " mm), rides: " + context.HasNormalMovement());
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
    private static void Meet(bool mounted, float gap, bool mountFirst = false)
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
        if (mountFirst) table.Fight(table.Mount, table.Rider, enemy); else table.Fight(table.Rider, table.Mount, enemy);
        table.Moves(enemy, table.Walker.Position.x + Reach + gap, 0);
        table.Frames(2);
        foe = new Target(enemy.View.gameObject) { Unit = enemy };
    }

    // How near the one who walks must come for the rider's weapon.
    private static float Reach => (table.Riding ? table.Mount : table.Rider).View.Corpulence + enemy.View.Corpulence + table.Rider.GetFirstWeapon().AttackRange.Meters;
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

    // ---- What is seen before a click and what has come of it ----

    private static string Budgets => "rider " + Table.Walked(table.Rider).ToString("F2") + "/" + Table.Standard(table.Rider).ToString("F0") + ", animal " + Table.Walked(table.Mount).ToString("F2") + "/" + Table.Standard(table.Mount).ToString("F0") +
        " (move/standard paid), step used " + (table.Riding ? Restart.Partner.MetersMovedByFiveFootStep : table.Turn.MetersMovedByFiveFootStep).ToString("F3") + " m of " + Step.ToString("F3");

    // What the cursor says for the one who is ordered, in the turn whose numbers the game reads for the selected one; and what the pair's
    // other half will do by it: an animal that stands or steps keeps all its attacks, one that rides has one.
    private sealed class Offer
    {
        public bool Full, Step, Needed;
        public int Rider, Mount;
        public TurnController.MovementLimit Shown, Walker;
        public override string ToString() => "the cursor offers " + (Full ? "a full attack" : "one attack") + (!Needed ? " from here" : Step ? " after a step" : " after a ride") + ": rider " + Rider + ", animal " + Mount + "; limit shown " + Shown + ", walker's " + Walker;
    }
    private static Offer Look(UnitEntityData by)
    {
        table.Select(by); table.Frames(1); Ground.OverWindow = false;
        // The pointer comes to the enemy, and everybody who listens for that is told, as by the game's own pointer.
        Table.Input(() =>
        {
            Game.Instance.DefaultPointerController.Set("PointerOn", enemy.View.gameObject).Set("WorldPosition", enemy.Position);
            Kingmaker.PubSubSystem.EventBus.RaiseEvent<Kingmaker.PubSubSystem.IMouseHoverHandler>(one => one.OnHoverObjectChanged(enemy.View.gameObject, null));
            Kingmaker.PubSubSystem.EventBus.RaiseEvent<Kingmaker.PubSubSystem.IMouseHoverHandler>(one => one.OnHoverObjectChanged(null, enemy.View.gameObject));
        });
        table.Frames(3);
        var context = by == table.Mount && table.Riding ? Restart.Partner : table.Turn;
        var walker = Restart.Walks(table);
        var offer = new Offer { Shown = context.CurrentMovementLimit, Walker = walker.CurrentMovementLimit, Full = context.EnabledFullAttack, Step = walker.CurrentMovementLimit == TurnController.MovementLimit.FiveFootStep,
            Needed = Kingmaker.Utility.GeometryUtils.MechanicsDistance(table.Walker.Position, enemy.Position) > Reach + Longer(by) + 0.001f };
        offer.Rider = Table.Standard(table.Rider) > 0 ? 0 : by == table.Mount ? 0 : offer.Full ? 3 : 1;
        offer.Mount = !table.Riding || Table.Standard(table.Mount) > 0 ? 0 : by == table.Mount ? offer.Full ? 2 : 1 : !offer.Needed && !Rode || offer.Needed && offer.Step ? 2 : 1;
        Runner.Measured("before: " + offer + "; paid: " + Budgets);
        return offer;
    }
    // How much farther the one who is ordered reaches than the pair's rider: the animal is larger.
    private static float Longer(UnitEntityData by) => by == table.Mount && table.Riding ? table.Mount.GetFirstWeapon().AttackRange.Meters - table.Rider.GetFirstWeapon().AttackRange.Meters : 0;
    private static bool Rode => Table.Walked(table.Mount) > 0;

    // The click on the enemy as the game takes it, and the order to its end.
    private static int struckRider, struckMount; private static float came;
    private static void Order()
    {
        int rider = Struck(table.Rider), mount = Struck(table.Mount); var metres = table.Came(table.Walker); Taken = false; var told = table.Warnings.Count;
        Table.Input(() => { if (table.Turn.IgnoreClick()) return; Taken = true; new Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler().OnClick(enemy.View.gameObject, enemy.Position, 0); });
        table.Seconds(6);
        struckRider = Struck(table.Rider) - rider; struckMount = Struck(table.Mount) - mount; came = table.Came(table.Walker) - metres;
        Runner.Measured("the click was " + (Taken ? "taken" : "dropped") + "; then: came " + came.ToString("F3") + " m, rider " + struckRider + " blows, animal " + struckMount + "; paid: " + Budgets +
            (table.Warnings.Count > told ? "; told: " + string.Join(" | ", table.Warnings.Skip(told).ToArray()) : ""));
        table.Check(table.Idle, "no order is left");
    }

    [Scenario("What is offered to the one who is ordered is what both make, whoever of the two is selected and whoever of them rolled the higher initiative",
        "rider: in reach", "rider: a step away", "rider: at the edge of a step", "rider: just beyond the shown step", "rider: a ride away", "rider: after a step", "rider: after a ride",
        "animal: in reach", "animal: a step away", "animal: at the edge of a step", "animal: a ride away", "animal: after a step", "animal: after a ride",
        "rider: in reach, animal first", "rider: a step away, animal first", "rider: at the edge of a step, animal first", "rider: a ride away, animal first", "rider: after a step, animal first", "rider: after a ride, animal first",
        "animal: in reach, animal first", "animal: a step away, animal first", "animal: at the edge of a step, animal first", "animal: a ride away, animal first", "animal: after a step, animal first", "animal: after a ride, animal first")]
    static void Offered(string kind)
    {
        Meet(true, kind.Contains("a step away") ? 1 : kind.Contains("the edge") ? 1.6f : kind.Contains("just beyond") ? 2.1f : kind.Contains("ride away") ? 5 : -0.3f, kind.EndsWith("animal first"));
        var by = kind.StartsWith("rider") ? table.Rider : table.Mount; var x = table.Walker.Position.x;
        if (by == table.Mount && !kind.Contains("after")) { table.Moves(enemy, enemy.Position.x + Longer(by), 0); table.Frames(2); }
        if (kind.Contains("after a step")) { Key(table, true); StepTo(table, x, 2.2f); Key(table, false); table.Moves(enemy, enemy.Position.x, 2.2f); table.Frames(2); }
        else if (kind.Contains("after a ride")) { table.WalkByMap(x, 4); table.Seconds(2); table.WalkByMap(x, 0); table.Seconds(2); }
        var offer = Look(by); var step = Restart.Partner.MetersMovedByFiveFootStep;
        Order();
        table.Check(Taken && struckRider == offer.Rider && struckMount == offer.Mount, "offered " + offer.Rider + " and " + offer.Mount + ", made " + struckRider + " and " + struckMount);
        var stepped = Restart.Partner.MetersMovedByFiveFootStep - step;
        table.Check(offer.Needed == came > 0.01f && (offer.Needed && offer.Step) == (stepped > 0.01f), "it stands, steps or rides as offered: " + came + " m, of its step " + stepped + " m");
        table.Check(!offer.Needed || offer.Step || Table.Walked(table.Mount) > 0, "a ride is paid");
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

    [Scenario("Something changes between the cursor's promise and the click: what is made and paid follows from the way really walked", "the enemy goes a step farther", "the enemy goes far", "the enemy comes near")]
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
        if (kind.Contains("goes")) table.Check(struck == 0 && Table.Walked(table.Walker) == 0, "nobody strikes or pays");
        // On foot the game walks the way it showed, wall or not; the pair looks for its own.
        else table.Check(struck > 0, "the rider strikes");
    }

    [Scenario("A step was offered and the animal's way turns out longer: the order is refused before anybody moves or pays; the cursor then offers the ride, and that is what a second click makes",
        "nothing changed", "a wall with a way around", "a wall with a way around, animal first", "a wall with a way around that is taken away again", "a wall", "a wall that is taken away again")]
    static void Stale(string kind)
    {
        Meet(true, 1, kind.EndsWith("animal first"));
        var x = table.Walker.Position.x;
        var offer = Look(table.Rider);
        table.Check(offer.Full && offer.Needed && offer.Step, "a full attack after a step is offered");
        if (kind.StartsWith("a wall with")) table.Wall(x + 0.4f, 1.5f);
        else if (kind.StartsWith("a wall")) Ground.Barrier = (from, to) => to.x > x + 0.3f ? (x + 0.3f - from.x) / (to.x - from.x) : (float?)null;
        table.Frames(1);
        Order();
        if (kind == "nothing changed") { table.Check(struckRider == 3 && struckMount == 2 && came > 0.9f && came < 1.1f, "the step and both full attacks"); return; }
        table.Check(Taken && came == 0 && struckRider == 0 && struckMount == 0 && Table.Walked(table.Mount) == 0 && Table.Standard(table.Mount) == 0 && Table.Walked(table.Rider) == 0 && Table.Standard(table.Rider) == 0 &&
            Restart.Partner.MetersMovedByFiveFootStep == 0, "nobody moves, strikes or pays");
        table.Check(table.Warnings.Last().Contains(kind.StartsWith("a wall with") ? "longer than the rest" : "no way to the enemy"), "the player is told why");
        if (kind.EndsWith("again")) table.NoWall();
        // The mouse has not moved.
        table.Frames(3);
        offer = Look(table.Rider);
        Order();
        if (kind == "a wall") table.Check(came == 0 && struckRider == 0 && Table.Walked(table.Mount) == 0 && Table.Standard(table.Rider) == 0, "without a way it stays refused");
        else if (kind.EndsWith("again")) table.Check(offer.Step && struckRider == 3 && struckMount == 2, "the step is offered and made");
        else table.Check(!offer.Full && !offer.Step && came > Step && struckRider == offer.Rider && struckMount == offer.Mount && Table.Walked(table.Mount) > 0 && Restart.Partner.MetersMovedByFiveFootStep == 0, "the ride is offered, made and paid");
    }

    [Scenario("An offer that no longer holds is refused before anybody moves or pays, whatever was offered; one that still holds is made",
        "a step: the way ends 0.075 m outside the strike", "a step: the way ends 0.03 m outside the strike", "a step: nothing sees the enemy from there",
        "all attacks after a ride: nothing changed", "all attacks after a ride: a wall with a way around", "all attacks after a ride: a wall with a way around, animal first",
        "one attack after a ride: nothing changed", "one attack after a ride: a wall with a way around", "one attack after a ride: a wall")]
    static void Kept(string kind)
    {
        var all = kind.StartsWith("all"); var one = kind.StartsWith("one"); var gap = all ? 2.1f : one ? 5 : 1;
        Meet(true, gap, kind.EndsWith("animal first"));
        var x = table.Walker.Position.x;
        var offer = Look(table.Rider);
        table.Check(offer.Needed && offer.Full == !one && offer.Step == !(all || one), "what is offered: " + offer);
        var way = kind.Contains("with a way around");
        if (kind.Contains("outside the strike")) { var ends = x + gap - (kind.Contains("0.075") ? 0.075f : 0.03f); Ground.Barrier = (from, to) => to.x > ends ? (ends - from.x) / (to.x - from.x) : (float?)null; }
        else if (kind.Contains("nothing sees")) Ground.Hidden = (from, to) => true;
        else if (way) table.Wall(x + 0.4f, 1.5f);
        else if (kind.EndsWith("a wall")) Ground.Barrier = (from, to) => to.x > x + 0.3f ? (x + 0.3f - from.x) / (to.x - from.x) : (float?)null;
        table.Frames(1);
        Order();
        var kept = kind.Contains("nothing changed") || kind.Contains("0.03") || one && way;
        if (kept) table.Check(Taken && struckRider == offer.Rider && struckMount == offer.Mount, "offered " + offer.Rider + " and " + offer.Mount + ", made " + struckRider + " and " + struckMount);
        else table.Check(came == 0 && struckRider == 0 && struckMount == 0 && Table.Walked(table.Mount) == 0 && Table.Standard(table.Mount) == 0 && Table.Walked(table.Rider) == 0 && Table.Standard(table.Rider) == 0 &&
            Restart.Partner.MetersMovedByFiveFootStep == 0 && (!Taken || table.Warnings.Last().Contains("Mounted attack not started")), "nobody moves, strikes or pays, and the player is told");
        if (!all || !way) return;
        // The way around stays: the cursor offers the ride and its one attack, and that is made.
        offer = Look(table.Rider); Order();
        table.Check(!offer.Full && !offer.Step && struckRider == 1 && struckMount == offer.Mount && Table.Walked(table.Mount) > 0, "the ride is offered, made and paid");
    }

    [Scenario("The step cursor after an attack: over the ground the pair rides again, also when the mouse crossed somebody during the attack", "straight back to the ground", "over somebody else during the attack", "from the ground over somebody during the attack")]
    static void Cursor(string kind) => Cursors(kind, true);

    [Scenario("The same on foot", "straight back to the ground", "over somebody else during the attack", "from the ground over somebody during the attack")]
    static void CursorOnFoot(string kind) => Cursors(kind, false);

    private static void Over(UnitEntityData unit) => Table.Input(() =>
    {
        Game.Instance.DefaultPointerController.Set("PointerOn", unit?.View.gameObject).Set("WorldPosition", unit == null ? new Vector3(table.Walker.Position.x, 0, 5) : unit.Position);
        Kingmaker.PubSubSystem.EventBus.RaiseEvent<Kingmaker.PubSubSystem.IMouseHoverHandler>(one => one.OnHoverObjectChanged(null, unit?.View.gameObject));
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

    [Scenario("The ground limit is kept for the rider of a live pair only; after a dismount in the same turn the game does what it does for anybody on foot", "a pair", "dismounted in this turn", "never mounted")]
    static void Dismounted(string kind)
    {
        Meet(kind != "never mounted", kind == "a pair" ? -0.3f : 1);
        table.Mount.Body.AdditionalLimbs.Clear();
        table.Rider.Stats.BaseAttackBonus.BaseValue = 1;
        if (kind.StartsWith("dismounted")) { table.World.Dismount(table.Rider); table.Frames(5); table.Check(!table.Riding, "the rider is on foot"); }
        if (kind != "a pair") { table.Moves(enemy, table.Rider.Position.x + Reach - 0.3f, table.Rider.Position.z); table.Frames(3); }
        table.Check(table.Turn.Unit == table.Rider, "it is still the rider's turn");
        var other = table.World.Enemy("Other", 0, 9);
        Ground.OverWindow = false;
        Runner.Measured("before: " + Foot);
        Over(enemy); table.Frames(3);
        Table.Input(() => { table.Check(!table.Turn.IgnoreClick(), "the click is taken"); new Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler().OnClick(enemy.View.gameObject, enemy.Position, 0); });
        Table.Input(() => table.Check(!table.Rider.Commands.Empty, "the order runs"));
        Over(null); Over(other);
        Table.Input(() => table.Check(!table.Rider.Commands.Empty, "the order still runs"));
        Over(null);
        table.Seconds(5);
        table.Check(Struck(table.Rider) == 1, "the rider strikes");
        var limit = table.Turn.CurrentMovementLimit;
        Runner.Measured("back over the ground: the limit is " + limit + "; " + Foot);
        // After a dismount it is the rider who walks.
        var feet = table.Riding ? table.Mount : table.Rider; var at = feet.Position; var walked = table.Came(feet);
        table.ClickGround(at.x, at.z + 5); table.Seconds(4);
        walked = table.Came(feet) - walked;
        Runner.Measured("the next order on the ground: " + walked.ToString("F3") + " m; " + Foot);
        if (kind == "a pair") table.Check(limit != TurnController.MovementLimit.FiveFootStep && walked > 4.5f && Table.Walked(table.Mount) > 0, "the pair rides and pays");
        else table.Check(limit == TurnController.MovementLimit.FiveFootStep && Math.Abs(walked - Step) < 0.01f && Table.Walked(table.Rider) == paidBefore, "the game's own limit, a step");
    }
    private static float paidBefore;
    private static string Foot { get { paidBefore = Table.Walked(table.Rider); return Budgets; } }

    // ---- What an order that did not come to its end leaves ----

    // Whose way the game marks on the ground: it shows a unit's pointer for that unit's own running walk only (ClickPointerManager.Update).
    private static UnitEntityData friend;
    // What the game's own pointer manager shows after its own update of this frame: whose pointers are visible, each where its owner is going.
    private static string Pointers
    {
        get
        {
            var shown = Kingmaker.UI.ClickPointerManager.Instance.UnitMarks.Where(mark => mark.Value.IsVisible).ToArray();
            foreach (var mark in shown)
            {
                var walk = Table.Orders(mark.Key).OfType<Kingmaker.UnitLogic.Commands.UnitMoveTo>().FirstOrDefault(one => one.ShowTargetMarker && !one.IsFinished);
                table.Check(walk != null, "a pointer is shown for somebody who is not going anywhere");
                table.Check(walk.IsStarted == false || (mark.Value.transform.localPosition - walk.Target).magnitude < 0.01f, "the pointer is at " + mark.Value.transform.localPosition + ", the walk goes to " + walk.Target);
            }
            return Names(shown.Select(mark => mark.Key));
        }
    }
    private static string Names(System.Collections.Generic.IEnumerable<UnitEntityData> units) => string.Join(", ", units.Select(unit => unit == table.Rider ? "Rider" : unit == table.Mount ? "Animal" : unit == friend ? "Friend" : "?").OrderBy(name => name).ToArray());
    private static string Marked => string.Join(", ", Game.Instance.State.Units.Where(unit => Table.Orders(unit).OfType<Kingmaker.UnitLogic.Commands.UnitMoveTo>().Any(walk => walk.ShowTargetMarker)).Select(unit => unit == table.Rider ? "Rider" : unit == table.Mount ? "Animal" : unit == friend ? "Friend" : "?").OrderBy(name => name).ToArray());

    [Scenario("An attack after a step, or a step on the ground, that does not come to its end: the pointer on the ground is free again, nothing is paid twice, no mark of the pair stays, and another member of the party keeps their own way",
        "Stop at once", "Stop on the way", "the enemy dies at once", "the enemy dies on the way", "the other of the pair is selected on the way", "the step key is released on the way",
        "on foot, Stop at once", "on foot, Stop on the way", "on foot, the enemy dies on the way", "on foot, the step key is released on the way")]
    static void Recovered(string kind)
    {
        var mounted = !kind.StartsWith("on foot"); var key = kind.Contains("key");
        Meet(mounted, 1);
        friend = table.Companion("Friend", -6, -6);
        var far = new Vector3(-6, 0, -30); var walk = new Kingmaker.UnitLogic.Commands.UnitMoveTo(far, 0.3f);
        Table.Input(() => friend.Commands.Run(walk)); table.Frames(2);
        Ground.OverWindow = false;
        Over(null); table.Frames(3);
        var ground = table.Turn.CurrentMovementLimit;
        table.Check(Marked == "Friend" && Pointers == "Friend", "only the friend's way is marked: " + Marked + "; shown: " + Pointers);
        var x = table.Walker.Position.x;
        if (key) { Key(table, true); table.ClickGround(x + 2.2f, 0); }
        else
        {
            Over(enemy); table.Frames(3);
            Table.Input(() => { table.Check(!table.Turn.IgnoreClick(), "the click is taken"); new Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler().OnClick(enemy.View.gameObject, enemy.Position, 0); });
        }
        var during = table.Turn.CurrentMovementLimit;
        table.Frames(1);
        if (kind.Contains("on the way")) table.Until(() => table.Came(table.Walker) > 0.3f, 2, "on the way");
        var marked = Marked + "; shown: " + Pointers;
        if (kind.Contains("Stop")) table.Stop();
        else if (kind.Contains("dies")) Table.Input(() => enemy.Descriptor.State.Set("LifeState", Kingmaker.UnitLogic.UnitLifeState.Dead).Set("IsFinallyDead", true));
        else if (key) Table.Input(() => Game.Instance.TurnBasedCombatController.Call("ModifyMovementLimitOff"));
        else table.Select(table.Mount);
        if (!key) Over(null);
        // Selecting the other one interrupts nothing: the step and both attacks are made.
        table.Seconds(kind.Contains("selected") ? 9 : 4);
        // The limit of the one who is selected is the one the player sees.
        var after = (kind.Contains("selected") ? Restart.Partner : table.Turn).CurrentMovementLimit;
        Runner.Measured("limit on the ground " + ground + ", during the order " + during + " (marked: " + marked + "), afterwards " + after + " (marked: " + Marked + "; shown: " + Pointers + "); came " + table.Came(table.Walker).ToString("F3") +
            " m, blows " + Struck(table.Rider) + "; paid: " + Budgets);
        table.Check(Struck(table.Rider) == (kind.Contains("selected") ? 3 : 0), "blows as the order came to its end or not");
        // What the animal does by this order is the same whoever is looked at meanwhile: after its step all its attacks, a whole turn paid.
        if (kind.Contains("selected")) table.Check(Struck(table.Mount) == 2 && Table.Walked(table.Mount) == 3 && Table.Standard(table.Mount) == 6, "the animal made " + Struck(table.Mount) + " attacks, paid: " + Budgets);
        table.Check(table.Idle && Marked == "Friend" && Pointers == "Friend", "no order and no mark of the pair is left: " + Marked + ", " + table.State());
        float walked = Table.Walked(table.Walker), acted = Table.Standard(table.Rider), stepped = (mounted ? Restart.Partner : table.Turn).MetersMovedByFiveFootStep, came = table.Came(table.Walker);
        // On foot the game keeps the enemy's step for the ground, and has walked a first bit of it before it takes the Stop.
        if (mounted) table.Check(after == ground, "the limit on the ground is what it was");
        table.ClickGround(table.Walker.Position.x, 5); table.Frames(2);
        marked = Marked + "; shown: " + Pointers;
        table.Seconds(4);
        came = table.Came(table.Walker) - came;
        Runner.Measured("the next order on the ground (marked: " + marked + "): " + came.ToString("F3") + " m; paid: " + Budgets);
        if (stepped == 0) table.Check(came > 4.5f && Table.Walked(table.Walker) > walked, "it goes all the way and is paid");
        else table.Check(Math.Abs(came + stepped - Step) < 0.06f && Table.Walked(table.Walker) == walked, "the rest of the step, for nothing");
        table.Check(Table.Standard(table.Rider) == acted, "no standard action is paid");
        table.Check(!walk.IsFinished && friend.Commands.Raw.Contains(walk) && walk.Target == far && Marked == "Friend" && Pointers == "Friend", "the friend's way is untouched");
    }

    [Scenario("An attack that is stopped before its first blow has paid for nothing: the cursor offers the same full attack again, and it is made", "at once", "on the way", "at once, animal first", "on foot, on the way")]
    static void OfferedAgain(string kind)
    {
        Meet(!kind.StartsWith("on foot"), 1, kind.EndsWith("animal first"));
        var first = Look(table.Rider);
        Table.Input(() => { table.Check(!table.Turn.IgnoreClick(), "the click is taken"); new Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler().OnClick(enemy.View.gameObject, enemy.Position, 0); });
        table.Frames(1);
        if (kind.Contains("on the way")) table.Until(() => table.Came(table.Walker) > 0.3f, 2, "on the way");
        table.Stop(); table.Seconds(2);
        table.Check(Struck(table.Rider) == 0 && Table.Standard(table.Rider) == 0 && Table.Walked(table.Walker) == 0, "nothing was paid");
        var again = Look(table.Rider);
        table.Check(again.Full && first.Full && again.Step && again.Rider == first.Rider && again.Mount == first.Mount, "the same is offered again");
        Order();
        table.Check(struckRider == again.Rider && struckMount == again.Mount, "and made");
        Over(null); table.Frames(3); Look(table.Rider);
        table.Check(!table.Turn.ActionsStates.Standard.CanUse && !table.Turn.ActionsStates.Move.CanUse, "and then no action is shown as free");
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
        var animal = kind.StartsWith("the animal");
        if (animal) { table.Select(table.Mount); table.Frames(1); }
        // With the key for a step held, what the game now offers the selected one on the ground is read before the click.
        string Offered() { Key(table, true); var offer = OnGround(table, animal); Key(table, false); return offer; }
        var before = Offered();
        table.Check(before.StartsWith("a step"), "the step is offered: " + before);
        StepTo(table, x + 9, 0);
        var came = table.Came(table.Mount);
        var left = Restart.StepLeft(table);
        var after = Offered();
        var told = table.Warnings.Count;
        var taken = StepTo(table, x + 18, 0);
        Runner.Measured(kind + ": offered " + before + "; came " + came + "; left by the counter " + (left.Key * 1000).ToString("F3") + " mm, by the places " + (left.Value * 1000).ToString("F3") + " mm; then offered " + after +
            "; the next order: taken " + taken + ", went " + (table.Came(table.Mount) - came) + ", " + (table.Warnings.Count > told ? table.Warnings.Last() : "nothing said") + "; feedback: " + Restart.LastFeedback);
        table.Check(after.EndsWith(" 0.0000 m") && Restart.LastFeedback.Contains("no movement available"), "there is no way left to offer, and the order is refused for that: " + after);
        if (animal) table.Check(after.Contains("a step left: False"), "the selected animal is shown no step: " + after);
        table.Check(came > Step - 0.002f && came <= Step + 0.0005f, "a whole step: " + came);
        table.Check(table.Came(table.Mount) == came && table.Idle && Table.Walked(table.Mount) == 0, "then nobody moves, waits or pays: " + table.State());
    }

    // What the turn that the game reads for the selected one offers on the ground.
    private static string OnGround(Table table, bool animal)
    {
        var context = animal ? Restart.Partner : table.Turn;
        return (context.EnabledFiveFootStep ? "a step" : "a ride") + " (limit " + context.CurrentMovementLimit + ", a step left: " + context.HasFiveFootStep() + "); the animal can go " + Restart.Partner.GetRemainingMovementRange(true, false).ToString("F4") + " m";
    }

    // Places are floats: the farther from the middle of the map, the coarser the steps in which a unit moves. This measures what that leaves of
    // whole steps made with the game's own movement and the product's own bound, and what becomes of the next order.
    [Scenario("What a whole step leaves over far from the middle of a map, and what the next order does", "0", "500", "1000", "1500", "2000", "3000", "4000", "6000", "8000")]
    static void Far(string metres)
    {
        const int trials = 60;
        UnitEntityData enemy;
        var table = Fight(true, out enemy);
        int open = 0, refused = 0, empty = 0, moved = 0; float nominal = 0, physical = 0, left = 0, most = 0;
        var far = float.Parse(metres);
        for (var trial = 0; trial < trials; trial++)
        {
            table.TurnOf(enemy);
            table.Moves(table.Mount, far + 0.37f + trial * 1.713f, trial * 0.619f); table.Frames(3);
            table.TurnOf(table.Rider);
            // Sixty directions, and as many lengths of the last frame.
            var angle = trial * Math.PI / 30 + 0.1; var at = table.Mount.Position;
            float x = at.x + 9 * (float)Math.Cos(angle), z = at.z + 9 * (float)Math.Sin(angle);
            StepTo(table, x, z);
            var state = Restart.StepLeft(table);
            nominal = Math.Max(nominal, state.Key); physical = Math.Max(physical, state.Value);
            if (Math.Min(state.Key, state.Value) > 0) open++;
            left = Math.Max(left, Math.Min(state.Key, state.Value));
            var came = table.Came(table.Mount);
            table.WalkByMap(x + (x - at.x), z + (z - at.z)); table.Seconds(1.5);
            var more = table.Came(table.Mount) - came;
            if (Restart.LastFeedback.Contains("no movement available")) refused++; else if (more == 0) empty++; else moved++;
            most = Math.Max(most, more);
            table.Check(table.Idle && Table.Walked(table.Mount) == 0, "nobody waits or pays: " + table.State());
        }
        Runner.Measured(metres + " m out, " + trials + " steps: left open " + open + ", at most " + (nominal * 1000).ToString("F3") + " mm by the counter and " + (physical * 1000).ToString("F3") +
            " mm by the places, for a move " + (left * 1000).ToString("F3") + " mm; the next order: refused " + refused + ", begun and ended without a move " + empty + ", moved " + moved + " (at most " + (most * 1000).ToString("F3") + " mm)");
        table.Check(refused + empty + moved == trials, "every order is accounted for");
    }
}
