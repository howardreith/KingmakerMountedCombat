using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.TurnBasedMode;
using Kingmaker.UnitLogic;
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
    // stores, the distance its delivery asks for, and the facts that change a size. It lives for one traced mount step of a native plan, only reads, and
    // takes its hooks back in Dispose, after a failure as well. Nothing in ordinary play makes one.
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
        private bool disposed;
        internal readonly JArray Rows = new JArray();
        internal int Dropped { get; private set; }
        internal int Orders { get; private set; }
        internal UnitUseAbility Order { get; private set; }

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
                Patch(typeof(MountedPlayerActionController).GetMethods(Flags).Single(m => m.Name == "TryExecuteNativeMount" && m.GetParameters().Length == 3), "DeliverBefore", "DeliverAfter");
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
            if (trace.Order == null) trace.Order = command;
            trace.Row("init", command);
        }

        private static void DeliverBefore(UnitEntityData caster, UnitEntityData target) => active?.Deliver("deliver", caster, target, null);
        private static void DeliverAfter(UnitEntityData caster, UnitEntityData target, bool __result) => active?.Deliver("delivered", caster, target, __result);

        private void Deliver(string at, UnitEntityData caster, UnitEntityData target, bool? accepted)
        {
            var row = Row(at, Order);
            row["caster"] = caster?.UniqueId; row["target"] = target?.UniqueId;
            if (accepted != null) row["accepted"] = accepted;
        }

        public void HandleUnitCommandDidStart(UnitCommand command) => Command("start", command);
        public void HandleUnitCommandDidAct(UnitCommand command) => Command("act", command);
        public void HandleUnitCommandDidEnd(UnitCommand command) => Command("end", command);
        private void Command(string at, UnitCommand command) { if (Order != null && ReferenceEquals(command, Order)) Row(at, command); }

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

        private static string Key(JObject row) => string.Join("|", new[] { "radius", "agentRadius", "legal", "adjacent", "close", "sight", "moving", "started", "acted", "finished", "mounted", "paused", "turn" }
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
            if (CombatController.IsInTurnBasedCombat())
            {
                var turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
                row["turn"] = turn == null ? null : new JArray(turn.Unit?.UniqueId, turn.Status.ToString());
                row["moved"] = turn == null ? null : Number(turn.TimeMoved);
            }
            if (command == null) return row;
            row["order"] = CavalierPlanTrace.Id(command);
            row["radius"] = Number(command.ApproachRadius);
            row["started"] = command.IsStarted;
            row["acted"] = command.IsActed;
            row["finished"] = command.IsFinished;
            row["result"] = command.Result.ToString();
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
                ["where"] = new JArray(Number(unit.Position.x), Number(unit.Position.y), Number(unit.Position.z)), ["facts"] = held,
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
