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
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;

// Cavalier Sprint 04 charge effects on the compiled product. Real here: the paired attack command's OnAction over the native
// UnitAttack.OnAction, the product's strike scope and its transpiled call site, the level 11 feature and toggles read from the
// rider's own native collections, the reach and life rules, and the native rule objects, rulebook and event bus. Stubbed by name
// below: what needs a loaded world or random numbers. Offline evidence only.
public static class CavalierChargeProbe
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
    public static bool Skip() { return false; }
    public static bool NativeFault(Exception ex) { reported.Add("native: " + ex); return false; }
    public static bool ChargeFact(ref Fact __result) { __result = chargeFeature; return false; }
    public static bool ClassLevel(ref int __result) { __result = cavalierLevel; return false; }
    public static bool Conscious(UnitState __instance, ref bool __result) { __result = !unconscious.Contains(__instance); return false; }
    public static bool Condition(UnitState __instance, UnitCondition condition, ref bool __result) { __result = condition == UnitCondition.ImmuneToCombatManeuvers && unhandled.Contains(__instance); return false; }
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
        public readonly List<Blow> Blows = new List<Blow>();
        public Blow First { get { return Blows[0]; } }
        // Mount 0.9, rider and target 0.5 and a 5-foot weapon, with the target 1.3 m beyond the weapon's reach of the mount's centre: inside the mounted
        // admission (1.4 m of bodies), outside the rider's own footprint (1.0 m).
        public Strike()
        {
            Rider = Unit("rider", 0.5f, 0f); Mount = Unit("mount", 0.9f, 0f); Target = Unit("target", 0.5f, Reach + addedReach.Feet().Meters + 1.3f);
            values[Rider.Stats.Reach] = 5 + addedReach;
            Type pair = K("Integration.MountedPairAttackCommand");
            Command = (UnitAttack)Blank(pair);
            var wrapper = Blank<TargetWrapper>(); Set(wrapper, "Unit", Target);
            Set(Command, "Target", wrapper); Set(Command, "Executor", Rider); Set(Command, "attackTarget", Target); Set(Command, "mount", Mount);
            Set(Command, "deliveredStrikeTargets", new List<UnitEntityData>()); Set(Command, "horseBiteHoof", Activator.CreateInstance(pair.GetField("horseBiteHoof", F).FieldType, true));
            FieldInfo attacks = typeof(UnitAttack).GetField("m_AllAttacks", F); var planned = (IList)Activator.CreateInstance(attacks.FieldType);
            for (int i = 0; i < 2; i++) planned.Add(Blank(attacks.FieldType.GetGenericArguments()[0]));
            attacks.SetValue(Command, planned);
            chargeFeature = chargeFeature ?? Blank<Feature>();
            Scope = Activator.CreateInstance(effects, F, null, new object[] { Command, Rider, Mount, Target, 7L, chargeFeature, (Func<bool>)(() => { if (WhileLive != null) WhileLive(); return Live; }) }, null);
            var root = Blank<Buff>(); Set(root, "Owner", Rider.Descriptor); Set(root, "Active", true);
            effects.GetMethod("Capture", F).Invoke(Scope, new object[] { root });
            Set(Command, "Strike", Scope);
            if (hasMighty) { var fact = Blank<Feature>(); Set(fact, "Blueprint", mightyBlueprint); Set(fact, "Active", true); Set(fact, "Owner", Rider.Descriptor); Facts(Rider).Add(fact); }
            var toggles = Collection(typeof(ActivatableAbilityCollection)); Set(Rider.Descriptor, "ActivatableAbilities", toggles);
            foreach (var toggle in new[] { tripToggle, pushToggle })
            {
                bool on = preference == "Both" || preference == (toggle == tripToggle ? "Trip" : "BullRush");
                var ability = Blank<ActivatableAbility>(); Set(ability, "Blueprint", toggle); Set(ability, "Owner", Rider.Descriptor); Set(ability, "m_IsOn", on); Set(ability, "IsRunning", on); toggles.RawFacts.Add(ability);
            }
        }
        // The native action of the command, which delivers one attack rule through the product's call site. Anything the hit does to anyone
        // happens inside it, before any native life tick.
        public void Act(AttackResult result, int edge, bool isCharge, bool opportunity, bool keen, Action<Strike> outcome)
        {
            var weapon = Weapon(edge, WeaponReachFeet);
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
        maneuvers.Clear(); during = null; preference = choice; hasMighty = true; sight = true; cavalierLevel = 11; addedReach = 0;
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
        var state = Blank(typeof(Game).GetField("State", F).FieldType); Set(state, "PlayerState", Blank<Player>()); Set(game, "State", state);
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
            stub(typeof(BlueprintItemWeapon).GetMethod("get_IsMelee", F), "Melee"); stub(typeof(RuleCombatManeuver).GetMethod("OnTrigger", F), "Maneuver");
            foreach (MethodInfo log in typeof(UberDebug).GetMethods(F).Where(m => m.Name == "LogException" && m.GetParameters()[0].ParameterType == typeof(Exception) && m.GetParameters()[0].Name == "ex")) stub(log, "NativeFault");
            reported.Clear(); expectedReports = 0;
            Type service = K("Integration.CavalierChallengeService");
            service.GetField("report", F).SetValue(null, (Action<string>)(text => reported.Add(text)));
            graph = Blank(K("Integration.CavalierClassGraph")); mightyBlueprint = Asset<BlueprintFeature>(); tripToggle = Asset<BlueprintActivatableAbility>(); pushToggle = Asset<BlueprintActivatableAbility>();
            Set(graph, "MightyCharge", mightyBlueprint); Set(graph, "MightyTrip", tripToggle); Set(graph, "MightyBullRush", pushToggle);
            service.GetField("readGraph", F).SetValue(null, typeof(CavalierChargeProbe).GetMethod("ReadGraph", F).MakeGenericMethod(graph.GetType()).Invoke(null, null));
            service.GetProperty("Enabled", F).SetValue(null, true, null);
            try { body(game); } catch (Exception) { foreach (string line in reported) Console.WriteLine("    REPORTED " + line); throw; }
            if (reported.Count != expectedReports) foreach (string line in reported) Console.WriteLine("    REPORTED " + line);
            Check(reported.Count == expectedReports, title + ": no contained fault beyond the deliberate one");
        }
        finally { harmony.UnpatchAll("kmc.test.cavalier.charge"); typeof(Game).GetField("s_Instance", F).SetValue(null, held); }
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
}
