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
using Kingmaker.RuleSystem;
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

    // Each part has a name of its own, by which a loaded effect finds it again.
    private static T Part<T>(Action<T> fill) where T : BlueprintComponent { var part = ScriptableObject.CreateInstance<T>(); part.name = "$" + typeof(T).Name; fill(part); return part; }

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
        public int Die, Frame;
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
            notices?.Story.Add(rule.Initiator.UniqueId + (rule.IsCharge ? " charges" : " strikes") + notices.How());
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
            strike.Frame = Time.frameCount; strike.Die = (int)rule.AttackRoll.Roll; strike.Hit = rule.AttackRoll.IsHit; strike.Done = Look();
            All.Add(strike);
            Runner.Trace("STRIKE " + strike + "; " + strike.Impact);
        }
        public Strike[] Of(UnitEntityData by) => All.Where(one => one.By == by).ToArray();
    }
    // What the game took for each command that acted, read around the game's own payment (UpdateCooldowns of its action controller and, for what opens a fight in turns, of the unit).
    private sealed class Payment
    {
        public UnitCommand For; public float Standard, Move; public double At; public bool Turns;
        private bool Ability => For is Kingmaker.UnitLogic.Commands.UnitUseAbility;
        // The game's whole price: in turns a full round is a Standard and a Move action, an attack of one blow a Standard, one of several a full round; in real time six seconds from the command's start.
        // Here the ability acts one frame after its start and every attack after a second. What the command itself says of its time is not asked.
        public bool Whole => Math.Abs(Standard - (Turns ? 6 : Ability ? 6 - GameWorld.FrameSeconds : 5)) < 0.011f && Math.Abs(Move - (Turns && (Ability || strikes.All.Count(one => one.Command == For) > 1) ? 3 : 0)) < 0.011f;
        public override string ToString() => For.Executor.UniqueId + " pays Standard " + Standard.ToString("0.##") + ", Move " + Move.ToString("0.##") + " for " + For.GetType().Name + " on " + (For.TargetUnit == null ? "nobody" : For.TargetUnit.UniqueId);
    }
    private static readonly List<Payment> payments = new List<Payment>();
    private static int paying;
    private static double Now => Kingmaker.Game.Instance.TimeController.GameTime.TotalSeconds;
    private static void BeforePaying(UnitCommand command, out float[] __state) { paying++; var cost = command.Executor.CombatState.Cooldown; __state = new[] { cost.StandardAction, cost.MoveAction }; }
    private static void AfterPaying(UnitCommand command, float[] __state)
    {
        // In turns the one calls the other.
        if (--paying > 0) return;
        var cost = command.Executor.CombatState.Cooldown;
        payments.Add(new Payment { For = command, Standard = cost.StandardAction - __state[0], Move = cost.MoveAction - __state[1], At = Now, Turns = TurnBased.Controllers.CombatController.IsInTurnBasedCombat() });
        Runner.Measured(payments.Last().ToString());
    }
    // What this one paid for anything.
    private static Payment[] Paid(UnitEntityData by) => payments.Where(one => one.For.Executor == by && (one.Standard > 0 || one.Move > 0)).ToArray();
    // The rider pays the charge with its ability, once, and the blow itself costs nothing more; the animal pays its own blow, once, with a Standard and nothing else. What was paid before this time does not count.
    private static void ChargePaid(bool rider, bool animal, double since = 0)
    {
        Payment[] byRider = Paid(table.Rider).Where(one => one.At >= since).ToArray(), byAnimal = Paid(table.Mount).Where(one => one.At >= since).ToArray();
        table.Check(byRider.Length == (rider ? 1 : 0) && byRider.All(one => one.For is Kingmaker.UnitLogic.Commands.UnitUseAbility && one.Whole), "the rider pays the charge " + (rider ? "once" : "not again") + ": " + string.Join("; ", byRider.Select(one => one.ToString()).ToArray()));
        table.Check(!rider || strikes.Of(table.Rider).Count(one => one.Charge && !one.Reaction) == 1, "and strikes once for it, with a blow of the charge");
        var blows = strikes.Of(table.Mount).Where(one => !one.Reaction && one.Charge).Select(one => one.Command).ToArray();
        table.Check(byAnimal.Length == (animal ? 1 : 0) && byAnimal.All(one => blows.Contains(one.For) && one.Whole), "the animal pays " + (animal ? "its blow once" : "nothing") + ": " + string.Join("; ", byAnimal.Select(one => one.ToString()).ToArray()));
    }
    // Every blow that is no reaction is paid once, at the game's whole price: the rider's charge in the ability, each other in the command that struck. And nothing was paid without a blow.
    private static void EachPaid()
    {
        foreach (var unit in new[] { table.Rider, table.Mount })
        {
            var blows = strikes.Of(unit).Where(one => !one.Reaction).ToArray(); var paid = Paid(unit);
            table.Check(paid.Length == blows.Length && paid.All(one => one.Whole) && blows.All(blow => paid.Count(one => blow.Charge && unit == table.Rider ? one.For is Kingmaker.UnitLogic.Commands.UnitUseAbility : one.For == blow.Command) == 1),
                unit.UniqueId + " pays the whole price once for each blow: " + blows.Length + " blows, " + string.Join("; ", paid.Select(one => one.ToString()).ToArray()));
        }
    }
    // Since when the animal's blow is owed after its rider's, and the round within which it has to begin runs; 0 while none is.
    private static double Owed
    {
        get
        {
            var record = Restart.Read(Restart.Bridge("Combat"), "chargeRecord");
            return record == null || (long)Restart.Read(record, "Generation") < 0 ? 0 : (double)Restart.Read(record, "Began");
        }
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
        var pay = typeof(Kingmaker.Controllers.Units.UnitActionController).GetMethod("UpdateCooldowns"); Func<string, Harmony12.HarmonyMethod> mine = name => new Harmony12.HarmonyMethod(typeof(Charges).GetMethod(name, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic));
        foreach (var one in new[] { pay, typeof(UnitEntityData).GetMethod("UpdateCooldowns") }) Harmony12.HarmonyInstance.Create("kmc.tests.payments").Patch(one, mine(nameof(BeforePaying)), mine(nameof(AfterPaying)));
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
        public UnitEntityData By, On; public bool Charge, Reaction, First; public Kingmaker.Items.ItemEntityWeapon Weapon; public int Attack, Flank, Defense, Damage; public DiceFormula Dice; public string[] Named;
        public override string ToString() => By.UniqueId + (Charge ? " charges " : Reaction ? " reacts to " : " strikes ") + On.UniqueId + ": +" + Attack + " against " + Defense + ", " + Dice + "+" + Damage + " (" + string.Join(", ", Named) + ")";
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
            All.Add(new Sum { By = rule.Initiator, On = rule.Target, Charge = rule.IsCharge, Reaction = rule.IsAttackOfOpportunity, First = rule.IsFirstAttack, Weapon = rule.Weapon, Attack = rule.AttackRoll.AttackBonus, Flank = rule.AttackRoll.AttackBonusRule.FlankingBonus, Defense = rule.AttackRoll.TargetAC,
                Dice = damage.Dice, Damage = damage.Bonus, Named = named });
            Runner.Measured(All.Last().ToString());
        }
        public Sum[] Of(UnitEntityData by) => All.Where(one => one.By == by).ToArray();
    }
    // Every blow of the animal beside an ordinary one of the same weapon at the same place in its attack: two better in the charge and nowhere else, named once; worth more only by the Elk's Powerful Charge, at the first blow of the charge; and alike in the rest.
    private static void EachWorth(Sums sums, bool powerful)
    {
        foreach (var blow in sums.Of(table.Mount))
        {
            Kingmaker.RuleSystem.Rulebook.Trigger(new RuleAttackWithWeapon(table.Mount, blow.On, blow.Weapon, 0) { IsFirstAttack = blow.First });
            var plain = sums.All.Last(); bool charge = blow.Charge && !blow.Reaction, more = powerful && charge && blow.First;
            table.Check(!plain.Charge && !plain.Named.Any(one => one.StartsWith("ChargeBuff")), "an ordinary blow: " + plain);
            table.Check(blow.Attack - blow.Flank == plain.Attack - plain.Flank + (charge ? 2 : 0) && blow.Named.Where(one => one.StartsWith("ChargeBuff")).SequenceEqual(charge ? new[] { "ChargeBuff 2" } : new string[0]), (charge ? "two better, by the charge's effect alone: " : "no better: ") + blow + "; ordinary: " + plain);
            table.Check(blow.Dice == new DiceFormula(plain.Dice.Rolls + (more ? 2 : 0), plain.Dice.Dice) && blow.Damage == plain.Damage + (more ? 6 : 0), (more ? "worth its Powerful Charge: " : "worth the same: ") + blow + "; ordinary: " + plain);
        }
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
    private static Kingmaker.Items.ItemEntityWeapon Gore(bool twoHanded = false) => Like(table.Rider.Body.PrimaryHand.Weapon.Blueprint, "gore", type => type.Set("m_IsNatural", true).Set("m_IsTwoHanded", twoHanded).Set("m_BaseDamage", new DiceFormula(1, DiceType.D8)));
    private static Kingmaker.Blueprints.Classes.BlueprintFeature Powerful(string id) => table.World.Blueprint<Kingmaker.Blueprints.Classes.BlueprintFeature>(id, made =>
    {
        made.Groups = new Kingmaker.Blueprints.Classes.FeatureGroup[0]; made.Ranks = 1;
        made.ComponentsArray = new BlueprintComponent[] { Part<Kingmaker.Designers.Mechanics.Buffs.PowerfulCharge>(part => part.AdditionalDiceRolls = 2) };
    });

    [Scenario("Powerful Charge is the striker's own: the Elk that has it uses it once in its charge under a rider, as in its own; nobody gets it from somebody else",
        "Elk, real time", "Elk, turns", "Elk, grown to Large, turns", "Elk, with a charge's effect of its own, real time", "Elk without it, turns", "only the rider has it, real time", "only the rider has it, turns")]
    private static void OwnPowerfulCharge(string kind)
    {
        var turns = kind.EndsWith("turns");
        Begin("Elk", turns, 8);
        table.Mount.Stats.Strength.BaseValue = 18; table.Rider.Stats.Strength.BaseValue = 14;
        // Its own gore throws d8, as the game's Elk does; the Small rider's club d3.
        Takes(table.Mount.Body.AdditionalLimbs[0], Gore(kind.Contains("Large")));
        // The grown Elk as the game recorded it: Large, Strength +5, a gore that counts it one and a half times.
        if (kind.Contains("Large")) { table.Mount.Descriptor.State.Size = Kingmaker.Enums.Size.Large; table.Mount.Stats.Strength.BaseValue = 20; }
        var feature = Powerful(PowerfulCharge);
        var has = kind.StartsWith("Elk, ") ? table.Mount : kind.StartsWith("only") ? table.Rider : null;
        has?.Descriptor.Progression.Features.AddFeature(feature);
        var sums = new Sums(); EventBus.Subscribe(sums);
        // As after a charge of its own just before: then the game gives it the bonus, the penalty and the feature, and the mod nothing more.
        var defense = Met(table.Mount); var effect = kind.Contains("effect of its own"); if (effect) table.Mount.Buffs.AddBuff(TheEffect, table.Mount, TimeSpan.FromSeconds(6));
        table.Cast(Order, enemy);
        table.Until(() => sums.Of(table.Rider).Length > 0 && sums.Of(table.Mount).Length > 0, 12, "both strike");
        table.Check(Met(table.Mount) == defense - 2 && table.Mount.Buffs.Enumerable.Any(buff => buff.Blueprint == TheEffect) == effect, "the -2 once: " + Met(table.Mount) + " of " + defense);
        var rider = sums.Of(table.Rider)[0]; var animal = sums.Of(table.Mount)[0];
        table.Check(rider.Charge && animal.Charge, "both strikes are the charge's");
        // The next round: ordinary attacks, without the charge's effect.
        RunsOut(turns);
        table.Attack(enemy);
        table.Until(() => sums.Of(table.Rider).Length > 1 && sums.Of(table.Mount).Length > 1, 14, "both strike again");
        var plain = sums.Of(table.Mount)[1]; var riderPlain = sums.Of(table.Rider)[1];
        table.Check(!plain.Charge && !riderPlain.Charge, "ordinary attacks");
        EachPaid();
        // A Large weapon's dice are scaled after the feature: that one is compared below.
        if (!kind.Contains("Large")) EachWorth(sums, has == table.Mount);
        // What the game gives the animal in a charge of its own: it then holds the charge's effect itself.
        table.Mount.Buffs.AddBuff(TheEffect, table.Mount, TimeSpan.FromSeconds(6));
        var command = new RuleAttackWithWeapon(table.Mount, enemy, table.Mount.Body.AdditionalLimbs[0].Weapon, 0) { IsFirstAttack = true, IsCharge = true };
        Kingmaker.RuleSystem.Rulebook.Trigger(command);
        var own = sums.All.Last();
        table.Check(animal.Dice == own.Dice && animal.Damage == own.Damage, "the animal's strike under a rider is worth what it is in its own charge: " + animal + "; own: " + own);
        // A Large weapon's dice are scaled by the game's table once more, after the feature: there only the comparison above holds exactly.
        table.Check(kind.Contains("Large") ? plain.Dice == new DiceFormula(2, DiceType.D6) && plain.Damage == 7 && animal.Dice == new DiceFormula(6, DiceType.D6) && animal.Damage == 15 : plain.Dice == new DiceFormula(1, DiceType.D8) && has == table.Mount ? animal.Dice == new DiceFormula(3, DiceType.D8) && animal.Damage == plain.Damage + 6 : animal.Dice == plain.Dice && animal.Damage == plain.Damage, "the feature counts for its owner only: " + animal + "; ordinary: " + plain);
        table.Check(riderPlain.Dice == new DiceFormula(1, DiceType.D3) && (has == table.Rider ? rider.Dice == new DiceFormula(3, DiceType.D3) && rider.Damage == riderPlain.Damage + 3 : rider.Dice == riderPlain.Dice && rider.Damage == riderPlain.Damage), "and the rider's strike is the rider's: " + rider + "; ordinary: " + riderPlain);
        table.Check(animal.Attack == own.Attack, "and the bonus to hit is given once: " + animal.Attack + ", own: " + own.Attack);
    }

    // Two more natural weapons, and the game's own leave to use all of them in a charge.
    private static void Pounces()
    {
        foreach (var name in new[] { "left hoof", "right hoof" })
        {
            var slot = new Kingmaker.Items.Slots.WeaponSlot(table.Mount.Descriptor); table.Mount.Body.AdditionalLimbs.Add(slot);
            slot.InsertItem(Like(table.Rider.Body.PrimaryHand.Weapon.Blueprint, name, type => type.Set("m_IsNatural", true).Set("m_BaseDamage", new DiceFormula(1, DiceType.D6))));
        }
        table.Mount.Descriptor.State.Features.Pounce.Retain();
    }

    [Scenario("An Elk that is lent Pounce strikes with all its weapons in its rider's charge and pays once, in turns a full round as for any full attack: every blow has the +2, Powerful Charge counts at the first alone",
        "real time", "turns")]
    private static void PouncingElk(string kind)
    {
        Begin("Elk", kind == "turns", 8);
        table.Mount.Stats.Strength.BaseValue = 18;
        Takes(table.Mount.Body.AdditionalLimbs[0], Gore()); Pounces();
        table.Mount.Descriptor.Progression.Features.AddFeature(Powerful(PowerfulCharge));
        var sums = new Sums(); EventBus.Subscribe(sums);
        table.Cast(Order, enemy);
        UntilStrike(table.Mount, 3, "the animal strikes three times"); table.Seconds(1);
        var blows = strikes.Of(table.Mount); var worth = sums.Of(table.Mount);
        table.Check(blows.Length == 3 && blows.All(one => one.Charge && one.On == enemy && one.Command == blows[0].Command) && blows.Select(one => one.Rule.Weapon).Distinct().Count() == 3, "one blow with each weapon, by one attack of the charge: " + blows.Length);
        table.Check(worth.Length == 3 && worth[0].First && !worth[1].First && !worth[2].First && worth[0].Dice.Rolls == 3 && worth[1].Dice.Rolls == 1 && worth[2].Dice.Rolls == 1, "Powerful Charge at the first blow alone: " + string.Join("; ", worth.Select(one => one.ToString()).ToArray()));
        ChargePaid(true, true);
        EachWorth(sums, true);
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
        foreach (var unit in new[] { table.Rider, table.Mount }) foreach (var list in unit == table.Rider ? new[] { Lowers(unit) } : new[] { Lowers(unit), LowersManeuver(unit) })
        {
            Runner.Measured(unit.UniqueId + " is easier to hit (the animal also to move) by: " + string.Join(", ", list));
            table.Check(list.Count(one => one == "ChargeBuff -2") == 1 && list.Count(one => one.EndsWith(" -2")) == 1, "the -2 stands once in the log's own list, with the name of the effect: " + string.Join(", ", list));
        }
        table.Check(!table.Mount.Buffs.Enumerable.Any(buff => buff.Blueprint == TheEffect), "nothing is put on the animal");
        RunsOut(turns);
        foreach (var unit in new[] { table.Rider, table.Mount }) table.Check(!Lowers(unit).Concat(LowersManeuver(unit)).Any(one => one.StartsWith("ChargeBuff")), "and no more when the effect is over");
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
        EachPaid();
        EachWorth(sums, false);
    }

    // What the combat log lists for a defense: the calculation's own entries, and the modifiers the unit's Armor Class has then.
    private static string[] Lowers(UnitEntityData unit) { var rule = new RuleCalculateAC(enemy, unit, Kingmaker.RuleSystem.AttackType.Melee); Kingmaker.RuleSystem.Rulebook.Trigger(rule); return Listed(rule.BonusSources, unit); }
    private static string[] LowersManeuver(UnitEntityData unit) { var rule = new RuleCalculateBaseCMD(unit); Kingmaker.RuleSystem.Rulebook.Trigger(rule); return Listed(rule.BonusSources, unit); }
    private static string[] Listed(IEnumerable<BonusSource> own, UnitEntityData unit) => (own ?? new BonusSource[0]).Select(one => one.Source?.Blueprint?.name + " " + one.Bonus).Concat(unit.Stats.AC.Modifiers.Select(one => one.Source?.Blueprint?.name + " " + one.ModValue)).ToArray();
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
        table.Check(both(), "both have it after the charge"); ChargePaid(true, true);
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

    [Scenario("An animal that still recovers when its rider strikes: it strikes once when it is ready, if that is within 6.5 s, and pays once; later than that the attack is lost and nothing is paid. Reactions meanwhile happen too, once each, and cost it nothing",
        "ready after 2 s", "ready after 6.2 s", "ready after 6.2 s, an Elk", "ready after 6.5 s", "ready after 6.55 s", "ready after 6.6 s", "ready after 6.9 s", "the rider reacts", "the rider reacts twice", "the animal reacts", "the animal reacts twice", "the animal, an Elk, reacts twice", "the enemy dies first, nobody else near", "never ready, Stop")]
    private static void LateStrike(string kind)
    {
        var elk = kind.Contains("an Elk");
        Begin(elk ? "Elk" : "Horse", false, 8);
        table.Mount.Stats.Strength.BaseValue = 18;
        if (elk)
        {
            Takes(table.Mount.Body.AdditionalLimbs[0], Gore());
            table.Mount.Descriptor.Progression.Features.AddFeature(Powerful(PowerfulCharge));
        }
        var state = table.Mount.CombatState;
        int defense = Met(table.Mount);
        var sums = new Sums(); EventBus.Subscribe(sums);
        state.Cooldown.StandardAction = 30;
        table.Cast(Order, enemy);
        UntilStrike(table.Rider, 1, "the rider strikes");
        table.Check(strikes.Of(table.Mount).Length == 0, "the animal does not strike beside the rider");
        ChargePaid(true, false);
        float ready = kind.StartsWith("ready after") ? float.Parse(kind.Split(' ')[2], System.Globalization.CultureInfo.InvariantCulture) : kind.StartsWith("never") ? 30 : 2;
        // For the limit it counts from the moment in which the blow is owed; a reaction is there before that.
        if (kind.StartsWith("ready after")) table.Until(() => Owed > 0, 3, "the blow is owed");
        state.Cooldown.StandardAction = ready;
        var from = Now;
        table.Rider.CombatState.AttackOfOpportunityCount = 3;
        if (kind.Contains("rider reacts")) for (var i = 0; i < (kind.EndsWith("twice") ? 2 : 1); i++) table.Rider.Commands.AddToQueue(new Kingmaker.UnitLogic.Commands.UnitAttackOfOpportunity(enemy));
        state.AttackOfOpportunityCount = 3;
        if (kind.StartsWith("the animal")) for (var i = 0; i < (kind.EndsWith("twice") ? 2 : 1); i++) table.Mount.Commands.AddToQueue(new Kingmaker.UnitLogic.Commands.UnitAttackOfOpportunity(enemy));
        if (kind.Contains("dies")) enemy.Descriptor.State.Set("LifeState", UnitLifeState.Dead).Set("IsFinallyDead", true);
        if (kind.EndsWith("Stop")) { table.Seconds(1); table.Stop(); state.Cooldown.StandardAction = 0.5f; }
        Func<Strike[]> own = () => strikes.Of(table.Mount).Where(one => !one.Reaction).ToArray();
        double began = 0, owed = 0, after = 0; var lasts = false; var met = 0;
        table.Watch = () =>
        {
            owed = Math.Max(owed, Owed);
            if (began == 0) { var blow = Table.Orders(table.Mount).FirstOrDefault(one => one.IsStarted && !(one is Kingmaker.UnitLogic.Commands.UnitAttackOfOpportunity) && one.Type == UnitCommand.CommandType.Standard); if (blow != null) began = Now - blow.TimeSinceStart; }
            if (after == 0 && own().Length > 0) { after = Now; lasts = Lasts; met = Met(table.Mount); }
        };
        table.Seconds(9);
        foreach (var line in Log("Mounted charge summary")) Runner.Trace(line);
        if (owed == 0) Runner.Measured("no blow is owed"); else Runner.Measured("the blow is owed from 0 s, the animal is ready after " + (from + ready - owed).ToString("0.00") + " s, " + (began == 0 ? "no attack of its own begins" : "its attack begins after " + (began - owed).ToString("0.00") + " s") + (after == 0 ? " and no blow falls" : " and strikes " + own()[0].On.UniqueId + " after " + (after - owed).ToString("0.00") + " s; the rider's effect still lasts then: " + lasts + ", the animal's Armor Class " + met + " of " + defense));
        // The limit is looked at once in a frame, after the orders: who is ready in the first frame after it still begins.
        var lost = ready > 6.5f + GameWorld.FrameSeconds + 0.01f || kind.Contains("dies") || kind.EndsWith("Stop");
        table.Check(own().Length == (lost ? 0 : 1), "strikes of the animal: " + own().Length);
        table.Check(lost == (began == 0), "an attack that is lost does not begin");
        if (!lost)
        {
            table.Check(began >= from + ready - 0.051 && began < from + ready + 0.16 && began - owed <= 6.501 + GameWorld.FrameSeconds, "it begins as soon as the animal is ready, within 6.5 s and a frame: " + (began - owed));
            var blow = own()[0];
            table.Check(blow.Charge && blow.On == enemy && after < began + 1.2, "and the blow is the charge's, on its enemy");
            // The blow belongs to the charge, also when the round of the effect is over by then; the defense goes with the effect.
            table.Check(lasts == (ready < 6) && met == (lasts ? defense - 2 : defense), "the effect lasts: " + lasts + ", Armor Class " + met + " of " + defense);
            var sum = sums.Of(table.Mount).Single(one => !one.Reaction);
            table.Check(sum.Named.Count(one => one == "ChargeBuff 2") == 1, "+2 to hit, once: " + sum);
            Kingmaker.RuleSystem.Rulebook.Trigger(new RuleAttackWithWeapon(table.Mount, enemy, table.Mount.Body.AdditionalLimbs[0].Weapon, 0) { IsFirstAttack = true });
            var plain = sums.Of(table.Mount).Last();
            table.Check(sum.Attack - sum.Flank == plain.Attack - plain.Flank + 2, "two better than an ordinary one: " + sum + "; ordinary: " + plain);
            table.Check(elk ? sum.Dice.Rolls == plain.Dice.Rolls + 2 && sum.Dice.Dice == plain.Dice.Dice && sum.Damage == plain.Damage + 6 : sum.Dice == plain.Dice && sum.Damage == plain.Damage, "and worth " + (elk ? "the Elk's Powerful Charge" : "the same damage"));
            table.Check(sums.Of(table.Mount).Where(one => one.Reaction).All(one => one.Attack - one.Flank == plain.Attack - plain.Flank && one.Dice == plain.Dice && one.Damage == plain.Damage), "a reaction of the animal meanwhile is an ordinary blow");
        }
        ChargePaid(true, !lost);
        var reactions = strikes.All.Where(one => one.Reaction).ToArray();
        table.Check(reactions.Length == (kind.EndsWith("twice") ? 2 : kind.Contains("react") ? 1 : 0), "every reaction happens once: " + reactions.Length);
        table.Check(sums.All.Where(one => one.Reaction).All(one => !one.Charge && !one.Named.Any(name => name.StartsWith("ChargeBuff"))) && sums.All.Count(one => one.Reaction) == reactions.Length, "and none has the charge's +2");
        table.Check(reactions.All(one => one.On == enemy && one.By == (kind.StartsWith("the animal") ? table.Mount : table.Rider)), "by the one who had it");
        table.Check(strikes.Of(table.Rider).Count(one => !one.Reaction) == 1, "and the rider's strike is not repeated");
        var summary = Log("Mounted charge summary");
        var why = kind.Contains("dies") ? "target" : kind.EndsWith("Stop") ? "reason=" : "reason=the mount had no action within a round of the charge";
        table.Check(summary.Length == 1 && (lost ? summary[0].Contains("mountStrike=skipped") && summary[0].Contains(why) && !summary[0].Contains("reason=<none>") : summary[0].Contains("mountStrike=issued")), "one line in the log says how it ended: " + string.Join("|", summary));
        EachWorth(sums, elk);
    }

    [Scenario("An animal that still recovers and a new order of the player: the order takes the place of the blow that is owed, whether it comes during the ride or after the rider's blow; the last one counts, is given once, and each who strikes then strikes an ordinary blow and pays for it. A reaction that only waits in a queue replaces nothing",
        "during the ride: another enemy", "after the rider's blow: another enemy", "during the ride: the last of two", "after the rider's blow: the last of two", "after the rider's blow: the same enemy", "after the rider's blow: a walk", "after the rider's blow: only a reaction waits")]
    private static void Replaced(string kind)
    {
        Begin("Horse", false, 12);
        var second = Beside("Second enemy", 0.6f, 2.2f); var third = Beside("Third enemy", 0.6f, -2.2f);
        foreach (var one in new[] { enemy, second, third }) one.Descriptor.State.AddCondition(UnitCondition.DisableAttacksOfOpportunity, null);
        var state = table.Mount.CombatState;
        state.Cooldown.StandardAction = 30;
        var start = table.Mount.Position;
        table.Cast(Order, enemy);
        var what = kind.Substring(kind.IndexOf(": ") + 2); var early = kind.StartsWith("during");
        if (early) { table.Until(() => (table.Mount.Position - start).magnitude > 2, 5, "the charge is under way"); table.Check(strikes.All.Count == 0, "nobody has struck yet"); }
        else { UntilStrike(table.Rider, 1, "the rider strikes"); table.Until(() => Owed > 0, 3, "the blow is owed"); table.Check(strikes.Of(table.Mount).Length == 0, "the animal has not struck"); }
        var place = table.Mount.Position;
        switch (what)
        {
            case "another enemy": table.Attack(second); break;
            case "the last of two": table.Attack(third); table.Frames(2); table.Attack(second); break;
            case "the same enemy": table.Attack(enemy); break;
            case "a walk": table.Walk(place.x, 7); break;
            default: table.Rider.CombatState.AttackOfOpportunityCount = 3; table.Rider.Commands.AddToQueue(new Kingmaker.UnitLogic.Commands.UnitAttackOfOpportunity(enemy)); break;
        }
        table.Frames(1);
        UntilStrike(table.Rider, 1, "the rider strikes");
        state.Cooldown.StandardAction = 2;
        table.Seconds(9);
        foreach (var line in Log("Mounted charge")) Runner.Trace(line);
        foreach (var one in strikes.All) Runner.Measured(one.By.UniqueId + (one.Reaction ? " reacts to " : one.Charge ? " charges " : " strikes ") + one.On.UniqueId);
        var ofAnimal = strikes.Of(table.Mount); var ofRider = strikes.Of(table.Rider);
        var summary = Log("Mounted charge summary");
        if (what == "only a reaction waits")
        {
            table.Check(ofRider.Count(one => one.Reaction) == 1 && ofAnimal.Length == 1 && ofAnimal[0].Charge && ofAnimal[0].On == enemy, "the reaction happens and the owed blow falls");
            ChargePaid(true, true);
            return;
        }
        table.Check(ofRider[0].Charge && ofRider[0].On == enemy && ofRider.Count(one => one.Charge) == 1, "the rider's charge is not touched");
        table.Check(ofAnimal.All(one => !one.Charge), "the blow that was owed is gone");
        table.Check(summary.Length == 1 && summary[0].Contains("mountStrike=skipped") && !summary[0].Contains("reason=<none>"), "and the log says why: " + string.Join("|", summary));
        if (early) table.Check(Log("the waiting order is given").Length == 1, "the order is given once");
        if (what == "a walk")
        {
            table.Check(table.Mount.Position.z > 5 && ofRider.Length == 1 && ofAnimal.Length == 0, "the pair walks, and nobody strikes");
            ChargePaid(true, false);
            return;
        }
        var on = what == "the same enemy" ? enemy : second;
        table.Check(ofAnimal.Length > 0 && ofRider.Length > 1 && ofAnimal.Concat(ofRider.Skip(1)).All(one => one.On == on), "both strike the enemy of the last order and nobody else");
        EachPaid();
    }

    [Scenario("What the player orders while the charge runs waits and happens once after it: the last order counts, a dead enemy's is dropped, Stop drops it and leaves the charge",
        "one order, real time", "one order, turns", "the last of three, real time", "the last of three, turns", "its enemy dies, real time", "Stop, real time", "Stop, turns", "a walk, real time")]
    private static void HeldOrder(string kind)
    {
        var parts = kind.Split(new[] { ", " }, StringSplitOptions.None); var turns = parts[1] == "turns";
        Begin("Horse", turns, 12);
        // What the pair takes on as the player's attack, and how it ends, as the mod tells its observers.
        var taken = new List<string>(); var pair = Restart.Bridge("Combat");
        pair.GetType().GetEvent("IntentObserved", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetAddMethod(true).Invoke(pair, new object[] { new Action<string, long, UnitEntityData, UnitEntityData, string>((phase, number, actor, target, reason) =>
            { if (phase == "begin" || phase == "terminal") taken.Add(phase + " " + (target == null ? "nobody" : target.UniqueId) + (reason == null ? "" : ": " + reason)); }) });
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
        foreach (var one in strikes.All) Runner.Measured(one.By.UniqueId + (one.Reaction ? " reacts to " : one.Charge ? " charges " : " strikes ") + one.On.UniqueId);
        foreach (var one in taken) Runner.Measured("the attack order: " + one);
        var refused = new[] { "begin Second enemy", "terminal Second enemy: native actor resources exhausted" };
        if (parts[0] == "Stop") table.Check(taken.Count == 0, "no attack is taken on: " + string.Join("|", taken.ToArray()));
        else if (turns) table.Check(taken.SequenceEqual(refused), "the last order is taken on once and ends for want of an action: " + string.Join("|", taken.ToArray()));
        else if (later.Length > 0) table.Check(taken.Count > 0 && taken[0] == refused[0] && !taken.Any(one => one.Contains("Third")), "the last order alone is taken on: " + string.Join("|", taken.ToArray()));
        EachPaid();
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

    // The class as far as its charge asks for it: a level and the two features, which the mod finds in the graph that its registration would hand out.
    // The registration needs the game's shipped blueprints and is not played here.
    private static void Cavalier(int level, bool pushes)
    {
        var type = Loaded("CavalierClassGraph"); var graph = Activator.CreateInstance(type, true);
        var cavalier = table.World.Blueprint<Kingmaker.Blueprints.Classes.BlueprintCharacterClass>("cavalier");
        table.Rider.Descriptor.Progression.Classes.Add(new Kingmaker.UnitLogic.ClassData(cavalier) { Level = level });
        graph.Set("Class", cavalier).Set("Charge", Learns(table.Rider, "cavalier's charge")).Set("MightyCharge", Learns(table.Rider, "mighty charge"));
        foreach (var name in new[] { "MightyTrip", "MightyBullRush" })
        {
            var toggle = table.World.Blueprint<Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility>(name, made => made.Buff = table.World.Blueprint<BlueprintBuff>(name + " buff"));
            graph.Set(name, toggle);
            var fact = table.Rider.Descriptor.ActivatableAbilities.AddFact(toggle, null);
            if (pushes && name == "MightyBullRush") fact.Set("m_IsOn", true).Set("IsRunning", true);
        }
        var service = Loaded("CavalierChallengeService"); var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
        service.GetField("readGraph", flags).SetValue(null, System.Linq.Expressions.Expression.Lambda(typeof(Func<>).MakeGenericType(type), System.Linq.Expressions.Expression.Constant(graph)).Compile());
        service.GetProperty("Enabled", flags).GetSetMethod(true).Invoke(null, new object[] { true });
    }
    private sealed class Pushes : IGlobalSubscriber, IGlobalRulebookHandler<RuleCombatManeuver>
    {
        public readonly List<RuleCombatManeuver> All = new List<RuleCombatManeuver>();
        public Action Pushed = () => { };
        public void OnEventAboutToTrigger(RuleCombatManeuver rule) { }
        public void OnEventDidTrigger(RuleCombatManeuver rule) { All.Add(rule); Pushed(); }
    }

    [Scenario("Mighty Charge: Bull Rush. If the animal strikes beside its rider, the push comes after the last of their blows; if it does not strike then, nothing is waited for and the push comes within the rider's own blow. It is one maneuver check of the rider against the charged enemy; where the enemy then goes is not played here",
        "the animal strikes too, real time", "the animal strikes too, turns", "the animal pounces, real time", "the animal pounces, turns", "the animal still recovers, real time", "the animal does not reach, real time", "the animal does not reach, turns", "Bull Rush is off, real time")]
    private static void Push(string kind)
    {
        var parts = kind.Split(new[] { ", " }, StringSplitOptions.None); var turns = parts[1] == "turns";
        bool recovers = parts[0].Contains("recovers"), far = parts[0].Contains("reach"), off = parts[0].EndsWith("off"), pounces = parts[0].EndsWith("pounces");
        Begin(far ? "Smilodon" : "Horse", turns, 8, far);
        Cavalier(11, !off);
        table.Rider.Stats.Strength.BaseValue = 30;
        if (pounces) Pounces();
        if (recovers) table.Mount.CombatState.Cooldown.StandardAction = 30;
        var pushes = new Pushes(); EventBus.Subscribe(pushes);
        double rider = 0, mount = 0, pushed = 0; int before = 0, frame = 0; var open = false;
        // The rider's own command is still at its blow: nothing came between the hit and the push.
        pushes.Pushed = () => { pushed = Now; frame = Time.frameCount; before = strikes.Of(table.Mount).Length; open = Table.Orders(table.Rider).Any(one => one.Type == UnitCommand.CommandType.Standard && !one.IsFinished) && Paid(table.Rider).Count(one => one.For is Kingmaker.UnitLogic.Commands.UnitUseAbility == false) == 0; };
        table.Watch = () => { if (rider == 0 && strikes.Of(table.Rider).Length > 0) rider = Now; if (mount == 0 && strikes.Of(table.Mount).Length > 0) mount = Now; };
        table.Cast(Order, enemy);
        UntilStrike(table.Rider, 1, "the rider strikes");
        if (recovers) table.Mount.CombatState.Cooldown.StandardAction = 2;
        table.Seconds(5);
        Runner.Measured("the rider's blow falls at 0 s, the animal's " + (mount == 0 ? "not at all" : "at " + (mount - rider).ToString("0.00") + " s") + ", the push " + (pushed == 0 ? "not at all" : "at " + (pushed - rider).ToString("0.00") + " s and " + (frame - strikes.Of(table.Rider)[0].Frame) + " frames, after " + before + " blows of the animal, within the rider's blow: " + open));
        var alone = recovers || far;
        table.Check(pushes.All.Count == (off ? 0 : 1) && pushes.All.All(one => one.Type == CombatManeuver.BullRush && one.Initiator == table.Rider && one.Target == enemy), "the rider pushes the charged enemy once: " + pushes.All.Count);
        if (!off) table.Check(before == (alone ? 0 : pounces ? 3 : 1) && (pounces ? frame >= strikes.Of(table.Mount)[2].Frame && !open : frame == strikes.Of(table.Rider)[0].Frame && open), "the push comes with the rider's hit and, if the animal strikes beside them, after its last blow: " + before);
        table.Check(strikes.Of(table.Mount).Count(one => one.Charge) == (far ? 0 : pounces ? 3 : 1) && (far || (mount > rider + 1) == recovers), "the animal strikes " + (far ? "not at all" : recovers ? "later" : "beside the rider"));
        ChargePaid(true, !far);
    }

    // Units stay where they are; the effect alone goes through the game's own serializer and is brought back as the game does it with a loaded one. Whom it names, it finds again.
    private sealed class Names : Newtonsoft.Json.Serialization.IReferenceResolver
    {
        private readonly Dictionary<object, string> names = new Dictionary<object, string>(); private readonly Dictionary<string, object> values = new Dictionary<string, object>();
        public Names(params object[] known) { for (var i = 0; i < known.Length; i++) AddReference(null, "unit " + i, known[i]); }
        public void AddReference(object context, string name, object value) { values[name] = value; names[value] = name; }
        public string GetReference(object context, object value) { string name; if (!names.TryGetValue(value, out name)) names[value] = name = "" + names.Count; return name; }
        public bool IsReferenced(object context, object value) => names.ContainsKey(value);
        public object ResolveReference(object context, string name) { object value; values.TryGetValue(name, out value); return value; }
    }
    private static Kingmaker.UnitLogic.Buffs.Buff SavedAndLoaded(Kingmaker.UnitLogic.Buffs.Buff effect)
    {
        Func<Newtonsoft.Json.JsonSerializer> serializer = () =>
        {
            var made = Newtonsoft.Json.JsonSerializer.Create(Kingmaker.EntitySystem.Persistence.JsonUtility.DefaultJsonSettings.DefaultSettings);
            made.ReferenceResolver = new Names(table.Rider.Descriptor, table.Mount.Descriptor, table.Rider, table.Mount);
            return made;
        };
        effect.PreSave();
        var text = new System.IO.StringWriter(); serializer().Serialize(text, effect);
        Runner.Trace("SAVED " + text);
        var all = table.Rider.Buffs.RawFacts; var place = all.IndexOf(effect);
        effect.TurnOff(true); all.RemoveAt(place); effect.Dispose();
        var loaded = serializer().Deserialize<Kingmaker.UnitLogic.Buffs.Buff>(new Newtonsoft.Json.JsonTextReader(new System.IO.StringReader(text.ToString())));
        all.Insert(place, loaded); loaded.PostLoad(); loaded.TurnOn();
        table.Rider.Buffs.Call("UpdateNextEvent");
        return loaded;
    }

    [Scenario("The charge's effect written and read by the game's own serializer in the middle of its round, beside the same charge that is not saved: for the rider it lasts to the same moment; the animal that is ridden keeps its -2 as long, and one whose rider had dismounted before the save has none afterwards",
        "ridden, not saved", "ridden, loaded", "dismounted, not saved", "dismounted, loaded")]
    private static void LoadedEffect(string kind)
    {
        Begin("Smilodon", false, 8);
        int rider = Met(table.Rider), mount = Met(table.Mount);
        table.Cast(Order, enemy);
        table.Until(() => Lasts, 12, "the effect begins");
        var began = Now;
        table.Until(() => strikes.Of(table.Rider).Length > 0 && strikes.Of(table.Mount).Length > 0, 12, "both strike");
        table.Seconds(1);
        bool off = kind.StartsWith("dismounted"), loads = kind.EndsWith("loaded");
        ChargePaid(true, true);
        if (off) table.GetOff();
        table.Check(Met(table.Rider) == rider - 2 && Met(table.Mount) == mount - 2, "both have it before the save");
        var left = Left;
        if (loads)
        {
            var old = table.Rider.Buffs.Enumerable.Single(buff => buff.Blueprint == TheEffect);
            var effect = SavedAndLoaded(old);
            table.Check(!ReferenceEquals(effect, old) && old.IsDisposed && effect.Context != old.Context && table.Rider.Buffs.Enumerable.Single(buff => buff.Blueprint == TheEffect) == effect, "it is another effect, read from what was written");
            // The mod remembers the animal beside the effect; that is not saved.
            var store = AppDomain.CurrentDomain.GetAssemblies().Select(one => one.GetType("KingmakerMountedCombat.Integration.MountedChargeMountService")).First(one => one != null).GetField("carried", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
            store.GetType().GetMethod("Remove").Invoke(store, new object[] { table.Mount });
            table.Check(Math.Abs(Left - left) < 0.001, "the time left is the same: " + Left + " of " + left);
        }
        // From now to the end, frame by frame, and when each is free of it.
        double riderFree = 0, mountFree = 0, looked = Now;
        for (var end = Now + 8; Now < end; table.Frames(1))
        {
            int first = Met(table.Rider), other = Met(table.Mount);
            table.Check((first == rider || first == rider - 2) && (other == mount || other == mount - 2), "the whole -2 or nothing: " + first + ", " + other);
            table.Check(riderFree == 0 || first == rider, "gone for the rider"); table.Check(mountFree == 0 || other == mount, "gone for the animal");
            if (riderFree == 0 && first == rider) riderFree = Now; if (mountFree == 0 && other == mount) mountFree = Now;
        }
        Runner.Measured("the rider is free of the -2 after " + (riderFree - began).ToString("0.00") + " s, the animal after " + (mountFree - began).ToString("0.00") + " s; saved after " + (loads ? (6 - left).ToString("0.00") + " s" : "no time"));
        table.Check(Math.Abs(riderFree - began - 6) < 0.06, "one round for the rider, saved or not");
        table.Check(mountFree > 0 && mountFree == (off && loads ? looked : riderFree), "the animal: " + (mountFree - began));
        table.Check(!Lasts && strikes.Of(table.Mount).Count(one => one.Charge) == 1, "nothing is left");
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
        // With what else happens in the opening, in its order.
        public readonly List<string> Story = new List<string>();
        public Func<string> How = () => "";
        public void HandleUnitMakeOffensiveAction(UnitEntityData unit, UnitEntityData target) { All.Add(unit.UniqueId + ">" + target.UniqueId); Story.Add("told " + unit.UniqueId + ">" + target.UniqueId + How()); }
    }
    private static Notices notices;

    [Scenario("A Mounted Charge that opens the fight, with the game's own start of it: with the rider alone selected each strike is delivered once, however many notices the enemy gets; in turns hidden or invisible riders are seen when they ask for the fight, and the surprised enemy waits; in real time a hidden one when the ride begins, an invisible one after the blow; beside another selected unit it is refused in turns; a companion may strike first, and it is delivered all the same",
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
        var place = table.Mount.Position; var at = place; bool? seenAt = null; var surprise = false; var fight = TurnBased.Controllers.CombatController.IsInTurnBasedCombat();
        notices.How = () => (unseen() ? ", unseen" : "") + (((table.Mount.Position - place).magnitude > 0.05f ? ", on the way" : ", before the ride"));
        table.Cast(Order, enemy);
        table.Watch = () =>
        {
            if (seenAt == null && !unseen()) { seenAt = true; at = table.Mount.Position; if (parts[0] == "hidden" || parts[0] == "invisible") notices.Story.Add("seen" + notices.How()); }
            var turnsNow = Kingmaker.Game.Instance.TurnBasedCombatController;
            if (!surprise && turnsNow.Initialized && turnsNow.IsSurprised(enemy)) { surprise = true; notices.Story.Add("the enemy is surprised" + notices.How() + ", acting in the surprise round: " + string.Join(" ", new[] { table.Rider, table.Mount, companion, enemy }.Where(turnsNow.IsActingSurpriseCommands).Select(one => one.UniqueId).ToArray())); }
        };
        table.Seconds(turns ? 6 : 9);
        foreach (var line in Log("Mounted charge ")) Runner.Trace(line);
        Runner.Trace("NOTICES " + string.Join(" ", notices.All.ToArray()) + "; told " + string.Join("|", table.Warnings.ToArray()) + "; turn " + (table.Turn == null ? "none" : table.Turn.Unit.UniqueId) + "; seen after " + (at - place).magnitude);
        foreach (var one in notices.Story) Runner.Measured(one);
        int rider = strikes.Of(table.Rider).Count(one => !one.Reaction), mount = strikes.Of(table.Mount).Count(one => one.Charge);
        table.Check(rider <= 1 && mount <= 1, "no strike twice: rider " + rider + ", animal " + mount + ", notices " + notices.All.Count);
        table.Check(rider == 1 && mount == 1, "both strike");
        table.Check(pair.All(unit => strikes.Of(unit).Single(one => !one.Reaction).Charge) && strikes.All.All(one => one.By == enemy || one.On == enemy), "each with a blow of the charge, on its enemy");
        var first = strikes.Of(companion);
        table.Check(first.Length == (parts[0].StartsWith("a companion") ? 1 : 0) && first.All(one => !one.Charge && !one.Reaction && one.Die > 0), "the companion's own attack is thrown, once: " + first.Length);
        // The opener in its order. Who is told, and what was seen of the rider then.
        var unseenStill = parts[0] == "hidden" || parts[0] == "invisible";
        var expected = new List<string>();
        if (parts[0].StartsWith("a companion")) expected.AddRange(new[] { "Companion strikes, before the ride", "told Companion>Enemy, before the ride" });
        if (turns)
        {
            expected.Add("told Rider>Enemy" + (unseenStill ? ", unseen" : "") + ", before the ride"); if (unseenStill) expected.Add("seen, before the ride");
            expected.Add("the enemy is surprised, before the ride, acting in the surprise round: Rider");
        }
        else if (parts[0] == "hidden") expected.Add("seen, on the way");
        var veil = !turns && parts[0] == "invisible" ? ", unseen" : "";
        foreach (var name in new[] { "Mount", "Rider" }) { expected.Add(name + " charges" + veil + ", on the way"); expected.Add("told " + name + ">Enemy" + veil + ", on the way"); }
        if (veil != "") expected.Add("seen, on the way");
        table.Check(notices.Story.SequenceEqual(expected), "what happens, in its order: " + string.Join("|", notices.Story.ToArray()) + "; expected " + string.Join("|", expected.ToArray()));
        if (parts[0] == "hidden") table.Check((at - place).magnitude < 1, "seen when the ride begins: after " + (at - place).magnitude);
        if (unseenStill) table.Check(!unseen(), "and the rider is seen after it");
        // The game charges nobody for what opens a fight in real time, as its own attack of the companion shows; a strike that finds the fight open is charged.
        if (turns) ChargePaid(true, true);
        else
        {
            table.Check(Paid(table.Rider).Length == 0 && Paid(companion).Length == 0, "what opened the fight is free in real time");
            // The animal pays if the fight was open.
            ChargePaid(false, parts[0].StartsWith("a companion"));
        }
    }
}
