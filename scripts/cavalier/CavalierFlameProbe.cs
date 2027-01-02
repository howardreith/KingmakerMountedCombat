using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using Newtonsoft.Json;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Weapons;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using TurnBased.Controllers;

// Cavalier Sprint 07, Order of the Flame, on the compiled product. The genuine rulebook, event bus, damage rule, life controller, buff
// collection, stats, fact save and load and the product's own components run here. What needs a loaded world is stubbed, each stub
// named below: the settings screens, hostility, visibility, concealment, faction, body sizes, riding, the turn-based flag, the engine's component clone and destroy,
// hit effects and the native death presentation. Offline evidence only.
public static partial class CavalierChassisProbe
{
    // ---- stubs ----
    static bool flameTurnBased, flameConcealed;
    static readonly HashSet<object> flameHidden = new HashSet<object>(), flameFoes = new HashSet<object>();
    static readonly List<string> flameFaults = new List<string>(), flameDropped = new List<string>();
    static BlueprintItemWeapon flameBow;
    public static bool FlameSkip() { return false; }
    public static bool FlameYes(ref bool __result) { __result = true; return false; }
    public static bool FlameNoAdjustment(ref Kingmaker.UI.SettingsUI.StatsAdjustmentsType __result) { __result = Kingmaker.UI.SettingsUI.StatsAdjustmentsType.None; return false; }
    public static bool FlameNormalCrits(ref Kingmaker.UI.SettingsUI.CriticalHitPower __result) { __result = Kingmaker.UI.SettingsUI.CriticalHitPower.Normal; return false; }
    public static bool FlameFull(ref float __result) { __result = 1f; return false; }
    public static bool FlameHostile(UnitEntityData __instance, UnitEntityData unit, ref bool __result) { __result = flameFoes.Contains(__instance) != flameFoes.Contains(unit); return false; }
    public static bool FlameParty(UnitEntityData __instance, ref bool __result) { __result = !flameFoes.Contains(__instance); return false; }
    public static bool FlameOwnParty(UnitDescriptor __instance, ref bool __result) { __result = !flameFoes.Contains(__instance.Unit); return false; }
    public static bool FlameLabel(UnitDescriptor __instance, ref string __result) { __result = __instance.Unit.UniqueId; return false; }
    public static bool FlameFoe(UnitEntityData __instance, ref bool __result) { __result = flameFoes.Contains(__instance); return false; }
    public static bool FlameVisible(EntityDataBase __instance, ref bool __result) { __result = !flameHidden.Contains(__instance); return false; }
    public static bool FlameConceal(ref Kingmaker.Enums.Concealment __result) { __result = flameConcealed ? Kingmaker.Enums.Concealment.Total : Kingmaker.Enums.Concealment.None; return false; }
    static readonly Dictionary<object, float> flameBodies = new Dictionary<object, float>();
    static UnitEntityData flameRider, flameMount;
    public static bool FlameBody(UnitEntityData __instance, ref float __result) { if (!flameBodies.TryGetValue(__instance, out __result)) __result = 0f; return false; }
    public static bool FlameRidden(UnitEntityData rider, ref UnitEntityData __result) { __result = flameMount != null && ReferenceEquals(rider, flameRider) ? flameMount : null; return false; }
    public static bool FlameMode(ref bool __result) { __result = flameTurnBased; return false; }
    public static bool FlameMelee(BlueprintItemWeapon __instance, ref bool __result) { __result = !ReferenceEquals(__instance, flameBow); return false; }
    // Native methods that run as they are except for their calls into the loaded world: leaving combat, the death presentation, the
    // hit effect, and the engine's clone and destruction of a fact's components (RebuildComponents is the probe's own clone).
    // The native overload reads the component's engine name; the same modifier is added through its sibling with the probe's name.
    static ModifiableValue.Modifier FlameModify(ModifiableValue stat, int value, GameLogicComponent source, Kingmaker.Enums.ModifierDescriptor descriptor)
    {
        return stat.AddModifier(value, (object)source == null ? null : source.Fact, (object)source == null ? null : source.GetType().Name, descriptor);
    }
    static void FlameDispose(Fact fact)
    {
        if (fact.Active) fact.Deactivate();
        foreach (GameLogicComponent component in fact.Components) component.StopListenEvents();
        fact.Components.Clear();
        FlameField(fact, "IsDisposed", true); FlameField(fact, "Active", false);
    }
    static void FlamePlayHit(RuleDealDamage rule) { }
    static void FlameLeave(UnitEntityData unit) { FlameField(unit.CombatState, "m_InCombat", false); unit.CombatState.Prepared = false; }
    static void FlameDeath(UnitEntityData unit, bool alreadyDead) { }
    static int flameSeams;
    static void FlameSeam(MethodBase method, int expected)
    {
        flameSeams = 0;
        try { flamePatches.Patch(method, null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("FlameSeams", F))); }
        catch (Exception error) { throw new InvalidOperationException("cannot adapt " + method.DeclaringType.Name + "." + method.Name, error); }
        if (expected >= 0 && flameSeams != expected) throw new InvalidOperationException("native " + method.Name + " differs: " + flameSeams);
    }
    static IEnumerable<Harmony12.CodeInstruction> FlameSeams(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (Harmony12.CodeInstruction instruction in instructions)
        {
            var called = instruction.operand as MethodInfo;
            string stand = called == null ? null : called.Name == "LeaveCombat" ? "FlameLeave" : called.Name == "OnUnitDeath" ? "FlameDeath" : called.Name == "PlayDamageHit" ? "FlamePlayHit" : called.Name == "SetBuff" ? "BlazeSetBuff" : called.Name == "TriggerRule" ? "BlazeCheck" :
                called.Name == "InitializeLogicInternal" ? "RebuildComponents" : called.Name == "Dispose" && called.DeclaringType == typeof(Fact) ? "FlameDispose" :
                called.Name == "AddModifier" && called.GetParameters().Length == 3 && called.GetParameters()[1].ParameterType == typeof(GameLogicComponent) ? "FlameModify" : null;
            if (stand != null) { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierChassisProbe).GetMethod(stand, F); flameSeams++; }
            yield return instruction;
        }
    }
    public static bool FlameFault(Exception __0) { flameFaults.Add(__0.GetType().Name + ": " + __0.Message + "\n" + __0.StackTrace); return false; }

    static Harmony12.HarmonyInstance flamePatches;
    static void FlameStub(MethodBase method, string stub)
    {
        if (method == null) throw new MissingMethodException(stub);
        try { flamePatches.Patch(method, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod(stub, F)), null, null); }
        catch (Exception error) { throw new InvalidOperationException("cannot stub " + method.DeclaringType.Name + "." + method.Name, error); }
    }

    // ---- world ----
    static Natives flameNatives;
    static object flameGraph, flameContent;
    static Game flameGame;
    static Type flameService;
    static BlueprintCharacterClass flameClass;
    static BlueprintBuff flameMark, flameOffer, flameSpree;
    static BlueprintFeature flameGlorious;
    static BlueprintAbility flameContinue;

    static void FlameField(object target, string name, object value)
    {
        for (Type type = target as Type ?? target.GetType(); type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, F) ?? type.GetField("<" + name + ">k__BackingField", F);
            if (field != null) { field.SetValue(field.IsStatic ? null : target, value); return; }
        }
        throw new MissingFieldException((target as Type ?? target.GetType()).Name, name);
    }
    static T FlameBlank<T>() { return (T)FormatterServices.GetUninitializedObject(typeof(T)); }

    static void FlameOpen(Assembly product)
    {
        kmc = product; passed = 0; failures.Clear(); flameFaults.Clear(); flameDropped.Clear();
        Type unity = typeof(BlueprintFeature);
        while (unity.FullName != "UnityEngine.Object") unity = unity.BaseType;
        cachedPtr = unity.GetField("m_CachedPtr", F);
        flamePatches = Harmony12.HarmonyInstance.Create("probe.cavalier.flame");
        // Game's static construction reaches the engine: its constructor body is skipped, then a prepared instance is installed.
        FlameStub(typeof(Rulebook).Assembly.GetType("Kingmaker.Game", true).GetConstructor(F & ~BindingFlags.Static, null, Type.EmptyTypes, null), "FlameSkip");
        FlameWorld();

        FlameStub(typeof(GameDifficulty).GetProperty("StatsAdjustmentsType").GetGetMethod(), "FlameNoAdjustment");
        FlameStub(typeof(GameDifficulty).GetProperty("CritsOnParty").GetGetMethod(), "FlameNormalCrits");
        FlameStub(typeof(RuleRollD20).GetMethod("Roll", F), "BlazeRoll");
        FlameStub(typeof(GameDifficulty).GetProperty("TrueDeath").GetGetMethod(), "FlameYes");
        FlameStub(typeof(GameDifficulty).GetProperty("DamageToParty").GetGetMethod(), "FlameFull");
        FlameStub(typeof(UnitEntityData).GetMethod("IsEnemy", new[] { typeof(UnitEntityData) }), "FlameHostile");
        FlameStub(typeof(UnitEntityData).GetMethod("CanAttack", new[] { typeof(UnitEntityData) }), "FlameHostile");
        FlameStub(typeof(UnitEntityData).GetProperty("IsPlayerFaction").GetGetMethod(), "FlameParty");
        FlameStub(typeof(UnitDescriptor).GetProperty("IsPlayerFaction").GetGetMethod(), "FlameOwnParty");
        FlameStub(typeof(UnitDescriptor).GetMethod("ToString"), "FlameLabel");
        FlameStub(typeof(UnitEntityData).GetProperty("IsPlayersEnemy").GetGetMethod(), "FlameFoe");
        FlameStub(typeof(EntityDataBase).GetProperty("IsVisibleForPlayer", F).GetGetMethod(true), "FlameVisible");
        FlameStub(typeof(CombatController).GetMethod("IsInTurnBasedCombat", F), "FlameMode");
        FlameStub(typeof(BlueprintItemWeapon).GetMethod("get_IsMelee", F), "FlameMelee");
        FlameStub(typeof(UnitEntityData).GetProperty("Corpulence").GetGetMethod(), "FlameBody");
        FlameStub(K("KingmakerMountedCombat.Integration.MountedPatchController").GetMethod("MountOf", F), "FlameRidden");
        FlameStub(typeof(Kingmaker.UnitLogic.Parts.UnitPartConcealment).GetMethod("Calculate", F), "FlameConceal");
        Type uber = Assembly.Load("Assembly-CSharp-firstpass").GetType("UberDebug", true);
        foreach (MethodInfo log in uber.GetMethods(F | BindingFlags.DeclaredOnly).Where(m => !m.IsGenericMethodDefinition))
        {
            if (log.Name == "LogException") FlameStub(log, "FlameFault");
            else if (log.ReturnType == typeof(void) && log.Name.StartsWith("Log", StringComparison.Ordinal)) FlameStub(log, "FlameSkip");
        }
        FlameSeam(typeof(Kingmaker.Controllers.Units.UnitLifeController).GetMethod("SetLifeState", F), 2);
        FlameSeam(typeof(RuleDealDamage).GetMethod("OnTrigger", F), 1);
        foreach (Type stat in typeof(ModifiableValue).Assembly.GetTypes().Where(t => typeof(ModifiableValue).IsAssignableFrom(t) && t.Namespace == "Kingmaker.EntitySystem.Stats"))
        {
            MethodInfo update = stat.GetMethod("UpdateInternalModifiers", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (update != null && !update.IsAbstract && stat != typeof(ModifiableValue)) FlameSeam(update, -1);
        }
        foreach (string source in new[] { "CavalierChallengeBonus", "CavalierGloriousSpree" })
            FlameSeam(K("KingmakerMountedCombat.Integration." + source).GetMethods().Single(m => m.Name == "OnEventAboutToTrigger" && m.GetParameters()[0].ParameterType != typeof(RuleCalculateAC)), 1);
        FlameSeam(typeof(Fact).GetConstructor(F & ~BindingFlags.Static, null, new[] { typeof(BlueprintFact), typeof(Fact) }, null), 1);
        FlameSeam(typeof(FactCollection).GetMethod("RemoveFact", new[] { typeof(Fact) }), 1);
        flameNatives = NativeLibrary();
        flameGraph = Register(flameNatives.ById, flameNatives.All);
        foreach (var pair in names.Where(p => p.Key is BlueprintComponent).ToArray()) componentNames[pair.Key] = pair.Value;
        flameClass = (BlueprintCharacterClass)Get(flameGraph, "Class");
        flameMark = (BlueprintBuff)Get(flameGraph, "ChallengeMark");
        flameContent = ((IDictionary)Get(flameGraph, "OrderContents"))[Enum.Parse(K("KingmakerMountedCombat.Domain.CavalierOrder"), "Flame")];
        flameGlorious = (BlueprintFeature)Get(flameContent, "Challenge");
        flameContinue = (BlueprintAbility)flameGlorious.ComponentsArray.OfType<AddFacts>().Single().Facts.Single();
        object logic = flameContinue.ComponentsArray[0];
        flameOffer = (BlueprintBuff)Get(logic, "Offer"); flameSpree = (BlueprintBuff)Get(logic, "Spree");
        flameBow = New<BlueprintItemWeapon>("Longbow");

        flameService = K("KingmakerMountedCombat.Integration.CavalierChallengeService");
        object readGraph = typeof(CavalierChassisProbe).GetMethod("GraphReader", F).MakeGenericMethod(flameGraph.GetType()).Invoke(null, new[] { flameGraph });
        // The production deferral of a mark's removal is the next native buff tick; here it is immediate.
        Invoke(flameService, "Start", new Action<string>(text => { if (text.StartsWith("A loaded Challenge has ended;", StringComparison.Ordinal)) flameDropped.Add(text); else flameFaults.Add("REPORTED " + text); }), readGraph, new Func<object>(() => flameGame.Player),
            new Func<IEnumerable<UnitEntityData>>(() => flameGame.State.Units.All), new Action<Buff>(buff => buff.Remove()));
    }
    static void FlameWorld()
    {
        flameGame = FlameBlank<Game>();
        FlameField(flameGame, "Rulebook", new Rulebook());
        var state = FlameBlank<PersistentState>();
        FlameField(state, "Units", new EntityPool<UnitEntityData>(true));
        var player = FlameBlank<Player>();
        FlameField(player, "Difficulty", FlameBlank<GameDifficulty>());
        FlameField(state, "PlayerState", player);
        FlameField(flameGame, "State", state);
        FlameField(flameGame, "TimeController", FlameBlank<Kingmaker.Controllers.TimeController>());
        FlameField(flameGame, "TurnBasedCombatController", FlameBlank<CombatController>());
        FlameField(typeof(Game), "s_Instance", flameGame);
        player.GameTime = TimeSpan.FromSeconds(1000);
    }
    static void FlameClose()
    {
        if (flameMark != null) Invoke(flameService, "Stop", flameMark);
        flamePatches.UnpatchAll("probe.cavalier.flame");
    }

    static UnitEntityData FlameUnit(string id, bool foe, int level, int hitPoints, float feetAway)
    {
        UnitDescriptor unit = Unit(flameNatives.Human, false, level > 0 ? flameClass : null, level);
        FlameField(unit.Progression, "CharacterLevel", Math.Max(level, 1));
        UnitEntityData entity = Entity(unit, id);
        FlameField(unit, "State", new UnitState(unit));
        FlameField(unit, "m_Parts", new UnitPartsManager(unit));
        FlameField(unit, "Stats", new CharacterStats(unit));
        FlameField(unit, "Buffs", new BuffCollection(unit));
        FlameField(unit, "Abilities", new AbilityCollection(unit));
        FlameField(unit, "Resources", new UnitAbilityResourceCollection(unit));
        FlameField(unit, "ActivatableAbilities", new Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbilityCollection(unit));
        foreach (var stat in new[] { StatType.Strength, StatType.Dexterity, StatType.Constitution, StatType.Intelligence, StatType.Wisdom, StatType.Charisma }) unit.Stats.GetStat(stat).BaseValue = 10;
        unit.Stats.HitPoints.BaseValue = hitPoints;
        unit.Stats.Speed.BaseValue = 30;
        unit.State.LifeState = UnitLifeState.Conscious;
        FlameField(entity, "CombatState", new UnitCombatState(entity)); FlameField(entity, "PreventDirectControl", new CountableFlag());
        FlameField(entity.CombatState, "m_InCombat", true); entity.CombatState.Prepared = true;
        FlameField(entity, "Commands", new UnitCommands(entity));
        FlameField(entity, "m_IsInGame", true);
        FlameMove(entity, feetAway);
        if (foe) flameFoes.Add(entity);
        // Its own native group, whose memory knows every unit already here; they know it too.
        var group = new Kingmaker.UnitLogic.Groups.UnitGroup(id); FlameField(entity, "m_Group", group);
        foreach (UnitEntityData other in flameGame.State.Units.All) { group.Memory.Add(other); other.Memory.Add(entity); }
        flameGame.State.Units.All.Add(entity);
        return entity;
    }
    static void FlameMove(UnitEntityData unit, float feet) { FlameField(unit, "m_Position", new UnityEngine.Vector3(feet * 0.3048f, 0, 0)); }
    // A live feature as the native collection holds it: its components cloned from the blueprint, owned, turned on and subscribed.
    static Feature FlameFeature(UnitEntityData unit, BlueprintFeature blueprint)
    {
        Feature feature = Ranked(SourceFact<Feature>(blueprint, unit.Descriptor));
        FlameField(feature, "m_Context", new MechanicsContext(unit, unit.Descriptor, blueprint));
        SourceState(feature, false, false, false);
        RebuildComponents(feature, false);
        foreach (AddFacts grant in feature.Components.OfType<AddFacts>()) FlameField(grant, "m_AppliedFacts", new List<Fact>());
        unit.Descriptor.Progression.Features.RawFacts.Add(feature);
        feature.TurnOn();
        SourceState(feature, true, false, true);
        return feature;
    }
    static void FlameLose(UnitEntityData unit, BlueprintFeature blueprint)
    {
        Fact fact = unit.Descriptor.Progression.Features.RawFacts.Single(f => ReferenceEquals(f.Blueprint, blueprint));
        unit.Descriptor.Progression.Features.RawFacts.Remove(fact);
        fact.Deactivate();
    }
    static void FlameReset()
    {
        foreach (UnitEntityData unit in flameGame.State.Units.All.ToArray())
        {
            foreach (Fact fact in unit.Descriptor.Progression.Features.RawFacts.Where(f => f.IsTurnedOn).ToArray()) fact.TurnOff(false);
            foreach (Buff buff in unit.Descriptor.Buffs.Enumerable.ToArray()) buff.Remove();
        }
        flameGame.State.Units.All.Clear(); flameFoes.Clear(); flameHidden.Clear(); flameBodies.Clear(); flameRider = flameMount = null;
        flameTurnBased = flameConcealed = false; FlameField(flameGame.TurnBasedCombatController, "m_CurrentTurn", null);
        InvokeOn(Get(flameService, "Ledger"), "Reset");
    }
    static void FlameClock(double seconds) { flameGame.Player.GameTime += TimeSpan.FromSeconds(seconds); }
    static void FlameTime(double seconds)
    {
        FlameClock(seconds);
        foreach (UnitEntityData unit in flameGame.State.Units.All.ToArray()) unit.Descriptor.Buffs.Tick();
    }
    static TurnController FlameTurn(UnitEntityData unit)
    {
        var turn = FlameBlank<TurnController>();
        FlameField(turn, "Unit", unit); FlameField(turn, "Status", TurnController.TurnStatus.Acting);
        FlameField(flameGame.TurnBasedCombatController, "m_CurrentTurn", turn);
        FlameField(flameGame.TurnBasedCombatController, "TurnStartTime", flameGame.Player.GameTime);
        FlameTime(0);
        EventBus.RaiseEvent<ITurnBasedModeHandler>(h => h.HandleTurnStarted(unit));
        return turn;
    }
    static void FlameFinish(TurnController turn, TurnController.TurnStatus status) { FlameField(turn, "Status", status); }
    static void FlameModeSwitch(bool turnBased)
    {
        flameTurnBased = turnBased;
        if (!turnBased) FlameField(flameGame.TurnBasedCombatController, "m_CurrentTurn", null);
        EventBus.RaiseEvent<ITurnBasedModeEnabledHandler>(h => h.HandleTurnBasedModeStateChanged(turnBased));
    }

    static ItemEntityWeapon FlameWeapon(bool melee)
    {
        var weapon = FlameBlank<ItemEntityWeapon>();
        FlameField(weapon, "m_Blueprint", melee ? flameNatives.Longsword : flameBow);
        return weapon;
    }
    // A genuine damage rule with a fixed value through the genuine rulebook, as a weapon strike's resolution makes it.
    static RuleDealDamage FlameHit(UnitEntityData attacker, UnitEntityData target, int damage, bool attackRoll = true, Action<RuleDealDamage> shape = null)
    {
        var fixedDamage = new DirectDamage(new DiceFormula(damage, DiceType.One), 0); fixedDamage.Maximized = true;
        var rule = new RuleDealDamage(attacker, target, new DamageBundle(fixedDamage));
        if (attackRoll)
        {
            var roll = FlameBlank<RuleAttackRoll>();
            FlameField(roll, "Initiator", attacker); FlameField(roll, "Target", target); roll.SetFake(AttackResult.Hit);
            rule.AttackRoll = roll;
        }
        if (shape != null) shape(rule);
        return Rulebook.Trigger(rule);
    }
    static void FlameLife(UnitEntityData unit)
    {
        typeof(Kingmaker.Controllers.Units.UnitLifeController).GetMethod("TickOnUnit", F).Invoke(FlameBlank<Kingmaker.Controllers.Units.UnitLifeController>(), new object[] { unit });
    }
    // The native announcements once more, as a repeated or replayed event would make them.
    static void FlameAnnounce(RuleDealDamage rule) { EventBus.RaiseEvent<IDamageHandler>(h => h.HandleDamageDealt(rule)); }
    static void FlameAnnounceLife(UnitEntityData unit) { EventBus.RaiseEvent<IUnitLifeStateChanged>(h => h.HandleUnitLifeStateChanged(unit, UnitLifeState.Conscious)); }
    // Runs inner inside the preparation of the next damage rule on the unit, as an effect that answers the blow does.
    sealed class FlameAnswer : ITargetRulebookHandler<RulePrepareDamage>, ITargetRulebookSubscriber
    {
        public UnitEntityData Unit; public Action Act;
        public UnitEntityData GetSubscribingUnit() { return Unit; }
        public void OnEventAboutToTrigger(RulePrepareDamage evt) { Action act = Act; Act = null; if (act != null) act(); }
        public void OnEventDidTrigger(RulePrepareDamage evt) { }
    }
    static void FlameNested(UnitEntityData target, Action inner, Action outer)
    {
        using (EventBus.Subscribe(new FlameAnswer { Unit = target, Act = inner })) outer();
    }
    static TurnController FlameRebuilt(UnitEntityData unit)
    {
        var turn = FlameBlank<TurnController>(); FlameField(turn, "Unit", unit); FlameField(turn, "Status", TurnController.TurnStatus.Acting);
        FlameField(flameGame.TurnBasedCombatController, "m_CurrentTurn", turn);
        return turn;
    }
    static void FlameKill(UnitEntityData attacker, UnitEntityData target, int damage = 30) { FlameHit(attacker, target, damage); FlameLife(target); }
    // One weapon attack in the native order: the attack's handlers, then those of its own weapon statistics, whose calculation reads the
    // damage stat and then drops their temporary terms; within runs where native resolves damage and on-hit triggers, before the
    // attack's own terms are dropped.
    static int FlameStrikeBonus(UnitEntityData attacker, UnitEntityData target, bool melee = true, Action within = null)
    {
        var attack = FlameBlank<RuleAttackWithWeapon>(); var stats = FlameBlank<RuleCalculateWeaponStats>();
        FlameField(attack, "Initiator", attacker); FlameField(attack, "Target", target); FlameField(attack, "Weapon", FlameWeapon(melee));
        FlameField(stats, "Initiator", attacker); FlameField(stats, "Weapon", attack.Weapon); FlameField(stats, "AttackWithWeapon", attack); FlameField(attack, "WeaponStats", stats);
        RulebookEventBus.OnEventAboutToTrigger(attack);
        RulebookEventBus.OnEventAboutToTrigger(stats);
        int value = attacker.Stats.AdditionalDamage.ModifiedValue;
        RulebookEventBus.OnEventDidTrigger(stats); stats.OnDidTrigger();
        if (within != null) within();
        attack.OnDidTrigger();
        return value;
    }
    static int FlameArmor(UnitEntityData defender, UnitEntityData attacker)
    {
        return Rulebook.Trigger(new RuleCalculateAC(attacker, defender, AttackType.Melee)).BonusSources.Sum(source => source.Bonus);
    }
    // A cavalier with the ordinary Challenge feature's own bonus component and the order's level 1 feature.
    static UnitEntityData FlameCavalier(string id)
    {
        UnitEntityData rider = FlameUnit(id, false, 5, 100, 0);
        FlameFeature(rider, (BlueprintFeature)Get(flameGraph, "Challenge"));
        FlameFeature(rider, flameGlorious);
        return rider;
    }
    static void FlameOpener(UnitEntityData rider, UnitEntityData foe)
    {
        var context = new MechanicsContext(rider, rider.Descriptor, (BlueprintAbility)Get(flameGraph, "ChallengeAbility"));
        if (!(bool)Invoke(flameService, "Begin", rider, foe, flameMark, context)) throw new InvalidOperationException("a paid challenge did not start");
    }
    static AbilityData FlameCast(UnitEntityData rider, BlueprintAbility ability) { return new AbilityData(ability, rider.Descriptor); }
    // The game's own charging of a used ability, for a command of this one.
    static void FlamePays(UnitEntityData rider, BlueprintAbility ability)
    {
        var command = FlameBlank<UnitUseAbility>(); FlameField(command, "Executor", rider); FlameField(command, "Type", ability.ActionType); FlameField(command, "Spell", FlameCast(rider, ability));
        rider.UpdateCooldowns(command);
    }
    static bool FlameOffered(UnitEntityData rider)
    {
        AbilityData cast = FlameCast(rider, flameContinue);
        bool available = flameContinue.ComponentsArray.OfType<IAbilityAvailabilityProvider>().All(p => p.IsAvailableFor(cast));
        if (available != flameContinue.ComponentsArray.OfType<IAbilityVisibilityProvider>().All(p => p.IsAbilityVisible(cast))) throw new InvalidOperationException("visible and available differ");
        return available;
    }
    static bool FlameMayTake(UnitEntityData rider, UnitEntityData foe)
    {
        return flameContinue.ComponentsArray.OfType<IAbilityTargetChecker>().Single().CanTarget(rider, new TargetWrapper(foe));
    }
    static bool FlameDeliver(UnitEntityData rider, BlueprintAbility ability, UnitEntityData target)
    {
        AbilityExecutionContext context = FlameContext(rider, ability);
        bool delivered = false;
        for (var step = ability.ComponentsArray.OfType<AbilityCustomLogic>().Single().Deliver(context, new TargetWrapper(target)); step.MoveNext();) delivered |= step.Current != null;
        return delivered;
    }
    // The targets around the main one, as the engine's selector hands them on; its own search needs the area's units.
    public sealed class FlameAround : AbilitySelectTarget
    {
        public UnitEntityData[] Units;
        public override Feet GetSpreadSpeed() { return 0.Feet(); }
        public override IEnumerable<TargetWrapper> Select(AbilityExecutionContext context, TargetWrapper anchor) { return Units.Select(u => new TargetWrapper(u)); }
    }
    static Kingmaker.ElementsSystem.ActionList FlameOnePoint(int points = 1)
    {
        var deal = New<Kingmaker.UnitLogic.Mechanics.Actions.ContextActionDealDamage>("$Splash");
        deal.DamageType = new DamageTypeDescription { Type = DamageType.Energy, Energy = Kingmaker.Enums.Damage.DamageEnergyType.Acid };
        deal.Value = new ContextDiceValue { DiceType = DiceType.Zero, DiceCountValue = new ContextValue(), BonusValue = new ContextValue { Value = points } };
        return new Kingmaker.ElementsSystem.ActionList { Actions = new Kingmaker.ElementsSystem.GameAction[] { deal } };
    }
    // The engine's own step after a projectile arrives, with the acid flask's shape: an effect and a miss effect, both on every selected target.
    static void FlameFlask(UnitEntityData thrower, UnitEntityData main, bool hit, params UnitEntityData[] around)
    {
        var ability = New<BlueprintAbility>("Flask");
        var effect = New<Kingmaker.UnitLogic.Abilities.Components.AbilityEffectRunAction>("$Effect"); effect.Actions = FlameOnePoint();
        var miss = New<Kingmaker.UnitLogic.Abilities.Components.AbilityEffectMiss>("$Miss"); miss.UseTargetSelector = true; miss.MissAction = FlameOnePoint();
        var select = New<FlameAround>("$Around"); select.Units = around;
        ability.ComponentsArray = new BlueprintComponent[] { effect, select, miss };
        var roll = FlameBlank<RuleAttackRoll>(); FlameField(roll, "Initiator", thrower); FlameField(roll, "Target", main); var flask = FlameBlank<RuleCalculateWeaponStats>(); FlameField(flask, "Weapon", FlameWeapon(false)); FlameField(roll, "WeaponStats", flask); roll.SetFake(hit ? AttackResult.Hit : AttackResult.Miss);
        FlameApply(FlameContext(thrower, ability), new AbilityDeliveryTarget(new TargetWrapper(main)) { AttackRoll = roll }, effect, select);
    }
    static void FlameApply(AbilityExecutionContext context, AbilityDeliveryTarget delivered, AbilityApplyEffect effect, AbilitySelectTarget select)
    {
        Type process = typeof(Kingmaker.Controllers.AbilityExecutionProcess);
        process.GetMethods(F).Single(m => m.Name == "ApplyEffect" && m.GetParameters()[1].ParameterType == typeof(AbilityDeliveryTarget))
            .Invoke(null, new object[] { context, delivered, effect, select });
    }
    static AbilityExecutionContext FlameContext(UnitEntityData rider, BlueprintAbility ability)
    {
        var context = FlameBlank<AbilityExecutionContext>();
        var like = new MechanicsContext(rider, rider.Descriptor, ability);
        foreach (FieldInfo field in typeof(MechanicsContext).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) field.SetValue(context, field.GetValue(like));
        FlameField(context, "Ability", FlameCast(rider, ability)); FlameField(context, "FxSpawners", new List<AbilitySpawnFx>());
        return context;
    }
    static Buff FlameBuff(UnitEntityData unit, BlueprintBuff blueprint) { return unit.Descriptor.Buffs.GetBuff(blueprint); }
    static object FlamePart(UnitEntityData unit, BlueprintBuff blueprint)
    {
        Buff buff = FlameBuff(unit, blueprint);
        return buff == null ? null : buff.Components.Single();
    }
    static string FlameTargets(UnitEntityData rider)
    {
        object offer = FlamePart(rider, flameOffer);
        return offer == null ? "" : string.Join(",", ((string)Get(offer, "Targets")).Split('|').OrderBy(id => id, StringComparer.Ordinal).ToArray());
    }
    static int FlameCount(UnitEntityData rider) { return (int)Get(FlamePart(rider, flameOffer), "Count"); }

    sealed class FlameScene { public UnitEntityData Rider, Foe, Near, Other; }
    // A level 5 cavalier with a live paid mark on a foe with 10 hit points, and two more foes 10 feet away.
    static FlameScene FlameStart(bool turnBased = false)
    {
        FlameReset();
        var s = new FlameScene { Rider = FlameCavalier("rider"), Foe = FlameUnit("foe", true, 0, 10, 5), Near = FlameUnit("near", true, 0, 10, 10), Other = FlameUnit("other", true, 0, 10, 10) };
        if (turnBased) { FlameModeSwitch(true); FlameTurn(s.Rider); }
        FlameOpener(s.Rider, s.Foe);
        return s;
    }
    // The same after the given number of continuations; Foe is the current mark.
    static FlameScene FlameChain(int length, bool turnBased = false)
    {
        FlameScene s = FlameStart(turnBased);
        for (int i = 0; i < length; i++)
        {
            UnitEntityData next = FlameUnit("chain" + i, true, 0, 10, 5);
            FlameKill(s.Rider, s.Foe);
            if (!FlameDeliver(s.Rider, flameContinue, next)) throw new InvalidOperationException("the chain did not continue");
            s.Foe = next;
        }
        return s;
    }

    public static int RunGlorious(Assembly product)
    {
        FlameOpen(product);
        try
        {
            GloriousShape();
            GloriousDrop();
            GloriousWindow();
            GloriousCount();
            GloriousCleanup();
            GloriousPersistence();
        }
        catch (Exception e) { Console.WriteLine(e); foreach (string fault in flameFaults) Console.WriteLine("    FAULT " + fault); throw; }
        finally { FlameClose(); }
        foreach (string fault in flameFaults) Console.WriteLine("    FAULT " + fault);
        Check(flameFaults.Count == 0, "no native rule, event or component faulted in the whole run");
        Console.WriteLine("  Glorious Challenge probe: PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }

    static void FlamePresented(params BlueprintUnitFact[] facts)
    {
        var text = (IReadOnlyDictionary<string, string>)Get(K("KingmakerMountedCombat.Integration.CavalierFlameBlueprints"), "EnglishText");
        FieldInfo key = typeof(Kingmaker.Localization.LocalizedString).GetField("m_Key", F);
        Func<BlueprintUnitFact, string, object> read = (fact, field) => typeof(BlueprintUnitFact).GetField(field, F).GetValue(fact);
        foreach (BlueprintUnitFact fact in facts)
        {
            string name = (string)key.GetValue(read(fact, "m_DisplayName"));
            Check(text.ContainsKey(name) && text.ContainsKey((string)key.GetValue(read(fact, "m_Description"))) && !ReferenceEquals(read(fact, "m_Icon"), null), name + ": named, described and shown with an icon");
        }
    }

    static void GloriousShape()
    {
        Type ids = K("KingmakerMountedCombat.Domain.CavalierBlueprintIds");
        Func<string, string> id = key => (string)Invoke(ids, "Guid", key);
        var progression = (BlueprintProgression)((IDictionary)Get(flameGraph, "Orders"))[Enum.Parse(K("KingmakerMountedCombat.Domain.CavalierOrder"), "Flame")];
        Check(progression.LevelEntries[0].Level == 1 && progression.LevelEntries[0].Features.Count == 2 && ReferenceEquals(progression.LevelEntries[0].Features[1], flameGlorious), "C07A-2 the Flame progression grants Glorious Challenge at level 1, after the mount choice");
        Check(flameGlorious.AssetGuid == id("Order.Flame.Challenge") && flameContinue.AssetGuid == id("Order.Flame.ContinueAbility") && flameOffer.AssetGuid == id("Order.Flame.OfferBuff") && flameSpree.AssetGuid == id("Order.Flame.GloriousBuff"), "every blueprint carries its own stable identity");
        Check(flameContinue.ActionType == UnitCommand.CommandType.Swift && flameContinue.ComponentsArray.Length == 2 && flameContinue.ComponentsArray[1].GetType().Name == "AbilitySpawnFx" && !flameContinue.ComponentsArray.OfType<Kingmaker.UnitLogic.Abilities.Components.AbilityResourceLogic>().Any() &&
            flameContinue.CanTargetEnemies && !flameContinue.CanTargetFriends && !flameContinue.CanTargetSelf, "C07A-2 the continuation is a native swift ability against one enemy, with no daily resource");
        FlamePresented(flameGlorious, flameContinue, flameOffer, flameSpree);
    }

    static void GloriousDrop()
    {
        // C07A-1: what is captured, and when.
        FlameScene s = FlameStart();
        UnitEntityData hidden = FlameUnit("hidden", true, 0, 10, 10); flameHidden.Add(hidden);
        FlameUnit("ally", false, 0, 10, 10);
        UnitEntityData edge = FlameUnit("edge", true, 0, 10, 15);
        FlameUnit("beyond", true, 0, 10, 15.1f);
        FlameField(FlameUnit("idle", true, 0, 10, 10).CombatState, "m_InCombat", false);
        RuleDealDamage blow = FlameHit(s.Rider, s.Foe, 10);
        Check(FlameOffered(s.Rider) && s.Foe.HPLeft == 0 && s.Foe.Descriptor.State.IsConscious && FlameBuff(s.Foe, flameMark) == null && FlameArmor(s.Rider, s.Near) == 0,
            "C07A-1 the blow itself ends the mark with its adjustments and gives the offer, before the engine's next life tick");
        FlameAnnounce(blow); FlameLife(s.Foe); FlameAnnounceLife(s.Foe); FlameAnnounceLife(s.Foe);
        Check(FlameTargets(s.Rider) == "edge,near,other", "C07A-1 exactly the visible hostile foes of this fight within 15 feet inclusive, the fallen one excluded: " + FlameTargets(s.Rider));
        Check(FlameOffered(s.Rider) && FlameCount(s.Rider) == 0 && s.Rider.Descriptor.Buffs.Enumerable.Count() == 1, "C07A-1 one offer with prior count 0 after a paid opener, however often the damage and the life change are announced");
        Check(FlameStrikeBonus(s.Rider, s.Near) == 0 && FlameArmor(s.Rider, s.Near) == 0 && FlameBuff(s.Foe, flameMark) == null, "C07A-3 pending changes no damage or Armor Class, and the old mark is gone");
        UnitEntityData late = FlameUnit("late", true, 0, 10, 5); flameHidden.Remove(hidden);
        Check(FlameMayTake(s.Rider, s.Near) && !FlameMayTake(s.Rider, late) && !FlameMayTake(s.Rider, hidden), "C07A-1 a foe outside the captured set (a newcomer, or one unseen at the drop) is never eligible");
        FlameMove(s.Near, 16); flameHidden.Add(s.Other);
        Check(!FlameMayTake(s.Rider, s.Near) && !FlameMayTake(s.Rider, s.Other) && FlameMayTake(s.Rider, edge), "C07A-1 a captured foe must still be within 15 feet and visible at the cast");
        FlameKill(s.Rider, edge);
        Check(!FlameMayTake(s.Rider, edge), "C07A-1 a captured foe that has fallen is not eligible");
        FlameMove(s.Near, 10); FlameDeliver(s.Rider, flameContinue, s.Near); FlameAnnounce(blow); FlameAnnounceLife(s.Foe);
        Check(!FlameOffered(s.Rider) && FlameStrikeBonus(s.Rider, s.Near) == 7 && FlameBuff(s.Near, flameMark) != null, "C07A-3 the old blow announced again after the continuation gives nothing and leaves the new mark and count");

        // Who and what qualifies.
        s = FlameStart(); s.Foe.Descriptor.State.AllowDyingCondition.Retain();
        FlameKill(s.Rider, s.Foe, 12);
        Check(s.Foe.Descriptor.State.IsUnconscious && FlameOffered(s.Rider), "C07A-1 a foe brought down unconscious, not dead, gives the offer");
        s = FlameStart(); FlameKill(s.Rider, s.Foe, 4); FlameKill(s.Rider, s.Foe, 6);
        Check(FlameOffered(s.Rider), "C07A-1 the blow that takes it from positive hit points to 0 counts; earlier wounds do not matter");
        s = FlameStart(); UnitEntityData mount = FlameUnit("mount", false, 0, 30, 0); FlameKill(mount, s.Foe);
        Check(!FlameOffered(s.Rider) && !s.Rider.Descriptor.Buffs.Enumerable.Any(), "C07A-3 a kill by the mount or an ally offers nothing");
        s = FlameStart(); UnitEntityData second = FlameCavalier("second"); FlameOpener(second, s.Near); FlameKill(second, s.Foe);
        Check(!FlameOffered(s.Rider) && !FlameOffered(second), "C07A-3 a kill by another cavalier whose own mark is elsewhere offers nothing to either");
        s = FlameStart(); UnitEntityData assist = FlameUnit("assist", false, 0, 30, 0); FlameHit(s.Rider, s.Foe, 5); FlameHit(assist, s.Foe, 9); FlameHit(s.Rider, s.Foe, 9); FlameLife(s.Foe);
        Check(!FlameOffered(s.Rider), "C07A-3 striking a foe an ally already brought to 0 offers nothing");
        s = FlameStart(); assist = FlameUnit("assist", false, 0, 30, 0); FlameHit(s.Rider, s.Foe, 12); FlameHit(assist, s.Foe, 3); FlameLife(s.Foe);
        Check(FlameOffered(s.Rider), "C07A-1 his blow decides: an ally's damage after it, before the foe falls, changes nothing");
        // Damage nested in a damage rule on the same mark, in both orders.
        s = FlameStart(); assist = FlameUnit("assist", false, 0, 30, 0); FlameNested(s.Foe, () => FlameHit(assist, s.Foe, 12), () => FlameHit(s.Rider, s.Foe, 12)); FlameLife(s.Foe);
        Check(!FlameOffered(s.Rider) && s.Foe.HPLeft == -14, "C07A-3 an ally's damage nested in his blow brought the foe to 0 first: no offer");
        s = FlameStart(); assist = FlameUnit("assist", false, 0, 30, 0); FlameNested(s.Foe, () => FlameHit(assist, s.Foe, 4), () => FlameHit(s.Rider, s.Foe, 6)); FlameLife(s.Foe);
        Check(FlameOffered(s.Rider) && s.Foe.HPLeft == 0, "C07A-1 nested damage that leaves the foe standing does not take the drop from him");
        s = FlameStart(); assist = FlameUnit("assist", false, 0, 30, 0); FlameNested(s.Foe, () => FlameHit(s.Rider, s.Foe, 12), () => FlameHit(assist, s.Foe, 12)); FlameLife(s.Foe);
        Check(FlameOffered(s.Rider), "C07A-1 his own blow nested in an ally's counts when it is the one that crosses 0");
        s = FlameStart(); FlameHit(s.Rider, s.Foe, 12); UnitEntityData newcomer = FlameUnit("newcomer", true, 0, 10, 5); FlameHit(s.Rider, s.Foe, 0); FlameHit(s.Rider, s.Foe, 5); FlameLife(s.Foe);
        Check(FlameTargets(s.Rider) == "near,other" && !FlameMayTake(s.Rider, newcomer), "C07A-1 later packets on the fallen foe never capture again: " + FlameTargets(s.Rider));
        // Ferocity: the foe fights on below 0 hit points.
        s = FlameStart(); s.Foe.Descriptor.State.Features.Ferocity.Retain(); FlameHit(s.Rider, s.Foe, 12);
        Check(FlameOffered(s.Rider) && FlameTargets(s.Rider) == "near,other" && FlameBuff(s.Foe, flameMark) == null, "C07A-1 a ferocious foe brought to -2 fights on, but the mark is closed and the offer given by that blow; the foe itself is no alternative");
        newcomer = FlameUnit("newcomer", true, 0, 10, 5); FlameTime(6); FlameHit(s.Rider, s.Foe, 30); FlameLife(s.Foe);
        Check(!FlameOffered(s.Rider), "C07A-3 finishing it later is no second drop");
        s = FlameStart(); s.Near.Descriptor.State.Features.Ferocity.Retain(); FlameHit(FlameUnit("assist", false, 0, 30, 0), s.Near, 12); FlameHit(FlameUnit("archer", false, 0, 30, 0), s.Other, 12); FlameHit(s.Rider, s.Foe, 12);
        Check(FlameTargets(s.Rider) == "near", "C07A-1 a ferocious foe still fighting at -2 is an alternative; one that will fall at the next life tick is not: " + FlameTargets(s.Rider));
        // Native targetability, at the drop and at the cast.
        s = FlameStart(); s.Near.Descriptor.State.IsUntargetable.Retain(); FlameMove(s.Other, 90); FlameKill(s.Rider, s.Foe); bool given = FlameOffered(s.Rider); s.Near.Descriptor.State.IsUntargetable.Release();
        Check(!given && !FlameMayTake(s.Rider, s.Near), "C07A-1 an appearing summon that cannot be targeted yet is no alternative, also after it becomes targetable");
        s = FlameStart(); FlameKill(s.Rider, s.Foe); s.Near.Descriptor.State.IsUntargetable.Retain();
        Check(!FlameMayTake(s.Rider, s.Near) && FlameMayTake(s.Rider, s.Other), "C07A-1 a captured foe that cannot be targeted now cannot be taken now");
        // The space a mounted cavalier occupies: 15 feet is 4.572 m between bodies.
        foreach (bool riding in new[] { true, false })
        {
            s = FlameStart(); UnitEntityData steed = FlameUnit("steed", false, 0, 30, 0); flameBodies[s.Rider] = 0.5f; flameBodies[steed] = 0.9f; flameBodies[s.Near] = 0.5f; flameBodies[s.Other] = 0.5f;
            FlameMove(s.Near, 5.8f / 0.3048f); FlameMove(s.Other, 6f / 0.3048f); if (riding) { flameRider = s.Rider; flameMount = steed; }
            FlameKill(s.Rider, s.Foe);
            Check(FlameTargets(s.Rider) == (riding ? "near" : ""), "C07A-1 bodies of 0.5 and 0.9 m, foes 5.8 and 6 m away: " + (riding ? "the mount's body brings the nearer one into range" : "on foot neither is"));
        }
        s = FlameStart(); FlameHit(s.Rider, s.Foe, 12); FlameHit(s.Rider, s.Foe, 3, false); FlameLife(s.Foe);
        Check(FlameOffered(s.Rider), "C07A-1 the cavalier's own extra damage after the same blow does not lose the offer");
        s = FlameStart(); FlameMove(s.Near, 90); FlameHit(s.Rider, s.Foe, 12); s.Foe.Descriptor.Damage = 0; FlameMove(s.Near, 10); FlameHit(s.Rider, s.Foe, 30); FlameLife(s.Foe);
        Check(FlameTargets(s.Rider) == "other" && FlameCount(s.Rider) == 0, "C07A-1 healed and brought down again, the foe gives nothing more: the first drop's alternatives stand");
        s = FlameStart(); FlameKill(s.Rider, s.Near);
        Check(!FlameOffered(s.Rider) && FlameBuff(s.Foe, flameMark) != null, "C07A-3 killing a foe that is not his mark offers nothing and leaves the mark");
        s = FlameStart(); FlameKill(s.Rider, s.Foe); // control of the three shapes below
        Check(FlameOffered(s.Rider), "C07A-3 control: his own attack");
        s = FlameStart(); FlameHit(s.Rider, s.Foe, 30, false); FlameLife(s.Foe);
        Check(s.Foe.Descriptor.State.IsDead && !FlameOffered(s.Rider), "C07A-3 damage without his attack roll (a lingering area or effect) is not his personal blow");
        // A thrown flask as the engine resolves one: one attack roll against the main target, and its damage on every creature around it.
        foreach (string shape in new[] { "a direct hit", "the splash of a hit on the foe beside it", "the splash of a miss on the foe beside it", "the splash of a miss on itself", "an ally's splash" })
        {
            s = FlameStart(); UnitEntityData main = shape.EndsWith("beside it") || shape.StartsWith("an ally") ? s.Near : s.Foe, thrower = shape.StartsWith("an ally") ? FlameUnit("assist", false, 0, 30, 0) : s.Rider;
            s.Foe.Descriptor.Damage = 9; FlameFlask(thrower, main, !shape.Contains("miss"), s.Foe, s.Near); FlameLife(s.Foe);
            Check(s.Foe.HPLeft == 0 && s.Near.HPLeft == 9 && FlameOffered(s.Rider) == (thrower == (object)s.Rider), "C07A-3 the mark brought down by " + shape + (thrower == (object)s.Rider ? " is his personal blow" : " is not his"));
        }
        s = FlameStart(); FlameHit(s.Rider, s.Foe, 30, true, rule => rule.Reason = new MechanicsContext(s.Rider, s.Rider.Descriptor, flameSpree)); FlameLife(s.Foe);
        Check(s.Foe.Descriptor.State.IsDead && !FlameOffered(s.Rider), "C07A-3 damage over time is not his personal blow");
        s = FlameStart(); FlameHit(s.Rider, s.Foe, 30, true, rule => rule.IsFake = true); s.Foe.Descriptor.State.MarkedForDeath = true; FlameLife(s.Foe);
        Check(s.Foe.Descriptor.State.IsDead && !FlameOffered(s.Rider), "C07A-3 a scripted or environmental death offers nothing");
        s = FlameStart(); FlameMove(s.Near, 90); FlameMove(s.Other, 90); FlameKill(s.Rider, s.Foe);
        Check(!FlameOffered(s.Rider) && FlameBuff(s.Rider, flameOffer) == null, "C07A-3 no alternative within 15 feet: no offer at all");
        s = FlameStart(); UnitEntityData rival = FlameCavalier("rival"); FlameOpener(rival, s.Foe); FlameKill(s.Rider, s.Foe); FlameTime(0);
        Check(FlameOffered(s.Rider) && !FlameOffered(rival) && !s.Foe.Descriptor.Buffs.Enumerable.Any(), "C07A-3 on a shared mark only the cavalier who struck it down is offered the next foe");
        s = FlameStart(); s.Rider.Descriptor.State.LifeState = UnitLifeState.Unconscious; FlameHit(s.Rider, s.Foe, 30); FlameLife(s.Foe);
        Check(!FlameOffered(s.Rider), "C07A-3 an unconscious cavalier is offered nothing");
    }

    static void GloriousWindow()
    {
        // Real time: six seconds of game time, which a pause does not advance.
        FlameScene s = FlameStart(); FlameKill(s.Rider, s.Foe); FlameTime(0); FlameTime(5.9);
        Check(FlameOffered(s.Rider) && FlameMayTake(s.Rider, s.Near), "C07A-1 real time: still offered after 5.9 seconds of game time; a pause (no game time) spends nothing");
        FlameModeSwitch(true); FlameTurn(s.Near); FlameClock(0.2);
        Check(!FlameOffered(s.Rider), "C07A-1 real time: switching to turn-based play does not renew it; 6.1 seconds after the drop it is over");
        FlameTurn(s.Rider); Check(FlameBuff(s.Rider, flameOffer) == null, "C07A-1 real time: the native expiry then removes it at the cavalier's turn");
        s = FlameStart(); FlameKill(s.Rider, s.Foe); FlameTime(6);
        Check(!FlameOffered(s.Rider) && FlameBuff(s.Rider, flameOffer) == null, "C07A-1 real time: gone after six seconds");
        s = FlameStart(); FlameKill(s.Rider, s.Foe); FlameTime(3); FlameModeSwitch(false); FlameTime(2.9); bool open = FlameOffered(s.Rider); FlameTime(0.1);
        Check(open && !FlameOffered(s.Rider), "C07A-1 real time: a repeated mode event neither shortens nor adds time");

        // Turn-based: through the end of the next turn, from a kill on his own turn.
        s = FlameStart(true); FlameKill(s.Rider, s.Foe); open = FlameOffered(s.Rider); FlameTurn(s.Near);
        Check(open && FlameOffered(s.Rider), "C07A-1 turn-based: offered for the rest of the turn of the kill and through the others' turns");
        FlameClock(6); TurnController next = FlameTurn(s.Rider); UnitEntityData horse = FlameUnit("horse", false, 0, 30, 0);
        Check(FlameOffered(s.Rider) && FlameMayTake(s.Rider, s.Near), "C07A-1 turn-based: still offered during his whole next turn, six seconds later");
        EventBus.RaiseEvent<ITurnBasedModeHandler>(h => h.HandleTurnStarted(horse));
        Check(FlameOffered(s.Rider), "C07A-1 turn-based: his mount being prepared inside his own turn is not the end of it");
        FlameFinish(next, TurnController.TurnStatus.Ended); FlameTurn(s.Near);
        Check(!FlameOffered(s.Rider) && FlameBuff(s.Rider, flameOffer) == null, "C07A-1 turn-based: removed when that turn has ended");
        // From a kill off his turn (an attack of opportunity), with a delayed turn.
        s = FlameStart(true); FlameTurn(s.Near); FlameKill(s.Rider, s.Foe); FlameTurn(s.Other); FlameClock(3); next = FlameTurn(s.Rider);
        Check(FlameOffered(s.Rider), "C07A-4 turn-based: a kill during another unit's turn lasts through his next turn");
        FlameFinish(next, TurnController.TurnStatus.Delayed); FlameTurn(s.Near); open = FlameOffered(s.Rider); next = FlameTurn(s.Rider);
        Check(open && FlameOffered(s.Rider), "C07A-1 turn-based: a turn he delays has not ended");
        FlameFinish(next, TurnController.TurnStatus.Ended); FlameTurn(s.Other);
        Check(!FlameOffered(s.Rider), "C07A-1 turn-based: it ends with the resumed turn");
        // Leaving turn-based play restores the six-second deadline from the drop.
        s = FlameStart(true); FlameKill(s.Rider, s.Foe); FlameTurn(s.Near); FlameClock(4); FlameModeSwitch(false); open = FlameOffered(s.Rider); FlameTime(1.9); bool kept = FlameOffered(s.Rider); FlameTime(0.2);
        Check(open && kept && !FlameOffered(s.Rider), "C07A-1 leaving turn-based play 4 seconds after the drop keeps it for the remaining 2 seconds only");
        s = FlameStart(true); FlameKill(s.Rider, s.Foe); FlameTurn(s.Near); FlameClock(4); FlameModeSwitch(false); FlameModeSwitch(true); FlameClock(2.1); FlameTurn(s.Rider);
        Check(!FlameOffered(s.Rider), "C07A-1 and switching back does not turn it into a turn-based window again");
    }

    static void GloriousCount()
    {
        // C07A-2: the whole chain, with the ordinary Challenge's own bonus on the same rider.
        FlameScene s = FlameStart();
        UnitEntityData marked = s.Foe, bystander = FlameUnit("bystander", true, 0, 10, 40);
        for (int n = 0; n <= 5; n++)
        {
            Check(FlameStrikeBonus(s.Rider, marked) == 5 + 2 * n && FlameArmor(s.Rider, marked) == -2 * n && FlameArmor(s.Rider, bystander) == -2 - 2 * n,
                "C07A-2 level 5, n = " + n + ": +" + (5 + 2 * n) + " melee damage against the mark, " + (-2 * n) + " Armor Class against it and " + (-2 - 2 * n) + " against others");
            if (n == 3)
            {
                Check(FlameStrikeBonus(s.Rider, bystander) == 0 && FlameStrikeBonus(s.Rider, marked, false) == 0, "C07A-2 nothing against another foe or with a ranged weapon");
                var other = s.Rider.Stats.AdditionalDamage.AddModifier(3, (Fact)null, "other", Kingmaker.Enums.ModifierDescriptor.Morale);
                int beside = FlameStrikeBonus(s.Rider, marked); other.Remove();
                Check(beside == 11, "C07A-2 the +6 is a morale bonus: beside another +3 morale bonus the total is still 11");
            }
            if (n == 0 || n == 3)
            {
                // A cleave: another attack inside this one, after its damage felled the mark.
                UnitEntityData cleaved = FlameUnit("cleaved" + n, true, 0, 10, 5); int inner = -1, left = -1; FlameScene probe = FlameChain(n);
                cleaved = FlameUnit("cleaved", true, 0, 10, 5);
                int outer = FlameStrikeBonus(probe.Rider, probe.Foe, true, () => { FlameHit(probe.Rider, probe.Foe, 30); inner = FlameStrikeBonus(probe.Rider, cleaved); left = FlameArmor(probe.Rider, cleaved); });
                Check(outer == 5 + 2 * n && inner == 0 && left == 0 && probe.Rider.Stats.AdditionalDamage.ModifiedValue == 0, "C07A-2 n = " + n + ": an attack nested in the marked strike gets none of its +" + (5 + 2 * n) + " damage, and no penalty is left after the drop");
                s = FlameChain(n); marked = s.Foe; bystander = FlameUnit("bystander", true, 0, 10, 40);
            }
            if (n == 5) break;
            UnitEntityData following = FlameUnit("next" + n, true, 0, 10, 5);
            FlameKill(s.Rider, marked);
            Check(FlameOffered(s.Rider) && FlameCount(s.Rider) == n && FlameBuff(s.Rider, flameSpree) == null && FlameStrikeBonus(s.Rider, following) == 0 && FlameArmor(s.Rider, bystander) == 0,
                "C07A-3 n = " + n + " pending: the count is kept, every adjustment is gone");
            Check(FlameDeliver(s.Rider, flameContinue, following) && FlameBuff(s.Rider, flameOffer) == null && !FlameOffered(s.Rider), "C07A-2 the continuation marks the next foe and uses up the one offer");
            marked = following;
        }
        // What the engine spends: the command check of the product with the native cooldown predicate.
        s = FlameStart(); FlameKill(s.Rider, s.Foe);
        var command = FlameBlank<UnitUseAbility>();
        FlameField(command, "Spell", FlameCast(s.Rider, flameContinue)); FlameField(command, "Executor", s.Rider); FlameField(command, "Type", UnitCommand.CommandType.Swift); FlameField(command, "Target", new TargetWrapper(s.Near));
        flamePatches.Patch(typeof(AbilityData).GetProperty("IsAvailableForCast", F).GetGetMethod(true), new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("GuardCastAvailability", F)), null, null);
        Check(!(bool)Invoke(flameService, "ShouldInterrupt", command), "C07A-3 a legal continuation command is not interrupted");
        s.Rider.CombatState.Cooldown.SwiftAction = 2f;
        Check((bool)Invoke(flameService, "ShouldInterrupt", command) && s.Rider.CombatState.HasCooldownForCommand(UnitCommand.CommandType.Swift), "C07A-1 a swift action already spent (the opener, or a borrowed reaction) stays spent: the continuation waits for the next one");
        s.Rider.CombatState.Cooldown.SwiftAction = 0f; FlameMove(s.Near, 60);
        Check((bool)Invoke(flameService, "ShouldInterrupt", command), "C07A-3 a target lost before the act ends the command before the engine spends its swift action");
        TimeSpan end = FlameBuff(s.Rider, flameOffer).EndTime;
        Check(!FlameDeliver(s.Rider, flameContinue, s.Near) && FlameBuff(s.Near, flameMark) == null && FlameBuff(s.Rider, flameOffer).EndTime == end && FlameOffered(s.Rider), "C07A-3 a failed cast creates no mark and leaves the offer's own deadline unchanged");
    }

    static void GloriousCleanup()
    {
        // C07A-3: every other way out.
        FlameScene s = FlameChain(2); FlameKill(FlameUnit("ally", false, 0, 30, 0), s.Foe); FlameTime(0);
        Check(!FlameOffered(s.Rider) && FlameArmor(s.Rider, s.Near) == 0 && FlameBuff(s.Rider, flameSpree) == null, "C07A-3 another's kill of a chained mark ends the chain with its penalty");
        FlameOpener(s.Rider, s.Near);
        Check(FlameStrikeBonus(s.Rider, s.Near) == 5 && FlameArmor(s.Rider, s.Near) == 0, "C07A-3 a new paid challenge starts at zero");
        s = FlameChain(2); FlameKill(s.Rider, s.Foe); FlameOpener(s.Rider, s.Near);
        Check(!FlameOffered(s.Rider) && FlameBuff(s.Rider, flameOffer) == null && FlameStrikeBonus(s.Rider, s.Near) == 5, "C07A-3 a paid challenge while an offer stands discards the offer and the count");
        FlameKill(s.Rider, s.Near); Check(FlameCount(s.Rider) == 0, "C07A-3 and the next offer counts from that opener");
        s = FlameChain(2); FlameKill(s.Rider, s.Foe); FlameTime(6); FlameOpener(s.Rider, s.Near);
        Check(FlameArmor(s.Rider, s.Near) == 0 && FlameStrikeBonus(s.Rider, s.Near) == 5, "C07A-3 a declined, expired offer leaves nothing behind");
        foreach (string end in new[] { "combat end", "area change", "respec" })
            foreach (bool pending in new[] { false, true })
            {
                s = FlameChain(2); if (pending) FlameKill(s.Rider, s.Foe);
                bool held = s.Rider.Descriptor.Buffs.Enumerable.Any();
                if (end == "combat end") EventBus.RaiseEvent<IPartyCombatHandler>(h => h.HandlePartyCombatStateChanged(false));
                else if (end == "area change") EventBus.RaiseEvent<ISceneHandler>(h => h.OnAreaBeginUnloading());
                else { FlameLose(s.Rider, flameGlorious); FlameLose(s.Rider, (BlueprintFeature)Get(flameGraph, "Challenge")); }
                Check(held && !s.Rider.Descriptor.Buffs.Enumerable.Any() && FlameArmor(s.Rider, s.Near) == 0 && !FlameOffered(s.Rider), "C07A-3 " + end + " while " + (pending ? "pending" : "active") + " clears the chain");
            }
        s = FlameChain(1); EventBus.RaiseEvent<IPartyCombatHandler>(h => h.HandlePartyCombatStateChanged(true));
        Check(FlameStrikeBonus(s.Rider, s.Foe) == 7, "C07A-4 the party-entered-combat event (raised again for a loaded fight) clears nothing");
    }

    static void GloriousPersistence()
    {
        FlamePersistenceSeams();
        MarkSliceSetup();
        var rewound = FlameChain(1);
        FlameKill(rewound.Rider, rewound.Foe);
        FlameTime(2);
        Check(FlameOffered(rewound.Rider) && FlameBuff(rewound.Rider, flameOffer).TimeLeft == TimeSpan.FromSeconds(4),
            "Q11.mark four seconds remain on the pending offer before save");
        try
        {
            FlameReload(rewound.Rider, unit => { savedOffset = TimeSpan.FromSeconds(2).Ticks; FlameClock(-2); });
            Check(!FlameOffered(rewound.Rider), "Q11.mark an archive later than the live clock cannot extend a pending Flame window");
        }
        finally { savedOffset = 0; }
        foreach (bool turnBased in new[] { false, true })
        {
            string mode = turnBased ? "turn-based" : "real time";
            bool open;
            FlameScene s = FlameChain(1, turnBased); FlameKill(s.Rider, s.Foe);
            if (turnBased) { FlameTurn(s.Near); FlameClock(6); FlameTurn(s.Rider); } else FlameTime(2);
            string before = FlameTargets(s.Rider); TimeSpan end = FlameBuff(s.Rider, flameOffer).EndTime;
            FlameReload(s.Rider);
            object offer = FlamePart(s.Rider, flameOffer);
            Check(offer != null && FlameCount(s.Rider) == 1 && FlameTargets(s.Rider) == before && before.Length > 0 && FlameBuff(s.Rider, flameOffer).EndTime == end && (bool)Get(offer, "TurnBased") == turnBased && (bool)Get(offer, "Entered") == turnBased,
                "C07A-4 " + mode + ": a pending offer survives the game's own save settings and load order with its count, targets, mode, turn and deadline");
            Check(FlameOffered(s.Rider) && FlameMayTake(s.Rider, s.Near), "C07A-4 " + mode + ": and stands for the same captured foe");
            if (turnBased)
            {
                FlameTurn(s.Near); Check(!FlameOffered(s.Rider), "C07A-4 turn-based: the loaded window still ends with that same turn");
                // The persistence service rebuilds the running turn as a new object without starting it; then he delays it.
                foreach (bool reloaded in new[] { false, true })
                {
                    s = FlameStart(true); FlameKill(s.Rider, s.Foe); FlameTurn(s.Near); FlameClock(6); TurnController running = FlameTurn(s.Rider);
                    if (reloaded) { FlameReload(s.Rider); running = FlameRebuilt(s.Rider); Invoke(K("KingmakerMountedCombat.Integration.CavalierFlameWindow"), "Resume", running); }
                    UnitEntityData horse = FlameUnit("horse", false, 0, 30, 0); EventBus.RaiseEvent<ITurnBasedModeHandler>(h => h.HandleTurnStarted(horse));
                    FlameFinish(running, TurnController.TurnStatus.Delayed); FlameTurn(s.Near); bool waited = FlameOffered(s.Rider); TurnController resumed = FlameTurn(s.Rider); bool again = FlameMayTake(s.Rider, s.Other);
                    FlameFinish(resumed, TurnController.TurnStatus.Ended); FlameTurn(s.Near);
                    Check(waited && again && !FlameOffered(s.Rider), "C07A-4 turn-based, " + (reloaded ? "saved and loaded" : "uninterrupted") + ": a delayed turn keeps the offer until the resumed turn ends");
                }
                s = FlameStart(true); FlameKill(s.Rider, s.Foe); FlameTurn(s.Near); FlameClock(6); FlameFinish(FlameTurn(s.Rider), TurnController.TurnStatus.Delayed); FlameField(flameGame.TurnBasedCombatController, "m_CurrentTurn", null);
                FlameReload(s.Rider); FlameTurn(s.Near); open = FlameOffered(s.Rider); FlameTurn(s.Rider); open &= FlameOffered(s.Rider); FlameTurn(s.Near);
                Check(open && !FlameOffered(s.Rider), "C07A-4 turn-based: saved between the delay and the next turn, the offer still waits for the resumed turn");
                Check(HarmonyLib.PatchProcessor.GetOriginalInstructions(K("KingmakerMountedCombat.Integration.NativeCombatTurnPersistence").GetMethod("Restore", F)).Count(i => i.operand is MethodInfo && ((MethodInfo)i.operand).Name == "Resume") == 1,
                    "C07A-4 the combat restoration hands the rebuilt turn to the window");
            }
            else { FlameTime(3.9); open = FlameOffered(s.Rider); FlameTime(0.2); Check(open && !FlameOffered(s.Rider), "C07A-4 real time: the loaded window ends after the remaining four seconds"); }
        }
        FlameScene active = FlameChain(1);
        Check(FlameArmor(active.Rider, active.Near) == -4, "C07A-4 control: active before the save");
        FlameReload(active.Rider); Invoke(flameService, "ResolveLoadedMarks"); int loaded = FlameArmor(active.Rider, active.Near); FlameTime(0);
        Check(loaded == 0 && FlameBuff(active.Rider, flameSpree) == null && FlameArmor(active.Rider, active.Near) == 0, "C07A-4 a chain loaded without its source mark is invalidated: no count, bonus or penalty is left");
        FlameScene broken = FlameStart(); FlameKill(broken.Rider, broken.Foe); FlameField(FlamePart(broken.Rider, flameOffer), "Targets", null); FlameReload(broken.Rider); FlameTime(0);
        Check(FlameBuff(broken.Rider, flameOffer) == null, "C07A-4 a saved offer without its targets is discarded");
        foreach (var fault in new Dictionary<string, Action<UnitEntityData>> {
            { "different targets", u => FlameField(FlamePart(u, flameOffer), "Targets", "extra") },
            { "raised count", u => FlameField(FlamePart(u, flameOffer), "Count", 11) },
            { "reset deadline", u => FlameBuff(u, flameOffer).EndTime += TimeSpan.FromSeconds(1) },
            { "absent order feature", u => FlameLose(u, flameGlorious) }
        })
        {
            var pending = FlameChain(1); FlameKill(pending.Rider, pending.Foe); FlameClock(2);
            FlameReload(pending.Rider, fault.Value);
            Check(!FlameOffered(pending.Rider) && !FlameMayTake(pending.Rider, pending.Near),
                "Q11.mark no free continuation from an offer with " + fault.Key);
        }
        var clash = FlameChain(1);
        var stale = clash.Rider.Descriptor.AddBuff(flameOffer, clash.Rider, TimeSpan.FromSeconds(6));
        var part = FlamePart(clash.Rider, flameOffer);
        FlameField(part, "Targets", clash.Near.UniqueId); FlameField(part, "Count", 1); FlameField(part, "Available", true);
        ColdMark(clash, null);
        bool onlyMark = FlameStrikeBonus(clash.Rider, clash.Foe) == 7 && !FlameOffered(clash.Rider);
        FlameKill(FlameUnit("another", false, 0, 30, 0), clash.Foe); FlameTime(0);
        Check(stale != null && onlyMark && !FlameOffered(clash.Rider) && FlameArmor(clash.Rider, clash.Near) == 0,
            "Q11.mark a conflicting saved offer cannot be spent when an ally removes the restored mark");
        MarkPersistence();
    }

    // Rebuild the owner's feature and both buff collections through the real
    // Fact save hooks and native serializer settings. Scene and entity pool are
    // detached. Combat membership stands in for the already-restored actors.
    static void MarkSliceSetup()
    {
        object loader = FormatterServices.GetUninitializedObject(typeof(Game).GetField("m_SceneLoader", F).FieldType);
        var area = New<Kingmaker.Blueprints.Area.BlueprintArea>("Field");
        area.AssetGuid = new string('c', 32);
        FlameField(loader, "CurrentlyLoadedArea", area); FlameField(flameGame, "m_SceneLoader", loader);
        flameGame.Player.GameId = "cavalier-paid-probe";
        PartyFights(true);
        flameNatives.HorseUnit.AssetGuid = new string('d', 32);
        persistLibrary.Add(flameNatives.HorseUnit.AssetGuid, flameNatives.HorseUnit);
        // This actor slice has no ability collection. Suppress the engine's
        // unrelated repair of absent granted abilities only in this detached fixture.
        ((BlueprintFeature)Get(flameGraph, "Challenge")).ComponentsArray.OfType<AddFacts>().Single().DoNotRestoreMissingFacts = true;
    }

    static void MarkPersistence()
    {
        var archive = K("KingmakerMountedCombat.Integration.MountedPersistenceService");
        foreach (var restore in new[] { "TryRestoreArchiveCombat", "TryRestoreCombat" })
        {
            var code = HarmonyLib.PatchProcessor.GetOriginalInstructions(archive.GetMethod(restore, F)).ToList();
            int witness = code.FindIndex(i => i.operand is MethodInfo && ((MethodInfo)i.operand).Name == "ResolveSavedCombat");
            int release = code.FindIndex(i => i.opcode == System.Reflection.Emit.OpCodes.Stfld && i.operand is FieldInfo &&
                ((FieldInfo)i.operand).Name == "combatRestored");
            Check(witness >= 0 && release > witness, "Q11.mark " + restore + " resolves paid sources before releasing the first native tick");
        }
        var run = FlameChain(2);
        var started = flameGame.Player.GameTime;
        FlameClock(41.5);
        var old = FlameBuff(run.Foe, flameMark);
        ColdMark(run, null);
        var held = FlameBuff(run.Foe, flameMark);
        var ledger = Get(flameService, "Ledger");
        Check(held != null && !ReferenceEquals(old, held) && ReferenceEquals(held, InvokeOn(ledger, "SourceOf", run.Rider.UniqueId)) &&
            started == (TimeSpan)Get(FlamePart(run.Foe, flameMark), "RestoredStart"),
            "Q11.mark the actual loaded source owns the earlier start time beyond Int32 ticks");
        Invoke(flameService, "ResolveLoadedMarks");
        Check(FlameArmor(run.Rider, run.Near) == -6 && FlameArmor(run.Rider, run.Foe) == -4 &&
            FlameStrikeBonus(run.Rider, run.Foe) == 9 && FlameStrikeBonus(run.Rider, run.Near) == 0,
            "Q11.mark a loaded two-step chain keeps the caster AC penalty and marked damage exactly once");
        FlameKill(run.Rider, run.Foe);
        Check(FlameOffered(run.Rider) && FlameCount(run.Rider) == 2 && FlameArmor(run.Rider, run.Near) == 0,
            "Q11.mark the next qualifying drop carries the saved count to a fresh offer");
        var paid = FlameStart();
        var other = FlameCavalier("other-caster");
        FlameOpener(other, paid.Foe);
        ColdMark(paid, null, other);
        Check((int)Get(ledger, "Count") == 2 && FlameStrikeBonus(paid.Rider, paid.Foe) == 5 && FlameStrikeBonus(other, paid.Foe) == 5 &&
            !ReferenceEquals(InvokeOn(ledger, "SourceOf", paid.Rider.UniqueId), InvokeOn(ledger, "SourceOf", other.UniqueId)) &&
            Invoke(flameService, "MayChallenge", paid.Rider, paid.Near, flameMark).ToString() == "MarkAlreadyActive",
            "Q11.mark two casters restore distinct paid sources on one foe and refuse replacement");
        var closed = new List<string>();
        var closedEvent = ledger.GetType().GetEvent("Closed", F);
        var watcher = Delegate.CreateDelegate(closedEvent.EventHandlerType, typeof(CavalierChassisProbe).GetMethod("MarkClosed", F)
            .MakeGenericMethod(closedEvent.EventHandlerType.GetGenericArguments()[2]));
        markClosures = closed;
        closedEvent.GetAddMethod(true).Invoke(ledger, new object[] { watcher });
        try
        {
            for (int i = 0; i < 2; i++) EventBus.RaiseEvent<IPartyCombatHandler>(h => h.HandlePartyCombatStateChanged(false));
            Check((int)Get(ledger, "Count") == 0 && closed.Count == 2 && closed.Distinct().Count() == 2 && FlameStrikeBonus(other, paid.Foe) == 0,
                "Q11.mark combat end closes each paid mark once without recreating the old effect");
        }
        finally { closedEvent.GetRemoveMethod(true).Invoke(ledger, new object[] { watcher }); markClosures = null; }
        FlameTime(0);
        ColdMark(paid, null, other);
        Check((int)Get(ledger, "Count") == 0 && FlameBuff(paid.Foe, flameMark) == null &&
            FlameStrikeBonus(paid.Rider, paid.Foe) == 0 && FlameStrikeBonus(other, paid.Foe) == 0,
            "Q11.mark a later quiet save restores neither closed source");

        var missing = FlameStart();
        var original = FlameBuff(missing.Foe, flameMark);
        var originalPart = FlamePart(missing.Foe, flameMark);
        string cast = (string)Get(originalPart, "CastId");
        FlameTime(61);
        original.Deactivate();
        original.IsSuppressed = true;
        if (original.Active) throw new InvalidOperationException("Suppressed mark did not deactivate");
        original.IsSuppressed = false;
        original.Activate();
        Check((int)Get(ledger, "Count") == 0 && !string.IsNullOrEmpty(cast) && (string)Get(originalPart, "CastId") == cast,
            "Q11.mark a delivered mark cannot become a fresh cast after suppression ends before saving");
        FlameTime(0);
        ColdMark(missing, null);
        Check((int)Get(ledger, "Count") == 0 && FlameBuff(missing.Foe, flameMark) == null,
            "Q11.mark the subsequent save cannot restore a new start time after the Shroud minute");
        missing = FlameStart();
        stripMark = true;
        try { ColdMark(missing, null); }
        finally { stripMark = false; }
        Check((int)Get(ledger, "Count") == 0 && FlameBuff(missing.Foe, flameMark) == null &&
            FlameStrikeBonus(missing.Rider, missing.Foe) == 0,
            "Q11.mark ActivateNewComponents cannot reissue a mark with its entire serialized component missing");
        var suppressed = FlameStart();
        stripMark = suppressMissingMark = true;
        try { ColdMark(suppressed, null); }
        finally { stripMark = suppressMissingMark = false; }
        Check((int)Get(ledger, "Count") == 0 && FlameBuff(suppressed.Foe, flameMark) == null &&
            FlameStrikeBonus(suppressed.Rider, suppressed.Foe) == 0,
            "Q11.mark releasing suppression cannot turn an incomplete native save into a new Challenge");
        foreach (var fault in new Dictionary<string, Action<FlameScene>> {
            { "unknown original cast", s => FlameField(FlamePart(s.Foe, flameMark), "CastId", Guid.NewGuid().ToString("N")) },
            { "different combat group", s => FlameField(s.Foe, "m_GroupId", "replacement") },
            { "different campaign", s => flameGame.Player.GameId = Guid.NewGuid().ToString("N") },
            { "missing receipt", s => FlameField(FlamePart(s.Foe, flameMark), "checkpoint", null) },
            { "missing caster", s => flameGame.State.Units.All.Remove(s.Rider) },
            { "different saved encounter", s => savedOffset = 1 },
            { "absent combat participant", s => excludeActor = s.Foe },
            { "missing Glorious feature", s => FlameLose(s.Rider, flameGlorious) },
            { "queued expiry", s => FlameBuff(s.Foe, flameMark).RemoveAfterDelay() },
            { "suppressed mark", s => FlameBuff(s.Foe, flameMark).IsSuppressed = true },
            { "spent fight", s => FlameField(s.Foe.CombatState, "m_InCombat", false) },
            { "chain count from another mark", s => FlameField(FlamePart(s.Rider, flameSpree), "count", 17) },
            { "timer restart", s => FlameField(FlamePart(s.Foe, flameMark), "startedTicks", 0L) }
        })
        {
            var invalid = FlameChain(1);
            try { ColdMark(invalid, fault.Value); }
            finally { savedOffset = 0; excludeActor = null; }
            if (!flameGame.State.Units.All.Contains(invalid.Rider)) flameGame.State.Units.All.Add(invalid.Rider);
            Check((int)Get(ledger, "Count") == 0 && FlameBuff(invalid.Foe, flameMark) == null && FlameArmor(invalid.Rider, invalid.Near) == 0,
                "Q11.mark no transfer or stale bonus on " + fault.Key);
        }
        QuietMarkPersistence();
    }
    // A Challenge paid before the fight, or by or on somebody who has not joined it. Nobody who
    // was fighting when the save was written may come back without the archive of that fight.
    static void QuietMarkPersistence()
    {
        var ledger = Get(flameService, "Ledger");
        Func<string, FlameScene> scene = standing =>
        {
            var s = FlameStart();
            PartyFights(standing != "peace" && standing != "strangers");
            Stands(s.Rider, standing == "caster" || standing == "both");
            Stands(s.Foe, standing == "target" || standing == "both" || standing == "strangers");
            return s;
        };
        Loader load = (s, archive, change, others) =>
        {
            noArchive = !archive;
            try { ColdMark(s, change, others); }
            finally { noArchive = false; savedOffset = 0; excludeActor = null; }
        };
        Func<FlameScene, bool> lives = s => (int)Get(ledger, "Count") == 1 && FlameBuff(s.Foe, flameMark) != null &&
            ReferenceEquals(FlameBuff(s.Foe, flameMark), InvokeOn(ledger, "SourceOf", s.Rider.UniqueId)) &&
            FlameStrikeBonus(s.Rider, s.Foe) == 5 && FlameStrikeBonus(s.Rider, s.Near) == 0 &&
            Invoke(flameService, "MayChallenge", s.Rider, s.Near, flameMark).ToString() == "MarkAlreadyActive";
        Func<FlameScene, bool> gone = s => (int)Get(ledger, "Count") == 0 && FlameBuff(s.Foe, flameMark) == null &&
            FlameStrikeBonus(s.Rider, s.Foe) == 0;
        try
        {
            var quiet = scene("peace");
            var started = flameGame.Player.GameTime;
            FlameClock(41.5);
            load(quiet, false, null);
            Check(lives(quiet) && started == (TimeSpan)Get(FlamePart(quiet.Foe, flameMark), "RestoredStart"),
                "Q11.mark a Challenge paid before the fight survives an ordinary save with its first start time");
            load(quiet, false, null);
            Check(lives(quiet) && started == (TimeSpan)Get(FlamePart(quiet.Foe, flameMark), "RestoredStart"), "Q11.mark and a second save and load of it");
            PartyFights(true); Stands(quiet.Rider, true); Stands(quiet.Foe, true);
            EventBus.RaiseEvent<IPartyCombatHandler>(h => h.HandlePartyCombatStateChanged(true));
            bool fights = lives(quiet);
            load(quiet, true, null);
            Check(fights && lives(quiet), "Q11.mark it goes on in the fight that follows and through a save in that fight");
            EventBus.RaiseEvent<IPartyCombatHandler>(h => h.HandlePartyCombatStateChanged(false)); FlameTime(0);
            Check(gone(quiet), "Q11.mark and ends with that fight");
            foreach (var standing in new[] { "peace", "target", "caster" })
            {
                var apart = scene(standing); load(apart, true, null);
                Check(lives(apart), "Q11.mark in a running fight joined by " + (standing == "peace" ? "neither of the two" : "the " + standing + " alone") + ", the mark survives with its archive");
                if (standing == "peace") continue;
                apart = scene(standing); load(apart, false, null);
                Check(gone(apart), "Q11.mark with the " + standing + " in a fight, no mark without the archive of that fight");
                apart = scene(standing); load(apart, true, s => excludeActor = standing == "target" ? s.Foe : s.Rider);
                Check(gone(apart), "Q11.mark the archive must hold the " + standing + " who was fighting");
            }
            var strangers = scene("strangers"); load(strangers, false, null);
            Check(lives(strangers), "Q11.mark a foe who fights somebody else while the party is at peace needs no archive");
            var both = scene("both"); load(both, false, null);
            Check(gone(both), "Q11.mark a mark of two fighters is not restored without the archive");
            foreach (var fault in new Dictionary<string, Action<FlameScene>> {
                { "unknown original cast", s => FlameField(FlamePart(s.Foe, flameMark), "CastId", Guid.NewGuid().ToString("N")) },
                { "different campaign", s => flameGame.Player.GameId = Guid.NewGuid().ToString("N") },
                { "missing receipt", s => FlameField(FlamePart(s.Foe, flameMark), "checkpoint", null) },
                { "missing combat record", s => FlameField(FlamePart(s.Foe, flameMark), "fought", null) },
                { "changed combat record", s => FlameField(FlamePart(s.Foe, flameMark), "fought", "11") },
                { "malformed combat record", s => FlameField(FlamePart(s.Foe, flameMark), "fought", "0") },
                { "missing caster", s => flameGame.State.Units.All.Remove(s.Rider) },
                { "queued expiry", s => FlameBuff(s.Foe, flameMark).RemoveAfterDelay() },
                { "timer restart", s => FlameField(FlamePart(s.Foe, flameMark), "startedTicks", 0L) }
            })
            {
                var invalid = scene("peace"); flameDropped.Clear(); load(invalid, false, fault.Value);
                Check(flameDropped.Count == 1 && flameDropped[0].Contains(invalid.Foe.UniqueId), "Q11.mark the log names the mark dropped on " + fault.Key);
                if (!flameGame.State.Units.All.Contains(invalid.Rider)) flameGame.State.Units.All.Add(invalid.Rider);
                Check(gone(invalid), "Q11.mark no quiet mark on " + fault.Key);
            }
            var late = scene("peace"); load(late, true, s => savedOffset = 1);
            Check(gone(late), "Q11.mark no quiet mark beside the archive of another moment");
            var dressed = scene("both"); load(dressed, false, s => { FlameField(FlamePart(s.Foe, flameMark), "fought", "00"); Stands(s.Rider, false); Stands(s.Foe, false); });
            Check(gone(dressed), "Q11.mark a mark from a fight cannot be passed off as a quiet one");
            var chain = FlameChain(1); PartyFights(false); Stands(chain.Rider, false); Stands(chain.Foe, false); load(chain, false, null);
            Check(gone(chain) && FlameBuff(chain.Rider, flameSpree) == null, "Q11.mark a Flame continuation exists in a fight only");
            // A mark that came from a continuation is written only while both of the two fight, unlike a paid one. Its chain ends with it.
            foreach (var standing in new[] { "caster", "target" })
                foreach (var archive in new[] { true, false })
                {
                    chain = FlameChain(1); PartyFights(true); Stands(chain.Rider, standing == "caster"); Stands(chain.Foe, standing == "target"); load(chain, archive, null);
                    Check(gone(chain) && FlameBuff(chain.Rider, flameSpree) == null && FlameArmor(chain.Rider, chain.Near) == 0 && !FlameOffered(chain.Rider),
                        "KI09C1 a continuation saved while the " + standing + " alone fights, " + (archive ? "with" : "without") + " the archive of the fight, ends with its mark: no count, no penalty, no offer");
                }
            // The daily use: paid once by the opener as the engine runs it (its own spend, then the product's delivery), not by the
            // continuation, and kept as spent by every load, whether the chain lives on, ends or waits as an offer. The swift action of each
            // cast stays spent too: nothing of the chain gives it back. Its number comes through a real save with the saved fight, which this slice does not write.
            var daily = (BlueprintAbilityResource)Get(flameGraph, "ChallengeResource"); persistLibrary[daily.AssetGuid] = daily;
            foreach (var fate in new[] { "lives on", "ends", "has no archive of its fight", "waits as an offer" })
            {
                bool ends = fate != "lives on"; var challenge = (BlueprintAbility)Get(flameGraph, "ChallengeAbility");
                FlameReset(); chain = new FlameScene { Rider = FlameCavalier("rider"), Foe = FlameUnit("foe", true, 0, 10, 5), Near = FlameUnit("near", true, 0, 10, 10), Other = FlameUnit("other", true, 0, 10, 10) }; PartyFights(true);
                FlameField(chain.Rider.Descriptor, "Blueprint", flameNatives.HorseUnit); chain.Rider.Descriptor.Resources.Add(daily, true); int full = chain.Rider.Descriptor.Resources.GetResourceAmount(daily);
                challenge.ComponentsArray.OfType<Kingmaker.UnitLogic.Abilities.Components.AbilityResourceLogic>().Single().Spend(FlameCast(chain.Rider, challenge));
                FlamePays(chain.Rider, challenge); var cooldown = chain.Rider.CombatState.Cooldown; float owed = cooldown.SwiftAction;
                bool opened = FlameStrikeBonus(chain.Rider, chain.Foe) == 0 && FlameDeliver(chain.Rider, challenge, chain.Foe) && FlameStrikeBonus(chain.Rider, chain.Foe) == 5; int paid = chain.Rider.Descriptor.Resources.GetResourceAmount(daily);
                if (fate == "waits as an offer")
                {
                    FlameKill(chain.Rider, chain.Foe); FlameTime(2); int waiting = chain.Rider.Descriptor.Resources.GetResourceAmount(daily);
                    FlameIdentities(); FlameReload(chain.Rider); int reloaded = chain.Rider.Descriptor.Resources.GetResourceAmount(daily); bool offered = FlameOffered(chain.Rider);
                    var taking = FlameBlank<UnitUseAbility>(); FlameField(taking, "Spell", FlameCast(chain.Rider, flameContinue)); FlameField(taking, "Executor", chain.Rider); FlameField(taking, "Type", UnitCommand.CommandType.Swift); FlameField(taking, "Target", new TargetWrapper(chain.Near));
                    bool still = cooldown.SwiftAction == owed && (bool)Invoke(flameService, "ShouldInterrupt", taking); cooldown.SwiftAction = 0f; bool then = !(bool)Invoke(flameService, "ShouldInterrupt", taking); FlamePays(chain.Rider, flameContinue);
                    bool taken = FlameDeliver(chain.Rider, flameContinue, chain.Near) && FlameStrikeBonus(chain.Rider, chain.Near) == 7; int spentOnce = chain.Rider.Descriptor.Resources.GetResourceAmount(daily);
                    Check(full >= 1 && opened && paid == full - 1 && waiting == full - 1 && reloaded == full - 1 && offered && taken && spentOnce == full - 1,
                        "KI09C1 the daily Challenge is paid once by the opener, stays spent once through the save and load of an unused offer, and taking that offer costs no second one: " + string.Join(", ", new[] { full, paid, waiting, reloaded, spentOnce }.Select(amount => amount.ToString()).ToArray()) + (offered ? "" : ", not offered") + (taken ? "" : ", not taken"));
                    Check(owed > 0f && still && then && taken && cooldown.SwiftAction == owed, "KI09C1 the opener's swift action stays spent through the save and load of an unused offer: the continuation is refused until the next one, then taken, and costs that one (" + owed + ", " + cooldown.SwiftAction + (still ? "" : ", not refused") + (then ? "" : ", refused after it") + ")");
                    continue;
                }
                bool dropKeeps; var next = FlameUnit("continued", true, 0, 10, 5); FlameKill(chain.Rider, chain.Foe);
                dropKeeps = cooldown.SwiftAction == owed; cooldown.SwiftAction = 0f; FlamePays(chain.Rider, flameContinue);
                if (!FlameDeliver(chain.Rider, flameContinue, next)) throw new InvalidOperationException("the chain did not continue");
                chain.Foe = next; int continued = chain.Rider.Descriptor.Resources.GetResourceAmount(daily); if (fate == "ends") Stands(chain.Foe, false);
                FlameField(chain.Rider.Descriptor, "Resources", FlameRoundTrip(chain.Rider, chain.Rider.Descriptor.Resources));
                load(chain, fate != "has no archive of its fight", null); int kept = chain.Rider.Descriptor.Resources.GetResourceAmount(daily);
                Check(full >= 1 && opened && paid == full - 1 && continued == full - 1 && kept == full - 1 && (FlameStrikeBonus(chain.Rider, chain.Foe) == 7) == !ends && gone(chain) == ends && (!ends || FlameBuff(chain.Rider, flameSpree) == null && FlameArmor(chain.Rider, chain.Near) == 0 && !FlameOffered(chain.Rider)),
                    "KI09C1 the daily Challenge is paid once by the opener and stays spent once through a continuation and a load in which the chain " + fate + ": " + full + ", " + paid + ", " + continued + ", " + kept);
                Check(owed > 0f && dropKeeps && cooldown.SwiftAction == owed, "KI09C1 the opener and the continuation each cost a swift action, and neither comes back through a load in which the chain " + fate + " (" + owed + ", " + cooldown.SwiftAction + ")");
            }

            flameDropped.Clear();
            var pair = scene("peace"); var second = FlameCavalier("second"); FlameOpener(second, pair.Foe); load(pair, false, null, second);
            Check((int)Get(ledger, "Count") == 2 && flameDropped.Count == 0 && FlameStrikeBonus(pair.Rider, pair.Foe) == 5 && FlameStrikeBonus(second, pair.Foe) == 5,
                "Q11.mark two casters at peace keep one mark each on the same foe");
            load(pair, false, s => FlameField(MarkOf(s.Foe, second), "checkpoint", "0"), second);
            Check((int)Get(ledger, "Count") == 1 && flameDropped.Count == 1 && FlameStrikeBonus(pair.Rider, pair.Foe) == 5 && FlameStrikeBonus(second, pair.Foe) == 0,
                "Q11.mark and one bad record costs its own mark only");
            var left = scene("peace"); load(left, false, null); bool stayed = lives(left);
            EventBus.RaiseEvent<ISceneHandler>(h => h.OnAreaBeginUnloading()); FlameTime(0);
            bool ended = gone(left); load(left, false, null);
            Check(stayed && ended && gone(left), "Q11.mark a restored quiet mark ends when the area is left, and no later save brings it back");
            // As in the product, the ended icon stays until the next native tick, and leaving an area writes it before that.
            var removal = flameService.GetProperty("ScheduleRemoval", F);
            var atOnce = removal.GetValue(null, null);
            removal.SetValue(null, new Action<Buff>(b => b.RemoveAfterDelay()), null);
            try
            {
                foreach (var end in new[] { "the area is left", "the fight ends" })
                {
                    var over = scene(end == "the fight ends" ? "both" : "peace"); flameDropped.Clear();
                    if (end == "the fight ends") EventBus.RaiseEvent<IPartyCombatHandler>(h => h.HandlePartyCombatStateChanged(false));
                    else EventBus.RaiseEvent<ISceneHandler>(h => h.OnAreaBeginUnloading());
                    bool stands = FlameBuff(over.Foe, flameMark) != null && (int)Get(ledger, "Count") == 0;
                    load(over, false, null);
                    Check(stands && gone(over) && flameDropped.Count == 0, "Q11.mark a mark that ended as " + end + " does not come back with its unremoved icon, and the log reports no loss");
                }
                var legacy = scene("peace"); flameDropped.Clear(); FlameField(FlamePart(legacy.Foe, flameMark), "WaitingForWorld", true);
                load(legacy, false, null);
                Check(gone(legacy) && flameDropped.Count == 1, "Q11.mark a running mark written without a record ends at the load, and the log says so once");
            }
            finally { removal.SetValue(null, atOnce, null); }
            // An earlier build wrote ten fields and no combat record, on both sides alike.
            var old = scene("both");
            load(old, true, s =>
            {
                var mark = FlamePart(s.Foe, flameMark); var text = (string)Get(mark, "checkpoint"); text = text.Substring(0, text.LastIndexOf('|'));
                FlameField(mark, "checkpoint", text); FlameField(mark, "fought", null);
                var owner = Invoke(flameService, "SaveOwner", s.Rider); if ((string)Get(owner, "savedMark") != text + "|11") throw new InvalidOperationException("Unexpected holder record");
                FlameField(owner, "savedMark", text);
            });
            Check(gone(old), "Q11.mark the pair of records of an earlier build is not taken for a quiet mark");

            // A fault of the resolver costs the marks and reaches nobody else.
            var read = flameService.GetField("readUnits", F);
            var units = read.GetValue(null);
            foreach (var chained in new[] { false, true }) {
            var broken = chained ? FlameChain(1) : scene("both");
            int reads = 0;
            Func<IEnumerable<UnitEntityData>> failing = () => { if (reads++ == 0) throw new InvalidOperationException("probe"); return ((Func<IEnumerable<UnitEntityData>>)units)(); };
            bool escaped = false;
            try { load(broken, true, s => read.SetValue(null, failing)); }
            catch (Exception) { escaped = true; }
            finally { read.SetValue(null, units); }
            FlameTime(0);
            Check(flameFaults.RemoveAll(fault => fault.StartsWith("REPORTED Discarding every loaded Challenge that is still unresolved: System.InvalidOperationException: probe", StringComparison.Ordinal)) == 1, "Q11.mark and that fault is reported once");
            Check(!escaped && reads == 2 && gone(broken) && FlameBuff(broken.Rider, flameSpree) == null && FlameArmor(broken.Rider, broken.Near) == 0 && !(bool)Get(flameService, "PendingLoad"),
                "Q11.mark a fault while the loaded marks are read discards them" + (chained ? " with their Flame chain" : "") + " and does not reach the restoration of the world");
            }
        }
        finally { PartyFights(true); }
    }

    delegate void Loader(FlameScene scene, bool archive, Action<FlameScene> change, params UnitEntityData[] others);
    static object MarkOf(UnitEntityData foe, UnitEntityData caster)
    {
        var paid = foe.Descriptor.Buffs.RawFacts.OfType<Buff>().Single(b => ReferenceEquals(b.Blueprint, flameMark) && ReferenceEquals(b.Context.MaybeCaster, caster));
        return paid.Components.Select(c => (object)c).Single(c => c.GetType().Name == "CavalierChallengeMark");
    }
    static List<string> markClosures;
    static bool stripMark;
    static bool suppressMissingMark;
    static long savedOffset;
    static UnitEntityData excludeActor;

    static bool noArchive;
    static void PartyFights(bool fighting) { FlameField(flameGame.Player, "<IsInCombat>k__BackingField", fighting); }
    static void Stands(UnitEntityData unit, bool fighting) { FlameField(unit.CombatState, "m_InCombat", fighting); }

    static void RebindCombatSlice()
    {
        if (noArchive) { Invoke(flameService, "ResolveLoadedMarks"); return; }
        var actors = flameGame.State.Units.All.Where(u => u != excludeActor && u.IsInCombat).ToArray();
        Invoke(flameService, "ResolveSavedCombat", flameGame.Player.GameTime.Ticks + savedOffset, actors);
    }
    static void MarkClosed<T>(string caster, string target, T reason) { markClosures.Add(caster); }
    // The world's units by identity, as a loaded reference to a unit looks them up: those of this scene, none of an earlier one.
    static void FlameIdentities()
    {
        var pool = (Dictionary<string, UnitEntityData>)typeof(EntityPool<UnitEntityData>).GetField("m_EntitiesById", F).GetValue(flameGame.State.Units);
        pool.Clear();
        foreach (var u in flameGame.State.Units.All) { pool.Add(u.UniqueId, u); FlameField(u.Descriptor, "Blueprint", flameNatives.HorseUnit); }
    }
    static void ColdMark(FlameScene s, Action<FlameScene> change, params UnitEntityData[] otherCasters)
    {
        FlameIdentities();
        var casters = new[] { s.Rider }.Concat(otherCasters).ToArray();
        var replacements = casters.Select(SavedChallengeFeature).ToArray();
        var units = new[] { s.Foe }.Concat(casters);
        foreach (var unit in units)
        {
            var collection = unit.Descriptor.Buffs;
            collection.TurnOff(false);
            foreach (Fact fact in collection.RawFacts) NativePreSave(fact);
            FlameField(unit.Descriptor, "Buffs", FlameRoundTrip(unit, collection));
            if (stripMark && unit == s.Foe)
            {
                var paid = unit.Descriptor.Buffs.RawFacts.Single(x => ReferenceEquals(x.Blueprint, flameMark));
                var saved = (System.Collections.IList)typeof(Fact).GetField("m_ComponentsData", F).GetValue(paid);
                if (saved.Count != 1) throw new InvalidOperationException("Expected one serialized mark component");
                saved.Clear();
                if (suppressMissingMark)
                {
                    SourceState(paid, false, false, false);
                    ((Buff)paid).IsSuppressed = true;
                }
            }
        }
        InvokeOn(Get(flameService, "Ledger"), "Reset");
        foreach (var replacement in replacements) replacement.PostLoad();
        foreach (var caster in casters) caster.Descriptor.Progression.Features.TurnOn();
        foreach (var unit in units) { unit.Descriptor.Buffs.PostLoad(unit.Descriptor); unit.Descriptor.Buffs.TurnOn(); }
        if (change != null) change(s);
        RebindCombatSlice();
        if (suppressMissingMark)
        {
            var paid = (Buff)s.Foe.Descriptor.Buffs.RawFacts.Single(x => ReferenceEquals(x.Blueprint, flameMark));
            if (paid.Active || !paid.IsSuppressed) throw new InvalidOperationException("Suppression was lost before release");
            paid.IsSuppressed = false;
            paid.Activate();
        }
        FlameTime(0);
    }

    static Feature SavedChallengeFeature(UnitEntityData caster) { return SavedFeature(caster, (BlueprintFeature)Get(flameGraph, "Challenge")); }
    static Feature SavedFeature(UnitEntityData caster, BlueprintFeature blueprint)
    {
        var facts = caster.Descriptor.Progression.Features.RawFacts;
        int slot = facts.FindIndex(x => ReferenceEquals(x.Blueprint, blueprint));
        Fact feature = facts[slot];
        // The native save suspends the whole feature collection before it
        // invokes any PreSave callback. Both the order and Challenge are off.
        caster.Descriptor.Progression.Features.TurnOff(false);
        if (facts.Any(f => f.IsTurnedOn)) throw new InvalidOperationException("An active feature escaped save suspension");
        NativePreSave(feature);
        var replacement = FlameRoundTrip(caster, (Feature)feature);
        facts[slot] = replacement;
        return replacement;
    }
    // Observes the world while a slice is written.
    static Action blazeSaved;
    // ActivateNewComponents warns about a missing row using the Unity name of
    // the blueprint. Detached objects have no Unity handle. Keep the activation
    // path intact and identify the blueprint by its registry GUID in that log.
    static bool FlameBlueprintLabel(BlueprintScriptableObject __instance, ref string __result)
    {
        __result = __instance.AssetGuid;
        return false;
    }
    static void FlamePersistenceSeams()
    {
        Func<string, HarmonyLib.HarmonyMethod> mine = name => new HarmonyLib.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod(name, F));
        MethodInfo namesRead = typeof(CavalierChassisProbe).GetMethod("PreSaveNames", F);
        HarmonyLib.Harmony.ReversePatch(typeof(Fact).GetMethod("PreSave", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly), mine("NativePreSave"), namesRead);
        HarmonyLib.Harmony.ReversePatch(typeof(Fact).GetMethod("ActivateNewComponents"), mine("NativeActivateNewComponents"), namesRead);
        HarmonyLib.Harmony.ReversePatch(typeof(Fact).Assembly.GetType("Kingmaker.EntitySystem.Persistence.JsonUtility.BlueprintConverter", true).GetMethod("WriteJson"), mine("NativeBlueprintWrite"), namesRead);
        var harmony = new HarmonyLib.Harmony("probe.cavalier.flame.persistence");
        harmony.Patch(typeof(BlueprintScriptableObject).GetMethod("ToString", Type.EmptyTypes), mine("FlameBlueprintLabel"));
        harmony.Patch(typeof(Fact).GetMethod("PostLoad", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly), null, null, mine("PostLoadSeams"));
        harmony.Patch(typeof(ResourcesLibrary).GetMethods(BindingFlags.Static | BindingFlags.Public).Single(m => m.Name == "TryGetBlueprint" && !m.IsGenericMethodDefinition), mine("BlueprintStandIn"));
        harmony.Patch(typeof(FactCollection).GetMethod("TurnOn"), null, null, mine("TurnOnSeams"));
        harmony.Patch(typeof(Fact).GetMethod("TurnOn"), null, null, mine("TurnOnSeams"));
        persistLibrary = new Dictionary<string, BlueprintScriptableObject>(flameNatives.ById);
    }
    static T FlameRoundTrip<T>(UnitEntityData unit, T held)
    {
        JsonSerializer writer = JsonSerializer.Create(GameSaveSettings()); writer.ReferenceResolver = new SliceReferences(unit.Descriptor);
        var text = new System.IO.StringWriter(CultureInfo.InvariantCulture);
        using (var json = new JsonTextWriter(text)) writer.Serialize(json, held);
        JsonSerializer reader = JsonSerializer.Create(GameSaveSettings()); reader.ReferenceResolver = new SliceReferences(unit.Descriptor);
        using (var json = new JsonTextReader(new System.IO.StringReader(text.ToString()))) return reader.Deserialize<T>(json);
    }
    // One unit's buffs and ability resources through the game's own save settings and back onto it in the native order: turned off, saved, written, read,
    // PostLoad, turned on (see PersistenceChecks). The marks on other units belong to those units and are not in this slice; the new
    // session's challenge ledger is empty.
    // The features named are written and read back too, and load and turn on before the buffs, over the resources already read.
    static void FlameReload(UnitEntityData unit, Action<UnitEntityData> change = null, params BlueprintFeature[] features)
    {
        BuffCollection held = unit.Descriptor.Buffs;
        var holder = flameOffer != null && FlameBuff(unit, flameOffer) != null ? SavedChallengeFeature(unit) : null;
        var reread = features.Select(blueprint => SavedFeature(unit, blueprint)).ToArray();
        held.TurnOff(false);
        foreach (Fact fact in held.RawFacts) NativePreSave(fact);
        if (blazeSaved != null) blazeSaved();
        BuffCollection loaded = FlameRoundTrip(unit, held);
        FlameField(unit.Descriptor, "Resources", FlameRoundTrip(unit, unit.Descriptor.Resources));
        FlameField(unit.Descriptor, "Buffs", loaded);
        InvokeOn(Get(flameService, "Ledger"), "Reset");
        if (holder != null) holder.PostLoad();
        foreach (Feature feature in reread) feature.PostLoad();
        if (holder != null || reread.Length > 0) unit.Descriptor.Progression.Features.TurnOn();
        loaded.PostLoad(unit.Descriptor);
        loaded.TurnOn();
        if (change != null) change(unit);
        if (holder != null) RebindCombatSlice();
    }
}
