using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Projectiles;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.Utility;
using Kingmaker.View;
using UnityEngine;

// Ordinary shots of a mounted archer in the game's own rules: whom they may be aimed at, who acts, what each of them pays, how often
// anybody shoots or strikes, and the attack roll as the game applied it. Only an arrow's flight is stood in for: it lands at once.
static class Archery
{
    private static Table table;
    private static UnitEntityData enemy;
    private static Shots shots;
    private static readonly List<string> arrows = new List<string>();
    private static bool mounted, turns;

    private sealed class Shots : IGlobalSubscriber, IGlobalRulebookHandler<RuleAttackRoll>
    {
        public readonly List<RuleAttackRoll> All = new List<RuleAttackRoll>();
        public Action<int> After = count => { };
        public void OnEventAboutToTrigger(RuleAttackRoll rule) { }
        public void OnEventDidTrigger(RuleAttackRoll rule) { if ((int)rule.Roll < 1 || rule.RuleAttackWithWeapon != null && rule.RuleAttackWithWeapon.IsAttackOfOpportunity) return; All.Add(rule); After(All.Count(one => one.Initiator == rule.Initiator)); }
        public List<RuleAttackRoll> By(UnitEntityData unit) => All.Where(rule => rule.Initiator == unit).ToList();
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
    private static bool Yes(ref bool __result) { __result = true; return false; }

    private const string MountedArchery = "b81926bca1d24a3997cdc8471a84014b";
    // The table's library has no feat lists to offer the feat in, so the mod withholds it and its rule. They are put in place here.
    private static void OffersTheFeat(HarmonyInstance harmony)
    {
        const BindingFlags any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var service = AppDomain.CurrentDomain.GetAssemblies().Single(one => one.GetName().Name == "KingmakerMountedCombat").GetTypes().Single(type => type.Name == "MountedRangedMovementService");
        var blueprints = service.GetProperty("Current", any).GetValue(null, null).Get("blueprints");
        Func<string, Kingmaker.Blueprints.Classes.BlueprintFeature> feature = id => table.World.Blueprint<Kingmaker.Blueprints.Classes.BlueprintFeature>(id, made => { made.Ranks = 1; made.ComponentsArray = new BlueprintComponent[0]; });
        blueprints.Set("mountedArcheryFeature", feature(MountedArchery));
        blueprints.Set("mountedRangedMovementSource", new Kingmaker.Blueprints.Facts.Fact(feature("moved")));
        blueprints.Set("mountedRangedMovementReducedSource", new Kingmaker.Blueprints.Facts.Fact(feature("moved, with the feat")));
        harmony.Patch(blueprints.GetType().GetMethod("IsMountedArcheryAvailable", any), new HarmonyMethod(typeof(Archery).GetMethod("Yes", BindingFlags.Static | BindingFlags.NonPublic)));
    }

    // An archer with three shots by right on an animal with one bite, and an enemy this far away.
    private static void Meet(string how, float metres, string weapon = "bow", int bites = 1)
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
        table = new Table(mounted);
        OffersTheFeat(harmony);
        enemy = table.World.Enemy("Enemy", 60, 0);
        Restart.Rolls ignored;
        Restart.Meet(table, enemy, out ignored);
        table.Rider.Stats.BaseAttackBonus.BaseValue = 11;
        var club = table.Rider.Body.PrimaryHand.Weapon.Blueprint;
        table.Mount.Body.AdditionalLimbs.Clear();
        var bite = Copy(club, "bite"); bite.Type.Set("m_IsNatural", true);
        for (; bites > 0; bites--)
        {
            var limb = new Kingmaker.Items.Slots.WeaponSlot(table.Mount.Descriptor);
            table.Mount.Body.AdditionalLimbs.Add(limb);
            limb.InsertItem(new ItemEntityWeapon(bite));
        }
        Hold(weapon);
        shots = new Shots(); arrows.Clear();
        EventBus.Subscribe(shots);
        if (turns) table.Fight(table.Rider, table.Mount, enemy); else table.FightInRealTime(table.Rider, table.Mount, enemy);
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
        var weapon = Copy(plain, name);
        if (name != "club")
        {
            weapon.Type.Set("m_AttackType", AttackType.Ranged).Set("m_AttackRange", 60.Feet()).Set("m_FighterGroup", name == "bow" ? WeaponFighterGroup.Bows : WeaponFighterGroup.Crossbows);
            var arrow = ScriptableObject.CreateInstance<BlueprintProjectile>();
            foreach (var place in new object[] { weapon, weapon.Type })
            {
                var looks = new WeaponVisualParameters();
                looks.Set("m_Projectiles", new[] { arrow });
                place.Set("m_VisualParameters", looks);
            }
        }
        if (table.Rider.Body.PrimaryHand.HasItem) table.Rider.Body.PrimaryHand.RemoveItem();
        table.Rider.Body.PrimaryHand.InsertItem(new ItemEntityWeapon(weapon));
    }

    private static int By(UnitEntityData unit) => shots.By(unit).Count;
    private static int Flown => arrows.Count(arrow => arrow == "Rider>Enemy");

    private static bool taken;
    private static void Aim()
    {
        table.Select(table.Rider);
        taken = false;
        if (turns) table.Hover(new Target(enemy.View.gameObject) { Unit = enemy });
        Table.Input(() => { if (turns && table.Turn.IgnoreClick()) return; taken = new Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler().OnClick(enemy.View.gameObject, enemy.Position, 0); });
        table.Frames(1);
    }

    private static void Tell(string what) => Runner.Measured(what + ": taken " + taken + ", rider's rolls " + By(table.Rider) + ", arrows " + Flown + ", bites " + By(table.Mount) + ", walked " + table.Came(table.Walker) +
        ", rider paid " + Table.Walked(table.Rider) + "/" + Table.Standard(table.Rider) + ", mount paid " + Table.Walked(table.Mount) + "/" + Table.Standard(table.Mount) + " " + table.State());

    // ---- KI06B1: whom an order may be aimed at ----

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

    private static void Downs(string how, string kind)
    {
        var bow = kind.StartsWith("bow");
        Meet(how, bow ? 12 : 1.4f, bow ? "bow" : "club");
        Lies(enemy, kind.Split(' ')[1]);
        table.Frames(2);
        Aim();
        table.Seconds(turns ? 7 : 5.6);
        Tell(how + ", " + kind);
        if (kind.EndsWith("dead"))
        {
            table.Check(shots.All.Count == 0 && arrows.Count == 0 && Table.Standard(table.Rider) == 0 && table.Came(table.Walker) == 0, "nobody shoots, strikes, walks or pays for a dead enemy");
            table.Check(table.Idle, "no order is left");
            return;
        }
        table.Check(taken, "the click is taken");
        table.Check(By(table.Rider) == 3, "three attacks: " + By(table.Rider));
        table.Check(shots.By(table.Rider).All(roll => roll.Target == enemy), "all at the enemy that was clicked");
        table.Check(Flown == (bow ? 3 : 0), "an arrow for each shot: " + Flown);
        table.Check(Table.Standard(table.Rider) > 0, "the attack is paid");
        table.Check(table.Came(table.Walker) < 0.1f, "nobody walks: " + table.Came(table.Walker));
        // Without turns the animal bites after the rider's last blow.
        if (mounted && !turns && !bow) table.Until(() => By(table.Mount) > 0, 2, "the animal bites");
        if (mounted) table.Check(By(table.Mount) == (bow ? 0 : 1), "the animal bites only what it reaches: " + By(table.Mount));
    }

    [Scenario("The enemy falls after the first of three attacks: it is shot on, conscious or not, until it dies; then the order ends",
        "mounted, prone", "mounted, unconscious", "mounted, dead", "on foot, prone", "on foot, unconscious", "on foot, dead", "mounted, prone, real time", "mounted, unconscious, real time", "mounted, dead, real time")]
    static void Falls(string kind)
    {
        Meet((kind.StartsWith("on foot") ? "on foot" : "mounted") + (kind.EndsWith("real time") ? ", real time" : ""), 12);
        var how = kind.Split(new[] { ", " }, StringSplitOptions.None)[1];
        shots.After = count => { if (count == 1) Lies(enemy, how); };
        Aim();
        table.Seconds(turns ? 7 : 5.6);
        Tell(kind);
        table.Check(By(table.Rider) == (how == "dead" ? 1 : 3), "attacks made: " + By(table.Rider));
        table.Check(Table.Standard(table.Rider) > 0, "paid once");
        table.Check(table.Came(table.Walker) == 0 && By(table.Mount) == 0, "the animal stays out of it");
        if (turns || how == "dead") table.Check(table.Idle, "no order is left");
    }

    [Scenario("The enemy falls unconscious in the middle of an attack: a conscious enemy in reach comes first, and the animal's own attack goes the same way",
        "bow, another near", "bow, another near, on foot", "club, nobody else", "club, nobody else, on foot", "the animal's bites, nobody else")]
    static void FallsBeside(string kind)
    {
        var bites = kind.StartsWith("the animal");
        Meet(kind.EndsWith("on foot") ? "on foot" : "mounted", kind.StartsWith("bow") ? 12 : 1.4f, kind.StartsWith("bow") || bites ? "bow" : "club", bites ? 2 : 1);
        UnitEntityData other = null;
        if (kind.Contains("another")) { other = table.World.Enemy("Other", enemy.Position.x, 3); table.Rider.Memory.Add(other); table.Mount.Memory.Add(other); other.Stats.HitPoints.BaseValue = 100000; table.Frames(2); }
        var by = bites ? table.Mount : table.Rider;
        shots.After = count => { if (shots.By(by).Count == 1) Lies(enemy, "unconscious"); };
        // The order is the rider's; the animal attacks after him.
        Aim();
        table.Seconds(7);
        Tell(kind);
        table.Check(By(by) == (bites ? 2 : 3), "all attacks are made: " + By(by));
        table.Check(shots.By(by).Skip(1).All(roll => roll.Target == (other ?? enemy)), "after the first they go to " + (other ?? enemy).UniqueId);
        table.Check(bites || By(table.Mount) == 0, "the animal starts nothing on an enemy that has fallen");
        table.Check(table.Idle && table.Came(table.Walker) < 0.1f, "no order is left, nobody walks");
    }

    // ---- KI06B2: who acts, how often, and who does not ----

    [Scenario("The enemy leaves the animal's reach after the rider's first shot and stays in bow range: the rest is shot, nobody rides after it", "mounted", "on foot", "mounted, real time")]
    static void Leaves(string how)
    {
        Meet(how, 1.4f);
        shots.After = count => { if (count == 1) table.Moves(enemy, table.Walker.Position.x + 14, 0); };
        Aim();
        table.Seconds(turns ? 7 : 5.6);
        Tell(how);
        table.Check(By(table.Rider) == 3 && Flown == 3, "all three shots: " + By(table.Rider));
        table.Check(table.Came(table.Walker) == 0, "nobody rides after it: " + table.Came(table.Walker));
        table.Check(By(table.Mount) <= 1 && shots.By(table.Mount).All(roll => shots.All.IndexOf(roll) == 0), "no bite out of reach: " + By(table.Mount));
    }

    [Scenario("The rider still recovers and the animal is ready: the animal does what the rule for a pair allows, never more than one attack", "bow, enemy near", "bow, enemy far", "club, enemy near")]
    static void Recovers(string kind)
    {
        Meet("mounted, real time", kind.EndsWith("near") ? 1.4f : 12, kind.StartsWith("bow") ? "bow" : "club");
        table.Rider.CombatState.Cooldown.StandardAction = 3;
        Aim();
        table.Seconds(2.5);
        Tell("before the rider is ready");
        var early = By(table.Mount);
        table.Check(By(table.Rider) == 0, "the rider does not shoot early");
        table.Seconds(6);
        Tell("after");
        table.Check(By(table.Rider) == 3, "then it is one full attack: " + By(table.Rider));
        table.Check(By(table.Mount) == (kind.EndsWith("near") ? 1 : 0) && early <= By(table.Mount), "the animal bites once if it reaches: " + By(table.Mount));
        table.Check(table.Came(table.Mount) < 0.1f, "nobody rides: " + table.Came(table.Mount));
    }

    [Scenario("The archer is stunned after the first shot: the order ends, is not made up for later, and the animal does not take it over", "mounted", "on foot", "mounted, real time")]
    static void Interrupted(string how)
    {
        Meet(how, 1.4f);
        var state = table.Rider.Descriptor.State;
        shots.After = count => { if (count == 1) state.AddCondition(UnitCondition.Stunned); };
        Aim();
        table.Seconds(3);
        Tell("stunned");
        var made = By(table.Rider);
        table.Check(made == 1, "one shot: " + made);
        state.RemoveCondition(UnitCondition.Stunned);
        table.Seconds(turns ? 3 : 2);
        Tell("afterwards");
        table.Check(By(table.Rider) == 1, "the other shots are not made up for: " + By(table.Rider));
        table.Check(table.Idle, "no order is left");
        table.Check(Table.Standard(table.Rider) > 0 && table.Came(table.Walker) == 0, "paid once, nobody moved");
    }

    [Scenario("The archer takes the club of the second set: in real time a running attack ends as the game ends it, in turns the volley is over first; no arrow flies from a club and nobody rides after the enemy unasked",
        "mounted, real time", "on foot, real time", "mounted", "on foot")]
    static void Swaps(string how)
    {
        Meet(how, 12);
        table.Rider.Body.HandsEquipmentSets[1].PrimaryHand.InsertItem(new ItemEntityWeapon(plain));
        var fist = Copy(plain, "fist"); fist.Type.Set("m_IsUnarmed", true).Set("m_IsNatural", true);
        table.Rider.Body.Set("m_EmptyHandWeapon", new ItemEntityWeapon(fist));
        // In turns the game locks the button while an attack runs.
        if (!turns) shots.After = count => { if (count == 1) Table.Input(() => table.Rider.Body.CurrentHandEquipmentSetIndex = 1); };
        Aim();
        table.Seconds(turns ? 4 : 1);
        if (turns) Table.Input(() => table.Rider.Body.CurrentHandEquipmentSetIndex = 1);
        table.Seconds(4.5);
        Tell(how);
        Runner.Measured("rolls " + string.Join(", ", shots.By(table.Rider).Select(roll => roll.Weapon.Blueprint.name).ToArray()));
        table.Check(table.Rider.Body.PrimaryHand.Weapon.Blueprint.name == plain.name, "the club is in hand");
        table.Check(By(table.Rider) == (turns ? 3 : 1) && Flown == By(table.Rider) && shots.By(table.Rider).All(roll => roll.Weapon.Blueprint.IsRanged), "shots " + By(table.Rider) + ", arrows " + Flown);
        table.Check(table.Came(table.Walker) == 0 && By(table.Mount) == 0, "nobody rides or bites");
        table.Check(Table.Standard(table.Rider) > 0, "the attack stays paid");
        table.Check(table.Idle, "no order is left");
        if (turns) return;
        // A new click is a new order, made with the club: whoever walks does so once, and only one attack is made.
        table.Seconds(2);
        table.Moves(enemy, table.Walker.Position.x + 1.4f, 0);
        Aim();
        table.Seconds(5.6);
        Tell("a new order");
        table.Check(shots.By(table.Rider).Skip(1).Count() == 3 && shots.By(table.Rider).Skip(1).All(roll => roll.Weapon.Blueprint.name == plain.name), "three blows with the club: " + (By(table.Rider) - 1));
    }

    // ---- KI06B3: the roll as applied ----

    private static readonly string[] distances = { "3 s", "3.2 s", "3.35 s", "5 s" };

    [Scenario("Shots after the animal has moved: each applied roll carries the penalty once, only past one move and a quarter of a second, and never below the game's own floor",
        "bow, 3 s", "bow, 3.2 s", "bow, 3.35 s", "bow, 5 s", "crossbow, 5 s", "bow, 5 s, feat", "bow, 5 s, floor", "bow, 5 s, feat, floor", "bow, 3 s, floor", "club, 5 s", "bow, 5 s, real time", "bow, 5 s, feat, real time", "bow, 2 s, real time")]
    static void Moved(string kind)
    {
        var part = kind.Split(new[] { ", " }, StringSplitOptions.None);
        var seconds = float.Parse(part[1].Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture);
        var speed = 0f;
        Meet(part.Contains("real time") ? "mounted, real time" : "mounted", 60, part[0]);
        Kingmaker.UI.SettingsUI.SettingsRoot.Instance.DeadCompanionsRiseAfterCombat.CurrentValue = part.Contains("floor");
        if (part.Contains("feat")) table.Rider.Descriptor.Progression.Features.AddFeature(ResourcesLibrary.TryGetBlueprint<Kingmaker.Blueprints.Classes.BlueprintFeature>(MountedArchery));
        speed = table.Mount.Blueprint.Speed.Meters / 3;
        var x = table.Mount.Position.x;
        table.WalkByMap(x, seconds * speed);
        table.Until(() => table.Came(table.Mount) >= seconds * speed - 0.35f && table.Idle, 12, "the animal has moved");
        var travel = table.Came(table.Mount) / speed;
        table.Moves(enemy, table.Mount.Position.x + (part[0] == "club" ? 1.4f : 12), table.Mount.Position.z);
        table.Frames(3);
        Aim();
        table.Seconds(turns ? 7 : 5.6);
        Tell(kind + " (" + travel + " s, " + Table.Walked(table.Mount) + ")");
        var rolls = shots.By(table.Rider);
        table.Check(rolls.Count > 0, "the rider attacks");
        var due = part[0] == "club" || travel <= 3.25f ? 0 : part.Contains("feat") ? -2 : -4;
        foreach (var roll in rolls)
        {
            var bonus = roll.AttackBonusRule;
            var sources = (bonus.BonusSources ?? new List<BonusSource>()).Where(source => source.Bonus < 0).ToList();
            Runner.Measured("roll: total " + roll.AttackBonus + ", penalty " + bonus.AttackBonusPenalty + ", sources " + string.Join("|", sources.Select(source => source.Bonus + "").ToArray()));
            // Without turns the ride counts for six seconds, which end during the round.
            if (!turns && roll != rolls[0] && sources.Count == 0) due = 0;
            table.Check(sources.Sum(source => source.Bonus) == due && sources.Count == (due == 0 ? 0 : 1), "the roll carries " + due + " once");
            var stat = bonus.AttackBonusStatModifier;
            var plainTotal = 11 + stat - bonus.AttackBonusPenalty;
            var floor = 11 - bonus.AttackBonusPenalty - 2;
            table.Check(roll.AttackBonus == (part.Contains("floor") ? Math.Max(floor, plainTotal + due) : plainTotal + due), "applied total " + roll.AttackBonus);
        }
    }

    [Scenario("The cursor over an enemy that a wall has just hidden may lag for a moment; the click itself is judged by what is in the way now", "hidden", "seen again", "hidden, on foot")]
    static void Sight(string kind)
    {
        var foot = kind.EndsWith("on foot");
        Meet(foot ? "on foot" : "mounted", 12);
        var hides = kind.StartsWith("hidden");
        Func<Vector3, Vector3, bool> wall = (eye, thing) => (eye.x < 6) != (thing.x < 6);
        Ground.Hidden = hides ? (eye, thing) => false : wall;
        table.Select(table.Rider);
        table.Hover(new Target(enemy.View.gameObject) { Unit = enemy });
        table.Frames(20);
        Ground.Hidden = hides ? wall : (eye, thing) => false;
        Aim();
        table.Seconds(5);
        Tell(kind);
        if (hides) table.Check(By(table.Rider) == 0 && Table.Standard(table.Rider) == 0 || table.Came(table.Walker) > 0, "nobody shoots through the wall");
        else table.Check(By(table.Rider) == 3 && table.Came(table.Walker) == 0, "seen again, it is shot from where the pair stands");
    }
}
