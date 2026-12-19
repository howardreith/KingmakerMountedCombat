using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.Controllers.Combat;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Newtonsoft.Json.Linq;

// What the Sprint 08 breadth plans need of CavalierOrderWorld beside the orders' own: a second mounted pair, a party member who falls and is healed by
// the native life decision, and the Gendarme's capstone. The second pair rides and stands as one body; its attacks stay single swings.
public static partial class CavalierChassisProbe
{
    // What a fall and a return show on the model.
    static void BreadthCalls(Action<MethodBase, Type, string> stub, Action<string, Type, string> call, Action<MethodBase> calls)
    {
        stub(typeof(Kingmaker.Designers.GameHelper).GetMethod("CheckLOS", new[] { typeof(UnityEngine.Vector3), typeof(UnityEngine.Vector3) }), typeof(CockatriceStubs), "True"); call("Object.get_name", typeof(CavalierChassisProbe), "AssetName");
        foreach (string caller in new[] { "Share", "RevokeUnearned" }) calls(Integration("CavalierTacticianService").GetMethod(caller, F));
        call("UnitEntityData.set_IsDeathRevealed", typeof(CavalierChassisProbe), "Revealed"); call("RuleSkillCheck..ctor", typeof(CavalierChassisProbe), "Checked"); Type defense = Integration("MountedCombatDefenseService");
        // The check's own body reads the engine's frame clock, so it runs here as a copy with that one read replaced.
        HarmonyLib.Harmony.ReversePatch(defense.GetMethod("Resolve", F), new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("DefenseResolve", F)), typeof(CavalierChassisProbe).GetMethod("DefenseReads", F));
        call("MountedCombatDefenseService.Resolve", typeof(CavalierChassisProbe), "DefenseResolve"); foreach (string caller in new[] { "ResolveAttack", "RollCheck" }) calls(defense.GetMethod(caller, F));
    }
    static void DefenseResolve(object service, RuleAttackRoll rule, UnitEntityData rider, UnitEntityData mount) { throw new InvalidOperationException("the copy is missing"); }
    static IEnumerable<HarmonyLib.CodeInstruction> DefenseReads(IEnumerable<HarmonyLib.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            var called = instruction.operand as MethodInfo; string own = called == null ? null : called.Name == "get_frameCount" ? "NoFrame" : called.Name == "get_name" ? "AssetName" : null;
            if (own != null) { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierChassisProbe).GetMethod(own, F); }
            yield return instruction;
        }
    }
    static int NoFrame() { return 0; }
    static string AssetName(UnityEngine.Object asset) { string name; return names.TryGetValue(asset, out name) ? name : "unnamed"; }
    static FieldInfo Bridge(string name) { return Integration("MountedPatchController").GetNestedType("PatchBridge", F).GetField(name, F); }
    static void BreadthStop() { Bridge("Defense").SetValue(null, null); }
    static void Revealed(UnitEntityData unit, bool shown) { }
    // Leaving the reach of a unit that stands still provokes it (native asks this for a hostile engaged with one unit, and always with the turn-based
    // preference on); the older plans stand without it.
    static bool leaving;
    public static bool Leaves(UnitCombatState __instance, ref bool __result) { __result = leaving && !FlameWorld.Walking.Contains(ReferenceEquals(__instance.Unit, ridingIt) ? ridden : __instance.Unit); return false; }
    static void BreadthEffects(Natives n)
    {
        var pounce = New<AddMechanicsFeature>("$AddMechanicsFeature"); CavalierChassisProbe.Field(pounce, "m_Feature", AddMechanicsFeature.MechanicsFeatureType.Pounce); Trait(n, "1a8149c09e0bdfc48a305ee6ac3729a8", "Pounce", pounce);
        var outflank = New<BlueprintFeature>("Outflank"); outflank.Ranks = 1; var provokes = New<OutflankProvokeAttack>("$OutflankProvokeAttack"); provokes.OutflankFact = outflank; outflank.ComponentsArray = new BlueprintComponent[] { provokes }; n.Add("422dab7309e1ad343935f33a4d6e9f11", outflank); n.Add("6337b37f2a7c11b4ab0831d6780bce2a", n.Teamwork.Single(feat => names[feat] == "ShakeItOff"));
    }

    sealed partial class OrderPlay
    {
        bool coupled;
        string Capstone(string name) { return plan["actors"][name]["archetype"] == null ? "SupremeCharge.Feature" : "TransfixingCharge.Feature"; }
        // A hire may lie dying (native AllowDyingCondition of every player character); his pet falls with him or dies.
        void Enlist(UnitEntityData unit) { OrderStubs.Party.Add(unit); unit.Descriptor.State.AllowDyingCondition.Retain(); var picks = typeof(UnitProgressionData).GetField("m_Selections", F); picks.SetValue(unit.Descriptor.Progression, Activator.CreateInstance(picks.FieldType)); }
        UnitEntityData Mover(string name) { return Riding && name == "rider" || coupled && name == "second" ? units[name + "Mount"] : units[name]; }
        void Couple(bool on) { coupled = on; if (on) Place(units["second"], units["secondMount"].Position.x); }
        void Carry(string name, float x) { if (coupled && (name == "second" || name == "secondMount")) { Place(units["second"], x); Place(units["secondMount"], x); } }
        // The later swings of a charge with Pounce, on the one command.
        void Pounce(Order order) { while (order.Index < order.Count) { Pass(0.6); Strike(order); } if (order.Count > 1) Phase(order.Command, false, UnitCommand.ResultType.Success); }
        // A full-round action takes the standard and the move action of a turn.
        void Whole(string by) { if (OrderStubs.TurnBased) units[by].CombatState.Cooldown.MoveAction = 3f; }
        bool Feature(JObject step, string on)
        {
            var features = units[on].Descriptor.Progression.Features; var given = step["fact"] == null ? null : Print(step["fact"]) as BlueprintFeature; if (given != null) { features.AddFeature(given); return true; }
            if (step["remove"] == null) return false; features.RemoveFact((BlueprintFeature)Print(step["remove"])); return true;
        }
        // The one weapon of these plans that is not the longsword everybody holds.
        void Arm(UnitEntityData unit, string item)
        {
            if (!item.StartsWith("f28f6031")) { if (item.StartsWith("6fd0a849")) OrderStubs.Hands[unit] = Make("StandardLongsword", 19); return; }
            var spear = Make("StandardLongspear", 20); CavalierChassisProbe.Put(spear.Blueprint.Type, "Category", WeaponCategory.Longspear); CavalierChassisProbe.Put(spear.Blueprint.Type, "m_CriticalModifier", DamageCriticalModifierType.X3); OrderStubs.Hands[unit] = spear;
        }
        // A mounted charge whose refusal is declared: the product's own policy on the places of the line, the landing point as its geometry has it.
        bool Refused(JObject step, JObject result)
        {
            if ((bool?)step["refuse"] != true) return false;
            var mount = units["riderMount"]; var target = units[(string)step["target"]]; float apart = Math.Abs(target.Position.x - mount.Position.x), bodies = OrderStubs.Bodies[mount.View] + OrderStubs.Bodies[target.View], landing = target.Position.x - Math.Sign(target.Position.x - mount.Position.x) * (bodies + 1.524f);
            object request = Activator.CreateInstance(K("KingmakerMountedCombat.Domain.MountedChargeRequest")); foreach (string yes in new[] { "FeatureEnabled", "RelationshipMounted", "ExactPair", "RiderDirectlyControllable", "InCombat", "TargetValid", "TargetVisible", "TargetHostile", "TargetAttackable", "WeaponPresent", "MountCommandsIdle", "RiderCanActInCombat", "StraightRoute" }) CavalierChassisProbe.Field(request, yes, true);
            float range = (float)Invoke(K("KingmakerMountedCombat.Integration.MountedChargeGeometry"), "MaximumRange", mount); CavalierChassisProbe.Field(request, "TurnBased", OrderStubs.TurnBased); CavalierChassisProbe.Field(request, "RiderTurn", true); CavalierChassisProbe.Field(request, "TurnActingOrPreparing", true); CavalierChassisProbe.Field(request, "Distance", apart); CavalierChassisProbe.Field(request, "MinimumRange", 3.048f + bodies); CavalierChassisProbe.Field(request, "MaximumRange", range);
            CavalierChassisProbe.Field(request, "RiderStandardCooldown", units["rider"].CombatState.Cooldown.StandardAction); CavalierChassisProbe.Field(request, "LandingBlocked", units.Values.Any(u => field.Contains(u) && u != mount && u != units["rider"] && u != target && Math.Abs(u.Position.x - landing) < (OrderStubs.Bodies[mount.View] + OrderStubs.Bodies[u.View]) * 0.8f));
            object said = Invoke(K("KingmakerMountedCombat.Domain.MountedChargePolicy"), "Evaluate", request); if ((bool)Get(said, "IsAllowed")) throw new InvalidOperationException("Step " + step["id"] + ": the charge was allowed");
            result["mounted"] = true; result["policy"] = (string)Get(said, "Reason"); result["distance"] = apart; result["range"] = range; result["admissions"] = 0; result["attacks"] = 0; result["acted"] = false; return true;
        }
        bool Chose(string name, int from, int to, string feat) { var all = plan["actors"][name]["choices"] as JObject; return all != null && all.Properties().Any(p => int.Parse(p.Name) >= from && int.Parse(p.Name) <= to && ((JObject)p.Value).Properties().Any(c => ((string)c.Value).StartsWith(feat))); }
        // Tactician and the teamwork feat earned with it, for the one plan that shares it: the others stand without the pool.
        void Teach(string name, int from, int to)
        {
            var actor = plan["actors"][name]; if ((string)plan["name"] != "lion-share" || from > 1 || actor["archetype"] != null) return;
            var d = units[name].Descriptor; var feat = (BlueprintFeature)Print(actor["choices"]["1"]["Tactician.Selection"]); d.Progression.AddSelection((BlueprintFeatureSelection)Print("Tactician.Selection"), 1, feat); d.Progression.Features.AddFeature(feat); d.Progression.Features.AddFeature((BlueprintFeature)Print("Tactician.Feature"));
        }
        // The product's own defense of a mount, for the one ridden here: its service sees this pair at the native attack roll.
        void Guarded()
        {
            if ((string)plan["name"] != "paw-reaction") return;
            object pair = Blank(Integration("MountedPairServices")), world = Get(reactions, "world"); CavalierChassisProbe.Field(pair, "Relationship", Bridge("Service").GetValue(null)); var pairs = (System.Collections.IList)Get(world, "pairs"); pairs.Clear(); pairs.Add(pair); Bridge("Defense").SetValue(null, reactions);
        }
        // Healed above nothing, he stands again and comes back into the fight with a place of his own in its order.
        void Rise(UnitEntityData unit)
        {
            var state = unit.Descriptor.State; if (state.IsConscious || state.IsDead || unit.HPLeft <= 0) return;
            FlameWorld.Decide(unit); if (!OrderStubs.Fighting || !state.IsConscious) return;
            typeof(UnitCombatState).GetField("m_InCombat", F).SetValue(unit.CombatState, true); unit.CombatState.Prepared = false; EventBus.RaiseEvent<IUnitCombatHandler>(h => h.HandleUnitJoinCombat(unit)); FlameWorld.Initiative(new[] { unit });
        }
    }
}
