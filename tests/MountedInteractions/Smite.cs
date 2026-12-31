using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;

// A Paladin's Celestial Smite: the mod's own feature on its own Horse, in the game's own attack, statistics and damage rules.
static class Smite
{
    private const int HitDice = 7, Charisma = 2;

    // One attack as the rules saw it. Smite's part is what an attack of the same creature on an unmarked enemy does not have.
    private sealed class Blow
    {
        public RuleAttackWithWeapon Rule;
        public int Statistics = int.MinValue, Rolled = int.MinValue;
        // The bonus of every part of the damage that was dealt: the weapon's own first.
        public int[] Parts = new int[0];
        public int Dealt;
        public override string ToString() => Rule.Initiator.UniqueId + ">" + Rule.Target.UniqueId + " statistics " + Statistics + " roll " + Rolled + " parts " + string.Join("+", Parts.Select(part => part.ToString()).ToArray()) + " dealt " + Dealt;
    }

    private sealed class Watch : IGlobalSubscriber, IGlobalRulebookHandler<RuleCalculateWeaponStats>, IGlobalRulebookHandler<RuleAttackRoll>, IGlobalRulebookHandler<RuleDealDamage>, IGlobalRulebookHandler<RuleAttackWithWeapon>
    {
        public readonly List<Blow> Blows = new List<Blow>();
        // What happens inside the next attack, and where in it. It is done once, however many attacks follow from it.
        public string Where; public Action Inside; public bool Fire;
        private Blow Of(RuleAttackWithWeapon rule) => rule == null ? null : Blows.Single(blow => ReferenceEquals(blow.Rule, rule));
        private void At(string where) { if (where != Where || Inside == null) return; var now = Inside; Inside = null; now(); }
        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { Blows.Add(new Blow { Rule = evt }); }
        public void OnEventDidTrigger(RuleAttackWithWeapon evt) { At("its end"); }
        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt) { }
        public void OnEventDidTrigger(RuleCalculateWeaponStats evt)
        {
            if (evt.AttackWithWeapon == null) return;
            Of(evt.AttackWithWeapon).Statistics = evt.DamageDescription[0].Bonus;
            if (Fire) evt.DamageDescription.Add(new DamageDescription { Dice = new DiceFormula(1, DiceType.D6), TypeDescription = new DamageTypeDescription { Type = DamageType.Energy, Energy = DamageEnergyType.Fire } });
        }
        public void OnEventAboutToTrigger(RuleAttackRoll evt) { }
        public void OnEventDidTrigger(RuleAttackRoll evt)
        {
            if (evt.RuleAttackWithWeapon == null) return;
            Of(evt.RuleAttackWithWeapon).Rolled = evt.AttackBonus;
            At("its roll");
        }
        public void OnEventAboutToTrigger(RuleDealDamage evt) { }
        public void OnEventDidTrigger(RuleDealDamage evt)
        {
            var blow = Of(evt.AttackRoll?.RuleAttackWithWeapon);
            if (blow == null) return;
            blow.Parts = evt.DamageBundle.Select(part => part.Bonus).ToArray();
            blow.Dealt = evt.Damage;
            At("its damage");
        }
    }

    private static Table table;
    private static Watch watch;
    private static UnitEntityData marked, other, second;
    private static BlueprintFeature feature;
    private static ItemEntityWeapon club;
    private static string natural;

    private static void Begin()
    {
        Restart.Install(); // Neither sounds nor weapons in hands.
        table = new Table(false, "Horse", Stock.Register);
        table.Frames(5);
        feature = (BlueprintFeature)table.World.Service("horseCompanion").Get("divineMountSmite");
        table.Check(feature != null, "the mod registered its Smite");
        second = table.World.Animal("Second", 2, 6, Table.Mounts["Horse"][0], Table.Mounts["Horse"].Skip(1).ToArray());
        table.World.Join(second);
        marked = table.World.Enemy("Marked", 3, 0); other = table.World.Enemy("Other", 3, 3);
        Restart.Rolls rolls; Restart.Meet(table, marked, out rolls);
        other.Stats.HitPoints.BaseValue = 100000;
        foreach (var unit in new[] { other, second }) unit.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
        club = table.Rider.Body.PrimaryHand.Weapon;
        foreach (var animal in new[] { table.Mount, second })
        {
            animal.Descriptor.Progression.Set("CharacterLevel", HitDice);
            animal.Stats.Charisma.BaseValue = 10 + 2 * Charisma;
            animal.Descriptor.Progression.Features.AddFeature(feature);
        }
        table.Check(table.Mount.Descriptor.Progression.CharacterLevel == HitDice && table.Mount.Stats.Charisma.Bonus == Charisma, "the Horse has its Hit Dice and a Charisma bonus");
        natural = Stats();
        watch = new Watch();
        EventBus.Subscribe(watch);
        table.Frames(2);
    }

    private static object BonusOf(UnitEntityData animal)
    {
        foreach (var fact in animal.Descriptor.Progression.Features.RawFacts.Where(one => ReferenceEquals(one.Blueprint, feature)))
            foreach (var part in (System.Collections.IEnumerable)fact.Get("m_Components"))
                if (part.GetType().Name == "DivineMountSmiteBonus") return part;
        return null;
    }
    // What the ability does when it is delivered.
    private static void Mark(UnitEntityData animal, UnitEntityData target)
    {
        var bonus = BonusOf(animal);
        table.Check(bonus != null, "the Horse has the bonus");
        bonus.Call("BeginMark", target, new MechanicsContext(animal, animal.Descriptor, feature));
        table.Check(target.Descriptor.HasFact((BlueprintBuff)bonus.Get("Mark")), target.UniqueId + " is marked");
    }

    private static RuleAttackWithWeapon Attack(UnitEntityData by, UnitEntityData on, Action<RuleAttackWithWeapon> how = null)
    {
        var rule = new RuleAttackWithWeapon(by, on, club, 0) { AutoCriticalThreat = false };
        how?.Invoke(rule);
        return Rulebook.Trigger(rule);
    }
    private static Blow Last(UnitEntityData by, UnitEntityData on, Action<RuleAttackWithWeapon> how = null) { var rule = Attack(by, on, how); return watch.Blows.Single(blow => ReferenceEquals(blow.Rule, rule)); }

    // The numbers without Smite: the same creature against somebody it has not marked, with nothing else going on.
    private static Blow Plain(UnitEntityData by) { var blow = Last(by, other); Runner.Trace("plain " + blow); return blow; }

    private static void Has(Blow blow, Blow plain, bool smite, string what)
    {
        Runner.Trace(what + ": " + blow);
        table.Check(blow.Statistics - plain.Statistics == (smite ? HitDice : 0), what + ": " + (smite ? "the Hit Dice once" : "no bonus") + " in its own damage, not " + (blow.Statistics - plain.Statistics));
        if (!blow.Rule.AutoHit) // Such an attack has no roll.
            table.Check(blow.Rolled - plain.Rolled == (smite ? Charisma : 0), what + ": " + (smite ? "the Charisma once" : "no bonus") + " on its own roll, not " + (blow.Rolled - plain.Rolled));
        if (blow.Parts.Length > 0) table.Check(blow.Parts[0] == blow.Statistics && blow.Parts.Skip(1).All(part => part == 0), what + ": the weapon's part carries it and no other part does");
    }
    private static void Clean(string when)
    {
        table.Check(Stats() == natural, when + ": nothing is left on either animal: " + Stats() + ", at first " + natural);
    }
    // Additional damage and attack of both, a Large animal's -1 included.
    private static string Stats() => string.Join(" ", new[] { table.Mount, second }.Select(animal => (int)animal.Stats.AdditionalDamage + "/" + (int)animal.Stats.AdditionalAttackBonus).ToArray());

    [Scenario("Smite adds the Hit Dice and the Charisma to the smiting animal's own attacks on its own mark, and to no others", "ordinary", "with fire", "critical")]
    private static void Own(string kind)
    {
        Begin();
        watch.Fire = kind == "with fire";
        var plain = Plain(table.Mount); var riders = Plain(table.Rider);
        Has(Last(table.Mount, marked), plain, false, "not marked yet");
        Mark(table.Mount, marked);
        var blow = Last(table.Mount, marked, rule => { rule.AutoHit = kind != "ordinary"; if (kind == "critical") rule.AutoCriticalThreat = rule.AutoCriticalConfirmation = true; });
        Has(blow, plain, true, "on its mark");
        if (kind == "with fire") table.Check(blow.Parts.Length == 2, "the fire is a part of its own: " + blow);
        // Native doubles the weapon's part of a critical hit, its bonus included, as before.
        if (kind == "critical") table.Check(blow.Dealt >= 2 * blow.Statistics + 2, "the critical hit doubles it: " + blow);
        Has(Last(table.Mount, other), plain, false, "on another enemy");
        Has(Last(table.Rider, marked), riders, false, "the rider on the mark");
        Has(Last(second, marked), plain, false, "another smiting animal on somebody else's mark");
        Mark(second, marked);
        Has(Last(second, marked), plain, true, "the other animal on its own mark");
        Has(Last(table.Mount, marked), plain, true, "and the first one still");
        Clean("at the end");
    }

    [Scenario("An attack made inside a smiting attack has only what it earns itself",
        "its roll, other", "its roll, mark", "its damage, other", "its damage, mark", "its end, other", "its end, mark", "its end, second animal", "its end, the other way round")]
    private static void Nested(string kind)
    {
        Begin();
        var plain = Plain(table.Mount);
        Mark(table.Mount, marked);
        if (kind.EndsWith("second animal")) Mark(second, marked);
        var back = kind.EndsWith("the other way round");
        var by = kind.EndsWith("second animal") ? second : table.Mount;
        var on = kind.EndsWith("other") ? other : marked;
        watch.Where = kind.Substring(0, kind.IndexOf(','));
        Blow inner = null;
        watch.Inside = () => inner = Last(by, on);
        var outer = Last(table.Mount, back ? other : marked, rule => rule.AutoHit = watch.Where == "its damage");
        table.Check(inner != null, "a second attack was made inside the first");
        Has(outer, plain, !back, "the outer attack");
        Has(inner, plain, on == marked, "the inner attack");
        Clean("after both");
        Has(Last(table.Mount, other), plain, false, "a later attack on the other");
        Has(Last(table.Mount, marked), plain, true, "a later attack on the mark");
    }

    private sealed class Broken : Exception { public Broken() : base("a broken reaction") { } }

    [Scenario("A miss, and a reaction that fails inside the attack, leave nothing behind and take nothing from the next", "miss", "its roll", "its damage", "its end")]
    private static void Unwinds(string kind)
    {
        Begin();
        var plain = Plain(table.Mount);
        Mark(table.Mount, marked);
        if (kind == "miss") { marked.Stats.AC.BaseValue = 1000; Has(Last(table.Mount, marked), plain, true, "the miss"); marked.Stats.AC.BaseValue = 10; }
        else
        {
            watch.Where = kind;
            var broke = false;
            watch.Inside = () => { broke = true; throw new Broken(); };
            Attack(table.Mount, marked, rule => rule.AutoHit = kind == "its damage");
            table.Check(broke, "the reaction failed");
            ErrorLog.Errors.RemoveAll(line => line.Contains("a broken reaction"));
        }
        Clean("after it");
        Has(Last(table.Mount, other), plain, false, "the next attack on the other");
        Has(Last(table.Mount, marked), plain, true, "the next attack on the mark");
        Mark(second, other);
        Has(Last(second, other), plain, true, "an independent Smite");
        Has(Last(second, marked), plain, false, "which does not reach the first one's mark");
        Clean("at the end");
    }
}
