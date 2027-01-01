using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;

// A Paladin's Celestial Smite: the mod's own feature on its own Horse, in the game's own attack, statistics and damage rules. Every mark is made by
// the animal's own ability, ordered as a command and delivered by the game, and costs the one use a day.
static class Smite
{
    private const int HitDice = 7, Charisma = 2;

    // One attack as the rules saw it. Smite's part is what an attack of the same creature on an unmarked enemy does not have.
    internal sealed class Blow
    {
        public RuleAttackWithWeapon Rule;
        public int Statistics = int.MinValue, Rolled = int.MinValue;
        // The bonus of every part of the damage that was dealt: the weapon's own first. Null until the game dealt any.
        public int[] Parts;
        public int Dealt, Packets;
        public bool Hit => Rule.AttackRoll != null && Rule.AttackRoll.IsHit;
        public override string ToString() => Rule.Initiator.UniqueId + ">" + Rule.Target.UniqueId + " statistics " + Statistics + " roll " + Rolled + (Hit ? " hit" : " no hit") +
            " parts " + (Parts == null ? "none" : string.Join("+", Parts.Select(part => part.ToString()).ToArray())) + " dealt " + Dealt;
    }

    private sealed class Watch : IGlobalSubscriber, IGlobalRulebookHandler<RuleCalculateWeaponStats>, IGlobalRulebookHandler<RuleAttackRoll>, IGlobalRulebookHandler<RuleDealDamage>, IGlobalRulebookHandler<RuleAttackWithWeapon>, IGlobalRulebookHandler<RuleRollD20>
    {
        public readonly List<Blow> Blows = new List<Blow>();
        // What happens inside the next attack, and where in it. It is done once, however many attacks follow from it.
        public string Where; public Action Inside; public bool Fire;
        // Every d20 of an attack: it hits an enemy whose armor class is low and never threatens a critical hit.
        public int Die = 15;
        public void OnEventAboutToTrigger(RuleRollD20 evt) { evt.Override(Die); }
        public void OnEventDidTrigger(RuleRollD20 evt) { }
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
            blow.Packets++;
            At("its damage");
        }
    }

    internal static Table table;
    private static Watch watch;
    internal static UnitEntityData marked, other;
    private static UnitEntityData second;
    private static BlueprintFeature feature;
    private static BlueprintAbility ability;
    private static BlueprintAbilityResource uses;
    private static ItemEntityWeapon club;
    private static string natural;

    internal static void Begin()
    {
        Restart.Install(); // Neither sounds nor weapons in hands.
        table = new Table(false, "Horse", Stock.Register);
        // What a cast ability does is carried out by the game's own controller, once a frame.
        table.Watch = () => Game.Instance.AbilityExecutor.Tick();
        table.Frames(5);
        var service = table.World.Service("horseCompanion");
        feature = (BlueprintFeature)service.Get("divineMountSmite"); ability = (BlueprintAbility)service.Get("divineMountSmiteAbility"); uses = (BlueprintAbilityResource)service.Get("divineMountSmiteResource");
        table.Check(feature != null && ability != null && uses != null, "the mod registered its Smite");
        second = table.World.Animal("Second", 2, 6, Table.Mounts["Horse"][0], Table.Mounts["Horse"].Skip(1).ToArray());
        table.World.Join(second);
        marked = table.World.Enemy("Marked", 3, 0); other = table.World.Enemy("Other", 3, 3);
        Restart.Rolls rolls; Restart.Meet(table, marked, out rolls);
        other.Stats.HitPoints.BaseValue = 100000;
        foreach (var enemy in new[] { marked, other }) enemy.Descriptor.Alignment.Set(Alignment.NeutralEvil);
        foreach (var unit in new[] { other, second }) unit.View.Set("HandsEquipment", System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Kingmaker.View.Equipment.UnitViewHandsEquipment)));
        club = table.Rider.Body.PrimaryHand.Weapon;
        foreach (var animal in new[] { table.Mount, second })
        {
            animal.Descriptor.Progression.Set("CharacterLevel", HitDice);
            animal.Stats.Charisma.BaseValue = 10 + 2 * Charisma;
            animal.Descriptor.Progression.Features.AddFeature(feature);
            // As Table.Teach does for the rider: using an ability puts away what is in the hands.
            animal.View.Set("HandsEquipment", new Kingmaker.View.Equipment.UnitViewHandsEquipment(animal, null));
            foreach (var limb in animal.Body.AdditionalLimbs) Strikes(limb.Weapon);
            table.Check(animal.GetFirstWeapon() != null && animal.GetFirstWeapon() != club, "it strikes with a weapon of its own");
        }
        table.Check(Uses() == "1 1", "each has its one use: " + Uses());
        table.Check(table.Mount.Descriptor.Progression.CharacterLevel == HitDice && table.Mount.Stats.Charisma.Bonus == Charisma, "the Horse has its Hit Dice and a Charisma bonus");
        natural = Stats();
        watch = new Watch();
        EventBus.Subscribe(watch);
        table.Frames(2);
    }

    // A natural weapon of the stand-in animal gets what the rider's club got: plain damage, no projectile.
    private static void Strikes(ItemEntityWeapon weapon)
    {
        weapon.Blueprint.Type.Set("m_DamageType", new DamageTypeDescription()).Set("m_BaseDamage", new DiceFormula(1, DiceType.D4)).Set("m_CriticalRollEdge", 20);
        weapon.Blueprint.Set("m_DamageType", new DamageTypeDescription());
        foreach (var looks in new object[] { weapon.Blueprint.Get("m_VisualParameters"), weapon.Blueprint.Type.VisualParameters }) looks.Set("m_Projectiles", new BlueprintProjectile[0]);
    }
    private static int UsesOf(UnitEntityData animal) => animal.Descriptor.Resources.GetResourceAmount(uses);
    private static string Uses() => UsesOf(table.Mount) + " " + UsesOf(second);
    private static UnitEntityData[] Marked(UnitEntityData by) => new[] { marked, other }.Where(one => one.Descriptor.Buffs.Enumerable
        .Any(buff => buff.Blueprint.name == "DivineMountSmiteBuff" && buff.MaybeContext?.MaybeCaster == by)).ToArray();

    // The player's own way: the animal uses its ability on the enemy, and the game takes the use.
    internal static void Mark(UnitEntityData animal, UnitEntityData target)
    {
        var before = UsesOf(animal);
        var order = new UnitUseAbility(animal.Descriptor.Abilities.GetAbility(ability).Data, target);
        table.Gives(animal, order);
        table.Until(() => order.IsFinished && Marked(animal).Length > 0, 5, "the Smite is delivered");
        table.Check(order.Result == UnitCommand.ResultType.Success && Marked(animal).SequenceEqual(new[] { target }), target.UniqueId + " is the one that " + animal.UniqueId + " marked");
        table.Check(before == 1 && UsesOf(animal) == 0, "it cost the one use");
    }

    private static RuleAttackWithWeapon Attack(UnitEntityData by, UnitEntityData on, Action<RuleAttackWithWeapon> how = null)
    {
        var rule = new RuleAttackWithWeapon(by, on, by.GetFirstWeapon(), 0) { AutoCriticalThreat = false };
        how?.Invoke(rule);
        return Rulebook.Trigger(rule);
    }
    internal static Blow Last(UnitEntityData by, UnitEntityData on, Action<RuleAttackWithWeapon> how = null) { var rule = Attack(by, on, how); return watch.Blows.Single(blow => ReferenceEquals(blow.Rule, rule)); }

    // The numbers without Smite: the same creature against somebody it has not marked, with nothing else going on.
    internal static Blow Plain(UnitEntityData by) { var blow = Last(by, other); Runner.Measured("without Smite: " + blow); return blow; }

    internal static void Has(Blow blow, Blow plain, bool smite, string what)
    {
        Runner.Measured(what + ": " + blow);
        table.Check(blow.Hit && blow.Packets == 1 && blow.Parts != null && blow.Parts.Length > 0, what + ": it hits and deals its damage once: " + blow);
        table.Check(blow.Statistics - plain.Statistics == (smite ? HitDice : 0), what + ": " + (smite ? "the Hit Dice once" : "no bonus") + " in its own damage, not " + (blow.Statistics - plain.Statistics));
        table.Check(blow.Rolled - plain.Rolled == (smite ? Charisma : 0), what + ": " + (smite ? "the Charisma once" : "no bonus") + " on its own roll, not " + (blow.Rolled - plain.Rolled));
        // What was dealt, part by part, against the same animal's blow on an unmarked enemy.
        table.Check(blow.Parts.Length == plain.Parts.Length, what + ": as many parts as without Smite: " + blow + ", " + plain);
        table.Check(blow.Parts[0] - plain.Parts[0] == (smite ? HitDice : 0), what + ": the weapon's part carries " + (smite ? "the Hit Dice once" : "nothing of it") + ", not " + (blow.Parts[0] - plain.Parts[0]));
        table.Check(blow.Parts.Skip(1).SequenceEqual(plain.Parts.Skip(1)), what + ": no other part carries any of it: " + blow);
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
        var blow = Last(table.Mount, marked, rule => rule.AutoCriticalThreat = rule.AutoCriticalConfirmation = kind == "critical");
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
        "its roll, other", "its roll, mark", "its damage, other", "its damage, mark", "its end, other", "its end, mark", "its end, second animal", "its end, the other way round",
        "its roll, other, with fire", "its damage, other, with fire", "its damage, mark, with fire", "its end, other, with fire")]
    private static void Nested(string kind)
    {
        Begin();
        watch.Fire = kind.EndsWith(", with fire");
        if (watch.Fire) kind = kind.Substring(0, kind.LastIndexOf(','));
        var plain = Plain(table.Mount);
        table.Check(plain.Parts.Length == (watch.Fire ? 2 : 1), "the weapon's damage, and the fire where there is one: " + plain);
        Mark(table.Mount, marked);
        if (kind.EndsWith("second animal")) Mark(second, marked);
        var back = kind.EndsWith("the other way round");
        var by = kind.EndsWith("second animal") ? second : table.Mount;
        var on = kind.EndsWith("other") ? other : marked;
        watch.Where = kind.Substring(0, kind.IndexOf(','));
        Blow inner = null;
        watch.Inside = () => inner = Last(by, on);
        var outer = Last(table.Mount, back ? other : marked);
        table.Check(inner != null && !ReferenceEquals(inner, outer), "a second attack was made inside the first");
        Has(outer, plain, !back, "the outer attack");
        Has(inner, plain, on == marked, "the inner attack");
        Clean("after both");
        Has(Last(table.Mount, other), plain, false, "a later attack on the other");
        Has(Last(table.Mount, marked), plain, true, "a later attack on the mark");
    }

    private sealed class Broken : Exception { public Broken() : base("a broken reaction") { } }

    // The animal's own attack order, as the player gives it, for one blow.
    private static UnitAttack Order(UnitEntityData on) { var order = new UnitAttack(on) { CreatedByPlayer = true, IsSingleAttack = true }; table.Gives(table.Mount, order); return order; }

    [Scenario("A miss, a cancelled attack, and a reaction that fails inside the attack leave nothing behind, give no use back and take nothing from the next",
        "miss", "cancelled", "its roll", "its damage", "its end")]
    private static void Unwinds(string kind)
    {
        Begin();
        var plain = Plain(table.Mount);
        Mark(table.Mount, marked);
        var life = marked.HPLeft;
        if (kind == "miss")
        {
            marked.Stats.AC.BaseValue = 1000;
            var miss = Last(table.Mount, marked);
            marked.Stats.AC.BaseValue = 10;
            table.Check(!miss.Hit && miss.Packets == 0 && marked.HPLeft == life, "it misses and deals nothing: " + miss);
            Runner.Measured("the miss: " + miss);
            table.Check(miss.Rolled - plain.Rolled == Charisma, "its roll had the Charisma: " + miss);
        }
        else if (kind == "cancelled")
        {
            // The enemy leaves its reach, which earns it the horse's reaction: that is over before the order.
            table.Moves(marked, 16, 0);
            table.Seconds(1);
            life = marked.HPLeft;
            var blows = watch.Blows.Count;
            var order = Order(marked);
            table.Until(() => table.Mount.Position.x > 2, 5, "the animal is on its way to strike");
            table.Check(!order.IsFinished && !order.IsActed && watch.Blows.Count == blows, "and has not struck yet");
            table.Select(table.Mount);
            table.Stop();
            table.Seconds(3);
            table.Check(order.IsFinished && !order.IsActed && order.Result == UnitCommand.ResultType.Interrupt && table.Mount.Commands.Empty, "the player's Stop ends it: " + order.Result);
            table.Check(watch.Blows.Count == blows && marked.HPLeft == life, "no attack was made and nothing dealt");
            table.Moves(marked, table.Mount.Position.x + 2, table.Mount.Position.z);
        }
        else
        {
            watch.Where = kind;
            var broke = false;
            watch.Inside = () => { broke = true; throw new Broken(); };
            Has(Last(table.Mount, marked), plain, true, "the attack in which it fails");
            table.Check(broke, "the reaction failed");
            ErrorLog.Errors.RemoveAll(line => line.Contains("a broken reaction"));
        }
        Clean("after it");
        table.Check(Uses() == "0 1" && Marked(table.Mount).SequenceEqual(new[] { marked }), "the spent use stays spent and the mark stays: " + Uses());
        // The next is the animal's own attack order, carried out to its end.
        life = marked.HPLeft;
        var count = watch.Blows.Count;
        var next = Order(marked);
        table.Until(() => next.IsFinished, 10, "the next attack is over");
        var hits = watch.Blows.Skip(count).ToArray();
        table.Check(next.Result == UnitCommand.ResultType.Success && hits.Length == 1 && ReferenceEquals(hits[0].Rule, next.LastAttackRule), "it strikes once: " + next.Result + " " + hits.Length);
        Has(hits[0], plain, true, "the next attack on the mark");
        table.Check(life - marked.HPLeft == hits[0].Dealt, "the enemy lost that much");
        Has(Last(table.Mount, other), plain, false, "the next attack on the other");
        table.Check(Uses() == "0 1", "no attack spends or returns a use: " + Uses());
        Mark(second, other);
        table.Check(Uses() == "0 0", "the other animal's Smite costs its own use and no other: " + Uses());
        Has(Last(second, other), plain, true, "an independent Smite");
        Has(Last(second, marked), plain, false, "which does not reach the first one's mark");
        Has(Last(table.Mount, marked), plain, true, "and leaves the first one's as it was");
        Clean("at the end");
    }
}
