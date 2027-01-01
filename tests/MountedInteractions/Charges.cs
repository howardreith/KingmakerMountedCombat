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
    private static readonly Dictionary<string, float> Bodies = new Dictionary<string, float> { { "Horse", 0.9f }, { "Smilodon", 1.0606f }, { "Wolf", 1.0606f }, { "Bear", 1.0606f }, { "Elk", 1.0606f } };
    private const float Allowance = 0.05f;

    private static Table table;
    private static UnitEntityData enemy;
    private static Strikes strikes;
    private static bool Unseen() => false;

    // A running fight of the pair, or of the rider alone on foot, with one enemy this far from the animal (or the walker).
    private static void Begin(string animal, bool turns, float gap, bool spear = false, bool fight = true)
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
        if (!fight) return;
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

    // What the game itself worked out for each strike: attack bonus, defense met, dice and fixed damage.
    private sealed class Sum
    {
        public UnitEntityData By, On; public bool Charge, Reaction; public int Attack, Flank, Defense, Dice, Damage; public string[] Named;
        public override string ToString() => By.UniqueId + (Charge ? " charges " : Reaction ? " reacts to " : " strikes ") + On.UniqueId + ": +" + Attack + " against " + Defense + ", " + Dice + " dice +" + Damage + " (" + string.Join(", ", Named) + ")";
    }
    private sealed class Sums : IGlobalSubscriber, IGlobalRulebookHandler<RuleAttackWithWeapon>, IGlobalRulebookHandler<RuleCalculateAttackBonus>
    {
        // The combat log lists these: the roll's own bonuses, and the modifiers the attacker has while it is worked out.
        private string[] named = new string[0];
        public void OnEventAboutToTrigger(RuleCalculateAttackBonus rule) { }
        public void OnEventDidTrigger(RuleCalculateAttackBonus rule) => named = (rule.BonusSources == null ? new string[0] : rule.BonusSources.Select(one => one.Source?.Blueprint?.name + " " + one.Bonus))
            .Concat(rule.Initiator.Stats.AdditionalAttackBonus.Modifiers.Select(one => one.Source?.Blueprint?.name + " " + one.ModValue)).ToArray();
        public readonly List<Sum> All = new List<Sum>();
        public void OnEventAboutToTrigger(RuleAttackWithWeapon rule) { }
        public void OnEventDidTrigger(RuleAttackWithWeapon rule)
        {
            var damage = rule.WeaponStats.DamageDescription[0];
            All.Add(new Sum { By = rule.Initiator, On = rule.Target, Charge = rule.IsCharge, Reaction = rule.IsAttackOfOpportunity, Attack = rule.AttackRoll.AttackBonus, Flank = rule.AttackRoll.AttackBonusRule.FlankingBonus, Defense = rule.AttackRoll.TargetAC,
                Dice = damage.Dice.Rolls, Damage = damage.Bonus, Named = named });
            Runner.Measured(All.Last().ToString());
        }
        public Sum[] Of(UnitEntityData by) => All.Where(one => one.By == by).ToArray();
    }
    private static bool Lasts => table.Rider.Buffs.Enumerable.Any(buff => buff.Blueprint == TheEffect);
    // One round: in turns the game ends an effect at the start of its owner's next turn.
    private static void RunsOut(bool turns)
    {
        if (turns) { table.TurnOf(enemy); table.Check(Lasts, "the effect lasts through the enemy's turn"); table.TurnOf(table.Rider); table.Frames(2); }
        table.Until(() => !Lasts, 12, "the charge's effect runs out");
    }
    private static BlueprintBuff TheEffect => BlueprintRoot.Instance.SystemMechanics.ChargeBuff;

    // The only creature the game gives it to is the grown Elk: two more dice and one and a half times its Strength more, at the first blow of its charge.
    private const string PowerfulCharge = "70206f918cecc9440925dad944760928";
    private static Kingmaker.Blueprints.Classes.BlueprintFeature Powerful(string id) => table.World.Blueprint<Kingmaker.Blueprints.Classes.BlueprintFeature>(id, made =>
    {
        made.Groups = new Kingmaker.Blueprints.Classes.FeatureGroup[0]; made.Ranks = 1;
        made.ComponentsArray = new BlueprintComponent[] { Part<Kingmaker.Designers.Mechanics.Buffs.PowerfulCharge>(part => part.AdditionalDiceRolls = 2) };
    });

    [Scenario("Powerful Charge is the striker's own: the Elk that has it uses it once in its charge under a rider, as in its own; nobody gets it from somebody else",
        "Elk, real time", "Elk, turns", "Elk, grown to Large, turns", "Elk without it, turns", "only the rider has it, real time", "only the rider has it, turns")]
    private static void OwnPowerfulCharge(string kind)
    {
        var turns = kind.EndsWith("turns");
        Begin("Elk", turns, 8);
        table.Mount.Stats.Strength.BaseValue = 18; table.Rider.Stats.Strength.BaseValue = 14;
        if (kind.Contains("Large")) table.Mount.Descriptor.State.Size = Kingmaker.Enums.Size.Large;
        var feature = Powerful(PowerfulCharge);
        var has = kind.StartsWith("Elk, ") ? table.Mount : kind.StartsWith("only") ? table.Rider : null;
        has?.Descriptor.Progression.Features.AddFeature(feature);
        var sums = new Sums(); EventBus.Subscribe(sums);
        table.Cast(Order, enemy);
        table.Until(() => sums.Of(table.Rider).Length > 0 && sums.Of(table.Mount).Length > 0, 12, "both strike");
        var rider = sums.Of(table.Rider)[0]; var animal = sums.Of(table.Mount)[0];
        table.Check(rider.Charge && animal.Charge, "both strikes are the charge's");
        // The next round: ordinary attacks, without the charge's effect.
        RunsOut(turns);
        table.Attack(enemy);
        table.Until(() => sums.Of(table.Rider).Length > 1 && sums.Of(table.Mount).Length > 1, 14, "both strike again");
        var plain = sums.Of(table.Mount)[1]; var riderPlain = sums.Of(table.Rider)[1];
        table.Check(!plain.Charge && !riderPlain.Charge, "ordinary attacks");
        // What the game gives the animal in a charge of its own: it then holds the charge's effect itself.
        table.Mount.Buffs.AddBuff(TheEffect, table.Mount, TimeSpan.FromSeconds(6));
        var command = new RuleAttackWithWeapon(table.Mount, enemy, table.Mount.Body.AdditionalLimbs[0].Weapon, 0) { IsFirstAttack = true, IsCharge = true };
        Kingmaker.RuleSystem.Rulebook.Trigger(command);
        var own = sums.All.Last();
        table.Check(animal.Dice == own.Dice && animal.Damage == own.Damage, "the animal's strike under a rider is worth what it is in its own charge: " + animal + "; own: " + own);
        // A Large weapon's dice are scaled by the game's table once more, after the feature: there only the comparison above holds exactly.
        table.Check(kind.Contains("Large") ? animal.Dice > plain.Dice && animal.Damage == plain.Damage + 6 : has == table.Mount ? animal.Dice == plain.Dice + 2 && animal.Damage == plain.Damage + 6 : animal.Dice == plain.Dice && animal.Damage == plain.Damage, "the feature counts for its owner only: " + animal + "; ordinary: " + plain);
        table.Check(has == table.Rider ? rider.Dice == riderPlain.Dice + 2 : rider.Dice == riderPlain.Dice, "and the rider's strike is the rider's: " + rider + "; ordinary: " + riderPlain);
        table.Check(animal.Attack == own.Attack, "and the bonus to hit is given once: " + animal.Attack + ", own: " + own.Attack);
    }

    [Scenario("The charge's +2 to hit and -2 to Armor Class, as the game works them out for rider and animal: each once, with the name of the effect, and gone when the effect is",
        "Horse, real time", "Horse, turns", "Smilodon, real time", "Smilodon, turns")]
    private static void Numbers(string kind)
    {
        var parts = kind.Split(new[] { ", " }, StringSplitOptions.None); var turns = parts[1] == "turns";
        Begin(parts[0], turns, 8);
        Func<UnitEntityData, int> met = unit => Kingmaker.RuleSystem.Rulebook.Trigger(new RuleCalculateAC(enemy, unit, Kingmaker.RuleSystem.AttackType.Melee)).TargetAC;
        Func<UnitEntityData, int> sheet = unit => unit.Stats.AC.ModifiedValue;
        Func<UnitEntityData, int> maneuver = unit => Kingmaker.RuleSystem.Rulebook.Trigger(new RuleCalculateBaseCMD(unit)).Result;
        int rider = met(table.Rider), mount = met(table.Mount), riderSheet = sheet(table.Rider), mountSheet = sheet(table.Mount), mountManeuver = maneuver(table.Mount);
        var sums = new Sums(); EventBus.Subscribe(sums);
        table.Cast(Order, enemy);
        table.Until(() => sums.Of(table.Rider).Length > 0 && sums.Of(table.Mount).Length > 0, 12, "both strike");
        table.Check(met(table.Rider) == rider - 2 && met(table.Mount) == mount - 2, "both are hit more easily by 2: rider " + rider + " to " + met(table.Rider) + ", animal " + mount + " to " + met(table.Mount));
        table.Check(sheet(table.Rider) == riderSheet - 2 && sheet(table.Mount) == mountSheet, "the rider's sheet shows it, the animal's does not");
        table.Check(maneuver(table.Mount) == mountManeuver - 2, "and the animal's maneuver defense: " + mountManeuver + " to " + maneuver(table.Mount));
        table.Check(!table.Mount.Buffs.Enumerable.Any(buff => buff.Blueprint == TheEffect), "nothing is put on the animal");
        RunsOut(turns);
        table.Check(met(table.Rider) == rider && met(table.Mount) == mount && sheet(table.Rider) == riderSheet && maneuver(table.Mount) == mountManeuver, "and both are as before");
        table.Attack(enemy);
        table.Until(() => sums.Of(table.Rider).Length > 1 && sums.Of(table.Mount).Length > 1, 14, "both strike again");
        foreach (var unit in new[] { table.Rider, table.Mount })
        {
            var charge = sums.Of(unit)[0]; var plain = sums.Of(unit)[1];
            // Flanking is the game's, by who aims at the enemy at that moment.
            table.Check(charge.Attack - charge.Flank == plain.Attack - plain.Flank + 2, unit.UniqueId + " hits better by 2 in the charge alone: " + charge + "; ordinary: " + plain);
            table.Check(charge.Named.Count(one => one == "ChargeBuff 2") == 1 && !plain.Named.Any(one => one.StartsWith("ChargeBuff")), "named once in the log's own list: " + string.Join(", ", charge.Named));
        }
    }

    private static int Met(UnitEntityData unit) => Kingmaker.RuleSystem.Rulebook.Trigger(new RuleCalculateAC(enemy, unit, Kingmaker.RuleSystem.AttackType.Melee)).TargetAC;
    private static double Left => (table.Rider.Buffs.Enumerable.Single(buff => buff.Blueprint == TheEffect).EndTime - Kingmaker.Game.Instance.TimeController.GameTime).TotalSeconds;

    [Scenario("The charge's -2 lasts one round for rider and animal and ends for both at once: ridden on, dismounted, or taken away early, once or again",
        "ridden, real time", "ridden, turns", "dismounted, real time", "taken away, real time", "taken away, turns", "taken away twice, real time", "mod switched off, real time")]
    private static void Term(string kind)
    {
        var parts = kind.Split(new[] { ", " }, StringSplitOptions.None); var turns = parts[1] == "turns";
        Begin("Smilodon", turns, 8);
        int rider = Met(table.Rider), mount = Met(table.Mount);
        table.Cast(Order, enemy);
        table.Until(() => Lasts, 12, "the effect begins");
        var began = Kingmaker.Game.Instance.TimeController.GameTime;
        table.Check(Left > 5.5 && Left < 6.1, "for one round: " + Left);
        table.Until(() => strikes.Of(table.Rider).Length > 0 && strikes.Of(table.Mount).Length > 0, 12, "both strike");
        table.Seconds(1);
        var ends = began + TimeSpan.FromSeconds(6);
        Func<bool> both = () => Met(table.Rider) == rider - 2 && Met(table.Mount) == mount - 2, none = () => Met(table.Rider) == rider && Met(table.Mount) == mount;
        table.Check(both(), "both have it after the charge");
        var effect = table.Rider.Buffs.Enumerable.Single(buff => buff.Blueprint == TheEffect);
        if (parts[0].StartsWith("taken"))
        {
            effect.Remove();
            table.Check(none(), "both are free of it at once");
            if (parts[0].EndsWith("twice")) { effect.Remove(); table.Rider.Buffs.RemoveFact(effect); }
            table.Check(none(), "and stay so");
            if (turns) { table.TurnOf(enemy); table.TurnOf(table.Rider); } else table.Seconds(7);
            table.Check(none(), "nothing comes back or is taken off twice: " + Met(table.Rider) + " of " + rider + ", " + Met(table.Mount) + " of " + mount);
            return;
        }
        if (parts[0] == "dismounted") { table.GetOff(); table.Check(both(), "both keep it on foot"); }
        if (parts[0] == "mod switched off")
        {
            table.SwitchOff();
            table.Check(Met(table.Rider) == rider - 2 && Met(table.Mount) == mount, "the rider's is the game's own effect and stays, the animal's was the mod's and ends");
            table.Until(() => !Lasts, 12, "it runs out");
            table.Check(none(), "for the rider too");
            return;
        }
        if (turns) { table.TurnOf(enemy); table.Check(both(), "through the enemy's turn"); table.TurnOf(table.Rider); table.Frames(2); }
        else
        {
            while (Lasts && Kingmaker.Game.Instance.TimeController.GameTime < ends + TimeSpan.FromSeconds(2)) { table.Check(both(), "both or neither"); table.Frames(1); }
            var over = (Kingmaker.Game.Instance.TimeController.GameTime - began).TotalSeconds;
            table.Check(Math.Abs(over - 6) < 0.15, "it lasted one round: " + over);
        }
        table.Check(!Lasts && none(), "and ends for both together");
    }

    private static string[] Log(string part) => Restart.Lines(part).ToArray();

    [Scenario("An animal that still recovers when its rider strikes: it strikes once when it is ready, up to 6.5 s later, and pays once; later than that the attack is lost and nothing is paid. Reactions meanwhile happen too, once each, and cost it nothing",
        "ready after 2 s", "ready after 6.2 s", "ready after 6.9 s", "the rider reacts", "the rider reacts twice", "the animal reacts", "the animal reacts twice", "the enemy dies first, nobody else near", "never ready, Stop")]
    private static void LateStrike(string kind)
    {
        Begin("Horse", false, 8);
        var state = table.Mount.CombatState;
        state.Cooldown.StandardAction = 30;
        table.Cast(Order, enemy);
        UntilStrike(table.Rider, 1, "the rider strikes");
        table.Check(strikes.Of(table.Mount).Length == 0, "the animal does not strike beside the rider");
        var engage = ((Kingmaker.GameModes.GameMode)table.World.Get("mode")).GetController<UnitCombatEngagementController>();
        float ready = kind.StartsWith("ready after") ? float.Parse(kind.Split(' ')[2], System.Globalization.CultureInfo.InvariantCulture) : kind.StartsWith("never") ? 30 : 2;
        state.Cooldown.StandardAction = ready;
        var from = Kingmaker.Game.Instance.TimeController.GameTime;
        table.Rider.CombatState.AttackOfOpportunityCount = 3;
        if (kind.Contains("rider reacts")) for (var i = 0; i < (kind.EndsWith("twice") ? 2 : 1); i++) table.Rider.Commands.AddToQueue(new Kingmaker.UnitLogic.Commands.UnitAttackOfOpportunity(enemy));
        state.AttackOfOpportunityCount = 3;
        if (kind.StartsWith("the animal")) for (var i = 0; i < (kind.EndsWith("twice") ? 2 : 1); i++) table.Mount.Commands.AddToQueue(new Kingmaker.UnitLogic.Commands.UnitAttackOfOpportunity(enemy));
        if (kind.Contains("dies")) enemy.Descriptor.State.Set("LifeState", UnitLifeState.Dead).Set("IsFinallyDead", true);
        if (kind.EndsWith("Stop")) { table.Seconds(1); table.Stop(); state.Cooldown.StandardAction = 0.5f; }
        Func<Strike[]> own = () => strikes.Of(table.Mount).Where(one => !one.Reaction).ToArray();
        double after = 0;
        table.Watch = () => { if (after == 0 && own().Length > 0) after = (Kingmaker.Game.Instance.TimeController.GameTime - from).TotalSeconds; };
        table.Seconds(9);
        foreach (var line in Log("Mounted charge summary")) Runner.Trace(line);
        var lost = ready > 6.5f ||  kind.Contains("dies") || kind.EndsWith("Stop");
        table.Check(own().Length == (lost ? 0 : 1), "strikes of the animal: " + own().Length + (after > 0 ? " after " + after : ""));
        // Its wind-up is about a second.
        if (!lost) table.Check(after > ready && after < ready + 1.2 && own()[0].Charge && own()[0].On == enemy, "as soon as it is ready, and as part of the charge: " + after);
        if (lost) table.Check(Table.Standard(table.Mount) == 0, "nothing is paid: " + Table.Standard(table.Mount));
        var reactions = strikes.All.Count(one => one.Reaction);
        table.Check(reactions == (kind.EndsWith("twice") ? 2 : kind.Contains("react") ? 1 : 0), "every reaction happens once: " + reactions);
        table.Check(strikes.Of(table.Rider).Count(one => !one.Reaction) == 1, "and the rider's strike is not repeated");
        var summary = Log("Mounted charge summary");
        table.Check(summary.Length == 1 && (lost ? summary[0].Contains("mountStrike=skipped") && !summary[0].Contains("reason=<none>") : summary[0].Contains("mountStrike=issued")), "one line in the log says how it ended");
    }

    [Scenario("What the player orders while the charge runs waits and happens once after it: the last order counts, a dead enemy's is dropped, Stop drops it and leaves the charge",
        "one order, real time", "one order, turns", "the last of three, real time", "the last of three, turns", "its enemy dies, real time", "Stop, real time", "Stop, turns", "a walk, real time")]
    private static void HeldOrder(string kind)
    {
        var parts = kind.Split(new[] { ", " }, StringSplitOptions.None); var turns = parts[1] == "turns";
        Begin("Horse", turns, 12);
        // Two more enemies beside the end of the ride, within reach from there.
        var second = Beside("Second enemy", 0.6f, 2.2f); var third = Beside("Third enemy", 0.6f, -2.2f);
        table.Cast(Order, enemy);
        var start = table.Mount.Position;
        table.Until(() => (table.Mount.Position - start).magnitude > 2, 5, "the charge is under way");
        table.Check(strikes.All.Count == 0, "nobody has struck yet");
        if (parts[0] == "the last of three") { table.Attack(third); table.Frames(2); table.Walk(0, 5); table.Frames(2); table.Attack(second); }
        else if (parts[0] == "a walk")
        {
            foreach (var one in new[] { enemy, second, third }) one.Descriptor.State.AddCondition(UnitCondition.DisableAttacksOfOpportunity, null);
            table.Walk(table.Mount.Position.x, 6);
        }
        else table.Attack(second);
        table.Frames(1);
        table.Check(strikes.All.Count == 0, "the order does not end the charge");
        if (parts[0] == "Stop") table.Stop();
        if (parts[0] == "its enemy dies") second.Descriptor.State.Set("LifeState", UnitLifeState.Dead).Set("IsFinallyDead", true);
        UntilStrike(table.Rider, 1, "the rider strikes");
        table.Seconds(3);
        var charge = strikes.All.Where(one => one.Charge).ToArray();
        table.Check(charge.Length == 2 && charge.All(one => one.On == enemy), "both strikes of the charge go to its enemy: " + charge.Length);
        var ends = table.Mount.Position;
        if (turns) { table.TurnOf(enemy); table.TurnOf(table.Rider); }
        table.Seconds(8);
        var later = strikes.All.Where(one => !one.Charge && one.By.IsPlayerFaction).ToArray();
        foreach (var line in Log("Mounted charge: ")) Runner.Trace(line);
        table.Check(later.All(one => one.On == second), "nobody but the enemy of the last order is attacked: " + string.Join(", ", later.Select(one => one.ToString()).ToArray()));
        var given = Log("the waiting order is given").Length;
        table.Check(given == (parts[0] == "Stop" ? 0 : 1), "the order is given " + given + " times");
        if (parts[0] == "a walk") table.Check((table.Mount.Position - ends).magnitude > 1 || table.Mount.Position.z > 3, "the pair walks after the charge");
        // In turns the charge has spent both actions: the order is given in that turn, refused there, and not kept for a later one.
        else table.Check(later.Length > 0 == (!turns && parts[0] != "Stop" && !parts[0].EndsWith("dies")), "attacks after the charge: " + later.Length);
    }
    private static UnitEntityData Beside(string name, float x, float z)
    {
        var one = table.World.Enemy(name, enemy.Position.x + x, z);
        one.Stats.HitPoints.BaseValue = 100000;
        one.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
        table.World.Arm(one); foreach (var unit in new[] { table.Rider, table.Mount }) Restart.Knows(unit, one);
        one.JoinCombat(); table.Frames(1);
        return one;
    }

    [Scenario("A game loaded in the round of the charge: the animal that is ridden again keeps the -2 as long as its rider; one whose rider had dismounted before the save has none", "ridden", "dismounted")]
    private static void LoadedEffect(string kind)
    {
        Begin("Smilodon", false, 8);
        int rider = Met(table.Rider), mount = Met(table.Mount);
        table.Cast(Order, enemy);
        table.Until(() => strikes.Of(table.Rider).Length > 0 && strikes.Of(table.Mount).Length > 0, 12, "both strike");
        table.Seconds(1);
        if (kind == "dismounted") table.GetOff();
        table.Check(Met(table.Rider) == rider - 2 && Met(table.Mount) == mount - 2, "both have it before the save");
        var left = Left;
        // What a load leaves: the effect with its own saved origin and end, and nothing the mod remembered beside it.
        var service = AppDomain.CurrentDomain.GetAssemblies().Select(one => one.GetType("KingmakerMountedCombat.Integration.MountedChargeMountService")).First(one => one != null);
        var effect = table.Rider.Buffs.Enumerable.Single(buff => buff.Blueprint == TheEffect);
        foreach (var known in new[] { new KeyValuePair<string, object>("origins", effect), new KeyValuePair<string, object>("carried", table.Mount) })
        {
            var store = service.GetField(known.Key, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
            table.Check((bool)store.GetType().GetMethod("Remove").Invoke(store, new[] { known.Value }), "the mod knew it by " + known.Key);
        }
        table.Check(Met(table.Rider) == rider - 2, "the rider's is saved by the game");
        table.Check(Met(table.Mount) == (kind == "ridden" ? mount - 2 : mount), "the animal's: " + Met(table.Mount) + " of " + mount);
        table.Check(Math.Abs(Left - left) < 0.001, "the time left is the same");
        table.Seconds(left + 0.2);
        table.Check(!Lasts && Met(table.Rider) == rider && Met(table.Mount) == mount, "and both are free of it when it ends");
    }

    // Before a fight: the enemy stands there and knows nothing of the party.
    private static UnitEntityData Unaware(string animal, bool turns, float gap)
    {
        Begin(animal, turns, gap, false, false);
        Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue = turns;
        Kingmaker.Game.Instance.Player.UISettings.DefaultTimeScaleInPlayerTurn = Kingmaker.Game.Instance.Player.UISettings.DefaultTimeScaleInNonPlayerTurn = 1;
        var companion = table.Companion("Companion", -3, 3);
        companion.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
        foreach (var unit in new[] { table.Rider, table.Mount, companion }) { enemy.Memory.Remove(unit); unit.Memory.Remove(enemy); unit.Memory.Add(enemy); }
        // The Charge every character has.
        table.Rider.Descriptor.Abilities.AddFact(table.World.Blueprint<BlueprintAbility>("c78506dd0e14f7c45a599990e4e65038", made =>
        {
            made.name = "ChargeAbility"; made.Range = AbilityRange.DoubleMove; made.CanTargetEnemies = true; made.Type = AbilityType.Special; made.ActionType = Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Standard;
            made.Set("m_IsFullRoundAction", true);
            made.ComponentsArray = new BlueprintComponent[] { Part<Kingmaker.UnitLogic.Abilities.Components.AbilityCustomCharge>(part => { }) };
        }), null);
        // The drawn path of the opener's command: there is no drawing here, and the ability runs already.
        Harmony12.HarmonyInstance.Create("kmc.tests.charges.opening").Patch(typeof(TurnBased.Controllers.TurnController).GetMethod("CalculatePathForSurprisecommand", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic),
            new Harmony12.HarmonyMethod(typeof(Charges).GetMethod(nameof(Unseen), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));
        var memory = new Kingmaker.Controllers.Units.UnitMemoryController(); var stealth = new Kingmaker.Controllers.Units.UnitStealthController();
        EventBus.Subscribe(memory); EventBus.Subscribe(stealth); EventBus.Subscribe(new Kingmaker.Controllers.OffensiveActionsController());
        // GameModesFactory's order: who hides is settled before who is remembered, and both before who fights.
        var mode = table.World.Get("mode");
        mode.Set("m_Controllers", new Kingmaker.Controllers.IController[] { stealth, memory }.Concat((Kingmaker.Controllers.IController[])mode.Get("m_Controllers")).ToArray());
        notices = new Notices(); EventBus.Subscribe(notices);
        table.Select(table.Rider); table.Frames(3);
        table.Check(!table.Rider.IsInCombat && !enemy.IsInCombat, "nobody fights yet");
        return companion;
    }
    private sealed class Notices : IGlobalSubscriber, IUnitMakeOffensiveActionGlobalHandler
    {
        public readonly List<string> All = new List<string>();
        public void HandleUnitMakeOffensiveAction(UnitEntityData unit, UnitEntityData target) => All.Add(unit.UniqueId + ">" + target.UniqueId);
    }
    private static Notices notices;

    [Scenario("A Mounted Charge that opens the fight, with the game's own start of it: with the rider alone selected each strike is delivered once, however many notices the enemy gets; hidden or invisible riders are seen when they ask for the fight; beside another selected unit it is refused in turns; if a companion opens first, it is delivered once or not at all, and the player is told",
        "alone, turns", "alone, real time", "another selected too, turns", "another selected too, real time", "hidden, turns", "hidden, real time", "invisible, turns", "invisible, real time",
        "a companion attacks first, turns", "a companion attacks first, real time")]
    private static void Opening(string kind)
    {
        var parts = kind.Split(new[] { ", " }, StringSplitOptions.None); var turns = parts[1] == "turns";
        var companion = Unaware("Horse", turns, 9);
        var pair = new[] { table.Rider, table.Mount };
        if (parts[0] == "another selected too") { table.Select(table.Rider, companion); table.Frames(2); }
        var refused = turns && parts[0] == "another selected too";
        table.Check(Order.IsAvailableForCast == !refused, "it can be ordered: " + !refused);
        if (refused)
        {
            table.Check(Log("only while the rider alone is selected").Length > 0, "and the reason is said");
            table.Select(table.Rider); table.Frames(2);
            table.Check(Order.IsAvailableForCast, "with the rider alone it can");
            return;
        }
        if (parts[0] == "hidden") foreach (var unit in pair)
        {
            unit.Stealth.WantEnterStealth = true; unit.Descriptor.State.IsInStealth = true; unit.Stealth.CachedRoll = 200;
        }
        if (parts[0] == "invisible") table.Rider.Buffs.AddBuff(table.World.Blueprint<BlueprintBuff>("invisible", made => made.ComponentsArray = new BlueprintComponent[]
            { Part<AddCondition>(part => part.Condition = UnitCondition.Invisible), Part<Kingmaker.Designers.Mechanics.Buffs.BuffInvisibility>(part => { }) }), table.Rider, TimeSpan.FromMinutes(5));
        Func<bool> unseen = () => parts[0] == "hidden" ? table.Rider.Descriptor.State.IsInStealth : table.Rider.Descriptor.State.HasCondition(UnitCondition.Invisible);
        table.Frames(3);
        table.Check(!enemy.IsInCombat && (unseen() || parts[0] != "hidden" && parts[0] != "invisible"), "still " + parts[0] + ", and no fight");
        if (parts[0] == "a companion attacks first")
        {
            companion.Body.PrimaryHand.InsertItem(Like(table.Rider.Body.PrimaryHand.Weapon.Blueprint, "companion's club", type => { }));
            table.Moves(companion, enemy.Position.x, 1.4f); table.Frames(1);
            companion.Commands.Run(new Kingmaker.UnitLogic.Commands.UnitAttack(enemy));
        }
        var place = table.Mount.Position; var at = place; bool? seenAt = null;
        table.Cast(Order, enemy);
        table.Watch = () => { if (seenAt == null && !unseen()) { seenAt = true; at = table.Mount.Position; } };
        table.Seconds(turns ? 6 : 9);
        foreach (var line in Log("Mounted charge ")) Runner.Trace(line);
        Runner.Trace("NOTICES " + string.Join(" ", notices.All.ToArray()) + "; told " + string.Join("|", table.Warnings.ToArray()) + "; turn " + (table.Turn == null ? "none" : table.Turn.Unit.UniqueId) + "; seen after " + (at - place).magnitude);
        int rider = strikes.Of(table.Rider).Count(one => !one.Reaction), mount = strikes.Of(table.Mount).Count(one => one.Charge);
        table.Check(rider <= 1 && mount <= 1, "no strike twice: rider " + rider + ", animal " + mount + ", notices " + notices.All.Count);
        if (rider == 0)
        {
            table.Check(parts[0] == "a companion attacks first" && mount == 0, "only a companion's fight can take the charge away");
            table.Check(table.Warnings.Count == 1, "and the player is told once: " + string.Join("|", table.Warnings.ToArray()));
            if (table.Turn != null) table.TurnOf(table.Rider);
            table.Check(Table.Standard(table.Rider) == 0 && Table.Standard(table.Mount) == 0, "the rider's turn is whole");
            return;
        }
        table.Check(mount == 1, "both strike: " + mount);
        table.Check(notices.All.Count(one => one == "Rider>Enemy") >= 1, "the enemy got the notice");
        if (parts[0] == "hidden" || parts[0] == "invisible") table.Check(!unseen(), "and the rider is seen after it");
        table.Check(Table.Standard(table.Rider) > 0 || !turns, "the strike is paid");
    }
}
