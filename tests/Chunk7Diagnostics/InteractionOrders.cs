// The production MountedCombatController.Interactions.cs, compiled whole over a minimal engine boundary: what is logged,
// declined, interrupted and shown for the interactions a mounted rider is ordered to make. Not native gameplay evidence.
using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Controllers.Clicks;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.View.MapObjects;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using UnityEngine;

namespace UnityEngine
{
    public struct Vector3 { public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; } }
    public static class Time { public static int frameCount = 7; }
    public sealed class Transform { public Vector3 position; }
}
namespace Kingmaker
{
    public sealed class Game { public static readonly Game Instance = new Game(); public readonly Clock TimeController = new Clock(); public readonly TurnBased.Controllers.CombatController TurnBasedCombatController = new TurnBased.Controllers.CombatController(); }
    public sealed class Clock { public TimeSpan GameTime; }
}
namespace TurnBased.Controllers
{
    public sealed class CombatController { public static bool Fighting; public TurnController CurrentTurn; public static bool IsInTurnBasedCombat() => Fighting; }
    public sealed class TurnController { public enum TurnStatus { None, Preparing, Acting } public UnitEntityData Unit; public TurnStatus Status; public bool IsActing => Status == TurnStatus.Acting; }
}
namespace Harmony12
{
    // Only what the order marker rewrites with; it runs for real in Test-MountedInteractionBehavior.ps1.
    public sealed class CodeInstruction
    {
        public System.Reflection.Emit.OpCode opcode; public object operand; public readonly List<System.Reflection.Emit.Label> labels = new List<System.Reflection.Emit.Label>();
        public CodeInstruction(System.Reflection.Emit.OpCode opcode, object operand = null) { this.opcode = opcode; this.operand = operand; }
    }
}
namespace Kingmaker.Utility
{
    public static class GeometryUtils { public static float MechanicsDistance(Vector3 a, Vector3 b) => (float)Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z)); }
}
namespace Kingmaker.Controllers.Clicks { public static class PointerController { public static bool SimulatingClick; } }
namespace Kingmaker.EntitySystem.Entities { public sealed class UnitEntityData { public string UniqueId, CharacterName; public Vector3 Position; public readonly UnitCommands Commands = new UnitCommands(); } }
namespace Kingmaker.View.MapObjects
{
    public enum InteractionType { Approach, Direct, Proximity }
    public sealed class MapObjectData { public string UniqueId = "object-1"; }
    public sealed class MapObject { public MapObjectData Data = new MapObjectData(); }
    public class InteractionComponent
    {
        // A destroyed Unity object equals null while its managed reference lives on, and throws when it is read.
        public bool Destroyed;
        private T Read<T>(T value) => Destroyed ? throw new NullReferenceException("destroyed") : value;
        public InteractionType Type; public float ProximityRadius = 4f;
        public string name => Read("lever"); public Transform transform => Read(new Transform { position = new Vector3(10f, 0f, 0f) });
        public MapObject MapObject => Read(new MapObject());
        public static bool operator ==(InteractionComponent a, object b) => ReferenceEquals(a, null) || a.Destroyed ? ReferenceEquals(b, null) || ReferenceEquals(a, b) : ReferenceEquals(a, b);
        public static bool operator !=(InteractionComponent a, object b) => !(a == b);
        public override bool Equals(object other) => ReferenceEquals(this, other);
        public override int GetHashCode() => 1;
    }
    public sealed class StandardDoor : InteractionComponent { }
    public sealed class StandardButton : InteractionComponent { }
}
namespace Kingmaker.UnitLogic.Commands.Base
{
    public sealed class UnitCommands { public void Run(UnitCommand command) { } }
    public abstract class UnitCommand
    {
        public enum ResultType { None, Success, Fail, Interrupt }
        public UnitEntityData Executor, TargetUnit; public object AiAction; public bool CreatedByPlayer = true, IsStarted, IsFinished, Near, Cutscene, NeverEnds;
        public ResultType Result; public float ApproachRadius = 4f; public int Interrupts;
        public virtual Vector3 ApproachPoint => new Vector3(10f, 0f, 0f);
        public virtual bool ShouldUnitApproach => !Near;
        public void Interrupt() { Interrupts++; IsFinished = !NeverEnds; Result = ResultType.Interrupt; OnEnded(); }
        protected virtual void OnEnded() { }
    }
}
namespace Kingmaker.UnitLogic.Commands
{
    public sealed class UnitInteractWithObject : UnitCommand
    {
        public InteractionComponent Interaction;
        // Native reads the object once more after the command has ended.
        protected override void OnEnded() { var unused = Interaction.name; }
        public override Vector3 ApproachPoint => Interaction.transform.position;
        public override bool ShouldUnitApproach { get { var unused = Interaction.transform; return base.ShouldUnitApproach; } }
    }
    public sealed class UnitInteractWithUnit : UnitCommand { }
    public sealed class UnitLootUnit : UnitCommand { }
    public sealed class UnitUseAbility : UnitCommand { }
}
namespace KingmakerMountedCombat.Integration
{
    internal sealed class Relation { public RelationshipState State = RelationshipState.Mounted; public UnitEntityData Rider = new UnitEntityData { UniqueId = "rider", CharacterName = "Rider" }; }
    internal sealed partial class MountedCombatController
    {
        internal readonly Relation relationship = new Relation(); private bool disposed;
        internal readonly List<string> Log = new List<string>(), Warnings = new List<string>();
        internal string MountDisplayName => "Horse";
        internal string LastFeedback; internal MountedCombatRejectionCode[] LastRejectionCodes;
        private void TryLog(Func<string> line) { try { Log.Add(line()); } catch (Exception error) { Log.Add("LOST " + error.GetType().Name); } }
        private void TryContain(string phase, Action action) { try { action(); } catch (Exception) { } }
        private void ShowStockFeedback() => Warnings.Add(LastFeedback);
        internal bool Settle(UnitCommand command, MountedCarriedInteractionFacts facts) => SettleUncarriedInteraction(command, command as UnitInteractWithObject, facts, null);
        internal void Decide(UnitCommand command, MountedInteractionDecision decision, string reason) =>
            ObserveInteraction(command, command as UnitInteractWithObject, decision, reason, new MountedCarriedInteractionFacts(), null);
        internal void Update() => SettleObservedInteractions();
        internal bool Allows(UnitCommand command) => AllowInteractionInThisTurn(relationship.Rider.Commands, command);
        internal int Observed => observedInteractions.Count;
    }
}
internal static class Program
{
    private static int passed, failed;
    private static void Check(bool ok, string name) { if (ok) passed++; else failed++; Console.WriteLine((ok ? "PASS " : "FAIL ") + name); }

    private static UnitInteractWithObject Order(MountedCombatController pair, InteractionComponent target) =>
        new UnitInteractWithObject { Executor = pair.relationship.Rider, Interaction = target };
    private static readonly MountedCarriedInteractionFacts Unknown = new MountedCarriedInteractionFacts();

    private static int Main()
    {
        var pair = new MountedCombatController();
        var order = Order(pair, new StandardButton());
        var skipped = pair.Settle(order, Unknown);
        Kingmaker.Game.Instance.TimeController.GameTime = TimeSpan.FromSeconds(2);
        pair.Update(); pair.Update();
        Check(skipped && order.Interrupts == 1 && pair.Warnings.Count == 1 && pair.Warnings[0].Contains("Horse cannot carry the rider") && pair.Log.Count == 2 &&
            pair.Log[0].Contains("part=StandardButton; type=Approach; command=UnitInteractWithObject; origin=player; decision=declined;") && pair.Log[0].Contains("distance=10.00; radius=4.00; frame=7.") &&
            pair.Log[1].Contains("decision=declined;") && pair.Log[1].Contains("outcome=Interrupt;") && pair.Log[1].Contains("elapsedSeconds=2.00;") && pair.Observed == 0,
            "an order nobody can carry is interrupted once, with one message, one decision and one terminal line: " + string.Join(" | ", pair.Log));

        pair = new MountedCombatController();
        order = Order(pair, new StandardButton { Destroyed = true });
        skipped = pair.Settle(order, Unknown); pair.Update();
        Check(skipped && order.Interrupts == 1 && pair.Warnings.Count == 1 && pair.Log.Count == 2 && pair.Log[0].Contains("target=<gone>; targetId=<none>; distance=<unreadable>;") && !pair.Log.Any(l => l.StartsWith("LOST")),
            "an order for a destroyed object is declined instead of throwing every tick: " + string.Join(" | ", pair.Log));

        foreach (var kase in new[] { "in range", "party AI", "cutscene", "started", "finished", "another unit", "dismounted", "simulated click", "ability" })
        {
            pair = new MountedCombatController();
            UnitCommand command = kase == "ability" ? new UnitUseAbility { Executor = pair.relationship.Rider } : (UnitCommand)Order(pair, new StandardButton());
            if (kase == "in range") command.Near = true;
            if (kase == "party AI") command.AiAction = new object();
            command.Cutscene = kase == "cutscene";
            command.IsStarted = kase == "started"; command.IsFinished = kase == "finished";
            if (kase == "another unit") command.Executor = new UnitEntityData();
            if (kase == "dismounted") pair.relationship.State = RelationshipState.Unmounted;
            PointerController.SimulatingClick = kase == "simulated click";
            for (var tick = 0; tick < 3; tick++) skipped = pair.Settle(command, Unknown);
            PointerController.SimulatingClick = false;
            var lines = kase == "in range" || kase == "party AI" || kase == "cutscene" ? 1 : 0;
            Check(!skipped && command.Interrupts == 0 && pair.Warnings.Count == 0 && pair.Log.Count == lines && (lines == 0 || pair.Log[0].Contains("decision=native;")) &&
                (kase != "cutscene" || pair.Log[0].Contains("origin=cutscene;") && pair.Log[0].Contains("reason=cutscene order;")),
                kase + ": left to the game, " + pair.Log.Count + " line(s) over three ticks");
        }

        pair = new MountedCombatController();
        order = Order(pair, new StandardButton());
        for (var tick = 0; tick < 5; tick++) pair.Decide(order, MountedInteractionDecision.Deferred, "another pair operation owns the mount");
        for (var tick = 0; tick < 5; tick++) pair.Decide(order, MountedInteractionDecision.Carried, "ObjectInteraction");
        order.IsFinished = true; pair.Update();
        Check(pair.Log.Count == 2 && pair.Log[0].Contains("decision=deferred;") && pair.Log[1].Contains("decision=carried;") && pair.Observed == 0,
            "a deferred order that is then carried logs each decision once and leaves its end to the carrier");

        pair = new MountedCombatController();
        order = Order(pair, new StandardButton()); order.NeverEnds = true;
        pair.Decide(order, MountedInteractionDecision.Deferred, "waiting");
        skipped = true;
        for (var tick = 0; tick < 5; tick++) skipped &= pair.Settle(order, Unknown);
        Check(skipped && order.Interrupts == 1 && pair.Warnings.Count == 1 && pair.Log.Count == 2,
            "an order that does not end when it is interrupted is declined once and never walked: " + order.Interrupts + " interrupt(s), " + pair.Warnings.Count + " message(s) over five ticks");

        pair = new MountedCombatController();
        for (var index = 0; index < 20; index++) pair.Decide(Order(pair, new StandardButton()), MountedInteractionDecision.Deferred, "waiting");
        Check(pair.Observed == 8, "the observed orders stay bounded: " + pair.Observed);

        TurnBased.Controllers.CombatController.Fighting = true;
        var turns = new MountedCombatController();
        Check(!turns.Allows(Order(turns, new StandardDoor())) && turns.Warnings.Count == 1 && turns.Log.Count == 1 && turns.Log[0].Contains("nothing replaced"),
            "an order the player gives outside the rider's turn is refused with one message");
        var scripted = Order(turns, new StandardDoor()); scripted.CreatedByPlayer = false; scripted.Cutscene = true;
        Check(turns.Allows(scripted) && turns.Warnings.Count == 1, "a cutscene's order is the game's own business in any turn");
        TurnBased.Controllers.CombatController.Fighting = false;
        Check(turns.Allows(Order(turns, new StandardDoor())), "outside a turn-based fight there is no wrong turn");

        pair = new MountedCombatController();
        var direct = pair.ObserveDirectInteraction(pair.relationship.Rider, new StandardButton { Type = InteractionType.Direct });
        var other = pair.ObserveDirectInteraction(new UnitEntityData(), new StandardButton { Type = InteractionType.Direct });
        Check(direct && !other && pair.Log.Count == 1 && pair.Log[0].Contains("distance=10.00; radius=4.00; frame=7.") &&
            pair.Log[0].Contains("type=Direct; command=none;") && pair.Log[0].Contains("decision=native;"), "a Direct use is recorded with the shared fields: " + string.Join(" | ", pair.Log));

        Console.WriteLine("INTERACTION ORDERS PASS=" + passed + " FAIL=" + failed + "; simulated engine boundary, not native gameplay evidence");
        return failed == 0 ? 0 : 1;
    }
}
