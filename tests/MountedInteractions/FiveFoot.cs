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
        // The game's cursor stands on one attack, and its way ends in reach; and how long that way is.
        public bool OneAttack, Arrives;
        public float Way;
        public int Rider, Mount;
        public TurnController.MovementLimit Shown, Walker;
        public override string ToString() => "the cursor offers " + (Full ? "a full attack" : "one attack") + (!Needed ? " from here" : Step ? " after a step" : " after a ride") + ": rider " + Rider + ", animal " + Mount + "; limit shown " + Shown + ", walker's " + Walker + "; the cursor's way " + Way.ToString("F3") + " m" + (Arrives ? "" : ", not into reach");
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
        return Seen(by);
    }

    private static Offer Seen(UnitEntityData by)
    {
        var context = by == table.Mount && table.Riding ? Restart.Partner : table.Turn;
        var walker = Restart.Walks(table);
        var offer = new Offer { Shown = context.CurrentMovementLimit, Walker = walker.CurrentMovementLimit, Full = context.EnabledFullAttack, Step = walker.CurrentMovementLimit == TurnController.MovementLimit.FiveFootStep,
            Needed = Kingmaker.Utility.GeometryUtils.MechanicsDistance(table.Walker.Position, enemy.Position) > Reach + Longer(by) + 0.001f };
        offer.Rider = Table.Standard(table.Rider) > 0 ? 0 : by == table.Mount ? 0 : offer.Full ? 3 : 1;
        offer.Mount = !table.Riding || Table.Standard(table.Mount) > 0 ? 0 : by == table.Mount ? offer.Full ? 2 : 1 : !offer.Needed && !Rode || offer.Needed && offer.Step ? 2 : 1;
        offer.OneAttack = (int)context.Get("m_CurrentSmartCursorIndex") >= 0 && Convert.ToInt32(context.Get("m_AttackMode")) == 0;
        offer.Arrives = Kingmaker.TurnBasedMode.PathVisualizer.Instance.IsCurrentPathForPoint(context.Unit.Position, context.ActionsStates.ApproachPoint, context.ActionsStates.ApproachRadius);
        offer.Way = (float)Kingmaker.TurnBasedMode.PathVisualizer.Instance.Get("m_TotalPathLength");
        Runner.Measured("before: " + offer + "; paid: " + Budgets);
        return offer;
    }
    // How much farther the one who is ordered reaches than the pair's rider: the animal is larger.
    private static float Longer(UnitEntityData by) => by == table.Mount && table.Riding ? table.Mount.GetFirstWeapon().AttackRange.Meters - table.Rider.GetFirstWeapon().AttackRange.Meters : 0;
    private static bool Rode => Table.Walked(table.Mount) > 0;

    // The click on the enemy as the game takes it, and the order to its end.
    private static int struckRider, struckMount; private static float came;
    // What the animal's Move had cost before the first blow: with the blow the game itself rounds a ride begun up to the whole Move.
    private static float ridePaid;
    // Where the animal stood after each frame of the order.
    private static readonly System.Collections.Generic.List<Vector3> stood = new System.Collections.Generic.List<Vector3>();
    // What the one who walked had paid for movement after each frame, until somebody paid for a blow.
    private static readonly System.Collections.Generic.List<float> due = new System.Collections.Generic.List<float>();
    // With the animal selected the game's way for the cursor is the animal's own, and the order walks it as it was shown. When the mouse leaves for
    // a window right after the click that way is gone, and the animal's is searched anew, as the pair's always is for the rider.
    private static void Order(bool mouseLeaves = false, double seconds = 6)
    {
        int rider = Struck(table.Rider), mount = Struck(table.Mount); var metres = table.Came(table.Walker); Taken = false; var told = table.Warnings.Count;
        Table.Input(() => { if (table.Turn.IgnoreClick()) return; Taken = true; new Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler().OnClick(enemy.View.gameObject, enemy.Position, 0); if (mouseLeaves) Ground.MouseToWindow(); });
        ridePaid = Table.Walked(table.Mount); stood.Clear(); stood.Add(table.Walker.Position); due.Clear(); due.Add(Table.Walked(table.Walker));
        for (var frames = (int)Math.Ceiling(seconds / GameWorld.FrameSeconds); frames > 0; frames--) { table.Frames(1); stood.Add(table.Walker.Position); if (Table.Standard(table.Mount) == 0 && Table.Standard(table.Rider) == 0) { ridePaid = Table.Walked(table.Mount); due.Add(Table.Walked(table.Walker)); } }
        struckRider = Struck(table.Rider) - rider; struckMount = Struck(table.Mount) - mount; came = table.Came(table.Walker) - metres;
        Runner.Measured("the click was " + (Taken ? "taken" : "dropped") + "; then: came " + came.ToString("F3") + " m, rider " + struckRider + " blows, animal " + struckMount + "; paid: " + Budgets +
            (table.Warnings.Count > told ? "; told: " + string.Join(" | ", table.Warnings.Skip(told).ToArray()) : ""));
        table.Check(table.Idle, "no order is left");
    }

    [Scenario("What is offered to the one who is ordered is what both make, whoever of the two is selected and whoever of them rolled the higher initiative",
        "rider: in reach", "rider: a step away", "rider: at the edge of a step", "rider: just beyond the shown step", "rider: just beyond the shown step, the way's start twice", "rider: a ride away", "rider: after a step", "rider: after a ride",
        "animal: in reach", "animal: a step away", "animal: at the edge of a step", "animal: a ride away", "animal: after a step", "animal: after a ride", "animal: a step around a corner", "animal: a step around a corner, a long frame", "animal: a step around a corner at the end of a frame", "animal: a step around a corner at the end of a frame, the way's start twice", "rider: a step around a corner", "animal: a ride around a corner", "rider: a corner just beyond the shown step", "rider: a corner just beyond the shown step, a long frame", "rider: a detour of 2 mm less than a step, a long frame", "animal: a tenth of a step left, 10 cm to go", "animal: a tenth of a step left, 10 cm to go, the way's start twice",
        "rider: in reach, animal first", "rider: a step away, animal first", "rider: at the edge of a step, animal first", "rider: a ride away, animal first", "rider: after a step, animal first", "rider: after a ride, animal first",
        "animal: in reach, animal first", "animal: a step away, animal first", "animal: at the edge of a step, animal first", "animal: a ride away, animal first", "animal: after a step, animal first", "animal: after a ride, animal first")]
    static void Offered(string kind)
    {
        Meet(true, kind.Contains("a step away") ? 1 : kind.Contains("the edge") ? 1.6f : kind.Contains("just beyond") || kind.Contains("a detour") ? 2.1f : kind.Contains("ride away") ? 5 : kind.Contains("10 cm") ? 0.1f : -0.3f, kind.EndsWith("animal first"));
        var by = kind.StartsWith("rider") ? table.Rider : table.Mount; var x = table.Walker.Position.x; var tenth = kind.Contains("a tenth");
        if (tenth) { Key(table, true); StepTo(table, x, 2.032f); Key(table, false); table.Moves(enemy, enemy.Position.x + Longer(by), table.Walker.Position.z); table.Frames(2); Runner.Measured("of the step " + (Step - Restart.Partner.MetersMovedByFiveFootStep).ToString("F3") + " m are left"); }
        Ground.StartTwice = kind.Contains("start twice");
        var bends = kind.Contains("a corner");
        // The way leads ahead, to a corner, and there by a right angle to the enemy; 2.15 m in all until the animal can strike, 1.6 m until the rider can (whose step is offered no farther than that), 15.1 m for the ride.
        // Just beyond the shown step the rider keeps all attacks for a ride of 2.2 m. At 9 m/s a frame of 80 ms ends one centimetre before the blow, and the next one 0.57 m beyond a step.
        var beyond = kind.Contains("just beyond");
        if (bends) Behind(kind.Contains("end of a frame") ? 1.016f : beyond ? 0.7f : 0.5f, kind.Contains("a ride") ? 15.1f : beyond ? 2.2f : by == table.Mount ? 2.15f : 1.6f, by);
        if (kind.Contains("long frame")) { GameWorld.FrameSeconds = 0.08f; table.Mount.View.AgentASP.MaxSpeedOverride = beyond ? 9 : 8.128f; }
        if (by == table.Mount && !kind.Contains("after") && !tenth && !bends) { table.Moves(enemy, enemy.Position.x + Longer(by), 0); table.Frames(2); }
        if (kind.Contains("after a step")) { Key(table, true); StepTo(table, x, 2.2f); Key(table, false); table.Moves(enemy, enemy.Position.x, 2.2f); table.Frames(2); }
        else if (kind.Contains("after a ride")) { table.WalkByMap(x, 4); table.Seconds(2); table.WalkByMap(x, 0); table.Seconds(2); }
        var detour = kind.Contains("a detour");
        if (detour) { GameWorld.FrameSeconds = 0.08f; table.Mount.View.AgentASP.MaxSpeedOverride = 8.128f; }
        var offer = Look(by); var step = Restart.Partner.MetersMovedByFiveFootStep;
        // After the hover something stands on the way. A corner after 0.33 m, and the place for the blow after 2.284 m: one of the long frames ends 3 mm before it.
        if (detour) Detour(0.33f, 2.284f);
        Order();
        table.Check(Taken && struckRider == offer.Rider && struckMount == offer.Mount, "offered " + offer.Rider + " and " + offer.Mount + ", made " + struckRider + " and " + struckMount);
        var stepped = Restart.Partner.MetersMovedByFiveFootStep - step;
        table.Check(offer.Needed == came > 0.01f && (offer.Needed && offer.Step) == (stepped > 0.01f), "it stands, steps or rides as offered: " + came + " m, of its step " + stepped + " m");
        table.Check(!offer.Needed || offer.Step || Table.Walked(table.Mount) > 0, "a ride is paid");
        // A promised full attack after a ride: the ride ends at the first place for the blow or at most 2 cm behind it if the frame is a long one, and each of its metres is paid.
        if (beyond || detour) table.Check(Math.Abs(ridePaid - came / table.Mount.View.AgentASP.MaxSpeed) < 0.002f && (!kind.Contains("long frame") || came >= (detour ? 2.2839f : 2.1499f) && came <= (detour ? 2.3045f : 2.1705f)),
            "came " + came.ToString("F4") + " m for " + ridePaid.ToString("F4") + " s");
        if (detour) table.Check(offer.Needed && offer.Full && !offer.Step && offer.Rider == 3 && offer.Mount == 1, "all the rider's attacks after a ride are offered: " + offer);
        if (!bends) return;
        // What has to be offered here is said without asking the cursor, and the way is the one around the corner: to it, no metre past it, and then to the side.
        var rides = kind.Contains("a ride");
        table.Check(offer.Needed && offer.Step == !(rides || beyond) && offer.Full == !rides && offer.Rider == (by == table.Rider ? 3 : 0) && offer.Mount == (rides || beyond ? 1 : 2), "what is offered around the corner: " + offer);
        PassesTheCorner();
        if (rides) Exact(0.5f, table.Walker.Position.z);
    }

    // The enemy around a right angle: so far ahead, then to the side, as many metres in all until the blow.
    private static void Behind(float ahead, float metres, UnitEntityData by)
    {
        var from = table.Walker.Position; var corner = new Vector3(from.x + ahead, 0, from.z);
        table.Moves(enemy, corner.x, corner.z + metres - ahead + Reach + Longer(by)); table.Frames(2);
        Ground.Barrier = (start, end) => start.x < corner.x - 0.01f && Math.Abs(end.z - corner.z) > 0.01f ? 0.05f : (float?)null;
        Ground.Around = corner;
    }

    // The way to the enemy leads by a corner, so far from here, and is so long in all until the rider's blow.
    private static void Detour(float first, float metres)
    {
        var from = table.Walker.Position; from.y = 0; var straight = enemy.Position.x - from.x; var then = metres - first + Reach + 0.05f;
        var along = (straight * straight + first * first - then * then) / (2 * straight); var corner = new Vector3(from.x + along, 0, from.z + (float)Math.Sqrt(first * first - along * along));
        Ground.Barrier = (start, end) => (start - from).magnitude < 0.01f && (end - corner).magnitude > 0.01f ? 0.05f : (float?)null;
        Ground.Around = corner;
    }

    private static void PassesTheCorner()
    {
        var corner = Ground.Around.Value; var first = stood[0]; var last = stood.Last();
        Func<Vector3, float> off = at => new Vector2(at.x - corner.x, at.z - corner.z).magnitude;
        var nearest = stood.Min(off); var aside = stood.Max(at => Math.Min(Math.Abs(at.z - first.z), Math.Abs(at.x - corner.x)));
        Runner.Measured("the corner lies " + (corner.x - first.x).ToString("F3") + " m ahead; the animal came within " + (nearest * 1000).ToString("F2") + " mm of it, was never farther than " + (aside * 1000).ToString("F2") + " mm off both legs, and went on " + off(last).ToString("F3") + " m");
        var turned = false; var ordered = true;
        for (var n = 1; n < stood.Count; n++)
        {
            var at = stood[n]; var from = stood[n - 1];
            ordered &= turned ? Math.Abs(at.x - corner.x) < 0.001f && at.z >= from.z - 0.0001f : at.x >= from.x - 0.0001f && at.x <= corner.x + 0.001f && Math.Abs(at.z - first.z) < 0.001f;
            turned |= off(at) < 0.001f;
        }
        table.Check(turned && ordered && last.z - corner.z > 0.1f, "the animal goes to the corner, turns there and goes on along the second leg, in this order");
    }

    // What a ride from rest costs until the blow at its end: each leg but the last its metres at the mover's speed, the last whole frames,
    // and all together no more than the one Move. No frame is paid for nothing, and none is free.
    private static void Exact(params float[] legs)
    {
        var speed = table.Mount.View.AgentASP.MaxSpeed; var frame = speed * GameWorld.FrameSeconds;
        var seconds = legs.Take(legs.Length - 1).Sum() / speed + (float)Math.Ceiling(legs.Last() / frame - 0.001f) * GameWorld.FrameSeconds;
        table.Check(Math.Abs(ridePaid - Math.Min(3, seconds)) < 0.002f, "a ride of " + string.Join(" + ", legs.Select(leg => leg.ToString("F3")).ToArray()) + " m costs " + Math.Min(3, seconds).ToString("F3") + " s, paid " + ridePaid.ToString("F3"));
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
        "nothing changed", "a wall with a way around", "a wall with a way around, animal first", "a wall with a way around that is taken away again", "a wall", "a wall that is taken away again",
        "animal: nothing changed", "animal: a wall with a way around", "animal: a wall with a way around, animal first", "animal: a wall with a way around that is taken away again", "animal: a wall", "animal: a wall that is taken away again", "animal: a wall, and the way is walked as shown")]
    static void Stale(string kind)
    {
        Meet(true, 1, kind.EndsWith("animal first"));
        var by = Ordered(ref kind);
        var x = table.Walker.Position.x;
        var offer = Look(by);
        table.Check(offer.Full && offer.Needed && offer.Step, "a full attack after a step is offered");
        if (kind.StartsWith("a wall with")) table.Wall(x + 0.4f, 1.5f);
        else if (kind.StartsWith("a wall")) Ground.Barrier = (from, to) => to.x > x + 0.3f ? (x + 0.3f - from.x) / (to.x - from.x) : (float?)null;
        table.Frames(1);
        var shown = kind.EndsWith("as shown");
        Order(by == table.Mount && !shown);
        if (kind == "nothing changed" || shown) { table.Check(struckRider == offer.Rider && struckMount == 2 && came > 0.9f && came < 1.1f, "the step and every full attack that was offered"); return; }
        table.Check(Taken && came == 0 && struckRider == 0 && struckMount == 0 && Table.Walked(table.Mount) == 0 && Table.Standard(table.Mount) == 0 && Table.Walked(table.Rider) == 0 && Table.Standard(table.Rider) == 0 &&
            Restart.Partner.MetersMovedByFiveFootStep == 0, "nobody moves, strikes or pays");
        table.Check(table.Warnings.Last().Contains(kind.StartsWith("a wall with") ? "longer than the rest" : "no way to the enemy"), "the player is told why");
        if (kind.EndsWith("again")) table.NoWall();
        // The mouse has not moved.
        table.Frames(3);
        offer = Look(by);
        Order();
        if (kind == "a wall") table.Check(came == 0 && struckRider == 0 && Table.Walked(table.Mount) == 0 && Table.Standard(table.Rider) == 0, "without a way it stays refused");
        else if (kind.EndsWith("again")) table.Check(offer.Step && struckRider == offer.Rider && struckMount == 2, "the step is offered and made");
        else table.Check(!offer.Full && !offer.Step && came > Step && struckRider == offer.Rider && struckMount == offer.Mount && Table.Walked(table.Mount) > 0 && Restart.Partner.MetersMovedByFiveFootStep == 0, "the ride is offered, made and paid");
    }

    // Who is ordered by this kind. The animal reaches farther than the pair's rider, so the enemy stands that much farther off.
    private static UnitEntityData Ordered(ref string kind)
    {
        if (!kind.StartsWith("animal: ")) return table.Rider;
        kind = kind.Substring("animal: ".Length);
        return OfAnimal();
    }
    private static UnitEntityData OfAnimal() { table.Moves(enemy, enemy.Position.x + Longer(table.Mount), 0); table.Frames(2); return table.Mount; }

    [Scenario("One attack after a ride is offered: when the animal cannot go that far for this order, at its mover's speed and with the limit chosen on the ground, the order is refused before anybody moves or pays",
        "rider: nothing changed", "rider: slower after the hover", "rider: one action chosen, near enough", "rider: one action chosen, too far for it", "rider: one action chosen, and the animal has no other", "rider: one action chosen, and the animal has one tick, near enough", "rider: one action chosen, and the animal has one tick, and a corner in it",
        "animal: nothing changed", "animal: slower after the hover", "animal: at half speed after the hover, its attack would go for the way", "animal: at 0.55 of the speed after the hover, one Move is enough",
        "animal: at 0.53 of the speed after the hover, the way's start twice, enough", "animal: at half speed after the hover, the way's start twice", "rider: at 0.27 of the speed after the hover, the way's start twice, enough",
        "animal: half a second ridden before, enough", "animal: half a second ridden before, a save loaded, enough",
        "animal: half a second ridden before, half speed after the hover", "animal: half a second ridden before, a save loaded, half speed after the hover")]
    static void Ridden(string kind)
    {
        var chosen = kind.Contains("chosen"); var last = kind.EndsWith("no other") || kind.Contains("one tick"); var tick = kind.Contains("one tick");
        if (tick) GameWorld.FrameSeconds = 0.08f;
        Meet(true, kind.Contains("too far") ? 20 : tick ? 0.18f : last ? 5 : 8);
        // One tick of 80 ms carries the animal 0.203 m, but not around a corner: it ends there.
        if (tick) table.Mount.View.AgentASP.MaxSpeedOverride = 2.54f;
        if (kind.EndsWith("corner in it")) Behind(0.1f, 0.18f, table.Rider);
        if (last) { table.Mount.Descriptor.State.AddCondition(Kingmaker.UnitLogic.UnitCondition.Staggered); table.Frames(2); }
        Ground.StartTwice = kind.Contains("start twice");
        if (kind.Contains("ridden before"))
        {
            table.ClickGround(table.Walker.Position.x + 2.54f, 0); table.Seconds(3);
            table.Moves(enemy, table.Walker.Position.x + Reach + 8, 0); table.Frames(2);
            if (kind.Contains("loaded")) Restart.ReloadMovement(table);
            Runner.Measured("before the hover: " + Budgets);
            table.Check(Math.Abs(Table.Walked(table.Mount) - 0.5f) < 0.06f, "half a second of the animal's Move is spent");
        }
        var by = Ordered(ref kind); var ridden = Table.Walked(table.Mount);
        if (chosen)
        {
            Ground.OverWindow = false; Over(null); table.Frames(2);
            for (var click = 0; click < 3 && table.Turn.CurrentMovementLimit != TurnController.MovementLimit.OneAction; click++) { Table.Input(() => Game.Instance.TurnBasedCombatController.ChangeCursorAction()); table.Frames(2); }
            table.Check(table.Turn.CurrentMovementLimit == TurnController.MovementLimit.OneAction, "right-clicks on the ground choose one action");
            // The game's preview of the way on the ground asks whose limit counts in every frame; the table draws none.
            table.Check(Restart.Walks(table).CurrentMovementLimit == TurnController.MovementLimit.OneAction, "and the animal takes that choice over");
        }
        var offer = Look(by);
        // So near, the cursor offers the step first; the player's right-click on the enemy chooses the ride.
        for (var click = 0; tick && click < 6 && (offer.Step || offer.Full); click++) { Table.Input(() => Game.Instance.TurnBasedCombatController.ChangeCursorAction()); table.Frames(3); offer = Seen(by); }
        table.Check(offer.Needed && !offer.Full && !offer.Step, "one attack after a ride is offered: " + offer);
        if (kind.Contains("slower")) Pace(0.2f); else if (kind.Contains("half speed")) Pace(0.5f); else if (kind.Contains("0.55")) Pace(0.55f); else if (kind.Contains("0.53")) Pace(0.53f); else if (kind.Contains("0.27")) Pace(0.27f);
        Runner.Measured("the animal moves at " + table.Mount.View.AgentASP.MaxSpeed.ToString("F3") + " m/s, limit for its order " + Restart.Walks(table).CurrentMovementLimit + "; the game counts " + Restart.Partner.GetRemainingMovementRange(true, false).ToString("F3") + " m for it");
        Order(false, kind.Contains("0.27") ? 8 : 6);
        Runner.Measured("decision: " + Restart.LastRefusal);
        if (kind.Contains("nothing") || kind.Contains("near") || kind.Contains("enough")) table.Check(Taken && struckRider == offer.Rider && struckMount == (tick || kind.Contains("0.27") ? 0 : offer.Mount) && Table.Walked(table.Mount) > ridden, "the ride is made and paid");
        else table.Check(Taken && came == 0 && struckRider == 0 && struckMount == 0 && Table.Walked(table.Mount) == ridden && Table.Standard(table.Mount) == 0 && Table.Walked(table.Rider) == 0 && Table.Standard(table.Rider) == 0 &&
            table.Warnings.Last().Contains(by == table.Mount ? "no action left to attack" : "longer than the mount can go"), "nobody moves, strikes or pays, and the player is told");
    }

    [Scenario("An enemy farther off than one Move: who rides or walks there has paid with the Standard action and does not strike, mounted as on foot; the rider, who paid nothing, strikes",
        "on foot: one and a third Moves", "animal: just within one Move", "animal: just within one Move, 60 frames a second", "animal: just within one Move, 33 ms a frame", "animal: just within one Move, 15 frames a second", "animal: just within one Move, the way's start twice", "animal: just within one Move, the way's start twice, 33 ms a frame", "animal: just beyond one Move", "animal: just within one Move, the way ends with the reach", "animal: just within one Move, a corner 8 cm before the blow", "animal: one and a third Moves", "animal: one and a third Moves, animal first", "rider: one and a third Moves", "rider: one and a third Moves, animal first")]
    static void Farther(string kind)
    {
        var walks = kind.StartsWith("on foot"); var within = kind.Contains("within");
        GameWorld.FrameSeconds = kind.Contains("33 ms") ? 0.033f : kind.Contains("a corner") ? 15.12f / 5.08f / 60 : kind.Contains("60 frames") ? 1 / 60f : kind.Contains("15 frames") ? 1 / 15f : 0.05f;
        Meet(!walks, walks ? 12 : within ? 15.1f : kind.Contains("beyond") ? 15.4f : 20, kind.EndsWith("animal first"));
        var by = kind.StartsWith("animal") ? OfAnimal() : table.Rider;
        Ground.StartTwice = kind.Contains("start twice");
        if (kind.Contains("ends with the reach") || kind.Contains("a corner")) Ground.Inset = 0.01f;
        // The sixtieth whole frame ends 12 cm before the end of the Move, on the corner; the blow is 8 cm along the new leg, and a whole frame more would pass the Move.
        if (kind.Contains("a corner")) Behind(15.12f, 15.2f, by);
        var offer = Look(by);
        table.Check(offer.OneAttack && offer.Arrives && offer.Way <= (walks ? 9.144f : 15.24f) == within, "the cursor's way is " + (within ? "within" : "longer than") + " one Move");
        Order();
        Runner.Measured("decision: " + Restart.LastRefusal);
        table.Check(Taken && (within ? Table.Walked(table.Walker) <= 3 : Table.Walked(table.Walker) > 3), "the one who walks comes there, and that takes " + (within ? "one Move" : "more than one Move"));
        table.Check(struckRider == (kind.StartsWith("rider") ? 1 : 0) && struckMount == (within ? 1 : 0), "blows: rider " + struckRider + ", animal " + struckMount);
        table.Check(Kingmaker.Utility.GeometryUtils.MechanicsDistance(table.Walker.Position, enemy.Position) <= Reach + Longer(by) + 0.005f, "the one who is ordered stands in reach: " + Kingmaker.Utility.GeometryUtils.MechanicsDistance(table.Walker.Position, enemy.Position).ToString("F3") + " m of " + (Reach + Longer(by)).ToString("F3"));
        if (within && !kind.Contains("a corner")) Exact(came);
        if (kind.Contains("a corner"))
        {
            var moved = Enumerable.Range(1, due.Count - 1).Where(n => (stood[n] - stood[n - 1]).magnitude > 0).ToArray(); var at = moved[59];
            Runner.Measured("the sixtieth frame ends " + (new Vector2(stood[at].x - Ground.Around.Value.x, stood[at].z - Ground.Around.Value.z).magnitude * 1000).ToString("F2") + " mm from the corner, for " + due[at].ToString("F4") + " s; before the blow " + ridePaid.ToString("F4") + " s");
            table.Check(new Vector2(stood[at].x - Ground.Around.Value.x, stood[at].z - Ground.Around.Value.z).magnitude < 0.001f && moved.Take(60).All(n => Math.Abs(due[n] - due[n - 1] - GameWorld.FrameSeconds) < 0.00002f) && Math.Abs(ridePaid - 3) < 0.001f, "sixty whole frames end on the corner, each is paid, and the rest of the Move brings the blow");
        }
        // By the game's own question: who rode or walked too far has no Standard action; the rider, who sat, keeps it for whatever comes next, unless the rider struck.
        table.Check(table.Mount.HasStandardAction() == (walks || kind.StartsWith("rider") && Table.Walked(table.Mount) <= 3) && table.Rider.HasStandardAction() == (!walks && !kind.StartsWith("rider")), "who has a Standard action left: animal " + table.Mount.HasStandardAction() + ", rider " + table.Rider.HasStandardAction());
        table.Check(Table.Standard(table.Mount) == (within ? 6 : 0) && Table.Standard(table.Rider) == (kind.StartsWith("rider") ? 6 : 0), "who strikes pays with the Standard action, nobody else");
    }

    // What somebody has paid for movement at the moment of the first roll. The game rounds a begun Move up when the attack is over, not before.
    private sealed class AtTheRoll : Kingmaker.PubSubSystem.IGlobalSubscriber, Kingmaker.PubSubSystem.IGlobalRulebookHandler<Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon>
    {
        internal float Paid = -1; internal UnitEntityData By;
        public void OnEventAboutToTrigger(Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon rule) { if (Paid < 0 && rule.Initiator == By) Paid = Table.Walked(By); }
        public void OnEventDidTrigger(Kingmaker.RuleSystem.Rules.RuleAttackWithWeapon rule) { }
    }

    private static Offer promised;

    private static AtTheRoll Walk(bool mounted, float metres, float frame, bool stops = false)
    {
        GameWorld.FrameSeconds = frame; Ground.Inset = 0.01f;
        Meet(mounted, metres);
        Kingmaker.UI.SettingsUI.SettingsRoot.Instance.AutoStopAfterFirstMoveAction.CurrentValue = stops;
        table.Walker.View.AgentASP.MaxSpeedOverride = 5.08f;
        // The cursor counts a Move at the speed on the sheet: 50 feet for both.
        table.Walker.Stats.Speed.BaseValue = 50;
        var offer = Look(mounted ? OfAnimal() : table.Rider);
        var roll = new AtTheRoll { By = table.Walker }; Kingmaker.PubSubSystem.EventBus.Subscribe(roll);
        Order();
        Runner.Measured("offered " + offer + "; the walker paid " + Table.Walked(table.Walker).ToString("F4") + "/" + Table.Standard(table.Walker) + ", at the roll " + roll.Paid.ToString("F4") + "; the last frames: " + string.Join(", ", Enumerable.Range(1, due.Count - 1)
            .Where(n => (stood[n] - stood[n - 1]).magnitude > 0).Reverse().Take(3).Reverse().Select(n => due[n].ToString("F3") + " s at " + (stood[n] - stood[0]).magnitude.ToString("F3") + " m").ToArray()));
        // Each frame that moves somebody costs its own length, or what is left of the Move if that is less; the game's loan costs the whole frame. The frame of arrival may
        // also be the one of the blow: then what was paid at the roll stands for it.
        var pays = due.ToList(); if (roll.Paid >= 0) pays.Add(roll.Paid);
        Func<int, bool> moves = n => (stood[n] - stood[n - 1]).magnitude > 0.0001f;
        Func<int, bool> settled = n => { var costs = pays[n] - pays[n - 1]; var left = 3 - pays[n - 1]; return left > 0 && left < frame && Math.Abs(costs - left) < 0.0001f || (left >= frame - 0.0001f || left <= 0.0001f || pays[n] > 3) && Math.Abs(costs - frame) < 0.0001f; };
        table.Check(Enumerable.Range(1, pays.Count - 1).All(n => !moves(n) || settled(n)) && !Enumerable.Range(pays.Count, stood.Count - pays.Count).Any(moves), "every frame that moves somebody is paid at once, the one of the arrival too");
        promised = offer;
        return roll;
    }

    [Scenario("The blow lies a few millimetres or centimetres behind the end of one Move: the animal comes, pays and strikes as somebody who walks there at the same speed",
        "on foot: 20 mm, 50 ms a frame", "on foot: 20 mm, 46 ms a frame", "on foot: 20 mm, 33 ms a frame", "on foot: 20 mm, 10 ms a frame", "on foot: 3 mm, 33 ms a frame", "on foot: 3 mm, 50 ms a frame", "on foot: 60 mm, 50 ms a frame", "on foot: 60 mm, 33 ms a frame", "on foot: 60 mm, 7 ms a frame", "on foot: 60 mm, 7 ms a frame, stop after one Move", "on foot: 300 mm, 50 ms a frame, stop after one Move",
        "animal: 20 mm, 50 ms a frame", "animal: 20 mm, 46 ms a frame", "animal: 20 mm, 33 ms a frame", "animal: 20 mm, 10 ms a frame", "animal: 3 mm, 33 ms a frame", "animal: 3 mm, 50 ms a frame", "animal: 60 mm, 50 ms a frame", "animal: 60 mm, 33 ms a frame", "animal: 60 mm, 7 ms a frame", "animal: 60 mm, 7 ms a frame, stop after one Move", "animal: 300 mm, 50 ms a frame, stop after one Move")]
    static void MoveEnd(string kind)
    {
        var mounted = kind.StartsWith("animal"); kind = kind.Substring(kind.IndexOf(": ") + 2);
        var behind = int.Parse(kind.Substring(0, kind.IndexOf(' '))) / 1000f; var stops = kind.Contains("stop"); var far = behind > 0.1f;
        var roll = Walk(mounted, 15.24f + behind, int.Parse(kind.Substring(kind.IndexOf(',') + 2, 2)) / 1000f, stops);
        // What the game gives somebody on foot, and the same for the animal. Whoever is within 10 cm of the end when a frame would pass the Move is lent that frame, and it
        // is paid: no blow, and the game's own stop after one Move does not come either. Whoever comes within 5 cm of it with a frame inside the Move is set on the end for
        // nothing, and strikes. Farther off that stop ends the walk with the Move.
        var paid = kind.StartsWith("20 mm, 46") ? 3.036f : kind.StartsWith("60 mm, 50") ? 3.05f : kind.StartsWith("60 mm, 33") ? 3.033f : kind.StartsWith("60 mm, 7") ? 3.01f : 3;
        var blows = mounted ? struckMount : struckRider; var strikes = paid == 3 && !far;
        table.Check(Taken && Math.Abs(came - (far ? 15.24f : 15.25f + behind)) < 0.002f && Math.Abs(Table.Walked(table.Walker) - paid) < 0.001f && blows == (strikes ? 1 : 0) && struckRider + struckMount == blows &&
            Table.Standard(table.Walker) == 6 * blows && (strikes ? Math.Abs(roll.Paid - 3) < 0.001f : roll.Paid < 0), "it comes " + (far ? "one Move" : "to the end of the way") + ", pays " + paid + " s before any blow and makes " + (strikes ? "one" : "no") + " blow");
    }

    [Scenario("A blow that the cursor promises and one Move reaches, where the game lends the last frame: on foot that frame takes the action for the blow; the animal strikes as promised, and pays no metre less than it goes", "on foot", "animal")]
    static void Lent(string kind)
    {
        var mounted = kind == "animal";
        var roll = Walk(mounted, 15.14f, 0.033f);
        // After 90 frames both stand 6 cm before the end and have 30 ms left. The game calls its loan borrowed time and writes it to its error log.
        table.Check(Taken && Math.Abs(came - 15.15f) < 0.002f && Math.Abs(Table.Walked(table.Walker) - (mounted ? 3 : 3.003f)) < 0.0005f && struckRider == 0 && struckMount == (mounted ? 1 : 0) && (mounted ? Math.Abs(roll.Paid - 3) < 0.0005f : roll.Paid < 0) &&
            promised.Needed && !promised.Full && !promised.Step && promised.OneAttack && promised.Arrives && promised.Way > 15.1f && promised.Way <= 15.24f && promised.Rider == (mounted ? 0 : 1) && promised.Mount == (mounted ? 1 : 0) && Table.Standard(table.Mount) == (mounted ? 6 : 0) && Table.Standard(table.Rider) == 0,
            mounted ? "one attack is promised; the animal pays the whole Move and its Standard action, and strikes" : "one attack is promised; the person pays 3 ms more than one Move and does not strike");
    }

    [Scenario("The stop after one Move, and four frames of it already ridden: a promised ride that the rest of the Move brings is made; one that grows longer is refused before anybody moves or pays", "enough", "a detour too long")]
    static void StopBefore(string kind)
    {
        Meet(true, 8);
        Kingmaker.UI.SettingsUI.SettingsRoot.Instance.AutoStopAfterFirstMoveAction.CurrentValue = true;
        table.ClickGround(table.Walker.Position.x + 1.016f, 0); table.Seconds(2);
        table.Moves(enemy, table.Walker.Position.x + Reach + 12, 0); table.Frames(2);
        var ridden = Table.Walked(table.Mount); Runner.Measured("ridden before: " + ridden.ToString("R") + " s");
        table.Check(Math.Abs(ridden - 0.2f) < 0.001f, "four frames of the animal's Move are spent");
        var offer = Look(table.Rider);
        table.Check(offer.Needed && !offer.Full && !offer.Step && offer.Rider == 1, "one attack after a ride is offered: " + offer);
        // After the hover something stands on the way: 16 m until the blow, and 14.2 m are left of the Move.
        if (kind != "enough") Detour(5, 16);
        Order();
        Runner.Measured("decision: " + Restart.LastRefusal);
        if (kind == "enough") table.Check(Taken && struckRider == 1 && struckMount == 1 && Math.Abs(came - 12.192f) < 0.002f && Math.Abs(ridePaid - 2.6f) < 0.001f && Table.Walked(table.Mount) == 3 && Table.Walked(table.Rider) == 0 && Table.Standard(table.Rider) == 6 && Table.Standard(table.Mount) == 6,
            "the ride is paid in full before the first blow, " + ridePaid.ToString("F4") + " s, both strike once, and each pays with its own Standard action");
        else table.Check(Taken && came == 0 && struckRider == 0 && struckMount == 0 && Table.Walked(table.Mount) == ridden && Table.Standard(table.Mount) == 0 && Table.Walked(table.Rider) == 0 && Table.Standard(table.Rider) == 0 &&
            table.Warnings.Last().Contains("longer than the mount can go"), "nobody moves, strikes or pays, and the player is told");
    }

    // How fast the animal's mover goes, as a share of the speed the game counts its step by. A step then carries the animal that share of its length.
    private static void Pace(float share) => table.Mount.View.AgentASP.MaxSpeedOverride = share == 1 ? (float?)null : share * table.Mount.CurrentSpeedMps;
    private static string Carries
    {
        get
        {
            var left = Restart.StepLeft(table); float mover = table.Mount.View.AgentASP.MaxSpeed, counted = table.Mount.CurrentSpeedMps;
            return "the animal moves at " + mover.ToString("F3") + " m/s, its step is counted at " + counted.ToString("F3") + "; of the step " + (Step - left.Key).ToString("F3") + " m are counted and " + (Step - left.Value).ToString("F3") +
                " m walked, so it can still carry it " + (Math.Min(left.Key / counted, left.Value / mover) * mover).ToString("F3") + " m";
        }
    }

    [Scenario("An animal that moves slower than the game counts its step: a step it cannot walk is not offered, an offer that has come to be one is refused before anybody moves or pays, and what is offered is made",
        "rider: as fast as counted", "rider: faster", "rider: a little slower", "rider: slower", "rider: slower after the hover", "rider: slower after the hover, animal first", "rider: slower, and as fast again after the refusal", "rider: at 0.675 of the speed after the hover, 7 mm too few", "rider: at 0.680 of the speed after the hover, 4 mm to spare",
        "rider: the way's start twice, at 0.675 of the speed after the hover, 7 mm too few", "rider: the way's start twice, at 0.680 of the speed after the hover, 4 mm to spare",
        "animal: as fast as counted", "animal: faster", "animal: slower", "animal: slower after the hover", "animal: slower after the hover, animal first")]
    static void Paced(string kind)
    {
        Meet(true, 1.6f, kind.EndsWith("animal first"));
        Ground.StartTwice = kind.Contains("start twice");
        var by = kind.StartsWith("animal: ") ? OfAnimal() : table.Rider;
        var again = kind.EndsWith("refusal"); var spare = kind.EndsWith("to spare"); var later = !spare && kind.Contains("after the hover") || again;
        var share = kind.Contains("faster") ? 1.5f : kind.Contains("a little") ? 0.95f : kind.Contains("0.675") ? 0.675f : kind.Contains("0.680") ? 0.68f : kind.Contains("slower") ? 0.5f : 1;
        if (!later && !spare) Pace(share);
        var offer = Look(by);
        if (spare) { Runner.Measured("at the hover: " + Carries); Pace(share); }
        if (later)
        {
            table.Check(offer.Step && offer.Full && offer.Needed, "a full attack after a step is offered: " + offer);
            Runner.Measured("at the hover: " + Carries);
            Pace(share);
            Runner.Measured("at the click: " + Carries);
            Order();
            Runner.Measured("after it: " + Carries + "; decision: " + Restart.LastRefusal);
            table.Check(Taken && came == 0 && struckRider == 0 && struckMount == 0 && Table.Walked(table.Mount) == 0 && Table.Standard(table.Mount) == 0 && Table.Walked(table.Rider) == 0 && Table.Standard(table.Rider) == 0 &&
                Restart.Partner.MetersMovedByFiveFootStep == 0 && Restart.StepLeft(table).Key == Step && Restart.StepLeft(table).Value == Step, "nobody moves, strikes or pays");
            table.Check(table.Warnings.Last().Contains("Mounted attack not started"), "the player is told why");
            if (again) Pace(1);
            table.Frames(3);
            offer = Look(by);
        }
        Runner.Measured("before the click: " + Carries);
        Order();
        Runner.Measured("after it: " + Carries);
        table.Check(offer.Step == (again || spare || share > 0.9f), "a step is offered when it can be walked: " + offer);
        table.Check(Taken && struckRider == offer.Rider && struckMount == offer.Mount, "offered " + offer.Rider + " and " + offer.Mount + ", made " + struckRider + " and " + struckMount);
        table.Check(offer.Step ? Table.Walked(table.Mount) == (struckMount == 2 ? 3 : 0) : Table.Walked(table.Mount) > 0 && Restart.Partner.MetersMovedByFiveFootStep == 0, "a step costs no movement, a ride does: " + Budgets);
    }

    [Scenario("An offer that no longer holds is refused before anybody moves or pays, whatever was offered; one that still holds is made",
        "a step: the way ends 0.075 m outside the strike", "a step: the way ends 0.03 m outside the strike", "a step: nothing sees the enemy from there",
        "all attacks after a ride: nothing changed", "all attacks after a ride: a wall with a way around", "all attacks after a ride: a wall with a way around, animal first",
        "one attack after a ride: nothing changed", "one attack after a ride: a wall with a way around", "one attack after a ride: a wall",
        "animal: a step: the way ends 0.075 m outside the strike", "animal: a step: the way ends 0.03 m outside the strike", "animal: a step: the way ends 0.03 m within the strike", "animal: a step: nothing sees the enemy from there",
        "animal: one attack after a ride: nothing changed", "animal: one attack after a ride: a wall with a way around", "animal: one attack after a ride: a wall")]
    static void Kept(string kind)
    {
        var selected = kind.StartsWith("animal: "); if (selected) kind = kind.Substring(8);
        var all = kind.StartsWith("all"); var one = kind.StartsWith("one"); var gap = all ? 2.1f : one ? 5 : 1;
        Meet(true, gap, kind.EndsWith("animal first"));
        var by = selected ? OfAnimal() : table.Rider;
        var x = table.Walker.Position.x;
        var offer = Look(by);
        table.Check(offer.Needed && offer.Full == !one && offer.Step == !(all || one), "what is offered: " + offer);
        var way = kind.Contains("with a way around");
        if (kind.Contains(" the strike")) { var ends = x + gap - (kind.Contains("0.075") ? 0.075f : kind.Contains("within") ? -0.03f : 0.03f); Ground.Barrier = (from, to) => to.x > ends ? (ends - from.x) / (to.x - from.x) : (float?)null; }
        else if (kind.Contains("nothing sees")) Ground.Hidden = (from, to) => true;
        else if (way) table.Wall(x + 0.4f, 1.5f);
        else if (kind.EndsWith("a wall")) Ground.Barrier = (from, to) => to.x > x + 0.3f ? (x + 0.3f - from.x) / (to.x - from.x) : (float?)null;
        table.Frames(1);
        Order(selected);
        // The rider's blow is admitted five centimetres beyond the reach, the animal's own only within it.
        var kept = kind.Contains("nothing changed") || kind.Contains("0.03") && (!selected || kind.Contains("within")) || one && way;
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
    // What the game's own pointer manager shows after its own update of this frame: whose pointers are visible. Each must have been placed by the
    // game for the walk that its owner now has, begun or not, and still stand where that walk goes.
    private static string Pointers
    {
        get
        {
            var shown = Kingmaker.UI.ClickPointerManager.Instance.UnitMarks.Where(mark => mark.Value.IsVisible).ToArray();
            foreach (var mark in shown) { var fault = Fault(mark.Key, mark.Value); table.Check(fault == null, fault); }
            return Names(shown.Select(mark => mark.Key));
        }
    }
    private static Kingmaker.UnitLogic.Commands.UnitMoveTo Going(UnitEntityData unit) => Table.Orders(unit).OfType<Kingmaker.UnitLogic.Commands.UnitMoveTo>().FirstOrDefault(one => one.ShowTargetMarker && !one.IsFinished);
    // A walk of somebody whose turn it is not: it waits, and the game places its pointer at once, as for every order it is given and cannot begin
    // (ClickGroundHandler.RunCommand, which then asks for ShowDestination).
    private static Kingmaker.UnitLogic.Commands.UnitMoveTo SendFriend(Vector3 to)
    {
        var walk = new Kingmaker.UnitLogic.Commands.UnitMoveTo(to, 0.3f);
        Table.Input(() => { friend.Commands.Run(walk); Kingmaker.Controllers.Clicks.Handlers.ClickGroundHandler.ShowDestination(friend, walk.Target, false); });
        table.Frames(3);
        return walk;
    }
    private static string Fault(UnitEntityData owner, Kingmaker.UI.ClickPointerPrefab pointer)
    {
        var walk = Going(owner); Restart.Placed placed;
        if (walk == null) return "a pointer is shown for somebody who is not going anywhere";
        if (!Restart.Placements.TryGetValue(owner, out placed) || placed.For != walk) return "the pointer shown for " + Names(new[] { owner }) + " was placed for an earlier walk, not for the one to " + walk.Target;
        var at = pointer.transform.localPosition;
        if ((at - placed.At).magnitude >= 0.01f) return "the pointer was placed at " + placed.At + " and is at " + at;
        return Table.Level(at - walk.Target).magnitude < 0.01f ? null : "the pointer is at " + at + ", the walk goes to " + walk.Target;
    }
    // Everybody's walk that the game would mark, and its pointer: when and where it was placed, and whether it is seen.
    private static string PointerLedger => string.Join("; ", new[] { friend, table.Mount, table.Rider }.Distinct().Select(unit =>
    {
        var walk = Going(unit); Restart.Placed placed; Kingmaker.UI.ClickPointerPrefab pointer;
        var marked = Kingmaker.UI.ClickPointerManager.Instance.UnitMarks.TryGetValue(unit, out pointer);
        return Names(new[] { unit }) + ": " + (walk == null ? "no marked walk" : "walk " + Restart.Number(walk) + " to " + walk.Target + (walk.IsStarted ? ", arrived" : "")) +
            (!marked ? ", no pointer" : ", pointer " + (pointer.IsVisible ? "seen" : "hidden") + " at " + pointer.transform.localPosition + (Restart.Placements.TryGetValue(unit, out placed) ? ", placed for walk " + Restart.Number(placed.For) + " in frame " + placed.Frame : ", never placed"));
    }).ToArray());

    [Scenario("The check of the pointers itself: one that stands for its walk passes before the walk has arrived, a moved one and one left from an earlier walk fail", "in place", "moved", "left from an earlier walk")]
    static void PointerCheck(string kind)
    {
        Meet(true, 1);
        friend = table.Companion("Friend", -6, -6);
        var walk = SendFriend(new Vector3(-6, 0, -30));
        var pointer = Kingmaker.UI.ClickPointerManager.Instance.UnitMarks[friend];
        table.Check(!walk.IsStarted && pointer.IsVisible && Fault(friend, pointer) == null, "the friend is on the way and their pointer is where they go: " + PointerLedger);
        if (kind == "moved") pointer.transform.localPosition += new Vector3(0, 0, 3);
        // The next walk is ordered, and the game is kept from placing its pointer; the old one stays seen, as the walk is one that is marked.
        if (kind.StartsWith("left")) { Restart.NoPlacement = true; walk = SendFriend(new Vector3(-6, 0, -20)); Restart.NoPlacement = false; }
        var fault = Fault(friend, pointer);
        Runner.Measured(PointerLedger + "; the check says: " + (fault ?? "in place"));
        table.Check(pointer.IsVisible && !walk.IsStarted && Going(friend) == walk, "the pointer is seen and the walk has not arrived");
        table.Check(kind == "in place" ? fault == null : fault != null && fault.Contains(kind == "moved" ? "was placed at" : "earlier walk"), "the check says: " + fault);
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
        var far = new Vector3(-6, 0, -30); var walk = SendFriend(far);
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
        Runner.Measured("before the order: " + PointerLedger);
        table.Frames(1);
        if (kind.Contains("on the way")) table.Until(() => table.Came(table.Walker) > 0.3f, 2, "on the way");
        var marked = Marked + "; shown: " + Pointers;
        Runner.Measured("during it: " + PointerLedger);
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
        Runner.Measured("after it: " + PointerLedger);
        table.Check(Struck(table.Rider) == (kind.Contains("selected") ? 3 : 0), "blows as the order came to its end or not");
        // What the animal does by this order is the same whoever is looked at meanwhile: after its step all its attacks, a whole turn paid.
        if (kind.Contains("selected")) table.Check(Struck(table.Mount) == 2 && Table.Walked(table.Mount) == 3 && Table.Standard(table.Mount) == 6, "the animal made " + Struck(table.Mount) + " attacks, paid: " + Budgets);
        table.Check(table.Idle && Marked == "Friend" && Pointers == "Friend", "no order and no mark of the pair is left: " + Marked + ", " + table.State());
        float walked = Table.Walked(table.Walker), acted = Table.Standard(table.Rider), stepped = (mounted ? Restart.Partner : table.Turn).MetersMovedByFiveFootStep, came = table.Came(table.Walker);
        // On foot the game keeps the enemy's step for the ground, and has walked a first bit of it before it takes the Stop.
        if (mounted) table.Check(after == ground, "the limit on the ground is what it was");
        table.ClickGround(table.Walker.Position.x, 5); table.Frames(2);
        marked = Marked + "; shown: " + Pointers;
        Runner.Measured("the next order on the ground, on its way: " + PointerLedger);
        table.Seconds(4);
        came = table.Came(table.Walker) - came;
        Runner.Measured("and after it: " + PointerLedger);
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

    [Scenario("The preview of the ground with the rider selected shows the animal's own step and not the rider's", "the animal's step used up", "the animal has not moved", AlsoOnFoot = false)]
    static void Preview(string kind)
    {
        UnitEntityData enemy;
        var table = Fight(true, out enemy);
        table.Select(table.Rider); table.Frames(1);
        if (kind.EndsWith("used up")) StepTo(table, 10, 0);
        Restart.FillGroundPreview(table);
        var rider = table.Turn.ActionsStates.FiveFootStep.CanUse; var animal = Restart.Partner.ActionsStates.FiveFootStep.CanUse;
        Runner.Measured("a step: the rider's own turn " + table.Turn.HasFiveFootStep() + ", shown to the animal " + animal + ", came " + table.Came(table.Mount));
        table.Check(Restart.ShownForTheAnimal(table.Turn.ActionsStates.FiveFootStep) == Restart.Partner.ActionsStates.FiveFootStep, "the panel's place for the step shows the animal's own");
        table.Check(table.Turn.HasFiveFootStep() && animal == !kind.EndsWith("used up"), "the animal's preview follows the animal");
    }

    // A step that leaves a rounding remnant: the game is shown a used-up step, and the mod's own count of what was walked stays what was charged.
    [Scenario("The remnant of a step that is shown as used up stays in the mod's own count, through the end of the order, the mouse, a second order and a save", "the rider selected", "the animal selected")]
    static void Remnant(string kind)
    {
        UnitEntityData enemy;
        var table = Fight(true, out enemy);
        Restart.WatchCharges();
        var animal = kind.StartsWith("the animal"); int remnants = 0; var worst = 0f; string first = null;
        for (var trial = 0; trial < 40; trial++)
        {
            table.TurnOf(enemy);
            table.Moves(table.Mount, 1000.37f + trial * 1.713f, trial * 0.619f); table.Frames(3);
            table.TurnOf(table.Rider);
            table.Select(animal ? table.Mount : table.Rider); table.Frames(1);
            var angle = trial * Math.PI / 20 + 0.1; var at = table.Mount.Position;
            float x = at.x + 9 * (float)Math.Cos(angle), z = at.z + 9 * (float)Math.Sin(angle);
            StepTo(table, x, z);
            // Written down inside the tick that charged it last, before anything was shown to the game.
            var charged = Restart.Charged; var ended = Restart.StepLeft(table); var shown = Restart.Partner.MetersMovedByFiveFootStep;
            if (!(Step - charged.Key > 0) || shown != Step) continue;
            remnants++;
            Key(table, true); Key(table, false); table.Frames(3);
            var looked = Restart.StepLeft(table); var saved = Restart.SavedSteps(table);
            var told = Restart.LastFeedback; var came = table.Came(table.Mount);
            StepTo(table, x + (x - at.x), z + (z - at.z));
            var second = Restart.StepLeft(table);
            worst = Math.Max(worst, Math.Abs(Step - ended.Key - charged.Key));
            var line = "charged " + charged.Key.ToString("R") + " m (walked " + charged.Value.ToString("R") + "), shown to the game " + shown.ToString("R") + "; the mod's count after the order " + (Step - ended.Key).ToString("R") + ", after the mouse " + (Step - looked.Key).ToString("R") +
                ", in a save " + saved.Key.ToString("R") + " and in its turn " + saved.Value.ToString("R") + ", after a second order " + (Step - second.Key).ToString("R") + " (" + Restart.LastFeedback + ")";
            first = first ?? line;
            table.Check(Restart.LastFeedback.Contains("no movement available") && table.Came(table.Mount) == came && table.Idle && Table.Walked(table.Mount) == 0 && Table.Standard(table.Mount) == 0, "a second order is refused, for nothing: " + line);
            if (Step - ended.Key != charged.Key || Step - looked.Key != charged.Key || Step - second.Key != charged.Key || saved.Key != charged.Key || saved.Value != charged.Key) { Runner.Measured(line); table.Check(false, "the count is no longer what was charged: " + line); }
        }
        Runner.Measured(remnants + " of 40 steps leave a remnant by the counter and are shown as used up; the count differs from the charge by at most " + (worst * 1000).ToString("F3") + " mm; the first: " + first);
        table.Check(remnants > 0, "a remnant was met");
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
