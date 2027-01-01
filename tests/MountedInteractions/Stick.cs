using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using UnityEngine;

// The stick beside a charge, and a unit that cannot follow it for a while. The game's own stick code asks on every frame. It does nothing in a
// fight, so a charge meets the stick only on its way to a fight that it opens. These are the game's calls for a pad, not a pad.
static class Stick
{
    private static Table table;
    private static UnitEntityData enemy;
    private static Restart.Rolls rolls;
    private static AbilityData charge;
    private static T Part<T>(Action<T> fill = null) where T : BlueprintComponent { var part = ScriptableObject.CreateInstance<T>(); fill?.Invoke(part); return part; }
    private static bool Unseen() => false;

    // Nobody fights yet; the enemy is this far away and knows nothing. On foot it is the game's own Charge.
    private static void Unaware(bool mounted, float gap)
    {
        Restart.Install();
        const System.Reflection.BindingFlags own = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
        Harmony12.HarmonyInstance.Create("kmc.tests.stick").Patch(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment).GetMethod("HideOffWeapon"), new Harmony12.HarmonyMethod(typeof(Stick).GetMethod(nameof(Unseen), own)));
        table = new Table(mounted, "Horse", world =>
        {
            Stock.Register(world);
            BlueprintRoot.Instance.SystemMechanics.ChargeBuff = world.Shipped<BlueprintBuff>("f36da144a379d534cad8e21667079066", "ChargeBuff", made => made.ComponentsArray = new BlueprintComponent[]
            {
                Part<Kingmaker.UnitLogic.FactLogic.AddStatBonus>(part => { part.Stat = Kingmaker.EntitySystem.Stats.StatType.AC; part.Value = -2; }),
                Part<Kingmaker.UnitLogic.FactLogic.AddCondition>(part => part.Condition = Kingmaker.UnitLogic.UnitCondition.StealthForbidden),
                Part<Kingmaker.Designers.Mechanics.Facts.AttackOfOpportunityAttackBonus>(part => { part.NotAttackOfOpportunity = true; part.AttackBonus = 1; part.Value = new Kingmaker.UnitLogic.Mechanics.ContextValue { ValueType = Kingmaker.UnitLogic.Mechanics.ContextValueType.Simple, Value = 2 }; })
            });
        });
        Game.Instance.TurnBasedCombatController.Set("m_Enabled", false);
        Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
        var mode = table.World.Get("mode");
        var memory = new Kingmaker.Controllers.Units.UnitMemoryController(); var stealth = new Kingmaker.Controllers.Units.UnitStealthController();
        EventBus.Subscribe(memory); EventBus.Subscribe(stealth); EventBus.Subscribe(new Kingmaker.Controllers.OffensiveActionsController());
        mode.Set("m_Controllers", new Kingmaker.Controllers.IController[] { stealth, memory }.Concat((Kingmaker.Controllers.IController[])mode.Get("m_Controllers"))
            .Concat(new Kingmaker.Controllers.IController[] { new Kingmaker.Controllers.Units.UnitBuffsController(), Game.Instance.AbilityExecutor }).ToArray());
        enemy = table.World.Enemy("Enemy", table.Walker.Position.x + gap, 0);
        Restart.Meet(table, enemy, out rolls);
        table.World.Arm(enemy);
        // The animal's one bite.
        var club = table.Rider.Body.PrimaryHand.Weapon.Blueprint;
        var type = UnityEngine.Object.Instantiate(club.Type); type.name = "bite"; type.Set("m_IsNatural", true);
        var bite = UnityEngine.Object.Instantiate(club); bite.name = "bite"; bite.Set("m_Type", type);
        var limb = new Kingmaker.Items.Slots.WeaponSlot(table.Mount.Descriptor);
        table.Mount.Body.AdditionalLimbs.Clear(); table.Mount.Body.AdditionalLimbs.Add(limb);
        limb.InsertItem(new Kingmaker.Items.ItemEntityWeapon(bite));
        foreach (var unit in new[] { table.Rider, table.Mount }) { enemy.Memory.Remove(unit); unit.Memory.Remove(enemy); unit.Memory.Add(enemy); }
        table.Rider.Descriptor.Abilities.AddFact(table.World.Blueprint<BlueprintAbility>("c78506dd0e14f7c45a599990e4e65038", made =>
        {
            made.name = "ChargeAbility"; made.Range = AbilityRange.DoubleMove; made.CanTargetEnemies = true; made.Type = AbilityType.Special;
            made.ActionType = Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Standard;
            made.Set("m_IsFullRoundAction", true);
            made.Animation = Kingmaker.Visual.Animation.Kingmaker.Actions.UnitAnimationActionCastSpell.CastAnimationStyle.Immediate;
            made.ComponentsArray = new BlueprintComponent[] { Part<Kingmaker.UnitLogic.Abilities.Components.AbilityCustomCharge>() };
        }), null);
        table.Select(table.Rider); table.Frames(5);
        charge = table.Rider.Descriptor.Abilities.Enumerable.Single(one => one.Blueprint.name == (mounted ? "KMC_MountedChargeAbility" : "ChargeAbility")).Data;
        table.Check(!table.Rider.IsInCombat && !enemy.IsInCombat && charge.IsAvailableForCast, "nobody fights yet, and the charge can be ordered");
    }

    private static void Tell(string what) => Runner.Measured(what + ": at " + table.Walker.Position + ", stumbles " + table.Stumbles + ", blows " + (rolls == null ? "" : string.Join(" ", rolls.All.ToArray())) + ", combat " + table.Rider.IsInCombat + ", " + table.State());

    // The stick held before the order keeps the unit: the game gives it a new order on every frame, and the charge never begins. On foot the same stick also
    // breaks off a charge under way. The pair's charge cannot be called off, by the stick no more than by a click.
    [Scenario("The stick beside a charge that opens a fight: one under way is ridden to its end and struck once by each, nobody goes elsewhere, the game's stick code runs without an error, and a later walk is just that walk",
        "held from before the order", "pushed on the way", "pushed on the way and let go", "never")]
    static void BesideACharge(string kind) => Charge(kind, true);

    [Scenario("The same on foot, with the game's own Charge", "held from before the order", "pushed on the way", "pushed on the way and let go", "never")]
    static void BesideAChargeOnFoot(string kind) => Charge(kind, false);

    private static void Charge(string kind, bool mounted)
    {
        Unaware(mounted, 13);
        var from = table.Walker.Position;
        Action order = () => table.Cast(charge, enemy);
        if (kind == "never") order();
        else if (kind == "held from before the order") table.HoldStick(0, 1, 4, () => { Tell("before the order"); from = table.Walker.Position; order(); });
        else
        {
            order();
            table.Until(() => (table.Walker.Position - from).magnitude > 1, 3, "the charge is under way");
            Tell("under way");
            table.HoldStick(0, 1, kind.EndsWith("let go") ? 0.4 : 3);
        }
        Tell("the stick is let go");
        var letGo = table.Walker.Position; var stumbles = table.Stumbles;
        table.Seconds(4);
        Tell(kind);
        var before = kind.StartsWith("held"); var charged = mounted ? !before : kind == "never"; var way = table.Walker.Position - from;
        table.Check(rolls.All.Count(one => one == "Rider>Enemy") == (charged ? 1 : 0) && rolls.All.Count(one => one == "Mount>Enemy") == (charged && mounted ? 1 : 0) && rolls.All.Count == (charged ? mounted ? 2 : 1 : 0), "blows: " + string.Join(" ", rolls.All.ToArray()));
        table.Check(charged ? way.x > 10 && Math.Abs(way.z) < 1 : before || way.x < 3, "it went " + way);
        if (!charged && kind != "never") table.Check((table.Walker.Position - letGo).magnitude < 1, "nothing more moves it once the stick is let go");
        table.Check(!mounted || stumbles == 0, "the game's stick code threw " + stumbles + " times");
        table.Check(Restart.Lines("Mounted charge revalidation failed").Count == 0, "the mod found nothing wrong with the charge");
        // A walk asked for afterwards.
        enemy.Descriptor.State.AddCondition(Kingmaker.UnitLogic.UnitCondition.DisableAttacksOfOpportunity, null);
        var blows = rolls.All.Count; var to = table.Walker.Position + new Vector3(0, 0, 5);
        table.WalkByMap(to.x, to.z); table.Seconds(6);
        Tell("walked on");
        // On foot the game's own charge, broken off this way, leaves an attack that never starts and holds up every later order; only Stop clears it. Not the mod's.
        if (!mounted && kind.EndsWith("let go") && table.Rider.Commands.Raw.Any(one => one is UnitAttack && !one.IsStarted)) return;
        table.Check((table.Walker.Position - to).magnitude < 0.7f && rolls.All.Count == blows, "the later walk ends where it was sent, and nobody strikes: " + (table.Walker.Position - to).magnitude);
        table.Check(!mounted || table.Riding, "still riding");
    }

    // ---- KI06C2: a unit that cannot follow the stick for a while ----

    [Scenario("The stick held for four seconds while the unit that would walk cannot for the first two: how often the game's own code throws, what the mod writes, and that it follows as soon as it can",
        "busy", "paralysed", "prone", "the rider busy", "the rider paralysed", AlsoOnFoot = true)]
    static void Unresponsive(string kind)
    {
        table = Table.For(ref kind);
        var on = kind.StartsWith("the rider") ? table.Rider : table.Walker;
        var from = table.Walker.Position;
        Table.Occupation busy = null;
        if (kind.EndsWith("busy")) busy = table.Occupy(on, Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Standard);
        Action<bool> lie = down =>
        {
            var state = on.Descriptor.State; var what = kind.EndsWith("prone") ? Kingmaker.UnitLogic.UnitCondition.Prone : Kingmaker.UnitLogic.UnitCondition.Paralyzed;
            if (down) state.AddCondition(what); else state.RemoveCondition(what);
            if (kind.EndsWith("prone")) state.Prone.Set("Active", down);
        };
        if (busy == null) lie(true);
        int errors = ErrorLog.Errors.Count, lines = ErrorLog.Lines.Count, early = 0, earlyLines = 0; float moved = 0;
        table.HoldStick(0, 1, 4, () =>
        {
            early = table.Stumbles; earlyLines = ErrorLog.Lines.Count - lines; moved = (table.Walker.Position - from).magnitude;
            table.Later(0, () => { if (busy != null) busy.Over(); else lie(false); });
        });
        var ends = (table.Walker.Position - from).magnitude; var errors2 = ErrorLog.Errors.Count - errors;
        Tell(kind + ": in 2 s " + early + " stumbles, " + earlyLines + " lines of the mod, " + moved + " m; after 4 s " + (ErrorLog.Lines.Count - lines) + " lines, " + (ErrorLog.Errors.Count - errors) + " errors, " + (table.Walker.Position - from).magnitude + " m");
        foreach (var line in ErrorLog.Lines.Skip(lines).Take(6)) Runner.Trace("LINE " + line);
        foreach (var line in ErrorLog.Errors.Skip(errors).Take(4)) Runner.Trace("ERROR " + line);
        from = table.Walker.Position; table.Seconds(2);
        var later = (table.Walker.Position - from).magnitude;
        Tell("later, moved " + later);
        var walkerIsBusy = busy != null && on == table.Walker;
        // One a frame, forty in two seconds; the same on foot, where the mod has no part in it.
        table.Check(walkerIsBusy ? early >= 38 && early <= 41 && table.Stumbles <= early + 2 : table.Stumbles == 0, "the game's own code threw " + early + " times while it could not, " + table.Stumbles + " in all");
        table.Check(ErrorLog.Lines.Count == lines && errors2 == 0, "the mod writes nothing and reports nothing");
        if (on == table.Rider && table.Walker != table.Rider) table.Check(moved > 10, "the animal follows the stick, whatever its rider does");
        else if (busy == null) table.Check(moved < 0.1, "it stays where it is");
        table.Check(ends > (on == table.Walker ? 8 : 20) && later < 0.5, "it follows as soon as it can, and stands when the stick is let go: " + ends);
    }

    // ---- KI06C3: who follows, and who decides for themselves ----

    [Scenario("A party of slow and fast companions with the pair among them: everybody arrives, once, at their own pace; nobody gets off",
        "the rider leads with the stick", "a companion leads with the stick", "a click, everybody", "a click, the rider alone", "a click, the animal alone", "a click, both", "a click, the animal and a companion", "a click, companions only", "clicks again and again, everybody", "clicks again and again, the rider alone", AlsoOnFoot = true)]
    static void Party(string kind)
    {
        var ridden = !kind.EndsWith(ScenarioAttribute.OnFoot); if (!ridden) kind = kind.Substring(0, kind.Length - ScenarioAttribute.OnFoot.Length);
        table = new Table(ridden, "Horse");
        var slow = table.Companion("Slow", -2, 2); var fast = table.Companion("Fast", -2, -2);
        slow.Stats.Speed.BaseValue = 20; fast.Stats.Speed.BaseValue = 60;
        var all = new[] { table.Rider, table.Mount, slow, fast };
        table.Frames(2);
        if (kind.EndsWith("stick"))
        {
            var leader = kind.StartsWith("a companion") ? fast : table.Rider;
            table.TakePad(); table.Select(new[] { leader }.Concat(all.Where(one => one != leader)).ToArray()); table.Frames(1);
            table.HoldStick(1, 0, 4);
        }
        else
        {
            var who = kind.Contains("everybody") ? all : kind.EndsWith("rider alone") ? new[] { table.Rider } : kind.Contains("animal alone") ? new[] { table.Mount } : kind.Contains("both") ? new[] { table.Rider, table.Mount }
                : kind.Contains("animal and") ? new[] { table.Mount, slow } : new[] { slow, fast };
            table.Select(who); table.Frames(1);
            if (kind.StartsWith("clicks")) for (var click = 0; click < 12; click++) { table.WalkByMap(20 + click % 2, 0); table.Seconds(0.3); } else table.Walk(20, 0);
        }
        var early = all.Select(one => one.Position.x).ToArray();
        for (var step = 0; step < 5; step++) { Tell(string.Join(", ", all.Select(one => one.UniqueId + " " + one.Position.x.ToString("0.0") + "/" + one.Position.z.ToString("0.0") + " " + one.CurrentSpeedMps.ToString("0.0")).ToArray())); table.Seconds(2); }
        var stick = kind.EndsWith("stick"); var party = all.Where(one => !ridden || one != table.Rider).ToArray();
        var pair = ridden ? new[] { table.Mount } : new[] { table.Rider };
        var sent = stick || kind.Contains("everybody") ? party : kind.Contains("rider alone") ? pair : kind.Contains("animal alone") ? new[] { table.Mount }
            : kind.Contains("both") ? ridden ? pair : new[] { table.Rider, table.Mount } : kind.Contains("animal and") ? new[] { table.Mount, slow } : new[] { slow, fast };
        foreach (var one in party)
            table.Check(sent.Contains(one) ? one.Position.x > (stick ? 17 : 18.5) && one.Commands.Empty : (one.Position - (one == slow ? new Vector3(-2, 0, 2) : one == fast ? new Vector3(-2, 0, -2) : one.Position)).magnitude < 0.5 && one.Position.x < 3, one.UniqueId + " ends at " + one.Position);
        // Whoever leads with the stick stands where they were steered; the game counts its followers' places without the animals, and its own may be somebody else's.
        var follow = kind.StartsWith("a companion leads") ? sent.Where(one => one != fast).ToArray() : sent;
        table.Check(follow.All(one => follow.All(other => one == other || (one.Position - other.Position).magnitude > 1)), "each has a place of their own");
        // While the stick is held, four seconds: whoever follows keeps up, whatever the slowest of them allows.
        if (stick) foreach (var one in party) table.Check(early[Array.IndexOf(all, one)] > 8, one.UniqueId + " was at " + early[Array.IndexOf(all, one)] + " when the stick was let go");
        table.Check(!ridden || table.Riding, "still riding");
    }

    // ---- KI06C4: the same order with the mouse and with a pad ----

    // A fight that is on, the rider's turn if there are turns.
    private static void Fighting(bool mounted, float gap, bool turns)
    {
        Unaware(mounted, 60);
        Restart.Knows(table.Rider, enemy); Restart.Knows(table.Mount, enemy);
        if (turns) table.Fight(table.Rider, table.Mount, enemy); else table.FightInRealTime(table.Rider, table.Mount, enemy);
        table.Moves(enemy, table.Walker.Position.x + gap, 0);
        table.Frames(3);
        if (!turns) foreach (var unit in new[] { table.Rider, table.Mount, enemy }) unit.CombatState.Cooldown.Initiative = 0;
    }

    private static AbilityData Control(string name) => table.Rider.Descriptor.Abilities.Enumerable.Single(one => one.Blueprint.name == "KMC_" + name + "Ability").Data;

    [Scenario("Each order of a pair, given with the mouse or with a pad: the same is offered, done and paid",
        "get on, mouse", "get on, pad", "get off, mouse", "get off, pad", "charge, turns, mouse", "charge, turns, pad", "charge, real time, mouse", "charge, real time, pad",
        "attack in reach, turns, mouse", "attack in reach, turns, pad", "attack in reach, real time, mouse", "attack in reach, real time, pad", "attack from afar, turns, mouse", "attack from afar, turns, pad",
        "attack from afar, real time, mouse", "attack from afar, real time, pad", "walk, turns, mouse", "walk, turns, pad", "walk, real time, mouse", "walk, real time, pad",
        "the animal attacks, turns, mouse", "the animal attacks, turns, pad", "the animal attacks, real time, mouse", "the animal attacks, real time, pad",
        "Stop, real time, mouse", "Stop, real time, pad", "Hold, real time, mouse", "Hold, real time, pad")]
    static void EachOrder(string kind)
    {
        var parts = kind.Split(new[] { ", " }, StringSplitOptions.None); var turns = parts[1] == "turns"; var pad = parts.Last() == "pad"; var what = parts[0];
        if (what.StartsWith("get")) { Unaware(true, 60); if (what == "get on") { table.GetOff(); table.Frames(5); } } else Fighting(true, what == "charge" ? 13 : what == "attack from afar" ? 6 : 1.4f, turns);
        if (pad) table.TakePad();
        if (what == "walk" || what == "Stop" || what == "Hold") enemy.Descriptor.State.AddCondition(Kingmaker.UnitLogic.UnitCondition.DisableAttacksOfOpportunity, null);
        table.Select(what == "the animal attacks" ? table.Mount : table.Rider); table.Frames(3);
        if (what.StartsWith("get"))
        {
            // What the one button on the bar runs.
            var control = Control(what == "get on" ? "MountCompanion" : "Dismount");
            table.Check(control.IsAvailableForCast, "it is offered: " + control.GetUnavailableReason());
            // For oneself the game casts at once, without a target.
            if (what == "get on") table.Cast(control, table.Mount); else table.Gives(table.Rider, new UnitUseAbility(control, table.Rider));
        }
        else if (what == "charge") { Runner.Measured("offered " + charge.IsAvailableForCast + " " + charge.GetUnavailableReason()); table.Cast(charge, enemy); }
        else if (what == "walk") table.WalkByMap(table.Walker.Position.x, 4);
        else if (what == "Stop" || what == "Hold") { table.WalkByMap(table.Walker.Position.x, 12); table.Seconds(1); if (what == "Stop") table.Stop(); else table.Hold(); }
        else
        {
            if (turns) table.Hover(new Target(enemy.View.gameObject) { Unit = enemy });
            table.Attack(enemy);
        }
        table.Seconds(turns ? 7 : 5.6);
        Tell(kind + ", riding " + table.Riding + ", paid rider " + Table.Walked(table.Rider) + "/" + Table.Standard(table.Rider) + " animal " + Table.Walked(table.Mount) + "/" + Table.Standard(table.Mount) + (what.StartsWith("get") ? "" : ", came " + table.Came(table.Walker).ToString("0.0")));
        table.Check(table.Riding == (what != "get off"), "riding: " + table.Riding);
        if (what.StartsWith("get")) return;
        int rider = rolls.All.Count(one => one == "Rider>Enemy"), animal = rolls.All.Count(one => one == "Mount>Enemy"); var strikes = what == "charge" || what.Contains("attack");
        // In turns the animal, selected alone, acts for itself. In real time the mouse selects its rider for it; a pad does not, and the player is told.
        var forItself = what == "the animal attacks" && turns; var refused = what == "the animal attacks" && !turns && pad;
        table.Check(rolls.All.Count == rider + animal && rider == (strikes && !forItself && !refused ? 1 : 0) && animal == (strikes && !refused ? 1 : 0), "blows: " + string.Join(" ", rolls.All.ToArray()));
        table.Check(refused ? table.Warnings.Single().StartsWith("Select the rider to attack") : table.Warnings.Count == 0, "told: " + string.Join("|", table.Warnings.ToArray()));
        var came = table.Came(table.Walker);
        table.Check(what == "charge" ? came > 11 : what == "attack from afar" ? came > 4 && came < 5 : what == "walk" ? Math.Abs(came - 4) < 0.4 : what == "Stop" || what == "Hold" ? came > 3 && came < 6 : came < 0.1, "came " + came);
        if (turns) table.Check(Table.Standard(table.Rider) == (rider > 0 ? 6 : 0) && Table.Standard(table.Mount) == (animal > 0 ? 6 : 0) && (Table.Walked(table.Mount) > 0) == (came > 0.1), "paid");
    }

    private static Kingmaker.UI._ConsoleUI.GroupManager.GroupManagerCharacterVm InTheWindow(UnitEntityData unit) =>
        ((Kingmaker.UI._ConsoleUI.GroupManager.GroupManagerCharacterVm)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.UI._ConsoleUI.GroupManager.GroupManagerCharacterVm)))
            .Set("Unit", unit).Set("IsAiEnabled", new UniRx.ReactiveProperty<bool>());

    // The switch of the action bar, for whoever is selected; and a pad's window of the party, where everybody has their own.
    private static void Switch(UnitEntityData unit, bool pad)
    {
        if (!pad)
        {
            table.Select(unit); table.Frames(1);
            Table.Input(() => ((Kingmaker.UI.ActionBar.AiSwitchButton)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.UI.ActionBar.AiSwitchButton))).OnClick());
        }
        else Table.Input(() => InTheWindow(unit).SwitchAi());
        table.Frames(2);
    }

    [Scenario("The AI switch of a pair and of another companion: who attacks without an order",
        "untouched, real time", "the rider's off, real time", "the animal's, real time", "the animal's twice, real time", "the companion's off, real time", "the rider's off with a pad, real time", "the animal's with a pad, real time", "the animal's twice with a pad, real time",
        "untouched, turns", "the animal's, turns", "the animal's with a pad, turns", "everybody's off and on with a pad, turns", "everybody's off and on with a pad, real time")]
    static void LeftToThemselves(string kind)
    {
        var turns = kind.EndsWith("turns"); var pad = kind.Contains("pad");
        Unaware(true, 60);
        var friend = table.Companion("Companion", -3, 3);
        friend.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
        friend.Body.PrimaryHand.InsertItem(new Kingmaker.Items.ItemEntityWeapon(table.Rider.Body.PrimaryHand.Weapon.Blueprint));
        BlueprintRoot.Instance.CompanionsAI = true;
        foreach (var unit in new[] { table.Rider, table.Mount, friend }) { Restart.Knows(unit, enemy); Think(unit); }
        if (turns) table.Fight(table.Rider, table.Mount, friend, enemy); else table.FightInRealTime(table.Rider, table.Mount, friend, enemy);
        table.Moves(enemy, table.Walker.Position.x + 1.4f, 0); table.Moves(friend, table.Walker.Position.x + 1.4f, 1.4f); table.Frames(2);
        var mode = table.World.Get("mode"); mode.Set("m_Controllers", ((Kingmaker.Controllers.IController[])mode.Get("m_Controllers")).Concat(new Kingmaker.Controllers.IController[] { new Kingmaker.Controllers.Brain.AiBrainController() }).ToArray());
        // Nobody sleeps here, so nobody is woken either.
        Game.Instance.AwakeUnitGroups.Add(table.Rider.Group);
        if (pad) table.TakePad();
        var on = kind.StartsWith("the rider") ? table.Rider : kind.StartsWith("the animal") ? table.Mount : kind.StartsWith("the companion") ? friend : null;
        if (on != null) Switch(on, pad);
        if (kind.Contains("twice")) Switch(on, pad);
        // The party window's one switch for all is this, one after the other.
        if (kind.StartsWith("everybody")) foreach (var set in new[] { false, true }) { foreach (var unit in new[] { table.Rider, table.Mount, friend }) { var one = unit; Table.Input(() => InTheWindow(one).SetAi(set)); } table.Frames(3); }
        bool riderOn = turns ? on == table.Mount || kind.StartsWith("everybody") : on == null || on == friend || kind.Contains("twice");
        Action<string> look = when => table.Check(table.Riding && table.Rider.IsAIEnabled == riderOn && !table.Mount.IsAIEnabled && friend.IsAIEnabled == (on != friend),
            when + ": riding " + table.Riding + ", AI of the rider " + table.Rider.IsAIEnabled + ", of the animal " + table.Mount.IsAIEnabled + ", of the companion " + friend.IsAIEnabled);
        look("switched"); var blows = rolls.All.Count;
        Tell("switched: rider " + table.Rider.IsAIEnabled + " animal " + table.Mount.IsAIEnabled + " companion " + friend.IsAIEnabled);
        if (!turns) foreach (var unit in new[] { table.Rider, table.Mount, friend, enemy }) unit.CombatState.Cooldown.Initiative = 0;
        table.Seconds(7);
        Tell(kind + ": riding " + table.Riding + ", rider " + table.Rider.IsAIEnabled + " animal " + table.Mount.IsAIEnabled + " companion " + friend.IsAIEnabled);
        look("later");
        var later = rolls.All.Skip(blows).ToArray();
        Func<string, int> of = who => later.Count(one => one == who + ">Enemy");
        // An attack that was already decided on is still made.
        table.Check(!turns && riderOn ? of("Rider") >= 1 && of("Mount") >= 1 : of("Rider") + of("Mount") == 0, "the pair attacks on its own: " + !turns + riderOn);
        table.Check(turns ? of("Companion") == 0 : on == friend ? of("Companion") <= 1 : of("Companion") >= 2, "the companion attacks on their own: " + of("Companion"));
    }

    // The game's own decision of a companion that is left to itself: attack whoever is an enemy.
    private static void Think(UnitEntityData unit)
    {
        var kind = typeof(Kingmaker.Controllers.Brain.Blueprints.BlueprintAiAction);
        var attack = (Kingmaker.Controllers.Brain.Blueprints.BlueprintAiAction)ScriptableObject.CreateInstance(kind.Assembly.GetType(kind.Namespace + ".BlueprintAiAttack", true));
        attack.name = "attack"; attack.Set("m_AssetGuid", "attack-of-" + unit.UniqueId);
        attack.ActorConsiderations = attack.TargetConsiderations = new Kingmaker.Controllers.Brain.Blueprints.Considerations.Consideration[0];
        unit.Brain.AvailableActions.Clear(); unit.Brain.AvailableActions.Add(new Kingmaker.UnitLogic.AiAction(attack));
    }
}
