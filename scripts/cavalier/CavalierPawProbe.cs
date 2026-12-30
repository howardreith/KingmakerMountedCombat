using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Combat;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem;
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
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using Kingmaker.View;
using TurnBased.Controllers;

// Cavalier Sprint 06B, Order of the Paw, on the compiled product. The product's registered blueprints and components, its pair lookup and its
// Mounted Combat reaction service run on the genuine native rulebook, event bus, fact, buff and toggle collections, buff clock, statistics,
// resources and the saving throw, d20, Armor Class, attack, maneuver and damage rules. Only what needs a loaded world is stubbed, each stub
// named below. Offline evidence only.
public static partial class CavalierPawProbe
{
    const BindingFlags F = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    static int passed;
    static readonly List<string> failures = new List<string>();
    static Assembly kmc;
    static void Check(bool ok, string text) { if (ok) { passed++; Console.WriteLine("    PASS " + text); } else { failures.Add(text); Console.WriteLine("    FAIL " + text); } }
    static Type K(string name) { return kmc.GetType("KingmakerMountedCombat." + name, true); }
    static object Blank(Type type) { return FormatterServices.GetUninitializedObject(type); }
    static T Blank<T>() { return (T)Blank(typeof(T)); }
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
    // The chassis probe's private native library, registration and save helpers.
    static object Chassis(string method, params object[] args)
    {
        MethodInfo found = typeof(CavalierChassisProbe).GetMethods(F).Single(m => m.Name == method && !m.IsGenericMethodDefinition && m.GetParameters().Length == args.Length);
        try { return found.Invoke(null, args); } catch (TargetInvocationException error) { throw error.InnerException; }
    }
    static T New<T>(string name) where T : class { return (T)Chassis("NewNative", typeof(T), name); }

    // ---- stubs: what an unloaded world cannot answer ----
    static readonly HashSet<object> enemies = new HashSet<object>(), walled = new HashSet<object>(), helpless = new HashSet<object>();
    static readonly HashSet<KeyValuePair<object, object>> threats = new HashSet<KeyValuePair<object, object>>();
    static readonly Dictionary<object, float> bodies = new Dictionary<object, float>();
    static readonly List<string> logged = new List<string>(), lines = new List<string>(), reports = new List<string>();
    static readonly Queue<int> dice = new Queue<int>();
    static Dictionary<object, string> objectNames;
    static int rolled, renamed;
    static bool flat, turnBased;
    static TurnController turn;
    static bool falls;
    public static bool Falls(ref bool __result) { __result = falls; return false; }
    public static bool Skip() { return false; }
    // A native log line names the target by its Unity name.
    public static bool Text(ref string __result) { __result = "target"; return false; }
    public static bool Yes(ref bool __result) { __result = true; return false; }
    public static bool No(ref bool __result) { __result = false; return false; }
    public static bool Standard(ref Kingmaker.UI.SettingsUI.StatsAdjustmentsType __result) { __result = 0; return false; }
    public static bool FactName(Fact __instance, ref string __result) { if (!objectNames.TryGetValue(__instance.Blueprint, out __result)) __result = "fact"; return false; }
    public static bool UnitName(UnitEntityData __instance, ref string __result) { __result = __instance.UniqueId; return false; }
    // The native AddModifier overload that takes a component reads the component's name, an engine call that cannot even be compiled here: in
    // each method that calls it, that one call goes to Named, which runs the native overload that takes the name itself.
    public static ModifiableValue.Modifier Named(ModifiableValue stat, int value, GameLogicComponent source, ModifierDescriptor desc)
    {
        string name; objectNames.TryGetValue(source ?? (object)"", out name);
        return stat.AddModifier(value, ReferenceEquals(source, null) ? null : source.Fact, name, desc);
    }
    static readonly MethodInfo byComponent = typeof(ModifiableValue).GetMethod("AddModifier", new[] { typeof(int), typeof(GameLogicComponent), typeof(ModifierDescriptor) });
    // The player's difficulty setting, and which kind of miss the log names (an engine random number).
    public static Kingmaker.UI.SettingsUI.CriticalHitPower Crits(GameDifficulty difficulty) { return Kingmaker.UI.SettingsUI.CriticalHitPower.Normal; }
    public static AttackResult Missed(ModifiableValueArmorClass armor, bool flatfooted, bool touch) { return AttackResult.Miss; }
    public static Kingmaker.EntitySystem.Persistence.LoadingProcess NotLoading() { return null; }
    public static string NameOf(UnityEngine.Object value) { return objectNames[value]; }
    static bool SetBuff(object service, UnitEntityData rider, BlueprintBuff blueprint, bool present, bool wanted, TimeSpan? duration) { throw new NotImplementedException("probe: the SetBuff copy is missing"); }
    static MethodInfo Instead(object operand)
    {
        MethodInfo called = operand as MethodInfo;
        string to = called == null ? null : Equals(called, byComponent) ? "Named" : called.Name == "get_CritsOnParty" ? "Crits" : called.Name == "SelectMissReason" ? "Missed" :
            called.Name == "get_Instance" && called.DeclaringType == typeof(Kingmaker.EntitySystem.Persistence.LoadingProcess) ? "NotLoading" :
            called.Name == "get_name" && called.DeclaringType == typeof(UnityEngine.Object) ? "NameOf" : called.Name == "SetBuff" && called.DeclaringType.Assembly == kmc ? "SetBuff" : null;
        if (to != null) renamed++;
        return to == null ? null : typeof(CavalierPawProbe).GetMethod(to, F);
    }
    public static IEnumerable<HarmonyLib.CodeInstruction> Calls(IEnumerable<HarmonyLib.CodeInstruction> instructions)
    {
        foreach (HarmonyLib.CodeInstruction instruction in instructions)
        {
            MethodInfo to = Instead(instruction.operand);
            if (to != null) { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = to; }
            yield return instruction;
        }
    }
    public static IEnumerable<Harmony12.CodeInstruction> AttackCalls(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (Harmony12.CodeInstruction instruction in instructions)
        {
            MethodInfo to = Instead(instruction.operand);
            if (to != null) { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = to; }
            yield return instruction;
        }
    }
    // Scripted d20 results in order (10 when none is left); every other die is maximized by its own rule.
    public static bool Roll(DiceFormula formula, ref int __result) { if (formula.Dice != DiceType.D20) throw new InvalidOperationException("unexpected " + formula); rolled++; __result = dice.Count > 0 ? dice.Dequeue() : 10; if (__result < 0) throw new InvalidOperationException("injected die fault"); return false; }
    public static bool Flat(RuleCheckTargetFlatFooted __instance) { Set(__instance, "IsFlatFooted", flat); return false; }
    public static bool Ally(UnitEntityData __instance, UnitEntityData unit, ref bool __result) { __result = enemies.Contains(__instance) == enemies.Contains(unit); return false; }
    public static bool Enemy(UnitEntityData __instance, UnitEntityData unit, ref bool __result) { __result = enemies.Contains(__instance) != enemies.Contains(unit); return false; }
    public static bool Line(UnityEngine.Vector3 p2, ref bool __result) { __result = !walled.Any(unit => ((UnitEntityData)unit).Position.x == p2.x); return false; }
    public static bool Body(UnitEntityView __instance, ref float __result) { __result = bodies[__instance]; return false; }
    // The native threat test needs two views, a weapon slot and line of sight; the product asks it for the dog and the mark.
    public static bool Threat(UnitEntityData unit, UnitEntityData enemy, ref bool __result) { __result = threats.Contains(new KeyValuePair<object, object>(unit, enemy)); return false; }
    public static bool Helpless(UnitState __instance, ref bool __result) { __result = helpless.Contains(__instance); return false; }
    public static bool TurnBased(ref bool __result) { __result = turnBased; return false; }
    public static bool TurnOf(ref TurnController __result) { __result = turn; return false; }
    public static bool TurnStart(ref TimeSpan __result) { __result = game.Player.GameTime; return false; }
    public static bool Concealed(ref Concealment __result) { __result = Concealment.None; return false; }
    public static bool Log(object __0) { logged.Add((__0 is UnityEngine.Object ? "object" : Convert.ToString(__0)) + (__0 is Exception ? "" : " " + Environment.StackTrace)); return false; }
    // Damage delivery without a view, hit points or difficulty: the native preparation and calculation themselves still run.
    public static bool Deal(RuleDealDamage __instance)
    {
        Rulebook.Trigger(new RulePrepareDamage(__instance));
        var calculate = new RuleCalculateDamage(__instance);
        Set(__instance, "Calculate", calculate);
        Rulebook.Trigger(calculate);
        return false;
    }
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
            if (called != null && called.Name == "InitializeLogicInternal") { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierPawProbe).GetMethod("CloneComponents", F); }
            yield return instruction;
        }
    }

    static Game game;
    static object graph, natives, defense, turns;
    static void Clock(double seconds) { game.Player.GameTime = TimeSpan.FromSeconds(seconds); }

    static BlueprintFaction party, others;
    // An ally the player does not control.
    static UnitEntityData Stranger(string id, float x) { var unit = Person(id, 0, x, false); Set(unit.Descriptor, "Faction", others); return unit; }

    // A unit with real statistics, buffs, features, toggles, resources and combat state, standing at (x, 0, 0) with a half-metre body.
    static UnitEntityData Person(string id, int level, float x, bool hostile)
    {
        var unit = (UnitEntityData)Chassis("PartyUnit", natives, graph, id, 1, 0, new BlueprintFeature[0]);
        UnitDescriptor d = unit.Descriptor;
        foreach (ClassData held in d.Progression.Classes) held.Level = level;
        if (level == 0) d.Progression.Classes.Clear();
        d.Progression.Features.RawFacts.Clear();
        Set(d.Progression, "CharacterLevel", Math.Max(level, 1));
        Set(d, "State", typeof(UnitState).GetConstructor(F, null, new[] { typeof(UnitDescriptor) }, null).Invoke(new object[] { d }));
        d.State.LifeState = UnitLifeState.Conscious;
        Set(d, "ActivatableAbilities", new ActivatableAbilityCollection(d));
        Set(d, "UISettings", Blank(Field(typeof(UnitDescriptor), "UISettings").FieldType));
        Set(d, "Blueprint", New<BlueprintUnit>(id));
        Set(d, "Faction", hostile ? others : party);
        var stats = new CharacterStats(d);
        Set(d, "Stats", stats);
        foreach (ModifiableValueAttributeStat stat in stats.Attributes) stat.BaseValue = 10;
        Set(unit.CombatState, "Unit", unit);
        Set(unit.CombatState, "m_InCombat", true); unit.CombatState.Prepared = true;
        Set(unit.CombatState, "m_EngagedUnits", new Dictionary<UnitEntityData, TimeSpan>()); Set(unit.CombatState, "m_EngagedBy", new Dictionary<UnitEntityData, TimeSpan>());
        Set(unit.CombatState, "DisengageAttackTargets", new List<UnitEntityData>());
        var view = New<UnitEntityView>(id + "-view"); Set(unit, "View", view); bodies[view] = 0.5f;
        Move(unit, x);
        if (hostile) enemies.Add(unit);
        game.State.Units.All.Add(unit); ((Dictionary<string, UnitEntityData>)Field(typeof(EntityPool<UnitEntityData>), "m_EntitiesById").GetValue(game.State.Units)).Add(id, unit);
        return unit;
    }
    static void Move(UnitEntityData unit, float x) { Set(unit, "m_Position", new UnityEngine.Vector3(x, 0f, 0f)); }
    static Feature Learn(UnitEntityData unit, BlueprintFeature feature) { return (Feature)unit.Descriptor.Progression.Features.AddFact(feature, null); }
    static void Forget(UnitEntityData unit, Fact fact) { unit.Descriptor.Progression.Features.RemoveFact(fact); }
    static UnitEntityData Dog(string id)
    {
        var dog = Person(id, 0, 0f, false);
        dog.Descriptor.Blueprint.AssetGuid = (string)Field(K("Integration.HorseCompanionBlueprintService"), "RidingDogUnitGuid").GetRawConstantValue();
        return dog;
    }
    static void Cast(UnitEntityData caster, BlueprintAbility ability)
    {
        var target = new TargetWrapper(caster);
        var context = new AbilityExecutionContext(new AbilityData(ability, caster.Descriptor), AbilityParams.Empty, target, null);
        var delivery = ability.GetComponent<AbilityCustomLogic>().Deliver(context, target);
        while (delivery.MoveNext()) { }
    }

    // The units of the eleven companions a cavalier can choose.
    static readonly string[][] Species = new[] { "4016c7db400ab721ff125aef9e65e202 Horse", "b7a14f25d3c94e0d8e6f1a2c5d90e431 RidingDog", "a207eff7953731b44acf1a3fa4354c2d Bear", "3eb6ad60c8b9fe34fafa32e1f429ff5b Boar",
        "e7aa96d15a45238438ae4cfb476f6bb9 Mammoth", "918939943bf32ba4a95470ea696c2ba5 Dog", "eab864d9ca3415644a792792fd81bf87 Wolf", "8e43d402ca1a2ad44ac9d2c9fe99f32c Elk", "8a6986e17799d7d4b90f0c158b31c5b9 Smilodon",
        "54cf380dee486ff42b803174d1b9da1b Leopard", "57381165c3f4b4740a872e54f62c3a14 MonitorLizard" }.Select(line => line.Split(' ')).ToArray();
    // The product's own pair lookup over a relationship service that holds one owner record.
    static object coordinator;
    static void Ride(UnitEntityData rider, UnitEntityData mount)
    {
        Type service = K("Integration.GameMountedRelationshipService");
        FieldInfo bridge = K("Integration.MountedPatchController").GetNestedType("PatchBridge", F).GetField("Service", F);
        if (mount == null) { bridge.SetValue(null, null); return; }
        object pair = Blank(service);
        object registry = Activator.CreateInstance(service.GetProperty("Ownership", F).PropertyType, F, null, new object[] { (Func<UnitEntityData, string>)(u => u.UniqueId) }, null);
        Set(pair, "Ownership", registry);
        var actors = (IDictionary)Get(registry, "actors");
        object owner = Activator.CreateInstance(actors.GetType().GetGenericArguments()[1], F, null, new object[] { null, null, rider, mount, rider.UniqueId, mount.UniqueId, 1L, pair,
            (Func<bool>)(() => false), (Func<bool>)(() => true), (Func<bool>)(() => true), null }, null);
        actors.Add(rider.UniqueId, owner); actors.Add(mount.UniqueId, owner);
        // As MountedPairRegistry.TryReserve does: the owner is in the index and in the list of owners.
        ((IList)Get(registry, "owners")).Add(owner);
        object runtime = Blank(service.GetField("runtime", F).FieldType);
        Set(runtime, "rider", rider); Set(runtime, "mount", mount); Set(pair, "runtime", runtime);
        coordinator = Blank(service.GetField("coordinator", F).FieldType);
        Set(pair, "coordinator", coordinator);
        Set(mount.Descriptor, "Master", (UnitReference)rider); Set(rider.Descriptor, "m_Pet", (UnitReference)mount); // a cavalier rides his own companion, and the game links both ways
        PairState("Mounted");
        bridge.SetValue(null, pair);
    }
    static void PairState(string state) { Set(coordinator, "State", Enum.Parse(K("Domain.RelationshipState"), state)); }

    static Buff Mark(UnitEntityData caster, UnitEntityData target)
    {
        object ledger = K("Integration.CavalierChallengeService").GetProperty("Current", F).GetValue(null, null);
        var blueprint = (BlueprintBuff)Get(graph, "ChallengeMark");
        var buff = Blank<Buff>(); Set(buff, "Blueprint", blueprint); Set(buff, "Owner", target.Descriptor); Set(buff, "m_Components", new List<GameLogicComponent>());
        Set(buff, "m_Context", new MechanicsContext(caster, target.Descriptor, blueprint, null, null));
        target.Descriptor.Buffs.RawFacts.Add(buff);
        ledger.GetType().GetMethod("Commit", F).Invoke(ledger, new object[] { caster.UniqueId, target.UniqueId, buff });
        return buff;
    }
    static void Unmark(Buff mark) { mark.Owner.Buffs.RawFacts.Remove(mark); }

    static object Order(string map) { return ((IDictionary)Get(graph, map))[Enum.Parse(K("Domain.CavalierOrder"), "Paw")]; }
    static BlueprintFeature Granted(int level) { object content = Order("OrderContents"); return ((IEnumerable)content.GetType().GetMethod("At", F).Invoke(content, new object[] { level })).Cast<BlueprintFeature>().First(); }
    static readonly string[] saves = { "Fortitude", "Reflex", "Will" };
    static BlueprintAbility WardAbility { get { return (BlueprintAbility)Granted(2).ComponentsArray.OfType<AddFacts>().Single().Facts.Single(); } }
    static BlueprintAbility Variant(string save) { return WardAbility.GetComponent<AbilityVariants>().Variants[Array.IndexOf(saves, save)]; }
    static BlueprintBuff WardBuff(string save) { return (BlueprintBuff)Get(Variant(save).ComponentsArray.Single(c => c.GetType().Name == "CavalierDangerWardCall"), "Ward"); }
    static BlueprintActivatableAbility Toggle { get { return (BlueprintActivatableAbility)Get(WardBuff("Will").ComponentsArray.Single(), "Toggle"); } }
    // The Mounted Combat feat's three state buffs: used this round, a borrowed Swift action, a running real-time window.
    static readonly string[] kinds = { "Spent", "Owed", "Window" };
    static readonly BlueprintBuff[] debts = new BlueprintBuff[3];

    public static Func<T> Reader<T>(object value) { return () => (T)value; }

    // Another order's checks in this same world (CavalierLiegeProbe.cs), in place of this order's.
    static Action[] instead = null;

    public static int Run(Assembly product)
    {
        kmc = product; passed = 0; failures.Clear();
        Type unity = typeof(BlueprintFeature); while (unity.FullName != "UnityEngine.Object") unity = unity.BaseType;
        typeof(CavalierChassisProbe).GetField("kmc", F).SetValue(null, product);
        typeof(CavalierChassisProbe).GetField("cachedPtr", F).SetValue(null, unity.GetField("m_CachedPtr", F));
        objectNames = (Dictionary<object, string>)typeof(CavalierChassisProbe).GetField("names", F).GetValue(null);
        var harmony = new HarmonyLib.Harmony("kmc.test.cavalier.paw");
        var attackRolls = Harmony12.HarmonyInstance.Create("kmc.test.cavalier.paw.attack");
        Action<MethodBase, string> stub = (method, name) =>
        {
            if (method == null) throw new MissingMethodException(name);
            try { harmony.Patch(method, new HarmonyLib.HarmonyMethod(typeof(CavalierPawProbe).GetMethod(name, F))); }
            catch (Exception error) { throw new InvalidOperationException("stub " + name + " on " + method.DeclaringType + "." + method.Name, error); }
        };
        Action<MethodBase> calls = method => harmony.Patch(method, null, null, new HarmonyLib.HarmonyMethod(typeof(CavalierPawProbe).GetMethod("Calls", F)));
        Type gameType = typeof(Rulebook).Assembly.GetType("Kingmaker.Game", true);
        stub(gameType.GetConstructor(F & ~BindingFlags.Static, null, Type.EmptyTypes, null), "Skip");
        FieldInfo current = gameType.GetField("s_Instance", F);
        object prior = current.GetValue(null);
        Type service = K("Integration.CavalierChallengeService"), reaction = K("Integration.MountedCombatDefenseService"), log = K("Integration.CavalierCombatLog");
        object write = log.GetField("Write", F).GetValue(null), readText = log.GetField("Read", F).GetValue(null);
        try
        {
            game = Blank<Game>(); Set(game, "Rulebook", new Rulebook());
            var state = Blank<PersistentState>(); Set(state, "Units", new EntityPool<UnitEntityData>(true)); Set(state, "AwakeUnits", new List<UnitEntityData>()); Set(game, "State", state);
            var player = Blank<Player>(); Set(player, "Difficulty", Blank(Field(typeof(Player), "Difficulty").FieldType)); Set(state, "PlayerState", player);
            Set(player, "ExCompanions", new List<UnitReference>()); Set(game, "m_SceneLoader", Blank(Field(typeof(Game), "m_SceneLoader").FieldType));
            Set(game, "TimeController", Blank<TimeController>()); Set(game, "m_GameModes", Activator.CreateInstance(Field(typeof(Game), "m_GameModes").FieldType)); Set(game, "TurnBasedCombatController", Blank<CombatController>());
            current.SetValue(null, game);
            foreach (MethodBase caller in new MethodBase[] { K("Integration.CavalierPawChallenge").GetMethod("OnEventAboutToTrigger", F), K("Integration.CavalierSaveReroll").GetMethod("Statistic", F), typeof(AddStatBonus).GetMethod("OnTurnOn", F),
                K("Integration.CavalierChallengeBonus").GetMethod("OnEventAboutToTrigger", new[] { typeof(RuleCalculateWeaponStats) }) }) calls(caller);
            Check(renamed >= 4, "each of the three product modifiers on this route names its own component, as the native stat bonus does (" + renamed + ")");
            foreach (MethodInfo caller in typeof(ModifiableValue).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(ModifiableValue))).Select(t => t.GetMethod("UpdateInternalModifiers", F | BindingFlags.DeclaredOnly)).Where(m => m != null)) calls(caller);
            calls(typeof(RuleCalculateDamage).GetMethod("CountDamageValue", F));
            // This order's one patch, of the native saving throw, as MountedPatchController installs it.
            attackRolls.Patch(typeof(RuleSavingThrow).GetMethod("OnTrigger", F), null, null, new Harmony12.HarmonyMethod(K("Integration.MountedPatchController").GetNestedType("PatchMethods", F).GetMethod("CavalierSaveTranspiler", F)));
            // Sprint 04B's one patch of the native calculation, as MountedPatchController installs it.
            attackRolls.Patch(typeof(RuleCalculateDamage).GetMethod("OnTrigger", F), null, null, new Harmony12.HarmonyMethod(K("Integration.MountedPatchController").GetNestedType("PatchMethods", F).GetMethod("CavalierCalculationTranspiler", F)));
            stub(typeof(Fact).GetMethod("get_Name", F), "FactName"); stub(typeof(UnitEntityData).GetMethod("get_CharacterName", F), "UnitName");
            harmony.Patch(typeof(Fact).GetConstructor(F, null, new[] { typeof(BlueprintFact), typeof(Fact) }, null), null, null, new HarmonyLib.HarmonyMethod(typeof(CavalierPawProbe).GetMethod("CloneCall", F)));
            foreach (Type kind in new[] { typeof(Buff), typeof(Feature), typeof(Ability), typeof(ActivatableAbility) }) { var dispose = kind.GetMethod("Dispose", F | BindingFlags.DeclaredOnly); if (dispose != null) stub(dispose, "Skip"); }
            stub(typeof(Buff).GetMethod("SpawnParticleEffect", F), "Skip");
            stub(typeof(TargetWrapper).GetMethod("ToString", Type.EmptyTypes), "Text");
            stub(typeof(RulebookEvent.Dice).GetMethod("D", new[] { typeof(DiceFormula) }), "Roll");
            stub(typeof(RuleCheckTargetFlatFooted).GetMethod("OnTrigger", F), "Flat");
            stub(typeof(UnitEntityData).GetMethod("IsAlly", F), "Ally"); stub(typeof(UnitEntityData).GetMethod("IsEnemy", F), "Enemy");
            stub(typeof(Kingmaker.Designers.GameHelper).GetMethod("CheckLOS", new[] { typeof(UnityEngine.Vector3), typeof(UnityEngine.Vector3) }), "Line");
            stub(typeof(UnitEngagementExtension).GetMethod("IsEngage", F), "Threat");
            stub(typeof(UnitEntityView).GetMethod("get_Corpulence", F), "Body"); stub(typeof(UnitEntityView).GetMethod("get_IsGetUp", F), "No"); stub(typeof(UnitState).GetMethod("get_IsHelpless", F), "Helpless");
            stub(typeof(UnitDescriptor).GetMethod("get_IsPlayerFaction", F), "No"); stub(typeof(UnitEntityData).GetMethod("get_IsPlayerFaction", F), "No");
            stub(typeof(Player).GetField("Difficulty", F).FieldType.GetMethod("get_StatsAdjustmentsType", F), "Standard");
            stub(typeof(UnitHelper).GetMethod("CanBeKnockedOff", F), "Falls"); stub(K("Integration.MountedChargeGeometry").GetMethod("WithinStrikeReach", F), "Yes");
            stub(typeof(EntityDataBase).GetProperty("IsVisibleForPlayer", F).GetGetMethod(true), "Yes");
            stub(typeof(UnitCombatState).GetProperty("IsFlanked", F).GetGetMethod(true), "No");
            stub(typeof(UnitDescriptor).GetProperty("IsImmuneToVisualEffects", F).GetGetMethod(true), "Yes");
            stub(typeof(RuleAttackRoll).GetMethod("TryOvercomeTargetConcealmentAndMissChance", F), "Yes"); stub(typeof(Kingmaker.UnitLogic.Parts.UnitPartConcealment).GetMethod("Calculate", F), "Concealed");
            stub(typeof(RuleDealDamage).GetMethod("OnTrigger", F), "Deal");
            stub(typeof(CombatController).GetMethod("IsInTurnBasedCombat", F), "TurnBased"); stub(typeof(CombatController).GetMethod("get_CurrentTurn", F), "TurnOf"); stub(typeof(CombatController).GetMethod("get_TurnStartTime", F), "TurnStart");
            Type debug = gameType.Assembly.GetReferencedAssemblies().Select(name => Assembly.Load(name).GetType("UberDebug", false)).First(t => t != null);
            foreach (MethodInfo method in debug.GetMethods(F).Where(m => (m.Name == "LogError" || m.Name == "LogException") && !m.IsGenericMethodDefinition)) stub(method, "Log");
            foreach (MethodInfo method in debug.GetMethods(F).Where(m => m.Name == "Log" && !m.IsGenericMethodDefinition)) stub(method, "Skip");
            // The reaction service names a buff the game refused in its warning: its one Unity name read goes to the probe's names.
            renamed = 0;
            HarmonyLib.Harmony.ReversePatch(reaction.GetMethod("SetBuff", F), new HarmonyLib.HarmonyMethod(typeof(CavalierPawProbe).GetMethod("SetBuff", F)), typeof(CavalierPawProbe).GetMethod("Calls", F));
            int names = renamed; calls(reaction.GetMethod("Apply", F)); calls(reaction.GetMethod("HandleUnitLeaveCombat", F));
            Check(names == 1 && renamed == 5, "the product's reaction service runs with only that name read, and the engine's loading screen, rewritten (" + names + ", " + renamed + ")");
            // The product's own two transpilers, at the native calls they patch in the game, then the seams above.
            MethodInfo attackRoll = typeof(RuleAttackRoll).GetMethod("OnTrigger", F);
            foreach (string hook in new[] { "MountedCombatDefenseTranspiler", "CavalierRollTranspiler" }) attackRolls.Patch(attackRoll, null, null, new Harmony12.HarmonyMethod(K("Integration.MountedPatchController").GetNestedType("PatchMethods", F).GetMethod(hook, F)));
            attackRolls.Patch(attackRoll, null, null, new Harmony12.HarmonyMethod(typeof(CavalierPawProbe).GetMethod("AttackCalls", F)));

            Registration();

            object read = typeof(CavalierPawProbe).GetMethod("Reader", F).MakeGenericMethod(graph.GetType()).Invoke(null, new[] { graph });
            service.GetMethods(F).Single(m => m.Name == "Start" && m.GetParameters().Length == 5).Invoke(null, new object[] { (Action<string>)(text => reports.Add(text)), read, (Func<object>)(() => game.Player),
                (Func<IEnumerable<UnitEntityData>>)(() => game.State.Units.All), (Action<Buff>)(buff => { }) });
            // The product's reaction service over its three state buffs, as the composition root enables it.
            defense = Blank(reaction);
            object companions = Blank(K("Integration.HorseCompanionBlueprintService"));
            for (int i = 0; i < 3; i++)
            {
                debts[i] = New<BlueprintBuff>("MountedCombat" + kinds[i] + "Buff"); debts[i].Stacking = StackingType.Replace; debts[i].ComponentsArray = new BlueprintComponent[0];
                Set(companions, "mountedCombat" + kinds[i] + "Buff", debts[i]);
            }
            Set(companions, "mountedCombatFeature", ((BlueprintFeature[])Get(natives, "MountedFeats"))[0]);
            // Its world: no pair takes part in a turn until a check arranges one.
            turns = Blank(K("Integration.UnifiedMountedTurnCoordinator")); Set(turns, "participants", Activator.CreateInstance(Field(turns.GetType(), "participants").FieldType));
            object world = Blank(K("Integration.MountedWorldService")); Set(world, "UnifiedTurn", turns); Set(world, "pairs", Activator.CreateInstance(Field(world.GetType(), "pairs").FieldType)); Set(defense, "world", world);
            Set(defense, "blueprints", companions); Set(defense, "restorationPending", (Func<bool>)(() => false)); Set(defense, "Enabled", true);
            Field(reaction, "Current").SetValue(null, defense);
            FieldInfo hooks = K("Integration.MountedPatchController").GetNestedType("PatchBridge", F).GetField("Defense", F); hooks.SetValue(null, defense);
            log.GetField("Write", F).SetValue(null, (Action<string>)(line => lines.Add(line)));
            var english = (IReadOnlyDictionary<string, string>)K("Integration.CavalierPawBlueprints").GetField("EnglishText", F).GetValue(null);
            FieldInfo key = typeof(Kingmaker.Localization.LocalizedString).GetField("m_Key", F);
            log.GetField("Read", F).SetValue(null, (Func<Kingmaker.Localization.LocalizedString, string>)(value => { string line; return english.TryGetValue((string)key.GetValue(value), out line) ? line : "other"; }));

            foreach (Action part in instead ?? new Action[] { DogDefense, Recipients, Wards, Order, Dice, Nested, Reaction, Traps, ModeChange, DogTurn, Source, Consent, Faults, AlteredBody, WithLion, Choice, Control, Persistence, Ferocity, Slayer })
            {
                try { part(); }
                catch (Exception error) { Check(false, part.Method.Name + " stopped: " + error); }
                turnBased = false; turn = null; flat = false; dice.Clear(); walled.Clear(); Ride(null, null);
            }
            Check(reports.Count == 0, "no contained fault was reported " + string.Join(" | ", reports.Take(2).ToArray()));
            Check(logged.Count == 0, "the native code logged no error " + string.Join(" | ", logged.Take(2).ToArray()));
        }
        finally
        {
            if (game != null) game.State.Units.All.Clear();
            service.GetMethod("Stop", F).Invoke(null, new object[] { null });
            K("Integration.MountedPatchController").GetNestedType("PatchBridge", F).GetField("Defense", F).SetValue(null, null); Field(reaction, "Current").SetValue(null, null); log.GetField("Write", F).SetValue(null, write); log.GetField("Read", F).SetValue(null, readText);
            Ride(null, null);
            attackRolls.UnpatchAll("kmc.test.cavalier.paw.attack"); harmony.UnpatchAll("kmc.test.cavalier.paw"); current.SetValue(null, prior);
        }
        Console.WriteLine((instead == null ? "  Order of the Paw probe: PASS=" : "  Shield of the Liege redirect probe: PASS=") + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }

    static void Registration()
    {
        party = New<BlueprintFaction>("Party"); party.IsDirectlyControllable = true; others = New<BlueprintFaction>("Others");
        string[] shown = { "Challenge: Order of the Paw", "Danger Ward", "Canine Ferocity", "Giant Slayer" };
        object bare = Chassis("NativeLibrary");
        Type paw = K("Integration.CavalierPawBlueprints");
        var donors = new[] { "ChallengeIconGuid", "WardIconGuid", "FerocityIconGuid", "SlayerIconGuid" }.Select(name => (string)paw.GetField(name, F).GetRawConstantValue()).Concat((string[])paw.GetField("SaveIconGuids", F).GetValue(null)).ToArray();
        foreach (string donor in donors) ((Dictionary<string, BlueprintScriptableObject>)Get(bare, "ById")).Remove(donor);
        int missing = ((List<string>)Get(Chassis("Register", Get(bare, "ById"), Get(bare, "All")), "Warnings")).Count(w => w.Contains("no icon to borrow") && shown.Any(name => w.Contains(name)));
        natives = Chassis("NativeLibrary");
        graph = Chassis("Register", Get(natives, "ById"), Get(natives, "All"));
        Check(missing == 7 && ((List<string>)Get(graph, "Warnings")).Count == 0, "06B missing icon donors are reported (" + missing + ") and never refuse the class; the complete library registers without a warning " + string.Join("; ", ((List<string>)Get(graph, "Warnings")).ToArray()));

        var order = (BlueprintProgression)Order("Orders");
        string layout = string.Join(" ", order.LevelEntries.Select(e => e.Level + ":" + string.Join("+", e.Features.Select(f => objectNames[f]).ToArray())).ToArray());
        Check(layout == "1:CavalierPawMountSelection+CavalierPawChallengeFeature 2:CavalierPawWardFeature 8:CavalierPawFerocityFeature+CavalierBonusMountedFeatSelection 15:CavalierPawSlayerFeature",
            "06B the order's own progression: the dog and the dodge at 1, Danger Ward at 2, Canine Ferocity and the bonus mounted feat at 8, Giant Slayer at 15: " + layout);
        var selection = (BlueprintFeatureBase)Get(graph, "OrderSelection");
        Check(((BlueprintProgression)Get(graph, "Progression")).LevelEntries[0].Features.Contains(selection) && !((BlueprintArchetype)Get(graph, "Gendarme")).RemoveFeatures.SelectMany(e => e.Features).Contains(selection),
            "06B the base cavalier and the Gendarme take the same order progression");
        MethodInfo guid = K("Domain.CavalierBlueprintIds").GetMethod("Guid", F);
        var expected = new Dictionary<string, BlueprintScriptableObject> { { "Challenge", Granted(1) }, { "Ability2", Granted(2) }, { "Ability8", Granted(8) }, { "Ability15", Granted(15) }, { "Ward.Ability", WardAbility }, { "Ward.Toggle", Toggle }, { "Ward.ToggleBuff", Toggle.Buff } };
        foreach (string save in saves)
        {
            expected.Add("Ward." + save + ".Ability", Variant(save)); expected.Add("Ward." + save + ".Buff", WardBuff(save)); expected.Add("Ward." + save + ".Resource", Variant(save).GetComponent<AbilityResourceLogic>().RequiredResource);
        }
        var registered = ((IEnumerable)Get(graph, "Registered")).Cast<object>().ToList();
        Check(expected.All(p => p.Value.AssetGuid == (string)guid.Invoke(null, new object[] { "Order.Paw." + p.Key }) && registered.Count(r => ReferenceEquals(r, p.Value)) == 1) && expected.Count == 16, "06B each of the sixteen Paw blueprints is registered once under its own identity");
        var facts = expected.Values.OfType<BlueprintUnitFact>().ToArray();
        var text = (IReadOnlyDictionary<string, string>)paw.GetField("EnglishText", F).GetValue(null);
        FieldInfo key = typeof(Kingmaker.Localization.LocalizedString).GetField("m_Key", F);
        var keys = facts.SelectMany(f => new[] { Field(f.GetType(), "m_DisplayName").GetValue(f), Field(f.GetType(), "m_Description").GetValue(f) })
            .Concat(saves.SelectMany(s => new object[] { Variant(s).LocalizedDuration, Variant(s).LocalizedSavingThrow, Get(WardBuff(s).ComponentsArray.Single(), "Passed"), Get(WardBuff(s).ComponentsArray.Single(), "Failed") })).Select(s => (string)key.GetValue(s)).Distinct().ToArray();
        Check(facts.All(f => !ReferenceEquals(Field(f.GetType(), "m_Icon").GetValue(f), null)) && keys.All(text.ContainsKey) && text.Keys.All(keys.Contains), "06B every fact has an icon, a name and a description; every text is used");
        Check(text["KMC.Cavalier.Paw.Ferocity.Description"].Contains("trip") && !text["KMC.Cavalier.Paw.Ferocity.Description"].Contains("bull rush"), "C06B-4 Canine Ferocity names trip, the maneuver a ridden dog has");
        Check(saves.All(s => Variant(s).ActionType == UnitCommand.CommandType.Standard && Variant(s).AoERadius.Value == 30 && ReferenceEquals(Variant(s).Parent, WardAbility) && Variant(s).CanTargetSelf && !Variant(s).CanTargetEnemies && WardBuff(s).Stacking == StackingType.Stack && !WardBuff(s).IsHiddenInUI) &&
            !Toggle.IsOnByDefault && Toggle.Buff.IsHiddenInUI && Toggle.Group == ActivatableAbilityGroup.None, "C06B-2 three standard-action, 30-foot variants of one ability; the reaction toggle starts off");

        // Three pools of one, spent by the native cost.
        UnitEntityData caster = Person("pools", 2, 0f, false);
        var resources = caster.Descriptor.Resources;
        foreach (var pool in Granted(2).ComponentsArray.OfType<AddAbilityResources>()) resources.Add(pool.Resource, true);
        Func<string> left = () => string.Join("/", saves.Select(s => resources.GetResourceAmount(Variant(s).GetComponent<AbilityResourceLogic>().RequiredResource).ToString()).ToArray());
        Func<string, bool> available = s => Variant(s).GetComponent<AbilityResourceLogic>().IsAvailableFor(new AbilityData(Variant(s), caster.Descriptor));
        string full = left();
        Variant("Reflex").GetComponent<AbilityResourceLogic>().Spend(new AbilityData(Variant("Reflex"), caster.Descriptor));
        Check(full == "1/1/1" && left() == "1/0/1" && !available("Reflex") && available("Will") && available("Fortitude"), "C06B-2 one daily use of each ward: the Reflex ward spends only its own (" + full + ", then " + left() + ")");
        game.State.Units.All.Remove(caster);

        MethodInfo shape = paw.GetMethod("Shape", F);
        Func<bool> whole = () => (bool)shape.Invoke(null, new[] { graph, Order("OrderContents") });
        bool good = whole();
        Variant("Will").ActionType = UnitCommand.CommandType.Swift; bool action = whole(); Variant("Will").ActionType = UnitCommand.CommandType.Standard;
        Toggle.IsOnByDefault = true; bool opted = whole(); Toggle.IsOnByDefault = false;
        var spent = Variant("Fortitude").GetComponent<AbilityResourceLogic>(); var own = spent.RequiredResource; spent.RequiredResource = Variant("Reflex").GetComponent<AbilityResourceLogic>().RequiredResource; bool shared = whole(); spent.RequiredResource = own;
        Check(good && !action && !opted && !shared && whole(), "06B the product's own contract accepts what it built and refuses a swift ward, a toggle on by default and a shared pool");
    }

    static int AC(UnitEntityData attacker, UnitEntityData target, AttackType type) { return Rulebook.Trigger(new RuleCalculateAC(attacker, target, type)).TargetAC; }
    static int AC(UnitEntityData attacker, UnitEntityData target) { return AC(attacker, target, AttackType.Melee); }
    static void Threatens(UnitEntityData unit, UnitEntityData enemy, bool yes) { var pair = new KeyValuePair<object, object>(unit, enemy); if (yes) threats.Add(pair); else threats.Remove(pair); }

    // C06B-1.
    static void DogDefense()
    {
        foreach (int level in new[] { 1, 3, 4, 7, 8, 16, 20 })
        {
            UnitEntityData rider = Person("paw-" + level, level, 0f, false), dog = Dog("dog-" + level), mark = Person("mark-" + level, 0, 2f, true), other = Person("other-" + level, 0, 2f, true);
            Feature fact = Learn(rider, Granted(1)); Ride(rider, dog);
            int b = 1 + level / 4;
            Threatens(dog, mark, true); int unmarked = AC(mark, dog); Threatens(dog, mark, false);
            Buff challenge = Mark(rider, mark);
            int alone = AC(mark, dog); Threatens(rider, mark, true); int riderOnly = AC(mark, dog); Threatens(dog, other, true); int wrong = AC(mark, dog); Threatens(dog, other, false);
            Check(unmarked == 10 && alone == 10 && riderOnly == 10 && wrong == 10, "C06B-1 level " + level + ": nothing without a Challenge, without threat, when only the rider threatens the mark, or when the dog threatens someone else");
            Threatens(dog, mark, true); Threatens(rider, mark, false);
            flat = true; int surprised = AC(mark, dog); flat = false;
            Check(AC(mark, dog) == 10 + b && AC(other, dog) == 10 + b && AC(other, dog, AttackType.Touch) == 10 + b && surprised == 10 && AC(mark, rider) == 10 && AC(dog, mark) == 10 && dog.Stats.AC.ModifiedValue == 10 && !dog.Stats.AC.Modifiers.Any(m => m.ModDescriptor == ModifierDescriptor.Dodge),
                "C06B-1 level " + level + ": +" + b + " dodge for the dog that threatens the mark, against every attacker, touch included, lost flat-footed; never for the rider, and nothing stays on the dog");
            if (level != 8) continue;

            var lost = new List<string>();
            Action<string, int> expect = (what, value) => { int got = AC(mark, dog); if (got != value) lost.Add(what + "=" + got); };
            enemies.Remove(mark); int friendly = AC(other, dog); expect("a friendly mark", 10); enemies.Add(mark); if (friendly != 10 || AC(other, dog) != 13) lost.Add("the mark's allegiance");
            Threatens(dog, mark, false); expect("threat lost", 10); Threatens(dog, mark, true); expect("threat again", 13);
            foreach (string state in new[] { "Unmounted", "Mounting", "Dismounting" }) { PairState(state); expect(state, 10); }
            PairState("Mounted"); expect("mounted again", 13);
            dog.Descriptor.State.AddCondition(UnitCondition.CanNotAttack); expect("cannot attack", 10); dog.Descriptor.State.RemoveCondition(UnitCondition.CanNotAttack); expect("can attack", 13);
            dog.Stats.AC.AddModifier(1, (Fact)null, null, ModifierDescriptor.Dodge); expect("another dodge bonus", 14);
            Ride(null, null); expect("pair retired (dismount, death, area, recovery)", 11);
            UnitEntityData stranger = Person("stranger", 8, 0f, false); Ride(stranger, dog); expect("ridden by a cavalier of no order", 11);
            UnitEntityData second = Dog("dog-second"), horse = Person("horse", 0, 0f, false); Threatens(second, mark, true); Threatens(horse, mark, true);
            Ride(rider, second); expect("replaced", 11); if (AC(mark, second) != 13) lost.Add("new dog");
            foreach (string[] animal in Species)
            {
                horse.Descriptor.Blueprint.AssetGuid = animal[0]; Ride(rider, horse); if (AC(mark, horse) != 13) lost.Add(animal[1]);
                Set(rider.Descriptor, "m_Pet", (UnitReference)second); if (AC(mark, horse) != 10) lost.Add("a former " + animal[1]); Set(rider.Descriptor, "m_Pet", (UnitReference)horse);
                Set(horse.Descriptor, "Master", (UnitReference)stranger); if (AC(mark, horse) != 10) lost.Add("another cavalier's " + animal[1]);
            }
            Ride(rider, dog); expect("ridden again", 14);
            Unmark(challenge); expect("mark ended", 11); challenge = Mark(rider, other); expect("mark elsewhere", 11); Unmark(challenge); expect("mark ended again", 11); Mark(rider, mark); expect("new mark", 14);
            Forget(rider, fact); expect("retrained", 11);
            Check(lost.Count == 0, "C06B-1 it follows the dog's threat, the mark's hostility (a dominated mark counts for nothing), its ability to attack, the live pair, the exact animal ridden now, the live mark and the feature, stacks with another dodge bonus, holds for each of the eleven animals he can choose, and never applies to another rider or to an animal that is not his own " + string.Join(", ", lost.ToArray()));
        }
    }

    static List<Buff> On(UnitEntityData unit, BlueprintBuff buff) { return unit.Descriptor.Buffs.Enumerable.Where(b => ReferenceEquals(b.Blueprint, buff)).ToList(); }
    static int Held(UnitEntityData unit, string save) { return On(unit, WardBuff(save)).Count; }
    static ActivatableAbility ToggleOf(UnitEntityData unit) { return unit.Descriptor.ActivatableAbilities.Enumerable.SingleOrDefault(a => ReferenceEquals(a.Blueprint, Toggle)); }
    static void Tick(params UnitEntityData[] units) { foreach (UnitEntityData unit in units) unit.Descriptor.Buffs.Tick(); }
    static UnitEntityData Cavalier(string id) { var unit = Person(id, 2, 0f, false); Learn(unit, Granted(2)); return unit; }
    static float Swift(UnitEntityData unit) { return unit.CombatState.Cooldown.SwiftAction; }
    static string Debt(UnitEntityData unit) { return string.Join("+", kinds.Where((k, i) => On(unit, debts[i]).Count > 0).ToArray()); }
    // The reaction state of a unit as a fresh round finds it.
    static void Rested(UnitEntityData unit) { unit.CombatState.Cooldown.SwiftAction = 0f; foreach (BlueprintBuff debt in debts) foreach (Buff held in On(unit, debt)) held.Remove(); }
    // The context of a cast that names its cavalier by reference only, as a saved context does once his own record is written.
    static MechanicsContext From(UnitEntityData caster, string save) { var context = new MechanicsContext(caster, null, Variant(save), null, null); Set(context, "m_OwnerDescriptor", null); return context; }
    static UnitEntityData Warded(UnitEntityData caster, string id, string save)
    {
        UnitEntityData unit = Person(id, 0, 3f, false);
        Ward(unit, caster, save);
        ToggleOf(unit).IsOn = true;
        return unit;
    }
    // One ward as the cast leaves it on a recipient: the native buff, bound to the cavalier's feature.
    static void Ward(UnitEntityData unit, UnitEntityData caster, string save)
    {
        var ward = unit.Descriptor.AddBuff(WardBuff(save), From(caster, save), TimeSpan.FromMinutes(1));
        Component(ward, "CavalierDangerWard").GetType().GetMethod("Bind", F).Invoke(Component(ward, "CavalierDangerWard"), new object[] { SourceOf(caster) });
    }
    static GameLogicComponent Component(Fact fact, string type) { return fact.Components.Single(c => c.GetType().Name == type); }
    static GameLogicComponent SourceOf(UnitEntityData caster) { return Component(caster.Descriptor.Progression.Features.Enumerable.Single(f => ReferenceEquals(f.Blueprint, Granted(2))), "CavalierDangerWardSource"); }
    static void Pass(double seconds, params UnitEntityData[] units)
    {
        // The engine's own clocks: buffs by their end time, cooldowns by the native controller, which ticks combatants only.
        Clock(game.Player.GameTime.TotalSeconds + seconds);
        game.State.AwakeUnits.Clear(); game.State.AwakeUnits.AddRange(units); game.TimeController.SetGameDeltaTime((float)seconds);
        if (!turnBased) new UnitCombatCooldownsController().Tick();
        Tick(units);
    }
    static RuleSavingThrow Throw(UnitEntityData unit, SavingThrowType type, params int[] faces)
    {
        dice.Clear(); foreach (int face in faces) dice.Enqueue(face);
        rolled = 0;
        return Rulebook.Trigger(new RuleSavingThrow(unit, type, 15));
    }
    // Counts every saving throw event the engine raises.
    sealed class SaveCounter : IGlobalRulebookHandler<RuleSavingThrow>
    {
        public int Started, Ended;
        public void OnEventAboutToTrigger(RuleSavingThrow evt) { Started++; }
        public void OnEventDidTrigger(RuleSavingThrow evt) { Ended++; }
    }

    // C06B-2, who the cast protects and for how long.
    static void Recipients()
    {
        Clock(100);
        UnitEntityData caster = Cavalier("ward-caster"), near = Person("near", 0, 9.6f, false), far = Person("far", 0, 9.7f, false), hidden = Person("hidden", 0, 4f, false), foe = Person("foe", 0, 2f, true),
            dead = Person("dead", 0, 2.5f, false), npc = Stranger("npc", 3f), later = Person("later", 0, 40f, false);
        walled.Add(hidden); dead.Descriptor.State.LifeState = UnitLifeState.Dead;
        Cast(caster, Variant("Fortitude"));
        Func<string> held = () => string.Join(",", new[] { caster, near, far, hidden, foe, dead, npc, later }.Where(u => Held(u, "Fortitude") == 1).Select(u => u.UniqueId).ToArray());
        Check(held() == "ward-caster,near,npc", "C06B-2 the cavalier and his living allies within 30 feet to their footprint (9.6 m in, 9.7 m out), in line of sight; never an enemy: " + held());
        Check(new[] { caster, near, npc }.All(u => Held(u, "Reflex") + Held(u, "Will") == 0 && On(u, WardBuff("Fortitude")).Single().TimeLeft.TotalSeconds == 60) && reports.Count == 0, "C06B-2 only the chosen ward, for one minute");
        Check(ToggleOf(caster) != null && !ToggleOf(caster).IsOn && ToggleOf(near) != null && !ToggleOf(near).IsOn && ToggleOf(npc) == null, "C06B-2 each character the player controls gets the reaction toggle, turned off; an ally he does not control gets none");
        Move(near, 60f); Move(later, 1f); Clock(159); Tick(caster, near, npc);
        Check(held() == "ward-caster,near,npc", "C06B-2 the recipients are those of the cast: one who leaves keeps the ward, one who arrives later has none");
        Clock(160.1); Tick(caster, near, npc);
        Check(held() == "" && new[] { caster, near }.All(u => ToggleOf(u) == null && u.Descriptor.Buffs.Count == 0), "C06B-3 after one minute the ward ends and takes its toggle with it");
        walled.Clear();
    }

    // Another effect on the save's die: a reroll set as the native ModifyD20 sets it (that component itself calls the engine's random), or an
    // imposed result, before the roll or after it as the game's own fixed die does.
    public sealed class OtherDie : RuleInitiatorLogicComponent<RuleRollD20>
    {
        public string Kind;
        public int Imposed;
        public override void OnEventAboutToTrigger(RuleRollD20 evt) { if (Kind == "before") evt.Override(Imposed); else if (Kind == "reroll") evt.SetReroll(1, true, "other"); }
        public override void OnEventDidTrigger(RuleRollD20 evt) { if (Kind == "after") evt.Override(Imposed); }
    }
    // Another save of the same unit inside this one, before its die or after its result, once.
    public sealed class OtherSave : RuleInitiatorLogicComponent<RuleSavingThrow>
    {
        public static readonly List<RuleSavingThrow> Inner = new List<RuleSavingThrow>();
        public SavingThrowType Of, Then; public bool Late;
        void Run(RuleSavingThrow evt, bool late) { if (late == Late && evt.Type == Of && Inner.Count == 0) { Inner.Add(new RuleSavingThrow(evt.Initiator, Then, 15)); Rulebook.Trigger(Inner[0]); } }
        public override void OnEventAboutToTrigger(RuleSavingThrow evt) { Run(evt, false); }
        public override void OnEventDidTrigger(RuleSavingThrow evt) { Run(evt, true); }
    }
    // Another attack of the same unit inside this one's weapon statistics, once.
    public sealed class OtherAttack : RuleInitiatorLogicComponent<RuleCalculateWeaponStats>
    {
        public static RuleAttackWithWeapon Inner; public static UnitEntityData Against;
        public override void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            if (evt.AttackWithWeapon == null || Against == null) return;
            var target = Against; Against = null;
            Inner = new RuleAttackWithWeapon(evt.Initiator, target, evt.Weapon, 0) { Maximized = true };
            Rulebook.Trigger(Inner);
        }
        public override void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }
    }
    // What a spell does with the result of its save.
    static readonly List<string> outcomes = new List<string>();
    public sealed class Outcome : Kingmaker.ElementsSystem.GameAction
    {
        public string Kind;
        public override string GetCaption() { return Kind; }
        public override void RunAction() { outcomes.Add(Kind); }
    }
    static BlueprintFeature Holding(string name, BlueprintComponent component) { objectNames[component] = "$" + name; var feature = New<BlueprintFeature>(name); feature.Ranks = 1; feature.ComponentsArray = new[] { component }; return feature; }

    // C06B-2 and C06B-3 in real time: what a ward answers, what it rolls and what it leaves alone.
    static void Wards()
    {
        Clock(1000);
        UnitEntityData caster = Cavalier("source"), rival = Cavalier("rival");
        var counter = new SaveCounter(); EventBus.Subscribe(counter);
        UnitEntityData ally = Warded(caster, "ally", "Will");
        ToggleOf(ally).IsOn = false;
        RuleSavingThrow save = Throw(ally, SavingThrowType.Will, 5, 20);
        Check(!save.IsPassed && rolled == 1 && Held(ally, "Will") == 1 && Swift(ally) == 0f && Debt(ally) == "", "C06B-3 opted out: the failed save stands and nothing is spent");
        ToggleOf(ally).IsOn = true;
        foreach (var kind in new[] { SavingThrowType.Fortitude, SavingThrowType.Reflex }) Throw(ally, kind, 5);
        save = Throw(ally, SavingThrowType.Will, 15);
        Check(save.IsPassed && rolled == 1 && Held(ally, "Will") == 1 && Swift(ally) == 0f, "C06B-3 a success and a failed save of another type spend nothing");
        counter.Started = counter.Ended = 0; lines.Clear();
        save = Throw(ally, SavingThrowType.Will, 5, 11);
        Check(save.IsPassed && save.D20.Value == 11 && save.StatValue == 4 && save.RollResult == 15 && rolled == 2 && counter.Started == 1 && counter.Ended == 1, "C06B-2 the first failed Will save (5) is rolled again once at +4: 11 + 4 = 15 against DC 15 succeeds, in the one saving throw event");
        Check(save.D20.RollHistory.SequenceEqual(new[] { 5, 11 }) && save.D20.RerollSource == objectNames[WardBuff("Will")] && ally.Stats.SaveWill.ModifiedValue == 0, "C06B-2 both dice and their source stay readable; the +4 leaves the sheet with the save");
        Check(Held(ally, "Will") == 0 && ToggleOf(ally) == null && Swift(ally) == 6f && Debt(ally) == "Window", "C06B-2 it spent this recipient's ward and six-second swift action");
        Check(lines.Count == 1 && lines[0] == "ally uses Danger Ward and rerolls the failed saving throw: 15 against DC 15. The saving throw succeeds.", "C06B-2 one combat log line: " + string.Join("|", lines.ToArray()));
        EventBus.Unsubscribe(counter);

        ally = Warded(caster, "worse", "Will");
        save = Throw(ally, SavingThrowType.Will, 14, 1, 20);
        Check(!save.IsPassed && save.D20.Value == 1 && rolled == 2 && Held(ally, "Will") == 0 && Swift(ally) == 6f, "C06B-2 a worse second die counts (14, then 1), and there is no third");
        ally = Warded(caster, "twenty", "Will");
        save = Throw(ally, SavingThrowType.Will, 1, 20);
        Check(save.IsPassed && save.D20.Value == 20, "C06B-2 a natural 1 can be rerolled and a natural 20 succeeds as the engine rules");

        foreach (int[] row in new[] { new[] { 2, 4 }, new[] { 4, 4 }, new[] { 6, 6 } })
        {
            ally = Warded(caster, "competent-" + row[0], "Will");
            ally.Stats.SaveWill.AddModifier(row[0], (Fact)null, null, ModifierDescriptor.Competence); ally.Stats.SaveWill.AddModifier(1, (Fact)null, null, ModifierDescriptor.Morale);
            save = Throw(ally, SavingThrowType.Will, 2, 3);
            Check(rolled == 2 && save.StatValue == row[1] + 1 && ally.Stats.SaveWill.ModifiedValue == row[0] + 1, "C06B-3 with a +" + row[0] + " competence bonus of its own the reroll uses +" + row[1] + ", and other bonuses still count");
        }

        // Native effects around a save: the result is read once, after the ward.
        Func<string, Kingmaker.ElementsSystem.ActionList> apply = kind => { var action = New<Outcome>("$" + kind); action.Kind = kind; return new Kingmaker.ElementsSystem.ActionList { Actions = new Kingmaker.ElementsSystem.GameAction[] { action } }; };
        var saved = New<Kingmaker.UnitLogic.Mechanics.Actions.ContextActionConditionalSaved>("$saved"); saved.Failed = apply("failed"); saved.Succeed = apply("resisted");
        var run = New<AbilityEffectRunAction>("$run"); run.SavingThrowType = SavingThrowType.Will; run.Actions = new Kingmaker.ElementsSystem.ActionList { Actions = new Kingmaker.ElementsSystem.GameAction[] { saved } };
        var spell = New<BlueprintAbility>("Spell"); spell.ComponentsArray = new BlueprintComponent[] { run };
        UnitEntityData enemy = Person("wizard", 0, 5f, true);
        foreach (int second in new[] { 16, 2 })
        {
            ally = Warded(caster, "target-" + second, "Will");
            dice.Clear(); dice.Enqueue(3); dice.Enqueue(second);
            var context = new AbilityExecutionContext(new AbilityData(spell, enemy.Descriptor), new AbilityParams { DC = 15 }, new TargetWrapper(ally), null);
            outcomes.Clear(); run.Apply(context, new TargetWrapper(ally));
            Check(outcomes.Count == 1 && outcomes[0] == (second == 2 ? "failed" : "resisted") && Held(ally, "Will") == 0, "C06B-2 a native spell whose save was rerolled (" + second + ") applies only the final outcome, once");
        }

        // Two sources and two recipients.
        ally = Warded(caster, "shared", "Will");
        Ward(ally, rival, "Will");
        UnitEntityData friend = Warded(caster, "friend", "Will");
        save = Throw(ally, SavingThrowType.Will, 2, 3, 20);
        Check(!save.IsPassed && rolled == 2 && Held(ally, "Will") == 1 && ToggleOf(ally) != null && ToggleOf(ally).IsOn, "C06B-3 two wards from two cavaliers: one answers one save, its failed reroll is not rerolled by the other, and the toggle stays for the second");
        save = Throw(ally, SavingThrowType.Will, 2, 20);
        Check(!save.IsPassed && rolled == 1 && Held(ally, "Will") == 1, "C06B-3 the second ward waits for the next immediate action");
        Rested(ally); save = Throw(ally, SavingThrowType.Will, 2, 20);
        Check(save.IsPassed && Held(ally, "Will") == 0 && ToggleOf(ally) == null && Held(friend, "Will") == 1 && Swift(friend) == 0f, "C06B-3 then it answers another save; the other recipient's ward and action are untouched");

        ally = Warded(caster, "late", "Will"); Clock(1061); Tick(ally);
        save = Throw(ally, SavingThrowType.Will, 2, 20);
        Check(!save.IsPassed && rolled == 1 && Swift(ally) == 0f, "C06B-3 an expired ward answers nothing");
        Clock(1000);
        Fact learned = caster.Descriptor.Progression.Features.Enumerable.Single(f => ReferenceEquals(f.Blueprint, Granted(2)));
        ally = Warded(caster, "orphan", "Will"); Forget(caster, learned);
        save = Throw(ally, SavingThrowType.Will, 2, 20);
        Check(!save.IsPassed && rolled == 1 && Swift(ally) == 0f, "C06B-2 a ward whose cavalier no longer has Danger Ward (retraining) is void");
    }

    // C06B-2, the native Secret of Quelling Disasters beside a ward, in both orders: its bonus is spent exactly when the final result needs it.
    static void Order()
    {
        Clock(1200);
        UnitEntityData caster = Cavalier("secret-keeper");
        var rescue = New<Kingmaker.Designers.Mechanics.Buffs.SaveSuccessIfBonus>("$SaveSuccessIfBonus"); rescue.Value = 7;
        var secret = New<BlueprintBuff>("SecretOfQuellingDisastersBuff"); secret.Stacking = StackingType.Replace; secret.ComponentsArray = new BlueprintComponent[] { rescue };
        foreach (bool first in new[] { true, false })
        {
            Func<int, int, string> run = (one, two) =>
            {
                UnitEntityData ally = Person("quelled-" + first + one + "-" + two, 0, 3f, false); ally.Stats.SaveWill.BaseValue = 5;
                if (first) ally.Descriptor.AddBuff(secret, ally, null);
                Ward(ally, caster, "Will"); ToggleOf(ally).IsOn = true;
                if (!first) ally.Descriptor.AddBuff(secret, ally, null);
                dice.Clear(); dice.Enqueue(one); dice.Enqueue(two);
                var counter = new SaveCounter(); EventBus.Subscribe(counter);
                var save = Rulebook.Trigger(new RuleSavingThrow(ally, SavingThrowType.Will, 25));
                EventBus.Unsubscribe(counter);
                return (save.IsPassed ? "passed" : "failed") + " " + save.RollResult + " ward " + Held(ally, "Will") + " secret " + On(ally, secret).Count + " events " + counter.Ended;
            };
            string both = run(1, 10), alone = run(14, 20), neither = run(1, 2), unneeded = run(1, 17);
            Check(both == "passed 26 ward 0 secret 0 events 1" && alone == "passed 26 ward 1 secret 0 events 1" && neither == "failed 11 ward 0 secret 1 events 1" && unneeded == "passed 26 ward 0 secret 1 events 1",
                "C06B-2 a native rescuing bonus received " + (first ? "before" : "after") + " the ward: spent with it when the second die needs it, alone when the first does, kept when it cannot help or is not needed (" + string.Join("; ", new[] { both, alone, neither, unneeded }) + ")");
        }
    }

    // C06B-3, which die a ward may answer.
    static void Dice()
    {
        Clock(1300);
        UnitEntityData caster = Cavalier("die-judge");
        Func<string, OtherDie, int, UnitEntityData> holder = (kind, other, imposed) => { other.Kind = kind; other.Imposed = imposed; UnitEntityData unit = Warded(caster, kind + imposed, "Will"); Learn(unit, Holding(kind + imposed + "Feature", other)); return unit; };
        foreach (var row in new[] { new { Kind = "reroll", Imposed = 0, Dice = 2, Shown = 4 }, new { Kind = "before", Imposed = 4, Dice = 0, Shown = 4 }, new { Kind = "after", Imposed = 4, Dice = 1, Shown = 4 }, new { Kind = "after", Imposed = 3, Dice = 1, Shown = 3 } })
        {
            UnitEntityData ally = holder(row.Kind, New<OtherDie>("$other"), row.Imposed);
            RuleSavingThrow save = Throw(ally, SavingThrowType.Will, 3, 4, 20);
            Check(!save.IsPassed && save.D20.Value == row.Shown && rolled == row.Dice && Held(ally, "Will") == 1 && Swift(ally) == 0f && Debt(ally) == "", "C06B-3 a save whose die was " + (row.Kind == "reroll" ? "already rerolled" : "imposed " + row.Kind + " the roll (" + row.Imposed + ")") + " is left alone and spends nothing");
        }
    }

    // C06B-2 and C06B-3, saves inside saves.
    static void Nested()
    {
        Clock(1400);
        UnitEntityData caster = Cavalier("nest");
        Func<string, SavingThrowType, SavingThrowType, bool, UnitEntityData> holder = (id, of, then, late) =>
        {
            UnitEntityData unit = Warded(caster, id, "Will"); OtherSave.Inner.Clear();
            var other = New<OtherSave>("$nested"); other.Of = of; other.Then = then; other.Late = late; Learn(unit, Holding(id + "Feature", other));
            return unit;
        };
        UnitEntityData ally = holder("outer", SavingThrowType.Will, SavingThrowType.Reflex, false);
        RuleSavingThrow save = Throw(ally, SavingThrowType.Will, 19, 3, 12);
        Check(OtherSave.Inner.Count == 1 && OtherSave.Inner[0].D20.Value == 19 && save.IsPassed && save.D20.RollHistory.SequenceEqual(new[] { 3, 12 }) && Held(ally, "Will") == 0, "C06B-3 another save before its die does not hide the save's own die: 3, rerolled 12 + 4");
        ally = holder("inner", SavingThrowType.Reflex, SavingThrowType.Will, false);
        save = Throw(ally, SavingThrowType.Reflex, 3, 12, 2);
        Check(OtherSave.Inner[0].IsPassed && !save.IsPassed && save.D20.Value == 2 && rolled == 3 && Held(ally, "Will") == 0, "C06B-3 and a Will save inside a Reflex save is the one answered");
        ally = holder("after", SavingThrowType.Will, SavingThrowType.Will, true);
        save = Throw(ally, SavingThrowType.Will, 2, 11, 11);
        Check(save.IsPassed && save.StatValue == 4 && OtherSave.Inner[0].StatValue == 0 && !OtherSave.Inner[0].IsPassed, "C06B-2 the +4 belongs to its one save: a Will save that its result causes has none (11 + 4 succeeds, 11 fails)");
    }

    // C06B-3, the shared immediate action of each recipient.
    static void Reaction()
    {
        Clock(2000);
        UnitEntityData caster = Cavalier("budget");
        Func<string, UnitEntityData> both = id =>
        {
            UnitEntityData unit = Warded(caster, id, "Will");
            Ward(unit, caster, "Reflex");
            return unit;
        };
        Func<UnitEntityData, SavingThrowType, bool> answers = (unit, type) => { Throw(unit, type, 2, 20); return rolled == 2; };
        Action<UnitEntityData> prepare = unit => { unit.CombatState.Cooldown.SwiftAction = 0f; defense.GetType().GetMethod("HandleNewCombatRound", F).Invoke(defense, new object[] { unit }); };

        UnitEntityData ally = both("real-time");
        Check(answers(ally, SavingThrowType.Will) && !answers(ally, SavingThrowType.Reflex) && Held(ally, "Reflex") == 1 && Swift(ally) == 6f, "C06B-3 real time: the second ward waits while the six-second swift cooldown runs, and is kept");
        turnBased = true;
        Check(!answers(ally, SavingThrowType.Reflex), "C06B-3 turned turn-based inside that window it still waits");
        prepare(ally);
        Check(Swift(ally) == 6f && Debt(ally) == "", "C06B-3 and the first prepared turn pays that swift action");
        turnBased = false; Pass(3, ally); bool soon = answers(ally, SavingThrowType.Reflex); Pass(3.1, ally);
        Check(!soon && Swift(ally) == 0f && answers(ally, SavingThrowType.Reflex), "C06B-3 when the engine has run its six seconds down the kept ward answers, not before");

        turnBased = true;
        ally = both("off-turn");
        Check(answers(ally, SavingThrowType.Will) && Swift(ally) == 0f && Debt(ally) == "Owed" && !answers(ally, SavingThrowType.Reflex) && Held(ally, "Reflex") == 1, "C06B-3 turn-based, off its turn: it borrows the next turn's swift action, and no second reaction until that is paid");
        prepare(ally);
        bool paid = Swift(ally) == 6f && Debt(ally) == "";
        prepare(ally);
        Check(paid && Swift(ally) == 0f && answers(ally, SavingThrowType.Reflex), "C06B-3 its next preparation pays the debt exactly once; the turn after that is free again");

        ally = both("own-turn"); turn = Blank<TurnController>(); Set(turn, "Unit", ally); Set(turn, "Status", TurnController.TurnStatus.Acting);
        Check(answers(ally, SavingThrowType.Will) && Swift(ally) == 6f && Debt(ally) == "" && !answers(ally, SavingThrowType.Reflex), "C06B-3 on its own turn it spends this turn's swift action; a spent swift action refuses");
        turn = null;

        ally = both("defender"); ally.Descriptor.AddBuff(debts[0], ally, null); ally.Descriptor.AddBuff(debts[1], ally, null);
        Check(!answers(ally, SavingThrowType.Will) && Held(ally, "Will") == 1, "C06B-3 a swift action already borrowed by the Mounted Combat check blocks the ward");
        Rested(ally); turnBased = false;

        ally = both("surprised"); ally.CombatState.Cooldown.Initiative = 1f; bool waiting = ally.CombatState.IsWaitingInitiative, early = answers(ally, SavingThrowType.Will); ally.CombatState.Cooldown.Initiative = 0f;
        helpless.Add(ally.Descriptor.State); bool bound = answers(ally, SavingThrowType.Will); helpless.Clear();
        ally.Descriptor.State.LifeState = UnitLifeState.Unconscious; bool asleep = answers(ally, SavingThrowType.Will); ally.Descriptor.State.LifeState = UnitLifeState.Conscious;
        Check(waiting && !early && !bound && !asleep && Held(ally, "Will") == 1 && Swift(ally) == 0f, "C06B-3 no reaction before its initiative, helpless or unconscious; nothing is spent");
        Set(ally.CombatState, "m_InCombat", false);
        Check(answers(ally, SavingThrowType.Will) && Swift(ally) == 0f && Debt(ally) == "Owed+Window", "C06B-3 outside combat (a trap) it can react, on the six-second window alone");
        Set(defense, "Enabled", false); bool off = answers(both("disabled"), SavingThrowType.Will); Set(defense, "Enabled", true);
        Check(!off, "C06B-3 no free reroll while the mod's reaction service is off");
    }

    static bool Answers(UnitEntityData unit, SavingThrowType type) { Throw(unit, type, 2, 20); return rolled == 2; }
    static UnitEntityData Doubly(UnitEntityData caster, string id) { UnitEntityData unit = Warded(caster, id, "Will"); Ward(unit, caster, "Reflex"); return unit; }
    static void NativeClear(UnitEntityData unit) { typeof(UnitCombatState.Cooldowns).GetMethod("Clear", F).Invoke(unit.CombatState.Cooldown, null); }
    static void Fight(UnitEntityData unit, bool joins) { Set(unit.CombatState, "m_InCombat", joins); if (!joins) unit.CombatState.Prepared = false; }
    static void Tell(string handler, object argument) { defense.GetType().GetMethod(handler, F).Invoke(defense, new[] { argument }); }

    // C06B-3 outside combat, where the engine runs no cooldown, and across the edge of a fight. No state is cleared by hand.
    static void Traps()
    {
        Clock(5000);
        UnitEntityData caster = Cavalier("delver");
        Func<string, UnitEntityData> trapped = id => { UnitEntityData unit = Doubly(caster, id); Fight(unit, false); return unit; };
        UnitEntityData ally = trapped("soon");
        bool first = Answers(ally, SavingThrowType.Will); Pass(5.9, ally);
        Check(first && Swift(ally) == 0f && Debt(ally) == "Owed+Window" && !Answers(ally, SavingThrowType.Reflex) && Held(ally, "Reflex") == 1, "C06B-3 a second trap within six seconds finds the reaction used; the ward is kept");
        Pass(0.2, ally);
        Check(Debt(ally) == "" && Answers(ally, SavingThrowType.Reflex), "C06B-3 one after six seconds is answered");

        // Combat exit with a debt, then the next trap.
        turnBased = true; ally = Doubly(caster, "debtor"); Answers(ally, SavingThrowType.Will); string owed = Debt(ally);
        Fight(ally, false); NativeClear(ally); turnBased = false; Tell("HandleUnitLeaveCombat", ally);
        bool during = Answers(ally, SavingThrowType.Reflex); float stuck = Swift(ally); Pass(6.1, ally);
        Check(owed == "Owed" && !during && stuck == 0f && Answers(ally, SavingThrowType.Reflex), "C06B-3 leaving combat with a borrowed swift action makes it one six-second window, and no cooldown that never runs down");

        // The same edge for the Mounted Combat feat's own state: a check made off-turn, its rider leaves the fight, and the next one begins.
        Func<double, string> feat = wait =>
        {
            turnBased = true; UnitEntityData knight = Person("knight-" + wait, 0, 0f, false); knight.Descriptor.AddBuff(debts[0], knight, null); knight.Descriptor.AddBuff(debts[1], knight, null);
            turnBased = false; Leave(knight); string left = Debt(knight) + " " + Swift(knight); Pass(wait, knight); Enter(knight);
            return left + ", then " + Swift(knight);
        };
        string quick = feat(2), slow = feat(7);
        Check(quick == "Owed+Window 0, then 6" && slow == "Owed+Window 0, then 0", "C06B-3 the Mounted Combat check's debt crosses the same edge: it is paid in a fight that begins inside its window, and never as a cooldown that stands still (" + quick + "; " + slow + ")");

        // Into a fight inside the window, as the engine prepares it: cooldowns cleared, then the initiative event.
        ally = trapped("ambushed"); Answers(ally, SavingThrowType.Will); Pass(2, ally);
        Enter(ally);
        Check(Swift(ally) == 6f && !Answers(ally, SavingThrowType.Reflex), "C06B-3 a real-time fight that starts inside the window costs this fight's swift action");
        UnitEntityData late = trapped("rested"); Answers(late, SavingThrowType.Will); Pass(6.1, late);
        Enter(late);
        ally = trapped("turned"); Answers(ally, SavingThrowType.Will); turnBased = true; Enter(ally);
        float before = Swift(ally); Tell("HandleNewCombatRound", ally);
        Check(Swift(late) == 0f && before == 0f && Swift(ally) == 6f && Debt(ally) == "", "C06B-3 one that starts later costs nothing, and a turn-based one is paid once, at the first prepared turn");
        turnBased = false;

        // Review r02: what a use costs is charged once, however often fights end and begin inside its window. Native charges are counted.
        Func<int> charges = () => (int)Get(defense, "SwiftChargeCount");
        Type policy = K("Domain.MountedCombatDefensePolicy"); object fresh = Activator.CreateInstance(K("Domain.MountedCombatDefenseState"));
        Action<UnitEntityData, string> check = (unit, commitment) =>
        {
            object transition = policy.GetMethod("Commit", F).Invoke(null, new object[] { fresh, Enum.Parse(K("Domain.MountedCombatDefenseCommitment"), commitment) });
            defense.GetType().GetMethod("Apply", F).Invoke(defense, new object[] { unit, fresh, transition });
        };
        Func<string, Action<UnitEntityData>, bool, string> cross = (id, use, peace) =>
        {
            UnitEntityData unit = Doubly(caster, id); Fight(unit, !peace); int start = charges(); use(unit); int paid = charges() - start;
            turnBased = false; if (!peace) { Pass(1, unit); Leave(unit); } Pass(1, unit);
            Enter(unit); int first2 = charges() - start; string state = Debt(unit); float swift = Swift(unit); Pass(1, unit); Leave(unit); Enter(unit); int again = charges() - start; bool held = !Answers(unit, SavingThrowType.Reflex);
            Pass(3.1, unit); string over = Debt(unit); Pass(3, unit);
            return paid + "," + first2 + "," + again + " " + state + " " + swift + " " + held + " '" + over + "' " + Swift(unit);
        };
        Action<UnitEntityData> ward = unit => Answers(unit, SavingThrowType.Will);
        var rows = new[]
        {
            new { Name = "the Mounted Combat check in real time", Got = cross("paid-rt", unit => check(unit, "RealTimeWindow"), false), Want = "1,1,1 Window 0 True '' 0" },
            new { Name = "a ward in real time", Got = cross("ward-rt", ward, false), Want = "1,1,1 Window 0 True '' 0" },
            new { Name = "the check on its own turn", Got = cross("paid-own", unit => { turnBased = true; check(unit, "SpendCurrentSwift"); }, false), Want = "1,1,1 Window 0 True 'Window' 0" },
            new { Name = "the check borrowed off-turn", Got = cross("borrowed", unit => { turnBased = true; check(unit, "BorrowNextSwift"); }, false), Want = "0,1,1 Window 6 True 'Window' 0" },
            new { Name = "a trap outside combat", Got = cross("trap", ward, true), Want = "0,1,1 Window 6 True 'Window' 0" },
            new { Name = "a window saved before this change", Got = cross("saved", unit => unit.Descriptor.AddBuff(debts[2], unit, TimeSpan.FromSeconds(6)), true), Want = "0,0,0 Window 0 True 'Window' 0" },
        };
        // Review r03: a turn-based fight begins inside the window and the mode changes before this unit's first turn.
        Func<string, Action<UnitEntityData>, bool, string> switched = (id, use, peace) =>
        {
            // The switch concerns every unit: what earlier checks left is settled first.
            turnBased = false; Patched("ChargeModeBoundaryPostfix", false, false);
            UnitEntityData unit = Doubly(caster, id); Fight(unit, !peace); int start = charges(); use(unit); if (!peace) { turnBased = false; Leave(unit); }
            int before2 = charges() - start; Pass(2, unit); turnBased = true; Enter(unit); int began = charges() - start;
            turnBased = false; Patched("ChargeModeBoundaryPostfix", false, false); int after = charges() - start; float swift = Swift(unit);
            double left = On(unit, debts[2]).Single().TimeLeft.TotalSeconds; Patched("ChargeModeBoundaryPostfix", false, false); Patched("InitiativePrefix", new RuleInitiativeRoll(unit, null)); int again = charges() - start;
            return before2 + "," + began + "," + after + "," + again + " " + Debt(unit) + " " + swift + " " + left;
        };
        // Review r04: the window's native end has passed and the engine has not taken the buffs off yet when the hook runs.
        Func<string, Action<UnitEntityData>, bool, string, double, string> elapsed = (id, use, peace, hook, at) =>
        {
            turnBased = false; Patched("ChargeModeBoundaryPostfix", false, false);
            UnitEntityData unit = Doubly(caster, id + hook + at); Fight(unit, !peace); use(unit); if (!peace) { turnBased = false; Leave(unit); }
            int start = charges(); double end = On(unit, debts[2]).Single().EndTime.TotalSeconds;
            if (hook == "mode") { turnBased = true; Pass(1, unit); Enter(unit); }
            Clock(end + at); if (hook == "mode") { turnBased = false; Patched("ChargeModeBoundaryPostfix", false, false); Patched("ChargeModeBoundaryPostfix", false, false); } else if (hook == "turn") { turnBased = true; Enter(unit); NativeClear(unit); Tell("HandleNewCombatRound", unit); } else Enter(unit);
            string now = charges() - start + " " + Swift(unit) + " " + On(unit, debts[2]).Count; turnBased = false; Tick(unit);
            return now + " then " + (charges() - start) + " " + Swift(unit) + " '" + Debt(unit) + "'";
        };
        Action<UnitEntityData> borrow = unit => { turnBased = true; check(unit, "BorrowNextSwift"); }, pay = unit => check(unit, "RealTimeWindow");
        foreach (var use in new[] { new { Name = "a ward", Use = ward, Peace = true }, new { Name = "the Mounted Combat check", Use = borrow, Peace = false }, new { Name = "a paid check", Use = pay, Peace = false } })
            foreach (string hook in new[] { "fight", "mode", "turn" })
            {
                string at0 = elapsed(use.Name, use.Use, use.Peace, hook, 0), past = elapsed(use.Name, use.Use, use.Peace, hook, 1.5), live = elapsed(use.Name, use.Use, use.Peace, hook, -0.5);
                string wanted = hook == "turn" ? "1 6 0 then 1 6 ''" : use.Name == "a paid check" ? "0 0 1 then 0 0 'Window'" : "1 6 1 then 1 6 'Window'";
                Check(at0 == "0 0 1 then 0 0 ''" && past == at0 && live == wanted, "C06B-3 the window of " + use.Name + " at and after its native end, its buffs still attached, when " + (hook == "fight" ? "a fight is prepared" : hook == "mode" ? "the mode changes" : "its unit's turn is prepared") + ": no charge, and none after the cleanup; half a second before its end as ever (" + at0 + "; " + past + "; " + live + ")");
            }
        UnitEntityData again2 = trapped("over"); bool one = Answers(again2, SavingThrowType.Will); Clock(On(again2, debts[2]).Single().EndTime.TotalSeconds); bool two = Answers(again2, SavingThrowType.Reflex);
        Check(one && two && On(again2, debts[1]).Count == 1 && On(again2, debts[2]).Count == 1 && On(again2, debts[2]).Single().TimeLeft.TotalSeconds == 6 && On(again2, debts[1]).Single().TimeLeft.TotalSeconds == 6, "C06B-3 and the next reaction at that moment opens one new window in its place");
        UnitEntityData lasting = Person("lasting", 0, 0f, false); lasting.Descriptor.AddBuff(debts[0], lasting, null); lasting.Descriptor.AddBuff(debts[1], lasting, null); Clock(game.Player.GameTime.TotalSeconds + 600); turnBased = true;
        bool held2 = Debt(lasting) == "Spent+Owed"; NativeClear(lasting); Tell("HandleNewCombatRound", lasting); turnBased = false;
        Check(held2 && Swift(lasting) == 6f && Debt(lasting) == "", "C06B-3 a debt borrowed off-turn has no end: it waits for the turn however late");

        string trap2 = switched("trap-switched", ward, true), debt2 = switched("debt-switched", unit => { turnBased = true; check(unit, "BorrowNextSwift"); }, false), paid2 = switched("paid-switched", unit => check(unit, "RealTimeWindow"), false);
        Check(trap2 == "0,0,1,1 Window 6 4" && debt2 == "0,0,1,1 Window 6 4" && paid2 == "1,1,1,1 Window 0 4", "C06B-3 a turn-based fight switched to real time before the first turn: an unpaid trap reaction and the check's debt are charged once at the switch, a paid one never, and the window keeps its end (" + trap2 + "; " + debt2 + "; " + paid2 + ")");
        // In combat, but the fight not prepared yet: the engine would clear the charge.
        UnitEntityData early = trapped("early"); Fight(early, true); int none = charges(); bool used = Answers(early, SavingThrowType.Will); bool kept = charges() == none && Debt(early) == "Owed+Window"; Enter(early);
        Check(used && kept && charges() == none + 1 && Swift(early) == 6f && Debt(early) == "Window", "C06B-3 a reaction in the moment before the fight is prepared is charged when it is");
        foreach (var row in rows) Check(row.Got == row.Want, "C06B-3 fights that end and begin inside the window of " + row.Name + ": native charges after the use, the first and the second entry, and the swift action then (" + row.Got + ")");
    }

    static void Leave(UnitEntityData unit) { Fight(unit, false); unit.CombatState.Prepared = false; NativeClear(unit); Tell("HandleUnitLeaveCombat", unit); }
    // A fight as the engine prepares it: cooldowns cleared, the unit marked, then the initiative event.
    static void Enter(UnitEntityData unit) { Fight(unit, true); NativeClear(unit); unit.CombatState.Prepared = true; Patched("InitiativePrefix", new RuleInitiativeRoll(unit, null)); }
    // The product's own hooks at the native initiative and mode changes, through the bridge the patches use.
    static void Patched(string hook, params object[] args) { K("Integration.MountedPatchController").GetNestedType("PatchMethods", F).GetMethod(hook, F).Invoke(null, args); }

    // C06B-2, review r02: consent belongs to the grant it was given to.
    static void Consent()
    {
        Clock(10000);
        BlueprintFeature feature = Granted(2);
        UnitEntityData caster = Cavalier("retrainee"), other = Cavalier("witness"), ally = Person("consenting", 0, 3f, false);
        Action retrain = () => { Forget(caster, caster.Descriptor.Progression.Features.Enumerable.Single(f => ReferenceEquals(f.Blueprint, feature))); Learn(caster, feature); };
        Ward(ally, caster, "Will"); ToggleOf(ally).IsOn = true; retrain(); Pass(61, ally, caster);
        bool gone = ToggleOf(ally) == null; Ward(ally, caster, "Will");
        Check(gone && !ToggleOf(ally).IsOn && !Answers(ally, SavingThrowType.Will) && Swift(ally) == 0f && Held(ally, "Will") == 1, "C06B-2 a ward that outlives its grant leaves no consent behind when it expires: the new grant's ward starts off and spends nothing");
        // The new grant's ward while the void one still stands with its toggle on.
        ToggleOf(ally).IsOn = true; retrain(); Ward(ally, caster, "Reflex");
        Check(!ToggleOf(ally).IsOn && !Answers(ally, SavingThrowType.Reflex), "C06B-2 nor does it lend its toggle while it still stands");
        ToggleOf(ally).IsOn = true; Pass(61, ally);
        Ward(ally, caster, "Fortitude");
        Check(ToggleOf(ally).IsOn, "C06B-2 consent given to the new grant is remembered for it");

        // A valid second source beside the void ward.
        UnitEntityData shared = Person("shared-consent", 0, 3f, false); Ward(shared, caster, "Will"); Ward(shared, other, "Will"); ToggleOf(shared).IsOn = true; retrain();
        bool kept = ToggleOf(shared).IsOn; Ward(shared, caster, "Reflex"); bool still = ToggleOf(shared).IsOn && Answers(shared, SavingThrowType.Will) && Held(shared, "Will") == 1;
        Check(kept && still, "C06B-2 a valid ward of another cavalier keeps the toggle it shares, and answers");
    }

    // C06B-2, review r02: an engine fault at either die.
    static void Faults()
    {
        Clock(11000);
        UnitEntityData caster = Cavalier("unlucky"), ally = Warded(caster, "faulted", "Will");
        int report0 = reports.Count;
        // Only the fault injected here may leave the log of the whole run.
        Func<int> injected = () => logged.RemoveAll(entry => entry.StartsWith("System.InvalidOperationException: injected die fault"));
        Throw(ally, SavingThrowType.Will, -1); bool contained = injected() >= 1 && reports.Count == report0 && Held(ally, "Will") == 1 && Swift(ally) == 0f;
        RuleSavingThrow save = Throw(ally, SavingThrowType.Will, 2, 20);
        Check(contained && save.IsPassed && Held(ally, "Will") == 0, "C06B-2 a fault at the save's own die leaves the ward unspent, and the next save is answered as usual");
        ally = Warded(caster, "half-paid", "Will"); lines.Clear();
        save = Throw(ally, SavingThrowType.Will, 3, -1);
        bool told = reports.Count == report0 + 1 && reports[report0].Contains("Danger Ward failed on half-paid"); reports.RemoveRange(report0, reports.Count - report0);
        Check(told && !save.IsPassed && save.D20.Value == 3 && save.StatValue == 0 && Held(ally, "Will") == 0 && ToggleOf(ally) == null && Swift(ally) == 6f && lines.Count == 0 && !ally.Stats.SaveWill.Modifiers.Any(m => m.ModDescriptor == ModifierDescriptor.Competence),
            "C06B-2 a fault after the payment: action and ward are spent together, the save keeps its first result, nothing stays on the unit, and it is reported");
        logged.Add("an earlier, unexpected error"); injected(); bool survives = logged.Remove("an earlier, unexpected error");
        Check(survives, "the run's other native errors stay in its log, which the last check reads");
    }

    // Review r02: a native body that another mod changed.
    static void AlteredBody()
    {
        MethodInfo die = typeof(RulebookEvent.Dice).GetProperty("D20").GetGetMethod(), settled = typeof(RuleSavingThrow).GetProperty("StatValue").GetSetMethod(true), transpiler = K("Integration.MountedPatchController").GetNestedType("PatchMethods", F).GetMethod("CavalierSaveTranspiler", F);
        MethodInfo native = typeof(RuleSavingThrow).GetMethod("OnTrigger", F), start = K("Integration.CavalierPatchPolicy").GetMethod("Start", F); var heard = new List<string>();
        var outcomes2 = new List<string>();
        try
        {
            foreach (var calls2 in new[] { new[] { die, settled }, new[] { settled }, new[] { die }, new[] { die, die, settled }, new[] { die, settled, settled }, new[] { settled, die } })
            {
                var body = calls2.Select(call => new Harmony12.CodeInstruction(System.Reflection.Emit.OpCodes.Call, call)).ToList(); heard.Clear(); start.Invoke(null, new object[] { (Action<string>)heard.Add, null });
                var made = ((IEnumerable<Harmony12.CodeInstruction>)transpiler.Invoke(null, new object[] { body.ToList(), native })).ToList();
                int warnings = heard.Count(line => line.Contains("RuleSavingThrow.OnTrigger") && line.Contains("The native saving throw is not in its known form; Danger Ward rerolls no save."));
                outcomes2.Add(made.Count == calls2.Length + 3 ? "patched" + warnings : made.Select(i => i.operand).SequenceEqual(calls2.Cast<object>()) ? "left" + warnings : "broken");
            }
        }
        finally { start.Invoke(null, new object[] { null, null }); }
        Check(string.Join(" ", outcomes2.ToArray()) == "patched0 left1 left1 left1 left1 left1", "C06B-2 only the one die followed by the one statistic is patched; a missing, doubled or reversed place leaves the body alone with one warning, and nothing throws (" + string.Join(" ", outcomes2.ToArray()) + ")");
    }

    // Lion's Call beside a ward: its better-of-two die is a reroll, its single die is not.
    static void WithLion()
    {
        Clock(12000);
        UnitEntityData caster = Cavalier("pawfriend"), lion = Person("lion", 2, 0f, false), foe = Person("dreadful", 0, 5f, true);
        object content = ((IDictionary)Get(graph, "OrderContents"))[Enum.Parse(K("Domain.CavalierOrder"), "Lion")];
        var call = (BlueprintAbility)((BlueprintFeature)((IEnumerable)content.GetType().GetMethod("At", F).Invoke(content, new object[] { 2 })).Cast<object>().First()).ComponentsArray.OfType<AddFacts>().Single().Facts.Single();
        var courage = (BlueprintBuff)Get(call.ComponentsArray.Single(c => c.GetType().Name == "CavalierLionRally"), "Buff");
        var frightened = New<BlueprintBuff>("Frightened"); var imposes = New<AddCondition>("$frightened"); imposes.Condition = UnitCondition.Frightened; frightened.ComponentsArray = new BlueprintComponent[] { imposes };
        var shaken = New<BlueprintBuff>("Shaken"); var unnerves = New<AddCondition>("$shaken"); unnerves.Condition = UnitCondition.Shaken; shaken.ComponentsArray = new BlueprintComponent[] { unnerves };
        Func<BlueprintBuff, Kingmaker.ElementsSystem.ActionList> apply = buff => { var a = New<Kingmaker.UnitLogic.Mechanics.Actions.ContextActionApplyBuff>("$apply"); a.Buff = buff; return new Kingmaker.ElementsSystem.ActionList { Actions = new Kingmaker.ElementsSystem.GameAction[] { a } }; };
        Func<string, BlueprintBuff, int[], RuleSavingThrow> play = (name, failed, faces) =>
        {
            var saved = New<Kingmaker.UnitLogic.Mechanics.Actions.ContextActionConditionalSaved>("$saved"); saved.Failed = apply(failed); saved.Succeed = new Kingmaker.ElementsSystem.ActionList { Actions = new Kingmaker.ElementsSystem.GameAction[0] };
            var run = New<AbilityEffectRunAction>("$run"); run.SavingThrowType = SavingThrowType.Will; run.Actions = new Kingmaker.ElementsSystem.ActionList { Actions = new Kingmaker.ElementsSystem.GameAction[] { saved } };
            var descriptor = New<Kingmaker.Blueprints.Classes.Spells.SpellDescriptorComponent>("$descriptor"); descriptor.Descriptor = Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Fear | Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.MindAffecting;
            var spell = New<BlueprintAbility>(name); spell.ComponentsArray = new BlueprintComponent[] { run, descriptor };
            UnitEntityData ally = Warded(caster, "called-" + name, "Will"); ally.Descriptor.AddBuff(courage, new MechanicsContext(lion, lion.Descriptor, call, null, null), TimeSpan.FromMinutes(1));
            var save = new RuleSavingThrow(ally, SavingThrowType.Will, 15) { Reason = new MechanicsContext(foe, null, spell, null, null) };
            K("Integration.CavalierFright").GetMethod("From", F).Invoke(null, new object[] { save, run });
            dice.Clear(); foreach (int face in faces) dice.Enqueue(face); rolled = 0;
            return Rulebook.Trigger(save);
        };
        RuleSavingThrow fear = play("Fear", frightened, new[] { 3, 7, 20 });
        Check(!fear.IsPassed && rolled == 2 && fear.D20.RollHistory.SequenceEqual(new[] { 3, 7 }) && Held(fear.Initiator, "Will") == 1 && Swift(fear.Initiator) == 0f, "C06B-3 with Lion's Call, a Fear save rolls its two dice and the ward leaves it alone, unspent");
        RuleSavingThrow doom = play("Doom", shaken, new[] { 3, 12, 20 });
        Check(doom.IsPassed && rolled == 2 && doom.D20.RollHistory.SequenceEqual(new[] { 3, 12 }) && doom.D20.RerollSource == objectNames[WardBuff("Will")] && Held(doom.Initiator, "Will") == 0, "C06B-3 a Doom save rolls one die, which the ward answers");
    }

    // C06B-3, the mode changes while nobody tries to react: party, pet and an allied stranger alike.
    static void ModeChange()
    {
        Clock(6000);
        UnitEntityData caster = Cavalier("switcher"), friend = Doubly(caster, "member"), pet = Doubly(caster, "pet"), npc = Stranger("ranger", 3f);
        Ward(npc, caster, "Will"); Ward(npc, caster, "Reflex");
        var all = new[] { friend, pet, npc };
        turnBased = true; bool borrowed = all.All(unit => Answers(unit, SavingThrowType.Will) && Debt(unit) == "Owed");
        turnBased = false; Patched("ChargeModeBoundaryPostfix", false, false);
        bool charged = all.All(unit => Swift(unit) == 6f && Debt(unit) == "Window");
        Pass(6.1, all);
        Check(borrowed && charged && all.All(unit => Swift(unit) == 0f && Debt(unit) == "") && all.All(unit => Answers(unit, SavingThrowType.Reflex)), "C06B-3 real time charges each borrowed swift action when the mode changes, for a party member, a pet and an ally alike, so a later save is answered");
    }

    // C06B-3, the ridden dog: its own prepared share of the pair's turn is its turn.
    static void DogTurn()
    {
        Clock(7000); turnBased = true;
        UnitEntityData caster = Cavalier("kennel"), rider = Person("houndmaster", 0, 0f, false), dog = Dog("rideable"), foe = Person("turn-holder", 0, 9f, true);
        foreach (string save in saves) Ward(dog, caster, save);
        ToggleOf(dog).IsOn = true; Ride(rider, dog);
        Type kind = K("Integration.MountedPairTurnParticipant");
        object participant = Blank(kind); Set(participant, "relationship", K("Integration.MountedPatchController").GetNestedType("PatchBridge", F).GetField("Service", F).GetValue(null));
        object settings = Blank(Field(kind, "settings").FieldType); Set(settings, "EnablePairedActivation", true); Set(participant, "settings", settings);
        object activation = Activator.CreateInstance(Field(kind, "activation").FieldType, rider, dog); Set(participant, "activation", activation);
        ((IList)Get(turns, "participants")).Add(participant);
        Action<string, object[]> act = (method, args) => activation.GetType().GetMethod(method).Invoke(activation, args);
        Func<UnitEntityData, TurnController.TurnStatus, TurnController> context = (unit, status) => { var made = Blank<TurnController>(); Set(made, "Unit", unit); Set(made, "Status", status); return made; };
        // A native preparation of one actor: cooldowns cleared, then the round event; the pair's service wraps it.
        Action<UnitEntityData> prepare = unit => { act("BeginActorPreparation", new object[] { unit, turn }); NativeClear(unit); Tell("HandleNewCombatRound", unit); };
        Action open = () =>
        {
            turn = context(rider, TurnController.TurnStatus.Preparing); act("Begin", new object[] { turn });
            prepare(rider); act("FinishActorPreparation", new object[] { rider });
            Set(participant, "partnerContext", context(dog, TurnController.TurnStatus.Preparing)); prepare(dog);
        };
        Action close = () => { act("BeginEnding", new object[0]); act("EndActor", new object[] { rider }); act("EndActor", new object[] { dog }); act("FinalizeActivation", new object[0]); Set(participant, "partnerContext", null); turn = context(foe, TurnController.TurnStatus.Acting); };

        turn = context(foe, TurnController.TurnStatus.Acting);
        bool off = Answers(dog, SavingThrowType.Will) && Debt(dog) == "Owed" && Swift(dog) == 0f;
        open(); float paid = Swift(dog); string debt = Debt(dog); bool preparing = Answers(dog, SavingThrowType.Reflex);
        act("FinishActorPreparation", new object[] { dog }); Set(turn, "Status", TurnController.TurnStatus.Acting); bool acting = Answers(dog, SavingThrowType.Reflex);
        Set(turn, "Status", TurnController.TurnStatus.Ending); act("BeginEnding", new object[0]); bool ending = Answers(dog, SavingThrowType.Reflex);
        Check(off && paid == 6f && debt == "" && !preparing && !acting && !ending && Held(dog, "Reflex") == 1, "C06B-3 the ridden dog borrows off its turn, and the pair's turn that pays the debt gives it no other reaction, from its preparation to the end");
        close();
        bool between = Answers(dog, SavingThrowType.Reflex) && Debt(dog) == "Owed";
        open(); act("FinishActorPreparation", new object[] { dog }); close(); Pass(0, dog);
        open(); act("FinishActorPreparation", new object[] { dog }); Set(turn, "Status", TurnController.TurnStatus.Acting);
        bool fresh = Swift(dog) == 0f && Answers(dog, SavingThrowType.Fortitude) && Swift(dog) == 6f && Debt(dog) == "";
        Ward(dog, caster, "Will"); ToggleOf(dog).IsOn = true;
        Check(between && fresh && !Answers(dog, SavingThrowType.Will) && Swift(rider) == 0f && Debt(rider) == "", "C06B-3 between turns it can borrow again; on a fresh turn it spends that turn's own swift action once, and the rider's is untouched");
        close(); Set(turn, "Unit", dog); NativeClear(dog);
        Check(Answers(dog, SavingThrowType.Will) && Swift(dog) == 6f && Debt(dog) == "", "C06B-3 a dog that holds the native turn itself spends that turn's swift action");
        ((IList)Get(turns, "participants")).Clear();
    }

    // C06B-2, the grant behind a ward.
    static void Source()
    {
        Clock(8000);
        BlueprintFeature feature = Granted(2);
        Func<UnitEntityData, Fact> learned = unit => unit.Descriptor.Progression.Features.Enumerable.Single(f => ReferenceEquals(f.Blueprint, feature));
        UnitEntityData caster = Cavalier("mercenary"), ally = Warded(caster, "hired", "Will");
        caster.Descriptor.State.LifeState = UnitLifeState.Dead;
        Check(Answers(ally, SavingThrowType.Will), "C06B-2 a fallen cavalier's ward still answers");
        caster.Descriptor.State.LifeState = UnitLifeState.Conscious; Rested(ally); Ward(ally, caster, "Will"); ToggleOf(ally).IsOn = true;
        Forget(caster, learned(caster)); bool without = Answers(ally, SavingThrowType.Will); Learn(caster, feature); bool again = Answers(ally, SavingThrowType.Will);
        Check(!without && !again && Swift(ally) == 0f && Held(ally, "Will") == 1, "C06B-2 losing Danger Ward voids its wards, and learning it again does not bring them back");
        Ward(ally, caster, "Will"); ToggleOf(ally).IsOn = true;
        Check(Answers(ally, SavingThrowType.Will) && Held(ally, "Will") == 1, "C06B-2 a ward of the new grant, opted in again, answers beside the void one");
        Fact kept = learned(caster); string grant = (string)Get(SourceOf(caster), "Grant");
        ((Feature)kept).Reapply();
        Check(!string.IsNullOrEmpty(grant) && (string)Get(SourceOf(caster), "Grant") == grant, "C06B-2 the engine's own reapplication at a level-up keeps the grant");

        UnitEntityData gone = Cavalier("dismissed"), other = Cavalier("remaining"), friend = Warded(gone, "left-behind", "Will");
        Set(gone, "Destroyed", true); ((Dictionary<string, UnitEntityData>)Field(typeof(EntityPool<UnitEntityData>), "m_EntitiesById").GetValue(game.State.Units)).Remove("dismissed"); game.State.Units.All.Remove(gone);
        bool orphan = Answers(friend, SavingThrowType.Will);
        Check(!orphan && Swift(friend) == 0f && Held(friend, "Will") == 1, "C06B-2 the ward of a cavalier who was dismissed spends nothing");
        Ward(friend, other, "Will"); ToggleOf(friend).IsOn = true;
        Check(Answers(friend, SavingThrowType.Will) && Held(friend, "Will") == 1, "C06B-2 and another cavalier's ward on the same recipient is independent of it");
    }

    // C06B-2, a companion the player cannot command for a moment.
    static void Control()
    {
        Clock(9000);
        UnitEntityData caster = Cavalier("calm"), ally = Person("frightened", 0, 3f, false), npc = Stranger("bystander", 3f);
        ally.Descriptor.State.IsPanicked = true; bool lost = !ally.IsDirectlyControllable;
        Cast(caster, Variant("Will"));
        bool during = Answers(ally, SavingThrowType.Will);
        ally.Descriptor.State.IsPanicked = false;
        Check(lost && ally.IsDirectlyControllable && !during && ToggleOf(ally) != null && !ToggleOf(ally).IsOn && ToggleOf(npc) == null && !npc.IsDirectlyControllable, "C06B-2 a companion warded while panicked holds the toggle, off, when he can be commanded again; an ally of another faction never does");
        ToggleOf(ally).IsOn = true; bool once = Answers(ally, SavingThrowType.Will), twice = Answers(ally, SavingThrowType.Will);
        Check(once && !twice && Held(ally, "Will") == 0 && Answers(npc, SavingThrowType.Will), "C06B-2 then he can opt in and it answers exactly once");
        // An earlier opt-out stands through a panic and a second ward.
        UnitEntityData second = Cavalier("calm-two"), shy = Person("shy", 0, 3f, false); Cast(caster, Variant("Fortitude")); ToggleOf(shy).IsOn = true; ToggleOf(shy).IsOn = false;
        shy.Descriptor.State.IsPanicked = true; Cast(second, Variant("Fortitude")); bool refused = !Answers(shy, SavingThrowType.Fortitude); shy.Descriptor.State.IsPanicked = false;
        Check(refused && Held(shy, "Fortitude") == 2 && !ToggleOf(shy).IsOn && !Answers(shy, SavingThrowType.Fortitude), "C06B-2 an opt-out stands through a panic and under two wards");
    }

    // C06B-2, who decides.
    static void Choice()
    {
        Clock(3000);
        UnitEntityData caster = Cavalier("host"), other = Cavalier("second-host"), ally = Person("chooser", 0, 3f, false), npc = Stranger("guard", 3f);
        Cast(caster, Variant("Will"));
        Throw(npc, SavingThrowType.Will, 2, 20); bool alone = rolled == 2 && Held(npc, "Will") == 0;
        Throw(ally, SavingThrowType.Will, 2, 20);
        Check(alone && rolled == 1 && Held(ally, "Will") == 1, "C06B-2 an ally the player does not control reacts by itself; a controlled one waits for his choice");
        ToggleOf(ally).IsOn = true; Clock(3061); Tick(ally, caster);
        bool gone = ToggleOf(ally) == null;
        Cast(caster, Variant("Reflex"));
        Check(gone && ToggleOf(ally).IsOn && !ToggleOf(caster).IsOn, "C06B-2 the cavalier's next ward starts with the choice this recipient made, and only this one");
        Set(ally.Descriptor, "Faction", others); Throw(ally, SavingThrowType.Fortitude, 2); ToggleOf(ally).IsOn = false; Throw(ally, SavingThrowType.Reflex, 2, 20);
        Check(rolled == 1 && Held(ally, "Reflex") == 1, "C06B-2 a controlled character that opted out stays out while control of it is lost");
        Set(ally.Descriptor, "Faction", party);
        Clock(3122); Tick(ally, caster);
        Cast(caster, Variant("Fortitude")); bool off = !ToggleOf(ally).IsOn; ToggleOf(ally).IsOn = true; Clock(3183); Tick(ally, caster, other);
        Cast(other, Variant("Will"));
        Check(off && !ToggleOf(ally).IsOn, "C06B-2 turning it off is remembered too, and another cavalier's ward starts off");
        Clock(3244); Tick(ally, caster, other);
        Forget(caster, caster.Descriptor.Progression.Features.Enumerable.Single(f => ReferenceEquals(f.Blueprint, Granted(2)))); Learn(caster, Granted(2));
        Cast(caster, Variant("Will"));
        Check(!ToggleOf(ally).IsOn, "C06B-2 retraining forgets the choices");
    }

    static ItemEntityWeapon Weapon(string name, WeaponCategory category, AttackType kind, int dice)
    {
        var type = New<BlueprintWeaponType>(name + "Type");
        Set(type, "m_AttackType", kind); Set(type, "m_BaseDamage", new DiceFormula(1, dice == 8 ? DiceType.D8 : DiceType.D6)); Set(type, "m_CriticalRollEdge", 19);
        Set(type, "m_CriticalModifier", DamageCriticalModifierType.X2); Set(type, "m_DamageType", new DamageTypeDescription { Type = DamageType.Physical }); Set(type, "Category", category);
        var visual = Blank<WeaponVisualParameters>(); Set(visual, "m_Projectiles", new BlueprintProjectile[0]);
        var blueprint = New<BlueprintItemWeapon>(name); Set(blueprint, "m_Type", type); Set(blueprint, "m_VisualParameters", visual); Set(blueprint, "m_Size", Size.Medium);
        var weapon = Blank<ItemEntityWeapon>(); Set(weapon, "m_Blueprint", blueprint);
        Set(weapon, "m_CachedEnchantments", new List<Kingmaker.Blueprints.Items.Ecnchantments.ItemEnchantment>());
        return weapon;
    }

    // One genuine RuleAttackWithWeapon. With a charge mount it is delivered through the product's own strike scope and its transpiled call
    // site, as the first strike of a mounted charge.
    static RuleAttackWithWeapon Swing(UnitEntityData attacker, UnitEntityData target, ItemEntityWeapon weapon, UnitEntityData chargeMount, params int[] faces)
    {
        dice.Clear(); foreach (int face in faces) dice.Enqueue(face);
        var rule = new RuleAttackWithWeapon(attacker, target, weapon, 0) { Maximized = true };
        Type effects = K("Integration.CavalierChargeEffects");
        if (chargeMount != null)
        {
            rule.IsCharge = true;
            var command = Blank(K("Integration.MountedPairAttackCommand"));
            Set(command, "Executor", attacker); Set(command, "Target", new TargetWrapper(target)); Set(command, "LastAttackRule", rule);
            var source = (Fact)effects.GetMethod("Source", F).Invoke(null, new object[] { attacker, null });
            object scope = Activator.CreateInstance(effects, F, null, new object[] { command, attacker, chargeMount, target, 1L, source, (Func<bool>)(() => true), (Func<Action, bool>)(push => false) }, null);
            var root = Blank<Buff>(); Set(root, "Owner", attacker.Descriptor); Set(root, "Active", true);
            effects.GetMethod("Capture", F).Invoke(scope, new object[] { root });
            effects.GetField("Delivering", F).SetValue(null, scope);
        }
        try { Rulebook.Trigger(rule); }
        finally { effects.GetField("Delivering", F).SetValue(null, null); }
        if (chargeMount != null && !(bool)effects.GetMethod("IsQualifying", F).Invoke(null, new object[] { rule, attacker })) throw new InvalidOperationException("the charge strike did not qualify");
        return rule;
    }
    static int Damage(RuleAttackWithWeapon rule) { return rule.MeleeDamage == null || rule.MeleeDamage.Calculate == null ? 0 : rule.MeleeDamage.Calculate.CalculatedDamage.Sum(d => d.FinalValue); }

    sealed class ManeuverLog : IGlobalRulebookHandler<RuleCombatManeuver>
    {
        public readonly List<RuleCombatManeuver> Seen = new List<RuleCombatManeuver>();
        public void OnEventAboutToTrigger(RuleCombatManeuver evt) { }
        public void OnEventDidTrigger(RuleCombatManeuver evt) { Seen.Add(evt); }
    }

    // C06B-4, Canine Ferocity on the free trip of the dog's own native Tripping Bite.
    static void Ferocity()
    {
        var trip = New<ManeuverOnAttack>("$ManeuverOnAttack"); trip.Category = WeaponCategory.Bite; trip.Maneuver = CombatManeuver.Trip;
        BlueprintFeature tripping = Holding("TrippingBite", trip);
        ItemEntityWeapon bite = Weapon("WolfBite", WeaponCategory.Bite, AttackType.Melee, 6);
        UnitEntityData rider = Person("handler", 11, 0f, false), dog = Dog("hound"), foe = Person("tripped", 0, 2f, true), horse = Person("pony", 0, 0f, false);
        Learn(dog, tripping); Learn(horse, tripping);
        var log = new ManeuverLog(); EventBus.Subscribe(log);
        Ride(rider, dog);
        Swing(dog, foe, bite, null, 15, 6);
        Check(log.Seen.Count == 1 && log.Seen[0].Type == CombatManeuver.Trip && log.Seen[0].InitiatorCMB == 0 && !log.Seen[0].Success, "C06B-4 without Canine Ferocity the bite's one free trip check is 6 + 0 against CMD 10 and fails");
        Feature learned = Learn(rider, Granted(8)); log.Seen.Clear();
        Swing(dog, foe, bite, null, 15, 6);
        Check(log.Seen.Count == 1 && ReferenceEquals(log.Seen[0].Initiator, dog) && log.Seen[0].InitiatorCMB == 4 && log.Seen[0].Success, "C06B-4 with Canine Ferocity the same die succeeds: 6 + 4 against 10, one check by the dog");
        log.Seen.Clear(); Swing(dog, foe, bite, null, 15, 5); Swing(dog, foe, bite, null, 2);
        Check(log.Seen.Count == 1 && !log.Seen[0].Success, "C06B-4 it is +4 and no more (5 fails), and a missed bite attempts nothing");
        Func<UnitEntityData, CombatManeuver, int> cmb = (unit, kind) => Rulebook.Trigger(new RuleCalculateCMB(unit, foe, kind)).Result;
        Check(cmb(dog, CombatManeuver.Trip) == 4 && cmb(rider, CombatManeuver.Trip) == 0 && cmb(rider, CombatManeuver.BullRush) == 0 && cmb(dog, CombatManeuver.BullRush) == 0 && cmb(dog, CombatManeuver.Overrun) == 0 &&
            Rulebook.Trigger(new RuleCalculateBaseCMB(dog)).Result == 0 && dog.Stats.AdditionalCMB.ModifiedValue == 0 && dog.Descriptor.State.Size == Size.Medium,
            "C06B-4 only the dog's trip: never the rider's own trip or bull rush (Mighty Charge), no other maneuver, no general CMB and no size change");
        var refused = new List<string>();
        Action<string, int> expect = (what, value) => { int got = cmb(dog, CombatManeuver.Trip); if (got != value) refused.Add(what + "=" + got); };
        PairState("Dismounting"); expect("dismounting", 0); PairState("Mounted"); expect("mounted", 4);
        Ride(null, null); expect("on foot", 0); Ride(foe, dog); expect("another rider", 0);
        Ride(rider, horse); expect("replaced", 0);
        foreach (string[] animal in Species)
        {
            horse.Descriptor.Blueprint.AssetGuid = animal[0]; Ride(rider, horse); if (cmb(horse, CombatManeuver.Trip) != 4) refused.Add(animal[1]);
            Set(horse.Descriptor, "Master", (UnitReference)foe); if (cmb(horse, CombatManeuver.Trip) != 0) refused.Add("another's " + animal[1]);
        }
        UnitEntityData bear = Person("no-trip", 0, 0f, false); Ride(rider, bear); log.Seen.Clear(); Swing(bear, foe, bite, null, 15, 6); if (log.Seen.Count != 0) refused.Add("an animal without a trip attempts one");
        Ride(rider, dog); expect("ridden again", 4); Forget(rider, learned); expect("retrained", 0);
        Check(refused.Count == 0, "C06B-4 only the animal he rides now, his own, of each of the eleven kinds, and only while he has the feature; an animal without a trip still attempts none " + string.Join(", ", refused.ToArray()));
        // The real Mighty Charge maneuver of the same rider and target.
        Learn(rider, Granted(8)); Learn(rider, (BlueprintFeature)Get(graph, "MightyCharge")); log.Seen.Clear();
        rider.Descriptor.ActivatableAbilities.Enumerable.Single(a => ReferenceEquals(a.Blueprint, Get(graph, "MightyTrip"))).IsOn = true;
        falls = true; dice.Clear(); dice.Enqueue(6);
        var mighty = (RuleCombatManeuver)K("Integration.CavalierMightyCharge").GetMethod("Attempt", F).Invoke(null, new object[] { rider, dog, foe, bite, K("Integration.CavalierMightyCharge").GetMethod("Preference", F).Invoke(null, new object[] { rider }) }); falls = false;
        Check(mighty != null && ReferenceEquals(mighty.Initiator, rider) && mighty.Type == CombatManeuver.Trip && mighty.InitiatorCMB == 0 && !mighty.Success && cmb(dog, CombatManeuver.Trip) == 4, "C06B-4 Mighty Charge's own free trip, by the rider of that dog, gets nothing: 6 + 0");
        EventBus.Unsubscribe(log);
    }

    static void Grow(UnitEntityData unit, Size size) { Set(unit.Descriptor.State, "m_Size", size); }

    // C06B-4, Giant Slayer on genuine attack and damage rules.
    static void Slayer()
    {
        ItemEntityWeapon blade = Weapon("Blade", WeaponCategory.Longsword, AttackType.Melee, 8), bow = Weapon("Bow", WeaponCategory.Longbow, AttackType.Ranged, 8), bite = Weapon("Teeth", WeaponCategory.Bite, AttackType.Melee, 6);
        foreach (int level in new[] { 15, 16, 19, 20 })
        {
            UnitEntityData rider = Person("slayer-" + level, level, 0f, false), dog = Dog("steed-" + level), giant = Person("giant-" + level, 0, 2f, true), second = Person("ogre-" + level, 0, 2f, true);
            Grow(rider, Size.Small); Grow(giant, Size.Large); Grow(second, Size.Huge);
            Learn(rider, Granted(15)); Learn(rider, (BlueprintFeature)Get(graph, "Challenge"));
            Buff mark = Mark(rider, giant);
            int plain = 8 + level, extra = level / 2;
            bool ok = Damage(Swing(rider, giant, blade, null, 15)) == plain + extra && Damage(Swing(rider, second, blade, null, 15)) == 8 && Damage(Swing(dog, giant, bite, null, 15)) == 6;
            Ride(rider, dog);
            Check(ok && Damage(Swing(rider, giant, blade, null, 15)) == plain + extra && Damage(Swing(rider, giant, blade, null, 20, 20)) == 2 * (plain + extra) && !rider.Stats.AdditionalDamage.Modifiers.Any() && Swing(rider, giant, blade, null, 15).WeaponStats.BonusDamage == extra,
                "C06B-4 level " + level + ": +" + extra + " beside the Challenge against the mark two sizes larger, mounted and on foot, doubled on a critical hit; not against another giant or for the dog");
            if (level != 20) { Ride(null, null); continue; }

            var sizes = new List<string>();
            Action<string, bool> expect = (what, applies) => { int got = Damage(Swing(rider, giant, blade, null, 15)); if (got != (applies ? 38 : 28)) sizes.Add(what + "=" + got); };
            Grow(giant, Size.Medium); expect("gap 1", false); Grow(giant, Size.Small); expect("gap 0", false); Grow(giant, Size.Huge); expect("gap 3", true);
            Grow(giant, Size.Large); Grow(rider, Size.Medium); expect("the rider enlarged", false); Grow(rider, Size.Small); expect("back to size", true);
            Check(sizes.Count == 0 && Swing(rider, giant, bow, null, 15).WeaponStats.DamageDescription[0].Bonus == 0, "C06B-4 the sizes are read now, at least two apart; a ranged attack gets nothing " + string.Join(", ", sizes.ToArray()));

            // An attack on another foe inside this one's weapon statistics.
            Feature nested = Learn(rider, Holding("Reprisal", New<OtherAttack>("$reprisal"))); OtherAttack.Against = second;
            int outer = Damage(Swing(rider, giant, blade, null, 15, 15)), inner = Damage(OtherAttack.Inner);
            Fact giants = rider.Descriptor.Progression.Features.Enumerable.Single(f => ReferenceEquals(f.Blueprint, Granted(15)));
            Forget(rider, giants); OtherAttack.Against = second; Swing(rider, giant, blade, null, 15, 15); int baseline = Damage(OtherAttack.Inner); Learn(rider, Granted(15));
            Check(outer == 38 && inner == baseline, "C06B-4 an attack on another foe inside this one's statistics gets none of it: " + inner + " with Giant Slayer, " + baseline + " without");
            Forget(rider, nested);

            Learn(rider, (BlueprintFeature)Get(graph, "Charge"));
            Feature supreme = Learn(rider, (BlueprintFeature)Get(graph, "SupremeCharge"));
            int hit = Damage(Swing(rider, giant, blade, dog, 15)), critical = Damage(Swing(rider, giant, blade, dog, 20, 20));
            Check(hit == 76 && critical == 114, "C06B-4 Supreme Charge includes it once: (8 + 20 + 10) x 2 = " + hit + ", x 3 on a critical hit = " + critical);
            Forget(rider, supreme); Learn(rider, (BlueprintFeature)Get(graph, "TransfixingCharge"));
            hit = Damage(Swing(rider, giant, blade, dog, 15)); critical = Damage(Swing(rider, giant, blade, dog, 20, 20));
            Check(hit == 114 && critical == 160, "C06B-4 so does Transfixing Charge: 38 x 3 = " + hit + ", 38 x 4 and one more weapon die (8) on a critical hit = " + critical);
            Unmark(mark);
            Check(Damage(Swing(rider, giant, blade, null, 15)) == 8, "C06B-4 it ends with the mark");
            Ride(null, null);
        }
    }

    // C06B-3, save and load of a recipient and of the cavalier, through the native fact serialization the Tactician checks use.
    static void Persistence()
    {
        var harmony = new HarmonyLib.Harmony("kmc.test.cavalier.paw.save");
        Type chassis = typeof(CavalierChassisProbe);
        Func<string, HarmonyLib.HarmonyMethod> seam = name => new HarmonyLib.HarmonyMethod(chassis.GetMethod(name, F));
        const BindingFlags own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;
        var library = new Dictionary<string, BlueprintScriptableObject>((Dictionary<string, BlueprintScriptableObject>)Get(natives, "ById"));
        var names = (Dictionary<object, string>)chassis.GetField("componentNames", F).GetValue(null);
        foreach (BlueprintScriptableObject blueprint in ((IEnumerable)Get(graph, "Registered")).Cast<BlueprintScriptableObject>().Concat(debts))
        {
            if (string.IsNullOrEmpty(blueprint.AssetGuid)) blueprint.AssetGuid = "paw-" + objectNames[blueprint];
            library[blueprint.AssetGuid] = blueprint;
            foreach (GameLogicComponent component in blueprint.ComponentsArray.OfType<GameLogicComponent>()) names[component] = objectNames[component];
        }
        try
        {
            HarmonyLib.Harmony.ReversePatch(typeof(Fact).GetMethod("PreSave", own), seam("NativePreSave"), chassis.GetMethod("PreSaveNames", F));
            HarmonyLib.Harmony.ReversePatch(typeof(Fact).GetMethod("ActivateNewComponents"), seam("NativeActivateNewComponents"), chassis.GetMethod("PreSaveNames", F));
            HarmonyLib.Harmony.ReversePatch(typeof(Fact).Assembly.GetType("Kingmaker.EntitySystem.Persistence.JsonUtility.BlueprintConverter", true).GetMethod("WriteJson"), seam("NativeBlueprintWrite"), chassis.GetMethod("PreSaveNames", F));
            harmony.Patch(typeof(Fact).GetMethod("PostLoad", own), null, null, seam("PostLoadSeams"));
            harmony.Patch(typeof(ResourcesLibrary).GetMethods(BindingFlags.Static | BindingFlags.Public).Single(m => m.Name == "TryGetBlueprint" && !m.IsGenericMethodDefinition), seam("BlueprintStandIn"));
            harmony.Patch(typeof(FactCollection).GetMethod("TurnOn"), null, null, seam("TurnOnSeams")); harmony.Patch(typeof(Fact).GetMethod("TurnOn"), null, null, seam("TurnOnSeams"));
            chassis.GetField("persistLibrary", F).SetValue(null, library);
            Func<UnitEntityData, UnitDescriptor> reload = unit =>
            {
                foreach (Fact fact in unit.Descriptor.Buffs.RawFacts.Concat(unit.Descriptor.Progression.Features.RawFacts)) foreach (GameLogicComponent component in fact.Components) names[component] = objectNames[component];
                var loaded = (UnitDescriptor)Chassis("LoadUnit", Chassis("SaveUnit", unit.Descriptor, false), unit.UniqueId, false);
                // The slice holds buffs and features; the abilities and toggles their facts look for when they load are the unit's own.
                Set(loaded, "Abilities", unit.Descriptor.Abilities); Set(loaded, "ActivatableAbilities", unit.Descriptor.ActivatableAbilities);
                Chassis("PostLoadUnit", loaded);
                foreach (Fact fact in loaded.Buffs.RawFacts.Concat(loaded.Progression.Features.RawFacts)) foreach (GameLogicComponent component in fact.Components) objectNames[component] = names[component];
                return loaded;
            };
            Clock(4000); turnBased = true;
            // The slice holds one unit, so the wards' context names the cavalier by reference, as every saved context does once his own record is written.
            UnitEntityData caster = Cavalier("saver"), ally = Warded(caster, "keeper", "Will");
            Ward(ally, caster, "Reflex");
            Throw(ally, SavingThrowType.Will, 2, 20);
            Clock(4020);
            string before = Debt(ally) + "/" + Held(ally, "Will") + "/" + Held(ally, "Reflex");
            UnitDescriptor loaded1 = reload(ally);
            Buff kept = loaded1.Buffs.Enumerable.SingleOrDefault(b => ReferenceEquals(b.Blueprint, WardBuff("Reflex")));
            Check(before == "Owed/0/1" && kept != null && kept.TimeLeft.TotalSeconds == 40 && kept.Active && kept.Context.MaybeCaster != null && kept.Context.MaybeCaster.UniqueId == "saver" &&
                loaded1.Buffs.Enumerable.Count(b => ReferenceEquals(b.Blueprint, debts[1])) == 1 && loaded1.Buffs.Count == 3, "C06B-3 a recipient saved with one unused ward and a borrowed swift action comes back with both: 40 of 60 seconds left, its source, one debt, and the spent ward stays spent");
            // The restored recipient goes on: its debt is paid once at its next preparation, then the restored ward answers with its cavalier's grant.
            UnitEntityData unit1 = loaded1.Unit; Set(loaded1, "Stats", ally.Descriptor.Stats); Set(loaded1, "State", ally.Descriptor.State); Set(loaded1, "Faction", party); Set(loaded1, "m_Parts", new UnitPartsManager(loaded1)); Set(loaded1, "UISettings", ally.Descriptor.UISettings); Set(unit1, "CombatState", ally.CombatState); Chassis("TurnOnUnit", loaded1);
            NativeClear(ally); bool blocked = !Answers(unit1, SavingThrowType.Reflex); Tell("HandleNewCombatRound", unit1); float once = Swift(unit1);
            NativeClear(ally); Tell("HandleNewCombatRound", unit1);
            Check(blocked && once == 6f && Swift(unit1) == 0f && Answers(unit1, SavingThrowType.Reflex) && Held(unit1, "Reflex") == 0 && Debt(unit1) == "Owed", "C06B-3 the restored debt still blocks and is paid once; then the restored ward answers, bound to its cavalier's grant");
            // A trap's unpaid window, saved two seconds in: both halves keep their end, and the next fight is charged once.
            turnBased = false; UnitEntityData trapped = Warded(caster, "trapped", "Will"); Fight(trapped, false); Answers(trapped, SavingThrowType.Will); Pass(2, trapped);
            UnitDescriptor loaded3 = reload(trapped); UnitEntityData unit3 = loaded3.Unit; Set(loaded3, "Stats", trapped.Descriptor.Stats); Set(loaded3, "State", trapped.Descriptor.State); Set(unit3, "CombatState", trapped.CombatState);
            string both = string.Join(",", loaded3.Buffs.Enumerable.Select(b => objectNames[b.Blueprint] + " " + b.TimeLeft.TotalSeconds).OrderBy(x => x).ToArray());
            int start = (int)Get(defense, "SwiftChargeCount"); Enter(unit3); Enter(unit3);
            Check(both == "MountedCombatOwedBuff 4,MountedCombatWindowBuff 4" && (int)Get(defense, "SwiftChargeCount") == start + 1 && Debt(unit3) == "Window", "C06B-3 an unpaid window is saved as a debt beside it with the same end (" + both + "), and is paid once after the load");
            turnBased = true; Clock(4020);
            // The second ward's end returns the choice to the cavalier; that memory is saved with his feature.
            Clock(4061); Tick(ally);
            // The native grants beside it are left out: their own facts live in collections outside the slice.
            foreach (Fact fact in caster.Descriptor.Progression.Features.RawFacts) fact.Components.RemoveAll(c => !ReferenceEquals(c.GetType().Assembly, kmc));
            UnitDescriptor loaded2 = reload(caster);
            GameLogicComponent memory = loaded2.Progression.Features.RawFacts.SelectMany(f => f.Components).Single(c => c.GetType().Name == "CavalierDangerWardSource");
            MethodInfo optedIn = memory.GetType().GetMethod("OptedIn", F);
            Check(!string.IsNullOrEmpty((string)Get(memory, "Grant")) && (string)Get(memory, "Grant") == (string)Get(SourceOf(caster), "Grant") && (bool)optedIn.Invoke(memory, new object[] { ally }) && !(bool)optedIn.Invoke(memory, new object[] { caster }), "C06B-2 the grant and the choice each recipient made are saved with the cavalier's feature");
        }
        finally { harmony.UnpatchAll("kmc.test.cavalier.paw.save"); chassis.GetField("persistLibrary", F).SetValue(null, null); }
    }
}
