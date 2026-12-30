using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.Items;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.Blueprints.Facts;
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
        stub(typeof(Kingmaker.Designers.GameHelper).GetMethod("CheckLOS", new[] { typeof(UnityEngine.Vector3), typeof(UnityEngine.Vector3) }), typeof(Ground), "Line");
        call("UnitEntityData.set_IsDeathRevealed", typeof(CavalierChassisProbe), "Revealed"); call("RuleSkillCheck..ctor", typeof(CavalierChassisProbe), "Checked"); Type defense = Integration("MountedCombatDefenseService");
        // The check's own body reads the engine's frame clock, so it runs here as a copy with that one read replaced.
        HarmonyLib.Harmony.ReversePatch(defense.GetMethod("Resolve", F), new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("DefenseResolve", F)), typeof(CavalierChassisProbe).GetMethod("DefenseReads", F));
        call("MountedCombatDefenseService.Resolve", typeof(CavalierChassisProbe), "DefenseResolve"); call("MountedShieldService.ContributeToCheck", typeof(CavalierChassisProbe), "NoShield"); foreach (string caller in new[] { "ResolveAttack", "RollCheck" }) calls(defense.GetMethod(caller, F));
    }
    static int NoShield(object service, RuleSkillCheck check, UnitEntityData rider, UnitEntityData mount) { return 0; }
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
    // The ground's own rule of leaving a threat; "guard-silent" is a world without it.
    public static bool Leaves(UnitCombatState __instance, UnitEntityData target, bool simulate, ref bool __result) { if (orderFault != "guard-silent") return Ground.Leaves(__instance, target, simulate, ref __result); __result = false; return false; }
    static void BreadthEffects(Natives n)
    {
        var pounce = New<AddMechanicsFeature>("$AddMechanicsFeature"); CavalierChassisProbe.Field(pounce, "m_Feature", AddMechanicsFeature.MechanicsFeatureType.Pounce); Trait(n, "1a8149c09e0bdfc48a305ee6ac3729a8", "Pounce", pounce);
        var stuns = New<AddCondition>("$Stunned"); stuns.Condition = UnitCondition.Stunned; ((BlueprintBuff)n.ById["09d39b38bb7c6014394b6daced9bacd3"]).ComponentsArray = orderFault == "stun-hollow" ? new BlueprintComponent[0] : new BlueprintComponent[] { stuns };
        var ability = New<BlueprintAbility>("KMC_MountedChargeAbility"); ability.ComponentsArray = new BlueprintComponent[0]; n.Add("d79eaec224a7a832e738eb81baef9d49", ability);
        var outflank = (BlueprintFeature)n.ById["422dab7309e1ad343935f33a4d6e9f11"]; outflank.Ranks = 1; var provokes = New<FlankingOutflank>("$OutflankProvokeAttack"); provokes.OutflankFact = outflank; outflank.ComponentsArray = new BlueprintComponent[] { provokes };
        var moment = (BlueprintFeature)n.ById["1191ef3065e6f8e4f9fbe1b7e3c0f760"]; moment.Ranks = 1; var seizes = New<SiezeTheMoment>("$SiezeTheMoment"); seizes.SiezeTheMomentFact = moment; moment.ComponentsArray = new BlueprintComponent[] { seizes };
        var solo = New<BlueprintFeature>("SoloTactics"); solo.Ranks = 1; var alone = New<AddMechanicsFeature>("$AddMechanicsFeature"); typeof(AddMechanicsFeature).GetField("m_Feature", F).SetValue(alone, Enum.Parse(typeof(AddMechanicsFeature).GetField("m_Feature", F).FieldType, "SoloTactics")); solo.ComponentsArray = new BlueprintComponent[] { alone }; n.Add("5602845cd22683840a6f28ec46331051", solo);
    }

    // Outflank as the lab's Proper Flanking 2 has it (read from the installed file): after a critical hit it asks nobody unless the attacker flanks, and then
    // each other holder who flanks as well, each with any unit that engages the foe at 135 degrees or more.
    sealed class FlankingOutflank : OutflankProvokeAttack
    {
        static bool Flanks(UnitEntityData unit, UnitEntityData foe) { return foe.CombatState.EngagedBy.Contains(unit) && foe.CombatState.EngagedBy.Any(other => other != unit && Angle(unit, other, foe) >= 135f); }
        static float Angle(UnitEntityData a, UnitEntityData b, UnitEntityData foe)
        {
            UnityEngine.Vector3 f = foe.Position, p = a.Position, q = b.Position; double turn = Math.Abs(Math.Atan2(p.z - f.z, p.x - f.x) - Math.Atan2(q.z - f.z, q.x - f.x)) * 180 / Math.PI; return (float)(turn > 180 ? 360 - turn : turn);
        }
        public override void OnEventDidTrigger(RuleAttackRoll evt)
        {
            if (!evt.IsCriticalConfirmed || !Flanks(Owner.Unit, evt.Target)) return;
            foreach (var item in evt.Target.CombatState.EngagedBy.ToArray()) if (item != Owner.Unit && (item.Descriptor.HasFact(OutflankFact) || (bool)Owner.State.Features.SoloTactics) && Flanks(item, evt.Target)) Kingmaker.Game.Instance.CombatEngagementController.ForceAttackOfOpportunity(item, evt.Target);
        }
    }

    // Deliberate defects of the rules these plans read, each for one refusal.
    sealed class BreadthMeddler : IGlobalRulebookHandler<RuleCalculateAC>, IGlobalRulebookHandler<RuleCalculateWeaponStats>, IGlobalRulebookHandler<RuleAttackRoll>, IUnitBuffHandler, IUnitLifeStateChanged, IUnitNewCombatRoundHandler
    {
        public Dictionary<string, UnitEntityData> Units; public Func<string, bool> Riding; int rounds; bool again, late;
        static bool Is(string fault) { return orderFault == fault; }
        static BlueprintBuff Mark { get { return (BlueprintBuff)Get(cockatriceGraph, "ChallengeMark"); } }
        static Buff[] Marks(UnitEntityData unit) { return unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(b => ReferenceEquals(b.Blueprint, Mark)).ToArray(); }
        bool At(UnitEntityData unit, string name) { UnitEntityData one; return Units.TryGetValue(name, out one) && ReferenceEquals(one, unit); }
        static Buff Held(UnitEntityData unit, string name) { return unit.Descriptor.Buffs.RawFacts.OfType<Buff>().FirstOrDefault(b => names[b.Blueprint].StartsWith(name)); }
        static void Extra(RulebookEvent evt, ModifiableValue stat, int value, Fact source) { evt.AddTemporaryModifier(stat.AddModifier(value, source, "defect", ModifierDescriptor.UntypedStackable)); }
        public void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            var marks = Marks(evt.Target); int near = marks.Count(b => b.Context.MaybeCaster != evt.Initiator && b.Context.MaybeCaster.IsEngage(evt.Target)); bool foe = !OrderStubs.Party.Contains(evt.Target);
            if (Is("marks-double") && near > 1 || Is("marks-far") && marks.Length != 0 && near == 0 && At(evt.Initiator, "main") || Is("marks-pair") && marks.Length == 1 && near == 1 || Is("marks-stale") && foe && Units.ContainsKey("t-dead") && marks.Length == 0) Extra(evt, evt.Target.Stats.AC, Is("marks-pair") ? 2 : -2, null);
        }
        public void OnEventDidTrigger(RuleCalculateAC evt) { }
        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt) { if (Is("mastery-early") && evt.AttackWithWeapon != null && evt.AttackWithWeapon.IsCharge) evt.AddBonusDamage(4); if (Is("horse-more") && At(evt.Initiator, "secondMount") && evt.AttackWithWeapon != null && Marks(evt.AttackWithWeapon.Target).Length != 0) Extra(evt, evt.Initiator.Stats.AdditionalDamage, 12, null); if (Is("marks-pet") && At(evt.Initiator, "secondMount") && evt.AttackWithWeapon != null) Extra(evt, evt.Initiator.Stats.AdditionalDamage, 12, Units["second"].Descriptor.Progression.Features.RawFacts.First(f => names[f.Blueprint] == "CavalierChallengeFeature")); }
        public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }
        public void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            var attack = evt.RuleAttackWithWeapon; if (attack == null) return;
            if (Is("outflank-late") && At(evt.Initiator, "owner")) { late = true; foreach (var feat in Units["rider"].Descriptor.Progression.Features.RawFacts.Where(f => names[f.Blueprint] == "Outflank").ToArray()) Units["rider"].Descriptor.Progression.Features.RemoveFact(feat); }
            // The Cockatrice stands aside: 50 degrees from the owner and less than 135 from anybody.
            if (Is("second-aside") && At(evt.Initiator, "owner") && Units["second"].Descriptor.Progression.Features.RawFacts.Any(f => names[f.Blueprint] == "Outflank"))
            {
                UnityEngine.Vector3 f = evt.Target.Position, o = evt.Initiator.Position; double turn = Math.Atan2(o.z - f.z, o.x - f.x) + 85 * Math.PI / 180; Field(Units["second"], "m_Position", new UnityEngine.Vector3(f.x + 1.75f * (float)Math.Cos(turn), 0f, f.z + 1.75f * (float)Math.Sin(turn)));
            }
            if (Is("sword-stays") && At(evt.Initiator, "second") && !Riding("second") || Is("sword-spreads") && At(evt.Initiator, "main")) if (Marks(evt.Target).Any(b => b.Context.MaybeCaster == Units["second"])) Extra(evt, evt.Initiator.Stats.AdditionalAttackBonus, 4, null);
            if (!At(evt.Initiator, "rider")) return;
            if (Is("banner-more") && attack.IsCharge && !attack.IsFirstAttack) evt.AddTemporaryModifier(evt.Initiator.Stats.AdditionalAttackBonus.AddModifier(4, (Fact)null, "defect", ModifierDescriptor.Morale)); if (Is("pounce-less") && attack.IsCharge) Extra(evt, evt.Initiator.Stats.AdditionalAttackBonus, -1, null);
            if (Is("pounce-all") && attack.IsCharge && !attack.IsFirstAttack || Is("charge-lasts") && OrderStubs.TurnBased && !attack.IsCharge) Extra(evt, evt.Initiator.Stats.AdditionalAttackBonus, 2, null);
        }
        public void OnEventDidTrigger(RuleAttackRoll evt)
        {
            bool reaction = evt.RuleAttackWithWeapon != null && evt.RuleAttackWithWeapon.IsAttackOfOpportunity; var state = evt.Initiator.CombatState;
            if (Is("guard-twice") && reaction && At(evt.Initiator, "t-guard") && !again) { again = true; state.AttackOfOpportunityCount = 2; state.AttackOfOpportunity(evt.Target, false); }
            // Nobody asks the rider for the owner's critical hit, only for the answer to it.
            if (Is("outflank-late") && reaction && At(evt.Initiator, "second") && late) Units["rider"].CombatState.AttackOfOpportunity(evt.Target, false);
            if (Is("guard-free") && At(evt.Target, "riderMount") && Held(Units["rider"], "MountedCombatOwed") != null) Held(Units["rider"], "MountedCombatOwed").Remove();
            if (!evt.IsCriticalConfirmed) return; var foe = evt.Target; var own = Units.ContainsKey("second") ? Units["second"] : null;
            if (Is("glory-self") && reaction && evt.Initiator == own && !again || Is("outflank-too") && At(evt.Initiator, "owner") && own.Descriptor.Progression.Features.RawFacts.Any(f => names[f.Blueprint] == "Outflank")) { again = true; own.CombatState.AttackOfOpportunity(foe, false); }
            // The other Cockatrice spends a second opportunity on the critical hit of an answer.
            if (Is("answer-double") && reaction && At(evt.Initiator, "second") && !again) { again = true; Units["rider"].CombatState.AttackOfOpportunity(foe, false); }
            if (Is("ally-loop") && reaction && At(evt.Initiator, "owner") && !again) { again = true; Units["rider"].CombatState.AttackOfOpportunity(foe, false); }
            if (Is("immune-ignored") && At(evt.Initiator, "main")) ((sbyte[])Get(foe.Descriptor.State, "m_Conditions"))[(int)UnitCondition.ImmuneToAttackOfOpportunity] = 0;
        }
        public void HandleBuffDidAdded(Buff buff) { }
        // Behind the product's back: a share still running would give a feat lost otherwise again.
        static void Quietly(Action change) { var mutating = Integration("CavalierTacticianService").GetField("Mutating", F); mutating.SetValue(null, true); try { change(); } finally { mutating.SetValue(null, false); } }
        static void Forget(UnitEntityData unit) { Quietly(() => { foreach (var feat in unit.Descriptor.Progression.Features.RawFacts.Where(f => names[f.Blueprint] == "ShakeItOff").ToArray()) unit.Descriptor.Progression.Features.RemoveFact(feat); }); }
        // The share stands as a buff on the caster's horse and its feat never came.
        // Before the last critical hit of glory-pair: a feat that is held and keeps silent, without its native component listening any more.
        public void Silence(string step) { if (step == "crit-both" && (Is("outflank-silent") || Is("seize-silent"))) foreach (string name in new[] { "rider", "second" }) foreach (var feat in Units[name].Descriptor.Progression.Features.RawFacts.Where(f => ReferenceEquals(f.Blueprint, cockatriceNatives.ById[Is("seize-silent") ? "1191ef3065e6f8e4f9fbe1b7e3c0f760" : "422dab7309e1ad343935f33a4d6e9f11"])).ToArray()) feat.TurnOff(true); }
        public void Hollow() { if (Is("share-hollow")) Forget(Units["riderMount"]); }
        public void HandleBuffDidRemoved(Buff buff)
        {
            string name = names[buff.Blueprint]; var unit = buff.Owner.Unit;
            if (Is("rush-stays") && name == "CavalierFlameRushBuff") Units["riderMount"].Stats.Speed.AddModifier(10, (Fact)null, "defect", ModifierDescriptor.UntypedStackable);
            if (Is("control-keeps") && At(unit, "main") && name.StartsWith("CavalierTacticianShare")) unit.Descriptor.Progression.Features.AddFeature((BlueprintFeature)cockatriceNatives.ById["1a8149c09e0bdfc48a305ee6ac3729a8"]);
            if ((Is("share-renews") && At(unit, "owner") || Is("share-renews-own") && At(unit, "rider") && At(buff.Context.MaybeCaster, "second")) && name.StartsWith("CavalierTacticianShare")) { var own = (BlueprintFeature)unit.Descriptor.Progression.Features.RawFacts.First(f => names[f.Blueprint] == "ShakeItOff").Blueprint; Forget(unit); Quietly(() => unit.Descriptor.Progression.Features.AddFeature(own)); }
            if ((Is("share-drops-all") && At(unit, "ownerMount") && At(buff.Context.MaybeCaster, "second") || Is("share-takes-own") && At(unit, "owner")) && name.StartsWith("CavalierTacticianShare")) Forget(unit);
        }
        public void HandleUnitLifeStateChanged(UnitEntityData unit, UnitLifeState previous) { if (Is("marks-fall") && !unit.Descriptor.State.IsConscious && At(unit, "second")) foreach (var mark in Marks(Units["t-foe"]).Where(b => b.Context.MaybeCaster == unit)) mark.Remove(); }
        public void HandleNewCombatRound(UnitEntityData unit) { if (Is("rush-twice") && At(unit, "rider") && ++rounds == 2) unit.Descriptor.Buffs.AddBuff((BlueprintBuff)cockatriceNatives.ById[(string)Invoke(K("KingmakerMountedCombat.Domain.CavalierBlueprintIds"), "Guid", "Order.Flame.RushBuff")], unit, TimeSpan.FromSeconds(12)); }
    }

    sealed partial class OrderPlay
    {
        bool coupled;
        string Capstone(string name) { return plan["actors"][name]["archetype"] == null ? "SupremeCharge.Feature" : "TransfixingCharge.Feature"; }
        // A hire may lie dying (native AllowDyingCondition of every player character); his pet falls with him or dies.
        void Recruit(UnitEntityData unit) { OrderStubs.Party.Add(unit); unit.Descriptor.State.AllowDyingCondition.Retain(); var picks = typeof(UnitProgressionData).GetField("m_Selections", F); picks.SetValue(unit.Descriptor.Progression, Activator.CreateInstance(picks.FieldType)); }
        // The second pair stands in the product's own registry beside the first one's.
        void Couple(bool on)
        {
            coupled = on; object service = Bridge("Service").GetValue(null); if (service == null) return;
            var actors = (System.Collections.IDictionary)Get(Get(service, "Ownership"), "actors"); var owners = (System.Collections.IList)Get(Get(service, "Ownership"), "owners"); UnitEntityData rider = units["second"], mount = units["secondMount"]; Func<UnitEntityData, string> key = u => new Guid(u.UniqueId).ToString("N");
            if (!on) { owners.Remove(actors[key(rider)]); actors.Remove(key(rider)); actors.Remove(key(mount)); return; }
            object own = Blank(service.GetType()), runtime = Blank(service.GetType().GetField("runtime", F).FieldType), state = Blank(service.GetType().GetField("coordinator", F).FieldType);
            CavalierChassisProbe.Put(runtime, "rider", rider); CavalierChassisProbe.Put(runtime, "mount", mount); CavalierChassisProbe.Put(own, "runtime", runtime); CavalierChassisProbe.Put(own, "Ownership", Get(service, "Ownership"));
            CavalierChassisProbe.Put(state, "State", Enum.Parse(K("KingmakerMountedCombat.Domain.RelationshipState"), "Mounted")); CavalierChassisProbe.Put(own, "coordinator", state);
            object owner = Activator.CreateInstance(actors.GetType().GetGenericArguments()[1], F, null, new object[] { null, null, rider, mount, key(rider), key(mount), 2L, own, (Func<bool>)(() => false), (Func<bool>)(() => true), (Func<bool>)(() => true), null }, null);
            // As MountedPairRegistry.TryReserve does: the owner is in the index and in the list of owners, under the ids of the index.
            actors.Add(key(rider), owner); actors.Add(key(mount), owner); owners.Add(owner);
        }
        // The rest of a charge with Pounce, on its one command, which ends once.
        void Pounce(Order order) { while (order.Index < order.Count) { Pass(0.6); Strike(order); } Phase(order.Command, false, UnitCommand.ResultType.Success); }
        // The ability of a mounted charge: it starts, acts and ends at once and pays the whole full-round action (the move action is written in turn-based
        // combat only); the order it gave pays nothing (native IgnoreCooldown). "late" lets that order begin a second afterwards.
        void Ordered(UnitUseAbility shell, UnitCommand order)
        {
            Phase(shell, true, UnitCommand.ResultType.None); Act(shell, UnitCommand.ResultType.Success); var c = shell.Executor.CombatState.Cooldown; if (orderFault != "shell-free") { c.StandardAction = 6f; if (OrderStubs.TurnBased && orderFault != "charge-short") c.MoveAction = 3f; }
            Phase(shell, false, UnitCommand.ResultType.Success); if (orderFault != "shell-free" && orderFault != "shell-twice") order.IgnoreCooldown(); traceType.GetMethod("Flush", F).Invoke(trace, null); if (orderFault == "charge-late") Pass(1);
        }
        // The fighter of the foundation holds a rapier.
        ItemEntityWeapon Rapier() { var rapier = Make("StandardRapier", 18); CavalierChassisProbe.Put(rapier.Blueprint.Type, "Category", WeaponCategory.Rapier); CavalierChassisProbe.Put(rapier.Blueprint.Type, "m_BaseDamage", new DiceFormula(1, DiceType.D6)); return rapier; }
        // The ordinary control as the fixture records it before the plan and after it: what he holds of features, in their order.
        JObject Control()
        {
            var held = units["main"].Descriptor.Progression.Features.RawFacts.Select(f => names[f.Blueprint]).OrderBy(n => n, StringComparer.Ordinal).ToArray();
            return new JObject { { "id", units["main"].UniqueId }, { "hasPet", false }, { "cavalierLevel", 0 }, { "featureCount", held.Length }, { "features", new JArray(held) }, { "featureIdentities", new JArray(held.Select(n => "offline|1||" + n).ToArray()) } };
        }
        // Which instance of a feature the unit holds, as the engine's wait records it.
        void Instance(JObject step, string on, JObject result)
        {
            if ((string)step["for"] != "fact" || step["caster"] != null) return; var fact = (BlueprintFact)Print(step["fact"]); var d = units[on].Descriptor;
            result["instance"] = Id(fact is BlueprintFeature ? d.Progression.Features.RawFacts.FirstOrDefault(f => ReferenceEquals(f.Blueprint, fact)) : d.Buffs.RawFacts.FirstOrDefault(f => ReferenceEquals(f.Blueprint, fact)));
        }
        bool Feature(JObject step, string on)
        {
            var features = units[on].Descriptor.Progression.Features; var given = step["fact"] == null ? null : Print(step["fact"]) as BlueprintFeature; if (given != null) { features.AddFeature(given); return true; }
            if (step["remove"] == null) return false; features.RemoveFact((BlueprintFeature)Print(step["remove"])); return true;
        }
        // The one weapon of these plans that is not the longsword everybody holds.
        void Arm(UnitEntityData unit, string item)
        {
            if (!item.StartsWith("f28f6031")) { if (item.StartsWith("6fd0a849")) OrderStubs.Hands[unit] = Make("StandardLongsword", 19); return; }
            var spear = Make("StandardLongspear", 20); CavalierChassisProbe.Put(spear.Blueprint.Type, "Category", WeaponCategory.Longspear); CavalierChassisProbe.Put(spear.Blueprint.Type, "m_AttackRange", new Kingmaker.Utility.Feet(10f)); CavalierChassisProbe.Put(spear.Blueprint.Type, "m_CriticalModifier", DamageCriticalModifierType.X3); OrderStubs.Hands[unit] = spear;
        }
        // A mounted charge whose refusal is declared: the product's own policy on the places of the line, the landing point as its geometry has it.
        bool Refused(JObject step, JObject result)
        {
            if ((bool?)step["refuse"] != true) return false;
            var mount = units["riderMount"]; var target = units[(string)step["target"]]; float apart = Ground.Apart(mount, target), bodies = OrderStubs.Bodies[mount.View] + OrderStubs.Bodies[target.View], part = (bodies + Ground.Arm(units["rider"])) / apart; var landing = new UnityEngine.Vector3(target.Position.x + (mount.Position.x - target.Position.x) * part, 0f, target.Position.z + (mount.Position.z - target.Position.z) * part);
            object request = Activator.CreateInstance(K("KingmakerMountedCombat.Domain.MountedChargeRequest")); foreach (string yes in new[] { "FeatureEnabled", "RelationshipMounted", "ExactPair", "RiderDirectlyControllable", "InCombat", "TargetValid", "TargetVisible", "TargetHostile", "TargetAttackable", "WeaponPresent", "MountCommandsIdle", "RiderCanActInCombat", "StraightRoute" }) CavalierChassisProbe.Field(request, yes, true);
            float range = (float)Invoke(K("KingmakerMountedCombat.Integration.MountedChargeGeometry"), "MaximumRange", mount); CavalierChassisProbe.Field(request, "TurnBased", OrderStubs.TurnBased); CavalierChassisProbe.Field(request, "RiderTurn", true); CavalierChassisProbe.Field(request, "TurnActingOrPreparing", true); CavalierChassisProbe.Field(request, "Distance", apart); CavalierChassisProbe.Field(request, "MinimumRange", 3.048f + bodies); CavalierChassisProbe.Field(request, "MaximumRange", range);
            CavalierChassisProbe.Field(request, "RiderStandardCooldown", units["rider"].CombatState.Cooldown.StandardAction); CavalierChassisProbe.Field(request, "LandingBlocked", units.Values.Any(u => field.Contains(u) && u != mount && u != units["rider"] && u != target && Ground.Apart(u.Position, landing) < (OrderStubs.Bodies[mount.View] + OrderStubs.Bodies[u.View]) * 0.8f));
            if ((string)plan["name"] == "flame-barrier") CavalierChassisProbe.Field(request, "StraightRoute", Ground.Sees(mount.Position, target.Position));
            object said = Invoke(K("KingmakerMountedCombat.Domain.MountedChargePolicy"), "Evaluate", request); if ((bool)Get(said, "IsAllowed")) throw new InvalidOperationException("Step " + step["id"] + ": the charge was allowed");
            result["mounted"] = true; result["policy"] = (string)Get(said, "Reason"); result["distance"] = apart; result["range"] = range; result["admissions"] = 0; result["attacks"] = 0; result["acted"] = false; return true;
        }
        bool Chose(string name, int from, int to, string feat) { var all = plan["actors"][name]["choices"] as JObject; return all != null && all.Properties().Any(p => int.Parse(p.Name) >= from && int.Parse(p.Name) <= to && ((JObject)p.Value).Properties().Any(c => ((string)c.Value).StartsWith(feat))); }
        // The product's own defense of a mount, for the one ridden here: its service sees this pair at the native attack roll.
        void Guarded()
        {
            if ((string)plan["name"] != "paw-reaction") return;
            object pair = Blank(Integration("MountedPairServices")), world = Get(reactions, "world"); CavalierChassisProbe.Field(pair, "Relationship", Bridge("Service").GetValue(null)); var pairs = (System.Collections.IList)Get(world, "pairs"); pairs.Clear(); pairs.Add(pair); SetMember(reactions, "logger", Recorder()); Bridge("Defense").SetValue(null, reactions);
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
