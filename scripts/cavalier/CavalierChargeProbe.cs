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
    static Fact supremeFeature;
    static int cavalierLevel = 20, saveRoll = 1, saveBonus, durationRoll = 1;
    static readonly List<RuleSavingThrow> saves = new List<RuleSavingThrow>();
    static readonly List<RuleRollDice> durations = new List<RuleRollDice>();
    sealed class Applied { public UnitDescriptor Owner; public Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff Buff; public Kingmaker.UnitLogic.Mechanics.MechanicsContext Context; public TimeSpan? Duration; }
    static readonly List<Applied> applied = new List<Applied>();
    public static bool SupremeFact(ref Fact __result) { __result = supremeFeature; return false; }
    public static bool ClassLevel(ref int __result) { __result = cavalierLevel; return false; }
    public static bool NormalCrits(ref Kingmaker.UI.SettingsUI.CriticalHitPower __result) { __result = Kingmaker.UI.SettingsUI.CriticalHitPower.Normal; return false; }
    public static bool NotPlayer(ref bool __result) { __result = false; return false; }
    public static bool ModifiedBab(ref int __result) { __result = cavalierLevel; return false; }
    // The save's and the duration's dice; the product's rule objects (unit, type, DC, reason) reach them unchanged.
    public static bool Save(RuleSavingThrow __instance) { saves.Add(__instance); Set(__instance, "D20", (RulebookEvent.RollEntry)saveRoll); Set(__instance, "StatValue", saveBonus); return false; }
    public static bool Duration(RuleRollDice __instance) { durations.Add(__instance); Set(__instance, "m_Result", durationRoll); return false; }
    public static bool Buffed(UnitDescriptor _this, Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff blueprint, Kingmaker.UnitLogic.Mechanics.MechanicsContext parentContext, TimeSpan? duration, ref Buff __result)
    { applied.Add(new Applied { Owner = _this, Buff = blueprint, Context = parentContext, Duration = duration }); __result = null; return false; }
    static T Asset<T>() where T : UnityEngine.Object
    {
        var value = Blank<T>(); Type unity = typeof(UnityEngine.Object); unity.GetField("m_CachedPtr", F).SetValue(value, new IntPtr(1)); return value;
    }
    static readonly List<RuleCombatManeuver> maneuvers = new List<RuleCombatManeuver>();
    static Action<RuleCombatManeuver> during;
    public static bool Skip() { return false; }
    // The native rulebook swallows and logs a handler's exception; here it is a reported fault.
    static List<string> reported = new List<string>();
    public static bool NativeFault(Exception ex) { reported.Add("native: " + ex); return false; }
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
        Set(descriptor, "Progression", Blank(typeof(UnitDescriptor).GetField("Progression", F).FieldType));
        var parts = Blank<UnitPartsManager>(); Set(parts, "m_Parts", new Dictionary<Type, UnitPart>()); Set(descriptor, "m_Parts", parts);
        var stats = Blank<Kingmaker.EntitySystem.Stats.CharacterStats>(); Set(stats, "BaseAttackBonus", Blank<Kingmaker.EntitySystem.Stats.ModifiableValue>()); Set(descriptor, "Stats", stats);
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
        object Record { get { return effects.GetMethod("Qualifying", F).Invoke(null, new object[] { Attack, Rider }); } }
        public int CriticalSeen { get { return (int)Record.GetType().GetField("Critical", F).GetValue(Record); } }
        public void SetCritical(int value) { Record.GetType().GetField("Critical", F).SetValue(Record, value); }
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

    static int WithWorld(Assembly product, string title, Action<Game> body)
    {
        kmc = product; passed = 0; failures.Clear();
        effects = K("Integration.CavalierChargeEffects"); hooks = K("Integration.MountedPatchController+PatchMethods"); mighty = K("Integration.CavalierMightyCharge");
        var harmony = Harmony12.HarmonyInstance.Create("kmc.test.cavalier.charge");
        // Game's static construction reaches the engine: its own constructor body is skipped, then the prepared instance is installed.
        Type gameType = typeof(Rulebook).Assembly.GetType("Kingmaker.Game", true);
        harmony.Patch(gameType.GetConstructor(F & ~BindingFlags.Static, null, Type.EmptyTypes, null), new Harmony12.HarmonyMethod(typeof(CavalierChargeProbe).GetMethod("Skip", F)), null, null);
        var game = Blank<Game>(); Set(game, "Rulebook", new Rulebook());
        var player = Blank<Player>(); Set(player, "Difficulty", Blank(typeof(Player).GetField("Difficulty", F).FieldType));
        var state = Blank(typeof(Game).GetField("State", F).FieldType); Set(state, "PlayerState", player); Set(game, "State", state);
        var held = typeof(Game).GetField("s_Instance", F).GetValue(null);
        Action<MethodBase, string> stub = (method, name) => { if (method == null) throw new MissingMethodException(name); harmony.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierChargeProbe).GetMethod(name, F)), null, null); };
        try
        {
            typeof(Game).GetField("s_Instance", F).SetValue(null, game);
            stub(effects.GetMethod("Source", F), "ChargeFact"); stub(mighty.GetMethod("Source", F), "MightyFact");
            stub(typeof(UnitState).GetMethod("get_IsConscious", F), "Conscious"); stub(typeof(UnitEntityData).GetMethod("get_HPLeft", F), "HitPoints");
            stub(typeof(EntityDataBase).GetMethod("get_IsInGame", F), "InGame"); stub(typeof(UnitEntityData).GetMethod("IsEnemy", F), "Enemy");
            stub(typeof(UnitEngagementExtension).GetMethod("IsEngage", F), "Engage"); stub(typeof(UnitHelper).GetMethod("CanBeKnockedOff", F), "Knock");
            if (kmc.GetType("KingmakerMountedCombat.Integration.CavalierCapstoneCharge") != null) stub(K("Integration.CavalierCapstoneCharge").GetMethod("Source", F), "SupremeFact");
            stub(typeof(UnitProgressionData).GetMethod("GetClassLevel", F, null, new[] { typeof(BlueprintCharacterClass) }, null), "ClassLevel"); stub(typeof(GameDifficulty).GetMethod("get_CritsOnParty", F), "NormalCrits"); stub(typeof(UnitEntityData).GetMethod("get_IsPlayerFaction", F), "NotPlayer");
            stub(typeof(Kingmaker.EntitySystem.Stats.ModifiableValue).GetMethod("get_ModifiedValue", F), "ModifiedBab");
            stub(typeof(RuleSavingThrow).GetMethod("OnTrigger", F), "Save"); stub(typeof(RuleRollDice).GetMethod("OnTrigger", F), "Duration");
            stub(typeof(UnitHelper).GetMethods(F).Single(m => m.Name == "AddBuff" && m.GetParameters()[2].ParameterType == typeof(Kingmaker.UnitLogic.Mechanics.MechanicsContext)), "Buffed");
            stub(typeof(BlueprintItemWeapon).GetMethod("get_IsMelee", F), "Melee"); stub(typeof(RuleCombatManeuver).GetMethod("OnTrigger", F), "Maneuver");
            Type manual = K("Domain.CavalierManeuver");
            harmony.Patch(mighty.GetMethod("Preference", F), new Harmony12.HarmonyMethod(typeof(CavalierChargeProbe).GetMethod("ChoiceOf", F).MakeGenericMethod(manual)), null, null);

            reported.Clear(); expectedReports = 0;
            foreach (MethodInfo log in typeof(UberDebug).GetMethods(F).Where(m => m.Name == "LogException" && m.GetParameters()[0].ParameterType == typeof(Exception) && m.GetParameters()[0].Name == "ex")) stub(log, "NativeFault");
            K("Integration.CavalierChallengeService").GetField("report", F).SetValue(null, (Action<string>)(text => reported.Add(text)));

            try { body(game); } catch (Exception) { foreach (string line in reported) Console.WriteLine("    REPORTED " + line); throw; }
            if (reported.Count != 0) foreach (string line in reported) Console.WriteLine("    REPORTED " + line);
            Check(reported.Count == expectedReports, title + ": no contained fault beyond the deliberate one");
        }
        finally { harmony.UnpatchAll("kmc.test.cavalier.charge"); typeof(Game).GetField("s_Instance", F).SetValue(null, held); }
        Console.WriteLine("  " + title + " probe: PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }
    static int expectedReports;

    public static int RunMighty(Assembly product)
    {
        return WithWorld(product, "Mighty Charge", game =>
        {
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
            expectedReports = 1;
            Check(!threw && maneuvers.Count == 0, "C04A-2 a fault in the follow-up is contained and leaves the delivered strike intact");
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
        });
    }

    // ---- level 20 damage on the genuine native RuleCalculateDamage ----
    sealed class Trace { public int Before, After, WeaponBefore; public int? ModifierAfter; public List<string> Chunks; public Strike Strike; }
    static object capstone;
    static Kingmaker.RuleSystem.Rules.Damage.PhysicalDamage Physical(int dice, int bonus, bool precision)
    {
        var damage = new Kingmaker.RuleSystem.Rules.Damage.PhysicalDamage(new DiceFormula(dice, DiceType.One), Kingmaker.Enums.Damage.PhysicalDamageForm.Slashing);
        damage.AddBonus(bonus); damage.Precision = precision; damage.Maximized = true; return damage;
    }
    // 10 eligible (5 from dice, 5 flat), 4 precision and 3 energy, as the charter's examples. K is what the native attack rule put on the weapon chunk.
    static Trace Damage(int? critical, Kingmaker.Enums.WeaponCategory category, object[] defenses, Action<Strike> arrange, bool qualifies = true, int enhancement = 0)
    {
        var strike = new Strike(19, qualifies, false);
        Set(strike.Attack.Weapon.Blueprint.Type, "Category", category);
        strike.Deliver(critical.HasValue ? AttackResult.CriticalHit : AttackResult.Hit);
        Set(strike.Roll, "IsCriticalConfirmed", critical.HasValue);
        // The precision chunk is made like the native one, from the weapon's description, which carries no enhancement: it is left out of the magic case.
        var weapon = Physical(5, 5, false); weapon.CriticalModifier = critical; weapon.Enchantment = enhancement; weapon.EnchantmentTotal = enhancement;
        var bundle = new Kingmaker.RuleSystem.Rules.Damage.DamageBundle(strike.Attack.Weapon, Kingmaker.Enums.Size.Medium, weapon);
        if (enhancement == 0) bundle.Add(Physical(0, 4, true));
        var energy = new Kingmaker.RuleSystem.Rules.Damage.EnergyDamage(new DiceFormula(0, DiceType.Zero), Kingmaker.Enums.Damage.DamageEnergyType.Fire); energy.AddBonus(3); bundle.Add(energy);
        var deal = new Kingmaker.RuleSystem.Rules.Damage.RuleDealDamage(strike.Rider, strike.Target, bundle) { AttackRoll = strike.Roll, Reason = strike.Attack };
        Set(strike.Attack, "MeleeDamage", deal);
        if (arrange != null) arrange(strike);
        var component = (GameLogicComponent)Blank(capstone.GetType());
        foreach (FieldInfo field in capstone.GetType().GetFields()) if (!field.IsStatic) field.SetValue(component, field.GetValue(capstone));
        Set(component, "Owner", strike.Rider.Descriptor);
        Kingmaker.PubSubSystem.RulebookEventBus.InitiatorRulebookSubscribers.Remove(strike.Rider); Kingmaker.PubSubSystem.RulebookEventBus.TargetRulebookSubscribers.Remove(strike.Target);
        Kingmaker.PubSubSystem.RulebookEventBus.InitiatorRulebookSubscribers.Sure(strike.Rider).Subscribe((Kingmaker.PubSubSystem.IInitiatorRulebookSubscriber)component);
        foreach (object defense in defenses) { SetOwner(defense, strike.Target.Descriptor); Kingmaker.PubSubSystem.RulebookEventBus.TargetRulebookSubscribers.Sure(strike.Target).Subscribe((Kingmaker.PubSubSystem.ITargetRulebookSubscriber)defense); }
        // The preparation rule's own body only adds sneak attack and precise strike dice (none here, and it reads the attacker's sheet):
        // its handlers run on the genuine event bus.
        Kingmaker.PubSubSystem.RulebookEventBus.OnEventAboutToTrigger(new Kingmaker.RuleSystem.Rules.Damage.RulePrepareDamage(deal));
        var calculation = Rulebook.Trigger(new Kingmaker.RuleSystem.Rules.Damage.RuleCalculateDamage(deal));
        Kingmaker.PubSubSystem.RulebookEventBus.InitiatorRulebookSubscribers.Remove(strike.Rider); Kingmaker.PubSubSystem.RulebookEventBus.TargetRulebookSubscribers.Remove(strike.Target);
        return new Trace { Before = calculation.CalculatedDamage.Sum(v => v.ValueWithoutReduction), After = calculation.CalculatedDamage.Where(v => !v.Source.Immune).Sum(v => v.FinalValue),
            WeaponBefore = calculation.CalculatedDamage[0].ValueWithoutReduction, ModifierAfter = weapon.CriticalModifier,
            Chunks = calculation.CalculatedDamage.Select(v => v.Source.Type + (v.Source.Precision ? "/precision" : "") + "=" + v.ValueWithoutReduction).ToList(), Strike = strike };
    }
    static void SetOwner(object component, UnitDescriptor owner) { for (Type t = component.GetType(); t != null; t = t.BaseType) { var f = t.GetField("<Owner>k__BackingField", F); if (f != null) { f.SetValue(component, owner); return; } } }
    // A native DR 5/- held by a genuine UnitPartDamageReduction.
    static object Reduction(int value)
    {
        var resistance = Blank<Kingmaker.UnitLogic.FactLogic.AddDamageResistancePhysical>(); resistance.Value = value;
        var part = Blank<Kingmaker.UnitLogic.Parts.UnitPartDamageReduction>(); Type type = part.GetType(); Type chunk = type.GetNestedType("Chunk", F);
        var chunks = (System.Collections.IList)Activator.CreateInstance(type.GetField("m_Chunks", F).FieldType); chunks.Add(Activator.CreateInstance(chunk, F, null, new object[] { resistance }, null));
        Set(part, "m_Chunks", chunks); Set(part, "m_SourceFacts", new List<Fact>()); Set(part, "m_Initialized", true); resistance.Fact = Blank<Kingmaker.UnitLogic.Feature>();
        return part;
    }
    static readonly Kingmaker.Enums.WeaponCategory Sword = Kingmaker.Enums.WeaponCategory.Longsword, Spear = Kingmaker.Enums.WeaponCategory.Longspear;
    static readonly object[] NoDefense = new object[0];

    static void CommonDamage(string id, int charge)
    {
        Func<string, Trace, string> text = (what, t) => id + " " + what + ": " + string.Join(" + ", t.Chunks.ToArray()) + " = " + t.Before;
        foreach (var weapon in new[] { new { name = "an ordinary weapon", category = Sword, m = charge }, new { name = "a longspear", category = Spear, m = charge + 1 } })
        {
            var hit = Damage(null, weapon.category, NoDefense, null);
            Check(hit.WeaponBefore == 10 * weapon.m && hit.Before == 10 * weapon.m + 7 && hit.ModifierAfter == null, text("a charge hit with " + weapon.name + " is x" + weapon.m + " on eligible damage, once on precision and energy, and not shown as a critical", hit));
        }
        var ordinary = Damage(null, Sword, NoDefense, null, false);
        Check(ordinary.Before == 17 && ordinary.ModifierAfter == null, text("an attack that is not the qualifying strike is unmultiplied", ordinary));
        var plainCritical = Damage(2, Sword, NoDefense, null, false);
        Check(plainCritical.Before == 27 && plainCritical.ModifierAfter == 2, text("an ordinary critical elsewhere keeps its native x2", plainCritical));
        cavalierLevel = 19; var nineteen = Damage(null, Sword, NoDefense, null); cavalierLevel = 20;
        Check(nineteen.Before == 17, text("at Cavalier 19 nothing is multiplied", nineteen));
        var off = Damage(null, Sword, NoDefense, s => { Set(s.Attack, "MeleeDamage", null); });
        Check(off.Before == 17, text("damage another effect deals with the same attack roll is not multiplied", off));
        var immune = Damage(null, Sword, new object[] { Blank<Kingmaker.UnitLogic.FactLogic.AddImmunityToCriticalHits>() }, null);
        Check(immune.WeaponBefore == 10 * charge && immune.Strike.CriticalSeen == 1, text("a target immune to critical hits still takes the charge multiplier, and no critical", immune));
        var reduced = Damage(null, Sword, new object[] { Reduction(5) }, null);
        Check(reduced.Before == 10 * charge + 7 && reduced.After == reduced.Before - 5, id + " damage reduction 5/- is applied once, after the multiplication: " + reduced.Before + " to " + reduced.After);
    }

    public static int RunSupreme(Assembly product)
    {
        return WithWorld(product, "Supreme Charge", game =>
        {
            Reset();
            capstone = Blank(K("Integration.CavalierCapstoneCharge")); supremeFeature = Blank<Kingmaker.UnitLogic.Feature>();
            CommonDamage("C04B-1", 2);
            var swordCritical = Damage(2, Sword, NoDefense, null);
            Check(swordCritical.WeaponBefore == 30 && swordCritical.ModifierAfter == 3, "C04B-1 a x2 critical with an ordinary weapon is x3: " + swordCritical.Before);
            var spearCritical = Damage(3, Spear, NoDefense, null);
            Check(spearCritical.WeaponBefore == 50 && spearCritical.Before == 57 && spearCritical.Chunks.Count == 3 && spearCritical.ModifierAfter == 5, "C04B-1 the charter example: 10 eligible x5, 4 precision and 3 energy = " + spearCritical.Before);
            var ghost = Damage(2, Sword, new object[] { Blank<Kingmaker.UnitLogic.FactLogic.GhostCriticalAndPrecisionImmunity>() }, null);
            Check(ghost.Strike.CriticalSeen == 1, "C04B-2 a confirmed critical the target's incorporeal immunity cancels counts as no critical");

            // C04B-2: one save, one duration, the right native condition.
            var graph = FormatterServices.GetUninitializedObject(K("Integration.CavalierClassGraph"));
            var stunned = Asset<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>(); var staggered = Asset<Kingmaker.UnitLogic.Buffs.Blueprints.BlueprintBuff>(); var feature = Asset<BlueprintFeature>();
            feature.ComponentsArray = new BlueprintComponent[0];
            Set(graph, "Stunned", stunned); Set(graph, "Staggered", staggered); Set(graph, "SupremeCharge", feature);
            InstallGraph(graph);
            foreach (int rounds in new[] { 1, 4 })
                foreach (var outcome in new[] { new { name = "fails", roll = 10, buff = stunned }, new { name = "succeeds", roll = 15, buff = staggered } })
                {
                    var run = Critical(2, outcome.roll, 15, rounds, null);
                    Check(saves.Count == 1 && durations.Count == 1 && applied.Count == 1 && saves[0].DifficultyClass == 30 && saves[0].Type == Kingmaker.EntitySystem.Stats.SavingThrowType.Will && ReferenceEquals(saves[0].Initiator, run.Target) &&
                        ReferenceEquals(applied[0].Buff, outcome.buff) && ReferenceEquals(applied[0].Owner, run.Target.Descriptor) && applied[0].Duration == TimeSpan.FromSeconds(6 * rounds) && ReferenceEquals(applied[0].Context.MaybeCaster, run.Rider) &&
                        durations[0].DiceFormula == new DiceFormula(1, DiceType.D4), "C04B-2 one DC 30 Will save that " + outcome.name + ": " + (outcome.buff == stunned ? "stunned" : "staggered") + " for " + rounds + " round(s), one 1d4");
                    Check(saves[0].Reason.Context.SpellDescriptor == Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.Stun && applied[0].Context.SpellDescriptor == Kingmaker.Blueprints.Classes.Spells.SpellDescriptor.None &&
                        ReferenceEquals(saves[0].Reason.Context.AssociatedBlueprint, feature), "C04B-2 the save carries the stun descriptor and Supreme Charge's name; the applied condition adds no descriptor of its own");
                }
            Critical(1, 1, 0, 1, null); Check(saves.Count == 0 && applied.Count == 0, "C04B-2 no save on a hit that was not a confirmed critical");
            Critical(2, 1, 0, 1, s => dead.Add(s.Target)); Check(saves.Count == 0 && applied.Count == 0, "C04B-2 no save by a target the hit killed");
            Critical(2, 1, 0, 1, s => outOfReach.Add(s.Target)); Check(saves.Count == 1, "C04B-2 the condition does not depend on the rider's reach after the strike");
            supremeFeature = null; Critical(2, 1, 0, 1, null); Check(saves.Count == 0 && applied.Count == 0, "C04B-2 no save without Supreme Charge"); supremeFeature = Blank<Kingmaker.UnitLogic.Feature>();

            // C04B-3: with Mighty Charge on the same strike.
            mightyFeature = Blank<Kingmaker.UnitLogic.Feature>(); var order = new List<string>();
            during = rule => order.Add("maneuver with " + saves.Count + " saves before it");
            Reset(); Choose("Trip"); during = rule => order.Add("maneuver after " + saves.Count + " saves");
            var both = new Strike(19, true, false); both.Deliver(AttackResult.CriticalHit); both.SetCritical(3); saves.Clear(); durations.Clear(); applied.Clear(); saveRoll = 1; saveBonus = 0; durationRoll = 2;
            both.Resolve(); both.Resolve();
            Check(order.SequenceEqual(new[] { "maneuver after 0 saves" }) && maneuvers.Count == 1 && saves.Count == 1 && applied.Count == 1, "C04B-3 one free maneuver, then one save and one condition, from one delivery");
        });
    }
    public static int RunGendarme(Assembly product)
    {
        return WithWorld(product, "Transfixing Charge", game =>
        {
            Reset();
            capstone = Blank(K("Integration.CavalierCapstoneCharge")); Set(capstone, "Transfixing", true); supremeFeature = null;
            CommonDamage("C04C-3", 3);
            var swordCritical = Damage(2, Sword, NoDefense, null);
            Check(swordCritical.WeaponBefore == 40 && swordCritical.Before == 52 && swordCritical.ModifierAfter == 4, "C04C-3 a x2 critical with an ordinary weapon is x4 and one extra unmultiplied 5: " + string.Join(" + ", swordCritical.Chunks.ToArray()));
            var spearCritical = Damage(3, Spear, NoDefense, null);
            Check(spearCritical.WeaponBefore == 60 && spearCritical.Before == 72 && spearCritical.Chunks.SequenceEqual(new[] { "Physical=60", "Physical/precision=4", "Energy=3", "Physical=5" }),
                "C04C-3 the charter example: 10 eligible x6, 4 precision, 3 energy and a bonus die of 5 = " + spearCritical.Before);
            var immune = Damage(2, Sword, new object[] { Blank<Kingmaker.UnitLogic.FactLogic.AddImmunityToCriticalHits>() }, null);
            Check(immune.WeaponBefore == 30 && immune.Chunks.Count == 3 && immune.Strike.CriticalSeen == 1, "C04C-3 a target immune to critical hits takes x3 and no extra dice: " + immune.Before);
            var ghost = Damage(2, Sword, new object[] { Blank<Kingmaker.UnitLogic.FactLogic.GhostCriticalAndPrecisionImmunity>() }, s => { });
            Check(ghost.Chunks.Count == 3, "C04C-3 an incorporeal target's immunity removes the extra dice with the critical");
            var reduced = Damage(2, Sword, new object[] { Reduction(5) }, null);
            Check(reduced.Before == 52 && reduced.After == 47, "C04C-3 damage reduction 5/- is applied once across the weapon and its extra dice: " + reduced.Before + " to " + reduced.After);
            var magic = Damage(2, Sword, new object[] { MagicReduction(5) }, null, true, 1);
            Check(magic.After == magic.Before, "C04C-3 the extra dice overcome the same damage reduction as the magic weapon they belong to");
            var ordinary = Damage(2, Sword, NoDefense, null, false);
            Check(ordinary.Chunks.Count == 3 && ordinary.Before == 27, "C04C-3 another critical (a second swing, an attack of opportunity, an ordinary rider) gets no extra dice");
            Critical(4, 1, 0, 1, null);
            Check(saves.Count == 0 && applied.Count == 0 && durations.Count == 0, "C04C-3 Transfixing Charge never asks for a save and never stuns or staggers");
        });
    }
    static object MagicReduction(int value)
    {
        object part = Reduction(value); var chunks = (System.Collections.IList)part.GetType().GetField("m_Chunks", F).GetValue(part);
        Set(((System.Collections.IEnumerable)chunks).Cast<object>().Single().GetType().GetProperty("DR", F).GetValue(chunks[0], null), "BypassedByMagic", true);
        Set(chunks[0].GetType().GetProperty("DR", F).GetValue(chunks[0], null), "MinEnhancementBonus", 1);
        return part;
    }
    static Strike Critical(int multiplier, int roll, int bonus, int rounds, Action<Strike> arrange)
    {
        Reset(); saves.Clear(); durations.Clear(); applied.Clear(); saveRoll = roll; saveBonus = bonus; durationRoll = rounds;
        var strike = new Strike(19, true, false); strike.Deliver(multiplier > 1 ? AttackResult.CriticalHit : AttackResult.Hit); strike.SetCritical(multiplier);
        if (arrange != null) arrange(strike);
        strike.Resolve(); strike.Resolve();
        return strike;
    }
    static void InstallGraph(object graph)
    {
        Type service = K("Integration.CavalierChallengeService"); FieldInfo reader = service.GetField("readGraph", F);
        reader.SetValue(null, typeof(CavalierChargeProbe).GetMethod("ReadGraph", F).MakeGenericMethod(graph.GetType()).Invoke(null, new[] { graph }));
        service.GetProperty("Enabled", F).SetValue(null, true, null);
    }
    static Func<T> ReadGraph<T>(object graph) { return () => (T)graph; }
    public static bool ChoiceOf<T>(ref T __result) { __result = (T)choice; return false; }
}
