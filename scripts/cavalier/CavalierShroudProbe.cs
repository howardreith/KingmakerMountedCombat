using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.UI.SettingsUI;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Alignments;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Parts;

// Cavalier Sprint 06A: the compiled Order of the Shroud on the genuine native rulebook, rule event bus, typed stats, attack, armor class
// and damage rules, damage reduction part, incorporeal divisor, combat state allowance and command slots. Only what a loaded world
// answers is stubbed, each by name in ShroudStubs. Offline evidence only.
public static partial class CavalierChassisProbe
{
    static readonly string[] ShroudDonors = { "ChallengeIconGuid", "ShieldIconGuid", "DestroyerIconGuid", "StandIconGuid" };

    public static int RunShroudRegistration(Assembly product)
    {
        ShroudStart(product);
        Type ids = K("KingmakerMountedCombat.Domain.CavalierBlueprintIds"), shroud = K("KingmakerMountedCombat.Integration.CavalierShroudBlueprints");
        Natives n = NativeLibrary();
        object graph = Register(n.ById, n.All);
        LevelEntry[] entries = ShroudEntries(graph, "Shroud");
        string[] keys = { "Order.Shroud.Challenge", "Order.Shroud.Ability2", "Order.Shroud.Ability8", "Order.Shroud.Ability15" };
        BlueprintFeature[] features = entries.Select(e => (BlueprintFeature)e.Features.Last()).ToArray();
        Check(entries.Select(e => e.Level).SequenceEqual(new[] { 1, 2, 8, 15 }) && entries.Select(e => e.Features.Count).SequenceEqual(new[] { 2, 1, 1, 1 }),
            "C06A the order grants its Challenge modifier at 1 beside the mount choice and one ability at 2, 8 and 15");
        Check(features.Select((f, i) => f.AssetGuid == (string)Invoke(ids, "Guid", keys[i]) && ReferenceEquals(n.ById[f.AssetGuid], f)).All(ok => ok), "C06A every feature is registered under its own stable identity");
        Check(new[] { "Sword", "Lion", "Cockatrice", "Paw", "Flame" }.All(o => !ShroudEntries(graph, o).SelectMany(e => e.Features).Intersect(features).Any()) &&
            !((BlueprintProgression)Get(graph, "Progression")).LevelEntries.SelectMany(e => e.Features).Intersect(features).Any(), "C06A no other order and no class level grants them");
        Check(features.Select(f => string.Join("+", f.ComponentsArray.Select(c => c.GetType().Name).ToArray())).SequenceEqual(new[] { "CavalierShroudChallenge", "CavalierShroudDeflection", "CavalierShroudDestroyer", "CavalierShroudStand+CavalierShroudDeflection" }) &&
            features.SelectMany(f => f.ComponentsArray).All(c => ReferenceEquals(Get(c, "Mark"), Get(graph, "ChallengeMark"))), "C06A each feature carries its own rules, bound to the one Challenge mark; none adds a buff, ability or fact");
        var text = (IDictionary<string, string>)Get(shroud, "EnglishText");
        Check(text.Count == 8 && text.Values.All(v => v.Length > 0) && features.All(f => !ReferenceEquals(f.Icon, null) && !f.HideInUI && f.IsClassFeature) &&
            !((List<string>)Get(graph, "Warnings")).Any(w => w.Contains("Shroud")), "C06A every feature has a name, a description and an icon and is a class feature (retraining takes it)");
        Natives bare = NativeLibrary(); foreach (string donor in ShroudDonors) bare.ById.Remove((string)Get(shroud, donor));
        Check(((List<string>)Get(Register(bare.ById, bare.All), "Warnings")).Count(w => w.Contains("Order of the Shroud")) == 4, "C06A missing icon donors are reported and never stop registration");
        Console.WriteLine("CAVALIER SHROUD REGISTRATION PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }

    static void ShroudStart(Assembly product)
    {
        kmc = product; passed = 0; failures.Clear();
        Type unity = typeof(BlueprintFeature);
        while (unity.FullName != "UnityEngine.Object") unity = unity.BaseType;
        cachedPtr = unity.GetField("m_CachedPtr", F);
    }
    static LevelEntry[] ShroudEntries(object graph, string order)
    {
        var orders = (System.Collections.IDictionary)Get(graph, "Orders");
        return ((BlueprintProgression)orders[Enum.Parse(K("KingmakerMountedCombat.Domain.CavalierOrder"), order)]).LevelEntries;
    }

    // ---- what an unloaded world cannot answer ----
    static class ShroudStubs
    {
        public static BlueprintRoot Root;
        public static readonly Queue<int> Dice = new Queue<int>();
        public static readonly HashSet<object> Away = new HashSet<object>(), CannotAct = new HashSet<object>();
        public static readonly HashSet<UnitEntityData> Party = new HashSet<UnitEntityData>();
        public static readonly Dictionary<UnitEntityData, float> Place = new Dictionary<UnitEntityData, float>(), Body = new Dictionary<UnitEntityData, float>();
        public static UnitEntityData Mount;
        public static void Reset() { Dice.Clear(); Away.Clear(); CannotAct.Clear(); Party.Clear(); Mount = null; }

        public static bool Skip() { return false; }
        // What the native rulebook and event bus catch and log: any of it fails the probe.
        public static bool Fault(object[] __args) { Check(false, "no fault was caught by the native event bus: " + string.Join(" ", __args.Select(a => a == null ? "" : a.ToString()).ToArray())); return false; }
        public static bool False(ref bool __result) { __result = false; return false; }
        public static bool True(ref bool __result) { __result = true; return false; }
        public static bool RootOf(ref BlueprintRoot __result) { __result = Root; return false; }
        // The scripted d20s, in order; an unscripted roll is an error, so no case can pass on a lucky number.
        public static bool Die(ref int __result) { if (Dice.Count == 0) throw new InvalidOperationException("unscripted die"); __result = Dice.Dequeue(); return false; }
        public static bool Concealed(ref Concealment __result) { __result = Concealment.None; return false; }
        public static bool Crits(ref CriticalHitPower __result) { __result = CriticalHitPower.Normal; return false; }
        public static bool Adjust(ref StatsAdjustmentsType __result) { __result = StatsAdjustmentsType.None; return false; }
        public static bool Reaches(UnitEntityData enemy, ref bool __result) { __result = !Away.Contains(enemy); return false; }
        public static bool Acts(UnitState __instance, ref bool __result) { __result = !CannotAct.Contains(__instance); return false; }
        public static bool Ally(UnitEntityData __instance, UnitEntityData unit, ref bool __result) { __result = Party.Contains(__instance) && Party.Contains(unit); return false; }
        public static bool Distance(UnitEntityData __instance, UnitEntityData other, ref float __result) { __result = Math.Abs(Place[__instance] - Place[other]); return false; }
        public static bool Corpulence(UnitEntityData __instance, ref float __result) { __result = Body[__instance]; return false; }
        public static bool Ridden(UnitEntityData rider, ref UnitEntityData __result) { __result = Party.Contains(rider) ? Mount : null; return false; }
        public static readonly Kingmaker.Items.Slots.WeaponSlot Hand = (Kingmaker.Items.Slots.WeaponSlot)FormatterServices.GetUninitializedObject(typeof(Kingmaker.Items.Slots.WeaponSlot));
        static readonly UnitGroupMemory memory = (UnitGroupMemory)FormatterServices.GetUninitializedObject(typeof(UnitGroupMemory));
        public static bool Remembers(ref UnitGroupMemory __result) { __result = memory; return false; }
        public static bool Threat(ref Kingmaker.Items.Slots.WeaponSlot __result) { __result = Hand; return false; }
    }

    // Native AddModifier(value, component, descriptor) reads the component's engine name. Its callers here (the product's handlers and
    // the native refresh of derived stats) reach the native overload that takes the same fact and name; the stacking rules run as they are.
    static ModifiableValue.Modifier ShroudModifier(ModifiableValue stat, int value, GameLogicComponent source, ModifierDescriptor descriptor)
    {
        return stat.AddModifier(value, (object)source == null ? null : source.Fact, (object)source == null ? null : names[source], descriptor);
    }
    static IEnumerable<HarmonyLib.CodeInstruction> ShroudModifiers(IEnumerable<HarmonyLib.CodeInstruction> code)
    {
        int found = 0;
        foreach (HarmonyLib.CodeInstruction each in code)
        {
            MethodInfo called = each.operand as MethodInfo;
            if (called != null && called.Name == "AddModifier" && called.DeclaringType == typeof(ModifiableValue) && called.GetParameters().Length == 3)
            { found++; each.opcode = System.Reflection.Emit.OpCodes.Call; each.operand = typeof(CavalierChassisProbe).GetMethod("ShroudModifier", F); }
            yield return each;
        }
        if (found == 0) throw new InvalidOperationException("no modifier call to redirect");
    }

    static Game shroudGame;
    static BlueprintFeature undeadType;
    static object shroudGraph;
    static Natives shroudNatives;
    static int shroudUnits;
    static readonly List<GameLogicComponent> shroudListeners = new List<GameLogicComponent>();

    sealed class ShroudActor
    {
        public UnitEntityData Unit; public UnitDescriptor D { get { return Unit.Descriptor; } }
        public GameLogicComponent Challenge;
    }

    static void ShroudClock(double seconds) { shroudGame.Player.GameTime = TimeSpan.FromDays(40) + TimeSpan.FromSeconds(seconds); }

    static ShroudActor ShroudUnit(string id, int cavalier, bool undead, int charisma, params int[] abilities)
    {
        var d = Unit(shroudNatives.Human, false, cavalier > 0 ? (BlueprintCharacterClass)Get(shroudGraph, "Class") : null, cavalier);
        var a = new ShroudActor { Unit = Entity(d, id + "-" + (++shroudUnits)) };
        typeof(UnitDescriptor).GetField("Buffs", F).SetValue(d, new BuffCollection(d));
        typeof(UnitDescriptor).GetField("State", F).SetValue(d, new UnitState(d));
        ShroudSet(d, typeof(CharacterStats), new CharacterStats(d));
        ShroudSet(d, typeof(UnitPartsManager), new UnitPartsManager(d));
        ShroudSet(a.Unit, typeof(UnitCombatState), new UnitCombatState(a.Unit));
        ShroudSet(a.Unit, typeof(UnitCommands), new UnitCommands(a.Unit));
        d.Stats.BaseAttackBonus.BaseValue = 10; d.Stats.Strength.BaseValue = 10; d.Stats.Dexterity.BaseValue = 10; d.Stats.Charisma.BaseValue = charisma;
        typeof(UnitCombatState).GetField("m_InCombat", F).SetValue(a.Unit.CombatState, true); a.Unit.CombatState.AttackOfOpportunityCount = 1;
        if (undead) d.Progression.Features.RawFacts.Add(PetFact(undeadType));
        ShroudStubs.Place[a.Unit] = 0f; ShroudStubs.Body[a.Unit] = 0.5f;
        LevelEntry[] entries = ShroudEntries(shroudGraph, "Shroud");
        foreach (int level in abilities)
        {
            var feature = (BlueprintFeature)entries.Single(e => e.Level == level).Features.Last();
            var fact = PetFact(feature); ShroudPut(fact, "Owner", d);
            foreach (GameLogicComponent part in feature.ComponentsArray)
            {
                // The fact's own runtime copy, as native instantiation makes it, subscribed on the native event bus.
                var copy = (GameLogicComponent)NewNative(part.GetType(), names[part]);
                foreach (FieldInfo field in part.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public)) field.SetValue(copy, field.GetValue(part));
                copy.Fact = fact; ShroudPut(copy, "Owner", d); fact.Components.Add(copy);
                copy.StartListenEvents(); shroudListeners.Add(copy);
                if (level == 1) a.Challenge = copy;
            }
            d.Progression.Features.RawFacts.Add(fact);
        }
        return a;
    }
    static void ShroudPut(object owner, string name, object value)
    {
        for (Type t = owner.GetType(); t != null; t = t.BaseType)
        {
            FieldInfo field = t.GetField(name, F) ?? t.GetField("<" + name + ">k__BackingField", F);
            if (field != null) { field.SetValue(owner, value); return; }
        }
        throw new MissingFieldException(owner.GetType().FullName, name);
    }
    static void ShroudSet(object owner, Type type, object value)
    {
        for (Type t = owner.GetType(); t != null; t = t.BaseType)
            foreach (FieldInfo field in t.GetFields(F | BindingFlags.DeclaredOnly)) if (field.FieldType == type) { field.SetValue(owner, value); return; }
        throw new MissingFieldException(owner.GetType().FullName, type.Name);
    }

    // The Challenge's own delivery up to the engine's instantiation: the native RuleApplyBuff on the bus, the product's mark component
    // committing to the product's ledger.
    static GameLogicComponent ShroudMark(ShroudActor caster, ShroudActor target)
    {
        GameLogicComponent mark = null;
        var blueprint = (BlueprintBuff)Get(shroudGraph, "ChallengeMark");
        var context = (MechanicsContext)FormatterServices.GetUninitializedObject(typeof(MechanicsContext));
        typeof(MechanicsContext).GetField("m_CasterReference", F).SetValue(context, Ref(caster.Unit, caster.Unit.UniqueId));
        Rulebook.Trigger(new RuleApplyBuff(target.Unit, blueprint, context, null, (b, c, t) =>
        {
            mark = ChallengeMarkInstance(blueprint, caster.Unit, target.Unit);
            InvokeOn(mark, "OnFactActivate");
            return (Buff)mark.Fact;
        }));
        return mark;
    }
    static bool ShroudLive(ShroudActor caster, ShroudActor target)
    {
        return ReferenceEquals(Invoke(K("KingmakerMountedCombat.Integration.CavalierChallengeService"), "LiveMarkOf", caster.Unit, Get(shroudGraph, "ChallengeMark")), target.Unit);
    }
    static void ShroudEnd(GameLogicComponent mark) { InvokeOn(mark, "HandlePartyCombatStateChanged", false); }

    static ItemEntityWeapon ShroudWeapon(AttackType kind)
    {
        var type = New<BlueprintWeaponType>(null); ShroudPut(type, "m_CriticalRollEdge", 20); ShroudPut(type, "m_CriticalModifier", DamageCriticalModifierType.X2); ShroudPut(type, "m_AttackType", kind);
        var blueprint = New<BlueprintItemWeapon>(null); ShroudPut(blueprint, "m_Type", type);
        var weapon = (ItemEntityWeapon)FormatterServices.GetUninitializedObject(typeof(ItemEntityWeapon)); ShroudPut(weapon, "m_Blueprint", blueprint);
        return weapon;
    }
    static RuleCalculateWeaponStats ShroudStats(ShroudActor attacker, AttackType kind)
    {
        var stats = (RuleCalculateWeaponStats)FormatterServices.GetUninitializedObject(typeof(RuleCalculateWeaponStats));
        ShroudPut(stats, "Weapon", ShroudWeapon(kind)); ShroudPut(stats, "Initiator", attacker.Unit); typeof(RulebookEvent).GetField("m_Triggered", F).SetValue(stats, true);
        return stats;
    }
    static RuleAttackWithWeapon ShroudAttack(ShroudActor attacker, ShroudActor target, ItemEntityWeapon weapon, RuleAttackRoll roll, bool opportunity)
    {
        var attack = (RuleAttackWithWeapon)FormatterServices.GetUninitializedObject(typeof(RuleAttackWithWeapon));
        ShroudPut(attack, "Weapon", weapon); ShroudPut(attack, "Initiator", attacker.Unit); ShroudPut(attack, "Target", target.Unit); ShroudPut(attack, "AttackRoll", roll);
        attack.IsAttackOfOpportunity = opportunity;
        return attack;
    }
    // A genuine native attack roll with scripted d20s: the attack, then the confirmation when it threatens.
    static RuleAttackRoll ShroudRoll(ShroudActor attacker, ShroudActor target, AttackType kind, bool opportunity, params int[] dice)
    {
        var stats = ShroudStats(attacker, kind);
        var roll = new RuleAttackRoll(attacker.Unit, target.Unit, stats, 0) { IgnoreConcealment = true };
        roll.RuleAttackWithWeapon = ShroudAttack(attacker, target, stats.Weapon, roll, opportunity);
        foreach (int die in dice) ShroudStubs.Dice.Enqueue(die);
        Rulebook.Trigger(roll);
        if (ShroudStubs.Dice.Count != 0) throw new InvalidOperationException("a scripted die was not rolled");
        return roll;
    }
    static int ShroudBonus(ShroudActor attacker, ShroudActor target) { return ShroudRoll(attacker, target, AttackType.Melee, false, 19).AttackBonus - 10; }
    static int ShroudAc(ShroudActor attacker, ShroudActor target) { return ShroudRoll(attacker, target, AttackType.Melee, false, 19).TargetAC; }

    // The native damage rule on a prepared bundle: the weapon packet, an extra precision packet and a fire packet, 10 each.
    static string ShroudDamage(ShroudActor attacker, ShroudActor target, int enhancement, bool weaponAttack)
    {
        var weapon = ShroudWeapon(AttackType.Melee);
        var die = new DiceFormula(1, DiceType.D6);
        var hit = new PhysicalDamage(die, PhysicalDamageForm.Slashing) { PreRolledValue = 10, Enchantment = enhancement, EnchantmentTotal = enhancement };
        var precision = new PhysicalDamage(die, PhysicalDamageForm.Slashing) { PreRolledValue = 10, Precision = true, Enchantment = enhancement, EnchantmentTotal = enhancement };
        var bundle = weaponAttack ? new DamageBundle(weapon, Size.Medium, hit) : new DamageBundle(hit);
        bundle.Add(precision); bundle.Add(new EnergyDamage(die, DamageEnergyType.Fire) { PreRolledValue = 10 });
        var roll = (RuleAttackRoll)FormatterServices.GetUninitializedObject(typeof(RuleAttackRoll));
        roll.RuleAttackWithWeapon = ShroudAttack(attacker, target, weapon, roll, false);
        var rule = Rulebook.Trigger(new RuleCalculateDamage(new RuleDealDamage(attacker.Unit, target.Unit, bundle) { AttackRoll = roll }));
        return string.Join("/", rule.CalculatedDamage.Select(v => v.Source.Immune ? "immune" : v.FinalValue.ToString()).ToArray());
    }
    static void ShroudResist(ShroudActor unit, GameLogicComponent part)
    {
        var fact = PetFact(New<BlueprintFeature>("resistance")); ShroudPut(fact, "Owner", unit.D);
        fact.Components.Add(part); part.Fact = fact; ShroudPut(part, "Owner", unit.D);
        if (part is AddDamageResistanceBase) unit.D.Ensure<UnitPartDamageReduction>().Add(fact);
        else { part.StartListenEvents(); shroudListeners.Add(part); }
    }
    static AddDamageResistancePhysical ShroudReduction(int value) { var dr = New<AddDamageResistancePhysical>("reduction"); dr.Value = value; return dr; }

    // One resolved attack as the engine reports it: the weapon rule completes with its attack roll's result. A spell's touch attack has
    // only the attack roll, which runs in full.
    static void ShroudHit(ShroudActor attacker, ShroudActor victim, AttackType kind, AttackResult result, bool weaponAttack)
    {
        var stats = ShroudStats(attacker, kind);
        var roll = new RuleAttackRoll(attacker.Unit, victim.Unit, stats, 0) { IgnoreConcealment = true };
        if (!weaponAttack) { roll.AutoMiss = result != AttackResult.Hit; if (!roll.AutoMiss) ShroudStubs.Dice.Enqueue(19); Rulebook.Trigger(roll); return; }
        roll.SetFake(result);
        Rulebook.Trigger(ShroudAttack(attacker, victim, stats.Weapon, roll, false));
    }

    public static int RunShroud(Assembly product)
    {
        ShroudStart(product);
        var harmony = Harmony12.HarmonyInstance.Create("kmc.test.cavalier.shroud");
        Action<MethodBase, string> stub = (method, name) =>
        {
            if (method == null) throw new MissingMethodException(name);
            try { harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(ShroudStubs).GetMethod(name, F)), null, null); }
            catch (Exception error) { throw new InvalidOperationException("the stub " + name + " for " + method.DeclaringType.Name + "." + method.Name, error); }
        };
        // Game's construction reaches the engine: its constructor body is skipped, then the prepared instance is installed.
        stub(typeof(Game).GetConstructor(F & ~BindingFlags.Static, null, Type.EmptyTypes, null), "Skip");
        FieldInfo instance = typeof(Game).GetField("s_Instance", F);
        object held = instance.GetValue(null);
        Type service = K("KingmakerMountedCombat.Integration.CavalierChallengeService");
        BlueprintBuff markBlueprint = null;
        try
        {
            shroudGame = (Game)FormatterServices.GetUninitializedObject(typeof(Game));
            ShroudPut(shroudGame, "Rulebook", new Rulebook());
            object state = FormatterServices.GetUninitializedObject(typeof(Game).GetField("State", F).FieldType);
            var player = (Player)FormatterServices.GetUninitializedObject(typeof(Player));
            ShroudSet(player, typeof(GameDifficulty), FormatterServices.GetUninitializedObject(typeof(GameDifficulty)));
            ShroudPut(state, "Units", new EntityPool<UnitEntityData>(true)); ShroudPut(state, "PlayerState", player); ShroudPut(shroudGame, "State", state);
            ShroudPut(shroudGame, "TimeController", FormatterServices.GetUninitializedObject(typeof(TimeController)));
            instance.SetValue(null, shroudGame);
            undeadType = New<BlueprintFeature>("UndeadType");
            ShroudStubs.Root = New<BlueprintRoot>("BlueprintRoot");
            object mechanics = FormatterServices.GetUninitializedObject(typeof(SystemMechanicsRoot));
            ShroudPut(mechanics, "UndeadType", undeadType); ShroudPut(ShroudStubs.Root, "SystemMechanics", mechanics);

            Type entity = typeof(UnitEntityData), reach = typeof(UnitEngagementExtension), difficulty = typeof(GameDifficulty);
            stub(typeof(Game).GetMethod("get_BlueprintRoot", F), "RootOf");
            var calls = new HarmonyLib.Harmony("kmc.test.cavalier.shroud");
            Type morale = K("KingmakerMountedCombat.Integration.CavalierShroudChallenge"), deflection = K("KingmakerMountedCombat.Integration.CavalierShroudDeflection"), stand = K("KingmakerMountedCombat.Integration.CavalierShroudStand");
            foreach (MethodInfo caller in new[] { typeof(ModifiableValueArmorClass), typeof(ModifiableValueInitiative), typeof(ModifiableValueSavingThrow), typeof(ModifiableValueSkill), typeof(ModifiableValueHitPoints) }
                .Select(type => type.GetMethod("UpdateInternalModifiers", F | BindingFlags.DeclaredOnly)).Where(method => method != null).Concat(new[] { morale.GetMethod("OnEventAboutToTrigger", F, null, new[] { typeof(RuleAttackRoll) }, null),
                deflection.GetMethod("OnEventAboutToTrigger", F, null, new[] { typeof(RuleCalculateAC) }, null), stand.GetMethod("OnEventAboutToTrigger", F, null, new[] { typeof(RuleAttackRoll) }, null) }))
                calls.Patch(caller, null, null, new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("ShroudModifiers", F)));
            foreach (MethodInfo log in Type.GetType("UberDebug, Assembly-CSharp-firstpass", true).GetMethods(F).Where(m => m.Name == "LogException"))
                harmony.Patch(log, new Harmony12.HarmonyMethod(typeof(ShroudStubs).GetMethod("Fault", F)), null, null);
            stub(typeof(RuleRollD20).GetMethod("Roll", F), "Die");
            stub(typeof(RuleCheckTargetFlatFooted).GetMethod("OnTrigger", F), "Skip");
            stub(typeof(UnitPartConcealment).GetMethods(F).Single(m => m.Name == "Calculate"), "Concealed");
            stub(typeof(UnitCombatState).GetMethod("get_IsFlanked", F), "False");
            stub(difficulty.GetMethod("get_CritsOnParty", F), "Crits"); stub(difficulty.GetMethod("get_StatsAdjustmentsType", F), "Adjust"); stub(difficulty.GetMethod("get_TrueDeath", F), "True");
            stub(entity.GetMethod("get_IsPlayerFaction", F), "False"); stub(entity.GetMethod("IsEnemy", F), "True"); stub(entity.GetMethod("IsAlly", F), "Ally");
            stub(typeof(Kingmaker.EntitySystem.EntityDataBase).GetMethod("get_IsInGame", F), "True");
            stub(reach.GetMethod("IsEngage", F), "Reaches"); stub(reach.GetMethod("GetThreatHand", F), "Threat");
            stub(typeof(UnitState).GetMethod("get_CanAct", F), "Acts");
            stub(entity.GetMethod("get_HasMotionThisTick", F), "False"); stub(entity.GetMethod("CanAttack", F, null, new[] { entity }, null), "True");
            stub(entity.GetMethod("get_Memory", F), "Remembers"); stub(typeof(UnitGroupMemory).GetMethod("Contains", F, null, new[] { entity }, null), "True");
            stub(entity.GetMethod("DistanceTo", F, null, new[] { entity }, null), "Distance"); stub(entity.GetMethod("get_Corpulence", F), "Corpulence");
            stub(typeof(TurnBased.Controllers.CombatController).GetMethod("IsInTurnBasedCombat", F), "False");
            stub(K("KingmakerMountedCombat.Integration.MountedPatchController").GetMethod("RiddenMount", F), "Ridden");
            // The weapon rule's own body (weapon statistics, roll, projectiles, damage) is not run: its completion event is what is observed.
            stub(typeof(RuleAttackWithWeapon).GetMethod("OnTrigger", F), "Skip");
            stub(typeof(Game).GetMethod("get_IsPaused", F), "False"); stub(typeof(UnitAttackOfOpportunity).GetMethod("OnRun", F), "Skip"); stub(typeof(Kingmaker.UnitLogic.Commands.Base.UnitCommand).GetMethod("get_IsUnitEnoughClose", F), "True");

            shroudNatives = NativeLibrary();
            shroudGraph = Register(shroudNatives.ById, shroudNatives.All);
            markBlueprint = (BlueprintBuff)Get(shroudGraph, "ChallengeMark");
            var reader = typeof(CavalierChassisProbe).GetMethod("GraphReader", F).MakeGenericMethod(shroudGraph.GetType()).Invoke(null, new[] { shroudGraph });
            var session = new object();
            Invoke(service, "Start", new object[] { new Action<string>(Console.WriteLine), reader, new Func<object>(() => session), new Func<IEnumerable<UnitEntityData>>(() => new UnitEntityData[0]), new Action<Buff>(b => { }) });
            ShroudMorale(); ShroudDeflections(); ShroudReductions(); ShroudReactions();
        }
        catch (Exception error) { Check(false, "the probe ran to its end: " + error); }
        finally
        {
            foreach (GameLogicComponent c in shroudListeners) c.StopListenEvents();
            if (markBlueprint != null) Invoke(service, "Stop", markBlueprint);
            harmony.UnpatchAll("kmc.test.cavalier.shroud"); instance.SetValue(null, held);
        }
        Console.WriteLine("CAVALIER SHROUD RULES PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }

    static void ShroudMorale()
    {
        foreach (int level in new[] { 1, 3, 4, 8, 16, 20 })
        {
            ShroudClock(0);
            var rider = ShroudUnit("rider", level, false, 10, 1); var lich = ShroudUnit("lich", 0, true, 10);
            int before = ShroudBonus(rider, lich);
            var mark = ShroudMark(rider, lich);
            Check(before == 0 && ShroudBonus(rider, lich) == 1 + level / 4 && ShroudRoll(rider, lich, AttackType.Ranged, false, 19).AttackBonus == 11 + level / 4 &&
                (int)rider.D.Stats.AdditionalAttackBonus == 0, "C06A-1 level " + level + " adds +" + (1 + level / 4) + " to melee and ranged attack rolls on the marked undead, and nothing outlives the roll");
            ShroudEnd(mark);
        }
        ShroudClock(0);
        var knight = ShroudUnit("knight", 8, false, 10, 1); var ghoul = ShroudUnit("ghoul", 0, true, 10); var other = ShroudUnit("other-undead", 0, true, 10); var bandit = ShroudUnit("bandit", 0, false, 10);
        var first = ShroudMark(knight, ghoul);
        Check(ShroudBonus(knight, ghoul) == 3 && ShroudBonus(knight, other) == 0, "C06A-1 an unmarked undead beside the marked one gives nothing");
        ShroudClock(59.999); int just = ShroudBonus(knight, ghoul); ShroudClock(60); int at = ShroudBonus(knight, ghoul); ShroudClock(61);
        Check(just == 3 && at == 0 && ShroudBonus(knight, ghoul) == 0 && ShroudLive(knight, ghoul), "C06A-1 the bonus holds just before one minute of game time and is gone at one minute, while the mark itself stays");
        ShroudEnd(first);
        ShroudClock(100); var living = ShroudMark(knight, bandit);
        int alive = ShroudBonus(knight, bandit);
        var risen = PetFact(undeadType); bandit.D.Progression.Features.RawFacts.Add(risen); ShroudClock(110); int changed = ShroudBonus(knight, bandit);
        ShroudClock(160); int late = ShroudBonus(knight, bandit); ShroudClock(120); bandit.D.Progression.Features.RawFacts.Remove(risen);
        Check(alive == 0 && changed == 3 && late == 0 && ShroudBonus(knight, bandit) == 0 && ShroudLive(knight, bandit),
            "C06A-1 the undead type is read at the attack: a living mark gives nothing, one that becomes undead gives the rest of the same minute, one that stops being undead gives nothing again");
        ShroudEnd(living);
        ShroudClock(200); var early = ShroudMark(knight, ghoul); ShroudClock(210); int running = ShroudBonus(knight, ghoul); ShroudEnd(early);
        int ended = ShroudBonus(knight, ghoul); ShroudClock(259); var renewed = ShroudMark(knight, ghoul); ShroudClock(318);
        Check(running == 3 && ended == 0 && ShroudBonus(knight, ghoul) == 3, "C06A-1 ending the mark early ends the bonus at once; a new Challenge has its own full minute");
        var strong = knight.D.Stats.AdditionalAttackBonus.AddModifier(5, (Fact)null, null, ModifierDescriptor.Morale); int kept = ShroudBonus(knight, ghoul); strong.Remove();
        Check(kept == 5 && ShroudBonus(knight, ghoul) == 3, "C06A-1 it is a morale bonus: a stronger one counts alone");
        var rival = ShroudUnit("rival", 20, false, 10, 1);
        var rivalMark = ShroudMark(rival, ghoul); int undisturbed = ShroudBonus(knight, ghoul); ShroudClock(330);
        Check(undisturbed == 3 && ShroudBonus(knight, ghoul) == 0 && ShroudBonus(rival, ghoul) == 6, "C06A-1 another cavalier's Challenge on the same undead has its own minute, and neither ends nor renews this one");
        ShroudEnd(renewed); ShroudEnd(rivalMark);
        ShroudClock(400); var saved = ShroudMark(knight, ghoul); ShroudClock(410); int beforeLoad = ShroudBonus(knight, ghoul);
        InvokeOn(saved, "PostLoad");
        Check(beforeLoad == 3 && ShroudBonus(knight, ghoul) == 0 && !ShroudLive(knight, ghoul), "C06A-1 a load ends the restored mark (its existing contract), and the bonus with it");
        // A load also rebuilds the feature's component: a new instance of the same type on the same fact, which never saw the mark start.
        var standing = ShroudMark(knight, ghoul); knight.Challenge.StopListenEvents();
        var rebuilt = (GameLogicComponent)NewNative(knight.Challenge.GetType(), names[knight.Challenge]);
        foreach (FieldInfo field in rebuilt.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public)) field.SetValue(rebuilt, field.GetValue(knight.Challenge));
        rebuilt.Fact = knight.Challenge.Fact; ShroudPut(rebuilt, "Owner", knight.D); rebuilt.StartListenEvents(); shroudListeners.Add(rebuilt);
        Check(ShroudLive(knight, ghoul) && ShroudBonus(knight, ghoul) == 0, "C06A-1 even if a mark were live, a component rebuilt by a load has no start and gives nothing, never a fresh minute");
        ShroudEnd(standing);
    }

    static void ShroudDeflections()
    {
        ShroudStubs.Reset(); ShroudClock(1000);
        var rider = ShroudUnit("shielded", 15, false, 16, 1, 2); var wight = ShroudUnit("wight", 0, true, 10); var ogre = ShroudUnit("ogre", 0, false, 10); var zombie = ShroudUnit("zombie", 0, true, 10); var ally = ShroudUnit("ally", 0, false, 18);
        int before = ShroudAc(wight, rider);
        var mark = ShroudMark(rider, wight);
        // The caster's own Challenge penalty is not part of this fixture (its component is not attached), so 10 is the plain Armor Class.
        Check(before == 10 && ShroudAc(wight, rider) == 13 && ShroudRoll(wight, rider, AttackType.RangedTouch, false, 19).TargetAC == 13 && (int)rider.D.Stats.AC == 10, "C06A-1 Spiritual Shield: +3 (Charisma 16) against every attack of the marked undead, touch included, for that roll only");
        Check(ShroudAc(zombie, rider) == 10 && ShroudAc(ogre, rider) == 10 && ShroudAc(wight, ally) == 10, "C06A-1 nothing against another undead or a living foe, and nothing for an ally");
        ShroudClock(1090);
        Check(ShroudAc(wight, rider) == 13 && ShroudBonus(rider, wight) == 0, "C06A-1 the shield outlasts the one-minute attack bonus while the mark lives");
        Func<ShroudActor, int, ModifiableValue.Modifier> ring = (unit, value) => unit.D.Stats.AC.AddModifier(value, (Fact)null, null, ModifierDescriptor.Deflection);
        var worn = ring(rider, 5); int stronger = ShroudAc(wight, rider); worn.Remove();
        worn = ring(rider, 2); int weaker = ShroudAc(wight, rider); int elsewhere = ShroudAc(zombie, rider); worn.Remove();
        Check(stronger == 15 && weaker == 13 && elsewhere == 12, "C06A-1 a +5 ring of protection wins and a +2 ring gives way, never added");
        rider.D.Stats.Charisma.BaseValue = 7; int poor = ShroudAc(wight, rider); rider.D.Stats.Charisma.BaseValue = 20; int rich = ShroudAc(wight, rider); rider.D.Stats.Charisma.BaseValue = 16;
        Check(poor == 10 && rich == 15, "C06A-1 the current Charisma modifier counts, never below zero");
        ShroudEnd(mark);
        Check(ShroudAc(wight, rider) == 10, "C06A-1 the shield ends with the mark");

        // C06A-3 confirmation. A scripted 20 threatens; the second die confirms.
        var veteran = ShroudUnit("veteran", 15, false, 16, 2, 15); var warden = ShroudUnit("warden", 15, false, 16, 15); var plain = ShroudUnit("plain", 15, false, 16, 2);
        foreach (var each in new[] { veteran, warden, plain })
        {
            var live = ShroudMark(each, wight);
            var roll = ShroudRoll(wight, each, AttackType.Melee, false, 20, 2);
            Check(roll.IsCriticalRoll && roll.TargetAC == (each == warden ? 10 : 13) && roll.TargetCriticalAC == 13, "C06A-3 " + (each == veteran ? "with Spiritual Shield and Stand Against Darkness the confirmation meets +3 once, never +6" :
                each == warden ? "Stand Against Darkness alone adds +3 to the confirmation roll's Armor Class and nothing to the attack roll's" : "Spiritual Shield alone already covers the confirmation roll"));
            var foreign = ShroudRoll(zombie, each, AttackType.Melee, false, 20, 2); var onAlly = ShroudRoll(wight, ally, AttackType.Melee, false, 20, 2);
            Check(foreign.TargetCriticalAC == 10 && onAlly.TargetCriticalAC == 10, "C06A-3 no confirmation defense against an unmarked undead, and none for an ally");
            ShroudEnd(live);
        }
        var edge = ShroudMark(veteran, wight); worn = ring(veteran, 5);
        Check(ShroudRoll(wight, veteran, AttackType.Melee, false, 20, 2).TargetCriticalAC == 15, "C06A-3 a stronger ring wins on the confirmation roll too"); worn.Remove(); ShroudEnd(edge);
        var human = ShroudMark(veteran, ogre);
        Check(ShroudRoll(ogre, veteran, AttackType.Melee, false, 20, 2).TargetCriticalAC == 10, "C06A-3 a living mark's confirmation gets nothing"); ShroudEnd(human);
    }

    static void ShroudAlign(ShroudActor unit, Alignment value)
    {
        var alignment = FormatterServices.GetUninitializedObject(typeof(UnitAlignment)); typeof(UnitAlignment).GetField("m_Value", F).SetValue(alignment, (Alignment?)value);
        ShroudSet(unit.D, typeof(UnitAlignment), alignment);
    }

    static void ShroudReductions()
    {
        ShroudStubs.Reset(); ShroudClock(2000);
        var paragon = ShroudUnit("paragon", 8, false, 10, 1, 2, 8); ShroudAlign(paragon, Alignment.LawfulGood);
        Func<DamageAlignment, AddDamageResistancePhysical> against = value => { var dr = ShroudReduction(5); dr.BypassedByAlignment = true; dr.Alignment = value; return dr; };
        var mummy = ShroudUnit("mummy", 0, true, 10); ShroudResist(mummy, against(DamageAlignment.Good));
        var construct = ShroudUnit("construct", 0, false, 10); ShroudResist(construct, against(DamageAlignment.Good));
        Check(ShroudDamage(paragon, mummy, 0, true) == "10/10/10" && ShroudDamage(paragon, construct, 0, true) == "5/10/10", "C06A-2 a good rider's weapon attack overcomes an unmarked undead's 5/good, on every physical packet, and not another creature's");
        foreach (var each in new[] { new { value = Alignment.TrueNeutral, text = "a true neutral rider has no alignment that overcomes it", through = false }, new { value = Alignment.LawfulNeutral, text = "a lawful neutral rider counts as lawful only", through = false },
            new { value = Alignment.ChaoticEvil, text = "a chaotic evil rider counts as chaotic and evil, not good", through = false }, new { value = Alignment.NeutralGood, text = "a neutral good rider counts as good", through = true } })
        {
            ShroudAlign(paragon, each.value);
            Check(ShroudDamage(paragon, mummy, 0, true) == (each.through ? "10/10/10" : "5/10/10"), "C06A-2 against 5/good " + each.text);
        }
        var lawless = ShroudUnit("lawless", 0, true, 10); ShroudResist(lawless, against(DamageAlignment.Lawful));
        ShroudAlign(paragon, Alignment.LawfulNeutral); string lawful = ShroudDamage(paragon, lawless, 0, true); ShroudAlign(paragon, Alignment.TrueNeutral);
        Check(lawful == "10/10/10" && ShroudDamage(paragon, lawless, 0, true) == "5/10/10", "C06A-2 a lawful neutral rider overcomes 5/lawful; a true neutral one does not");

        // Against the marked undead: every kind of physical reduction, for this rider only.
        var dread = ShroudUnit("dread", 0, true, 10); ShroudResist(dread, ShroudReduction(5)); var silver = ShroudReduction(8); silver.BypassedByMaterial = true; silver.Material = PhysicalDamageMaterial.Silver; ShroudResist(dread, silver);
        var fire = New<AddDamageResistanceEnergy>("fire"); fire.Value = 5; fire.Type = DamageEnergyType.Fire; ShroudResist(dread, fire);
        foreach (GameLogicComponent part in new GameLogicComponent[] { fire }) typeof(Feature).GetProperty("Rank", F).GetSetMethod(true).Invoke(part.Fact, new object[] { 1 });
        var comrade = ShroudUnit("comrade", 8, false, 10, 1, 2, 8); ShroudAlign(comrade, Alignment.LawfulGood); var dog = ShroudUnit("dog", 0, false, 10);
        string unmarked = ShroudDamage(paragon, dread, 0, true);
        var mark = ShroudMark(paragon, dread);
        Check(unmarked == "2/5/5" && ShroudDamage(paragon, dread, 0, true) == "10/10/5", "C06A-2 marked: the rider's physical packets ignore DR 5/- and 8/silver entirely, and the fire packet keeps its resistance (" + unmarked + " unmarked)");
        Check(ShroudDamage(comrade, dread, 0, true) == "2/5/5" && ShroudDamage(dog, dread, 0, true) == "2/5/5", "C06A-2 not an ally of the same order without his own mark, and not the dog");
        Check(ShroudDamage(paragon, dread, 0, false) == "2/5/5", "C06A-2 not the rider's damage without his weapon (a spell, even one delivered by the weapon's attack roll)");
        Check(ShroudDamage(paragon, mummy, 0, true) == "5/10/10" && ShroudDamage(paragon, dread, 0, true) == "10/10/5", "C06A-2 another undead keeps its reduction; the marked one's reduction is ignored per attack, not removed");
        ShroudResist(dread, New<AddIncorporealDamageDivisor>("ghost"));
        string plain = ShroudDamage(paragon, dread, 0, true), magic = ShroudDamage(paragon, dread, 1, true);
        Check(plain.StartsWith("immune/immune/") && magic.StartsWith("5/5/"), "C06A-2 an incorporeal marked undead stays immune to a nonmagical weapon and halves a magic one (" + plain + ", " + magic + ")");
        ShroudEnd(mark);
        string closed = ShroudDamage(paragon, dread, 1, true);
        Check(closed.StartsWith("0/0/"), "C06A-2 the reduction applies again once the mark ends (" + closed + ")");
        var golem = ShroudUnit("golem", 0, false, 10); ShroudResist(golem, ShroudReduction(5)); var still = ShroudMark(paragon, golem);
        Check(ShroudDamage(paragon, golem, 0, true) == "5/10/10", "C06A-2 a marked target that is not undead keeps its reduction"); ShroudEnd(still);
    }

    static void ShroudReactions()
    {
        ShroudStubs.Reset(); ShroudClock(3000);
        var rider = ShroudUnit("stander", 15, false, 10, 15); var lich = ShroudUnit("revenant", 0, true, 10); var brute = ShroudUnit("brute", 0, false, 10); var ally = ShroudUnit("friend", 0, false, 10); var mount = ShroudUnit("horse", 0, false, 10); var stranger = ShroudUnit("stranger", 0, false, 10);
        foreach (var each in new[] { rider, ally, mount }) ShroudStubs.Party.Add(each.Unit);
        Action fresh = () =>
        {
            rider.Unit.Commands.Raw[0] = null; rider.Unit.Commands.Queue.Clear(); rider.Unit.CombatState.AttackOfOpportunityCount = 1;
            ShroudStubs.Away.Clear(); ShroudStubs.CannotAct.Clear(); ShroudStubs.Mount = null; ShroudStubs.Place[ally.Unit] = 2f;
        };
        Func<UnitAttackOfOpportunity> command = () => rider.Unit.Commands.Free as UnitAttackOfOpportunity;
        Func<int> left = () => rider.Unit.CombatState.AttackOfOpportunityCount;
        Func<ShroudActor, int> reaction = foe => ShroudRoll(rider, foe, AttackType.Melee, true, 19).AttackBonus - 10;
        Func<bool> nothing = () => command() == null && left() == 1;
        Action<ShroudActor> struck = victim => ShroudHit(lich, victim, AttackType.Melee, AttackResult.Hit, true);
        var engaged = (Dictionary<UnitEntityData, TimeSpan>)typeof(UnitCombatState).GetField("m_EngagedUnits", F).GetValue(rider.Unit.CombatState);
        engaged.Add(lich.Unit, TimeSpan.Zero); engaged.Add(brute.Unit, TimeSpan.Zero);
        fresh(); struck(rider);
        Check(nothing(), "C06A-3 an unmarked undead's hit gives nothing");
        var mark = ShroudMark(rider, lich);
        foreach (AttackResult hit in new[] { AttackResult.Hit, AttackResult.CriticalHit })
        {
            fresh(); ShroudHit(lich, rider, AttackType.Melee, hit, true);
            Check(command() != null && ReferenceEquals(command().Target, lich.Unit) && left() == 0, "C06A-3 a melee " + hit + " on the rider starts one native attack of opportunity on the marked undead and spends one from the allowance");
        }
        int withBonus = reaction(lich), after = reaction(lich);
        Check(withBonus == 2 && after == 0 && (int)rider.D.Stats.AdditionalAttackBonus == 0, "C06A-3 that attack roll gets +2, the next roll does not");
        fresh(); rider.Unit.CombatState.AttackOfOpportunity(lich.Unit);
        Check(command() != null && reaction(lich) == 0, "C06A-3 an attack of opportunity from any other cause gets no bonus");
        fresh(); struck(rider); int ordinary = ShroudBonus(rider, lich), wrong = reaction(brute);
        Check(ordinary == 0 && wrong == 0 && reaction(lich) == 2, "C06A-3 the rider's ordinary attack and an attack on another foe in between neither get the bonus nor use it up");
        fresh(); struck(rider); var strong = rider.D.Stats.AdditionalAttackBonus.AddModifier(4, (Fact)null, null, ModifierDescriptor.Morale);
        Check(reaction(lich) == 4, "C06A-3 the +2 is morale: the order's own larger Challenge bonus counts alone while it lasts"); strong.Remove();

        // The rider's own action cannot be interrupted yet: the engine queues the reaction and runs it afterwards.
        fresh(); var busy = (Kingmaker.UnitLogic.Commands.Base.UnitCommand)FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Integration.MountedCombatReactionCommand"));
        ShroudPut(busy, "Type", Kingmaker.UnitLogic.Commands.Base.UnitCommand.CommandType.Swift); ShroudPut(busy, "IsStarted", true); ShroudPut(busy, "IsActed", true);
        ShroudPut(busy, "Animation", FormatterServices.GetUninitializedObject(typeof(Kingmaker.Visual.Animation.Kingmaker.UnitAnimationActionHandle)));
        rider.Unit.Commands.Raw[2] = busy; struck(rider); bool queued = command() == null && rider.Unit.Commands.Queue.Count == 1 && left() == 0;
        rider.Unit.Commands.Raw[2] = null; rider.Unit.Commands.RemoveFinishedAndUpdateQueue();
        Check(queued && command() != null && reaction(lich) == 2 && reaction(lich) == 0, "C06A-3 a reaction the engine queues behind the rider's own action keeps its +2 for its one roll");

        foreach (AttackResult miss in new[] { AttackResult.Miss, AttackResult.Parried, AttackResult.MirrorImage, AttackResult.Concealment })
        { fresh(); ShroudHit(lich, rider, AttackType.Melee, miss, true); Check(nothing(), "C06A-3 nothing on a " + miss); }
        foreach (AttackType shot in new[] { AttackType.Ranged, AttackType.RangedTouch })
        { fresh(); ShroudHit(lich, rider, shot, AttackResult.Hit, true); Check(nothing(), "C06A-3 nothing on a " + shot + " hit"); }
        fresh(); ShroudHit(lich, rider, AttackType.Touch, AttackResult.Hit, false); bool touched = command() != null; fresh(); ShroudHit(lich, rider, AttackType.Touch, AttackResult.Miss, false);
        Check(touched && nothing(), "C06A-3 a melee touch attack delivering a spell (no weapon rule) counts, on a hit only");
        fresh(); ShroudHit(brute, rider, AttackType.Melee, AttackResult.Hit, true); Check(nothing(), "C06A-3 nothing for another attacker's hit");

        foreach (var each in new[] { new { at = 2.5f, near = true }, new { at = 2.6f, near = false } })
        { fresh(); ShroudStubs.Place[ally.Unit] = each.at; struck(ally); Check((command() != null) == each.near, "C06A-3 a hit on an ally " + each.at.ToString(System.Globalization.CultureInfo.InvariantCulture) + " m away (bodies 0.5 and 0.5) " + (each.near ? "counts as adjacent, the boundary included" : "is not adjacent")); }
        fresh(); ShroudStubs.Mount = mount.Unit; ShroudStubs.Body[mount.Unit] = 1f; ShroudStubs.Place[ally.Unit] = 2.9f; struck(ally);
        bool beside = command() != null; fresh(); ShroudStubs.Mount = mount.Unit; struck(mount);
        Check(beside && command() != null, "C06A-3 a mounted rider also answers for an ally adjacent to his mount, and for the mount");
        fresh(); struck(stranger); Check(nothing(), "C06A-3 nothing for an adjacent creature that is no ally");

        fresh(); ShroudStubs.Away.Add(lich.Unit); struck(rider); Check(nothing(), "C06A-3 nothing while the undead is out of the rider's reach");
        fresh(); engaged.Remove(lich.Unit); struck(rider); engaged.Add(lich.Unit, TimeSpan.Zero); Check(nothing(), "C06A-3 nothing before the engine counts the undead as engaged (the native forced queue's own condition)");
        fresh(); rider.Unit.CombatState.AttackOfOpportunityCount = 0; struck(rider); Check(command() == null && left() == 0, "C06A-3 a spent allowance gives no attack and never goes below zero");
        rider.Unit.CombatState.AttackOfOpportunityCount = 1; rider.Unit.CombatState.AttackOfOpportunity(lich.Unit);
        Check(reaction(lich) == 0, "C06A-3 a refused reaction leaves no bonus for a later attack of opportunity");
        fresh(); ShroudStubs.CannotAct.Add(rider.D.State); struck(rider); Check(nothing(), "C06A-3 nothing while the rider cannot act");
        fresh(); rider.Unit.CombatState.AttackOfOpportunityCount = 3; struck(rider); int one = left(); ShroudHit(rider, lich, AttackType.Melee, AttackResult.Hit, true);
        Check(one == 2 && left() == 2, "C06A-3 the rider's own reaction hit starts no further reaction");
        ShroudEnd(mark); fresh(); struck(rider); Check(nothing(), "C06A-3 nothing once the mark ended");
        var living = ShroudMark(rider, brute); ShroudHit(brute, rider, AttackType.Melee, AttackResult.Hit, true); Check(nothing(), "C06A-3 nothing for a living mark's hit"); ShroudEnd(living);
    }
}
