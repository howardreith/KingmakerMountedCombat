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
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Alignments;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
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
        // Who rides whom, and the pairs of units a wall stands between.
        public static readonly Dictionary<UnitEntityData, UnitEntityData> Riding = new Dictionary<UnitEntityData, UnitEntityData>();
        public static UnitEntityData[] Wall = new UnitEntityData[0];
        public static ItemEntityWeapon Held;
        public static RuleDealDamage Dealt;
        // A parry, an image or concealment decides natively inside the roll; here the result is set as the roll completes, before any handler hears of it.
        public static AttackResult? Result;
        public static void Ends(RuleAttackRoll __instance) { if (Result.HasValue) __instance.SetFake(Result.Value); }
        public static void Reset() { Dice.Clear(); Away.Clear(); CannotAct.Clear(); Party.Clear(); Riding.Clear(); Wall = new UnitEntityData[0]; }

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
        public static UnitEntityData MountOf(UnitEntityData rider) { UnitEntityData mount; return Riding.TryGetValue(rider, out mount) ? mount : null; }
        public static bool Sight(UnitEntityData __instance, UnitEntityData other, ref bool __result) { __result = !(Wall.Contains(__instance) && Wall.Contains(other)); return false; }
        public static bool HeldWeapon(ref ItemEntityWeapon __result) { __result = Held; return false; }
        // The native statistics of a plain +0 slashing weapon, and the native damage rule on whatever bundle an action built: every die shows 10.
        public static bool Statistics(RuleCalculateWeaponStats __instance) { __instance.DamageDescription[0] = ShroudSlash(0); return false; }
        public static bool Deal(RuleDealDamage __instance)
        {
            Dealt = __instance; foreach (BaseDamage each in __instance.DamageBundle) each.PreRolledValue = 10;
            ShroudPut(__instance, "Calculate", Rulebook.Trigger(new RuleCalculateDamage(__instance))); return false;
        }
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
    static DamageDescription ShroudSlash(int enhancement)
    {
        var type = new DamageTypeDescription { Type = DamageType.Physical }; type.Physical.Form = PhysicalDamageForm.Slashing; type.Physical.Enhancement = enhancement; type.Physical.EnhancementTotal = enhancement;
        return new DamageDescription { TypeDescription = type, Dice = new DiceFormula(1, DiceType.D6) };
    }
    // Each packet the target takes: its final value, whether it ignores reduction, and the alignments it counts as.
    static string ShroudPackets()
    {
        return string.Join(" ", ShroudStubs.Dealt.Calculate.CalculatedDamage.Select(v => v.FinalValue + (v.Source.IgnoreReduction ? "!" : "") + ((int)v.Source.AlignmentsMask == 0 ? "" : "[" + v.Source.AlignmentsMask + "]")).ToArray());
    }
    // The damage the native attack rule itself builds for a hit.
    static string ShroudAttackDamage(ShroudActor attacker, ShroudActor target, AttackType kind)
    {
        var stats = ShroudStats(attacker, kind); ShroudPut(stats, "DamageDescription", new List<DamageDescription> { ShroudSlash(0) });
        var roll = new RuleAttackRoll(attacker.Unit, target.Unit, stats, 0); roll.SetFake(AttackResult.Hit);
        var attack = ShroudAttack(attacker, target, stats.Weapon, roll, false); ShroudPut(attack, "WeaponStats", stats); roll.RuleAttackWithWeapon = attack;
        Rulebook.Trigger(attack.CreateRuleDealDamage(true));
        return ShroudPackets();
    }
    // A native damage action run in the attacker's context on the target, as a fact's trigger or an ability's effect runs it.
    static string ShroudAction(Kingmaker.UnitLogic.Mechanics.Actions.ContextAction action, ShroudActor attacker, ShroudActor target, RuleAttackRoll roll)
    {
        var context = (MechanicsContext)FormatterServices.GetUninitializedObject(typeof(MechanicsContext));
        typeof(MechanicsContext).GetField("m_CasterReference", F).SetValue(context, Ref(attacker.Unit, attacker.Unit.UniqueId));
        ShroudStubs.Dealt = null;
        using (new Kingmaker.UnitLogic.Mechanics.ContextData.ContextAttackData(roll)) using (context.GetDataScope(new Kingmaker.Utility.TargetWrapper(target.Unit))) action.RunAction();
        return ShroudPackets();
    }
    static void ShroudResist(ShroudActor unit, GameLogicComponent part)
    {
        var fact = PetFact(New<BlueprintFeature>("resistance")); ShroudPut(fact, "Owner", unit.D);
        fact.Components.Add(part); part.Fact = fact; ShroudPut(part, "Owner", unit.D);
        if (part is AddDamageResistanceBase) unit.D.Ensure<UnitPartDamageReduction>().Add(fact);
        else { part.StartListenEvents(); shroudListeners.Add(part); }
    }
    static AddDamageResistancePhysical ShroudReduction(int value) { var dr = New<AddDamageResistancePhysical>("reduction"); dr.Value = value; return dr; }

    // One resolved attack roll of this kind with this result.
    static void ShroudHit(ShroudActor attacker, ShroudActor victim, AttackType kind, AttackResult result, bool weaponAttack)
    {
        var stats = ShroudStats(attacker, kind);
        var roll = new RuleAttackRoll(attacker.Unit, victim.Unit, stats, 0) { IgnoreConcealment = true, AutoMiss = result == AttackResult.Miss };
        if (weaponAttack) roll.RuleAttackWithWeapon = ShroudAttack(attacker, victim, stats.Weapon, roll, false);
        if (!roll.AutoMiss) { ShroudStubs.Dice.Enqueue(result == AttackResult.CriticalHit ? 20 : 19); if (result == AttackResult.CriticalHit) ShroudStubs.Dice.Enqueue(19); }
        ShroudStubs.Result = result == AttackResult.Hit || result == AttackResult.CriticalHit || result == AttackResult.Miss ? (AttackResult?)null : result;
        Rulebook.Trigger(roll); ShroudStubs.Result = null;
        if (roll.Result != result) throw new InvalidOperationException("the attack ended as " + roll.Result);
    }
    // The opportunities waiting in the shared service; they are read and dropped here, and delivered in ShroudDelivery.
    static int ShroudAsked()
    {
        Type service = K("KingmakerMountedCombat.Integration.CavalierOpportunity");
        int count = ((System.Collections.ICollection)service.GetField("waiting", F).GetValue(null)).Count; Invoke(service, "Clear"); return count;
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
        FieldInfo liege = null; object pairs = null;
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
            foreach (MethodInfo log in Type.GetType("UberDebug, Assembly-CSharp-firstpass", true).GetMethods(BindingFlags.Static | BindingFlags.Public).Where(m => m.ReturnType == typeof(void)))
                harmony.Patch(log, new Harmony12.HarmonyMethod(typeof(ShroudStubs).GetMethod(log.Name == "LogException" ? "Fault" : "Skip", F)), null, null);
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
            stub(entity.GetMethod("HasLOS", F, null, new[] { entity }, null), "Sight");
            liege = K("KingmakerMountedCombat.Integration.CavalierLionLiege").GetField("MountOf", F); pairs = liege.GetValue(null);
            liege.SetValue(null, (Func<UnitEntityData, UnitEntityData>)ShroudStubs.MountOf);
            stub(typeof(Kingmaker.Items.Slots.WeaponSlot).GetMethod("get_MaybeWeapon", F), "HeldWeapon"); stub(typeof(RuleCalculateWeaponStats).GetMethod("OnTrigger", F), "Statistics");
            stub(typeof(RuleDealDamage).GetMethod("OnTrigger", F), "Deal");
            harmony.Patch(typeof(RuleAttackRoll).GetMethod("OnTrigger", F), null, new Harmony12.HarmonyMethod(typeof(ShroudStubs).GetMethod("Ends", F)), null);

            shroudNatives = NativeLibrary();
            shroudGraph = Register(shroudNatives.ById, shroudNatives.All);
            markBlueprint = (BlueprintBuff)Get(shroudGraph, "ChallengeMark");
            var reader = typeof(CavalierChassisProbe).GetMethod("GraphReader", F).MakeGenericMethod(shroudGraph.GetType()).Invoke(null, new[] { shroudGraph });
            var session = new object();
            Invoke(service, "Start", new object[] { new Action<string>(Console.WriteLine), reader, new Func<object>(() => session), new Func<IEnumerable<UnitEntityData>>(() => new UnitEntityData[0]), new Action<Buff>(b => { }) });
            ShroudMorale(); ShroudDeflections(); ShroudReductions(); ShroudWeaponDamage(); ShroudReactions(); ShroudAdjacency();
        }
        catch (Exception error) { Check(false, "the probe ran to its end: " + error); }
        finally
        {
            foreach (GameLogicComponent c in shroudListeners) c.StopListenEvents();
            if (markBlueprint != null) Invoke(service, "Stop", markBlueprint);
            if (pairs != null) liege.SetValue(null, pairs);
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
        Check(beforeLoad == 3 && ShroudBonus(knight, ghoul) == 0 && !ShroudLive(knight, ghoul), "C06A-1 a legacy mark without a matching save record ends and the bonus goes with it");
        // A load also rebuilds the feature's component: a new instance of the same type on the same fact, which never saw the mark start.
        var standing = ShroudMark(knight, ghoul); knight.Challenge.StopListenEvents();
        var rebuilt = (GameLogicComponent)NewNative(knight.Challenge.GetType(), names[knight.Challenge]);
        foreach (FieldInfo field in rebuilt.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public)) field.SetValue(rebuilt, field.GetValue(knight.Challenge));
        rebuilt.Fact = knight.Challenge.Fact; ShroudPut(rebuilt, "Owner", knight.D); rebuilt.StartListenEvents(); shroudListeners.Add(rebuilt);
        Check(ShroudLive(knight, ghoul) && ShroudBonus(knight, ghoul) == 0, "C06A-1 a component rebuilt without a validated start gives nothing");
        ShroudPut(standing, "RestoredStart", shroudGame.Player.GameTime);
        ShroudClock(469.999); int beforeExpiry = ShroudBonus(knight, ghoul);
        ShroudClock(470);
        Check(beforeExpiry == 3 && ShroudBonus(knight, ghoul) == 0 && ShroudLive(knight, ghoul),
            "Q11.mark a restored Shroud source grants only the balance of its original minute");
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

    // The stock game's own component of a buff that lets its caster's attacks ignore the bearer's reduction, on a native buff from that caster.
    static GameLogicComponent ShroudStock(ShroudActor caster, ShroudActor target)
    {
        var blueprint = New<BlueprintBuff>("StockIgnoreReduction"); blueprint.ComponentsArray = new BlueprintComponent[] { New<Kingmaker.Designers.Mechanics.Buffs.IgnoreTargetDR>("stock") };
        var part = ChallengeMarkInstance(blueprint, caster.Unit, target.Unit); ((Kingmaker.Designers.Mechanics.Buffs.IgnoreTargetDR)part).CheckCaster = true; part.StartListenEvents(); shroudListeners.Add(part); return part;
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

        // KI09B4: a reduction with a pool, three hits in a row. Ignored by the mark and ignored by the stock game's own IgnoreTargetDR it is spent alike,
        // and as much as by hits it reduces; a hit that meets the reduction's exception spends none of it.
        ShroudAlign(paragon, Alignment.LawfulGood); var helper = ShroudUnit("helper", 0, false, 10); var passer = ShroudUnit("passer", 0, false, 10);
        string[] ways = { "reduced", "marked", "stock", "stock, another attacker", "exception" }, course = new string[5];
        for (int way = 0; way < 5; way++)
        {
            var target = ShroudUnit("pool-" + way, 0, true, 10); var dr = ShroudReduction(5); dr.UsePool = true; dr.Pool = 12; if (way == 4) { dr.BypassedByAlignment = true; dr.Alignment = DamageAlignment.Good; }
            typeof(AddDamageResistanceBase).GetField("m_RemainPool", F).SetValue(dr, 12); ShroudResist(target, dr);
            GameLogicComponent ours = way == 1 ? ShroudMark(paragon, target) : null, stock = way == 2 || way == 3 ? ShroudStock(helper, target) : null;
            var hits = new List<string>(); for (int hit = 0; hit < 3; hit++) hits.Add(ShroudDamage(way == 2 ? helper : way == 3 ? passer : paragon, target, 0, true) + " left " + dr.GetRemainingPool());
            course[way] = string.Join(", ", hits.ToArray()); if (ours != null) ShroudEnd(ours); if (stock != null) { stock.StopListenEvents(); shroudListeners.Remove(stock); }
        }
        ShroudAlign(paragon, Alignment.TrueNeutral);   // as he was: what follows reads a rider without an alignment that overcomes
        Check(course[0] == "5/10/10 left 7, 5/10/10 left 2, 8/10/10 left 0" && course[3] == course[0], "KI09B4 a pool of 12 behind 5/-, three hits it reduces, also those of an attacker whom the stock effect on the target is not for: " + course[0] + "; " + course[3]);
        Check(course[1] == "10/10/10 left 7, 10/10/10 left 2, 10/10/10 left 0" && course[2] == course[1], "KI09B4 three hits of the marked undead's Cavalier and three under the game's own IgnoreTargetDR component: the same damage and the same points left (" + course[1] + "; " + course[2] + ")");
        Check(course[4] == "10/10/10 left 12, 10/10/10 left 12, 10/10/10 left 12", "KI09B4 three hits that the reduction's own exception lets through spend none of it (" + course[4] + ")");

        // Against the marked undead: every kind of physical reduction, for this rider only.
        var dread = ShroudUnit("dread", 0, true, 10); ShroudResist(dread, ShroudReduction(5)); var silver = ShroudReduction(8); silver.BypassedByMaterial = true; silver.Material = PhysicalDamageMaterial.Silver; ShroudResist(dread, silver);
        var fire = New<AddDamageResistanceEnergy>("fire"); fire.Value = 5; fire.Type = DamageEnergyType.Fire; ShroudResist(dread, fire);
        foreach (GameLogicComponent part in new GameLogicComponent[] { fire }) typeof(Feature).GetProperty("Rank", F).GetSetMethod(true).Invoke(part.Fact, new object[] { 1 });
        var comrade = ShroudUnit("comrade", 8, false, 10, 1, 2, 8); ShroudAlign(comrade, Alignment.LawfulGood); var dog = ShroudUnit("dog", 0, false, 10);
        string unmarked = ShroudDamage(paragon, dread, 0, true);
        var mark = ShroudMark(paragon, dread);
        Check(unmarked == "2/5/5" && ShroudDamage(paragon, dread, 0, true) == "10/10/5", "C06A-2 marked: the rider's physical packets ignore DR 5/- and 8/silver entirely, and the fire packet keeps its resistance (" + unmarked + " unmarked)");
        Check(ShroudDamage(comrade, dread, 0, true) == "2/5/5" && ShroudDamage(dog, dread, 0, true) == "2/5/5", "C06A-2 not an ally of the same order without his own mark, and not the dog");
        Check(ShroudDamage(paragon, dread, 0, false) == "2/5/5", "C06A-2 not the rider's damage without his weapon");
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

    // As Transfixing Charge does: one more physical packet added by a global handler of the same native calculation.
    sealed class ShroudExtraDice : Kingmaker.PubSubSystem.IGlobalRulebookHandler<RuleCalculateDamage>, Kingmaker.PubSubSystem.IGlobalRulebookSubscriber
    {
        public void OnEventAboutToTrigger(RuleCalculateDamage evt) { evt.DamageBundle.Add(new PhysicalDamage(new DiceFormula(1, DiceType.D6), PhysicalDamageForm.Slashing) { PreRolledValue = 10 }); }
        public void OnEventDidTrigger(RuleCalculateDamage evt) { }
    }

    // Which damage is the rider's weapon's own, on the bundles the native constructors build.
    static void ShroudWeaponDamage()
    {
        ShroudStubs.Reset(); ShroudClock(2500);
        var rider = ShroudUnit("wearer", 8, false, 10, 1, 2, 8); ShroudAlign(rider, Alignment.NeutralGood);
        var lich = ShroudUnit("lich-dr", 0, true, 10); var magic = ShroudReduction(15); magic.BypassedByMagic = true; magic.MinEnhancementBonus = 1; ShroudResist(lich, magic);
        var mummy = ShroudUnit("mummy-dr", 0, true, 10); var good = ShroudReduction(5); good.BypassedByAlignment = true; good.Alignment = DamageAlignment.Good; ShroudResist(mummy, good);
        var armor = New<Kingmaker.UnitLogic.Mechanics.Actions.ContextActionDealDamage>("armor");
        var spikes = new DamageTypeDescription { Type = DamageType.Physical }; spikes.Physical.Form = PhysicalDamageForm.Bludgeoning | PhysicalDamageForm.Piercing | PhysicalDamageForm.Slashing;
        armor.DamageType = spikes; armor.Value = new ContextDiceValue { DiceType = DiceType.D6, DiceCountValue = 2, BonusValue = 0 };
        var thrown = New<Kingmaker.UnitLogic.Mechanics.Actions.ContextActionDealWeaponDamage>("thrown");
        ShroudStubs.Held = ShroudWeapon(AttackType.Melee);
        Func<RuleAttackRoll> struck = () => { var roll = ShroudRoll(rider, lich, AttackType.Melee, false, 19); return roll; };

        Check(ShroudAttackDamage(rider, mummy, AttackType.Melee) == "10[Good]" && ShroudAttackDamage(rider, mummy, AttackType.Ranged) == "10[Good]" && ShroudAction(thrown, rider, mummy, null) == "10[Good]",
            "C06A-2 melee, ranged and thrown (Hand of the Apprentice) weapon damage, as the engine builds it, counts as the good rider's alignment against an unmarked undead's 5/good");
        Check(ShroudStubs.Dealt.AttackRoll == null || ShroudStubs.Dealt.AttackRoll.RuleAttackWithWeapon == null, "C06A-2 the thrown weapon's native damage has no weapon attack rule behind it");
        string copied = ShroudAction(armor, rider, mummy, struck()); var dealt = ShroudStubs.Dealt;
        Check(copied == "5" && dealt.DamageBundle.Weapon != null && dealt.AttackRoll.RuleAttackWithWeapon != null && ReferenceEquals(dealt.AttackRoll.Weapon, dealt.DamageBundle.Weapon) && dealt.DamageBundle.WeaponDamage == null,
            "C06A-2 damage of the rider's armor (Hodag Hide) that copies the attack's weapon and roll is not weapon damage: no alignment, 5/good applies");
        ShroudAlign(rider, Alignment.TrueNeutral);
        Check(ShroudAttackDamage(rider, mummy, AttackType.Melee) == "5" && ShroudAttackDamage(rider, mummy, AttackType.Ranged) == "5" && ShroudAction(thrown, rider, mummy, null) == "5", "C06A-2 a true neutral rider's melee, ranged and thrown weapon damage meets 5/good");
        var mark = ShroudMark(rider, lich);
        Check(ShroudAttackDamage(rider, lich, AttackType.Melee) == "10!" && ShroudAttackDamage(rider, lich, AttackType.Ranged) == "10!" && ShroudAction(thrown, rider, lich, null) == "10!", "C06A-2 marked: all three ignore the lich's 15/magic");
        Check(ShroudAction(armor, rider, lich, struck()) == "0", "C06A-2 marked: the armor's own damage is still reduced to nothing by 15/magic");
        Check(ShroudAttackDamage(ShroudUnit("squire", 0, false, 10), lich, AttackType.Melee) == "0" && ShroudAttackDamage(rider, mummy, AttackType.Melee) == "5", "C06A-2 not an ally's weapon, and not another undead's reduction");
        var extra = new ShroudExtraDice(); Kingmaker.PubSubSystem.EventBus.Subscribe(extra);
        string more = ShroudAttackDamage(rider, lich, AttackType.Melee); Kingmaker.PubSubSystem.EventBus.Unsubscribe(extra);
        Check(more == "10! 10!", "C06A-2 extra weapon dice added at the start of the native calculation, as Transfixing Charge adds them, are covered");
        ShroudEnd(mark);
        Check(ShroudAction(thrown, rider, lich, null) == "0", "C06A-2 the thrown weapon meets 15/magic again once the mark ends");
    }

    // What asks for a reaction. That it is delivered, and only then paid for, is ShroudDelivery.
    static void ShroudReactions()
    {
        ShroudStubs.Reset(); ShroudClock(3000); ShroudAsked();
        var rider = ShroudUnit("stander", 15, false, 10, 15); var lich = ShroudUnit("revenant", 0, true, 10); var brute = ShroudUnit("brute", 0, false, 10); var ally = ShroudUnit("friend", 0, false, 10); var stranger = ShroudUnit("stranger", 0, false, 10);
        foreach (var each in new[] { rider, ally }) ShroudStubs.Party.Add(each.Unit);
        ShroudStubs.Place[ally.Unit] = 2f;
        Action<ShroudActor> struck = victim => ShroudHit(lich, victim, AttackType.Melee, AttackResult.Hit, true);
        var engaged = (Dictionary<UnitEntityData, TimeSpan>)typeof(UnitCombatState).GetField("m_EngagedUnits", F).GetValue(rider.Unit.CombatState);
        engaged.Add(lich.Unit, TimeSpan.Zero); engaged.Add(brute.Unit, TimeSpan.Zero);
        struck(rider); Check(ShroudAsked() == 0, "C06A-3 an unmarked undead's hit gives nothing");
        var mark = ShroudMark(rider, lich);
        foreach (AttackResult hit in new[] { AttackResult.Hit, AttackResult.CriticalHit })
        { ShroudHit(lich, rider, AttackType.Melee, hit, true); Check(ShroudAsked() == 1 && rider.Unit.CombatState.AttackOfOpportunityCount == 1 && rider.Unit.Commands.Free == null, "C06A-3 a melee " + hit + " on the rider asks for one attack of opportunity; nothing is spent or started yet"); }
        struck(ally); Check(ShroudAsked() == 1, "C06A-3 a hit on an adjacent ally counts");
        foreach (AttackResult miss in new[] { AttackResult.Miss, AttackResult.Parried, AttackResult.MirrorImage, AttackResult.Concealment })
        { ShroudHit(lich, rider, AttackType.Melee, miss, true); Check(ShroudAsked() == 0, "C06A-3 nothing on a " + miss); }
        foreach (AttackType shot in new[] { AttackType.Ranged, AttackType.RangedTouch })
        { ShroudHit(lich, rider, shot, AttackResult.Hit, true); Check(ShroudAsked() == 0, "C06A-3 nothing on a " + shot + " hit"); }
        ShroudHit(lich, rider, AttackType.Touch, AttackResult.Hit, false); int touched = ShroudAsked(); ShroudHit(lich, rider, AttackType.Touch, AttackResult.Miss, false);
        Check(touched == 1 && ShroudAsked() == 0, "C06A-3 a melee touch attack delivering a spell (no weapon rule) counts, on a hit only");
        ShroudHit(brute, rider, AttackType.Melee, AttackResult.Hit, true); Check(ShroudAsked() == 0, "C06A-3 nothing for another attacker's hit");
        struck(stranger); Check(ShroudAsked() == 0, "C06A-3 nothing for an adjacent creature that is no ally");
        ShroudStubs.Away.Add(lich.Unit); struck(rider); Check(ShroudAsked() == 0, "C06A-3 nothing while the undead is out of the rider's reach"); ShroudStubs.Away.Clear();
        engaged.Remove(lich.Unit); struck(rider); engaged.Add(lich.Unit, TimeSpan.Zero); Check(ShroudAsked() == 0, "C06A-3 nothing before the engine counts the undead as engaged (the native forced queue's own condition)");
        rider.Unit.CombatState.AttackOfOpportunityCount = 0; struck(rider); Check(ShroudAsked() == 0, "C06A-3 nothing with a spent allowance"); rider.Unit.CombatState.AttackOfOpportunityCount = 1;
        ShroudHit(rider, lich, AttackType.Melee, AttackResult.Hit, true); Check(ShroudAsked() == 0, "C06A-3 the rider's own hit starts no reaction");
        ShroudEnd(mark); struck(rider); Check(ShroudAsked() == 0, "C06A-3 nothing once the mark ended");
        var living = ShroudMark(rider, brute); ShroudHit(brute, rider, AttackType.Melee, AttackResult.Hit, true); Check(ShroudAsked() == 0, "C06A-3 nothing for a living mark's hit"); ShroudEnd(living);
    }

    // The Order of the Lion's adjacency, on both sides: each rider stands where his mount stands and is as large as it. Bodies 0.5, mounts 1.
    static void ShroudAdjacency()
    {
        ShroudStubs.Reset(); ShroudClock(4000);
        var rider = ShroudUnit("guard", 15, false, 10, 15); var ally = ShroudUnit("ward", 0, false, 10); var horse = ShroudUnit("guard-horse", 0, false, 10); var pony = ShroudUnit("ward-horse", 0, false, 10); var lich = ShroudUnit("foe", 0, true, 10);
        foreach (var each in new[] { rider, ally, horse, pony }) ShroudStubs.Party.Add(each.Unit);
        ((Dictionary<UnitEntityData, TimeSpan>)typeof(UnitCombatState).GetField("m_EngagedUnits", F).GetValue(rider.Unit.CombatState)).Add(lich.Unit, TimeSpan.Zero);
        var mark = ShroudMark(rider, lich);
        // The riders' own positions and bodies are put far out of line, so only the mounts can decide where one is ridden.
        Func<ShroudActor, float, bool> answers = (victim, at) =>
        {
            bool ridden = ShroudStubs.Riding.ContainsKey(ally.Unit), riding = ShroudStubs.Riding.ContainsKey(rider.Unit);
            ShroudStubs.Body[horse.Unit] = ShroudStubs.Body[pony.Unit] = 1f;
            ShroudStubs.Place[rider.Unit] = riding ? 50f : 0f; ShroudStubs.Place[horse.Unit] = 0f; ShroudStubs.Place[ally.Unit] = ridden ? -50f : at; ShroudStubs.Place[pony.Unit] = at;
            return (bool)ShroudStand(rider, lich, victim);
        };
        foreach (var each in new[] { new { name = "both on foot", source = false, recipient = false, edge = 2.5f }, new { name = "only the ally mounted", source = false, recipient = true, edge = 3f },
            new { name = "only the cavalier mounted", source = true, recipient = false, edge = 3f }, new { name = "each on his own mount", source = true, recipient = true, edge = 3.5f } })
        {
            ShroudStubs.Riding.Clear(); if (each.source) ShroudStubs.Riding[rider.Unit] = horse.Unit; if (each.recipient) ShroudStubs.Riding[ally.Unit] = pony.Unit;
            string at = each.edge.ToString(System.Globalization.CultureInfo.InvariantCulture) + " m";
            Check(answers(ally, each.edge) && !answers(ally, each.edge + 0.01f), "C06A-3 " + each.name + ": adjacent at " + at + ", the boundary included, and not just beyond it");
            ShroudStubs.Wall = new[] { each.source ? horse.Unit : rider.Unit, each.recipient ? pony.Unit : ally.Unit }; bool blocked = answers(ally, 1f);
            ShroudStubs.Wall = new[] { rider.Unit, lich.Unit }; bool open = answers(ally, 1f); ShroudStubs.Wall = new UnitEntityData[0];
            Check(!blocked && open, "C06A-3 " + each.name + ": nothing without line of sight between them");
        }
        ShroudStubs.Riding.Clear(); bool apart = answers(horse, 1f); ShroudStubs.Riding[rider.Unit] = horse.Unit; ShroudStubs.Wall = new[] { rider.Unit, horse.Unit }; bool own = answers(horse, 1f); ShroudStubs.Wall = new UnitEntityData[0];
        Check(apart && own, "C06A-3 the cavalier's own mount is always adjacent while he rides it");
        ShroudEnd(mark);
    }
    // Whether a melee hit by the foe on the victim asks for the cavalier's attack of opportunity.
    static bool ShroudStand(ShroudActor rider, ShroudActor foe, ShroudActor victim) { ShroudHit(foe, victim, AttackType.Melee, AttackResult.Hit, true); return ShroudAsked() == 1; }

    // ---- from the hit to the attack it buys (review r01, findings 1 to 3) ----
    // In the Order of the Cockatrice's fight: the native engagement tick with the product's own hooks, native allowance and command slots,
    // the native action tick, and each attack's native roll.
    public static int RunShroudDelivery(Assembly product) { return CockatriceWorld(product, "SHROUD DELIVERY", ShroudDelivery); }

    sealed class ShroudParalysis : Kingmaker.UnitLogic.Mechanics.Actions.ContextAction
    {
        public override string GetCaption() { return "paralyzing touch"; }
        public override void RunAction() { if (!Context.SavingThrow.IsPassed) Target.Unit.Descriptor.State.AddCondition(UnitCondition.Paralyzed); }
    }

    // An attack command between its first blow and the end of its animations.
    sealed class Swings : UnitCommand
    {
        public bool Allowed;
        public Swings() : base(CommandType.Standard) { }
        public override bool CanStart { get { return Allowed; } }
        public override bool IsInterruptible { get { return !IsActed; } }
        protected override ResultType OnAction() { return ResultType.None; }
        protected override void TriggerAnimation() { }
    }

    // ---- the riders' own Mounted Combat reaction beside it (KI09B4): the product's service, with what the engine or the bar answers replaced ----
    static object shroudDefence;
    public static bool ShroudDefenceBuff(object service, UnitEntityData rider, BlueprintBuff blueprint, bool present, bool wanted, TimeSpan? duration)
    {
        if (present != wanted) { if (wanted) rider.Descriptor.Buffs.AddBuff(blueprint, rider, duration); else rider.Descriptor.Buffs.RemoveFact(blueprint); } return true;
    }
    public static int ShroudDefenceShield(object service, RuleSkillCheck check, UnitEntityData rider, UnitEntityData mount) { return 0; }
    public static void ShroudDefenceLog(object service, UnitEntityData rider, object record) { }
    public static int ShroudDefenceFrame() { return 0; }
    public static string ShroudDefenceName(UnityEngine.Object asset) { return "asset"; }
    static MethodInfo ShroudDefenceCall(MethodBase called)
    {
        string name = called == null ? null : called is ConstructorInfo ? (called.DeclaringType == typeof(RuleSkillCheck) ? "Scripted" : null) : called.Name == "Resolve" ? "ShroudDefend" : called.Name == "SetBuff" ? "ShroudDefenceBuff" : called.Name == "ContributeToCheck" ? "ShroudDefenceShield" :
            called.Name == "ReportToLog" ? "ShroudDefenceLog" : called.Name == "get_frameCount" ? "ShroudDefenceFrame" : called.Name == "get_name" ? "ShroudDefenceName" : null;
        return name == null ? null : typeof(CavalierChassisProbe).GetMethod(name, F);
    }
    static IEnumerable<Harmony12.CodeInstruction> ShroudDefenceCalls(IEnumerable<Harmony12.CodeInstruction> code)
    { foreach (var each in code) { var to = ShroudDefenceCall(each.operand as MethodBase); if (to != null) { each.opcode = System.Reflection.Emit.OpCodes.Call; each.operand = to; } yield return each; } }
    static IEnumerable<HarmonyLib.CodeInstruction> ShroudDefenceReads(IEnumerable<HarmonyLib.CodeInstruction> code)
    { foreach (var each in code) { var to = ShroudDefenceCall(each.operand as MethodBase); if (to != null) { each.opcode = System.Reflection.Emit.OpCodes.Call; each.operand = to; } yield return each; } }
    // The service's own decision, spending and check for one hit on a mount: its body reads the engine's frame clock, so it runs as a copy with that read and the weapon's asset name replaced.
    static void ShroudDefend(object service, RuleAttackRoll rule, UnitEntityData rider, UnitEntityData mount) { throw new InvalidOperationException("the copy is missing"); }
    static Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility shroudToggle; static BlueprintFeature shroudDefenceFeat;
    static void ShroudDefenceStart(Harmony12.HarmonyInstance harmony)
    {
        Type service = K("KingmakerMountedCombat.Integration.MountedCombatDefenseService"); var calls = new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("ShroudDefenceCalls", F));
        foreach (string caller in new[] { "Apply", "RollCheck", "ResolveAttack" }) harmony.Patch(service.GetMethod(caller, F), null, null, calls);
        HarmonyLib.Harmony.ReversePatch(service.GetMethod("Resolve", F), new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("ShroudDefend", F)), typeof(CavalierChassisProbe).GetMethod("ShroudDefenceReads", F));
        Field(cockatriceGame, "m_GameModes", Activator.CreateInstance(typeof(Game).GetField("m_GameModes", F).FieldType));
        object library = FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService"));
        foreach (string state in new[] { "Spent", "Owed", "Window" }) { var buff = New<BlueprintBuff>("MountedCombat" + state); buff.Stacking = StackingType.Replace; buff.ComponentsArray = new BlueprintComponent[0]; Field(library, "mountedCombat" + state + "Buff", buff); }
        shroudToggle = New<Kingmaker.UnitLogic.ActivatableAbilities.BlueprintActivatableAbility>("MountedCombatToggle"); shroudToggle.ComponentsArray = new BlueprintComponent[0]; Field(library, "mountedCombatToggle", shroudToggle);
        shroudDefenceFeat = New<BlueprintFeature>("MountedCombat"); shroudDefenceFeat.Ranks = 1; shroudDefenceFeat.ComponentsArray = new BlueprintComponent[0]; Field(library, "mountedCombatFeature", shroudDefenceFeat);
        shroudDefence = FormatterServices.GetUninitializedObject(service); Field(shroudDefence, "blueprints", library); Field(shroudDefence, "restorationPending", (Func<bool>)(() => false)); SetMember(shroudDefence, "Enabled", true);
    }
    // The world's mounted pairs as the service reads them: which rider belongs to a struck mount is its own question.
    static void ShroudDefencePairs(UnitEntityData[] riders, UnitEntityData[] mounts)
    {
        Type pairType = K("KingmakerMountedCombat.Integration.MountedPairServices"); object world = FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Integration.MountedWorldService")); var pairs = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(pairType));
        for (int i = 0; i < riders.Length; i++)
        {
            object services = FormatterServices.GetUninitializedObject(pairType), relationship = FormatterServices.GetUninitializedObject(K("KingmakerMountedCombat.Integration.GameMountedRelationshipService")), runtime = FormatterServices.GetUninitializedObject(relationship.GetType().GetField("runtime", F).FieldType), coordinator = FormatterServices.GetUninitializedObject(relationship.GetType().GetField("coordinator", F).FieldType);
            Field(runtime, "rider", riders[i]); Field(runtime, "mount", mounts[i]); SetMember(coordinator, "State", Enum.Parse(K("KingmakerMountedCombat.Domain.RelationshipState"), "Mounted")); Field(relationship, "runtime", runtime); Field(relationship, "coordinator", coordinator); Field(services, "Relationship", relationship); pairs.Add(services);
        }
        Field(world, "pairs", pairs); Field(shroudDefence, "world", world);
    }

    static void ShroudDelivery(BlueprintBuff mark, Action<MethodBase, string, string> reroute)
    {
        Type stand = K("KingmakerMountedCombat.Integration.CavalierShroudStand");
        reroute(stand.GetMethod("OnEventAboutToTrigger", F), "AddModifier", "Named");
        var harmony = Harmony12.HarmonyInstance.Create("kmc.test.cavalier.cockatrice");
        Action<MethodBase, string> stub = (method, name) => harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(ShroudStubs).GetMethod(name, F)), null, null);
        Type entity = typeof(UnitEntityData);
        stub(entity.GetMethod("DistanceTo", F, null, new[] { entity }, null), "Distance"); stub(entity.GetMethod("get_Corpulence", F), "Corpulence"); stub(entity.GetMethod("HasLOS", F, null, new[] { entity }, null), "Sight");
        stub(typeof(RuleSpellResistanceCheck).GetMethod("OnTrigger", F), "Skip"); harmony.Patch(typeof(Kingmaker.Utility.TargetWrapper).GetMethod("ToString", F, null, Type.EmptyTypes, null), new Harmony12.HarmonyMethod(typeof(CockatriceStubs).GetMethod("Words", F)), null, null);
        undeadType = New<BlueprintFeature>("UndeadType"); undeadType.Ranks = 1; undeadType.ComponentsArray = new BlueprintComponent[0];
        object mechanics = FormatterServices.GetUninitializedObject(typeof(SystemMechanicsRoot)); ShroudPut(mechanics, "UndeadType", undeadType); ShroudPut(CockatriceStubs.Root, "SystemMechanics", mechanics);
        var feature = (BlueprintFeature)ShroudEntries(cockatriceGraph, "Shroud").Single(e => e.Level == 15).Features.Last();

        UnitEntityData rider = null, ally = null, mount = null, lich = null, distant = null; Buff marked = null;
        Action<int> setup = allowance =>
        {
            Reset(); ShroudStubs.Reset();
            rider = Actor("sentinel", true, 15, 10); ally = Actor("charge", true, 0, 10); mount = Actor("horse", true, 0, 10); lich = Actor("kulich", false, 0, 10); distant = Actor("distant foe", false, 0, 10);
            foreach (var unit in new[] { rider, ally, mount, lich, distant }) { ShroudStubs.Place[unit] = 0f; ShroudStubs.Body[unit] = 0.5f; }
            rider.Descriptor.Progression.Features.AddFeature(feature); lich.Descriptor.Progression.Features.AddFeature(undeadType);
            Reaches(rider, lich, true); lich.Descriptor.Stats.AC.BaseValue = 25; CockatriceStubs.Rolling = true; CockatriceStubs.Idle = 15; rider.CombatState.AttackOfOpportunityCount = allowance;
            marked = lich.Descriptor.AddBuff(mark, new MechanicsContext(rider, rider.Descriptor, mark), null);
        };
        Action<UnitEntityData> hit = victim => { if (!Roll(lich, victim, AttackType.Melee, null, 19).IsHit) throw new InvalidOperationException("the undead missed"); };
        // The rider's attacks of opportunity really rolled in these frames, with the bonus of each roll, and the allowance left.
        Func<int, string> after = frames =>
        {
            Frames(rider, frames);
            return string.Join(",", CockatriceStubs.Struck.Where(a => a.IsAttackOfOpportunity && ReferenceEquals(a.Initiator, rider)).Select(a => "+" + (a.AttackRoll.AttackBonus - 10)).ToArray()) + " left " + rider.CombatState.AttackOfOpportunityCount;
        };
        Action<string, string, string> expect = (found, wanted, text) => Check(found == wanted, "C06A-3 " + text + " (" + found.Trim() + ")");

        setup(3); hit(rider); expect(after(1), "+2 left 2", "one hit: one attack of opportunity with +2 in the next frame, one spent"); expect(after(3), " left 2", "and no more");
        setup(2); hit(rider); hit(ally); expect(after(1), "+2 left 1", "a Cleave on the cavalier and his ally before one command tick: the first attack alone, the second waits unspent"); expect(after(3), "+2 left 0", "then the second, each with +2");
        setup(1); hit(rider); hit(ally); expect(after(4), "+2 left 0", "the same with one opportunity: one attack, one spent");
        setup(3); hit(rider); rider.CombatState.AttackOfOpportunity(lich); expect(after(1), "+0 left 2", "an ordinary opportunity on the same undead that comes first has no bonus"); expect(after(2), "+2 left 1", "and the reaction follows with its own");
        setup(3); hit(rider); after(1); rider.CombatState.AttackOfOpportunity(lich); expect(after(2), "+0 left 1", "an ordinary opportunity afterwards has no bonus");
        setup(3); var standing = new Order(UnitCommand.CommandType.Standard); var later = new Order(UnitCommand.CommandType.Standard); later.IgnoreCooldown(); rider.Commands.Run(standing); rider.Commands.AddToQueue(later); hit(rider);
        string waiting = after(3); bool kept = rider.Commands.Queue.Single() == later && !standing.IsFinished; standing.Allowed = later.Allowed = true;
        Check(waiting == " left 3" && kept && after(4) == "+2 left 2" && later.Result == UnitCommand.ResultType.Success, "C06A-3 the cavalier's own queued order is not erased: the reaction waits for it, unspent");

        foreach (bool done in new[] { true, false }) foreach (double end in new[] { 2.9, 3.1 })
        {
            setup(3); var blocking = new Order(UnitCommand.CommandType.Standard); var second = new Order(UnitCommand.CommandType.Standard); second.IgnoreCooldown(); rider.Commands.Run(blocking); rider.Commands.AddToQueue(second); hit(rider);
            string idle = ""; foreach (double at in new[] { 0.0, 1.0, 2.0, 2.8, end }) { Clock(at); idle += after(1); } bool whole = !blocking.IsStarted && !blocking.IsFinished && !second.IsFinished && ReferenceEquals(rider.Commands.Standard, blocking) && rider.Commands.Queue.Count == 1 && ReferenceEquals(rider.Commands.Queue.Single(), second); if (done) blocking.Allowed = second.Allowed = true; else { blocking.Interrupt(); rider.Commands.Queue.Clear(); } string made = after(6); whole &= !done || blocking.Result == UnitCommand.ResultType.Success && second.Result == UnitCommand.ResultType.Success;
            Check(whole && idle == " left 3 left 3 left 3 left 3 left 3" && made == (end < 3 ? "+2 left 2" : " left 3"), "KI09B2 his queued order is " + (done ? "done" : "called off") + " after " + end.ToString(System.Globalization.CultureInfo.InvariantCulture) + " s: the reaction " + (end < 3 ? "comes once with its +2" : "was dropped unspent and does not come later") + ", and the order was there until then" + (done ? " and is carried out" : "") + " (" + made.Trim() + ")");
        }

        // His own full attack: in real time native spreads its swings over six seconds, and from the first blow on the command cannot be
        // interrupted while an animation runs. Native itself queues an opportunity then and starts it at the end of the same action tick.
        foreach (bool native in new[] { true, false })
        {
            setup(3); var swings = new Swings { Allowed = true }; rider.Commands.Run(swings); after(1); Check(rider.Commands.HasUniterrapitble() && swings.IsRunning, "C06A-3 control: the cavalier is in the middle of a full attack");
            if (native) rider.CombatState.AttackOfOpportunity(lich); else hit(rider);
            expect(after(3), native ? "+0 left 2" : "+2 left 2", native ? "control: a native opportunity is delivered beside it" : "the reaction is delivered beside his own running full attack");
            Check(swings.IsRunning && ReferenceEquals(rider.Commands.Standard, swings), "C06A-3 and the full attack goes on");
        }

        // Between the hit and the reaction.
        setup(3); hit(rider); rider.Descriptor.State.LifeState = UnitLifeState.Unconscious; string fallen = after(2); rider.Descriptor.State.LifeState = UnitLifeState.Conscious; expect(fallen + after(2), " left 3 left 3", "a hit whose damage drops the cavalier spends nothing, then or later");
        setup(3); hit(ally); Reaches(rider, lich, false); expect(after(3), " left 3", "an undead that leaves his reach is not attacked and nothing is spent");
        setup(3); hit(ally); marked.Remove(); expect(after(3), " left 3", "a mark that ends before the reaction spends nothing");
        setup(3); hit(ally); rider.Descriptor.Progression.Features.RemoveFact(feature); expect(after(3), " left 3", "nor does a feature lost before it");
        setup(3); hit(ally); lich.Descriptor.Progression.Features.RemoveFact(undeadType); expect(after(3), " left 3", "nor a target that is no longer undead");

        // A Lich's Paralyzing Touch in the native order: the touch roll, then the saving throw, then the effect.
        var process = typeof(Kingmaker.Controllers.AbilityExecutionProcess).GetMethod("TickDeliveryProcess", F);
        var touch = New<Kingmaker.UnitLogic.Abilities.Components.AbilityDeliverTouch>("touch"); touch.TouchWeapon = Arm(AttackType.Touch).Blueprint;
        var effect = New<Kingmaker.UnitLogic.Abilities.Components.AbilityEffectRunAction>("paralysis"); effect.SavingThrowType = SavingThrowType.Fortitude;
        effect.Actions = new Kingmaker.ElementsSystem.ActionList { Actions = new Kingmaker.ElementsSystem.GameAction[] { New<ShroudParalysis>("paralyze") } };
        Action<int> paralyze = save =>
        {
            var ability = (AbilityData)FormatterServices.GetUninitializedObject(typeof(AbilityData)); ShroudPut(ability, "Blueprint", New<BlueprintAbility>("ParalyzingTouchAbility"));
            var context = (AbilityExecutionContext)FormatterServices.GetUninitializedObject(typeof(AbilityExecutionContext)); ShroudPut(context, "Ability", ability);
            ShroudPut(context, "m_CasterReference", Ref(lich, lich.UniqueId)); ShroudPut(context, "m_Params", new AbilityParams { DC = 15 }); context.FxSpawners = new List<Kingmaker.UnitLogic.Abilities.Components.Base.AbilitySpawnFx>();
            CockatriceStubs.Dice.Enqueue(19); CockatriceStubs.Dice.Enqueue(save);
            process.Invoke(null, new object[] { touch.Deliver(context, new Kingmaker.Utility.TargetWrapper(rider)), context, null, effect });
            if (CockatriceStubs.Dice.Count != 0) throw new InvalidOperationException("the touch or its saving throw was not rolled");
        };
        setup(3); paralyze(20); expect(after(3), "+2 left 2", "a Paralyzing Touch he resists: one attack with +2");
        setup(3); paralyze(1); bool held = rider.Descriptor.State.HasCondition(UnitCondition.Paralyzed); string frozen = after(3); rider.Descriptor.State.RemoveCondition(UnitCondition.Paralyzed);
        Check(held && frozen == " left 3" && after(2) == " left 3", "C06A-3 a Paralyzing Touch that paralyzes him spends nothing, then or once he recovers");

        // A mounted charge at a distant foe, admitted but not started, while he still threatens the marked undead.
        setup(3);
        Charging(rider, mount, distant, (refuses, started, intact) =>
        {
            hit(rider); expect(after(3), " left 3", "while his mounted charge is starting nothing is asked of native");
            Check(refuses(lich) && intact(), "C06A-3 the charge is untouched, and its gate would have refused the command");
            started(); var swings = new Swings { Allowed = true }; rider.Commands.Raw[1] = swings; swings.Init(rider); swings.Start(); swings.SetIsActed(true);
            expect(after(2), " left 3", "nor while the charge attack itself cannot be interrupted, when the charge would hold a queued command back"); rider.Commands.Raw[1] = null;
            expect(after(1), "+2 left 2", "once the charge attack has started the reaction comes with its +2"); Check(intact(), "C06A-3 and the charge goes on");
        });
        setup(3);
        Charging(rider, mount, distant, (refuses, started, intact) =>
        {
            hit(rider); string starting = after(2); Clock(3.1); starting += after(1); started();
            expect(starting + after(2), " left 3 left 3 left 3", "a reaction the charge holds back for more than three seconds is dropped unspent");
            rider.CombatState.AttackOfOpportunity(lich); expect(after(2), "+0 left 2", "and leaves no bonus for a later ordinary opportunity");
        });

        // KI09B4: a change of weapon that native has scheduled, which ends just inside or just outside the three seconds.
        foreach (double end in new[] { 2.9, 3.1 })
        {
            setup(3); Rearm(rider); hit(rider); string arming = after(2); Clock(2.8); arming += after(1); bool armed = cockatriceGame.HandsEquipmentController.IsUpdateScheduledFor(rider); Clock(end); Rearmed(); string done = after(3);
            Check(armed && arming == " left 3 left 3" && done == (end < 3 ? "+2 left 2" : " left 3"), "KI09B4 a change of weapon that ends after " + end.ToString(System.Globalization.CultureInfo.InvariantCulture) + " s holds the reaction back unspent; then it is " + (end < 3 ? "delivered with its +2" : "dropped") + " (" + done.Trim() + ")");
        }

        // KI09B4: two Cavaliers of the order answer the same hit in the same tick. One has his Mounted Combat reaction switched on, the other off, and the
        // mount of each is hit while both answers wait. What one is allowed, prefers and pays is not the other's.
        ShroudDefenceStart(harmony);
        foreach (bool firstOn in new[] { true, false }) foreach (int allowance in new[] { 3, 0 })
        {
            setup(allowance); var second = Actor("second sentinel", true, 15, 10); var pony = Actor("second horse", true, 0, 10); foreach (var unit in new[] { second, pony }) { ShroudStubs.Place[unit] = 0f; ShroudStubs.Body[unit] = 0.5f; }
            second.Descriptor.Progression.Features.AddFeature(feature); Reaches(second, lich, true); second.CombatState.AttackOfOpportunityCount = 2; lich.Descriptor.AddBuff(mark, new MechanicsContext(second, second.Descriptor, mark), null);
            var riders = new[] { rider, second }; var mounts = new[] { mount, pony }; var toggles = new Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbility[2];
            for (int i = 0; i < 2; i++)
            {
                var d = riders[i].Descriptor; riders[i].CombatState.Prepared = true; d.Progression.Features.AddFeature(shroudDefenceFeat); var bar = new Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbilityCollection(d); Put(d, bar.GetType(), bar);
                toggles[i] = new Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbility(shroudToggle, d); bar.RawFacts.Add(toggles[i]); Field(toggles[i], "m_IsOn", (i == 0) == firstOn);
            }
            ShroudDefencePairs(riders, mounts); var answered = Roll(lich, ally, AttackType.Melee, null, 19); string[] refusals = new string[2];
            for (int i = 0; i < 2; i++)
            {
                var blow = Roll(distant, mounts[i], AttackType.Melee, null, 19); if (toggles[i].IsOn) CockatriceStubs.Dice.Enqueue(1);
                InvokeOn(shroudDefence, "ResolveAttack", blow); object decided = Get(shroudDefence, "LastRecord"); if ((string)Get(decided, "Rider") != riders[i].UniqueId || (string)Get(decided, "Mount") != mounts[i].UniqueId) { refusals[i] = "another rider was asked"; CockatriceStubs.Dice.Clear(); continue; }
                refusals[i] = Get(Get(shroudDefence, "LastRecord"), "Refusal").ToString() + (blow.IsHit ? "" : " negated"); if (CockatriceStubs.Dice.Count != 0) throw new InvalidOperationException("the check of the rider was not rolled");
            }
            int on = firstOn ? 0 : 1; string[] state = riders.Select(unit => unit.CombatState.Cooldown.SwiftAction + "/" + unit.Descriptor.Buffs.RawFacts.Count).ToArray();
            Check(refusals[on] == "None" && refusals[1 - on] == "PreferenceOff" && state[on] == "6/1" && state[1 - on] == "0/0", "KI09B4 two Cavaliers, the " + (firstOn ? "first" : "second") + " with his reaction on: he alone tries to save his mount and pays his swift action, the other keeps his (" + string.Join(", ", refusals) + "; " + string.Join(", ", state) + ")");
            cockatriceGame.CombatEngagementController.Tick();
            bool causes = riders.All(unit => { var command = unit.Commands.Free as UnitAttackOfOpportunity; if (command == null) return ReferenceEquals(unit, rider) && allowance == 0; var told = new object[] { command, null, null }; K("KingmakerMountedCombat.Integration.CavalierOpportunity").GetMethod("Answered", F).Invoke(null, told); return ReferenceEquals(told[2], answered); });
            CockatriceStubs.Struck.Clear(); Act(); int[] first = riders.Select(Opportunities).ToArray(), saved = riders.Select(unit => unit.CombatState.AttackOfOpportunityCount).ToArray();
            bool bonus = CockatriceStubs.Struck.All(a => a.AttackRoll.AttackBonus == 12); state = riders.Select(unit => unit.CombatState.Cooldown.SwiftAction + "/" + unit.Descriptor.Buffs.RawFacts.Count).ToArray();
            Check(first[0] == (allowance > 0 ? 1 : 0) && first[1] == 1 && saved[0] == Math.Max(0, allowance - 1) && saved[1] == 1 && bonus && causes && toggles[0].IsOn == firstOn && toggles[1].IsOn != firstOn && state[on] == "6/1" && state[1 - on] == "0/0",
                "KI09B4 and in one tick each makes the attack his own allowance pays for (" + allowance + " and 2), with its +2 and for that first hit: no preference and no swift action changes (" + string.Join(", ", first.Select(n => n.ToString()).ToArray()) + "; left " + saved[0] + ", " + saved[1] + ")");
        }
    }
}
