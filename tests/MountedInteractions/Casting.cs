using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using UnityEngine;

// A spell cast beside enemies, by the game's own cast command: who threatens the caster, the defensive casting roll, the attack of
// opportunity, the concentration roll after a wound, and what is paid.
static class Casting
{
    // How many reactions each enemy has a round, by Combat Reflexes as in Leaving: more than it may use, so that one asked twice would strike twice.
    private const int Reactions = 3;
    private sealed class Watch : IGlobalSubscriber, IGlobalRulebookHandler<RuleCheckCastingDefensively>, IGlobalRulebookHandler<RuleCheckConcentration>, IGlobalRulebookHandler<RuleCastSpell>, IGlobalRulebookHandler<RuleAttackRoll>, IGlobalRulebookHandler<RuleAttackWithWeapon>
    {
        public int Defensive, Wounded, Cast, Attacks; public bool Defends, Holds = true; public Action OnDefensive = () => { }; public readonly List<string> Rolls = new List<string>();
        private static void Roll(object rule, bool well) => rule.Set("Concentration", well ? 1000 : -1000);
        public void OnEventAboutToTrigger(RuleCheckCastingDefensively rule) { }
        public void OnEventDidTrigger(RuleCheckCastingDefensively rule) { Defensive++; Roll(rule, Defends); OnDefensive(); }
        public void OnEventAboutToTrigger(RuleCheckConcentration rule) { }
        public void OnEventDidTrigger(RuleCheckConcentration rule) { Wounded++; Roll(rule, Holds); }
        public void OnEventAboutToTrigger(RuleCastSpell rule) { }
        // A reaction always hits: every wound asks for concentration.
        public void OnEventAboutToTrigger(RuleAttackRoll rule) { if (rule.Initiator.UniqueId != "Rider") rule.AutoHit = true; }
        public void OnEventDidTrigger(RuleAttackRoll rule) { Rolls.Add(rule.Initiator.UniqueId + ">" + rule.Target.UniqueId + " " + rule.AttackType + " " + rule.Result); }
        public void OnEventDidTrigger(RuleCastSpell rule) { Cast++; }
        public void OnEventAboutToTrigger(RuleAttackWithWeapon rule) { }
        public void OnEventDidTrigger(RuleAttackWithWeapon rule) { if (rule.Initiator.UniqueId == "Rider" && rule.AttackRoll != null && rule.AttackRoll.AttackType == AttackType.Ranged && rule.AttackRoll.RuleAttackWithWeapon == rule) Attacks++; }
    }
    private static Table table => Leaving.table;
    private static UnitEntityData enemy => Leaving.enemy;
    private static Watch watch;

    private static bool rides, inTurns;
    private static void Begin(bool mounted, bool turns)
    {
        rides = mounted; inTurns = turns;
        Leaving.Begin(mounted, turns, false);
        var concentration = new Kingmaker.Controllers.UnitConcentrationController(); EventBus.Subscribe(concentration);
        var mode = table.World.Get("mode"); var all = ((Kingmaker.Controllers.IController[])mode.Get("m_Controllers")).ToList();
        all.Insert(all.FindIndex(one => one is UnitCombatEngagementController) + 1, concentration);
        // What a spell does once it is cast: its delivery and the roll of a ray.
        var executor = new Kingmaker.Controllers.AbilityExecutionController(); Game.Instance.Set("AbilityExecutor", executor);
        all.Insert(all.FindIndex(one => one is Kingmaker.Controllers.Units.UnitActionController) + 1, executor); mode.Set("m_Controllers", all.ToArray());
        // The one the game asks when a cast provokes is the one that ticks.
        Game.Instance.Set("CombatEngagementController", all.OfType<UnitCombatEngagementController>().Single());
        watch = new Watch(); EventBus.Subscribe(watch);
        Patch(typeof(UnitCombatState).GetMethod("AttackOfOpportunity"), null, nameof(Asks));
        table.Rider.Stats.HitPoints.BaseValue = enemy.Stats.HitPoints.BaseValue = 100000; Leaving.Reflexes(enemy);
        if (turns) { table.TurnOf(enemy); table.TurnOf(table.Rider); }
    }
    private static AbilityData Spell(string name, AbilityType type = AbilityType.Spell)
    {
        var spell = table.Teach(name, 30);
        spell.Blueprint.Animation = Kingmaker.Visual.Animation.Kingmaker.Actions.UnitAnimationActionCastSpell.CastAnimationStyle.Directional;
        spell.Blueprint.Type = type; spell.Blueprint.CanTargetSelf = true; spell.Blueprint.CanTargetEnemies = true;
        if (type != AbilityType.Spell) return spell;
        // Known in a spellbook of the game's own kind, with slots of the first level.
        var slots = table.World.Blueprint<BlueprintSpellsTable>(name + " slots"); slots.Levels = new[] { new SpellsLevelEntry { Count = new[] { 0, 9 } }, new SpellsLevelEntry { Count = new[] { 0, 9 } } };
        var kind = table.World.Blueprint<BlueprintSpellbook>(name + " book"); kind.SpellsPerDay = slots; kind.Spontaneous = true; kind.CastingAttribute = Kingmaker.EntitySystem.Stats.StatType.Charisma;
        kind.SpellList = table.World.Blueprint<BlueprintSpellList>(name + " list"); var first = new SpellLevelList(1); first.Spells.Add(spell.Blueprint); kind.SpellList.SpellsByLevel = new[] { first };
        table.Rider.Stats.Charisma.BaseValue = 14;
        book = table.Rider.Descriptor.DemandSpellbook(kind); book.Set("m_CasterLevelInternal", 1); ((int[])book.Get("m_SpontaneousSlots"))[1] = 9;
        book.AddKnown(1, spell.Blueprint);
        // No voice and no light around the hands here.
        var known = book.GetKnownSpells(1).Single(); known.SpellSource = SpellSource.None; return known;
    }
    private static Spellbook book;
    private static int Slots => book == null ? 0 : book.GetSpontaneousSlots(1);
    // A ray: what the game does for one without its flight, a ranged touch roll against the target once the spell is cast, with no weapon's attack behind it.
    private static AbilityData Ray()
    {
        var ray = Spell("ray"); var touch = ScriptableObject.CreateInstance<Kingmaker.UnitLogic.Abilities.Components.AbilityDeliverTouch>();
        touch.TouchWeapon = Leaving.Like(table.Rider.Body.PrimaryHand.Weapon.Blueprint, "ray", type => type.Set("m_AttackType", AttackType.RangedTouch)).Blueprint;
        ray.Blueprint.ComponentsArray = new Kingmaker.Blueprints.BlueprintComponent[] { touch };
        return ray;
    }
    // Every time the game asks somebody to react to the rider, and its answer; for each that reacts also what it has left at once and how long the game's own wait for new reactions still is.
    private static readonly List<string> asked = new List<string>(), spent = new List<string>();
    private static void Asks(UnitCombatState __instance, UnitEntityData target, bool simulate, bool __result)
    {
        if (simulate || target != table.Rider) return;
        asked.Add(__instance.Unit.UniqueId + (__result ? " strikes" : " does not"));
        if (__result) spent.Add(__instance.Unit.UniqueId + " " + __instance.AttackOfOpportunityCount + " left, " + __instance.Cooldown.AttackOfOpportunity.ToString("0.00") + " s");
    }
    // Cast on oneself, so that nothing is a roll against the enemy. Its gesture lasts three seconds here.
    private static UnitUseAbility Cast(AbilityData spell, Action onTheWay = null, UnitEntityData at = null)
    {
        Ready();
        var cast = new UnitUseAbility(spell, at ?? table.Rider);
        table.Gives(table.Rider, cast);
        table.Until(() => cast.IsStarted, 6, "the cast begins");
        cast.Set("m_PretendActTime", cast.TimeSinceStart + 3);
        onTheWay?.Invoke();
        table.Until(() => cast.IsFinished, 8, "the cast is over"); cost = Cost(); table.Frames(1); costAfter = Cost(); table.Frames(19);
        return cast;
    }
    private static readonly List<UnitEntityData> others = new List<UnitEntityData>();
    private static void Ready()
    {
        // Nothing is assigned here: in real time everybody waits until the game has given the reactions and the actions back, in turns each gets them at its own next turn.
        Func<bool> ready = () => foes.All(unit => Left(unit) == Reactions + " of " + Reactions + ", 0.00 s") && Actions(table.Rider) == Idle && (!rides || Actions(table.Mount) == Idle);
        if (inTurns) { table.Turn.ForceToEnd(); table.TurnOf(enemy); table.TurnOf(table.Rider); }
        else table.Until(ready, 12, "everybody has its reactions and actions again");
        table.Check(ready(), "each enemy may react " + Reactions + " times a round and has all of them, and rider and animal have their actions: " + string.Join("; ", foes.Select(unit => unit.UniqueId + " " + Left(unit)).ToArray()) + "; " + Actions(table.Rider) + "; " + Actions(table.Mount));
        watch.Defensive = watch.Wounded = watch.Cast = 0; watch.Attacks = 0; watch.Rolls.Clear(); asked.Clear(); spent.Clear(); Leaving.reactions.All.Clear();
        slotsBefore = Slots; cost = costAfter = null;
    }
    private const string Idle = "0.00/0.00/0.00";
    private static IEnumerable<UnitEntityData> foes => new[] { enemy }.Concat(others);
    private static string Left(UnitEntityData unit) => unit.CombatState.AttackOfOpportunityCount + " of " + unit.CombatState.AttackOfOpportunityPerRound + ", " + unit.CombatState.Cooldown.AttackOfOpportunity.ToString("0.00") + " s";
    // What the cast has cost when it is over and a moment later: the slot, and the standard, move and swift action of the rider and of the animal it rides, in seconds.
    private static int slotsBefore;
    private static string cost, costAfter;
    private static string Cost() => (slotsBefore - Slots) + " slot(s), rider " + Actions(table.Rider) + (rides ? ", animal " + Actions(table.Mount) : "");
    private static string Actions(UnitEntityData unit) { var paid = unit.CombatState.Cooldown; return string.Join("/", new[] { paid.StandardAction, paid.MoveAction, paid.SwiftAction }.Select(one => one.ToString("0.00")).ToArray()); }
    private static string Seen() => "defensive " + watch.Defensive + ", after a wound " + watch.Wounded + ", cast " + watch.Cast + ", reactions " + string.Join(" ", Leaving.reactions.All.ToArray()) +
        ", asked [" + string.Join("; ", asked.ToArray()) + "], spent [" + string.Join("; ", spent.ToArray()) + "], now [" + string.Join("; ", foes.Select(unit => unit.UniqueId + " " + Left(unit)).ToArray()) + "], rolls [" + string.Join("; ", watch.Rolls.ToArray()) + "]" +
        // Only a cast is measured for what it costs.
        (cost == null ? "" : ", paid " + cost + (costAfter == cost ? "" : ", then " + costAfter));
    // The very same for a rider and for the caster on foot. In turns a spell that is lost costs its action too; in real time the game charges the action when the spell is cast, and the six
    // seconds have run since it began. A slot is gone either way, once.
    private static void Costs(bool turns, bool lost, string when)
    {
        var due = "1 slot(s), rider " + (turns ? "6.00" : lost ? "0.00" : "2.90") + "/0.00/0.00" + (rides ? ", animal " + Idle : "");
        table.Check(cost == due, when + ": it costs " + due + ": " + Seen());
        table.Check(costAfter == (turns || lost ? due : due.Replace("2.90", "2.85")), when + ": and nothing more a moment later: " + Seen());
    }
    // Each enemy that struck was asked once, answered once and rolled once; those asked in vain are in the list too.
    private static void Asked(string when, params string[] due)
    {
        table.Check(asked.SequenceEqual(due), when + ": asked in this order [" + string.Join("; ", due) + "]: " + Seen());
        var strikes = due.Where(one => one.EndsWith(" strikes")).Select(one => one.Split(' ')[0]).ToArray();
        table.Check(watch.Rolls.Where(one => one.Contains(">Rider")).SequenceEqual(strikes.Select(one => one + ">Rider Melee Hit")), when + ": one finished roll for each that strikes: " + Seen());
        table.Check(Leaving.reactions.All.SequenceEqual(strikes.Select(one => one + ">Rider")), when + ": one reaction each: " + Seen());
        foreach (var unit in foes)
        {
            var count = strikes.Count(one => one == unit.UniqueId); var wait = unit.CombatState.Cooldown.AttackOfOpportunity;
            table.Check(unit.CombatState.AttackOfOpportunityCount == Reactions - count && unit.CombatState.AttackOfOpportunityPerRound == Reactions, when + ": " + unit.UniqueId + " has " + Left(unit) + ": " + Seen());
            // The game's wait of 5.4 seconds begins with the first reaction out of the full number, runs on through the next, and does not begin for one that did not react. Within one turn no time passes.
            var paid = spent.Where(one => one.StartsWith(unit.UniqueId + " ")).ToArray();
            table.Check(paid.Length == count && (count == 0 ? wait == 0 : paid[0] == unit.UniqueId + " " + (Reactions - 1) + " left, 5.40 s" && wait > 0 && wait <= 5.4f), when + ": its wait for new reactions: " + Seen());
            for (var next = 1; next < paid.Length; next++) table.Check(paid[next].StartsWith(unit.UniqueId + " " + (Reactions - 1 - next) + " left, ") && inTurns == (paid[next] == unit.UniqueId + " " + (Reactions - 1 - next) + " left, 5.40 s"), when + ": the next one does not begin it anew: " + Seen());
        }
    }
    // One arrow, and it was the game's own attack that rolled for it.
    private static void Arrow(string when, int due) => table.Check(watch.Rolls.Count(one => one.StartsWith("Rider>Enemy Ranged ")) == due && watch.Attacks == due, when + ": " + due + " arrow(s), each the one roll of a weapon's attack: " + Seen());

    // Where the enemy stands: behind the animal its body is nearer than the saddle, ahead of it the saddle.
    private static void Place(string where)
    {
        var ahead = where.StartsWith("only the saddle") || where.StartsWith("both");
        float body = Leaving.Reach(enemy, table.Mount), seat = Leaving.Reach(enemy, table.Rider);
        var middle = table.Mount.Position;
        table.Mount.Orientation = 90; table.Mount.View.transform.rotation = Quaternion.Euler(0, 90, 0); table.Frames(3);
        var x = where.StartsWith("only the saddle") ? middle.x + body + 0.03f : where.StartsWith("only the animal") ? middle.x - body + 0.2f : ahead ? table.Rider.Position.x + seat - 0.3f : middle.x - body - 1;
        Leaving.Stand(enemy, new Vector3(x, 0, middle.z)); table.Frames(4);
        bool rider = enemy.CombatState.IsEngage(table.Rider), mount = enemy.CombatState.IsEngage(table.Mount);
        table.Check(rider == ahead && mount == (where.StartsWith("both") || where.StartsWith("only the animal")), "the enemy reaches " + where + ": rider " + rider + ", animal " + mount);
    }

    [Scenario("A spell cast in an enemy's reach asks for defensive casting; failing it gives the enemy one attack on the caster, and the wound asks for concentration. It is the same when the enemy reaches only the pair's animal, and as on foot; out of reach nothing is asked",
        "both, real time", "both, turns", "only the saddle, real time", "only the saddle, turns", "only the animal, real time", "only the animal, turns", "nobody, real time", "nobody, turns", "on foot, real time", "on foot, turns", "on foot out of reach, real time")]
    private static void InReach(string kind)
    {
        var foot = kind.StartsWith("on foot"); var turns = kind.EndsWith("turns");
        Begin(!foot, turns);
        if (foot) { Leaving.Stand(enemy, table.Rider.Position + new Vector3(Leaving.Reach(enemy, table.Rider) + (kind.Contains("out of") ? 1 : -0.2f), 0, 0)); table.Frames(4); }
        else Place(kind);
        var due = kind.StartsWith("nobody") || kind.Contains("out of") ? 0 : 1;
        var spell = Spell("spell");
        foreach (var dice in new[] { "defends", "is struck and holds", "is struck and loses it" })
        {
            watch.Defends = dice == "defends"; watch.Holds = dice != "is struck and loses it";
            var cast = Cast(spell); Runner.Measured("CAST " + kind + ", " + dice + ": " + Seen() + ", " + cast.Result);
            table.Check(watch.Defensive == due, dice + ": defensive casting is asked " + due + " time(s): " + Seen());
            var struck = watch.Defends ? 0 : due;
            table.Check(Leaving.reactions.Of(enemy, table.Rider) == struck && Leaving.reactions.All.Count == struck, dice + ": attacks on the caster: " + Seen());
            table.Check(watch.Wounded == struck, dice + ": the wound asks for concentration: " + Seen());
            table.Check(watch.Cast == (struck == 1 && !watch.Holds ? 0 : 1), dice + ": the spell: " + Seen());
            Costs(turns, struck == 1 && !watch.Holds, dice); Asked(dice, struck == 1 ? new[] { "Enemy strikes" } : new string[0]);
        }
    }

    [Scenario("A bow shot, a ray and a spell that is no ray, from the same place: each provokes whoever threatens the rider at the saddle or at the animal, a ray once by its cast and once more by its roll as on foot, but not that second time an enemy at the animal only",
        "both, real time", "both, turns", "only the saddle, real time", "only the saddle, turns", "only the animal, real time", "only the animal, turns", "nobody, real time", "nobody, turns", "on foot, real time", "on foot, turns", "on foot out of reach, real time",
        "both, the rider unseen, real time", "both, the animal unseen, real time", "only the saddle, the rider unseen, real time", "only the saddle, the animal unseen, real time", "only the animal, the rider unseen, real time", "only the animal, the animal unseen, real time", "on foot, the rider unseen, real time")]
    private static void AllThree(string kind)
    {
        var foot = kind.StartsWith("on foot"); var turns = kind.EndsWith("turns");
        Patch(typeof(UnitEntityData).GetMethod("HasLOS", new[] { typeof(UnitEntityData) }), nameof(Sees));
        Begin(!foot, turns);
        if (foot) { Leaving.Stand(enemy, table.Rider.Position + new Vector3(Leaving.Reach(enemy, table.Rider) + (kind.Contains("out of") ? 1 : -0.2f), 0, 0)); table.Frames(4); }
        else Place(kind);
        if (kind.Contains("rider unseen")) hidden.Add("Enemy>Rider");
        if (kind.Contains("animal unseen")) hidden.Add("Enemy>Mount");
        table.Frames(4);
        // At the saddle the game itself counts the enemy, at the animal only the mod does.
        var saddle = !kind.Contains("rider unseen") && !kind.Contains("out of") && (foot || kind.StartsWith("both") || kind.StartsWith("only the saddle"));
        var animal = !kind.Contains("unseen") && kind.StartsWith("only the animal");
        int threat = saddle || animal ? 1 : 0, roll = saddle ? 1 : 0;
        Func<int, string[]> strikes = count => Enumerable.Repeat("Enemy strikes", count).ToArray();
        Ready(); Shoots(false); table.Frames(30); Runner.Measured("SHOT " + kind + ": " + Seen()); Arrow("a shot", 1); Asked("a shot", strikes(threat));
        var ray = Ray(); var rays = book; var spell = Spell("no ray"); var spells = book;
        foreach (var dice in new[] { "defended", "struck", "struck and lost" }) foreach (var one in new[] { ray, spell })
        {
            book = one == ray ? rays : spells; watch.Defends = dice == "defended"; watch.Holds = dice != "struck and lost";
            var cast = Cast(one, null, enemy); var what = (one == ray ? "a ray, " : "a spell, ") + dice; Runner.Measured("CAST " + kind + ", " + what + ": " + Seen() + ", " + cast.Result);
            table.Check(saddle == (enemy.CombatState.IsEngage(table.Rider)) , what + ": the enemy still stands as before");
            int struck = dice == "defended" ? 0 : threat; var lost = struck == 1 && !watch.Holds;
            table.Check(watch.Defensive == threat && watch.Wounded == struck && watch.Cast == (lost ? 0 : 1), what + ": the rolls of the cast: " + Seen());
            table.Check(watch.Rolls.Count(roller => roller.StartsWith("Rider>Enemy RangedTouch")) == (one == ray && !lost ? 1 : 0), what + ": the ray's own roll: " + Seen());
            Asked(what, strikes(struck + (one == ray && !lost ? roll : 0))); Costs(turns, lost, what);
        }
    }

    [Scenario("Three enemies, the first of which a condition keeps from reacting, with all its reactions left: all are asked once, those the game itself counts first and in its own order, then those at the animal; an arrow in the same moment asks nobody twice, a ray's roll asks those at the saddle again",
        "a spell", "a spell and an arrow", "a ray", "the first at the animal, a spell", "the first at the animal, a spell and an arrow", "on foot, a spell", "on foot, a spell and an arrow", "on foot, a ray")]
    private static void Three(string kind)
    {
        var foot = kind.StartsWith("on foot, "); var firstAtAnimal = kind.StartsWith("the first at the animal");
        Begin(!foot, false);
        var second = Leaving.Another("Second", enemy, enemy.Position + new Vector3(0, 0, 6)); var third = Leaving.Another("Third", enemy, enemy.Position + new Vector3(0, 0, -6)); others.Add(second); others.Add(third); Leaving.Reflexes(second); Leaving.Reflexes(third);
        if (!foot) { table.Mount.Orientation = 90; table.Mount.View.transform.rotation = Quaternion.Euler(0, 90, 0); table.Frames(3); }
        Action<UnitEntityData, float> atSaddle = (unit, aside) => Leaving.Stand(unit, table.Rider.Position + Quaternion.Euler(0, aside, 0) * new Vector3(Leaving.Reach(unit, table.Rider) - 0.3f, 0, 0));
        // One after the other, so that the game's own order is known.
        if (firstAtAnimal) Behind(true, enemy); else atSaddle(enemy, -40); table.Frames(4);
        atSaddle(second, 40); table.Frames(4);
        if (foot) Leaving.Stand(third, table.Rider.Position + new Vector3(0.2f - Leaving.Reach(third, table.Rider), 0, 0)); else Behind(true, third, firstAtAnimal ? 50 : 0); table.Frames(4);
        table.Check(foot || !third.CombatState.IsEngage(table.Rider) && third.CombatState.IsEngage(table.Mount), "the third reaches the animal only");
        table.Check(second.CombatState.IsEngage(table.Rider) && enemy.CombatState.IsEngage(table.Rider) != firstAtAnimal, "the others stand where they should");
        table.Until(() => second.CombatState.CanActInCombat && third.CombatState.CanActInCombat, 12, "their initiative has passed");
        enemy.Descriptor.State.AddCondition(UnitCondition.DisableAttacksOfOpportunity);
        watch.Defends = false; watch.Holds = true; var ray = kind.EndsWith("a ray"); var one = ray ? Ray() : Spell("spell");
        if (kind.EndsWith("an arrow")) watch.OnDefensive = () => Shoots(false);
        var cast = Cast(one, null, ray ? enemy : null); Runner.Measured("CAST " + kind + ": " + Seen() + ", " + cast.Result);
        // The game's own first, whoever came first; on foot all are its own.
        var due = firstAtAnimal ? new[] { "Second strikes", "Enemy does not", "Third strikes" } : new[] { "Enemy does not", "Second strikes", "Third strikes" };
        if (ray) due = due.Concat(foot ? due : due.Take(2)).ToArray();
        Arrow(kind, kind.EndsWith("an arrow") ? 1 : 0); Asked(kind, due); Costs(false, false, kind);
        table.Check(watch.Defensive == 1 && watch.Wounded == 2 && watch.Cast == 1, "one defensive roll, two wounds: " + Seen());
    }

    private static bool vetoes, vetoed;
    private static bool Vetoes(UnitEntityData unit) { if (!vetoes) return true; vetoes = false; vetoed = true; return false; }

    // The game's queue holds a unit once, whatever put it there. If the rider is in it already, a cast that another mod then keeps out looks exactly like one that the game accepted: the last two
    // cases differ in nothing that can be read afterwards. The mod takes both for a cast, so that the legitimate one is not lost; no installed mod does this.
    [Scenario("Another mod keeps a cast out of the game's queue, and the rider gets up in the same moment: an enemy at the animal only, who has no part in the getting up, does not strike if that comes second. If it comes first, the cast that was kept out cannot be told from one that was not, and the enemy strikes once (named in the document)",
        "kept out, then gets up", "gets up, then kept out", "gets up, then a cast that is not kept out")]
    private static void KeptOut(string kind)
    {
        Begin(true, false); Place("only the animal"); var spell = Spell("spell"); var got = 0;
        var controller = Game.Instance.CombatEngagementController; Patch(typeof(UnitCombatEngagementController).GetMethod("ProvokeAttackOfOpportunity"), nameof(Vetoes));
        // Before the next tick, in which the queue is read.
        var first = kind.StartsWith("gets up"); var keeps = !kind.EndsWith("is not kept out");
        watch.OnDefensive = () => { if (first) controller.HandleUnitWillGetUp(table.Rider); vetoes = keeps; };
        table.Watch = () => { if (!vetoed) return; vetoed = false; got++; if (!first) controller.HandleUnitWillGetUp(table.Rider); };
        Cast(spell); Runner.Measured("CAST " + kind + ": " + Seen());
        table.Check(got == (keeps ? 1 : 0), "the other mod kept the cast out " + got + " time(s)");
        Asked(kind, first ? new[] { "Enemy strikes" } : new string[0]);
    }

    [Scenario("Counterstrike, a reaction to a cast that was defended: the game asks those it counts at the saddle. An enemy at the animal only is left out, which the mod does not change (named as open in the document)",
        "both", "only the saddle", "only the animal", "on foot")]
    private static void Counterstrike(string kind)
    {
        var foot = kind == "on foot"; Begin(!foot, false); EventBus.Subscribe(new MagusController());
        if (foot) { Behind(false, enemy); table.Frames(4); } else Place(kind);
        enemy.Descriptor.Ensure<Kingmaker.UnitLogic.Parts.UnitPartMagus>().Counterstrike.Retain();
        watch.Defends = true; Cast(Spell("spell")); Runner.Measured("CAST " + kind + ", against Counterstrike: " + Seen());
        table.Check(watch.Defensive == 1, "the cast is defended: " + Seen()); Asked(kind, kind == "only the animal" ? new string[0] : new[] { "Enemy strikes" });
    }

    private static readonly HashSet<string> hidden = new HashSet<string>();
    private static bool Sees(UnitEntityData __instance, UnitEntityData other, ref bool __result)
    {
        if (!hidden.Contains(__instance.UniqueId + ">" + other.UniqueId)) return true;
        __result = false; return false;
    }
    private static bool breaks;
    private static void Breaks() { if (breaks) throw new InvalidOperationException(Table.AFault); }
    private static void Patch(System.Reflection.MethodBase native, string before, string after = null) => Harmony12.HarmonyInstance.Create("kmc.tests.casting").Patch(native, Hook(before), Hook(after));
    private static Harmony12.HarmonyMethod Hook(string stand) => stand == null ? null : new Harmony12.HarmonyMethod(typeof(Casting).GetMethod(stand, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic));

    private static void OnlyTheFault()
    {
        table.Check(ErrorLog.Errors.Count > 0 && ErrorLog.Errors.All(one => one.Contains(Table.AFault)), "the game reported the other mod's fault and nothing else"); ErrorLog.Errors.Clear();
    }

    // Behind the animal, where only the animal is in reach, and as far from the archer or caster on foot as that body is.
    private static void Behind(bool mounted, UnitEntityData unit, float aside = 0)
    {
        if (!mounted) { Leaving.Stand(unit, table.Rider.Position + Quaternion.Euler(0, aside, 0) * new Vector3(0.2f - Leaving.Reach(unit, table.Rider), 0, 0)); return; }
        table.Mount.Orientation = 90; table.Mount.View.transform.rotation = Quaternion.Euler(0, 90, 0);
        Leaving.Stand(unit, table.Mount.Position + Quaternion.Euler(0, aside, 0) * new Vector3(0.2f - Leaving.Reach(unit, table.Mount), 0, 0));
    }
    // An arrow: the game's own attack with a weapon, which makes its roll itself. A ray's roll has no weapon's attack behind it in the game either (AbilityDeliverTouch).
    private static void Shoots(bool ray)
    {
        var bow = Leaving.Like(table.Rider.Body.PrimaryHand.Weapon.Blueprint, "missile", type => type.Set("m_AttackType", ray ? AttackType.RangedTouch : AttackType.Ranged));
        if (ray) Rulebook.Trigger(new RuleAttackRoll(table.Rider, enemy, bow, 0)); else Rulebook.Trigger(new RuleAttackWithWeapon(table.Rider, enemy, bow, 0));
    }

    [Scenario("Beside an enemy that reaches only the animal the game's own exceptions hold, each enemy strikes once, and a shot in the same moment adds nothing; in brackets where this differs from the caster on foot",
        "a supernatural ability", "a swift spell", "the enemy does not see the rider", "the enemy does not see the animal", "two enemies", "two enemies, a condition keeps the first from reacting", "a shot in the same moment",
        "a shot alone", "a ray's roll alone", "the enemy leaves before the check", "a refresh breaks off", "a refresh broke off before",
        "on foot, a supernatural ability", "on foot, a swift spell", "on foot, the enemy does not see the rider", "on foot, two enemies", "on foot, two enemies, a condition keeps the first from reacting", "on foot, a shot in the same moment",
        "on foot, a shot alone", "on foot, a ray's roll alone", "on foot, the enemy leaves before the check")]
    private static void Exceptions(string kind)
    {
        var foot = kind.StartsWith("on foot, "); if (foot) kind = kind.Substring(9);
        Patch(typeof(UnitEntityData).GetMethod("HasLOS", new[] { typeof(UnitEntityData) }), nameof(Sees));
        Begin(!foot, false);
        var second = kind.StartsWith("two") ? Leaving.Another("Other", enemy, enemy.Position + new Vector3(0, 0, 6)) : null;
        if (second != null) { Behind(!foot, second, 50); others.Add(second); Leaving.Reflexes(second); }
        if (kind.Contains("see the rider")) hidden.Add("Enemy>Rider");
        if (kind.Contains("see the animal")) hidden.Add("Enemy>Mount");
        Behind(!foot, enemy); table.Frames(4);
        table.Check(foot || !enemy.CombatState.IsEngage(table.Rider), "the enemy does not reach the saddle");
        int asked = 1, struck = 1, wounded = 1;
        if (kind.Contains("supernatural") || kind.Contains("swift") || kind.Contains("does not see") || kind.Contains("leaves")) asked = struck = wounded = 0;
        if (kind == "two enemies") struck = wounded = 2;
        var spell = Spell("spell", kind.Contains("supernatural") ? AbilityType.Supernatural : AbilityType.Spell);
        if (kind.Contains("swift")) spell.Blueprint.ActionType = UnitCommand.CommandType.Swift;
        watch.Defends = false; watch.Holds = true;
        if (kind.EndsWith("alone"))
        {
            Ready();
            var ray = kind.StartsWith("a ray"); Shoots(ray); table.Frames(30);
            // On foot a ray provokes once more when it is rolled. Mounted it provokes by its cast alone: no second chance is added for it.
            var due = ray && !foot ? 0 : 1;
            Runner.Measured("SHOT " + (foot ? "on foot, " : "") + kind + ": " + Seen()); Arrow(kind, ray ? 0 : 1); Asked(kind, Enumerable.Repeat("Enemy strikes", due).ToArray());
            table.Check(watch.Rolls.Count(one => one.StartsWith("Rider>Enemy RangedTouch ")) == (ray ? 1 : 0), "the ray's own roll: " + Seen());
            return;
        }
        if (kind.Contains("same moment")) watch.OnDefensive = () => Shoots(false);
        if (kind == "a refresh broke off before")
        {
            Patch(typeof(UnitCombatEngagementController).GetMethod("TickUnit", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic), nameof(Breaks));
            breaks = true; table.Frames(3); breaks = false; table.Frames(2); OnlyTheFault();
        }
        var cast = Cast(spell, () =>
        {
            if (kind.Contains("keeps the first")) enemy.Descriptor.State.AddCondition(UnitCondition.DisableAttacksOfOpportunity);
            if (kind.Contains("leaves")) { Leaving.Stand(enemy, enemy.Position + new Vector3(-6, 0, 0)); }
            if (kind != "a refresh breaks off") return;
            Patch(typeof(UnitCombatEngagementController).GetMethod("TickUnit", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic), nameof(Breaks));
            breaks = true; table.Seconds(1.5); breaks = false; table.Frames(2); OnlyTheFault();
        });
        // While the game's own refresh fails, nobody vouches for who is at the body: the game's own answer stands.
        if (kind == "a refresh breaks off") asked = struck = wounded = 0;
        Runner.Measured("CAST " + (foot ? "on foot, " : "") + kind + ": " + Seen() + ", " + cast.Result);
        table.Check(watch.Defensive == asked, "defensive casting is asked " + asked + " time(s): " + Seen());
        // The blows for the leaving itself are another matter (Leaving).
        if (kind.Contains("leaves")) return;
        var blows = Leaving.reactions.All;
        table.Check(blows.Count == struck && blows.Distinct().Count() == struck && blows.All(one => one.EndsWith(">Rider")), "each enemy strikes the caster once at most: " + Seen());
        // Two enemies stand alike; the game asks the one it has counted first.
        Asked(kind, struck == 0 ? new string[0] : second == null ? new[] { "Enemy strikes" } : new[] { kind.Contains("keeps the first") ? "Enemy does not" : "Enemy strikes", "Other strikes" }); Arrow(kind, kind.Contains("same moment") ? 1 : 0);
        table.Check(watch.Wounded == wounded && watch.Cast == 1, "wounds and the cast: " + Seen());
        table.Check(kind.Contains("swift") || Table.Standard(table.Rider) > 0, "the cast is paid");
        table.Check(Table.Standard(table.Mount) == 0, "by the rider alone");
    }
}
