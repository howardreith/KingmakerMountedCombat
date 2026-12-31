using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Combat;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using UnityEngine;

// A Mounted Charge from its order to its strikes, and who threatens whom where the pair stands then.
static class Charges
{
    // The game's own Charge effect as it ships: -2 AC, no stealth, +2 on attacks that are not of opportunity, for one round.
    private const string ChargeBuff = "f36da144a379d534cad8e21667079066";

    private static T Part<T>(Action<T> fill) where T : BlueprintComponent { var part = ScriptableObject.CreateInstance<T>(); fill(part); return part; }

    internal static void Ship(GameWorld world)
    {
        BlueprintRoot.Instance.SystemMechanics.ChargeBuff = world.Shipped<BlueprintBuff>(ChargeBuff, "ChargeBuff", made => made.ComponentsArray = new BlueprintComponent[]
        {
            Part<AddStatBonus>(part => { part.Stat = StatType.AC; part.Value = -2; }),
            Part<AddCondition>(part => part.Condition = UnitCondition.StealthForbidden),
            Part<AttackOfOpportunityAttackBonus>(part => { part.NotAttackOfOpportunity = true; part.AttackBonus = 1; part.Value = new ContextValue { ValueType = ContextValueType.Simple, Value = 2 }; })
        });
    }

    // One strike and what the game itself says at that moment.
    internal sealed class Strike
    {
        public UnitEntityData By, On;
        public bool Charge, Reaction, Threatens;
        // From this body to the target, and how far this body reaches with the weapon that threatens.
        public float Distance, Own;
        public Vector3 From;
        public override string ToString() => By.UniqueId + (Charge ? " charges " : Reaction ? " reacts to " : " strikes ") + On.UniqueId + " from " + Distance.ToString("0.000") + " of " + Own.ToString("0.000") + ", threatens " + Threatens;
    }
    internal sealed class Strikes : IGlobalSubscriber, IGlobalRulebookHandler<RuleAttackWithWeapon>
    {
        public readonly List<Strike> All = new List<Strike>();
        public void OnEventAboutToTrigger(RuleAttackWithWeapon rule)
        {
            var by = rule.Initiator; var on = rule.Target;
            All.Add(new Strike { By = by, On = on, Charge = rule.IsCharge, Reaction = rule.IsAttackOfOpportunity, Threatens = by.IsEngage(on), Distance = by.DistanceTo(on), Own = Own(by, on), From = by.Position });
            Runner.Trace("STRIKE " + All.Last());
        }
        public void OnEventDidTrigger(RuleAttackWithWeapon rule) { }
        public Strike[] Of(UnitEntityData by) => All.Where(one => one.By == by).ToArray();
    }
    // The game's own measure of a threat: both bodies and the weapon.
    internal static float Own(UnitEntityData by, UnitEntityData on) => by.View.Corpulence + on.View.Corpulence + by.GetThreatHand().Weapon.AttackRange.Meters;

    // The bodies as the game's own runs recorded them.
    private static readonly Dictionary<string, float> Bodies = new Dictionary<string, float> { { "Horse", 0.9f }, { "Smilodon", 1.0606f }, { "Wolf", 1.0606f }, { "Bear", 1.0606f } };
    private const float Allowance = 0.05f;

    private static Table table;
    private static UnitEntityData enemy;
    private static Strikes strikes;
    private static bool Unseen() => false;

    // A running fight of the pair, or of the rider alone on foot, with one enemy this far from the animal (or the walker).
    private static void Begin(string animal, bool turns, float gap, bool spear = false)
    {
        Restart.Install();
        // Weapons are held without being shown.
        Harmony12.HarmonyInstance.Create("kmc.tests.charges").Patch(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment).GetMethod("HideOffWeapon"),
            new Harmony12.HarmonyMethod(typeof(Charges).GetMethod(nameof(Unseen), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
        var mounted = animal != null;
        table = new Table(false, animal ?? "Horse", world => { Stock.Register(world); Ship(world); });
        Kingmaker.Game.Instance.TurnBasedCombatController.Set("m_Enabled", turns);
        // In the game's order: effects run out after everybody has acted, and an ability is delivered at the end.
        var mode = table.World.Get("mode");
        mode.Set("m_Controllers", ((Kingmaker.Controllers.IController[])mode.Get("m_Controllers")).Concat(new Kingmaker.Controllers.IController[] { new Kingmaker.Controllers.Units.UnitBuffsController(), Kingmaker.Game.Instance.AbilityExecutor }).ToArray());
        if (mounted)
        {
            // The others as young companions: Medium, with a Small rider.
            if (animal != "Horse")
            {
                table.Mount.View.transform.localScale = Vector3.one * 1.5152f;
                table.Rider.Descriptor.State.Size = Kingmaker.Enums.Size.Small;
                table.Mount.Descriptor.State.Size = Kingmaker.Enums.Size.Medium;
            }
            table.Mount.View.Set("m_Corpulence", Bodies[animal] / (float)table.Mount.View.Call("GetSizeScale"));
            table.GetOn();
            table.Check(Mathf.Abs(table.Mount.View.Corpulence - Bodies[animal]) < 0.001f && table.Rider.View.Corpulence == 0.5f, "both bodies have their true breadth");
        }
        table.Frames(5);
        enemy = table.World.Enemy("Enemy", (mounted ? table.Mount : table.Rider).Position.x + gap, 0);
        Restart.Rolls rolls; Restart.Meet(table, enemy, out rolls);
        table.World.Arm(enemy);
        var club = table.Rider.Body.PrimaryHand.Weapon.Blueprint;
        // The animal's one bite, as long as the rider's club.
        var limb = new Kingmaker.Items.Slots.WeaponSlot(table.Mount.Descriptor);
        table.Mount.Body.AdditionalLimbs.Clear();
        table.Mount.Body.AdditionalLimbs.Add(limb);
        limb.InsertItem(Like(club, "bite", type => type.Set("m_IsNatural", true)));
        if (spear)
        {
            table.Rider.Body.PrimaryHand.RemoveItem();
            table.Rider.Body.PrimaryHand.InsertItem(Like(club, "spear", type => type.Set("m_AttackRange", new Kingmaker.Utility.Feet(10))));
        }
        strikes = new Strikes(); EventBus.Subscribe(strikes);
        var fighters = mounted ? new[] { table.Rider, table.Mount, enemy } : new[] { table.Rider, enemy };
        if (turns) table.Fight(fighters);
        else
        {
            foreach (var unit in fighters) unit.JoinCombat();
            table.Frames(5);
            table.Until(() => fighters.All(unit => unit.CombatState.CanActInCombat), 12, "everybody may act");
        }
    }
    // The same weapon but for one thing of its kind.
    private static Kingmaker.Items.ItemEntityWeapon Like(Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon club, string name, Action<Kingmaker.Blueprints.Items.Weapons.BlueprintWeaponType> but)
    {
        var type = Copy(club.Type, table.World.Blueprint<Kingmaker.Blueprints.Items.Weapons.BlueprintWeaponType>(name + " type"));
        but(type);
        return new Kingmaker.Items.ItemEntityWeapon(Copy(club, table.World.Blueprint<Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon>(name)).Set("m_Type", type) as Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon);
    }
    private static T Copy<T>(T from, T to)
    {
        for (var type = typeof(T); type != typeof(BlueprintScriptableObject) && type != null; type = type.BaseType)
            foreach (var field in type.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly)) field.SetValue(to, field.GetValue(from));
        return to;
    }
    private static AbilityData Order => table.Rider.Descriptor.Abilities.Enumerable.Single(one => one.Blueprint.name == "KMC_MountedChargeAbility").Data;
    private static float PairReach => table.Mount.View.Corpulence + enemy.View.Corpulence + table.Rider.GetThreatHand().Weapon.AttackRange.Meters;
    private static void UntilStrike(UnitEntityData by, int number, string what) => table.Until(() => strikes.Of(by).Length >= number, 12, what);

    // The threat of everybody, as the game has it now: from each one's own place and body, and nothing else.
    private static void Native(string when)
    {
        foreach (var pair in new[] { new[] { table.Rider, enemy }, new[] { table.Mount, enemy }, new[] { enemy, table.Rider }, new[] { enemy, table.Mount } })
        {
            float distance = pair[0].DistanceTo(pair[1]), own = Own(pair[0], pair[1]);
            Runner.Trace(when + ": " + pair[0].UniqueId + " to " + pair[1].UniqueId + " " + distance.ToString("0.000") + " of " + own.ToString("0.000") + ", threatens " + pair[0].IsEngage(pair[1]));
            table.Check(pair[0].IsEngage(pair[1]) == distance < own, when + ": " + pair[0].UniqueId + " threatens " + pair[1].UniqueId + " exactly within reach of its own body");
        }
    }

    [Scenario("The seated rider strikes from the animal's body and threatens from their own: on the Horse both reach the enemy ahead, on a broad animal with its seat behind only the strike does",
        "Horse, attack, real time", "Horse, attack, turns", "Horse, charge, real time", "Horse, charge, turns",
        "Smilodon, attack, real time", "Smilodon, attack, turns", "Smilodon, charge, real time", "Smilodon, charge, turns",
        "Wolf, attack, turns", "Wolf, charge, real time", "on foot, attack, real time", "on foot, attack, turns")]
    private static void StrikeAndThreat(string kind)
    {
        var parts = kind.Split(new[] { ", " }, StringSplitOptions.None);
        var foot = parts[0] == "on foot"; var charge = parts[1] == "charge";
        Begin(foot ? null : parts[0], parts[2] == "turns", charge ? 8 : 5);
        if (charge) table.Cast(Order, enemy); else table.Attack(enemy);
        UntilStrike(table.Rider, 1, "the rider strikes");
        var strike = strikes.Of(table.Rider)[0];
        table.Check(strike.Charge == charge, "it is the strike that was ordered");
        if (foot)
        {
            table.Check(strike.Threatens && strike.Distance < strike.Own, "on foot whoever strikes also threatens");
            return;
        }
        table.Check(table.Mount.DistanceTo(enemy) <= PairReach + Allowance, "the animal's body is within the rider's weapon, and 5 cm");
        Native("at the strike");
        table.Check(strike.Threatens == (parts[0] == "Horse"), "the rider of this animal " + (parts[0] == "Horse" ? "threatens" : "does not threaten") + " the enemy just struck");
        table.Seconds(1);
        Native("a second later");
        // The next ordinary order from the same place.
        var place = table.Mount.Position;
        if (parts[2] == "turns") table.TurnOf(enemy);
        if (parts[2] == "turns") table.TurnOf(table.Rider);
        table.Attack(enemy);
        UntilStrike(table.Rider, 2, "the rider strikes again");
        var next = strikes.Of(table.Rider)[1];
        table.Check((table.Mount.Position - place).magnitude < 0.01f && !next.Charge, "an ordinary attack, without a step");
        table.Check(next.Threatens == strike.Threatens, "and the same threat as before");
        Native("at the next strike");
    }

    [Scenario("An order at the edge of the rider's weapon: up to 5 cm beyond it the rider strikes from where the pair stands, farther off the pair walks first; the animal strikes only within its own reach",
        "club, inside, real time", "club, inside, turns", "club, last 5 cm, real time", "club, last 5 cm, turns", "club, beyond, real time", "club, beyond, turns",
        "spear, inside, real time", "spear, inside, turns", "spear, last 5 cm, real time", "spear, last 5 cm, turns", "spear, beyond, real time", "spear, beyond, turns")]
    private static void Edge(string kind)
    {
        var parts = kind.Split(new[] { ", " }, StringSplitOptions.None);
        var turns = parts[2] == "turns";
        Begin("Smilodon", turns, 9, parts[0] == "spear");
        table.Moves(enemy, table.Mount.Position.x + PairReach + (parts[1] == "inside" ? -0.05f : parts[1] == "beyond" ? 0.3f : 0.04f), 0);
        table.Frames(3);
        var place = table.Mount.Position;
        Func<float> moved = () => (table.Mount.Position - place).magnitude;
        table.Attack(enemy);
        UntilStrike(table.Rider, 1, "the rider strikes");
        table.Check(parts[1] == "beyond" ? moved() > 0.2f : moved() < 0.001f, "the pair walked only for the target out of reach: " + moved());
        table.Check(table.Mount.DistanceTo(enemy) <= PairReach + Allowance, "and the strike is within the weapon and 5 cm");
        if (turns) table.Check(Mathf.Abs(Table.Walked(table.Mount) - table.CostOf(moved())) < 0.05f, "the walk is the animal's and is paid: " + Table.Walked(table.Mount) + " for " + moved());
        place = table.Mount.Position;
        var paid = Table.Walked(table.Mount);
        table.Seconds(3);
        var bites = strikes.Of(table.Mount);
        table.Check(bites.All(bite => bite.Threatens && bite.Distance < bite.Own), "the animal bites only within its own reach");
        if (turns)
        {
            // In turns the animal takes no step of its own for its bite.
            table.Check(moved() < 0.001f && Table.Walked(table.Mount) <= paid + 0.001f || bites.Length == 1, "no step after the rider's strike");
            table.Check(bites.Length == (table.Mount.IsEngage(enemy) ? 1 : 0), "one bite if it reaches the enemy, none if it does not: " + bites.Length);
            table.Check(Table.Standard(table.Mount) > 0 == bites.Length > 0, "and only the bite is paid");
        }
    }

    [Scenario("The two strikes of a charge: each within its own weapon and 5 cm; an animal that does not reach the enemy neither strikes nor steps nor pays",
        "club, well inside, real time", "club, well inside, turns", "club, last 5 cm, real time", "club, last 5 cm, turns", "spear, well inside, real time", "spear, well inside, turns")]
    private static void BothStrikes(string kind)
    {
        var parts = kind.Split(new[] { ", " }, StringSplitOptions.None);
        // The ride ends on the first frame within the weapon: 0.34 m a frame.
        Begin("Smilodon", parts[2] == "turns", parts[1] == "last 5 cm" ? 8.275f : 8, parts[0] == "spear");
        table.Cast(Order, enemy);
        UntilStrike(table.Rider, 1, "the rider strikes");
        var place = table.Mount.Position;
        float distance = table.Mount.DistanceTo(enemy), own = Own(table.Mount, enemy);
        table.Check(distance <= PairReach + Allowance && (parts[1] != "last 5 cm" || distance > PairReach), "the ride ended " + parts[1] + ": " + distance + " of " + PairReach);
        table.Seconds(3);
        var bites = strikes.Of(table.Mount);
        table.Check(strikes.Of(table.Rider).Length == 1 && bites.Length == (distance <= own + Allowance ? 1 : 0), "one strike of the rider, and one of the animal if it reaches the enemy: " + bites.Length);
        table.Check(bites.Length == (parts[0] == "spear" ? 0 : 1), "which it does beside a club and not beside a spear");
        table.Check((table.Mount.Position - place).magnitude < 0.001f, "and no step for it");
        table.Check(bites.Length > 0 || Table.Standard(table.Mount) == 0, "nor a price");
        Native("after the charge");
    }

    [Scenario("The enemy provokes right after the charge: whoever threatens it by the game's own rule reacts, once; the seated rider of a broad animal does not",
        "Horse, real time", "Horse, turns", "Smilodon, real time", "Smilodon, turns", "Smilodon at its last 5 cm, real time", "Smilodon at its last 5 cm, turns")]
    private static void Provoked(string kind)
    {
        var parts = kind.Split(new[] { ", " }, StringSplitOptions.None);
        var animal = parts[0].Split(' ')[0];
        Begin(animal, parts[1] == "turns", parts[0] == animal ? 8 : 8.275f);
        table.Cast(Order, enemy);
        UntilStrike(table.Rider, 1, "the rider strikes");
        var rider = table.Rider.IsEngage(enemy); var mount = table.Mount.IsEngage(enemy);
        table.Check(rider == (animal == "Horse") && mount == (parts[0] == animal), "the rider threatens: " + rider + ", the animal: " + mount);
        // Order of the Cockatrice, Demanding Challenge and Shroud ask the same question of the same body.
        var cockatrice = AppDomain.CurrentDomain.GetAssemblies().Select(one => one.GetType("KingmakerMountedCombat.Integration.CavalierCockatrice")).First(one => one != null);
        table.Check((bool)cockatrice.Call("Threatens", table.Rider, enemy) == rider, "a class feature reads the same threat");
        ((Kingmaker.GameModes.GameMode)table.World.Get("mode")).GetController<UnitCombatEngagementController>().ProvokeAttackOfOpportunity(enemy);
        table.Seconds(2);
        Func<UnitEntityData, int> reactions = unit => strikes.Of(unit).Count(one => one.Reaction);
        table.Check(reactions(table.Rider) == (rider ? 1 : 0) && reactions(table.Mount) == (mount ? 1 : 0), "reactions: rider " + reactions(table.Rider) + ", animal " + reactions(table.Mount));
        table.Check(strikes.All.Where(one => one.Reaction).All(one => one.Threatens), "each by somebody who threatens");
    }
}
