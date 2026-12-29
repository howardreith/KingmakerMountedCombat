// The two production files NativeMountedControlService.MountApproach.cs and NativeMountedApproachInterruption.cs are compiled beside this file, unchanged. Everything
// here stands for the game (2.1.7b), on one line towards a standing companion, branch by branch: UnitMovementAgent.PathTo (with the renewal of a path after a change of
// the navigation tiles), OnPathComplete, CompleteMovement, InterruptMovement and Stop; UnitMoveController.Tick, which writes the unit's position after its model has walked; UnitCommand.TickApproaching; UnitActionController.TickCommandTurnBased with its forced end and its emptied queue. Component evidence, never play.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

// The game's paths are pooled: one object may come back as another path, with another number.
namespace Pathfinding { public class Path { private static ushort last; public float End; public int Wait; public ushort pathID { get; private set; } = ++last; public void Reissue() { pathID = ++last; } } }
namespace UnityEngine { public struct Vector3 { public float x; } public class Transform { public Vector3 position; } }
namespace Kingmaker.Utility { public static class GeometryUtils { public static float MechanicsDistance(UnityEngine.Vector3 a, UnityEngine.Vector3 b) => Math.Abs(a.x - b.x); } }
namespace TurnBased.Controllers { public static class CombatController { public static bool Turns; public static bool IsInTurnBasedCombat() => Turns; } }
namespace Kingmaker.Controllers.Clicks { public static class PointerController { public static bool SimulatingClick; } }
namespace Kingmaker.UnitLogic.Buffs
{
    public class BuffOwner { public Kingmaker.EntitySystem.Entities.UnitEntityData Unit; }
    public class Buff { public BuffOwner Owner; }
}
namespace Kingmaker.PubSubSystem { public interface IUnitBuffHandler { void HandleBuffDidAdded(Kingmaker.UnitLogic.Buffs.Buff buff); void HandleBuffDidRemoved(Kingmaker.UnitLogic.Buffs.Buff buff); } }
namespace Kingmaker.UnitLogic.Commands.Base
{
    using Kingmaker.EntitySystem.Entities;
    public class TargetWrapper { public UnitEntityData Unit; }
    public class UnitCommand
    {
        public enum CommandType { Free, Standard, Swift, Move }
        public UnitEntityData Executor; public TargetWrapper Target; public CommandType Type = CommandType.Move; public object ExecutionProcess;
        public bool IsStarted, IsActed, IsFinished, MaxedApproach, Running; public string Result = "None"; public float ForcedPath = -1f, StartedAt = -1f;
        public float ApproachRadius { get; private set; }
        public void Init(float radius) { ApproachRadius = radius; }
        public bool Near => Executor.Away <= ApproachRadius;
        public void Interrupt() { IsFinished = true; Result = "Interrupt"; }
        public void Tick()
        {
            var agent = Executor.View.AgentASP;
            if (TurnBased.Controllers.CombatController.Turns && !Near && MaxedApproach && !agent.WantsToMove) { IsFinished = true; Result = "Forced"; Executor.Commands.Queue.Clear(); return; }
            if (!Near)
            {
                if (MaxedApproach) return;
                if (TurnBased.Controllers.CombatController.Turns) { agent.Follow(ForcedPath, ApproachRadius); MaxedApproach = true; } else agent.PathTo(ApproachRadius);
                return;
            }
            agent.Stop(); IsStarted = IsActed = IsFinished = true; Result = "Success"; StartedAt = Executor.Away;
        }
    }
}
namespace Kingmaker.UnitLogic.Commands { public class UnitUseAbility : Base.UnitCommand { } public class UnitAttack : Base.UnitCommand { } }
namespace Kingmaker.EntitySystem.Entities
{
    using Kingmaker.UnitLogic.Commands.Base;
    public class Reference { public UnitEntityData Value; }
    public class Descriptor { public Reference Master = new Reference(); }
    public class UnitCommands
    {
        public UnitCommand Slot; public List<UnitCommand> Queue = new List<UnitCommand>();
        public UnitCommand GetCommand(UnitCommand.CommandType type) => Slot != null && Slot.Type == type ? Slot : null;
        public void Tick() { if (Slot != null && !Slot.IsFinished) Slot.Tick(); if (Slot != null && Slot.IsFinished) { Slot = Queue.FirstOrDefault(); if (Slot != null) Queue.RemoveAt(0); } }
    }
    public class UnitEntityData { public Kingmaker.View.UnitEntityView View; public UnitCommands Commands = new UnitCommands(); public Descriptor Descriptor = new Descriptor(); public bool IsInCombat; private float away;
        // The recorded position; whoever is put somewhere has his model there too.
        public float Away { get => away; set { away = value; View.AgentASP.transform.position.x = value; } } public void Publish() => away = View.AgentASP.transform.position.x; public float DistanceTo(UnitEntityData other) => Away; }
}
namespace Kingmaker.View
{
    using Kingmaker.EntitySystem.Entities;
    public class UnitEntityView
    {
        public UnitEntityData EntityData; public UnitMovementAgent AgentASP; public float Corpulence; public KingmakerMountedCombat.Integration.NativeMountedControlService Mod;
        public bool IsMoving() => AgentASP.WantsToMove;
        public int Interruptions, Crossings; public Action Interrupted; public void OnMovementInterrupted() { Interruptions++; if (EntityData.Away > 4.2736f) Crossings++; Interrupted?.Invoke(); var state = Mod.CaptureNativeMountApproachInterruption(this); Mod.CompleteNativeMountApproachInterruption(this, state); }
    }
    public class UnitMovementAgent
    {
        public UnitEntityView View; public readonly UnityEngine.Transform transform = new UnityEngine.Transform(); private float At { get => transform.position.x; set => transform.position.x = value; } public float Step = .103f; public Pathfinding.Path Path; private Pathfinding.Path m_RequestedPath; private float m_StuckTimeStop; public Pathfinding.Path Requested { get => m_RequestedPath; set => m_RequestedPath = value; } public bool RepathNeeded; private UnityEngine.Vector3? m_Destination; public float? Destination { get => m_Destination?.x; set => m_Destination = value.HasValue ? new UnityEngine.Vector3 { x = value.Value } : (UnityEngine.Vector3?)null; } public int Latency, Requests, Frame = 1, PathFrame, TileFrame; public float Blocked = -1f, Lead = .2f, StuckAt = -1f; public Pathfinding.Path Pooled;
        public float ApproachRadius { get; private set; }
        public bool WantsToMove => Path != null || Requested != null;
        public void PathTo(float radius)
        {
            var same = Destination.HasValue;
            if (Requested != null && same) return;
            if (same && PathFrame > TileFrame && !RepathNeeded) return;
            ApproachRadius = radius; Destination = 0f; RepathNeeded = false; PathFrame = Frame; Requests++;
            var end = radius > 3.9f ? radius - Lead : 0f;
            var next = Pooled ?? new Pathfinding.Path(); if (Pooled != null) next.Reissue(); Pooled = null; next.End = Math.Max(end, Blocked); next.Wait = Latency; Requested = next;
        }
        public void Follow(float end, float radius) { ApproachRadius = radius; Destination = 0f; Requests++; Path = new Pathfinding.Path { End = end }; }
        public void Stop() { Path = null; Requested = null; Destination = null; m_StuckTimeStop = 0f; }
        public void Tick() { TickMovement(); View.EntityData.Publish(); }
        private void TickMovement()
        {
            Frame++;
            if (Requested != null && Requested.Wait-- <= 0) { Path = Requested; Requested = null; }
            if (Path == null) return;
            // Something holds the walker on his way: after seven seconds the game interrupts him wherever he stands.
            if (At <= StuckAt) { m_StuckTimeStop += 1f; if (m_StuckTimeStop > 7f) { View.OnMovementInterrupted(); Stop(); } return; }
            At = Math.Max(Path.End, At - Step);
            if (At - Path.End >= .05f) return;
            // In a turn the game sets the walker onto the last point itself.
            if (TurnBased.Controllers.CombatController.Turns) At = Path.End;
            if (At > ApproachRadius) View.OnMovementInterrupted();
            Stop();
        }
    }
}
namespace KingmakerMountedCombat.Integration
{
    using Kingmaker.EntitySystem.Entities;
    using Kingmaker.UnitLogic.Buffs;
    using Kingmaker.UnitLogic.Commands;
    using Kingmaker.UnitLogic.Commands.Base;
    using Kingmaker.View;
    using KingmakerMountedCombat.Domain;
    using TurnBased.Controllers;

    public sealed partial class NativeMountedControlService
    {
        internal enum NativeMountedControlKind { MountCompanion, Dismount }
        internal enum NativeShellStage { ApproachClamped, ApproachInterrupted }
        internal sealed class NativeRelationshipShell { public NativeMountedControlKind Kind; public bool ProcessBound, Consumed, Retired; public string ControlIdentity = "c"; public Dictionary<ushort, float> FormerWays; }
        private static readonly MethodInfo MountApproachRadiusSetter = typeof(UnitCommand).GetProperty("ApproachRadius").GetSetMethod(true);
        private static readonly FieldInfo RequestedPathField = typeof(UnitMovementAgent).GetField("m_RequestedPath", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo StuckTimeField = typeof(UnitMovementAgent).GetField("m_StuckTimeStop", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo WalkDestinationField = typeof(UnitMovementAgent).GetField("m_Destination", BindingFlags.Instance | BindingFlags.NonPublic);
        private readonly Dictionary<UnitUseAbility, NativeRelationshipShell> relationshipShells = new Dictionary<UnitUseAbility, NativeRelationshipShell>();
        private bool disposed = false, enabled = true, registered = true, serializationSuspended = false;
        internal int Shortened;
        private void RetireShell(NativeRelationshipShell shell, string why) { shell.Retired = true; }
        private void RecordShellLifecycle(NativeShellStage stage, string id, string reason, string detail) { if (stage == NativeShellStage.ApproachClamped) Shortened++; }
        internal void Register(UnitUseAbility order, NativeMountedControlKind kind) => relationshipShells.Add(order, new NativeRelationshipShell { Kind = kind });
    }

    public static class RouteCases
    {
        private sealed class Walk
        {
            internal UnitEntityData Rider, Mount; internal UnitUseAbility Order; internal UnitAttack Other; internal NativeMountedControlService Mod; internal int Frames;
            internal bool Mounted => Order.Result == "Success" && CombatMountDismountPolicy.IsAdjacent(Order.StartedAt, Rider.View.Corpulence, Mount.View.Corpulence);
            internal UnitMovementAgent Agent => Rider.View.AgentASP;
            internal string Said => "order " + Order.Result + " at " + Order.StartedAt + ", other order " + Other.Result + ", away " + Rider.Away + ", paths " + Agent.Requests;
        }
        private const float Large = .7576f, Medium = .5f, Horse = 1.3636f, Mammoth = 2.066f;
        private static int passed; private static readonly List<string> failed = new List<string>();
        private static void Check(string name, Action body) { try { body(); passed++; Console.WriteLine("PASS " + name); } catch (Exception e) { failed.Add(name); Console.WriteLine("FAIL " + name + ": " + e.Message); } }
        private static void True(bool value, string why) { if (!value) throw new Exception(why); }

        private static UnitEntityData Unit(float body, NativeMountedControlService mod)
        {
            var unit = new UnitEntityData(); unit.View = new UnitEntityView { EntityData = unit, Corpulence = body, Mod = mod }; unit.View.AgentASP = new UnitMovementAgent { View = unit.View }; return unit;
        }
        private static Walk Begin(float rider, float mount, bool turns, int latency = 0, bool queued = false)
        {
            CombatController.Turns = turns;
            var w = new Walk { Mod = new NativeMountedControlService() };
            w.Rider = Unit(rider, w.Mod); w.Mount = Unit(mount, w.Mod); w.Mount.Descriptor.Master.Value = w.Rider; w.Rider.Away = 10f; w.Rider.IsInCombat = turns; w.Agent.Latency = latency;
            float radius; CombatMountDismountPolicy.TryGetMountApproachRadius(float.PositiveInfinity, rider, mount, out radius);
            // The player's preview ends a turn's path where the order's distance is reached.
            w.Order = new UnitUseAbility { Executor = w.Rider, Target = new TargetWrapper { Unit = w.Mount }, ForcedPath = radius - .0001f }; w.Order.Init(radius);
            w.Mod.Register(w.Order, NativeMountedControlService.NativeMountedControlKind.MountCompanion);
            w.Other = new UnitAttack { Executor = w.Rider, Target = new TargetWrapper { Unit = w.Mount }, ForcedPath = 1f }; w.Other.Init(50f);
            if (queued) { w.Rider.Commands.Slot = w.Other; w.Other.Init(6f); w.Rider.Commands.Queue.Add(w.Order); } else { w.Rider.Commands.Slot = w.Order; w.Rider.Commands.Queue.Add(w.Other); }
            return w;
        }
        private static void Resize(Walk w, UnitEntityData unit, float body, bool removed = true)
        {
            unit.View.Corpulence = body; var buff = new Buff { Owner = new BuffOwner { Unit = unit } };
            if (removed) w.Mod.HandleBuffDidRemoved(buff); else w.Mod.HandleBuffDidAdded(buff);
        }
        private static Walk Run(Walk w, int change = -1, Action<Walk> then = null, int tiles = -1, int off = -1)
        {
            for (; w.Frames < 400 && !(w.Order.IsFinished && w.Rider.Commands.Slot == null); w.Frames++) { if (w.Frames == change) then(w); if (w.Frames == tiles) w.Agent.TileFrame = w.Agent.Frame; if (w.Frames == off) { w.Order.Interrupt(); w.Agent.Stop(); } w.Rider.Commands.Tick(); w.Agent.Tick(); }
            return w;
        }
        // Every frame the change may fall into, and every wait for the next path.
        private static void EveryMoment(float mount, Action<Walk> change, Action<Walk, string> verdict, int wait = 4)
        {
            for (var latency = 0; latency <= wait; latency++) for (var frame = 0; frame <= 75; frame++)
            {
                var w = Run(Begin(Large, mount, false, latency), frame, walk => { if (!walk.Order.IsFinished) change(walk); });
                verdict(w, "change in frame " + frame + ", " + latency + " frame(s) to the next path: " + w.Said);
            }
        }
        private static readonly Action<Walk, string> Rode = (w, at) => { True(w.Mounted, at); True(w.Other.Result == "Success", "lost the queued order; " + at); };

        public static int Main()
        {
            Check("the model gives the recorded refusal when nothing follows the change", () =>
            {
                var w = Run(Begin(Large, Horse, false), 30, walk => walk.Rider.View.Corpulence = Medium);
                True(w.Order.Result == "Success" && !w.Mounted && w.Order.StartedAt > 3.4f && w.Order.StartedAt <= 3.5712f, w.Said);
            });
            Check("to a Horse: a rider who shrinks at any moment of the walk gets up, and the queued order follows", () => EveryMoment(Horse, w => Resize(w, w.Rider, Medium), Rode));
            Check("to a Mammoth: the path ends short of the new distance, the game finds another, the rider gets up and the queued order follows", () => EveryMoment(Mammoth, w => Resize(w, w.Rider, Medium), Rode));
            Check("to a Mammoth: the companion shrinks", () => EveryMoment(Mammoth, w => Resize(w, w.Mount, Horse), Rode));
            Check("a rider who shrinks twice on the way", () => EveryMoment(Mammoth, w => { Resize(w, w.Rider, .6f); Resize(w, w.Rider, Medium); }, Rode));
            Check("the navigation tiles change at any moment around the end of the former way, however long the renewed path takes and however long his steps are", () =>
            {
                int overlaps = 0, crossings = 0;
                // The longest step is the one of a frame of 58 ms, recorded in OLD LAPTOP run 52548734331; the last step may begin outside the former distance.
                foreach (var step in new[] { .08f, .103f, .1685f, .1779f, .25f }) for (var phase = 0; phase < 8; phase++) foreach (var companion in new[] { false, true }) for (var latency = 0; latency <= 6; latency++) foreach (var change in new[] { 5, 30, 55 }) for (var tiles = 0; tiles <= 75; tiles++)
                {
                    var w = Begin(Large, Mammoth, false, latency); var interrupted = false; w.Agent.Step = step; w.Rider.Away -= step * phase / 8f;
                    Run(w, change, walk => { if (walk.Order.IsFinished) return; if (companion) Resize(walk, walk.Mount, Horse); else Resize(walk, walk.Rider, Medium); }, tiles);
                    interrupted = w.Rider.View.Interruptions != 0; if (interrupted) overlaps++; crossings += w.Rider.View.Crossings;
                    Rode(w, "step " + step + ", phase " + phase + ", change in frame " + change + ", tiles in frame " + tiles + ", " + latency + " frame(s) to the next path: " + w.Said);
                }
                True(overlaps > 0, "no former way ended while the renewed path was awaited"); True(crossings > 0, "no last step crossed the former distance");
            });
            Check("the change falls before the first path arrives: that path was asked for with the former distance and its end is no interruption", () =>
            {
                var overlaps = 0;
                for (var change = 1; change <= 5; change++) for (var tiles = 45; tiles <= 70; tiles++)
                {
                    var w = Begin(Large, Mammoth, false, 6); Run(w, change, walk => { True(walk.Agent.Path == null && walk.Agent.Requested != null, "the first path is there already"); Resize(walk, walk.Mount, Horse); }, tiles);
                    if (w.Rider.View.Interruptions != 0) overlaps++; Rode(w, "change in frame " + change + ", tiles in frame " + tiles + ": " + w.Said);
                }
                True(overlaps > 0, "the first way never ended while another was awaited");
            });
            Check("the navigation tiles change and nothing shrinks: the game renews its path, the same distance", () =>
            {
                for (var tiles = 0; tiles <= 75; tiles++) { var w = Run(Begin(Medium, Mammoth, false, 3), -1, null, tiles); Rode(w, "tiles in frame " + tiles + ": " + w.Said); True(w.Mod.Shortened == 0 && w.Agent.Requests <= 3, w.Said); }
            });
            Check("the renewed path is blocked between the new distance and the former one: its first end ends the order there and then, whether or not the obstacle goes in the same moment", () =>
            {
                foreach (var pooled in new[] { false, true }) foreach (var goes in new[] { false, true }) foreach (var companion in new[] { false, true })
                foreach (var tiles in new[] { -1, 20, 40, 50, 52, 54, 55, 56, 57, 58, 60 }) for (var latency = 0; latency <= 4; latency++)
                {
                    var w = Begin(Large, Mammoth, false, latency); Pathfinding.Path former = null; var ways = -1; int formerId = 0, genuine = 0; var ended = true;
                    // The first end of a way that is not the former one: the obstacle goes in that very moment, before the order is asked about it.
                    w.Rider.View.Interrupted = () => { if (formerId == 0 || w.Agent.Path.pathID == formerId) return; genuine++; if (ways < 0) { ways = w.Agent.Requests; if (goes) w.Agent.Blocked = -1f; } };
                    for (; w.Frames < 400 && !(w.Order.IsFinished && w.Rider.Commands.Slot == null); w.Frames++)
                    {
                        if (w.Frames == 5) { former = w.Agent.Path; formerId = former.pathID; if (companion) Resize(w, w.Mount, Horse); else Resize(w, w.Rider, Medium); w.Agent.Blocked = companion ? 3.75f : 4.15f; }
                        if (w.Frames == tiles) w.Agent.TileFrame = w.Agent.Frame;
                        // The former way has been given back to the pool; the game may hand the very object out again.
                        if (pooled && former != null && w.Agent.Path != former && w.Agent.Requested != former) { w.Agent.Pooled = former; former = null; }
                        w.Rider.Commands.Tick(); w.Agent.Tick();
                        if (genuine != 0 && !w.Order.IsFinished) ended = false;
                    }
                    True(ended && genuine == 1 && w.Order.Result == "Interrupt" && !w.Order.IsActed && w.Other.Result == "Success" && ways >= 2 && ways <= 3 && w.Agent.Requests - ways <= 1,
                        "tiles in frame " + tiles + ", " + latency + " frame(s), pooled " + pooled + ", " + (companion ? "companion" : "rider") + ": " + w.Said + ", paths at its end " + ways);
                }
            });
            Check("a walker who is stuck between the new distance and the former one is interrupted, on the former way as on the next", () =>
            {
                foreach (var at in new[] { 4.25f, 3.95f, 3.7f }) foreach (var tiles in new[] { -1, 20 })
                {
                    var w = Begin(Large, Mammoth, false, 0); w.Agent.StuckAt = at;
                    Run(w, 5, walk => Resize(walk, walk.Mount, Horse), tiles);
                    True(w.Order.Result == "Interrupt" && !w.Order.IsActed && w.Rider.View.Interruptions == 1 && w.Other.Result == "Success", "stuck at " + at + ", tiles in frame " + tiles + ": " + w.Said + ", interruptions " + w.Rider.View.Interruptions);
                }
            });
            Check("a queued order shortened before it had a path: its first blocked end ends it", () =>
            {
                var w = Begin(Large, Mammoth, false, 0, true);
                for (; w.Frames < 400 && !(w.Order.IsFinished && w.Rider.Commands.Slot == null); w.Frames++) { if (w.Frames == 10) Resize(w, w.Mount, Horse); if (w.Rider.Commands.Slot == w.Order) w.Agent.Blocked = 3.9f; w.Rider.Commands.Tick(); w.Agent.Tick(); }
                True(w.Mod.Shortened == 1 && w.Order.Result == "Interrupt" && !w.Order.IsActed && w.Rider.View.Interruptions == 1 && w.Agent.Requests == 2, w.Said + ", interruptions " + w.Rider.View.Interruptions);
            });
            Check("a fight in turns that begins on the way forgives no end", () =>
            {
                var w = Begin(Large, Mammoth, false, 0); w.Rider.Commands.Tick(); w.Agent.Tick(); Resize(w, w.Mount, Horse); w.Rider.Away = 4.1f; w.Rider.IsInCombat = true; CombatController.Turns = true;
                True(w.Mod.CaptureNativeMountApproachInterruption(w.Rider.View) == w.Order, "an end in a turn was forgiven");
                w.Rider.IsInCombat = false; True(w.Mod.CaptureNativeMountApproachInterruption(w.Rider.View) == null, "an end out of the fight was not forgiven");
            });
            Check("a player who calls the order off gets nothing of it", () =>
            {
                for (var off = 6; off < 60; off++)
                {
                    var w = Begin(Large, Mammoth, false, 2);
                    Run(w, 5, walk => Resize(walk, walk.Rider, Medium), 50 < off ? 50 : -1, off);
                    True(!w.Mounted && w.Order.Result == "Interrupt" && w.Other.Result == "Success", "called off in frame " + off + ": " + w.Said);
                }
            });
            Check("nothing shrinks: one path, the distance of the click", () =>
            {
                foreach (var mount in new[] { Horse, Mammoth })
                {
                    var plain = Run(Begin(Medium, mount, false)); var grown = Run(Begin(Medium, mount, false), 30, w => Resize(w, w.Rider, Large, false)); var other = Run(Begin(Medium, mount, false), 30, w => Resize(w, w.Rider, Medium));
                    foreach (var w in new[] { plain, grown, other }) True(w.Mounted && w.Agent.Requests == 1 && w.Mod.Shortened == 0 && w.Order.StartedAt == plain.Order.StartedAt, w.Said);
                }
            });
            Check("in a turn the order stays as the game made it and the queue is kept", () =>
            {
                foreach (var mount in new[] { Horse, Mammoth }) for (var frame = 0; frame < 60; frame++)
                {
                    var w = Run(Begin(Large, mount, true), frame, walk => { if (!walk.Order.IsFinished) Resize(walk, walk.Rider, Medium); });
                    True(w.Order.Result == "Success" && w.Other.Result == "Success" && w.Agent.Requests == 1 && w.Mod.Shortened == 0, "change in frame " + frame + ": " + w.Said);
                }
            });
            Check("a walk that is really blocked still ends the order, before a change and after it, and keeps the queue", () =>
            {
                foreach (var change in new[] { -1, 5, 30 })
                {
                    var w = Begin(Large, Mammoth, false); w.Agent.Blocked = 6f;
                    Run(w, change, walk => { if (!walk.Order.IsFinished) Resize(walk, walk.Rider, Medium); });
                    True(w.Order.Result == "Interrupt" && w.Other.Result == "Success" && w.Agent.Requests == 1, "change " + change + ": " + w.Said);
                }
            });
            Check("a queued order is given its distance and the walk of the order before it is left alone", () =>
            {
                var w = Run(Begin(Large, Mammoth, false, 0, true), 10, walk => { var before = walk.Agent.ApproachRadius; Resize(walk, walk.Rider, Medium); True(!walk.Agent.RepathNeeded && walk.Agent.ApproachRadius == before && walk.Agent.Requests == 1 && walk.Mod.Shortened == 1, "the other order's walk was touched"); });
                True(w.Mounted, w.Said);
            });
            Check("another ability, a Dismount and a begun order are left alone", () =>
            {
                foreach (var what in new[] { "stranger", "dismount", "begun" })
                {
                    var w = Begin(Large, Horse, false); var order = w.Order;
                    if (what == "begun") order.IsStarted = true;
                    else { order = new UnitUseAbility { Executor = w.Rider, Target = w.Order.Target }; order.Init(3.5712f); if (what == "dismount") w.Mod.Register(order, NativeMountedControlService.NativeMountedControlKind.Dismount); w.Rider.Commands.Slot = order; }
                    var kept = order.ApproachRadius; Resize(w, w.Rider, Medium); True(order.ApproachRadius == kept && w.Mod.Shortened == 0 && !w.Agent.RepathNeeded, what);
                }
            });
            Console.WriteLine("ROUTE CASES PASS=" + passed + " FAIL=" + failed.Count);
            return failed.Count == 0 ? 0 : 1;
        }
    }
}
