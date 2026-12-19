using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Combat;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Newtonsoft.Json.Linq;

// What the Sprint 06 plans need of CavalierOrderWorld beside the Sprint 05 ones. Real here as there: the Orders of the Shroud and the Paw on live
// facts; the undead type, damage reduction, size change, tripping bite and reaction toggle as native components; the native saving throw with the
// product's patch, trip check, opportunity attack and reaction debt with its buffs and its payment at the native start of a turn. Stubbed: the
// skeleton and the Riding Dog are built here in the shape of their blueprints, places stay points on a line, and a retraining replaces the facts
// and the companion without the native builder.
public static partial class CavalierChassisProbe
{
    static readonly string[] reactionKinds = { "Spent", "Owed", "Window" };
    static readonly string[] reactionGuids = { null, "0bd7e3926c5f41a8b164d8f3e27a9c50", "c2a65f18d7e3490bb8f4167e0a3dc952" };
    static object reactions;

    // ---- native content in the shape of its 2.1.7b blueprints
    static BlueprintFeature Trait(Natives n, string guid, string name, params BlueprintComponent[] parts) { var trait = New<BlueprintFeature>(name); trait.Ranks = 1; trait.ComponentsArray = parts; n.Add(guid, trait); return trait; }
    static BlueprintComponent Resists(int value, DamageAlignment? alignment)
    {
        var part = New<AddDamageResistancePhysical>("$AddDamageResistance"); part.Value = value; part.Pool = 12;
        if (alignment.HasValue) { part.BypassedByAlignment = true; part.Alignment = alignment.Value; } else { part.BypassedByForm = true; part.Form = PhysicalDamageForm.Bludgeoning; }
        return part;
    }
    static void SixthEffects(Natives n)
    {
        var undead = Trait(n, "734a29b693e9ec346ba2951b27987e33", "UndeadType");
        object mechanics = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(SystemMechanicsRoot)); Field(mechanics, "UndeadType", undead); Field(CockatriceStubs.Root, "SystemMechanics", mechanics);
        Trait(n, "fc7534e93c85c5344841bcfacb565e32", "DRBludgeoning5", Resists(5, null)); Trait(n, "f0937c058e82a2146adadff86887f014", "DREvil10", Resists(10, DamageAlignment.Evil)); Trait(n, "e19200a99d215074c935cb04175c5665", "DRGood10", Resists(10, DamageAlignment.Good));
        var bite = New<ManeuverOnAttack>("$ManeuverOnAttack"); bite.Category = WeaponCategory.Bite; bite.Maneuver = CombatManeuver.Trip; Trait(n, "f957b4444b6fb404e84ae2a5765797bb", "TrippingBite", bite);
        var larger = New<ChangeUnitSize>("$ChangeUnitSize"); larger.SizeDelta = 1; var enlarged = New<BlueprintBuff>("EnlargePersonBuff"); enlarged.ComponentsArray = new BlueprintComponent[] { larger }; n.Add("4f139d125bb602f48bfaec3d3e1937cb", enlarged);
        var dazzled = New<BlueprintBuff>("DazzledBuff"); dazzled.ComponentsArray = new BlueprintComponent[0]; n.Add("df6d1025da07524429afbae248845ecc", dazzled);
        Spell(n, "f0f8e5b9808f44e4eadd22b138131d52", "Flare", SpellDescriptor.Blindness, SavingThrowType.Fortitude, Action<ContextActionConditionalSaved>("$FlareSaved", a => { a.Succeed = List(); a.Failed = List(Suffer(dazzled, 10)); }));
        var chained = New<BlueprintBuff>("ChainsOfLightBuff"); chained.ComponentsArray = new BlueprintComponent[0]; n.Add("22bd98f652e9ca14d9930392023d6463", chained);
        Spell(n, "f8cea58227f59c64399044a82c9735c4", "ChainsOfLight", SpellDescriptor.Paralysis, SavingThrowType.Reflex, Action<ContextActionConditionalSaved>("$ChainsSaved", a => { a.Succeed = List(); a.Failed = List(Suffer(chained, 5)); }));
    }

    // ---- what an unloaded world answers
    public static bool SixthFactName(Fact __instance, ref string __result) { string name = names.TryGetValue(__instance.Blueprint, out name) ? name : "fact"; __result = name.StartsWith("CavalierPawWard") && name.EndsWith("Buff") ? "Danger Ward: " + name.Substring(15, name.Length - 19) : name; return false; }
    public static Kingmaker.EntitySystem.Persistence.LoadingProcess NotLoading() { return null; }
    // The product's SetBuff names a refused buff by its engine name, which cannot be compiled here: the same state change without that warning.
    public static bool ReactionBuff(object service, UnitEntityData rider, BlueprintBuff blueprint, bool present, bool wanted, TimeSpan? duration)
    {
        if (present == wanted) return true;
        if (!wanted) { rider.Descriptor.Buffs.RemoveFact(blueprint); return true; }
        var applied = rider.Descriptor.Buffs.AddBuff(blueprint, rider, duration); if (applied != null) applied.IsNotDispelable = true; return applied != null;
    }
    static Type Integration(string name) { return K("KingmakerMountedCombat.Integration." + name); }

    // The product's reaction service over its three state buffs, and its patch of the native saving throw, as production installs them.
    static void SixthStart(Game game, HarmonyInstance harmony, Action<MethodBase> calls, Func<string, HarmonyMethod> hook)
    {
        Field(game, "m_GameModes", Activator.CreateInstance(typeof(Game).GetField("m_GameModes", F).FieldType));
        orderCalls["MountedCombatDefenseService.SetBuff"] = typeof(CavalierChassisProbe).GetMethod("ReactionBuff", F); orderCalls["LoadingProcess.get_Instance"] = typeof(CavalierChassisProbe).GetMethod("NotLoading", F);
        Type service = Integration("MountedCombatDefenseService"); foreach (string caller in new[] { "Apply", "HandleUnitLeaveCombat" }) calls(service.GetMethod(caller, F));
        calls(Integration("CavalierSaveReroll").GetMethod("Statistic", F)); calls(Integration("CavalierSaveReroll").GetMethod("Reroll", F));
        harmony.Patch(typeof(RuleSavingThrow).GetMethod("OnTrigger", F), null, null, hook("CavalierSaveTranspiler"));
        harmony.Patch(Integration("MountedChargeGeometry").GetMethod("WithinStrikeReach", F), new HarmonyMethod(typeof(CockatriceStubs).GetMethod("True", F)), null, null);
        harmony.Patch(typeof(UnitEntityData).GetMethod("get_CharacterName", F), new HarmonyMethod(typeof(CockatriceStubs).GetMethod("Words", F)), null, null);
    }
    static void SixthService(Natives n)
    {
        reactions = Blank(Integration("MountedCombatDefenseService")); object companions = Blank(Integration("HorseCompanionBlueprintService"));
        for (int i = 0; i < reactionKinds.Length; i++)
        {
            var buff = New<BlueprintBuff>("MountedCombat" + reactionKinds[i] + "Buff"); buff.Stacking = StackingType.Replace; buff.ComponentsArray = new BlueprintComponent[0]; buff.AssetGuid = reactionGuids[i] ?? "offline"; Field(companions, "mountedCombat" + reactionKinds[i] + "Buff", buff);
        }
        Field(companions, "mountedCombatFeature", n.MountedFeats[0]); object turns = Blank(Integration("UnifiedMountedTurnCoordinator")); Type kept = null; for (Type t = turns.GetType(); t != null && kept == null; t = t.BaseType) { var f = t.GetField("participants", F); if (f != null) kept = f.FieldType; }
        Field(turns, "participants", Activator.CreateInstance(kept)); object world = Blank(Integration("MountedWorldService")); CavalierChassisProbe.Put(world, "UnifiedTurn", turns); Field(world, "pairs", Activator.CreateInstance(world.GetType().GetField("pairs", F).FieldType));
        Field(reactions, "world", world); Field(reactions, "blueprints", companions); Field(reactions, "restorationPending", (Func<bool>)(() => false)); CavalierChassisProbe.Put(reactions, "Enabled", true);
        Integration("MountedCombatDefenseService").GetProperty("Current", F).GetSetMethod(true).Invoke(null, new[] { reactions }); EventBus.Subscribe(reactions);
    }
    static void SixthStop() { if (reactions == null) return; EventBus.Unsubscribe(reactions); Integration("MountedCombatDefenseService").GetProperty("Current", F).GetSetMethod(true).Invoke(null, new object[] { null }); reactions = null; }
    static object Blank(Type type) { return System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type); }

    sealed partial class OrderPlay
    {
        // The pair as its bond and race make it, before any feature is learned.
        void Breed(string name, JToken spec)
        {
            if ((string)spec["race"] == "halfling") Field(units[name].Descriptor.State, "m_Size", Size.Small);
            units[name + "Mount"].Descriptor.Blueprint.AssetGuid = (string)Integration("HorseCompanionBlueprintService").GetField((string)spec["mount"] == "RidingDog" ? "RidingDogUnitGuid" : "UnitGuid", F).GetRawConstantValue();
            if ((string)spec["mount"] != "RidingDog") { Field(units[name + "Mount"].Descriptor.State, "m_Size", Size.Large); return; }
            var dog = units[name + "Mount"]; OrderStubs.Bodies[dog.View] = 0.7f; dog.Descriptor.Progression.Features.AddFeature((BlueprintFeature)Print("f957b4444b6fb404e84ae2a5765797bb"));
            var bite = Make("WolfBite", 20); CavalierChassisProbe.Put(bite.Blueprint.Type, "Category", WeaponCategory.Bite); OrderStubs.Hands[dog] = bite; dog.Stats.BaseAttackBonus.BaseValue = 9;
        }
        // A stock hostile: the unarmed skeleton is undead and resists all but blunt weapons. Its declared facts are features or abilities.
        void Furnish(UnitEntityData unit, JObject spec, JArray features)
        {
            var d = unit.Descriptor;
            var traits = (string)spec["blueprint"] == "63276a7a516ffbf4abc8b94d0874200a" ? new[] { "734a29b693e9ec346ba2951b27987e33", "fc7534e93c85c5344841bcfacb565e32" } : new string[0];
            if (traits.Length != 0) { var claw = Make("Claw1d4", 20); CavalierChassisProbe.Put(claw.Blueprint.Type, "m_BaseDamage", new DiceFormula(1, DiceType.D4)); OrderStubs.Hands[unit] = claw; }
            foreach (string guid in traits) d.Progression.Features.AddFeature((BlueprintFeature)Print(guid));
            foreach (var fact in spec["facts"] as JArray ?? new JArray()) { var blueprint = (BlueprintFact)Print(fact); var trait = blueprint as BlueprintFeature; if (trait != null) d.Progression.Features.AddFeature(trait); else d.Abilities.AddFact(blueprint, null); }
            foreach (var stat in (spec["stats"] as JObject ?? new JObject()).Properties()) unit.Stats.GetStat((StatType)Enum.Parse(typeof(StatType), stat.Name)).AddModifier((int)stat.Value, (Fact)null, null, ModifierDescriptor.UntypedStackable);
            foreach (var feature in d.Progression.Features.Enumerable) features.Add(names[feature.Blueprint] + ":" + feature.Blueprint.AssetGuid);
        }
        void Switch(JObject step, JObject result)
        {
            var blueprint = (BlueprintActivatableAbility)Print(step["ability"]); var own = units[(string)step["actor"]].Descriptor.ActivatableAbilities.Enumerable.SingleOrDefault(a => ReferenceEquals(a.Blueprint, blueprint)); bool on = (bool)step["on"];
            result["ability"] = blueprint.AssetGuid; result["held"] = own != null;
            if (own != null) { result["was"] = own.IsOn; own.IsOn = on; if (own.IsRunning != on) CavalierChassisProbe.Put(own, "IsRunning", on); }
            result["acted"] = own != null && own.IsOn == on;
        }
        // The product's own free place on the line: within the first band, and within the second as far as a line allows.
        float Beside(JObject step, UnitEntityData moving)
        {
            float of = units[(string)step["of"]].Position.x, min = (float)step["min"], max = (float)step["max"]; if (step["beside"] == null) return of + max - 0.1f;
            float by = units[(string)step["beside"]].Position.x, least = (float)step["least"], most = (float)step["most"];
            foreach (bool whole in new[] { true, false }) for (float at = of - max + 0.05f; at < of + max; at += 0.1f) { float first = Math.Abs(at - of), second = Math.Abs(at - by); if (second <= most && (!whole || first >= min && second >= least) && (whole || first > 0.4f && second > 0.4f)) return at; }
            throw new InvalidOperationException("No place for " + step["id"]);
        }
        // An ordinary opportunity attack of the unit's own, outside any ability of this mod.
        void Opportunity(string by, string at, JObject result)
        {
            int since = Events.Count; Frame(); result["reactions"] = units[by].CombatState.AttackOfOpportunityCount; bool asked = units[by].CombatState.AttackOfOpportunity(units[at], false); Pass(0.5);
            result["attacks"] = Events.Skip(since).Count(e => (string)e["k"] == "attack" && (string)e["by"] == by); result["acted"] = asked && (int)result["attacks"] != 0;
        }
        // The companion's own part of a maintained order, after its rider's full attack.
        Order biting;
        void Bite()
        {
            if (biting != null)
            {
                if ((game.Player.GameTime - biting.Started).TotalSeconds < Strikes) return;
                Strike(biting); Phase(biting.Command, false, UnitCommand.ResultType.Success); biting = null; return;
            }
            if (holding == null || held == null || held.Actor != units["rider"] || held.Index < held.Count || units["riderMount"].CombatState.Cooldown.StandardAction > 0f) return;
            biting = Begin("riderMount", holding, false, new JObject());
        }
        // The native preparation of a turn: cooldowns cleared, then everyone who waits for a new round is told.
        void Prepare(UnitEntityData unit) { EventBus.RaiseEvent<IUnitNewCombatRoundHandler>(h => h.HandleNewCombatRound(unit)); }
        // A retraining: every feature, ability and toggle of the class goes, the companion leaves, and the new build is learned from level 1.
        void Retrain(JObject step, JObject result)
        {
            string name = (string)step["actor"]; var unit = units[name]; var d = unit.Descriptor; var old = units[name + "Mount"]; int to = d.Progression.CharacterLevel;
            foreach (var feature in d.Progression.Features.RawFacts.ToArray()) if (orderFault != "grant-kept" || names[feature.Blueprint] != "CavalierPawWardFeature") d.Progression.Features.RemoveFact(feature);
            foreach (var resource in d.Resources.PersistantResources.ToArray()) d.Resources.Remove(resource.Blueprint);
            field.Remove(old); game.State.Units.All.Remove(old); SetMember(old, "HoldingState", null); units.Remove(name + "Mount");
            var rebuilt = (JObject)step.DeepClone(); plan["actors"][name] = rebuilt; rebuilt["race"] = "halfling"; Add(name + "Mount", 0.9f, unit.Position.x, 0, 9000 + units.Count); units[name + "Mount"].Stats.Strength.BaseValue = 18; Breed(name, rebuilt); Grow(name, 0, 1); Rest(name); Grow(name, 1, to);
            result["mount"] = new JArray(old.UniqueId, units[name + "Mount"].UniqueId);
        }
    }
}
