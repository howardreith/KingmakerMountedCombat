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
    // The dice: scripted d20 results in order; no other die is rolled (all attacks here are maximized).
    public static bool StubDie(DiceFormula formula, ref int __result) { if (formula.Dice != DiceType.D20) throw new InvalidOperationException("unexpected " + formula); __result = swordRolls.Dequeue(); return false; }
    // The player's difficulty setting (the settings screens hold it). Replaced at its calls: the getter is small enough to be compiled into them.
    public static Kingmaker.UI.SettingsUI.CriticalHitPower StubCrits(GameDifficulty difficulty) { return Kingmaker.UI.SettingsUI.CriticalHitPower.Normal; }
    public static bool StubArmor(RuleCalculateAC __instance) { Put(__instance, "TargetAC", swordArmor); return false; }
    // Damage delivery without a view, hit points or difficulty: the native preparation and calculation themselves still run.
    public static bool StubDeal(RuleDealDamage __instance)
    {
        Rulebook.Trigger(new RulePrepareDamage(__instance));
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

    // Stands for a level 20 capstone: the published rule (M + K - 1 on the weapon chunk), set while the damage is calculated.
    sealed class Capstone : IInitiatorRulebookHandler<RuleCalculateDamage>
    {
        public UnitEntityData Unit; public int Multiplier;
        public UnitEntityData GetSubscribingUnit() { return Unit; }
        public void OnEventAboutToTrigger(RuleCalculateDamage evt)
        {
            var attack = evt.ParentRule.AttackRoll == null ? null : evt.ParentRule.AttackRoll.RuleAttackWithWeapon;
            if (attack == null || !(bool)Invoke(K("KingmakerMountedCombat.Integration.CavalierChargeEffects"), "IsQualifying", attack, Unit)) return;
            evt.DamageBundle.WeaponDamage.CriticalModifier = Multiplier + (evt.DamageBundle.WeaponDamage.CriticalModifier ?? 1) - 1;
        }
        public void OnEventDidTrigger(RuleCalculateDamage evt) { }
    }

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
        object owner = Activator.CreateInstance(actors.GetType().GetGenericArguments()[1], F, null, new object[] { null, null, rider, mount, rider.UniqueId, mount.UniqueId, 1L, pair,
            (Func<bool>)(() => false), (Func<bool>)(() => true), (Func<bool>)(() => true), null }, null);
        actors.Add(rider.UniqueId, owner); actors.Add(mount.UniqueId, owner);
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
        SourceState(component.Fact, true, false, true);
        component.OnFactActivate();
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

    sealed class Blow { public int Attack, Confirm, Bonus, Damage; public bool Hit, Critical; public RuleAttackWithWeapon Rule; }
    // One genuine RuleAttackWithWeapon. With a charge mount it is delivered through the product's own strike scope and its transpiled call
    // site, as the first strike of a mounted charge.
    static Blow Swing(UnitEntityData attacker, UnitEntityData target, ItemEntityWeapon weapon, UnitEntityData chargeMount, int armor, params int[] rolls)
    {
        swordRolls.Clear(); foreach (int roll in rolls) swordRolls.Enqueue(roll);
        swordArmor = armor;
        var rule = new RuleAttackWithWeapon(attacker, target, weapon, 0) { Maximized = true };
        Type effects = K("KingmakerMountedCombat.Integration.CavalierChargeEffects");
        if (chargeMount != null)
        {
            rule.IsCharge = true;
            var command = FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Integration.MountedPairAttackCommand"));
            Put(command, "Executor", attacker); Put(command, "Target", new Kingmaker.Utility.TargetWrapper(target)); Put(command, "LastAttackRule", rule);
            var source = (Fact)effects.GetMethod("Source", F).Invoke(null, new object[] { attacker, null });
            if (source == null) throw new InvalidOperationException("no charge feature");
            object scope = Activator.CreateInstance(effects, F, null, new object[] { command, attacker, chargeMount, target, 1L, source, (Func<bool>)(() => true) }, null);
            var root = Blank<Buff>(); Put(root, "Owner", attacker.Descriptor); SourceState(root, true, false, true);
            effects.GetMethod("Capture", F).Invoke(scope, new object[] { root });
            effects.GetField("Delivering", F).SetValue(null, scope);
        }
        try { Rulebook.Trigger(rule); }
        finally { effects.GetField("Delivering", F).SetValue(null, null); }
        if (reported.Count > 0) throw new InvalidOperationException(reported[0]);
        if (chargeMount != null && !(bool)effects.GetMethod("IsQualifying", F).Invoke(null, new object[] { rule, attacker })) throw new InvalidOperationException("the charge strike did not qualify");
        var deal = rule.MeleeDamage;
        return new Blow { Rule = rule, Attack = rule.AttackRoll.AttackBonus, Confirm = rule.AttackRoll.CriticalConfirmationBonus, Hit = rule.AttackRoll.IsHit, Critical = rule.AttackRoll.IsCriticalConfirmed,
            Bonus = deal == null ? 0 : deal.DamageBundle.WeaponDamage.Bonus, Damage = deal == null || deal.Calculate == null ? 0 : deal.Calculate.CalculatedDamage.Sum(d => d.FinalValue) };
    }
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
            var player = Blank<Player>(); Put(player, "Difficulty", FormatterServices.GetUninitializedObject(typeof(Player).GetField("Difficulty", F).FieldType));
            var state = FormatterServices.GetUninitializedObject(typeof(Game).GetField("State", F).FieldType);
            Put(state, "PlayerState", player); Put(game, "State", state);
            instance.SetValue(null, game);
            foreach (var method in LogType().GetMethods(F).Where(m => m.Name == "LogException")) stub(method, "StubFault");
            swordSeams = 0;
            foreach (var method in new[] { "CavalierSwordChallenge", "CavalierHonorBonus", "CavalierKnightsChallenge", "CavalierChallengeBonus" }.SelectMany(type => K("KingmakerMountedCombat.Integration." + type).GetMethods(F | BindingFlags.DeclaredOnly))
                .Where(m => m.Name == "OnEventAboutToTrigger" || m.Name == "OnTurnOn"))
                harmony.Patch(method, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("StubCalls", F)));
            Check(swordSeams == 5, "every modifier the Order of the Sword and the Challenge add names its own component (" + swordSeams + ")");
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
            // The product's own transpiler, at the native call it patches in the game.
            harmony.Patch(typeof(RuleAttackRoll).GetMethod("OnTrigger", F), null, null, new Harmony12.HarmonyMethod(
                K("KingmakerMountedCombat.Integration.MountedPatchController").GetNestedType("PatchMethods", F).GetMethod("MountedCombatDefenseTranspiler", F)));
            harmony.Patch(typeof(RuleAttackRoll).GetMethod("OnTrigger", F), null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("StubCalls", F)));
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
            ability.ComponentsArray.Length == 2 && !ReferenceEquals(ability, Get(graph, "ChallengeAbility")), "C05A-3 Knight's Challenge is its own swift, enemies-only ability");

        Natives none = NativeLibrary(); foreach (var feat in none.MountedFeats) none.ById.Remove(feat.AssetGuid);
        object plain = Register(none.ById, none.All);
        var bonus = (BlueprintFeatureSelection)Get(plain, "BonusMountedFeat");
        Check(((List<string>)Get(plain, "Warnings")).Count(w => w.Contains("is not registered; the level 8 bonus feat does not offer it")) == 3 && bonus.AllFeatures.Length == 1 && ReferenceEquals(bonus.AllFeatures[0], none.CombatPick),
            "C05A-2 missing mounted feats are reported, never stop registration and leave the ordinary combat pick");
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
        Blow before = Swing(cavalier, target, blade, horse, 15, 15);
        Check(before.Hit && before.Attack == 2 && before.Bonus == 0 && before.Damage == 8, "C05A-2 without Mounted Mastery (L7) the qualifying charge deals its own 8");
        Feature learned = LiveFact(cavalier, mastery);
        Blow hit = Swing(cavalier, target, blade, horse, 15, 15);
        Check(hit.Hit && hit.Bonus == 4 && hit.Damage == 12, "C05A-2 the qualifying charge adds the mount's Strength modifier (+4) once: 8 + 4 = " + hit.Damage);
        Blow critical = Swing(cavalier, target, blade, horse, 10, 20, 20);
        Check(critical.Critical && critical.Damage == 24, "C05A-2 a confirmed critical multiplies it with the weapon damage: (8 + 4) x 2 = " + critical.Damage);
        Blow miss = Swing(cavalier, target, blade, horse, 15, 2);
        Check(!miss.Hit && miss.Rule.MeleeDamage.Calculate == null && miss.Bonus == 0, "C05A-2 a miss prepares no damage");
        Check(Swing(cavalier, target, blade, null, 15, 15).Damage == 8, "C05A-2 an ordinary attack, or a Pounce follow-up that received no charge bonus, gets nothing");
        var extra = hit.Rule.CreateRuleDealDamage(true); Rulebook.Trigger(extra);
        Check(extra.DamageBundle.WeaponDamage.Bonus == 0, "C05A-2 another damage rule of the same attack never adds it again");
        horse.Stats.Strength.BaseValue = 24;
        Check(Swing(cavalier, target, blade, horse, 15, 15).Damage == 15, "C05A-2 the mount's Strength is read when the attack resolves (24: +7)");
        horse.Stats.Strength.BaseValue = 6;
        Check(Swing(cavalier, target, blade, horse, 15, 15).Damage == 6, "C05A-2 a weakened mount's negative modifier counts as it is (6: -2)");
        horse.Stats.Strength.BaseValue = 18; PairState("Unmounted");
        Check(Swing(cavalier, target, blade, horse, 15, 15).Damage == 8, "C05A-2 dismounted before the damage resolves: no modifier");
        PairState("Mounted");
        foreach (int m in new[] { 2, 3 })
        {
            var capstone = new Capstone { Unit = cavalier, Multiplier = m }; EventBus.Subscribe(capstone);
            int plain = Swing(cavalier, target, blade, horse, 15, 15).Damage, crit = Swing(cavalier, target, blade, horse, 10, 20, 20).Damage;
            EventBus.Unsubscribe(capstone);
            Check(plain == 12 * m && crit == 12 * (m + 1), "C05A-2 a charge multiplier of " + m + " set while the damage is calculated includes it once: " + plain + " on a hit, " + crit + " on a critical");
        }
        EndFact(cavalier, learned);
        Check(Swing(cavalier, target, blade, horse, 15, 15).Damage == 8 && Clean(cavalier), "C05A-2 losing Mounted Mastery ends it");

        // Everything together at level 20: a mounted charge against a Knight's mark, with a charge multiplier of 2.
        var knights = Granted(graph, 15, 0);
        UnitEntityData paragon = SwordUnit(n, graph, "paragon", 20); paragon.Stats.Charisma.BaseValue = 16; Ride(paragon, horse, "Mounted");
        foreach (var feature in new[] { (BlueprintFeature)Get(graph, "Charge"), (BlueprintFeature)Get(graph, "Challenge"), modifier, mastery, knights }) LiveFact(paragon, feature);
        Buff last = MarkBy(graph, paragon, target, (BlueprintAbility)knights.ComponentsArray.OfType<AddFacts>().Single().Facts.Single());
        var supreme = new Capstone { Unit = paragon, Multiplier = 2 }; EventBus.Subscribe(supreme);
        Blow all = Swing(paragon, target, blade, horse, 15, 15), best = Swing(paragon, target, blade, horse, 15, 20, 10);
        EventBus.Unsubscribe(supreme);
        Check(all.Attack == 11 && all.Damage == 70 && best.Critical && best.Damage == 105 && Clean(paragon), "C05A L20 all together: attack +2 charge +6 morale +3 Charisma = " + all.Attack +
            "; damage (8 + 20 Challenge + 3 Charisma + 4 mount) x 2 = " + all.Damage + ", x 3 on a critical = " + best.Damage);
        Unmark(last);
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
        Check(plain.Attack == 0 && plain.Confirm == 0 && plain.Damage == 8, "C05A-3 an ordinary Challenge after it never has the Knight's bonuses");
        Check(!may(knights, second), "C05A-3 nor can a Knight's Challenge start beside an ordinary mark");
        Unmark(mark);
        mark = MarkBy(graph, cavalier, foe, knights); EndFact(cavalier, learned);
        Check(Swing(cavalier, foe, blade, null, 15, 10).Attack == 0, "C05A-3 losing the feature ends its bonuses");
        Unmark(mark);
    }

    // C05A-2, the shared level 8 selection, asked by the genuine level-up state and SelectFeature action.
    static void SwordBonusFeat(Natives n, object graph)
    {
        var selection = (BlueprintFeatureSelection)Get(graph, "BonusMountedFeat"); var order = (BlueprintProgression)((IDictionary)Get(graph, "Orders"))[SwordOrder()];
        BlueprintFeature combat = n.MountedFeats[0], archery = n.MountedFeats[1], shield = n.MountedFeats[2], power = n.CombatPick.AllFeatures[0]; power.Ranks = 1;
        Check(selection.AllFeatures.SequenceEqual(new[] { combat, archery, shield, (BlueprintFeature)n.CombatPick }), "C05A-2 the three mounted feats, then the ordinary combat pick");
        int units = 0;
        Func<int, BlueprintFeature[], string> offers = (mobility, known) =>
        {
            UnitEntityData unit = SwordUnit(n, graph, "level-" + units++, 7);
            unit.Stats.SkillMobility.BaseValue = mobility;
            foreach (var feat in known) unit.Descriptor.Progression.Features.RawFacts.Add(Ranked(PetFact(feat)));
            var state = new LevelUpState(unit.Descriptor, LevelUpState.CharBuildMode.LevelUp);
            var choice = state.AddSelection(null, order, selection, 8);
            string open = string.Join("+", selection.AllFeatures.Where(f => new SelectFeature(choice, f).Check(state, unit.Descriptor)).Select(f => names[f]).ToArray());
            return open + (choice.CanSelectAnything(state, unit.Descriptor) ? "" : " DEAD END");
        };
        Action<string, int, BlueprintFeature[], string> case_ = (expected, mobility, known, text) => { string got = offers(mobility, known); Check(got == expected, "C05A-2 " + text + " (" + got + ")"); };
        case_("MountedCombatFeature", 1, new BlueprintFeature[0], "with a Mobility rank: Mounted Combat only, its dependents need it");
        case_("MountedArcheryFeature", 1, new[] { combat }, "with Mounted Combat: Mounted Archery; Mounted Shield still needs Shield Focus");
        case_("MountedArcheryFeature+MountedShieldFeature", 1, new[] { combat, n.ShieldFocus }, "with Shield Focus too: both, never a learned feat again and no ordinary pick");
        case_("FighterFeatSelection", 1, new[] { combat, archery }, "when the only one left cannot be taken now: the ordinary combat pick");
        case_("FighterFeatSelection", 1, new[] { combat, archery, shield, n.ShieldFocus }, "when every mounted feat is known: the ordinary combat pick");
        case_("FighterFeatSelection", 0, new BlueprintFeature[0], "without a Mobility rank no mounted feat can be taken: the ordinary combat pick");
        var published = n.CombatPick.AllFeatures;
        n.CombatPick.AllFeatures = published.Where(f => !ReferenceEquals(f, archery)).ToArray();
        case_("FighterFeatSelection", 1, new[] { combat }, "a mounted feat withdrawn from the fighter's list is not offered here either");
        n.CombatPick.AllFeatures = published;

        // Backtracking: the rebuilt preview asks the saved choice again.
        UnitEntityData candidate = SwordUnit(n, graph, "backtrack", 7);
        var fresh = new LevelUpState(candidate.Descriptor, LevelUpState.CharBuildMode.LevelUp);
        var slot = fresh.AddSelection(null, order, selection, 8);
        var saved = new SelectFeature(slot, n.CombatPick);
        bool first = saved.Check(fresh, candidate.Descriptor);
        candidate.Stats.SkillMobility.BaseValue = 1;
        var rebuilt = new LevelUpState(candidate.Descriptor, LevelUpState.CharBuildMode.LevelUp); rebuilt.AddSelection(null, order, selection, 8);
        Check(first && !saved.Check(rebuilt, candidate.Descriptor) && new SelectFeature(slot, combat).Check(rebuilt, candidate.Descriptor) && rebuilt.RemainingSelections() == 1,
            "C05A-2 a combat pick made before a Mobility rank opened Mounted Combat is dropped when the preview is rebuilt, and the slot is open again");
        candidate.Stats.SkillMobility.BaseValue = 0;
        rebuilt.Selections[0].Select(n.CombatPick, rebuilt.AddSelection(rebuilt.Selections[0], order, n.CombatPick, 8));
        Check(rebuilt.Selections.Count == 2 && new SelectFeature(rebuilt.Selections[1], power).Check(rebuilt, candidate.Descriptor) && !saved.Check(rebuilt, candidate.Descriptor),
            "C05A-2 the ordinary pick opens the native combat feat list itself, and the filled slot takes no second choice");
    }
}
