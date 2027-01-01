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
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using UnityEngine;

// A Mounted Charge from its order to its strikes, and who threatens whom where the pair stands then.
static partial class Charges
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

    // One attack for which the game threw its die, and what the game itself says at that moment.
    internal sealed class Strike
    {
        public UnitEntityData By, On;
        public RuleAttackWithWeapon Rule;
        // The command that carries this very attack, and the player's order it came from.
        public UnitCommand Command;
        public Given From;
        public int Die;
        public bool Charge, Reaction, Hit;
        // Just before the die is thrown, and when the attack is over.
        public Spot Impact, Done;
        public bool Threatens => By == table.Mount ? Impact.MountThreatens : Impact.RiderThreatens;
        public override string ToString() => By.UniqueId + (Charge ? " charges " : Reaction ? " reacts to " : " strikes ") + On.UniqueId + " by " + (Command == null ? "no command" : Command.GetType().Name) + " of order " + (From == null ? "none" : From.Number.ToString()) + ", die " + Die + (Hit ? ", hit" : ", miss");
    }
    internal sealed class Strikes : IGlobalSubscriber, IGlobalRulebookHandler<RuleAttackWithWeapon>
    {
        public readonly List<Strike> All = new List<Strike>();
        private readonly Dictionary<RuleAttackWithWeapon, Strike> begun = new Dictionary<RuleAttackWithWeapon, Strike>();
        // An attack that only begins is no strike.
        public void OnEventAboutToTrigger(RuleAttackWithWeapon rule)
        {
            Notice();
            var carrier = Carrier(rule); Given order = null;
            if (carrier != null) seen.TryGetValue(carrier, out order);
            begun[rule] = new Strike { By = rule.Initiator, On = rule.Target, Rule = rule, Command = carrier, From = order, Charge = rule.IsCharge, Reaction = rule.IsAttackOfOpportunity, Impact = Look() };
        }
        public void OnEventDidTrigger(RuleAttackWithWeapon rule)
        {
            Strike strike;
            if (!begun.TryGetValue(rule, out strike) || rule.AttackRoll == null || (int)rule.AttackRoll.Roll < 1) return;
            begun.Remove(rule);
            strike.Die = (int)rule.AttackRoll.Roll; strike.Hit = rule.AttackRoll.IsHit; strike.Done = Look();
            All.Add(strike);
            Runner.Trace("STRIKE " + strike + "; " + strike.Impact);
        }
        public Strike[] Of(UnitEntityData by) => All.Where(one => one.By == by).ToArray();
    }
    // The game's own measure of a threat: both bodies and the weapon.
    internal static float Own(UnitEntityData by, UnitEntityData on) => by.View.Corpulence + on.View.Corpulence + (by.GetThreatHand()?.Weapon.AttackRange.Meters ?? 0);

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
        foreach (var looks in new object[] { enemy.Body.PrimaryHand.Weapon.Blueprint.Get("m_VisualParameters"), enemy.Body.PrimaryHand.Weapon.Blueprint.Type.VisualParameters }) looks.Set("m_Projectiles", new Kingmaker.Blueprints.BlueprintProjectile[0]);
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
        EventBus.Subscribe(new Thrown());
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
}
