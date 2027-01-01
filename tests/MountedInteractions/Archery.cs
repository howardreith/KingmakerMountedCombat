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

    // What one of the two began and paid, by the command itself: the game's own commands and cooldowns, looked at after every frame.
    private sealed class Book
    {
        public readonly List<UnitCommand> Begun = new List<UnitCommand>();
        // What was still to be waited for when each of them began, and the commands that were paid for, once for every time.
        public readonly List<float> Waited = new List<float>();
        public readonly List<UnitCommand> Paid = new List<UnitCommand>();
        // How long the unit has walked, by its own steps: when, and how many seconds of movement.
        public readonly List<KeyValuePair<double, float>> Walked = new List<KeyValuePair<double, float>>();
        public float Cooldown;
        public Vector3 Stood;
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
            var book = entry.Value; var order = entry.Key.Commands.Standard; var cooldown = Table.Standard(entry.Key);
            if (order != null && order.IsStarted) book.Begins(order);
            if (cooldown > book.Cooldown + 0.01f) book.Paid.Add(book.Begun.LastOrDefault());
            var step = Table.Level(entry.Key.Position - book.Stood).magnitude;
            if (step > 0.0001f) book.Walked.Add(new KeyValuePair<double, float>(clock, step / (entry.Key.Blueprint.Speed.Meters / 3)));
            book.Cooldown = cooldown; book.Stood = entry.Key.Position;
        }
    }

    // From an attack before all this.
    private static void MustRecover(UnitEntityData unit, float seconds) => books[unit].Cooldown = unit.CombatState.Cooldown.StandardAction = seconds;

    // Without turns the three shots take their time; then the attack itself is over.
    private static void Volley(int attacks = 1)
    {
        table.Until(() => By(table.Rider) >= attacks * Shooting, 9, "the rider's whole attack");
        table.Seconds(.6);
        Runner.Measured("the rider strikes at " + string.Join(", ", shots.Told.Where(shot => shot.Roll.Initiator == table.Rider).Select(shot => shot.At.ToString("0.00")).ToArray()) + " s");
    }

    // Each attack is one command of its own, begun when its unit was ready, paid once if it struck and not at all if it did not, and never
    // longer than the unit's routine. So nothing is made up for, given back or done twice, however many attacks real time allows.
    private static void Lawful(UnitEntityData unit, int attacks, int routine, string what)
    {
        var book = books[unit];
        var struck = shots.Told.Where(shot => shot.Roll.Initiator == unit).ToList();
        Runner.Measured(what + ": " + unit.UniqueId + " began " + book.Begun.Count + ", waited " + string.Join("/", book.Waited.Select(one => one.ToString("0.##")).ToArray()) + ", paid " + book.Paid.Count + ", rolls by command " +
            string.Join("/", book.Begun.Select(one => struck.Count(shot => shot.By == one) + "").ToArray()));
        table.Check(struck.All(shot => shot.By != null && book.Begun.Contains(shot.By)), "every roll belongs to a command that was begun");
        table.Check(book.Waited.All(one => one < 0.01f), "nobody begins before they are ready");
        foreach (var one in book.Begun) table.Check(book.Paid.Count(paid => paid == one) == (struck.Any(shot => shot.By == one) ? 1 : 0) && struck.Count(shot => shot.By == one) <= routine, "each attack is paid once and no longer than it may be");
        table.Check(book.Paid.Count == book.Begun.Count(one => struck.Any(shot => shot.By == one)), "nothing else is paid");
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
    // What UnitViewHandsEquipment.StartCombatChangeAnimation does besides moving the hands.
    private static bool ChangesWeapons(UnitEntityView __instance, UnitDescriptor unit)
    {
        if (unit.Unit == __instance.EntityData && unit.Unit.Commands.Standard != null) unit.Unit.Commands.Standard.InterruptAsSoonAsPossible = true;
        return false;
    }

    private const string MountedArchery = "b81926bca1d24a3997cdc8471a84014b";

    // An archer with three shots by right on the mod's own Horse as it registers it (a bite and two hooves), and an enemy this far away.
    private const int Shooting = 3, Biting = 3;
    private static void Meet(string how, float metres, string weapon = "bow", string coverMod = null, bool company = false)
    {
        mounted = !how.StartsWith("on foot"); turns = !how.EndsWith("real time");
        Restart.Install();
        var harmony = HarmonyInstance.Create("kmc.tests.arrows");
        const BindingFlags any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        Func<string, HarmonyMethod> stand = name => new HarmonyMethod(typeof(Archery).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic));
        harmony.Patch(typeof(Kingmaker.Controllers.Projectiles.ProjectileController).GetMethod("Launch", new[] { typeof(UnitEntityData), typeof(TargetWrapper), typeof(BlueprintProjectile), typeof(RuleAttackRoll), typeof(RulebookEvent) }), stand("Fly"));
        harmony.Patch(typeof(Projectile).GetMethod("CalculateMissTarget", any), stand("Nothing"));
        harmony.Patch(typeof(UnitEntityView).GetMethod("HandleUnitChangeActiveEquipmentSet", any), stand("ChangesWeapons"));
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
        foreach (var unit in new[] { table.Rider, table.Mount }) books[unit] = new Book { Stood = unit.Position };
        table.Watch = Look;
        var fighters = new List<UnitEntityData> { table.Rider, table.Mount, enemy };
        if (company) { friend = table.Companion("Friend", 0, 20); table.World.Arm(friend); fighters.Add(friend); }
        if (turns) table.Fight(fighters.ToArray()); else table.FightInRealTime(fighters.ToArray());
        table.Moves(enemy, table.Walker.Position.x + metres, 0);
        table.Frames(3);
        // Without turns everybody first waits for their initiative.
        if (!turns) foreach (var unit in new[] { table.Rider, table.Mount, enemy }) unit.CombatState.Cooldown.Initiative = 0;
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
        table.Seconds(turns ? 7 : 5);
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
        if (!mounted) return;
        var order = Order;
        Volley(2);
        Lawful(table.Rider, 2, Shooting, "the rider, once more");
        table.Check(Ordered && Order == order && By(table.Mount) == 0 && table.Came(table.Mount) == 0, "one order, and the animal stays out of it");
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
    }

    private static void Puts(UnitEntityData unit, float x) => unit.Position = unit.View.transform.position = new Vector3(x, 0, 0);

    // As far as the quick look lets pass and a little farther than the strike itself reaches.
    private static float Edge => table.Mount.Position.x + table.Mount.View.Corpulence + enemy.View.Corpulence + table.Mount.Body.AdditionalLimbs[0].Weapon.AttackRange.Meters + 0.03f;

    [Scenario("Real time: the animal was sent to strike while the archer recovers, and the enemy is out of its reach before it can: the archer's order goes on, and the animal is sent again only to a strike it can make",
        "stays away", "stops at the very edge", "comes back", "ordered to stop")]
    static void LosesTheBite(string kind)
    {
        Meet("mounted, real time", 1.4f);
        MustRecover(table.Rider, 3);
        long order = 0;
        // All in the one frame: the click, the animal sent, the enemy gone before the animal's command begins.
        Aim(() => { order = Order; table.Check(Sent(table.Mount) == 1 && books[table.Mount].Begun.Count == 0, "the animal has been sent and has not begun"); Puts(enemy, kind == "stops at the very edge" ? Edge : 12); });
        table.Seconds(2);
        Tell("the enemy has gone");
        table.Check(taken && Ordered && Order == order, "it is still the same order");
        table.Check(Sent(table.Mount) == 1, "the animal is not sent again: " + Sent(table.Mount));
        Lawful(table.Mount, 0, 0, "the animal");
        if (kind == "ordered to stop")
        {
            table.Stop(); table.Seconds(3);
            Lawful(table.Rider, 0, 0, "the rider"); Lawful(table.Mount, 0, 0, "the animal");
            Over();
            return;
        }
        var back = kind == "comes back";
        if (back) { Table.Input(() => Puts(enemy, table.Mount.Position.x + 1.4f)); table.Until(() => By(table.Mount) > 0, 2, "the animal strikes now"); }
        table.Until(() => By(table.Rider) == Shooting, 14, "the archer's own attack");
        table.Seconds(.6);
        Tell(kind);
        table.Check(Ordered && Order == order && Flown == Shooting && Sent(table.Rider) == 1, "it comes of the same order, when the archer is ready");
        table.Check((back ? Sent(table.Mount) >= 2 : Sent(table.Mount) == 1) && table.Came(table.Mount) < 0.1f, "the animal is sent " + Sent(table.Mount) + " time(s) and walks nowhere");
        Lawful(table.Rider, 1, Shooting, "the rider");
        // Once it has recovered it goes on like the archer.
        Lawful(table.Mount, back ? -1 : 0, Biting, "the animal");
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

    private static void SecondSet()
    {
        table.Rider.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(new ItemEntityWeapon(plain));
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
    }

    [Scenario("Real time: the archer takes the other weapon between two attacks of one order: an order to shoot never becomes a ride into melee, nor one to strike a shot; it ends, and a new click is a new order. Another weapon that shoots goes on",
        "club for the bow", "club for the bow, the archer recovers", "club for the bow, enemy near", "bow for the club", "crossbow for the bow")]
    static void SwapsBetween(string kind)
    {
        var words = kind.Split(',')[0].Split(' '); string next = words[0], first = words[3];
        var near = first == "club" || kind.EndsWith("near"); var recovers = kind.EndsWith("recovers");
        Meet("mounted, real time", near ? 1.4f : 12, first);
        SecondSet();
        if (next != "club") { table.Rider.Body.HandsEquipmentSets[1].PrimaryHand.RemoveItem(); table.Rider.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(new ItemEntityWeapon(Made(next))); }
        if (recovers) MustRecover(table.Rider, 3);
        Aim();
        var order = Order;
        if (!recovers) table.Until(() => By(table.Rider) == Shooting && !Table.Orders(table.Rider).Any() && Table.Standard(table.Rider) > 0, 9, "the first attack is over, the next one not begun");
        else table.Frames(5);
        table.Check(Ordered && Order == order, "the order goes on");
        var rolls = By(table.Rider); long animal = 0;
        Table.Input(() => { animal = Sent(table.Mount); Presses(1); });
        table.Frames(2);
        table.Check(InHand == (next == "club" ? plain.name : next), "the other weapon is in hand");
        if (next == "crossbow")
        {
            table.Until(() => By(table.Rider) == 2 * Shooting, 9, "the next attack");
            table.Check(Ordered && Order == order && Kinds(shots.By(table.Rider)) == "Longbow, Longbow, Longbow, LightCrossbow, LightCrossbow, LightCrossbow", "one order, shot on with the other weapon: " + Kinds(shots.By(table.Rider)));
            Lawful(table.Rider, 2, Shooting, "the rider"); Lawful(table.Mount, 0, 0, "the animal");
            table.Check(table.Came(table.Mount) == 0, "nobody rides");
            return;
        }
        // What the animal has already begun it ends. Then nothing more: past the time at which both are ready again.
        table.Seconds(9);
        Tell(kind);
        table.Check(By(table.Rider) == rolls && table.Came(table.Mount) < 0.1f, "no attack with the other weapon, and nobody rides after the enemy: " + table.Came(table.Mount));
        table.Check(Sent(table.Mount) == animal && animal <= (near ? 1 : 0), "the animal is not sent any more: " + animal + ", " + Sent(table.Mount));
        Lawful(table.Rider, recovers ? 0 : 1, Shooting, "the rider");
        Lawful(table.Mount, (int)animal, Biting, "the animal");
        Over();
        if (near && next == "club") return;
        table.Moves(enemy, table.Mount.Position.x + (next == "club" ? 1.4f : 12), 0);
        table.Frames(2);
        Aim();
        table.Check(Ordered && Order != order, "a new click is a new order");
        table.Until(() => By(table.Rider) == rolls + Shooting, 9, "its attack");
        table.Check(shots.By(table.Rider).Skip(rolls).All(roll => roll.Weapon.Blueprint.Category == (next == "club" ? WeaponCategory.Club : WeaponCategory.Longbow)), "with the weapon in hand: " + Kinds(shots.By(table.Rider)));
        Lawful(table.Rider, recovers ? 1 : 2, Shooting, "the rider");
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
        foreach (var unit in new[] { table.Rider, table.Mount }) books[unit] = new Book { Stood = unit.Position, Cooldown = Table.Standard(unit) };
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
