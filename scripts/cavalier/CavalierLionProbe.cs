using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Combat;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using Kingmaker.UnitLogic.Mechanics.Properties;
using Kingmaker.Utility;
using Kingmaker.View;
using Newtonsoft.Json;
using TurnBased.Controllers;

// Stand-ins, for a PC without Call of the Wild, for the parts of it that the Lion looks for by name. What that mod itself does with them is judged only
// with its real classes (CavalierLionWild.cs).
namespace CallOfTheWild.BuffMechanics
{
    public class UnitPartBuffSuppressSaved : Kingmaker.UnitLogic.UnitPart
    {
        private List<SpellDescriptor> m_SpellDescriptors = new List<SpellDescriptor>();
        private List<BlueprintBuff> m_Buffs = new List<BlueprintBuff>();
        private List<SpellSchool> m_SpellSchools = new List<SpellSchool>();
        public void Hold(SpellDescriptor[] kinds, SpellSchool[] schools, BlueprintBuff[] buffs) { m_SpellDescriptors.Clear(); m_SpellDescriptors.AddRange(kinds); m_SpellSchools.Clear(); m_SpellSchools.AddRange(schools); m_Buffs.Clear(); m_Buffs.AddRange(buffs); }
        // As a version of that mod with other members would look.
        public void Unreadable() { m_Buffs = null; }
    }
}
namespace CallOfTheWild.NewMechanics
{
    public class RemoveShieldACBonus : BlueprintComponent { }
}

// Cavalier Sprint 05B, Order of the Lion, on the compiled product. The product's registered blueprints and components run on the genuine
// native rulebook, event bus, fact and buff collections, buff clock, stats, resources and saving throw, armor class and d20 rules. Only
// what needs a loaded world is stubbed, each stub named below. Offline evidence only.
public static partial class CavalierLionProbe
{
    const BindingFlags F = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    static object pairs;
    static int passed;
    static readonly List<string> failures = new List<string>();
    static Assembly kmc;
    static void Check(bool ok, string text) { if (ok) { passed++; Console.WriteLine("    PASS " + text); } else { failures.Add(text); Console.WriteLine("    FAIL " + text); } }
    static Type K(string name) { return kmc.GetType("KingmakerMountedCombat." + name, true); }
    static T Blank<T>() { return (T)FormatterServices.GetUninitializedObject(typeof(T)); }
    static FieldInfo Field(Type type, string name)
    {
        for (; type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, F | BindingFlags.DeclaredOnly) ?? type.GetField("<" + name + ">k__BackingField", F | BindingFlags.DeclaredOnly);
            if (field != null) return field;
        }
        throw new MissingFieldException(name);
    }
    static void Set(object obj, string name, object value) { Field(obj.GetType(), name).SetValue(obj, value); }
    static object Get(object obj, string name)
    {
        for (Type t = obj.GetType(); t != null; t = t.BaseType)
        {
            PropertyInfo property = t.GetProperty(name, F | BindingFlags.DeclaredOnly);
            if (property != null) return property.GetValue(obj, null);
        }
        return Field(obj.GetType(), name).GetValue(obj);
    }
    // The chassis probe's private native library and registration helpers.
    static object Chassis(string method, params object[] args)
    {
        MethodInfo found = typeof(CavalierChassisProbe).GetMethods(F).Single(m => m.Name == method && !m.IsGenericMethodDefinition && m.GetParameters().Length == args.Length);
        try { return found.Invoke(null, args); } catch (TargetInvocationException error) { throw error.InnerException; }
    }
    static T New<T>(string name) where T : class { return (T)Chassis("NewNative", typeof(T), name); }

    // ---- stubs: what an unloaded world cannot answer ----
    static readonly HashSet<object> enemies = new HashSet<object>(), walled = new HashSet<object>();
    static readonly Dictionary<object, float> bodies = new Dictionary<object, float>();
    static readonly Dictionary<object, UnitEntityData> riding = new Dictionary<object, UnitEntityData>();
    static readonly List<string> logged = new List<string>();
    static readonly Queue<int> dice = new Queue<int>();
    static Dictionary<object, string> objectNames;
    static int rolled;
    static bool flat, turnBased;
    static UnitEntityData turnOf;
    static TimeSpan turnStart;
    public static bool Skip() { return false; }
    public static bool No(ref bool __result) { __result = false; return false; }
    public static bool Standard(ref StatsAdjustmentsType __result) { __result = difficulty; return false; }
    public static bool FactName(ref string __result) { __result = "fact"; return false; }
    public static bool NameOfFact(Fact __instance, ref string __result) { if (__instance.Blueprint == null || !objectNames.TryGetValue(__instance.Blueprint, out __result)) __result = "fact"; return false; }
    // The native AddModifier overload that takes a component reads the component's name, an engine call that cannot even be compiled
    // here: in each method that calls it, that one call goes to Named, which runs the native overload that takes the name itself.
    public static ModifiableValue.Modifier Named(ModifiableValue stat, int value, GameLogicComponent source, ModifierDescriptor desc)
    {
        string name; objectNames.TryGetValue(source ?? (object)"", out name);
        return stat.AddModifier(value, ReferenceEquals(source, null) ? null : source.Fact, name, desc);
    }
    static readonly MethodInfo byComponent = typeof(ModifiableValue).GetMethod("AddModifier", new[] { typeof(int), typeof(GameLogicComponent), typeof(ModifierDescriptor) });
    public static IEnumerable<HarmonyLib.CodeInstruction> NamedCalls(IEnumerable<HarmonyLib.CodeInstruction> instructions)
    {
        foreach (HarmonyLib.CodeInstruction instruction in instructions)
        {
            if (Equals(instruction.operand, byComponent)) { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierLionProbe).GetMethod("Named", F); renamed++; }
            yield return instruction;
        }
    }
    static int renamed;
    // Native ActionList.Run and ConditionsChecker.Check name a failing element with an engine call in their fault handlers, so they cannot
    // be compiled here: each native method that calls them calls these instead. They run the same elements in the same order; a fault ends the
    // test. Applying a buff (whose own fault text names a blueprint) goes straight to the native AddBuff; a random choice is the test's.
    static int chosen;
    public static void RunList(ActionList list)
    {
        MechanicsContext.Data scope = ElementsContext.GetData<MechanicsContext.Data>();
        foreach (GameAction action in list.Actions)
        {
            var apply = action as ContextActionApplyBuff; var random = action as ContextActionRandomize;
            if (apply != null) (apply.ToCaster ? scope.Context.MaybeCaster : scope.CurrentTarget.Unit).Descriptor.AddBuff(apply.Buff, scope.Context, null);
            else if (random != null) { object option = ((Array)Field(typeof(ContextActionRandomize), "m_Actions").GetValue(random)).GetValue(chosen); if (option != null) RunList((ActionList)Field(option.GetType(), "Action").GetValue(option)); }
            else if (action is RandomAction) { foreach (ActionAndWeight option in ((RandomAction)action).Actions) if (CheckAll(option.Conditions, null)) { RunList(option.Action); break; } }
            else action.RunAction();
        }
    }
    public static bool CheckAll(ConditionsChecker checker, BlueprintScriptableObject ignored)
    {
        if (!checker.HasConditions) return true;
        return checker.Operation == Operation.And ? checker.Conditions.All(c => c.Check(null)) : checker.Conditions.Any(c => c.Check(null));
    }
    public static IEnumerable<Harmony12.CodeInstruction> ListCalls(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (Harmony12.CodeInstruction instruction in instructions)
        {
            var called = instruction.operand as MethodInfo;
            if (called != null && called.DeclaringType == typeof(ActionList) && called.Name == "Run") { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierLionProbe).GetMethod("RunList", F); }
            if (called != null && called.DeclaringType == typeof(ConditionsChecker) && called.Name == "Check") { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierLionProbe).GetMethod("CheckAll", F); }
            yield return instruction;
        }
    }
    public static bool Faction(UnitDescriptor __instance, ref bool __result) { __result = party.Contains(__instance.Unit); return false; }
    static readonly HashSet<object> party = new HashSet<object>();
    static StatsAdjustmentsType difficulty = StatsAdjustmentsType.None;
    public static bool Roll(ref int __result) { rolled++; __result = dice.Count > 0 ? dice.Dequeue() : 10; return false; }
    public static bool Flat(RuleCheckTargetFlatFooted __instance) { Set(__instance, "IsFlatFooted", flat); return false; }
    public static bool Ally(UnitEntityData __instance, UnitEntityData unit, ref bool __result) { __result = enemies.Contains(__instance) == enemies.Contains(unit); return false; }
    public static bool Sight(UnitEntityData __instance, UnitEntityData other, ref bool __result) { __result = !walled.Contains(other) && !walled.Contains(__instance); return false; }
    public static bool Line(UnityEngine.Vector3 p2, ref bool __result) { __result = !walled.Any(unit => ((UnitEntityData)unit).Position.x == p2.x); return false; }
    public static bool Body(UnitEntityView __instance, ref float __result) { __result = bodies[__instance]; return false; }
    public static bool TurnBased(ref bool __result) { __result = turnBased; return false; }
    public static bool TurnOf(ref UnitEntityData __result) { __result = turnOf; return false; }
    public static bool TurnStart(ref TimeSpan __result) { __result = turnStart; return false; }
    public static bool Log(object __0) { logged.Add(Convert.ToString(__0) + (__0 is Exception ? "" : " " + Environment.StackTrace)); return false; }
    // A new fact clones each of its components with the engine's Object.Instantiate; here the native constructor's one call to that
    // method goes to this memberwise clone.
    public static void CloneComponents(Fact __instance, bool isPostLoad)
    {
        var held = (List<GameLogicComponent>)Field(__instance.GetType(), "m_Components").GetValue(__instance);
        foreach (GameLogicComponent source in (IEnumerable<GameLogicComponent>)typeof(Fact).GetMethod("ExtractComponents", F).Invoke(__instance, null))
        {
            var copy = (GameLogicComponent)typeof(object).GetMethod("MemberwiseClone", F).Invoke(source, null);
            objectNames[copy] = objectNames[source]; copy.Fact = __instance; Set(copy, "IsListeningEvents", false);
            if (copy is AddFacts) Set(copy, "m_AppliedFacts", new List<Fact>());
            held.Add(copy);
        }
        typeof(Fact).GetMethod("OnInitialized", F).Invoke(__instance, null);
        Set(__instance, "Initialized", true);
    }
    public static IEnumerable<HarmonyLib.CodeInstruction> CloneCall(IEnumerable<HarmonyLib.CodeInstruction> instructions)
    {
        foreach (HarmonyLib.CodeInstruction instruction in instructions)
        {
            MethodInfo called = instruction.operand as MethodInfo;
            if (called != null && called.Name == "InitializeLogicInternal") { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierLionProbe).GetMethod("CloneComponents", F); }
            yield return instruction;
        }
    }

    static Game game;
    static object graph;
    static BlueprintCharacterClass cls;
    static void Clock(double seconds) { game.Player.GameTime = TimeSpan.FromSeconds(seconds); }

    // A unit with real stats, buffs, features, resources and combat state, standing at (x, 0, 0) with a half-metre body.
    static UnitEntityData Person(string id, int level, int charisma, float x, bool hostile)
    {
        var natives = typeof(CavalierChassisProbe).GetField("current", F).GetValue(null);
        var unit = (UnitEntityData)Chassis("PartyUnit", natives, graph, id, 1, 0, new BlueprintFeature[0]);
        UnitDescriptor d = unit.Descriptor;
        foreach (ClassData held in d.Progression.Classes) held.Level = level;
        if (level == 0) d.Progression.Classes.Clear();
        d.Progression.Features.RawFacts.Clear();
        Set(d, "State", typeof(UnitState).GetConstructor(F, null, new[] { typeof(UnitDescriptor) }, null).Invoke(new object[] { d }));
        d.State.LifeState = UnitLifeState.Conscious;
        Set(d, "ActivatableAbilities", new ActivatableAbilityCollection(d)); Set(d, "UISettings", FormatterServices.GetUninitializedObject(Field(typeof(UnitDescriptor), "UISettings").FieldType));
        var stats = new CharacterStats(d);
        Set(d, "Stats", stats);
        foreach (ModifiableValueAttributeStat stat in stats.Attributes) stat.BaseValue = 10;
        stats.Charisma.BaseValue = 10 + 2 * charisma;
        Set(unit.CombatState, "m_EngagedUnits", new Dictionary<UnitEntityData, TimeSpan>()); Set(unit.CombatState, "m_EngagedBy", new Dictionary<UnitEntityData, TimeSpan>());
        Set(unit.CombatState, "DisengageAttackTargets", new List<UnitEntityData>());
        Set(unit.CombatState, "AIData", FormatterServices.GetUninitializedObject(Field(typeof(UnitCombatState), "AIData").FieldType));
        Set(unit, "m_Group", new Kingmaker.UnitLogic.Groups.UnitGroup(id));
        var view = New<UnitEntityView>(id + "-view"); Set(unit, "View", view); bodies[view] = 0.5f;
        Move(unit, x);
        if (hostile) enemies.Add(unit);
        game.State.Units.All.Add(unit);
        return unit;
    }
    static void Move(UnitEntityData unit, float x) { Set(unit, "m_Position", new UnityEngine.Vector3(x, 0f, 0f)); }
    static Feature Learn(UnitEntityData unit, BlueprintFeature feature) { return (Feature)unit.Descriptor.Progression.Features.AddFact(feature, null); }
    static int AC(UnitEntityData attacker, UnitEntityData target, AttackType type) { return Rulebook.Trigger(new RuleCalculateAC(attacker, target, type)).TargetAC; }
    static int AC(UnitEntityData attacker, UnitEntityData target) { return AC(attacker, target, AttackType.Melee); }
    static AbilityData Data(UnitEntityData caster, BlueprintAbility ability) { return new AbilityData(ability, caster.Descriptor); }
    static void Cast(UnitEntityData caster, BlueprintAbility ability)
    {
        var target = new TargetWrapper(caster);
        var context = new AbilityExecutionContext(Data(caster, ability), AbilityParams.Empty, target, null);
        var delivery = ability.GetComponent<AbilityCustomLogic>().Deliver(context, target);
        while (delivery.MoveNext()) { }
    }
    static List<Buff> On(UnitEntityData unit, BlueprintBuff buff) { return unit.Descriptor.Buffs.Enumerable.Where(b => ReferenceEquals(b.Blueprint, buff)).ToList(); }
    static int Attack(UnitEntityData unit) { return unit.Stats.AdditionalAttackBonus.ModifiedValue; }
    static int Damage(UnitEntityData unit) { return unit.Stats.AdditionalDamage.ModifiedValue; }
    static void Tick(params UnitEntityData[] units) { foreach (UnitEntityData unit in units) unit.Descriptor.Buffs.Tick(); }

    // ---- effects shaped as their native blueprints are (2.1.7b) ----
    static BlueprintBuff Condition(string name, UnitCondition condition, SpellDescriptor descriptor, bool status)
    {
        var buff = New<BlueprintBuff>(name); buff.Stacking = StackingType.Stack;
        BlueprintComponent imposes;
        if (status) { var c = New<BuffStatusCondition>("$c" + name); c.Condition = condition; imposes = c; } else { var c = New<AddCondition>("$c" + name); c.Condition = condition; imposes = c; }
        buff.ComponentsArray = new[] { imposes }.Concat(Described(name, descriptor)).ToArray();
        return buff;
    }
    static BlueprintComponent[] Described(string name, SpellDescriptor descriptor)
    {
        if (descriptor == SpellDescriptor.None) return new BlueprintComponent[0];
        var component = New<SpellDescriptorComponent>("$d" + name); component.Descriptor = descriptor; return new BlueprintComponent[] { component };
    }
    static ActionList Do(params GameAction[] actions) { return new ActionList { Actions = actions }; }
    static GameAction Apply(BlueprintBuff buff) { var a = New<ContextActionApplyBuff>("$apply"); a.Buff = buff; return a; }
    static GameAction Saved(GameAction failed, GameAction succeeded)
    {
        var a = New<ContextActionConditionalSaved>("$saved"); a.Failed = failed == null ? Do() : Do(failed); a.Succeed = succeeded == null ? Do() : Do(succeeded); return a;
    }
    static GameAction Save(SavingThrowType type, params GameAction[] actions) { var a = New<ContextActionSavingThrow>("$save"); a.Type = type; a.Actions = Do(actions); return a; }
    static BlueprintAbility Effect(string name, SpellDescriptor descriptor, SavingThrowType own, params GameAction[] actions)
    {
        var ability = New<BlueprintAbility>(name);
        var run = New<AbilityEffectRunAction>("$run" + name); run.SavingThrowType = own; run.Actions = Do(actions);
        ability.ComponentsArray = new BlueprintComponent[] { run }.Concat(Described(name, descriptor)).ToArray();
        return ability;
    }
    // Every saving throw the rulebook runs.
    public sealed class Saves : IGlobalRulebookHandler<RuleSavingThrow> { public readonly List<RuleSavingThrow> All = new List<RuleSavingThrow>(); public void OnEventAboutToTrigger(RuleSavingThrow evt) { } public void OnEventDidTrigger(RuleSavingThrow evt) { All.Add(evt); } }
    static readonly Saves saves = new Saves();
    static bool frightenedAfter;
    // Runs the effect on the target as the game does: an ability through its native run action, any other list in its blueprint's context.
    // The saves it rolled are in saves.All; whether it left the target frightened in frightenedAfter; then the target is as it was.
    static void Play(UnitEntityData caster, UnitEntityData target, BlueprintScriptableObject effect, ActionList list, params int[] faces)
    {
        dice.Clear(); foreach (int face in faces) dice.Enqueue(face);
        rolled = 0; saves.All.Clear();
        var before = target.Descriptor.Buffs.RawFacts.ToList(); SpellDescriptor suffered = target.CombatState.StoryModeBuffImmunity;
        var wrapper = new TargetWrapper(target); var hard = new AbilityParams { DC = 15 };
        EventBus.Subscribe(saves);
        try
        {
            if (list == null) ((BlueprintAbility)effect).GetComponent<AbilityEffectRunAction>().Apply(new AbilityExecutionContext(Data(caster, (BlueprintAbility)effect), hard, wrapper, null), wrapper);
            else { var context = new MechanicsContext(caster, null, effect, null, null); Set(context, "m_Params", hard); using (context.GetDataScope(wrapper)) RunList(list); }
            frightenedAfter = target.Descriptor.State.HasCondition(UnitCondition.Frightened);
        }
        finally
        {
            EventBus.Unsubscribe(saves);
            foreach (Fact added in target.Descriptor.Buffs.RawFacts.Except(before).Reverse().ToArray()) target.Descriptor.Buffs.RemoveFact(added);
            target.CombatState.StoryModeBuffImmunity = suffered;
        }
    }
    static RuleSavingThrow Throw(UnitEntityData caster, UnitEntityData target, BlueprintAbility effect, SavingThrowType type, params int[] faces) { Play(caster, target, effect, null, faces); return saves.All.First(save => save.Type == type); }

    public static int Run(Assembly product)
    {
        kmc = product; passed = 0; failures.Clear();
        Type unity = typeof(BlueprintFeature); while (unity.FullName != "UnityEngine.Object") unity = unity.BaseType;
        typeof(CavalierChassisProbe).GetField("kmc", F).SetValue(null, product);
        typeof(CavalierChassisProbe).GetField("cachedPtr", F).SetValue(null, unity.GetField("m_CachedPtr", F));
        objectNames = (Dictionary<object, string>)typeof(CavalierChassisProbe).GetField("names", F).GetValue(null);

        var harmony = new HarmonyLib.Harmony("kmc.test.cavalier.lion"); var native = Harmony12.HarmonyInstance.Create("kmc.test.cavalier.lion.actions");
        Action<MethodBase, string> stub = (method, name) =>
        {
            if (method == null) throw new MissingMethodException(name);
            try { harmony.Patch(method, new HarmonyLib.HarmonyMethod(typeof(CavalierLionProbe).GetMethod(name, F))); }
            catch (Exception error) { throw new InvalidOperationException("stub " + name + " on " + method.DeclaringType + "." + method.Name, error); }
        };
        Type gameType = typeof(Rulebook).Assembly.GetType("Kingmaker.Game", true);
        stub(gameType.GetConstructor(F & ~BindingFlags.Static, null, Type.EmptyTypes, null), "Skip");
        FieldInfo current = gameType.GetField("s_Instance", F);
        object prior = current.GetValue(null);
        Type service = K("Integration.CavalierChallengeService"), liege = K("Integration.CavalierLionLiege");
        try
        {
            game = Blank<Game>(); Set(game, "Rulebook", new Rulebook());
            var state = Blank<PersistentState>(); Set(state, "Units", new EntityPool<UnitEntityData>(true)); Set(state, "AwakeUnits", new List<UnitEntityData>()); Set(game, "State", state);
            var player = Blank<Player>(); Set(player, "Difficulty", FormatterServices.GetUninitializedObject(Field(typeof(Player), "Difficulty").FieldType)); Set(state, "PlayerState", player);
            Set(game, "TimeController", Blank<TimeController>()); Set(game, "TurnBasedCombatController", Blank<CombatController>());
            current.SetValue(null, game);
            foreach (MethodBase caller in new MethodBase[] { typeof(AddStatBonus).GetMethod("OnTurnOn", F), typeof(AddContextStatBonus).GetMethod("OnTurnOn", F), typeof(ModifiableValueArmorClass).GetMethod("UpdateInternalModifiers", F), typeof(ModifiableValueInitiative).GetMethod("UpdateInternalModifiers", F),
                K("Integration.CavalierLionDodge").GetMethod("OnEventAboutToTrigger", F), K("Integration.CavalierLionCourage").GetMethod("OnEventAboutToTrigger", new[] { typeof(RuleSavingThrow) }), K("Integration.CavalierLionLiege").GetMethod("Give", F) })
                harmony.Patch(caller, null, null, new HarmonyLib.HarmonyMethod(typeof(CavalierLionProbe).GetMethod("NamedCalls", F)));
            if (renamed < 7) throw new InvalidOperationException("named modifier calls " + renamed);
            stub(typeof(Fact).GetMethod("get_Name", F), "NameOfFact");
            harmony.Patch(typeof(Fact).GetConstructor(F, null, new[] { typeof(BlueprintFact), typeof(Fact) }, null), null, null, new HarmonyLib.HarmonyMethod(typeof(CavalierLionProbe).GetMethod("CloneCall", F)));
            stub(typeof(Buff).GetMethod("Dispose", F), "Skip"); stub(typeof(Feature).GetMethod("Dispose", F), "Skip"); stub(typeof(ActivatableAbility).GetMethod("Dispose", F), "Skip"); stub(typeof(Buff).GetMethod("SpawnParticleEffect", F), "Skip"); stub(typeof(TargetWrapper).GetMethod("ToString", F), "FactName");
            stub(typeof(Kingmaker.UI.Common.UILog).GetMethod("VMCreated", F), "Skip"); stub(typeof(Kingmaker.UI.Common.UILog).GetMethod("VMDisposed", F), "Skip"); // Engine log lines of the game's icon list.
            stub(typeof(RulebookEvent.Dice).GetMethod("D", new[] { typeof(DiceFormula) }), "Roll");
            stub(typeof(RuleCheckTargetFlatFooted).GetMethod("OnTrigger", F), "Flat");
            stub(typeof(UnitEntityData).GetMethod("IsAlly", F), "Ally"); stub(typeof(UnitEntityData).GetMethod("HasLOS", new[] { typeof(UnitEntityData) }), "Sight");
            stub(typeof(Kingmaker.Designers.GameHelper).GetMethod("CheckLOS", new[] { typeof(UnityEngine.Vector3), typeof(UnityEngine.Vector3) }), "Line");
            stub(typeof(UnitEntityView).GetMethod("get_Corpulence", F), "Body"); stub(typeof(UnitEntityView).GetMethod("get_IsGetUp", F), "No"); stub(typeof(UnitState).GetMethod("get_IsHelpless", F), "No");
            stub(typeof(UnitDescriptor).GetMethod("get_IsPlayerFaction", F), "Faction"); stub(typeof(UnitState).GetMethod("UpdateStatusEffect", F), "Skip"); stub(typeof(Player).GetField("Difficulty", F).FieldType.GetMethod("get_StatsAdjustmentsType", F), "Standard");
            stub(typeof(CombatController).GetMethod("IsInTurnBasedCombat", F), "TurnBased"); stub(typeof(CombatController).GetMethod("get_CurrentUnit", F), "TurnOf"); stub(typeof(CombatController).GetMethod("get_TurnStartTime", F), "TurnStart");
            Type debug = gameType.Assembly.GetReferencedAssemblies().Select(name => Assembly.Load(name).GetType("UberDebug", false)).First(t => t != null);
            foreach (MethodInfo log in debug.GetMethods(F).Where(m => (m.Name == "LogError" || m.Name == "LogException") && !m.IsGenericMethodDefinition)) stub(log, "Log");
            foreach (MethodInfo log in debug.GetMethods(F).Where(m => m.Name == "Log" && !m.IsGenericMethodDefinition)) stub(log, "Skip");
            // The product's own transpiler on the two native places that roll a save for a list of actions, beside the stand-in above.
            var origin = new Harmony12.HarmonyMethod(K("Integration.MountedPatchController+PatchMethods").GetMethod("SaveActionsTranspiler", F)); var lists = new Harmony12.HarmonyMethod(typeof(CavalierLionProbe).GetMethod("ListCalls", F));
            MethodInfo[] rolls = { typeof(ContextActionSavingThrow).GetMethod("RunAction", F), typeof(AbilityEffectRunAction).GetMethod("Apply", F) };
            foreach (MethodInfo method in rolls) native.Patch(method, null, null, origin);
            foreach (MethodInfo method in rolls.Concat(new[] { typeof(ContextActionConditionalSaved).GetMethod("RunAction", F), typeof(Conditional).GetMethod("RunAction", F), typeof(Buff).GetMethod("RunActionInContext", F) })) native.Patch(method, null, null, lists);

            string[] names = { "Challenge: Order of the Lion", "Lion's Call", "For the King", "Shield of the Liege" };
            Func<object, int> iconless = made => ((List<string>)Get(made, "Warnings")).Count(w => names.Any(name => w.Contains("no icon to borrow; " + name)));
            var bare = Chassis("NativeLibrary");
            foreach (string name in new[] { "ChallengeIconGuid", "CallIconGuid", "KingIconGuid", "LiegeIconGuid" })
                ((Dictionary<string, BlueprintScriptableObject>)Get(bare, "ById")).Remove((string)K("Integration.CavalierLionBlueprints").GetField(name, F).GetRawConstantValue());
            int missing = iconless(Chassis("Register", Get(bare, "ById"), Get(bare, "All")));
            var natives = Chassis("NativeLibrary");
            graph = Chassis("Register", Get(natives, "ById"), Get(natives, "All"));
            Check(missing == 4 && iconless(graph) == 0, "05B missing icon donors are reported and never refuse the class");
            cls = (BlueprintCharacterClass)Get(graph, "Class");
            var reports = new List<string>();
            object read = typeof(CavalierLionProbe).GetMethod("Reader", F).MakeGenericMethod(graph.GetType()).Invoke(null, new[] { graph });
            service.GetMethods(F).Single(m => m.Name == "Start" && m.GetParameters().Length == 5).Invoke(null, new object[] { (Action<string>)(text => reports.Add(text)), read, (Func<object>)(() => game.Player),
                (Func<IEnumerable<UnitEntityData>>)(() => game.State.Units.All), (Action<Buff>)(buff => { }) });
            pairs = liege.GetField("MountOf", F).GetValue(null);
            liege.GetField("MountOf", F).SetValue(null, (Func<UnitEntityData, UnitEntityData>)(unit => { UnitEntityData mount; return riding.TryGetValue(unit, out mount) ? mount : null; }));

            foreach (Action part in new Action[] { Registration, ChallengeDodge, Fright, LionsCall, ForTheKing, CombatUse, ShieldOfTheLiege, BrilliantEnergyAndLog, ForeignShields, OwnShields, Real })
            {
                try { part(); }
                catch (Exception error) { Check(false, part.Method.Name + " stopped: " + error); }
            }
            Check(reports.Count == 0, "no contained fault was reported " + string.Join(" | ", reports.Take(2).ToArray()));
            Check(logged.Count == 0, "the native code logged no error " + string.Join(" | ", logged.Take(2).ToArray()));
        }
        finally
        {
            // The Lions of this world stop listening, or they answer the next probe's rules.
            foreach (UnitEntityData unit in game.State.Units.All) foreach (Fact fact in unit.Descriptor.Progression.Features.RawFacts) foreach (GameLogicComponent part in fact.Components) part.StopListenEvents();
            game.State.Units.All.Clear();
            service.GetMethod("Stop", F).Invoke(null, new object[] { null });
            liege.GetField("MountOf", F).SetValue(null, pairs);
            native.UnpatchAll("kmc.test.cavalier.lion.actions"); harmony.UnpatchAll("kmc.test.cavalier.lion"); current.SetValue(null, prior);
        }
        Console.WriteLine("  Order of the Lion probe: PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }
    public static Func<T> Reader<T>(object value) { return () => (T)value; }

    static object Order(string map) { return ((IDictionary)Get(graph, map))[Enum.Parse(K("Domain.CavalierOrder"), "Lion")]; }
    static object Content { get { return Order("OrderContents"); } }
    static BlueprintFeature Granted(int level) { return ((IEnumerable)Content.GetType().GetMethod("At", F).Invoke(Content, new object[] { level })).Cast<BlueprintFeature>().Single(); }
    static BlueprintAbility AbilityOf(BlueprintFeature feature) { return (BlueprintAbility)feature.ComponentsArray.OfType<AddFacts>().Single().Facts.Single(); }
    static BlueprintBuff BuffOf(BlueprintAbility ability) { return (BlueprintBuff)Get(ability.ComponentsArray.Single(c => c.GetType().Name == "CavalierLionRally"), "Buff"); }

    static void Registration()
    {
        var lion = (BlueprintProgression)Order("Orders");
        Check(lion.LevelEntries.Select(e => e.Level).SequenceEqual(new[] { 1, 2, 8, 15 }) && lion.LevelEntries.All(e => e.Features.Contains(Granted(e.Level))) && lion.LevelEntries[0].Features.Count == 2 &&
            lion.LevelEntries.Skip(1).All(e => e.Features.Count == 1), "05B Lion's own progression: the mount choice and the dodge modifier at 1, Lion's Call at 2, For the King at 8, Shield of the Liege at 15");
        MethodInfo guid = K("Domain.CavalierBlueprintIds").GetMethod("Guid", F);
        BlueprintAbility call = AbilityOf(Granted(2)), king = AbilityOf(Granted(8));
        var spend = king.GetComponent<AbilityResourceLogic>();
        var redirect = (BlueprintActivatableAbility)Granted(15).ComponentsArray.OfType<AddFacts>().Single().Facts.Single(); var shield = Granted(15).ComponentsArray.Single(c => c.GetType().Name == "CavalierLionLiege");
        var expected = new Dictionary<string, BlueprintScriptableObject> { { "Order.Lion.Challenge", Granted(1) }, { "Order.Lion.Ability2", Granted(2) }, { "Order.Lion.Call.Ability", call }, { "Order.Lion.Call.Buff", BuffOf(call) },
            { "Order.Lion.Ability8", Granted(8) }, { "Order.Lion.King.Ability", king }, { "Order.Lion.King.Buff", BuffOf(king) }, { "Order.Lion.King.Resource", spend.RequiredResource }, { "Order.Lion.Ability15", Granted(15) },
            { "Order.Lion.Liege.Toggle", redirect }, { "Order.Lion.Liege.ToggleBuff", redirect.Buff } };
        var registered = ((IEnumerable)Get(graph, "Registered")).Cast<object>().ToList();
        Check(expected.All(p => p.Value.AssetGuid == (string)guid.Invoke(null, new object[] { p.Key }) && registered.Count(r => ReferenceEquals(r, p.Value)) == 1) && expected.Values.Select(v => v.AssetGuid).Distinct().Count() == 11,
            "05B each of the eleven Lion blueprints is registered once under its own identity");
        Check(call.ActionType == UnitCommand.CommandType.Standard && !call.GetComponents<AbilityResourceLogic>().Any() && call.AoERadius.Value == 60 && call.CanTargetSelf && !call.CanTargetEnemies, "C05B-1 Lion's Call: a standard action, 60 feet, no pool");
        Check(king.ActionType == UnitCommand.CommandType.Swift && king.AoERadius.Value == 30 && king.GetComponent<AbilityCasterInCombat>() != null && spend.IsSpendResource, "C05B-2 For the King: a swift action, 30 feet, one native resource use, only in combat");
        Check(!redirect.IsOnByDefault && redirect.DeactivateImmediately && redirect.ActivationType == AbilityActivationType.Immediately && redirect.Group == ActivatableAbilityGroup.None && redirect.Buff.IsHiddenInUI && redirect.Buff.ComponentsArray.Length == 0 && redirect.Buff.FxOnStart != null && redirect.Buff.ResourceAssetIds.Length == 0 && ReferenceEquals(Get(shield, "Toggle"), redirect),
            "C05B-3 Redirect Attack: a free toggle, off at first, whose hidden buff does nothing");
        var facts = expected.Values.OfType<BlueprintUnitFact>().ToArray();
        Check(facts.All(f => !ReferenceEquals(Field(f.GetType(), "m_Icon").GetValue(f), null)) && !BuffOf(call).IsHiddenInUI && !BuffOf(king).IsHiddenInUI, "05B every feature, ability and buff shows a native icon");
        var text = (IReadOnlyDictionary<string, string>)K("Integration.CavalierLionBlueprints").GetField("EnglishText", F).GetValue(null);
        FieldInfo key = typeof(Kingmaker.Localization.LocalizedString).GetField("m_Key", F);
        var keys = facts.SelectMany(f => new[] { Field(f.GetType(), "m_DisplayName").GetValue(f), Field(f.GetType(), "m_Description").GetValue(f) })
            .Concat(new object[] { call.LocalizedDuration, call.LocalizedSavingThrow, king.LocalizedDuration, king.LocalizedSavingThrow, Get(shield, "Taken") }).Select(s => (string)key.GetValue(s)).Distinct().ToArray();
        Check(keys.All(text.ContainsKey) && text.Keys.All(keys.Contains), "05B every used text exists and every text is used");
        MethodInfo shape = K("Integration.CavalierLionBlueprints").GetMethod("Shape", F);
        Func<bool> whole = () => (bool)shape.Invoke(null, new[] { graph, Content });
        Check(whole(), "05B the product's own contract accepts what it built");
        king.ActionType = UnitCommand.CommandType.Standard; bool action = whole(); king.ActionType = UnitCommand.CommandType.Swift;
        var attack = BuffOf(call).GetComponent<AddStatBonus>(); attack.Descriptor = ModifierDescriptor.Morale; bool typed = whole(); attack.Descriptor = ModifierDescriptor.Competence;
        spend.IsSpendResource = false; bool free = whole(); spend.IsSpendResource = true;
        redirect.IsOnByDefault = true; bool eager = whole(); redirect.IsOnByDefault = false;
        Check(!action && !typed && !free && !eager && whole(), "05B the contract refuses a wrong action, a wrong bonus type, a free For the King and a redirect that starts on");
        Check(spend.RequiredResource.GetMaxAmount(Person("max-8", 8, 0, 0f, false).Descriptor) == 1 && spend.RequiredResource.GetMaxAmount(Person("max-20", 20, 5, 0f, false).Descriptor) == 1, "C05B-2 one use at every level (the native maximum)");
    }

    static void Mark(UnitEntityData caster, UnitEntityData target)
    {
        object ledger = K("Integration.CavalierChallengeService").GetProperty("Current", F).GetValue(null, null);
        var blueprint = (BlueprintBuff)Get(graph, "ChallengeMark");
        var buff = Blank<Buff>(); Set(buff, "Blueprint", blueprint); Set(buff, "Owner", target.Descriptor); Set(buff, "m_Context", new MechanicsContext(caster, target.Descriptor, blueprint, null, null));
        target.Descriptor.Buffs.RawFacts.Add(buff);
        ledger.GetType().GetMethod("Commit", F).Invoke(ledger, new object[] { caster.UniqueId, target.UniqueId, buff });
    }

    // C05B-1, the Challenge modifier.
    static void ChallengeDodge()
    {
        foreach (int level in new[] { 1, 3, 4, 8, 12, 16, 20 })
        {
            UnitEntityData lion = Person("dodge-" + level, level, 0, 0f, false), mark = Person("mark-" + level, 0, 0, 2f, true), other = Person("other-" + level, 0, 0, 2f, true);
            Feature fact = Learn(lion, Granted(1));
            int before = AC(mark, lion);
            Mark(lion, mark);
            int b = 1 + level / 4;
            flat = true; int surprised = AC(mark, lion); flat = false;
            Check(before == 10 && AC(mark, lion) == 10 + b && AC(mark, lion, AttackType.Touch) == 10 + b && surprised == 10 && AC(other, lion) == 10 && AC(mark, other) == 10 && AC(lion, mark) == 10 && lion.Stats.AC.ModifiedValue == 10,
                "C05B-1 level " + level + ": +" + b + " dodge against the live mark only, touch included, lost flat-footed; none before the Challenge, against a bystander, for others or left on the stat");
            if (level != 8) continue;
            lion.Stats.AC.AddModifier(1, (Fact)null, null, ModifierDescriptor.Dodge);
            Check(AC(mark, lion) == 14, "C05B-1 it stacks with another dodge bonus (native)");
            mark.Descriptor.Buffs.RawFacts.Clear();
            Check(AC(mark, lion) == 11, "C05B-1 the bonus ends with the mark");
            Mark(lion, other); int live = AC(other, lion); lion.Descriptor.Progression.Features.RemoveFact(fact);
            Check(live == 14 && AC(other, lion) == 11, "C05B-1 retraining out of the order ends it");
        }
    }

    // Another effect's reroll, set on the save's die as the native ModifyD20 sets it (that component itself calls the engine's random).
    public sealed class OtherReroll : RuleInitiatorLogicComponent<RuleRollD20>
    {
        public bool Best;
        public override void OnEventAboutToTrigger(RuleRollD20 evt) { evt.SetReroll(1, Best, "other"); }
        public override void OnEventDidTrigger(RuleRollD20 evt) { }
    }
    static BlueprintAbility fear, doom, moan, blast, fireball, hold;
    static BlueprintBuff frightened, panicked, shaken;
    static T Asks<T>(Action<T> set) where T : Condition { var c = New<T>("$condition"); if (set != null) set(c); return c; }
    static GameAction When(Operation operation, Condition[] conditions, GameAction yes, GameAction no)
    {
        var a = New<Conditional>("$when"); a.ConditionsChecker = new ConditionsChecker { Operation = operation, Conditions = conditions };
        a.IfTrue = yes == null ? Do() : Do(yes); a.IfFalse = no == null ? Do() : Do(no); return a;
    }
    static GameAction When(Condition condition, GameAction yes, GameAction no) { return When(Operation.And, new[] { condition }, yes, no); }
    static Condition UpTo(int hitDice) { return Asks<ContextConditionHitDice>(c => c.HitDice = hitDice); }
    static Condition Wears(BlueprintBuff buff) { return Asks<ContextConditionHasBuff>(c => c.Buff = buff); }
    static void Level(UnitEntityData unit, int level) { Set(unit.Descriptor.Progression, "CharacterLevel", level); }
    static Buff Wear(UnitEntityData unit, BlueprintBuff buff) { var worn = Blank<Buff>(); Set(worn, "Blueprint", buff); Set(worn, "Owner", unit.Descriptor); Set(worn, "m_Components", new List<GameLogicComponent>()); unit.Descriptor.Buffs.RawFacts.Add(worn); return worn; }
    // A condition of another mod, and a custom property, each counting how often it is asked.
    public sealed class ForeignCondition : ContextCondition { public static int Asked; protected override string GetConditionCaption() { return ""; } protected override bool CheckCondition() { Asked++; return true; } }
    public sealed class Getter : PropertyValueGetter { public static int Asked; public override int GetInt(UnitEntityData unit) { Asked++; return 1; } }
    // Rolls a replacement under the save while it completes, as Gunslinger's Slinger's Luck and Call of the Wild's Persistent Spell do.
    public sealed class Replacement : IInitiatorRulebookHandler<RuleSavingThrow>
    {
        public UnitEntityData Unit; public int Was;
        public UnitEntityData GetSubscribingUnit() { return Unit; }
        public void OnEventAboutToTrigger(RuleSavingThrow evt) { }
        public void OnEventDidTrigger(RuleSavingThrow evt) { Was = evt.D20; Set(evt, "D20", RulebookEvent.Dice.D20); }
    }
    // A new unit that holds the buffs and unit parts of the given one as the game saves and loads them: the chassis probe's copy of the game's
    // save settings and its named seams (component names, component rebuild, blueprint lookup) around the native code.
    static UnitEntityData Reloaded(UnitEntityData unit, BlueprintBuff worn, GameLogicComponent component, string id)
    {
        const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;
        Type chassis = typeof(CavalierChassisProbe); Func<string, HarmonyLib.HarmonyMethod> seam = name => new HarmonyLib.HarmonyMethod(chassis.GetMethod(name, F));
        var componentNames = (Dictionary<object, string>)chassis.GetField("componentNames", F).GetValue(null);
        foreach (GameLogicComponent one in On(unit, worn).SelectMany(buff => buff.Components).Concat(new[] { component })) componentNames[one] = objectNames[component];
        chassis.GetField("persistLibrary", F).SetValue(null, new Dictionary<string, BlueprintScriptableObject> { { worn.AssetGuid, worn } });
        if (!(bool)chassis.GetField("preSaveCopied", F).GetValue(null))
        {
            HarmonyLib.Harmony.ReversePatch(typeof(Fact).GetMethod("PreSave", Own), seam("NativePreSave"), chassis.GetMethod("PreSaveNames", F));
            HarmonyLib.Harmony.ReversePatch(typeof(Fact).GetMethod("ActivateNewComponents"), seam("NativeActivateNewComponents"), chassis.GetMethod("PreSaveNames", F));
            HarmonyLib.Harmony.ReversePatch(typeof(Fact).Assembly.GetType("Kingmaker.EntitySystem.Persistence.JsonUtility.BlueprintConverter", true).GetMethod("WriteJson"), seam("NativeBlueprintWrite"), chassis.GetMethod("PreSaveNames", F));
            chassis.GetField("preSaveCopied", F).SetValue(null, true);
        }
        var harmony = new HarmonyLib.Harmony("kmc.test.cavalier.lion.load");
        try
        {
            harmony.Patch(typeof(Fact).GetMethod("PostLoad", Own), null, null, seam("PostLoadSeams"));
            harmony.Patch(typeof(ResourcesLibrary).GetMethods(BindingFlags.Static | BindingFlags.Public).Single(m => m.Name == "TryGetBlueprint" && !m.IsGenericMethodDefinition), seam("BlueprintStandIn"));
            harmony.Patch(typeof(FactCollection).GetMethod("TurnOn"), null, null, seam("TurnOnSeams")); harmony.Patch(typeof(Fact).GetMethod("TurnOn"), null, null, seam("TurnOnSeams"));
            Func<UnitEntityData, JsonSerializer> serializer = owner =>
            {
                JsonSerializer made = JsonSerializer.Create((JsonSerializerSettings)Chassis("GameSaveSettings"));
                made.ReferenceResolver = (Newtonsoft.Json.Serialization.IReferenceResolver)Activator.CreateInstance(chassis.GetNestedType("SliceReferences", BindingFlags.NonPublic), owner.Descriptor); return made;
            };
            foreach (Fact fact in unit.Descriptor.Buffs.RawFacts) Chassis("NativePreSave", fact);
            var text = new System.IO.StringWriter(System.Globalization.CultureInfo.InvariantCulture); JsonSerializer writes = serializer(unit);
            writes.Serialize(text, new CavalierChassisProbe.SavedShareUnit { Buffs = unit.Descriptor.Buffs }); text.Write("\n"); writes.Serialize(text, Get(unit.Descriptor, "m_Parts"));
            string[] json = text.ToString().Split('\n');

            UnitEntityData loaded = Person(id, 0, 0, unit.Position.x, false); JsonSerializer reads = serializer(loaded);
            var buffs = reads.Deserialize<CavalierChassisProbe.SavedShareUnit>(new JsonTextReader(new System.IO.StringReader(json[0]))).Buffs;
            var parts = reads.Deserialize<UnitPartsManager>(new JsonTextReader(new System.IO.StringReader(json[1])));
            Set(loaded.Descriptor, "Buffs", buffs); Set(loaded.Descriptor, "m_Parts", parts);
            parts.PostLoad(); buffs.PostLoad(loaded.Descriptor); buffs.TurnOn();
            return loaded;
        }
        finally { harmony.UnpatchAll("kmc.test.cavalier.lion.load"); chassis.GetField("persistLibrary", F).SetValue(null, null); }
    }
    static GameAction SavedList(GameAction[] failed, GameAction succeeded) { var a = (ContextActionConditionalSaved)Saved(null, succeeded); a.Failed = Do(failed); return a; }

    // C05B-1, reviews r01 and r02: the second die only when failing this very save could frighten this recipient now. Each effect below is
    // run natively with every die a natural 1, so the native game itself shows whether the recipient ends up frightened.
    static void Fright()
    {
        SpellDescriptor fearful = SpellDescriptor.MindAffecting | SpellDescriptor.Fear, gloom = SpellDescriptor.Emotion | SpellDescriptor.NegativeEmotion;
        frightened = Condition("Frightened", UnitCondition.Frightened, fearful | SpellDescriptor.Emotion | SpellDescriptor.Frightened, false);
        panicked = Condition("EyebitePanickedBuff", UnitCondition.Frightened, fearful | gloom | SpellDescriptor.Frightened, true); shaken = Condition("Shaken", UnitCondition.Shaken, fearful | SpellDescriptor.Emotion | SpellDescriptor.Shaken, false);
        BlueprintBuff paralyzed = Condition("Paralyzed", UnitCondition.Paralyzed, SpellDescriptor.Paralysis, false), removeFear = Condition("RemoveFearBuff", UnitCondition.SeeInvisibility, SpellDescriptor.None, false), cooldown = Condition("Cooldown", UnitCondition.SeeInvisibility, SpellDescriptor.None, false),
            sickened = Condition("Sickened", UnitCondition.Sickened, SpellDescriptor.Sickened, false), laughter = Condition("HideousLaughterBuff", UnitCondition.Prone, SpellDescriptor.Compulsion, false);
        fear = Effect("Fear", fearful, SavingThrowType.Will, Saved(Apply(frightened), Apply(shaken)));
        doom = Effect("Doom", fearful, SavingThrowType.Will, Saved(Apply(shaken), null));
        moan = Effect("Frightful Moan", SpellDescriptor.None, SavingThrowType.Will, Saved(Apply(panicked), null));
        blast = Effect("Banshee Blast", fearful | SpellDescriptor.Sonic, SavingThrowType.Reflex, Saved(Save(SavingThrowType.Will, Saved(Apply(frightened), null)), null));
        fireball = Effect("Fireball", SpellDescriptor.Fire, SavingThrowType.Reflex);
        hold = Effect("Hold Person", SpellDescriptor.MindAffecting | SpellDescriptor.Compulsion | SpellDescriptor.Paralysis, SavingThrowType.Will, Saved(Apply(paralyzed), null));
        // Shapes, order, numbers and descriptors from the native blueprints.
        BlueprintAbility eyebite = Effect("Eyebite", gloom, SavingThrowType.Fortitude, SavedList(new[] { Apply(sickened), When(UpTo(9), Apply(frightened), null), When(UpTo(4), Apply(paralyzed), null) }, null)),
            croak = Effect("Terrifying Croak", fearful, SavingThrowType.Will, Saved(When(Wears(shaken), Apply(frightened), Apply(shaken)), null)),
            causeFear = Effect("Cause Fear", fearful, SavingThrowType.Unknown, When(Asks<ContextConditionHasFact>(c => c.Fact = removeFear), null, When(UpTo(5), Save(SavingThrowType.Will, Saved(Apply(frightened), Apply(shaken))), null))),
            presence = Effect("Frightful Presence", SpellDescriptor.None, SavingThrowType.Unknown, When(Operation.Or, new[] { Wears(cooldown), Wears(frightened), Wears(shaken) }, null,
                Save(SavingThrowType.Will, Saved(When(UpTo(4), Apply(frightened), Apply(shaken)), Apply(cooldown)))));
        var follows = New<BlueprintBuff>("FrighteningTuneEffectBuff"); follows.Stacking = StackingType.Stack; var chain = New<Kingmaker.UnitLogic.Mechanics.Components.AddFactContextActions>("$chain");
        chain.Activated = Do(Apply(frightened)); chain.Deactivated = Do(); chain.NewRound = Do(); follows.ComponentsArray = new BlueprintComponent[] { chain };
        BlueprintAbility tune = Effect("Frightening Tune", SpellDescriptor.None, SavingThrowType.Will, Saved(Apply(follows), null));
        var random = New<ContextActionRandomize>("$random"); Type wrapper = typeof(ContextActionRandomize).GetNestedType("ActionWrapper", BindingFlags.NonPublic);
        Array many = Array.CreateInstance(wrapper, 2); for (int i = 0; i < 2; i++) { object one = Activator.CreateInstance(wrapper, true); Set(one, "Action", Do(Apply(i == 0 ? paralyzed : frightened))); many.SetValue(one, i); } Set(random, "m_Actions", many); chosen = 1;
        BlueprintAbility briar = Effect("Briar (one of several outcomes)", SpellDescriptor.None, SavingThrowType.Will, Saved(random, null));
        var weighted = New<RandomAction>("$weighted"); weighted.Actions = new[] { new ActionAndWeight { Weight = 1, Conditions = new ConditionsChecker { Conditions = new Condition[] { UpTo(6) } }, Action = Do(Apply(frightened)) } };
        BlueprintAbility gaze = Effect("a weighted outcome for up to 6 Hit Dice", SpellDescriptor.None, SavingThrowType.Will, Saved(weighted, null));

        BlueprintAbility call = AbilityOf(Granted(2));
        UnitEntityData foe = Person("fright-foe", 0, 0, 501f, true), lion = Person("fright-lion", 5, 4, 500f, false), ally = Person("fright-ally", 0, 0, 501f, false);
        Cast(lion, call); Level(ally, 1);
        int held = ally.Descriptor.Buffs.RawFacts.Count; int own = held;
        // One failed save of this type: its typed bonus and its dice; two dice exactly when the native run then frightens the recipient.
        Func<BlueprintScriptableObject, ActionList, SavingThrowType, int, int, bool> played = (effect, list, type, bonus, count) =>
        {
            Play(foe, ally, effect, list, 1, 1, 1, 1, 1, 1);
            var of = saves.All.Where(save => save.Type == type).ToArray();
            return of.Length == 1 && of[0].StatValue == bonus && of[0].D20.RollHistory.Count == count && !of[0].IsPassed && (type != saves.All.Last().Type || frightenedAfter == (count == 2)) && ally.Descriptor.Buffs.RawFacts.Count >= held;
        };
        Func<BlueprintScriptableObject, SavingThrowType, int, int, bool> gets = (effect, type, bonus, count) => played(effect, null, type, bonus, count);
        const SavingThrowType will = SavingThrowType.Will, fortitude = SavingThrowType.Fortitude;
        bool low = true, high = true;
        for (int turn = 0; turn < 2; turn++) { Level(ally, 9); low &= gets(eyebite, fortitude, 4, 2); Level(ally, 10); high &= gets(eyebite, fortitude, 0, 1); }
        Check(low, "C05B-1 Eyebite against 9 Hit Dice: fright is possible, +4 and two dice in one save");
        Check(high, "C05B-1 Eyebite against 10 Hit Dice: only sickness is possible, no bonus and one die, whichever recipient was read first");
        bool calm = true, nervous = true;
        for (int turn = 0; turn < 2; turn++) { calm &= gets(croak, will, 4, 1); Buff worn = Wear(ally, shaken); nervous &= gets(croak, will, 4, 2); ally.Descriptor.Buffs.RawFacts.Remove(worn); }
        Check(calm, "C05B-1 Terrifying Croak against an unshaken ally: the fear bonus and one die");
        Check(nervous, "C05B-1 and against an already shaken one: the fear bonus and two dice, in alternating order");
        Level(ally, 5); bool five = gets(causeFear, will, 4, 2); Level(ally, 6); Play(foe, ally, causeFear, null, 1); bool six = saves.All.Count == 0;
        Check(five && six, "C05B-1 Cause Fear up to 5 Hit Dice: the save inside the effect's conditions; above, the game rolls none");
        Level(ally, 4); bool weak = gets(presence, will, 4, 2); Level(ally, 5); bool strong = gets(presence, will, 0, 1);
        Check(weak && strong, "C05B-1 Frightful Presence frightens up to 4 Hit Dice and only shakes above");
        foreach (BlueprintAbility yes in new[] { fear, moan, tune, briar, blast }) Check(gets(yes, will, 4, 2), "C05B-1 " + objectNames[yes] + ": a failed Will save can frighten");
        foreach (BlueprintAbility no in new[] { doom, hold }) Check(gets(no, will, ReferenceEquals(no, doom) ? 4 : 0, 1), "C05B-1 " + objectNames[no] + " does not frighten");
        Check(gets(blast, SavingThrowType.Reflex, 4, 1) && saves.All.Count == 2, "C05B-1 another save of the same effect (Banshee Blast's Reflex half) is not one against fright");
        Level(ally, 6); bool within = gets(gaze, will, 4, 2); Level(ally, 7);
        Check(within && gets(gaze, will, 0, 1), "C05B-1 a weighted outcome counts only while its own condition holds");

        // Review r02: a feature with two attack triggers, whose other one is not running (Striking Fear). Each list is run as its trigger runs it.
        var deepest = Condition("DeepestFearEffectBuff", UnitCondition.Shaken, fearful, false); var striking = New<BlueprintFeature>("StrikingFearFeature");
        var sneak = New<Kingmaker.UnitLogic.Mechanics.Components.AddInitiatorAttackWithWeaponTrigger>("$sneak"); sneak.OnlySneakAttack = true; sneak.CriticalHit = true; sneak.Action = Do(When(Asks<ContextConditionHasFact>(c => c.Fact = shaken), Save(will, Saved(Apply(frightened), null)), null));
        var critical = New<Kingmaker.UnitLogic.Mechanics.Components.AddInitiatorAttackWithWeaponTrigger>("$critical"); critical.CriticalHit = true; critical.Action = Do(Save(will, Saved(Apply(deepest), null)));
        striking.ComponentsArray = new BlueprintComponent[] { sneak, critical }; Wear(ally, shaken);
        bool sibling = played(striking, critical.Action, will, 0, 1), escalates = played(striking, sneak.Action, will, 4, 2) && played(striking, critical.Action, will, 0, 1);
        ally.Descriptor.Buffs.RawFacts.RemoveAt(held);
        Check(sibling && escalates, "C05B-1 Striking Fear against a shaken ally: the ordinary critical's save has one die, the sneak critical's escalation two, and neither lends its die to the other");
        var loose = new RuleSavingThrow(ally, will, 15); loose.Reason = new MechanicsContext(foe, null, fear, null, null); dice.Clear(); Rulebook.Trigger(loose);
        Check(loose.D20.RollHistory.Count == 1 && loose.StatValue == 4, "C05B-1 a save that names no list of its own gets the fear bonus and, safely, no second die");

        // What the native buff rule and its handlers do to the fright itself.
        Level(ally, 1);
        ally.Descriptor.State.AddConditionImmunity(UnitCondition.Frightened); bool condition = gets(fear, will, 4, 1); ally.Descriptor.State.RemoveConditionImmunity(UnitCondition.Frightened);
        var immunity = New<BuffDescriptorImmunity>("$immune"); immunity.Descriptor = SpellDescriptor.Fear; var brave = New<BlueprintFeature>("Brave"); brave.Ranks = 1; brave.ComponentsArray = new BlueprintComponent[] { immunity };
        Feature courage = Learn(ally, brave); bool descriptor = gets(fear, will, 4, 1); ally.Descriptor.Progression.Features.RemoveFact(courage);
        var exact = New<SpecificBuffImmunity>("$exact"); exact.Buff = frightened; brave.ComponentsArray = new BlueprintComponent[] { exact }; courage = Learn(ally, brave);
        bool specific = gets(fear, will, 4, 1) && gets(moan, will, 4, 2); ally.Descriptor.Progression.Features.RemoveFact(courage);
        Check(condition && descriptor && specific && gets(fear, will, 4, 2), "C05B-1 a recipient immune to the condition, to fear effects or to that very buff cannot be frightened: one die");
        var swap = New<BuffSubstitutionOnApply>("$swap"); swap.GainedFact = frightened; swap.SubstituteBuff = laughter; var bracers = New<BlueprintFeature>("HermitKnightBracersFeature"); bracers.Ranks = 1; bracers.ComponentsArray = new BlueprintComponent[] { swap };
        Feature worn2 = Learn(ally, bracers); bool laughs = gets(fear, will, 4, 1) && gets(moan, will, 4, 2); swap = worn2.Components.OfType<BuffSubstitutionOnApply>().Single(); swap.SubstituteBuff = panicked; bool worse = gets(fear, will, 4, 2);
        ally.Descriptor.Progression.Features.RemoveFact(worn2);
        Check(laughs && worse && gets(fear, will, 4, 2), "C05B-1 bracers that turn Frightened into Hideous Laughter: one die against Fear, two against another panic or a substitute that frightens, two once they are off");
        Level(ally, 9); party.Add(ally); Set(ally.CombatState, "m_InCombat", true); difficulty = StatsAdjustmentsType.ExtraDecline;
        bool easy = gets(eyebite, fortitude, 0, 1) && gets(fear, will, 4, 2); ally.CombatState.StoryModeBuffImmunity = SpellDescriptor.Fear; bool again = gets(fear, will, 4, 1) && gets(doom, will, 4, 1); ally.CombatState.StoryModeBuffImmunity = SpellDescriptor.None;
        Set(ally.CombatState, "m_InCombat", false); bool peace = gets(eyebite, fortitude, 4, 2); Set(ally.CombatState, "m_InCombat", true); difficulty = StatsAdjustmentsType.StrongDecline; bool harder = gets(eyebite, fortitude, 4, 2);
        party.Remove(ally); difficulty = StatsAdjustmentsType.ExtraDecline; bool stranger = ally.IsInCombat && gets(eyebite, fortitude, 4, 2); Set(ally.CombatState, "m_InCombat", false); difficulty = StatsAdjustmentsType.None;

        // Review r03: the native suppression of buffs, by descriptor, by school and by the buff itself.
        var heart = New<BlueprintBuff>("UnbreakableHeartBuff"); heart.Stacking = StackingType.Stack; var still = New<SuppressBuffs>("$suppress"); heart.ComponentsArray = new BlueprintComponent[] { still };
        var school = New<SpellComponent>("$school"); school.School = SpellSchool.Necromancy; BlueprintAbility dread = Effect("Fear", fearful, will, Saved(Apply(frightened), Apply(shaken))); dread.ComponentsArray = dread.ComponentsArray.Concat(new BlueprintComponent[] { school }).ToArray();
        Func<SpellDescriptor, SpellSchool[], BlueprintBuff[], Func<bool>, bool> under = (kinds, schools, buffs, then) =>
        {
            still.Descriptor = kinds; still.Schools = schools; still.Buffs = buffs; Buff worn3 = ally.Descriptor.AddBuff(heart, ally, null);
            try { return then(); } finally { worn3.Remove(); }
        };
        var none = new SpellSchool[0]; var noBuff = new BlueprintBuff[0];
        bool heartened = under(SpellDescriptor.Fear | SpellDescriptor.Frightened, none, noBuff, () => gets(eyebite, fortitude, 0, 1) && gets(moan, will, 0, 1) && gets(fear, will, 4, 1) && gets(tune, will, 0, 1)) && gets(eyebite, fortitude, 4, 2);
        bool schooled = under(SpellDescriptor.None, new[] { SpellSchool.Necromancy }, noBuff, () => gets(dread, will, 4, 1) && gets(fear, will, 4, 2)) && gets(dread, will, 4, 2);
        bool named = under(SpellDescriptor.None, none, new[] { frightened }, () => gets(eyebite, fortitude, 0, 1) && gets(moan, will, 4, 2)) && under(SpellDescriptor.Poison, new[] { SpellSchool.Evocation }, new[] { shaken }, () => gets(dread, will, 4, 2));
        Check(heartened && schooled && named, "C05B-1 under an effect that suppresses the fright (Unbreakable Heart), by its descriptor, its spell's school or the buff itself: one die, and no bonus without the fear descriptor; two once it ends or when it suppresses something else");

        // Review r04: the game does not save what is suppressed, and a loaded effect does not suppress again. A recipient saved and loaded under
        // Unbreakable Heart, through the game's own serialization, post-load and turn-on, can be frightened although the effect still runs.
        still.Descriptor = SpellDescriptor.Fear | SpellDescriptor.Frightened; still.Schools = none; still.Buffs = noBuff; heart.AssetGuid = "6603b27034f694e44a407a9cdf77c67e";
        UnitEntityData kept = Person("fright-kept", 0, 0, 501f, false); kept.Descriptor.AddBuff(heart, kept, null); UnitEntityData saved = ally;
        ally = Reloaded(kept, heart, still, "fright-loaded"); Buff carried = On(ally, heart).Single(); bool running = carried.Active && carried.IsTurnedOn && carried.Components.Single() is SuppressBuffs && !ReferenceEquals(carried, On(kept, heart).Single());
        Cast(lion, call); Level(ally, 1); held = ally.Descriptor.Buffs.RawFacts.Count; bool loaded = gets(moan, will, 4, 2) && gets(eyebite, fortitude, 4, 2) && gets(doom, will, 4, 1);
        Buff fresh = ally.Descriptor.AddBuff(heart, ally, null); loaded &= gets(moan, will, 0, 1); fresh.Remove(); loaded &= gets(moan, will, 4, 2);
        ally = kept; Level(ally, 1); held = ally.Descriptor.Buffs.RawFacts.Count; bool unsaved = gets(moan, will, 0, 1) && gets(eyebite, fortitude, 0, 1);
        ally = saved; held = own;
        Check(running && loaded && unsaved, "C05B-1 Unbreakable Heart after a save and load still runs and suppresses nothing: two dice and +4 against Frightful Moan and Eyebite, one die again under a fresh one, and one for the unloaded recipient");

        // K05: Call of the Wild holds buffs down in a part of its own (Intellect Fortress; not Unbreakable Heart, CavalierLionWild.cs) and leaves the game's empty.
        // That mod's own patch keeps such a buff from acting; here only its part exists, so what is judged is the die and the bonus the Lion gives.
        gets = (effect, type, bonus, count) =>
        {
            Play(foe, ally, effect, null, 1, 1, 1, 1, 1, 1); var of = saves.All.Where(save => save.Type == type).ToArray();
            return of.Length == 1 && of[0].StatValue == bonus && of[0].D20.RollHistory.Count == count && !of[0].IsPassed;
        };
        Func<SpellDescriptor[], SpellSchool[], BlueprintBuff[], Func<bool>, bool> wild = (kinds, schools, buffs, then) =>
        {
            ally.Descriptor.Ensure<CallOfTheWild.BuffMechanics.UnitPartBuffSuppressSaved>().Hold(kinds, schools, buffs);
            try { return then(); } finally { ally.Descriptor.Remove<CallOfTheWild.BuffMechanics.UnitPartBuffSuppressSaved>(); }
        };
        var noKind = new SpellDescriptor[0];
        bool wildHeart = wild(new[] { SpellDescriptor.Fear | SpellDescriptor.Frightened }, none, noBuff, () => gets(eyebite, fortitude, 0, 1) && gets(moan, will, 0, 1) && gets(fear, will, 4, 1) && gets(doom, will, 4, 1)) && gets(eyebite, fortitude, 4, 2);
        Check(wildHeart, "K05 under fears held down in a part as Call of the Wild's (stand-in): one die against every fright, the bonus only with the fear descriptor, two dice once it ends");
        bool wildSchool = wild(noKind, new[] { SpellSchool.Necromancy }, noBuff, () => gets(dread, will, 4, 1) && gets(fear, will, 4, 2)), wildBuff = wild(noKind, none, new[] { frightened }, () => gets(eyebite, fortitude, 0, 1) && gets(moan, will, 4, 2));
        Check(wildSchool && wildBuff, "K05 the same by its school and by the buff itself, and only for those");
        Check(wild(noKind, none, noBuff, () => gets(eyebite, fortitude, 4, 2)) && wild(new[] { SpellDescriptor.Poison }, new[] { SpellSchool.Evocation }, new[] { shaken }, () => gets(dread, will, 4, 2)), "K05 that part empty, or holding down something else, takes no die away");
        bool unread = wild(noKind, none, noBuff, () => { ally.Descriptor.Get<CallOfTheWild.BuffMechanics.UnitPartBuffSuppressSaved>().Unreadable(); return gets(eyebite, fortitude, 0, 1) && gets(fear, will, 4, 1); });
        Check(unread, "K05 lists that cannot be read: no second die, and the fear bonus stays");
        gets = (effect, type, bonus, count) => played(effect, null, type, bonus, count);

        // Review r03: a die that replaces the save's result while the save completes is another effect's.
        var luck = new Replacement { Unit = ally }; EventBus.Subscribe(luck);
        Play(foe, ally, fear, null, 1, 20, 1, 20); bool mandatory = saves.All.Count == 1 && rolled == 3 && (int)saves.All[0].D20 == 1 && !saves.All[0].IsPassed && saves.All[0].StatValue == 4 && luck.Was == 20 && frightenedAfter;
        UnitEntityData other2 = Person("fright-second", 5, 1, 502f, false); Cast(other2, call);
        Play(foe, ally, fear, null, 1, 20, 1, 20); bool both = On(ally, BuffOf(call)).Count == 2 && saves.All.Count == 1 && rolled == 3 && (int)saves.All[0].D20 == 1 && frightenedAfter;
        EventBus.Unsubscribe(luck); Play(foe, ally, fear, null, 1, 20, 1, 20); bool plain = rolled == 2 && (int)saves.All[0].D20 == 20 && !frightenedAfter;
        foreach (Buff extra in On(ally, BuffOf(call)).Where(b => ReferenceEquals(b.Context.MaybeCaster, other2)).ToArray()) extra.Remove();
        Check(mandatory && both && plain, "C05B-1 Slinger's Luck replacing the better of 1 and 20 with a 1: three dice, the single replacement stands and the save fails, with one Lion or two");
        Check(easy && again && peace && harder && stranger, "C05B-1 on the easiest difficulty, in combat, Eyebite's sickness spares a party member its fright, and a fear already suffered the next one: one die; out of combat, on another difficulty or outside the party two");

        // What cannot be told gives no second die, unless every branch frightens. These lists are only read: the save is made as the native action makes it.
        MethodInfo from = K("Integration.CavalierFright").GetMethod("From", F);
        Func<GameAction[], int> asked = actions =>
        {
            var save = new RuleSavingThrow(ally, will, 15); save.Reason = new MechanicsContext(foe, null, hold, null, null);
            if (!ReferenceEquals(from.Invoke(null, new object[] { save, Save(will, actions) }), save)) return -1;
            int buffs = ally.Descriptor.Buffs.RawFacts.Count; saves.All.Clear(); EventBus.Subscribe(saves); dice.Clear(); Rulebook.Trigger(save); EventBus.Unsubscribe(saves);
            return saves.All.Count == 1 && ally.Descriptor.Buffs.RawFacts.Count == buffs && save.StatValue == (save.D20.RollHistory.Count == 2 ? 4 : 0) ? save.D20.RollHistory.Count : -1;
        };
        ForeignCondition.Asked = Getter.Asked = 0;
        var property = New<BlueprintUnitProperty>("MainWeaponDamageStatBonusProperty"); property.ComponentsArray = new BlueprintComponent[] { New<Getter>("$getter") };
        Func<ContextValueType, ContextValue> custom = kind => new ContextValue { ValueType = kind, CustomProperty = property };
        Condition foreign = New<ForeignCondition>("$foreign");
        Condition[] unknown = { foreign, Asks<ContextConditionDungeonStage>(null), Asks<ContextConditionIsFlatFooted>(null), Asks<ContextConditionCompare>(c => { c.CheckValue = custom(ContextValueType.CasterCustomProperty); c.TargetValue = 1; }),
            Asks<ContextConditionCompare>(c => { c.CheckValue = 1; c.TargetValue = custom(ContextValueType.TargetCustomProperty); }), Asks<ContextConditionCompareTargetHP>(c => c.Value = custom(ContextValueType.CasterCustomProperty)) };
        Check(unknown.All(c => asked(new[] { Saved(When(c, Apply(frightened), null), null) }) == 1 && asked(new[] { Saved(When(c, null, Apply(frightened)), null) }) == 1 && asked(new[] { Saved(When(c, Apply(frightened), Apply(panicked)), null) }) == 2) && ForeignCondition.Asked == 0 && Getter.Asked == 0,
            "C05B-1 a foreign condition, one that throws, one that runs a rule and a comparison with a custom property are unknown and, but for the throwing one, never asked: one die unless both branches frighten");
        Check(asked(new[] { Saved(When(Asks<ContextConditionCompare>(c => { c.CheckValue = 1; c.TargetValue = 1; }), Apply(frightened), null), null) }) == 2 && asked(new[] { Saved(When(Operation.Or, new[] { foreign, UpTo(20) }, Apply(frightened), null), null) }) == 2 &&
            asked(new[] { Saved(When(Operation.And, new[] { foreign, UpTo(1) }, Apply(frightened), null), null) }) == 1 && ForeignCondition.Asked == 0, "C05B-1 an ordinary comparison is asked, and a known condition beside an unknown one can decide");
        var toCaster = (ContextActionApplyBuff)Apply(frightened); toCaster.ToCaster = true;
        Check(asked(new[] { Saved(toCaster, null) }) == 1 && asked(new[] { Saved(null, Apply(frightened)) }) == 1 && asked(new[] { Saved(Save(will, Saved(Apply(frightened), null)), null) }) == 1, "C05B-1 a buff for the effect's caster, only for a successful save, or behind a further save does not count");

        // Graphs a foreign mod can build.
        var loop = (Conditional)When(Operation.And, new Condition[0], null, null); loop.IfTrue = Do(loop);
        var knot = (Conditional)When(foreign, null, null); knot.IfTrue = Do(knot); knot.IfFalse = Do(knot);
        Check(asked(new[] { loop, knot, Saved(loop, null) }) == 1 && asked(new[] { loop, Saved(knot, null), Saved(Apply(frightened), null) }) == 2, "C05B-1 an action that contains itself ends the reading, and a frightening sibling after it still counts");
        GameAction ladder = Apply(shaken); for (int rung = 0; rung < 40; rung++) ladder = When(foreign, ladder, ladder);
        GameAction shared = Apply(frightened);
        Check(asked(new[] { ladder }) == 1 && asked(new[] { ladder, When(foreign, shared, shared) }) == 2, "C05B-1 a shared graph of 2^40 paths is read once per action, and a shared frightening action still counts");
        GameAction deep = Apply(frightened); for (int level = 0; level < 20000; level++) deep = When(Operation.And, new Condition[0], deep, null);
        var wide = Enumerable.Range(0, 5000).Select(i => Saved(Apply(shaken), null)).ToArray();
        Check(asked(new[] { deep }) == 1 && asked(new[] { deep, Saved(Apply(frightened), null) }) == 2 && asked(wide.Concat(new[] { Saved(Apply(frightened), null) }).ToArray()) == 1, "C05B-1 past 64 levels or 1024 actions nothing more is read: no second die from there");
    }

    static void LionsCall()
    {
        BlueprintAbility call = AbilityOf(Granted(2)); BlueprintBuff buff = BuffOf(call);
        Clock(1000);
        UnitEntityData lion = Person("call-lion", 5, 4, 100f, false), near = Person("call-near", 0, 0, 100f + 18.288f + 0.49f, false), edge = Person("call-beyond", 0, 0, 100f + 18.288f + 0.52f, false),
            pet = Person("call-pet", 0, 0, 101f, false), foe = Person("call-foe", 0, 0, 101f, true), down = Person("call-down", 0, 0, 101f, false), behind = Person("call-behind", 0, 0, 103f, false), absent = Person("call-absent", 0, 0, 101f, false);
        down.Descriptor.State.LifeState = UnitLifeState.Unconscious; walled.Add(behind); Set(absent, "m_IsInGame", false);
        Cast(lion, call);
        Check(new[] { lion, near, pet }.All(u => On(u, buff).Count == 1) && new[] { edge, foe, down, behind, absent }.All(u => On(u, buff).Count == 0),
            "C05B-1 recipients at the cast: the cavalier, an ally whose footprint reaches 60 feet and a companion; not one just beyond, a foe, an unconscious or walled-off ally, or one not in the game");
        Check(Attack(near) == 1 && Attack(lion) == 1 && Damage(near) == 0 && near.Stats.SaveWill.ModifiedValue == 0 && On(near, buff)[0].EndTime == TimeSpan.FromSeconds(1030), "C05B-1 +1 competence on attacks, five rounds at level 5, no standing save bonus");
        Move(near, 400f); Move(edge, 101f);
        Check(On(near, buff).Count == 1 && On(edge, buff).Count == 0, "C05B-1 the recipients are those of the cast: leaving keeps it, arriving gains nothing");

        RuleSavingThrow save = Throw(foe, near, fear, SavingThrowType.Will, 3, 17);
        Check((int)save.D20 == 17 && save.D20.RollHistory.SequenceEqual(new[] { 3, 17 }) && rolled == 2 && save.StatValue == 4 && save.IsPassed && near.Stats.SaveWill.ModifiedValue == 0, "C05B-1 a Fear save rolls twice, keeps the better (17 over 3) and adds +4 competence for that save only");
        save = Throw(foe, near, fear, SavingThrowType.Will, 17, 3);
        Check((int)save.D20 == 17 && rolled == 2, "C05B-1 the better is kept in either order");
        save = Throw(foe, edge, fear, SavingThrowType.Will, 3, 17);
        Check((int)save.D20 == 3 && rolled == 1 && save.StatValue == 0, "C05B-1 control: without the call one roll and no bonus");
        save = Throw(foe, near, doom, SavingThrowType.Will, 3, 17);
        Check((int)save.D20 == 3 && rolled == 1 && save.StatValue == 4, "C05B-1 a fear save that cannot frighten (Doom) gets +4 and one roll");
        save = Throw(foe, near, blast, SavingThrowType.Reflex, 17);
        Check(rolled == 1 && save.StatValue == 4, "C05B-1 Banshee Blast's Reflex save (fear descriptor) gets +4 and one roll");
        save = Throw(foe, near, moan, SavingThrowType.Will, 3, 17);
        Check(rolled == 2 && save.StatValue == 4, "C05B-1 a panicking effect without the native fear descriptor (Frightful Moan) gets both");
        foreach (BlueprintAbility unrelated in new[] { fireball, hold }) { save = Throw(foe, near, unrelated, ReferenceEquals(unrelated, fireball) ? SavingThrowType.Reflex : SavingThrowType.Will, 3, 17); Check(rolled == 1 && save.StatValue == 0, "C05B-1 " + objectNames[unrelated] + ": nothing"); }
        rolled = 0; Rulebook.Trigger(new RuleRollD20(near));
        Check(rolled == 1, "C05B-1 a d20 that is not a save's is untouched");

        Clock(1012);
        Cast(lion, call);
        save = Throw(foe, pet, fear, SavingThrowType.Will, 3, 4, 17);
        Check(On(pet, buff).Count == 1 && On(pet, buff)[0].EndTime == TimeSpan.FromSeconds(1042) && rolled == 2 && (int)save.D20 == 4 && Attack(pet) == 1, "C05B-1 recasting renews the one buff for five full rounds: still one extra roll and +1");
        Check(On(near, buff).Count == 1 && On(near, buff)[0].EndTime == TimeSpan.FromSeconds(1030) && On(edge, buff).Count == 1, "C05B-1 an ally out of the new call's range keeps the earlier one to its own end");
        UnitEntityData second = Person("call-second", 2, 1, 102f, false);
        Cast(second, call);
        save = Throw(foe, pet, fear, SavingThrowType.Will, 3, 4, 17);
        Check(On(pet, buff).Count == 2 && rolled == 2 && save.StatValue == 4 && Attack(pet) == 1, "C05B-1 a second Lion (+1) is its own source: the better +4 counts once, the attack bonus once, one extra roll");
        Clock(1024.5); Tick(pet);
        Check(On(pet, buff).Count == 1 && ReferenceEquals(On(pet, buff)[0].Context.MaybeCaster, lion), "C05B-1 the second Lion's two rounds end alone");
        lion.Stats.Charisma.BaseValue = 10; save = Throw(foe, pet, fear, SavingThrowType.Will, 3, 4);
        Check(save.StatValue == 4, "C05B-1 the Charisma bonus is the one at the cast");
        Check(typeof(MechanicsContext).GetField("m_SharedValues", F).GetCustomAttributes(typeof(JsonPropertyAttribute), true).Length == 1 && typeof(Buff).GetField("m_Context", F).GetCustomAttributes(typeof(JsonPropertyAttribute), true).Length == 1,
            "C05B-1 and the native save keeps it with the buff");
        var banner = pet.Stats.SaveWill.AddModifier(2, (Fact)null, null, ModifierDescriptor.Morale); var lower = pet.Stats.SaveWill.AddModifier(3, (Fact)null, null, ModifierDescriptor.Competence); save = Throw(foe, pet, fear, SavingThrowType.Will, 3, 4);
        Check(save.StatValue == 6, "C05B-1 a Banner's morale bonus adds, a lower competence bonus does not (+2 +4)");
        banner.Remove(); lower.Remove();
        foreach (bool best in new[] { true, false })
        {
            var rival = New<OtherReroll>("$rival" + best); rival.Best = best;
            var other = New<BlueprintBuff>("Rival" + best); other.Stacking = StackingType.Stack; other.ComponentsArray = new BlueprintComponent[] { rival };
            Buff later = pet.Descriptor.AddBuff(other, pet, null); save = Throw(foe, pet, fear, SavingThrowType.Will, 3, 9, 17); int after = (int)save.D20, count = rolled; later.Remove();
            UnitEntityData fresh = Person("call-order-" + best, 0, 0, 101f, false); fresh.Descriptor.AddBuff(other, fresh, null); Cast(second, call);
            save = Throw(foe, fresh, fear, SavingThrowType.Will, 3, 9, 17);
            Check(count == 2 && rolled == 2 && after == (best ? 9 : 3) && (int)save.D20 == after, "C05B-1 with another effect's " + (best ? "better" : "worse") + "-of-two on the same save: still two dice and that effect's own choice, in either order");
        }
        Clock(1042); Tick(pet, lion);
        save = Throw(foe, lion, fear, SavingThrowType.Will, 3, 17);
        Check(On(lion, buff).Count == 0 && Attack(lion) == 0 && save.StatValue == 0 && rolled == 1, "C05B-1 after its rounds the bonus and the extra roll are gone");
        lion.Stats.Charisma.BaseValue = 4; Cast(lion, call); save = Throw(foe, lion, fear, SavingThrowType.Will, 3, 17);
        Check(Attack(lion) == 1 && save.StatValue == 0 && rolled == 2, "C05B-1 a negative Charisma modifier counts as 0; the attack bonus and the extra roll remain");
        Set(near.Descriptor.Buffs, "m_IsOwnerAlive", true); near.Descriptor.State.LifeState = UnitLifeState.Dead; Clock(1013); Tick(near);
        Check(On(near, buff).Count == 0, "C05B-1 a dead recipient loses it (native)");
        walled.Clear();
    }

    static void ForTheKing()
    {
        BlueprintAbility king = AbilityOf(Granted(8)), call = AbilityOf(Granted(2)); BlueprintBuff buff = BuffOf(king);
        foreach (int charisma in new[] { -2, 0, 4 })
        {
            Clock(2000);
            UnitEntityData solo = Person("king-" + charisma, 8, charisma, 1000f + 100f * charisma, false);
            Cast(solo, king);
            Check(On(solo, buff).Count == 1 && Attack(solo) == Math.Max(0, charisma) && Damage(solo) == Math.Max(0, charisma), "C05B-2 Charisma " + charisma + ": +" + Math.Max(0, charisma) + " competence on attacks and damage, the cavalier included");
        }
        UnitEntityData lion = Person("king-lion", 8, 4, 3000f, false), near = Person("king-near", 0, 0, 3000f + 9.144f + 0.49f, false), far = Person("king-far", 0, 0, 3000f + 9.144f + 0.52f, false), foe = Person("king-foe", 0, 0, 3001f, true);
        Cast(lion, king); Cast(lion, call);
        Check(Attack(near) == 4 && Damage(near) == 4 && Attack(far) == 1 && Damage(far) == 0 && Attack(foe) == 0, "C05B-2 30 feet to the footprint; with Lion's Call the higher competence applies (+4, not +5), beyond it only the call's +1");
        UnitEntityData weaker = Person("king-weaker", 8, 2, 3001f, false); Cast(weaker, king);
        near.Stats.AdditionalAttackBonus.AddModifier(2, (Fact)null, null, ModifierDescriptor.Morale);
        Check(On(near, buff).Count == 2 && Attack(near) == 6 && Damage(near) == 4, "C05B-2 a second Lion's +2 does not add; a Banner's morale bonus does");
        Clock(2005.9); Tick(lion, near); bool held = On(near, buff).Count == 2;
        Clock(2006); Tick(lion, near);
        Check(held && On(near, buff).Count == 0 && Attack(near) == 3 && Damage(near) == 0, "C05B-2 real time: it holds until six seconds and is gone at six; the call's +1 returns");
        turnBased = true; turnStart = TimeSpan.FromSeconds(3000); Clock(3000); turnOf = lion;
        Cast(lion, king);
        turnStart = TimeSpan.FromSeconds(3005.5); turnOf = foe; Tick(near); bool others = On(near, buff).Count == 1;
        turnStart = TimeSpan.FromSeconds(3006); Tick(near); bool third = On(near, buff).Count == 1;
        turnOf = lion; Tick(near);
        Check(others && third && On(near, buff).Count == 0, "C05B-2 turn-based: it lasts through the others' turns and ends at the start of the cavalier's next turn");
        turnBased = false; turnOf = null;
    }

    static void Party(bool fighting) { Set(game.Player, "IsInCombat", fighting); EventBus.RaiseEvent<IPartyCombatHandler>(h => h.HandlePartyCombatStateChanged(fighting)); }
    static void Joins(UnitEntityData unit) { Set(unit.CombatState, "m_InCombat", true); EventBus.RaiseEvent<IUnitCombatHandler>(h => h.HandleUnitJoinCombat(unit)); }
    static void Leaves(UnitEntityData unit) { Set(unit.CombatState, "m_InCombat", false); EventBus.RaiseEvent<IUnitCombatHandler>(h => h.HandleUnitLeaveCombat(unit)); }

    // C05B-2, once per combat: the native resource, its native spend and the product's renewals on the genuine event bus.
    static void CombatUse()
    {
        BlueprintAbility king = AbilityOf(Granted(8)); var uses = king.GetComponent<AbilityResourceLogic>(); var fighting = king.GetComponent<AbilityCasterInCombat>();
        UnitEntityData lion = Person("use-lion", 8, 4, 5000f, false), friend = Person("use-friend", 0, 0, 5001f, false);
        Blueprinted(lion, friend);
        Set(game.Player, "IsInCombat", false);
        // The granted ability's own fact is not under test here; the resource and its renewal are.
        BlueprintFeature feature = Granted(8); BlueprintComponent[] all = feature.ComponentsArray; feature.ComponentsArray = all.Where(c => !(c is AddFacts)).ToArray();
        Feature fact = Learn(lion, feature); feature.ComponentsArray = all;
        Func<int> left = () => lion.Descriptor.Resources.GetResourceAmount(uses.RequiredResource);
        Func<bool> offered = () => fighting.CorrectCaster(lion) && uses.IsAvailableFor(Data(lion, king));
        Check(left() == 1 && !offered(), "C05B-2 the feature brings one use; outside an encounter it is not castable");
        Joins(lion); Party(true);
        Check(offered(), "C05B-2 castable in a fight");
        uses.Spend(Data(lion, king));
        Check(left() == 0 && !offered(), "C05B-2 the engine's spend at the cast leaves none for this fight (a cancelled cast never reaches it)");
        Joins(friend); Leaves(friend); Leaves(lion); Joins(lion); Joins(lion);
        Check(left() == 0, "C05B-2 another unit joining or leaving, or the cavalier falling out and back in while the party fights on, renews nothing");
        // A saved fight: the amount is part of the native save, and the product's own restoration re-enters combat without a join event.
        Check(typeof(UnitAbilityResource).GetProperty("Amount").GetCustomAttributes(typeof(JsonPropertyAttribute), true).Length == 1 && typeof(UnitAbilityResourceCollection).GetProperty("PersistantResources").GetCustomAttributes(typeof(JsonPropertyAttribute), true).Length == 1,
            "C05B-2 the native save keeps the spent amount");
        Set(lion.CombatState, "m_InCombat", false); Set(game.Player, "IsInCombat", false);
        // The restoration itself reads the engine clock, so its one way into combat is read from its code and then run.
        var enters = HarmonyLib.PatchProcessor.GetOriginalInstructions(K("Integration.NativeCombatActorPersistence").GetMethod("RestoreActor", F), null).Select(i => i.operand as MethodInfo).Where(m => m != null && m.Name == "JoinCombat").ToArray();
        Set(lion, "Commands", typeof(UnitCommands).GetConstructor(F, null, new[] { typeof(UnitEntityData) }, null).Invoke(new object[] { lion }));
        lion.CombatState.JoinCombat();
        Party(true);
        Check(enters.Length == 1 && enters[0].DeclaringType == typeof(UnitCombatState) && lion.CombatState.IsInCombat && left() == 0, "C05B-2 loading into the saved fight (the product's restoration joins the native combat state, which raises no unit join; then the native party event) renews nothing");
        Leaves(lion); Party(false);
        Check(left() == 1 && !offered(), "C05B-2 the end of the combat renews it, still only for the next fight");
        uses.Spend(Data(lion, king)); Joins(lion); Party(true);
        Check(offered(), "C05B-2 a new fight renews a use spent in one whose end this unit never saw");
        uses.Spend(Data(lion, king)); Party(false); Party(false);
        Check(left() == 1, "C05B-2 never more than one use");
        lion.Descriptor.Progression.Features.RemoveFact(fact); Party(true); Party(false);
        Check(!lion.Descriptor.Resources.ContainsResource(uses.RequiredResource), "C05B-2 retraining removes the use and its renewal");
    }
    // Native AbilityResourceLogic.Spend reads the unit's own blueprint (the cheat flag).
    static void Blueprinted(params UnitEntityData[] units)
    {
        foreach (UnitEntityData unit in units) Set(unit.Descriptor, "Blueprint", New<BlueprintUnit>(unit.UniqueId + "-blueprint"));
    }

    // What the native attack log adds up for this calculation (AttackLogMessage.AppendArmorClassBreakdown and StatModifiersBreakdown,
    // whose text needs the engine): the base, the rule's own terms and bonus sources, and the stat's displayed modifiers after the rule.
    static int Listed(RuleCalculateAC rule, out string lions)
    {
        lions = string.Join(",", rule.BonusSources.Select(b => b.Bonus.ToString()).ToArray());
        return rule.Target.Stats.AC.BaseValue + rule.BrilliantEnergyBonus + rule.BlindnessBonus + rule.HelplessBonus + rule.ProneBonus + rule.BonusSources.Sum(b => b.Bonus) +
            rule.Target.Stats.AC.GetDisplayModifiers().Where(m => (!rule.IsTargetFlatFooted || ModifiableValueArmorClass.AllowedForFlatFooted(m)) && (!rule.AttackType.IsTouch() || ModifiableValueArmorClass.AllowedForTouch(m))).Sum(m => m.ModValue);
    }

    // An effect that takes the target's shield away by adding its raw shield modifiers up, from the target's own handler and so before an
    // attacker's Brilliant Energy is known (as installed mods do), and the native Brilliant Energy's own place, the attacker's handler.
    public sealed class RawShieldLoss : ITargetRulebookHandler<RuleCalculateAC>
    {
        public UnitEntityData Unit; public bool On; public Fact Source;
        public UnitEntityData GetSubscribingUnit() { return Unit; }
        public void OnEventAboutToTrigger(RuleCalculateAC evt) { if (On && !evt.AttackType.IsTouch()) evt.AddBonus(-evt.Target.Stats.AC.Modifiers.Where(m => m.ModDescriptor == ModifierDescriptor.Shield).Sum(m => m.ModValue), Source); }
        public void OnEventDidTrigger(RuleCalculateAC evt) { }
    }
    public sealed class Energy : IInitiatorRulebookHandler<RuleCalculateAC>
    {
        public UnitEntityData Unit; public bool On; public Fact Source;
        public UnitEntityData GetSubscribingUnit() { return Unit; }
        public void OnEventAboutToTrigger(RuleCalculateAC evt) { if (On) evt.BrilliantEnergy = Source; }
        public void OnEventDidTrigger(RuleCalculateAC evt) { }
    }
    // An effect that takes armor class from this one attack and has nothing to do with shields.
    public sealed class Unrelated : ITargetRulebookHandler<RuleCalculateAC>
    {
        public UnitEntityData Unit; public bool On; public Fact Source;
        public UnitEntityData GetSubscribingUnit() { return Unit; }
        public void OnEventAboutToTrigger(RuleCalculateAC evt) { if (On) evt.AddBonus(-2, Source); }
        public void OnEventDidTrigger(RuleCalculateAC evt) { }
    }
    // K05: a shield another mod adds for this one attack in the target's own handler, after the Lion's.
    public sealed class LateShield : ITargetRulebookHandler<RuleCalculateAC>
    {
        public UnitEntityData Unit; public int Value; public bool Stacks;
        public UnitEntityData GetSubscribingUnit() { return Unit; }
        public void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            if (Value == 0) return; var given = evt.Target.Stats.AC.AddModifier(Value, (Fact)null, "late", ModifierDescriptor.Shield); evt.AddTemporaryModifier(given);
            if (Stacks) { given.StackMode = ModifiableValue.StackMode.ForceStack; evt.Target.Stats.AC.UpdateValue(); }
        }
        public void OnEventDidTrigger(RuleCalculateAC evt) { }
    }
    static void ForeignShields()
    {
        BlueprintFeature liege = Granted(15); UnitEntityData ally = Person("k05-ally", 0, 0, 9202f, false), foe = Person("k05-foe", 0, 0, 9203f, true), lion = Person("k05-lion", 15, 0, 9200f, false);
        var dance = New<BlueprintBuff>("IrresistibleDanceBuff"); dance.ComponentsArray = new BlueprintComponent[] { New<CallOfTheWild.NewMechanics.RemoveShieldACBonus>("$strip") };
        var dancing = Blank<Buff>(); Set(dancing, "Blueprint", dance); Set(dancing, "m_Components", new List<GameLogicComponent>());
        var loss = new RawShieldLoss { Unit = ally, Source = dancing }; var energy = new Energy { Unit = foe, Source = dancing }; var late = new LateShield { Unit = ally };
        foreach (object one in new object[] { late, loss, energy }) EventBus.Subscribe(one);
        try
        {
            Learn(lion, liege); int cases = 0, wrong = 0, log = 0; string example = "";
            foreach (int equipped in new[] { 0, 1, 2, 5 }) foreach (int coming in new[] { 0, 1, 2, 4 }) foreach (bool stacks in new[] { false, true }) foreach (AttackType type in new[] { AttackType.Melee, AttackType.Touch }) foreach (bool surprised in new[] { false, true }) foreach (bool lost in new[] { false, true }) foreach (bool brilliant in new[] { false, true })
            {
                ModifiableValue.Modifier worn = equipped == 0 ? null : ally.Stats.AC.AddModifier(equipped, (Fact)null, "worn", ModifierDescriptor.Shield);
                energy.On = brilliant; late.Value = coming; late.Stacks = stacks; loss.On = lost; int[] seen = new int[2]; string[] sums = new string[2];
                foreach (int near in new[] { 0, 1 })
                {
                    Move(lion, near == 1 ? 9200f : 9700f); flat = surprised; var attack = Rulebook.Trigger(new RuleCalculateAC(foe, ally, type)); flat = false; seen[near] = attack.TargetAC;
                    string named; int listed = Listed(attack, out named); // A shield that lasts for the attack only is never in the game's log: the log may be off by as much as it is without him.
                    sums[near] = "off by " + (listed - attack.TargetAC) + (attack.BonusSources.Count(b => ReferenceEquals(b.Source == null ? null : b.Source.Blueprint, liege)) <= 1 ? "" : ", twice [" + named + "]");
                }
                if (worn != null) worn.Remove(); cases++;
                // What +2 adds beyond the best shield that does not stack; nothing against a touch attack or where the shield is taken away.
                int best = Math.Max(equipped, stacks ? 0 : coming), due = type == AttackType.Touch || lost || brilliant ? 0 : Math.Max(0, 2 - best);
                string at = "shield " + equipped + ", late " + coming + (stacks ? " stacking, " : ", ") + type + (surprised ? " flat-footed" : "") + (lost ? ", stripped" : "") + (brilliant ? ", brilliant" : "") + ": " + seen[0] + " to " + seen[1];
                // Both losses in one attack he covers: the shield is gone once, and no more than it. A touch attack he leaves as it is.
                int expected = lost && brilliant && type != AttackType.Touch ? 10 : seen[0] + due;
                if (seen[1] != expected) { wrong++; example = at; } if (sums[1] != sums[0]) { log++; example = sums[1] + " / " + sums[0] + " " + at; }
            }
            Check(cases == 512 && wrong == 0, "K05 beside a shield, another mod's late one, Irresistible Dance and Brilliant Energy, in every combination, the Lion gives what +2 adds, costs the ally nothing, and where both take the shield it is lost once (" + cases + " cases, " + wrong + " wrong) " + example);
            Check(log == 0, "K05 and the attack log still adds up as it does without him " + (log == 0 ? "" : example));
            loss.On = energy.On = true; loss.Source = null; late.Value = 0; var small = ally.Stats.AC.AddModifier(1, (Fact)null, null, ModifierDescriptor.Shield); Move(lion, 9200f); int unnamed = AC(foe, ally); loss.On = false; energy.On = false; int plain = AC(foe, ally); small.Remove();
            Check(unnamed == 8 && plain == 12, "K05 control: a shield taken away by an effect this mod does not know is not guessed at (" + unnamed + ", " + plain + ")");
            Check(ally.Stats.AC.ModifiedValue == 10, "K05 nothing is left on the ally's armor class");
        }
        finally { foreach (object one in new object[] { late, loss, energy }) EventBus.Unsubscribe(one); Move(lion, 9900f); }
    }

    // The rider's shield on its mount changing in the very event phase the Lions answer.
    static Action settles;
    public static bool Settle() { if (settles != null) settles(); return false; }

    // Reviews r01 and r02, with the product's own Mounted Shield service listening before or after the Lions on the native bus.
    static void BrilliantEnergyAndLog()
    {
        BlueprintFeature liege = Granted(15);
        Type service = K("Integration.MountedShieldService");
        object shields = FormatterServices.GetUninitializedObject(service);
        var rider = Blank<Feature>(); var feat = New<BlueprintFeature>("MountedShield"); feat.AssetGuid = (string)K("Integration.HorseCompanionBlueprintService").GetField("MountedShieldFeatureGuid", F).GetRawConstantValue();
        Set(rider, "Blueprint", feat); Set(rider, "m_Components", new List<GameLogicComponent>());
        int cases = 0, wrongAc = 0, wrongLoss = 0, wrongLog = 0, together = 0, wrongBoth = 0; string example = "", bothExample = "";
        var settling = new HarmonyLib.Harmony("kmc.test.cavalier.lion.settle"); FieldInfo present = service.GetField("<Current>k__BackingField", F);
        foreach (bool lionsFirst in new[] { true, false })
        {
            UnitEntityData ally = Person("energy-ally-" + lionsFirst, 0, 0, 9002f, false), foe = Person("energy-foe-" + lionsFirst, 0, 0, 9003f, true);
            var lions = new[] { Person("energy-lion-a" + lionsFirst, 15, 0, 9000f, false), Person("energy-lion-b" + lionsFirst, 15, 0, 9004f, false) };
            var loss = new RawShieldLoss { Unit = ally }; var energy = new Energy { Unit = foe, Source = rider }; EventBus.Subscribe(loss); EventBus.Subscribe(energy);
            if (!lionsFirst) EventBus.Subscribe(shields);
            foreach (UnitEntityData lion in lions) Learn(lion, liege);
            if (lionsFirst) EventBus.Subscribe(shields);
            foreach (int equipped in new[] { 0, 2, 5 }) foreach (int mounted in new[] { 0, 2, 4 }) foreach (AttackType type in new[] { AttackType.Melee, AttackType.Touch }) foreach (bool surprised in new[] { false, true }) foreach (bool lost in new[] { false, true }) foreach (bool brilliant in new[] { false, true })
            {
                int control = 0; loss.On = lost; energy.On = brilliant;
                ModifiableValue.Modifier worn = equipped == 0 ? null : ally.Stats.AC.AddModifier(equipped, (Fact)null, null, ModifierDescriptor.Shield);
                var feature = mounted == 0 ? null : (ModifiableValue.Modifier)service.GetMethod("AddMountShieldBonus", F).Invoke(null, new object[] { ally.Stats.AC, mounted, rider });
                foreach (int near in new[] { 0, 1, 2 })
                {
                    for (int i = 0; i < 2; i++) Move(lions[i], i < near ? 9000f + 4f * i : 9500f);
                    flat = surprised; var attack = Rulebook.Trigger(new RuleCalculateAC(foe, ally, type)); flat = false; cases++;
                    string named; int listed = Listed(attack, out named); int best = Math.Max(equipped, mounted);
                    string at = near + " Lions, shield " + equipped + ", Mounted Shield " + mounted + ", " + type + (brilliant ? " brilliant" : "") + (lost ? " shield loss" : "") + ": ";
                    if (near == 0) control = attack.TargetAC;
                    // With neither loss the best shield counts once; with one, the Lions change nothing; with both, a shield the Lions do not improve.
                    if (!lost && !brilliant) { if (attack.TargetAC != 10 + (type == AttackType.Touch ? 0 : Math.Max(near > 0 ? 2 : 0, best))) { wrongAc++; example = at + attack.TargetAC; } }
                    else if (!(lost && brilliant && best < 2) && attack.TargetAC != control) { wrongLoss++; example = at + attack.TargetAC + " not " + control; }
                    if (!lost && brilliant && type == AttackType.Melee && attack.TargetAC != 10) { wrongLoss++; example = at + attack.TargetAC + " not 10"; }
                    if ((!lost || type == AttackType.Touch) && listed != attack.TargetAC || attack.BonusSources.Count(b => b.Source != null) > 1) { wrongLog++; example = "log " + listed + " [" + named + "] for " + attack.TargetAC + ": " + at; }
                }
                if (worn != null) worn.Remove(); if (feature != null) feature.Remove();
            }
            loss.On = energy.On = false;
            // The Mounted Shield's own settlement beside the Lions' where known effects take the shield together: 10 in every case, so nothing is given back twice.
            var dance = New<BlueprintBuff>("IrresistibleDanceBuff"); dance.ComponentsArray = new BlueprintComponent[] { New<CallOfTheWild.NewMechanics.RemoveShieldACBonus>("$strip") }; var dancing = Blank<Buff>(); Set(dancing, "Blueprint", dance); Set(dancing, "m_Components", new List<GameLogicComponent>());
            var coming = new LateShield { Unit = ally }; var known = new RawShieldLoss { Unit = ally, Source = dancing, On = true }; var again = new RawShieldLoss { Unit = ally, Source = dancing }; EventBus.Subscribe(coming); EventBus.Subscribe(known); EventBus.Subscribe(again); Move(lions[0], 9000f); Move(lions[1], 9500f);
            foreach (int equipped in new[] { 0, 1, 5 }) foreach (int mounted in new[] { 0, 2, 4 }) foreach (int after in new[] { 0, 4 }) foreach (string both in new[] { "DE", "DD", "DDE" })
            {
                ModifiableValue.Modifier worn = equipped == 0 ? null : ally.Stats.AC.AddModifier(equipped, (Fact)null, null, ModifierDescriptor.Shield);
                var feature = mounted == 0 ? null : (ModifiableValue.Modifier)service.GetMethod("AddMountShieldBonus", F).Invoke(null, new object[] { ally.Stats.AC, mounted, rider });
                again.On = both.StartsWith("DD"); energy.On = both.EndsWith("E"); coming.Value = after; int found = AC(foe, ally); together++;
                if (found != 10) { wrongBoth++; if (bothExample == "") bothExample = "shield " + equipped + ", Mounted Shield " + mounted + ", late " + after + ", " + both + ": " + found; }
                if (worn != null) worn.Remove(); if (feature != null) feature.Remove();
            }
            energy.On = false; EventBus.Unsubscribe(known); EventBus.Unsubscribe(again); EventBus.Unsubscribe(coming);
            // The mount's shield appears only when the event itself settles it.
            for (int i = 0; i < 2; i++) Move(lions[i], 9000f + 4f * i);
            ModifiableValue.Modifier late = null; settles = () => { if (late == null) late = (ModifiableValue.Modifier)service.GetMethod("AddMountShieldBonus", F).Invoke(null, new object[] { ally.Stats.AC, 1, rider }); };
            settling.Patch(service.GetMethod("SettleMount", F), new HarmonyLib.HarmonyMethod(typeof(CavalierLionProbe).GetMethod("Settle", F))); present.SetValue(null, shields);
            int settled; try { settled = AC(foe, ally); } finally { present.SetValue(null, null); settling.UnpatchAll("kmc.test.cavalier.lion.settle"); settles = null; }
            Check(settled == 12 && late != null, "C05B-3 a Mounted Shield that appears in the same event phase is counted by the Lions, " + (lionsFirst ? "who are" : "though it is") + " asked first: 12, not 13");
            if (late != null) late.Remove();
            EventBus.Unsubscribe(shields); EventBus.Unsubscribe(loss); EventBus.Unsubscribe(energy);
            Check(ally.Stats.AC.ModifiedValue == 10, "C05B-3 no shield modifier is left on the ally");
            foreach (UnitEntityData lion in lions) lion.Descriptor.Progression.Features.RemoveFact(lion.Descriptor.Progression.Features.GetFact(liege));
        }
        Check(cases == 864 && wrongAc == 0, "C05B-3 with 0, 1 or 2 Lions, no, a weaker or a stronger shield and Mounted Shield beside them: the best shield once (" + cases + " cases in all) " + (wrongAc == 0 ? "" : example));
        Check(wrongLoss == 0, "C05B-3 an effect that takes the raw shield modifiers away, before the attacker's side is known, and native Brilliant Energy each leave the armor class it has with no Lion near " + (wrongLoss == 0 ? "" : example));
        Check(together == 108 && wrongBoth == 0, "KI09A2 with the Mounted Shield's own settlement listening before or after: a shield that known effects take together is gone once, armor class 10 (" + together + " cases, " + wrongBoth + " wrong) " + bothExample);
        Check(wrongLog == 0, "C05B-3 the attack log's list adds up to the armor class, the Lions' part named at most once " + (wrongLog == 0 ? "" : example));
        UnitEntityData knight = Person("log-lion", 8, 0, 9600f, false), mark = Person("log-mark", 0, 0, 9601f, true), other = Person("log-other", 0, 0, 9601f, true);
        Feature dodge = Learn(knight, Granted(1)); Mark(knight, mark);
        bool adds = true;
        foreach (AttackType type in new[] { AttackType.Melee, AttackType.Touch }) foreach (bool surprised in new[] { false, true }) foreach (UnitEntityData attacker in new[] { mark, other })
        {
            flat = surprised; var attack = Rulebook.Trigger(new RuleCalculateAC(attacker, knight, type)); flat = false;
            string named; int listed = Listed(attack, out named); bool bonus = ReferenceEquals(attacker, mark) && !surprised;
            adds &= listed == attack.TargetAC && attack.TargetAC == (bonus ? 13 : 10) && named == (bonus ? "3" : "") && attack.BonusSources.All(b => ReferenceEquals(b.Source, dodge));
        }
        Check(adds, "C05B-1 the dodge bonus is listed by name when it counted (the mark's ordinary and touch attacks) and not when it did not (flat-footed, a bystander)");
    }

    static void ShieldOfTheLiege()
    {
        // Footprint to footprint within the native melee reach: 0.5 + 0.5 + 1.5 metres.
        UnitEntityData lion = Person("liege-lion", 15, 0, 7000f, false), ally = Person("liege-ally", 0, 0, 7002.49f, false), foe = Person("liege-foe", 0, 0, 7003f, true);
        int none = AC(foe, ally);
        Feature fact = Learn(lion, Granted(15));
        flat = true; int surprised = AC(foe, ally); flat = false;
        Check(none == 10 && AC(foe, ally) == 12 && surprised == 12 && AC(foe, ally, AttackType.Touch) == 10 && AC(foe, lion) == 10 && AC(ally, foe) == 10 && ally.Stats.AC.ModifiedValue == 10,
            "C05B-3 +2 shield for an adjacent ally (flat-footed too, not against touch); not before the feature, for the cavalier or a foe, and nothing left on the ally");
        Move(ally, 7002.51f); bool away = AC(foe, ally) == 10; Move(ally, 7002.49f);
        Check(away && AC(foe, ally) == 12, "C05B-3 it ends one step out of adjacency and returns with it, at each attack");
        walled.Add(ally); Check(AC(foe, ally) == 10, "C05B-3 not through a wall"); walled.Clear();
        ModifiableValue.Modifier shield = ally.Stats.AC.AddModifier(1, (Fact)null, null, ModifierDescriptor.Shield); int weak = AC(foe, ally); shield.Remove();
        shield = ally.Stats.AC.AddModifier(5, (Fact)null, null, ModifierDescriptor.Shield); int strong = AC(foe, ally), plain = ally.Stats.AC.ModifiedValue; shield.Remove();
        Check(weak == 12 && strong == 15 && plain == 15, "C05B-3 over a +1 shield the better +2 applies once; a stronger +5 shield keeps its own value (native shield stacking)");
        UnitEntityData second = Person("liege-second", 15, 0, 7003f, false); Feature other = Learn(second, Granted(15));
        Check(AC(foe, ally) == 12 && AC(foe, lion) == 10 && AC(foe, second) == 10, "C05B-3 two Lions give one +2");
        Move(second, 7002f);
        Check(AC(foe, lion) == 12 && AC(foe, second) == 12, "C05B-3 and two adjacent Lions shield each other");
        second.Descriptor.Progression.Features.RemoveFact(other);
        Check(AC(foe, lion) == 10 && AC(foe, second) == 12, "C05B-3 retraining out of the order ends that Lion's shield at once");
        Move(second, 7500f);

        // The pair: a rider stands where its mount stands, with the mount's footprint.
        UnitEntityData horse = Person("liege-horse", 0, 0, 7000f, false); bodies[horse.View] = 1.2f; Move(ally, 7003.1f);
        bool onFoot = AC(foe, ally) == 10; riding[lion] = horse; bool mounted = AC(foe, ally) == 12, own = AC(foe, horse) == 12 && AC(foe, lion) == 10; Move(ally, 7003.3f); bool beyond = AC(foe, ally) == 10;
        Check(onFoot && mounted && own && beyond, "C05B-3 riding, adjacency is measured from the mount's footprint; the mount is an adjacent ally, the cavalier is not");
        riding.Clear(); UnitEntityData carrier = Person("liege-carrier", 0, 0, 7003.1f, false); bodies[carrier.View] = 1.2f; Move(ally, 7003.1f);
        bool foot = AC(foe, ally) == 10; riding[ally] = carrier;
        Check(foot && AC(foe, ally) == 12 && AC(foe, carrier) == 12, "C05B-3 and an allied rider is as near as its own mount");
        riding.Clear(); Move(ally, 7002f);

        foreach (UnitLifeState fallen in new[] { UnitLifeState.Unconscious, UnitLifeState.Dead })
        {
            lion.Descriptor.State.LifeState = fallen; int without = AC(foe, ally); lion.Descriptor.State.LifeState = UnitLifeState.Conscious;
            Check(without == 10 && AC(foe, ally) == 12, "C05B-3 nothing while the cavalier is " + fallen + "; back with him");
        }
        Set(lion, "m_IsInGame", false); int gone = AC(foe, ally); Set(lion, "m_IsInGame", true);
        enemies.Add(lion); int hostile = AC(foe, ally); enemies.Remove(lion);
        Check(gone == 10 && hostile == 10 && AC(foe, ally) == 12, "C05B-3 nothing from a cavalier who left the game or is no longer an ally");
        fact.TurnOff(false); int off = AC(foe, ally); fact.TurnOn(); fact.TurnOn();
        Check(off == 10 && AC(foe, ally) == 12, "C05B-3 an area change (the native turn off and on) leaves nothing behind and one +2 after");
    }
}
