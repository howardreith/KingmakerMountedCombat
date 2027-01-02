using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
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
using Kingmaker.UnitLogic.Alignments;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Class.LevelUp.Actions;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Newtonsoft.Json.Linq;

// Cavalier Sprint 05A (Order of the Sword) on the compiled product. The registered components run on live facts subscribed to the genuine
// event bus; the genuine rulebook triggers genuine attack, weapon, damage-preparation, damage and saving throw rules on genuine character
// statistics; the genuine level-up state and SelectFeature ask the product's selections. What needs a loaded world is stubbed and named
// below (Stub*). Offline evidence only.
public static partial class CavalierChassisProbe
{
    static readonly Queue<int> swordRolls = new Queue<int>();
    static int swordArmor, swordSeams;
    static readonly List<string> reported = new List<string>();

    public static bool StubSkip() { return false; }
    // The native rulebook and facts catch and log a fault: here every logged exception is a failure of the probe.
    public static bool StubFault(Exception ex) { reported.Add(ex.ToString()); return false; }
    // The native AddModifier overload that takes a component reads its Unity name, which the engine alone can answer. The calls here
    // (the product's, and the derived statistics' own) go
    // to the native overload that takes the fact and that name instead; nothing else in those methods changes.
    public static ModifiableValue.Modifier StubModifier(ModifiableValue stat, int value, GameLogicComponent source, ModifierDescriptor descriptor) { return ReferenceEquals(source, null) ? stat.AddModifier(value, (Fact)null, null, descriptor) : stat.AddModifier(value, source.Fact, names[source], descriptor); }
    public static AttackResult StubMiss(ModifiableValueArmorClass armor, bool flatfooted, bool touch) { return AttackResult.Miss; }
    public static IEnumerable<Harmony12.CodeInstruction> StubCalls(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            var called = instruction.operand as MethodInfo;
            if (called != null && called.Name == "get_CritsOnParty") { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierChassisProbe).GetMethod("StubCrits", F); }
            // Which kind of miss the log names is an engine random number.
            if (called != null && called.Name == "SelectMissReason") { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierChassisProbe).GetMethod("StubMiss", F); }
            if (called != null && called.Name == "AddModifier") { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierChassisProbe).GetMethod("StubModifier", F); swordSeams++; }
            yield return instruction;
        }
    }
    public static bool StubYes(ref bool __result) { __result = true; return false; }
    public static bool StubNo(ref bool __result) { __result = false; return false; }
    public static bool StubConcealment(ref Concealment __result) { __result = Concealment.None; return false; }
    // The dice: scripted d20 results in order. Every weapon attack here is maximized; only a weapon's damage dealt without an attack rolls, always 5.
    public static bool StubDie(DiceFormula formula, ref int __result)
    {
        if (formula.Dice == DiceType.D20) __result = swordRolls.Dequeue(); else if (formula.Dice == DiceType.One) __result = formula.Rolls; else if (swordThrown) __result = 5; else throw new InvalidOperationException("unexpected " + formula);
        return false;
    }
    static bool swordThrown;
    // The weapon in hand, which the native action reads from the caster's body.
    static ItemEntityWeapon swordHand;
    public static bool StubHand(ref Kingmaker.Items.Slots.WeaponSlot __result) { __result = Blank<Kingmaker.Items.Slots.WeaponSlot>(); return false; }
    public static bool StubHeld(ref ItemEntityWeapon __result) { __result = swordHand; return false; }
    static readonly List<RuleDealDamage> swordDeals = new List<RuleDealDamage>();
    static readonly List<string> swordLog = new List<string>();
    // The player's difficulty setting (the settings screens hold it). Replaced at its calls: the getter is small enough to be compiled into them.
    public static Kingmaker.UI.SettingsUI.CriticalHitPower StubCrits(GameDifficulty difficulty) { return Kingmaker.UI.SettingsUI.CriticalHitPower.Normal; }
    public static bool StubArmor(RuleCalculateAC __instance) { Put(__instance, "TargetAC", swordArmor); return false; }
    // Damage delivery without a view, hit points or difficulty: the native preparation and calculation themselves still run.
    public static bool StubDeal(RuleDealDamage __instance)
    {
        Rulebook.Trigger(new RulePrepareDamage(__instance));
        swordDeals.Add(__instance);
        var calculate = new RuleCalculateDamage(__instance);
        Put(__instance, "Calculate", calculate);
        Rulebook.Trigger(calculate);
        return false;
    }

    // A field, or the field behind a property, wherever in the type's hierarchy it is declared.
    static void Put(object target, string member, object value)
    {
        for (Type type = target.GetType(); type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(member, F) ?? type.GetField("<" + member + ">k__BackingField", F);
            if (field != null) { field.SetValue(target, value); return; }
        }
        throw new MissingFieldException(target.GetType().Name, member);
    }
    static T Blank<T>() where T : class { return (T)FormatterServices.GetUninitializedObject(typeof(T)); }

    static UnitEntityData SwordUnit(Natives n, object graph, string id, int level)
    {
        UnitDescriptor unit = Unit(n.Human, false, level > 0 ? (BlueprintCharacterClass)Get(graph, "Class") : null, level);
        UnitEntityData entity = Entity(unit, id);
        Put(unit, "Stats", new CharacterStats(unit));
        Put(unit, "Buffs", new BuffCollection(unit));
        Put(unit, "Abilities", new AbilityCollection(unit));
        Put(unit, "State", Blank<UnitState>());
        Put(unit, "m_Parts", new UnitPartsManager(unit));
        Put(unit, "Resources", new UnitAbilityResourceCollection(unit));
        var alignment = new UnitAlignment(unit); alignment.Initialize(Alignment.TrueNeutral);
        Put(unit, "Alignment", alignment);
        Put(unit.Progression, "CharacterLevel", Math.Max(level, 1));
        Put(unit.Progression, "m_Selections", new Dictionary<BlueprintFeatureSelection, FeatureSelectionData>());
        Put(entity, "m_IsInGame", true);
        Put(unit, "Blueprint", New<BlueprintUnit>(id));
        var combat = Blank<UnitCombatState>();
        Put(combat, "Cooldown", new UnitCombatState.Cooldowns()); Put(combat, "Unit", entity); Put(entity, "CombatState", combat);
        foreach (ModifiableValueAttributeStat stat in unit.Stats.Attributes) stat.BaseValue = 10;
        return entity;
    }

    // A live fact: the registered blueprint's own product components (the native grants beside them are not run), turned on and subscribed.
    static Feature LiveFact(UnitEntityData unit, BlueprintFeature blueprint)
    {
        var fact = Ranked(Blank<Feature>());
        Put(fact, "Blueprint", blueprint); Put(fact, "Owner", unit.Descriptor);
        var components = blueprint.ComponentsArray.OfType<GameLogicComponent>().Where(c => ReferenceEquals(c.GetType().Assembly, kmc)).Select(c =>
        {
            var copy = (GameLogicComponent)typeof(object).GetMethod("MemberwiseClone", F).Invoke(c, null);
            names[copy] = names[c]; copy.Fact = fact; Put(copy, "Owner", unit.Descriptor);
            return copy;
        }).ToList();
        Put(fact, "m_Components", components);
        SourceState(fact, true, false, true);
        unit.Descriptor.Progression.Features.RawFacts.Add(fact);
        foreach (var component in components) { component.OnTurnOn(); component.StartListenEvents(); }
        EventBus.RaiseEvent<IUnitGainFactHandler>(unit, h => h.HandleUnitGainFact(fact));
        return fact;
    }
    static void EndFact(UnitEntityData unit, Feature fact)
    {
        foreach (var component in fact.Components) { component.StopListenEvents(); component.OnTurnOff(); component.OnFactDeactivate(); }
        unit.Descriptor.Progression.Features.RawFacts.Remove(fact);
        EventBus.RaiseEvent<IUnitLostFactHandler>(unit, h => h.HandleUnitLostFact(fact));
    }

    // The product's own pair lookup over a relationship service that holds one owner record.
    static object swordCoordinator;
    static void Ride(UnitEntityData rider, UnitEntityData mount, string state)
    {
        Type service = K("KingmakerMountedCombat.Integration.GameMountedRelationshipService");
        FieldInfo bridge = K("KingmakerMountedCombat.Integration.MountedPatchController").GetNestedType("PatchBridge", F).GetField("Service", F);
        if (mount == null) { bridge.SetValue(null, null); return; }
        object pair = FormatterServices.GetUninitializedObject(service);
        object registry = Activator.CreateInstance(service.GetProperty("Ownership", F).PropertyType, F, null, new object[] { (Func<UnitEntityData, string>)(u => u.UniqueId) }, null);
        Put(pair, "Ownership", registry);
        var actors = (IDictionary)Get(registry, "actors");
        // The registry's own key: a GUID without its dashes, any other identity as it is.
        Func<UnitEntityData, string> key = u => { Guid parsed; return Guid.TryParse(u.UniqueId, out parsed) ? parsed.ToString("N") : u.UniqueId; };
        object owner = Activator.CreateInstance(actors.GetType().GetGenericArguments()[1], F, null, new object[] { null, null, rider, mount, key(rider), key(mount), 1L, pair,
            (Func<bool>)(() => false), (Func<bool>)(() => true), (Func<bool>)(() => true), null }, null);
        actors.Add(key(rider), owner); actors.Add(key(mount), owner);
        // As MountedPairRegistry.TryReserve does: the owner is in the index and in the list of owners.
        ((IList)Get(registry, "owners")).Add(owner);
        object runtime = FormatterServices.GetUninitializedObject(service.GetField("runtime", F).FieldType);
        Put(runtime, "rider", rider); Put(runtime, "mount", mount); Put(pair, "runtime", runtime);
        swordCoordinator = FormatterServices.GetUninitializedObject(service.GetField("coordinator", F).FieldType);
        Put(pair, "coordinator", swordCoordinator);
        PairState(state);
        bridge.SetValue(null, pair);
    }
    static void PairState(string state) { Put(swordCoordinator, "State", Enum.Parse(K("KingmakerMountedCombat.Domain.RelationshipState"), state)); }

    // A mark with the context the native buff collection gives it: the casting context of the ability, cloned for the marked unit.
    static Buff MarkBy(object graph, UnitEntityData caster, UnitEntityData target, BlueprintAbility ability)
    {
        var mark = (BlueprintBuff)Get(graph, "ChallengeMark");
        var component = ChallengeMarkInstance(mark, caster, target);
        Put(component.Fact, "m_Context", new MechanicsContext(caster, caster.Descriptor, ability).CloneFor(mark, target.Descriptor));
        Put(component.Fact, "m_Components", new List<GameLogicComponent> { component });
        // In native Fact.Activate, the flag becomes true after OnFactActivate.
        SourceState(component.Fact, false, false, false);
        component.OnFactActivate();
        SourceState(component.Fact, true, false, true);
        return (Buff)component.Fact;
    }
    static void Unmark(Buff mark) { foreach (var component in mark.Components) component.OnFactDeactivate(); mark.Owner.Buffs.RawFacts.Remove(mark); }

    static ItemEntityWeapon SwordWeapon(bool ranged)
    {
        var type = New<BlueprintWeaponType>("SwordType");
        Put(type, "m_AttackType", ranged ? AttackType.Ranged : AttackType.Melee); Put(type, "m_BaseDamage", new DiceFormula(1, DiceType.D8)); Put(type, "m_CriticalRollEdge", 19);
        Put(type, "m_CriticalModifier", DamageCriticalModifierType.X2); Put(type, "m_DamageType", new DamageTypeDescription { Type = DamageType.Physical });
        Put(type, "Category", WeaponCategory.Longsword);
        var visual = Blank<WeaponVisualParameters>(); Put(visual, "m_Projectiles", new BlueprintProjectile[0]);
        var blueprint = New<BlueprintItemWeapon>("Sword"); Put(blueprint, "m_Type", type); Put(blueprint, "m_VisualParameters", visual); Put(blueprint, "m_Size", Size.Medium);
        var weapon = Blank<ItemEntityWeapon>(); Put(weapon, "m_Blueprint", blueprint);
        Put(weapon, "m_CachedEnchantments", new List<Kingmaker.Blueprints.Items.Ecnchantments.ItemEnchantment>());
        return weapon;
    }

    sealed class Blow { public int Attack, Confirm, Bonus, Damage; public bool Hit, Critical; public string Dice; public RuleAttackWithWeapon Rule; }
    static int Final(RuleDealDamage deal) { return deal.Calculate.CalculatedDamage.Sum(d => d.FinalValue); }
    // One genuine RuleAttackWithWeapon, delivered by the given charge command or on its own.
    static Blow Swing(UnitEntityData attacker, UnitEntityData target, ItemEntityWeapon weapon, ChargeCommand charge, int armor, params int[] rolls)
    {
        swordRolls.Clear(); foreach (int roll in rolls) swordRolls.Enqueue(roll);
        swordArmor = armor;
        var rule = new RuleAttackWithWeapon(attacker, target, weapon, 0) { Maximized = true };
        FieldInfo delivering = K("KingmakerMountedCombat.Integration.CavalierChargeEffects").GetField("Delivering", F);
        if (charge != null) { rule.IsCharge = true; Put(charge.Command, "LastAttackRule", rule); delivering.SetValue(null, charge.Scope); }
        try { Rulebook.Trigger(rule); }
        finally { delivering.SetValue(null, null); }
        if (reported.Count > 0) throw new InvalidOperationException(reported[0]);
        if (charge != null && Qualifies(rule, attacker) != (charge.Swings++ == 0)) throw new InvalidOperationException("only the first strike of the charge qualifies");
        var deal = rule.MeleeDamage; bool dealt = deal != null && deal.Calculate != null;
        return new Blow { Rule = rule, Attack = rule.AttackRoll.AttackBonus, Confirm = rule.AttackRoll.CriticalConfirmationBonus, Hit = rule.AttackRoll.IsHit, Critical = rule.AttackRoll.IsCriticalConfirmed,
            Bonus = deal == null ? 0 : deal.DamageBundle.WeaponDamage.Bonus, Damage = dealt ? Final(deal) : 0,
            Dice = dealt ? string.Join("+", deal.Calculate.CalculatedDamage.Select(d => d.FinalValue.ToString()).ToArray()) : "" };
    }
    static bool Qualifies(RuleAttackWithWeapon rule, UnitEntityData attacker) { return (bool)Invoke(K("KingmakerMountedCombat.Integration.CavalierChargeEffects"), "IsQualifying", rule, attacker); }

    // A mounted charge command with the product's own strike scope. Its first swing is the charge strike; another one is a Pounce's.
    sealed class ChargeCommand
    {
        public object Command, Scope; public int Swings;
        public ChargeCommand(UnitEntityData rider, UnitEntityData mount, UnitEntityData target)
        {
            Type effects = K("KingmakerMountedCombat.Integration.CavalierChargeEffects");
            Command = FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Integration.MountedPairAttackCommand"));
            Put(Command, "Executor", rider); Put(Command, "Target", new Kingmaker.Utility.TargetWrapper(target));
            var source = (Fact)effects.GetMethod("Source", F).Invoke(null, new object[] { rider, null });
            if (source == null) throw new InvalidOperationException("no charge feature");
            Scope = Activator.CreateInstance(effects, F, null, new object[] { Command, rider, mount, target, 1L, source, (Func<bool>)(() => true), (Func<Action, bool>)(push => false) }, null);
            var root = Blank<Buff>(); Put(root, "Owner", rider.Descriptor); SourceState(root, true, false, true);
            effects.GetMethod("Capture", F).Invoke(Scope, new object[] { root });
        }
    }
    static Blow Charge(UnitEntityData rider, UnitEntityData target, ItemEntityWeapon weapon, UnitEntityData mount, int armor, params int[] rolls) { return Swing(rider, target, weapon, new ChargeCommand(rider, mount, target), armor, rolls); }
    static bool Clean(UnitEntityData unit) { return !unit.Stats.AdditionalAttackBonus.Modifiers.Any() && !unit.Stats.AdditionalDamage.Modifiers.Any() && swordRolls.Count == 0; }

    public static int RunSword(Assembly product)
    {
        kmc = product; passed = 0; failures.Clear(); reported.Clear();
        Type unity = typeof(BlueprintFeature); while (unity.FullName != "UnityEngine.Object") unity = unity.BaseType;
        cachedPtr = unity.GetField("m_CachedPtr", F);
        Natives n = NativeLibrary();
        n.CombatPick.AllFeatures = n.CombatPick.AllFeatures.Concat(n.MountedFeats).ToArray();
        object graph = Register(n.ById, n.All);
        SwordRegistration(graph);

        var harmony = Harmony12.HarmonyInstance.Create("probe.cavalier.sword");
        Action<MethodBase, string> stub = (method, name) => { if (method == null) throw new MissingMethodException(name); try { harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod(name, F)), null, null); } catch (Exception error) { throw new InvalidOperationException(method + " <- " + name, error); } };
        Type gameType = typeof(Rulebook).Assembly.GetType("Kingmaker.Game", true);
        Type service = K("KingmakerMountedCombat.Integration.CavalierChallengeService");
        // Game's static construction reaches the engine: its constructor body is skipped before anything touches the type.
        stub(gameType.GetConstructor(F & ~BindingFlags.Static, null, Type.EmptyTypes, null), "StubSkip");
        FieldInfo instance = gameType.GetField("s_Instance", F);
        object held = instance.GetValue(null); bool live = false;
        try
        {
            var game = Blank<Game>(); Put(game, "Rulebook", new Rulebook());
            Put(game, "TimeController", Blank<Kingmaker.Controllers.TimeController>()); var player = Blank<Player>(); Put(player, "Difficulty", FormatterServices.GetUninitializedObject(typeof(Player).GetField("Difficulty", F).FieldType));
            var state = FormatterServices.GetUninitializedObject(typeof(Game).GetField("State", F).FieldType);
            Put(state, "PlayerState", player); Put(state, "Units", new EntityPool<UnitEntityData>()); Put(game, "State", state);
            instance.SetValue(null, game);
            foreach (var method in LogType().GetMethods(F).Where(m => m.Name == "LogException")) stub(method, "StubFault");
            // A dropped choice is only logged by the native replay.
            foreach (var method in LogType().GetMethods(F).Where(m => m.Name == "Log")) stub(method, "StubSkip");
            swordSeams = 0;
            foreach (var method in new[] { "CavalierSwordChallenge", "CavalierHonorBonus", "CavalierKnightsChallenge", "CavalierChallengeBonus" }.SelectMany(type => K("KingmakerMountedCombat.Integration." + type).GetMethods(F | BindingFlags.DeclaredOnly))
                .Where(m => m.Name == "OnEventAboutToTrigger" || m.Name == "OnTurnOn"))
                harmony.Patch(method, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("StubCalls", F)));
            Check(swordSeams == 4, "every modifier the Order of the Sword and the Challenge add names its own component (" + swordSeams + ")");
            foreach (var method in typeof(ModifiableValue).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(ModifiableValue))).Select(t => t.GetMethod("UpdateInternalModifiers", F | BindingFlags.DeclaredOnly)).Where(m => m != null))
                harmony.Patch(method, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("StubCalls", F)));
            stub(typeof(RulebookEvent.Dice).GetMethods(F).Single(m => m.Name == "D" && m.GetParameters().Length == 1), "StubDie");
            stub(typeof(RuleAttackRoll).GetMethod("TryOvercomeTargetConcealmentAndMissChance", F), "StubYes");
            stub(typeof(RuleCalculateAC).GetMethod("OnTrigger", F), "StubArmor");
            stub(typeof(RuleDealDamage).GetMethod("OnTrigger", F), "StubDeal");
            stub(typeof(Kingmaker.UnitLogic.Parts.UnitPartConcealment).GetMethod("Calculate", F), "StubConcealment");
            stub(typeof(UnitEntityData).GetProperty("IsPlayerFaction", F).GetGetMethod(true), "StubNo");
            stub(typeof(UnitDescriptor).GetProperty("IsPlayerFaction", F).GetGetMethod(true), "StubNo");
            stub(typeof(UnitEntityData).GetMethod("IsEnemy", new[] { typeof(UnitEntityData) }), "StubYes");
            stub(typeof(EntityDataBase).GetProperty("IsVisibleForPlayer", F).GetGetMethod(true), "StubYes");
            harmony.Patch(typeof(RuleCalculateDamage).GetMethod("CountDamageValue", F), null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("StubCalls", F)));
            stub(typeof(BlueprintFeatureBase).GetMethod("IsDlcAvailable", F), "StubYes");
            stub(typeof(UnitState).GetMethods(F).Single(m => m.Name == "HasCondition"), "StubNo");
            stub(typeof(UnitState).GetProperty("IsConscious", F).GetGetMethod(true), "StubYes");
            stub(typeof(UnitState).GetProperty("IsDead", F).GetGetMethod(true), "StubNo");
            stub(typeof(UnitCombatState).GetProperty("IsFlanked", F).GetGetMethod(true), "StubNo");
            stub(typeof(UnitDescriptor).GetProperty("IsImmuneToVisualEffects", F).GetGetMethod(true), "StubYes");
            stub(typeof(Game).Assembly.GetTypes().SelectMany(t => t.GetMethods(F | BindingFlags.DeclaredOnly)).Single(m => m.Name == "GetThreatHand"), "StubHand");
            stub(typeof(Kingmaker.Items.Slots.WeaponSlot).GetProperty("MaybeWeapon", F).GetGetMethod(), "StubHeld");
            // The level-up controller's preview: a fresh copy of the character, which the game makes by serializing it on another thread.
            stub(typeof(LevelUpController).GetMethod("RequestPreview", F), "StubPreview"); stub(typeof(UnitEntityData).GetMethod("Dispose", F), "StubSkip");
            stub(typeof(BlueprintParametrizedFeature).GetProperty("Items", F).GetGetMethod(), "StubItems");
            stub(typeof(FeatureCollection).GetMethod("CreateFact", F), "StubFeature");
            stub(typeof(UnitProgressionData).GetMethod("ReapplyFeaturesOnLevelUp", F), "StubSkip");
            // The product's own two transpilers, at the native calls they patch in the game.
            foreach (string hook in new[] { "MountedCombatDefenseTranspiler", "CavalierRollTranspiler" }) harmony.Patch(typeof(RuleAttackRoll).GetMethod("OnTrigger", F), null, null, new Harmony12.HarmonyMethod(
                K("KingmakerMountedCombat.Integration.MountedPatchController").GetNestedType("PatchMethods", F).GetMethod(hook, F)));
            harmony.Patch(typeof(RuleAttackRoll).GetMethod("OnTrigger", F), null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("StubCalls", F)));
            // The level 20 multiplier and the second step of a bonus feat, as the product installs them.
            Type hooks = K("KingmakerMountedCombat.Integration.MountedPatchController").GetNestedType("PatchMethods", F), log = K("KingmakerMountedCombat.Integration.CavalierCombatLog");
            harmony.Patch(typeof(RuleCalculateDamage).GetMethod("OnTrigger", F), null, null, new Harmony12.HarmonyMethod(hooks.GetMethod("CavalierCalculationTranspiler", F)));
            harmony.Patch(typeof(SelectFeature).GetMethod("Check", F), null, new Harmony12.HarmonyMethod(hooks.GetMethod("CavalierBonusFeatCheck", F)), null);
            harmony.Patch(typeof(FeatureSelectionState).GetMethod("CanSelectAnything", F), null, new Harmony12.HarmonyMethod(hooks.GetMethod("CavalierBonusFeatUnfinished", F)), null);
            harmony.Patch(typeof(FeatureSelectionViewState).GetMethod("RefreshCanSelectState", F), null, new Harmony12.HarmonyMethod(hooks.GetMethod("CavalierBonusFeatRow", F)), null);
            log.GetField("Write", F).SetValue(null, (Action<string>)(line => swordLog.Add(line)));
            log.GetField("Read", F).SetValue(null, (Func<Kingmaker.Localization.LocalizedString, string>)(text => "{0}"));
            object session = new object();
            Invoke(service, "Start", (Action<string>)(text => reported.Add(text)), typeof(CavalierChassisProbe).GetMethod("GraphReader", F).MakeGenericMethod(graph.GetType()).Invoke(null, new[] { graph }),
                (Func<object>)(() => session), (Func<IEnumerable<UnitEntityData>>)(() => new UnitEntityData[0]), (Action<Buff>)(buff => { }));
            live = true;
            SwordHonor(n, graph);
            SwordStrikes(n, graph);
            SwordKnight(n, graph);
            SwordBonusFeat(n, graph);
            Check(reported.Count == 0, "no product fault was reported while the Order of the Sword ran" + (reported.Count == 0 ? "" : ": " + reported[0]));
        }
        finally
        {
            if (live) Invoke(service, "Stop", (BlueprintBuff)Get(graph, "ChallengeMark"));
            Ride(null, null, null);
            harmony.UnpatchAll("probe.cavalier.sword"); instance.SetValue(null, held);
        }
        Console.WriteLine("  Order of the Sword probe: PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }

    // The logger lives in an assembly the gates do not reference: it is taken from a native method that calls it.
    static Type LogType() { return AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UberDebug", false)).FirstOrDefault(t => t != null) ?? Assembly.Load("Assembly-CSharp-firstpass").GetType("UberDebug", true); }
    static object SwordOrder() { return Enum.Parse(K("KingmakerMountedCombat.Domain.CavalierOrder"), "Sword"); }
    static object SwordContent(object graph) { return ((IDictionary)Get(graph, "OrderContents"))[SwordOrder()]; }
    static BlueprintFeature Granted(object graph, int level, int index) { return (BlueprintFeature)((BlueprintFeatureBase[])Get(SwordContent(graph), "Level" + level))[index]; }

    static void SwordRegistration(object graph)
    {
        var sword = (BlueprintProgression)((IDictionary)Get(graph, "Orders"))[SwordOrder()];
        string layout = string.Join(" ", sword.LevelEntries.Select(e => e.Level + ":" + string.Join("+", e.Features.Select(f => names[f]).ToArray())).ToArray());
        Check(layout.EndsWith("+CavalierSwordChallengeFeature 2:CavalierByMyHonorFeature+CavalierHonorAlignmentSelection+CavalierHonorSaveSelection " +
            "8:CavalierMountedMasteryFeature+CavalierBonusMountedFeatSelection 15:CavalierKnightsChallengeFeature") && sword.LevelEntries.Length == 4 && sword.LevelEntries[0].Features.Count == 2,
            "C05A the order grants its modifier at 1, By My Honor and its two choices at 2, Mounted Mastery and one bonus feat at 8, Knight's Challenge at 15: " + layout);
        var shown = sword.LevelEntries.SelectMany(e => e.Features).Skip(1).Cast<BlueprintUnitFact>().ToList();
        var alignments = (BlueprintFeatureSelection)Granted(graph, 2, 1); var saves = (BlueprintFeatureSelection)Granted(graph, 2, 2);
        shown.AddRange(alignments.AllFeatures); shown.AddRange(saves.AllFeatures);
        var ability = (BlueprintAbility)Granted(graph, 15, 0).ComponentsArray.OfType<AddFacts>().Single().Facts.Single(); shown.Add(ability);
        FieldInfo key = typeof(Kingmaker.Localization.LocalizedString).GetField("m_Key", F);
        var text = ((IEnumerable<KeyValuePair<string, string>>)Get(K("KingmakerMountedCombat.Integration.CavalierOrderBlueprints"), "EnglishText")).ToDictionary(p => p.Key, p => p.Value);
        Func<BlueprintUnitFact, string, string> read = (fact, field) => { string value; return text.TryGetValue((string)key.GetValue(typeof(BlueprintUnitFact).GetField(field, F).GetValue(fact)), out value) ? value : null; };
        string bare = string.Join(",", shown.Where(f => ReferenceEquals(typeof(BlueprintUnitFact).GetField("m_Icon", F).GetValue(f), null) || string.IsNullOrEmpty(read(f, "m_DisplayName")) ||
            string.IsNullOrEmpty(read(f, "m_Description"))).Select(f => names[f]).ToArray());
        Check(bare == "" && shown.Count == 20, "every visible Sword feature, choice and ability has an icon, a name and a description (" + shown.Count + ") " + bare);
        Check(alignments.AllFeatures.Length == 9 && saves.AllFeatures.Length == 3 && alignments.Obligatory && saves.Obligatory && read(alignments.AllFeatures[0], "m_DisplayName") == "By My Honor: Lawful Good",
            "C05A-1 nine alignments and three saves; one of each must be chosen");
        Check(((List<string>)Get(graph, "Warnings")).Count == 0, "the order registers without a warning " + string.Join("; ", ((List<string>)Get(graph, "Warnings")).ToArray()));
        Check(ability.ActionType == UnitCommand.CommandType.Swift && ability.CanTargetEnemies && !ability.CanTargetFriends && !ability.CanTargetSelf && !ability.CanTargetPoint &&
            ability.ComponentsArray.Length == 3 && !ReferenceEquals(ability, Get(graph, "ChallengeAbility")), "C05A-3 Knight's Challenge is its own swift, enemies-only ability");

        Natives none = NativeLibrary(); var held = none.MountedFeats; none.MountedFeats = new BlueprintFeature[3];
        // The companion service registered none of them, yet other objects carry their identities in the library (another mod's, say).
        object plain = Register(none.ById, none.All);
        var bonus = (BlueprintFeature[])Get(Get(plain, "BonusMountedFeat"), "Mounted");
        Check(((List<string>)Get(plain, "Warnings")).Count(w => w.Contains("is not registered; the level 8 bonus feat does not offer it")) == 3 && bonus.Length == 0 &&
            held.All(feat => ReferenceEquals(none.ById[feat.AssetGuid], feat)), "C05A-2 feats the companion service did not register are reported, never adopted by identity, left untouched, and do not stop registration");
    }

    // C05A-1, By My Honor, on the genuine saving throw statistics, alignment and saving throw rule.
    static void SwordHonor(Natives n, object graph)
    {
        var feature = Granted(graph, 2, 0); var alignments = ((BlueprintFeatureSelection)Granted(graph, 2, 1)).AllFeatures; var saves = ((BlueprintFeatureSelection)Granted(graph, 2, 2)).AllFeatures;
        string[] order = { "LawfulGood", "NeutralGood", "ChaoticGood", "LawfulNeutral", "TrueNeutral", "ChaoticNeutral", "LawfulEvil", "NeutralEvil", "ChaoticEvil" };
        Func<UnitEntityData, string> sheet = u => u.Stats.SaveFortitude.ModifiedValue + "/" + u.Stats.SaveReflex.ModifiedValue + "/" + u.Stats.SaveWill.ModifiedValue;
        Func<UnitEntityData, SavingThrowType, int> roll = (u, type) => { swordRolls.Enqueue(10); return Rulebook.Trigger(new RuleSavingThrow(u, type, 30)).StatValue; };
        string[] expected = { "2/0/0", "0/2/0", "0/0/2" };
        for (int s = 0; s < 3; s++)
        {
            UnitEntityData unit = SwordUnit(n, graph, "honor-" + s, 2);
            unit.Descriptor.Alignment.Set(Alignment.LawfulGood);
            Feature honor = LiveFact(unit, feature);
            Check(sheet(unit) == "0/0/0", "C05A-1 By My Honor gives nothing before its choices");
            Feature oath = LiveFact(unit, alignments[0]);
            Check(sheet(unit) == "0/0/0", "C05A-1 nor with only the alignment chosen");
            Feature save = LiveFact(unit, saves[s]);
            Check(sheet(unit) == expected[s] && roll(unit, SavingThrowType.Fortitude) + "/" + roll(unit, SavingThrowType.Reflex) + "/" + roll(unit, SavingThrowType.Will) == expected[s],
                "C05A-1 lawful good and " + names[saves[s]] + ": +2 on that save alone, on the sheet and in the rolled save");
            EndFact(unit, save);
            Check(sheet(unit) == "0/0/0", "C05A-1 taking the choice back (level-up Back, respec) takes the bonus back");
            save = LiveFact(unit, saves[(s + 1) % 3]);
            Check(sheet(unit) == expected[(s + 1) % 3], "C05A-1 another save chosen instead moves the bonus, never adds a second");
            EndFact(unit, honor); EndFact(unit, oath); EndFact(unit, save);
            Check(sheet(unit) == "0/0/0" && !new ModifiableValue[] { unit.Stats.SaveFortitude, unit.Stats.SaveReflex, unit.Stats.SaveWill }.Any(stat => stat.Modifiers.Any()), "C05A-1 losing the feature leaves no modifier behind");
        }
        UnitEntityData knight = SwordUnit(n, graph, "honor-shift", 2), other = SwordUnit(n, graph, "honor-other", 2);
        LiveFact(knight, feature); LiveFact(knight, alignments[0]); LiveFact(knight, saves[2]);
        string wrong = "";
        for (int a = 0; a < order.Length; a++)
        {
            knight.Descriptor.Alignment.Set((Alignment)Enum.Parse(typeof(Alignment), order[a]));
            if (knight.Stats.SaveWill.ModifiedValue != (a == 0 ? 2 : 0)) wrong += order[a] + " ";
        }
        Check(wrong == "", "C05A-1 of the nine alignments only the exact lawful good match gives the bonus " + wrong);
        knight.Descriptor.Alignment.Set(Alignment.LawfulGood);
        Check(sheet(knight) == "0/0/2", "C05A-1 returning to the alignment returns the bonus once");
        other.Descriptor.Alignment.Set(Alignment.ChaoticEvil);
        Check(sheet(knight) == "0/0/2", "C05A-1 another character's alignment change does not touch it");
        var stronger = knight.Stats.SaveWill.AddModifier(4, null, "test", ModifierDescriptor.Morale);
        Check(sheet(knight) == "0/0/4", "C05A-1 a higher morale bonus wins (+4, not +6)");
        knight.Descriptor.Alignment.Set(Alignment.NeutralGood); knight.Descriptor.Alignment.Set(Alignment.LawfulGood);
        Check(sheet(knight) == "0/0/4" && knight.Stats.SaveWill.RemoveModifier(stronger) && sheet(knight) == "0/0/2", "C05A-1 when the stronger morale bonus ends, this one counts again");
        knight.Stats.SaveWill.AddModifier(3, null, "test", ModifierDescriptor.Resistance);
        Check(sheet(knight) == "0/0/5", "C05A-1 a bonus of another type adds to it");
    }

    // C05A-1 and C05A-2 on genuine attack and damage rules.
    static void SwordStrikes(Natives n, object graph)
    {
        var challenge = (BlueprintAbility)Get(graph, "ChallengeAbility"); var modifier = (BlueprintFeature)Get(SwordContent(graph), "Challenge"); var mastery = Granted(graph, 8, 0);
        var blade = SwordWeapon(false); var bow = SwordWeapon(true);
        foreach (int level in new[] { 1, 3, 4, 8, 19, 20 })
        {
            int b = 1 + level / 4;
            UnitEntityData rider = SwordUnit(n, graph, "rider-" + level, level), mount = SwordUnit(n, graph, "mount-" + level, 0), foe = SwordUnit(n, graph, "foe-" + level, 0), bystander = SwordUnit(n, graph, "bystander-" + level, 0);
            LiveFact(rider, modifier); Ride(rider, mount, "Mounted");
            Check(Swing(rider, foe, blade, null, 15, 10).Attack == 0, "C05A-1 L" + level + " no bonus without a mark");
            Buff mark = MarkBy(graph, rider, foe, challenge);
            Check(Swing(rider, foe, blade, null, 15, 10).Attack == b && Clean(rider), "C05A-1 L" + level + " +" + b + " on the mounted cavalier's attack roll against its mark, gone after the roll");
            Check(Swing(rider, bystander, blade, null, 15, 10).Attack == 0 && Swing(mount, foe, blade, null, 15, 10).Attack == 0, "C05A-1 L" + level + " never against another foe or for the mount");
            foreach (string state in new[] { "Unmounted", "Mounting", "Dismounting" })
            {
                PairState(state);
                Check(Swing(rider, foe, blade, null, 15, 10).Attack == 0, "C05A-1 L" + level + " nothing while the pair is " + state);
            }
            PairState("Mounted");
            Check(Swing(rider, foe, blade, null, 15, 10).Attack == b, "C05A-1 L" + level + " mounting again returns it");
            var stronger = rider.Stats.AdditionalAttackBonus.AddModifier(9, null, "test", ModifierDescriptor.Morale);
            Check(Swing(rider, foe, blade, null, 15, 10).Attack == 9 && rider.Stats.AdditionalAttackBonus.RemoveModifier(stronger), "C05A-1 L" + level + " a higher morale bonus wins");
            Ride(bystander, mount, "Mounted");
            Check(Swing(rider, foe, blade, null, 15, 10).Attack == 0, "C05A-1 L" + level + " a mount that another unit rides is not his");
            Ride(rider, mount, "Mounted"); Unmark(mark);
            Check(Swing(rider, foe, blade, null, 15, 10).Attack == 0, "C05A-1 L" + level + " ends with the mark");
        }

        UnitEntityData cavalier = SwordUnit(n, graph, "master", 8), horse = SwordUnit(n, graph, "horse", 0), target = SwordUnit(n, graph, "target", 0);
        LiveFact(cavalier, (BlueprintFeature)Get(graph, "Charge")); Ride(cavalier, horse, "Mounted"); horse.Stats.Strength.BaseValue = 18;
        Blow before = Charge(cavalier, target, blade, horse, 15, 15);
        Check(before.Hit && before.Attack == 2 && before.Bonus == 0 && before.Damage == 8, "C05A-2 without Mounted Mastery (L7) the qualifying charge deals its own 8");
        Feature learned = LiveFact(cavalier, mastery);
        Blow hit = Charge(cavalier, target, blade, horse, 15, 15);
        Check(hit.Hit && hit.Bonus == 4 && hit.Damage == 12, "C05A-2 the qualifying charge adds the mount's Strength modifier (+4) once: 8 + 4 = " + hit.Damage);
        Blow critical = Charge(cavalier, target, blade, horse, 10, 20, 20);
        Check(critical.Critical && critical.Damage == 24, "C05A-2 a confirmed critical multiplies it with the weapon damage: (8 + 4) x 2 = " + critical.Damage);
        Blow miss = Charge(cavalier, target, blade, horse, 15, 2);
        Check(!miss.Hit && miss.Rule.MeleeDamage.Calculate == null && miss.Bonus == 0, "C05A-2 a miss prepares no damage");
        Check(Swing(cavalier, target, blade, null, 15, 15).Damage == 8, "C05A-2 an ordinary attack, or a Pounce follow-up that received no charge bonus, gets nothing");
        var extra = hit.Rule.CreateRuleDealDamage(true); Rulebook.Trigger(extra);
        Check(extra.DamageBundle.WeaponDamage.Bonus == 0, "C05A-2 another damage rule of the same attack never adds it again");
        horse.Stats.Strength.BaseValue = 24;
        Check(Charge(cavalier, target, blade, horse, 15, 15).Damage == 15, "C05A-2 the mount's Strength is read when the attack resolves (24: +7)");
        horse.Stats.Strength.BaseValue = 6;
        Check(Charge(cavalier, target, blade, horse, 15, 15).Damage == 6, "C05A-2 a weakened mount's negative modifier counts as it is (6: -2)");
        horse.Stats.Strength.BaseValue = 18; PairState("Unmounted");
        Check(Charge(cavalier, target, blade, horse, 15, 15).Damage == 8, "C05A-2 dismounted before the damage resolves: no modifier");
        PairState("Mounted");
        EndFact(cavalier, learned);
        Check(Charge(cavalier, target, blade, horse, 15, 15).Damage == 8 && Clean(cavalier), "C05A-2 losing Mounted Mastery ends it");

        // Level 20 with each registered capstone, its native seam installed: Mounted Mastery joins the multiplied weapon damage once, Transfixing
        // Charge's extra die is never multiplied, and a Pounce's second swing is an ordinary attack.
        foreach (string capstone in new[] { "SupremeCharge", "TransfixingCharge" })
        {
            bool transfixing = capstone == "TransfixingCharge"; int m = transfixing ? 3 : 2;
            UnitEntityData lancer = SwordUnit(n, graph, "lancer-" + capstone, 20); Ride(lancer, horse, "Mounted");
            foreach (var feature in new[] { (BlueprintFeature)Get(graph, "Charge"), mastery, (BlueprintFeature)Get(graph, capstone) }) LiveFact(lancer, feature);
            swordLog.Clear();
            Blow plain = Charge(lancer, target, blade, horse, 15, 15), crit = Charge(lancer, target, blade, horse, 10, 20, 20);
            string expected = 12 * (m + 1) + (transfixing ? "+8" : "");
            Check(plain.Dice == "" + 12 * m && crit.Critical && crit.Dice == expected && swordLog.Count == 2, "C05A-2 L20 " + capstone + ": (8 + 4) x " + m + " = " + plain.Dice + " on a hit, (8 + 4) x " + (m + 1) +
                (transfixing ? " and one unmultiplied die" : "") + " = " + crit.Dice + " on a critical");
            horse.Stats.Strength.BaseValue = 6;
            Check(Charge(lancer, target, blade, horse, 10, 20, 20).Dice == 6 * (m + 1) + (transfixing ? "+8" : ""), "C05A-2 L20 " + capstone + " multiplies a negative modifier too: (8 - 2) x " + (m + 1));
            horse.Stats.Strength.BaseValue = 18;
            var pounce = new ChargeCommand(lancer, horse, target);
            Blow first = Swing(lancer, target, blade, pounce, 10, 20, 20), second = Swing(lancer, target, blade, pounce, 10, 20, 20);
            Check(first.Dice == expected && second.Critical && second.Dice == "16" && second.Bonus == 0, "C05A-2 L20 " + capstone + ": the second confirmed swing of the same charge is an ordinary critical without the mount's Strength: " + second.Dice);

            // Everything together, against a Knight's mark.
            var knights = Granted(graph, 15, 0); lancer.Stats.Charisma.BaseValue = 16;
            foreach (var feature in new[] { (BlueprintFeature)Get(graph, "Challenge"), modifier, knights }) LiveFact(lancer, feature);
            Buff last = MarkBy(graph, lancer, target, (BlueprintAbility)knights.ComponentsArray.OfType<AddFacts>().Single().Facts.Single());
            Blow all = Charge(lancer, target, blade, horse, 15, 15), best = Charge(lancer, target, blade, horse, 15, 20, 10);
            Check(all.Attack == 11 && all.Dice == "" + 35 * m && best.Critical && best.Dice == 35 * (m + 1) + (transfixing ? "+8" : "") && Clean(lancer), "C05A L20 " + capstone + " all together: attack +2 charge +6 morale +3 Charisma = " + all.Attack +
                "; damage (8 + 20 Challenge + 3 Charisma + 4 mount) x " + m + " = " + all.Dice + ", on a critical " + best.Dice);
            Unmark(last);
        }
        Ride(null, null, null);
    }

    // C05A-3: the separate pool, the single mark and the bonuses of the mark that Knight's Challenge made.
    static void SwordKnight(Natives n, object graph)
    {
        var feature = Granted(graph, 15, 0); var knights = (BlueprintAbility)feature.ComponentsArray.OfType<AddFacts>().Single().Facts.Single(); var ordinary = (BlueprintAbility)Get(graph, "ChallengeAbility");
        var pool = (BlueprintAbilityResource)feature.ComponentsArray.OfType<AddAbilityResources>().Single().Resource; var ordinaryPool = (BlueprintAbilityResource)Get(graph, "ChallengeResource");
        var blade = SwordWeapon(false);
        UnitEntityData cavalier = SwordUnit(n, graph, "knight", 15), foe = SwordUnit(n, graph, "champion", 0), second = SwordUnit(n, graph, "squire", 0), rival = SwordUnit(n, graph, "rival", 15);
        cavalier.Stats.Charisma.BaseValue = 16;
        Feature learned = LiveFact(cavalier, feature); LiveFact(rival, feature);
        var resources = cavalier.Descriptor.Resources; resources.Add(pool, true); resources.Add(ordinaryPool, true);
        Func<string> pools = () => resources.GetResourceAmount(pool) + "/" + resources.GetResourceAmount(ordinaryPool);
        Func<BlueprintAbility, AbilityData> data = ability => { var cast = Blank<AbilityData>(); Put(cast, "Blueprint", ability); Put(cast, "Caster", cavalier.Descriptor); return cast; };
        Func<BlueprintAbility, AbilityResourceLogic> cost = ability => ability.ComponentsArray.OfType<AbilityResourceLogic>().Single();
        Check(pools() == "1/5", "C05A-3 one Knight's use beside the level 15 pool of five ordinary challenges: " + pools());
        cost(knights).Spend(data(knights));
        Check(pools() == "0/5" && !cost(knights).IsAvailableFor(data(knights)) && cost(ordinary).IsAvailableFor(data(ordinary)), "C05A-3 the native cost spends the one Knight's use and no ordinary use; exhausted, it is unavailable and the Challenge is not");
        cost(ordinary).Spend(data(ordinary));
        Check(pools() == "0/4", "C05A-3 an ordinary challenge spends only its own pool");
        resources.Restore(pool);
        Check(pools() == "1/4", "C05A-3 the native restore brings the Knight's use back to one, not more");

        Func<BlueprintAbility, UnitEntityData, bool> may = (ability, unit) => (bool)InvokeOn(ability.ComponentsArray.Single(c => c.GetType().Name == "CavalierChallengeLogic"), "CanTarget", cavalier, new Kingmaker.Utility.TargetWrapper(unit));
        Check(may(knights, foe) && may(ordinary, foe), "C05A-3 either challenge can start while no mark is active");
        Check(Swing(cavalier, foe, blade, null, 15, 10).Attack == 0, "C05A-3 nothing before the challenge");
        Buff mark = MarkBy(graph, cavalier, foe, knights);
        Check(!may(knights, second) && !may(ordinary, second) && !may(ordinary, foe), "C05A-3 the Knight's mark is the cavalier's one active mark: neither challenge can start beside it");
        var command = Blank<UnitUseAbility>(); Put(command, "Spell", data(knights)); Put(command, "Executor", cavalier); Put(command, "Target", new Kingmaker.Utility.TargetWrapper(second));
        Check((bool)Invoke(K("KingmakerMountedCombat.Integration.CavalierChallengeService"), "ShouldInterrupt", command), "C05A-3 a queued Knight's Challenge that became illegal is interrupted before it costs anything, as a Challenge is");
        Blow hit = Swing(cavalier, foe, blade, null, 13, 10);
        Check(hit.Hit && hit.Attack == 3 && hit.Confirm == 4 && hit.Damage == 11 && Clean(cavalier), "C05A-3 +3 Charisma on the attack roll (10 + 3 hits AC 13) and the damage (8 + 3), +4 reserved for confirmation, on foot too");
        Check(!Swing(cavalier, foe, blade, null, 14, 10).Hit, "C05A-3 the +4 is not on the attack roll itself (10 + 3 misses AC 14)");
        Check(Swing(cavalier, foe, blade, null, 22, 20, 15).Critical && !Swing(cavalier, foe, blade, null, 22, 20, 14).Critical, "C05A-3 a confirmation roll gets both: 15 + 3 + 4 confirms AC 22, 14 + 3 + 4 does not");
        Check(Swing(cavalier, foe, blade, null, 10, 20, 20).Damage == 22, "C05A-3 a critical hit multiplies the Charisma damage with the weapon: (8 + 3) x 2");
        // Hand of the Apprentice and Hand of the Acolyte: the native ability rolls the attack by itself, then the native action deals the damage.
        Func<UnitEntityData, UnitEntityData, int> thrown = (caster, victim) =>
        {
            swordRolls.Clear(); swordRolls.Enqueue(10); swordArmor = 5; swordHand = blade; swordThrown = true; swordDeals.Clear();
            int attack = Rulebook.Trigger(new RuleAttackRoll(caster, victim, blade, 0)).AttackBonus;
            using (new MechanicsContext(caster, caster.Descriptor, New<BlueprintAbility>("HandOfTheApprentice")).GetDataScope(new Kingmaker.Utility.TargetWrapper(victim))) ((ContextActionDealWeaponDamage)NewNative(typeof(ContextActionDealWeaponDamage), "$Deal")).RunAction();
            swordThrown = false; if (reported.Count > 0) throw new InvalidOperationException(reported[0]);
            return 100 * attack + Final(swordDeals.Single());
        };
        Check(thrown(cavalier, foe) == 308, "C05A-3 a thrown weapon that rolls its attack and deals its weapon damage as two separate rules has both bonuses once: +3 and 5 + 3");
        Check(thrown(cavalier, second) == 5 && thrown(rival, foe) == 5, "C05A-3 the same throw at another foe, or by another cavalier, has neither");
        Check(Swing(cavalier, foe, SwordWeapon(true), null, 13, 10).Damage == 11, "C05A-3 a bow's damage has it once as well (8 + 3)");
        swordDeals.Clear(); Rulebook.Trigger(new RuleDealDamage(cavalier, foe, new EnergyDamage(new DiceFormula(7, DiceType.One), Kingmaker.Enums.Damage.DamageEnergyType.Fire)));
        Check(Final(swordDeals.Single()) == 7, "C05A-3 a spell's own damage has no weapon and gets nothing");
        Blow bystander = Swing(cavalier, second, blade, null, 5, 10), stranger = Swing(rival, foe, blade, null, 5, 10);
        Check(bystander.Attack == 0 && bystander.Confirm == 0 && bystander.Damage == 8 && stranger.Attack == 0 && stranger.Confirm == 0 && stranger.Damage == 8, "C05A-3 nothing against another foe, and nothing for another cavalier with the feature");
        cavalier.Stats.Charisma.BaseValue = 6;
        Blow dour = Swing(cavalier, foe, blade, null, 8, 10);
        Check(dour.Attack == 0 && dour.Damage == 8 && dour.Confirm == 4, "C05A-3 a negative Charisma modifier costs nothing and keeps the +4 confirmation");
        cavalier.Stats.Charisma.BaseValue = 20;
        Check(Swing(cavalier, foe, blade, null, 15, 10).Attack == 5, "C05A-3 the current Charisma counts");
        Unmark(mark);
        Blow ended = Swing(cavalier, foe, blade, null, 8, 10);
        Check(ended.Attack == 0 && ended.Confirm == 0 && ended.Damage == 8, "C05A-3 every bonus ends with the mark");
        mark = MarkBy(graph, cavalier, foe, ordinary);
        Blow plain = Swing(cavalier, foe, blade, null, 8, 10);
        Check(plain.Attack == 0 && plain.Confirm == 0 && plain.Damage == 8 && thrown(cavalier, foe) == 5, "C05A-3 an ordinary Challenge after it never has the Knight's bonuses, on a thrown weapon either");
        Check(!may(knights, second), "C05A-3 nor can a Knight's Challenge start beside an ordinary mark");
        Unmark(mark);
        mark = MarkBy(graph, cavalier, foe, knights); EndFact(cavalier, learned);
        Check(Swing(cavalier, foe, blade, null, 15, 10).Attack == 0, "C05A-3 losing the feature ends its bonuses");
        Unmark(mark);
    }

    // ---- C05A-2, the shared level 8 selection through the genuine LevelUpController: its actions, order, replay and commit.
    static Func<UnitDescriptor> swordPreview;
    public static bool StubPreview(ref UnitDescriptor __result) { __result = swordPreview(); return false; }
    // A learned feature without its component instances, which only the engine can copy. None of these feats has a component of its own.
    public static bool StubFeature(FeatureCollection __instance, BlueprintFact blueprint, ref Fact __result)
    {
        var made = PetFact((BlueprintFeature)blueprint); Put(made, "Owner", __instance.Owner);
        var param = Kingmaker.ElementsSystem.ElementsContext.GetData<Feature.ParamContextData>(); Put(made, "Param", (param == null ? null : param.Param) ?? new FeatureParam());
        __result = Ranked(made);
        return false;
    }
    // The list of weapons a parametrized feat already built; building it reads the engine.
    public static bool StubItems(BlueprintParametrizedFeature __instance, ref IEnumerable<IFeatureSelectionItem> __result) { __result = (FeatureUIData[])Get(__instance, "m_CachedItems"); return false; }
    // Stands for the class level that opens the slots; it precedes every choice, as the native ApplyClassMechanics does.
    sealed class OpenSlots : ILevelUpAction
    {
        public BlueprintScriptableObject Source; public BlueprintFeatureSelection[] Slots;
        public LevelUpActionPriority Priority { get { return LevelUpActionPriority.ApplyClass; } }
        public bool Check(LevelUpState state, UnitDescriptor unit) { return true; }
        public void Apply(LevelUpState state, UnitDescriptor unit) { foreach (var slot in Slots) state.AddSelection(null, Source, slot, 8); }
        public void PostLoad() { }
    }
    // One character at the level-up screen: the bonus slot and an ordinary feat.
    sealed class LevelUp
    {
        public LevelUpController Controller; public UnitDescriptor Unit; public BlueprintFeatureSelection Slot; public int Mobility;
        public FeatureSelectionState Open(BlueprintFeatureSelection selection) { return Controller.State.Selections.Single(value => ReferenceEquals(value.Selection, selection)); }
        public bool Take(BlueprintFeatureSelection selection, IFeatureSelectionItem item) { return Controller.SelectFeature(Open(selection), item); }
        public bool Second(IFeatureSelectionItem item) { return Controller.SelectFeature(Open(Slot).Next, item); }
        public void Back(BlueprintFeatureSelection selection) { Controller.UnselectFeature(Open(selection)); }
        public bool Complete { get { return Controller.State.RemainingSelections() == 0; } }
        public string Feats { get { return Known(Controller.Preview); } }
        public static string Known(UnitDescriptor unit) { return string.Join("+", unit.Progression.Features.RawFacts.Where(f => !(f.Blueprint is BlueprintRace)).Select(f => names[f.Blueprint]).ToArray()); }
        public string Offers { get { var slot = Open(Slot); return string.Join("+", slot.Selection.Items.Where(i => slot.Selection.CanSelect(Controller.Preview, Controller.State, slot, i)).Select(i => names[i.Feature]).ToArray()); } }
        public string Commit() { typeof(LevelUpController).GetMethod("ApplyLevelup", F).Invoke(Controller, new object[] { Unit }); return Known(Unit); }
    }

    static BlueprintScriptableObject ordinarySource;
    public static string EngineName(UnityEngine.Object value) { string name; return names.TryGetValue(value, out name) ? name : "unnamed"; }
    static IEnumerable<Harmony12.CodeInstruction> EngineNames(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            var called = instruction.operand as MethodBase;
            if (called != null && called.Name == "get_name" && called.DeclaringType == typeof(UnityEngine.Object)) { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierChassisProbe).GetMethod("EngineName", F); }
            yield return instruction;
        }
    }
    // The fixtures' own builder on this slot, as the plans fill it: a pinned feat, and where that feat has a list of its own the first legal entry.
    static JObject Built(Type build, object graph, LevelUpController controller, FeatureSelectionState open, BlueprintFeature pin)
    {
        object made = Activator.CreateInstance(build, F, null, new object[] { null }, null); ((IDictionary<string, string>)Get(made, "Choices"))[((BlueprintFeatureSelection)open.Selection).AssetGuid] = pin.AssetGuid; Put(made, "Offers", true); var record = new JObject();
        MethodInfo choose = build.GetMethod("Choose", F); choose.Invoke(made, new object[] { controller, open, record }); if (open.Next != null) choose.Invoke(made, new object[] { controller, open.Next, record }); return record;
    }

    static void SwordBonusFeat(Natives n, object graph)
    {
        var slot = (BlueprintFeatureSelection)Get(graph, "BonusMountedFeat"); var order = (BlueprintProgression)((IDictionary)Get(graph, "Orders"))[SwordOrder()];
        BlueprintFeature combat = n.MountedFeats[0], archery = n.MountedFeats[1], shield = n.MountedFeats[2], power = n.CombatPick.AllFeatures[0]; power.Ranks = 1;
        var greater = New<BlueprintFeature>("GreaterShieldFocus"); greater.Ranks = 1; greater.Groups = power.Groups;
        var needs = New<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteFeature>("$Needs"); needs.Feature = n.ShieldFocus; greater.ComponentsArray = new BlueprintComponent[] { needs };
        // A feat with its own second list, as Weapon Focus has one weapon per entry.
        var focus = New<BlueprintParametrizedFeature>("WeaponFocus"); focus.Ranks = 1; focus.Groups = power.Groups; focus.ParameterType = FeatureParameterType.WeaponCategory; focus.RequireProficiency = true;
        Func<BlueprintFeature, WeaponCategory, FeatureUIData> weapon = (feat, category) => { var item = Blank<FeatureUIData>(); Put(item, "Feature", feat); Put(item, "Param", new FeatureParam(category)); return item; };
        FeatureUIData sword = weapon(focus, WeaponCategory.Longsword), axe = weapon(focus, WeaponCategory.Greataxe), rapier = weapon(focus, WeaponCategory.Rapier); Put(focus, "m_CachedItems", new[] { sword, axe, rapier });
        // Fencing Grace with its native prerequisites: Dexterity 13, Weapon Finesse, a Weapon Focus in a one-handed piercing weapon, and for
        // each weapon its own Weapon Focus and proficiency. Dagger is such a weapon too, without a focus here.
        var grace = New<BlueprintParametrizedFeature>("FencingGrace"); grace.Ranks = 1; grace.Groups = power.Groups; grace.ParameterType = FeatureParameterType.WeaponCategory; grace.Prerequisite = focus; grace.RequireProficiency = true; grace.WeaponSubCategory = WeaponSubCategory.OneHandedPiercing;
        var finesse = New<BlueprintFeature>("WeaponFinesse"); finesse.Ranks = 1; finesse.Groups = power.Groups;
        var finessed = New<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteFeature>("$Finesse"); finessed.Feature = finesse;
        var dexterity = New<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteStatValue>("$Dexterity"); dexterity.Stat = StatType.Dexterity; dexterity.Value = 13;
        var pierce = New<Kingmaker.Blueprints.Classes.Prerequisites.PrerequisiteParametrizedWeaponSubcategory>("$Pierce"); pierce.Feature = focus; pierce.SubCategory = WeaponSubCategory.OneHandedPiercing;
        grace.ComponentsArray = new BlueprintComponent[] { dexterity, finessed, pierce };
        FeatureUIData rapierGrace = weapon(grace, WeaponCategory.Rapier), daggerGrace = weapon(grace, WeaponCategory.Dagger); Put(grace, "m_CachedItems", new[] { daggerGrace, rapierGrace });
        var published = n.CombatPick.AllFeatures;
        n.CombatPick.AllFeatures = new[] { power, n.ShieldFocus, greater, focus, grace, combat, archery, shield };
        var ordinary = New<BlueprintFeatureSelection>("BasicFeatSelection"); ordinary.AllFeatures = n.CombatPick.AllFeatures; ordinary.Mode = SelectionMode.Default;
        int units = 0; var proficient = new List<WeaponCategory> { WeaponCategory.Longsword, WeaponCategory.Greataxe, WeaponCategory.Rapier, WeaponCategory.Dagger };
        Func<int, IFeatureSelectionItem[], LevelUp> start = (mobility, known) =>
        {
            var level = new LevelUp { Slot = slot, Mobility = mobility };
            Func<UnitDescriptor> make = () =>
            {
                UnitDescriptor unit = SwordUnit(n, graph, "level-" + units++, 7).Descriptor; unit.Stats.SkillMobility.BaseValue = level.Mobility; unit.Stats.Dexterity.BaseValue = 14;
                Put(unit, "m_Spellbooks", new Dictionary<BlueprintSpellbook, Spellbook>());
                Put(unit, "Proficiencies", new UnitProficiency()); foreach (var category in proficient) unit.Proficiencies.Add(category);
                foreach (var feat in known) { var fact = Ranked(PetFact(feat.Feature)); Put(fact, "Param", feat.Param ?? new FeatureParam()); unit.Progression.Features.RawFacts.Add(fact); }
                return unit;
            };
            swordPreview = make; level.Unit = make();
            var controller = Blank<LevelUpController>();
            Put(controller, "Unit", level.Unit); Put(controller, "Preview", make()); Put(controller, "LevelUpActions", new List<ILevelUpAction>()); Put(controller, "m_ApplyingPlan", new Kingmaker.Utility.CountingGuard());
            FieldInfo late = typeof(LevelUpController).GetField("<UpdateCommandOnLateUpdate>k__BackingField", F); late.SetValue(controller, Activator.CreateInstance(late.FieldType, true));
            controller.State = new LevelUpState(controller.Preview, LevelUpState.CharBuildMode.LevelUp); level.Controller = controller;
            typeof(LevelUpController).GetMethod("AddAction", F).Invoke(controller, new object[] { new OpenSlots { Source = ordinarySource ?? order, Slots = new[] { slot, ordinary } }, false });
            return level;
        };
        Action<string, int, BlueprintFeature[], string> offers = (expected, mobility, known, text) => { string got = start(mobility, known).Offers; Check(got == expected, "C05A-2 " + text + " (" + got + ")"); };
        offers("MountedCombatFeature", 1, new BlueprintFeature[0], "with a Mobility rank: Mounted Combat only, its dependents need it");
        offers("MountedArcheryFeature", 1, new[] { combat }, "with Mounted Combat: Mounted Archery; Mounted Shield still needs Shield Focus");
        offers("MountedArcheryFeature+MountedShieldFeature", 1, new[] { combat, n.ShieldFocus }, "with Shield Focus too: both, never a learned feat again and no other combat feat");
        offers("PowerAttackFeature+ShieldFocus+WeaponFocus", 1, new[] { combat, archery }, "when the only one left cannot be taken now: the fighter's combat feats he qualifies for");
        offers("PowerAttackFeature+GreaterShieldFocus+WeaponFocus", 1, new[] { combat, archery, shield, n.ShieldFocus }, "when every mounted feat is known: the same");
        offers("PowerAttackFeature+ShieldFocus+WeaponFocus", 0, new BlueprintFeature[0], "without a Mobility rank no mounted feat can be taken: the same");
        var all = n.CombatPick.AllFeatures;
        n.CombatPick.AllFeatures = all.Where(f => !ReferenceEquals(f, archery)).ToArray();
        offers("PowerAttackFeature+ShieldFocus+WeaponFocus", 1, new[] { combat }, "a mounted feat withdrawn from the fighter's list is not offered here either");
        n.CombatPick.AllFeatures = new BlueprintFeature[0];
        LevelUp nothing = start(1, new[] { combat }); Check(!nothing.Open(slot).CanSelectAnything(nothing.Controller.State, nothing.Controller.Preview), "C05A-2 a slot with nothing at all to take never blocks the level-up");
        n.CombatPick.AllFeatures = all;

        Type builder = K("KingmakerMountedCombat.Diagnostics.Sprint8Build"); var patched = Harmony12.HarmonyInstance.Create("kmc.test.cavalier.builder"); var rename = new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("EngineNames", F));
        foreach (var feat in new BlueprintFeature[] { power, greater, focus, grace, finesse }) if (string.IsNullOrEmpty(feat.AssetGuid)) feat.AssetGuid = "probe-" + names[feat];
        // The choice itself and the small functions the compiler took out of it.
        MethodInfo engineName = typeof(UnityEngine.Object).GetProperty("name").GetGetMethod();
        Func<MethodInfo, bool> names1 = method => { byte[] body = method.GetMethodBody() == null ? new byte[0] : method.GetMethodBody().GetILAsByteArray(); for (int i = 0; i + 4 < body.Length; i++) if (body[i] == 0x6F) { try { if (Equals(method.Module.ResolveMethod(BitConverter.ToInt32(body, i + 1)), engineName)) return true; } catch (Exception) { } } return false; };
        foreach (MethodInfo method in builder.GetNestedTypes(F).SelectMany(t => t.GetMethods(F | BindingFlags.DeclaredOnly)).Where(m => m.Name.Contains("<Choose>") && !m.IsGenericMethodDefinition && names1(m)).Concat(new[] { builder.GetMethod("Choose", F) }).ToArray()) patched.Patch(method, null, null, rename);
        try
        {
            string refusedList = names[slot] + "IllegalAttempts"; LevelUp pinned = start(1, new[] { combat, archery, shield, n.ShieldFocus }); JObject record = Built(builder, graph, pinned.Controller, pinned.Open(slot), focus);
            Check(string.Join("+", record["choices"].Values<string>().ToArray()) == names[slot] + "=WeaponFocus+WeaponFocus=WeaponFocus" && record[refusedList].All(r => !(bool)r["accepted"]) && pinned.Feats.EndsWith("+WeaponFocus") && pinned.Open(slot).Next.Selected &&
                string.Join("+", record[names[slot] + "Offered"].Values<string>().ToArray()) == "PowerAttackFeature+GreaterShieldFocus+WeaponFocus" && (int)record[names[slot] + "RankBefore"] == 0 && !(bool)record[names[slot] + "DuplicateAccepted"],
                "C05A-2 the fixtures' builder takes a pinned Weapon Focus in the slot and its weapon: " + record["choices"].ToString(Newtonsoft.Json.Formatting.None));
            pinned = start(1, new BlueprintFeature[0]); record = Built(builder, graph, pinned.Controller, pinned.Open(slot), combat);
            Check(record[refusedList].Any(r => (string)r["name"] == "WeaponFocus") && record[refusedList].All(r => !(bool)r["accepted"]) && pinned.Feats == "MountedCombatFeature" && string.Join("+", record[names[slot] + "Offered"].Values<string>().ToArray()) == "MountedCombatFeature", "C05A-2 with Mounted Combat open the slot refuses the builder's Weapon Focus");
        }
        finally { patched.UnpatchAll("kmc.test.cavalier.builder"); }

        // Shield Focus, learned with the ordinary feat of the same level, opens Mounted Shield and Greater Shield Focus together.
        var known2 = new[] { combat, archery };
        LevelUp one = start(1, known2);
        Check(one.Take(ordinary, n.ShieldFocus) && !one.Take(slot, greater) && !one.Take(slot, power) && one.Offers == "MountedShieldFeature" && !one.Complete,
            "C05A-2 Shield Focus learned first: the slot then takes neither Greater Shield Focus nor any other feat, only Mounted Shield");
        Check(one.Take(slot, shield) && one.Complete && one.Feats.EndsWith("ShieldFocus+MountedShieldFeature") && one.Commit() == one.Feats, "C05A-2 Mounted Shield is taken and the commit on the character replays the same choices: " + one.Feats);
        LevelUp dropped = start(1, known2); string own = LevelUp.Known(dropped.Unit); dropped.Take(slot, power);
        bool shownOnly = dropped.Feats.EndsWith("PowerAttackFeature") && LevelUp.Known(dropped.Unit) == own; dropped.Controller.Cancel();
        Check(shownOnly && own == "MountedCombatFeature+MountedArcheryFeature" && LevelUp.Known(dropped.Unit) == own, "C05A-2 a chosen feat is on the preview only; the character itself is unchanged before the commit and after the native cancel");
        LevelUp back = start(1, known2); back.Take(ordinary, n.ShieldFocus); back.Take(slot, shield); back.Back(ordinary);
        Check(back.Feats.EndsWith("MountedArcheryFeature") && !back.Open(slot).Selected && !back.Complete && back.Take(slot, power) && back.Take(ordinary, n.ShieldFocus) && back.Complete,
            "C05A-2 Back on Shield Focus drops Mounted Shield with it; the open slot takes Power Attack, and Shield Focus learned afterwards leaves that legal earlier choice alone");
        Check(back.Commit() == back.Feats && back.Feats.EndsWith("PowerAttackFeature+ShieldFocus"), "C05A-2 committed in that order too");
        back = start(1, known2); back.Take(slot, power); back.Take(ordinary, n.ShieldFocus); back.Back(slot);
        Check(!back.Take(slot, power) && !back.Take(slot, greater) && back.Take(slot, shield), "C05A-2 Back on the slot judges it anew: now only Mounted Shield");

        // The same between the two steps of a feat with its own list.
        LevelUp two = start(1, known2);
        bool opened = two.Take(slot, focus); string before = two.Feats;
        Check(opened && before.EndsWith("MountedArcheryFeature") && !two.Complete && two.Take(ordinary, n.ShieldFocus) && !two.Second(sword) && !two.Second(axe) && !two.Complete,
            "C05A-2 Weapon Focus opened, then Shield Focus learned: no weapon can be taken while Mounted Shield can, and the level-up stays incomplete, never ending without a feat");
        // What the window shows of the second list: each row as the game itself judges it for the screen.
        Func<LevelUp, BlueprintFeatureSelection, string> rows = (level, list) => string.Join("+", new IFeatureSelectionItem[] { sword, axe, rapier }.Select(item => new FeatureSelectionViewState(level.Open(list).Next, level.Open(list).Next.Selection, item, level.Controller).CanSelectState.ToString()).ToArray());
        string blocked = rows(two, slot); LevelUp shownFree = start(1, known2); shownFree.Take(slot, focus); string freely = rows(shownFree, slot);
        two.Back(ordinary); string again = rows(two, slot); two.Take(ordinary, n.ShieldFocus); string anew = rows(two, slot);
        LevelUp plain = start(1, known2); plain.Take(ordinary, focus); plain.Take(slot, n.ShieldFocus);
        Check(freely.StartsWith("CanSelect+CanSelect") && blocked == "Forbidden+Forbidden+Forbidden" && again == freely && anew == blocked && rows(plain, ordinary) == freely,
            "C05A-2 the second list shows every weapon as blocked while none can be taken, as free again after Back on Shield Focus, and the ordinary feat's own list is never touched: " + freely + " / " + blocked);
        // The states themselves, for the record: what each row of the list shows at every step, and what the character has learned at the end.
        Console.WriteLine("  OBSERVED KI10A2 rows of the second list (Longsword+Greataxe+Rapier): before Shield Focus " + freely + "; after it " + blocked + "; after Back on it " + again + "; taken once more " + anew + "; the ordinary feat's own list " + rows(plain, ordinary));
        two.Back(slot); bool offered = two.Take(slot, shield) && two.Complete; string learned = two.Commit();
        Console.WriteLine("  OBSERVED KI10A2 committed after one step Back, with Mounted Shield taken instead: " + learned);
        Check(offered && learned.EndsWith("ShieldFocus+MountedShieldFeature"), "C05A-2 one step Back and the slot takes Mounted Shield: " + learned);
        two = start(1, known2); two.Take(slot, focus); two.Take(ordinary, n.ShieldFocus); two.Back(ordinary);
        Check(two.Second(sword) && two.Take(ordinary, n.ShieldFocus) && two.Complete && two.Commit() == two.Feats && two.Feats.EndsWith("WeaponFocus+ShieldFocus"),
            "C05A-2 or Back on Shield Focus: the weapon is taken, then Shield Focus, replayed and committed alike: " + LevelUp.Known(two.Unit));
        var free = start(1, known2); free.Take(ordinary, focus); free.Take(slot, n.ShieldFocus);
        Check(free.Controller.SelectFeature(free.Open(ordinary).Next, axe) && free.Complete, "C05A-2 the ordinary feat's own second step is never restricted by the slot: " + free.Commit());

        // Fencing Grace: a feat whose own list can be used up. No mounted feat can be taken here (no Mobility rank).
        var used = new IFeatureSelectionItem[] { finesse, rapier, rapierGrace }; var able = new IFeatureSelectionItem[] { finesse, rapier };
        bool clumsy = !start(0, new IFeatureSelectionItem[] { rapier }).Offers.Contains("FencingGrace"); proficient.Remove(WeaponCategory.Rapier);
        Check(clumsy && !start(0, able).Offers.Contains("FencingGrace"), "C05A-2 Fencing Grace is not offered without Weapon Finesse, or without proficiency in the one weapon of its Weapon Focus"); proficient.Add(WeaponCategory.Rapier);
        LevelUp spent = start(0, used); string had = spent.Feats;
        Check(spent.Offers == "PowerAttackFeature+ShieldFocus+WeaponFocus" && !spent.Take(slot, grace) && !spent.Complete && spent.Take(slot, power) && spent.Take(ordinary, n.ShieldFocus) && spent.Complete &&
            spent.Commit() == had + "+PowerAttackFeature+ShieldFocus", "C05A-2 Fencing Grace with no weapon left is not offered; another combat feat is, and exactly that feat is learned");
        LevelUp elegant = start(0, able); had = elegant.Feats;
        Check(elegant.Offers == "PowerAttackFeature+ShieldFocus+WeaponFocus+FencingGrace" && elegant.Take(slot, grace) && !elegant.Complete && !elegant.Second(daggerGrace) && elegant.Second(rapierGrace) && elegant.Take(ordinary, power) &&
            elegant.Complete && elegant.Commit() == had + "+FencingGrace+PowerAttackFeature", "C05A-2 with a Weapon Focus it fits, Fencing Grace is offered and learned with that weapon only");
        LevelUp raced = start(0, able); had = raced.Feats; raced.Take(slot, grace); raced.Take(ordinary, grace);
        bool last = raced.Controller.SelectFeature(raced.Open(ordinary).Next, rapierGrace);
        Check(last && !raced.Second(rapierGrace) && !raced.Second(daggerGrace) && !raced.Complete, "C05A-2 the ordinary feat takes the last weapon while the slot's Fencing Grace is open: the level-up stays incomplete instead of ending without the bonus feat");
        raced.Back(slot);
        // The native replay numbers the two open lists again, so the ordinary feat's weapon is asked once more.
        if (!raced.Open(ordinary).Next.Selected) raced.Controller.SelectFeature(raced.Open(ordinary).Next, rapierGrace);
        Check(!raced.Offers.Contains("FencingGrace") && !raced.Take(slot, grace) && raced.Take(slot, power) && raced.Complete && raced.Commit() == raced.Feats && raced.Feats.StartsWith(had + "+") &&
            raced.Feats.Split('+').Length == had.Split('+').Length + 2, "C05A-2 Back on the slot: Fencing Grace is closed, another feat is taken and both feats of the level are learned: " + raced.Feats);
        // The same exhaustion on the ordinary feat's side is the engine's own business: the bonus feat's rule does not hold it up.
        LevelUp unrelated = start(0, able); unrelated.Take(ordinary, grace); bool waits = !unrelated.Complete; unrelated.Take(slot, grace);
        bool filled = unrelated.Second(rapierGrace); FeatureSelectionState child = unrelated.Open(ordinary).Next;
        Check(waits && filled && child != null && !child.Selected && !child.CanSelectAnything(unrelated.Controller.State, unrelated.Controller.Preview) && unrelated.Complete,
            "C05A-2 an ordinary feat's Fencing Grace left without a weapon stays as the engine judges it, nothing to select: the bonus feat's rule never holds the level-up up for another list");
        n.CombatPick.AllFeatures = new BlueprintFeature[] { grace };
        LevelUp empty = start(0, used); empty.Take(ordinary, power);
        Check(empty.Offers == "" && empty.Complete, "C05A-2 when the whole list holds only such a feat there is nothing to take, and the level-up completes");
        n.CombatPick.AllFeatures = all;

        // Review r02 of 08A: the class's ordinary combat feat, one selection for the base class and the gendarme, keeps both rules. The slot
        // is opened under each path's own source.
        foreach (var path in new[] { new { Name = "the base class", Source = (BlueprintScriptableObject)Get(graph, "Progression") }, new { Name = "a gendarme", Source = (BlueprintScriptableObject)Get(graph, "Gendarme") } })
        {
            var held = slot; slot = (BlueprintFeatureSelection)Get(graph, "CombatSelection"); ordinarySource = path.Source;
            LevelUp done = start(0, used); string knows = done.Feats; bool closed = !done.Offers.Contains("FencingGrace") && done.Offers.Contains("WeaponFocus") && !done.Take(slot, grace) && !done.Complete;
            Check(closed && done.Take(slot, power) && done.Take(ordinary, n.ShieldFocus) && done.Complete && done.Commit() == knows + "+PowerAttackFeature+ShieldFocus", "C08A-1 the bonus combat feat of " + path.Name + ": Fencing Grace with no weapon left is not offered, and another feat is learned");
            LevelUp fits = start(0, able); knows = fits.Feats;
            Check(fits.Take(slot, grace) && !fits.Complete && fits.Second(rapierGrace) && fits.Take(ordinary, power) && fits.Complete && fits.Commit() == knows + "+FencingGrace+PowerAttackFeature", "C08A-1 the same of " + path.Name + " with a weapon left: offered, and learned with that weapon");
            LevelUp race = start(0, able); knows = race.Feats; race.Take(slot, grace); race.Take(ordinary, grace); bool stolen = race.Controller.SelectFeature(race.Open(ordinary).Next, rapierGrace) && !race.Second(rapierGrace) && !race.Complete;
            race.Back(slot); if (!race.Open(ordinary).Next.Selected) race.Controller.SelectFeature(race.Open(ordinary).Next, rapierGrace);
            Check(stolen && !race.Take(slot, grace) && race.Take(slot, power) && race.Complete && race.Commit() == race.Feats && race.Feats.Split('+').Length == knows.Split('+').Length + 2, "C08A-1 the same of " + path.Name + " when another choice takes the last weapon first: the level stays open, Back closes Fencing Grace, and both feats of the level are learned");
            slot = held; ordinarySource = null;
        }

        // A Mobility rank is replayed before every feat, so a combat feat taken without one is judged again.
        LevelUp rank = start(0, new BlueprintFeature[0]); bool first = rank.Take(slot, power);
        rank.Mobility = 1; rank.Take(ordinary, n.ShieldFocus); rank.Back(ordinary);
        Check(first && !rank.Open(slot).Selected && !rank.Complete && rank.Offers == "MountedCombatFeature", "C05A-2 a combat feat taken before a Mobility rank opened Mounted Combat is dropped when the preview is rebuilt, and the slot is open again");
        n.CombatPick.AllFeatures = published;
    }
}
