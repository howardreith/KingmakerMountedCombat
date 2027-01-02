using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.TurnBasedMode.Controllers;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Projectiles;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using UnityEngine;

// Ordinary shots of a mounted archer in the game's own rules: whom they may be aimed at, who acts, what each of them pays, how often
// anybody shoots or strikes, and the attack roll as the game applied it. Only an arrow's flight is stood in for: it lands at once.
static partial class Archery
{
    private static Table table;
    private static UnitEntityData enemy;
    private static Shots shots;
    private static readonly List<string> arrows = new List<string>();
    private static bool mounted, turns;

    // Every attack roll, with the moment it was made, the command it was made by and what its target was like just then.
    private sealed class Shot
    {
        public RuleAttackRoll Roll;
        public double At;
        public UnitCommand By;
        public string Target;
        public bool Seen;
    }

    private sealed class Shots : IGlobalSubscriber, IGlobalRulebookHandler<RuleAttackRoll>
    {
        public readonly List<RuleAttackRoll> All = new List<RuleAttackRoll>(), Reactions = new List<RuleAttackRoll>();
        public readonly List<Shot> Told = new List<Shot>();
        public Action<int> After = count => { };
        public void OnEventAboutToTrigger(RuleAttackRoll rule) { }
        public void OnEventDidTrigger(RuleAttackRoll rule)
        {
            if ((int)rule.Roll < 1) return;
            if (rule.RuleAttackWithWeapon != null && rule.RuleAttackWithWeapon.IsAttackOfOpportunity) { Reactions.Add(rule); return; }
            All.Add(rule);
            Book book;
            // An attack may begin, strike and be broken off within one frame.
            if (books.TryGetValue(rule.Initiator, out book)) book.Begins(rule.Initiator.Commands.Standard);
            Told.Add(new Shot { Roll = rule, At = clock, By = rule.Initiator.Commands.Standard, Target = Life(rule.Target), Seen = !Ground.Hidden(rule.Initiator.Position, rule.Target.Position) });
            After(All.Count(one => one.Initiator == rule.Initiator));
        }
        public List<RuleAttackRoll> By(UnitEntityData unit) => All.Where(rule => rule.Initiator == unit).ToList();
    }

    private static string Life(UnitEntityData unit)
    {
        var state = unit.Descriptor.State;
        return state.IsDead || state.IsFinallyDead ? "dead" : state.IsUnconscious ? "unconscious" : state.Prone.Active || state.HasCondition(UnitCondition.Prone) ? "prone" : "standing";
    }

    // The actions of a unit that are spent: standard, move and swift.
    private struct Spent
    {
        public float Standard, Move, Swift;
        public static Spent Of(UnitEntityData unit) { var now = unit.CombatState.Cooldown; return new Spent { Standard = now.StandardAction, Move = now.MoveAction, Swift = now.SwiftAction }; }
        public override string ToString() => Standard.ToString("0.00") + "/" + Move.ToString("0.00") + "/" + Swift.ToString("0.00");
    }

    // One payment: the command it was for, and what its owner had spent just before and just after the game's own call that charges for it.
    private sealed class Payment
    {
        public UnitCommand For;
        public Spent Before, After;
        // The game's price of an attack. In turns it is added, a full attack costing the move action as well. Without turns an attack is six
        // seconds from its start, and the move action is not touched.
        public bool Right(bool full, float since) => Near(Before.Swift, After.Swift) &&
            (turns ? Near(After.Standard - Before.Standard, 6) && Near(After.Move - Before.Move, full ? 3 : 0) : Near(Before.Standard, 0) && Near(After.Standard, 6 - since) && Near(After.Move, Before.Move));
        public bool Fair;
    }
    private static bool Near(float one, float other) => Math.Abs(one - other) < 0.001f;

    // What one of the two began and paid, by the command itself: the game's own commands, its own call that charges for each of them, and
    // what is spent, looked at after every frame.
    private sealed class Book
    {
        public readonly List<UnitCommand> Begun = new List<UnitCommand>();
        // What was still to be waited for when each of them began, and every payment.
        public readonly List<float> Waited = new List<float>();
        public readonly List<Payment> Paid = new List<Payment>();
        // Whatever became more or less without a payment, a step or the time that goes by.
        public readonly List<string> Unexplained = new List<string>();
        // How long the unit has walked, by its own steps: when, and how many seconds of movement.
        public readonly List<KeyValuePair<double, float>> Walked = new List<KeyValuePair<double, float>>();
        public float Cooldown => Last.Standard;
        public Spent Last;
        // Since the last look.
        public float PaidStandard, PaidMove, PaidSwift;
        public Vector3 Stood;
        public Book(UnitEntityData unit) { Last = Spent.Of(unit); Stood = unit.Position; }
        public void Begins(UnitCommand order) { if (order != null && !Begun.Contains(order)) { Begun.Add(order); Waited.Add(Cooldown); } }
    }
    private static readonly Dictionary<UnitEntityData, Book> books = new Dictionary<UnitEntityData, Book>();
    private static double clock;

    private static void Look()
    {
        clock += GameWorld.FrameSeconds;
        // Animals have no animations here, and the mod says so when the Horse's bite finds none to play. The bite itself does not need it.
        ErrorLog.Errors.RemoveAll(line => line.Contains("Exact KMC Horse Bite animation rejected: expected one native Bite SpecialAttack action, observed 0."));
        foreach (var entry in books)
        {
            var book = entry.Value; var order = entry.Key.Commands.Standard; var now = Spent.Of(entry.Key);
            if (order != null && order.IsStarted) book.Begins(order);
            var step = Table.Level(entry.Key.Position - book.Stood).magnitude / (entry.Key.Blueprint.Speed.Meters / 3);
            if (step > 0.0001f) book.Walked.Add(new KeyValuePair<double, float>(clock, step));
            // In turns a step is charged as it is made. Time gives back a frame at a time, in turns only while nobody can act.
            var passes = !turns || TurnBased.Controllers.CombatController.IsPassing() || table.Turn == null || table.Turn.Unit != table.Rider;
            Func<float, float, float, float, bool> explained = (was, paid, walked, left) =>
                left <= was + paid + walked + 0.001f && left >= Math.Max(0, was + paid - (passes ? GameWorld.FrameSeconds : 0)) - 0.001f;
            if (!explained(book.Last.Standard, book.PaidStandard, 0, now.Standard) || !explained(book.Last.Swift, book.PaidSwift, 0, now.Swift) ||
                !explained(book.Last.Move, book.PaidMove, turns ? step + 0.06f : 0, now.Move))
                book.Unexplained.Add("at " + clock.ToString("0.00") + " s " + book.Last + " became " + now);
            book.Last = now; book.PaidStandard = book.PaidMove = book.PaidSwift = 0; book.Stood = entry.Key.Position;
        }
    }

    // The game's one call that charges a unit for a command, before and after.
    private static void Charges(UnitCommand command, out Payment __state) => __state = new Payment { For = command, Before = Spent.Of(command.Executor) };
    private static void Charged(UnitCommand command, Payment __state)
    {
        Book book;
        if (!books.TryGetValue(command.Executor, out book)) return;
        __state.After = Spent.Of(command.Executor);
        // Attacks only. An attack of opportunity and a ride pass here too and have no price: if anything changed for one, it stays unexplained.
        if (!(command is Kingmaker.UnitLogic.Commands.UnitAttack)) return;
        __state.Fair = __state.Right(TurnBased.Utility.UnitCommandExtensions.IsFullRoundAction(command), command.TimeSinceStart);
        book.PaidStandard += __state.After.Standard - __state.Before.Standard;
        book.PaidMove += __state.After.Move - __state.Before.Move;
        book.PaidSwift += __state.After.Swift - __state.Before.Swift;
        book.Paid.Add(__state);
    }

    // From an attack before all this.
    private static void MustRecover(UnitEntityData unit, float seconds) { unit.CombatState.Cooldown.StandardAction = seconds; books[unit].Last = Spent.Of(unit); }

    // Without turns the three shots take their time; then the attack itself is over.
    private static void Volley(int attacks = 1)
    {
        table.Until(() => By(table.Rider) >= attacks * Shooting, 16, "the rider's whole attack");
        table.Seconds(.6);
        Runner.Measured("the rider strikes at " + string.Join(", ", shots.Told.Where(shot => shot.Roll.Initiator == table.Rider).Select(shot => shot.At.ToString("0.00")).ToArray()) + " s");
    }

    // Without turns an order outlives its attacks, and after one attack nothing shows yet whether it does. So every case is seen through
    // until the archer has been ready again: the pair's order goes on with a second attack like the first, and ends when it is told to
    // stop. Everything else is over by then and does nothing more.
    private static void SeenThrough(bool goesOn, int attacks = 1)
    {
        if (goesOn)
        {
            table.Check(Ordered, "the order goes on");
            var order = Order;
            Volley(++attacks);
            table.Check(Ordered && Order == order, "it is still the same order");
            Lawful(table.Rider, attacks, Shooting, "the rider, once more");
            table.Stop();
            table.Frames(2);
        }
        var rolls = shots.All.Count;
        if (!goesOn) Over();
        table.Until(() => Table.Standard(table.Rider) == 0 && Table.Standard(table.Mount) == 0, 12, "both are ready again");
        table.Seconds(1.5);
        table.Check(shots.All.Count == rolls, "nothing more comes of it: " + (shots.All.Count - rolls));
        Lawful(table.Rider, attacks, Shooting, "the rider, seen through");
        Lawful(table.Mount, -1, Biting, "the animal, seen through");
        Over();
    }

    // Each attack is one command of its own, begun when its unit was ready, paid once if it struck and not at all if it did not, and never
    // longer than the unit's routine. So nothing is made up for, given back or done twice, however many attacks real time allows.
    private static void Lawful(UnitEntityData unit, int attacks, int routine, string what)
    {
        var book = books[unit];
        var struck = shots.Told.Where(shot => shot.Roll.Initiator == unit).ToList();
        Runner.Measured(what + ": " + unit.UniqueId + " began " + book.Begun.Count + ", waited " + string.Join("/", book.Waited.Select(one => one.ToString("0.##")).ToArray()) + ", paid " + string.Join(", ", book.Paid.Select(one => one.Before + " to " + one.After).ToArray()) + ", rolls by command " +
            string.Join("/", book.Begun.Select(one => struck.Count(shot => shot.By == one) + "").ToArray()));
        table.Check(struck.All(shot => shot.By != null && book.Begun.Contains(shot.By)), "every roll belongs to a command that was begun");
        table.Check(book.Waited.All(one => one < 0.01f), "nobody begins before they are ready");
        foreach (var one in book.Begun) table.Check(book.Paid.Count(paid => paid.For == one) == (struck.Any(shot => shot.By == one) ? 1 : 0) && struck.Count(shot => shot.By == one) <= routine, "each attack is paid once and no longer than it may be");
        table.Check(book.Paid.Count == book.Begun.Count(one => struck.Any(shot => shot.By == one)), "nothing else is paid");
        table.Check(book.Paid.All(one => one.Fair), "each payment is the game's own price, no more and no less, and of no other action");
        table.Check(book.Unexplained.Count == 0, "nothing is spent or given back besides: " + string.Join("; ", book.Unexplained.ToArray()));
        table.Check(attacks < 0 || book.Paid.Count == attacks, unit.UniqueId + " attacks " + attacks + " time(s): " + book.Paid.Count);
    }

    private static bool Fly(UnitEntityData launcher, TargetWrapper target, RulebookEvent ruleOnHit, ref Projectile __result)
    {
        arrows.Add(launcher.UniqueId + ">" + target.Unit.UniqueId);
        __result = (Projectile)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Projectile));
        if (ruleOnHit != null) Rulebook.Trigger(ruleOnHit);
        return false;
    }
    private static bool Nothing() => false;
    // What UnitViewHandsEquipment.StartCombatChangeAnimation does besides moving the hands: while they move no command begins, and a
    // further change interrupts nothing.
    private static double handsMove;
    private static bool ChangesWeapons(UnitEntityView __instance, UnitDescriptor unit)
    {
        if (unit.Unit == __instance.EntityData) Rearms(unit.Unit);
        return false;
    }
    private static void Rearms(UnitEntityData unit)
    {
        if (unit.AreHandsBusyWithAnimation) return;
        if (unit.Commands.Standard != null) unit.Commands.Standard.InterruptAsSoonAsPossible = true;
        if (handsMove <= 0) return;
        var busy = new CountingGuard { Value = true };
        unit.View.HandsEquipment.Set("AreHandsBusyWithAnimation", busy);
        table.Later(handsMove, () => busy.Value = false);
    }

    private const string MountedArchery = "b81926bca1d24a3997cdc8471a84014b";

    // An archer with three shots by right on the mod's own Horse as it registers it (a bite and two hooves), and an enemy this far away.
    private const int Shooting = 3, Biting = 3;
    private static void Meet(string how, float metres, string weapon = "bow", string coverMod = null, bool company = false)
    {
        handsMove = 0; mounted = !how.StartsWith("on foot"); turns = !how.EndsWith("real time");
        Restart.Install();
        var harmony = HarmonyInstance.Create("kmc.tests.arrows");
        const BindingFlags any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        Func<string, HarmonyMethod> stand = name => new HarmonyMethod(typeof(Archery).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic));
        harmony.Patch(typeof(Kingmaker.Controllers.Projectiles.ProjectileController).GetMethod("Launch", new[] { typeof(UnitEntityData), typeof(TargetWrapper), typeof(BlueprintProjectile), typeof(RuleAttackRoll), typeof(RulebookEvent) }), stand("Fly"));
        harmony.Patch(typeof(Projectile).GetMethod("CalculateMissTarget", any), stand("Nothing"));
        harmony.Patch(typeof(UnitEntityView).GetMethod("HandleUnitChangeActiveEquipmentSet", any), stand("ChangesWeapons"));
        harmony.Patch(typeof(Kingmaker.Controllers.Units.UnitActionController).GetMethod("UpdateCooldowns", any), stand("Charges"), stand("Charged"));
        // The weapon as it is seen in the hand.
        foreach (var shown in typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment).GetMethods(any).Where(one => one.Name.StartsWith("Handle"))) harmony.Patch(shown, stand("Nothing"));
        if (coverMod == "before") TakeFlanking();
        if (coverMod == "alone") TakeWild();
        table = new Table(mounted, "Horse", world => { Stock.Register(world); if (coverMod == "after") TakeFlanking(); });
        enemy = table.World.Enemy("Enemy", 60, 0);
        Restart.Rolls ignored;
        Restart.Meet(table, enemy, out ignored);
        table.Rider.Stats.BaseAttackBonus.BaseValue = 11;
        var club = table.Rider.Body.PrimaryHand.Weapon.Blueprint;
        table.Check(table.Mount.Body.AdditionalLimbs.Select(limb => limb.Weapon.Blueprint.name).SequenceEqual(new[] { "Bite1d4", "Hoof1d4", "Hoof1d4" }), "the Horse has its own bite and hooves");
        foreach (var limb in table.Mount.Body.AdditionalLimbs) { limb.Weapon.Blueprint.Set("m_Type", Copy(club, limb.Weapon.Blueprint.name).Type).Set("m_DamageType", club.Get("m_DamageType")).Set("m_VisualParameters", club.Get("m_VisualParameters")); limb.Weapon.Blueprint.Type.Set("m_IsNatural", true); }
        Hold(weapon);
        shots = new Shots(); arrows.Clear(); books.Clear(); clock = 0;
        EventBus.Subscribe(shots);
        var fighters = new List<UnitEntityData> { table.Rider, table.Mount, enemy };
        if (company) { friend = table.Companion("Friend", 0, 20); table.World.Arm(friend); fighters.Add(friend); }
        if (turns) table.Fight(fighters.ToArray()); else table.FightInRealTime(fighters.ToArray());
        table.Moves(enemy, table.Walker.Position.x + metres, 0);
        table.Frames(3);
        // Without turns everybody first waits for their initiative.
        if (!turns) foreach (var unit in new[] { table.Rider, table.Mount, enemy }) unit.CombatState.Cooldown.Initiative = 0;
        foreach (var unit in new[] { table.Rider, table.Mount }) books[unit] = new Book(unit);
        table.Watch = Look;
    }

    private static BlueprintItemWeapon Copy(BlueprintItemWeapon club, string name)
    {
        var type = UnityEngine.Object.Instantiate(club.Type); type.name = name;
        var weapon = UnityEngine.Object.Instantiate(club); weapon.name = name; weapon.Set("m_Type", type);
        return weapon;
    }

    private static BlueprintItemWeapon plain;
    private static void Hold(string name)
    {
        plain = plain ?? table.Rider.Body.PrimaryHand.Weapon.Blueprint;
        plain.Type.Category = WeaponCategory.Club;
        var weapon = Made(name);
        if (table.Rider.Body.PrimaryHand.HasItem) table.Rider.Body.PrimaryHand.RemoveItem();
        table.Rider.Body.PrimaryHand.InsertItem(new ItemEntityWeapon(weapon));
    }

    private static BlueprintItemWeapon Made(string name)
    {
        var weapon = Copy(plain, name);
        if (name != "club")
        {
            weapon.Type.Set("m_AttackType", AttackType.Ranged).Set("m_AttackRange", 60.Feet()).Set("Category", name == "bow" ? WeaponCategory.Longbow : WeaponCategory.LightCrossbow).Set("m_FighterGroup", name == "bow" ? WeaponFighterGroup.Bows : WeaponFighterGroup.Crossbows);
            var arrow = ScriptableObject.CreateInstance<BlueprintProjectile>();
            foreach (var place in new object[] { weapon, weapon.Type })
            {
                var looks = new WeaponVisualParameters();
                looks.Set("m_Projectiles", new[] { arrow });
                place.Set("m_VisualParameters", looks);
            }
        }
        return weapon;
    }

    private static int By(UnitEntityData unit) => shots.By(unit).Count;
    private static int Flown => arrows.Count(arrow => arrow == "Rider>Enemy");

    // What the pair's own controller says of its order, of what it was asked and of what it sent.
    private static object Pair => AppDomain.CurrentDomain.GetAssemblies().Single(one => one.GetName().Name == "KingmakerMountedCombat").GetTypes().Single(type => type.Name == "PatchBridge").GetField("Combat", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
    private static bool Ordered => (bool)Pair.Get("HasStockAttackIntent");
    private static long Order => (long)Pair.Get("stockIntent").Get("Generation");
    private static long Said(string name) => (long)Pair.Get(name);
    private static long Sent(UnitEntityData unit) => Said(unit == table.Mount ? "StockAttackMountDispatchCount" : "StockAttackRiderDispatchCount");

    private static bool taken;
    // How often the click itself asked the pair. In turns the game also asks while the mouse rests there.
    private static long asked;
    private static void Aim(Action then = null)
    {
        table.Select(table.Rider);
        taken = false;
        if (turns) table.Hover(new Target(enemy.View.gameObject) { Unit = enemy });
        table.CheckSelected(table.Rider);
        Table.Input(() => { if (turns && table.Turn.IgnoreClick()) return; asked = Said("StockAttackNativeRequestCount"); taken = new Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler().OnClick(enemy.View.gameObject, enemy.Position, 0); asked = Said("StockAttackNativeRequestCount") - asked; });
        if (then != null) Table.Input(then);
        table.Frames(1);
    }

    private static void Tell(string what) => Runner.Measured(what + ": taken " + taken + ", rider's rolls " + By(table.Rider) + ", arrows " + Flown + ", bites and kicks " + By(table.Mount) + ", walked " + table.Came(table.Walker) +
        ", rider paid " + Table.Walked(table.Rider) + "/" + Table.Standard(table.Rider) + ", mount paid " + Table.Walked(table.Mount) + "/" + Table.Standard(table.Mount) + " " + table.State());

    // The pair's attack goes on as an order without turns. Nothing else does.
    private static void Over()
    {
        table.Check(table.Idle, "nobody does anything any more");
        if (mounted) table.Check(!Ordered, "no order is left");
    }

    // ---- KI06B1: whom an order may be aimed at ----

    // What the game has done to a unit by the time anything asks: the state itself is put there, not the hit that leads to it.
    private static void Lies(UnitEntityData unit, string how)
    {
        if (how == "prone") { unit.Descriptor.State.AddCondition(UnitCondition.Prone); unit.Descriptor.State.Prone.Set("Active", true); }
        if (how == "unconscious") unit.Descriptor.State.Set("LifeState", UnitLifeState.Unconscious);
        if (how == "dead") unit.Descriptor.State.Set("LifeState", UnitLifeState.Dead).Set("IsFinallyDead", true);
    }

    [Scenario("An order on a standing, prone, unconscious or dead enemy: whom the archer shoots, with what", "bow, standing", "bow, prone", "bow, unconscious", "bow, dead", "club, standing", "club, prone", "club, unconscious", "club, dead")]
    static void Down(string kind) => Downs("mounted", kind);

    [Scenario("The same in real time", "bow, standing", "bow, prone", "bow, unconscious", "bow, dead", "club, standing", "club, prone", "club, unconscious", "club, dead")]
    static void DownInRealTime(string kind) => Downs("mounted, real time", kind);

    [Scenario("The same on foot", "bow, standing", "bow, prone", "bow, unconscious", "bow, dead", "club, standing", "club, prone", "club, unconscious", "club, dead")]
    static void DownOnFoot(string kind) => Downs("on foot", kind);

    [Scenario("The same on foot in real time", "bow, standing", "bow, prone", "bow, unconscious", "bow, dead", "club, standing", "club, prone", "club, unconscious", "club, dead")]
    static void DownOnFootInRealTime(string kind) => Downs("on foot, real time", kind);

    private static void Downs(string how, string kind)
    {
        var bow = kind.StartsWith("bow"); var life = kind.Split(' ')[1];
        Meet(how, bow ? 12 : 1.4f, bow ? "bow" : "club");
        Lies(enemy, life);
        table.Frames(2);
        table.Check(Life(enemy) == life, "the enemy is " + life + ": " + Life(enemy));
        var begun = Said("StockAttackIntentStartCount");
        string clicked = null;
        Aim(() => clicked = Life(enemy));
        begun = Said("StockAttackIntentStartCount") - begun;
        Runner.Measured("clicked while " + clicked + "; the pair was asked " + asked + " time(s), began " + begun + " order(s): " + Pair.Get("LastStockAttackObservation"));
        table.Check(clicked == life, "the click is made on an enemy that is " + life);
        if (turns || life == "dead") table.Seconds(7); else Volley();
        Tell(how + ", " + kind);
        // A dead enemy is no target for a click in turns. Without turns the game takes the click, and the pair drops the order it has just begun.
        var heard = mounted && (life != "dead" || !turns);
        table.Check(asked == (heard ? 1 : 0) && begun == asked, "the click asks the pair once and begins one order, or neither");
        table.Check(!heard || life != "dead" || (string)Pair.Get("LastStockAttackObservation") == "intent-cancel-target-invalid", "the order on the dead is refused for what it is");
        if (life == "dead")
        {
            Lawful(table.Rider, 0, 0, "nothing"); Lawful(table.Mount, 0, 0, "nothing");
            table.Check(shots.All.Count == 0 && arrows.Count == 0 && Sent(table.Rider) + Sent(table.Mount) == 0 && table.Came(table.Walker) == 0, "nobody shoots, strikes or walks for a dead enemy");
            Over();
            return;
        }
        table.Check(taken, "the click is taken");
        table.Check(By(table.Rider) == Shooting && shots.Told.All(shot => shot.Roll.Target == enemy && shot.Target == life), "three attacks, all at the enemy that was clicked, as it lies there: " + By(table.Rider));
        table.Check(Flown == (bow ? Shooting : 0), "an arrow for each shot: " + Flown);
        Lawful(table.Rider, 1, Shooting, "the rider");
        table.Check(table.Came(table.Walker) < 0.1f, "nobody walks: " + table.Came(table.Walker));
        // Without turns the animal bites after the rider's last blow.
        if (mounted && !turns && !bow) { table.Until(() => By(table.Mount) >= Biting, 6, "the animal's whole attack"); table.Seconds(.2); }
        Lawful(table.Mount, mounted && !bow ? 1 : 0, Biting, "the animal, which strikes only what it reaches");
        table.Check(By(table.Mount) == (mounted && !bow ? Biting : 0), "a whole attack of its own: " + By(table.Mount));
        if (!turns) SeenThrough(mounted);
    }

    [Scenario("The enemy falls after the first of three attacks: it is shot on, conscious or not, until it dies; then the order ends",
        "mounted, prone", "mounted, unconscious", "mounted, dead", "on foot, prone", "on foot, unconscious", "on foot, dead",
        "mounted, prone, real time", "mounted, unconscious, real time", "mounted, dead, real time", "on foot, prone, real time", "on foot, unconscious, real time", "on foot, dead, real time")]
    static void Falls(string kind)
    {
        Meet((kind.StartsWith("on foot") ? "on foot" : "mounted") + (kind.EndsWith("real time") ? ", real time" : ""), 12);
        var how = kind.Split(new[] { ", " }, StringSplitOptions.None)[1];
        shots.After = count => { if (count == 1) Lies(enemy, how); };
        Aim();
        if (turns || how == "dead") table.Seconds(7); else Volley();
        Tell(kind);
        table.Check(shots.Told.Select(shot => shot.Target).SequenceEqual(how == "dead" ? new[] { "standing" } : new[] { "standing", how, how }), "whom the shots found: " + string.Join(", ", shots.Told.Select(shot => shot.Target).ToArray()));
        Lawful(table.Rider, 1, Shooting, "the rider");
        Lawful(table.Mount, 0, 0, "the animal");
        table.Check(table.Came(table.Walker) == 0, "nobody walks");
        if (turns || how == "dead") Over();
        // The order was for a conscious enemy. It holds for one that is prone, not for one that is out.
        else SeenThrough(mounted && how == "prone");
    }

    [Scenario("The first strike knocks the enemy out and the second one kills: with nobody else the attack is over then, with somebody else in reach it goes there, mounted as on foot",
        "mounted", "on foot", "mounted, real time", "on foot, real time", "mounted, another near", "on foot, another near", "mounted, another near, real time", "on foot, another near, real time",
        "mounted, another near, dies at once", "on foot, another near, dies at once")]
    static void FallsThenDies(string kind)
    {
        var dies = kind.EndsWith("dies at once");
        Meet((kind.StartsWith("on foot") ? "on foot" : "mounted") + (kind.EndsWith("real time") ? ", real time" : ""), 12);
        var other = kind.Contains("another") ? Beside() : null;
        // Whoever the second one hits dies of it.
        shots.After = count => { if (count == 1) Lies(enemy, dies ? "dead" : "unconscious"); if (count == 2 && !dies) Lies(shots.All[1].Target, "dead"); };
        Aim();
        table.Seconds(8);
        Tell(kind);
        var hit = string.Join(", ", shots.Told.Select(shot => shot.Roll.Target.UniqueId + " " + shot.Target).ToArray());
        Runner.Measured("hit: " + hit);
        // When the other one dies too, only the unconscious one is left, and the game goes on to nobody who is down.
        table.Check(hit == (other == null ? "Enemy standing, Enemy unconscious" : dies ? "Enemy standing, Other standing, Other standing" : "Enemy standing, Other standing"), "whom the shots found");
        Lawful(table.Rider, 1, Shooting, "the rider");
        Lawful(table.Mount, 0, 0, "the animal");
        table.Check(table.Came(table.Walker) == 0, "nobody walks");
        if (!dies) Over();
    }

    private static UnitEntityData Beside()
    {
        var other = table.World.Enemy("Other", enemy.Position.x, 3);
        table.Rider.Memory.Add(other); table.Mount.Memory.Add(other); other.Stats.HitPoints.BaseValue = 100000;
        table.Frames(2);
        return other;
    }

    [Scenario("The enemy falls unconscious in the middle of an attack: a conscious enemy in reach comes first, and the animal's own attack goes the same way",
        "bow, another near", "bow, another near, on foot", "club, nobody else", "club, nobody else, on foot", "the animal's own, nobody else")]
    static void FallsBeside(string kind)
    {
        var own = kind.StartsWith("the animal");
        Meet(kind.EndsWith("on foot") ? "on foot" : "mounted", kind.StartsWith("bow") ? 12 : 1.4f, kind.StartsWith("bow") || own ? "bow" : "club");
        var other = kind.Contains("another") ? Beside() : null;
        var by = own ? table.Mount : table.Rider;
        shots.After = count => { if (shots.By(by).Count == 1) Lies(enemy, "unconscious"); };
        // The order is the rider's; the animal attacks after him.
        Aim();
        table.Seconds(9);
        Tell(kind);
        table.Check(By(by) == (own ? Biting : Shooting), "all attacks are made: " + By(by));
        table.Check(shots.By(by).Skip(1).All(roll => roll.Target == (other ?? enemy)), "after the first they go to " + (other ?? enemy).UniqueId);
        Lawful(table.Rider, 1, Shooting, "the rider");
        Lawful(table.Mount, own ? 1 : 0, Biting, "the animal, which starts nothing on an enemy that has fallen");
        table.Check(table.Came(table.Walker) < 0.1f, "nobody walks");
        Over();
    }

    // ---- KI06B2: who acts, how often, and who does not ----

    [Scenario("The enemy leaves the animal's reach after the rider's first shot and stays in bow range: the rest is shot, nobody rides after it", "mounted", "on foot", "mounted, real time", "on foot, real time")]
    static void Leaves(string how)
    {
        Meet(how, 1.4f);
        shots.After = count => { if (count == 1) table.Moves(enemy, table.Walker.Position.x + 14, 0); };
        Aim();
        if (turns) table.Seconds(7); else Volley();
        Tell(how);
        table.Check(By(table.Rider) == Shooting && Flown == Shooting, "all three shots: " + By(table.Rider));
        Lawful(table.Rider, 1, Shooting, "the rider");
        Lawful(table.Mount, 0, 0, "the animal");
        table.Check(table.Came(table.Walker) == 0, "nobody rides after it: " + table.Came(table.Walker));
        if (turns) { Over(); return; }
        // Real time goes on with the same order, when the archer is ready again: a new attack, begun and paid like the first.
        SeenThrough(mounted);
        table.Check(By(table.Mount) == 0 && table.Came(table.Walker) == 0, "the animal stays out of it");
    }

    [Scenario("The rider still recovers and the animal is ready: the animal does at once what it reaches, the rider follows when ready, and each pays for each attack", "bow, enemy near", "bow, enemy far", "club, enemy near")]
    static void Recovers(string kind)
    {
        var near = kind.EndsWith("near");
        Meet("mounted, real time", near ? 1.4f : 12, kind.StartsWith("bow") ? "bow" : "club");
        MustRecover(table.Rider, 3);
        Aim();
        var order = Order;
        table.Seconds(1);
        Tell("a second later");
        table.Check(books[table.Mount].Begun.Count == (near ? 1 : 0) && By(table.Mount) == (near ? 1 : 0), "the animal strikes at once if it reaches, and only then: " + By(table.Mount));
        table.Check(By(table.Rider) == 0, "the rider does not strike early");
        table.Until(() => By(table.Rider) == Shooting, 14, "the rider's own attack");
        table.Seconds(.6);
        Tell("the rider has followed");
        Lawful(table.Rider, 1, Shooting, "the rider");
        Lawful(table.Mount, near ? 1 : 0, Biting, "the animal");
        // Until both have been ready again and have gone on: each of these is a new attack of the same order, and paid as one.
        table.Until(() => books[table.Rider].Paid.Count == 2 && (!near || books[table.Mount].Paid.Count == 2), 14, "the next attacks");
        table.Seconds(2.6);
        Tell("and again");
        Lawful(table.Rider, -1, Shooting, "the rider");
        Lawful(table.Mount, near ? -1 : 0, Biting, "the animal");
        table.Check(Ordered && Order == order, "all of it is the one order");
        table.Check(table.Came(table.Mount) < 0.1f, "nobody rides: " + table.Came(table.Mount));
        table.Stop(); table.Frames(2);
        SeenThrough(false, books[table.Rider].Paid.Count);
    }

    private static void Puts(UnitEntityData unit, float x) => unit.Position = unit.View.transform.position = new Vector3(x, 0, 0);

    // As far as the quick look lets pass and a little farther than the strike itself reaches.
    private static float Edge => table.Mount.Position.x + table.Mount.View.Corpulence + enemy.View.Corpulence + table.Mount.Body.AdditionalLimbs[0].Weapon.AttackRange.Meters + 0.03f;

    // The game's own attack has begun in the pair's command, not only the command.
    private static bool Begun(UnitEntityData unit) => unit.Commands.Standard != null && unit.Commands.Standard.IsStarted && (bool)unit.Commands.Standard.Get("NativeSequenceStarted");

    // Nothing was spent, not even for a moment.
    private static void Untouched(UnitEntityData unit)
    {
        var now = Spent.Of(unit);
        table.Check(now.Standard == 0 && now.Move == 0 && now.Swift == 0 && books[unit].Paid.Count == 0 && books[unit].Unexplained.Count == 0, unit.UniqueId + " has paid nothing at all: " + now);
    }

    [Scenario("Real time: the animal was sent to strike while the archer recovers, and the enemy is out of its reach before it does, or the animal no longer sees it: the archer's order goes on, and the animal is sent again only to a strike it can make",
        "stays away", "stops at the very edge", "comes back", "ordered to stop",
        "leaves during the windup, stays away", "leaves during the windup, stops at the very edge", "leaves during the windup, comes back", "leaves during the windup, ordered to stop", "a wall comes during the windup",
        "leaves after the first bite")]
    static void LosesTheBite(string kind)
    {
        var windup = kind.Contains("during the windup"); var bitten = kind == "leaves after the first bite"; var wall = kind.StartsWith("a wall"); var edge = kind.EndsWith("very edge");
        Meet("mounted, real time", 1.4f);
        MustRecover(table.Rider, 3);
        long order = 0;
        Action goes = () => { if (wall) Ground.Hidden = Wall(table.Mount.Position.x + 0.7f); else Puts(enemy, edge ? Edge : table.Mount.Position.x + 12); };
        // All in the one frame: the click, the animal sent, the enemy gone before the animal's command begins.
        Aim(() => { order = Order; table.Check(Sent(table.Mount) == 1 && books[table.Mount].Begun.Count == 0, "the animal has been sent and has not begun"); if (!windup && !bitten) goes(); });
        if (windup || bitten)
        {
            // The strike itself has begun, and nothing of it has been delivered yet, or only the bite.
            Func<UnitCommand> strike = () => table.Mount.Commands.Standard;
            table.Until(() => Begun(table.Mount) && By(table.Mount) == (bitten ? 1 : 0), 4, "the animal strikes");
            table.Frames(3);
            table.Check(strike() != null && !strike().IsFinished && strike().IsActed == bitten && By(table.Mount) == (bitten ? 1 : 0), bitten ? "one bite, and two kicks to come" : "it winds up and has not bitten");
            Table.Input(goes);
        }
        // With a wall before it the archer rides to where it sees, as on any order. The wall is there only until the strike is lost.
        if (wall) table.Frames(2); else table.Seconds(bitten ? 1 : 2);
        Tell(wall ? "behind the wall" : "the enemy has gone");
        table.Check(taken && Ordered && Order == order, "it is still the same order");
        table.Check(Sent(table.Mount) == 1 && !Table.Orders(table.Mount).Any(one => one is Kingmaker.UnitLogic.Commands.UnitAttack), "the animal's strike is over and it is not sent again: " + Sent(table.Mount));
        Lawful(table.Mount, bitten ? 1 : 0, bitten ? 1 : Biting, "the animal");
        if (!bitten) Untouched(table.Mount);
        if (kind.EndsWith("ordered to stop"))
        {
            table.Stop(); table.Seconds(3);
            Lawful(table.Rider, 0, 0, "the rider"); Lawful(table.Mount, 0, 0, "the animal");
            Untouched(table.Mount);
            Over();
            return;
        }
        if (wall) Ground.Hidden = open;
        var back = kind.EndsWith("comes back");
        if (back) { Table.Input(() => Puts(enemy, table.Mount.Position.x + 1.4f)); table.Until(() => By(table.Mount) > 0, 2, "the animal strikes now"); }
        table.Until(() => By(table.Rider) == Shooting, 14, "the archer's own attack");
        table.Seconds(.6);
        Tell(kind);
        table.Check(Ordered && Order == order && Flown == Shooting && Sent(table.Rider) == 1, "it comes of the same order, when the archer is ready");
        table.Check((back ? Sent(table.Mount) >= 2 : wall || Sent(table.Mount) == 1) && table.Came(table.Mount) < (wall ? 1 : 0.1f), "the animal is sent " + Sent(table.Mount) + " time(s) and walks " + table.Came(table.Mount));
        Lawful(table.Rider, 1, Shooting, "the rider");
        // Once it has recovered it goes on like the archer.
        Lawful(table.Mount, back || wall ? -1 : bitten ? 1 : 0, Biting, "the animal");
        if (!back && !wall && !bitten) Untouched(table.Mount);
        SeenThrough(true);
    }

    [Scenario("Real time: the animal is stunned while the archer recovers, before it is sent, before it begins, while it winds up or after its first bite: the archer's order goes on, and what the animal lost is not made up for; able again, it attacks anew",
        "before it is sent", "sent, before it begins", "while it winds up", "after the first bite")]
    static void AnimalStunned(string kind)
    {
        var before = kind.StartsWith("before"); var sent = kind.StartsWith("sent"); var bitten = kind.StartsWith("after") ? 1 : 0;
        Meet("mounted, real time", 1.4f);
        MustRecover(table.Rider, 3);
        var state = table.Mount.Descriptor.State;
        if (before) state.AddCondition(UnitCondition.Stunned);
        UnitCommand first = null;
        // All in the one frame: the click, the animal sent, and stunned before its command begins. The game then lets that command wait.
        Aim(() => { if (!sent) return; table.Check(Sent(table.Mount) == 1 && books[table.Mount].Begun.Count == 0, "the animal has been sent and has not begun"); first = table.Mount.Commands.Standard; state.AddCondition(UnitCondition.Stunned); });
        var order = Order;
        if (!before && !sent)
        {
            table.Until(() => Begun(table.Mount) && By(table.Mount) == bitten, 4, "the animal strikes");
            table.Frames(3);
            Table.Input(() => state.AddCondition(UnitCondition.Stunned));
        }
        table.Until(() => By(table.Rider) == Shooting, 12, "the archer's own attack");
        table.Seconds(.6);
        Tell(kind);
        table.Check(Ordered && Order == order && Sent(table.Mount) == (before ? 0 : 1) && By(table.Mount) == bitten, "it comes of the same order, and the animal stays out of it: " + Sent(table.Mount) + ", " + By(table.Mount));
        Lawful(table.Rider, 1, Shooting, "the rider");
        Lawful(table.Mount, bitten, 1, "the animal");
        if (before || sent) Untouched(table.Mount);
        // What was sent is gone for good, not waiting for the animal to recover.
        if (sent) table.Check(first != null && first.IsFinished && !first.IsStarted && !table.Mount.Commands.Raw.Contains(first) && !table.Mount.Commands.Queue.Contains(first), "the attack that had not begun has been taken back");
        table.Check(!Table.Orders(table.Mount).Any(), "the animal has nothing left to do");
        var dispatched = Sent(table.Mount);
        Table.Input(() => state.RemoveCondition(UnitCondition.Stunned));
        table.Until(() => By(table.Mount) == bitten + Biting, 9, "the animal attacks again");
        Lawful(table.Mount, bitten + 1, Biting, "the animal");
        table.Check(Sent(table.Mount) == dispatched + 1 && !books[table.Mount].Begun.Contains(first), "with an attack sent anew");
        SeenThrough(true);
    }

    [Scenario("The archer is stunned after the first shot: the order ends, is not made up for later, and the animal does not take it over", "mounted", "on foot", "mounted, real time", "on foot, real time")]
    static void Interrupted(string how)
    {
        Meet(how, 1.4f);
        var state = table.Rider.Descriptor.State;
        shots.After = count => { if (count == 1) state.AddCondition(UnitCondition.Stunned); };
        Aim();
        table.Seconds(3);
        Tell("stunned");
        table.Check(By(table.Rider) == 1, "one shot: " + By(table.Rider));
        state.RemoveCondition(UnitCondition.Stunned);
        // In real time until the rider is ready once more, and well past it.
        table.Seconds(turns ? 3 : 6);
        Tell("afterwards");
        table.Check(turns || Table.Standard(table.Rider) == 0, "the archer could shoot again");
        Lawful(table.Rider, 1, 1, "the rider, whose other shots are not made up for");
        Lawful(table.Mount, 0, 0, "the animal");
        table.Check(table.Came(table.Walker) == 0, "nobody moved");
        Over();
    }

    // The weapon sets on the action bar: the game's own control, which also decides whether a change is allowed just now.
    private sealed class SetButton : Kingmaker.UI.ServiceWindow.WeaponSetBase { }

    private static void Presses(int index)
    {
        var bar = UnityStandIn.AddAsleep<Kingmaker.UI.ServiceWindow.WeaponSetsBase>(new GameObject("weapon sets"));
        bar.Set("Body", table.Rider.Body);
        var set = UnityStandIn.AddAsleep<SetButton>(new GameObject("weapon set " + index));
        set.Index = index;
        set.Set("m_Toggle", UnityStandIn.AddAsleep<UnityEngine.UI.Toggle>(set.gameObject).Set("m_IsOn", true));
        ((List<Kingmaker.UI.ServiceWindow.WeaponSetBase>)bar.Get("Sets")).Add(set);
        bar.Call("OnValueChanged", true);
    }

    private static void SecondSet(string weapon = "club")
    {
        table.Rider.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(new ItemEntityWeapon(weapon == "club" ? plain : Made(weapon)));
        var fist = Copy(plain, "fist"); fist.Type.Set("m_IsUnarmed", true).Set("m_IsNatural", true);
        table.Rider.Body.Set("m_EmptyHandWeapon", new ItemEntityWeapon(fist));
    }

    private static string InHand => table.Rider.Body.PrimaryHand.Weapon.Blueprint.name;
    private static string Kinds(IEnumerable<RuleAttackRoll> rolls) => string.Join(", ", rolls.Select(roll => roll.Weapon.Blueprint.Category + "").ToArray());

    [Scenario("The archer presses the button of the second weapon set after the first arrow: in real time the running attack ends as the game ends it, in turns the game's button is dead until the volley and its payment are over; no arrow flies from a club and nobody rides after the enemy unasked",
        "mounted, real time", "on foot, real time", "mounted", "on foot")]
    static void Swaps(string how)
    {
        Meet(how, 12);
        SecondSet();
        shots.After = count => { if (count == 1) table.Later(.2, () => Presses(1)); };
        Aim();
        table.Seconds(turns ? 7 : 5);
        Tell(how);
        Runner.Measured("in hand " + InHand + ", rolls " + Kinds(shots.By(table.Rider)));
        table.Check(InHand == (turns ? "bow" : plain.name), turns ? "the button changed nothing" : "the club is in hand");
        table.Check(By(table.Rider) == (turns ? Shooting : 1) && Flown == By(table.Rider) && shots.By(table.Rider).All(roll => roll.Weapon.Blueprint.Category == WeaponCategory.Longbow), "shots " + By(table.Rider) + ", arrows " + Flown);
        Lawful(table.Rider, 1, Shooting, "the rider");
        Lawful(table.Mount, 0, 0, "the animal");
        table.Check(table.Came(table.Walker) == 0, "nobody rides");
        Over();
        if (turns)
        {
            // Both actions are spent: the game still refuses it.
            Table.Input(() => Presses(1)); table.Seconds(1);
            table.Check(InHand == "bow" && By(table.Rider) == Shooting && table.Came(table.Walker) == 0, "nothing more in this turn");
            return;
        }
        // Until the archer is ready again and past it: no order means nothing happens. A new click is a new order, made with the club.
        table.Seconds(3);
        table.Check(Table.Standard(table.Rider) == 0 && By(table.Rider) == 1 && By(table.Mount) == 0 && table.Came(table.Walker) == 0, "nobody does anything unasked");
        table.Moves(enemy, table.Walker.Position.x + 1.4f, 0);
        Aim();
        table.Until(() => By(table.Rider) == 1 + Shooting, 9, "the blows"); table.Seconds(.6);
        Tell("a new order");
        table.Check(Kinds(shots.By(table.Rider).Skip(1)) == "Club, Club, Club", "three blows with the club: " + Kinds(shots.By(table.Rider)));
        Lawful(table.Rider, 2, Shooting, "the rider");
        if (mounted) { table.Stop(); table.Frames(2); }
        SeenThrough(false, 2);
    }

    [Scenario("Real time: the archer takes the other weapon between two attacks of one order: an order to shoot never becomes a ride into melee, nor one to strike a shot; it ends, and a new click is a new order. Another weapon that shoots goes on",
        "club for the bow", "club for the bow, the archer recovers", "club for the bow, enemy near", "bow for the club", "crossbow for the bow")]
    static void SwapsBetween(string kind)
    {
        var words = kind.Split(',')[0].Split(' '); string next = words[0], first = words[3];
        var near = first == "club" || kind.EndsWith("near"); var recovers = kind.EndsWith("recovers");
        Meet("mounted, real time", near ? 1.4f : 12, first);
        SecondSet(next);
        if (recovers) MustRecover(table.Rider, 3);
        Aim();
        var order = Order;
        if (!recovers) table.Until(() => By(table.Rider) == Shooting && !Table.Orders(table.Rider).Any() && Table.Standard(table.Rider) > 0, 9, "the first attack is over, the next one not begun");
        else table.Frames(5);
        table.Check(Ordered && Order == order, "the order goes on");
        var rolls = By(table.Rider); long animal = 0; var begun = 0;
        Table.Input(() => { animal = Sent(table.Mount); begun = books[table.Mount].Begun.Count; Presses(1); });
        table.Frames(2);
        table.Check(InHand == (next == "club" ? plain.name : next), "the other weapon is in hand");
        if (next == "crossbow")
        {
            table.Until(() => By(table.Rider) == 2 * Shooting, 9, "the next attack");
            table.Check(Ordered && Order == order && Kinds(shots.By(table.Rider)) == "Longbow, Longbow, Longbow, LightCrossbow, LightCrossbow, LightCrossbow", "one order, shot on with the other weapon: " + Kinds(shots.By(table.Rider)));
            Lawful(table.Rider, 2, Shooting, "the rider"); Lawful(table.Mount, 0, 0, "the animal");
            table.Check(table.Came(table.Mount) == 0, "nobody rides");
            table.Stop(); table.Frames(2);
            SeenThrough(false, 2);
            return;
        }
        // What the animal has already begun it ends; an attack that was only sent does not begin. Then nothing more: past the time at which both are ready again.
        table.Seconds(9);
        Tell(kind);
        table.Check(By(table.Rider) == rolls && table.Came(table.Mount) < 0.1f, "no attack with the other weapon, and nobody rides after the enemy: " + table.Came(table.Mount));
        table.Check(Sent(table.Mount) == animal && animal <= (near ? 1 : 0), "the animal is not sent any more: " + animal + ", " + Sent(table.Mount));
        Lawful(table.Rider, recovers ? 0 : 1, Shooting, "the rider");
        Runner.Measured("the animal had been sent " + animal + " time(s) and had begun " + begun);
        Lawful(table.Mount, begun, Biting, "the animal");
        table.Check(books[table.Mount].Begun.Count == begun, "it begins nothing after the change");
        Over();
        if (near && next == "club") return;
        table.Moves(enemy, table.Mount.Position.x + (next == "club" ? 1.4f : 12), 0);
        table.Frames(2);
        Aim();
        table.Check(Ordered && Order != order, "a new click is a new order");
        table.Until(() => By(table.Rider) == rolls + Shooting, 9, "its attack");
        table.Check(shots.By(table.Rider).Skip(rolls).All(roll => roll.Weapon.Blueprint.Category == (next == "club" ? WeaponCategory.Club : WeaponCategory.Longbow)), "with the weapon in hand: " + Kinds(shots.By(table.Rider)));
        Lawful(table.Rider, recovers ? 1 : 2, Shooting, "the rider");
        table.Seconds(.6);
        table.Stop(); table.Frames(2);
        SeenThrough(false, recovers ? 1 : 2);
    }

    private static string Fist => "fist";

    [Scenario("Real time: the other weapon in the very frame in which an attack was sent and before it begins: nobody begins it, and the order is over",
        "bow, the animal was sent", "club, the animal was sent", "bow, the rider was sent", "club, the rider was sent")]
    static void SwapsBeforeItBegins(string kind)
    {
        var first = kind.Split(',')[0]; var animal = kind.Contains("the animal");
        Meet("mounted, real time", 1.4f, first);
        SecondSet(first == "bow" ? "club" : "bow");
        if (animal) MustRecover(table.Rider, 3);
        var who = animal ? table.Mount : table.Rider;
        UnitCommand attack = null;
        // The game takes input first, then begins what was sent, and only then does the pair look again.
        Aim(() => { attack = who.Commands.Standard; table.Check(Sent(who) == 1 && attack != null && !attack.IsStarted && books[who].Begun.Count == 0, "the attack has been sent and has not begun"); Presses(1); });
        table.Frames(2);
        Tell(kind);
        table.Check(InHand == (first == "bow" ? plain.name : "bow"), "the other weapon is in hand");
        table.Check(!Ordered && attack.IsFinished && !Table.Orders(table.Rider).Any() && !Table.Orders(table.Mount).Any(), "the order is over with what had not begun: " + table.State());
        // The saddle still turns with the animal for a moment.
        table.Seconds(.5);
        SeenThrough(false, 0);
        table.Check(shots.All.Count == 0 && Sent(table.Rider) + Sent(table.Mount) == 1 && table.Came(table.Mount) < 0.1f, "nobody strikes, shoots or rides");
        Untouched(table.Mount);
        table.Check(books[table.Rider].Paid.Count == 0 && table.Warnings.Count == 0, "the rider pays nothing either, and nothing is said");
    }

    [Scenario("Real time: the animal is thrown down while the archer recovers: the pair is on foot and its order is over, whether the animal's attack was sent, had begun or had struck once",
        "sent", "winding up", "after the first bite")]
    static void AnimalFalls(string kind)
    {
        Meet("mounted, real time", 1.4f);
        MustRecover(table.Rider, 3);
        // What the game tells everybody once when a unit newly lies on the ground.
        Action falls = () => { Lies(table.Mount, "prone"); EventBus.RaiseEvent<IUnitFallProneHandler>(one => one.HandleUnitFallProne(table.Mount)); };
        var bitten = kind.StartsWith("after") ? 1 : 0;
        Aim(() => { if (kind == "sent") { table.Check(Sent(table.Mount) == 1 && books[table.Mount].Begun.Count == 0, "sent and not begun"); falls(); } });
        if (kind != "sent") { table.Until(() => Begun(table.Mount) && By(table.Mount) == bitten, 4, "the animal strikes"); table.Frames(3); Table.Input(falls); }
        table.Frames(3);
        Tell(kind);
        table.Check(!table.Riding && !Ordered, "the rider is on foot and no order is left");
        table.Seconds(8);
        table.Mount.Descriptor.State.Prone.Set("Active", false); table.Mount.Descriptor.State.RemoveCondition(UnitCondition.Prone);
        table.Seconds(4);
        Tell("afterwards");
        table.Check(By(table.Mount) == bitten && By(table.Rider) == 0, "nobody goes on with it: " + By(table.Mount) + ", " + By(table.Rider));
        Lawful(table.Mount, bitten, 1, "the animal"); Lawful(table.Rider, 0, 0, "the rider");
    }

    [Scenario("Real time: the other weapon while the animal's own attack is under way: the order ends at once, putting the first weapon back does not bring it back, and the animal ends by itself what it has begun",
        "bow", "club", "bow, the archer recovers", "bow, and back", "club, and back", "bow, and back, the archer recovers", "bow, before the first bite", "bow, and back, before the first bite",
        "bow, and back, in the inventory", "club, and back, in the inventory", "bow, and back, the archer recovers, in the inventory", "bow, and back, in a pause")]
    static void SwapsWhileItBites(string kind)
    {
        var first = kind.Split(',')[0]; var back = kind.Contains("and back"); var recovers = kind.Contains("recovers");
        var windup = kind.EndsWith("first bite"); recovers |= windup;
        Meet("mounted, real time", 1.4f, first);
        SecondSet(first == "bow" ? "club" : "bow");
        if (recovers) MustRecover(table.Rider, 4);
        Aim();
        if (windup) table.Until(() => Begun(table.Mount), 4, "the animal strikes");
        else table.Until(() => By(table.Mount) == 1, 14, "the animal's first bite");
        table.Seconds(.2);
        table.Check(By(table.Mount) == (windup ? 0 : 1), "so far it has bitten " + By(table.Mount) + " time(s)");
        var attack = table.Mount.Commands.Standard; var rolls = By(table.Rider); var sent = Sent(table.Mount);
        table.Check(Ordered && attack != null && attack.IsRunning && rolls == (recovers ? 0 : Shooting) && !Table.Orders(table.Rider).Any(), "the animal is in the middle of its attack and the rider does nothing");
        // In the inventory and in a pause time stands still, and both changes are made before it goes on.
        if (kind.EndsWith("inventory")) Table.Input(() => table.World.Window = true);
        if (kind.EndsWith("pause")) table.Pause(true);
        table.Frames(1);
        Table.Input(() => Presses(1));
        table.Frames(2);
        table.Check(InHand == (first == "bow" ? plain.name : "bow"), "the other weapon is in hand");
        table.Check(!Ordered, "the order is over at once");
        table.Check(attack.IsRunning && ReferenceEquals(table.Mount.Commands.Standard, attack), "the animal goes on with what it has begun");
        if (back) { Table.Input(() => Presses(0)); table.Frames(2); table.Check(InHand == first && !Ordered, "the first weapon is back in hand, and the order is not"); }
        if (kind.EndsWith("inventory")) Table.Input(() => table.World.Window = false);
        if (kind.EndsWith("pause")) table.Pause(false);
        table.Until(() => attack.IsFinished, 9, "the animal's attack ends");
        table.Check(attack.Result == UnitCommand.ResultType.Success && By(table.Mount) == Biting, "by itself and whole: " + attack.Result + ", " + By(table.Mount));
        SeenThrough(false, recovers ? 0 : 1);
        table.Check(By(table.Rider) == rolls && Sent(table.Mount) == sent && By(table.Mount) == Biting && table.Came(table.Mount) < 0.1f, "no further attack by either, and nobody rides");
        Lawful(table.Mount, 1, Biting, "the animal");
    }

    [Scenario("Real time: the other weapon while the pair still rides to the enemy: the ride ends with the order, whoever of the two was to strike, and putting the first weapon back changes nothing",
        "the rider was to strike", "the rider was to strike, and back", "the animal was to strike", "the animal was to strike, and back", "the rider was to strike, and back, in the inventory", "the animal was to strike, and back, in the inventory")]
    static void SwapsOnTheWay(string kind)
    {
        var animal = kind.StartsWith("the animal");
        Meet("mounted, real time", animal ? 1.4f : 14, "club");
        SecondSet("bow");
        // After the rider's last blow it is the animal's turn, and the enemy has just stepped away.
        if (animal) shots.After = count => { if (count == Shooting) table.Later(.05, () => Puts(enemy, table.Mount.Position.x + 16)); };
        Aim();
        var from = table.Came(table.Mount);
        table.Until(() => table.Came(table.Mount) > from + 2, 14, "the pair rides");
        int riders = By(table.Rider), animals = By(table.Mount);
        Runner.Measured("on the way: " + table.State() + "; " + Pair.Get("LastStockAttackObservation"));
        table.Check(Ordered && Table.Orders(animal ? table.Mount : table.Rider).Count(one => one is Kingmaker.UnitLogic.Commands.UnitAttack) == 1 && !Table.Orders(animal ? table.Rider : table.Mount).Any(one => one is Kingmaker.UnitLogic.Commands.UnitAttack), "the one who was to strike holds the order");
        var window = kind.EndsWith("inventory");
        if (window) { Table.Input(() => table.World.Window = true); table.Frames(1); }
        Table.Input(() => Presses(1));
        table.Frames(3);
        table.Check(!Ordered && !Table.Orders(table.Rider).Any() && !Table.Orders(table.Mount).Any(), "the ride is over with the order: " + table.State());
        from = table.Came(table.Mount);
        if (kind.Contains("and back")) Table.Input(() => Presses(0));
        if (window) { table.Frames(2); Table.Input(() => table.World.Window = false); }
        SeenThrough(false, animal ? 1 : 0);
        table.Check(By(table.Rider) == riders && By(table.Mount) == animals && table.Came(table.Mount) < from + 0.3f, "nobody strikes, shoots or rides on: " + (table.Came(table.Mount) - from));
    }

    [Scenario("Real time: a click with the other weapon while the hands still change it: nothing begins before they are done, and the order holds for the weapon it was given with",
        "the club", "the bow", "the club, and back before it begins", "the bow, and back before it begins")]
    static void SwapsAndClicks(string kind)
    {
        var next = kind.Split(',')[0].Substring(4); var first = next == "bow" ? "club" : "bow";
        Meet("mounted, real time", 1.4f, first);
        SecondSet(next);
        // The animal stays out of it at first.
        MustRecover(table.Mount, 9);
        handsMove = 1.5;
        Table.Input(() => Presses(1));
        table.Frames(2);
        table.Check(InHand == (next == "club" ? plain.name : next) && table.Rider.AreHandsBusyWithAnimation, "the other weapon is in hand, and the hands still move");
        Aim();
        var order = Order;
        table.Check(taken && Ordered, "the click is taken");
        table.Seconds(.5);
        table.Check(Ordered && Order == order && books[table.Rider].Begun.Count == 0 && By(table.Rider) == 0, "nothing begins while the hands move");
        if (kind.EndsWith("begins"))
        {
            Table.Input(() => Presses(0));
            table.Frames(3);
            table.Check(!Ordered && !Table.Orders(table.Rider).Any(), "the order ends with the weapon it was given for: " + table.State());
            SeenThrough(false, 0);
            return;
        }
        table.Until(() => By(table.Rider) == Shooting, 9, "the attack");
        table.Check(Ordered && Order == order && shots.By(table.Rider).All(roll => roll.Weapon.Blueprint.Category == (next == "club" ? WeaponCategory.Club : WeaponCategory.Longbow)), "with the weapon it was given with: " + Kinds(shots.By(table.Rider)));
        table.Seconds(.6);
        SeenThrough(true);
    }

    [Scenario("Real time: the weapon leaves the hand between two attacks of one order, or another one comes into the other hand: an order to shoot ends, and one to strike goes on with what is left",
        "the bow is put away", "the bow is struck from the hand", "the bow is struck from the hand and comes back", "the club is put away", "the club is struck from the hand", "a second club for the other hand", "a crossbow for the other hand")]
    static void Disarmed(string kind)
    {
        var bow = kind.StartsWith("the bow"); var struck = kind.Contains("struck");
        Meet("mounted, real time", 1.4f, bow ? "bow" : "club");
        SecondSet("club");
        Aim();
        var order = Order;
        table.Until(() => By(table.Rider) == Shooting && !Table.Orders(table.Rider).Any(), 9, "the first attack is over");
        var hands = table.Rider.Body.HandsEquipmentSets[0];
        Table.Input(() =>
        {
            if (kind.EndsWith("other hand")) hands.SecondaryHand.InsertItem(new ItemEntityWeapon(Made(kind.Contains("crossbow") ? "crossbow" : "club")));
            else if (struck) hands.PrimaryHand.RetainDeactivateFlag();
            else hands.PrimaryHand.RemoveItem();
            Rearms(table.Rider);
        });
        table.Frames(2);
        table.Check(InHand == (kind.EndsWith("other hand") ? "club" : Fist), "in hand: " + InHand);
        if (bow)
        {
            table.Check(!Ordered, "the order to shoot is over");
            if (kind.EndsWith("comes back")) { Table.Input(() => hands.PrimaryHand.ReleaseDeactivateFlag()); table.Frames(2); table.Check(InHand == "bow" && !Ordered, "the bow is back, and the order is not"); }
            table.Until(() => !Table.Orders(table.Mount).Any(), 9, "the animal ends what it has begun");
            SeenThrough(false);
            table.Check(By(table.Rider) == Shooting && Flown == Shooting && table.Came(table.Mount) < 0.1f, "no blow with the fist, and nobody rides");
            return;
        }
        if (!kind.EndsWith("other hand"))
        {
            // The pair has no attack with the bare fist. It says so when the next attack is due, and that is the end of the order.
            table.Until(() => !Ordered, 16, "the order ends");
            table.Check(shots.By(table.Rider).Count == Shooting && table.Warnings.Count == 1 && table.Warnings[0].Contains("ordinary native melee weapon"), "with one word to the player: " + string.Join("; ", table.Warnings.ToArray()));
            table.Until(() => !Table.Orders(table.Mount).Any(), 9, "the animal ends what it has begun");
            SeenThrough(false);
            return;
        }
        table.Check(Ordered && Order == order, "the order to strike goes on");
        table.Until(() => books[table.Rider].Paid.Count == 2, 16, "the next attack");
        table.Until(() => !Table.Orders(table.Rider).Any(), 9, "the whole of it");
        table.Check(Ordered && Order == order, "it is one order");
        var second = shots.By(table.Rider).Skip(Shooting).ToList();
        Runner.Measured("the second attack: " + Kinds(second));
        // One more than before, by the other hand, after the first of the three.
        var routine = Shooting + 1;
        table.Check(Kinds(second) == (kind.Contains("crossbow") ? "Club, LightCrossbow, Club, Club" : "Club, Club, Club, Club"), "three with the club and one with the other hand: " + Kinds(second));
        table.Check(second.Select(roll => ReferenceEquals(roll.Weapon, hands.SecondaryHand.Weapon)).SequenceEqual(new[] { false, true, false, false }), "the second of them is the other hand's");
        Lawful(table.Rider, 2, routine, "the rider");
        table.Stop();
        table.Seconds(8);
        table.Check(By(table.Rider) == Shooting + routine, "and stops when told");
        Lawful(table.Rider, 2, routine, "the rider");
        Lawful(table.Mount, -1, Biting, "the animal");
        Over();
    }

    // ---- KI06B3: the roll as applied ----

    [Scenario("Shots after the animal has moved: each applied roll carries the penalty once, only past one move and a quarter of a second, and never below the game's own floor",
        "bow, 3 s", "bow, 3.2 s", "bow, 3.25 s", "bow, 3.3 s", "bow, 3.35 s", "bow, 5 s", "crossbow, 3 s", "crossbow, 5 s", "bow, 3.2 s, feat", "bow, 3.35 s, feat", "bow, 5 s, feat", "bow, 5 s, floor", "bow, 5 s, feat, floor", "bow, 3 s, floor", "club, 5 s",
        "bow, 5 s, real time", "bow, 5 s, feat, real time", "bow, 3.2 s, real time", "bow, 3.25 s, real time", "bow, 2 s, real time", "club, 5 s, real time")]
    static void Moved(string kind)
    {
        var part = kind.Split(new[] { ", " }, StringSplitOptions.None);
        var seconds = float.Parse(part[1].Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture);
        Meet(part.Contains("real time") ? "mounted, real time" : "mounted", 60, part[0]);
        Kingmaker.UI.SettingsUI.SettingsRoot.Instance.DeadCompanionsRiseAfterCombat.CurrentValue = part.Contains("floor");
        if (part.Contains("feat")) table.Rider.Descriptor.Progression.Features.AddFeature(table.World.Find<Kingmaker.Blueprints.Classes.BlueprintFeature>(MountedArchery));
        var speed = table.Mount.Blueprint.Speed.Meters / 3;
        var x = table.Mount.Position.x;
        table.WalkByMap(x, seconds * speed);
        table.Until(() => table.Came(table.Mount) >= seconds * speed - 0.35f && table.Idle, 12, "the animal has moved");
        table.Moves(enemy, table.Mount.Position.x + (part[0] == "club" ? 1.4f : 12), table.Mount.Position.z);
        table.Frames(3);
        Aim();
        if (turns) table.Seconds(7); else Volley();
        // How far the animal has come is read from where it stood after each frame, and the rule is worked out here from that and from the
        // moment of each roll: everything since the turn began, without turns the last six seconds.
        // In turns the game counts the way in seconds at full pace, as the animal pays for it; without turns the time in motion, frame by frame.
        var travelled = books[table.Mount].Walked.Select(step => turns ? step : new KeyValuePair<double, float>(step.Key, GameWorld.FrameSeconds)).ToList();
        Tell(kind + " (" + travelled.Sum(step => step.Value) + " s, " + Table.Walked(table.Mount) + ")");
        table.Check(shots.Told.Count(shot => shot.Roll.Initiator == table.Rider) == (part[0] == "club" && turns ? 1 : Shooting), "the expected number of attacks: " + By(table.Rider));
        var feats = table.World.Service("horseCompanion");
        foreach (var shot in shots.Told.Where(shot => shot.Roll.Initiator == table.Rider))
        {
            var travel = travelled.Where(step => step.Key <= shot.At + 0.001 && (turns || step.Key > shot.At - 6 + 0.001)).Sum(step => step.Value);
            table.Check(Math.Abs(travel - 3.25f) < 0.002f || Math.Abs(travel - 3.25f) > 0.04f, "a clear case: " + travel);
            var due = part[0] == "club" || travel <= 3.252f ? 0 : part.Contains("feat") ? -2 : -4;
            var roll = shot.Roll; var bonus = roll.AttackBonusRule;
            var sources = (bonus.BonusSources ?? new List<BonusSource>()).Where(source => source.Bonus != 0).ToList();
            Runner.Measured("roll " + roll.Weapon.Blueprint.Category + " at " + shot.At.ToString("0.00") + " s after " + travel.ToString("0.000") + " s: total " + roll.AttackBonus + ", penalty " + bonus.AttackBonusPenalty + ", flanking " + bonus.FlankingBonus + ", sources " + string.Join("|", sources.Select(source => source.Bonus + " " + source.Source?.Blueprint.name).ToArray()));
            table.Check(roll.Weapon.Blueprint.Category == (part[0] == "club" ? WeaponCategory.Club : part[0] == "bow" ? WeaponCategory.Longbow : WeaponCategory.LightCrossbow), "the weapon that was given");
            table.Check(sources.Count == (due == 0 ? 0 : 1) && sources.All(source => source.Bonus == due && ReferenceEquals(source.Source, feats.Get(part.Contains("feat") ? "mountedRangedMovementReducedSource" : "mountedRangedMovementSource"))), "the roll carries " + due + " once, from the mounted movement");
            table.Check(bonus.ShootIntoCombatBonus == 0, "nobody is in the way of the numbers");
            var plainTotal = 11 + bonus.AttackBonusStatModifier - bonus.AttackBonusPenalty + bonus.FlankingBonus;
            table.Check(roll.AttackBonus == (part.Contains("floor") ? Math.Max(11 - bonus.AttackBonusPenalty - 2, plainTotal + due) : plainTotal + due), "applied total " + roll.AttackBonus);
        }
        if (part.Contains("real time") && part[0] == "bow" && seconds > 4) table.Check(shots.By(table.Rider).Select(roll => roll.AttackBonusRule.BonusSources?.Count(source => source.Bonus < 0) ?? 0).Distinct().Count() == 2, "the six seconds end during this attack: the first shot has it, the last one not");
        Lawful(table.Rider, 1, Shooting, "the rider");
        // The animal has paid for its way and for nothing else. Only without turns, beside the enemy and after the rider, does it strike too.
        var strikes = !turns && part[0] == "club";
        Lawful(table.Mount, strikes ? -1 : 0, strikes ? Biting : 0, "the animal");
        var spent = Spent.Of(table.Mount); var way = turns ? travelled.Sum(step => step.Value) : 0;
        table.Check(Math.Abs(spent.Move - way) < 0.01f && spent.Swift == 0 && (strikes || spent.Standard == 0 && By(table.Mount) == 0), "the animal has spent " + spent + " for a way of " + way + " s, and struck " + By(table.Mount) + " time(s)");
        if (turns) return;
        table.Stop(); table.Frames(2);
        SeenThrough(false);
    }

    private static Func<Vector3, Vector3, bool> Wall(float x) => (eye, thing) => (eye.x < x) != (thing.x < x);
    private static readonly Func<Vector3, Vector3, bool> open = (eye, thing) => false;

    [Scenario("A wall comes between the archer and the enemy, or goes: the click is judged by what is in the way now", "hidden", "seen again", "hidden, on foot", "seen again, on foot")]
    static void Sight(string kind)
    {
        Meet(kind.EndsWith("on foot") ? "on foot" : "mounted", 12);
        var hides = kind.StartsWith("hidden");
        Ground.Hidden = hides ? open : Wall(6);
        table.Select(table.Rider);
        table.Hover(new Target(enemy.View.gameObject) { Unit = enemy });
        table.Frames(20);
        Ground.Hidden = hides ? Wall(6) : open;
        Aim();
        table.Seconds(7);
        Tell(kind);
        table.Check(shots.Told.All(shot => shot.Seen), "every arrow has a free way");
        Lawful(table.Mount, 0, 0, "the animal");
        if (!hides)
        {
            table.Check(By(table.Rider) == Shooting && table.Came(table.Walker) == 0 && Table.Walked(table.Mount) == 0, "seen again, it is shot from where they stand");
            Lawful(table.Rider, 1, Shooting, "the rider");
        }
        else if (mounted)
        {
            // The pair rides to where it can see, pays for the ride, and only then are there shots.
            var steps = books[table.Mount].Walked;
            table.Check(steps.Count > 0 && shots.Told.All(shot => shot.At > steps.Last().Key), "first the ride, then the shots");
            table.Check(Math.Abs(Table.Walked(table.Mount) - steps.Sum(step => step.Value)) < 0.06f, "the ride is paid: " + Table.Walked(table.Mount) + " for " + steps.Sum(step => step.Value));
            Lawful(table.Rider, 1, Shooting, "the rider");
        }
        else { table.Check(By(table.Rider) == 0 && table.Came(table.Rider) == 0, "on foot the order does nothing"); Lawful(table.Rider, 0, 0, "the rider"); }
    }

    private static string shown;
    private static bool Shows(Texture2D texture) { shown = ReferenceEquals(texture, sword) ? "sword" : "no sword"; return false; }
    private static Texture2D sword;

    // The cursor as the turn shows it over the enemy in every frame: the game's own call, which the scenarios' turn leaves out.
    private static string Cursor()
    {
        shown = null;
        var cursor = Game.Instance.CursorController;
        cursor.Call("ClearCursor"); cursor.SetUnitCursor(true, enemy);
        return shown;
    }

    [Scenario("The rider's attack is spent and the animal can still strike: the cursor says so, its answer about the way being free may be 14 frames old, and a click in that time is judged by what is in the way now",
        "hidden", "seen again", "hidden, clicked at once", "hidden, clicked after 7 frames", "hidden, clicked after 14 frames", "seen again, clicked at once", "seen again, clicked after 7 frames", "seen again, clicked after 14 frames")]
    static void Cursor(string kind)
    {
        Meet("mounted", 1.4f);
        sword = (Texture2D)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Texture2D));
        Game.Instance.BlueprintRoot.Cursors = Game.Instance.BlueprintRoot.Cursors ?? new Kingmaker.Blueprints.Root.CursorRoot();
        Game.Instance.BlueprintRoot.Cursors.AttackCursor = sword;
        HarmonyInstance.Create("kmc.tests.cursor").Patch(typeof(Kingmaker.UI.CursorController).GetMethod("SetCursor", BindingFlags.Instance | BindingFlags.NonPublic), new HarmonyMethod(typeof(Archery).GetMethod("Shows", BindingFlags.Static | BindingFlags.NonPublic)));
        if (Game.Instance.CursorController == null) Game.Instance.Set("CursorController", new Kingmaker.UI.CursorController());
        // On a spell for the animal, a real one.
        var spell = table.Teach("a spell", 20);
        table.Select(table.Rider); table.Frames(1);
        // What the turn writes down while the mouse with the spell rests on the animal.
        Table.Input(() => table.Turn.ActionsStates.Standard.SetPrediction(CombatAction.UsageType.UseAbility, CombatAction.ActivityType.Ability, CombatAction.ActivityState.WillBeUsed, spell));
        table.Cast(spell, table.Mount);
        table.Until(() => table.Casts(spell) == 1 && table.Idle && table.Rider.Commands.Empty, 8, "the spell is cast");
        foreach (var unit in new[] { table.Rider, table.Mount }) books[unit] = new Book(unit);
        table.Check(!table.Rider.HasStandardAction() && table.Mount.HasStandardAction(), "the rider's attack is spent, the animal's is not");
        table.Check(!table.Turn.ActionsStates.Standard.CanUse, "the turn knows that too");
        // Between the animal and the enemy.
        var wall = Wall(table.Mount.Position.x + 0.7f);
        var hides = kind.StartsWith("hidden"); string before = hides ? "sword" : "no sword", after = hides ? "no sword" : "sword";
        Ground.Hidden = hides ? open : wall;
        table.Select(table.Rider);
        table.Hover(new Target(enemy.View.gameObject) { Unit = enemy });
        // Up to a frame in which the cursor looks anew, and the wall changes right after it.
        var looked = Said("PartnerAttackCursorEvaluations");
        for (var frame = 0; frame < 40 && Said("PartnerAttackCursorEvaluations") - looked < 2; frame++) { table.Frames(1); Cursor(); }
        table.Check(Said("PartnerAttackCursorEvaluations") - looked == 2 && Cursor() == before, "the cursor has just looked: " + Cursor());
        looked = Said("PartnerAttackCursorEvaluations");
        Ground.Hidden = hides ? wall : open;
        var click = kind.Contains("at once") ? 0 : kind.Contains("clicked") ? int.Parse(kind.Split(' ').Reverse().Skip(1).First()) : -1;
        var answers = new List<string>();
        for (var frame = 0; frame <= (click < 0 ? 15 : click); frame++)
        {
            if (frame > 0) table.Frames(1);
            answers.Add(Cursor());
            table.Check(Said("PartnerAttackCursorEvaluations") - looked == (frame < 15 ? 0 : 1), "it looks again after 15 frames, not before: frame " + frame);
        }
        Runner.Measured("frames 0 to " + (answers.Count - 1) + ": " + string.Join(", ", answers.ToArray()));
        table.Check(answers.Take(15).All(answer => answer == before) && answers.Skip(15).All(answer => answer == after), "the old answer up to frame 14, then the new one");
        if (click < 0) return;
        Table.Input(() => { table.Check(!table.Turn.IgnoreClick(), "the game takes the click"); taken = new Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler().OnClick(enemy.View.gameObject, enemy.Position, 0); });
        table.Seconds(5);
        Tell(kind);
        table.Check(By(table.Mount) == (hides ? 0 : Biting) && shots.Told.All(shot => shot.Seen), "the animal strikes only what it sees now: " + By(table.Mount));
        Lawful(table.Mount, hides ? 0 : 1, Biting, "the animal");
        table.Check(By(table.Rider) == 0 && books[table.Rider].Begun.Count == 0, "the rider has nothing left to strike with");
        table.Check(table.Came(table.Mount) == 0 && Table.Walked(table.Rider) == 0, "nobody moves or pays for moving");
        Over();
    }
}
