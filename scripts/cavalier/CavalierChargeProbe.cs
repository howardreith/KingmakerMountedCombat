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
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;

// Cavalier Sprint 04 charge effects on the compiled product. The product's own strike scope, its transpiled call site, the
// genuine native rule objects, rulebook and event bus run here; only what needs a loaded world (unit state reads, reach, the maneuver's
// dice) is stubbed, and every stub is named below. Offline evidence only.
public static class CavalierChargeProbe
{
    const BindingFlags F = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    static int passed;
    static readonly List<string> failures = new List<string>();
    static Assembly kmc;
    static Type effects, hooks, mighty;
    static void Check(bool ok, string text) { if (ok) { passed++; Console.WriteLine("    PASS " + text); } else { failures.Add(text); Console.WriteLine("    FAIL " + text); } }
    static Type K(string name) { return kmc.GetType("KingmakerMountedCombat." + name, true); }
    static object Blank(Type t) { return FormatterServices.GetUninitializedObject(t); }
    static T Blank<T>() { return (T)Blank(typeof(T)); }
    static void Set(object obj, string name, object value)
    {
        for (Type type = obj as Type ?? obj.GetType(); type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, F) ?? type.GetField("<" + name + ">k__BackingField", F);
            if (field != null) { field.SetValue(field.IsStatic ? null : obj, value); return; }
        }
        throw new MissingFieldException(obj.ToString(), name);
    }

    // ---- stubs: what an unloaded world cannot answer ----
    static Fact chargeFeature, mightyFeature;
    static readonly HashSet<object> unconscious = new HashSet<object>(), dead = new HashSet<object>(), outOfReach = new HashSet<object>(), cannotFall = new HashSet<object>(), friends = new HashSet<object>(), gone = new HashSet<object>();
    static object choice;
    static readonly List<RuleCombatManeuver> maneuvers = new List<RuleCombatManeuver>();
    static Action<RuleCombatManeuver> during;
    public static bool Skip() { return false; }
    public static bool ChargeFact(ref Fact __result) { __result = chargeFeature; return false; }
    public static bool MightyFact(ref Fact __result) { __result = mightyFeature; return false; }
    public static bool Conscious(UnitState __instance, ref bool __result) { __result = !unconscious.Contains(__instance); return false; }
    public static bool HitPoints(UnitEntityData __instance, ref int __result) { __result = dead.Contains(__instance) ? 0 : 20; return false; }
    public static bool InGame(EntityDataBase __instance, ref bool __result) { __result = !gone.Contains(__instance); return false; }
    public static bool Enemy(UnitEntityData unit, ref bool __result) { __result = !friends.Contains(unit); return false; }
    public static bool Engage(UnitEntityData enemy, ref bool __result) { __result = !outOfReach.Contains(enemy); return false; }
    public static bool Knock(UnitEntityData _this, ref bool __result) { __result = !cannotFall.Contains(_this); return false; }
    public static bool Melee(ref bool __result) { __result = true; return false; }
    // The native maneuver's own dice and effects; the product's rule object, initiator, target, type and reason reach it unchanged.
    public static bool Maneuver(RuleCombatManeuver __instance) { maneuvers.Add(__instance); if (during != null) during(__instance); return false; }
    static bool ChoicePrefix(ref object __result) { __result = choice; return false; }

    static UnitEntityData Unit(string id)
    {
        var actor = Blank<UnitEntityData>(); var descriptor = Blank<UnitDescriptor>(); var state = Blank<UnitState>();
        Set(actor, "Descriptor", descriptor); Set(actor, "UniqueId", id); Set(descriptor, "State", state); Set(descriptor, "Unit", actor);
        return actor;
    }
    static ItemEntityWeapon Weapon(int edge, Kingmaker.Enums.WeaponCategory category)
    {
        var type = Blank<BlueprintWeaponType>(); Set(type, "m_CriticalRollEdge", edge); Set(type, "Category", category);
        Set(type, "m_CriticalModifier", Kingmaker.Enums.Damage.DamageCriticalModifierType.X2);
        var blueprint = Blank<BlueprintItemWeapon>(); Set(blueprint, "m_Type", type);
        var weapon = Blank<ItemEntityWeapon>(); Set(weapon, "m_Blueprint", blueprint);
        return weapon;
    }

    // One admitted mounted charge delivering its first attack rule through the product's call site.
    sealed class Strike
    {
        public UnitEntityData Rider = Unit("rider"), Mount = Unit("mount"), Target = Unit("target");
        public RuleAttackWithWeapon Attack; public RuleAttackRoll Roll; public RuleCalculateAttackBonus Bonus; public RuleCalculateWeaponStats Stats;
        public object Scope; public bool Live = true; public Buff Root;
        public Strike(int edge, bool isCharge, bool opportunity)
        {
            Type pair = K("Integration.MountedPairAttackCommand");
            var command = (UnitAttack)Blank(pair);
            var wrapper = Blank<Kingmaker.Utility.TargetWrapper>(); Set(wrapper, "Unit", Target);
            Set(command, "Target", wrapper); Set(command, "Executor", Rider);
            chargeFeature = chargeFeature ?? Blank<Kingmaker.UnitLogic.Feature>();
            Scope = Activator.CreateInstance(effects, F, null, new object[] { command, Rider, Mount, Target, 7L, chargeFeature, (Func<bool>)(() => Live) }, null);
            if (mightyFeature != null) Set(mightyFeature, "Owner", Rider.Descriptor);
            Root = Blank<Buff>(); Set(Root, "Owner", Rider.Descriptor); Set(Root, "Active", true);
            effects.GetMethod("Capture", F).Invoke(Scope, new object[] { Root });
            var weapon = Weapon(edge, Kingmaker.Enums.WeaponCategory.Longsword);
            Stats = Blank<RuleCalculateWeaponStats>(); Set(Stats, "Weapon", weapon);
            Attack = Blank<RuleAttackWithWeapon>(); Set(Attack, "Weapon", weapon); Set(Attack, "WeaponStats", Stats);
            Set(Attack, "IsCharge", isCharge); Set(Attack, "IsAttackOfOpportunity", opportunity); Set(command, "LastAttackRule", Attack);
            Roll = Blank<RuleAttackRoll>(); Set(Roll, "WeaponStats", Stats); Set(Roll, "RuleAttackWithWeapon", Attack); Set(Attack, "AttackRoll", Roll);
            var inner = Blank<RuleCalculateAttackBonusWithoutTarget>(); Set(inner, "Weapon", weapon); Set(inner, "BonusSources", new List<BonusSource>());
            Bonus = Blank<RuleCalculateAttackBonus>(); Set(Bonus, "m_InnerRule", inner);
            foreach (object rule in new object[] { Attack, Roll, Bonus }) { Set(rule, "Initiator", Rider); Set(rule, "Target", Target); }
        }
        public void Deliver(AttackResult result)
        {
            FieldInfo delivering = effects.GetField("Delivering", F);
            delivering.SetValue(null, Scope);
            try { hooks.GetMethod("CavalierRoll", F).Invoke(null, new object[] { Bonus, Roll }); Roll.SetFake(result); }
            finally { delivering.SetValue(null, null); effects.GetMethod("Revoke", F).Invoke(Scope, null); }
        }
        public void Resolve() { effects.GetMethod("Resolve", F).Invoke(Scope, null); }
        public bool Qualifies { get { return (bool)effects.GetMethod("IsQualifying", F).Invoke(null, new object[] { Attack, Rider }); } }
    }

    static void Reset()
    {
        foreach (var set in new[] { unconscious, dead, outOfReach, cannotFall, friends, gone }) set.Clear();
        maneuvers.Clear(); during = null; Choose("Off");
    }
    static void Choose(string name) { choice = Enum.Parse(K("Domain.CavalierManeuver"), name); }

    static List<RuleCombatManeuver> Run(string preference, AttackResult result, Action<Strike> arrange)
    {
        Reset(); Choose(preference);
        var strike = new Strike(19, true, false);
        strike.Deliver(result);
        if (arrange != null) arrange(strike);
        strike.Resolve(); strike.Resolve();
        return maneuvers.ToList();
    }

    public static int RunMighty(Assembly product)
    {
        kmc = product; passed = 0; failures.Clear();
        effects = K("Integration.CavalierChargeEffects"); hooks = K("Integration.MountedPatchController+PatchMethods"); mighty = K("Integration.CavalierMightyCharge");
        var harmony = Harmony12.HarmonyInstance.Create("kmc.test.cavalier.charge");
        // Game's static construction reaches the engine: its own constructor body is skipped, then the prepared instance is installed.
        Type gameType = typeof(Rulebook).Assembly.GetType("Kingmaker.Game", true);
        harmony.Patch(gameType.GetConstructor(F & ~BindingFlags.Static, null, Type.EmptyTypes, null), new Harmony12.HarmonyMethod(typeof(CavalierChargeProbe).GetMethod("Skip", F)), null, null);
        var game = Blank<Game>(); Set(game, "Rulebook", new Rulebook());
        var state = Blank(typeof(Game).GetField("State", F).FieldType); Set(state, "PlayerState", Blank<Player>()); Set(game, "State", state);
        var held = typeof(Game).GetField("s_Instance", F).GetValue(null);
        Action<MethodBase, string> stub = (method, name) => { if (method == null) throw new MissingMethodException(name); harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierChargeProbe).GetMethod(name, F)), null, null); };
        try
        {
            typeof(Game).GetField("s_Instance", F).SetValue(null, game);
            stub(effects.GetMethod("Source", F), "ChargeFact"); stub(mighty.GetMethod("Source", F), "MightyFact");
            stub(typeof(UnitState).GetMethod("get_IsConscious", F), "Conscious"); stub(typeof(UnitEntityData).GetMethod("get_HPLeft", F), "HitPoints");
            stub(typeof(EntityDataBase).GetMethod("get_IsInGame", F), "InGame"); stub(typeof(UnitEntityData).GetMethod("IsEnemy", F), "Enemy");
            stub(typeof(UnitEngagementExtension).GetMethod("IsEngage", F), "Engage"); stub(typeof(UnitHelper).GetMethod("CanBeKnockedOff", F), "Knock");
            stub(typeof(BlueprintItemWeapon).GetMethod("get_IsMelee", F), "Melee"); stub(typeof(RuleCombatManeuver).GetMethod("OnTrigger", F), "Maneuver");
            Type manual = K("Domain.CavalierManeuver");
            harmony.Patch(mighty.GetMethod("Preference", F), new Harmony12.HarmonyMethod(typeof(CavalierChargeProbe).GetMethod("ChoiceOf", F).MakeGenericMethod(manual)), null, null);

            var reported = new List<string>();
            K("Integration.CavalierChallengeService").GetField("report", F).SetValue(null, (Action<string>)(text => reported.Add(text)));

            // C04A-1: the native interval of the qualifying roll, and of nothing else.
            mightyFeature = null; Reset();
            var ten = new Strike(19, true, false); ten.Deliver(AttackResult.Hit);
            Check(ten.Qualifies && !ten.Stats.DoubleCriticalEdge && ten.Stats.CriticalEdge == 19 && ten.Roll.AttackBonusPenalty == 0, "C04A-1 without the level 11 feature the qualifying charge strike keeps 19-20");
            mightyFeature = Blank<Kingmaker.UnitLogic.Feature>();
            foreach (int edge in new[] { 18, 19, 20 })
            {
                var one = new Strike(edge, true, false); int before = one.Stats.CriticalEdge; one.Deliver(AttackResult.Hit);
                int expected = 21 - 2 * (21 - edge);
                Check(before == edge && one.Stats.CriticalEdge == expected && one.Attack.Weapon.Blueprint.CriticalRollEdge == edge, "C04A-1 a " + edge + "-20 weapon threatens on " + expected + "-20 for that roll, its blueprint unchanged");
            }
            var keen = new Strike(19, true, false); keen.Stats.DoubleCriticalEdge = true; keen.Deliver(AttackResult.Hit);
            Check(keen.Stats.CriticalEdge == 17, "C04A-1 with Keen or Improved Critical already doubling it, still 17-20");
            foreach (var shape in new[] { new { name = "an ordinary attack", charge = false, aoo = false }, new { name = "an attack of opportunity", charge = true, aoo = true } })
            {
                var other = new Strike(19, shape.charge, shape.aoo); other.Deliver(AttackResult.Hit);
                Check(!other.Qualifies && other.Stats.CriticalEdge == 19, "C04A-1 " + shape.name + " keeps its own interval");
            }
            var second = new Strike(19, true, false); second.Deliver(AttackResult.Hit);
            var follow2 = Blank<RuleCalculateWeaponStats>(); Set(follow2, "Weapon", second.Attack.Weapon);
            var next = Blank<RuleAttackWithWeapon>(); Set(next, "WeaponStats", follow2); Set(next, "Weapon", second.Attack.Weapon); Set(next, "IsCharge", true); Set(next, "Initiator", second.Rider); Set(next, "Target", second.Target);
            Check(follow2.CriticalEdge == 19 && !(bool)effects.GetMethod("IsQualifying", F).Invoke(null, new object[] { next, second.Rider }), "C04A-1 a follow-up attack of the same command keeps 19-20");
            Check(!(bool)effects.GetMethod("IsQualifying", F).Invoke(null, new object[] { second.Attack, second.Mount }), "C04A-1 the mount is never the striker");

            // C04A-2: at most one native maneuver, after a hit, on a target still there.
            Check(Run("Off", AttackResult.Hit, null).Count == 0, "C04A-2 Off attempts nothing on a hit");
            foreach (string kind in new[] { "Trip", "BullRush" })
            {
                foreach (AttackResult hit in new[] { AttackResult.Hit, AttackResult.CriticalHit })
                {
                    Strike seen = null; var made = Run(kind, hit, s => seen = s);
                    Check(made.Count == 1 && made[0].Type.ToString() == kind && ReferenceEquals(made[0].Initiator, seen.Rider) && ReferenceEquals(made[0].Target, seen.Target) && ReferenceEquals(made[0].Reason.Fact, mightyFeature) &&
                        made[0].ReplaceBaseStat == null && made[0].AdditionalBonus == 0 && !made[0].IsGreater, "C04A-2 " + kind + " on a " + hit + ": one native " + kind + " by the rider against the struck target, sourced to Mighty Charge, resolved once");
                }
                foreach (AttackResult miss in new[] { AttackResult.Miss, AttackResult.Parried, AttackResult.MirrorImage, AttackResult.Concealment })
                    Check(Run(kind, miss, null).Count == 0, "C04A-2 " + kind + " attempts nothing on a " + miss);
                Check(Run(kind, AttackResult.Hit, s => dead.Add(s.Target)).Count == 0, "C04A-2 " + kind + " never follows a killing hit (0 hit points, before the native life tick)");
                Check(Run(kind, AttackResult.Hit, s => unconscious.Add(s.Target.Descriptor.State)).Count == 0, "C04A-2 " + kind + " never on an unconscious target");
                Check(Run(kind, AttackResult.Hit, s => gone.Add(s.Target)).Count == 0, "C04A-2 " + kind + " never on a target that left the game");
                Check(Run(kind, AttackResult.Hit, s => outOfReach.Add(s.Target)).Count == 0, "C04A-2 " + kind + " never once either has moved out of the rider's reach");
                Check(Run(kind, AttackResult.Hit, s => unconscious.Add(s.Rider.Descriptor.State)).Count == 0, "C04A-2 " + kind + " never by a rider who fell to a reaction");
                Check(Run(kind, AttackResult.Hit, s => unconscious.Add(s.Mount.Descriptor.State)).Count == 0, "C04A-2 " + kind + " never after the mount fell");
                Check(Run(kind, AttackResult.Hit, s => friends.Add(s.Target)).Count == 0, "C04A-2 " + kind + " never on a target no longer hostile");
                Check(Run(kind, AttackResult.Hit, s => s.Live = false).Count == 0, "C04A-3 " + kind + " never after the pair, command or mode changed");
            }
            Check(Run("Trip", AttackResult.Hit, s => cannotFall.Add(s.Target)).Count == 0 && Run("BullRush", AttackResult.Hit, s => cannotFall.Add(s.Target)).Count == 1, "C04A-2 a target that cannot be knocked prone is not tripped and can still be pushed");
            Reset(); Choose("Trip");
            var outer = new Strike(19, true, false); outer.Deliver(AttackResult.Hit); int nested = 0;
            during = rule => { nested++; outer.Resolve(); };
            outer.Resolve();
            Check(nested == 1 && maneuvers.Count == 1, "C04A-2 whatever the maneuver itself triggers cannot start another");
            Reset(); Choose("Trip");
            var faulty = new Strike(19, true, false); faulty.Deliver(AttackResult.Hit); faulty.Live = true; Set(faulty.Scope, "live", (Func<bool>)(() => { throw new InvalidOperationException("test"); }));
            bool threw = false; try { faulty.Resolve(); } catch (Exception) { threw = true; }
            if (reported.Count != 1) foreach (string line in reported) Console.WriteLine("    REPORTED " + line);
            Check(!threw && maneuvers.Count == 0 && reported.Count == 1, "C04A-2 a fault in the follow-up is reported once and leaves the delivered strike intact; nothing else faulted");
            Check(effects.GetField("Delivering", F).GetValue(null) == null, "C04A-3 no delivery scope stays open");

            // C04A-3: a native toggle on one buff turns the other off through the native ability.
            Type exclusive = K("Integration.CavalierExclusiveToggle");
            var rider = Unit("rider"); var abilities = Blank<ActivatableAbilityCollection>(); Set(rider.Descriptor, "ActivatableAbilities", abilities);
            Set(game, "TimeController", Blank<Kingmaker.Controllers.TimeController>());
            var toggles = new[] { "trip", "push", "foreign" }.Select(name =>
            {
                var ability = Blank<ActivatableAbility>(); Set(ability, "Blueprint", Blank<BlueprintActivatableAbility>()); Set(ability, "Owner", rider.Descriptor); Set(ability, "m_IsOn", true);
                return ability;
            }).ToArray();
            Set(abilities, "m_Facts", toggles.Cast<Fact>().ToList());
            var buff = Blank<Buff>(); Set(buff, "Owner", rider.Descriptor);
            var component = (GameLogicComponent)Blank(exclusive); Set(component, "Other", toggles[1].Blueprint); component.Fact = buff; Set(component, "Owner", rider.Descriptor);
            exclusive.GetMethod("OnFactActivate", F).Invoke(component, null);
            Check(toggles[0].IsOn && !toggles[1].IsOn && toggles[2].IsOn, "C04A-3 turning one preference on turns only its counterpart off, through the native ability");
        }
        finally { harmony.UnpatchAll("kmc.test.cavalier.charge"); typeof(Game).GetField("s_Instance", F).SetValue(null, held); }
        Console.WriteLine("  Mighty Charge probe: PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }
    public static bool ChoiceOf<T>(ref T __result) { __result = (T)choice; return false; }
}
