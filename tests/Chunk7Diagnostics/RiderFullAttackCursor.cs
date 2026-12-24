// The production hooks (Integration/PairedRiderFullAttack.cs) and travel reader (MountedMovementStateAdapter.MountMetres.cs), whole files, inside
// a small model of native's hover loop (TurnController.SetHighlighted, UpdateActionPredictions, UpdateSmartCursorVariants, TryChangeSmartAction).
// The model follows the decompiled order of steps; scripts/Test-MmrAttackOrdersNativeContract.ps1 pins its main facts. It is no game run.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.TurnBasedMode;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using TurnBased.Controllers;

namespace UnityEngine { public struct Vector3 { public float x, y, z; public Vector3(float x) { this.x = x; y = z = 0; } } }
namespace Kingmaker.Utility { using UnityEngine; public static class GeometryUtils { public static float MechanicsDistance(Vector3 a, Vector3 b) => Math.Abs(a.x - b.x); } }
namespace Kingmaker.UnitLogic.Commands.Base { public class UnitCommand { public enum CommandType { Standard, Move } public UnitEntityData Executor; } }
namespace Kingmaker.UnitLogic.Commands { public class UnitAttack : UnitCommand { public bool IsFullAttack; public static int EstimateFullAttacks(UnitEntityData unit) => unit.Estimate; } }
namespace Kingmaker.EntitySystem.Entities
{
    using UnityEngine;
    public class WeaponBlueprint { public bool IsRanged; }
    public class Weapon { public WeaponBlueprint Blueprint = new WeaponBlueprint(); }
    public class View { public float Corpulence; }
    public class Cooldowns { public float StandardAction, MoveAction; }
    public class CombatState { public Cooldowns Cooldown = new Cooldowns(); }
    public class Commands { public UnitCommand Standard; public UnitCommand GetCommand(UnitCommand.CommandType type) => type == UnitCommand.CommandType.Standard ? Standard : null; }
    public class UnitEntityData
    {
        public string UniqueId; public Vector3 Position; public View View = new View(); public Weapon Weapon = new Weapon(); public int Estimate = 3;
        public CombatState CombatState = new CombatState(); public Commands Commands = new Commands(); public bool Restricted;
        public Weapon GetFirstWeapon() => Weapon;
        public bool IsMoveActionRestricted() => Restricted;
        public bool UsedOneMoveAction() => CombatState.Cooldown.MoveAction > 0f || Restricted;
        public bool SpellCombat; public bool PreparedSpellCombat() => SpellCombat;
        public bool HasFullRoundAction() => CombatState.Cooldown.StandardAction <= 0f && !UsedOneMoveAction();
    }
}
namespace Kingmaker.TurnBasedMode { using UnityEngine; public class ActionsState { public Vector3 ApproachPoint; public float ApproachRadius; public bool MoveTaken, Overused; } }
namespace Kingmaker { public class Game { public static Game Instance = new Game(); public TurnBased.Controllers.CombatController TurnBasedCombatController = new TurnBased.Controllers.CombatController(); } }
namespace TurnBased.Controllers
{
    public class CombatController { public TurnController CurrentTurn; }
    public class TurnController
    {
        public const float MetersOfFiveFootStep = 2.286f;
        public enum AttackMode { SingleAttack, FullAttack }
        public UnitEntityData Unit; public ActionsState ActionsStates = new ActionsState();
        public AttackMode m_AttackMode; public bool m_SmartCursorChangedManually; public int m_CurrentSmartCursorIndex = -1;
        public UnitEntityData m_HighlightedUnit; public bool StepLimit;
        public bool EnabledFullAttack => m_AttackMode == AttackMode.FullAttack;
        public class SmartCursorVariant { public bool Enabled; public bool Step; public AttackMode Attack; }
        // By native's index: 0, 1, 5 need a spellstrike charge, 3, 4, 7 need none, and touch (2, 6) is never allowed here.
        public List<SmartCursorVariant> m_SmartCursorVariants = Enumerable.Range(0, 8)
            .Select(i => new SmartCursorVariant { Step = i < 5, Attack = i == 0 || i == 3 ? AttackMode.FullAttack : AttackMode.SingleAttack }).ToList();
        public bool SetAttackMode(AttackMode mode, bool force) { m_AttackMode = mode; return true; }
        public bool SetSmartCursorVariant(int index)
        {
            if (index == m_CurrentSmartCursorIndex) return false;
            m_CurrentSmartCursorIndex = index; m_AttackMode = m_SmartCursorVariants[index].Attack; StepLimit = m_SmartCursorVariants[index].Step;
            return true;
        }
    }
}
namespace KingmakerMountedCombat.Integration
{
    using UnityEngine;
    using KingmakerMountedCombat.Domain;
    internal sealed class Logger { public List<string> Lines = new List<string>(); public void Info(string line) => Lines.Add(line); }
    internal sealed class Activation { public UnitEntityData Principal, Partner; public TurnController Boundary; }
    internal sealed class Relationship { public UnitEntityData Rider, Mount; }
    // The production reader over the production movement state; the allocation lookup and the tick are stand-ins (TickDelegated calls Settle,
    // Advance and Begin in this order, checked by scripts/Test-MountedRiderFullAttack.ps1).
    internal sealed partial class MountedMovementStateAdapter
    {
        internal sealed class Allocation { internal MountedMovementState Movement = new MountedMovementState(); internal readonly MoveTravelRecord MoveTravel = new MoveTravelRecord(); }
        internal readonly Dictionary<UnitEntityData, Allocation> allocations = new Dictionary<UnitEntityData, Allocation>();
        internal bool Current = true; internal float Speed = 8f;
        private float PhysicalSpeedOf(UnitEntityData mount) => Speed;
        internal bool TryReadCurrentMountTravel(UnitEntityData mount, string grant, bool paired, out float seconds, out string identity)
        {
            Allocation allocation; seconds = 0f; identity = grant;
            if (!Current || !paired || grant == null || !allocations.TryGetValue(mount, out allocation)) return false;
            seconds = MountedRangedMovementPolicy.NormalTravelSeconds(allocation.Movement.TimeMoved, allocation.Movement.TimeForced, allocation.Movement.TimeStepped);
            return true;
        }
        internal void Tick(UnitEntityData mount, float metres, float seconds, bool step, bool forced)
        {
            var allocation = allocations[mount]; float debit;
            allocation.MoveTravel.Settle(mount.Position);
            seconds = allocation.Movement.Advance(seconds, Speed, TurnController.MetersOfFiveFootStep, 0f, false, false, step, false, forced, false, false, out debit);
            if (!forced && !step) allocation.MoveTravel.Begin(mount.Position, seconds, Speed);
            mount.Position.x += Math.Min(metres, seconds * Speed);
        }
    }

    internal sealed partial class MountedPairTurnParticipant
    {
        private static readonly FieldInfo NativeHighlightedUnit = ResolveField(typeof(TurnController), "m_HighlightedUnit", 0);
        private static readonly FieldInfo NativeSmartCursorManual = ResolveField(typeof(TurnController), "m_SmartCursorChangedManually", 0);
        private static readonly FieldInfo NativeAttackMode = ResolveField(typeof(TurnController), "m_AttackMode", 0);
        private static readonly MethodInfo NativeSetAttackMode = typeof(TurnController).GetMethod("SetAttackMode");
        private static FieldInfo ResolveField(Type type, string name, int token) => type.GetField(name);
        private static MethodInfo ResolveMethod(Type type, string name, int token, Type[] parameters) => type.GetMethod(name, parameters);
        private bool PairedLifecycleEnabled = true;
        private Activation activation; private Relationship relationship; private TurnController partnerContext;
        private MountedMovementStateAdapter movementState = new MountedMovementStateAdapter(); private Logger logger = new Logger();
        private bool horseSelected, hooks = true, mounted = true, strike;
        // The rider sits nearer the enemy than the horse's own position: native asks "must it approach?" from the rider, and measures the path from the horse.
        private float saddle;
        private TurnController SelectedNativeInputContext(TurnController turn) => horseSelected ? partnerContext : turn;
        private string CurrentPairedGrant(UnitEntityData rider, UnitEntityData mount) => mounted ? "pair:1" : null;

        private const float RiderRadius = 2.5096f, PairRadius = 2.9096f, Step = TurnController.MetersOfFiveFootStep;
        private UnitEntityData rider, horse, enemy; private TurnController turn;

        private void Prepare()
        {
            rider = new UnitEntityData { UniqueId = "rider" }; rider.View.Corpulence = 0.5f;
            horse = new UnitEntityData { UniqueId = "horse" }; horse.View.Corpulence = 0.9f;
            enemy = new UnitEntityData { UniqueId = "enemy" };
            NewTurn();
            activation = new Activation { Principal = rider, Partner = horse, Boundary = turn };
            relationship = new Relationship { Rider = rider, Mount = horse };
            partnerContext = new TurnController { Unit = horse };
        }
        private void NewTurn()
        {
            turn = new TurnController { Unit = rider }; Game.Instance.TurnBasedCombatController.CurrentTurn = turn;
            movementState.allocations[horse] = new MountedMovementStateAdapter.Allocation();
            if (activation != null) activation.Boundary = turn;
        }

        // UnitAttack.InitAttacks through UnitCombatState.IsFullAttackRestrictedBecauseOfMoveAction, with the production postfix.
        private bool PlansFull() => !(rider.UsedOneMoveAction() || !turn.EnabledFullAttack || hooks && RestrictsRiderFullAttack(rider));

        // SetHighlighted(null): the variant index is forgotten and the limit goes back to the ground's.
        private void Unhover() { turn.m_HighlightedUnit = null; turn.m_CurrentSmartCursorIndex = -1; turn.StepLimit = false; }

        private void Variants(float? path)
        {
            if (hooks) AdjustRiderCursorPath(turn, ref path);
            var full = (rider.HasFullRoundAction() || rider.PreparedSpellCombat()) && rider.Estimate > 1;
            var still = Math.Abs(path.Value) < 0.01f;
            var step = path.Value <= Step;
            var all = turn.m_SmartCursorVariants;
            all[3].Enabled = !strike && full && step; all[4].Enabled = !strike && step; all[7].Enabled = !strike && !still;
            all[0].Enabled = strike && full && step; all[1].Enabled = strike && step; all[5].Enabled = strike && !still;
            if (!turn.m_SmartCursorChangedManually) turn.SetSmartCursorVariant(all.FindIndex(v => v.Enabled));
            if (hooks) ResolveRiderManualMode(turn, path);
        }

        // One hover of the enemy at this distance from the horse. The horse's own limit is not the hovered enemy's step.
        private void Hover(float distance)
        {
            enemy.Position = new Vector3(horse.Position.x + distance); turn.m_HighlightedUnit = enemy;
            for (var pass = 0; pass < 5; pass++)
            {
                var states = turn.ActionsStates; states.MoveTaken = states.Overused = false;
                var full = PlansFull();
                var path = Math.Max(0f, distance - RiderRadius);
                // Native drops a full attack that needs an approach without the step limit, before it looks at the variants.
                if (full && distance - saddle > RiderRadius && !turn.StepLimit) { turn.m_AttackMode = TurnController.AttackMode.SingleAttack; full = PlansFull(); }
                rider.Commands.Standard = new UnitAttack { Executor = rider, IsFullAttack = full };
                states.ApproachPoint = enemy.Position; states.ApproachRadius = RiderRadius;
                var mode = turn.m_AttackMode;
                Variants(path);
                if (mode != turn.m_AttackMode) continue;
                states.MoveTaken = (hooks ? RiderPathUse(states, path) : path) > 0f;
                states.Overused = full && (states.MoveTaken || rider.UsedOneMoveAction());
                if (!turn.m_SmartCursorChangedManually && states.Overused && turn.m_AttackMode > 0) { turn.m_AttackMode--; continue; }
                break;
            }
            rider.Commands.Standard = null;
        }
        private void RightClick()
        {
            var all = turn.m_SmartCursorVariants;
            for (var i = 1; i <= 8; i++)
            {
                var next = (turn.m_CurrentSmartCursorIndex + i) % 8;
                if (!all[next].Enabled) continue;
                if (next == turn.m_CurrentSmartCursorIndex) return;
                turn.m_SmartCursorChangedManually = true; turn.SetSmartCursorVariant(next); return;
            }
        }
        private MountedPairTurnParticipant ChooseFull(float distance)
        {
            Hover(distance);
            while (!turn.EnabledFullAttack || !turn.m_SmartCursorChangedManually) { RightClick(); Hover(distance); }
            return this;
        }
        // The left click: the horse carries the rider into the pair's reach, then native plans the attack.
        private bool Strike(float distance)
        {
            var shown = turn.EnabledFullAttack && !turn.ActionsStates.Overused;
            Move(Math.Max(0f, distance - PairRadius));
            var full = PlansFull();
            Check(shown == full, "the cursor showed full=" + shown + " and the attack was full=" + full);
            return full;
        }
        private void Move(float metres, bool step = false, bool forced = false)
        { for (; metres > 0.0001f; metres -= 0.2f) movementState.Tick(horse, metres, 0.025f, step, forced); }
        private float Travelled() { float metres, last; return TryReadMountTravel(out metres, out last) ? metres : -1f; }

        private static int passed, failed;
        private static void Check(bool value, string label)
        { if (value) { passed++; Console.WriteLine("PASS " + label); } else { failed++; Console.WriteLine("FAIL " + label); } }
        private static MountedPairTurnParticipant Pair(Action<MountedPairTurnParticipant> setup = null)
        { var pair = new MountedPairTurnParticipant(); pair.Prepare(); setup?.Invoke(pair); return pair; }

        private static bool Near(float a, float b) => Math.Abs(a - b) < 0.001f;

        private static void Case(string label, float distance, bool expected, Action<MountedPairTurnParticipant> setup = null)
        {
            var pair = Pair(setup);
            pair.Hover(distance);
            Check(pair.Strike(distance) == expected, label + ": full=" + expected);
            // Hovering is pure and repeatable: the same answer again on a fresh hover.
            var again = Pair(setup); again.Hover(distance); again.Unhover(); again.Hover(20f); again.Hover(distance); again.Unhover(); again.Hover(distance);
            Check(again.turn.EnabledFullAttack == expected, label + ": the same after hovering elsewhere");
        }

        private static int Main()
        {
            // The report: before the change an enemy in the pair's reach, but not the rider's, got a single attack, and Full was two or
            // three right-clicks away.
            foreach (var distance in new[] { 2.7f, 4f })
            {
                var old = Pair(p => p.hooks = false); old.Hover(distance);
                Check(!old.turn.EnabledFullAttack && old.turn.m_CurrentSmartCursorIndex == 3, "without the change the model shows the reported single attack at " + distance);
            }
            var inReach = Pair(p => p.hooks = false); inReach.Hover(2f);
            Check(inReach.turn.EnabledFullAttack, "without the change an enemy in the rider's own reach was already a full attack");

            Case("A in the rider's own reach", 2f, true);
            Case("B in the pair's reach only", 2.7f, true);
            Case("C one step away", PairRadius + 1.25f, true);
            Case("C a whole step away", PairRadius + Step - 0.001f, true);
            Case("D just beyond a step", PairRadius + Step + 0.2f, false);
            Case("D far away", 12f, false);
            Case("one attack by right", 2f, false, p => p.rider.Estimate = 1);
            Case("the rider's Move is spent", 2f, false, p => p.rider.CombatState.Cooldown.MoveAction = 3f);
            Case("surprise round", 2f, false, p => p.rider.Restricted = true);
            Case("the horse moved 6 m first", 2f, false, p => p.Move(6f));
            Case("the horse took a five-foot step first", 2f, true, p => p.Move(Step, step: true));
            // The F3 record: the rider in its own reach, the horse just outside it. Single by default, and Full on the second right-click.
            var f3 = Pair(p => { p.hooks = false; p.saddle = 0.27f; }); f3.Hover(RiderRadius + 0.2f);
            var clicks = 0;
            Check(!f3.turn.EnabledFullAttack, "without the change the F3 geometry gives a single attack by default");
            while (!f3.turn.EnabledFullAttack && clicks++ < 8) { f3.RightClick(); f3.Unhover(); f3.Hover(RiderRadius + 0.2f); }
            Check(clicks == 2, "and the full attack after two right-clicks, as recorded: " + clicks);
            Case("the F3 geometry", RiderRadius + 0.2f, true, p => p.saddle = 0.27f);
            // One slow tick, 0.4 m, ending 0.35 m past the step.
            Case("the horse stopped a long tick past the step", 2f, true, p => { p.Move(Step - 0.05f); p.movementState.Tick(p.horse, 0.4f, 0.05f, false, false); });
            Case("the horse moved 1 m, 1 m remains", PairRadius + 1f, true, p => p.Move(1f));
            Case("the horse moved 1.5 m, 1.5 m remain", PairRadius + 1.5f, false, p => p.Move(1.5f));

            var manual = Pair(); manual.Hover(2.7f); manual.RightClick(); manual.Hover(2.7f);
            Check(manual.turn.m_SmartCursorChangedManually && !manual.turn.EnabledFullAttack, "a chosen single attack is shown in reach");
            manual.Unhover(); manual.Hover(2f);
            Check(!manual.Strike(2f), "and stays single on the next enemy");
            // Native alone loses a chosen full attack when the pointer leaves the enemy.
            foreach (var distance in new[] { 2f, 2.7f, PairRadius + 1f })
            {
                manual = Pair().ChooseFull(distance); manual.Unhover(); manual.Hover(distance);
                Check(manual.logger.Lines.Count <= 1 && (distance == 2f || manual.turn.StepLimit), "the choice returns once, with its step limit, at " + distance);
                Check(manual.Strike(distance), "a chosen full attack stands when the pointer leaves and comes back at " + distance);
                manual = Pair().ChooseFull(distance); manual.Hover(12f);
                Check(!manual.turn.EnabledFullAttack, "it is shown as single on a far enemy, from " + distance);
                manual.Hover(distance);
                Check(manual.turn.EnabledFullAttack && manual.logger.Lines.Count == 2, "and full again straight afterwards, logged once each way");
                manual.Unhover(); manual.Hover(12f); manual.Unhover(); manual.Hover(distance);
                Check(manual.Strike(distance), "and after the ground in between");
            }
            foreach (var charge in new[] { true, false })
            {
                manual = Pair(p => p.strike = !charge).ChooseFull(2.7f); manual.strike = charge; manual.Hover(2.7f); manual.Unhover(); manual.Hover(2.7f);
                Check(manual.Strike(2.7f), "a chosen full attack stands when a spellstrike charge is " + (charge ? "gained" : "lost"));
            }
            manual = Pair().ChooseFull(2.7f); manual.RightClick(); manual.Hover(2.7f); manual.Unhover(); manual.Hover(2.7f);
            Check(!manual.Strike(2.7f), "a later right-click to a single attack replaces the choice");
            manual = Pair().ChooseFull(PairRadius + 1f); manual.Hover(12f); Check(!manual.Strike(12f), "a chosen full attack on a far enemy is one attack");
            manual = Pair().ChooseFull(2f); manual.Unhover(); manual.Move(6f); manual.Hover(2f);
            Check(!manual.Strike(2f), "a full attack chosen before the horse rode 6 m is one attack");
            manual = Pair().ChooseFull(2f); manual.partnerContext.m_HighlightedUnit = manual.enemy; manual.ResolveRiderManualMode(manual.partnerContext, 1f); manual.Unhover(); manual.Hover(2.7f);
            Check(manual.Strike(2.7f), "the horse's own hover does not lose the choice");
            manual.NewTurn(); manual.Hover(2f); manual.RightClick(); manual.Hover(2f); manual.Unhover(); manual.Hover(2f);
            Check(!manual.Strike(2f), "a choice does not last into the next turn");

            // The rule itself, whatever the cursor says (an automatic order, a restored turn).
            var rule = Pair(); rule.turn.m_AttackMode = TurnController.AttackMode.FullAttack; rule.Move(6f);
            Check(!rule.PlansFull() && !rule.RestrictsRiderFullAttack(rule.horse), "a full attack chosen before the horse rode 6 m is planned as one; the horse is not restricted");
            rule.rider.Weapon.Blueprint.IsRanged = true;
            Check(rule.PlansFull(), "an archer keeps the full attack after the same ride");
            rule.rider.Weapon.Blueprint.IsRanged = false; rule.mounted = false;
            Check(rule.PlansFull(), "without a current mounted turn nothing is restricted");
            rule.mounted = true; rule.movementState.Current = false;
            Check(rule.PlansFull(), "another turn's travel does not count");
            rule.movementState.Current = true; rule.PairedLifecycleEnabled = false;
            Check(rule.PlansFull(), "with paired turns off nothing is restricted");
            rule.PairedLifecycleEnabled = true; rule.activation.Principal = rule.horse;
            Check(rule.PlansFull(), "only the pair's principal is asked");
            rule.activation.Principal = rule.rider; Check(!rule.PlansFull(), "and the rule is back with the rider");
            // The attack after a Spell Combat spell: native plans it full whatever the movement, so its cursor says the same.
            rule = Pair(p => { p.Move(6f); p.rider.SpellCombat = true; }); rule.Hover(2.7f);
            Check(rule.turn.EnabledFullAttack, "Spell Combat keeps its full attack after a ride");
            rule = Pair(p => p.Move(6f)); rule.rider.Weapon = null; rule.turn.m_AttackMode = TurnController.AttackMode.FullAttack;
            Check(!rule.PlansFull(), "an unarmed rider follows the melee rule");

            // Only the hovering melee rider's own preview changes.
            var others = Pair(p => p.rider.Weapon.Blueprint.IsRanged = true); others.Hover(2.7f);
            Check(!others.turn.EnabledFullAttack, "a ranged rider's preview is untouched");
            float? path = 5f; others = Pair(p => p.horseSelected = true); others.turn.m_HighlightedUnit = others.enemy; others.rider.Commands.Standard = new UnitAttack();
            others.AdjustRiderCursorPath(others.turn, ref path);
            Check(path == 5f && others.RiderPathUse(others.turn.ActionsStates, 5f) == 5f, "with the horse selected native reads its own path");
            others = Pair(); others.turn.m_HighlightedUnit = others.enemy; others.rider.Commands.Standard = new UnitCommand();
            others.AdjustRiderCursorPath(others.turn, ref path);
            Check(path == 5f && others.RiderPathUse(others.turn.ActionsStates, 5f) == 5f, "an ability preview is untouched");
            others.rider.Commands.Standard = new UnitAttack(); others.turn.m_HighlightedUnit = null;
            Check(others.RiderPathUse(others.turn.ActionsStates, 5f) == 5f && others.RiderPathUse(new ActionsState(), 5f) == 5f, "a ground preview and another unit's are untouched");

            // The production travel reader.
            var travel = Pair(); travel.Move(1.1f);
            Check(Near(travel.Travelled(), 1.1f), "the last tick counts its movement, not its time, before it is settled: " + travel.Travelled());
            travel.Move(0.05f); travel.Move(0.05f);
            Check(Near(travel.Travelled(), 1.2f), "and after: " + travel.Travelled());
            travel = Pair(); travel.Move(1f, step: true); Check(Near(travel.Travelled(), 1f), "a step counts: " + travel.Travelled());
            travel = Pair(); travel.Move(12f, forced: true); Check(Near(travel.Travelled(), 0f), "a charge does not count: " + travel.Travelled());
            travel = Pair(); travel.Move(0.1f); travel.horse.Position.x += 50f;
            Check(Near(travel.Travelled(), 0.2f), "being moved by something else counts no more than the tick allowed: " + travel.Travelled());
            travel = Pair(); travel.movementState.allocations[travel.horse].Movement.TimeMoved = 0.5f;
            Check(Near(travel.Travelled(), 4f), "a restored turn counts its time at the horse's speed: " + travel.Travelled());
            travel = Pair(); travel.movementState.Speed = float.NaN;
            Check(!travel.RestrictsRiderFullAttack(travel.rider), "an unreadable speed does not restrict a horse that has not moved");
            travel = Pair(); for (var i = 0; i < 400; i++) travel.movementState.Tick(travel.horse, 0.005f, 0.0125f, false, false);
            Check(Near(travel.Travelled(), 2f), "many small ticks add up without drift: " + travel.Travelled());

            var plan = Pair(p => p.Move(6f)); plan.turn.m_AttackMode = TurnController.AttackMode.FullAttack;
            var line = plan.DescribeRiderAttackPlan(new UnitAttack { Executor = plan.rider });
            Console.WriteLine("LINE " + line);
            Check(line.Contains("mode=FullAttack") && line.Contains("horseTravel=6.00; travelLimit=2.29; restrictedByHorseTravel=True") && line.Contains("estimate=3") &&
                plan.DescribeRiderAttackPlan(new UnitAttack { Executor = plan.horse }) == null, "the plan line names the rule");
            Console.WriteLine("Rider full-attack cursor PASS=" + passed + " FAIL=" + failed + "; a model of native's hover loop, no game method executed");
            return failed == 0 ? 0 : 1;
        }
    }
}
