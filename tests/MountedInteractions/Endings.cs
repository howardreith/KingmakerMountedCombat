using System;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using UnityEngine;

// KI07B: what the player told the rider to use, and everything that can come between: the way, a charge, getting off, death, a fault.
static class Endings
{
    private static Table table;
    private static UnitEntityData enemy;
    private static Restart.Rolls rolls;
    private static AbilityData charge;

    private static T Part<T>(Action<T> fill = null) where T : BlueprintComponent { var part = ScriptableObject.CreateInstance<T>(); fill?.Invoke(part); return part; }
    private static bool Unseen() => false;
    // Weapons are held without being shown, and nobody's outline is coloured.
    private static void Bare()
    {
        Restart.Install();
        Harmony12.HarmonyInstance.Create("kmc.tests.endings").Patch(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment).GetMethod("HideOffWeapon"),
            new Harmony12.HarmonyMethod(typeof(Endings).GetMethod(nameof(Unseen), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
        Harmony12.HarmonyInstance.Create("kmc.tests.endings").Patch(typeof(Kingmaker.View.UnitEntityView).GetMethod("HandleUnitLifeStateChanged"),
            new Harmony12.HarmonyMethod(typeof(Endings).GetMethod(nameof(Unseen), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
    }
    private static void Tell(string what) => Runner.Measured(what + ": walker " + table.Walker.Position + ", rider paid " + Table.Standard(table.Rider) + "/" + Table.Walked(table.Rider) + ", mount " + Table.Standard(table.Mount) + "/" + Table.Walked(table.Mount) + ", blows " + (rolls == null ? "" : string.Join(" ", rolls.All.ToArray())) + ", " + table.State());

    // ---- KI07B1: the way in a turn, and who makes a check ----

    [Scenario("In a turn there is no way to the thing: the game takes no click, or the order ends without cost; once the way is free, the same turn's click is carried out and paid once, and the next turn is free",
        Table.Door, Table.Chest, Table.SkillCheck, "Door, found shut", "Chest, found shut", AlsoOnFoot = true)]
    static void WayOpensInTheTurn(string kind)
    {
        table = Table.For(ref kind);
        var found = kind.EndsWith("found shut"); kind = kind.Split(',')[0];
        enemy = table.World.Enemy("Enemy", 80, 0);
        table.Fight(table.Rider, table.Mount, enemy);
        var target = table.Place(kind, 7, 0);
        if (!found)
        {
            table.Wall(3.5f);
            table.Hover(target);
            table.Check(table.Turn.IgnoreClick(), "the game takes no click for it");
        }
        else
        {
            // The way was open when the game showed it, and is shut when the unit looks for it.
            table.Wall(3.5f, 1000);
            table.Click(target);
            table.Wall(3.5f);
            table.Seconds(5);
            table.NotUsed(target);
        }
        Tell("no way");
        table.Check(Table.Standard(table.Rider) == 0 && table.Idle, "no action is spent and nobody waits for anything");
        table.NoWall();
        table.Click(target);
        table.UntilUsed(target);
        table.UsedOnce(target);
        Tell("after it");
        table.Check(Table.Standard(table.Rider) == 6 && (target.Effects == null || target.Effects() == 1), "one action, one effect");
        // Nothing holds the pair: it can still walk.
        table.TurnOf(enemy); table.TurnOf(table.Rider);
        var from = table.Walker.Position;
        table.WalkByMap(from.x, from.z + 4); table.Seconds(3);
        // After a turn with a use the game itself leaves a walk of the next one at a five-foot step.
        table.Check((table.Walker.Position - from).magnitude > 2.2f && table.Uses(target) == 1, "the next turn is free");
    }

    [Scenario("In the rider's turn the rider makes the check, though a friend is better at it", "selected alone", "both selected", AlsoOnFoot = true)]
    static void OwnCheck(string who)
    {
        table = Table.For(ref who);
        var friend = table.Companion("Friend", 0, 6);
        friend.Stats.SkillAthletics.BaseValue = 15;
        enemy = table.World.Enemy("Enemy", 80, 0);
        table.Fight(table.Rider, table.Mount, friend, enemy);
        var target = table.Place(Table.SkillCheck, 6, 0);
        if (who.StartsWith("both")) table.Select(table.Rider, friend);
        table.Click(target);
        table.Seconds(6);
        Tell("checked");
        table.Check(table.Rolls.Count == 1 && table.Rolls[0] == "Rider:SkillAthletics" && table.Used.Count == 1, "rolls: " + string.Join(", ", table.Rolls.ToArray()));
        table.Check(Table.Standard(table.Rider) == 6 && Table.Standard(friend) == 0 && Table.Walked(friend) == 0, "only the rider pays");
    }

    // ---- KI07B2: a charge ----

    // A fight with one enemy this far away.
    private static void Charging(bool turns, float gap)
    {
        Bare();
        table = new Table(true, "Horse", world =>
        {
            Stock.Register(world);
            BlueprintRoot.Instance.SystemMechanics.ChargeBuff = world.Shipped<BlueprintBuff>("f36da144a379d534cad8e21667079066", "ChargeBuff", made => made.ComponentsArray = new BlueprintComponent[]
            {
                Part<Kingmaker.UnitLogic.FactLogic.AddStatBonus>(part => { part.Stat = StatType.AC; part.Value = -2; }),
                Part<Kingmaker.UnitLogic.FactLogic.AddCondition>(part => part.Condition = Kingmaker.UnitLogic.UnitCondition.StealthForbidden),
                Part<Kingmaker.Designers.Mechanics.Facts.AttackOfOpportunityAttackBonus>(part => { part.NotAttackOfOpportunity = true; part.AttackBonus = 1; part.Value = new Kingmaker.UnitLogic.Mechanics.ContextValue { ValueType = Kingmaker.UnitLogic.Mechanics.ContextValueType.Simple, Value = 2 }; })
            });
        });
        Game.Instance.TurnBasedCombatController.Set("m_Enabled", turns);
        Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = turns;
        var mode = table.World.Get("mode");
        mode.Set("m_Controllers", ((Kingmaker.Controllers.IController[])mode.Get("m_Controllers")).Concat(new Kingmaker.Controllers.IController[] { new Kingmaker.Controllers.Units.UnitBuffsController(), Game.Instance.AbilityExecutor }).ToArray());
        table.Frames(5);
        enemy = table.World.Enemy("Enemy", table.Mount.Position.x + gap, 0);
        Restart.Meet(table, enemy, out rolls);
        table.World.Arm(enemy);
        enemy.Descriptor.State.AddCondition(Kingmaker.UnitLogic.UnitCondition.DisableAttacksOfOpportunity, null);
        // The animal's one bite.
        var club = table.Rider.Body.PrimaryHand.Weapon.Blueprint;
        var type = UnityEngine.Object.Instantiate(club.Type); type.name = "bite"; type.Set("m_IsNatural", true);
        var bite = UnityEngine.Object.Instantiate(club); bite.name = "bite"; bite.Set("m_Type", type);
        var limb = new Kingmaker.Items.Slots.WeaponSlot(table.Mount.Descriptor);
        table.Mount.Body.AdditionalLimbs.Clear(); table.Mount.Body.AdditionalLimbs.Add(limb);
        limb.InsertItem(new Kingmaker.Items.ItemEntityWeapon(bite));
        var fighters = new[] { table.Rider, table.Mount, enemy };
        if (turns) table.Fight(fighters);
        else
        {
            foreach (var unit in fighters) unit.JoinCombat();
            table.Frames(5);
            table.Until(() => fighters.All(unit => unit.CombatState.CanActInCombat), 12, "everybody may act");
        }
        charge = table.Rider.Descriptor.Abilities.Enumerable.Single(one => one.Blueprint.name == "KMC_MountedChargeAbility").Data;
    }

    [Scenario("A charge ordered on the way to a thing takes its place: it is ridden and struck once, and the thing is never used", "Chest, real time", "Door, real time", "Chest, turns", "Door, turns")]
    static void ChargeInstead(string kind)
    {
        var turns = kind.EndsWith("turns");
        Charging(turns, 14);
        var target = table.Place(kind.Split(',')[0], table.Mount.Position.x + 1, turns ? 6 : 10);
        table.Click(target);
        table.Until(() => table.Mount.Position.z > (turns ? 1 : 1.5f), 3, "on the way");
        if (turns)
        {
            // The mount has spent of its movement: the charge is refused in words, and the older order is carried out.
            table.Check(!charge.IsAvailableForCast && charge.GetUnavailableReason() == "Charge needs a mount that has not moved this turn.", "the charge is not offered: " + charge.GetUnavailableReason());
            table.UntilUsed(target);
            table.Seconds(3);
            table.Check(table.Uses(target) == 1 && rolls.All.Count == 0 && Table.Standard(table.Rider) == 6, "the thing is used once and paid once");
            return;
        }
        table.Check(charge.IsAvailableForCast, "the charge is offered: " + charge.GetUnavailableReason());
        table.Cast(charge, enemy);
        table.Seconds(turns ? 5 : 8);
        Tell("charged");
        table.Check(rolls.Of(table.Rider, enemy) >= 1 && rolls.Of(table.Mount, enemy) >= 1, "both strike");
        table.NotUsed(target);
    }

    [Scenario("A thing clicked while a paid charge runs waits for its end; Stop or Hold then forgets it and leaves the charge alone",
        "nothing more, real time", "Stop, real time", "Hold, real time", "a walk, real time", "nothing more, turns", "Stop, turns", "Hold, turns")]
    static void UseDuringACharge(string kind)
    {
        var turns = kind.EndsWith("turns"); var what = kind.Split(',')[0];
        Charging(turns, 12);
        var target = table.Place(Table.Chest, table.Mount.Position.x + 5, 3.5f);
        var from = table.Mount.Position;
        table.Cast(charge, enemy);
        table.Until(() => table.Mount.Position.x > from.x + 1.5f, 3, "the charge is under way");
        table.Gives(table.Rider, new UnitInteractWithObject(target.Part) { CreatedByPlayer = true });
        table.Frames(3);
        if (what == "Stop") table.Stop(); else if (what == "Hold") table.Hold(); else if (what == "a walk") table.WalkByMap(from.x, -6);
        var paid = 0f;
        table.Until(() => { paid = Math.Max(paid, Table.Standard(table.Rider)); return rolls.All.Count >= 2; }, 8, "both strike");
        Tell("struck");
        table.Check(rolls.Of(table.Rider, enemy) == 1 && rolls.Of(table.Mount, enemy) == 1 && table.Uses(target) == 0, "the charge was ridden and struck once by each, the thing not used on the way");
        if (!turns) { table.World.Get("mode"); enemy.Descriptor.State.IsFinallyDead = true; }
        table.Seconds(8);
        Tell(kind);
        table.Check(table.Uses(target) == (what == "nothing more" && !turns ? 1 : 0), "the thing is used " + table.Uses(target) + " times");
    }

    // ---- KI07B3: the pair comes apart ----

    [Scenario("The rider gets off by their own ability, is knocked out by a wound, or is dead, on the way: the mount goes nowhere, nothing is used later, and the next order works",
        "Chest, gets off", "Door, gets off", "SkillCheck, gets off", "Trap, gets off", "Person, gets off", "Chest, turns, gets off",
        "Chest, is knocked out", "Door, is knocked out", "Person, is knocked out", "Trap, is knocked out", "Chest, turns, is knocked out", "Chest, is dead for good", "Chest, turns, is dead for good")]
    static void ComesApart(string kind)
    {
        var turns = kind.Contains("turns"); var off = kind.EndsWith("gets off");
        table = new Table(true, "Mammoth", world => Stock.Register(world));
        // Somebody else's order is nobody's business here.
        var friend = turns ? null : table.Companion("Friend", 0, -4);
        var theirs = turns ? null : table.Place(Table.Chest, 14, -5, "Theirs");
        if (turns) { enemy = table.World.Enemy("Enemy", 80, 0); table.Fight(table.Rider, table.Mount, enemy); }
        var mode = table.World.Get("mode");
        mode.Set("m_Controllers", ((Kingmaker.Controllers.IController[])mode.Get("m_Controllers")).Concat(new Kingmaker.Controllers.IController[] { new Kingmaker.Controllers.Units.UnitLifeController(), Game.Instance.AbilityExecutor }).ToArray());
        foreach (var one in new[] { table.Rider, table.Mount, friend }.Where(one => one != null)) one.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
        Bare();
        var target = table.Place(kind.Split(',')[0], turns ? 7 : 14, 0);
        if (!turns) { table.Select(friend); table.Click(theirs); table.Select(table.Rider); }
        table.Click(target);
        table.OnTheWay(target);
        // The life of a unit by the game's own controller; what a corpse looks like is not played.
        if (kind.EndsWith("out")) table.Rider.Damage = table.Rider.Stats.HitPoints.ModifiedValue + 2;
        else if (!off) table.Rider.Damage = 100000;
        else
        {
            var control = table.Rider.Descriptor.Abilities.Enumerable.Single(one => one.Blueprint.name == "KMC_DismountAbility").Data;
            table.Gives(table.Rider, new UnitUseAbility(control, table.Rider));
        }
        table.Seconds(1);
        Tell("a second later");
        var place = table.Mount.Position;
        table.Seconds(6);
        Tell(kind);
        table.NotUsed(target);
        table.Check(!table.Riding && table.Idle && (off || !table.Rider.Descriptor.State.IsConscious), "the pair is apart and nothing is left to do; the rider is " + table.Rider.Descriptor.State.LifeState);
        table.Check(theirs == null || table.Used.Count(use => use == "Friend:Theirs") == 1, "the friend's own order is carried out");
        table.Check((table.Mount.Position - place).magnitude < 0.3f, "the mount stands");
        if (!off || turns) return;
        // On their own feet the rider takes the next order at once.
        var next = table.Place(Table.Chest, table.Rider.Position.x - 3, table.Rider.Position.z, "Next");
        table.Select(table.Rider);
        table.Click(next);
        table.Until(() => table.Uses(next) == 1, 6, "the next order is carried out");
    }

    // The game's own tick throws for a thing that is no longer there and keeps the order, on foot as well. Until Stop or the next order, that is all that may be left.
    [Scenario("The thing is taken away while the rider is on the way to it: nothing is used, no action is paid, the mount is free, Stop ends what the game keeps, and the next order works",
        "Chest", "Door", "SkillCheck", "Trap", "Chest, turns", "Door, turns", "Chest on foot", "Trap on foot", "Chest, turns on foot")]
    static void TakenAway(string kind)
    {
        table = Table.For(ref kind);
        var turns = kind.EndsWith("turns");
        if (turns) { enemy = table.World.Enemy("Enemy", 80, 0); table.Fight(table.Rider, table.Mount, enemy); }
        var target = table.Place(kind.Split(',')[0], turns ? 7 : 14, 0);
        table.Click(target);
        table.OnTheWay(target);
        UnityEngine.Object.DestroyImmediate(target.Body);
        table.Seconds(turns ? 4 : 7);
        Tell(kind);
        table.NotUsed(target);
        table.Check(Table.Standard(table.Rider) == 0 && !Table.Orders(table.Mount).Any(), "no action is spent and the mount has nothing to do");
        table.Check(Table.Orders(table.Rider).All(order => order is UnitInteractWithObject) && Table.Orders(table.Rider).Count() <= 1, "at most the order itself is left");
        table.Select(table.Rider);
        table.Stop();
        table.Seconds(1);
        table.Check(table.Idle, "after Stop nobody waits for anything");
        table.Check(ErrorLog.Errors.All(line => !line.StartsWith("the mod: ") && line.Contains("Object reference not set")), "only the game has missed the thing, and nothing else went wrong");
        ErrorLog.Errors.Clear();
        if (!turns) { table.NextOrderWorks(); return; }
        var next = table.Place(Table.Chest, table.Walker.Position.x + 3, 0, "Next");
        table.Click(next);
        table.UntilUsed(next);
        table.UsedOnce(next);
        table.Check(Table.Standard(table.Rider) == 6, "the same turn's next order is paid once");
    }

    // ---- KI07B4: a use that throws ----

    [Scenario("A use in a fight without turns, with and without a fault: an ordered attack comes in the normal time; the party's own comes when the game lets go of the order", "a fault", "no fault", "a fault, by itself", "no fault, by itself", AlsoOnFoot = true)]
    static void Delay(string kind)
    {
        Restart.Install();
        table = Table.For(ref kind);
        var alone = kind.EndsWith("by itself"); var fault = kind.StartsWith("a fault");
        Game.Instance.TurnBasedCombatController.Set("m_Enabled", false);
        Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = false;
        enemy = table.World.Enemy("Enemy", table.Walker.Position.x, 2.2f);
        Restart.Meet(table, enemy, out rolls);
        table.World.Arm(enemy);
        enemy.Descriptor.State.AddCondition(Kingmaker.UnitLogic.UnitCondition.DisableAttacksOfOpportunity, null);
        var fighters = table.Riding ? new[] { table.Rider, table.Mount, enemy } : new[] { table.Rider, enemy };
        foreach (var unit in fighters) unit.JoinCombat();
        table.Until(() => fighters.All(unit => unit.CombatState.CanActInCombat), 12, "everybody may act");
        var target = table.Place(Table.Chest, table.Walker.Position.x + 1.5f, 0);
        if (alone)
        {
            // The game's own decision of a companion that is left to itself: attack whoever is an enemy.
            BlueprintRoot.Instance.CompanionsAI = true;
            var type = typeof(Kingmaker.Controllers.Brain.Blueprints.BlueprintAiAction);
            var attack = (Kingmaker.Controllers.Brain.Blueprints.BlueprintAiAction)ScriptableObject.CreateInstance(type.Assembly.GetType(type.Namespace + ".BlueprintAiAttack", true));
            attack.name = "attack"; attack.Set("m_AssetGuid", "attack-of-the-rider");
            attack.ActorConsiderations = attack.TargetConsiderations = new Kingmaker.Controllers.Brain.Blueprints.Considerations.Consideration[0];
            table.Rider.Brain.AvailableActions.Clear(); table.Rider.Brain.AvailableActions.Add(new Kingmaker.UnitLogic.AiAction(attack));
        }
        if (fault) table.FailsDuringUse(target, false);
        table.Click(target);
        table.Until(() => target.Effects() > 0 || ErrorLog.Errors.Count > 0, 6, "it is used");
        if (fault) { table.Frames(1); table.CheckFault(); }
        Tell("used");
        if (alone)
        {
            var mode = table.World.Get("mode");
            mode.Set("m_Controllers", ((Kingmaker.Controllers.IController[])mode.Get("m_Controllers")).Concat(new Kingmaker.Controllers.IController[] { new Kingmaker.Controllers.Brain.AiBrainController() }).ToArray());
            Game.Instance.AwakeUnitGroups.Add(table.Rider.Group);
        }
        else table.Attack(enemy);
        var frames = 0;
        table.Until(() => { frames++; return rolls.Of(table.Rider, enemy) > 0; }, 20, "the rider strikes");
        var after = frames * GameWorld.FrameSeconds;
        Tell("struck after " + after + " s");
        table.Check(fault ? alone ? after > 8 && after < 11 : after < 2 : after > 5 && after < 8, "the blow comes after " + after + " s");
    }

    [Scenario("After a use that throws a corpse is looted and a person spoken to, once each", Table.Corpse, Table.Person, AlsoOnFoot = true)]
    static void OthersAfterAFault(string kind)
    {
        table = Table.For(ref kind);
        var door = table.Place(Table.Door, 2.5f, 0);
        var next = table.Place(kind, -8, 0);
        table.FailsDuringUse(door, false);
        table.Click(door);
        table.Until(() => ErrorLog.Errors.Count > 0, 4, "the use throws");
        table.Seconds(0.5);
        table.CheckFault();
        table.Click(next);
        table.UntilUsed(next);
        table.Seconds(3.5);
        table.Check(table.Uses(next) == 1 && table.Idle, "it is used once and nothing is left to do");
    }
}
