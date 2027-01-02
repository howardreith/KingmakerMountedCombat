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
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Combat;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.View;

// Cavalier Sprint 05C: the compiled Order of the Cockatrice on the genuine native rulebook and event bus, fact, feature and buff
// collections, typed stats, skill check, Demoralize action, attack roll, weapon statistics, damage calculation, daily resources,
// engagement controller, forced opportunity queue and native Outflank, Seize the Moment and Opportunist. Only what needs a loaded
// world or an engine call is stubbed, each by name in CockatriceStubs. Offline evidence only.
public static partial class CavalierChassisProbe
{
    static readonly string[] CockatriceKeys = { "Order.Cockatrice.Challenge", "Order.Cockatrice.Ability2", "Order.Cockatrice.Ability8", "Order.Cockatrice.Ability15" };

    static void CockatriceStart(Assembly product)
    {
        kmc = product; passed = 0; failures.Clear();
        Type unity = typeof(BlueprintFeature);
        while (unity.FullName != "UnityEngine.Object") unity = unity.BaseType;
        cachedPtr = unity.GetField("m_CachedPtr", F);
    }
    static LevelEntry[] CockatriceEntries(object graph, string order)
    {
        return ((BlueprintProgression)((IDictionary)Get(graph, "Orders"))[Enum.Parse(K("KingmakerMountedCombat.Domain.CavalierOrder"), order)]).LevelEntries;
    }
    static BlueprintFeature CockatriceFeature(object graph, int level) { return (BlueprintFeature)CockatriceEntries(graph, "Cockatrice").Single(e => e.Level == level).Features.Last(); }
    static T Part<T>(BlueprintScriptableObject owner) where T : class { return owner.ComponentsArray.OfType<T>().Single(); }

    public static int RunCockatriceRegistration(Assembly product)
    {
        CockatriceStart(product);
        Type ids = K("KingmakerMountedCombat.Domain.CavalierBlueprintIds"), order = K("KingmakerMountedCombat.Integration.CavalierCockatriceBlueprints");
        Natives n = NativeLibrary();
        var native = (BlueprintAbility)n.ById[(string)Get(order, "DazzlingDisplayActionGuid")];
        // Another mod's weapon requirement on the native ability, as an installed rebalance adds one.
        BlueprintComponent foreign = New<AbilityShowIfCasterHasFact>("$ForeignWeaponRequirement");
        BlueprintComponent[] three = native.ComponentsArray;
        native.ComponentsArray = three.Concat(new[] { foreign }).ToArray();
        object graph = Register(n.ById, n.All);
        LevelEntry[] entries = CockatriceEntries(graph, "Cockatrice");
        BlueprintFeature[] features = entries.Select(e => (BlueprintFeature)e.Features.Last()).ToArray();
        Check(entries.Select(e => e.Level).SequenceEqual(new[] { 1, 2, 8, 15 }) && entries.Select(e => e.Features.Count).SequenceEqual(new[] { 2, 1, 1, 1 }) &&
            features.Select((f, i) => f.AssetGuid == (string)Invoke(ids, "Guid", CockatriceKeys[i]) && ReferenceEquals(n.ById[f.AssetGuid], f)).All(ok => ok),
            "C05C the order grants its Challenge modifier at 1 beside the mount choice and one registered ability at 2, 8 and 15");
        Check(new[] { "Sword", "Lion", "Shroud", "Paw", "Flame" }.All(o => !CockatriceEntries(graph, o).SelectMany(e => e.Features).Intersect(features).Any()) &&
            !((BlueprintProgression)Get(graph, "Progression")).LevelEntries.SelectMany(e => e.Features).Intersect(features).Any(), "C05C no other order and no class level grants them");
        var text = (IReadOnlyDictionary<string, string>)Get(order, "EnglishText");
        string[] icons = new[] { "ChallengeIconGuid", "DazzlingDisplayGuid", "DemoralizedIconGuid", "StealGloryIconGuid", "TriumphIconGuid" }.Select(name => (string)Get(order, name)).ToArray();
        Check(text.Values.All(v => v.Length > 0) && features.All(f => f.IsClassFeature && !f.HideInUI && !ReferenceEquals(f.Icon, null)) &&
            !((List<string>)Get(graph, "Warnings")).Any(w => w.Contains("Demoralized") || icons.Any(icon => w.Contains(icon))), "C05C every feature has a name, a description and an icon and is a class feature (retraining takes it)");

        var display = (BlueprintAbility)Part<AddFacts>(features[1]).Facts.Single();
        Check(display.ActionType == UnitCommand.CommandType.Standard && !(bool)Get(display, "m_IsFullRoundAction") && !display.NeedEquipWeapons && (bool)Get(native, "m_IsFullRoundAction") && native.NeedEquipWeapons &&
            display.Range == AbilityRange.Personal && !ReferenceEquals(display.Icon, null), "C05C-1 the Cavalier's display is a standard action without a weapon; the native one stays a full-round action with weapons drawn");
        Check(display.ComponentsArray.SequenceEqual(three) && native.ComponentsArray.Contains(foreign) && native.ComponentsArray.Length == 4,
            "C05C-1 it runs the native display's own demoralization, area and effect; another mod's requirement on the native ability is neither copied nor removed");
        Check(ReferenceEquals(Get(features[1].ComponentsArray[0], "Feat"), n.ById[(string)Get(order, "DazzlingDisplayGuid")]) && !Part<AddFacts>(features[1]).Facts.Contains((BlueprintUnitFact)n.ById[(string)Get(order, "DazzlingDisplayGuid")]),
            "C05C-1 Braggart supplies the native feat through its own owner-keeping component, never through native AddFacts");

        var declare = (BlueprintAbility)Part<AddFacts>(features[3]).Facts.Single();
        var uses = Part<AbilityResourceLogic>(declare);
        var apply = (ContextActionApplyBuff)Part<AbilityEffectRunAction>(declare).Actions.Actions.Single();
        Check(declare.ActionType == UnitCommand.CommandType.Free && uses.IsSpendResource && uses.Amount == 1 && ReferenceEquals(uses.RequiredResource, Part<AddAbilityResources>(features[3]).Resource) &&
            Part<AddAbilityResources>(features[3]).RestoreAmount && !apply.Permanent && apply.DurationValue.Rate == DurationRate.Rounds && !ReferenceEquals(declare.Icon, null) && !ReferenceEquals(apply.Buff.Icon, null) && !apply.Buff.IsHiddenInUI && !apply.Buff.StayOnDeath,
            "C05C-3 the moment is a free action that spends one use of its own daily resource and gives a visible buff for rounds");

        foreach (string missing in new[] { "DazzlingDisplayGuid", "DazzlingDisplayActionGuid", "ShakenGuid" })
        {
            Natives bare = NativeLibrary(); string guid = (string)Get(order, missing);
            bare.All.Remove(bare.ById[guid]); bare.ById.Remove(guid); int before = bare.All.Count; string message = null;
            try { Register(bare.ById, bare.All); } catch (InvalidOperationException error) { message = error.Message; }
            Check(message != null && message.Contains(guid) && bare.All.Count == before, "C05C without the native " + missing + " nothing registers, with a named reason");
        }
        Console.WriteLine("CAVALIER COCKATRICE REGISTRATION PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }

    // ---- what an unloaded world or the engine answers ----
    static class CockatriceStubs
    {
        public static BlueprintRoot Root;
        public static readonly Queue<int> Dice = new Queue<int>();
        // attacker -> whom it reaches; native engagement geometry (reach, body, sight) needs views on a map.
        public static readonly HashSet<string> Reach = new HashSet<string>();
        public static readonly HashSet<object> Party = new HashSet<object>(), Moving = new HashSet<object>();
        // Who stands on which side; units of different sides are hostile.
        public static readonly Dictionary<object, int> Side = new Dictionary<object, int>();
        public static readonly HashSet<object> Busy = new HashSet<object>();
        public static readonly List<RuleAttackWithWeapon> Struck = new List<RuleAttackWithWeapon>(); public static readonly List<int> Bonuses = new List<int>();
        public static bool Rolling, TurnBased; public static int Idle;
        public static readonly List<string> Faults = new List<string>();
        public static readonly Kingmaker.Items.Slots.WeaponSlot Hand = (Kingmaker.Items.Slots.WeaponSlot)FormatterServices.GetUninitializedObject(typeof(Kingmaker.Items.Slots.WeaponSlot));
        public static UnitEntityView View;
        public static int WeaponBonus, DamageTotal; public static bool CriticalStrike;

        public static bool Skip() { return false; }
        // The refresh of a unit's engagements needs a map; what native can ask for during it is the case's own.
        public static Action<UnitEntityData> Refreshes; public static float Delta;
        public static bool Refresh(UnitEntityData unit) { if (Refreshes != null) Refreshes(unit); return false; }
        public static bool Elapsed(ref float __result) { __result = Delta; return false; }
        public static bool False(ref bool __result) { __result = false; return false; }
        public static bool True(ref bool __result) { __result = true; return false; }
        public static bool MemoryOf(ref UnitGroupMemory __result) { __result = (UnitGroupMemory)FormatterServices.GetUninitializedObject(typeof(UnitGroupMemory)); return false; }
        public static bool Words(ref string __result) { __result = "unit"; return false; }
        public static bool RootOf(ref BlueprintRoot __result) { __result = Root; return false; }
        public static bool Crits(ref CriticalHitPower __result) { __result = CriticalHitPower.Normal; return false; }
        public static bool Adjust(ref StatsAdjustmentsType __result) { __result = StatsAdjustmentsType.None; return false; }
        // The scripted dice, in order; an unscripted roll is an error, so no case can pass on a lucky number.
        public static int Next() { if (Dice.Count == 0 && Idle > 0) return Idle; if (Dice.Count == 0) throw new InvalidOperationException("unscripted die"); return Dice.Dequeue(); }
        public static bool Die(DiceFormula formula, ref int __result) { __result = formula.Rolls == 0 ? 0 : Next(); return false; }
        public static bool Concealed(ref Concealment __result) { __result = Concealment.None; return false; }
        public static bool Reaches(UnitEntityData unit, UnitEntityData enemy, ref bool __result) { __result = Reach.Contains(unit.UniqueId + ">" + enemy.UniqueId); return false; }
        public static bool Threat(ref Kingmaker.Items.Slots.WeaponSlot __result) { __result = Hand; return false; }
        public static bool Enemy(UnitEntityData __instance, UnitEntityData unit, ref bool __result) { __result = Side[__instance] != Side[unit]; return false; }
        public static bool Player(UnitEntityData __instance, ref bool __result) { __result = !Party.Contains(__instance); return false; }
        public static bool Motion(UnitEntityData __instance, ref bool __result) { __result = Moving.Contains(__instance); return false; }
        // Natively also the view's animation state.
        public static bool Acts(UnitState __instance, ref bool __result) { __result = __instance.IsConscious && !__instance.HasCondition(UnitCondition.Paralyzed); return false; }
        public static bool HandsBusy(UnitEntityData __instance, ref bool __result) { __result = Busy.Contains(__instance); return false; }
        public static bool Mode(ref bool __result) { __result = TurnBased; return false; }
        // The cast itself (its rule, log, effects and delivery process) is not run; its own resource spending is.
        public static bool Cast(UnitUseAbility __instance, ref UnitCommand.ResultType __result) { __instance.Spell.Spend(); __result = UnitCommand.ResultType.Success; return false; }
        // Object.Instantiate is an engine call: the stand-in clones each blueprint component, gives it its own lists and runs the native initialization.
        public static void Components(Fact __instance, bool isPostLoad)
        {
            MethodInfo clone = typeof(object).GetMethod("MemberwiseClone", F);
            foreach (GameLogicComponent item in ((IEnumerable<GameLogicComponent>)typeof(Fact).GetMethod("ExtractComponents", F).Invoke(__instance, null)).ToArray())
            {
                var part = (GameLogicComponent)clone.Invoke(item, null);
                cachedPtr.SetValue(part, System.Runtime.InteropServices.Marshal.AllocHGlobal(64));
                for (Type t = part.GetType(); t != typeof(GameLogicComponent); t = t.BaseType)
                    foreach (FieldInfo field in t.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                        if (field.FieldType.IsGenericType && field.FieldType.GetGenericTypeDefinition() == typeof(List<>)) field.SetValue(part, Activator.CreateInstance(field.FieldType));
                part.Fact = __instance; __instance.Components.Add(part);
            }
            typeof(Fact).GetMethod("OnInitialized", F).Invoke(__instance, null);
            typeof(Fact).GetProperty("Initialized", F).GetSetMethod(true).Invoke(__instance, new object[] { true });
        }
        // Object.Destroy is an engine call.
        public static void Disposed(Fact __instance) { if (__instance.Active) __instance.Deactivate(); }
        // The native choice among miss reasons is an engine random call.
        public static AttackResult Missed(ModifiableValueArmorClass armor, bool flatFooted, bool touch) { return AttackResult.Miss; }
        // Its approach branch is an engine random call; a Free command in range returns at once natively.
        public static void NoApproach(UnitCommand command) { if (command.ShouldUnitApproach) throw new InvalidOperationException("approach"); }
        public static void NoParticles(Buff __instance) { }
        // Object.name is an engine call: the same native overload that takes the component's name receives the component's type name.
        public static ModifiableValue.Modifier Named(ModifiableValue stat, int value, GameLogicComponent source, ModifierDescriptor desc) { return (object)source == null ? stat.AddModifier(value, null, null, desc) : stat.AddModifier(value, source.Fact, source.GetType().Name, desc); }
        public static bool Fault(Exception ex) { Faults.Add(ex.GetType().Name + ": " + ex.Message + " " + ex.StackTrace); return false; }
        // The weapon rule's animation, projectiles, precision and log are not run: its native statistics and damage bundle are, on a confirmed critical.
        public static bool Strike(RuleAttackWithWeapon __instance)
        {
            Rulebook.Trigger(__instance.WeaponStats);
            WeaponBonus = __instance.WeaponStats.DamageDescription[0].Bonus; Struck.Add(__instance); Bonuses.Add(WeaponBonus);
            if (Rolling)
            {
                SetMember(__instance, "AttackRoll", Rulebook.Trigger(new RuleAttackRoll(__instance.Initiator, __instance.Target, __instance.WeaponStats, 0) { RuleAttackWithWeapon = __instance }));
                return false;
            }
            var roll = (RuleAttackRoll)FormatterServices.GetUninitializedObject(typeof(RuleAttackRoll));
            SetMember(roll, "IsCriticalConfirmed", CriticalStrike); SetMember(__instance, "AttackRoll", roll);
            var bundle = __instance.CreateDamage(true);
            var rule = Rulebook.Trigger(new RuleCalculateDamage(new RuleDealDamage(__instance.Initiator, __instance.Target, bundle) { AttackRoll = roll }));
            DamageTotal = rule.CalculatedDamage.Single().FinalValue;
            return false;
        }
    }

    // The native RuleSkillCheck.OnTrigger holds an engine random call and cannot be compiled here: this subclass reads the same stat and the
    // scripted die. Its modifiers, total, success and every handler stay native.
    sealed class ScriptedCheck : RuleSkillCheck
    {
        public ScriptedCheck(UnitEntityData unit, StatType stat, int dc) : base(unit, stat, dc) { }
        public override void OnTrigger(RulebookEventContext context)
        {
            ModifiableValue stat = Initiator.Stats.GetStat(StatType); var attribute = stat as ModifiableValueAttributeStat; int die = CockatriceStubs.Next();
            typeof(RuleSkillCheck).GetProperty("StatValue").GetSetMethod(true).Invoke(this, new object[] { attribute != null ? attribute.Bonus : stat.ModifiedValue });
            typeof(RuleSkillCheck).GetProperty("D20").GetSetMethod(true).Invoke(this, new object[] { (RulebookEvent.RollEntry)die });
        }
    }
    static RuleSkillCheck Scripted(UnitEntityData unit, StatType stat, int dc) { return new ScriptedCheck(unit, stat, dc); }
    static IEnumerable<Harmony12.CodeInstruction> ScriptedChecks(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (Harmony12.CodeInstruction instruction in instructions)
        {
            var made = instruction.operand as ConstructorInfo;
            if (made != null && made.DeclaringType == typeof(RuleSkillCheck)) { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierChassisProbe).GetMethod("Scripted", F); rerouted++; }
            yield return instruction;
        }
    }

    static Game cockatriceGame;
    static object cockatriceGraph;
    static BlueprintRace cockatriceRace;
    static Natives cockatriceNatives;
    static readonly List<UnitEntityData> field = new List<UnitEntityData>();
    static UnitEntityData ridden, ridingIt;
    static object cockatriceController;
    // The opportunity service forgets that it has told this session of a changed list. A build that never tells has nothing to forget, and fails by its counts.
    static void Undoubt() { var told = K("KingmakerMountedCombat.Integration.CavalierOpportunity").GetField("doubted", F); if (told != null) told.SetValue(null, null); }
    static MethodInfo Forced { get { return typeof(UnitCombatEngagementController).GetMethod("ForceAttackOfOpportunity", F); } }
    static MethodInfo ForcedPrefix { get { return K("KingmakerMountedCombat.Integration.MountedPatchController+PatchMethods").GetMethod("CavalierForcedOpportunityPrefix", F); } }
    // A new start of the product's patch policy, with Steal Glory's hook registered by the product's own PatchCavalier.
    static void GloryHook(Action<string> log)
    {
        GloryHookOff(); Invoke(K("KingmakerMountedCombat.Integration.CavalierPatchPolicy"), "Start", log, null);
        InvokeOn(cockatriceController, "PatchCavalier", "Steal Glory", typeof(UnitCombatEngagementController), "ForceAttackOfOpportunity", 0x06009354, new[] { typeof(UnitEntityData), typeof(UnitEntityData) }, "CavalierForcedOpportunityPrefix", null, null);
        // A build without the reads in native's loop has nothing to register there, and fails by what it then gets wrong.
        MethodInfo tick = typeof(UnitCombatEngagementController).GetMethod("Tick", F), loop = ForcedLoop; if (loop == null) return;
        Harmony12.HarmonyInstance.Create("somebody.takes.off").Unpatch(tick, loop); InvokeOn(cockatriceController, "PatchCavalier", "Steal Glory", typeof(UnitCombatEngagementController), "Tick", 0x0600934C, Type.EmptyTypes, null, null, "ForcedOpportunityTranspiler");
    }
    static MethodInfo ForcedLoop { get { return K("KingmakerMountedCombat.Integration.MountedPatchController+PatchMethods").GetMethod("ForcedOpportunityTranspiler", F); } }
    // Another mod's loop over that list, which starts at another place than native's first. The list stays whole.
    static int loopStart;
    public static int LoopStart() { return loopStart; }
    static IEnumerable<Harmony12.CodeInstruction> LoopFrom(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        var code = instructions.ToList(); int call = code.FindIndex(each => each.operand is MethodInfo && ((MethodInfo)each.operand).Name == "AttackOfOpportunity");
        // The start of a counted loop: zero, kept, and a jump to its condition.
        int first = Enumerable.Range(0, call - 2).Last(i => code[i].opcode == System.Reflection.Emit.OpCodes.Ldc_I4_0 && code[i + 1].opcode.Name.StartsWith("stloc") && code[i + 2].opcode.Name.StartsWith("br") && !code[i + 2].opcode.Name.StartsWith("brf") && !code[i + 2].opcode.Name.StartsWith("brt"));
        code[first].opcode = System.Reflection.Emit.OpCodes.Call; code[first].operand = typeof(CavalierChassisProbe).GetMethod("LoopStart", F); return code;
    }
    // Another mod's own call in native's loop, there before the product's reads are put in again: they no longer fit.
    public static bool TheirOpportunity(UnitCombatState state, UnitEntityData target, bool simulate) { return state.AttackOfOpportunity(target, simulate); }
    static IEnumerable<Harmony12.CodeInstruction> TheirLoop(IEnumerable<Harmony12.CodeInstruction> instructions)
    { foreach (var each in instructions) { if (each.operand is MethodInfo && ((MethodInfo)each.operand).Name == "AttackOfOpportunity") { each.opcode = System.Reflection.Emit.OpCodes.Call; each.operand = typeof(CavalierChassisProbe).GetMethod("TheirOpportunity", F); } yield return each; } }
    static void TheirLoopOn(bool on)
    {
        var mod = Harmony12.HarmonyInstance.Create("somebody.loops.too"); MethodInfo tick = typeof(UnitCombatEngagementController).GetMethod("Tick", F), theirs = typeof(CavalierChassisProbe).GetMethod("TheirLoop", F);
        if (on) mod.Patch(tick, null, null, new Harmony12.HarmonyMethod(theirs) { prioritiy = 800 }); else mod.Unpatch(tick, theirs);
    }
    // Another mod gives one unit one more opportunity on the same foe whenever native has given it one: inside native's own call, or by a command of its own that costs nothing.
    static UnitEntityData oneMore; static bool oneMoreFree;
    static void OneMore(UnitCombatState __instance, UnitEntityData target, bool simulate, bool __result)
    {
        if (!__result || simulate || oneMore == null || !ReferenceEquals(__instance.Unit, oneMore)) return;
        oneMore = null; if (oneMoreFree) __instance.Unit.Commands.Run(new UnitAttackOfOpportunity(target)); else __instance.AttackOfOpportunity(target);
    }
    // Another mod, under its own Harmony name, takes the hook off by name; and the hook comes back without any new start of the product.
    static void GloryHookOff() { Harmony12.HarmonyInstance.Create("somebody.takes.off").Unpatch(Forced, ForcedPrefix); }
    static void GloryHookBack() { ((Harmony12.HarmonyInstance)Get(cockatriceController, "harmony")).Patch(Forced, new Harmony12.HarmonyMethod(ForcedPrefix), null, null); }
    static int cockatriceUnits;

    static MethodInfo standIn;
    static string calledName;
    static int rerouted;
    static IEnumerable<Harmony12.CodeInstruction> Reroute(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (Harmony12.CodeInstruction instruction in instructions)
        {
            var called = instruction.operand as MethodInfo;
            if (called != null && called.Name == calledName && (typeof(Fact).IsAssignableFrom(called.DeclaringType) || typeof(ModifiableValue).IsAssignableFrom(called.DeclaringType) || called.DeclaringType == typeof(UnitCommand))) { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = standIn; rerouted++; }
            yield return instruction;
        }
    }
    static MethodBase Native(Type type, string name)
    {
        MethodInfo[] found = type.GetMethods(F).Where(m => m.Name == name).ToArray();
        if (found.Length != 1) throw new AmbiguousMatchException(type.Name + "." + name + " x" + found.Length + ": " + string.Join("; ", found.Select(m => m.ToString()).ToArray()));
        return found[0];
    }
    static void Field(object owner, string name, object value)
    {
        for (Type t = owner.GetType(); t != null; t = t.BaseType)
        {
            FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (f != null) { f.SetValue(owner, value); return; }
        }
        throw new MissingFieldException(owner.GetType().FullName, name);
    }
    static void Put(object owner, Type type, object value)
    {
        for (Type t = owner.GetType(); t != null; t = t.BaseType)
            foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)) if (f.FieldType == type) { f.SetValue(owner, value); return; }
        throw new MissingFieldException(owner.GetType().FullName, type.Name);
    }
    // A change of weapon as native schedules it, and its end as the native controller's own tick leaves it.
    static void Rearm(UnitEntityData unit) { cockatriceGame.HandsEquipmentController.ScheduleUpdate(unit); }
    static void Rearmed() { ((IList)Get(cockatriceGame.HandsEquipmentController, "m_UnitsToUpdate")).Clear(); }
    static void Clock(double seconds) { cockatriceGame.Player.GameTime = TimeSpan.FromDays(40) + TimeSpan.FromSeconds(seconds); }
    static void Reset()
    {
        foreach (UnitEntityData unit in field.ToArray())
            foreach (Fact fact in unit.Descriptor.Progression.Features.RawFacts.Concat(unit.Descriptor.Buffs.RawFacts).Concat(unit.Descriptor.Logic.RawFacts).ToArray()) if (fact.Active) fact.Deactivate();
        field.Clear(); ridden = ridingIt = null; CockatriceStubs.Reach.Clear(); CockatriceStubs.Party.Clear(); CockatriceStubs.Moving.Clear(); CockatriceStubs.Struck.Clear(); CockatriceStubs.Bonuses.Clear(); CockatriceStubs.Dice.Clear();
        CockatriceStubs.Side.Clear(); CockatriceStubs.Busy.Clear(); CockatriceStubs.Rolling = CockatriceStubs.TurnBased = false; CockatriceStubs.Refreshes = null; CockatriceStubs.Delta = 0; CockatriceStubs.Idle = 0;
        Invoke(K("KingmakerMountedCombat.Integration.CavalierOpportunity"), "Clear");
        cockatriceGame.State.Units.All.Clear();
        var queue = cockatriceGame.CombatEngagementController;
        ((IList)Get(queue, "m_ForceAttackOfOpportunity")).Clear(); Rearmed();
        Clock(0);
    }
    static UnitEntityData Actor(string id, bool party, int cavalier, int charisma, params int[] orderLevels)
    {
        UnitDescriptor d = Unit(cockatriceRace, false, cavalier > 0 ? (BlueprintCharacterClass)Get(cockatriceGraph, "Class") : null, cavalier);
        UnitEntityData unit = Entity(d, id + "-" + (++cockatriceUnits));
        d.Progression.Features.RawFacts.Clear();
        Put(d, typeof(BuffCollection), new BuffCollection(d)); Put(d, typeof(UnitState), new UnitState(d)); Put(d, typeof(CharacterStats), new CharacterStats(d));
        Put(d, typeof(UnitPartsManager), new UnitPartsManager(d)); Put(d, typeof(AbilityCollection), new AbilityCollection(d)); Put(d, typeof(UnitAbilityResourceCollection), new UnitAbilityResourceCollection(d));
        Put(d, typeof(BlueprintFaction), New<BlueprintFaction>("Faction")); SetMember(d, "Blueprint", New<BlueprintUnit>("Unit")); d.Stats.BaseAttackBonus.BaseValue = 10; d.Stats.Charisma.BaseValue = charisma;
        foreach (ModifiableValue stat in new ModifiableValue[] { d.Stats.Strength, d.Stats.Dexterity, d.Stats.Constitution, d.Stats.Intelligence, d.Stats.Wisdom }) stat.BaseValue = 10;
        Put(unit, typeof(UnitCombatState), new UnitCombatState(unit));
        Put(unit, typeof(UnitCommands), new UnitCommands(unit));
        typeof(Kingmaker.EntitySystem.EntityDataBase).GetProperty("View", F).GetSetMethod(true).Invoke(unit, new object[] { CockatriceStubs.View });
        typeof(UnitCombatState).GetField("m_InCombat", F).SetValue(unit.CombatState, true);
        unit.CombatState.AttackOfOpportunityCount = 3;
        if (party) CockatriceStubs.Party.Add(unit); CockatriceStubs.Side[unit] = party ? 1 : 2;
        field.Add(unit); cockatriceGame.State.Units.All.Add(unit);
        foreach (int level in orderLevels) d.Progression.Features.AddFeature(CockatriceFeature(cockatriceGraph, level));
        return unit;
    }
    // Reach both ways in the stub, and the native engagement registration as the controller's own refresh makes it.
    static void Reaches(UnitEntityData unit, UnitEntityData target, bool on)
    {
        string key = unit.UniqueId + ">" + target.UniqueId;
        if (on) { CockatriceStubs.Reach.Add(key); unit.CombatState.Engage(target); } else CockatriceStubs.Reach.Remove(key);
    }
    static ItemEntityWeapon Arm(AttackType kind)
    {
        var type = New<BlueprintWeaponType>(null); Field(type, "m_CriticalRollEdge", 20); Field(type, "m_CriticalModifier", DamageCriticalModifierType.X2); Field(type, "m_AttackType", kind);
        Field(type, "m_DamageType", new DamageTypeDescription { Type = DamageType.Physical }); Field(type, "m_BaseDamage", new DiceFormula(1, DiceType.One));
        var blueprint = New<BlueprintItemWeapon>(null); Field(blueprint, "m_Type", type); Field(blueprint, "m_Size", Size.Medium);
        var weapon = (ItemEntityWeapon)FormatterServices.GetUninitializedObject(typeof(ItemEntityWeapon)); Field(weapon, "m_Blueprint", blueprint);
        return weapon;
    }
    static RuleAttackRoll Roll(UnitEntityData attacker, UnitEntityData target, AttackType kind, Action<RuleAttackRoll> shape, params int[] dice)
    {
        var stats = new RuleCalculateWeaponStats(attacker, Arm(kind)); typeof(RulebookEvent).GetField("m_Triggered", F).SetValue(stats, true);
        var roll = new RuleAttackRoll(attacker, target, stats, 0);
        var attack = new RuleAttackWithWeapon(attacker, target, stats.Weapon, 0); roll.RuleAttackWithWeapon = attack; SetMember(attack, "AttackRoll", roll);
        if (shape != null) shape(roll);
        foreach (int die in dice) CockatriceStubs.Dice.Enqueue(die);
        Rulebook.Trigger(roll);
        if (CockatriceStubs.Dice.Count != 0) throw new InvalidOperationException("a scripted die was not rolled");
        return roll;
    }
    static int Bonus(UnitEntityData attacker, UnitEntityData target, AttackType kind) { return Roll(attacker, target, kind, null, 2).AttackBonus - 10; }
    static int Damage(UnitEntityData attacker, UnitEntityData target, AttackType kind, bool critical)
    {
        CockatriceStubs.CriticalStrike = critical;
        Rulebook.Trigger(new RuleAttackWithWeapon(attacker, target, Arm(kind), 0) { Maximized = true });
        return CockatriceStubs.WeaponBonus;
    }
    static List<UnitEntityData> Queue()
    {
        var pairs = (IList)Get(cockatriceGame.CombatEngagementController, "m_ForceAttackOfOpportunity");
        return pairs.Cast<object>().Select(pair => (UnitEntityData)Get(pair, "Attacker")).ToList();
    }
    // What native will work off from its list: without the pairs the product only shows there until then.
    static List<UnitEntityData> Owed()
    {
        var owed = Queue(); foreach (object pair in (IEnumerable)K("KingmakerMountedCombat.Integration.CavalierOpportunity").GetField("standing", F).GetValue(null)) owed.Remove((UnitEntityData)Get(Get(pair, "Value"), "Attacker"));
        return owed;
    }
    static Feature Give(UnitEntityData unit, string name, GameLogicComponent part, Action<BlueprintFeature> bind)
    {
        var feature = New<BlueprintFeature>(name); feature.Ranks = 1; feature.ComponentsArray = new BlueprintComponent[] { part };
        if (bind != null) bind(feature);
        return unit.Descriptor.Progression.Features.AddFeature(feature);
    }

    public static int RunCockatrice(Assembly product)
    {
        return CockatriceWorld(product, "COCKATRICE RULES", (mark, reroute) => { CockatriceChallenge(mark); CockatriceNested(mark); CockatriceFeat(); CockatriceDemoralize(); CockatriceGlory(); CockatriceTriumph(); });
    }
    // One fight on the native controllers for the given cases (the Order of the Shroud's gate runs its own in it). They receive the
    // Challenge mark and the rewriting of a native or product method's one engine call.
    // What the product told its log during the cases.
    static readonly List<string> cockatriceReported = new List<string>();
    static int CockatriceWorld(Assembly product, string title, Action<BlueprintBuff, Action<MethodBase, string, string>> cases)
    {
        CockatriceStart(product);
        Type service = K("KingmakerMountedCombat.Integration.CavalierChallengeService"), patches = K("KingmakerMountedCombat.Integration.MountedPatchController+PatchMethods");
        var harmony = Harmony12.HarmonyInstance.Create("kmc.test.cavalier.cockatrice");
        Action<MethodBase, string> stub = (method, name) =>
        {
            if (method == null) throw new MissingMethodException(name);
            try { harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CockatriceStubs).GetMethod(name, F)), null, null); }
            catch (Exception error) { throw new InvalidOperationException("the stub of " + method.DeclaringType.Name + "." + method.Name + " could not be installed", error); }
        };
        // A native method whose own body calls the engine cannot be compiled here, so it cannot be patched: its callers' call of it is
        // rewritten to the stand-in, the rest of each caller stays native.
        Action<MethodBase, string, string> reroute = (caller, called, name) =>
        {
            calledName = called; standIn = typeof(CockatriceStubs).GetMethod(name, F); rerouted = 0;
            harmony.Patch(caller, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("Reroute", F)));
            if (rerouted != (called == "TickApproaching" ? 2 : 1)) throw new InvalidOperationException(caller + " calls " + called + " " + rerouted + " times");
        };
        // Game's construction reaches the engine: its constructor body is skipped, then the prepared instance is installed.
        stub(typeof(Game).GetConstructor(F & ~BindingFlags.Static, null, Type.EmptyTypes, null), "Skip");
        FieldInfo instance = typeof(Game).GetField("s_Instance", F);
        object held = instance.GetValue(null);
        BlueprintBuff mark = null;
        var reported = cockatriceReported; reported.Clear();
        try
        {
            cockatriceGame = (Game)FormatterServices.GetUninitializedObject(typeof(Game));
            SetMember(cockatriceGame, "Rulebook", new Rulebook());
            var player = (Player)FormatterServices.GetUninitializedObject(typeof(Player));
            Put(player, typeof(GameDifficulty), FormatterServices.GetUninitializedObject(typeof(GameDifficulty)));
            object state = FormatterServices.GetUninitializedObject(typeof(Game).GetField("State", F).FieldType);
            SetMember(state, "PlayerState", player);
            SetMember(state, "Units", new Kingmaker.EntitySystem.EntityPool<UnitEntityData>());
            SetMember(cockatriceGame, "State", state);
            SetMember(cockatriceGame, "TimeController", FormatterServices.GetUninitializedObject(typeof(TimeController)));
            instance.SetValue(null, cockatriceGame);
            SetMember(cockatriceGame, "CombatEngagementController", new UnitCombatEngagementController());
            SetMember(cockatriceGame, "ProjectileController", new Kingmaker.Controllers.Projectiles.ProjectileController());
            SetMember(cockatriceGame, "HandsEquipmentController", new Kingmaker.Controllers.Units.UnitHandEquipmentController());
            CockatriceStubs.Root = New<BlueprintRoot>("BlueprintRoot");
            CockatriceStubs.View = (UnitEntityView)NewNative(typeof(UnitEntityView), null);

            Type entity = typeof(UnitEntityData), reach = typeof(UnitEngagementExtension), difficulty = typeof(GameDifficulty), facts = typeof(Fact);
            stub(Native(typeof(Game), "get_BlueprintRoot"), "RootOf");
            stub(typeof(RulebookEvent.Dice).GetMethods(F).Single(m => m.Name == "D" && m.GetParameters().Length == 1), "Die");
            stub(Native(typeof(RuleCheckTargetFlatFooted), "OnTrigger"), "Skip");
            stub(typeof(UnitPartConcealment).GetMethods(F).Single(m => m.Name == "Calculate"), "Concealed");
            stub(Native(typeof(UnitCombatState), "get_IsFlanked"), "False");
            stub(Native(difficulty, "get_CritsOnParty"), "Crits"); stub(Native(difficulty, "get_StatsAdjustmentsType"), "Adjust"); stub(Native(difficulty, "get_TrueDeath"), "True");
            stub(Native(typeof(UnitEntityView), "get_IsGetUp"), "False"); stub(Native(entity, "get_IsPlayerFaction"), "False");
            stub(typeof(UnitDescriptor).GetMethod("ToString"), "Words"); stub(typeof(UnitCommand).GetMethod("ToString"), "Words"); stub(Native(typeof(UnitDescriptor), "get_IsPlayerFaction"), "False"); stub(Native(entity, "get_IsPlayersEnemy"), "Player"); stub(Native(entity, "IsEnemy"), "Enemy"); stub(Native(entity, "get_HasMotionThisTick"), "Motion");
            stub(Native(typeof(Kingmaker.EntitySystem.EntityDataBase), "get_IsInGame"), "True");
            stub(Native(reach, "IsEngage"), "Reaches"); stub(Native(reach, "GetThreatHand"), "Threat"); stub(Native(typeof(UnitState), "get_CanAct"), "Acts");
            stub(Native(typeof(UnitState), "UpdateStatusEffect"), "Skip");
            stub(typeof(UnitGroupMemory).GetMethod("Contains", new[] { entity }), "True"); stub(Native(entity, "get_Memory"), "MemoryOf"); harmony.Patch(Native(typeof(UnitCombatEngagementController), "TickUnit"), new Harmony12.HarmonyMethod(patches.GetMethod("EngagementRefreshingPrefix", F)), new Harmony12.HarmonyMethod(patches.GetMethod("EngagementRefreshedPostfix", F)), null); stub(Native(typeof(UnitCombatEngagementController), "TickUnit"), "Refresh"); harmony.Patch(typeof(UnitCombatState).GetMethod("AttackOfOpportunity", F), null, new Harmony12.HarmonyMethod(patches.GetMethod("OpportunityRequestPostfix", F)), null); stub(typeof(TimeController).GetProperty("GameDeltaTime", F).GetGetMethod(), "Elapsed"); stub(Native(entity, "get_AreHandsBusyWithAnimation"), "HandsBusy");
            stub(Native(typeof(Game), "get_IsPaused"), "False"); stub(Native(typeof(UnitCommand), "get_IsUnitEnoughClose"), "True"); stub(Native(typeof(UnitCommand), "TurnToTarget"), "Skip"); stub(Native(typeof(UnitAttackOfOpportunity), "OnRun"), "Skip");
            stub(Native(typeof(Kingmaker.Controllers.Units.UnitStealthExtension), "InStealthFor"), "False"); stub(Native(entity, "CanAttack"), "True"); stub(Native(entity, "UpdateGroup"), "Skip"); stub(Native(typeof(UnitEntityView), "HideOffWeapon"), "Skip");
            stub(Native(typeof(TurnBased.Controllers.CombatController), "IsInTurnBasedCombat"), "Mode");
            reroute(facts.GetConstructor(F & ~BindingFlags.Static, null, new[] { typeof(BlueprintFact), facts }, null), "InitializeLogicInternal", "Components");
            foreach (Type by in new[] { facts, typeof(BlueprintFact) }) reroute(typeof(FactCollection).GetMethod("RemoveFact", F, null, new[] { by }, null), "Dispose", "Disposed");
            reroute(Native(typeof(RuleAttackRoll), "OnTrigger"), "SelectMissReason", "Missed");
            reroute(Native(typeof(Kingmaker.Controllers.Units.UnitActionController), "TickCommand"), "TickApproaching", "NoApproach");
            reroute(Native(typeof(Buff), "Activate"), "SpawnParticleEffect", "NoParticles");
            foreach (Type stat in new[] { typeof(ModifiableValueArmorClass), typeof(ModifiableValueInitiative) }) reroute(Native(stat, "UpdateInternalModifiers"), "AddModifier", "Named");
            foreach (MethodBase caller in new[] { "CavalierSoleThreatDamage", "CavalierBraggartBonus", "CavalierTriumphBonus", "CavalierChallengeBonus" }.Select(name => K("KingmakerMountedCombat.Integration." + name)).SelectMany(type => type.GetMethods(F | BindingFlags.DeclaredOnly))
                .Where(m => m.Name.Contains("<OnTurnOn>") || m.Name == "OnEventAboutToTrigger" && m.GetParameters()[0].ParameterType != typeof(RuleApplyBuff) && m.GetParameters()[0].ParameterType != typeof(RuleCalculateAC) &&
                    (m.DeclaringType.Name != "CavalierTriumphBonus" ? m.GetParameters()[0].ParameterType != typeof(RuleSkillCheck) : m.GetParameters()[0].ParameterType == typeof(RuleSkillCheck))))
                reroute(caller, "AddModifier", "Named");
            // The native log writes through the engine: exceptions are collected and fail the run, the rest is dropped.
            foreach (MethodInfo log in Type.GetType("UberDebug, Assembly-CSharp-firstpass", true).GetMethods(BindingFlags.Static | BindingFlags.Public).Where(m => m.ReturnType == typeof(void)))
                stub(log, log.GetParameters().Any(p => p.Name == "ex") ? "Fault" : "Skip");
            stub(typeof(RuleAttackWithWeapon).GetMethod("OnTrigger", F), "Strike");
            // The product's own two hooks on the native methods it names.
            harmony.Patch(typeof(Demoralize).GetMethod("RunAction", F), null, new Harmony12.HarmonyMethod(patches.GetMethod("CavalierDemoralizePostfix", F)), new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("ScriptedChecks", F)));
            // The one on the forced opportunity as production registers it, with the watch that asks whether it still stands.
            cockatriceController = FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Integration.MountedPatchController")); Field(cockatriceController, "harmony", harmony); GloryHook(reported.Add);
            harmony.Patch(typeof(UnitCombatEngagementController).GetMethod("Tick", F), new Harmony12.HarmonyMethod(patches.GetMethod("EngagementTickPrefix", F)), new Harmony12.HarmonyMethod(patches.GetMethod("EngagementTickPostfix", F)), null);
            Check(ForcedLoop != null, "KI09B3 the product reads native's forced requests where native works them off");
            harmony.Patch(typeof(UnitCommand).GetMethod("Start", F), new Harmony12.HarmonyMethod(patches.GetMethod("CommandStartPrefix", F)), null, null);
            harmony.Patch(typeof(UnitCommands).GetMethods(F).Single(m => m.Name == "Run" && m.GetParameters().Length == 3), new Harmony12.HarmonyMethod(patches.GetMethod("InternalRunPrefix", F)), null, null);
            harmony.Patch(typeof(UnitUseAbility).GetMethod("OnAction", F), new Harmony12.HarmonyMethod(typeof(CockatriceStubs).GetMethod("Cast", F)), new Harmony12.HarmonyMethod(patches.GetMethod("NativeAbilityActionPostfix", F)), null);
            var blade = Arm(AttackType.Melee); Field(CockatriceStubs.Hand, "m_Item", blade); Field(CockatriceStubs.Hand, "m_Active", true);

            cockatriceNatives = NativeLibrary();
            cockatriceGraph = Register(cockatriceNatives.ById, cockatriceNatives.All);
            cockatriceRace = cockatriceNatives.Human;
            mark = (BlueprintBuff)Get(cockatriceGraph, "ChallengeMark");
            var reader = typeof(CavalierChassisProbe).GetMethod("GraphReader", F).MakeGenericMethod(cockatriceGraph.GetType()).Invoke(null, new[] { cockatriceGraph });
            var session = new object();
            Invoke(service, "Start", new object[] { new Action<string>(reported.Add), reader, new Func<object>(() => session), new Func<IEnumerable<UnitEntityData>>(() => field), new Action<Buff>(b => b.Remove()) });
            K("KingmakerMountedCombat.Integration.CavalierCockatrice").GetField("MountOf", F).SetValue(null, (Func<UnitEntityData, UnitEntityData>)(unit => ReferenceEquals(unit, ridingIt) ? ridden : null));
            cases(mark, reroute);
            Check(CockatriceStubs.Faults.Count == 0 && reported.Count == 0, "C05C no native or product handler faulted in any case");
        }
        catch (Exception error) { Check(false, "C05C the rule probe stopped: " + error); }
        finally
        {
            foreach (string fault in CockatriceStubs.Faults.Concat(reported).Take(5)) Console.WriteLine("    FAULT " + fault);
            Reset();
            K("KingmakerMountedCombat.Integration.CavalierCockatrice").GetField("MountOf", F).SetValue(null, null);
            if (mark != null) Invoke(service, "Stop", mark);
            harmony.UnpatchAll("kmc.test.cavalier.cockatrice"); instance.SetValue(null, held);
        }
        Console.WriteLine("CAVALIER " + title + " PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }

    static void CockatriceChallenge(BlueprintBuff mark)
    {
        Type service = K("KingmakerMountedCombat.Integration.CavalierChallengeService");
        Func<UnitEntityData, UnitEntityData, Buff> challenge = (caster, on) => on.Descriptor.AddBuff(mark, new MechanicsContext(caster, caster.Descriptor, mark), null);
        foreach (int level in new[] { 1, 3, 4, 8, 15, 16, 20 })
        {
            Reset();
            var alone = Actor("rider", true, level, 10, 1); var foe = Actor("foe", false, 0, 10); Reaches(alone, foe, true);
            int b = 1 + level / 4;
            Check(Damage(alone, foe, AttackType.Melee, false) == 0, "C05C-1 level " + level + " nothing before the Challenge");
            challenge(alone, foe);
            int plain = Damage(alone, foe, AttackType.Melee, false), ordinary = CockatriceStubs.DamageTotal, critical = Damage(alone, foe, AttackType.Melee, true);
            Check(plain == b && ordinary == 1 + b && critical == b && CockatriceStubs.DamageTotal == 2 * (1 + b), "C05C-1 level " + level + " sole threat: +" + b + " in the native weapon damage, doubled by a x2 critical hit");
            Check(Damage(alone, foe, AttackType.Ranged, false) == 0 && (int)alone.Descriptor.Stats.AdditionalDamage == 0, "C05C-1 level " + level + " nothing on a ranged attack, and nothing outlives the strike");
        }
        Reset();
        var rider = Actor("rider", true, 8, 10, 1); var target = Actor("mark", false, 0, 10); var other = Actor("other", false, 0, 10);
        var mount = Actor("mount", true, 0, 10); var ally = Actor("ally", true, 0, 10); var foreign = Actor("other rider's mount", true, 0, 10); var stranger = Actor("third party", false, 0, 10); CockatriceStubs.Side[stranger] = 3;
        ridingIt = rider; ridden = mount;
        Reaches(rider, target, true); Reaches(rider, other, true);
        challenge(rider, target);
        Check(Damage(rider, target, AttackType.Melee, false) == 3 && Damage(rider, other, AttackType.Melee, false) == 0, "C05C-1 rider alone: +3 against the mark, nothing against another foe in reach");
        Reaches(mount, target, true);
        Check(Damage(rider, target, AttackType.Melee, false) == 3, "C05C-1 his own current mount threatening the mark is ignored");
        ridden = null;
        Check(Damage(rider, target, AttackType.Melee, false) == 0, "C05C-1 the same animal counts once he is not riding it");
        ridden = mount;
        Check(Damage(ally, target, AttackType.Melee, false) == 0 && Damage(mount, target, AttackType.Melee, false) == 0, "C05C-1 nobody else receives the bonus, the mount included");
        foreach (var third in new[] { new { unit = ally, name = "a threatening ally" }, new { unit = foreign, name = "another rider's mount" }, new { unit = stranger, name = "a hostile third party" } })
        {
            Reaches(third.unit, target, true); int with = Damage(rider, target, AttackType.Melee, false);
            Reaches(third.unit, target, false); int without = Damage(rider, target, AttackType.Melee, false);
            Check(with == 0 && without == 3, "C05C-1 " + third.name + " within threat ends the bonus, and near without threatening restores it");
        }
        CockatriceStubs.Reach.Add(other.UniqueId + ">" + target.UniqueId);
        Check(Damage(rider, target, AttackType.Melee, false) == 3, "C05C-1 the mark's own armed companion beside it does not threaten it");
        other.CombatState.Engage(target);
        Check(Damage(rider, target, AttackType.Melee, false) == 3, "C05C-1 not even while native has it registered as engaging the mark: only hostile units threaten it");
        CockatriceStubs.Reach.Remove(other.UniqueId + ">" + target.UniqueId);
        Reaches(stranger, target, true); int hostile = Damage(rider, target, AttackType.Melee, false); CockatriceStubs.Side[stranger] = CockatriceStubs.Side[target];
        int turned = Damage(rider, target, AttackType.Melee, false); CockatriceStubs.Side[stranger] = 3;
        Check(hostile == 0 && turned == 3 && stranger.CombatState.IsEngage(target) && Damage(rider, target, AttackType.Melee, false) == 0, "C05C-1 a third party that goes over to the mark's side (Dominate Person), still in reach and still registered, no longer denies the bonus; hostile again, it does");
        Reaches(stranger, target, false);
        Reaches(ally, target, true);
        foreach (string how in new[] { "unconscious", "unable to attack", "out of the combat" })
        {
            if (how == "unconscious") ally.Descriptor.State.LifeState = UnitLifeState.Unconscious;
            else if (how == "unable to attack") ally.Descriptor.State.AddCondition(UnitCondition.CanNotAttack); else typeof(UnitCombatState).GetField("m_InCombat", F).SetValue(ally.CombatState, false);
            int while_ = Damage(rider, target, AttackType.Melee, false);
            ally.Descriptor.State.LifeState = UnitLifeState.Conscious; ally.Descriptor.State.RemoveConditionAll(UnitCondition.CanNotAttack); typeof(UnitCombatState).GetField("m_InCombat", F).SetValue(ally.CombatState, true);
            Check(while_ == 3 && Damage(rider, target, AttackType.Melee, false) == 0, "C05C-1 an ally " + how + " threatens nothing");
        }
        Reaches(ally, target, false); Reaches(rider, target, false);
        Check(Damage(rider, target, AttackType.Melee, false) == 0, "C05C-1 nothing while the Cavalier himself does not threaten the mark");
        Reaches(rider, target, true);
        foreach (int morale in new[] { 2, 3, 5 })
        {
            var existing = rider.Descriptor.Stats.AdditionalDamage.AddModifier(morale, (Fact)null, "existing", ModifierDescriptor.Morale);
            Check(Damage(rider, target, AttackType.Melee, false) == Math.Max(3, morale) && (int)rider.Descriptor.Stats.AdditionalDamage == morale, "C05C-1 with a +" + morale + " morale bonus already there the native stat gives +" + Math.Max(3, morale) + ", never the sum");
            existing.Remove();
        }
        Invoke(service, "EndOwn", rider, mark, Enum.Parse(K("KingmakerMountedCombat.Domain.CavalierChallengeLedger").GetNestedType("CloseReason", F), "CombatEnded"));
        Check(Damage(rider, target, AttackType.Melee, false) == 0, "C05C-1 nothing once the Challenge has ended");
    }

    // What native Bashing Finish does: another weapon attack from the completion of the first, before the first one's temporary modifiers go.
    // Linked: with that first one as its reason, as native gives it. Times: how many follow one another.
    sealed class NestedStrike : Kingmaker.PubSubSystem.IInitiatorRulebookHandler<RuleAttackWithWeapon>
    {
        public UnitEntityData Attacker, Other; public bool Linked; public int Times = 1;
        public UnitEntityData GetSubscribingUnit() { return Attacker; }
        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }
        public void OnEventDidTrigger(RuleAttackWithWeapon evt) { if (Times-- <= 0) return; var next = new RuleAttackWithWeapon(Attacker, Other, Arm(AttackType.Melee), 0) { Maximized = true }; if (Linked) next.Reason = evt; Rulebook.Trigger(next); }
    }
    // What an attacker's own trigger does when his attack has rolled (Dispelling Attack, Outflank): after the handlers that watch every attack.
    sealed class AfterHisRoll : Kingmaker.PubSubSystem.IInitiatorRulebookHandler<RuleAttackRoll>
    {
        public UnitEntityData Attacker; public Action Does;
        public UnitEntityData GetSubscribingUnit() { return Attacker; }
        public void OnEventAboutToTrigger(RuleAttackRoll evt) { }
        public void OnEventDidTrigger(RuleAttackRoll evt) { Does(); }
    }
    // How the lab's observers follow the term: at the completion of the weapon statistics.
    sealed class TermsObserver : Kingmaker.PubSubSystem.IGlobalRulebookHandler<RuleCalculateWeaponStats>
    {
        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt) { }
        public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { Invoke(K("KingmakerMountedCombat.Diagnostics.CavalierDamageTerms"), "Observe", evt); }
    }
    static void CockatriceNested(BlueprintBuff mark)
    {
        foreach (bool order in new[] { false, true })
        {
            Reset(); var rider = order ? Actor("rider", true, 12, 10, 1) : Actor("rider", true, 12, 10); var target = Actor("mark", false, 0, 10); var other = Actor("other", false, 0, 10);
            rider.Descriptor.Progression.Features.AddFeature((BlueprintFeature)Get(cockatriceGraph, "Challenge"));
            rider.Descriptor.Stats.AdditionalDamage.AddModifier(1, (Fact)null, "existing", ModifierDescriptor.Morale);
            Reaches(rider, target, true); Reaches(rider, other, true); target.Descriptor.AddBuff(mark, new MechanicsContext(rider, rider.Descriptor, mark), null);
            CockatriceStubs.Struck.Clear(); using (Kingmaker.PubSubSystem.EventBus.Subscribe(new TermsObserver())) { Damage(rider, target, AttackType.Melee, false); Damage(rider, other, AttackType.Melee, false); }
            Func<RuleAttackWithWeapon, string> terms = attack => string.Join(",", ((IEnumerable<ModifiableValue.Modifier>)Invoke(K("KingmakerMountedCombat.Diagnostics.CavalierDamageTerms"), "Of", attack))
                .Where(m => m.Source != null && ReferenceEquals(m.Source.Blueprint, Get(cockatriceGraph, "Challenge"))).Select(m => m.ModValue + " " + m.ModDescriptor).ToArray());
            Check(terms(CockatriceStubs.Struck[0]) == "12 UntypedStackable" && terms(CockatriceStubs.Struck[1]) == "" && (int)rider.Descriptor.Stats.AdditionalDamage == 1,
                "C02A-2 the lab's observers still read the Challenge's own term of the attack on the mark, and none of another, after the stat is clean again");
            foreach (bool toMark in new[] { false, true })
            {
                var nested = new NestedStrike { Attacker = rider, Other = toMark ? target : other }; CockatriceStubs.Bonuses.Clear();
                using (Kingmaker.PubSubSystem.EventBus.Subscribe(nested)) Damage(rider, target, AttackType.Melee, true);
                int full = order ? 12 + 4 : 12 + 1;
                Check(CockatriceStubs.Bonuses.SequenceEqual(new[] { full, toMark ? full : 1 }), (order ? "C05C-1 the order's morale bonus and" : "C02A-2") + " the Challenge's +12 stay in the attack on the mark: an attack nested in its completion against " +
                    (toMark ? "the mark has its own" : "another foe has only the +1 morale that was there") + " (" + string.Join(",", CockatriceStubs.Bonuses.Select(b => b.ToString()).ToArray()) + ")");
            }
        }
    }

    static void CockatriceFeat()
    {
        Type order = K("KingmakerMountedCombat.Integration.CavalierCockatriceBlueprints");
        var feat = (BlueprintFeature)cockatriceNatives.ById[(string)Get(order, "DazzlingDisplayGuid")]; var native = (BlueprintAbility)cockatriceNatives.ById[(string)Get(order, "DazzlingDisplayActionGuid")];
        BlueprintFeature braggart = CockatriceFeature(cockatriceGraph, 2); var display = (BlueprintAbility)Part<AddFacts>(braggart).Facts.Single();
        Func<UnitEntityData, int> copies = unit => unit.Descriptor.Progression.Features.RawFacts.Count(f => ReferenceEquals(f.Blueprint, feat));
        Func<UnitEntityData, BlueprintAbility, bool> has = (unit, ability) => unit.Descriptor.Abilities.HasFact(ability);

        Reset(); var braggartOnly = Actor("braggart", true, 2, 14); FeatureCollection features = braggartOnly.Descriptor.Progression.Features;
        features.AddFeature(braggart);
        Check(copies(braggartOnly) == 1 && has(braggartOnly, native) && has(braggartOnly, display), "C05C-1 Braggart gives the real feat (it meets later prerequisites), its native ability and the Cavalier's own form");
        features.RemoveFact(braggart);
        Check(copies(braggartOnly) == 0 && !has(braggartOnly, native) && !has(braggartOnly, display), "C05C-1 removing Braggart removes everything it supplied");

        Reset(); var known = Actor("known", true, 2, 14); features = known.Descriptor.Progression.Features;
        Feature own = features.AddFeature(feat); own.Source = cockatriceNatives.CombatPick;
        features.AddFeature(braggart);
        Check(copies(known) == 1 && ReferenceEquals(features.GetFact(feat), own) && ReferenceEquals(own.Source, cockatriceNatives.CombatPick) && has(known, display), "C05C-1 a feat already known is left as it is");
        features.RemoveFact(braggart);
        Check(ReferenceEquals(features.GetFact(feat), own) && own.Active && has(known, native) && !has(known, display), "C05C-1 an independently known feat survives the removal of Braggart, with its native ability");
        // The defect avoided: the same order through native AddFacts.
        var trap = New<AddFacts>("$Trap"); trap.Facts = new BlueprintUnitFact[] { feat };
        Feature taken = Give(known, "native AddFacts of a known feat", trap, null); features.RemoveFact(taken);
        Check(copies(known) == 0, "C05C-1 control: native AddFacts on a known rank 1 feat does take the owner's copy with it");

        Reset(); var later = Actor("later", true, 2, 14); features = later.Descriptor.Progression.Features;
        features.AddFeature(braggart); Feature pick = features.AddFeature(feat); pick.Source = cockatriceNatives.CombatPick;
        features.RemoveFact(braggart);
        Check(copies(later) == 1 && pick.Active && has(later, native), "C05C-1 a class feature or pick that takes over the supplied copy later keeps it when Braggart goes");

        Reset(); var shared = Actor("shared", true, 2, 14); features = shared.Descriptor.Progression.Features;
        features.AddFeature(braggart); var grant = New<AddFacts>("$Other"); grant.Facts = new BlueprintUnitFact[] { feat };
        Feature source = Give(shared, "another source", grant, null);
        features.RemoveFact(source);
        Check(copies(shared) == 1 && has(shared, native), "C05C-1 another source that takes the shared copy away leaves Braggart's feat standing");
        source = Give(shared, "another source again", grant, null); features.RemoveFact(braggart);
        Check(copies(shared) == 1 && ((Feature)features.GetFact(feat)).Source == null, "C05C-1 removing Braggart leaves the copy to another active source");
        features.RemoveFact(source);
        Check(copies(shared) == 0 && !has(shared, native), "C05C-1 and the last source takes it away");

        Reset(); var loaded = Actor("loaded", true, 2, 14); features = loaded.Descriptor.Progression.Features;
        Feature fact = features.AddFeature(braggart); fact.TurnOff(false); fact.TurnOn(); fact.TurnOff(false); fact.TurnOn();
        Check(copies(loaded) == 1 && loaded.Descriptor.Abilities.RawFacts.Count == 2, "C05C-1 a load or area change adds no second copy");
    }

    static void CockatriceDemoralize()
    {
        Type order = K("KingmakerMountedCombat.Integration.CavalierCockatriceBlueprints");
        var shaken = (BlueprintBuff)cockatriceNatives.ById[(string)Get(order, "ShakenGuid")];
        BlueprintFeature braggart = CockatriceFeature(cockatriceGraph, 2); var display = (BlueprintAbility)Part<AddFacts>(braggart).Facts.Single();
        var record = (BlueprintBuff)Get(braggart.ComponentsArray[2], "Demoralized");
        ActionList action = Part<AbilityEffectRunAction>(display).Actions;
        // The genuine native Demoralize action: 10 + level 0 + Wisdom 0, the Intimidate check on the scripted die.
        Action<UnitEntityData, UnitEntityData, int> demoralize = (by, on, die) =>
        {
            CockatriceStubs.Dice.Enqueue(die);
            using (new MechanicsContext(by, by.Descriptor, display).GetDataScope(on)) ((Demoralize)action.Actions.Single()).RunAction();
        };
        Action<UnitEntityData, UnitEntityData, int> frighten = (by, on, rounds) => on.Descriptor.AddBuff(shaken, new MechanicsContext(by, by.Descriptor, New<BlueprintAbility>("Doom")), rounds.Rounds().Seconds);
        Action<UnitEntityData, double> at = (unit, seconds) => { Clock(seconds); unit.Descriptor.Buffs.Tick(); };
        Action fresh = () => Reset();

        fresh(); var rider = Actor("rider", true, 2, 10, 2); var foe = Actor("foe", false, 0, 10); var ally = Actor("ally", true, 0, 10);
        Check(Bonus(rider, foe, AttackType.Melee) == 0, "C05C-1 nothing against a foe that is not demoralized");
        demoralize(rider, foe, 9);
        Check(!foe.Descriptor.Buffs.HasFact(shaken) && !foe.Descriptor.Buffs.HasFact(record) && Bonus(rider, foe, AttackType.Melee) == 0, "C05C-1 a failed check demoralizes nobody");
        demoralize(rider, foe, 10);
        Check(foe.Descriptor.Buffs.HasFact(shaken) && Bonus(rider, foe, AttackType.Melee) == 2 && Bonus(rider, foe, AttackType.Ranged) == 0 && Bonus(ally, foe, AttackType.Melee) == 0,
            "C05C-1 a demoralized foe: +2 on the Cavalier's melee attack rolls, not on ranged ones and not for an ally");
        var morale = rider.Descriptor.Stats.AdditionalAttackBonus.AddModifier(1, (Fact)null, "existing", ModifierDescriptor.Morale);
        Check(Bonus(rider, foe, AttackType.Melee) == 2, "C05C-1 with a +1 morale bonus already there the total is +2, not +3"); morale.Remove();
        at(foe, 5.9); Check(Bonus(rider, foe, AttackType.Melee) == 2, "C05C-1 it lasts the demoralization's round");
        at(foe, 6); Check(foe.Descriptor.Buffs.RawFacts.Count == 0 && Bonus(rider, foe, AttackType.Melee) == 0, "C05C-1 and ends with it");

        fresh(); rider = Actor("rider", true, 2, 10, 2); ally = Actor("ally", true, 0, 10); foe = Actor("foe", false, 0, 10);
        demoralize(foe, ally, 10);
        Check(ally.Descriptor.State.HasCondition(UnitCondition.Shaken) && Bonus(rider, ally, AttackType.Melee) == 0, "C05C-1 nothing when a confused Cavalier attacks a demoralized companion");

        fresh(); rider = Actor("rider", true, 2, 10, 2); foe = Actor("foe", false, 0, 10);
        frighten(rider, foe, 3);
        Check(foe.Descriptor.State.HasCondition(UnitCondition.Shaken) && Bonus(rider, foe, AttackType.Melee) == 0, "C05C-1 the same native Shaken buff from an unrelated effect does not count, even from the Cavalier himself");
        demoralize(rider, foe, 9);
        Check(Bonus(rider, foe, AttackType.Melee) == 0, "C05C-1 a failed demoralization of a foe already shaken by something else does not count either");
        // One ability that shakes by itself and then fails its demoralization: the same cast, the same context.
        var both = new MechanicsContext(rider, rider.Descriptor, display); foe.Descriptor.AddBuff(shaken, both, 1.Rounds().Seconds); CockatriceStubs.Dice.Enqueue(9);
        using (both.GetDataScope(foe)) ((Demoralize)action.Actions.Single()).RunAction();
        Check(Bonus(rider, foe, AttackType.Melee) == 0, "C05C-1 nor does Shaken from the same cast before its demoralization fails");
        demoralize(rider, foe, 15);
        Check(foe.Descriptor.Buffs.RawFacts.Count(f => ReferenceEquals(f.Blueprint, shaken)) == 1 && Bonus(rider, foe, AttackType.Melee) == 2, "C05C-1 a success counts although the native buff is still the unrelated effect's, only lengthened");
        at(foe, 11.9); int during = Bonus(rider, foe, AttackType.Melee); at(foe, 12);
        Check(during == 2 && foe.Descriptor.Buffs.HasFact(shaken) && Bonus(rider, foe, AttackType.Melee) == 0, "C05C-1 and only for its own two rounds, not for the rest of the unrelated Shaken");

        fresh(); rider = Actor("rider", true, 2, 10, 2); foe = Actor("foe", false, 0, 10); ally = Actor("ally", true, 0, 10); Actor("second braggart", true, 2, 10, 2);
        demoralize(ally, foe, 10); demoralize(ally, foe, 10);
        at(foe, 11.9); during = Bonus(rider, foe, AttackType.Melee); at(foe, 12);
        Check(during == 2 && Bonus(rider, foe, AttackType.Melee) == 0, "C05C-1 anyone's demoralization counts, a second one lengthens the record once as it lengthens Shaken, also with two Braggarts present");

        fresh(); rider = Actor("rider", true, 2, 10, 2); foe = Actor("foe", false, 0, 10);
        demoralize(rider, foe, 20); foe.Descriptor.Buffs.GetBuff(shaken).Remove();
        Check(foe.Descriptor.Buffs.RawFacts.Count == 0, "C05C-1 removing the native Shaken (a remedy, an immunity) removes the record with it");
        demoralize(rider, foe, 20); foe.Descriptor.State.AddConditionImmunity(UnitCondition.Shaken);
        Check(Bonus(rider, foe, AttackType.Melee) == 0, "C05C-1 nothing against a foe that cannot be shaken");
        Check(record.IsHiddenInUI && !record.StayOnDeath, "C05C-1 the record is hidden beside the native Shaken and does not outlive its bearer");

        // KI09B1: a foe demoralized while nobody has Braggart; then the feature comes (a level-up, a respec) while it is still shaken.
        fresh(); rider = Actor("rider", true, 2, 10); ally = Actor("ally", true, 0, 10); foe = Actor("foe", false, 0, 10);
        demoralize(ally, foe, 20); bool shakenAlone = foe.Descriptor.Buffs.HasFact(shaken) && foe.Descriptor.Buffs.RawFacts.Count == 1;
        rider.Descriptor.Progression.Features.AddFeature(braggart); bool nothing = !foe.Descriptor.Buffs.HasFact(record) && Bonus(rider, foe, AttackType.Melee) == 0; at(foe, 5); nothing &= foe.Descriptor.Buffs.HasFact(shaken) && !foe.Descriptor.Buffs.HasFact(record) && Bonus(rider, foe, AttackType.Melee) == 0;
        Check(shakenAlone && nothing, "KI09B1 a demoralization from before anybody had Braggart is not recorded afterwards: no record and no bonus while the foe stays shaken by it");
        demoralize(ally, foe, 10); int since = Bonus(rider, foe, AttackType.Melee); at(foe, 10.9); int still = Bonus(rider, foe, AttackType.Melee); at(foe, 11);
        Check(since == 2 && still == 2 && foe.Descriptor.Buffs.HasFact(shaken) && Bonus(rider, foe, AttackType.Melee) == 0, "KI09B1 the next one counts, for its own round only, although the earlier Shaken goes on (" + since + ", " + still + ")");
    }

    // An order of the unit's own that starts only when allowed.
    sealed class Order : UnitCommand
    {
        public bool Allowed;
        public Order(CommandType type) : base(type) { }
        public override bool CanStart { get { return Allowed; } }
        protected override ResultType OnAction() { return ResultType.Success; }
        protected override void TriggerAnimation() { }
    }
    // Native cooldowns, which give a round's opportunities back, run before the engagement tick. Only a case with game time asks for them.
    static readonly UnitCombatCooldownsController cooldowns = new UnitCombatCooldownsController();
    static void Cool() { if (CockatriceStubs.Delta > 0) foreach (UnitEntityData unit in field.ToArray()) InvokeOn(cooldowns, "TickOnUnit", unit); }
    // The genuine native order of one frame: the engagement tick (native opportunities, then the product's), then every unit's action tick,
    // in which the command slots start, act on and drop their commands.
    static readonly Kingmaker.Controllers.Units.UnitActionController actions = new Kingmaker.Controllers.Units.UnitActionController();
    static void Act() { foreach (UnitEntityData unit in field.ToArray()) InvokeOn(actions, "TickOnUnit", unit); }
    // The attacks of opportunity really rolled by this unit in these frames.
    static int Frames(UnitEntityData unit, int count)
    {
        CockatriceStubs.Struck.Clear();
        for (int i = 0; i < count; i++) { Cool(); cockatriceGame.CombatEngagementController.Tick(); Act(); }
        return Opportunities(unit);
    }
    static int Opportunities(UnitEntityData unit) { return CockatriceStubs.Struck.Count(a => a.IsAttackOfOpportunity && ReferenceEquals(a.Initiator, unit)); }

    // A mounted charge whose attack has not started yet, with the real charge owner and the product's own gate. The cases receive: whether that
    // gate refuses an attack of opportunity on this foe now; the start of the charge attack; whether the charge is still owned and unfinished.
    static void Charging(UnitEntityData rider, UnitEntityData mount, UnitEntityData target, Action<Func<UnitEntityData, bool>, Action, Func<bool>> cases)
    {
        object controller = FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Integration.MountedCombatController")), service = FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Integration.GameMountedRelationshipService"));
        object charge = FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Integration.MountedPairAttackCommand")), run = Enum.Parse(K("KingmakerMountedCombat.Domain.MountedChargeRequestRoute"), "Run");
        object owner = InvokeOn(controller, "CreateChargeOwner", rider, mount, target, rider.Commands, mount.Commands, null, 17L, 0);
        Field(owner, "Command", charge); Field(controller, "chargeOwner", owner); SetMember(service, "CombatOwner", controller); Claim(service, rider, mount);
        FieldInfo bound = K("KingmakerMountedCombat.Integration.MountedPatchController+PatchBridge").GetField("Service", F); object previous = bound.GetValue(null);
        bound.SetValue(null, service);
        try
        {
            cases(foe => !(bool)InvokeOn(controller, "AdmitChargeCommand", rider.Commands, new UnitAttackOfOpportunity(foe), run), () => Field(charge, "<IsStarted>k__BackingField", true),
                () => ReferenceEquals(Get(controller, "chargeOwner"), owner) && !((UnitCommand)charge).IsFinished);
        }
        finally { bound.SetValue(null, previous); }
    }

    static void CockatriceGlory()
    {
        // Attacker's d20, then the confirmation's; a x2 weapon threatens on 20.
        Func<UnitEntityData, UnitEntityData, int, int, RuleAttackRoll> crit = (by, on, die, confirm) => Roll(by, on, AttackType.Melee, null, die, confirm);
        UnitEntityData rider = null, foe = null, next = null, ally = null, mount = null;
        Action setup = () =>
        {
            Reset(); rider = Actor("rider", true, 8, 10, 8); foe = Actor("foe", false, 0, 10); next = Actor("next foe", false, 0, 10); ally = Actor("ally", true, 0, 10); mount = Actor("mount", true, 0, 10);
            ridingIt = rider; ridden = mount; foreach (var unit in new[] { rider, ally, mount }) foreach (var on in new[] { foe, next }) { Reaches(unit, on, true); on.Descriptor.Stats.AC.BaseValue = 25; }
            CockatriceStubs.Rolling = true; CockatriceStubs.Idle = 15;
        };
        Func<int> left = () => rider.CombatState.AttackOfOpportunityCount;
        BlueprintFeature glory = CockatriceFeature(cockatriceGraph, 8);

        foreach (string who in new[] { "ally", "mount" })
        {
            setup(); crit(who == "ally" ? ally : mount, foe, 20, 19); bool unspent = left() == 3; int made = Frames(rider, 1);
            Check(unspent && made == 1 && ReferenceEquals(CockatriceStubs.Struck.Single().Target, foe) && left() == 2 && rider.Commands.Empty && Frames(rider, 3) == 0,
                "C05C-2 a confirmed critical hit by the " + who + " gives one real attack of opportunity on that foe, from the native allowance, in the next frame");
        }
        setup(); crit(rider, foe, 20, 19); Check(Frames(rider, 2) == 0, "C05C-2 never on his own critical hit");
        setup(); crit(ally, foe, 20, 1); Check(Frames(rider, 2) == 0, "C05C-2 never on an unconfirmed threat");
        Type patchPolicy = K("KingmakerMountedCombat.Integration.CavalierPatchPolicy"); GloryHook(null); Invoke(patchPolicy, "Apply", "Steal Glory", "UnitCombatEngagementController.ForceAttackOfOpportunity", (Action)(() => { throw new InvalidOperationException("changed"); }), null);
        setup(); crit(ally, foe, 20, 19); int lostPatch = Frames(rider, 2); GloryHook(cockatriceReported.Add); Check(lostPatch == 0 && left() == 3, "C08A-2 with the patch that stands for the native answer lost, Steal Glory gives none of its own");
        setup(); Check(Roll(ally, foe, AttackType.Melee, null, 15).IsHit && Frames(rider, 2) == 0, "C05C-2 never on an ordinary hit");
        setup(); Reaches(rider, foe, false); crit(ally, foe, 20, 19); Reaches(rider, foe, true); Check(Frames(rider, 2) == 0, "C05C-2 never when the foe was out of the Cavalier's reach at the strike");
        setup(); rider.CombatState.AttackOfOpportunityCount = 0; crit(ally, foe, 20, 19); Check(Frames(rider, 2) == 0 && left() == 0, "C05C-2 never with the allowance exhausted");
        setup(); crit(ally, foe, 20, 19); foe.Descriptor.State.LifeState = UnitLifeState.Dead; Check(Frames(rider, 2) == 0 && left() == 3, "C05C-2 a victim killed by the critical hit costs no attack of opportunity");
        setup(); foe.Descriptor.State.LifeState = UnitLifeState.Dead; crit(ally, foe, 20, 19); foe.Descriptor.State.LifeState = UnitLifeState.Conscious; Check(Frames(rider, 2) == 0, "C05C-2 never on a dead victim");
        setup(); Reaches(rider, ally, true); crit(foe, ally, 20, 19); Check(Frames(rider, 2) == 0, "C05C-2 never on an ally in reach whom a foe hits critically");
        setup(); Roll(ally, foe, AttackType.Melee, roll => roll.ImmuneToCriticalHit = true, 20); Check(Frames(rider, 2) == 0, "C05C-2 never when the victim is immune to critical hits");
        setup(); rider.Descriptor.Progression.Features.RemoveFact(glory); crit(ally, foe, 20, 19); Check(Frames(rider, 2) == 0, "C05C-2 nothing once the feature is gone");
        setup(); crit(ally, foe, 20, 19); rider.Descriptor.Progression.Features.RemoveFact(glory); Check(Frames(rider, 2) == 0 && left() == 3, "C05C-2 nor when it goes before the response is delivered");

        // Two strikes resolved before the engagement queue drains.
        setup(); rider.Descriptor.Progression.Features.RemoveFact(glory); foreach (var on in new[] { foe, next }) cockatriceGame.CombatEngagementController.ForceAttackOfOpportunity(rider, on);
        Check(Frames(rider, 3) == 1 && left() == 1, "C05C-2 control: the native forced queue spends two and delivers one, the second command replacing the first in the Free slot");
        setup(); crit(ally, foe, 20, 19); crit(mount, next, 20, 19); int first = Frames(rider, 1), spent = left();
        Check(first == 1 && spent == 2 && ReferenceEquals(CockatriceStubs.Struck.Single().Target, foe) && Frames(rider, 1) == 1 && ReferenceEquals(CockatriceStubs.Struck.Single().Target, next) && left() == 1 && Frames(rider, 3) == 0,
            "C05C-2 two critical hits in one tick: two real attacks, one after the other, and two spent");
        setup(); rider.CombatState.AttackOfOpportunityCount = 1; crit(ally, foe, 20, 19); crit(mount, next, 20, 19);
        Check(Frames(rider, 4) == 1 && left() == 0, "C05C-2 the same with one opportunity left: one attack, one spent");
        setup(); crit(ally, foe, 20, 19); crit(mount, foe, 20, 19); Check(Frames(rider, 3) == 2 && left() == 1, "C05C-2 two separate critical hits on one foe give two: no round lockout");

        // Between the strike and the delivery.
        setup(); crit(ally, foe, 20, 19); Reaches(rider, foe, false); Check(Frames(rider, 3) == 0 && left() == 3, "C05C-2 a foe that leaves reach after the critical hit is not attacked and nothing is spent, although still registered");
        Check(rider.CombatState.IsEngage(foe) && rider.CombatState.AttackOfOpportunity(foe) && left() == 2, "C05C-2 control: native itself would have attacked it");
        setup(); CockatriceStubs.Busy.Add(rider); crit(ally, foe, 20, 19); int held = Frames(rider, 5); CockatriceStubs.Busy.Remove(rider);
        Check(held == 0 && left() == 3 && Frames(rider, 1) == 1 && left() == 2, "C05C-2 while his hands are still moving the response waits unspent, then is delivered once");
        setup(); CockatriceStubs.Busy.Add(rider); crit(ally, foe, 20, 19); held = Frames(rider, 2); Clock(2.9); held += Frames(rider, 1); Clock(3.1); Frames(rider, 1); CockatriceStubs.Busy.Remove(rider);
        Check(held == 0 && Frames(rider, 3) == 0 && left() == 3, "C05C-2 a response that finds no moment within three seconds is dropped unspent");
        // KI09B4: the same wait behind a change of weapon that native has scheduled, which ends just inside or just outside the three seconds.
        foreach (double end in new[] { 2.9, 3.1 })
        {
            setup(); Rearm(rider); crit(ally, foe, 20, 19); held = Frames(rider, 2); Clock(2.8); held += Frames(rider, 1); bool unpaid = held == 0 && left() == 3 && cockatriceGame.HandsEquipmentController.IsUpdateScheduledFor(rider); Clock(end); Rearmed(); int late1 = Frames(rider, 3);
            Check(unpaid && late1 == (end < 3 ? 1 : 0) && left() == (end < 3 ? 2 : 3), "KI09B4 a change of weapon that ends after " + end.ToString(System.Globalization.CultureInfo.InvariantCulture) + " s holds the response back unspent; then it is " + (end < 3 ? "delivered once" : "dropped") + " (" + late1 + ", " + left() + " left)");
        }
        setup(); crit(ally, foe, 20, 19); foe.CombatState.PreventAttacksOfOpporunityNextFrame = true; Check(Frames(rider, 3) == 0 && left() == 3, "C05C-2 native's own one-tick refusal (a teleport) still refuses it");
        setup(); CockatriceStubs.Busy.Add(rider); rider.CombatState.AttackOfOpportunity(foe); crit(ally, next, 20, 19); bool ordinary = ReferenceEquals(rider.Commands.Free.TargetUnit, foe); cockatriceGame.CombatEngagementController.Tick();
        bool kept = ReferenceEquals(rider.Commands.Free.TargetUnit, foe); CockatriceStubs.Busy.Remove(rider); Act(); int own = Opportunities(rider);
        Check(ordinary && kept && own == 1 && Frames(rider, 1) == 1 && left() == 1, "C05C-2 an ordinary attack of opportunity waiting in the Free slot is not replaced; the response follows it");

        foreach (string asks in new[] { "Steal Glory", "a source without conditions" })
        {
            setup(); CockatriceStubs.Busy.Add(rider);
            if (asks[0] == 'S') crit(ally, foe, 20, 19); else { var offer = K("KingmakerMountedCombat.Integration.CavalierOpportunity").GetMethod("Offer", F); offer.Invoke(null, new object[] { new object(), rider, foe, Roll(ally, foe, AttackType.Melee, null, 15), null, false }.Take(offer.GetParameters().Length).ToArray()); }
            held = Frames(rider, 1); CockatriceStubs.Side[foe] = CockatriceStubs.Side[rider]; CockatriceStubs.Busy.Remove(rider); held += Frames(rider, 3);
            Check(held == 0 && left() == 3 && rider.CombatState.IsEngage(foe) && Queue().Count == 0, "C05C-2 " + asks + ": a foe charmed over to his side before the delivery, still in reach and still registered, is not attacked and nothing is spent");
        }
        Check(rider.CombatState.AttackOfOpportunity(foe) && left() == 2, "C05C-2 control: native itself would have attacked the new ally");

        // In the middle of a full attack native queues the command behind the swings and starts it in the next action tick.
        setup(); var swings = new FullAttack(); rider.Commands.Run(swings); Act(); bool amid = rider.Commands.HasUniterrapitble() && swings.IsRunning; crit(ally, foe, 20, 19);
        Check(amid && Frames(rider, 1) == 0 && left() == 2 && Frames(rider, 1) == 1 && left() == 2 && swings.IsRunning && ReferenceEquals(rider.Commands.Standard, swings) && Frames(rider, 3) == 0, "C05C-2 a response during his running full attack is delivered once, within two frames, beside the swings");
        setup(); swings = new FullAttack(); rider.Commands.Run(swings); Act(); crit(ally, foe, 20, 19); crit(mount, next, 20, 19);
        Check(Frames(rider, 6) == 2 && left() == 1 && swings.IsRunning, "C05C-2 two critical hits during it give two attacks: the second waits until the first has left the Free slot");
        setup(); rider.Descriptor.Progression.Features.RemoveFact(glory); rider.Commands.Run(new FullAttack()); Act();
        cockatriceGame.CombatEngagementController.ForceAttackOfOpportunity(rider, foe); held = Frames(rider, 1); cockatriceGame.CombatEngagementController.ForceAttackOfOpportunity(rider, next);
        Check(held == 0 && Frames(rider, 4) == 1 && left() == 1, "C05C-2 control: during it a native opportunity in the very next frame interrupts the one that has not started, whoever asked for either");

        // The unit's own orders.
        foreach (string where in new[] { "queued behind a standing standard order", "waiting unstarted in the Free slot" })
        {
            setup(); bool queued = where[0] == 'q'; var standing = new Order(queued ? UnitCommand.CommandType.Standard : UnitCommand.CommandType.Free); var later = new Order(UnitCommand.CommandType.Standard);
            later.IgnoreCooldown(); rider.Commands.Run(standing); if (queued) rider.Commands.AddToQueue(later);
            crit(ally, foe, 20, 19); held = Frames(rider, 3);
            bool intact = held == 0 && left() == 3 && !standing.IsFinished && (!queued || rider.Commands.Queue.Single() == later);
            standing.Allowed = later.Allowed = true; own = Frames(rider, 4);
            Check(intact && standing.Result == UnitCommand.ResultType.Success && (!queued || later.Result == UnitCommand.ResultType.Success) && own == 1 && left() == 2, "C05C-2 an order " + where + " is neither replaced nor erased; the response waits for it, unspent");
        }
        // The same wait, in time: the order is done or called off just inside or just outside the three seconds.
        foreach (string where in new[] { "queued", "unstarted" }) foreach (bool done in new[] { true, false }) foreach (double end in new[] { 2.9, 3.1 })
        {
            setup(); var standing = new Order(where[0] == 'q' ? UnitCommand.CommandType.Standard : UnitCommand.CommandType.Free); var later = new Order(UnitCommand.CommandType.Standard); later.IgnoreCooldown(); rider.Commands.Run(standing); if (where[0] == 'q') rider.Commands.AddToQueue(later);
            crit(ally, foe, 20, 19); held = Frames(rider, 2); foreach (double at in new[] { 1.0, 2.0, 2.8 }) { Clock(at); held += Frames(rider, 1); } bool unpaid = held == 0 && left() == 3; Clock(end); if (end > 3) held += Frames(rider, 1);
            bool whole = !standing.IsStarted && !standing.IsFinished && (where[0] == 'q' ? rider.Commands.Queue.Count == 1 && ReferenceEquals(rider.Commands.Queue.Single(), later) && !later.IsFinished && ReferenceEquals(rider.Commands.Standard, standing) : ReferenceEquals(rider.Commands.Free, standing));
            if (done) standing.Allowed = later.Allowed = true; else { standing.Interrupt(); rider.Commands.Queue.Clear(); }
            own = Frames(rider, 6); whole &= !done || standing.Result == UnitCommand.ResultType.Success && (where[0] != 'q' || later.Result == UnitCommand.ResultType.Success);
            Check(unpaid && whole && own == (end < 3 ? 1 : 0) && left() == (end < 3 ? 2 : 3), "KI09B2 an order " + where + " that is " + (done ? "done" : "called off") + " after " + end.ToString(System.Globalization.CultureInfo.InvariantCulture) + " s: the response is " + (end < 3 ? "made once" : "dropped unspent and does not come later") + ", and the order itself was there until then" + (done ? " and is carried out" : "") + " (" + own + ", " + left() + " left)");
        }
        setup(); var alone = new Order(UnitCommand.CommandType.Standard); rider.Commands.Run(alone); crit(ally, foe, 20, 19);
        Check(Frames(rider, 2) == 1 && !alone.IsFinished && ReferenceEquals(rider.Commands.Standard, alone), "C05C-2 an unstarted standard order with nothing queued survives the response");

        // The attack it answers is over first.
        setup(); var volley = crit(ally, foe, 20, 19); var arrow = (Kingmaker.Controllers.Projectiles.Projectile)FormatterServices.GetUninitializedObject(typeof(Kingmaker.Controllers.Projectiles.Projectile)); arrow.AttackRoll = volley;
        ((HashSet<Kingmaker.Controllers.Projectiles.Projectile>)Get(cockatriceGame.ProjectileController, "m_Projectiles")).Add(arrow);
        held = Frames(rider, 3); SetMember(arrow, "IsHit", true); Check(held == 0 && left() == 3 && Frames(rider, 1) == 1, "C05C-2 the response waits for the projectile that carries the critical hit");
        setup(); crit(ally, foe, 20, 19); rider.Descriptor.State.AddCondition(UnitCondition.Paralyzed); held = Frames(rider, 2); rider.Descriptor.State.RemoveCondition(UnitCondition.Paralyzed);
        Check(held == 0 && left() == 3 && Frames(rider, 2) == 0, "C05C-2 a Cavalier paralysed by the same exchange before the delivery attacks nobody and spends nothing");
        setup(); crit(ally, foe, 20, 19); foe.Descriptor.State.LifeState = UnitLifeState.Unconscious; Check(Frames(rider, 2) == 0 && left() == 3, "C05C-2 nor is a foe that fell unconscious attacked");

        // Everything that ends the fight ends the request.
        foreach (string end in new[] { "the fight ends", "the turn mode switches", "the area is left", "the Cavalier falls" })
        {
            setup(); CockatriceStubs.Busy.Add(rider); crit(ally, foe, 20, 19);
            if (end == "the fight ends") typeof(UnitCombatState).GetField("m_InCombat", F).SetValue(rider.CombatState, false); else if (end == "the turn mode switches") CockatriceStubs.TurnBased = true;
            else if (end == "the area is left") foe.HoldingState = null; else rider.Descriptor.State.LifeState = UnitLifeState.Unconscious;
            cockatriceGame.CombatEngagementController.Tick(); CockatriceStubs.TurnBased = false; CockatriceStubs.Busy.Clear(); typeof(UnitCombatState).GetField("m_InCombat", F).SetValue(rider.CombatState, true);
            rider.Descriptor.State.LifeState = UnitLifeState.Conscious; SetMember(foe, "HoldingState", rider.HoldingState);
            Check(Frames(rider, 2) == 0 && left() == 3, "C05C-2 a waiting response ends unspent when " + end);
        }

        // A mounted charge between its shell and its attack.
        setup();
        Charging(rider, mount, next, (refuses, started, intact) =>
        {
            crit(ally, foe, 20, 19); held = Frames(rider, 3);
            Check(refuses(foe) && held == 0 && left() == 3 && intact(), "C05C-2 while a mounted charge is starting, whose gate would refuse the command after native had spent, nothing is asked for: allowance and charge are intact");
            started();
            Check(Frames(rider, 1) == 1 && left() == 2 && intact(), "C05C-2 once the charge attack has started the waiting response is delivered beside it");
        });

        foreach (double end in new[] { 2.9, 3.1 })
        {
            setup();
            Charging(rider, mount, next, (refuses, started, intact) =>
            {
                crit(ally, foe, 20, 19); held = Frames(rider, 2); foreach (double at in new[] { 1.0, 2.0, 2.8, end }) { Clock(at); held += Frames(rider, 1); } bool unpaid = held == 0 && left() == 3;
                started(); own = Frames(rider, 6); Check(unpaid && intact() && own == (end < 3 ? 1 : 0) && left() == (end < 3 ? 2 : 3), "KI09B2 a charge whose attack starts after " + end.ToString(System.Globalization.CultureInfo.InvariantCulture) + " s: the response is " + (end < 3 ? "made once" : "dropped unspent and does not come later") + " (" + own + ", " + left() + " left)");
            });
        }

        // Native overlaps, before and after the feature in the bus order.
        Action<UnitEntityData> seize = unit => { var part = New<SiezeTheMoment>("$Seize"); Give(unit, "Seize", part, f => part.SiezeTheMomentFact = f); };
        Action<UnitEntityData[]> outflank = units => { var part = New<OutflankProvokeAttack>("$Outflank"); BlueprintFeature shared = null; foreach (var unit in units) { if (shared == null) Give(unit, "Outflank", part, f => shared = part.OutflankFact as BlueprintFeature ?? Bind(part, f)); else unit.Descriptor.Progression.Features.AddFeature(shared); } };
        Action solo = () => rider.Descriptor.State.Features.SoloTactics.Retain();
        setup(); rider.Descriptor.Progression.Features.RemoveFact(glory); seize(rider); outflank(new[] { ally, rider }); solo(); crit(ally, foe, 20, 19);
        Check(Queue().Count(u => ReferenceEquals(u, rider)) == 2, "C05C-2 control: without Steal Glory the native Seize the Moment and Outflank queue two responses to one strike");
        foreach (bool nativeFirst in new[] { true, false })
        {
            setup();
            if (nativeFirst) { rider.Descriptor.Progression.Features.RemoveFact(glory); seize(rider); rider.Descriptor.Progression.Features.AddFeature(glory); } else seize(rider);
            outflank(new[] { ally, rider }); solo(); crit(ally, foe, 20, 19);
            Check(Frames(rider, 3) == 1 && left() == 2, "C05C-2 with Steal Glory, Seize the Moment (" + (nativeFirst ? "before" : "after") + " it) and Outflank together answer one strike once");
            crit(ally, foe, 20, 19); Check(Frames(rider, 3) == 1 && left() == 1, "C05C-2 and the next strike is answered again");
        }
        // Both orders again, under everything the shared delivery protects against.
        foreach (bool nativeFirst in new[] { true, false })
        {
            string when = "C05C-2 Seize the Moment " + (nativeFirst ? "before" : "after") + " Steal Glory: ";
            Action both = () =>
            {
                setup();
                if (nativeFirst) { rider.Descriptor.Progression.Features.RemoveFact(glory); seize(rider); rider.Descriptor.Progression.Features.AddFeature(glory); } else seize(rider);
                solo();
            };
            foreach (int allowance in new[] { 2, 1 })
            {
                both(); rider.CombatState.AttackOfOpportunityCount = allowance; crit(ally, foe, 20, 19); crit(mount, next, 20, 19);
                Check(Owed().Count == 0 && Frames(rider, 5) == allowance && left() == 0, when + "two strikes before the queue drains, " + allowance + " left: " + allowance + " made, " + allowance + " spent");
            }
            both(); crit(ally, foe, 20, 19); Reaches(rider, foe, false); Check(Frames(rider, 3) == 0 && left() == 3, when + "a foe that leaves reach is not attacked and nothing is spent");
            both();
            Charging(rider, mount, next, (refuses, started, intact) =>
            {
                crit(ally, foe, 20, 19); held = Frames(rider, 3);
                Check(refuses(foe) && held == 0 && left() == 3 && intact(), when + "nothing is spent while a mounted charge is starting");
                started(); Check(Frames(rider, 2) == 1 && left() == 2 && intact(), when + "one attack once it has started");
            });
            both(); rider.Descriptor.Progression.Features.RemoveFact(glory); crit(ally, foe, 20, 19);
            Check(Queue().Count(u => ReferenceEquals(u, rider)) == 1 && Frames(rider, 2) == 1 && left() == 2, when + "control: Seize the Moment alone keeps the native queue");
        }
        // Native opportunities that are not a response to a strike Steal Glory answers.
        setup(); var other = Roll(ally, foe, AttackType.Melee, null, 15); cockatriceGame.Rulebook.Context.PushEvent(other);
        cockatriceGame.CombatEngagementController.ForceAttackOfOpportunity(rider, foe); cockatriceGame.CombatEngagementController.ForceAttackOfOpportunity(rider, foe); cockatriceGame.Rulebook.Context.PopEvent(other);
        Check(Queue().Count(u => ReferenceEquals(u, rider)) == 2, "C05C-2 an ordinary hit is none of Steal Glory's: native triggers on it keep the native queue");
        setup(); other = crit(ally, foe, 20, 19); cockatriceGame.Rulebook.Context.PushEvent(other); cockatriceGame.CombatEngagementController.ForceAttackOfOpportunity(rider, next); cockatriceGame.Rulebook.Context.PopEvent(other);
        Check(Queue().Count(u => ReferenceEquals(u, rider)) == 1 && Frames(rider, 3) == 2 && left() == 1, "C05C-2 nor is a native opportunity against another foe during the strike: both are made");

        setup(); Give(rider, "Opportunist", New<Opportunist>("$Opportunist"), null); var strike = crit(ally, foe, 20, 19);
        var hurt = new RuleDealDamage(ally, foe, new DamageBundle(Arm(AttackType.Melee), Size.Medium, new PhysicalDamage(new DiceFormula(1, DiceType.One), PhysicalDamageForm.Slashing))) { AttackRoll = strike };
        cockatriceGame.Rulebook.Context.PushEvent(hurt); ((Opportunist)rider.Descriptor.Progression.Features.RawFacts.Last().Components.Single()).OnEventDidTrigger(hurt); cockatriceGame.Rulebook.Context.PopEvent(hurt);
        Check(Frames(rider, 3) == 1 && left() == 2, "C05C-2 Opportunist on that strike's damage adds no second response");
        cockatriceGame.CombatEngagementController.ForceAttackOfOpportunity(rider, foe); Check(Frames(rider, 2) == 1 && left() == 1, "C05C-2 a later independent trigger outside any strike still works");
        setup(); strike = crit(ally, foe, 20, 19); var maneuver = new RuleCombatManeuver(ally, foe, CombatManeuver.Trip); cockatriceGame.Rulebook.Context.PushEvent(strike); cockatriceGame.Rulebook.Context.PushEvent(maneuver);
        cockatriceGame.CombatEngagementController.ForceAttackOfOpportunity(rider, foe); cockatriceGame.Rulebook.Context.PopEvent(maneuver);
        cockatriceGame.CombatEngagementController.ForceAttackOfOpportunity(ally, foe); cockatriceGame.CombatEngagementController.ForceAttackOfOpportunity(ally, foe); cockatriceGame.Rulebook.Context.PopEvent(strike);
        bool asked = Queue().Count(u => ReferenceEquals(u, ally)) == 2;
        Check(asked && Frames(rider, 3) == 2 && left() == 1, "C05C-2 a maneuver that follows the strike is independent, and a unit without Steal Glory keeps the native queue");

        // Two Cavaliers with Steal Glory. The source belongs to the native command that carries the response, never to the next attack.
        UnitEntityData second = null; Action pair = () => { setup(); second = Actor("second", true, 8, 10, 8); Reaches(second, foe, true); Reaches(second, next, true); };
        pair(); crit(ally, foe, 20, 19); cockatriceGame.CombatEngagementController.Tick(); CockatriceStubs.Struck.Clear(); Act();
        Check(Opportunities(rider) == 1 && Opportunities(second) == 1 && Frames(second, 2) == 0, "C05C-2 two Cavaliers each answer an ally's critical hit once");
        pair(); second.CombatState.AttackOfOpportunityCount = 0; crit(ally, foe, 20, 19); second.CombatState.AttackOfOpportunityCount = 3; CockatriceStubs.Dice.Enqueue(20); CockatriceStubs.Dice.Enqueue(19);
        Check(Frames(rider, 1) == 1 && CockatriceStubs.Struck.Single().AttackRoll.IsCriticalConfirmed && Frames(second, 3) == 0, "C05C-2 a critical hit scored by the attack Steal Glory gave starts no chain");
        Action<UnitEntityData> ordinaryCrit = on => { rider.CombatState.AttackOfOpportunity(on); CockatriceStubs.Dice.Enqueue(20); CockatriceStubs.Dice.Enqueue(19); Act(); };
        ordinaryCrit(foe); Check(Frames(second, 2) == 1, "C05C-2 an ordinary attack of opportunity's critical hit still counts for the other Cavalier");
        pair(); second.CombatState.AttackOfOpportunityCount = 0; crit(ally, foe, 20, 19); second.CombatState.AttackOfOpportunityCount = 3; CockatriceStubs.Moving.Add(rider); bool refused = Frames(rider, 2) == 0 && left() == 3; CockatriceStubs.Moving.Clear();
        ordinaryCrit(foe); Check(refused && Frames(second, 2) == 1, "C05C-2 a response native refused (he was moving) leaves no mark on his next ordinary attack of opportunity on the same foe");
        pair(); second.CombatState.AttackOfOpportunityCount = 0; crit(ally, foe, 20, 19); second.CombatState.AttackOfOpportunityCount = 3; cockatriceGame.CombatEngagementController.Tick(); rider.Commands.InterruptAll(true);
        ordinaryCrit(foe); Check(Frames(second, 2) == 1, "C05C-2 nor does a response whose command was interrupted before it acted");
        pair(); second.CombatState.AttackOfOpportunityCount = 0; crit(ally, foe, 20, 19); crit(mount, next, 20, 19); second.CombatState.AttackOfOpportunityCount = 3; next.Descriptor.State.AddCondition(UnitCondition.ImmuneToAttackOfOpportunity);
        CockatriceStubs.Dice.Enqueue(20); CockatriceStubs.Dice.Enqueue(19);
        Check(Frames(rider, 3) == 1 && CockatriceStubs.Struck.Single(a => ReferenceEquals(a.Initiator, rider)).AttackRoll.IsCriticalConfirmed && left() == 2 && second.CombatState.AttackOfOpportunityCount == 3,
            "C05C-2 of two waiting responses native refuses the second; the first keeps its source, so its critical hit starts no chain");

        // Two Cavaliers with the teamwork feats as well: the first answers an ally's critical hit by Steal Glory, and that answer is a critical
        // hit too. Its native triggers ask for the second, who gets one opportunity from them, not two, and Steal Glory does not come back.
        // S: Seize the Moment, O: Outflank, each one feat that both know, before or after Steal Glory in the bus order.
        Action<string, bool> learn = (which, nativeFirst) =>
        {
            foreach (char feat in which)
            {
                BlueprintFeature shared = null;
                foreach (var unit in new[] { rider, second })
                {
                    var known = unit.Descriptor.Progression.Features; bool has = nativeFirst && known.HasFact(glory); if (has) known.RemoveFact(glory);
                    if (shared != null) known.AddFeature(shared); else if (feat == 'O') { var part = New<OutflankProvokeAttack>("$Outflank"); Give(unit, "Outflank", part, f => shared = Bind(part, f)); } else { var part = New<SiezeTheMoment>("$Seize"); Give(unit, "Seize", part, f => { part.SiezeTheMomentFact = f; shared = f; }); }
                    if (has) known.AddFeature(glory);
                }
            }
        };
        Func<UnitEntityData, int> reactions = unit => unit.CombatState.AttackOfOpportunityCount; Action criticalNext = () => { CockatriceStubs.Dice.Enqueue(20); CockatriceStubs.Dice.Enqueue(19); };
        // The ally's strike is answered by the first Cavalier alone: the second comes into reach after it.
        Action<int> answer = allowance => { Reaches(second, foe, false); crit(ally, foe, 20, 19); Reaches(second, foe, true); second.CombatState.AttackOfOpportunityCount = allowance; criticalNext(); Frames(rider, 1); };
        foreach (bool nativeFirst in new[] { true, false }) foreach (int allowance in new[] { 3, 1 })
        {
            string when = "C05C-2 a critical answer, the native triggers " + (nativeFirst ? "before" : "after") + " Steal Glory, " + allowance + " left: ";
            pair(); learn("SO", nativeFirst); answer(allowance);
            bool answeredOnce = CockatriceStubs.Struck.Count == 1 && Opportunities(rider) == 1 && CockatriceStubs.Struck[0].AttackRoll.IsCriticalConfirmed && left() == 2; int queued = Owed().Count, made = Frames(second, 4);
            Check(answeredOnce && queued == 0 && made == 1 && CockatriceStubs.Struck.Count == 1 && reactions(second) == allowance - 1, when + "Outflank and Seize the Moment give the other Cavalier one attack for one opportunity (queued natively " + queued + ", made " + made + ", spent " + (allowance - reactions(second)) + ")");
            second.CombatState.AttackOfOpportunityCount = rider.CombatState.AttackOfOpportunityCount = 3; crit(ally, foe, 20, 19); cockatriceGame.CombatEngagementController.Tick(); CockatriceStubs.Struck.Clear(); Act();
            Check(Opportunities(rider) == 1 && Opportunities(second) == 1 && Frames(rider, 3) == 0 && CockatriceStubs.Struck.Count == 0 && left() == 2 && reactions(second) == 2, when + "a later critical hit of the ally is answered by both, once each");
        }
        foreach (string feat in new[] { "O", "S", "" })
        {
            pair(); learn(feat, false); answer(3); int made = Frames(second, 3), expected = feat.Length;
            Check(made == expected && reactions(second) == 3 - expected, "C05C-2 a critical answer, the other Cavalier has " + (feat == "O" ? "Outflank alone" : feat == "S" ? "Seize the Moment alone" : "neither feat") + ": " + expected + " attack, " + expected + " spent");
        }
        // That one attack scores a critical hit as well. Here only the second has the feat (and Solo Tactics), so nothing but Steal Glory could answer it.
        pair(); seize(second); second.Descriptor.State.Features.SoloTactics.Retain(); answer(3); criticalNext(); int relayed = Frames(second, 1); bool again = CockatriceStubs.Struck.Count == 1 && CockatriceStubs.Struck[0].AttackRoll.IsCriticalConfirmed; int came = Frames(rider, 4);
        Check(relayed == 1 && again && came == 0 && left() == 2, "C05C-2 a critical hit of the attack a teamwork feat then gave does not bring Steal Glory back");
        pair(); learn("SO", false); answer(3); criticalNext(); relayed = Frames(second, 1); came = Frames(rider, 4);
        Check(relayed == 1 && came == 1 && left() == 1 && reactions(second) == 2, "C05C-2 when the first Cavalier knows the feats too, they answer it as they do for any unit, once and for one opportunity");
        pair(); learn("SO", false); answer(3); Reaches(second, foe, false); Check(Frames(second, 3) == 0 && reactions(second) == 3, "C05C-2 a foe that leaves reach before that attack costs nothing");
        // The stock game, and an ordinary ally beside one Cavalier, keep what native does with both feats.
        foreach (string beside in new[] { "no Cavalier", "an ordinary ally beside one Cavalier" })
        {
            pair(); bool stock = beside[0] == 'n'; second.Descriptor.Progression.Features.RemoveFact(glory); if (stock) rider.Descriptor.Progression.Features.RemoveFact(glory); learn("SO", false);
            if (stock) crit(rider, foe, 20, 19); else answer(3);
            int queued = Queue().Count(u => ReferenceEquals(u, second)), made = Frames(second, 4); Check(queued == 2 && made == 1 && reactions(second) == 1, "C05C-2 control, " + beside + ": the two feats queue two natively, spend two and deliver one");
        }

        // Another mod that passes every forced opportunity on to a neighbour with the same feat, unless native's list already holds one for him:
        // Proper Flanking 2's Paired Opportunists. A stand-in of the same shape always, and the installed mod's own postfix where it is present.
        UnitEntityData third = null; MethodInfo forced = typeof(Kingmaker.Controllers.Combat.UnitCombatEngagementController).GetMethod("ForceAttackOfOpportunity", F);
        foreach (MethodInfo passes in new[] { typeof(CavalierChassisProbe).GetMethod("PassesOn", F), InstalledPassesOn() }.Where(m => m != null))
        {
            bool genuine = passes.Name == "Postfix"; string mod = "C05C-2 " + (genuine ? "with the installed Proper Flanking 2's own postfix" : "with a mod that passes opportunities on") + ", ";
            var foreign = Harmony12.HarmonyInstance.Create("somebody.passes.on"); Func<string, Harmony12.HarmonyMethod> by = name => new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod(name, F));
            foreach (MethodBase body in new MethodBase[] { typeof(UnitEntityData).GetProperty("Corpulence", F).GetGetMethod(), typeof(UnitEntityData).GetMethod("DistanceTo", new[] { typeof(UnitEntityData) }) }) foreign.Patch(body, by("Near"), null, null);
            foreign.Patch(passes, by("Bounded"), null, null); foreign.Patch(forced, null, new Harmony12.HarmonyMethod(passes), null);
            try
            {
                Action<UnitEntityData[]> teach = units =>
                {
                    passedOn = null; passCalls = 0; failsAfter = false;
                    foreach (var unit in units) if (passedOn == null) Give(unit, "Passes", New<CavalierPassesOn>("$Passes"), f => passedOn = f); else unit.Descriptor.Progression.Features.AddFeature(passedOn);
                    if (genuine) passes.DeclaringType.GetField("PairedOpportunistFact", F).SetValue(null, passedOn);
                };
                // who: which of the two Cavaliers has Steal Glory. The ally's strike reaches the first through Seize the Moment.
                Action<string> near = who =>
                {
                    pair(); teach(new[] { rider, second });
                    if (who != "both") second.Descriptor.Progression.Features.RemoveFact(glory); if (who == "neither") rider.Descriptor.Progression.Features.RemoveFact(glory);
                    seize(rider); solo();
                };
                foreach (string who in new[] { "both", "only the first", "neither" })
                {
                    near(who); crit(ally, foe, 20, 19); int calls = passCalls, natively = Owed().Count; CockatriceStubs.Struck.Clear(); int made = 0, others = 0; for (int i = 0; i < 4; i++) { made += Frames(rider, 1); others += Opportunities(second); }
                    Check(calls < 10 && natively == (who == "both" ? 0 : who == "neither" ? 2 : 1) && made == 1 && others == 1 && left() == 2 && reactions(second) == 2 && Queue().Count == 0, mod + "two neighbours with its feat, Steal Glory: " + who + ": one attack and one opportunity each, after " + calls + " calls");
                }
                pair(); third = Actor("third", true, 8, 10, 8); Reaches(second, foe, false); crit(ally, foe, 20, 19); teach(new[] { rider, second, third });
                foreach (var unit in new[] { second, third }) { Reaches(unit, foe, true); seize(unit); unit.Descriptor.State.Features.SoloTactics.Retain(); } criticalNext(); Frames(rider, 1);
                int passed = passCalls; int[] late = new int[2]; for (int i = 0; i < 4; i++) { Frames(second, 1); late[0] += Opportunities(second); late[1] += Opportunities(third); }
                Check(passed < 20 && late[0] == 1 && late[1] == 1 && reactions(second) == 2 && reactions(third) == 2, mod + "a critical answer before two more Cavaliers with Seize the Moment: one attack and one opportunity each, after " + passed + " calls");
                // The neighbour of an ally whom the answer's Outflank gave an opportunity: what is passed on goes back to Steal Glory as well.
                pair(); Forget(second, foe); teach(new[] { ally, mount }); outflank(new[] { rider, ally }); crit(ally, foe, 20, 19); criticalNext(); Frames(rider, 1); bool passedTwo = Queue().Count == 2; criticalNext(); criticalNext(); Frames(ally, 1); int allies = CockatriceStubs.Struck.Count(a => a.AttackRoll.IsCriticalConfirmed);
                int returned = Frames(rider, 4); Check(passedTwo && allies == 2 && returned == 1 && left() == 1, mod + "an ally and his neighbour each score a critical hit with what the answer gave them: only the ally's own Outflank gives the Cavalier one more, Steal Glory nothing (" + returned + ")");
                if (genuine) continue;
                // The foreign method fails after its work: what it left is taken out all the same.
                near("both"); failsAfter = true; crit(ally, foe, 20, 19); failsAfter = false; int faults = CockatriceStubs.Faults.RemoveAll(fault => fault.StartsWith("InvalidOperationException: the other mod failed")); int one = 0, two = 0; for (int i = 0; i < 4; i++) { one += Frames(rider, 1); two += Opportunities(second); }
                Check(faults > 0 && one == 1 && two == 1 && left() == 2 && reactions(second) == 2 && Queue().Count == 0, mod + "which then fails: still one attack and one opportunity each, and nothing stays in the native list");
            }
            finally { foreign.UnpatchAll("somebody.passes.on"); if (genuine) passes.DeclaringType.GetField("PairedOpportunistFact", F).SetValue(null, null); }
        }
        GloryQueue(setup, crit, seize, outflank, learn, () => rider, () => second, () => ally, () => mount, () => foe, () => next, pair, glory);
        // The pair shown in native's list is the product's alone: one that native queued for the same two stays, and the end of a fight takes it out.
        setup(); seize(rider); solo(); crit(ally, foe, 20, 19); other = Roll(ally, foe, AttackType.Melee, null, 15); cockatriceGame.Rulebook.Context.PushEvent(other); cockatriceGame.CombatEngagementController.ForceAttackOfOpportunity(rider, foe); cockatriceGame.Rulebook.Context.PopEvent(other);
        int shown = Queue().Count, owing = Owed().Count; Check(shown == 2 && owing == 1 && Frames(rider, 4) == 2 && left() == 1, "C05C-2 the answered strike's pair in the native list is taken out before native works it off; an opportunity native queued itself for an ordinary hit is made as well");
        setup(); seize(rider); solo(); crit(ally, foe, 20, 19); shown = Queue().Count; Invoke(K("KingmakerMountedCombat.Integration.CavalierOpportunity"), "Clear"); Check(shown == 1 && Queue().Count == 0 && Frames(rider, 3) == 0 && left() == 3, "C05C-2 when the fight is left behind the pair goes with the request");

        GloryHookTaken(setup, crit, seize, solo, () => rider, () => ally, () => foe);
        CockatriceHold(setup, () => rider, () => mount, () => foe, () => crit(ally, foe, 20, 19));
    }
    // KI09B2, KI09B3: another mod takes the product's hook off by name, at any moment of an answer. Nothing of this mod runs then.
    static void GloryHookTaken(Action setup, Func<UnitEntityData, UnitEntityData, int, int, RuleAttackRoll> crit, Action<UnitEntityData> seize, Action solo, Func<UnitEntityData> cavalier, Func<UnitEntityData> friend, Func<UnitEntityData> enemy)
    {
        UnitEntityData rider = null, ally = null, foe = null; var told = new List<string>(); Func<int> left = () => rider.CombatState.AttackOfOpportunityCount;
        Action fresh = () => { GloryHook(told.Add); told.Clear(); setup(); rider = cavalier(); ally = friend(); foe = enemy(); };
        Func<bool> named = () => told.Count == 1 && told[0].Contains("ForceAttackOfOpportunity") && told[0].Contains("Steal Glory");
        Action<RuleAttackRoll> opportunist = strike =>
        {
            var hurt = new RuleDealDamage(ally, foe, new DamageBundle(Arm(AttackType.Melee), Size.Medium, new PhysicalDamage(new DiceFormula(1, DiceType.One), PhysicalDamageForm.Slashing))) { AttackRoll = strike };
            var part = (Opportunist)rider.Descriptor.Progression.Features.RawFacts.SelectMany(fact => fact.Components).Single(each => each is Opportunist);
            cockatriceGame.Rulebook.Context.PushEvent(hurt); try { part.OnEventDidTrigger(hurt); } finally { cockatriceGame.Rulebook.Context.PopEvent(hurt); }
        };
        // Before the strike, beside a native feat that answers the same one.
        fresh(); seize(rider); solo(); GloryHookOff(); int[] made = new int[3]; for (int each = 0; each < 2; each++) { crit(ally, foe, 20, 19); made[each] = Frames(rider, 4); }
        bool quiet = named(); int spent = 3 - left(); GloryHookBack(); crit(ally, foe, 20, 19); made[2] = Frames(rider, 4);
        Check(made.SequenceEqual(new[] { 1, 1, 1 }) && quiet && spent == 2 && left() == 0 && told.Count == 1, "KI09B3 the product's own registration, taken off by another mod, beside Seize the Moment: each critical hit has the one native attack for one opportunity, told once; back again, one as well (" + string.Join(",", made) + "; told " + told.Count + ")");
        fresh(); GloryHookOff(); crit(ally, foe, 20, 19); int none = Frames(rider, 3); quiet = named() && left() == 3; GloryHookBack(); crit(ally, foe, 20, 19);
        Check(none == 0 && quiet && Frames(rider, 3) == 1 && left() == 2 && told.Count == 1, "KI09B3 without a native feat it gives none, spends nothing and says so once; with the hook back, one");
        // Between the critical hit and the delivery.
        fresh(); Give(rider, "Opportunist", New<Opportunist>("$Opportunist"), null); var taken = crit(ally, foe, 20, 19); GloryHookOff(); opportunist(taken); int came = Frames(rider, 5);
        Check(came == 1 && left() == 2 && named(), "KI09B2 taken off after Steal Glory had accepted the hit and before Opportunist reads its damage: native's one attack, one spent, told once (" + came + " made, " + left() + " left, told " + told.Count + ")");
        foreach (bool stays in new[] { true, false })
        {
            fresh(); seize(rider); solo(); Give(rider, "Opportunist", New<Opportunist>("$Opportunist"), null); rider.CombatState.AttackOfOpportunityCount = 2; taken = crit(ally, foe, 20, 19); if (!stays) GloryHookOff(); opportunist(taken); came = Frames(rider, 6);
            Check(came == 1 && left() == 1 && (stays ? told.Count == 0 : named()), "KI09B2 Seize the Moment asks for the hit and Opportunist for its damage" + (stays ? ", control with the hook in place" : ", and the hook is taken off between the two") + ": one attack for one opportunity of two (" + came + " made, " + left() + " left, told " + told.Count + ")");
        }
        // Native has its request and its attack, and the hook is back before the waiting answer could be given: still one.
        foreach (bool feat in new[] { true, false })
        {
            fresh(); cockatriceReported.Clear(); Undoubt(); if (feat) { seize(rider); solo(); } Give(rider, "Opportunist", New<Opportunist>("$Opportunist"), null); rider.CombatState.AttackOfOpportunityCount = 2; taken = crit(ally, foe, 20, 19); GloryHookOff(); opportunist(taken); came = Frames(rider, 1); GloryHookBack(); int second = Frames(rider, 6);
            Check(came == 1 && second == 0 && left() == 1 && named(), "KI09B2 " + (feat ? "Seize the Moment's request refused, " : "") + "the hook taken off before Opportunist asks and back after native's attack: the waiting answer does not come as well (" + came + ", " + second + ", " + left() + " left, told " + told.Count + ")");
            fresh(); cockatriceReported.Clear(); Undoubt(); if (feat) { seize(rider); solo(); } Give(rider, "Opportunist", New<Opportunist>("$Opportunist"), null); rider.CombatState.AttackOfOpportunityCount = 2; taken = crit(ally, foe, 20, 19); GloryHookOff(); opportunist(taken); GloryHookBack(); came = Frames(rider, 6);
            Check(came == 1 && left() == 1 && told.Count == 0 && cockatriceReported.Count == 1 && cockatriceReported[0].Contains(rider.UniqueId + " on " + foe.UniqueId), "KI09B2 the same with the hook back before native's next tick: one attack for one opportunity, and the log names the two (" + came + ", " + left() + " left, told " + cockatriceReported.Count + ")");
        }
        // Two critical hits on one foe, each with its own answer waiting; native takes the second one's damage over. One of the two stays.
        foreach (int hits in new[] { 2, 1 })
        {
            fresh(); cockatriceReported.Clear(); Undoubt(); seize(rider); solo(); Give(rider, "Opportunist", New<Opportunist>("$Opportunist"), null); CockatriceStubs.Busy.Add(rider); for (int each = 0; each < hits; each++) taken = crit(ally, foe, 20, 19);
            GloryHookOff(); opportunist(taken); CockatriceStubs.Busy.Remove(rider); came = Frames(rider, 8); bool doubted = cockatriceReported.Count == 1 && cockatriceReported[0].Contains(rider.UniqueId + " on " + foe.UniqueId);
            Check(came == hits && left() == 3 - hits && named() && (hits == 2 ? doubted : cockatriceReported.Count == 0), "KI09B2 " + hits + " critical hit(s) on one foe, each answered, and native's one request for the last while the hook is off: " + hits + " attack(s), as many spent" + (hits == 2 ? ", and the log says that one of two answers was taken over" : "") + " (" + came + ", " + left() + " left, told " + cockatriceReported.Count + ")");
        }
        // Another mod puts its own call into native's loop after the start: the product's reads no longer fit, its hook on the request is still there.
        foreach (bool feat in new[] { true, false })
        {
            fresh(); if (feat) { seize(rider); solo(); } Give(rider, "Opportunist", New<Opportunist>("$Opportunist"), null); rider.CombatState.AttackOfOpportunityCount = 2; taken = crit(ally, foe, 20, 19); TheirLoopOn(true); bool gone = (bool)Invoke(K("KingmakerMountedCombat.Integration.CavalierPatchPolicy"), "Lost", "Steal Glory"); opportunist(taken); came = Frames(rider, 6); int kept = left();
            crit(ally, foe, 20, 19); int later = Frames(rider, 4); TheirLoopOn(false); Check((gone || ForcedLoop == null) && came == 1 && kept == 1 && later == (feat ? 1 : 0), "KI09B2 another mod rewrites native's loop between " + (feat ? "Seize the Moment's" : "Steal Glory's") + " request and Opportunist's: one attack for one opportunity; the next critical hit is native's alone (" + came + ", " + kept + " left, " + later + ")");
        }
        fresh(); seize(rider); solo(); Give(rider, "Opportunist", New<Opportunist>("$Opportunist"), null); TheirLoopOn(true); taken = crit(ally, foe, 20, 19); TheirLoopOn(false); opportunist(taken); came = Frames(rider, 6);
        Check(came == 1 && left() == 2, "KI09B2 native answered Seize the Moment while the loop was another mod's, and the product's reads are back before Opportunist asks: no second one for that hit (" + came + ", " + left() + " left)");
        // The other hook of the group, the reads in native's own loop, is missed in the same way.
        fresh(); if (ForcedLoop != null) Harmony12.HarmonyInstance.Create("somebody.takes.off").Unpatch(typeof(UnitCombatEngagementController).GetMethod("Tick", F), ForcedLoop); crit(ally, foe, 20, 19); came = Frames(rider, 3); crit(ally, foe, 20, 19); came += Frames(rider, 3);
        Check(came == 0 && left() == 3 && told.Count == 1 && told[0].Contains("UnitCombatEngagementController.Tick"), "KI09B3 the reads in native's loop taken off by another mod: Steal Glory gives none, spends nothing and says so once (" + came + ", told " + told.Count + ")");
        fresh(); crit(ally, foe, 20, 19); GloryHookOff(); came = Frames(rider, 4); GloryHookBack(); int afterwards = Frames(rider, 4);
        Check(came == 0 && afterwards == 0 && left() == 3 && named(), "KI09B2 the same without a native feat: the waiting answer ends unspent and does not come later, told once");
        fresh(); rider.CombatState.AttackOfOpportunityCount = 2; crit(ally, foe, 20, 19); cockatriceGame.CombatEngagementController.Tick(); bool paid = left() == 1 && rider.Commands.Free is UnitAttackOfOpportunity; GloryHookOff(); Act();
        Check(paid && Opportunities(rider) == 1 && left() == 1 && told.Count == 0, "KI09B2 an answer already paid for stays native's own command and is made; nothing is given back");
        foreach (bool nativeFirst in new[] { true, false })
        {
            fresh(); BlueprintFeature glory = CockatriceFeature(cockatriceGraph, 8); if (nativeFirst) { rider.Descriptor.Progression.Features.RemoveFact(glory); seize(rider); rider.Descriptor.Progression.Features.AddFeature(glory); } else seize(rider);
            solo(); crit(ally, foe, 20, 19); GloryHookOff(); came = Frames(rider, 4);
            Check(came == 1 && left() == 2, "KI09B2 an answer that stands for Seize the Moment's request as well (" + (nativeFirst ? "asked before" : "asked after") + " Steal Glory) is still made once the hook is gone: native's request is not lost with it (" + came + ", " + left() + " left)");
        }
        GloryHook(cockatriceReported.Add);
    }
    // ---- every way a request can enter native's forced list around a strike, and what may change before native works it off ----
    static void Request(UnitEntityData actor, UnitEntityData target) { cockatriceGame.CombatEngagementController.ForceAttackOfOpportunity(actor, target); }
    static void Forget(UnitEntityData unit, UnitEntityData target) { CockatriceStubs.Reach.Remove(unit.UniqueId + ">" + target.UniqueId); ((IDictionary)Get(unit.CombatState, "m_EngagedUnits")).Remove(target); ((IDictionary)Get(target.CombatState, "m_EngagedBy")).Remove(unit); }
    // Opportunities left of three a round, with the native cooldown that gives them back.
    static void Allow(UnitEntityData unit, int left, float cooldown) { unit.Descriptor.Stats.AttackOfOpportunityCount.BaseValue = 3; unit.CombatState.AttackOfOpportunityCount = left; unit.CombatState.Cooldown.AttackOfOpportunity = cooldown; }
    // What native will work off, in its order, once the product has taken its own pairs out.
    static string Remaining(UnitEntityData first)
    {
        Invoke(K("KingmakerMountedCombat.Integration.CavalierOpportunity"), "TakeOut");
        return string.Join(",", ((IList)Get(cockatriceGame.CombatEngagementController, "m_ForceAttackOfOpportunity")).Cast<object>().Select(p => ReferenceEquals(Get(p, "Target"), first) ? "X" : "Y").ToArray());
    }
    static string Targets(UnitEntityData unit, UnitEntityData first, int frames)
    {
        var seen = new List<string>(); for (int i = 0; i < frames; i++) { Frames(unit, 1); seen.AddRange(CockatriceStubs.Struck.Where(a => ReferenceEquals(a.Initiator, unit)).Select(a => ReferenceEquals(a.Target, first) ? "X" : "Y")); } return string.Join(",", seen.ToArray());
    }
    static void GloryQueue(Action setup, Func<UnitEntityData, UnitEntityData, int, int, RuleAttackRoll> crit, Action<UnitEntityData> seize, Action<UnitEntityData[]> outflank, Action<string, bool> learn, Func<UnitEntityData> cavalier, Func<UnitEntityData> other,
        Func<UnitEntityData> friend, Func<UnitEntityData> horse, Func<UnitEntityData> enemy, Func<UnitEntityData> another, Action pair, BlueprintFeature glory)
    {
        UnitEntityData rider = null, second = null, ally = null, mount = null, foe = null, next = null; Func<UnitEntityData, int> left = unit => unit.CombatState.AttackOfOpportunityCount;
        Action<bool> fresh = two => { if (two) pair(); else setup(); rider = cavalier(); second = two ? other() : null; ally = friend(); mount = horse(); foe = enemy(); next = another(); };
        Action<UnitEntityData> solo = unit => unit.Descriptor.State.Features.SoloTactics.Retain(); Action critical = () => { CockatriceStubs.Dice.Enqueue(20); CockatriceStubs.Dice.Enqueue(19); };
        Action<RulebookEvent, Action> within = (evt, what) => { cockatriceGame.Rulebook.Context.PushEvent(evt); try { what(); } finally { cockatriceGame.Rulebook.Context.PopEvent(evt); } };
        Func<UnitEntityData, UnitEntityData, RuleAttackRoll, RuleDealDamage> hurt = (by, on, roll) => new RuleDealDamage(by, on, new DamageBundle(Arm(AttackType.Melee), Size.Medium, new PhysicalDamage(new DiceFormula(1, DiceType.One), PhysicalDamageForm.Slashing))) { AttackRoll = roll };

        // Independent native requests on the struck foe (X) and another one (Y) around the answered strike: their order and number stay native's.
        fresh(false); seize(rider); solo(rider); Allow(rider, 1, 5); Request(rider, foe); Request(rider, next); crit(ally, foe, 20, 19);
        int shown = Queue().Count; string order = Remaining(foe), made = Targets(rider, foe, 4); Check(shown == 2 && order == "X,Y" && made == "X" && left(rider) == 0, "C05C-2 native requests on X and Y before a strike on X, one opportunity: the queue stays X, Y and X is attacked (" + shown + ", " + order + ", " + made + ")");
        fresh(false); seize(rider); solo(rider); Allow(rider, 1, 5); crit(ally, foe, 20, 19); Request(rider, next); Request(rider, foe);
        shown = Queue().Count; order = Remaining(foe); made = Targets(rider, foe, 4); Check(shown == 3 && order == "Y,X" && made == "Y" && left(rider) == 0, "C05C-2 native requests on Y and X after the strike on X: the queue is Y, X and Y is attacked (" + shown + ", " + order + ", " + made + ")");
        fresh(false); seize(rider); solo(rider); Request(rider, next); crit(ally, foe, 20, 19); Request(rider, foe); crit(mount, foe, 20, 19); Request(rider, next);
        order = Remaining(foe); Check(order == "Y,X,Y", "C05C-2 requests before, between and after two strikes on X: native's are Y, X, Y in that order (" + order + ")");
        fresh(false); seize(rider); solo(rider); Request(rider, foe); crit(ally, foe, 20, 19); made = Targets(rider, foe, 5); Check(made == "X,X" && left(rider) == 1 && Queue().Count == 0, "C05C-2 an independent request on X and the strike on X are two opportunities (" + made + ")");

        fresh(false); var outerStrike = crit(ally, foe, 20, 19); within(outerStrike, () => within(new RuleAttackWithWeapon(ally, foe, Arm(AttackType.Melee), 0), () => Request(rider, foe))); made = Targets(rider, foe, 5);
        Check(made == "X,X" && left(rider) == 1, "C05C-2 a request during another attack that has not rolled yet is no part of the critical hit around it (" + made + ")");

        // The round's opportunities come back between the strike and the tick.
        foreach (bool nativeFirst in new[] { true, false })
        {
            string when = "C05C-2 no opportunity left at the critical hit, native gives three back before its tick, triggers " + (nativeFirst ? "before" : "after") + " Steal Glory: ";
            foreach (bool relayed in new[] { true, false })
            {
                fresh(true); learn("SO", nativeFirst); if (!relayed) { seize(second); solo(second); }
                RuleAttackRoll strike;
                if (relayed) { Reaches(second, foe, false); crit(ally, foe, 20, 19); Reaches(second, foe, true); Allow(second, 0, 0.01f); critical(); Frames(rider, 1); strike = CockatriceStubs.Struck.Single().AttackRoll; } else { Allow(second, 0, 0.01f); strike = crit(ally, foe, 20, 19); }
                bool empty = left(second) == 0 && strike.IsCriticalConfirmed; CockatriceStubs.Delta = 0.02f; Frames(second, 1); int none = Opportunities(second), given = left(second); none += Frames(second, 3);
                within(hurt(strike.Initiator, foe, strike), () => Request(second, foe)); none += Frames(second, 3);
                Check(empty && given == 3 && none == 0 && left(second) == 3 && Queue().Count == 0, when + (relayed ? "the answer's" : "an ally's") + " hit stays unanswered, also when its damage comes later, and nothing is spent");
                second.Descriptor.State.Features.SoloTactics.Retain(); crit(ally, foe, 20, 19); Check(Frames(second, 3) == 1 && left(second) == 2, when + "the next critical hit is answered");
            }
        }
        fresh(true); second.Descriptor.Progression.Features.RemoveFact(glory); learn("SO", false); seize(second); solo(second); Reaches(second, foe, true); Allow(second, 0, 0.01f); crit(rider, foe, 20, 19); CockatriceStubs.Delta = 0.02f;
        Check(Frames(second, 3) == 1 && left(second) < 2, "C05C-2 control: without Steal Glory the stock game pays such requests after the refresh, more than one for one attack (" + left(second) + " of 3 left)");
        // One opportunity left and a refresh: still one answer.
        fresh(true); learn("SO", false); Reaches(second, foe, false); crit(ally, foe, 20, 19); Reaches(second, foe, true); Allow(second, 1, 0.01f); critical(); Frames(rider, 1); CockatriceStubs.Delta = 0.02f; int once = Frames(second, 4);
        Check(once == 1 && left(second) == 2, "C05C-2 one opportunity left and a refresh before the tick: one answer, one spent");

        // Registered as engaged, but out of reach at the strike: Steal Glory has no say, the feats ask. One opportunity, if the foe is back in reach.
        foreach (bool back in new[] { true, false })
        {
            fresh(true); learn("SO", false); seize(rider); solo(rider); Reaches(rider, foe, false); Forget(second, foe); crit(ally, foe, 20, 19); if (back) Reaches(rider, foe, true);
            int asked = Queue().Count; once = Frames(rider, 4); Check(asked == 1 && once == (back ? 1 : 0) && left(rider) == (back ? 2 : 3), "C05C-2 a foe out of reach at the critical hit, " + (back ? "back in reach before the tick: the feats give one attack for one opportunity" : "still out of reach: nothing is spent"));
        }
        // Such an attack is delivered by the product, but Steal Glory did not earn it: its critical hit is as independent as without Steal Glory.
        foreach (bool nativeFirst in new[] { true, false }) foreach (bool has in new[] { true, false })
        {
            fresh(true); if (!has || nativeFirst) rider.Descriptor.Progression.Features.RemoveFact(glory); seize(rider); solo(rider); if (has && nativeFirst) rider.Descriptor.Progression.Features.AddFeature(glory);
            Reaches(rider, foe, false); Forget(second, foe); crit(ally, foe, 20, 19); Reaches(rider, foe, true); Reaches(second, foe, true); critical(); int his = Frames(rider, 1); bool hit = CockatriceStubs.Struck.Count == 1 && CockatriceStubs.Struck[0].AttackRoll.IsCriticalConfirmed; once = Frames(second, 4);
            Check(his == 1 && hit && left(rider) == 2 && once == 1 && left(second) == 2, "C05C-2 an opportunity only Seize the Moment earned, " + (has ? "the Cavalier also has Steal Glory, " + (nativeFirst ? "after" : "before") + " it" : "control without Steal Glory") + ": its critical hit is answered by a second Cavalier, once (" + his + ", " + once + ")");
        }
        // Steal Glory is judged at the hit. What makes the foe an enemy again, or gives the feature, between the roll and its damage earns it
        // nothing: Opportunist then asks for that damage, and the attack it gets goes back to nothing.
        foreach (string then in new[] { "the foe was friendly at the hit", "control, the same without Steal Glory", "Steal Glory came after the hit", "control, the foe was hostile at the hit" })
        {
            fresh(true); bool friendly = then.Contains("friendly") || then.Contains("without"), genuine = then.Contains("hostile"); if (!friendly && !genuine || then.Contains("without")) rider.Descriptor.Progression.Features.RemoveFact(glory);
            Give(rider, "Opportunist", New<Opportunist>("$Opportunist"), null); var opportunist = (Opportunist)rider.Descriptor.Progression.Features.RawFacts.Last().Components.Single(); if (!friendly) Forget(second, foe); int side = CockatriceStubs.Side[foe]; if (friendly) CockatriceStubs.Side[foe] = CockatriceStubs.Side[rider];
            var struck = crit(ally, foe, 20, 19); CockatriceStubs.Side[foe] = side; Reaches(second, foe, true); if (!friendly && !genuine) rider.Descriptor.Progression.Features.AddFeature(glory); int before = ((IList)K("KingmakerMountedCombat.Integration.CavalierOpportunity").GetField("waiting", F).GetValue(null)).Count;
            var wound = hurt(ally, foe, struck); within(wound, () => opportunist.OnEventDidTrigger(wound)); critical(); int his = Frames(rider, 1); bool hit = CockatriceStubs.Struck.Count == 1 && CockatriceStubs.Struck[0].AttackRoll.IsCriticalConfirmed; once = Frames(second, 4);
            Check(before == (genuine ? 1 : 0) && his == 1 && hit && left(rider) == 2 && once == (genuine ? 0 : 1) && left(second) == 3 - once, "C05C-2 Opportunist on the damage, " + then + ": one attack, and its critical hit is " + (genuine ? "not answered, because Steal Glory had earned it" : "answered by a second Cavalier, once") + " (" + before + ", " + his + ", " + once + ")");
        }
        fresh(true); CockatriceStubs.Side[foe] = CockatriceStubs.Side[rider]; bool turned = false; using (Kingmaker.PubSubSystem.EventBus.Subscribe(new AfterHisRoll { Attacker = ally, Does = () => { turned = true; CockatriceStubs.Side[foe] = 2; Request(rider, foe); } })) crit(ally, foe, 20, 19);
        critical(); made = Targets(rider, foe, 1); once = Frames(second, 4); Check(turned && made == "X" && left(rider) == 2 && once == 1 && left(second) == 2, "C05C-2 a foe who turns hostile by the attacker's own trigger, before another one asks in the same roll: the same (" + made + ", " + once + ")");

        // An ordinary ally whose only right to attack is the Cavalier's Outflank with Solo Tactics.
        Func<bool, RuleAttackRoll> answer = scores => { crit(ally, foe, 20, 19); if (scores) critical(); Frames(rider, 1); return CockatriceStubs.Struck.Single(a => ReferenceEquals(a.Initiator, rider)).AttackRoll; };
        Action alone = () => { fresh(false); outflank(new[] { rider }); solo(rider); Forget(mount, foe); };
        alone(); bool first = answer(true).IsCriticalConfirmed && Queue().Count(u => ReferenceEquals(u, ally)) == 1; critical(); int ours = Frames(ally, 1); bool scored = CockatriceStubs.Struck.Count == 1 && CockatriceStubs.Struck[0].AttackRoll.IsCriticalConfirmed; int came = Frames(rider, 4);
        Check(first && ours == 1 && scored && left(ally) == 2 && came == 0 && left(rider) == 2, "C05C-2 the ally's opportunity from the Cavalier's own Outflank is native's, one attack for one; its critical hit does not bring Steal Glory back");
        ally.CombatState.AttackOfOpportunity(foe); critical(); Act(); came = Frames(rider, 3); Check(came == 1 && left(rider) == 1, "C05C-2 a later opportunity of that ally is his own: its critical hit is answered");
        alone(); answer(true); CockatriceStubs.Busy.Clear(); var swings = new FullAttack(); ally.Commands.Run(swings); Act(); critical(); ours = Frames(ally, 3); came = Frames(rider, 4); Check(ours + came == 1 && left(rider) == 2, "C05C-2 the same when native has to queue the ally's attack behind his own swings (" + ours + ", " + came + ")");
        // An attack made out of an attack: it goes back where the one its reason names does, if that one was on the same foe, and nowhere else.
        Func<UnitEntityData, UnitEntityData, bool, int, Action, int> bash = (by, on, linked, times, outer) =>
        {
            for (int i = 0; i <= times; i++) critical(); CockatriceStubs.Struck.Clear();
            using (Kingmaker.PubSubSystem.EventBus.Subscribe(new NestedStrike { Attacker = by, Other = on, Linked = linked, Times = times })) outer();
            return CockatriceStubs.Struck.Count(a => ReferenceEquals(a.Initiator, by) && a.AttackRoll.IsCriticalConfirmed);
        };
        foreach (int times in new[] { 1, 2 })
        {
            alone(); answer(true); int all = bash(ally, foe, true, times, () => Frames(ally, 1)); came = Frames(rider, 4);
            Check(all == times + 1 && came == 0 && left(rider) == 2, "C05C-2 the ally's opportunity from that Outflank is a critical hit, and so " + (times == 1 ? "is the shield bash it causes" : "are the two attacks that follow from it, one from the other") + ": Steal Glory does not come back (" + all + ", " + came + ")");
        }
        fresh(true); Reaches(second, foe, false); crit(ally, foe, 20, 19); Reaches(second, foe, true); int both = bash(rider, foe, true, 1, () => Frames(rider, 1)); came = Frames(second, 4);
        Check(both == 2 && came == 0 && left(second) == 3, "C05C-2 nor for a second Cavalier, when the answer and the shield bash it causes are critical hits");
        alone(); both = bash(ally, foe, true, 1, () => { ally.CombatState.AttackOfOpportunity(foe); Act(); }); came = Frames(rider, 4);
        Check(both == 2 && came == 2 && left(rider) == 1, "C05C-2 an ally's own opportunity and the shield bash it causes are two independent critical hits, each answered once (" + came + ")");
        alone(); answer(true); both = bash(ally, next, true, 1, () => Frames(ally, 1)); made = Targets(rider, foe, 4); Check(both == 2 && made == "Y" && left(rider) == 1, "C05C-2 an attack that follows on another foe is independent (" + made + ")");
        alone(); answer(true); both = bash(ally, foe, false, 1, () => Frames(ally, 1)); made = Targets(rider, foe, 4); Check(both == 2 && made == "X" && left(rider) == 1, "C05C-2 and so is one whose reason names no other attack: native then gives it itself as the reason (" + made + ")");
        // Reasons that name each other end the question.
        RuleAttackWithWeapon cause = new RuleAttackWithWeapon(ally, foe, Arm(AttackType.Melee), 0), effect = new RuleAttackWithWeapon(ally, foe, Arm(AttackType.Melee), 0) { Reason = cause }; cause.Reason = effect;
        var circle = Roll(ally, foe, AttackType.Melee, null, 15); circle.RuleAttackWithWeapon = cause; Check(Invoke(K("KingmakerMountedCombat.Integration.CavalierOpportunity"), "OriginOf", circle) == null, "C05C-2 two attacks that name each other as the reason go back to nothing");

        // The answer is an ordinary hit; native asks because of its damage, at once or later.
        alone(); var late = answer(false); within(hurt(rider, foe, late), () => Request(ally, foe)); critical(); ours = Frames(ally, 1); came = Frames(rider, 4); Check(!late.IsCriticalConfirmed && ours == 1 && came == 0 && left(rider) == 2, "C05C-2 nor does an opportunity native gives the ally for the damage of that answer");
        fresh(true); Forget(second, foe); late = answer(false); Reaches(second, foe, true); within(hurt(rider, foe, late), () => Request(second, foe)); critical(); ours = Frames(second, 1); came = Frames(rider, 4); Check(ours == 1 && came == 0 && left(second) == 2, "C05C-2 nor one of another Cavalier with Steal Glory, which stays native for an ordinary hit");
        // That Cavalier also has an answer to an earlier critical hit waiting, whose pair stands first in the native list.
        fresh(true); Forget(second, foe); late = answer(false); Reaches(second, foe, true); seize(second); solo(second); Reaches(rider, foe, false); crit(ally, foe, 20, 19); Reaches(rider, foe, true); within(hurt(rider, foe, late), () => Request(second, foe)); critical(); ours = Frames(second, 1); bool scoredToo = CockatriceStubs.Struck.Count == 1 && CockatriceStubs.Struck[0].AttackRoll.IsCriticalConfirmed; came = Frames(rider, 4);
        Check(ours == 1 && scoredToo && came == 0 && left(rider) == 2 && left(second) == 1, "C05C-2 the same while that Cavalier's own answer to an ally's critical hit is waiting: both are made, and neither brings Steal Glory back");
        // Two requests of the ally on the same foe in one tick, one of them his own: native spends two and delivers the last.
        foreach (bool ownLast in new[] { true, false })
        {
            alone(); late = answer(false); if (!ownLast) Request(ally, foe); within(late, () => Request(ally, foe)); if (ownLast) Request(ally, foe); critical(); ours = Frames(ally, 1); int spent = 3 - left(ally); came = Frames(rider, 4);
            Check(ours == 1 && spent == 2 && came == (ownLast ? 1 : 0), "C05C-2 of two requests on one foe native delivers the last, " + (ownLast ? "the ally's own: its critical hit is answered" : "the one that goes back to Steal Glory: its critical hit is not"));
        }
        // Native gives the ally his opportunity for a departing foe inside the refresh, before it works off the list.
        alone(); late = answer(false); within(late, () => Request(ally, foe)); Allow(ally, 1, 5); bool went = false; CockatriceStubs.Refreshes = unit => { if (!went && ReferenceEquals(unit, ally)) { went = true; ally.CombatState.AttackOfOpportunity(foe); } };
        critical(); ours = Frames(ally, 1); CockatriceStubs.Refreshes = null; came = Frames(rider, 4); Check(ours == 1 && left(ally) == 0 && came == 1, "C05C-2 an opportunity inside the refresh takes his last one: that attack is his own, and its critical hit is answered");
        // The tick is cut short by another mod's fault; native keeps its list for the next one.
        foreach (string what in new[] { "the ally's", "the Cavalier's" })
        {
            bool his = what == "the ally's"; alone(); if (his) { late = answer(false); within(late, () => Request(ally, foe)); } else { seize(rider); crit(ally, foe, 20, 19); }
            bool cut = false; CockatriceStubs.Refreshes = unit => { if (!cut) { cut = true; throw new InvalidOperationException("cut short"); } }; try { cockatriceGame.CombatEngagementController.Tick(); } catch (InvalidOperationException) { } CockatriceStubs.Refreshes = null;
            if (his) critical(); ours = Frames(his ? ally : rider, 1); if (his) came = Frames(rider, 4); else came = Frames(rider, 3); Check(cut && ours == 1 && came == 0 && left(rider) == 2, "C05C-2 a native tick cut short: " + what + " opportunity comes with the next one, once, and goes back to where it came from");
        }
        // Cut short after native had already asked for the ally's: it asks again in the next tick, and that attack has the same origin.
        alone(); late = answer(false); within(late, () => Request(ally, foe)); var natively = (IList)Get(cockatriceGame.CombatEngagementController, "m_ForceAttackOfOpportunity"); natively.Add(Activator.CreateInstance(natively[0].GetType()));
        bool broke = false; try { cockatriceGame.CombatEngagementController.Tick(); } catch (NullReferenceException) { broke = true; } natively.RemoveAt(1); critical(); ours = Frames(ally, 1); came = Frames(rider, 4);
        Check(broke && ours == 1 && came == 0 && left(rider) == 2, "C05C-2 a native tick cut short after it had asked for the ally's opportunity: the one it asks for again goes back to the same answer");
        // KI09B3: another mod takes the ally's opportunity off native's list. Nothing is guessed: no attack, nothing spent, one line in the log.
        Undoubt(); bool quiet = cockatriceReported.Count == 0; string named = null, about = null;
        for (int again = 0; again < 2; again++)
        {
            alone(); late = answer(false); within(late, () => Request(ally, foe)); ((IList)Get(cockatriceGame.CombatEngagementController, "m_ForceAttackOfOpportunity")).Clear(); ours = Frames(ally, 2); if (again == 0) { named = ally.UniqueId; about = foe.UniqueId; }
            Check(quiet && ours == 0 && left(ally) == 3 && left(rider) == 2 && cockatriceReported.Count == 1 && cockatriceReported[0].Contains(named) && cockatriceReported[0].Contains(about), "KI09B3 an ally's opportunity that another mod takes off the native list: no attack, nothing spent, and " + (again == 0 ? "the log names the two" : "no further line the second time") + " (" + ours + ", " + cockatriceReported.Count + ")");
        }
        cockatriceReported.Clear(); Undoubt(); alone(); answer(true); Frames(ally, 2); Check(cockatriceReported.Count == 0, "KI09B3 control: with the native list as it is, no line");
        // What native asks for outside its forced list is none of it: here the foe's own ranged attack, answered in the same tick by the same ally.
        Action forget = () => { cockatriceReported.Clear(); Undoubt(); };
        Func<IList> forcedPairs = () => (IList)Get(cockatriceGame.CombatEngagementController, "m_ForceAttackOfOpportunity");
        forget(); alone(); late = answer(false); within(late, () => Request(ally, foe)); forcedPairs().Clear(); cockatriceGame.CombatEngagementController.ProvokeAttackOfOpportunity(foe); CockatriceStubs.Moving.Add(rider); critical(); ours = Frames(ally, 1); CockatriceStubs.Moving.Clear(); scored = CockatriceStubs.Struck.Count == 1 && CockatriceStubs.Struck[0].AttackRoll.IsCriticalConfirmed; came = Frames(rider, 4);
        Check(ours == 1 && scored && left(ally) == 2 && came == 1 && left(rider) == 1 && cockatriceReported.Count == 1 && cockatriceReported[0].Contains(ally.UniqueId), "KI09B3 another mod takes that request off the list and the foe provokes the same ally by a ranged attack: that opportunity is the ally's own, its critical hit is answered, and the log names the missing one (" + ours + ", " + came + ", " + cockatriceReported.Count + ")");
        forget(); alone(); late = answer(false); within(late, () => Request(ally, foe)); cockatriceGame.CombatEngagementController.ProvokeAttackOfOpportunity(foe); ally.CombatState.AttackOfOpportunityCount = 1; CockatriceStubs.Moving.Add(rider); critical(); ours = Frames(ally, 1); CockatriceStubs.Moving.Clear(); came = Frames(rider, 4);
        Check(ours == 1 && left(ally) == 0 && came == 0 && left(rider) == 2 && cockatriceReported.Count == 0, "KI09B3 control: with the request in the list it takes the ally's one opportunity, goes back to Steal Glory as before, and nothing is logged (" + ours + ", " + came + ")");
        // Two equal pairs, one of them the ally's own, and another mod that takes one or adds one: which is which can no longer be told.
        foreach (string change in new[] { "takes the first of two off", "puts one more in front" })
        {
            forget(); alone(); late = answer(false); within(late, () => Request(ally, foe)); if (change[0] == 't') { Request(ally, foe); forcedPairs().RemoveAt(0); } else forcedPairs().Insert(0, forcedPairs()[0]);
            critical(); ours = Frames(ally, 1); came = Frames(rider, 4); string one = ours + ", " + came + ", " + cockatriceReported.Count;
            int paid = 3 - left(ally);
            Check(ours == 1 && came == 1 && left(rider) == 1 && paid == (change[0] == 't' ? 1 : 2) && cockatriceReported.Count == 1 && cockatriceReported[0].Contains(ally.UniqueId), "KI09B3 another mod " + change + ": native spends one for each it asks for and keeps it, the attack goes back to nothing, its critical hit is answered like any ally's, and the log says it once (" + one + "; " + paid + " spent)");
        }
        // The list stays whole and another mod's loop passes over the first of two equal pairs: one call for two requests, whose is it?
        var loops = Harmony12.HarmonyInstance.Create("somebody.loops"); MethodInfo ticks = typeof(UnitCombatEngagementController).GetMethod("Tick", F), from = typeof(CavalierChassisProbe).GetMethod("LoopFrom", F); loops.Patch(ticks, null, null, new Harmony12.HarmonyMethod(from));
        foreach (int start in new[] { 0, 1 })
        {
            forget(); alone(); late = answer(false); within(late, () => Request(ally, foe)); if (start == 1) Request(ally, foe); critical(); loopStart = start; ours = Frames(ally, 1); loopStart = 0; came = Frames(rider, 4);
            Check(ours == 1 && left(ally) == 2 && came == start && cockatriceReported.Count == start, "KI09B3 " + (start == 0 ? "control: another mod's loop that leaves none out: the origin is kept" : "another mod's loop leaves the first of two equal requests out: the one attack goes back to nothing, its critical hit is answered, told once") + " (" + ours + ", " + came + ", told " + cockatriceReported.Count + ")");
        }
        loops.Unpatch(ticks, from);
        // Another mod gives the unit one more opportunity inside native's own call: the one that is made in the end is that mod's, or cannot be told.
        var more = Harmony12.HarmonyInstance.Create("somebody.gives.more"); MethodInfo asks = typeof(UnitCombatState).GetMethod("AttackOfOpportunity", F), gives = typeof(CavalierChassisProbe).GetMethod("OneMore", F); more.Patch(asks, null, new Harmony12.HarmonyMethod(gives), null);
        try
        {
            foreach (bool free in new[] { false, true })
            {
                string how = free ? "a command of its own, unpaid" : "an opportunity native pays"; oneMoreFree = free;
                forget(); alone(); late = answer(false); within(late, () => Request(ally, foe)); critical(); oneMore = ally; ours = Frames(ally, 1); came = Frames(rider, 4);
                Check(oneMore == null && ours == 1 && left(ally) == (free ? 2 : 1) && came == 1 && left(rider) == 1 && cockatriceReported.Count == 1 && cockatriceReported[0].Contains(ally.UniqueId + " on " + foe.UniqueId), "KI09B3 another mod adds " + how + ", inside native's call for the ally's request: the attack made goes back to nothing, its critical hit is answered, and the log names the two (" + ours + ", " + came + ", told " + cockatriceReported.Count + ")");
                forget(); fresh(true); Reaches(second, foe, false); crit(ally, foe, 20, 19); Reaches(second, foe, true); critical(); oneMore = rider; ours = Frames(rider, 1); came = Frames(second, 4);
                Check(oneMore == null && ours == 1 && left(rider) == (free ? 2 : 1) && came == 1 && left(second) == 2 && cockatriceReported.Count == 1 && cockatriceReported[0].Contains(rider.UniqueId + " on " + foe.UniqueId), "KI09B3 the same inside native's call for the Cavalier's own answer: a second Cavalier answers the critical hit, told once (" + ours + ", " + came + ", told " + cockatriceReported.Count + ")");
            }
            forget(); alone(); late = answer(false); within(late, () => Request(ally, foe)); critical(); ours = Frames(ally, 1); came = Frames(rider, 4); Check(ours == 1 && came == 0 && cockatriceReported.Count == 0, "KI09B3 control: that mod is there and adds nothing: the origin is kept");
        }
        finally { oneMore = null; oneMoreFree = false; more.Unpatch(asks, gives); }
        // Another Cavalier's answer waits and shows in the list; another mod takes that pair, before or after native adds one of the same two.
        foreach (bool before in new[] { true, false })
        {
            forget(); fresh(true); Forget(second, foe); late = answer(false); Reaches(second, foe, true); seize(second); solo(second); Reaches(rider, foe, false); crit(ally, foe, 20, 19); Reaches(rider, foe, true); int shows = forcedPairs().Count;
            if (before) forcedPairs().RemoveAt(0); within(hurt(rider, foe, late), () => Request(second, foe)); if (!before) forcedPairs().RemoveAt(0); critical(); ours = Frames(second, 1); came = Frames(rider, 4);
            Check(shows == 1 && ours == 1 && (!before || came == 0) && left(second) == (before ? 1 : 2) && cockatriceReported.Count == (before ? 0 : 1) && (before || cockatriceReported[0].Contains(second.UniqueId + " on " + foe.UniqueId)), "KI09B3 another mod takes a waiting answer's pair off the list " + (before ? "before native adds its own: native's request is asked for, both are paid and the origin is kept" : "after native added its own: native is left with none, nothing is spent for it and the log says so") + " (" + ours + ", " + came + ", " + left(second) + " left, told " + cockatriceReported.Count + ")");
        }
        forget(); fresh(true); seize(second); solo(second); Reaches(rider, foe, false); crit(ally, foe, 20, 19); Reaches(rider, foe, true); Request(second, foe); forcedPairs().RemoveAt(0); ours = Frames(second, 4);
        Check(ours == 1 && left(second) == 2 && cockatriceReported.Count == 1 && cockatriceReported[0].Contains(second.UniqueId + " on " + foe.UniqueId) && cockatriceReported[0].Contains("not asked for"), "KI09B3 the same when native's request follows no Cavalier's answer: one attack, one spent, told once (" + ours + ", " + left(second) + " left, told " + cockatriceReported.Count + ")");
        forget(); alone(); late = answer(false); within(late, () => Request(ally, foe)); Request(ally, foe); Request(ally, foe); critical(); Frames(ally, 1); came = Frames(rider, 4);
        Check(came == 1 && cockatriceReported.Count == 0, "KI09B3 control: more native requests for the same two are counted and not doubted");
        // The fight is left behind while a tick is cut short: nothing of it is kept.
        Func<string, object> state = name => { var at = K("KingmakerMountedCombat.Integration.CavalierOpportunity").GetField(name, F); return at == null ? null : at.GetValue(null); };
        alone(); late = answer(false); within(late, () => Request(ally, foe)); CockatriceStubs.Refreshes = unit => { throw new InvalidOperationException("cut short"); }; try { cockatriceGame.CombatEngagementController.Tick(); } catch (InvalidOperationException) { } CockatriceStubs.Refreshes = null;
        bool kept = ((IList)state("following")).Count == 1; Invoke(K("KingmakerMountedCombat.Integration.CavalierOpportunity"), "Clear");
        Check(kept && ((IList)state("following")).Count == 0 && ((IList)state("waiting")).Count == 0 && ((IList)state("standing")).Count == 0 && new[] { "askedActor", "askedTarget", "watched" }.All(name => state(name) == null), "C05C-2 cleanup in a tick that was cut short keeps no unit of it");
        // Without the private members the pairs are shown in, Steal Glory is out and native alone delivers.
        fresh(false); seize(rider); solo(rider); Type patchPolicy = K("KingmakerMountedCombat.Integration.CavalierPatchPolicy"); GloryHook(null); Invoke(patchPolicy, "Apply", "Steal Glory", "UnitCombatEngagementController.m_ForceAttackOfOpportunity", (Action)(() => { throw new MissingFieldException("gone"); }), null);
        crit(ally, foe, 20, 19); int native = Owed().Count; once = Frames(rider, 4); GloryHook(cockatriceReported.Add); Check(native == 1 && once == 1 && left(rider) == 2, "C08A-2 with the private members of the native list lost, the feat's opportunity stays native's, one for one (" + native + ", " + once + ")");
        // The ally, the Cavalier or the foe is gone before the tick.
        foreach (string gone in new[] { "ally", "Cavalier", "foe" })
        {
            alone(); seize(rider); if (gone == "ally") { answer(true); ally.Descriptor.State.LifeState = UnitLifeState.Dead; } else { crit(ally, foe, 20, 19); (gone == "foe" ? foe : rider).Descriptor.State.LifeState = UnitLifeState.Dead; }
            int before = left(rider); came = Frames(rider, 3) + Opportunities(ally); Check(came == 0 && left(rider) == before && left(ally) == 3 && Queue().Count == 0, "C05C-2 the " + gone + " dies before the tick: no attack, nothing spent, nothing left in the native list");
        }
        // Turn-based combat uses the same list; there a unit's own turn gives its opportunities back (TurnController's preparation, set here).
        var turnsBased = FormatterServices.GetUninitializedObject(typeof(TurnBased.Controllers.CombatController)); Put(turnsBased, typeof(Kingmaker.Utility.CountingGuard), new Kingmaker.Utility.CountingGuard()); SetMember(cockatriceGame, "TurnBasedCombatController", turnsBased);
        fresh(true); learn("SO", false); seize(rider); solo(rider); CockatriceStubs.TurnBased = true; rider.CombatState.AttackOfOpportunityCount = 0; Forget(second, foe); crit(ally, foe, 20, 19); rider.CombatState.AttackOfOpportunityCount = 3; once = Frames(rider, 3); CockatriceStubs.TurnBased = false;
        Check(once == 0 && left(rider) == 3, "C05C-2 in turn-based combat: no opportunity at the critical hit, the own turn begins before the tick: nothing is made or spent for it");
        fresh(true); learn("SO", false); CockatriceStubs.TurnBased = true; Reaches(second, foe, false); crit(ally, foe, 20, 19); Reaches(second, foe, true); critical(); Frames(rider, 1); bool turns = CockatriceStubs.Struck.Count(a => ReferenceEquals(a.Initiator, rider)) == 1; once = Frames(second, 4); CockatriceStubs.TurnBased = false;
        Check(turns && once == 1 && left(second) == 2, "C05C-2 in turn-based combat too: one answer, and one opportunity for the other Cavalier on its critical hit");
    }

    // An attack command between its first blow and the end of its animations.
    sealed class FullAttack : UnitCommand
    {
        public FullAttack() : base(CommandType.Standard) { }
        public override bool CanStart { get { return true; } }
        public override bool IsInterruptible { get { return !IsActed; } }
        protected override ResultType OnAction() { return ResultType.None; }
        protected override void TriggerAnimation() { }
    }
    sealed class CavalierPassesOn : GameLogicComponent { }
    static BlueprintFeature passedOn; static int passCalls; static bool failsAfter;
    public static bool Near(ref float __result) { __result = 0.5f; return false; }
    // Ends a loop that would end the process; the cases ask for far fewer calls.
    public static bool Bounded() { return ++passCalls < 60; }
    public static void PassesOn(Kingmaker.Controllers.Combat.UnitCombatEngagementController __instance, UnitEntityData attacker, UnitEntityData target)
    {
        var list = (IList)Get(__instance, "m_ForceAttackOfOpportunity");
        if (attacker.Descriptor.Progression.Features.HasFact(passedOn))
            foreach (UnitEntityData unit in target.CombatState.EngagedBy)
                if (!ReferenceEquals(unit, attacker) && unit.Descriptor.Progression.Features.HasFact(passedOn) && !list.Cast<object>().Any(p => ReferenceEquals(Get(p, "Attacker"), unit) && ReferenceEquals(Get(p, "Target"), target))) __instance.ForceAttackOfOpportunity(unit, target);
        if (failsAfter) throw new InvalidOperationException("the other mod failed");
    }
    // Read only, where the mod and the one it needs are installed; null elsewhere.
    static MethodInfo InstalledPassesOn()
    {
        string mods = System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(Game).Assembly.Location), @"..\..\Mods")), flanking = System.IO.Path.Combine(mods, @"ProperFlanking2\ProperFlanking20.dll"), wild = System.IO.Path.Combine(mods, @"CallOfTheWild\CallOfTheWild.dll");
        if (!System.IO.File.Exists(flanking) || !System.IO.File.Exists(wild)) { Console.WriteLine("  Proper Flanking 2 is not installed here: only the stand-in of its postfix is run"); return null; }
        Assembly needed = Assembly.LoadFile(wild); AppDomain.CurrentDomain.AssemblyResolve += (o, e) => e.Name.StartsWith("CallOfTheWild,") ? needed : null;
        return Assembly.LoadFile(flanking).GetType("ProperFlanking20.PairedOpportuists.UnitCombatEngagementController_ForceAttackOfOpportunity_Patch", true).GetMethod("Postfix", F);
    }
    static bool failing;
    static void Failing() { if (failing) throw new InvalidOperationException("native failed"); }

    // The Hold order, through the product's rewriting of the one native write in UnitCommands.Run.
    static void CockatriceHold(Action setup, Func<UnitEntityData> cavalier, Func<UnitEntityData> horse, Func<UnitEntityData> enemy, Action strike)
    {
        Type bridge = K("KingmakerMountedCombat.Integration.MountedPatchController+PatchBridge"), patches = K("KingmakerMountedCombat.Integration.MountedPatchController+PatchMethods"), opportunity = K("KingmakerMountedCombat.Integration.CavalierOpportunity");
        FieldInfo bound = bridge.GetField("Service", F); object previous = bound.GetValue(null);
        var harmony = Harmony12.HarmonyInstance.Create("kmc.test.cavalier.cockatrice.hold");
        try
        {
            harmony.Patch(typeof(UnitCommands).GetMethods(F).Single(m => m.Name == "Run" && m.GetParameters().Length == 3), null, null, new Harmony12.HarmonyMethod(patches.GetMethod("NativeRunHoldTranspiler", F)));
            // Natively the loaded area, the game mode and the animation state.
            foreach (MethodBase free in new[] { Native(typeof(UnitEntityData), "get_IsDirectlyControllable"), Native(typeof(UnitState), "get_CanMove") }) harmony.Patch(free, new Harmony12.HarmonyMethod(typeof(CockatriceStubs).GetMethod("True", F)), null, null);
            harmony.Patch(Native(typeof(UnitCombatState), "AttackOfOpportunity"), new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("Failing", F)), null, null);
            foreach (bool mounted in new[] { false, true })
            {
                string where = "C05C-2 " + (mounted ? "mounted" : "on foot") + ", ";
                foreach (bool held in new[] { true, false }) foreach (bool amid in new[] { false, true })
                {
                    setup(); bound.SetValue(null, null); object controller = mounted ? Riding(bound, cavalier(), horse()) : null; UnitEntityData rider = cavalier();
                    Func<bool> restricted = () => mounted ? (bool)InvokeOn(controller, "AutomaticMovementForbidden", rider) : rider.AiMovementForbidden;
                    if (amid) { rider.Commands.Run(new FullAttack()); Act(); }
                    rider.HoldState = held; strike(); int made = Frames(rider, 3);
                    Check(made == 1 && rider.CombatState.AttackOfOpportunityCount == 2 && rider.HoldState == held && restricted() == held,
                        where + (held ? "holding" : "not holding") + (amid ? ", during a full attack" : "") + ": one attack, one spent, Hold and the freedom to pursue unchanged");
                    if (!held || amid) continue;   // natively a movement order waits behind a full attack
                    rider.Commands.Run(new UnitMoveTo(new UnityEngine.Vector3(5, 0, 0), 0)); Check(!rider.HoldState && !restricted(), where + "his next movement order ends the Hold as native ends it");
                }
                // Paid for and still unstarted behind the swings, when the target is lost.
                foreach (string lost in new[] { "changes sides", "leaves reach" }) foreach (bool asked in new[] { true, false })
                {
                    setup(); bound.SetValue(null, null); if (mounted) Riding(bound, cavalier(), horse()); UnitEntityData rider = cavalier(), foe = enemy(); var swings = new FullAttack(); rider.Commands.Run(swings); Act(); rider.HoldState = true;
                    if (asked) strike(); else cockatriceGame.CombatEngagementController.ForceAttackOfOpportunity(rider, foe);
                    int early = Frames(rider, 1); var reaction = rider.Commands.Free as UnitAttackOfOpportunity; bool waits = early == 0 && rider.CombatState.AttackOfOpportunityCount == 2 && reaction != null && !reaction.IsStarted;
                    if (lost == "changes sides") CockatriceStubs.Side[foe] = CockatriceStubs.Side[rider]; else Reaches(rider, foe, false);
                    int made = Frames(rider, 3); bool running = swings.IsRunning && ReferenceEquals(rider.Commands.Standard, swings) && rider.Commands.Free == null && rider.CombatState.AttackOfOpportunityCount == 2;
                    if (!asked) { Check(waits && made == 1 && running, where + "control: a native opportunity waiting behind his full attack strikes a foe that " + lost); continue; }
                    Check(waits && made == 0 && running && reaction.Result == UnitCommand.ResultType.Interrupt && rider.HoldState, where + "a foe that " + lost + " while the paid response waits behind his full attack is not attacked: the response is interrupted, its opportunity stays spent, the swings and the Hold go on");
                    CockatriceStubs.Side[foe] = 2; Reaches(rider, foe, true); strike();
                    Check(Frames(rider, 3) == 1 && rider.CombatState.AttackOfOpportunityCount == 1 && rider.HoldState && swings.IsRunning, where + "and the next critical hit on that foe, hostile and in reach again, is answered once");
                }
                setup(); bound.SetValue(null, null); if (mounted) Riding(bound, cavalier(), horse());
                cavalier().HoldState = true; cavalier().CombatState.AttackOfOpportunity(enemy()); Check(!cavalier().HoldState, where + "control: an ordinary native opportunity ends it");
                setup(); cavalier().HoldState = true; strike(); Invoke(opportunity, "TickStarting"); failing = true; bool thrown = false;
                try { Invoke(opportunity, "TickCompleted"); } catch (InvalidOperationException) { thrown = true; } finally { failing = false; }
                cavalier().CombatState.AttackOfOpportunity(enemy()); Check(thrown && !cavalier().HoldState, where + "a request that failed inside native leaves no protection behind for the next ordinary opportunity");
            }
        }
        finally { bound.SetValue(null, previous); harmony.UnpatchAll("kmc.test.cavalier.cockatrice.hold"); }
    }
    // The pair's claim on both actors, through which the product's patches find its service.
    static void Claim(object service, UnitEntityData rider, UnitEntityData mount)
    {
        Type serviceType = service.GetType(), registryType = serviceType.GetProperty("Ownership", F) != null ? serviceType.GetProperty("Ownership", F).PropertyType : serviceType.GetField("Ownership", F).FieldType;
        object registry = Activator.CreateInstance(registryType, F, null, new object[] { new Func<UnitEntityData, string>(unit => unit.UniqueId) }, null);
        Func<bool> ready = () => true; var claim = new object[] { cockatriceGame.Player, "campaign", rider, mount, 1L, service, ready, ready, ready, null, null, 6, null };
        if (!(bool)registryType.GetMethod("TryReserve", F).Invoke(registry, claim)) throw new InvalidOperationException("the pair was refused: " + claim[10]);
        registryType.GetMethod("Commit", F).Invoke(registry, new[] { claim[9] });
        if (serviceType.GetProperty("Ownership", F) != null) Field(service, "<Ownership>k__BackingField", registry); else Field(service, "Ownership", registry);
    }
    // A mounted pair as the Hold decision reads it: the real ownership registry, pair service, combat controller and its ledgers.
    static object Riding(FieldInfo bound, UnitEntityData rider, UnitEntityData mount)
    {
        Type serviceType = K("KingmakerMountedCombat.Integration.GameMountedRelationshipService"), controllerType = K("KingmakerMountedCombat.Integration.MountedCombatController");
        object controller = FormatterServices.GetUninitializedObject(controllerType), service = FormatterServices.GetUninitializedObject(serviceType);
        FieldInfo runtimeField = serviceType.GetField("runtime", F); object runtime = FormatterServices.GetUninitializedObject(runtimeField.FieldType);
        Field(runtime, "rider", rider); Field(runtime, "mount", mount); runtimeField.SetValue(service, runtime);
        Claim(service, rider, mount);
        SetMember(service, "CombatOwner", controller); Field(controller, "relationship", service);
        foreach (string part in new[] { "automaticRuns", "retainedOrder", "automaticGate", "mountHold" }) { FieldInfo f = controllerType.GetField(part, F); f.SetValue(controller, Activator.CreateInstance(f.FieldType, true)); }
        bound.SetValue(null, service);
        return controller;
    }
    static BlueprintFeature Bind(OutflankProvokeAttack part, BlueprintFeature feature) { part.OutflankFact = feature; return feature; }

    static void CockatriceTriumph()
    {
        BlueprintFeature feature = CockatriceFeature(cockatriceGraph, 15);
        var declare = (BlueprintAbility)Part<AddFacts>(feature).Facts.Single(); var resource = Part<AbilityResourceLogic>(declare);
        var apply = (ContextActionApplyBuff)Part<AbilityEffectRunAction>(declare).Actions.Actions.Single(); BlueprintBuff buff = apply.Buff;
        // What the native apply action does with its own fields (its error branch reads a name from the engine, so it cannot be compiled here).
        Action<UnitEntityData> run = unit => { var context = new MechanicsContext(unit, unit.Descriptor, declare); unit.Descriptor.AddBuff(buff, context, apply.DurationValue.Calculate(context).Seconds); };
        StatType[] raised = StatTypeHelper.Skills.Concat(StatTypeHelper.Saves).Concat(new[] { StatType.AC, StatType.AdditionalAttackBonus, StatType.AdditionalDamage }).ToArray();
        Func<UnitEntityData, int[]> values = unit => raised.Select(s => unit.Descriptor.Stats.GetStat(s).ModifiedValue).ToArray();
        Func<UnitEntityData, StatType, int> check = (unit, stat) => { CockatriceStubs.Dice.Enqueue(10); return Rulebook.Trigger<RuleSkillCheck>(new ScriptedCheck(unit, stat, 10)).RollResult - 10; };

        foreach (int charisma in new[] { 6, 10, 11, 14, 24 })
        {
            Reset(); var unit = Actor("rider", true, 15, charisma, 15); int c = Math.Max(0, (charisma - 10) / 2);
            int[] before = values(unit); int strength = check(unit, StatType.Strength), intimidate = check(unit, StatType.CheckIntimidate);
            run(unit);
            Check(values(unit).Select((v, i) => v - before[i]).All(d => d == c) && check(unit, StatType.Strength) - strength == c && check(unit, StatType.CheckIntimidate) - intimidate == c,
                "C05C-3 Charisma " + charisma + " gives +" + c + " on every skill, all saves, AC, attack and damage rolls, and once on an ability check and an Intimidate check");
            Clock(5.9); unit.Descriptor.Buffs.Tick(); bool lasting = unit.Descriptor.Buffs.HasFact(buff); Clock(6); unit.Descriptor.Buffs.Tick();
            Check(lasting && !unit.Descriptor.Buffs.HasFact(buff) && values(unit).SequenceEqual(before) && check(unit, StatType.Strength) == strength, "C05C-3 Charisma " + charisma + ": one round, then every value is back");
        }
        Reset(); var rider = Actor("rider", true, 15, 18, 15); var foe = Actor("foe", false, 0, 10); var mount = Actor("mount", true, 0, 10); ridingIt = rider; ridden = mount; foe.Descriptor.Stats.AC.BaseValue = 25;
        rider.Descriptor.Stats.AC.AddModifier(3, (Fact)null, "item", ModifierDescriptor.Competence); int armor = rider.Descriptor.Stats.AC.ModifiedValue;
        run(rider);
        Check(rider.Descriptor.Stats.AC.ModifiedValue == armor + 1 && rider.Descriptor.Stats.AC.Touch == armor + 1 && rider.Descriptor.Stats.AC.FlatFooted == armor + 1, "C05C-3 competence does not stack: +4 over an existing +3 adds 1, on touch and flat-footed AC too");
        rider.Descriptor.Stats.Charisma.BaseValue = 30; var held = rider.Descriptor.Buffs.GetBuff(buff); held.TurnOff(false); held.TurnOn(); held.Deactivate(); held.Activate();
        Check(rider.Descriptor.Stats.AC.ModifiedValue == armor + 1, "C05C-3 C is taken when the moment begins: a later Charisma change, load, area change or suppression does not move it");
        Check(Roll(rider, foe, AttackType.Melee, null, 20).IsCriticalConfirmed && Roll(rider, foe, AttackType.Ranged, null, 20).IsCriticalConfirmed, "C05C-3 the Cavalier's threat is confirmed without a roll, melee or ranged");
        var plain = Roll(rider, foe, AttackType.Melee, null, 15);
        Check(plain.IsHit && !plain.IsCriticalRoll && !plain.IsCriticalConfirmed, "C05C-3 a hit that does not threaten is not a critical hit");
        var immune = Roll(rider, foe, AttackType.Melee, roll => roll.ImmuneToCriticalHit = true, 20);
        Check(immune.IsHit && !immune.IsCriticalConfirmed, "C05C-3 critical immunity is respected");
        var forced = Roll(rider, foe, AttackType.Melee, roll => { roll.AutoHit = true; roll.AutoCriticalThreat = true; roll.ImmuneToCriticalHit = true; });
        Check(forced.IsHit && !forced.IsCriticalConfirmed && !forced.AutoCriticalConfirmation, "C05C-3 an automatic hit, whose native path ignores critical immunity, is not confirmed by the moment");
        var miss = Roll(rider, foe, AttackType.Melee, null, 1); Check(!miss.IsHit && !miss.IsCriticalConfirmed, "C05C-3 a miss stays a miss");
        Check(!Roll(mount, foe, AttackType.Melee, null, 20, 1).IsCriticalConfirmed && Bonus(mount, foe, AttackType.Melee) == 0, "C05C-3 the mount still rolls its own confirmation and gets no bonus");
        held.Remove(); Check(!Roll(rider, foe, AttackType.Melee, null, 20, 1).IsCriticalConfirmed, "C05C-3 after the moment the Cavalier rolls confirmations again");

        declare.MaterialComponent = new BlueprintAbility.MaterialComponentData();   // the native constructor's own default, which a detached blueprint lacks
        // The real command through the native slots, start conditions and cooldown charging; only the cast's effects are left out.
        foreach (bool costless in new[] { true, false })
        {
            Reset(); rider = Actor("rider", true, 15, 14, 15); Ability fact = rider.Descriptor.Abilities.Enumerable.Single(f => ReferenceEquals(f.Blueprint, declare)); BlueprintComponent[] whole = declare.ComponentsArray;
            if (!costless) declare.ComponentsArray = whole.Where(part => part.GetType().Name != "CavalierCostlessAction").ToArray();
            try
            {
                UnitCombatState.Cooldowns now = rider.CombatState.Cooldown; now.MoveAction = 1.5f; now.StandardAction = 2.5f; now.SwiftAction = 0.5f; now.Initiative = 1;
                var command = new UnitUseAbility(fact.Data, rider); rider.Commands.Run(command); Act(); bool early = command.IsStarted; now.Initiative = 0; Act();
                var pools = rider.Descriptor.Resources; var daily = (BlueprintScriptableObject)resource.RequiredResource;
                Check(!early && command.IsActed && command.Result == UnitCommand.ResultType.Success && pools.GetResourceAmount(daily) == 0 && !fact.Data.IsAvailable, "C05C-3 the moment's command waits for initiative as native asks, acts, and spends the one use; a second is refused" + (costless ? "" : " (control ability)"));
                Check(now.MoveAction == (costless ? 1.5f : 3f) && now.StandardAction == 2.5f && now.SwiftAction == 0.5f, costless ? "C05C-3 in real time it leaves the running movement, standard and swift cooldowns exactly as they were" : "C05C-3 control: without the exemption native charges three seconds of movement");
                if (!costless) continue;
                CockatriceStubs.TurnBased = true; actions.UpdateCooldowns(command); CockatriceStubs.TurnBased = false;
                Check(now.MoveAction == 1.5f && now.StandardAction == 2.5f && now.SwiftAction == 0.5f, "C05C-3 nor does the turn-based charge touch any of them");
            }
            finally { declare.ComponentsArray = whole; }
        }
        Reset(); rider = Actor("rider", true, 15, 18, 15);

        UnitAbilityResourceCollection pool = rider.Descriptor.Resources; var use = (BlueprintScriptableObject)resource.RequiredResource; int first = pool.GetResourceAmount(use);
        pool.Spend(use, resource.Amount);
        Check(first == 1 && pool.GetResourceAmount(use) == 0 && !pool.HasEnoughResource(use, resource.Amount), "C05C-3 one use a day: a second activation finds no use");
        var saved = new UnitAbilityResourceCollection(rider.Descriptor); saved.PersistantResources = pool.PersistantResources;
        Check(saved.ContainsResource(use) && saved.GetResourceAmount(use) == 0, "C05C-3 the spent use survives the native save form"); pool.Restore(use);
        Check(pool.GetResourceAmount(use) == 1, "C05C-3 a rest restores exactly one");
        FieldInfo[] stored = buff.ComponentsArray.Single().GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Where(f => f.IsDefined(typeof(Newtonsoft.Json.JsonPropertyAttribute), false)).ToArray();
        Check(stored.Select(f => f.FieldType).OrderBy(t => t.Name).SequenceEqual(new[] { typeof(bool), typeof(int) }), "C05C-3 the taken value is saved with the buff in the native component data form");
    }
}
