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
        public static readonly List<UnitAttackOfOpportunity> Attacks = new List<UnitAttackOfOpportunity>();
        public static readonly List<string> Faults = new List<string>();
        public static readonly Kingmaker.Items.Slots.WeaponSlot Hand = (Kingmaker.Items.Slots.WeaponSlot)FormatterServices.GetUninitializedObject(typeof(Kingmaker.Items.Slots.WeaponSlot));
        public static UnitEntityView View;
        public static int WeaponBonus, DamageTotal; public static bool CriticalStrike;

        public static bool Skip() { return false; }
        public static bool False(ref bool __result) { __result = false; return false; }
        public static bool True(ref bool __result) { __result = true; return false; }
        public static bool MemoryOf(ref UnitGroupMemory __result) { __result = (UnitGroupMemory)FormatterServices.GetUninitializedObject(typeof(UnitGroupMemory)); return false; }
        public static bool Words(ref string __result) { __result = "unit"; return false; }
        public static bool RootOf(ref BlueprintRoot __result) { __result = Root; return false; }
        public static bool Crits(ref CriticalHitPower __result) { __result = CriticalHitPower.Normal; return false; }
        public static bool Adjust(ref StatsAdjustmentsType __result) { __result = StatsAdjustmentsType.None; return false; }
        // The scripted dice, in order; an unscripted roll is an error, so no case can pass on a lucky number.
        public static int Next() { if (Dice.Count == 0) throw new InvalidOperationException("unscripted die"); return Dice.Dequeue(); }
        public static bool Die(DiceFormula formula, ref int __result) { __result = formula.Rolls == 0 ? 0 : Next(); return false; }
        public static bool Concealed(ref Concealment __result) { __result = Concealment.None; return false; }
        public static bool Reaches(UnitEntityData unit, UnitEntityData enemy, ref bool __result) { __result = Reach.Contains(unit.UniqueId + ">" + enemy.UniqueId); return false; }
        public static bool Threat(ref Kingmaker.Items.Slots.WeaponSlot __result) { __result = Hand; return false; }
        public static bool Enemy(UnitEntityData __instance, UnitEntityData unit, ref bool __result) { __result = Party.Contains(__instance) != Party.Contains(unit); return false; }
        public static bool Player(UnitEntityData __instance, ref bool __result) { __result = !Party.Contains(__instance); return false; }
        public static bool Motion(UnitEntityData __instance, ref bool __result) { __result = Moving.Contains(__instance); return false; }
        public static bool Run(UnitCommand cmd) { Attacks.Add((UnitAttackOfOpportunity)cmd); return false; }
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
        public static void NoParticles(Buff __instance) { }
        // Object.name is an engine call: the same native overload that takes the component's name receives the component's type name.
        public static ModifiableValue.Modifier Named(ModifiableValue stat, int value, GameLogicComponent source, ModifierDescriptor desc) { return (object)source == null ? stat.AddModifier(value, null, null, desc) : stat.AddModifier(value, source.Fact, source.GetType().Name, desc); }
        public static bool Fault(Exception ex) { Faults.Add(ex.GetType().Name + ": " + ex.Message + " " + ex.StackTrace); return false; }
        // The weapon rule's animation, projectiles, precision and log are not run: its native statistics and damage bundle are, on a confirmed critical.
        public static bool Strike(RuleAttackWithWeapon __instance)
        {
            Rulebook.Trigger(__instance.WeaponStats);
            WeaponBonus = __instance.WeaponStats.DamageDescription[0].Bonus;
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
    static int cockatriceUnits;

    static MethodInfo standIn;
    static string calledName;
    static int rerouted;
    static IEnumerable<Harmony12.CodeInstruction> Reroute(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (Harmony12.CodeInstruction instruction in instructions)
        {
            var called = instruction.operand as MethodInfo;
            if (called != null && called.Name == calledName && (typeof(Fact).IsAssignableFrom(called.DeclaringType) || typeof(ModifiableValue).IsAssignableFrom(called.DeclaringType))) { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = standIn; rerouted++; }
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
    static void Clock(double seconds) { cockatriceGame.Player.GameTime = TimeSpan.FromDays(40) + TimeSpan.FromSeconds(seconds); }
    static void Reset()
    {
        foreach (UnitEntityData unit in field.ToArray())
            foreach (Fact fact in unit.Descriptor.Progression.Features.RawFacts.Concat(unit.Descriptor.Buffs.RawFacts).Concat(unit.Descriptor.Logic.RawFacts).ToArray()) if (fact.Active) fact.Deactivate();
        field.Clear(); ridden = ridingIt = null; CockatriceStubs.Reach.Clear(); CockatriceStubs.Party.Clear(); CockatriceStubs.Moving.Clear(); CockatriceStubs.Attacks.Clear(); CockatriceStubs.Dice.Clear();
        cockatriceGame.State.Units.All.Clear();
        var queue = cockatriceGame.CombatEngagementController;
        ((IList)Get(queue, "m_ForceAttackOfOpportunity")).Clear();
        Clock(0);
    }
    static UnitEntityData Actor(string id, bool party, int cavalier, int charisma, params int[] orderLevels)
    {
        UnitDescriptor d = Unit(cockatriceRace, false, cavalier > 0 ? (BlueprintCharacterClass)Get(cockatriceGraph, "Class") : null, cavalier);
        UnitEntityData unit = Entity(d, id + "-" + (++cockatriceUnits));
        d.Progression.Features.RawFacts.Clear();
        Put(d, typeof(BuffCollection), new BuffCollection(d)); Put(d, typeof(UnitState), new UnitState(d)); Put(d, typeof(CharacterStats), new CharacterStats(d));
        Put(d, typeof(UnitPartsManager), new UnitPartsManager(d)); Put(d, typeof(AbilityCollection), new AbilityCollection(d)); Put(d, typeof(UnitAbilityResourceCollection), new UnitAbilityResourceCollection(d));
        d.Stats.BaseAttackBonus.BaseValue = 10; d.Stats.Charisma.BaseValue = charisma;
        foreach (ModifiableValue stat in new ModifiableValue[] { d.Stats.Strength, d.Stats.Dexterity, d.Stats.Constitution, d.Stats.Intelligence, d.Stats.Wisdom }) stat.BaseValue = 10;
        Put(unit, typeof(UnitCombatState), new UnitCombatState(unit));
        Put(unit, typeof(UnitCommands), new UnitCommands(unit));
        typeof(Kingmaker.EntitySystem.EntityDataBase).GetProperty("View", F).GetSetMethod(true).Invoke(unit, new object[] { CockatriceStubs.View });
        typeof(UnitCombatState).GetField("m_InCombat", F).SetValue(unit.CombatState, true);
        unit.CombatState.AttackOfOpportunityCount = 3;
        if (party) CockatriceStubs.Party.Add(unit);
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
    static Feature Give(UnitEntityData unit, string name, GameLogicComponent part, Action<BlueprintFeature> bind)
    {
        var feature = New<BlueprintFeature>(name); feature.Ranks = 1; feature.ComponentsArray = new BlueprintComponent[] { part };
        if (bind != null) bind(feature);
        return unit.Descriptor.Progression.Features.AddFeature(feature);
    }

    public static int RunCockatrice(Assembly product)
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
        // A native method whose own body calls the engine cannot be compiled here, so it cannot be patched: its callers' one call of it is
        // rewritten to the stand-in, the rest of each caller stays native.
        Action<MethodBase, string, string> reroute = (caller, called, name) =>
        {
            calledName = called; standIn = typeof(CockatriceStubs).GetMethod(name, F); rerouted = 0;
            harmony.Patch(caller, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("Reroute", F)));
            if (rerouted != 1) throw new InvalidOperationException(caller + " calls " + called + " " + rerouted + " times");
        };
        // Game's construction reaches the engine: its constructor body is skipped, then the prepared instance is installed.
        stub(typeof(Game).GetConstructor(F & ~BindingFlags.Static, null, Type.EmptyTypes, null), "Skip");
        FieldInfo instance = typeof(Game).GetField("s_Instance", F);
        object held = instance.GetValue(null);
        BlueprintBuff mark = null;
        var reported = new List<string>();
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
            stub(typeof(UnitDescriptor).GetMethod("ToString"), "Words"); stub(Native(typeof(UnitDescriptor), "get_IsPlayerFaction"), "False"); stub(Native(entity, "get_IsPlayersEnemy"), "Player"); stub(Native(entity, "IsEnemy"), "Enemy"); stub(Native(entity, "get_HasMotionThisTick"), "Motion");
            stub(Native(typeof(Kingmaker.EntitySystem.EntityDataBase), "get_IsInGame"), "True");
            stub(Native(reach, "IsEngage"), "Reaches"); stub(Native(reach, "GetThreatHand"), "Threat"); stub(Native(typeof(UnitState), "get_CanAct"), "True");
            stub(Native(typeof(UnitState), "UpdateStatusEffect"), "Skip");
            stub(typeof(UnitGroupMemory).GetMethod("Contains", new[] { entity }), "True"); stub(Native(entity, "get_Memory"), "MemoryOf"); stub(Native(typeof(UnitCombatEngagementController), "TickUnit"), "Skip");
            stub(typeof(UnitCommands).GetMethods(F).Single(m => m.Name == "Run" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(UnitCommand)), "Run");
            stub(Native(typeof(TurnBased.Controllers.CombatController), "IsInTurnBasedCombat"), "False");
            reroute(facts.GetConstructor(F & ~BindingFlags.Static, null, new[] { typeof(BlueprintFact), facts }, null), "InitializeLogicInternal", "Components");
            foreach (Type by in new[] { facts, typeof(BlueprintFact) }) reroute(typeof(FactCollection).GetMethod("RemoveFact", F, null, new[] { by }, null), "Dispose", "Disposed");
            reroute(Native(typeof(RuleAttackRoll), "OnTrigger"), "SelectMissReason", "Missed");
            reroute(Native(typeof(Buff), "Activate"), "SpawnParticleEffect", "NoParticles");
            foreach (Type stat in new[] { typeof(ModifiableValueArmorClass), typeof(ModifiableValueInitiative) }) reroute(Native(stat, "UpdateInternalModifiers"), "AddModifier", "Named");
            foreach (MethodBase caller in new[] { "CavalierSoleThreatDamage", "CavalierBraggartBonus", "CavalierTriumphBonus" }.Select(name => K("KingmakerMountedCombat.Integration." + name)).SelectMany(type => type.GetMethods(F | BindingFlags.DeclaredOnly))
                .Where(m => m.Name.Contains("<OnTurnOn>") || m.Name == "OnEventAboutToTrigger" && m.GetParameters()[0].ParameterType != typeof(RuleApplyBuff) &&
                    (m.DeclaringType.Name != "CavalierTriumphBonus" ? m.GetParameters()[0].ParameterType != typeof(RuleSkillCheck) : m.GetParameters()[0].ParameterType == typeof(RuleSkillCheck))))
                reroute(caller, "AddModifier", "Named");
            // The native log writes through the engine: exceptions are collected and fail the run, the rest is dropped.
            foreach (MethodInfo log in Type.GetType("UberDebug, Assembly-CSharp-firstpass", true).GetMethods(BindingFlags.Static | BindingFlags.Public).Where(m => m.ReturnType == typeof(void)))
                stub(log, log.GetParameters().Any(p => p.Name == "ex") ? "Fault" : "Skip");
            stub(typeof(RuleAttackWithWeapon).GetMethod("OnTrigger", F), "Strike");
            // The product's own two hooks on the native methods it names.
            harmony.Patch(typeof(Demoralize).GetMethod("RunAction", F), null, new Harmony12.HarmonyMethod(patches.GetMethod("CavalierDemoralizePostfix", F)), new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("ScriptedChecks", F)));
            harmony.Patch(typeof(UnitCombatEngagementController).GetMethod("ForceAttackOfOpportunity", F), new Harmony12.HarmonyMethod(patches.GetMethod("CavalierForcedOpportunityPrefix", F)), null, null);

            cockatriceNatives = NativeLibrary();
            cockatriceGraph = Register(cockatriceNatives.ById, cockatriceNatives.All);
            cockatriceRace = cockatriceNatives.Human;
            mark = (BlueprintBuff)Get(cockatriceGraph, "ChallengeMark");
            var reader = typeof(CavalierChassisProbe).GetMethod("GraphReader", F).MakeGenericMethod(cockatriceGraph.GetType()).Invoke(null, new[] { cockatriceGraph });
            var session = new object();
            Invoke(service, "Start", new object[] { new Action<string>(reported.Add), reader, new Func<object>(() => session), new Func<IEnumerable<UnitEntityData>>(() => field), new Action<Buff>(b => b.Remove()) });
            K("KingmakerMountedCombat.Integration.CavalierCockatrice").GetField("MountOf", F).SetValue(null, (Func<UnitEntityData, UnitEntityData>)(unit => ReferenceEquals(unit, ridingIt) ? ridden : null));
            CockatriceChallenge(mark); CockatriceFeat(); CockatriceDemoralize(); CockatriceGlory(); CockatriceTriumph();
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
        Console.WriteLine("CAVALIER COCKATRICE RULES PASS=" + passed + " FAIL=" + failures.Count);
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
        var mount = Actor("mount", true, 0, 10); var ally = Actor("ally", true, 0, 10); var foreign = Actor("other rider's mount", true, 0, 10);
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
        foreach (var third in new[] { new { unit = ally, name = "a threatening ally" }, new { unit = foreign, name = "another rider's mount" }, new { unit = other, name = "a companion of the mark" } })
        {
            Reaches(third.unit, target, true); int with = Damage(rider, target, AttackType.Melee, false);
            Reaches(third.unit, target, false); int without = Damage(rider, target, AttackType.Melee, false);
            Check(with == 0 && without == 3, "C05C-1 " + third.name + " within threat ends the bonus, and near without threatening restores it");
        }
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
    }

    static void CockatriceGlory()
    {
        // Attacker's d20, then the confirmation's; a x2 weapon threatens on 20.
        Func<UnitEntityData, UnitEntityData, int, int, RuleAttackRoll> crit = (by, on, die, confirm) => Roll(by, on, AttackType.Melee, null, die, confirm);
        UnitEntityData rider = null, foe = null, ally = null, mount = null;
        Action setup = () =>
        {
            Reset(); rider = Actor("rider", true, 8, 10, 8); foe = Actor("foe", false, 0, 10); ally = Actor("ally", true, 0, 10); mount = Actor("mount", true, 0, 10); foe.Descriptor.Stats.AC.BaseValue = 25;
            ridingIt = rider; ridden = mount; foreach (var unit in new[] { rider, ally, mount }) Reaches(unit, foe, true);
        };
        // The genuine native tick: the queue, then UnitCombatState.AttackOfOpportunity with its own eligibility and allowance.
        Func<int> tick = () => { CockatriceStubs.Attacks.Clear(); cockatriceGame.CombatEngagementController.Tick(); return CockatriceStubs.Attacks.Count; };

        foreach (string who in new[] { "ally", "mount" })
        {
            setup(); crit(who == "ally" ? ally : mount, foe, 20, 19); int left = rider.CombatState.AttackOfOpportunityCount;
            Check(tick() == 1 && ReferenceEquals(CockatriceStubs.Attacks[0].Target, foe) && left == 3 && rider.CombatState.AttackOfOpportunityCount == 2 && tick() == 0, "C05C-2 a confirmed critical hit by the " + who + " gives one attack of opportunity on that foe from the native allowance");
        }
        setup(); crit(rider, foe, 20, 19); Check(tick() == 0, "C05C-2 never on his own critical hit");
        setup(); crit(ally, foe, 20, 1); Check(tick() == 0, "C05C-2 never on an unconfirmed threat");
        setup(); Check(Roll(ally, foe, AttackType.Melee, null, 15).IsHit, "C05C-2 control: an ordinary hit"); Check(tick() == 0, "C05C-2 never on an ordinary hit");
        setup(); Reaches(rider, foe, false); crit(ally, foe, 20, 19); Check(tick() == 0, "C05C-2 never once the foe is out of the Cavalier's reach, although still registered as engaged");
        setup(); rider.CombatState.AttackOfOpportunityCount = 0; crit(ally, foe, 20, 19); Check(Queue().Count == 0 && tick() == 0, "C05C-2 never with the allowance exhausted");
        setup(); crit(ally, foe, 20, 19); foe.Descriptor.State.LifeState = UnitLifeState.Dead; Check(tick() == 0 && rider.CombatState.AttackOfOpportunityCount == 3, "C05C-2 a victim killed by the critical hit costs no attack of opportunity");
        setup(); foe.Descriptor.State.LifeState = UnitLifeState.Dead; crit(ally, foe, 20, 19); Check(Queue().Count == 0, "C05C-2 never on a dead victim");
        setup(); Reaches(rider, ally, true); crit(foe, ally, 20, 19); Check(tick() == 0, "C05C-2 never on an ally in reach whom a foe hits critically");
        setup(); Roll(ally, foe, AttackType.Melee, roll => roll.ImmuneToCriticalHit = true, 20); Check(tick() == 0, "C05C-2 never when the victim is immune to critical hits");
        setup(); rider.Descriptor.Progression.Features.RemoveFact(CockatriceFeature(cockatriceGraph, 8)); crit(ally, foe, 20, 19); Check(tick() == 0, "C05C-2 nothing once the feature is gone");

        setup(); crit(ally, foe, 20, 19); crit(mount, foe, 20, 19);
        Check(tick() == 2 && rider.CombatState.AttackOfOpportunityCount == 1, "C05C-2 two separate critical hits in one moment give two: no round lockout");

        // Native overlaps, before and after the feature in the bus order.
        Action<UnitEntityData> seize = unit => { var part = New<SiezeTheMoment>("$Seize"); Give(unit, "Seize", part, f => part.SiezeTheMomentFact = f); };
        Action<UnitEntityData[]> outflank = units => { var part = New<OutflankProvokeAttack>("$Outflank"); BlueprintFeature shared = null; foreach (var unit in units) { if (shared == null) Give(unit, "Outflank", part, f => shared = part.OutflankFact as BlueprintFeature ?? Bind(part, f)); else unit.Descriptor.Progression.Features.AddFeature(shared); } };
        Action solo = () => rider.Descriptor.State.Features.SoloTactics.Retain();
        setup(); rider.Descriptor.Progression.Features.RemoveFact(CockatriceFeature(cockatriceGraph, 8)); seize(rider); outflank(new[] { ally, rider }); solo(); crit(ally, foe, 20, 19);
        Check(Queue().Count(u => ReferenceEquals(u, rider)) == 2, "C05C-2 control: without Steal Glory the native Seize the Moment and Outflank queue two responses to one strike");
        foreach (bool nativeFirst in new[] { true, false })
        {
            setup();
            if (nativeFirst) { rider.Descriptor.Progression.Features.RemoveFact(CockatriceFeature(cockatriceGraph, 8)); seize(rider); rider.Descriptor.Progression.Features.AddFeature(CockatriceFeature(cockatriceGraph, 8)); } else seize(rider);
            outflank(new[] { ally, rider }); solo(); crit(ally, foe, 20, 19);
            Check(Queue().Count(u => ReferenceEquals(u, rider)) == 1 && tick() == 1 && rider.CombatState.AttackOfOpportunityCount == 2, "C05C-2 with Steal Glory, Seize the Moment (" + (nativeFirst ? "before" : "after") + " it) and Outflank together answer one strike once");
            crit(ally, foe, 20, 19); Check(tick() == 1, "C05C-2 and the next strike is answered again");
        }
        setup(); var chance = New<Opportunist>("$Opportunist"); Give(rider, "Opportunist", chance, null); var strike = crit(ally, foe, 20, 19);
        var hurt = new RuleDealDamage(ally, foe, new DamageBundle(Arm(AttackType.Melee), Size.Medium, new PhysicalDamage(new DiceFormula(1, DiceType.One), PhysicalDamageForm.Slashing))) { AttackRoll = strike };
        cockatriceGame.Rulebook.Context.PushEvent(hurt); chance = (Opportunist)rider.Descriptor.Progression.Features.RawFacts.Last().Components.Single(); chance.OnEventDidTrigger(hurt); cockatriceGame.Rulebook.Context.PopEvent(hurt);
        Check(Queue().Count == 1, "C05C-2 Opportunist on that strike's damage adds no second response");
        cockatriceGame.CombatEngagementController.ForceAttackOfOpportunity(rider, foe); Check(Queue().Count == 2, "C05C-2 a later independent trigger outside any strike still works");
        var maneuver = new RuleCombatManeuver(ally, foe, CombatManeuver.Trip); cockatriceGame.Rulebook.Context.PushEvent(strike); cockatriceGame.Rulebook.Context.PushEvent(maneuver);
        cockatriceGame.CombatEngagementController.ForceAttackOfOpportunity(rider, foe); cockatriceGame.Rulebook.Context.PopEvent(maneuver);
        cockatriceGame.CombatEngagementController.ForceAttackOfOpportunity(ally, foe); cockatriceGame.CombatEngagementController.ForceAttackOfOpportunity(ally, foe); cockatriceGame.Rulebook.Context.PopEvent(strike);
        Check(Queue().Count == 5, "C05C-2 a maneuver that follows the strike is independent, and a unit without Steal Glory keeps the native queue");

        // Two Cavaliers with Steal Glory: an attack the feature gave never feeds the other one's; an ordinary one does.
        setup(); var second = Actor("second", true, 8, 10, 8); Reaches(second, foe, true);
        crit(ally, foe, 20, 19); Check(tick() == 2, "C05C-2 two Cavaliers each answer an ally's critical hit once");
        Roll(rider, foe, AttackType.Melee, roll => roll.RuleAttackWithWeapon.IsAttackOfOpportunity = true, 20, 19);
        Check(tick() == 0, "C05C-2 a critical hit scored by the attack Steal Glory gave starts no chain");
        Roll(rider, foe, AttackType.Melee, roll => roll.RuleAttackWithWeapon.IsAttackOfOpportunity = true, 20, 19);
        Check(tick() == 1, "C05C-2 an ordinary attack of opportunity's critical hit still counts for the other Cavalier");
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

        UnitAbilityResourceCollection pool = rider.Descriptor.Resources; var use = (BlueprintScriptableObject)resource.RequiredResource; int first = pool.GetResourceAmount(use);
        pool.Spend(use, resource.Amount);
        Check(first == 1 && pool.GetResourceAmount(use) == 0 && !pool.HasEnoughResource(use, resource.Amount), "C05C-3 one use a day: a second activation finds no use");
        var saved = new UnitAbilityResourceCollection(rider.Descriptor); saved.PersistantResources = pool.PersistantResources;
        Check(saved.GetResourceAmount(use) == 0, "C05C-3 the spent use survives the native save form"); pool.Restore(use);
        Check(pool.GetResourceAmount(use) == 1, "C05C-3 a rest restores exactly one");
        FieldInfo[] stored = buff.ComponentsArray.Single().GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Where(f => f.IsDefined(typeof(Newtonsoft.Json.JsonPropertyAttribute), false)).ToArray();
        Check(stored.Select(f => f.FieldType).OrderBy(t => t.Name).SequenceEqual(new[] { typeof(bool), typeof(int) }), "C05C-3 the taken value is saved with the buff in the native component data form");
    }
}
