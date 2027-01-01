using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;

namespace KingmakerMountedCombat.Diagnostics
{
    // The structured trace and the declared dice of one native plan run (lab-only; created by RuntimeAutomationHost.CavalierPlan inside
    // the guarded combat fixture, disposed on every path). It observes native rule, buff, condition, life and command events of the named
    // units and changes nothing, except that a declared force returns its values from the native die method, each marked in the trace.
    internal sealed class CavalierPlanTrace : IDisposable, IUnitBuffHandler, IUnitConditionsChanged, IUnitLifeStateChanged, IKnockOffHandler,
        IAttackOfOpportunityHandler, ITurnBasedModeHandler, IUnitCommandStartHandler, IUnitCommandActHandler, IUnitCommandEndHandler,
        IGlobalRulebookHandler<RuleAttackWithWeapon>, IGlobalRulebookHandler<RuleAttackRoll>, IGlobalRulebookHandler<RuleCalculateWeaponStats>,
        IGlobalRulebookHandler<RuleCalculateDamage>, IGlobalRulebookHandler<RuleDealDamage>, IGlobalRulebookHandler<RuleSavingThrow>,
        IGlobalRulebookHandler<RuleCombatManeuver>, IGlobalRulebookHandler<RuleCalculateCMB>, IGlobalRulebookHandler<RuleCalculateCMD>,
        IGlobalRulebookHandler<RuleInitiativeRoll>, IGlobalRulebookHandler<RuleSkillCheck>, IGlobalRulebookHandler<RuleCalculateAC>
    {
        internal const int Bound = 6000;
        private const string HarmonyId = "kmc.diagnostics.cavalier-plan-dice";

        private sealed class Force
        {
            internal UnitEntityData Unit;
            internal string Roll;
            internal int Rolls, Die, Number;
            internal Queue<int> Values;
            internal JArray Used;
        }

        private static CavalierPlanTrace active;
        private readonly Func<UnitEntityData, string> name;
        private readonly Func<int> frame;
        private readonly IDisposable subscription;
        private readonly HarmonyInstance harmony = HarmonyInstance.Create(HarmonyId);
        private readonly MethodInfo die;
        private readonly Func<bool> live;
        private readonly IEnumerable<UnitEntityData> units;
        private readonly Func<RuleAttackWithWeapon, UnitCommand> order;
        // The multiplier each chunk carried at the moment the native calculation counted it: the product takes its own back on an ordinary hit.
        private readonly List<KeyValuePair<BaseDamage, int?>> counted = new List<KeyValuePair<BaseDamage, int?>>();
        private readonly List<Force> forces = new List<Force>();
        private readonly List<KeyValuePair<JObject, RulebookEvent>> open = new List<KeyValuePair<JObject, RulebookEvent>>();
        internal readonly JArray Events = new JArray(), Forced = new JArray(), Errors = new JArray();
        internal string Step;
        private JObject before;
        internal bool DiceReleased { get; private set; }

        // Every native die (d20 rules, damage, durations) ends in this one private method of 2.1.7b.
        internal static MethodInfo NativeDie => Chunk7OwnerSeedLoadProbe.Exact(typeof(RulebookEvent.Dice), 0x0600BA87, "D", typeof(int), typeof(int), typeof(DiceType));
        private static readonly MethodInfo Count = typeof(RuleCalculateDamage).GetMethod("CountDamageValue", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo Forcing = typeof(UnitCombatEngagementController).GetMethod("ForceAttackOfOpportunity", new[] { typeof(UnitEntityData), typeof(UnitEntityData) });
        private static readonly MethodInfo Engagement = typeof(UnitCombatEngagementController).GetMethod("Tick", Type.EmptyTypes);
        private static readonly MethodInfo Opportunity = typeof(UnitCombatState).GetMethod("AttackOfOpportunity", new[] { typeof(UnitEntityData), typeof(bool) });
        private static readonly MethodInfo Reaction = typeof(UnitAttackOfOpportunity).GetMethod("OnAction", Instance);
        private static readonly Type Delivery = typeof(AbilityCustomCharge).GetNestedType("<Deliver>d__2", BindingFlags.NonPublic);
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly MethodInfo Deliver = Delivery?.GetMethod("MoveNext", Instance);
        private static readonly FieldInfo Context = Delivery?.GetField("context", Instance), Child = Delivery?.GetField("<attack>5__6", Instance);
        private static readonly MethodInfo Enqueue = typeof(UnitCommands).GetMethod("AddToQueueFirst", new[] { typeof(UnitCommand) });

        // live is the run's custody: without it no die is forced any more. units are the named units whose place and actions a strike records, order
        // the command that delivers an attack.
        internal CavalierPlanTrace(MethodInfo die, Func<UnitEntityData, string> name, Func<int> frame, Func<bool> live, IEnumerable<UnitEntityData> units, Func<RuleAttackWithWeapon, UnitCommand> order)
        {
            if (active != null) throw new InvalidOperationException("A plan trace is already active.");
            this.name = name;
            this.frame = frame;
            this.live = live;
            this.units = units;
            this.order = order;
            this.die = die ?? throw new MissingMethodException("The native die method changed.");
            active = this;
            try
            {
                const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
                harmony.Patch(die, new HarmonyMethod(typeof(CavalierPlanTrace).GetMethod(nameof(BeforeDie), flags)), new HarmonyMethod(typeof(CavalierPlanTrace).GetMethod(nameof(AfterDie), flags)));
                harmony.Patch(Count, new HarmonyMethod(typeof(CavalierPlanTrace).GetMethod(nameof(Counting), flags)));
                HarmonyMethod Hook(string method) => new HarmonyMethod(typeof(CavalierPlanTrace).GetMethod(method, flags));
                // Before every other prefix: one of them, the product's own, may settle the request and skip the rest.
                var incoming = Hook(nameof(Requested));
                incoming.prioritiy = Priority.First;
                harmony.Patch(Forcing, incoming, Hook(nameof(Returned)), Hook(nameof(ObserveRequest)));
                harmony.Patch(Engagement, null, Hook(nameof(Engaged)), Hook(nameof(ObserveRequest)));
                harmony.Patch(Opportunity, null, null, Hook(nameof(ObserveRequest)));
                harmony.Patch(Reaction, null, null, Hook(nameof(ObserveRequest)));
                if (Context == null || Child?.FieldType != typeof(UnitAttack)) throw new MissingFieldException("Stock charge delivery changed.");
                harmony.Patch(Deliver, Hook(nameof(Delivering)), Hook(nameof(DeliveredCharge)));
                harmony.Patch(Enqueue, Hook(nameof(Enqueued)));
                subscription = EventBus.Subscribe(this);
                defenses = MountedCombatDefenseService.Current;
                if (defenses != null) defenses.Observed += Defended;
            }
            catch { Dispose(); throw; }
        }

        public void Dispose()
        {
            if (!ReferenceEquals(active, this)) return;
            active = null;
            if (defenses != null) defenses.Observed -= Defended;
            try { subscription?.Dispose(); }
            finally
            {
                harmony.UnpatchAll(HarmonyId);
                DiceReleased = !new[] { die, Count, Forcing, Engagement, Opportunity, Reaction, Deliver, Enqueue }.Any(Patched);
            }
        }

        // One call of native's ForceAttackOfOpportunity as it comes in, whatever then becomes of it: who is to attack whom, and the attack roll
        // whose handling asks for it (0: none). A feat that only keeps silent leaves no such row.
        private sealed class NativeRequest
        {
            internal UnitEntityData Actor, Target;
            internal RuleAttackRoll Cause;
            internal JObject Row;
            internal UnitAttackOfOpportunity Command;
        }
        private NativeRequest requesting;
        private readonly List<NativeRequest> pending = new List<NativeRequest>(), granted = new List<NativeRequest>();

        private static void Requested(UnitEntityData attacker, UnitEntityData target, out NativeRequest __state)
        {
            __state = active?.requesting;
            if (active == null) return;
            active.requesting = null;
            var row = active.Begin("request", attacker);
            if (row == null) return;
            var roll = Rulebook.CurrentContext.EventStack.OfType<RuleAttackRoll>().LastOrDefault();
            row["to"] = active.Who(target);
            row["by"] = roll == null ? null : active.Who(roll.Initiator);
            row["roll"] = Id(roll);
            row["accepted"] = false;
            active.requesting = new NativeRequest { Actor = attacker, Target = target, Cause = roll, Row = row };
        }

        private static void Returned(NativeRequest __state) { if (active != null) active.requesting = __state; }

        // Four single sites in 2.1.7b. Observe the native list insertion (not a prefix that
        // was refused, nor a Steal Glory placeholder), the tick's direct forced call (not a
        // refresh or a departure), the actual command native gives to Run, and the weapon rule
        // that command triggers. A replacement in the same Free slot cannot acquire its identity.
        private static IEnumerable<CodeInstruction> ObserveRequest(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            MethodInfo Here(string method) => typeof(CavalierPlanTrace).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static);
            var sites = 0;
            var list = typeof(UnitCombatEngagementController).GetField("m_ForceAttackOfOpportunity", Instance).FieldType;
            foreach (var instruction in instructions)
            {
                var member = instruction.operand as MethodBase;
                if (member == Opportunity)
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = Here(nameof(ForcedCall));
                    sites++;
                }
                if (TriggersAttack(member))
                {
                    yield return new CodeInstruction(OpCodes.Dup);
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Call, Here(nameof(Reacting)));
                    sites++;
                }
                yield return instruction;
                if (member?.DeclaringType == list && member.Name == "Add")
                {
                    yield return new CodeInstruction(OpCodes.Call, Here(nameof(Accepted)));
                    sites++;
                }
                if (instruction.opcode == OpCodes.Newobj && member?.DeclaringType == typeof(UnitAttackOfOpportunity))
                {
                    yield return new CodeInstruction(OpCodes.Dup);
                    yield return new CodeInstruction(OpCodes.Call, Here(nameof(Created)));
                    sites++;
                }
            }
            if (sites != 1) throw new MissingMethodException("The native forced opportunity path changed: " + sites + " sites in " + original.DeclaringType.Name + "." + original.Name + ".");
        }

        // Native's own trigger of the weapon rule, or another mod's static stand-in that takes and returns the same rule (Proper Flanking 2
        // may perform a maneuver there instead). Either way the rule is the one value on the stack.
        private static bool TriggersAttack(MethodBase member)
        {
            if (!(member is MethodInfo call) || !call.IsStatic || call.ReturnType != typeof(RuleAttackWithWeapon)) return false;
            var taken = call.GetParameters();
            return taken.Length == 1 && taken[0].ParameterType == typeof(RuleAttackWithWeapon);
        }

        private static void Accepted()
        {
            var request = active?.requesting;
            if (request == null) return;
            request.Row["accepted"] = true;
            active.pending.Add(request);
        }

        private static void Engaged() => active?.pending.Clear();

        private static bool ForcedCall(UnitCombatState state, UnitEntityData target, bool simulate)
        {
            // Native works off its list in insertion order. Consume the matching request even
            // on a refusal. Any later call for this same actor and target stands on its own.
            var trace = active;
            var request = trace?.pending.FirstOrDefault(p => ReferenceEquals(p.Actor, state.Unit) && ReferenceEquals(p.Target, target));
            if (request == null || simulate) return state.AttackOfOpportunity(target, simulate);
            trace.pending.Remove(request);
            var accepted = trace.Ask(state, target, out var command);
            if (accepted && command != null)
            {
                request.Command = command;
                request.Row["command"] = Id(command);
                trace.granted.Add(request);
            }
            return accepted;
        }

        private List<UnitAttackOfOpportunity> creating;
        private static void Created(UnitAttackOfOpportunity command) => active?.creating?.Add(command);

        private readonly ConditionalWeakTable<RuleAttackWithWeapon, UnitAttackOfOpportunity> reactions =
            new ConditionalWeakTable<RuleAttackWithWeapon, UnitAttackOfOpportunity>();

        private static void Reacting(RuleAttackWithWeapon rule, UnitAttackOfOpportunity command) =>
            active?.reactions.GetValue(rule, _ => command);

        private UnitCommand OrderOf(RuleAttackWithWeapon attack)
        {
            if (!attack.IsAttackOfOpportunity) return order(attack);
            reactions.TryGetValue(attack, out var reaction);
            return reaction;
        }

        private bool Ask(UnitCombatState state, UnitEntityData target, out UnitAttackOfOpportunity command)
        {
            command = null;
            var prior = creating;
            creating = new List<UnitAttackOfOpportunity>();
            try
            {
                if (!state.AttackOfOpportunity(target, false)) return false;
                var commands = state.Unit.Commands;
                if (creating.Count == 1 && ReferenceEquals(creating[0].Target, target) &&
                    (ReferenceEquals(commands.Free, creating[0]) || commands.Queue.Any(c => ReferenceEquals(c, creating[0]))))
                    command = creating[0];
                return true;
            }
            finally { creating = prior; }
        }

        internal bool AskOpportunity(UnitEntityData actor, UnitEntityData target)
        {
            if (!Ask(actor.CombatState, target, out var command)) return false;
            if (command == null) throw new InvalidOperationException("The requested opportunity did not produce its own command");
            ArmAttack(actor, target, () => command);
            return true;
        }

        // One reaction asked for while another order is under way: nothing of the step's own order is bound to it.
        internal int? AskAside(UnitEntityData actor, UnitEntityData target) => Ask(actor.CombatState, target, out var command) && command != null ? Id(command) : (int?)null;

        // Both stock charge routines call AddToQueueFirst from Deliver.MoveNext. Match the
        // shell's own execution context and the very attack stored in that delivery iterator.
        private UnitUseAbility stockShell;
        private object delivery;

        internal void ArmStockCharge(UnitEntityData actor, UnitEntityData target, UnitUseAbility shell)
        {
            ArmAttack(actor, target, () => null);
            stockShell = shell;
        }

        private static void Delivering(object __instance, out object __state)
        {
            __state = active?.delivery;
            if (active != null) active.delivery = __instance;
        }

        private static void DeliveredCharge(object __state) { if (active != null) active.delivery = __state; }

        private static void Enqueued(UnitCommands __instance, UnitCommand __0)
        {
            var trace = active;
            if (trace?.stockShell == null || trace.delivery == null || trace.primary.Command != null ||
                !(__0 is UnitAttack attack) || attack.GetType() != typeof(UnitAttack) || !attack.IsCharge ||
                !ReferenceEquals(trace.primary.Actor.Commands, __instance) || !ReferenceEquals(trace.primary.Target, attack.Target) ||
                !ReferenceEquals(Child.GetValue(trace.delivery), attack)) return;
            var context = trace.stockShell.ExecutionProcess?.Context;
            if (context != null && ReferenceEquals(Context.GetValue(trace.delivery), context)) trace.primary.Command = attack;
        }

        // The product's own decision whether a ridden mount is defended against a hit, with the reason it was not.
        private MountedCombatDefenseService defenses;

        private void Defended(MountedCombatDefenseRecord record)
        {
            UnitEntityData Named(string id) => units.FirstOrDefault(unit => unit.UniqueId == id);
            var row = Begin("defense", Named(record.Rider));
            if (row == null) return;
            row["mount"] = name(Named(record.Mount));
            row["by"] = name(Named(record.Attacker));
            row["roll"] = Id(record.Rule);
            row["refusal"] = record.Refusal.ToString();
            row["attempted"] = record.Attempted;
            row["negated"] = record.Negated;
        }

        // Another mod can rewrite how the native attack roll decides, such as whether a critical hit is confirmed. The names of every transpiler on
        // it, from the game's own patch list; the reader knows which rule each of them stands for.
        private string[] rollRewriters;
        private string[] RollRewriters()
        {
            if (rollRewriters != null) return rollRewriters;
            try
            {
                rollRewriters = harmony.GetPatchInfo(typeof(RuleAttackRoll).GetMethod(nameof(RuleAttackRoll.OnTrigger)))?.Transpilers
                    .Select(patch => patch.patch.DeclaringType?.FullName + "::" + patch.patch.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray() ?? new string[0];
            }
            catch (NullReferenceException) { rollRewriters = new string[0]; } // never patched at all
            return rollRewriters;
        }

        // The installed Harmony 1 adapter throws for a method that was never patched.
        private bool Patched(MethodInfo method)
        {
            try { return harmony.GetPatchInfo(method)?.Owners.Contains(HarmonyId) == true; }
            catch (NullReferenceException) { return false; }
        }

        private void Fault(string where, Exception error) { if (Errors.Count < 8) Errors.Add(where + ": " + error.GetType().Name + ": " + error.Message); }

        // ---- dice

        // A declaration is inert during readiness. Each submitted order has one exact command, obtained
        // lazily for the pair's carrier and the queued attack of a stock charge. A held order can give
        // the companion a command of its own during a later wait.
        private sealed class AttackOrder
        {
            internal UnitEntityData Actor, Target;
            // Who is struck: the target, or the one who takes the attack on himself (the step's "taker"). The command keeps its target.
            internal UnitEntityData Struck;
            internal Func<UnitCommand> Current;
            internal UnitCommand Command;
            internal bool Charge, Opportunity, Acted;
            internal int Attacks;

            internal bool Owns(RuleAttackWithWeapon attack, UnitCommand exact)
            {
                if (exact == null || !ReferenceEquals(attack.Initiator, Actor) || !ReferenceEquals(attack.Target, Struck) ||
                    attack.IsCharge != Charge || attack.IsAttackOfOpportunity != Opportunity ||
                    !ReferenceEquals(exact.Executor, Actor) || !ReferenceEquals(exact.Target?.Unit, Target) ||
                    (exact is UnitAttackOfOpportunity) != Opportunity || !ReferenceEquals(exact, Command ?? Current())) return false;
                Command = exact;
                return true;
            }
        }

        private sealed class Swing
        {
            internal UnitCommand Command;
            internal RuleAttackRoll Roll;
            internal RuleCalculateDamage Calculation;
        }

        private AttackOrder primary, companion, maintained;
        private JObject attackStep, attackResult;
        private readonly List<Swing> swings = new List<Swing>();

        internal void BeginStep(JObject step, JObject result)
        {
            Step = (string)step["id"];
            primary = companion = null;
            landed = false;
            stockShell = null;
            granted.Clear();
            swings.Clear();
            var kind = (string)step["do"];
            if (kind == "stop") maintained = null;
            var waiting = kind == "wait" && step["dice"]?.Any(d => (string)d["roll"] == "attack") == true;
            attackStep = kind == "attack" || kind == "charge" || waiting ? step : null;
            attackResult = result;
            if (waiting)
            {
                if (maintained == null) throw new InvalidOperationException("A companion attack requires a held order");
                ArmAttack(units.Single(unit => name(unit) == (string)step["unit"]), maintained.Target, maintained.Current);
            }
        }

        internal void ArmAttack(UnitEntityData actor, UnitEntityData target, Func<UnitCommand> current)
        {
            var actorName = name(actor);
            var waiting = (string)attackStep["do"] == "wait";
            var also = actorName != null && actorName == (string)attackStep["also"];
            if (actorName == null || actorName != (string)attackStep[also ? "also" : waiting ? "unit" : "actor"] ||
                target == null || !waiting && name(target) != (string)attackStep["target"] ||
                (also ? companion != null || primary == null : primary != null))
                throw new InvalidOperationException("Unexpected attack order for " + Step);
            var taker = (string)attackStep["taker"];
            var bound = new AttackOrder { Actor = actor, Target = target, Struck = taker == null ? target : units.Single(unit => name(unit) == taker), Current = current,
                Charge = (string)attackStep["do"] == "charge", Opportunity = (bool?)attackStep["opportunity"] == true };
            if (also) companion = bound;
            else
            {
                primary = bound;
                if ((bool?)attackStep["hold"] == true) maintained = bound;
                attackResult["issued"] = Events.Count;
            }
        }

        // The mount's single command can deliver several charged blows with Pounce.
        internal void ArmFollowThrough(UnitEntityData mount, Func<UnitCommand> current)
        {
            if (primary?.Charge != true || companion != null || ReferenceEquals(mount, primary.Actor))
                throw new InvalidOperationException("Unexpected attack after the charge of " + Step);
            companion = new AttackOrder { Actor = mount, Target = primary.Target, Struck = primary.Target, Current = current, Charge = true };
        }

        internal int PlanAttacks => primary?.Attacks ?? 0;

        private void Delivered(RuleAttackWithWeapon attack, UnitCommand exact)
        {
            if (attackStep == null || Step != (string)attackStep["id"]) return;
            var own = primary?.Owns(attack, exact) == true ? primary : companion?.Owns(attack, exact) == true ? companion : null;
            if (own == null) return;
            own.Attacks++;
            attackResult[own == primary ? "order" : "alsoOrder"] = Id(exact);
        }

        // A step that declares the death of a ridden animal declares its rider's landing with it. The game finds the animal dead only after the
        // blow's own act, and the rider lands then: this one Mobility check of exactly that rider, once, with the struck animal dead.
        private bool landed;
        private bool Lands(Force force) => (bool?)attackStep["kills"] == true && (bool?)attackStep["unseats"] == true && force.Roll == "skill" && force.Unit != null &&
            name(force.Unit) != null && name(force.Unit) + "Mount" == name(primary.Struck);
        private bool Landing(Force force, RulebookEvent rule)
        {
            var check = rule as RuleSkillCheck;
            return !landed && check != null && check.StatType == StatType.SkillMobility && ReferenceEquals(check.Initiator, force.Unit) &&
                primary.Struck.Descriptor.State.IsDead && swings.Any(swing => ReferenceEquals(swing.Command, primary.Command));
        }

        // The native roll knows its weapon rule before that rule publishes AttackRoll. Require the
        // direct roll on the live attack, not a nested roll or another rule with the same die value.
        private bool OwnsDie(Force force, string rollName, RulebookEvent rule)
        {
            if (attackStep == null) return true;
            if (primary == null || Step != (string)attackStep["id"]) return false;
            // The landing's die is the landing's alone: no check of the blow itself, such as the rider's own defense, takes it.
            if (Lands(force)) return primary.Acted && Landing(force, rule) && (landed = true);
            var calc = rule as RuleCalculateDamage;
            var roll = rule as RuleAttackRoll ?? calc?.ParentRule?.AttackRoll;
            if (!(rule is RuleAttackRoll) && calc == null)
            {
                // The bull rush waits for the last blow of the mount that struck beside the rider.
                if (rule is RuleCombatManeuver push && push.Type == CombatManeuver.BullRush && primary.Charge && primary.Acted &&
                    companion?.Command is UnitAttack mountStrike && companion.Attacks > 0 && companion.Attacks == mountStrike.AllAttacks.Count)
                    return ReferenceEquals(push.Initiator, primary.Actor) && ReferenceEquals(push.Target, primary.Target) &&
                        swings.Any(s => ReferenceEquals(s.Command, primary.Command)) &&
                        !Rulebook.CurrentContext.EventStack.OfType<RuleAttackWithWeapon>().Any();
                // A trip, defense check, save or duration can run in the first weapon rule
                // or immediately after it, still within the same command's first act.
                if (primary.Acted || !swings.Any(s => ReferenceEquals(s.Command, primary.Command))) return false;
                var nested = Rulebook.CurrentContext.EventStack.OfType<RuleAttackWithWeapon>().LastOrDefault();
                return nested == null || ReferenceEquals(nested, swings[0].Roll.RuleAttackWithWeapon);
            }
            var attack = roll?.RuleAttackWithWeapon;
            if (attack == null || !ReferenceEquals(roll.Initiator, force.Unit) || !ReferenceEquals(attack.Initiator, force.Unit) ||
                !ReferenceEquals(roll.Target, primary.Struck) || !ReferenceEquals(attack.Target, primary.Struck)) return false;
            var stack = Rulebook.CurrentContext.EventStack;
            if (!ReferenceEquals(stack.FirstOrDefault(), attack)) return false;
            var command = OrderOf(attack);
            if (command == null) return false;
            var ordinal = force.Used.Count;
            if (rollName == "attack")
            {
                if (!ReferenceEquals(stack.Skip(1).FirstOrDefault(), roll)) return false;
                var own = ReferenceEquals(force.Unit, primary.Actor) ? primary : ReferenceEquals(force.Unit, companion?.Actor) ? companion : null;
                if (ordinal != swings.Count(s => ReferenceEquals(s.Roll.Initiator, force.Unit))) return false;
                if (own != null && (ordinal == 0 || own.Charge || (bool?)attackStep["full"] == true))
                {
                    if (attack.AttackNumber != ordinal || !own.Owns(attack, command)) return false;
                }
                // Some plans declare the answers to the ordered critical too. They are separate
                // reaction commands, and must answer a roll already bound to this same action.
                else if (!Answer(attack, command, roll)) return false;
                swings.Add(new Swing { Command = command, Roll = roll });
                return true;
            }
            // Confirmations follow the declared swings. Repeated damage values are the chunks
            // or critical multiples of a single calculation, never a later swing's damage.
            var swing = swings.Where(s => ReferenceEquals(s.Roll.Initiator, force.Unit)).Skip(calc == null ? ordinal : 0).FirstOrDefault();
            if (swing == null || !ReferenceEquals(swing.Command, command) || !ReferenceEquals(swing.Roll, roll)) return false;
            if (calc == null) return ReferenceEquals(stack.Skip(1).FirstOrDefault(), roll);
            if (!ReferenceEquals(attack.AttackRoll, roll) || !ReferenceEquals(calc.ParentRule, attack.MeleeDamage) ||
                !ReferenceEquals(calc.Target, primary.Struck) || !ReferenceEquals(calc.ParentRule.Target, primary.Struck) ||
                !ReferenceEquals(calc.ParentRule.Initiator, force.Unit) || calc.ParentRule.IsFake ||
                !ReferenceEquals(Rulebook.CurrentContext.PreviousEvent, calc.ParentRule)) return false;
            if (swing.Calculation == null) swing.Calculation = calc;
            return ReferenceEquals(swing.Calculation, calc);
        }

        private bool Answer(RuleAttackWithWeapon attack, UnitCommand command, RuleAttackRoll roll)
        {
            if (!(command is UnitAttackOfOpportunity reaction) || !attack.IsAttackOfOpportunity || attack.IsCharge ||
                attack.AttackNumber != 0 || !ReferenceEquals(reaction.Executor, attack.Initiator) ||
                !ReferenceEquals(reaction.Target, attack.Target) || swings.Any(s => ReferenceEquals(s.Command, reaction))) return false;
            CavalierOpportunity.Answered(reaction, out _, out var cause);
            if (cause != null) return swings.Any(s => ReferenceEquals(s.Roll, cause));
            // Native teamwork feats ask the controller directly, outside the mod's request table.
            var request = granted.SingleOrDefault(r => ReferenceEquals(r.Command, reaction));
            if (request == null || request.Row["answer"] != null || (int)request.Row["n"] <= (int)attackResult["issued"] ||
                !swings.Any(s => ReferenceEquals(s.Roll, request.Cause))) return false;
            request.Row["answer"] = Id(roll);
            return true;
        }

        // formula is the exact native roll, such as 1d6: another number of dice or another die is not this declaration's.
        internal void Declare(UnitEntityData unit, string roll, string formula, int[] values)
        {
            var dice = formula.Split('d');
            var force = new Force { Unit = unit, Roll = roll, Rolls = int.Parse(dice[0]), Die = int.Parse(dice[1]), Values = new Queue<int>(values), Used = new JArray(), Number = forces.Count + 1 };
            forces.Add(force);
            Forced.Add(new JObject { ["number"] = force.Number, ["step"] = Step, ["unit"] = name(unit) ?? "*", ["roll"] = roll, ["die"] = formula, ["values"] = new JArray(values), ["used"] = force.Used });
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

        // The state carries the count asked for and the declaration's number: the native method counts its own argument down.
        private static bool BeforeDie(int rolls, DiceType dice, ref int __result, ref int[] __state)
        {
            __state = new[] { rolls, 0 };
            var trace = active;
            if (trace == null) return true;
            try
            {
                var rule = Asking();
                var sides = dice.Sides();
                var roll = RollName(rule, sides);
                foreach (var force in trace.forces)
                {
                    if (force.Values.Count == 0 || force.Rolls != rolls || force.Die != sides || force.Roll != "*" && force.Roll != roll || force.Unit != null && !ReferenceEquals(force.Unit, rule?.Initiator)) continue;
                    if (!trace.OwnsDie(force, roll, rule)) continue;
                    if (!trace.live()) { trace.forces.ForEach(f => f.Values.Clear()); throw new InvalidOperationException("The run's custody ended; the declared dice are disarmed."); }
                    var value = force.Values.Peek();
                    if (value < rolls || value > rolls * sides) throw new InvalidOperationException(value + " is not a " + rolls + "d" + sides);
                    __result = force.Values.Dequeue();
                    __state[1] = force.Number;
                    return false;
                }
            }
            catch (Exception error) { trace.Fault("force", error); }
            return true;
        }

        private static void AfterDie(DiceType dice, int __result, int[] __state)
        {
            var trace = active;
            if (trace == null) return;
            try
            {
                var rule = Asking();
                if (rule != null && !trace.Known(rule) && __state[1] == 0) return;
                var row = trace.Add("die");
                row["rule"] = Id(rule);
                row["roll"] = RollName(rule, dice.Sides());
                row["by"] = trace.Who(rule?.Initiator);
                row["rolls"] = __state[0];
                row["die"] = dice.Sides();
                row["value"] = __result;
                if (__state[1] == 0) return;
                row["forced"] = __state[1];
                trace.forces[__state[1] - 1].Used.Add(row["n"]);
            }
            catch (Exception error) { trace.Fault("die", error); }
        }

        private static void Counting(BaseDamage damage) => active?.counted.Add(new KeyValuePair<BaseDamage, int?>(damage, damage.CriticalModifier));

        // ---- rows

        // A running number for each object, held only as long as the object. The runtime's own identity hash is an address here: the first
        // native run gave two commands, 27 seconds apart, the same one.
        private sealed class Number { internal readonly int Value = ++numbered; }
        private static int numbered;
        private static readonly ConditionalWeakTable<object, Number> numbers = new ConditionalWeakTable<object, Number>();
        internal static int Id(object value) => value == null ? 0 : numbers.GetValue(value, key => new Number()).Value;
        internal static string Of(BlueprintScriptableObject blueprint) => blueprint == null ? null : NameOf(blueprint) + ":" + blueprint.AssetGuid;
        // The engine's own name of an asset, which the offline gate has to supply.
        private static Func<BlueprintScriptableObject, string> NameOf = blueprint => blueprint.name;
        private static string Of(Fact fact) => Of(fact?.Blueprint);
        private static double Round(double value) => Math.Round(value, 3);
        internal static double Now => Round(Game.Instance.TimeController.GameTime.TotalSeconds);
        internal string Who(UnitEntityData unit) => name(unit) ?? unit?.UniqueId;
        internal IEnumerable<UnitEntityData> Hostiles(UnitEntityData of) => units.Where(u => u.IsInState && u.View != null && u.IsEnemy(of));
        internal bool CommandsDrained => units.All(u => !u.IsInState || u.Commands.Empty && u.Commands.Queue.Count == 0);
        internal bool ReactionsDrained => units.All(u => !u.IsInState || !CavalierOpportunity.Waiting(u));
        internal JArray EncounterRoster() => Rows(units, u => new JObject { ["id"] = u.UniqueId, ["key"] = Who(u) });
        private bool Known(RulebookEvent rule) => name(rule.Initiator) != null || name(rule.GetRuleTarget()) != null;

        private JObject Add(string kind)
        {
            if (Events.Count >= Bound) throw new InvalidOperationException("The trace bound of " + Bound + " events was reached.");
            var row = new JObject { ["n"] = Events.Count + 1, ["f"] = frame(), ["t"] = Now, ["step"] = Step, ["k"] = kind };
            if (CombatController.IsInTurnBasedCombat())
            {
                var controller = Game.Instance.TurnBasedCombatController;
                row["turn"] = new JArray(controller.RoundNumber, Who(controller.CurrentTurn?.Unit), Round(controller.TurnStartTime.TotalSeconds));
            }
            Events.Add(row);
            return row;
        }

        private static JArray Rows<T>(IEnumerable<T> values, Func<T, JToken> row) => new JArray(values.Select(row).Cast<object>().ToArray());

        private static JArray Modifiers(ModifiableValue stat) => Rows(stat.Modifiers.Where(m => m.ModValue != 0),
            m => new JObject { ["v"] = m.ModValue, ["d"] = m.ModDescriptor.ToString(), ["s"] = Of(m.Source) ?? Of(m.ItemSource?.Blueprint) });

        internal static JArray Sources(List<BonusSource> sources) => Rows(sources ?? new List<BonusSource>(), s => new JObject { ["v"] = s.Bonus, ["s"] = Of(s.Source) });

        // One value, or for a native reroll the value used followed by every die of it.
        internal static JToken Dice(RulebookEvent.RollEntry roll) => roll.RollHistory == null || roll.RollHistory.Count < 2 ? (JToken)roll.Value : new JArray(new[] { roll.Value }.Concat(roll.RollHistory));

        private static string Reason(RulebookEvent rule) => Of(rule.Reason?.Fact) ?? Of(rule.Reason?.Ability?.Blueprint) ?? Of(rule.Reason?.Context?.AssociatedBlueprint) ?? rule.Reason?.Rule?.GetType().Name;

        // The outcome of a roll that native content may still change after it was made. It is written at once; a later change is written as
        // final on the same row.
        private static JObject Outcome(RulebookEvent rule)
        {
            var roll = rule as RuleAttackRoll;
            if (roll != null) return new JObject { ["d20"] = Dice(roll.Roll), ["result"] = roll.Result.ToString(), ["hit"] = roll.IsHit, ["confirmed"] = roll.IsCriticalConfirmed,
                ["threat"] = roll.IsCriticalRoll, ["confirmRoll"] = Dice(roll.CriticalConfirmationRoll) };
            var save = rule as RuleSavingThrow;
            if (save != null) return new JObject { ["d20"] = Dice(save.D20), ["total"] = save.RollResult, ["passed"] = save.IsPassed };
            var maneuver = rule as RuleCombatManeuver;
            if (maneuver != null) return new JObject { ["d20"] = Dice(maneuver.InitiatorRoll), ["success"] = (int)maneuver.InitiatorRoll != 0 && maneuver.Success };
            var skill = rule as RuleSkillCheck;
            return skill == null ? null : new JObject { ["d20"] = Dice(skill.D20), ["total"] = skill.RollResult, ["passed"] = skill.IsPassed };
        }

        internal void Flush()
        {
            Turns();
            // A speed that changed since the last frame: whatever changed it, and only for a named unit.
            foreach (var unit in units.Where(unit => unit.IsInState))
            {
                var speed = unit.Stats.Speed.ModifiedValue;
                int last;
                if (speeds.TryGetValue(unit, out last) && last != speed) { var row = Begin("speed", unit); if (row != null) row["v"] = speed; }
                speeds[unit] = speed;
            }
            foreach (var entry in open)
            {
                var now = Outcome(entry.Value);
                if (now != null && now.Properties().Any(property => !JToken.DeepEquals(entry.Key[property.Name], property.Value))) entry.Key["final"] = now;
            }
            open.Clear();
            counted.Clear();
            // Native charges a command's action right after its act: what its unit has to wait for then, before any later act.
            foreach (var entry in paying)
            {
                var cooldown = entry.Value.CombatState.Cooldown;
                entry.Key["paid"] = new JArray(Round(cooldown.StandardAction), Round(cooldown.MoveAction), Round(cooldown.SwiftAction));
            }
            paying.Clear();
        }

        // The turns as they run: each start is native's own announcement (a ridden mount's preparation too, inside its rider's turn), each end the
        // moment the engine has another turn or none.
        private readonly Dictionary<UnitEntityData, int> speeds = new Dictionary<UnitEntityData, int>();
        private TurnController running;

        private void Turns(UnitEntityData starts = null)
        {
            var turn = CombatController.IsInTurnBasedCombat() ? Game.Instance.TurnBasedCombatController.CurrentTurn : null;
            if (!ReferenceEquals(turn, running) || running?.Status == TurnController.TurnStatus.Ended) TurnRow("end", running?.Unit);
            running = turn?.Status == TurnController.TurnStatus.Ended ? null : turn;
            TurnRow("start", starts);
        }

        private void TurnRow(string phase, UnitEntityData unit)
        {
            if (unit == null) return;
            var row = Begin("turn", unit);
            if (row != null) row["phase"] = phase;
        }

        public void HandleTurnStarted(UnitEntityData unit) => Turns(unit);
        public void HandleSurpriseRoundStarted() { }
        public void HandleRoundStarted(int round) { }
        public void HandleUnitControlChanged(UnitEntityData unit) { }
        public void HandleUnitNotSurprised(UnitEntityData unit, RuleSkillCheck perceptionCheck) { }

        private readonly List<KeyValuePair<JObject, UnitEntityData>> paying = new List<KeyValuePair<JObject, UnitEntityData>>();

        // Every named unit's place and action state, before and after what a strike does.
        internal int Frame => frame();

        private RuleCalculateAC armorRule;
        private JArray armor;
        private JObject around;
        private RuleSavingThrow ableRule;
        private JArray able;

        // At one armor class of a ridden unit, by native facts: who rides it, which living marks that rider has, and whom the mount and the
        // rider threaten themselves as foes (reach, body, sight, weapon and the ability to act and attack).
        private JObject Around(UnitEntityData target)
        {
            var rider = units.FirstOrDefault(unit => ReferenceEquals(MountedPatchController.MountOf(unit), target));
            if (rider == null) return null;
            var mark = Domain.CavalierBlueprintIds.Guid("Challenge.Buff");
            JArray Foes(UnitEntityData of) => Rows(units.Where(unit => unit.IsInState && of.IsEnemy(unit) && !of.Descriptor.State.HasCondition(UnitCondition.CanNotAttack) && of.IsEngage(unit)), unit => name(unit));
            return new JObject { ["rider"] = name(rider), ["mount"] = target.UniqueId,
                ["marks"] = Rows(units.Where(unit => unit.IsInState && unit.Descriptor.State.IsConscious && unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Any(b => b.Active && b.Blueprint.AssetGuid == mark && ReferenceEquals(b.Context?.MaybeCaster, rider))), unit => name(unit)),
                ["mountThreatens"] = Foes(target), ["riderThreatens"] = Foes(rider) };
        }

        private JObject Standing()
        {
            var all = new JObject();
            foreach (var unit in units.Where(unit => unit.IsInState))
            {
                var actions = unit.CombatState.Cooldown;
                all[name(unit)] = new JArray(Round(unit.Position.x), Round(unit.Position.z), Round(actions.StandardAction), Round(actions.MoveAction), Round(actions.SwiftAction), unit.CombatState.AttackOfOpportunityCount);
            }
            return all;
        }

        // The finished damage of the weapon statistics, from which the native attack creates its own bundle.
        private static JArray Prepared(RuleCalculateWeaponStats weapon) => Rows(weapon.DamageDescription,
            d => new JArray(d.Dice.ToString(), d.Bonus, d.TypeDescription.Type == DamageType.Energy ? d.TypeDescription.Energy.ToString() : d.TypeDescription.Type.ToString()));

        // ---- native rules (global handlers run before the target's and the initiator's own)

        public void OnEventAboutToTrigger(RuleAttackWithWeapon rule) { }
        public void OnEventAboutToTrigger(RuleAttackRoll rule) { }
        public void OnEventAboutToTrigger(RuleCalculateWeaponStats rule) { }
        public void OnEventAboutToTrigger(RuleCalculateDamage rule) { }
        public void OnEventAboutToTrigger(RuleDealDamage rule) { }
        // Whether the unit can react at this moment, before the save is resolved: its initiative, its ability to act, its swift action.
        public void OnEventAboutToTrigger(RuleSavingThrow rule)
        {
            try
            {
                var unit = rule.Initiator;
                if (!Known(rule)) return;
                ableRule = rule;
                able = new JArray(!unit.IsInCombat || unit.CombatState.CanActInCombat, unit.Descriptor.State.IsConscious && unit.Descriptor.State.CanAct && !unit.Descriptor.State.IsHelpless, unit.HasSwiftAction());
            }
            catch (Exception error) { Fault("able", error); }
        }
        public void OnEventAboutToTrigger(RuleCombatManeuver rule) { try { if (Known(rule)) before = Standing(); } catch (Exception error) { Fault("before", error); } }
        public void OnEventAboutToTrigger(RuleCalculateCMB rule) { }
        public void OnEventAboutToTrigger(RuleCalculateCMD rule) { }
        public void OnEventAboutToTrigger(RuleInitiativeRoll rule) { }
        public void OnEventAboutToTrigger(RuleSkillCheck rule) { }
        public void OnEventAboutToTrigger(RuleCalculateAC rule) { }
        // The armor class with the modifiers that stand only inside its own rule; the roll that asked for it records them.
        public void OnEventDidTrigger(RuleCalculateAC rule) { if (!rule.IsCritical && Known(rule)) { armorRule = rule; armor = Modifiers(rule.Target.Stats.AC); try { around = Around(rule.Target); } catch (Exception error) { Fault("around", error); } } }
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
                if (outcome != null) row.Merge(outcome);
                if (outcome != null || kind == "calc") open.Add(new KeyValuePair<JObject, RulebookEvent>(row, rule));
                Write(row, kind, rule);
            }
            catch (Exception error) { Fault(kind, error); }
        }

        internal Func<UnitEntityData, JObject> ChargeObservation;

        private void Write(JObject row, string kind, RulebookEvent rule)
        {
            switch (kind)
            {
                case "attack":
                    var attack = (RuleAttackWithWeapon)rule;
                    row["weapon"] = Of(attack.Weapon?.Blueprint);
                    row["category"] = attack.Weapon?.Blueprint.Category.ToString();
                    row["roll"] = Id(attack.AttackRoll);
                    row["deal"] = Id(attack.MeleeDamage);
                    row["charge"] = attack.IsCharge;
                    row["opportunity"] = attack.IsAttackOfOpportunity;
                    row["full"] = attack.IsFullAttack;
                    row["first"] = attack.IsFirstAttack;
                    row["number"] = attack.AttackNumber;
                    row["count"] = attack.AttacksCount;
                    // The game's own condition (ManeuverOnAttack): a bite trips nobody who lies already or is getting up.
                    row["down"] = attack.Target != null && (attack.Target.Descriptor.State.Prone.Active || attack.Target.View != null && attack.Target.View.IsGetUp);
                    var command = OrderOf(attack);
                    row["order"] = Id(command);
                    if (command is UnitAttackOfOpportunity reaction)
                    {
                        CavalierOpportunity.Answered(reaction, out _, out var cause);
                        row["cause"] = Id(cause);
                    }
                    Delivered(attack, command);
                    row["qualifies"] = CavalierChargeEffects.IsQualifying(attack, attack.Initiator);
                    row["standing"] = Standing();
                    // Who threatens the target at this strike: the native test of reach, body, sight and weapon, for each named unit.
                    row["threats"] = Rows(units.Where(unit => unit.IsInState && unit != attack.Target && unit.IsEngage(attack.Target)), unit => name(unit));
                    // Who still waits for his initiative at this strike.
                    row["waiting"] = Rows(units.Where(unit => unit.IsInState && unit.CombatState.IsWaitingInitiative), unit => name(unit));
                    // The other side at this strike: conscious, in the fight, in sight and natively targetable.
                    row["foes"] = Rows(units.Where(unit => unit.IsInState && unit != attack.Target && unit.IsEnemy(attack.Initiator)), unit => new JArray(name(unit), unit.Descriptor.State.IsConscious && unit.HPLeft > 0, unit.IsInCombat, unit.IsVisibleForPlayer, !UnitCommand.CommandTargetUntargetable(attack.Initiator, unit)));
                    // Which of them sees the attacker, one viewer at a time: blind, the attacker unseen by it, its own native line of sight.
                    row["sight"] = Rows(units.Where(unit => unit.IsInState && unit != attack.Target && unit.IsEnemy(attack.Initiator)), unit => new JArray(name(unit), unit.Descriptor.State.HasCondition(UnitCondition.Blindness),
                        attack.Initiator.Descriptor.State.HasCondition(UnitCondition.Invisible) && !unit.Descriptor.IsSeeInvisibility, unit.HasLOS(attack.Initiator)));
                    // The attacker's preferences as they stand at this strike: switched on and running are two native states.
                    row["toggles"] = Rows(attack.Initiator.Descriptor.ActivatableAbilities.Enumerable.Where(a => a.IsOn || a.IsRunning), a => new JArray(Of(a.Blueprint), a.IsOn, a.IsRunning));
                    return;
                case "roll":
                    var roll = (RuleAttackRoll)rule;
                    row["attack"] = Id(roll.RuleAttackWithWeapon);
                    row["charge"] = roll.RuleAttackWithWeapon?.IsCharge == true;
                    // The game's own charge effect is the rider's: his mount charges without one.
                    if (ChargeObservation != null && roll.RuleAttackWithWeapon?.IsCharge == true && !ReferenceEquals(roll.Initiator, companion?.Actor))
                        row["chargePath"] = ChargeObservation(roll.Initiator);
                    row["bonus"] = roll.AttackBonus;
                    row["sources"] = Sources(roll.AttackBonusRule?.BonusSources);
                    row["modifiers"] = Modifiers(roll.Initiator.Stats.AdditionalAttackBonus);
                    row["calculation"] = NativeAttackBonusEvidence.Capture(roll);
                    row["ac"] = roll.TargetAC;
                    row["acSources"] = Sources(roll.ACRule?.BonusSources);
                    row["acModifiers"] = armorRule != null && ReferenceEquals(roll.ACRule, armorRule) ? armor : Modifiers(roll.Target.Stats.AC);
                    if (armorRule != null && ReferenceEquals(roll.ACRule, armorRule) && around != null) row["around"] = around;
                    row["flatFooted"] = roll.IsTargetFlatFooted;
                    // The interval of this roll: a charge doubles it after the weapon's own statistics were calculated.
                    row["nativeEdge"] = roll.Weapon.Blueprint.CriticalRollEdge;
                    row["edge"] = roll.WeaponStats.CriticalEdge;
                    row["edgeBonus"] = roll.WeaponStats.CriticalEdgeBonus;
                    row["doubleEdge"] = roll.WeaponStats.DoubleCriticalEdge;
                    row["multiplier"] = roll.WeaponStats.CriticalMultiplier;
                    row["prepared"] = Prepared(roll.WeaponStats);
                    row["sneakDice"] = roll.Initiator.Stats.SneakAttack.ModifiedValue;
                    row["confirmBonus"] = roll.CriticalConfirmationBonus;
                    row["autoConfirm"] = roll.AutoCriticalConfirmation;
                    if (roll.IsCriticalRoll) row["rewriters"] = new JArray(RollRewriters());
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
                    row["twoHanded"] = weapon.Weapon.HoldInTwoHands;
                    row["nativeEdge"] = weapon.Weapon.Blueprint.CriticalRollEdge;
                    row["edge"] = weapon.CriticalEdge;
                    row["edgeBonus"] = weapon.CriticalEdgeBonus;
                    row["doubleEdge"] = weapon.DoubleCriticalEdge;
                    row["multiplier"] = weapon.CriticalMultiplier;
                    row["statBonus"] = weapon.BonusDamage;
                    row["additional"] = weapon.Initiator.Stats.AdditionalDamage.ModifiedValue;
                    row["modifiers"] = Modifiers(weapon.Initiator.Stats.AdditionalDamage);
                    row["damage"] = Prepared(weapon);
                    return;
                case "calc":
                    var calculation = (RuleCalculateDamage)rule;
                    row["deal"] = Id(calculation.ParentRule);
                    row["chunks"] = Rows(calculation.CalculatedDamage, value =>
                    {
                        var d = value.Source;
                        var energy = d as EnergyDamage;
                        var used = counted.FindIndex(c => ReferenceEquals(c.Key, d));
                        if (used < 0) throw new InvalidOperationException("The counted multiplier of a chunk was not observed.");
                        return new JObject { ["dice"] = d.Dice.ToString(), ["bonus"] = d.Bonus, ["bonusTarget"] = d.BonusTargetRelated, ["critical"] = counted[used].Value, ["kept"] = d.CriticalModifier,
                            ["weapon"] = ReferenceEquals(d, calculation.DamageBundle.WeaponDamage), ["precision"] = d.Precision, ["type"] = energy == null ? d.Type.ToString() : energy.EnergyType.ToString(),
                            ["alignment"] = d.AlignmentsMask.ToString(), ["ignores"] = d.IgnoreReduction, ["maximized"] = d.Maximized, ["factors"] = new JArray(d.EmpowerBonus, d.Vulnerability, d.Durability, d.Half ? .5f : 1f), ["preRolled"] = d.PreRolledValue,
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
                    // The target's own handlers reduce the calculated damage after this observer saw the calculation.
                    var reduced = (JArray)open.FirstOrDefault(e => ReferenceEquals(e.Value, deal.Calculate)).Key?["chunks"];
                    for (var i = 0; reduced != null && i < reduced.Count; i++)
                    {
                        var value = deal.Calculate.CalculatedDamage[i];
                        reduced[i]["reduction"] = value.Reduction;
                        reduced[i]["immune"] = value.Source.Immune;
                        reduced[i]["after"] = value.Source.Immune ? 0 : value.FinalValue;
                    }
                    row["source"] = Reason(rule);
                    return;
                case "save":
                    var save = (RuleSavingThrow)rule;
                    row["type"] = save.Type.ToString();
                    row["dc"] = save.DifficultyClass;
                    row["stat"] = save.StatValue;
                    row["bonus"] = save.SuccessBonus;
                    row["modifiers"] = Modifiers(save.Initiator.Stats.GetStat(save.StatType));
                    row["auto"] = save.AutoPass;
                    row["reroll"] = save.D20.RerollSource;
                    if (ReferenceEquals(ableRule, save)) row["able"] = able;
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
                    row["before"] = before;
                    row["standing"] = Standing();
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
                    if (init.IsOverriden) row["overridden"] = true;   // the game set the result: a summon's is its caster's, a returning fighter keeps his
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
            ["seconds"] = buff.IsPermanent ? null : (double?)Round(buff.TimeLeft.TotalSeconds), ["end"] = buff.IsPermanent ? null : (double?)Round(buff.EndTime.TotalSeconds) };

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
            if (row == null) return;
            row["to"] = Who(target);
            // Raised before native takes this one off.
            row["left"] = attacker.CombatState.AttackOfOpportunityCount;
        }

        public void HandleUnitCommandDidStart(UnitCommand command) => CommandRow("start", command);
        public void HandleUnitCommandDidAct(UnitCommand command) => CommandRow("act", command);
        public void HandleUnitCommandDidEnd(UnitCommand command) => CommandRow("end", command);

        // A native attack plan in its order, by the names the attack rows use.
        private static JArray Weapons(IEnumerable<AttackHandInfo> plan) => Rows(plan ?? new AttackHandInfo[0], attack => Of(attack.Weapon?.Blueprint));

        private void CommandRow(string phase, UnitCommand command)
        {
            if (phase == "act" && primary != null && ReferenceEquals(primary.Command, command)) primary.Acted = true;
            var row = Begin("command", command.Executor);
            if (row == null) return;
            row["phase"] = phase;
            row["command"] = Id(command);
            if (stockShell != null && ReferenceEquals(primary.Command, command)) row["shell"] = Id(stockShell);
            row["type"] = command.GetType().Name;
            row["action"] = command.Type.ToString();
            row["to"] = Who(command.Target?.Unit);
            row["ability"] = Of((command as UnitUseAbility)?.Spell?.Blueprint);
            // Native charges such a command nothing: something else has paid for it.
            row["free"] = command.IsIgnoreCooldown;
            row["result"] = command.Result.ToString();
            // The paired command starts its native attack clock after the approach.
            if (phase == "act" && command is MountedPairAttackCommand) row["attackAge"] = Round(command.TimeSinceStart);
            // What a pair's attack still owes when it starts, and whether its actor then waits for his initiative; why it ended.
            if (phase == "start" && command is MountedPairAttackCommand)
            {
                row["owed"] = Round(command.Executor.CombatState.Cooldown.StandardAction);
                row["waiting"] = command.Executor.CombatState.IsWaitingInitiative;
            }
            // The game ends an attack on a lost target too, before the pair does, and gives no reason: what held at that moment is kept beside
            // the cause of an interrupted attack.
            if (phase == "end" && command is MountedPairAttackCommand over)
            {
                row["cause"] = over.ObservedEndCause.ToString();
                if (over.Result == UnitCommand.ResultType.Interrupt)
                {
                    row["lost"] = over.TargetInvalidNow();
                    row["life"] = over.Target?.Descriptor.State.LifeState.ToString();
                    row["able"] = over.Executor.IsInState && over.Executor.Descriptor.State.CanAct;
                    row["asked"] = over.InterruptAsSoonAsPossible || over.ShouldBeInterrupted;
                }
            }
            // The mount's charge strike: the plan this command runs, the one admitted before it, and the live feature the native replan saw when it began.
            if (phase == "act" && command is MountedPairAttackCommand strike && strike.MountPounceAtStart.HasValue)
                row["plan"] = new JObject { ["pounce"] = strike.MountPounceAtStart, ["feature"] = strike.MountHadPounceAtStart, ["staggered"] = strike.MountStaggeredAtStart, ["slot"] = strike.MountHeldSlotAtStart,
                    ["full"] = strike.IsFullAttack, ["single"] = strike.IsSingleAttack, ["count"] = strike.AllAttacks.Count, ["charged"] = Who(strike.MountChargeTarget),
                    ["weapons"] = Weapons(strike.AllAttacks), ["admitted"] = Weapons(strike.MountPlanBeforeStart) };
            if (phase == "act") paying.Add(new KeyValuePair<JObject, UnitEntityData>(row, command.Executor));
            if (!(command is UnitAttackOfOpportunity reaction)) return;
            CavalierOpportunity.Answered(reaction, out var source, out var cause);
            row["source"] = Of((source as GameLogicComponent)?.Fact?.Blueprint);
            row["cause"] = Id(cause);
            var native = granted.SingleOrDefault(r => ReferenceEquals(r.Command, reaction));
            if (native != null) row["request"] = (int)native.Row["n"];
        }

        // One unit's native state: hit points, position, action cooldowns and reactions, conditions, buffs, resources and toggles switched on.
        internal JObject State(UnitEntityData unit)
        {
            var d = unit.Descriptor;
            var cooldown = unit.CombatState.Cooldown;
            return new JObject {
                ["unit"] = name(unit), ["f"] = frame(), ["t"] = Now, ["life"] = d.State.LifeState.ToString(), ["size"] = d.State.Size.ToString(), ["hp"] = unit.HPLeft,
                ["at"] = new JArray(Round(unit.Position.x), Round(unit.Position.y), Round(unit.Position.z)), ["combat"] = unit.IsInCombat, ["prone"] = d.State.Prone.Active,
                ["actions"] = new JArray(Round(cooldown.StandardAction), Round(cooldown.MoveAction), Round(cooldown.SwiftAction), unit.CombatState.AttackOfOpportunityCount),
                ["idle"] = unit.Commands.Empty, ["waits"] = unit.CombatState.IsWaitingInitiative, ["speed"] = d.Stats.Speed.ModifiedValue,
                ["stats"] = RuntimeAutomationHost.PlanStats(unit, StatType.Strength, StatType.Charisma, StatType.AC, StatType.SaveFortitude, StatType.SaveReflex, StatType.SaveWill, StatType.SkillPersuasion, StatType.AdditionalAttackBonus, StatType.AdditionalDamage),
                ["conditions"] = Rows(Enum.GetValues(typeof(UnitCondition)).Cast<UnitCondition>().Where(d.State.HasCondition), c => c.ToString()),
                ["buffs"] = Rows(d.Buffs.RawFacts.OfType<Buff>(), BuffFacts),
                ["resources"] = Rows(d.Resources.PersistantResources, r => new JArray(Of(r.Blueprint), r.Amount)),
                ["toggles"] = Rows(d.ActivatableAbilities.Enumerable.Where(a => a.IsOn), a => Of(a.Blueprint)) };
        }
    }
}
