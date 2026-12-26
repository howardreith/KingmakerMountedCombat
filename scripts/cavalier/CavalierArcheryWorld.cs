using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Serialization;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Controllers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.GameModes;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;

// A bow in the offline world of the orders, for the plan mounted-archery alone. Real here: the product's compiled mounted ranged-movement service, on
// the genuine rulebook, with its own policy, its real-time travel window, its pair lookup and its own source entries. Stubbed by name: the one answer
// of the turn coordinator (the mount's movement in this turn, taken from the mount's own cooldown), whether the feat is published, and the engine's
// name of the weapon. The world itself has Proper Flanking 2's habit, and its variant "bonus-once" has not: the armor class and the attack bonus of every roll are worked out
// once more before the roll's own body, and left in the roll. Not native evidence.
public static partial class CavalierChassisProbe
{
    // The product's log lines of the last such plan, each with what it says it added.
    public static readonly List<string> ArcheryLines = new List<string>();

    // Every stretch of game time in which a plan's walk moved the mount in real time, kept by the walk itself and not by the product.
    public static readonly List<double[]> ArcheryWay = new List<double[]>();

    // The early calculations, which the variant "bonus-once" does not have: how many a roll was given, and how many of those rolls kept another one in the end.
    static readonly List<KeyValuePair<RuleAttackRoll, RuleCalculateAttackBonus>> EarlyRules = new List<KeyValuePair<RuleAttackRoll, RuleCalculateAttackBonus>>();
    public static int[] ArcheryEarly { get { return new[] { EarlyRules.Count, EarlyRules.Count(e => e.Key.AttackBonusRule != null && !ReferenceEquals(e.Key.AttackBonusRule, e.Value)) }; } }

    static class Archery
    {
        public const string Bow = "201f6150321e09048bd59e9b7f558cb0"; const float Range = 50 * 0.3048f;
        const string Product = "KingmakerMountedCombat.Integration.";
        static object service, world; static object travel; static UnitEntityData mount; static UnityEngine.Vector3 last;
        public static bool On { get { return service != null; } }

        sealed class Log : System.Runtime.Remoting.Proxies.RealProxy
        {
            readonly Type seam; public Log(Type type) : base(type) { seam = type; }
            public override IMessage Invoke(IMessage message)
            {
                var call = (IMethodCallMessage)message; string line = string.Join(" ", call.InArgs.Select(a => a == null ? "" : a.ToString()).ToArray());
                // The activator asks the proxy for its type.
                if (call.MethodName == "GetType") return new ReturnMessage(seam, null, 0, call.LogicalCallContext, call);
                if (call.MethodName == "Info") ArcheryLines.Add(line); else reported.Add(call.MethodName + ": " + line);
                return new ReturnMessage(null, null, 0, call.LogicalCallContext, call);
            }
        }
        static object Raw(string type) { return FormatterServices.GetUninitializedObject(K(Product + type)); }
        static Fact Source(string name) { var fact = (Fact)FormatterServices.GetUninitializedObject(typeof(Fact)); CavalierChassisProbe.Put(fact, "Blueprint", New<BlueprintFeature>(name)); return fact; }

        public static void Start(string text, HarmonyInstance harmony, Game game)
        {
            Stop(); ArcheryLines.Clear(); ArcheryWay.Clear(); EarlyRules.Clear(); if (!text.Contains(Bow)) return;
            Field(game, "m_GameModes", new Stack<GameMode>());
            var blueprints = Raw("HorseCompanionBlueprintService"); CavalierChassisProbe.Put(blueprints, "mountedRangedMovementSource", Source("KMC_MountedRangedMovement_Label")); CavalierChassisProbe.Put(blueprints, "mountedRangedMovementReducedSource", Source("KMC_MountedRangedMovement_ReducedLabel"));
            world = Raw("MountedWorldService"); FieldInfo pairs = world.GetType().GetField("pairs", F); pairs.SetValue(world, Activator.CreateInstance(pairs.FieldType, true)); CavalierChassisProbe.Put(world, "UnifiedTurn", Raw("UnifiedMountedTurnCoordinator"));
            CavalierChassisProbe.Put(world, "Registry", Activator.CreateInstance(world.GetType().GetField("Registry", F).FieldType, F, null, new object[] { (Func<UnitEntityData, string>)(u => u.UniqueId) }, null));
            harmony.Patch(blueprints.GetType().GetMethod("IsMountedArcheryAvailable", F), new HarmonyMethod(typeof(Archery).GetMethod("Published")), null, null);
            harmony.Patch(K(Product + "UnifiedMountedTurnCoordinator").GetMethod("TryReadCurrentMountTravel", F), new HarmonyMethod(typeof(Archery).GetMethod("InThisTurn")), null, null);
            Type rule = K(Product + "MountedRangedMovementService");
            orderCalls["Object.get_name"] = typeof(Archery).GetMethod("NameOf"); try { harmony.Patch(rule.GetMethod("Apply", F), null, null, new HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("OrderCalls", F))); } finally { orderCalls.Remove("Object.get_name"); }
            service = Activator.CreateInstance(rule, F, null, new[] { blueprints, world, new Log(K("KingmakerMountedCombat.Logging.IModLogger")).GetTransparentProxy() }, null);
            // The setter resets the window of every pair, and there is none yet.
            rule.GetProperty("Enabled", F).GetSetMethod(true).Invoke(service, new object[] { true });
        }
        public static void Stop() { if (service != null) ((IDisposable)service).Dispose(); service = world = travel = null; mount = null; }

        public static bool Published(ref bool __result) { __result = true; return false; }
        public static bool InThisTurn(ref float normalTravelSeconds, ref string allocationIdentity, ref bool __result) { normalTravelSeconds = mount.CombatState.Cooldown.MoveAction; allocationIdentity = "offline"; __result = true; return false; }
        public static string NameOf(UnityEngine.Object asset) { string name; return names.TryGetValue(asset, out name) ? name : "unnamed"; }

        // The pair in the product's own registry, with the window of its one mounting.
        public static void Mounted(UnitEntityData horse)
        {
            if (!On) return;
            object pair = K("KingmakerMountedCombat.Integration.MountedPatchController").GetNestedType("PatchBridge", F).GetField("Service", F).GetValue(null);
            object own = Activator.CreateInstance(K("KingmakerMountedCombat.Domain.MountedPair"), new object[] { "rider", "mount" }); Field(swordCoordinator, "pair", own); travel = Get(own, "RealTimeTravel"); mount = horse; last = horse.Position;
            CavalierChassisProbe.Put(world, "Registry", Get(pair, "Ownership")); object services = Raw("MountedPairServices"); CavalierChassisProbe.Put(services, "Relationship", pair); ((IList)Get(world, "pairs")).Add(services);
        }
        // One movement frame of the real-time window: it advances in combat only, whether the mount moves or not. The way the mount has gone since the
        // frame before is its movement, so the frame of its arrival counts too.
        public static void Tick(int frame, double seconds)
        {
            if (mount == null) return;
            var at = mount.Position; float dx = at.x - last.x, dz = at.z - last.z; last = at;
            if (travel == null || OrderStubs.TurnBased || !OrderStubs.Fighting) return;
            InvokeOn(travel, "BeginFrame", frame, (float)seconds); InvokeOn(travel, "RecordMovement", frame, dx, dz);
        }
        public static void Went(UnitEntityData mover, double from, double seconds) { if (On && mover == mount && !OrderStubs.TurnBased) ArcheryWay.Add(new[] { from, from + seconds }); }
        // The party's combat ended: the product forgets the travel (MountedLifecycleSubscriber.HandlePartyCombatStateChanged).
        public static void Ended() { if (On) InvokeOn(service, "ResetRealTime"); }
        // Native prepares the ridden mount inside its rider's turn, and charges it the time it moves.
        public static void Prepare(UnitEntityData unit) { if (mount == null || unit == mount) return; var c = mount.CombatState.Cooldown; c.StandardAction = c.MoveAction = c.SwiftAction = 0f; }
        public static void Spend(UnitEntityData mover, float seconds) { if (On && OrderStubs.TurnBased && OrderStubs.Fighting) mover.CombatState.Cooldown.MoveAction += seconds; }

        public static bool Shoots(UnitEntityData unit) { return On && OrderStubs.Hands[unit].Blueprint.Type.IsRanged; }
        public static bool InRange(UnitEntityData unit, UnitEntityData target) { return Ground.Apart(unit, target) <= Range + OrderStubs.Bodies[unit.View] + OrderStubs.Bodies[target.View]; }
        // A bow takes both hands, so the starting shield goes.
        public static void Draw(UnitEntityData unit)
        {
            var bow = SwordWeapon(true); names[bow.Blueprint] = "StandardLongbow"; bow.Blueprint.AssetGuid = Bow; CavalierChassisProbe.Put(bow.Blueprint.Type, "Category", WeaponCategory.Longbow); CavalierChassisProbe.Put(bow.Blueprint.Type, "m_CriticalRollEdge", 20);
            CavalierChassisProbe.Put(bow, "Wielder", unit.Descriptor); OrderStubs.Hands[unit] = bow; foreach (var worn in unit.Stats.AC.Modifiers.Where(a => a.SourceComponent == "shield").ToArray()) worn.Remove();
        }
    }
}
