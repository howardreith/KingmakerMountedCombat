using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using UnityEngine;

// Whom a pair strikes, whom it threatens from the same place, and what the animal does after its rider's strike. Every scenario prints
// what it measured, also when it passes.
static partial class Charges
{
    // ---- What an order is, and which attacks are its own ----

    // One order of the player.
    internal sealed class Given { public int Number; public bool Charge; public UnitEntityData On; }

    private static readonly Dictionary<UnitCommand, Given> seen = new Dictionary<UnitCommand, Given>();
    private static Given given;

    // Every command belongs to the order that stood when it was first seen: looked at before each new order, after each frame and at each attack.
    private static void Notice()
    {
        foreach (var unit in new[] { table.Rider, table.Mount, enemy })
            foreach (var command in Table.Orders(unit).Concat(Owned(unit)).Distinct().Where(command => !seen.ContainsKey(command)).ToArray()) seen.Add(command, given);
    }
    // The pair's commands that stand in no slot of the unit.
    private static IEnumerable<UnitCommand> Owned(UnitEntityData unit)
    {
        var combat = table.World.Service("world").Call("ForActor", unit)?.Get("Combat");
        return combat == null ? new UnitCommand[0] : new[] { "OwnedChargeCommand", "CurrentPairCommand" }.Select(name => combat.Get(name) as UnitCommand).Where(command => command != null);
    }
    // The command that is carrying out this very attack.
    private static UnitCommand Carrier(RuleAttackWithWeapon rule)
    {
        var commands = rule.Initiator.Commands.Raw.Where(command => command != null).Concat(Owned(rule.Initiator));
        return rule.IsAttackOfOpportunity ? commands.FirstOrDefault(command => command is UnitAttackOfOpportunity && command.IsRunning && ((UnitAttackOfOpportunity)command).Target == rule.Target)
            : commands.FirstOrDefault(command => command is UnitAttack && ReferenceEquals(((UnitAttack)command).LastAttackRule, rule));
    }
    private static Given Orders(bool charge, UnitEntityData on)
    {
        var order = new Given { Charge = charge, On = on, Number = (given == null ? 0 : given.Number) + 1 };
        // At the click itself: what the animal and the rider were already doing stays the older order's.
        table.Later(0, () => { Notice(); given = order; });
        if (charge) table.Cast(Order, on); else table.Attack(on);
        return order;
    }
    // Why an attack is not the strike this order asked of this actor; null if it is.
    private static string NotOf(Given order, UnitEntityData by, Strike strike) =>
        strike.Die < 1 ? "no die was thrown" : strike.By != by ? "somebody else's" : strike.On != order.On ? "another target" : strike.Reaction ? "a reaction" :
        strike.Command == null ? "no command carried it" : strike.From != order ? "an earlier order's" : strike.Charge != order.Charge ? "the other kind of attack" : null;
    private static Strike[] By(Given order, UnitEntityData by) => strikes.All.Where(strike => NotOf(order, by, strike) == null).ToArray();
    private static Strike Struck(Given order, UnitEntityData by, string what)
    {
        table.Until(() => By(order, by).Length > 0, 12, what);
        return By(order, by)[0];
    }

    // Everybody throws a 19, which hits and is no critical threat.
    private sealed class Thrown : IGlobalSubscriber, IGlobalRulebookHandler<RuleRollD20>
    {
        public void OnEventAboutToTrigger(RuleRollD20 rule) { rule.Set("m_PreRolledResult", 19); }
        public void OnEventDidTrigger(RuleRollD20 rule) { }
    }

    // ---- What is measured ----

    // The pair and its enemy at one moment.
    internal sealed class Spot
    {
        public float RiderBody, MountBody, EnemyBody, Weapon, Bite, RiderTo, MountTo;
        // How far the animal and the rider look past the enemy, in degrees.
        public float MountTurned, RiderTurned;
        public Vector3 Place;
        // The mod's own answer whether the pair is close enough to strike (MountedChargeGeometry.WithinRiderReach), and its 5 cm wider one for a strike that is under way.
        public bool Within, Tolerated, RiderSees, MountSees;
        // The game's answers.
        public bool RiderThreatens, MountThreatens, ThreatensRider, ThreatensMount;
        public float Gap => MountTo - MountBody - EnemyBody;
        public override string ToString() => "gap " + M(Gap) + " of weapon " + M(Weapon) + " and bite " + M(Bite) + "; bodies " + M(RiderBody) + "/" + M(MountBody) + "/" + M(EnemyBody) + "; seat " + M(MountTo - RiderTo) + " ahead; rider " + M(RiderTo) + " of " + M(RiderBody + EnemyBody + Weapon) +
            ", animal " + M(MountTo) + " of " + M(MountBody + EnemyBody + Bite) + "; within rider's reach " + Within + ", with 5 cm " + Tolerated + "; looks past the enemy by: rider " + RiderTurned.ToString("0") + ", animal " + MountTurned.ToString("0") + " degrees; sight " + RiderSees + "/" + MountSees + "; threatens: rider " + RiderThreatens + ", animal " + MountThreatens + ", enemy the rider " + ThreatensRider + ", enemy the animal " + ThreatensMount + "; at " + M(Place.x) + "," + M(Place.z);
    }
    private static string M(float metres) => metres.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
    private static Type Geometry => Loaded("MountedChargeGeometry");
    private static Type Loaded(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(one => one.GetType("KingmakerMountedCombat.Integration." + name)).First(one => one != null);
    private static float Range(UnitEntityData unit) => unit.GetThreatHand()?.Weapon.AttackRange.Meters ?? 0;

    // On foot the walker is rider and mover in one.
    private static Spot Look()
    {
        UnitEntityData rider = table.Rider, mover = table.Walker;
        return new Spot
        {
            RiderBody = rider.View.Corpulence, MountBody = mover.View.Corpulence, EnemyBody = enemy.View.Corpulence, Weapon = rider.Body.PrimaryHand.Weapon.AttackRange.Meters, Bite = Range(mover),
            RiderTurned = Turned(rider), MountTurned = Turned(mover), RiderTo = rider.DistanceTo(enemy), MountTo = mover.DistanceTo(enemy), Place = mover.Position,
            Within = (bool)Geometry.Call("WithinRiderReach", mover, rider, enemy), Tolerated = (bool)Geometry.Call("WithinStrikeReach", mover, enemy, rider.Body.PrimaryHand.Weapon),
            RiderSees = rider.HasLOS(enemy), MountSees = mover.HasLOS(enemy),
            RiderThreatens = rider.IsEngage(enemy), MountThreatens = mover.IsEngage(enemy), ThreatensRider = enemy.IsEngage(rider), ThreatensMount = enemy.IsEngage(mover)
        };
    }
    private static float Turned(UnitEntityData unit) => Mathf.Abs(Mathf.DeltaAngle(unit.Orientation, Quaternion.LookRotation(enemy.Position - unit.Position).eulerAngles.y));
    private static void Report(string phase, Spot spot)
    {
        Runner.Measured(phase + ": " + spot);
        // The game's threat is from each one's own place and body, and nothing else.
        table.Check(spot.RiderThreatens == (spot.RiderTo < spot.RiderBody + spot.EnemyBody + spot.Weapon && spot.RiderSees), phase + ": the rider threatens exactly within reach of their own body");
        table.Check(spot.MountThreatens == (spot.MountTo < spot.MountBody + spot.EnemyBody + spot.Bite && spot.MountSees), phase + ": the animal too");
        table.Check(spot.Within == spot.Gap <= spot.Weapon && (!spot.Within || spot.Tolerated), phase + ": the mod measures the strike from the animal's body");
    }

    // The walker's path, frame by frame: the place before its last step, and how far it has come.
    private static Spot arriving, latest;
    private static float came;
    private static void Follow()
    {
        latest = Look(); came = 0;
        table.Watch = () =>
        {
            Notice();
            var now = Look(); var step = (now.Place - latest.Place).magnitude;
            if (step > 0.0001f) { arriving = latest; came += step; }
            latest = now;
        };
    }

    // ---- The same place, three ways to strike ----

    [Scenario("Whoever is struck, and who is threatened from the same place: a charge or a ride up, then an ordinary order, then the same rider on foot, all with one target, weapon, direction and gap",
        "Horse, charge, real time", "Horse, charge, turns", "Smilodon, charge, real time", "Smilodon, charge, turns", "Wolf, charge, real time", "Wolf, charge, turns",
        "Horse, attack, real time", "Horse, attack, turns", "Smilodon, attack, real time", "Smilodon, attack, turns")]
    private static void StrikeAndThreat(string kind)
    {
        var parts = kind.Split(new[] { ", " }, StringSplitOptions.None);
        var charge = parts[1] == "charge"; var turns = parts[2] == "turns"; var threatens = parts[0] == "Horse";
        Begin(parts[0], turns, 8);
        Follow();
        Report("before the order", latest);
        var first = Struck(Orders(charge, enemy), table.Rider, "the rider strikes");
        Report("before the last step", arriving);
        Report(parts[1] + ", impact", first.Impact);
        table.Check(first.Hit && first.Done.RiderThreatens == first.Impact.RiderThreatens, "the strike lands, and changes nothing about the threat");
        table.Check(!arriving.Within && first.Impact.Within && first.Impact.RiderSees && first.Impact.MountSees, "the pair stopped on the first step within the rider's weapon");
        table.Check(first.Impact.RiderThreatens == threatens, "the rider of this animal " + (threatens ? "threatens" : "does not threaten") + " the enemy just struck");
        table.Seconds(1);
        Report("a second later", Look());
        if (turns) { table.TurnOf(enemy); table.TurnOf(table.Rider); }
        var before = came;
        var second = Struck(Orders(false, enemy), table.Rider, "the rider strikes again");
        Report("ordinary order, impact", second.Impact);
        table.Check(second.Hit && came == before && Mathf.Abs(second.Impact.Gap - first.Impact.Gap) < 0.0001f, "from the same place, without a step");
        table.Check(second.Impact.RiderThreatens == threatens, "the same threat as in the " + parts[1]);
        // On foot with the same space between the walker's body and the enemy's as there was between the animal's and the enemy's.
        table.Seconds(1);
        var gap = second.Impact.Gap;
        table.Stop(); table.Frames(2);
        table.GetOff(); table.Frames(2);
        var from = (second.Impact.Place - enemy.Position).normalized * (gap + table.Rider.View.Corpulence + enemy.View.Corpulence) + enemy.Position;
        // Nobody reacts to a unit that is put somewhere else.
        foreach (var unit in new[] { table.Rider, table.Mount, enemy }) unit.CombatState.PreventAttacksOfOpporunityNextFrame = true;
        table.Moves(table.Mount, -12, 12);
        table.Moves(table.Rider, from.x, from.z);
        table.Frames(3);
        if (turns) { table.TurnOf(enemy); table.TurnOf(table.Rider); }
        else table.Seconds(6);
        before = came;
        var third = Struck(Orders(false, enemy), table.Rider, "the rider strikes on foot");
        Report("on foot, impact", third.Impact);
        table.Check(third.Hit && came == before && Mathf.Abs(third.Impact.Gap - gap) < 0.001f && third.Impact.Weapon == first.Impact.Weapon, "the same gap, weapon and direction");
        table.Check(new[] { first, second, third }.All(one => one.Impact.RiderTurned < 1 && one.Impact.MountTurned < 1), "all three straight at the enemy");
        table.Check(third.Impact.RiderThreatens, "on foot whoever strikes also threatens");
    }

    // ---- What the animal may do once its rider's strike has landed ----

    private sealed class Aftermath
    {
        public Strike Rider; public Strike[] Bites; public float Came, Farthest, Move, Standard; public bool Turns, Settled;
        // Whether the animal's own weapon reached at its rider's strike: 5 cm more in a charge, by the game's own threat otherwise.
        public bool Reached => Rider.Charge ? Rider.Impact.Gap <= Rider.Impact.Bite + Allowance && Rider.Impact.MountSees : Rider.Impact.MountThreatens;
        // How far it may still ride. In a charge, in turns, and wherever its weapon reached: nowhere. On an ordinary order in real time the mod lets it ride
        // on until its own weapon reaches too (MountedDispatchPlanner, AllowApproach): the missing distance and no more than one step of 0.26 m over it.
        public float MayCome => Turns || Rider.Charge || Reached ? 0 : Rider.Impact.Gap - Rider.Impact.Bite + 0.26f;
        public override string ToString() => "animal reached " + Reached + ", attacks " + Bites.Length + " (" + string.Join(", ", Bites.Select(bite => "gap " + M(bite.Impact.Gap) + " of " + M(bite.Impact.Bite)).ToArray()) + "), came " + M(Came) + " of " + M(MayCome) + " allowed, farthest off " + M(Farthest) + ", movement paid " + M(Move) + ", standard action " + M(Standard) + ", settled " + Settled;
    }
    // Every frame from the rider's strike until nothing of the order can still happen: in real time the mod lets the animal's attack wait 6.5 s.
    private static Aftermath Settle(Given order, bool turns, Action planted = null)
    {
        var strike = Struck(order, table.Rider, "the rider strikes");
        var start = came; var place = latest.Place; var paid = Table.Walked(table.Mount);
        // In turns the game books the way to the enemy only after the strike.
        var owed = turns && !order.Charge ? Math.Max(0, table.CostOf(came) - paid) : 0;
        var result = new Aftermath { Rider = strike, Turns = turns };
        var watch = table.Watch;
        table.Watch = () =>
        {
            watch();
            result.Farthest = Math.Max(result.Farthest, (latest.Place - place).magnitude);
            result.Move = Math.Max(result.Move, Table.Walked(table.Mount) - paid - owed);
            result.Standard = Math.Max(result.Standard, Table.Standard(table.Mount));
        };
        if (planted != null) { table.Frames(2); planted(); }
        // The rider's own next swing ends it: a held order begins anew with that.
        for (var frame = 0; frame < 7 / GameWorld.FrameSeconds && By(order, table.Rider).Length == 1; frame++) table.Frames(1);
        table.Watch = watch;
        result.Came = came - start;
        result.Bites = strikes.All.Where(one => one.By == table.Mount && !one.Reaction).ToArray();
        // An ordinary order in real time goes on for as long as the player lets it.
        result.Settled = !order.Charge && !turns || table.Idle;
        return result;
    }
    // The first thing that is wrong, or null. Never excused by an attack that followed.
    private static string Wrong(Aftermath what)
    {
        if (what.Came > what.MayCome + 0.001f || what.Farthest > what.MayCome + 0.001f) return "a step after the rider's strike: " + M(what.Came);
        if (what.Move > 0.05f) return "movement is paid without a step: " + M(what.Move);
        var allowed = what.Rider.Charge ? Allowance : 0;
        var far = what.Bites.FirstOrDefault(bite => bite.Impact.Gap > bite.Impact.Bite + allowed || !bite.Impact.MountSees);
        if (far != null) return "the animal strikes out of its reach: " + M(far.Impact.Gap) + " of " + M(far.Impact.Bite);
        if (what.Bites.Length != (what.Reached ? 1 : 0) && !(what.Came > 0 && what.Bites.Length == 1)) return "the animal's attacks are not what its reach at the rider's strike allows: " + what.Bites.Length;
        if (what.Bites.Length == 0 && what.Standard > 0) return "a standard action is paid for no attack";
        if (!what.Settled) return "something is still under way";
        return null;
    }

    // A weapon whose length the game takes as it is: it does so beyond 10 feet only, and shortens the others to 2 or 6 feet.
    private static Kingmaker.Items.ItemEntityWeapon Long(string name, float metres) => Like(table.Rider.Body.PrimaryHand.Weapon.Blueprint, name, type => type.Set("m_IsNatural", name == "fangs").Set("m_AttackRange", new Kingmaker.Utility.Feet(metres / 0.3048f)));
    private static void Takes(Kingmaker.Items.Slots.WeaponSlot slot, Kingmaker.Items.ItemEntityWeapon weapon) { if (slot.HasItem) slot.RemoveItem(); slot.InsertItem(weapon); }

    private const string Reaches = "reaches", Last = "last 5 cm", Short = "just short", Far = "far short";
    private static string Band(Spot spot) { var past = spot.Gap - spot.Bite; return past <= 0 ? Reaches : past <= Allowance ? Last : past <= 2 * Allowance ? Short : Far; }

    [Scenario("The animal beside its rider's strike, with a weapon that reaches, that is up to 5 cm short, just shorter than that, or far short: in a charge and in turns it never takes a step, whether it strikes or not, and it strikes and pays once or not at all; on an ordinary order in real time it may ride on until it reaches, and no farther",
        "club, charge, reaches, real time", "club, charge, reaches, turns", "club, charge, last 5 cm, real time", "club, charge, last 5 cm, turns", "spear, charge, far short, real time", "spear, charge, far short, turns",
        "long weapons, charge, reaches, real time", "long weapons, charge, reaches, turns", "long weapons, charge, last 5 cm, real time", "long weapons, charge, last 5 cm, turns", "long weapons, charge, just short, real time", "long weapons, charge, just short, turns",
        "club, attack, reaches, real time", "club, attack, reaches, turns", "club, attack, last 5 cm, real time", "club, attack, last 5 cm, turns", "spear, attack, reaches, real time", "spear, attack, reaches, turns",
        "spear, attack, last 5 cm, real time", "spear, attack, last 5 cm, turns", "spear, attack, just short, real time", "spear, attack, just short, turns", "spear, attack, far short, real time", "spear, attack, far short, turns")]
    private static void Animal(string kind)
    {
        var parts = kind.Split(new[] { ", " }, StringSplitOptions.None);
        var charge = parts[1] == "charge"; var turns = parts[3] == "turns";
        var past = parts[2] == Reaches ? -0.05f : parts[2] == Last ? 0.03f : parts[2] == Short ? 0.08f : 1f;
        var order = Arranged(parts[0], charge, turns, past);
        var what = Settle(order, turns);
        Report("impact", what.Rider.Impact);
        Runner.Measured("until the order is over: " + what);
        table.Check(Band(what.Rider.Impact) == parts[2], "the animal's weapon at the rider's strike: " + Band(what.Rider.Impact));
        table.Check(Wrong(what) == null, "nothing is wrong: " + Wrong(what));
    }
    // An order whose strike the animal meets with a weapon this much too short.
    private static Given Arranged(string weapons, bool charge, bool turns, float past)
    {
        // A charge ends with the first step within the rider's weapon, 0.49 m each; started 0.275 m farther off that is in the last 5 cm.
        Begin("Smilodon", turns, weapons == "club" && charge && past > 0 ? 8.275f : weapons == "long weapons" ? 10 : 8, weapons == "spear");
        if (weapons == "long weapons")
        {
            Takes(table.Rider.Body.PrimaryHand, Long("lance", 4));
            // Ridden from 10 m the charge ends 3.867 m short of the enemy's body, which the caller checks by the weapon's band.
            Takes(table.Mount.Body.AdditionalLimbs[0], Long("fangs", 3.867f - past));
        }
        // An ordinary order from where the pair already stands.
        if (!charge) { table.Moves(enemy, table.Mount.Position.x + table.Mount.View.Corpulence + enemy.View.Corpulence + Range(table.Mount) + past, 0); table.Frames(3); }
        Follow();
        return Orders(charge, enemy);
    }

    [Scenario("The rule for the animal can fail: a step nobody asked for and a strike out of reach are refused although an attack was made; a strike in the last 5 cm is not",
        "a step, real time", "a step, turns", "a step beside an attack, real time", "a step beside an attack, turns", "a step beside an ordinary attack, real time", "a step beside an ordinary attack, turns", "a strike out of reach, real time", "a strike out of reach, turns", "the last 5 cm, real time", "the last 5 cm, turns")]
    private static void Refuses(string kind)
    {
        var parts = kind.Split(new[] { ", " }, StringSplitOptions.None); var turns = parts[1] == "turns";
        // The animal strikes in this charge too, or the order is an ordinary one.
        var beside = parts[0].EndsWith("attack") || parts[0].StartsWith("the last");
        var order = Arranged(beside ? "club" : "spear", !parts[0].Contains("ordinary"), turns, parts[0].StartsWith("the last") ? 0.03f : -0.05f);
        var bite = table.Mount.Body.AdditionalLimbs[0].Weapon;
        Action plant = parts[0].StartsWith("a step") ? () => table.Moves(table.Mount, table.Mount.Position.x + 0.3f, 0)
            : parts[0].StartsWith("a strike") ? () => Kingmaker.RuleSystem.Rulebook.Trigger(new RuleAttackWithWeapon(table.Mount, enemy, bite, 0) { IsCharge = true }) : (Action)null;
        var what = Settle(order, turns, plant);
        var wrong = Wrong(what);
        Runner.Measured("planted " + (plant == null ? "nothing" : parts[0]) + ": " + what + "; refused: " + (wrong ?? "no"));
        table.Check(what.Bites.Length == (beside || parts[0].StartsWith("a strike") ? 1 : 0), "attacks of the animal: " + what.Bites.Length);
        table.Check(plant == null ? wrong == null && Band(what.Rider.Impact) == Last : wrong != null && wrong.StartsWith(parts[0].StartsWith("a step") ? "a step after the rider's strike" : "the animal strikes out of its reach"), "the verdict: " + wrong);
    }

    [Scenario("An order at the edge of the rider's weapon: up to 5 cm beyond it the rider strikes from where the pair stands, farther off the pair walks first; after the strike the animal rides on only in real time, and only until it reaches",
        "club, inside, real time", "club, inside, turns", "club, last 5 cm, real time", "club, last 5 cm, turns", "club, beyond, real time", "club, beyond, turns",
        "spear, inside, real time", "spear, inside, turns", "spear, last 5 cm, real time", "spear, last 5 cm, turns", "spear, beyond, real time", "spear, beyond, turns")]
    private static void Edge(string kind)
    {
        var parts = kind.Split(new[] { ", " }, StringSplitOptions.None);
        var turns = parts[2] == "turns";
        Begin("Smilodon", turns, 9, parts[0] == "spear");
        table.Moves(enemy, table.Mount.Position.x + PairReach + (parts[1] == "inside" ? -0.05f : parts[1] == "beyond" ? 0.3f : 0.04f), 0);
        table.Frames(3);
        Follow();
        var order = Orders(false, enemy);
        var strike = Struck(order, table.Rider, "the rider strikes");
        var walked = came;
        Report("impact", strike.Impact);
        table.Check(parts[1] == "beyond" ? walked > 0.2f : walked == 0, "the pair walked only for the target out of reach: " + walked);
        table.Check(strike.Hit && strike.Impact.Tolerated && strike.Impact.Gap <= strike.Impact.Weapon + Allowance && (parts[1] == Last ? !strike.Impact.Within : parts[1] != "inside" || strike.Impact.Within), "and the strike is within the weapon and 5 cm");
        var what = Settle(order, turns);
        Runner.Measured("walked before the strike " + M(walked) + "; until the order is over: " + what);
        table.Check(Wrong(what) == null, "nothing is wrong: " + Wrong(what));
        if (turns) table.Check(Mathf.Abs(Table.Walked(table.Mount) - table.CostOf(walked)) < 0.05f, "the walk is the animal's and is paid: " + Table.Walked(table.Mount) + " for " + walked);
    }

    // ---- What counts as the strike of an order ----

    [Scenario("Only a completed attack with a die, by this actor, on this target, of this order and kind counts as its strike", "real time", "turns")]
    private static void Counts(string mode)
    {
        Begin("Smilodon", mode == "turns", 8);
        var other = table.World.Enemy("Other", 7, 9); other.Stats.HitPoints.BaseValue = 100000;
        Follow();
        Action<Given, UnitEntityData, Strike, string> refused = (order, by, strike, why) =>
        {
            Runner.Measured("refused as the strike of order " + order.Number + " by " + by.UniqueId + ": " + strike + ": " + NotOf(order, by, strike));
            table.Check(NotOf(order, by, strike) == why, "refused because: " + why + ", not: " + NotOf(order, by, strike));
        };
        // An attack that begins and never throws its die: nothing is counted.
        var empty = new RuleAttackWithWeapon(table.Rider, enemy, table.Rider.Body.PrimaryHand.Weapon, 0);
        strikes.OnEventAboutToTrigger(empty); strikes.OnEventDidTrigger(empty);
        table.Check(empty.AttackRoll == null && strikes.All.Count == 0, "an attack without a die is no strike");
        var charge = Orders(true, enemy);
        var struck = Struck(charge, table.Rider, "the rider strikes");
        Runner.Measured("counted as the strike of order 1 by Rider: " + struck);
        table.Check(struck.Command != null && struck.Command.Executor == table.Rider && struck.From == charge && struck.Die == 19, "the charge's own strike");
        refused(charge, table.Mount, struck, "somebody else's");
        refused(new Given { Number = 1, Charge = true, On = other }, table.Rider, struck, "another target");
        refused(new Given { Number = 1, Charge = true, On = enemy }, table.Rider, struck, "an earlier order's");
        charge.Charge = false; refused(charge, table.Rider, struck, "the other kind of attack"); charge.Charge = true;
        // An attack that no command carries.
        Kingmaker.RuleSystem.Rulebook.Trigger(new RuleAttackWithWeapon(table.Rider, enemy, table.Rider.Body.PrimaryHand.Weapon, 0) { IsCharge = true });
        refused(charge, table.Rider, strikes.All.Last(), "no command carried it");
        // A reaction of the same rider against the same enemy while the order stands.
        table.Seconds(2);
        var before = strikes.All.Count;
        table.Later(0, () => table.Rider.Commands.Run(new UnitAttackOfOpportunity(enemy)));
        table.Until(() => strikes.All.Count > before, 5, "the rider reacts");
        var reaction = strikes.All.Last();
        table.Check(reaction.Command is UnitAttackOfOpportunity && reaction.Die == 19, "a real reaction");
        refused(charge, table.Rider, reaction, "a reaction");
        // A new order: nothing of the charge counts for it, and only its own strike does.
        if (mode == "turns") { table.TurnOf(enemy); table.TurnOf(table.Rider); } else table.Seconds(3);
        var next = Orders(false, enemy);
        table.Frames(1);
        table.Check(strikes.All.Count > 2 && By(next, table.Rider).Length == 0, "the new order has no strike yet");
        refused(next, table.Rider, struck, "an earlier order's");
        var own = Struck(next, table.Rider, "the rider strikes for the new order");
        table.Check(own != struck && own.From == next && !own.Charge && own.Command != struck.Command, "its own strike, by a command of its own");
        Runner.Measured("counted as the strike of order 2 by Rider: " + own);
    }

    // ---- What the enemy provokes after the charge ----

    private static int Reactions(UnitEntityData unit) => strikes.Of(unit).Count(one => one.Reaction);
    // The enemy attacks by a command of its own, in its own turn.
    private static Strike Attacks(UnitEntityData on, bool turns)
    {
        if (turns) table.TurnOf(enemy);
        var before = strikes.Of(enemy).Length;
        table.Gives(enemy, new UnitAttack(on));
        table.Until(() => strikes.Of(enemy).Length > before, 8, "the enemy attacks");
        return strikes.Of(enemy)[before];
    }
    // With a bow: the game lets everybody who threatens the archer react.
    private static Strike Shoots(bool turns)
    {
        Takes(enemy.Body.PrimaryHand, Like(table.Rider.Body.PrimaryHand.Weapon.Blueprint, "bow", type => type.Set("m_AttackType", AttackType.Ranged).Set("m_AttackRange", new Kingmaker.Utility.Feet(60))));
        table.Check(Reactions(table.Rider) + Reactions(table.Mount) == 0, "nobody reacts before the enemy provokes");
        var shot = Attacks(table.Rider, turns);
        table.Check(shot.Rule.Weapon.Blueprint.IsRanged && shot.On == table.Rider, "the enemy shoots at the rider");
        table.Seconds(2);
        return shot;
    }

    [Scenario("The enemy shoots after the charge: whoever threatens it by the game's own rule reacts, once; the seated rider of a broad animal does not",
        "Horse, real time", "Horse, turns", "Smilodon, real time", "Smilodon, turns", "Smilodon at its last 5 cm, real time", "Smilodon at its last 5 cm, turns")]
    private static void Provoked(string kind)
    {
        var parts = kind.Split(new[] { ", " }, StringSplitOptions.None); var turns = parts[1] == "turns";
        var animal = parts[0].Split(' ')[0];
        Begin(animal, turns, parts[0] == animal ? 8 : 8.275f);
        Follow();
        var strike = Struck(Orders(true, enemy), table.Rider, "the rider strikes");
        Report("impact", strike.Impact);
        table.Seconds(1);
        bool rider = strike.Impact.RiderThreatens, mount = strike.Impact.MountThreatens;
        table.Check(rider == (animal == "Horse") && mount == (parts[0] == animal), "the rider threatens: " + rider + ", the animal: " + mount);
        var shot = Shoots(turns);
        Runner.Measured("after the shot: reactions of the rider " + Reactions(table.Rider) + ", of the animal " + Reactions(table.Mount));
        table.Check(Reactions(table.Rider) == (rider ? 1 : 0) && Reactions(table.Mount) == (mount ? 1 : 0), "reactions: rider " + Reactions(table.Rider) + ", animal " + Reactions(table.Mount));
        table.Check(strikes.All.Where(one => one.Reaction).All(one => one.Threatens && one.Hit && one.On == enemy && strikes.All.IndexOf(one) > strikes.All.IndexOf(shot)), "each a completed one by somebody who threatens, after the shot");
    }

    // ---- The Cavalier's features that ask for the rider's threat ----

    // The mod's own component, filled as its class registration fills it. The registration itself needs the game's shipped blueprints and is not played here.
    private static BlueprintComponent Component(string type, params object[] fields)
    {
        var part = (BlueprintComponent)ScriptableObject.CreateInstance(Loaded(type));
        for (var field = 0; field < fields.Length; field += 2) part.Set((string)fields[field], fields[field + 1]);
        return part;
    }
    private static Kingmaker.Blueprints.Classes.BlueprintFeature Learns(UnitEntityData unit, string name, params BlueprintComponent[] parts)
    {
        var feature = table.World.Blueprint<Kingmaker.Blueprints.Classes.BlueprintFeature>(name, made => { made.Groups = new Kingmaker.Blueprints.Classes.FeatureGroup[0]; made.Ranks = 1; made.ComponentsArray = parts; });
        unit.Descriptor.Progression.Features.AddFeature(feature);
        return feature;
    }
    // What the features add to an attack, read while the game works the attack out.
    private sealed class Effects : IGlobalSubscriber, IGlobalRulebookHandler<RuleCalculateAC>, IGlobalRulebookHandler<RuleCalculateWeaponStats>, IGlobalRulebookHandler<RuleCalculateAttackBonus>, IGlobalRulebookHandler<RuleAttackWithWeapon>
    {
        public BlueprintScriptableObject Mark;
        private int defense, attack, damage;
        public readonly List<KeyValuePair<Strike, int[]>> All = new List<KeyValuePair<Strike, int[]>>();
        private static int Morale(Kingmaker.EntitySystem.Stats.ModifiableValue stat) => stat.Modifiers.Where(one => one.ModDescriptor == Kingmaker.Enums.ModifierDescriptor.Morale).Sum(one => one.ModValue);
        public void OnEventAboutToTrigger(RuleAttackWithWeapon rule) { defense = attack = damage = 0; }
        public void OnEventDidTrigger(RuleAttackWithWeapon rule) => All.Add(new KeyValuePair<Strike, int[]>(strikes.All.Single(one => one.Rule == rule), new[] { defense, attack, damage }));
        public void OnEventAboutToTrigger(RuleCalculateAC rule) { }
        public void OnEventDidTrigger(RuleCalculateAC rule) => defense = rule.BonusSources.Where(one => one.Source != null && one.Source.Blueprint == Mark).Sum(one => one.Bonus);
        public void OnEventAboutToTrigger(RuleCalculateWeaponStats rule) { }
        public void OnEventDidTrigger(RuleCalculateWeaponStats rule) => damage = Morale(rule.Initiator.Stats.AdditionalDamage);
        public void OnEventAboutToTrigger(RuleCalculateAttackBonus rule) { }
        public void OnEventDidTrigger(RuleCalculateAttackBonus rule) => attack = Morale(rule.Initiator.Stats.AdditionalAttackBonus);
        public int[] Of(Strike strike) => All.Single(one => one.Key == strike).Value;
    }

    [Scenario("After a charge the Cavalier's features follow the rider's threat: Demanding Challenge weakens the challenged enemy for others, the Cockatrice's rider alone with it does more damage, the Shroud's rider answers its hit; none of it where the rider only struck",
        "Demanding Challenge, Horse, real time", "Demanding Challenge, Horse, turns", "Demanding Challenge, Smilodon, real time", "Demanding Challenge, Smilodon, turns", "Demanding Challenge, Horse unchallenged, real time",
        "Cockatrice, Horse, real time", "Cockatrice, Horse, turns", "Cockatrice, Smilodon, real time", "Cockatrice, Smilodon, turns", "Cockatrice, Horse unchallenged, real time",
        "Shroud, Horse, real time", "Shroud, Horse, turns", "Shroud, Smilodon, real time", "Shroud, Smilodon, turns", "Shroud, Horse unchallenged, real time")]
    private static void Features(string kind)
    {
        var parts = kind.Split(new[] { ", " }, StringSplitOptions.None); var turns = parts[2] == "turns";
        var animal = parts[1].Split(' ')[0]; var challenged = parts[1] == animal;
        Begin(animal, turns, 8);
        // Level 15 in a class of that name, the challenge's mark and the one feature.
        var cavalier = table.World.Blueprint<Kingmaker.Blueprints.Classes.BlueprintCharacterClass>("cavalier");
        table.Rider.Descriptor.Progression.Classes.Add(new ClassData(cavalier) { Level = 15 });
        var demanding = Learns(table.Rider, "demanding challenge");
        var mark = table.World.Blueprint<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>("challenge mark", made => made.ComponentsArray = new[] { Component("CavalierChallengeMark", "DemandingFeature", demanding, "CavalierClass", cavalier) });
        if (parts[0] == "Cockatrice") Learns(table.Rider, "cockatrice", Component("CavalierSoleThreatDamage", "Mark", mark, "CavalierClass", cavalier));
        if (parts[0] == "Shroud")
        {
            Learns(table.Rider, "shroud", Component("CavalierShroudStand", "Mark", mark));
            BlueprintRoot.Instance.SystemMechanics.Set("UndeadType", Learns(enemy, "undead"));
        }
        UnitEntityData friend = null;
        if (parts[0].StartsWith("Demanding"))
        {
            friend = table.Companion("Friend", enemy.Position.x + 1.5f, 0);
            friend.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
            Takes(friend.Body.PrimaryHand, Like(table.Rider.Body.PrimaryHand.Weapon.Blueprint, "friend's club", type => { }));
            Restart.Knows(friend, enemy); friend.JoinCombat();
            table.Until(() => friend.CombatState.CanActInCombat, 12, "the friend may act");
            if (turns) table.TurnOf(table.Rider);
        }
        var effects = new Effects { Mark = mark }; EventBus.Subscribe(effects);
        if (challenged) table.Check((bool)Loaded("CavalierChallengeService").Call("Begin", table.Rider, enemy, mark, new Kingmaker.UnitLogic.Mechanics.MechanicsContext(table.Rider, table.Rider.Descriptor, mark, null, null)), "the challenge is accepted");
        Follow();
        var charge = Struck(Orders(true, enemy), table.Rider, "the rider strikes");
        Report("impact", charge.Impact);
        bool threatens = charge.Impact.RiderThreatens, works = threatens && challenged;
        table.Check(threatens == (animal == "Horse"), "the rider threatens: " + threatens);
        table.Seconds(1);
        Action<string, Strike, int, int> adds = (what, strike, place, value) =>
        {
            Runner.Measured(what + ": " + strike + "; defense " + effects.Of(strike)[0] + ", attack " + effects.Of(strike)[1] + ", damage " + effects.Of(strike)[2]);
            table.Check(effects.Of(strike)[place] == value, what + ": " + effects.Of(strike)[place] + ", expected " + value);
        };
        Func<UnitEntityData, Strike> reaction = unit => strikes.Of(unit).Single(one => one.Reaction);
        switch (parts[0])
        {
            case "Demanding Challenge":
                adds("the animal in the charge", strikes.Of(table.Mount).Single(), 0, works ? -2 : 0);
                Shoots(turns);
                adds("the friend reacts to the shot", reaction(friend), 0, works ? -2 : 0);
                adds("the animal reacts to the shot", reaction(table.Mount), 0, works ? -2 : 0);
                if (threatens) adds("the rider reacts to the shot", reaction(table.Rider), 0, 0);
                table.Check(Reactions(table.Rider) == (threatens ? 1 : 0), "reactions of the rider: " + Reactions(table.Rider));
                break;
            case "Cockatrice":
                adds("the rider's charge", charge, 2, works ? 4 : 0);
                Shoots(turns);
                table.Check(Reactions(table.Rider) == (threatens ? 1 : 0), "reactions of the rider: " + Reactions(table.Rider));
                if (threatens) adds("the rider reacts to the shot", reaction(table.Rider), 2, works ? 4 : 0);
                if (turns) table.TurnOf(table.Rider);
                adds("the rider's next order", Struck(Orders(false, enemy), table.Rider, "the rider strikes again"), 2, works ? 4 : 0);
                break;
            default:
                // The animal is the rider's ally and beside them; its enemy has its club.
                var hit = Attacks(table.Mount, turns);
                table.Check(hit.Hit && hit.Rule.Weapon.Blueprint.IsMelee && hit.On == table.Mount, "the undead hits the animal");
                table.Seconds(3);
                Runner.Measured("after the hit: reactions of the rider " + Reactions(table.Rider) + ", of the animal " + Reactions(table.Mount));
                table.Check(Reactions(table.Rider) == (works ? 1 : 0) && Reactions(table.Mount) == 0, "the rider answers the hit if they threaten: " + Reactions(table.Rider));
                if (works) adds("the rider's answer", reaction(table.Rider), 1, 2);
                break;
        }
    }
}
