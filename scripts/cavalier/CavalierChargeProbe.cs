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
using Kingmaker.Blueprints.Items.Ecnchantments;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.Localization;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;

// Cavalier Sprint 04 charge effects on the compiled product. Real here: the paired attack command's OnAction over the native
// UnitAttack.OnAction, the product's strike scope and its transpiled call site, the level 11 feature and toggles read from the
// rider's own native collections, the reach and life rules, and the native rule objects, rulebook and event bus. Stubbed by name
// below: what needs a loaded world or random numbers. Offline evidence only.
public static partial class CavalierChargeProbe
{
    const BindingFlags F = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    const int WeaponReachFeet = 5;
    // What the native weapon type makes of its nominal reach.
    static float Reach { get { return Weapon(20, WeaponReachFeet).Blueprint.AttackRange.Meters; } }
    static int passed, cavalierLevel;
    static readonly List<string> failures = new List<string>();
    static Assembly kmc;
    static Type effects, hooks, mighty;
    static void Check(bool ok, string text) { if (ok) { passed++; Console.WriteLine("    PASS " + text); } else { failures.Add(text); Console.WriteLine("    FAIL " + text); } }
    static Type K(string name) { return kmc.GetType("KingmakerMountedCombat." + name, true); }
    static object Blank(Type t) { return FormatterServices.GetUninitializedObject(t); }
    static T Blank<T>() { return (T)Blank(typeof(T)); }
    static T Asset<T>() where T : UnityEngine.Object
    {
        var value = Blank<T>(); typeof(UnityEngine.Object).GetField("m_CachedPtr", F).SetValue(value, new IntPtr(1)); return value;
    }
    static void Set(object obj, string name, object value)
    {
        for (Type type = obj.GetType(); type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, F) ?? type.GetField("<" + name + ">k__BackingField", F);
            if (field != null) { field.SetValue(obj, value); return; }
        }
        throw new MissingFieldException(obj.GetType().FullName, name);
    }
    static object Read(object obj, string name)
    {
        for (Type type = obj.GetType(); type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, F) ?? type.GetField("<" + name + ">k__BackingField", F);
            if (field != null) return field.GetValue(obj);
        }
        throw new MissingFieldException(obj.GetType().FullName, name);
    }

    // ---- stubs: what an unloaded world cannot answer ----
    static Fact chargeFeature;
    static object graph;
    static BlueprintFeature mightyBlueprint;
    static BlueprintActivatableAbility tripToggle, pushToggle;
    static string preference = "Off";
    static bool hasMighty = true, sight = true;
    // Reach the wielder's equipment adds to his weapons, as the native ReachRange counts it.
    static int addedReach;
    static readonly HashSet<object> unconscious = new HashSet<object>(), cannotFall = new HashSet<object>(), friends = new HashSet<object>(), gone = new HashSet<object>(), unhandled = new HashSet<object>();
    static readonly Dictionary<object, int> values = new Dictionary<object, int>();
    static readonly Dictionary<object, float> bodies = new Dictionary<object, float>();
    static readonly List<RuleCombatManeuver> maneuvers = new List<RuleCombatManeuver>();
    static Action<RuleCombatManeuver> during;
    static readonly List<string> reported = new List<string>();
    static int expectedReports;
    // Level 20: the capstone under test, its two native conditions, and the dice of the save and the duration.
    static string capstoneKey; static bool hasCapstone;
    static BlueprintFeature capstoneBlueprint; static BlueprintBuff stunned, staggered;
    static int saveRoll, durationRoll;
    static readonly List<RuleSavingThrow> saves = new List<RuleSavingThrow>();
    static readonly List<RuleRollDice> durations = new List<RuleRollDice>();
    static readonly List<string> log = new List<string>();
    static readonly HashSet<string> resists = new HashSet<string>();
    static readonly Dictionary<object, HashSet<UnitCondition>> conditions = new Dictionary<object, HashSet<UnitCondition>>();
    sealed class Applied { public UnitDescriptor Owner; public BlueprintBuff Buff; public MechanicsContext Context; public TimeSpan? Duration; }
    static readonly List<Applied> applied = new List<Applied>();
    public static bool NotPlayer(ref bool __result) { __result = false; return false; }
    public static Kingmaker.UI.SettingsUI.CriticalHitPower NormalCrits(GameDifficulty difficulty) { return Kingmaker.UI.SettingsUI.CriticalHitPower.Normal; }
    public static IEnumerable<Harmony12.CodeInstruction> NormalCritsCall(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        int replaced = 0;
        foreach (var instruction in instructions)
        {
            var called = instruction.operand as MethodInfo;
            if (called != null && called.Name == "get_CritsOnParty") { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierChargeProbe).GetMethod("NormalCrits", F); replaced++; }
            yield return instruction;
        }
        if (replaced != 1) throw new InvalidOperationException("The native damage count no longer asks for CritsOnParty once.");
    }
    public static bool Named(UnitEntityData __instance, ref string __result) { __result = __instance.UniqueId; return false; }
    public static bool Save(RuleSavingThrow __instance) { saves.Add(__instance); Set(__instance, "D20", (RulebookEvent.RollEntry)saveRoll); Set(__instance, "StatValue", 15); return false; }
    public static bool Duration(RuleRollDice __instance) { durations.Add(__instance); Set(__instance, "m_Result", durationRoll); return false; }
    // The native buff collection: records the request; a target that is not immune gains the condition of that buff.
    public static bool Buffed(UnitDescriptor _this, BlueprintBuff blueprint, MechanicsContext parentContext, TimeSpan? duration, ref Buff __result)
    {
        applied.Add(new Applied { Owner = _this, Buff = blueprint, Context = parentContext, Duration = duration });
        __result = resists.Contains("buff") ? null : Blank<Buff>();
        if (__result != null && !resists.Contains("condition")) { HashSet<UnitCondition> held; if (!conditions.TryGetValue(_this.State, out held)) conditions[_this.State] = held = new HashSet<UnitCondition>(); held.Add(blueprint == stunned ? UnitCondition.Stunned : UnitCondition.Staggered); }
        return false;
    }
    // Two other mods' Harmony patches of the native calculation, one registered before the product's and one after, and one that insists on
    // running last. In the case that names it, each writes its own x7 or x2, or doubles what it finds.
    static string competing; static int competitorWrites;
    static void Compete(string place, RuleCalculateDamage rule) { if (competing == place) rule.DamageBundle.WeaponDamage.CriticalModifier = competitorWrites > 0 ? competitorWrites : (rule.DamageBundle.WeaponDamage.CriticalModifier ?? 1) * 2; }
    public static void Prefix_before(RuleCalculateDamage __instance) { Compete("prefix before", __instance); }
    public static void Postfix_before(RuleCalculateDamage __instance) { Compete("postfix before", __instance); }
    public static void Prefix_after(RuleCalculateDamage __instance) { Compete("prefix after", __instance); }
    public static void Postfix_after(RuleCalculateDamage __instance) { Compete("postfix after", __instance); }
    public static void Prefix_last(RuleCalculateDamage __instance) { Compete("prefix last", __instance); }
    public static void Postfix_last(RuleCalculateDamage __instance) { }
    static int forwarded;
    public static void Forward(List<DamageValue> values, int index, IEnumerable<DamageValue> computed) { forwarded++; values.InsertRange(index, computed); }
    public static IEnumerable<Harmony12.CodeInstruction> Forwarding(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            if (Equals(instruction.operand, typeof(List<DamageValue>).GetMethod("InsertRange"))) { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierChargeProbe).GetMethod("Forward", F); }
            yield return instruction;
        }
    }
    // Two other mods' transpilers of the same method, one before the product's and one after, both writing at its entry.
    public static void Entry_before(RuleCalculateDamage rule) { Compete("transpiler before", rule); }
    public static void Entry_after(RuleCalculateDamage rule) { Compete("transpiler after", rule); }
    static IEnumerable<Harmony12.CodeInstruction> AtEntry(IEnumerable<Harmony12.CodeInstruction> instructions, string name)
    {
        return new[] { new Harmony12.CodeInstruction(System.Reflection.Emit.OpCodes.Ldarg_0), new Harmony12.CodeInstruction(System.Reflection.Emit.OpCodes.Call, typeof(CavalierChargeProbe).GetMethod(name, F)) }.Concat(instructions);
    }
    public static IEnumerable<Harmony12.CodeInstruction> Transpiler_before(IEnumerable<Harmony12.CodeInstruction> instructions) { return AtEntry(instructions, "Entry_before"); }
    public static IEnumerable<Harmony12.CodeInstruction> Transpiler_after(IEnumerable<Harmony12.CodeInstruction> instructions) { return AtEntry(instructions, "Entry_after"); }
    // Inside the native computation, at the strike's second chunk: the weapon damage has its value, the rest does not.
    public static void Counting(RuleCalculateDamage __instance, BaseDamage damage)
    {
        if (!damage.Precision) return; Compete("the computation", __instance);
        if (competing == "fault") throw new InvalidOperationException("deliberate fault while the damage is computed");
    }
    // What a did-trigger handler of the same rule sees.
    sealed class Afterwards : IGlobalRulebookHandler<RuleCalculateDamage>
    {
        public int? Modifier; public int Events;
        public void OnEventAboutToTrigger(RuleCalculateDamage evt) { }
        public void OnEventDidTrigger(RuleCalculateDamage evt) { Events++; Modifier = evt.DamageBundle.WeaponDamage.CriticalModifier; }
    }
    public static bool Skip() { return false; }
    public static bool NativeFault(Exception ex) { reported.Add("native: " + ex); return false; }
    public static bool ChargeFact(ref Fact __result) { __result = chargeFeature; return false; }
    public static bool ClassLevel(ref int __result) { __result = cavalierLevel; return false; }
    public static bool Conscious(UnitState __instance, ref bool __result) { __result = !unconscious.Contains(__instance); return false; }
    public static bool Condition(UnitState __instance, UnitCondition condition, ref bool __result) { HashSet<UnitCondition> held; __result = condition == UnitCondition.ImmuneToCombatManeuvers && unhandled.Contains(__instance) || conditions.TryGetValue(__instance, out held) && held.Contains(condition); return false; }
    public static bool Modified(ModifiableValue __instance, ref int __result) { int value; __result = values.TryGetValue(__instance, out value) ? value : 0; return false; }
    public static bool Corpulence(Kingmaker.View.UnitEntityView __instance, ref float __result) { __result = bodies[__instance]; return false; }
    public static bool Sight(ref bool __result) { __result = sight; return false; }
    public static bool InGame(EntityDataBase __instance, ref bool __result) { __result = !gone.Contains(__instance); return false; }
    public static bool Enemy(UnitEntityData unit, ref bool __result) { __result = !friends.Contains(unit); return false; }
    public static bool Knock(UnitEntityData _this, ref bool __result) { __result = !cannotFall.Contains(_this); return false; }
    public static bool Melee(ref bool __result) { __result = true; return false; }
    // The native maneuver's own dice and effects; the product's rule object, initiator, target, type and reason reach it unchanged.
    public static bool Maneuver(RuleCombatManeuver __instance) { maneuvers.Add(__instance); if (during != null) during(__instance); return false; }

    static List<Fact> Facts(UnitEntityData unit) { return ((FactCollection)unit.Descriptor.Progression.Features).RawFacts; }
    static FactCollection Collection(Type type) { var made = (FactCollection)Blank(type); Set(made, "m_Facts", new List<Fact>()); return made; }
    static UnitEntityData Unit(string id, float body, float x)
    {
        var actor = Blank<UnitEntityData>(); var descriptor = Blank<UnitDescriptor>(); var state = Blank<UnitState>();
        Set(actor, "Descriptor", descriptor); Set(actor, "UniqueId", id); Set(descriptor, "State", state); Set(descriptor, "Unit", actor);
        var view = Asset<Kingmaker.View.UnitEntityView>(); bodies[view] = body; Set(actor, "View", view); Set(actor, "m_Position", new UnityEngine.Vector3(x, 0f, 0f));
        Set(state, "IsRegenerate", new CountableFlag()); object features = Blank(typeof(UnitState).GetField("Features", F).FieldType);
        Set(features, "Ferocity", new CountableFlag()); Set(features, "HalfOrcFerocity", new CountableFlag()); Set(state, "Features", features);
        object progression = Blank(typeof(UnitDescriptor).GetField("Progression", F).FieldType); Set(progression, "CharacterLevel", 20); Set(descriptor, "Progression", progression);
        Set(progression, "Features", Collection(typeof(FeatureCollection))); Set(descriptor, "Buffs", Collection(typeof(BuffCollection))); Set(descriptor, "Logic", Collection(typeof(UnitDescriptor).GetField("Logic", F).FieldType));
        var parts = Blank<UnitPartsManager>(); Set(parts, "m_Parts", new Dictionary<Type, UnitPart>()); Set(descriptor, "m_Parts", parts);
        var stats = Blank<CharacterStats>(); Set(stats, "HitPoints", Blank<ModifiableValueHitPoints>()); Set(stats, "DamageNonLethal", Blank<ModifiableValue>()); Set(stats, "BaseAttackBonus", Blank<ModifiableValue>()); Set(stats, "Reach", Blank<ModifiableValue>());
        Set(stats, "Constitution", Blank<ModifiableValueAttributeStat>()); Set(descriptor, "Stats", stats);
        values[stats.HitPoints] = 20; values[stats.Constitution] = 14; values[stats.BaseAttackBonus] = 20; values[stats.Reach] = 5;
        return actor;
    }
    static void Harm(UnitEntityData unit, int damage) { Set(unit.Descriptor, "m_Damage", damage); }
    static Fact Immunity(CombatManeuver kind, bool active)
    {
        var fact = Blank<Feature>(); var immunity = Blank<ManeuverImmunity>(); immunity.Type = kind;
        Set(fact, "m_Components", new List<GameLogicComponent> { immunity }); Set(fact, "Active", active); return fact;
    }
    static ItemEntityWeapon Weapon(int edge, int reach)
    {
        var type = Blank<BlueprintWeaponType>(); Set(type, "m_CriticalRollEdge", edge); Set(type, "m_AttackRange", reach.Feet());
        Set(type, "m_CriticalModifier", Kingmaker.Enums.Damage.DamageCriticalModifierType.X2); Set(type, "Category", Kingmaker.Enums.WeaponCategory.Longsword);
        var blueprint = Blank<BlueprintItemWeapon>(); Set(blueprint, "m_Type", type);
        var weapon = Blank<ItemEntityWeapon>(); Set(weapon, "m_Blueprint", blueprint);
        return weapon;
    }

    sealed class Blow { public RuleAttackWithWeapon Attack; public RuleAttackRoll Roll; public RuleCalculateAttackBonus Bonus; public RuleCalculateWeaponStats Stats; }

    // One admitted mounted charge: the real paired command with its strike scope, two native attacks planned (a Pounce).
    sealed class Strike
    {
        public UnitEntityData Rider, Mount, Target;
        public object Scope; public UnitAttack Command; public bool Live = true; public Action WhileLive;
        // The mount strikes beside the rider: the push is kept until its blow has landed.
        public bool MountStrikes; public Action Push;
        public readonly List<Blow> Blows = new List<Blow>();
        public Blow First { get { return Blows[0]; } }
        // Mount 0.9, rider and target 0.5 and a 5-foot weapon, with the target 1.3 m beyond the weapon's reach of the mount's centre: inside the mounted
        // admission (1.4 m of bodies), outside the rider's own footprint (1.0 m).
        public Strike()
        {
            Rider = Unit("rider", 0.5f, 0f); Mount = Unit("mount", 0.9f, 0f); Target = Unit("target", 0.5f, Reach + addedReach.Feet().Meters + 1.3f);
            // Also the value itself: its small native getter may already be compiled into a caller that the stub no longer reaches.
            values[Rider.Stats.Reach] = 5 + addedReach; Set(Rider.Stats.Reach, "ModifiedValue", 5 + addedReach);
            Type pair = K("Integration.MountedPairAttackCommand");
            Command = (UnitAttack)Blank(pair);
            var wrapper = Blank<TargetWrapper>(); Set(wrapper, "Unit", Target);
            Set(Command, "Target", wrapper); Set(Command, "Executor", Rider); Set(Command, "attackTarget", Target); Set(Command, "mount", Mount);
            Set(Command, "deliveredStrikeTargets", new List<UnitEntityData>()); Set(Command, "horseBiteHoof", Activator.CreateInstance(pair.GetField("horseBiteHoof", F).FieldType, true));
            FieldInfo attacks = typeof(UnitAttack).GetField("m_AllAttacks", F); var planned = (IList)Activator.CreateInstance(attacks.FieldType);
            for (int i = 0; i < 2; i++) planned.Add(Blank(attacks.FieldType.GetGenericArguments()[0]));
            attacks.SetValue(Command, planned);
            chargeFeature = chargeFeature ?? Blank<Feature>();
            Scope = Activator.CreateInstance(effects, F, null, new object[] { Command, Rider, Mount, Target, 7L, chargeFeature, (Func<bool>)(() => { if (WhileLive != null) WhileLive(); return Live; }),
                (Func<Action, bool>)(push => { if (!MountStrikes) return false; Push = push; return true; }) }, null);
            var root = Blank<Buff>(); Set(root, "Owner", Rider.Descriptor); Set(root, "Active", true);
            effects.GetMethod("Capture", F).Invoke(Scope, new object[] { root });
            Set(Command, "Strike", Scope);
            if (hasMighty) { var fact = Blank<Feature>(); Set(fact, "Blueprint", mightyBlueprint); Set(fact, "Active", true); Set(fact, "Owner", Rider.Descriptor); Facts(Rider).Add(fact); }
            if (hasCapstone) { var fact = Blank<Feature>(); Set(fact, "Blueprint", capstoneBlueprint); Set(fact, "Active", true); Set(fact, "Owner", Rider.Descriptor); Facts(Rider).Add(fact); }
            var toggles = Collection(typeof(ActivatableAbilityCollection)); Set(Rider.Descriptor, "ActivatableAbilities", toggles);
            foreach (var toggle in new[] { tripToggle, pushToggle })
            {
                bool on = preference == "Both" || preference == (toggle == tripToggle ? "Trip" : "BullRush");
                var ability = Blank<ActivatableAbility>(); Set(ability, "Blueprint", toggle); Set(ability, "Owner", Rider.Descriptor); Set(ability, "m_IsOn", on); Set(ability, "IsRunning", on); toggles.RawFacts.Add(ability);
            }
        }
        // The player's click on a toggle: On of that one alone, or with null of none.
        public void Choose(BlueprintActivatableAbility chosen) { foreach (var ability in Rider.Descriptor.ActivatableAbilities.Enumerable) { bool on = ReferenceEquals(ability.Blueprint, chosen); Set(ability, "m_IsOn", on); Set(ability, "IsRunning", on); } }
        // The native action of the command, which delivers one attack rule through the product's call site. Anything the hit does to anyone
        // happens inside it, before any native life tick.
        public void Act(AttackResult result, int edge, bool isCharge, bool opportunity, bool keen, Action<Strike> outcome, ItemEntityWeapon held = null)
        {
            var weapon = held ?? Weapon(edge, WeaponReachFeet);
            var blow = new Blow { Stats = Blank<RuleCalculateWeaponStats>(), Attack = Blank<RuleAttackWithWeapon>(), Roll = Blank<RuleAttackRoll>(), Bonus = Blank<RuleCalculateAttackBonus>() };
            Set(weapon, "Wielder", Rider.Descriptor); Set(blow.Stats, "Weapon", weapon); blow.Stats.DoubleCriticalEdge = keen;
            Set(blow.Attack, "Weapon", weapon); Set(blow.Attack, "WeaponStats", blow.Stats); Set(blow.Attack, "IsCharge", isCharge); Set(blow.Attack, "IsAttackOfOpportunity", opportunity);
            Set(blow.Roll, "WeaponStats", blow.Stats); Set(blow.Roll, "RuleAttackWithWeapon", blow.Attack); Set(blow.Attack, "AttackRoll", blow.Roll);
            var inner = Blank<RuleCalculateAttackBonusWithoutTarget>(); Set(inner, "Weapon", weapon); Set(inner, "BonusSources", new List<BonusSource>()); Set(blow.Bonus, "m_InnerRule", inner);
            foreach (object rule in new object[] { blow.Attack, blow.Roll, blow.Bonus }) { Set(rule, "Initiator", Rider); Set(rule, "Target", Target); }
            Blows.Add(blow);
            Command.OverrideAction = () =>
            {
                Set(Command, "LastAttackRule", blow.Attack);
                hooks.GetMethod("CavalierRoll", F).Invoke(null, new object[] { blow.Bonus, blow.Roll });
                blow.Roll.SetFake(result);
                if (outcome != null) outcome(this);
            };
            Command.GetType().GetMethod("OnAction", F).Invoke(Command, null);
        }
        public bool Qualifies(Blow blow, UnitEntityData who) { return (bool)effects.GetMethod("IsQualifying", F).Invoke(null, new object[] { blow.Attack, who }); }
    }

    static void Reset(string choice)
    {
        foreach (var set in new[] { unconscious, cannotFall, friends, gone, unhandled }) set.Clear();
        maneuvers.Clear(); during = null; preference = choice; hasMighty = true; sight = true; cavalierLevel = 11; addedReach = 0; hasCapstone = false;
        saves.Clear(); durations.Clear(); applied.Clear(); log.Clear(); resists.Clear(); conditions.Clear(); saveRoll = 1; durationRoll = 1;
    }
    // The charge strike and then a second swing of the same command, both hitting; returns every maneuver either of them caused.
    static List<RuleCombatManeuver> Run(string choice, AttackResult result, Action<Strike> outcome, Action before = null)
    {
        Reset(choice); if (before != null) before();
        var strike = new Strike();
        strike.Act(result, 19, true, false, false, outcome);
        strike.Act(AttackResult.Hit, 19, true, false, false, null);
        return maneuvers.ToList();
    }

    static int WithWorld(Assembly product, string title, Action<Game> body)
    {
        kmc = product; passed = 0; failures.Clear();
        effects = K("Integration.CavalierChargeEffects"); hooks = K("Integration.MountedPatchController+PatchMethods"); mighty = K("Integration.CavalierMightyCharge");
        var harmony = Harmony12.HarmonyInstance.Create("kmc.test.cavalier.charge");
        // Game's static construction reaches the engine: its own constructor body is skipped, then the prepared instance is installed.
        Type gameType = typeof(Rulebook).Assembly.GetType("Kingmaker.Game", true);
        harmony.Patch(gameType.GetConstructor(F & ~BindingFlags.Static, null, Type.EmptyTypes, null), new Harmony12.HarmonyMethod(typeof(CavalierChargeProbe).GetMethod("Skip", F)), null, null);
        var game = Blank<Game>(); Set(game, "Rulebook", new Rulebook()); Set(game, "TimeController", Blank<Kingmaker.Controllers.TimeController>());
        var state = Blank(typeof(Game).GetField("State", F).FieldType); var player = Blank<Player>(); Set(player, "Difficulty", Blank<GameDifficulty>()); Set(state, "PlayerState", player); Set(game, "State", state);
        object held = typeof(Game).GetField("s_Instance", F).GetValue(null);
        Action<MethodBase, string> stub = (method, name) => { if (method == null) throw new MissingMethodException(name); harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierChargeProbe).GetMethod(name, F)), null, null); };
        try
        {
            typeof(Game).GetField("s_Instance", F).SetValue(null, game);
            stub(effects.GetMethod("Source", F), "ChargeFact"); stub(typeof(UnitProgressionData).GetMethod("GetClassLevel", F, null, new[] { typeof(BlueprintCharacterClass) }, null), "ClassLevel");
            stub(typeof(UnitState).GetMethod("get_IsConscious", F), "Conscious"); stub(typeof(UnitState).GetMethod("HasCondition", F), "Condition");
            stub(typeof(ModifiableValue).GetMethod("get_ModifiedValue", F), "Modified"); stub(typeof(Kingmaker.View.UnitEntityView).GetMethod("get_Corpulence", F), "Corpulence");
            stub(typeof(UnitEntityData).GetMethod("HasLOS", F, null, new[] { typeof(UnitEntityData) }, null), "Sight");
            stub(typeof(EntityDataBase).GetMethod("get_IsInGame", F), "InGame"); stub(typeof(UnitEntityData).GetMethod("IsEnemy", F), "Enemy");
            stub(typeof(UnitHelper).GetMethod("CanBeKnockedOff", F), "Knock");
            // The product's own patch on the genuine native calculation, registered through production's own route, between two other mods'
            // patches of the same method.
            Func<string, Harmony12.HarmonyMethod> production = name => (Harmony12.HarmonyMethod)K("Integration.MountedPatchController").GetMethod("Registration", F).Invoke(null, new object[] { hooks.GetMethod(name, F) });
            Action<string, int> competitor = (id, priority) => Harmony12.HarmonyInstance.Create("kmc.test.other." + id).Patch(typeof(RuleCalculateDamage).GetMethod("OnTrigger", F),
                new Harmony12.HarmonyMethod(typeof(CavalierChargeProbe).GetMethod("Prefix_" + id, F)) { prioritiy = priority }, new Harmony12.HarmonyMethod(typeof(CavalierChargeProbe).GetMethod("Postfix_" + id, F)), id == "last" ? null : new Harmony12.HarmonyMethod(typeof(CavalierChargeProbe).GetMethod("Transpiler_" + id, F)));
            competitor("before", -1);
            harmony.Patch(typeof(RuleCalculateDamage).GetMethod("OnTrigger", F), null, null, production("CavalierCalculationTranspiler"));
            competitor("after", -1); competitor("last", Harmony12.Priority.Last);
            stub(typeof(RuleCalculateDamage).GetMethod("CountDamageValue", F), "Counting");
            stub(typeof(UnitEntityData).GetMethod("get_IsPlayerFaction", F), "NotPlayer");
            // The difficulty's small getter may be compiled into its caller, where a patch of the getter is never reached: replace the call.
            harmony.Patch(typeof(RuleCalculateDamage).GetMethod("CountDamageValue", F), null, null, new Harmony12.HarmonyMethod(typeof(CavalierChargeProbe).GetMethod("NormalCritsCall", F)));
            stub(typeof(UnitEntityData).GetMethod("get_CharacterName", F), "Named");
            stub(typeof(RuleSavingThrow).GetMethod("OnTrigger", F), "Save"); stub(typeof(RuleRollDice).GetMethod("OnTrigger", F), "Duration");
            stub(typeof(UnitHelper).GetMethods(F).Single(m => m.Name == "AddBuff" && m.GetParameters()[2].ParameterType == typeof(MechanicsContext)), "Buffed");
            stub(typeof(BlueprintItemWeapon).GetMethod("get_IsMelee", F), "Melee"); stub(typeof(RuleCombatManeuver).GetMethod("OnTrigger", F), "Maneuver");
            foreach (MethodInfo log in typeof(UberDebug).GetMethods(F).Where(m => m.Name == "LogException" && m.GetParameters()[0].ParameterType == typeof(Exception) && m.GetParameters()[0].Name == "ex")) stub(log, "NativeFault");
            reported.Clear(); expectedReports = 0;
            Type service = K("Integration.CavalierChallengeService");
            service.GetField("report", F).SetValue(null, (Action<string>)(text => reported.Add(text)));
            graph = Blank(K("Integration.CavalierClassGraph")); mightyBlueprint = Asset<BlueprintFeature>(); tripToggle = Asset<BlueprintActivatableAbility>(); pushToggle = Asset<BlueprintActivatableAbility>();
            Set(graph, "MightyCharge", mightyBlueprint); Set(graph, "MightyTrip", tripToggle); Set(graph, "MightyBullRush", pushToggle);
            capstoneBlueprint = Asset<BlueprintFeature>(); stunned = Asset<BlueprintBuff>(); staggered = Asset<BlueprintBuff>();
            Set(graph, "Stunned", stunned); Set(graph, "Staggered", staggered);
            K("Integration.CavalierCombatLog").GetField("Write", F).SetValue(null, (Action<string>)(line => log.Add(line)));
            K("Integration.CavalierCombatLog").GetField("Read", F).SetValue(null, (Func<LocalizedString, string>)(text => (string)Read(text, "m_Key")));
            service.GetField("readGraph", F).SetValue(null, typeof(CavalierChargeProbe).GetMethod("ReadGraph", F).MakeGenericMethod(graph.GetType()).Invoke(null, null));
            service.GetProperty("Enabled", F).SetValue(null, true, null);
            try { body(game); } catch (Exception) { foreach (string line in reported) Console.WriteLine("    REPORTED " + line); throw; }
            if (reported.Count != expectedReports) foreach (string line in reported) Console.WriteLine("    REPORTED " + line);
            Check(reported.Count == expectedReports, title + ": no contained fault beyond the deliberate one");
        }
        finally { foreach (string id in new[] { "before", "after", "last" }) harmony.UnpatchAll("kmc.test.other." + id); harmony.UnpatchAll("kmc.test.cavalier.charge"); typeof(Game).GetField("s_Instance", F).SetValue(null, held); }
        Console.WriteLine("  " + title + " probe: PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }
    static Func<T> ReadGraph<T>() { return () => (T)graph; }

    public static int RunMighty(Assembly product)
    {
        return WithWorld(product, "Mighty Charge", game =>
        {
            // C04A-1: the native interval of the qualifying roll, and of nothing else.
            foreach (var without in new[] { new { name = "without the feature", level = 11, feature = false }, new { name = "at Cavalier 10", level = 10, feature = true } })
            {
                Reset("Trip"); hasMighty = without.feature; cavalierLevel = without.level;
                var plain = new Strike(); plain.Act(AttackResult.Hit, 19, true, false, false, null);
                Check(plain.Qualifies(plain.First, plain.Rider) && plain.First.Stats.CriticalEdge == 19 && maneuvers.Count == 0, "C04A-1 " + without.name + " the charge strike keeps 19-20 and attempts no maneuver");
            }
            foreach (int edge in new[] { 18, 19, 20 })
            {
                Reset("Off"); var one = new Strike(); one.Act(AttackResult.Hit, edge, true, false, false, null); one.Act(AttackResult.Hit, edge, true, false, false, null);
                int expected = 21 - 2 * (21 - edge);
                Check(one.First.Stats.CriticalEdge == expected && one.First.Attack.Weapon.Blueprint.CriticalRollEdge == edge, "C04A-1 a " + edge + "-20 weapon threatens on " + expected + "-20 for the charge strike, its blueprint unchanged");
                Check(one.Blows[1].Stats.CriticalEdge == edge && !one.Qualifies(one.Blows[1], one.Rider), "C04A-1 the second swing of the same command threatens on " + edge + "-20");
            }
            Reset("Off"); var keen = new Strike(); keen.Act(AttackResult.Hit, 19, true, false, true, null);
            Check(keen.First.Stats.CriticalEdge == 17, "C04A-1 with Keen or Improved Critical already doubling it, still 17-20");
            foreach (var shape in new[] { new { name = "an ordinary attack", charge = false, aoo = false }, new { name = "an attack of opportunity", charge = true, aoo = true } })
            {
                Reset("Trip"); var other = new Strike(); other.Act(AttackResult.Hit, 19, shape.charge, shape.aoo, false, null);
                Check(!other.Qualifies(other.First, other.Rider) && other.First.Stats.CriticalEdge == 19 && maneuvers.Count == 0, "C04A-1 " + shape.name + " keeps its own interval and attempts nothing");
            }
            Check(!keen.Qualifies(keen.First, keen.Mount), "C04A-1 the mount is never the striker");

            // C04A-2: at most one native maneuver per charge, after a hit, on a target still there.
            foreach (string none in new[] { "Off", "Both" }) Check(Run(none, AttackResult.Hit, null).Count == 0, "C04A-2 with the toggles " + none.ToLowerInvariant() + " nothing is attempted on a hit");
            foreach (string kind in new[] { "Trip", "BullRush" })
            {
                foreach (AttackResult hit in new[] { AttackResult.Hit, AttackResult.CriticalHit })
                {
                    Strike seen = null; var made = Run(kind, hit, s => seen = s);
                    Check(made.Count == 1 && made[0].Type.ToString() == kind && ReferenceEquals(made[0].Initiator, seen.Rider) && ReferenceEquals(made[0].Target, seen.Target) && ReferenceEquals(made[0].Reason.Fact, Facts(seen.Rider)[0]) &&
                        made[0].ReplaceBaseStat == null && made[0].AdditionalBonus == 0 && !made[0].IsGreater, "C04A-2 " + kind + " on a " + hit + " in the outer mounted reach: one native " + kind + " by the rider against the struck target, sourced to Mighty Charge, and none from the second swing");
                }
                foreach (AttackResult miss in new[] { AttackResult.Miss, AttackResult.Parried, AttackResult.MirrorImage, AttackResult.Concealment })
                    Check(Run(kind, miss, null).Count == 0, "C04A-2 " + kind + " attempts nothing on a " + miss + ", nor from the second swing that hits");
                Action<string, int, Action<Strike>> expect = (what, count, outcome) => Check(Run(kind, AttackResult.Hit, outcome).Count == count, "C04A-2 " + kind + " " + (count == 0 ? "never " : "still ") + what);
                expect("follows a killing hit (damage past hit points, before the native life tick)", 0, s => Harm(s.Target, 21));
                expect("reaches a target that stays conscious below 0 by Ferocity", 1, s => { Harm(s.Target, 21); s.Target.Descriptor.State.Features.Ferocity.Retain(); });
                expect("follows a hit past Constitution, Ferocity or not", 0, s => { Harm(s.Target, 34); s.Target.Descriptor.State.Features.Ferocity.Retain(); });
                expect("on a target whose nonlethal damage drops it", 0, s => { Harm(s.Target, 15); values[s.Target.Stats.DamageNonLethal] = 5; });
                expect("on a target marked for death", 0, s => s.Target.Descriptor.State.MarkedForDeath = true);
                expect("on an unconscious target", 0, s => unconscious.Add(s.Target.Descriptor.State));
                expect("on a target that left the game", 0, s => gone.Add(s.Target));
                expect("once either has moved out of the strike's mounted reach", 0, s => Set(s.Target, "m_Position", new UnityEngine.Vector3(Reach + 1.6f, 0f, 0f)));
                Check(Run(kind, AttackResult.Hit, null, () => addedReach = 5).Count == 1, "C04A-2 " + kind + " uses the whole reach of the strike, what the rider's equipment adds to the weapon included");
                Check(Run(kind, AttackResult.Hit, s => Set(s.Target, "m_Position", new UnityEngine.Vector3(Reach + 5.Feet().Meters + 1.6f, 0f, 0f)), () => addedReach = 5).Count == 0, "C04A-2 " + kind + " never beyond that added reach");
                expect("without a clear line", 0, s => sight = false);
                expect("by a rider whose own weapon dropped it this instant", 0, s => Harm(s.Rider, 20));
                expect("by a rider already fallen", 0, s => unconscious.Add(s.Rider.Descriptor.State));
                expect("after the mount fell", 0, s => Harm(s.Mount, 25));
                expect("on a target no longer hostile", 0, s => friends.Add(s.Target));
                expect("after the pair, command or mode changed", 0, s => s.Live = false);
                expect("on a target natively immune to every maneuver", 0, s => unhandled.Add(s.Target.Descriptor.State));
                expect("on a target with an active immunity to this maneuver (no false success for Greater Trip or Bull Rush)", 0, s => Facts(s.Target).Add(Immunity((CombatManeuver)Enum.Parse(typeof(CombatManeuver), kind), true)));
                expect("on a target whose immunity covers all maneuvers", 0, s => ((FactCollection)s.Target.Descriptor.Buffs).RawFacts.Add(Immunity(CombatManeuver.None, true)));
                expect("reaches a target immune to another maneuver, or whose immunity is not active", 1, s => { Facts(s.Target).Add(Immunity(CombatManeuver.Disarm, true)); Facts(s.Target).Add(Immunity((CombatManeuver)Enum.Parse(typeof(CombatManeuver), kind), false)); });
            }
            Check(Run("Trip", AttackResult.Hit, s => cannotFall.Add(s.Target)).Count == 0 && Run("BullRush", AttackResult.Hit, s => cannotFall.Add(s.Target)).Count == 1, "C04A-2 a target that cannot be knocked prone is not tripped and can still be pushed");
            // Alpha.2: while the mount strikes beside the rider, a bull rush waits for its blow. A trip moves nobody and does not wait.
            foreach (var late in new[] { new { name = "comes once when the mount's blow has landed, the charge's own command over", count = 1, change = (Action<Strike>)(s => s.Live = false) },
                new { name = "stays a bull rush when the player chooses Trip meanwhile", count = 1, change = (Action<Strike>)(s => s.Choose(tripToggle)) },
                new { name = "still comes when the player switches it off meanwhile", count = 1, change = (Action<Strike>)(s => s.Choose(null)) },
                new { name = "never comes on a target that fell to the mount's blow", count = 0, change = (Action<Strike>)(s => Harm(s.Target, 34)) },
                new { name = "never comes on a target that is out of reach by then", count = 0, change = (Action<Strike>)(s => Set(s.Target, "m_Position", new UnityEngine.Vector3(Reach + 1.6f, 0f, 0f))) },
                new { name = "never comes after the mount fell", count = 0, change = (Action<Strike>)(s => Harm(s.Mount, 25)) } })
            {
                Reset("BullRush"); var beside = new Strike { MountStrikes = true }; beside.Act(AttackResult.Hit, 19, true, false, false, null);
                bool waits = maneuvers.Count == 0 && beside.Push != null; late.change(beside); if (beside.Push != null) beside.Push();
                Check(waits && maneuvers.Count == late.count && maneuvers.All(m => m.Type == CombatManeuver.BullRush), "A2 a bull rush beside the mount's strike waits and " + late.name);
            }
            Reset("Trip"); var tripped = new Strike { MountStrikes = true }; tripped.Act(AttackResult.Hit, 19, true, false, false, null);
            Check(maneuvers.Count == 1 && tripped.Push == null, "A2 a trip beside the mount's strike comes at once");
            Reset("BullRush"); var missed = new Strike { MountStrikes = true }; missed.Act(AttackResult.Miss, 19, true, false, false, null);
            Check(maneuvers.Count == 0 && missed.Push == null, "A2 a miss leaves no bull rush waiting");
            Reset("Trip"); var outer = new Strike(); int nested = 0;
            during = rule => { nested++; effects.GetMethod("Resolve", F).Invoke(outer.Scope, null); };
            outer.Act(AttackResult.Hit, 19, true, false, false, null);
            Check(nested == 1 && maneuvers.Count == 1, "C04A-2 whatever the maneuver itself triggers cannot start another");
            Reset("Trip"); var faulty = new Strike(); bool threw = false;
            try { faulty.Act(AttackResult.Hit, 19, true, false, false, s => s.WhileLive = () => { throw new InvalidOperationException("test"); }); } catch (Exception) { threw = true; }
            expectedReports = 1;
            Check(!threw && maneuvers.Count == 0, "C04A-2 a fault in the follow-up is contained and leaves the delivered strike intact");
            Check(effects.GetField("Delivering", F).GetValue(null) == null, "C04A-3 no delivery scope stays open");

            // C04A-3: a native toggle on one buff turns the other off through the native ability.
            Type exclusive = K("Integration.CavalierExclusiveToggle"); Reset("Both"); var toggled = new Strike().Rider; preference = "Off";
            var owned = ((FactCollection)toggled.Descriptor.ActivatableAbilities).RawFacts.Cast<ActivatableAbility>().ToArray();
            var foreign = Blank<ActivatableAbility>(); Set(foreign, "Blueprint", Asset<BlueprintActivatableAbility>()); Set(foreign, "Owner", toggled.Descriptor); Set(foreign, "m_IsOn", true);
            ((FactCollection)toggled.Descriptor.ActivatableAbilities).RawFacts.Add(foreign); foreach (var ability in owned) Set(ability, "IsRunning", false);
            var component = (GameLogicComponent)Blank(exclusive); Set(component, "Other", pushToggle); component.Fact = Blank<Buff>(); Set(component, "Owner", toggled.Descriptor);
            exclusive.GetMethod("OnFactActivate", F).Invoke(component, null);
            Check(owned[0].IsOn && !owned[1].IsOn && foreign.IsOn, "C04A-3 turning one preference on turns only its counterpart off, through the native ability");
        });
    }

    // ---- level 20: one real strike whose damage runs through the genuine native calculation inside the attack ----
    const Kingmaker.Enums.WeaponCategory Sword = Kingmaker.Enums.WeaponCategory.Longsword, Spear = Kingmaker.Enums.WeaponCategory.Longspear;
    sealed class Hit
    {
        public bool Threat, Confirmed, Charge = true, OtherDamage, NoPrecision, GhostTouch, Blessed, OthersFirst; public int Enchantment, Amulet; public Kingmaker.Enums.WeaponCategory Category = Sword; public string Choice = "Off";
        public Func<UnitEntityData, object[]> Defenses; public Action<Strike> Outcome; public int? Foreign; public string ForeignPlace; public bool Again;
    }
    sealed class Trace { public Trace Second; public Strike Strike; public int Before, After, Weapon; public int? Modifier; public List<string> Chunks; public string Text { get { return string.Join(" + ", Chunks.ToArray()) + " = " + Before; } } }
    // Another mod's own multiplier on the weapon damage: as a global handler it writes before the target's immunities, as a handler of the
    // attacker after them, and in the did-trigger phase after the calculation.
    public sealed class ForeignMultiplier : IGlobalRulebookHandler<RuleCalculateDamage>
    {
        public int Value;
        public void OnEventAboutToTrigger(RuleCalculateDamage evt) { evt.DamageBundle.WeaponDamage.CriticalModifier = Value; }
        public void OnEventDidTrigger(RuleCalculateDamage evt) { }
    }
    public sealed class ForeignAttacker : IInitiatorRulebookHandler<RuleCalculateDamage>
    {
        public int Value; public bool Late; public UnitEntityData Unit;
        public UnitEntityData GetSubscribingUnit() { return Unit; }
        public void OnEventAboutToTrigger(RuleCalculateDamage evt) { if (!Late) evt.DamageBundle.WeaponDamage.CriticalModifier = Value; }
        public void OnEventDidTrigger(RuleCalculateDamage evt) { if (Late) evt.DamageBundle.WeaponDamage.CriticalModifier = Value; }
    }
    static PhysicalDamage Physical(int dice, int bonus, bool precision)
    {
        var damage = new PhysicalDamage(new DiceFormula(dice, DiceType.One), Kingmaker.Enums.Damage.PhysicalDamageForm.Slashing); damage.AddBonus(bonus); damage.Precision = precision; damage.Maximized = true; return damage;
    }
    // 10 eligible (5 dice, 5 flat), 4 precision, 3 energy and 2 from an independent physical die, as a real bundle of the strike.
    static Trace Land(Hit hit, int independent = 0)
    {
        Reset(hit.Choice); cavalierLevel = level; hasCapstone = capstoneOwned; saveRoll = nextSave; durationRoll = nextDuration; foreach (string kind in nextResists) resists.Add(kind);
        var weapon = Weapon(19, WeaponReachFeet); Set(weapon.Blueprint.Type, "Category", hit.Category);
        if (hit.Category == Spear) Set(weapon.Blueprint.Type, "m_CriticalModifier", Kingmaker.Enums.Damage.DamageCriticalModifierType.X3);
        var strike = new Strike(); Trace trace = null;
        var mine = RulebookEventBus.InitiatorRulebookSubscribers.Sure(strike.Rider); var theirs = RulebookEventBus.TargetRulebookSubscribers.Sure(strike.Target);
        // What else prepares the weapon's damage, subscribed before or after the capstone's own handler: a ghost touch enchantment (before the
        // native preparation) and an alignment a buff gives the weapon (after it, as Angelic Aspect does).
        var ghostTouch = Blank<WeaponReality>(); ghostTouch.Reality = Kingmaker.Enums.Damage.DamageRealityType.Ghost; Set(ghostTouch, "Owner", weapon);
        var blessing = Blank<AddOutgoingPhysicalDamageProperty>(); blessing.AddAlignment = true; blessing.Alignment = Kingmaker.Enums.Damage.DamageAlignment.Good; Set(blessing, "Owner", strike.Rider.Descriptor);
        // Equipment that enhances the weapon damage again while the calculation's own handlers run, as an Amulet of Mighty Fists does.
        var amulet = Blank<Kingmaker.Designers.Mechanics.EquipmentEnchants.EquipmentWeaponTypeEnhancement>(); amulet.Enhancement = hit.Amulet; amulet.Category = hit.Category;
        Action others = () => { if (hit.GhostTouch) mine.Subscribe(ghostTouch); if (hit.Blessed) mine.Subscribe(blessing); if (hit.Amulet > 0) mine.Subscribe(amulet); };

        GameLogicComponent dice = null;
        if (hasCapstone) foreach (var part in capstoneBlueprint.ComponentsArray.OfType<GameLogicComponent>()) { dice = (GameLogicComponent)Blank(part.GetType()); Set(dice, "Owner", strike.Rider.Descriptor); }
        if (hit.OthersFirst) others();
        if (!ReferenceEquals(dice, null)) RulebookEventBus.GlobalRulebookSubscribers.Subscribe((IGlobalRulebookSubscriber)dice);
        if (!hit.OthersFirst) others();
        if (hit.Defenses != null) foreach (object defense in hit.Defenses(strike.Target)) theirs.Subscribe((ITargetRulebookSubscriber)defense);
        var foreign = hit.Foreign.HasValue && hit.ForeignPlace == null ? new ForeignMultiplier { Value = hit.Foreign.Value } : null; if (foreign != null) RulebookEventBus.GlobalRulebookSubscribers.Subscribe(foreign);
        if (hit.Foreign.HasValue && hit.ForeignPlace != null) mine.Subscribe(new ForeignAttacker { Value = hit.Foreign.Value, Late = hit.ForeignPlace == "late", Unit = strike.Rider });
        Action<Strike> deal = s =>
        {
            var blow = s.Blows.Last(); Set(blow.Roll, "IsCriticalRoll", hit.Threat || hit.Confirmed); Set(blow.Roll, "IsCriticalConfirmed", hit.Confirmed);
            var first = Physical(5, 5, false); if (hit.Confirmed) first.CriticalModifier = blow.Stats.CriticalMultiplier;
            var bundle = new DamageBundle(weapon, Kingmaker.Enums.Size.Medium, first);
            first.Enchantment = hit.Enchantment; first.EnchantmentTotal = hit.Enchantment; if (!hit.NoPrecision) bundle.Add(Physical(0, 4, true));
            var energy = new EnergyDamage(new DiceFormula(0, DiceType.Zero), Kingmaker.Enums.Damage.DamageEnergyType.Fire); energy.AddBonus(3); bundle.Add(energy);
            if (independent > 0) bundle.Add(Physical(independent, 0, false));
            var damage = new RuleDealDamage(s.Rider, s.Target, bundle) { AttackRoll = blow.Roll, Reason = blow.Attack };
            Set(blow.Attack, "MeleeDamage", hit.OtherDamage ? null : damage);
            // The preparation rule's own body only adds sneak attack and precise strike dice (none here, and it reads the whole sheet): its handlers run.
            var prepare = new RulePrepareDamage(damage); RulebookEventBus.OnEventAboutToTrigger(prepare); RulebookEventBus.OnEventDidTrigger(prepare);
            var calculation = Rulebook.Trigger(new RuleCalculateDamage(damage));
            var made = new Trace { Strike = s, Before = calculation.CalculatedDamage.Sum(v => v.ValueWithoutReduction), After = calculation.CalculatedDamage.Where(v => !v.Source.Immune).Sum(v => v.FinalValue), Weapon = calculation.CalculatedDamage[0].ValueWithoutReduction,
                    Modifier = first.CriticalModifier, Chunks = calculation.CalculatedDamage.Select(v => v.Source.Type + (v.Source.Precision ? "/precision" : "") + "=" + v.ValueWithoutReduction).ToList() };
            if (trace == null) trace = made; else trace.Second = made;
            if (hit.Outcome != null) hit.Outcome(s);
        };
        try
        {
            for (int swing = 0; swing < (hit.Again ? 2 : 1); swing++) strike.Act(hit.Confirmed ? AttackResult.CriticalHit : AttackResult.Hit, 19, hit.Charge, false, false, deal, weapon);
        }
        finally { if (!ReferenceEquals(dice, null)) RulebookEventBus.GlobalRulebookSubscribers.Unsubscribe((IGlobalRulebookSubscriber)dice); if (foreign != null) RulebookEventBus.GlobalRulebookSubscribers.Unsubscribe(foreign); RulebookEventBus.InitiatorRulebookSubscribers.Remove(strike.Rider); RulebookEventBus.TargetRulebookSubscribers.Remove(strike.Target); }
        return trace;
    }
    static int level = 20, nextSave = 1, nextDuration = 1; static bool capstoneOwned = true; static string[] nextResists = new string[0];
    // A native immunity: a fact of the target whose component is also its rule handler.
    static T Defense<T>(UnitEntityData target) where T : GameLogicComponent
    {
        var made = Blank<T>(); Set(made, "Owner", target.Descriptor); var fact = Blank<Feature>(); Set(fact, "m_Components", new List<GameLogicComponent> { made }); Set(fact, "Active", true); Facts(target).Add(fact); return made;
    }
    static object[] CriticalImmunity(UnitEntityData target) { return new object[] { Defense<AddImmunityToCriticalHits>(target) }; }
    static object[] Incorporeal(UnitEntityData target) { return new object[] { Defense<GhostCriticalAndPrecisionImmunity>(target), Defense<AddIncorporealDamageDivisor>(target) }; }
    // Native damage reduction held by a genuine UnitPartDamageReduction.
    static object Reduction(UnitEntityData target, int value, bool magic, bool good = false)
    {
        var resistance = Blank<AddDamageResistancePhysical>(); resistance.Value = value; resistance.BypassedByMagic = magic; resistance.MinEnhancementBonus = 1; resistance.BypassedByAlignment = good; resistance.Alignment = Kingmaker.Enums.Damage.DamageAlignment.Good; resistance.Fact = Blank<Feature>();
        var part = Blank<UnitPartDamageReduction>(); Type type = part.GetType();
        var chunks = (IList)Activator.CreateInstance(type.GetField("m_Chunks", F).FieldType); chunks.Add(Activator.CreateInstance(type.GetNestedType("Chunk", F), F, null, new object[] { resistance }, null));
        Set(part, "m_Chunks", chunks); Set(part, "m_SourceFacts", new List<Fact>()); Set(part, "m_Initialized", true); Set(part, "<Owner>k__BackingField", target.Descriptor);
        return part;
    }
    static AddDamageResistancePhysical Resistance(object part) { object chunk = ((IList)Read(part, "m_Chunks"))[0]; return (AddDamageResistancePhysical)chunk.GetType().GetProperty("DR", F).GetValue(chunk, null); }
    static void InstallCapstone(string key, bool transfixing)
    {
        capstoneKey = key; level = 20; capstoneOwned = true; nextSave = 1; nextDuration = 1; nextResists = new string[0];
        var component = (BlueprintComponent)Blank(K("Integration.CavalierCapstoneCharge")); FieldInfo path = component.GetType().GetField("Transfixing"); if (path != null) path.SetValue(component, transfixing);
        foreach (string text in new[] { "Log", "Stunned", "Staggered", "Resisted" })
        {
            var words = new LocalizedString(); Set(words, "m_Key", text == "Log" ? key + " x{0}" : text == "Resisted" ? "{0} not affected" : "{0} " + text.ToLowerInvariant() + " {1}");
            component.GetType().GetField(text).SetValue(component, words);
        }
        capstoneBlueprint.ComponentsArray = transfixing ? new[] { component, (BlueprintComponent)Blank(K("Integration.CavalierTransfixingDice")) } : new[] { component };
        // Both capstones exist in the graph; the rider has only the one under test, and the product looks it up itself.
        Set(graph, "SupremeCharge", Asset<BlueprintFeature>()); Set(graph, "TransfixingCharge", Asset<BlueprintFeature>()); Set(graph, key, capstoneBlueprint);
    }

    static void CommonDamage(string id, int charge)
    {
        foreach (var weapon in new[] { new { name = "an ordinary weapon", category = Sword, m = charge }, new { name = "a longspear", category = Spear, m = charge + 1 } })
        {
            var hit = Land(new Hit { Category = weapon.category });
            Check(hit.Weapon == 10 * weapon.m && hit.Before == 10 * weapon.m + 7 && hit.Modifier == null && log.SequenceEqual(new[] { capstoneKey + " x" + weapon.m }), id + " a charge hit with " + weapon.name + " is x" + weapon.m + " on eligible damage, once on precision and energy, logged and not shown as a critical: " + hit.Text);
        }
        var dice = Land(new Hit(), 2);
        Check(dice.Before == 10 * charge + 9 && dice.Chunks.Last() == "Physical=2", id + " an independent physical die is not multiplied: " + dice.Text);
        var threat = Land(new Hit { Threat = true });
        Check(threat.Weapon == 10 * charge && threat.Chunks.Count == 3 && threat.Before == 10 * charge + 7 && saves.Count == 0, id + " a threat that is not confirmed is an ordinary charge hit, with nothing added: " + threat.Text);
        Action<string, Hit, int> plain = (what, hit, expected) => { var trace = Land(hit); Check(trace.Before == expected && log.Count == 0 && saves.Count == 0, id + " " + what + ": " + trace.Text); };
        plain("an attack that is not the qualifying strike is unmultiplied", new Hit { Charge = false }, 17);
        plain("an ordinary critical elsewhere keeps its native x2 and asks for no save", new Hit { Charge = false, Confirmed = true }, 27);
        plain("damage another effect deals with the same attack roll is not multiplied", new Hit { OtherDamage = true }, 17);
        level = 19; plain("at Cavalier 19 nothing is multiplied", new Hit(), 17); level = 20;
        capstoneOwned = false; plain("without the feature nothing is multiplied", new Hit(), 17); capstoneOwned = true;
        foreach (var immunity in new[] { new { name = "immune to critical hits", defenses = (Func<UnitEntityData, object[]>)CriticalImmunity }, new { name = "incorporeal", defenses = (Func<UnitEntityData, object[]>)Incorporeal } })
        {
            var immune = Land(new Hit { Confirmed = true, Defenses = immunity.defenses });
            Check(immune.Chunks.Count == 3 && immune.Modifier == null && saves.Count == 0 && log.SequenceEqual(new[] { capstoneKey + " x" + charge }), id + " a confirmed critical that a target " + immunity.name + " cancels keeps x" + charge + " and has no critical effect: " + immune.Text);
        }
        var reduced = Land(new Hit { Defenses = t => new[] { Reduction(t, 5, false) } });
        Check(reduced.Before == 10 * charge + 7 && reduced.After == reduced.Before - 5, id + " damage reduction 5/- is applied once, after the multiplication: " + reduced.Before + " to " + reduced.After);
        foreach (string place in new[] { "global", "attacker" })
            foreach (var kind in new[] { new { name = "a hit", confirmed = false, defenses = (Func<UnitEntityData, object[]>)null }, new { name = "a confirmed critical", confirmed = true, defenses = (Func<UnitEntityData, object[]>)null },
                new { name = "a critical an incorporeal target cancels", confirmed = true, defenses = (Func<UnitEntityData, object[]>)Incorporeal } })
            {
                // Written before the target's immunity, the foreign multiplier is cleared with the critical and the charge applies as usual.
                bool cleared = kind.defenses != null && place == "global"; if (!cleared) expectedReports++;
                var foreign = Land(new Hit { Confirmed = kind.confirmed, Foreign = 7, ForeignPlace = place == "global" ? null : place, Defenses = kind.defenses });
                string seen = id + " another effect's own x7 (" + place + " handler) on " + kind.name;
                if (cleared) Check(foreign.Modifier == null && log.SequenceEqual(new[] { capstoneKey + " x" + charge }) && saves.Count == 0, seen + " is cleared with it, the charge multiplier applies");
                else Check(foreign.Weapon == 70 && foreign.Modifier == 7 && log.All(line => !line.StartsWith(capstoneKey + " x", StringComparison.Ordinal)) && foreign.Chunks.Count == 3 + ExtraChunks(kind.confirmed && kind.defenses == null), seen + " stands alone, unfolded and reported: " + foreign.Text);
                Check(saves.Count == (kind.confirmed && kind.defenses == null && capstoneKey == "SupremeCharge" ? 1 : 0), seen + (kind.confirmed && kind.defenses == null ? " does not change" : " never invents") + " a critical effect");
            }
        foreach (string place in new[] { "prefix before", "prefix after", "prefix last", "transpiler before", "transpiler after" })
            foreach (var written in new[] { new { writes = 7, confirmed = false, result = 7 }, new { writes = 7, confirmed = true, result = 7 }, new { writes = 2, confirmed = false, result = 2 }, new { writes = 0, confirmed = false, result = 2 }, new { writes = 0, confirmed = true, result = 4 } })
            {
                bool confirmed = written.confirmed;
                expectedReports++; competing = place; competitorWrites = written.writes; var other = Land(new Hit { Confirmed = confirmed }); competing = null;
                Check(other.Weapon == 10 * written.result && other.Modifier == written.result && log.All(line => !line.StartsWith(capstoneKey + " x", StringComparison.Ordinal)) && saves.Count == (confirmed && capstoneKey == "SupremeCharge" ? 1 : 0),
                    id + " another mod's " + (written.writes == 0 ? "doubling" : "x" + written.writes) + " by a Harmony " + place + " on a " + (confirmed ? "confirmed critical" : "hit") + " stands alone, stays on the damage and is not credited to the charge: " + other.Text);
            }
        foreach (string place in new[] { "postfix before", "postfix after" })
        {
            competing = place; competitorWrites = 7; var other = Land(new Hit()); competing = null;
            Check(other.Weapon == 10 * charge && other.Modifier == 7 && log.SequenceEqual(new[] { capstoneKey + " x" + charge }), id + " another mod's x7 written by a Harmony " + place + " survives, and the charge is credited with its own x" + charge);
            competing = place; competitorWrites = 0; other = Land(new Hit()); competing = null;
            Check(other.Weapon == 10 * charge && other.Modifier == 2, id + " a Harmony " + place + " that doubles what it finds finds no modifier of the charge on an ordinary hit");
        }
        expectedReports++; competing = "the computation"; competitorWrites = 7; var during = Land(new Hit()); competing = null;
        Check(during.Modifier == 7 && log.Count == 0, id + " a modifier another effect writes while the damage is computed stays its own, and nothing is credited: " + during.Text);
        foreach (bool confirmed in new[] { false, true })
        {
            var seen = new Afterwards(); RulebookEventBus.GlobalRulebookSubscribers.Subscribe(seen); expectedReports++; competing = "fault";
            Trace failed; try { failed = Land(new Hit { Confirmed = confirmed }); } finally { competing = null; RulebookEventBus.GlobalRulebookSubscribers.Unsubscribe(seen); }
            int? own = confirmed ? 2 : (int?)null;
            Check(failed.Chunks.Count == 1 && seen.Events == 1 && seen.Modifier == own && failed.Modifier == own && log.All(line => !line.StartsWith(capstoneKey + " x", StringComparison.Ordinal)) && reported.Last().Contains("deliberate fault"),
                id + " a fault while the damage of a " + (confirmed ? "confirmed critical" : "hit") + " is computed leaves the native modifier (" + (own.HasValue ? "x" + own : "none") + ") to every later handler, and no log line");
        }
        var late = Land(new Hit { Foreign = 7, ForeignPlace = "late" });
        Check(late.Modifier == 7 && late.Weapon == 10 * charge && log.SequenceEqual(new[] { capstoneKey + " x" + charge }) && saves.Count == 0, id + " a modifier another effect writes after the calculation stays its own, and the log names only the charge's x" + charge);
        var twice = Land(new Hit { Confirmed = true, Again = true, Choice = "Trip" });
        Check(twice.Second.Before == 27 && twice.Second.Modifier == 2 && twice.Second.Chunks.Count == 3 && maneuvers.Count == 1 && log.Count(line => line.StartsWith(capstoneKey + " x", StringComparison.Ordinal)) == 1 && saves.Count == (capstoneKey == "SupremeCharge" ? 1 : 0) && applied.Count == saves.Count,
            id + " a second confirmed critical of the same command is an ordinary x2 (" + twice.Second.Text + ") with no second maneuver, save, condition or log line");
    }
    // Chunks a capstone itself adds to a genuine critical.
    static int ExtraChunks(bool critical) { return critical && capstoneKey == "TransfixingCharge" ? 1 : 0; }

    public static int RunSupreme(Assembly product)
    {
        return WithWorld(product, "Supreme Charge", game =>
        {
            InstallCapstone("SupremeCharge", false);
            CommonDamage("C04B-1", 2);
            var sword = Land(new Hit { Confirmed = true });
            Check(sword.Weapon == 30 && sword.Modifier == 3, "C04B-1 a x2 critical with an ordinary weapon is x3: " + sword.Text);
            var spear = Land(new Hit { Confirmed = true, Category = Spear });
            Check(spear.Weapon == 50 && spear.Before == 57 && spear.Chunks.Count == 3 && spear.Modifier == 5, "C04B-1 the charter example, 10 eligible x5, 4 precision and 3 energy: " + spear.Text);

            // C04B-2: the same strike, resolved by the command itself.
            foreach (int rounds in new[] { 1, 4 })
                foreach (var outcome in new[] { new { name = "fails", roll = 14, buff = stunned, word = "stunned" }, new { name = "succeeds", roll = 15, buff = staggered, word = "staggered" } })
                {
                    nextSave = outcome.roll; nextDuration = rounds; var trace = Land(new Hit { Confirmed = true });
                    Check(saves.Count == 1 && durations.Count == 1 && applied.Count == 1 && saves[0].DifficultyClass == 30 && saves[0].Type == SavingThrowType.Will && ReferenceEquals(saves[0].Initiator, trace.Strike.Target) &&
                        ReferenceEquals(applied[0].Buff, outcome.buff) && ReferenceEquals(applied[0].Owner, trace.Strike.Target.Descriptor) && applied[0].Duration == TimeSpan.FromSeconds(6 * rounds) && ReferenceEquals(applied[0].Context.MaybeCaster, trace.Strike.Rider) &&
                        durations[0].DiceFormula == new DiceFormula(1, DiceType.D4) && log.SequenceEqual(new[] { "SupremeCharge x3", "target " + outcome.word + " " + rounds }), "C04B-2 one DC 30 Will save that " + outcome.name + ": " + string.Join("; ", log.ToArray()));
                    Check(saves[0].Reason.Context.SpellDescriptor == Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Stun && applied[0].Context.SpellDescriptor == Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.None &&
                        ReferenceEquals(saves[0].Reason.Context.AssociatedBlueprint, capstoneBlueprint), "C04B-2 the save carries the stun descriptor and Supreme Charge's name; the applied condition adds no descriptor of its own");
                }
            nextSave = 1; nextDuration = 2;
            foreach (string immune in new[] { "buff", "condition" })
            {
                nextResists = new[] { immune }; Land(new Hit { Confirmed = true });
                Check(saves.Count == 1 && applied.Count == 1 && log.Last() == "target not affected", "C04B-2 a target immune to the " + immune + " is reported as not affected, and nothing else is tried");
            }
            nextResists = new string[0];
            Land(new Hit()); Check(saves.Count == 0 && applied.Count == 0, "C04B-2 no save on a hit that was not a critical");
            Action<string, int, Action<Strike>> expect = (what, count, outcome) => { Land(new Hit { Confirmed = true, Outcome = outcome }); Check(saves.Count == count && applied.Count == count, "C04B-2 " + (count == 0 ? "no save by " : "one save by ") + what); };
            expect("a target the hit killed", 0, s => Harm(s.Target, 21));
            expect("a target kept conscious below 0 by Ferocity", 1, s => { Harm(s.Target, 21); s.Target.Descriptor.State.Features.Ferocity.Retain(); });
            expect("a target beyond its death threshold, Ferocity or not", 0, s => { Harm(s.Target, 34); s.Target.Descriptor.State.Features.Ferocity.Retain(); });
            expect("a target whose half-orc ferocity has run out", 0, s => { Harm(s.Target, 21); s.Target.Descriptor.State.Features.HalfOrcFerocity.Retain(); ((Dictionary<Type, UnitPart>)Read(Read(s.Target.Descriptor, "m_Parts"), "m_Parts"))[typeof(UnitPartFerocity)] = Spent(s.Target); });
            expect("a target now out of reach", 1, s => Set(s.Target, "m_Position", new UnityEngine.Vector3(30f, 0f, 0f)));

            // C04B-3: with Mighty Charge on the same strike, then a second swing.
            var order = new List<string>(); Reset("Trip");
            Action<Strike> watch = s => during = rule => order.Add("maneuver after " + saves.Count + " saves");
            var both = Land(new Hit { Confirmed = true, Choice = "Trip", Outcome = watch });
            Check(order.SequenceEqual(new[] { "maneuver after 0 saves" }) && maneuvers.Count == 1 && saves.Count == 1 && applied.Count == 1 && both.Weapon == 30, "C04B-3 one strike: its damage, one free maneuver, then one save and one condition");

            // Exit review F1: another mod computes the damage through its own method, so the charge multiplier has no place.
            var other = Harmony12.HarmonyInstance.Create("kmc.test.other.forward");
            other.Patch(typeof(RuleCalculateDamage).GetMethod("OnTrigger", F), null, null, new Harmony12.HarmonyMethod(typeof(CavalierChargeProbe).GetMethod("Forwarding", F)) { prioritiy = 800 });
            try
            {
                forwarded = 0; var hit = Land(new Hit()); int once = forwarded; var critical = Land(new Hit { Confirmed = true });
                Check(once == 1 && forwarded == 2 && hit.Weapon == 10 && critical.Weapon == 20 && hit.Chunks.Count == 3 && critical.Chunks.Count == 3 && critical.Modifier == 2, "F1 the damage is computed exactly once and is the ordinary one, no charge multiplier: " + hit.Text + ", critical " + critical.Text);
            }
            finally { other.UnpatchAll("kmc.test.other.forward"); }
            var again = Land(new Hit { Confirmed = true }); Check(again.Weapon == 30, "F1 without that mod the charge multiplies again: " + again.Text);
        });
    }
    public static int RunGendarme(Assembly product)
    {
        return WithWorld(product, "Transfixing Charge", game =>
        {
            InstallCapstone("TransfixingCharge", true);
            CommonDamage("C04C-3", 3);
            var sword = Land(new Hit { Confirmed = true });
            Check(sword.Weapon == 40 && sword.Before == 52 && sword.Modifier == 4, "C04C-3 a x2 critical with an ordinary weapon is x4 and one extra unmultiplied 5: " + sword.Text);
            var spear = Land(new Hit { Confirmed = true, Category = Spear });
            Check(spear.Weapon == 60 && spear.Before == 72 && spear.Chunks.SequenceEqual(new[] { "Physical=60", "Physical/precision=4", "Energy=3", "Physical=5" }), "C04C-3 the charter example, 10 eligible x6, 4 precision, 3 energy and a bonus die of 5: " + spear.Text);
            Check(saves.Count == 0 && applied.Count == 0 && durations.Count == 0 && log.SequenceEqual(new[] { "TransfixingCharge x6" }), "C04C-3 a confirmed critical of a gendarme asks for no save and stuns or staggers nobody");
            // The patch that multiplies the damage also takes the extra roll back from an immune target: without it there is none at all.
            Type policy = K("Integration.CavalierPatchPolicy"); policy.GetMethod("Apply", F).Invoke(null, new object[] { "charge damage", "RuleCalculateDamage.OnTrigger", (Action)(() => { throw new InvalidOperationException("changed"); }), null });
            var without = Land(new Hit { Confirmed = true }); policy.GetMethod("Start", F).Invoke(null, new object[] { null, null });
            Check(without.Chunks.Count == 3, "C08A-2 with the charge damage patch lost a confirmed critical gets no extra dice: " + without.Text);
            var reduced = Land(new Hit { Confirmed = true, Defenses = t => new[] { Reduction(t, 5, false) } });
            Check(reduced.Before == 52 && reduced.After == 47, "C04C-3 damage reduction 5/- is applied once across the weapon and its extra dice: " + reduced.Before + " to " + reduced.After);
            var magic = Land(new Hit { Confirmed = true, NoPrecision = true, Enchantment = 1, Defenses = t => new[] { Reduction(t, 5, true) } });
            Check(magic.After == magic.Before && magic.Before == 48, "C04C-3 the extra dice overcome the same damage reduction as the magic weapon they belong to: " + magic.Text);
            foreach (bool first in new[] { true, false })
            {
                string when = first ? "before" : "after";
                var touch = Land(new Hit { Confirmed = true, NoPrecision = true, GhostTouch = true, OthersFirst = first, Enchantment = 2, Defenses = Incorporeal });
                Check(touch.Weapon == 40 && touch.Chunks.Last() == "Physical=5" && touch.After == 40 + 5 + 1, "C04C-3 a ghost touch critical against an incorporeal target keeps its extra dice at full value, the enchantment added " + when + " the capstone: " + touch.Text + ", dealt " + touch.After);
                var blessed = Land(new Hit { Confirmed = true, NoPrecision = true, Blessed = true, OthersFirst = first, Enchantment = 1, Defenses = t => new[] { Reduction(t, 5, false, true) } });
                Check(blessed.Before == 48 && blessed.After == 48, "C04C-3 a good alignment the weapon gains late in the native preparation overcomes DR 5/good for both chunks, the buff added " + when + " the capstone: " + blessed.Before + " to " + blessed.After);
            }
            foreach (int bonus in new[] { 2, 1 })
            {
                AddDamageResistancePhysical stoneskin = null;
                var amuletHit = Land(new Hit { Confirmed = true, NoPrecision = true, Enchantment = 2, Amulet = bonus, Defenses = t => { var part = Reduction(t, 10, false); stoneskin = Resistance(part); stoneskin.BypassedByMaterial = true; stoneskin.Material = Kingmaker.Enums.Damage.PhysicalDamageMaterial.Adamantite; stoneskin.UsePool = true; Set(stoneskin, "m_RemainPool", 150); return new[] { part }; } });
                int left = (int)Read(stoneskin, "m_RemainPool");
                Check(amuletHit.Before == 48 && (bonus == 2 ? amuletHit.After == 48 && left == 150 : amuletHit.After == 38 && left == 140), "C04C-3 a +2 weapon with a +" + bonus + " amulet added during the calculation " + (bonus == 2 ? "overcomes Stoneskin with both chunks and spends none of its pool" : "does not, and loses 10 once from the pool") + ": " + amuletHit.Before + " to " + amuletHit.After + ", pool " + left);
            }
            var unaligned = Land(new Hit { Confirmed = true, NoPrecision = true, Enchantment = 1, Defenses = t => new[] { Reduction(t, 5, false, true) } });
            Check(unaligned.Before == 48 && unaligned.After == 43, "C04C-3 without it DR 5/good takes 5 once: " + unaligned.Before + " to " + unaligned.After);
            var plain = Land(new Hit { Confirmed = true, NoPrecision = true, Enchantment = 1, Defenses = Incorporeal });
            Check(plain.Chunks.Count == 2 && plain.After == 15 + 1, "C04C-3 without ghost touch the incorporeal target cancels the critical and its extra dice, and halves the rest: " + plain.Text);
        });
    }
    static UnitPart Spent(UnitEntityData unit)
    {
        var part = Blank<UnitPartFerocity>(); Set(part, "Owner", unit.Descriptor); Set(part, "m_StartTime", TimeSpan.FromSeconds(-60)); return part;
    }
}
