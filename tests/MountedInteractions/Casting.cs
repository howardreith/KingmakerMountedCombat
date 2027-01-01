using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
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
    private sealed class Watch : IGlobalSubscriber, IGlobalRulebookHandler<RuleCheckCastingDefensively>, IGlobalRulebookHandler<RuleCheckConcentration>, IGlobalRulebookHandler<RuleCastSpell>, IGlobalRulebookHandler<RuleAttackRoll>
    {
        public int Defensive, Wounded, Cast; public bool Defends, Holds = true; public Action OnDefensive = () => { };
        private static void Roll(object rule, bool well) => rule.Set("Concentration", well ? 1000 : -1000);
        public void OnEventAboutToTrigger(RuleCheckCastingDefensively rule) { }
        public void OnEventDidTrigger(RuleCheckCastingDefensively rule) { Defensive++; Roll(rule, Defends); OnDefensive(); }
        public void OnEventAboutToTrigger(RuleCheckConcentration rule) { }
        public void OnEventDidTrigger(RuleCheckConcentration rule) { Wounded++; Roll(rule, Holds); }
        public void OnEventAboutToTrigger(RuleCastSpell rule) { }
        // A reaction always hits: every wound asks for concentration.
        public void OnEventAboutToTrigger(RuleAttackRoll rule) { if (rule.Initiator.UniqueId != "Rider") rule.AutoHit = true; }
        public void OnEventDidTrigger(RuleAttackRoll rule) { }
        public void OnEventDidTrigger(RuleCastSpell rule) { Cast++; }
    }
    private static Table table => Leaving.table;
    private static UnitEntityData enemy => Leaving.enemy;
    private static Watch watch;

    private static void Begin(bool mounted, bool turns)
    {
        Leaving.Begin(mounted, turns, false);
        var concentration = new Kingmaker.Controllers.UnitConcentrationController(); EventBus.Subscribe(concentration);
        var mode = table.World.Get("mode"); var all = ((Kingmaker.Controllers.IController[])mode.Get("m_Controllers")).ToList();
        all.Insert(all.FindIndex(one => one is UnitCombatEngagementController) + 1, concentration); mode.Set("m_Controllers", all.ToArray());
        // The one the game asks when a cast provokes is the one that ticks.
        Game.Instance.Set("CombatEngagementController", all.OfType<UnitCombatEngagementController>().Single());
        watch = new Watch(); EventBus.Subscribe(watch);
        table.Rider.Stats.HitPoints.BaseValue = 100000;
        if (turns) { table.TurnOf(enemy); table.TurnOf(table.Rider); }
    }
    private static AbilityData Spell(string name, AbilityType type = AbilityType.Spell)
    {
        var spell = table.Teach(name, 30);
        spell.Blueprint.Animation = Kingmaker.Visual.Animation.Kingmaker.Actions.UnitAnimationActionCastSpell.CastAnimationStyle.Directional;
        spell.Blueprint.Type = type; spell.Blueprint.CanTargetSelf = true; spell.Blueprint.CanTargetEnemies = true;
        return spell;
    }
    // Cast on oneself, so that nothing is a roll against the enemy. Its gesture lasts three seconds here.
    private static UnitUseAbility Cast(AbilityData spell, Action onTheWay = null)
    {
        watch.Defensive = watch.Wounded = watch.Cast = 0; Leaving.reactions.All.Clear();
        foreach (var unit in new[] { table.Rider, table.Mount, enemy }) unit.CombatState.AttackOfOpportunityCount = 1;
        table.Rider.CombatState.Cooldown.StandardAction = 0;
        var cast = new UnitUseAbility(spell, table.Rider);
        table.Gives(table.Rider, cast);
        table.Until(() => cast.IsStarted, 6, "the cast begins");
        cast.Set("m_PretendActTime", cast.TimeSinceStart + 3);
        onTheWay?.Invoke();
        table.Until(() => cast.IsFinished, 8, "the cast is over"); table.Frames(20);
        return cast;
    }
    private static string Seen() => "defensive " + watch.Defensive + ", after a wound " + watch.Wounded + ", cast " + watch.Cast + ", reactions " + string.Join(" ", Leaving.reactions.All.ToArray()) +
        ", left " + enemy.CombatState.AttackOfOpportunityCount;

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
            if (turns && dice != "defends") { table.Turn.ForceToEnd(); table.TurnOf(enemy); table.TurnOf(table.Rider); }
            watch.Defends = dice == "defends"; watch.Holds = dice != "is struck and loses it";
            var cast = Cast(spell); Runner.Measured("CAST " + kind + ", " + dice + ": " + Seen() + ", " + cast.Result);
            table.Check(watch.Defensive == due, dice + ": defensive casting is asked " + due + " time(s): " + Seen());
            var struck = watch.Defends ? 0 : due;
            table.Check(Leaving.reactions.Of(enemy, table.Rider) == struck && Leaving.reactions.All.Count == struck, dice + ": attacks on the caster: " + Seen());
            table.Check(enemy.CombatState.AttackOfOpportunityCount == 1 - struck, dice + ": and paid: " + Seen());
            table.Check(watch.Wounded == struck, dice + ": the wound asks for concentration: " + Seen());
            table.Check(watch.Cast == (struck == 1 && !watch.Holds ? 0 : 1), dice + ": the spell: " + Seen());
        }
    }

    private static readonly HashSet<string> hidden = new HashSet<string>();
    private static bool Sees(UnitEntityData __instance, UnitEntityData other, ref bool __result)
    {
        if (!hidden.Contains(__instance.UniqueId + ">" + other.UniqueId)) return true;
        __result = false; return false;
    }
    private static bool breaks;
    private static void Breaks() { if (breaks) throw new InvalidOperationException(Table.AFault); }
    private static void Patch(System.Reflection.MethodBase native, string stand) => Harmony12.HarmonyInstance.Create("kmc.tests.casting").Patch(native,
        new Harmony12.HarmonyMethod(typeof(Casting).GetMethod(stand, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)));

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
    // An arrow, or a ray: the roll as the game makes it, with a weapon's attack behind it or without.
    private static void Shoots(bool ray)
    {
        var bow = Leaving.Like(table.Rider.Body.PrimaryHand.Weapon.Blueprint, "missile", type => type.Set("m_AttackType", ray ? AttackType.RangedTouch : AttackType.Ranged));
        var roll = new RuleAttackRoll(table.Rider, enemy, bow, 0);
        if (!ray) roll.RuleAttackWithWeapon = new RuleAttackWithWeapon(table.Rider, enemy, bow, 0);
        Rulebook.Trigger(roll);
    }

    [Scenario("Beside an enemy that reaches only the animal the game's own exceptions hold, each enemy strikes once, and a shot in the same moment adds nothing; in brackets where this differs from the caster on foot",
        "a potion's kind of ability", "a swift spell", "the enemy does not see the rider", "the enemy does not see the animal", "two enemies", "two enemies, the first has no reaction left", "a shot in the same moment",
        "a shot alone", "a ray alone", "the enemy leaves before the check", "a refresh breaks off", "a refresh broke off before",
        "on foot, a potion's kind of ability", "on foot, a swift spell", "on foot, the enemy does not see the rider", "on foot, two enemies", "on foot, two enemies, the first has no reaction left", "on foot, a shot in the same moment",
        "on foot, a shot alone", "on foot, a ray alone", "on foot, the enemy leaves before the check")]
    private static void Exceptions(string kind)
    {
        var foot = kind.StartsWith("on foot, "); if (foot) kind = kind.Substring(9);
        Patch(typeof(UnitEntityData).GetMethod("HasLOS", new[] { typeof(UnitEntityData) }), nameof(Sees));
        Begin(!foot, false);
        var second = kind.StartsWith("two") ? Leaving.Another("Other", enemy, enemy.Position + new Vector3(0, 0, 6)) : null;
        if (second != null) Behind(!foot, second, 50);
        if (kind.Contains("see the rider")) hidden.Add("Enemy>Rider");
        if (kind.Contains("see the animal")) hidden.Add("Enemy>Mount");
        Behind(!foot, enemy); table.Frames(4);
        table.Check(foot || !enemy.CombatState.IsEngage(table.Rider), "the enemy does not reach the saddle");
        int asked = 1, struck = 1, wounded = 1;
        if (kind.Contains("kind of") || kind.Contains("swift") || kind.Contains("does not see") || kind.Contains("leaves")) asked = struck = wounded = 0;
        if (kind == "two enemies") struck = wounded = 2;
        var spell = Spell("spell", kind.Contains("kind of") ? AbilityType.Supernatural : AbilityType.Spell);
        if (kind.Contains("swift")) spell.Blueprint.ActionType = UnitCommand.CommandType.Swift;
        watch.Defends = false; watch.Holds = true;
        if (kind.EndsWith("alone"))
        {
            Leaving.reactions.All.Clear(); enemy.CombatState.AttackOfOpportunityCount = 1;
            var ray = kind.StartsWith("a ray"); Shoots(ray); table.Frames(30);
            // On foot a ray provokes once more when it is rolled. Mounted it provokes by its cast alone: no second chance is added for it.
            var due = ray && !foot ? 0 : 1;
            table.Check(Leaving.reactions.Of(enemy, table.Rider) == due && Leaving.reactions.All.Count == due, "attacks on the shooter: " + string.Join(" ", Leaving.reactions.All.ToArray()));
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
            if (kind.Contains("first has no")) enemy.Descriptor.State.AddCondition(UnitCondition.DisableAttacksOfOpportunity);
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
        if (kind.Contains("first has no")) table.Check(Leaving.reactions.Of(second) == 1 && enemy.CombatState.AttackOfOpportunityCount == 1, "only the other one strikes: " + Seen());
        table.Check(watch.Wounded == wounded && watch.Cast == 1, "wounds and the cast: " + Seen());
        table.Check(kind.Contains("swift") || Table.Standard(table.Rider) > 0, "the cast is paid");
        table.Check(Table.Standard(table.Mount) == 0, "by the rider alone");
    }
}
