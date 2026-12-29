using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.TurnBasedMode;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Visual.FogOfWar;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // What one Mount order does between its click and its end: who stands where, how large both are for the rules and in the picture, the distance the order
    // stores, the distance its delivery asks for, the facts that change a size, what the game charges, and who ended the order. Every row of the order is
    // bound to the one command the click installed and to that command's own ability process. It lives for one traced mount step of a native plan, only reads,
    // and takes its hooks back in Dispose, after a failure as well. Nothing in ordinary play makes one.
    internal sealed class MountApproachTrace : IDisposable, IUnitCommandStartHandler, IUnitCommandActHandler, IUnitCommandEndHandler
    {
        private const string HarmonyId = "KingmakerMountedCombat.Diagnostics.MountApproach";
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        private const int Limit = 400, Every = 5;
        private static MountApproachTrace active;
        private readonly NativeMountedControlService controls;
        private readonly UnitEntityData rider, mount;
        private readonly string[] facts;
        private readonly Func<bool> mounted;
        private readonly HarmonyInstance harmony;
        private readonly IDisposable subscription;
        private string last;
        private int skipped;
        private bool disposed, own;
        internal readonly JArray Rows = new JArray();
        internal int Dropped { get; private set; }
        internal int Orders { get; private set; }
        internal UnitUseAbility Order { get; private set; }
        // Who the order was admitted for, as the mod registered it at the click: kept whatever becomes of the order.
        internal JObject Admitted { get; private set; }
        internal NativeMountedControlService.DispatchRefusal Refusal { get; private set; }
        internal bool Settled => Order != null && Over(Order.IsFinished, Order.ExecutionProcess != null, Order.ExecutionProcess?.IsEnded == true);
        // A finished command is never run again, so one without an ability process gets none. With one, the delivery may still come: UnitUseAbility leaves its slot first.
        internal static bool Over(bool finished, bool process, bool ended) => finished && (!process || ended);

        internal MountApproachTrace(NativeMountedControlService controls, UnitEntityData rider, UnitEntityData mount, IEnumerable<string> facts, Func<bool> mounted)
        {
            if (active != null) throw new InvalidOperationException("Another mount order is being traced");
            this.controls = controls; this.rider = rider; this.mount = mount; this.mounted = mounted;
            this.facts = facts.Distinct().ToArray();
            harmony = HarmonyInstance.Create(HarmonyId);
            active = this;
            try
            {
                Patch(typeof(NativeMountedControlService).GetMethod("PrepareNativeMountApproach", Flags), null, "InitAfter");
                Patch(typeof(NativeMountedControlService).GetMethod("ResolveDeliveringShell", Flags), "DeliverBefore", null);
                Patch(typeof(MountedPlayerActionController).GetMethods(Flags).Single(m => m.Name == "TryExecuteNativeMount" && m.GetParameters().Length == 3), "AdmitBefore", "AcceptAfter");
                Patch(typeof(NativeMountedControlService).GetMethod("RejectDispatch", Flags), null, "RejectAfter");
                subscription = EventBus.Subscribe(this);
            }
            catch { Dispose(); throw; }
        }

        private void Patch(MethodInfo method, string before, string after)
        {
            if (method == null) throw new MissingMethodException("The mount order's boundary is missing");
            harmony.Patch(method,
                before == null ? null : new HarmonyMethod(typeof(MountApproachTrace).GetMethod(before, Flags)) { prioritiy = Priority.First },
                after == null ? null : new HarmonyMethod(typeof(MountApproachTrace).GetMethod(after, Flags)) { prioritiy = Priority.Last });
        }

        private static void InitAfter(UnitUseAbility command)
        {
            var trace = active;
            // The pointer's own forecast in turn-based combat makes orders that nobody gives.
            if (trace == null || command?.Executor != trace.rider || !ReferenceEquals(command.Spell?.Blueprint, trace.controls.MountAbility) ||
                Kingmaker.Controllers.Clicks.PointerController.SimulatingClick) return;
            trace.Orders++;
            if (trace.Order == null) { trace.Order = command; trace.Admitted = Describe(trace.controls.CaptureRelationshipCommandIdentity(command)); }
            trace.Row("init", command);
        }

        private static JObject Describe(RelationshipCommandIdentity value) => value == null ? null : new JObject { ["order"] = CavalierPlanTrace.Id(value.Command), ["control"] = value.Control,
            ["caster"] = value.Caster, ["target"] = value.Target, ["generation"] = value.Generation, ["type"] = value.Action, ["ability"] = value.Ability };

        // One delivery, in the mod's own order: whose process it is, the mounting it asks for, and its answer. A delivery belongs to the order only by the order's own
        // process: the same caster and companion prove nothing. A refusal may come before the mounting is asked for, so it is read where every refusal is written down.
        private static void DeliverBefore(NativeMountedControlKind kind, UnitEntityData caster, UnitEntityData target, AbilityExecutionContext context)
        {
            var trace = active;
            if (trace == null || kind != NativeMountedControlKind.MountCompanion) return;
            trace.own = context != null && ReferenceEquals(context, trace.Order?.ExecutionProcess?.Context) && trace.controls.HasExactRelationshipProcessBinding(trace.Order);
            trace.Deliver("deliver", caster, target);
        }
        private static void AdmitBefore(UnitEntityData caster, UnitEntityData target, string controlIdentity)
        {
            var row = active?.Deliver("admit", caster, target);
            if (row != null) row["control"] = controlIdentity;
        }
        private static void AcceptAfter(UnitEntityData caster, UnitEntityData target, bool __result)
        {
            var row = __result ? active?.Deliver("delivered", caster, target) : null;
            if (row != null) row["accepted"] = true;
        }
        private static void RejectAfter(NativeMountedControlKind kind, UnitEntityData caster, UnitEntityData target)
        {
            var trace = active;
            if (trace == null || kind != NativeMountedControlKind.MountCompanion) return;
            var row = trace.Deliver("delivered", caster, target);
            row["accepted"] = false;
            if (trace.own) trace.Refusal = trace.controls.LastDispatchRefusal;
            row["refusal"] = Describe(trace.controls.LastDispatchRefusal);
        }
        private JObject Deliver(string at, UnitEntityData caster, UnitEntityData target)
        {
            var row = Row(at, own ? Order : null);
            row["own"] = own; row["caster"] = caster?.UniqueId; row["target"] = target?.UniqueId;
            return row;
        }
        internal static JObject Describe(NativeMountedControlService.DispatchRefusal refusal) => refusal == null ? null :
            new JObject { ["kind"] = refusal.Kind.ToString(), ["caster"] = refusal.CasterId, ["target"] = refusal.TargetId, ["reason"] = refusal.Reason };

        public void HandleUnitCommandDidStart(UnitCommand command) => Command("start", command);
        public void HandleUnitCommandDidAct(UnitCommand command) => Command("act", command);
        public void HandleUnitCommandDidEnd(UnitCommand command) => Command("end", command);
        private void Command(string at, UnitCommand command)
        {
            if (Order == null || !ReferenceEquals(command, Order)) return;
            var row = Row(at, command);
            // Who ended it: the methods between the command's end and the game's own tick, nearest first.
            if (at == "end") row["by"] = new JArray(new System.Diagnostics.StackTrace().GetFrames().Select(frame => frame.GetMethod()).Where(method => method != null)
                .Select(method => method.DeclaringType?.Name + "." + method.Name).Where(name => !name.StartsWith("EventBus") && !name.StartsWith(nameof(MountApproachTrace))).Take(12));
        }

        // One order from its click to its end. A wait that gives up throws, and the runner disposes this walk: close writes down what there is, then the hooks go.
        // The recorder is made here and not by the step: the runner may end the plan before it first resumes a walk, and what a walk not yet begun was given nobody takes back.
        internal static IEnumerator Watch(Func<IDisposable> trace, Action click, Func<bool> admitted, Action begun, Func<bool> over, Func<bool> tail, Action settled, Action close, Func<Func<bool>, double, string, IEnumerator> wait)
        {
            using (trace())
            {
                try
                {
                    click();
                    yield return wait(admitted, 5, "the mount order");
                    begun();
                    yield return wait(over, 40, "the end of the mount order");
                    yield return wait(tail, 20, "the frames after the mount order");
                    settled();
                }
                finally { close(); }
            }
        }

        // Every change of what decides, and in between every fifth frame.
        internal void Frame()
        {
            var row = Sample("frame", Order);
            var key = Key(row);
            if (key == last && ++skipped < Every) return;
            Keep(row, key);
        }

        internal JObject Row(string at, UnitCommand command)
        {
            var row = Sample(at, command);
            Keep(row, Key(row), true);
            return row;
        }

        private static string Key(JObject row) => string.Join("|", new[] { "radius", "agentRadius", "legal", "adjacent", "close", "sight", "moving", "started", "acted", "finished", "mounted", "paused", "turn", "slot", "can", "process", "combat" }
            .Select(name => row[name]?.ToString(Newtonsoft.Json.Formatting.None)).Concat(new[] { "rider", "mount" }.Select(name => row[name]["size"] + ":" + string.Join(",", row[name]["facts"].Select(fact => (string)fact[0])))));

        // The boundaries are always kept; a flood of ordinary frames is cut and counted.
        private void Keep(JObject row, string key, bool boundary = false)
        {
            if (Rows.Count >= Limit && !boundary) { Dropped++; return; }
            last = key; skipped = 0;
            Rows.Add(row);
        }

        private JObject Sample(string at, UnitCommand command)
        {
            var row = new JObject { ["at"] = at, ["f"] = Time.frameCount, ["s"] = Math.Round(Game.Instance.TimeController.GameTime.TotalSeconds, 4), ["paused"] = Game.Instance.IsPaused };
            row["rider"] = Unit(rider);
            row["mount"] = Unit(mount);
            var apart = rider.DistanceTo(mount);
            var bodies = rider.View.Corpulence + mount.View.Corpulence;
            row["apart"] = Number(apart);
            row["legal"] = Number(bodies + CombatMountDismountPolicy.NativeAdjacentReachMeters);
            row["adjacent"] = CombatMountDismountPolicy.IsAdjacent(apart, rider.View.Corpulence, mount.View.Corpulence);
            // Asked by point: the question by unit would leave its answer in the game's own sight cache.
            row["sight"] = rider.HasLOS(mount.Position + LineOfSightGeometry.EyeShift);
            row["moving"] = rider.View.AgentASP.IsReallyMoving;
            row["agentRadius"] = Number(rider.View.AgentASP.ApproachRadius);
            var path = rider.View.AgentASP.Path?.vectorPath;
            if (path != null && path.Count != 0) row["pathEnd"] = Number(Flat(path[path.Count - 1], mount.Position));
            row["mounted"] = mounted();
            row["combat"] = new JArray(rider.IsInCombat, mount.IsInCombat);
            var slot = rider.Commands.GetCommand(UnitCommand.CommandType.Move);
            row["slot"] = slot == null ? null : (int?)CavalierPlanTrace.Id(slot);
            // The question the game itself asks in every frame of a begun order, and the control's own words when the answer is no.
            var can = command is UnitUseAbility ability ? ability.Spell.CanTarget(ability.Target) : controls.CanTarget(NativeMountedControlKind.MountCompanion, rider, mount);
            row["can"] = can;
            if (!can) row["why"] = controls.Evaluate(NativeMountedControlKind.MountCompanion, rider).Reason;
            if (CombatController.IsInTurnBasedCombat())
            {
                var turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
                // In the surprise round the game grants one action, so a walk alone already ends a Mount order.
                row["turn"] = turn == null ? null : new JArray(turn.Unit?.UniqueId, turn.Status.ToString(), rider.IsSurprising());
                row["moved"] = turn == null ? null : Number(turn.TimeMoved);
            }
            if (command == null) return row;
            row["order"] = CavalierPlanTrace.Id(command);
            row["radius"] = Number(command.ApproachRadius);
            row["started"] = command.IsStarted;
            row["acted"] = command.IsActed;
            row["finished"] = command.IsFinished;
            row["result"] = command.Result.ToString();
            var process = (command as UnitUseAbility)?.ExecutionProcess;
            row["process"] = process == null ? null : new JArray(CavalierPlanTrace.Id(process), process.IsEnded);
            // The game's own question is only sensible while the order still approaches.
            if (!command.IsFinished) row["close"] = command.IsUnitEnoughClose;
            return row;
        }

        private JObject Unit(UnitEntityData unit)
        {
            var c = unit.CombatState.Cooldown;
            var held = new JArray();
            foreach (var guid in facts)
            {
                var buff = unit.Descriptor.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(value => value.Blueprint.AssetGuid == guid);
                if (buff != null) held.Add(new JArray(guid, buff.IsPermanent ? null : (double?)Math.Round(buff.TimeLeft.TotalSeconds, 4), buff.IsPermanent ? null : (double?)Math.Round(buff.EndTime.TotalSeconds, 4)));
            }
            return new JObject { ["size"] = unit.Descriptor.State.Size.ToString(), ["body"] = Number(unit.View.Corpulence), ["drawn"] = Number(unit.View.transform.lossyScale.y),
                ["where"] = new JArray(Number(unit.Position.x), Number(unit.Position.y), Number(unit.Position.z)), ["model"] = new JArray(Number(unit.View.transform.position.x), Number(unit.View.transform.position.y), Number(unit.View.transform.position.z)), ["facts"] = held,
                ["actions"] = new JArray(Number(c.StandardAction), Number(c.MoveAction), Number(c.SwiftAction)) };
        }

        private static float Flat(Vector3 from, Vector3 to) { from.y = to.y = 0f; return Vector3.Distance(from, to); }
        private static double? Number(float value) => float.IsNaN(value) || float.IsInfinity(value) ? (double?)null : Math.Round(value, 4);

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (ReferenceEquals(active, this)) active = null;
            try { subscription?.Dispose(); }
            finally { harmony.UnpatchAll(HarmonyId); }
        }
    }
}
