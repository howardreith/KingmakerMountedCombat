using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;

namespace KingmakerMountedCombat.Diagnostics
{
    // The structured trace and the declared dice of one native plan run (lab-only; created by RuntimeAutomationHost.CavalierPlan inside
    // the guarded combat fixture, disposed on every path). It observes native rule, buff, condition, life and command events of the named
    // units and changes nothing, except that a declared force returns its values from the native die method, each marked in the trace.
    internal sealed class CavalierPlanTrace : IDisposable, IUnitBuffHandler, IUnitConditionsChanged, IUnitLifeStateChanged, IKnockOffHandler,
        IAttackOfOpportunityHandler, IUnitCommandStartHandler, IUnitCommandActHandler, IUnitCommandEndHandler,
        IGlobalRulebookHandler<RuleAttackWithWeapon>, IGlobalRulebookHandler<RuleAttackRoll>, IGlobalRulebookHandler<RuleCalculateWeaponStats>,
        IGlobalRulebookHandler<RuleCalculateDamage>, IGlobalRulebookHandler<RuleDealDamage>, IGlobalRulebookHandler<RuleSavingThrow>,
        IGlobalRulebookHandler<RuleCombatManeuver>, IGlobalRulebookHandler<RuleCalculateCMB>, IGlobalRulebookHandler<RuleCalculateCMD>,
        IGlobalRulebookHandler<RuleInitiativeRoll>, IGlobalRulebookHandler<RuleSkillCheck>
    {
        internal const int Bound = 6000;
        private const string HarmonyId = "kmc.diagnostics.cavalier-plan-dice";

        private sealed class Force
        {
            internal UnitEntityData Unit;
            internal string Roll;
            internal int Die, Number;
            internal Queue<int> Values;
            internal JArray Used;
        }

        private static CavalierPlanTrace active;
        private readonly Func<UnitEntityData, string> name;
        private readonly Func<int> frame;
        private readonly IDisposable subscription;
        private readonly HarmonyInstance harmony = HarmonyInstance.Create(HarmonyId);
        private readonly MethodInfo die;
        private readonly List<Force> forces = new List<Force>();
        private readonly List<KeyValuePair<JObject, RulebookEvent>> open = new List<KeyValuePair<JObject, RulebookEvent>>();
        internal readonly JArray Events = new JArray(), Forced = new JArray(), Errors = new JArray();
        internal string Step;
        internal bool DiceReleased { get; private set; }

        // Every native die (d20 rules, damage, durations) ends in this one private method of 2.1.7b.
        internal static MethodInfo NativeDie => Chunk7OwnerSeedLoadProbe.Exact(typeof(RulebookEvent.Dice), 0x0600BA87, "D", typeof(int), typeof(int), typeof(DiceType));

        internal CavalierPlanTrace(MethodInfo die, Func<UnitEntityData, string> name, Func<int> frame)
        {
            if (active != null) throw new InvalidOperationException("A plan trace is already active.");
            this.name = name;
            this.frame = frame;
            this.die = die ?? throw new MissingMethodException("The native die method changed.");
            active = this;
            try
            {
                const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
                harmony.Patch(die, new HarmonyMethod(typeof(CavalierPlanTrace).GetMethod(nameof(BeforeDie), flags)), new HarmonyMethod(typeof(CavalierPlanTrace).GetMethod(nameof(AfterDie), flags)));
                subscription = EventBus.Subscribe(this);
            }
            catch { Dispose(); throw; }
        }

        public void Dispose()
        {
            if (!ReferenceEquals(active, this)) return;
            active = null;
            try { subscription?.Dispose(); }
            finally
            {
                harmony.UnpatchAll(HarmonyId);
                DiceReleased = !Patched();
            }
        }

        // The installed Harmony 1 adapter throws for a method that was never patched.
        private bool Patched()
        {
            try { return harmony.GetPatchInfo(die)?.Owners.Contains(HarmonyId) == true; }
            catch (NullReferenceException) { return false; }
        }

        private void Fault(string where, Exception error) { if (Errors.Count < 8) Errors.Add(where + ": " + error.GetType().Name + ": " + error.Message); }

        // ---- dice

        internal void Declare(UnitEntityData unit, string roll, int sides, int[] values)
        {
            var force = new Force { Unit = unit, Roll = roll, Die = sides, Values = new Queue<int>(values), Used = new JArray(), Number = forces.Count + 1 };
            forces.Add(force);
            Forced.Add(new JObject { ["number"] = force.Number, ["step"] = Step, ["unit"] = name(unit) ?? "*", ["roll"] = roll, ["die"] = sides, ["values"] = new JArray(values), ["used"] = force.Used });
        }

        internal int Unused => forces.Sum(force => force.Values.Count);

        // The rule a die belongs to: the event being triggered, or the one that asked for a separate d20 rule. A native dice rule of its own
        // (a duration) stands for itself.
        private static RulebookEvent Asking()
        {
            var context = Game.Instance?.Rulebook?.Context;
            var rule = context?.CurrentEvent;
            return rule is RuleRollD20 ? context.PreviousEvent ?? rule : rule;
        }

        private static string RollName(RulebookEvent rule, int sides)
        {
            var attack = rule as RuleAttackRoll;
            if (attack != null) return sides == 100 ? "chance" : (int)attack.Roll == 0 ? "attack" : attack.IsCriticalRoll && (int)attack.CriticalConfirmationRoll == 0 ? "confirm" : "parry";
            return rule == null ? "none" : rule is RuleSavingThrow ? "save" : rule is RuleCombatManeuver ? "maneuver" : rule is RuleInitiativeRoll ? "initiative" :
                rule is RuleCalculateDamage ? "damage" : rule is RuleSkillCheck ? "skill" : rule is RuleRollDice ? "dice" : rule.GetType().Name;
        }

        private static bool BeforeDie(int rolls, DiceType dice, ref int __result, ref int __state)
        {
            var trace = active;
            if (trace == null) return true;
            try
            {
                var rule = Asking();
                var sides = dice.Sides();
                var roll = RollName(rule, sides);
                foreach (var force in trace.forces)
                {
                    if (force.Values.Count == 0 || force.Die != sides || force.Roll != "*" && force.Roll != roll || force.Unit != null && !ReferenceEquals(force.Unit, rule?.Initiator)) continue;
                    var value = force.Values.Peek();
                    if (value < rolls || value > rolls * sides) throw new InvalidOperationException(value + " is not a " + rolls + "d" + sides);
                    __result = force.Values.Dequeue();
                    __state = force.Number;
                    return false;
                }
            }
            catch (Exception error) { trace.Fault("force", error); }
            return true;
        }

        private static void AfterDie(int rolls, DiceType dice, int __result, int __state)
        {
            var trace = active;
            if (trace == null) return;
            try
            {
                var rule = Asking();
                if (rule != null && !trace.Known(rule) && __state == 0) return;
                var row = trace.Add("die");
                row["rule"] = Id(rule);
                row["roll"] = RollName(rule, dice.Sides());
                row["by"] = trace.Who(rule?.Initiator);
                row["rolls"] = rolls;
                row["die"] = dice.Sides();
                row["value"] = __result;
                if (__state == 0) return;
                row["forced"] = __state;
                trace.forces[__state - 1].Used.Add(row["n"]);
            }
            catch (Exception error) { trace.Fault("die", error); }
        }

        // ---- rows

        private static int Id(object value) => value == null ? 0 : RuntimeHelpers.GetHashCode(value);
        internal static string Of(BlueprintScriptableObject blueprint) => blueprint == null ? null : blueprint.name + ":" + blueprint.AssetGuid;
        private static string Of(Fact fact) => Of(fact?.Blueprint);
        private static double Round(double value) => Math.Round(value, 3);
        internal static double Now => Round(Game.Instance.TimeController.GameTime.TotalSeconds);
        private string Who(UnitEntityData unit) => name(unit) ?? unit?.UniqueId;
        private bool Known(RulebookEvent rule) => name(rule.Initiator) != null || name(rule.GetRuleTarget()) != null;

        private JObject Add(string kind)
        {
            if (Events.Count >= Bound) throw new InvalidOperationException("The trace bound of " + Bound + " events was reached.");
            var row = new JObject { ["n"] = Events.Count + 1, ["f"] = frame(), ["t"] = Now, ["step"] = Step, ["k"] = kind };
            if (CombatController.IsInTurnBasedCombat())
            {
                var controller = Game.Instance.TurnBasedCombatController;
                row["turn"] = new JArray(controller.RoundNumber, Who(controller.CurrentTurn?.Unit));
            }
            Events.Add(row);
            return row;
        }

        private static JArray Rows<T>(IEnumerable<T> values, Func<T, JToken> row) => new JArray(values.Select(row).Cast<object>().ToArray());

        private static JArray Modifiers(ModifiableValue stat) => Rows(stat.Modifiers.Where(m => m.ModValue != 0),
            m => new JObject { ["v"] = m.ModValue, ["d"] = m.ModDescriptor.ToString(), ["s"] = Of(m.Source) ?? Of(m.ItemSource?.Blueprint) });

        private static JArray Sources(List<BonusSource> sources) => Rows(sources ?? new List<BonusSource>(), s => new JObject { ["v"] = s.Bonus, ["s"] = Of(s.Source) });

        // One value, or for a native reroll the value used followed by every die of it.
        private static JToken Dice(RulebookEvent.RollEntry roll) => roll.RollHistory == null || roll.RollHistory.Count < 2 ? (JToken)roll.Value : new JArray(new[] { roll.Value }.Concat(roll.RollHistory));

        private static string Reason(RulebookEvent rule) => Of(rule.Reason?.Fact) ?? Of(rule.Reason?.Ability?.Blueprint) ?? Of(rule.Reason?.Context?.AssociatedBlueprint) ?? rule.Reason?.Rule?.GetType().Name;

        // The outcome of a roll that native content may still change after it was made. It is written at once; a later change is written as
        // final on the same row.
        private static JObject Outcome(RulebookEvent rule)
        {
            var roll = rule as RuleAttackRoll;
            if (roll != null) return new JObject { ["d20"] = Dice(roll.Roll), ["result"] = roll.Result.ToString(), ["hit"] = roll.IsHit, ["confirmed"] = roll.IsCriticalConfirmed };
            var save = rule as RuleSavingThrow;
            if (save != null) return new JObject { ["d20"] = Dice(save.D20), ["total"] = save.RollResult, ["passed"] = save.IsPassed };
            var maneuver = rule as RuleCombatManeuver;
            if (maneuver != null) return new JObject { ["d20"] = Dice(maneuver.InitiatorRoll), ["success"] = (int)maneuver.InitiatorRoll != 0 && maneuver.Success };
            var skill = rule as RuleSkillCheck;
            return skill == null ? null : new JObject { ["d20"] = Dice(skill.D20), ["total"] = skill.RollResult, ["passed"] = skill.IsPassed };
        }

        internal void Flush()
        {
            foreach (var entry in open)
            {
                var now = Outcome(entry.Value);
                if (now.Properties().Any(property => !JToken.DeepEquals(entry.Key[property.Name], property.Value))) entry.Key["final"] = now;
            }
            open.Clear();
        }

        // ---- native rules (global handlers run before the target's and the initiator's own)

        public void OnEventAboutToTrigger(RuleAttackWithWeapon rule) { }
        public void OnEventAboutToTrigger(RuleAttackRoll rule) { }
        public void OnEventAboutToTrigger(RuleCalculateWeaponStats rule) { }
        public void OnEventAboutToTrigger(RuleCalculateDamage rule) { }
        public void OnEventAboutToTrigger(RuleDealDamage rule) { }
        public void OnEventAboutToTrigger(RuleSavingThrow rule) { }
        public void OnEventAboutToTrigger(RuleCombatManeuver rule) { }
        public void OnEventAboutToTrigger(RuleCalculateCMB rule) { }
        public void OnEventAboutToTrigger(RuleCalculateCMD rule) { }
        public void OnEventAboutToTrigger(RuleInitiativeRoll rule) { }
        public void OnEventAboutToTrigger(RuleSkillCheck rule) { }
        public void OnEventDidTrigger(RuleAttackWithWeapon rule) => Record("attack", rule);
        public void OnEventDidTrigger(RuleAttackRoll rule) => Record("roll", rule);
        // The interface asks for weapon statistics and maneuver values all the time: only an attack's or a maneuver's own are recorded.
        public void OnEventDidTrigger(RuleCalculateWeaponStats rule) { if (rule.AttackWithWeapon != null) Record("weapon", rule); }
        public void OnEventDidTrigger(RuleCalculateDamage rule) => Record("calc", rule);
        public void OnEventDidTrigger(RuleDealDamage rule) => Record("deal", rule);
        public void OnEventDidTrigger(RuleSavingThrow rule) => Record("save", rule);
        public void OnEventDidTrigger(RuleCombatManeuver rule) => Record("maneuver", rule);
        public void OnEventDidTrigger(RuleCalculateCMB rule) { if (Rulebook.CurrentContext.PreviousEvent is RuleCombatManeuver) Record("cmb", rule); }
        public void OnEventDidTrigger(RuleCalculateCMD rule) { if (Rulebook.CurrentContext.PreviousEvent is RuleCombatManeuver) Record("cmd", rule); }
        public void OnEventDidTrigger(RuleInitiativeRoll rule) => Record("init", rule);
        public void OnEventDidTrigger(RuleSkillCheck rule) => Record("skill", rule);

        private void Record(string kind, RulebookEvent rule)
        {
            try
            {
                if (!Known(rule)) return;
                var context = Rulebook.CurrentContext;
                var row = Add(kind);
                row["id"] = Id(rule);
                row["parent"] = Id(ReferenceEquals(context.CurrentEvent, rule) ? context.PreviousEvent : context.CurrentEvent);
                row["by"] = Who(rule.Initiator);
                row["to"] = Who(rule.GetRuleTarget());
                var outcome = Outcome(rule);
                if (outcome != null) { row.Merge(outcome); open.Add(new KeyValuePair<JObject, RulebookEvent>(row, rule)); }
                Write(row, kind, rule);
            }
            catch (Exception error) { Fault(kind, error); }
        }

        private void Write(JObject row, string kind, RulebookEvent rule)
        {
            switch (kind)
            {
                case "attack":
                    var attack = (RuleAttackWithWeapon)rule;
                    row["weapon"] = Of(attack.Weapon?.Blueprint);
                    row["roll"] = Id(attack.AttackRoll);
                    row["deal"] = Id(attack.MeleeDamage);
                    row["charge"] = attack.IsCharge;
                    row["opportunity"] = attack.IsAttackOfOpportunity;
                    row["full"] = attack.IsFullAttack;
                    row["first"] = attack.IsFirstAttack;
                    row["number"] = attack.AttackNumber;
                    row["count"] = attack.AttacksCount;
                    return;
                case "roll":
                    var roll = (RuleAttackRoll)rule;
                    row["attack"] = Id(roll.RuleAttackWithWeapon);
                    row["charge"] = roll.RuleAttackWithWeapon?.IsCharge == true;
                    row["bonus"] = roll.AttackBonus;
                    row["sources"] = Sources(roll.AttackBonusRule?.BonusSources);
                    row["modifiers"] = Modifiers(roll.Initiator.Stats.AdditionalAttackBonus);
                    row["calculation"] = NativeAttackBonusEvidence.Capture(roll);
                    row["ac"] = roll.TargetAC;
                    row["acSources"] = Sources(roll.ACRule?.BonusSources);
                    row["acModifiers"] = Modifiers(roll.Target.Stats.AC);
                    row["flatFooted"] = roll.IsTargetFlatFooted;
                    row["edge"] = roll.WeaponStats.CriticalEdge;
                    row["multiplier"] = roll.WeaponStats.CriticalMultiplier;
                    row["threat"] = roll.IsCriticalRoll;
                    row["confirmRoll"] = Dice(roll.CriticalConfirmationRoll);
                    row["confirmBonus"] = roll.CriticalConfirmationBonus;
                    row["confirmAC"] = roll.TargetCriticalAC;
                    row["immuneCritical"] = roll.ImmuneToCriticalHit;
                    row["fortification"] = new JArray(roll.FortificationChance, roll.FortificationRoll);
                    row["sneak"] = roll.IsSneakAttack;
                    row["auto"] = roll.AutoHit ? "hit" : roll.AutoMiss ? "miss" : null;
                    return;
                case "weapon":
                    var weapon = (RuleCalculateWeaponStats)rule;
                    row["attack"] = Id(weapon.AttackWithWeapon);
                    row["weapon"] = Of(weapon.Weapon.Blueprint);
                    row["nativeEdge"] = weapon.Weapon.Blueprint.CriticalRollEdge;
                    row["edge"] = weapon.CriticalEdge;
                    row["edgeBonus"] = weapon.CriticalEdgeBonus;
                    row["doubleEdge"] = weapon.DoubleCriticalEdge;
                    row["multiplier"] = weapon.CriticalMultiplier;
                    row["statBonus"] = weapon.BonusDamage;
                    row["modifiers"] = Modifiers(weapon.Initiator.Stats.AdditionalDamage);
                    row["damage"] = Rows(weapon.DamageDescription, d => new JArray(d.Dice.ToString(), d.Bonus, d.TypeDescription.Type.ToString()));
                    return;
                case "calc":
                    var calculation = (RuleCalculateDamage)rule;
                    row["deal"] = Id(calculation.ParentRule);
                    row["chunks"] = Rows(calculation.CalculatedDamage, value =>
                    {
                        var d = value.Source;
                        var energy = d as EnergyDamage;
                        return new JObject { ["dice"] = d.Dice.ToString(), ["bonus"] = d.Bonus, ["bonusTarget"] = d.BonusTargetRelated, ["critical"] = d.CriticalModifier,
                            ["weapon"] = ReferenceEquals(d, calculation.DamageBundle.WeaponDamage), ["precision"] = d.Precision, ["type"] = energy == null ? d.Type.ToString() : energy.EnergyType.ToString(),
                            ["maximized"] = d.Maximized, ["factors"] = new JArray(d.EmpowerBonus, d.Vulnerability, d.Durability, d.Half ? .5f : 1f), ["preRolled"] = d.PreRolledValue,
                            ["rolled"] = value.RolledValue, ["before"] = value.ValueWithoutReduction, ["reduction"] = value.Reduction, ["immune"] = d.Immune, ["after"] = d.Immune ? 0 : value.FinalValue };
                    });
                    return;
                case "deal":
                    var deal = (RuleDealDamage)rule;
                    row["roll"] = Id(deal.AttackRoll);
                    row["attack"] = Id(deal.AttackRoll?.RuleAttackWithWeapon);
                    row["calc"] = Id(deal.Calculate);
                    row["fake"] = deal.IsFake;
                    row["withoutReduction"] = deal.DamageWithoutReduction;
                    row["beforeDifficulty"] = deal.DamageBeforeDifficulty;
                    row["damage"] = deal.Damage;
                    row["hp"] = deal.Target.HPLeft;
                    row["source"] = Reason(rule);
                    return;
                case "save":
                    var save = (RuleSavingThrow)rule;
                    row["type"] = save.Type.ToString();
                    row["dc"] = save.DifficultyClass;
                    row["stat"] = save.StatValue;
                    row["modifiers"] = Modifiers(save.Initiator.Stats.GetStat(save.StatType));
                    row["auto"] = save.AutoPass;
                    row["source"] = Reason(rule);
                    row["caster"] = name(rule.Reason?.Caster);
                    return;
                case "maneuver":
                    var maneuver = (RuleCombatManeuver)rule;
                    row["type"] = maneuver.Type.ToString();
                    row["cmb"] = maneuver.InitiatorCMB;
                    row["cmd"] = maneuver.TargetCMD;
                    row["sources"] = Sources(maneuver.BonusSources);
                    row["autoFail"] = maneuver.AutoFailure;
                    row["source"] = Reason(rule);
                    return;
                case "cmb":
                    var cmb = (RuleCalculateCMB)rule;
                    row["parts"] = new JArray(cmb.Base.ResultBAB, cmb.Base.ResultStrengthBonus, cmb.Base.ResultSizeBonus, cmb.Base.ResultMiscBonus, cmb.StunnedBonus);
                    row["sources"] = Sources(cmb.Base.BonusSources);
                    row["result"] = cmb.Result;
                    return;
                case "cmd":
                    var cmd = (RuleCalculateCMD)rule;
                    row["flatFooted"] = cmd.IsTargetFlatFooted;
                    row["sources"] = Sources(cmd.Base.BonusSources);
                    row["result"] = cmd.Result;
                    return;
                case "init":
                    var init = (RuleInitiativeRoll)rule;
                    row["d20"] = Dice(init.D20);
                    row["modifier"] = init.Modifier;
                    row["result"] = init.Result;
                    return;
                case "skill":
                    var skill = (RuleSkillCheck)rule;
                    row["stat"] = skill.StatType.ToString();
                    row["dc"] = skill.DC;
                    row["value"] = skill.StatValue;
                    row["modifiers"] = Modifiers(skill.Bonus);
                    row["source"] = Reason(rule);
                    return;
            }
        }

        // ---- other native events

        // The row of one event of a named unit, or null for any other unit.
        private JObject Begin(string kind, UnitEntityData unit)
        {
            if (name(unit) == null) return null;
            try
            {
                var row = Add(kind);
                row["unit"] = name(unit);
                return row;
            }
            catch (Exception error) { Fault(kind, error); return null; }
        }

        public void HandleBuffDidAdded(Buff buff) => BuffRow("buff+", buff);
        public void HandleBuffDidRemoved(Buff buff) => BuffRow("buff-", buff);

        private void BuffRow(string kind, Buff buff)
        {
            var row = Begin(kind, buff.Owner?.Unit);
            if (row == null) return;
            row.Merge(BuffFacts(buff));
            row["source"] = Of(buff.Context?.ParentContext?.AssociatedBlueprint);
        }

        private JObject BuffFacts(Buff buff) => new JObject { ["buff"] = Of(buff.Blueprint), ["instance"] = Id(buff), ["caster"] = Who(buff.Context?.MaybeCaster),
            ["seconds"] = buff.IsPermanent ? null : (double?)Round(buff.TimeLeft.TotalSeconds) };

        public void HandleUnitConditionsChanged(UnitEntityData unit, UnitCondition condition)
        {
            var row = Begin("cond", unit);
            if (row == null) return;
            row["condition"] = condition.ToString();
            row["on"] = unit.Descriptor.State.HasCondition(condition);
        }

        public void HandleUnitLifeStateChanged(UnitEntityData unit, UnitLifeState previous)
        {
            var row = Begin("life", unit);
            if (row == null) return;
            row["state"] = unit.Descriptor.State.LifeState.ToString();
            row["hp"] = unit.HPLeft;
        }

        public void HandleKnockOff(UnitEntityData initiator, UnitEntityData target)
        {
            var row = Begin("prone", target);
            if (row != null) row["by"] = Who(initiator);
        }

        public void HandleAttackOfOpportunity(UnitEntityData attacker, UnitEntityData target)
        {
            var row = Begin("aoo", attacker);
            if (row != null) row["to"] = Who(target);
        }

        public void HandleUnitCommandDidStart(UnitCommand command) => CommandRow("start", command);
        public void HandleUnitCommandDidAct(UnitCommand command) => CommandRow("act", command);
        public void HandleUnitCommandDidEnd(UnitCommand command) => CommandRow("end", command);

        private void CommandRow(string phase, UnitCommand command)
        {
            var row = Begin("command", command.Executor);
            if (row == null) return;
            row["phase"] = phase;
            row["command"] = Id(command);
            row["type"] = command.GetType().Name;
            row["action"] = command.Type.ToString();
            row["to"] = Who(command.Target?.Unit);
            row["ability"] = Of((command as UnitUseAbility)?.Spell?.Blueprint);
            row["result"] = command.Result.ToString();
        }

        // One unit's native state: hit points, position, action cooldowns and reactions, conditions, buffs, resources and toggles switched on.
        internal JObject State(UnitEntityData unit)
        {
            var d = unit.Descriptor;
            var cooldown = unit.CombatState.Cooldown;
            return new JObject {
                ["unit"] = name(unit), ["f"] = frame(), ["t"] = Now, ["life"] = d.State.LifeState.ToString(), ["hp"] = unit.HPLeft,
                ["at"] = new JArray(Round(unit.Position.x), Round(unit.Position.y), Round(unit.Position.z)), ["combat"] = unit.IsInCombat, ["prone"] = d.State.Prone.Active,
                ["actions"] = new JArray(Round(cooldown.StandardAction), Round(cooldown.MoveAction), Round(cooldown.SwiftAction), unit.CombatState.AttackOfOpportunityCount),
                ["idle"] = unit.Commands.Empty,
                ["conditions"] = Rows(Enum.GetValues(typeof(UnitCondition)).Cast<UnitCondition>().Where(d.State.HasCondition), c => c.ToString()),
                ["buffs"] = Rows(d.Buffs.RawFacts.OfType<Buff>(), BuffFacts),
                ["resources"] = Rows(d.Resources.PersistantResources, r => new JArray(Of(r.Blueprint), r.Amount)),
                ["toggles"] = Rows(d.ActivatableAbilities.Enumerable.Where(a => a.IsOn), a => Of(a.Blueprint)) };
        }
    }
}
