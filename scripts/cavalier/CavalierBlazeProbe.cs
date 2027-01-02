using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Controllers.Combat;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using TurnBased.Controllers;

// Cavalier Sprint 07B on the compiled product, in the world CavalierFlameProbe.cs builds. The genuine initiative, flat-footed, skill check,
// buff and attack events, the native Demoralize action and the product's Mounted Combat accounting run here. Stubbed besides that
// world's own stubs: the d20, line of sight, which unit rides which and walks,
// the speed penalties (named per case), the units' own blueprint and the setting that says turns are played, which the game reads before
// it says whether an ability takes a full round. BlazeOrderCalls names what the product's charge decision is told instead of asking the engine.
public static partial class CavalierChassisProbe
{
    static int blazeDie = 10;
    static readonly HashSet<object> blazeBlocked = new HashSet<object>();
    static object blazeDefense;
    static BlueprintAbilityResource blazeRoll, blazeReaction, blazeUse;
    static BlueprintBuff blazeRush, blazeWindow, blazePreference, blazeBuff, blazeShaken, blazeOwed, blazeCharge;
    static BlueprintFeature blazeRushFeature, blazeDauntingFeature, blazeFeature;
    static BlueprintAbility blazeAbility;

    public static bool BlazeRoll(ref int __result) { __result = blazeDie; return false; }
    public static bool BlazeFullRound(BlueprintAbility __instance, ref bool __result)
    {
        var turns = __instance.ComponentsArray.OfType<Kingmaker.Blueprints.TurnBasedModifiers.AbilityIsFullRoundInTurnBased>().FirstOrDefault();
        __result = turns != null ? turns.FullRoundIfTurnBased : __instance.IsStandardAction && (bool)Get(__instance, "m_IsFullRoundAction"); return false;
    }
    public static bool BlazeSight(UnitEntityData __instance, ref bool __result) { __result = !blazeBlocked.Contains(__instance); return false; }
    public static bool BlazeTerrain(UnitEntityData __instance, ref float __result) { if (!blazePenalty.TryGetValue(__instance, out __result)) __result = 1f; if (__instance.Descriptor.State.HasCondition(UnitCondition.DifficultTerrain)) __result *= 0.5f; return false; }
    // RuleSkillCheck.OnTrigger draws from the engine's random source: its own arithmetic with the probe's die, for the native Demoralize.
    static readonly List<UnitEntityData> blazeAsked = new List<UnitEntityData>();
    static RuleSkillCheck BlazeCheck(MechanicsContext context, RuleSkillCheck check)
    {
        blazeAsked.Add(check.Initiator);
        FlameField(check, "StatValue", check.Initiator.Stats.GetStat(check.StatType).ModifiedValue); FlameField(check, "D20", (RulebookEvent.RollEntry)blazeDie);
        return check;
    }
    public static bool BlazeRiddenBy(UnitEntityData mount, ref UnitEntityData __result) { __result = flameMount != null && ReferenceEquals(mount, flameMount) ? flameRider : null; return false; }
    static readonly HashSet<object> blazeWalking = new HashSet<object>();
    static readonly Dictionary<object, float> blazePenalty = new Dictionary<object, float>();

    // MountedCombatDefenseService.SetBuff: its refusal message reads an engine name, so its native add and remove are repeated here.
    static bool BlazeSetBuff(object service, UnitEntityData rider, BlueprintBuff blueprint, bool present, bool wanted, TimeSpan? duration)
    {
        if (present == wanted) return true;
        if (!wanted) { rider.Descriptor.Buffs.GetBuff(blueprint).Remove(); return true; }
        return rider.Descriptor.Buffs.AddBuff(blueprint, rider, duration) != null;
    }

    static void BlazeMount(UnitEntityData rider, UnitEntityData mount) { flameRider = rider; flameMount = mount; }
    static object FormatterServicesBlank(Type type) { return System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type); }
    static BlueprintBuff BlazeNew(string name)
    {
        BlueprintBuff buff = New<BlueprintBuff>(name);
        buff.ComponentsArray = new BlueprintComponent[0]; buff.Stacking = StackingType.Replace;
        return buff;
    }

    static void BlazeOpen(Assembly product)
    {
        FlameOpen(product); blazeOrderSeams.Clear();
        FlameStub(typeof(UnitEntityData).GetMethod("HasLOS", new[] { typeof(UnitEntityData) }), "BlazeSight");
        FlameStub(typeof(UnitEntityData).GetMethod("CalculateSpeedModifier", F), "BlazeTerrain");
        FlameStub(typeof(BlueprintAbility).GetProperty("IsFullRoundAction").GetGetMethod(), "BlazeFullRound");
        FlameSeam(typeof(Kingmaker.UnitLogic.Mechanics.Actions.Demoralize).GetMethod("RunAction"), 2);
        FlameStub(K("KingmakerMountedCombat.Integration.MountedPatchController").GetMethod("RiderOf", F), "BlazeRiddenBy");
        FlameField(K("KingmakerMountedCombat.Integration.CavalierMoverSpeed"), "Walks", new Func<UnitEntityData, bool>(unit => blazeWalking.Contains(unit)));
        FlameSeam(K("KingmakerMountedCombat.Integration.CavalierMoverSpeed").GetMethod("Follow", F), 1);
        FlameSeam(typeof(AttackOfOpportunityAttackBonus).GetMethod("OnEventAboutToTrigger", F), 1);
        FlameField(flameGame, "m_GameModes", new Stack<Kingmaker.GameModes.GameMode>());
        FlameField(flameGame.TurnBasedCombatController, "m_Units", new List<CombatController.TBUnitInfo>());
        object loader = FormatterServicesBlank(typeof(Game).GetField("m_SceneLoader", F).FieldType);
        FlameField(loader, "CurrentlyLoadedArea", New<Kingmaker.Blueprints.Area.BlueprintArea>("Field")); FlameField(flameGame, "m_SceneLoader", loader);

        Func<string, BlueprintFeature> only = level => (BlueprintFeature)((BlueprintFeatureBase[])Get(flameContent, level)).Single();
        blazeRushFeature = only("Level2"); blazeDauntingFeature = only("Level8"); blazeFeature = only("Level15");
        object initiative = blazeRushFeature.ComponentsArray[2], reaction = blazeDauntingFeature.ComponentsArray[2];
        blazeRush = (BlueprintBuff)Get(initiative, "Rush"); blazePreference = (BlueprintBuff)Get(reaction, "Preference");
        blazeAbility = (BlueprintAbility)blazeFeature.ComponentsArray.OfType<AddFacts>().Single().Facts.Single();
        blazeBuff = (BlueprintBuff)Get(blazeAbility.ComponentsArray[0], "Blaze");
        blazeRoll = (BlueprintAbilityResource)Get(initiative, "Use"); blazeReaction = (BlueprintAbilityResource)Get(reaction, "Use"); blazeUse = blazeAbility.ComponentsArray.OfType<AbilityResourceLogic>().Single().RequiredResource;
        blazeShaken = ((Kingmaker.UnitLogic.Mechanics.Actions.Demoralize)((Kingmaker.ElementsSystem.ActionList)Get(reaction, "Demoralize")).Actions.Single()).Buff;

        // The product's Mounted Combat accounting with its own state buffs; no rider here has that feat.
        Type blueprintsType = K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService");
        object blueprints = FormatterServicesBlank(blueprintsType);
        blazeOwed = BlazeNew("MountedCombatOwedBuff"); blazeWindow = BlazeNew("MountedCombatWindowBuff");
        FlameField(blueprints, "mountedCombatFeature", New<BlueprintFeature>("MountedCombat"));
        FlameField(blueprints, "mountedCombatSpentBuff", BlazeNew("MountedCombatSpentBuff")); FlameField(blueprints, "mountedCombatOwedBuff", blazeOwed); FlameField(blueprints, "mountedCombatWindowBuff", blazeWindow);
        Type defense = K("KingmakerMountedCombat.Integration.MountedCombatDefenseService");
        blazeDefense = FormatterServicesBlank(defense);
        FlameField(blazeDefense, "blueprints", blueprints);
        FlameField(blazeDefense, "restorationPending", new Func<bool>(() => false)); FlameField(blazeDefense, "logger", Recorder()); FlameField(blazeDefense, "Enabled", true);
        // Its world: no pair takes part in a turn.
        Type turnType = K("KingmakerMountedCombat.Integration.UnifiedMountedTurnCoordinator"); object turns = FormatterServicesBlank(turnType), world = FormatterServicesBlank(K("KingmakerMountedCombat.Integration.MountedWorldService"));
        FlameField(turns, "participants", Activator.CreateInstance(turnType.GetField("participants", F).FieldType)); FlameField(world, "UnifiedTurn", turns); FlameField(blazeDefense, "world", world);
        FlameField(defense, "Current", blazeDefense);
        FlameSeam(defense.GetMethod("Apply", F), 3);

        // The stock charge buff's own attack component (2.1.7b ChargeBuff: +2, not on attacks of opportunity).
        blazeCharge = BlazeNew("ChargeBuff");
        var stock = New<AttackOfOpportunityAttackBonus>("$Charge"); stock.NotAttackOfOpportunity = true; stock.AttackBonus = 1; stock.Value = new ContextValue { Value = 2 };
        blazeCharge.ComponentsArray = new BlueprintComponent[] { stock }; componentNames[stock] = "$Charge";
    }

    static UnitEntityData BlazeRider(bool inFight = true)
    {
        FlameReset(); blazeWalking.Clear(); blazePenalty.Clear(); blazeBlocked.Clear(); blazeDie = 10;
        ((IList)Get(flameGame.TurnBasedCombatController, "m_Units")).Clear(); FlameField(flameGame.TurnBasedCombatController, "m_HasSurpriseRound", false);
        UnitEntityData rider = FlameUnit("rider", false, 15, 100, 0);
        FlameFeature(rider, (BlueprintFeature)Get(flameGraph, "Challenge")); FlameFeature(rider, flameGlorious);
        FlameField(rider.Descriptor, "Blueprint", New<BlueprintUnit>("rider"));
        foreach (BlueprintFeature feature in new[] { blazeRushFeature, blazeDauntingFeature, blazeFeature }) FlameFeature(rider, feature);
        foreach (BlueprintAbilityResource use in new[] { blazeRoll, blazeReaction, blazeUse }) rider.Descriptor.Resources.Add(use, true);
        FlameField(flameGame.Player, "IsInCombat", inFight);
        if (!inFight) { FlameField(rider.CombatState, "m_InCombat", false); rider.CombatState.Prepared = false; }
        return rider;
    }
    // The native condition counter itself; its status icon needs the loaded library.
    static void BlazeCondition(UnitEntityData unit, UnitCondition condition, bool on) { ((sbyte[])Get(unit.Descriptor.State, "m_Conditions"))[(int)condition] = (sbyte)(on ? 1 : 0); }
    static bool BlazeHas(UnitEntityData unit, BlueprintAbilityResource use) { return unit.Descriptor.Resources.HasEnoughResource(use, 1); }
    static void BlazeFightEnds() { FlameField(flameGame.Player, "IsInCombat", false); EventBus.RaiseEvent<IPartyCombatHandler>(h => h.HandlePartyCombatStateChanged(false)); }
    static void BlazeJoins(UnitEntityData unit) { EventBus.RaiseEvent<IUnitCombatHandler>(h => h.HandleUnitJoinCombat(unit)); }
    static void BlazeFightBegins(UnitEntityData unit) { BlazeJoins(unit); FlameField(flameGame.Player, "IsInCombat", true); EventBus.RaiseEvent<IPartyCombatHandler>(h => h.HandlePartyCombatStateChanged(true)); }
    // A walk along a path of the unit's own, seen frame by frame as the engine moves it; no command event comes with it.
    static void BlazeWalk(UnitEntityData unit, float toFeet, bool stops = true)
    {
        blazeWalking.Add(unit); BlazeFollow(); FlameMove(unit, toFeet); BlazeFollow();
        if (stops) { blazeWalking.Remove(unit); BlazeFollow(); }
    }
    static int BlazeSpeed(UnitEntityData unit) { return unit.Stats.Speed.ModifiedValue; }
    static UnitEntityData BlazeRidden(UnitEntityData rider) { return (UnitEntityData)Invoke(K("KingmakerMountedCombat.Integration.MountedPatchController"), "MountOf", rider); }
    static void BlazeFollow() { Invoke(K("KingmakerMountedCombat.Integration.CavalierMoverSpeed"), "Reconcile"); }
    static RuleInitiativeRoll BlazeInitiative(UnitEntityData unit, int die, int bonus = 0, int? known = null)
    {
        blazeDie = die;
        var extra = unit.Stats.Initiative.AddModifier(bonus, (Fact)null, "probe", ModifierDescriptor.UntypedStackable);
        RuleInitiativeRoll rule = Rulebook.Trigger(new RuleInitiativeRoll(unit, known)); extra.Remove();
        unit.CombatState.Cooldown.Initiative = 3f;
        EventBus.RaiseEvent<IUnitInitiativeHandler>(h => h.HandleUnitRollsInitiative(rule));
        return rule;
    }
    static bool BlazeRushed(UnitEntityData unit) { return FlameBuff(unit, blazeRush) != null; }
    static bool BlazeFlat(UnitEntityData attacker, UnitEntityData target) { return Rulebook.Trigger(new RuleCheckTargetFlatFooted(attacker, target)).IsFlatFooted; }
    static T BlazeCommand<T>(UnitEntityData executor, bool end) where T : UnitCommand
    {
        var command = FlameBlank<T>(); FlameField(command, "Executor", executor);
        if (end) EventBus.RaiseEvent<IUnitCommandEndHandler>(h => h.HandleUnitCommandDidEnd(command)); else EventBus.RaiseEvent<IUnitCommandStartHandler>(h => h.HandleUnitCommandDidStart(command));
        return command;
    }

    public static int RunBlaze(Assembly product)
    {
        try
        {
            BlazeOpen(product);
            BlazeShape();
            BlazeBudget();
            BlazeInitiativeCases();
            BlazeDefenseCases();
            BlazeMoveCases();
            BlazeDauntingCases();
            BlazeTouchCases();
            BlazeGloryCases();
            BlazeTurnCases();
            BlazeChargeCases();
            BlazePersistenceCases();
            BlazeReloadedUses(); BlazeSubscriptionCases();
        }
        catch (Exception e) { Console.WriteLine(e); foreach (string fault in flameFaults) Console.WriteLine("    FAULT " + fault); throw; }
        finally { FlameField(K("KingmakerMountedCombat.Integration.MountedCombatDefenseService"), "Current", null); FlameClose(); }
        foreach (string fault in flameFaults) Console.WriteLine("    FAULT " + fault);
        Check(flameFaults.Count == 0, "no native rule, event or component faulted in the whole run");
        Console.WriteLine("  Blaze of Glory probe: PASS=" + passed + " FAIL=" + failures.Count);
        return failures.Count == 0 && passed > 0 ? 0 : 1;
    }

    static void BlazeShape()
    {
        Func<string, string> id = key => (string)Invoke(K("KingmakerMountedCombat.Domain.CavalierBlueprintIds"), "Guid", key);
        LevelEntry[] entries = ((BlueprintProgression)((IDictionary)Get(flameGraph, "Orders"))[Enum.Parse(K("KingmakerMountedCombat.Domain.CavalierOrder"), "Flame")]).LevelEntries;
        Check(entries.Select(e => e.Level).SequenceEqual(new[] { 1, 2, 8, 15 }) && ReferenceEquals(entries[1].Features.Single(), blazeRushFeature) && ReferenceEquals(entries[2].Features.Single(), blazeDauntingFeature) && ReferenceEquals(entries[3].Features.Single(), blazeFeature),
            "C07B the Flame progression grants Foolhardy Rush at 2, Daunting Success at 8 and Blaze of Glory at 15");
        var toggle = (BlueprintActivatableAbility)blazeDauntingFeature.ComponentsArray.OfType<AddFacts>().Single().Facts.Single();
        Check(blazeRushFeature.AssetGuid == id("Order.Flame.Ability2") && blazeDauntingFeature.AssetGuid == id("Order.Flame.Ability8") && blazeFeature.AssetGuid == id("Order.Flame.Ability15") &&
            blazeRoll.AssetGuid == id("Order.Flame.RushUse") && blazeReaction.AssetGuid == id("Order.Flame.DauntingUse") && blazeUse.AssetGuid == id("Order.Flame.BlazeUse") &&
            blazeRush.AssetGuid == id("Order.Flame.RushBuff") && toggle.AssetGuid == id("Order.Flame.DauntingToggle") && blazePreference.AssetGuid == id("Order.Flame.DauntingBuff") && blazeAbility.AssetGuid == id("Order.Flame.BlazeAbility") && blazeBuff.AssetGuid == id("Order.Flame.BlazeBuff"),
            "C07B every blueprint carries its own stable identity");
        Check(!toggle.IsOnByDefault && toggle.ActivateImmediately && toggle.DeactivateImmediately && !toggle.OnlyInCombat && !toggle.DeactivateIfCombatEnded && toggle.Group == ActivatableAbilityGroup.None && ReferenceEquals(toggle.Buff, blazePreference) && blazePreference.IsHiddenInUI,
            "C07B-2 the automatic reaction is a free toggle, off by default, kept outside combat");
        Check(blazeAbility.ActionType == UnitCommand.CommandType.Standard && blazeAbility.CanTargetSelf && !blazeAbility.CanTargetEnemies && !blazeAbility.CanTargetFriends && blazeAbility.ComponentsArray.Length == 3, "C07B-3 Blaze of Glory is a native standard action on oneself");
        foreach (BlueprintFeature feature in new[] { blazeRushFeature, blazeDauntingFeature, blazeFeature })
            Check(feature.ComponentsArray[0] is AddAbilityResources && feature.ComponentsArray[1].GetType().Name == "CavalierCombatUse" && ReferenceEquals(((AddAbilityResources)feature.ComponentsArray[0]).Resource, Get(feature.ComponentsArray[1], "Resource")) &&
                ((AddAbilityResources)feature.ComponentsArray[0]).Resource.GetMaxAmount(BlazeRider().Descriptor) == 1, "C07B " + names[feature] + " holds one native use, renewed as Order of the Lion's For the King");
        FlamePresented(blazeRushFeature, blazeDauntingFeature, blazeFeature, blazeRush, toggle, blazePreference, blazeAbility, blazeBuff);
        Check(!((List<string>)Get(flameGraph, "Warnings")).Any(w => w.IndexOf("Flame", StringComparison.Ordinal) >= 0 || w.IndexOf("Rush", StringComparison.Ordinal) >= 0 || w.IndexOf("Glor", StringComparison.Ordinal) >= 0 || w.IndexOf("Daunting", StringComparison.Ordinal) >= 0), "the order registers without a warning");
    }

    // The shared immediate-action rule for every combination of its inputs, in the compiled product.
    static void BlazeBudget()
    {
        Type policy = K("KingmakerMountedCombat.Domain.MountedCombatDefensePolicy"), stateType = K("KingmakerMountedCombat.Domain.MountedCombatDefenseState");
        bool right = true; int rows = 0;
        for (int bits = 0; bits < 128; bits++)
        {
            Func<int, bool> on = bit => (bits & (1 << bit)) != 0;
            bool act = on(0), turnBased = on(1), own = on(2), swift = on(3), owed = on(4);
            object state = Activator.CreateInstance(stateType); FlameField(state, "Owed", owed); FlameField(state, "Spent", on(5)); FlameField(state, "Window", on(6));
            object[] args = { act, turnBased, own, swift, state, null };
            string refusal = policy.GetMethod("EvaluateImmediate", F).Invoke(null, args).ToString(), commitment = args[5].ToString();
            string expected = !act ? "RiderCannotAct" : owed || on(6) ? "SwiftOwed" : turnBased && !own ? "None" : !swift ? "SwiftUnavailable" : "None";
            string cost = expected != "None" ? "None" : !turnBased ? "RealTimeWindow" : own ? "SpendCurrentSwift" : "BorrowNextSwift";
            object done = policy.GetMethod("CommitImmediate", F).Invoke(null, new[] { state, args[5] }), after = Get(done, "State");
            right &= refusal == expected && commitment == cost && (bool)Get(done, "ChargeSwift") == (cost == "SpendCurrentSwift" || cost == "RealTimeWindow") &&
                (bool)Get(after, "Owed") == (owed || cost == "BorrowNextSwift") && (bool)Get(after, "Spent") == on(5) && (bool)Get(after, "Window") == (on(6) || cost == "RealTimeWindow");
            rows++;
        }
        Check(right && rows == 128, "C07B-2 the immediate action: 128 combinations cost this turn's swift, the next one or a real-time window that the next turn pays; a running window blocks like a debt, and the turn-based use of the Mounted Combat feat is never touched");
    }

    static void BlazeInitiativeCases()
    {
        UnitEntityData rider = BlazeRider(); RuleInitiativeRoll rule = BlazeInitiative(rider, 10, 20);
        Check(rule.Result == 30 && !BlazeRushed(rider), "C07B-1 a natural 10 with a total of 30 gives nothing");
        rider = BlazeRider(); rule = BlazeInitiative(rider, 11, -5);
        Check(rule.Result == 6 && BlazeRushed(rider), "C07B-1 a natural 11 with a total of 6 gives the Rush");
        rider = BlazeRider(); BlazeInitiative(rider, 10); BlazeJoins(rider); BlazeInitiative(rider, 20);
        Check(!BlazeRushed(rider), "C07B-1 only the first roll of a fight counts (a unit that falls and rejoins rolls again in real time)");
        rider = BlazeRider(); rule = BlazeInitiative(rider, 20, 0, 18);
        Check(rule.IsOverriden && !BlazeRushed(rider), "C07B-1 a repeated known result (a turn-based rejoin) rolls no die for him");
        rider = BlazeRider(); rule = BlazeInitiative(rider, 20); FlameBuff(rider, blazeRush).Remove(); EventBus.RaiseEvent<IUnitInitiativeHandler>(h => h.HandleUnitRollsInitiative(rule));
        BlazeInitiative(FlameUnit("late", true, 0, 10, 10), 20); FlameModeSwitch(true); FlameModeSwitch(false); EventBus.RaiseEvent<IPartyCombatHandler>(h => h.HandlePartyCombatStateChanged(true));
        Check(!BlazeRushed(rider), "C07B-1 a repeated callback, a new enemy's roll, a mode change and the party-entered-combat event start nothing");
        rider.Descriptor.State.LifeState = UnitLifeState.Dead; rider.Descriptor.Buffs.Tick(); rider.Descriptor.State.LifeState = UnitLifeState.Conscious; BlazeJoins(rider); BlazeInitiative(rider, 20);
        Check(!BlazeHas(rider, blazeRoll) && !BlazeRushed(rider), "C07B-1 a cavalier who died and was raised in the same fight does not start again");
        BlazeFightEnds(); BlazeFightBegins(rider); BlazeInitiative(rider, 11);
        Check(BlazeRushed(rider), "C07B-1 the next fight's first roll counts again");
        BlazeFightEnds(); bool cleared = !BlazeRushed(rider) && BlazeSpeed(rider) == 30; BlazeFightBegins(rider); BlazeInitiative(rider, 10);
        Check(cleared && !BlazeRushed(rider) && BlazeFlat(FlameUnit("foe", true, 0, 10, 10), rider), "C07B-1 a fight that ends before the Rush is used takes it along: a natural 10 seconds later starts flat-footed and slow");
        // A cavalier inactive while the fight ends (a dual companion switched out) hears nothing of it.
        rider = BlazeRider(); BlazeInitiative(rider, 20); foreach (BlueprintAbilityResource use in new[] { blazeReaction, blazeUse }) rider.Descriptor.Resources.Spend(use, 1);
        var silent = rider.Descriptor.Progression.Features.RawFacts.Where(f => f.IsTurnedOn).Concat(rider.Descriptor.Buffs.RawFacts).ToArray(); foreach (Fact fact in silent) fact.TurnOff(false);
        BlazeFightEnds(); foreach (Fact fact in silent) fact.TurnOn(); bool stale = !BlazeHas(rider, blazeRoll) && BlazeRushed(rider); BlazeFightBegins(rider);
        Check(stale && BlazeHas(rider, blazeRoll) && BlazeHas(rider, blazeReaction) && BlazeHas(rider, blazeUse), "C07B a fight whose end he never heard of still renews all three uses when he joins the next one first");
        BlazeInitiative(rider, 10); Check(!BlazeRushed(rider), "C07B-1 and its first roll, a natural 10, ends the Rush left from the earlier fight");
        rider = BlazeRider(); BlazeInitiative(rider, 20); BlazeJoins(rider); BlazeInitiative(rider, 20);
        Check(!BlazeHas(rider, blazeRoll), "C07B a late or repeated join while the party fights renews nothing");
    }

    static void BlazeDefenseCases()
    {
        UnitEntityData rider = BlazeRider(), foe = FlameUnit("foe", true, 0, 10, 10);
        BlazeInitiative(rider, 10);
        Check(BlazeFlat(foe, rider), "C07B-1 control: without the Rush he is flat-footed while he waits to act");
        rider = BlazeRider(); foe = FlameUnit("foe", true, 0, 10, 10); BlazeInitiative(rider, 11);
        Check(!BlazeFlat(foe, rider) && BlazeFlat(rider, foe) == false, "C07B-1 with it he is not");
        foe.CombatState.Cooldown.Initiative = 3f;
        Check(BlazeFlat(rider, foe), "C07B-1 a waiting foe still is");
        foreach (string cause in new[] { "an attacker he has not noticed", "total concealment", "stunned", "helpless", "a lost Dexterity bonus", "a rule that forces it", "surprised" })
        {
            rider = BlazeRider(); foe = FlameUnit("foe", true, 0, 10, 10); BlazeInitiative(rider, 20);
            bool before = BlazeFlat(foe, rider);
            switch (cause)
            {
                case "an attacker he has not noticed": rider.Memory.Remove(foe); break;
                case "total concealment": flameConcealed = true; break;
                case "stunned": BlazeCondition(rider, UnitCondition.Stunned, true); break;
                case "helpless": rider.Descriptor.State.LifeState = UnitLifeState.Unconscious; break;
                case "a lost Dexterity bonus": BlazeCondition(rider, UnitCondition.LoseDexterityToAC, true); break;
                case "surprised":
                    var info = FlameBlank<CombatController.TBUnitInfo>(); info.Unit = rider; info.Surprised = true; ((IList)Get(flameGame.TurnBasedCombatController, "m_Units")).Add(info);
                    flameTurnBased = true; FlameField(flameGame.TurnBasedCombatController, "m_HasSurpriseRound", true); break;
            }
            var check = new RuleCheckTargetFlatFooted(foe, rider); if (cause == "a rule that forces it") check.ForceFlatFooted = true;
            Check(!before && Rulebook.Trigger(check).IsFlatFooted, "C07B-1 still flat-footed for " + cause);
        }
        // It ends with the first action.
        rider = BlazeRider(); foe = FlameUnit("foe", true, 0, 10, 10); BlazeInitiative(rider, 20); BlazeCommand<UnitAttackOfOpportunity>(rider, false);
        bool afterReaction = BlazeFlat(foe, rider); BlazeCommand<UnitAttack>(rider, false);
        Check(!afterReaction && BlazeFlat(foe, rider), "C07B-1 real time: an attack of opportunity is not his first action; his first command ends the defense");
        rider = BlazeRider(); foe = FlameUnit("foe", true, 0, 10, 10); FlameModeSwitch(true); BlazeInitiative(rider, 20); FlameTurn(foe); bool waiting = BlazeFlat(foe, rider); FlameTurn(rider);
        Check(!waiting && BlazeFlat(foe, rider), "C07B-1 turn-based: it holds through the others' turns and ends when his first turn begins");
        rider = BlazeRider(); foe = FlameUnit("foe", true, 0, 10, 10); BlazeInitiative(rider, 20); FlameTime(6);
        Check(!BlazeRushed(rider) && BlazeFlat(foe, rider), "C07B-1 real time: the Rush is gone after six seconds");
    }

    static void BlazeMoveCases()
    {
        UnitEntityData rider = BlazeRider(); BlazeInitiative(rider, 11);
        Check(BlazeSpeed(rider) == 40, "C07B-1 on foot: 40 feet instead of 30 for the first move");
        BlazeCommand<UnitAttack>(rider, false); BlazeFollow(); bool still = BlazeSpeed(rider) == 40; BlazeWalk(rider, 12, false); bool midway = BlazeSpeed(rider) == 40; BlazeWalk(rider, 25);
        Check(still && midway && BlazeSpeed(rider) == 30 && !BlazeRushed(rider), "C07B-1 an action without movement keeps it, it lasts the whole first move and ends with it");
        // A push is not his move.
        rider = BlazeRider(); BlazeInitiative(rider, 11); BlazeFollow(); FlameMove(rider, 10); BlazeFollow(); BlazeCommand<UnitUseAbility>(rider, false); BlazeFollow();
        Check(BlazeSpeed(rider) == 40, "C07B-1 pushed 10 feet, then a swift action on the spot: the first move is still to come");
        BlazeWalk(rider, 30); Check(BlazeSpeed(rider) == 30, "C07B-1 and is used up when he walks");
        // Movement he does not choose: the marks the engine sets for flight from fear and for confusion (its own part retains control).
        foreach (bool turnBased in new[] { false, true })
            foreach (string cause in new[] { "fear", "confusion" })
            {
                string at = "C07B-1 " + cause + (turnBased ? ", turn-based: " : ", real time: ");
                UnitEntityData enemy; Action<UnitEntityData, bool> seize = (unit, on) =>
                {
                    if (cause == "fear") unit.Descriptor.State.IsPanicked = on;
                    else if (on) unit.Ensure<Kingmaker.UnitLogic.Parts.UnitPartConfusion>().RetainControl(); else unit.Get<Kingmaker.UnitLogic.Parts.UnitPartConfusion>().ReleaseControl();
                };
                rider = BlazeRider(); enemy = FlameUnit("foe", true, 0, 10, 10); if (turnBased) { FlameModeSwitch(true); FlameTurn(enemy); } BlazeInitiative(rider, 11);
                seize(rider, true); if (turnBased) FlameTurn(rider);
                BlazeFollow(); bool ordinary = BlazeSpeed(rider) == 30; BlazeCommand<UnitMoveTo>(rider, false); BlazeWalk(rider, 12, false); ordinary &= BlazeSpeed(rider) == 30; BlazeWalk(rider, 25);
                Check(ordinary && BlazeSpeed(rider) == 30 && BlazeRushed(rider) && (turnBased || !BlazeFlat(enemy, rider)), at + "he is moved at his ordinary 30 feet, and the Rush is not used up");
                seize(rider, false); BlazeFollow(); bool back = BlazeSpeed(rider) == 40; BlazeWalk(rider, 35, false); back &= BlazeSpeed(rider) == 40; BlazeWalk(rider, 45); bool over = BlazeSpeed(rider) == 30; BlazeWalk(rider, 60, false);
                Check(back && over && BlazeSpeed(rider) == 30, at + "recovered in time, his first own move has 40 feet and the next one 30");
                // The deadline runs on; Blaze of Glory is no matter of the first move.
                rider = BlazeRider(); enemy = FlameUnit("foe", true, 0, 10, 10); if (turnBased) { FlameModeSwitch(true); FlameTurn(enemy); } BlazeInitiative(rider, 11); rider.Stats.Charisma.BaseValue = 20; BlazeCast(rider);
                bool both = BlazeSpeed(rider) == 50; seize(rider, true); BlazeFollow(); bool blaze = BlazeSpeed(rider) == 40; BlazeWalk(rider, 25);
                if (turnBased) { TurnController turn = FlameTurn(rider); FlameFinish(turn, TurnController.TurnStatus.Ended); FlameTurn(enemy); } else FlameTime(6);
                seize(rider, false); BlazeFollow();
                Check(both && blaze && BlazeSpeed(rider) == 40 && !BlazeRushed(rider), at + "Blaze keeps its own 10 feet; the Rush ends at its deadline although he never moved by choice");
                // A fresh rider starts in real time: each case below sets its mode again and shows it by the window itself, which in
                // turn-based play must also have entered his turn.
                Func<bool, bool> window = entered => { object rush = FlamePart(rider, blazeRush); return rush != null && (bool)Get(rush, "TurnBased") == turnBased && (bool)Get(rush, "Entered") == (turnBased && entered); };
                Action mode = () => { enemy = FlameUnit("foe", true, 0, 10, 10); if (turnBased) { FlameModeSwitch(true); FlameTurn(enemy); } };
                // Seized in the middle of his first move: that move is over.
                rider = BlazeRider(); mode(); BlazeInitiative(rider, 11); bool waits = window(false); if (turnBased) FlameTurn(rider); bool runs = window(true);
                BlazeWalk(rider, 12, false); bool fast = BlazeSpeed(rider) == 40; seize(rider, true); BlazeFollow(); bool halted = BlazeSpeed(rider) == 30; seize(rider, false); blazeWalking.Clear(); BlazeFollow();
                Check(waits && runs && fast && halted && BlazeSpeed(rider) == 30, at + "a first move it breaks off is used");
                // Mounted: either of the two.
                foreach (bool onMount in new[] { true, false })
                {
                    rider = BlazeRider(); UnitEntityData horse = FlameUnit("mount", false, 0, 30, 0); BlazeMount(rider, horse); mode(); BlazeInitiative(rider, 11); waits = window(false);
                    seize(onMount ? horse : rider, true); if (turnBased) { FlameTurn(rider); EventBus.RaiseEvent<ITurnBasedModeHandler>(h => h.HandleTurnStarted(horse)); } runs = window(true);
                    BlazeFollow(); bool plain = BlazeSpeed(horse) == 30; BlazeWalk(horse, 12, false); plain &= BlazeSpeed(horse) == 30; BlazeWalk(horse, 25); plain &= BlazeSpeed(horse) == 30 && window(true); seize(onMount ? horse : rider, false); BlazeFollow();
                    bool regained = BlazeSpeed(horse) == 40; BlazeWalk(horse, 35, false); regained &= BlazeSpeed(horse) == 40; BlazeWalk(horse, 45); regained &= BlazeSpeed(horse) == 30;
                    Check(waits && runs && plain && regained, at + "the " + (onMount ? "mount" : "rider") + " seized while riding: the mount moves at 30 feet, and after recovery its first move has 40 and the next one 30");
                }
            }
        // Mounted. The walk of BlazeWalk raises no command event, as a delegated approach that the pair stops silently at striking distance.
        rider = BlazeRider(); UnitEntityData mount = FlameUnit("mount", false, 0, 30, 0), foe = FlameUnit("foe", true, 0, 10, 10); mount.Stats.Speed.BaseValue = 50; BlazeMount(rider, mount); BlazeInitiative(rider, 11);
        Check(BlazeSpeed(mount) == 60 && BlazeSpeed(rider) == 30, "C07B-1 mounted: the mount gets it, once, and the rider does not");
        BlazeWalk(foe, 20); bool kept = BlazeSpeed(mount) == 60; BlazeWalk(mount, 40); bool spent = BlazeSpeed(mount) == 50 && BlazeRushed(rider); BlazeWalk(mount, 80, false);
        Check(kept && spent && BlazeSpeed(mount) == 50, "C07B-1 mounted: the mount's approach uses it up although no command event tells of it, and a second move in the same turn is at 50 feet; a foe's walk does nothing; the defense stays until the rider acts");
        BlazeCommand<UnitAttack>(rider, false); Check(!BlazeRushed(rider), "C07B-1 nothing is left after the first move and the first action");
        rider = BlazeRider(); mount = FlameUnit("mount", false, 0, 30, 0); BlazeMount(rider, mount); BlazeInitiative(rider, 11); BlazeMount(null, null); BlazeFollow();
        Check(BlazeSpeed(mount) == 30 && BlazeSpeed(rider) == 40, "C07B-1 dismounting first moves the bonus to the unit that now moves");
        rider = BlazeRider(); mount = FlameUnit("mount", false, 0, 30, 0); BlazeMount(rider, mount); BlazeInitiative(rider, 11); BlazeWalk(mount, 25, false); BlazeMount(null, null); BlazeFollow();
        Check(BlazeSpeed(mount) == 30 && BlazeSpeed(rider) == 30, "C07B-1 dismounting in the middle of the first move gives no second one on foot");
        rider = BlazeRider(); foe = FlameUnit("foe", true, 0, 10, 10); FlameModeSwitch(true); BlazeInitiative(rider, 11); FlameTurn(foe); TurnController own = FlameTurn(rider); bool during = BlazeSpeed(rider) == 40;
        FlameFinish(own, TurnController.TurnStatus.Ended); FlameTurn(foe);
        Check(during && BlazeSpeed(rider) == 30 && !BlazeRushed(rider), "C07B-1 turn-based: unused, it ends with his first turn");
        rider = BlazeRider(); BlazeInitiative(rider, 11); FlameTime(6); Check(BlazeSpeed(rider) == 30, "C07B-1 real time: unused, it ends after six seconds");
        // The views' own walking test is replaced above; its production form reads the engine's path follower.
        Check(HarmonyLib.PatchProcessor.GetOriginalInstructions(K("KingmakerMountedCombat.CompositionRoot").GetMethod("UpdateCore", F)).Any(i => i.operand is MethodInfo && ((MethodInfo)i.operand).Name == "Reconcile" && ((MethodInfo)i.operand).DeclaringType.Name == "CavalierMoverSpeed"),
            "C07B-1 the product follows the mover in its ordinary frame update");
    }

    static int BlazeCooldown(UnitEntityData unit) { return (int)unit.CombatState.Cooldown.SwiftAction; }
    static bool BlazeShakenBy(UnitEntityData unit) { return FlameBuff(unit, blazeShaken) != null; }
    static void BlazeCritical(UnitEntityData attacker, UnitEntityData target, bool confirmed = true, bool hit = true, bool melee = true)
    {
        blazeDie = 20;
        var roll = FlameBlank<RuleAttackRoll>(); FlameField(roll, "Initiator", attacker); FlameField(roll, "Target", target); FlameField(roll, "IsCriticalConfirmed", confirmed); roll.SetFake(hit ? AttackResult.CriticalHit : AttackResult.MirrorImage);
        var rule = FlameBlank<RuleAttackWithWeapon>(); FlameField(rule, "Initiator", attacker); FlameField(rule, "Target", target); FlameField(rule, "Weapon", FlameWeapon(melee)); FlameField(rule, "AttackRoll", roll);
        RulebookEventBus.OnEventDidTrigger(rule);
    }
    // A touch spell's delivery: a roll of its own, or the roll of the weapon attack that carries it, found by the engine's touch delivery.
    static void BlazeTouch(UnitEntityData caster, UnitEntityData target, bool confirmed, bool melee, RuleAttackWithWeapon carrier = null, int damage = 0, bool shot = false)
    {
        blazeDie = 20;
        var roll = FlameBlank<RuleAttackRoll>(); FlameField(roll, "Initiator", caster); FlameField(roll, "Target", target); FlameField(roll, "IsCriticalConfirmed", confirmed); roll.SetFake(confirmed ? AttackResult.CriticalHit : AttackResult.Hit);
        var stats = FlameBlank<RuleCalculateWeaponStats>(); FlameField(stats, "Weapon", FlameWeapon(melee)); FlameField(roll, "WeaponStats", stats);
        var ability = New<BlueprintAbility>("Touch"); var effect = New<AbilityEffectRunAction>("$Touch"); effect.Actions = FlameOnePoint(damage); ability.ComponentsArray = new BlueprintComponent[] { effect };
        AbilityExecutionContext context = FlameContext(caster, ability);
        var delivered = new AbilityDeliveryTarget(new Kingmaker.Utility.TargetWrapper(target)) { AttackRoll = roll };
        if (carrier != null)
        {
            var around = new RulebookEventContext(); around.PushEvent(carrier); FlameField(context, "RulebookContext", around);
            IEnumerator<AbilityDeliveryTarget> deliver = New<AbilityDeliverTouch>("$Deliver").Deliver(context, new Kingmaker.Utility.TargetWrapper(target));
            if (!deliver.MoveNext() || !ReferenceEquals(deliver.Current.AttackRoll, carrier.AttackRoll)) throw new InvalidOperationException("the engine did not use the carrying attack's roll");
            delivered = deliver.Current;
        }
        if (shot) delivered.Projectile = FlameBlank<Kingmaker.Controllers.Projectiles.Projectile>();
        FlameApply(context, delivered, effect, null);
    }
    static void BlazeTouchCases()
    {
        Check(AttackType.Touch.IsMelee() && !AttackType.RangedTouch.IsMelee(), "C07B-2 the engine counts a touch attack as melee and a ranged touch attack as ranged");
        UnitEntityData near, other, rider = BlazeDaring(out near, out other); blazeAsked.Clear(); BlazeTouch(rider, near, true, true);
        Check(blazeAsked.Count == 2 && blazeAsked.All(unit => ReferenceEquals(unit, rider)) && BlazeShakenBy(near) && BlazeShakenBy(other) && BlazeCooldown(rider) == 6 && !BlazeHas(rider, blazeReaction), "C07B-2 a touch spell's confirmed critical: one attempt on each of two foes for one immediate action and the one use");
        rider.CombatState.Cooldown.SwiftAction = 0f; rider.Descriptor.Buffs.RemoveFact(blazeWindow); BlazeTouch(rider, near, true, true); BlazeCritical(rider, near);
        Check(blazeAsked.Count == 2 && BlazeCooldown(rider) == 0, "C07B-2 a second one, by touch or by weapon, does nothing more in that fight");
        foreach (string shape in new[] { "unconfirmed touch", "ranged touch", "touch attack shot as a projectile", "touch of an ally", "touch carried by a weapon attack, on its own" })
        {
            rider = BlazeDaring(out near, out other); blazeAsked.Clear(); UnitEntityData caster = shape.EndsWith("ally") ? FlameUnit("assist", false, 0, 30, 0) : rider;
            BlazeTouch(caster, near, shape != "unconfirmed touch", shape != "ranged touch", shape.Contains("carried") ? BlazeCarrier(rider, near) : null, 0, shape.Contains("projectile"));
            Check(blazeAsked.Count == 0 && BlazeCooldown(rider) == 0 && BlazeHas(rider, blazeReaction), "C07B-2 " + shape + ": nothing is asked or spent");
        }
        rider = BlazeDaring(out near, out other); blazeAsked.Clear(); RuleAttackWithWeapon carrier = BlazeCarrier(rider, near);
        RulebookEventBus.OnEventDidTrigger(carrier); BlazeTouch(rider, near, true, true, carrier);
        Check(blazeAsked.Count == 2 && BlazeCooldown(rider) == 6 && !BlazeHas(rider, blazeReaction), "C07B-2 a weapon critical that carries a touch asks each foe once and pays once");
        rider = BlazeDaring(out near, out other); blazeAsked.Clear(); carrier = BlazeCarrier(rider, near); rider.CombatState.Cooldown.SwiftAction = 3f; RulebookEventBus.OnEventDidTrigger(carrier);
        rider.CombatState.Cooldown.SwiftAction = 0f; BlazeTouch(rider, near, true, true, carrier);
        Check(blazeAsked.Count == 0 && BlazeHas(rider, blazeReaction), "C07B-2 when that attack could not be paid for, its touch afterwards is no second chance");
        // Turn-based, off his turn.
        rider = BlazeDaring(out near, out other); blazeAsked.Clear(); FlameModeSwitch(true); FlameTurn(near); BlazeTouch(rider, near, true, true);
        Check(blazeAsked.Count == 2 && FlameBuff(rider, blazeOwed) != null, "C07B-2 turn-based, another unit's turn: a touch critical borrows the next swift action");
        // The touch that also fells the mark.
        rider = BlazeDaring(out near, out other); FlameOpener(rider, near); near.Descriptor.Damage = 9; blazeAsked.Clear(); BlazeTouch(rider, near, true, true, null, 1);
        Check(near.HPLeft <= 0 && blazeAsked.Count == 1 && BlazeShakenBy(other) && !BlazeShakenBy(near) && FlameOffered(rider) && FlameMayTake(rider, other) && rider.CombatState.HasCooldownForCommand(UnitCommand.CommandType.Swift),
            "C07B-2 a touch critical that also fells the mark: its damage comes first, the standing foe alone is asked, the challenge is offered and must wait for the spent swift action");
    }
    static RuleAttackWithWeapon BlazeCarrier(UnitEntityData rider, UnitEntityData target)
    {
        var carrier = FlameBlank<RuleAttackWithWeapon>(); var roll = FlameBlank<RuleAttackRoll>(); var stats = FlameBlank<RuleCalculateWeaponStats>();
        FlameField(stats, "Weapon", FlameWeapon(true)); FlameField(roll, "WeaponStats", stats); FlameField(roll, "Initiator", rider); FlameField(roll, "Target", target); FlameField(roll, "IsCriticalConfirmed", true); roll.SetFake(AttackResult.CriticalHit);
        FlameField(carrier, "Initiator", rider); FlameField(carrier, "Target", target); FlameField(carrier, "Weapon", FlameWeapon(true)); FlameField(carrier, "AttackRoll", roll); roll.RuleAttackWithWeapon = carrier;
        return carrier;
    }
    static UnitEntityData BlazeDaring(out UnitEntityData near, out UnitEntityData other)
    {
        UnitEntityData rider = BlazeRider(); near = FlameUnit("near", true, 0, 10, 5); other = FlameUnit("other", true, 0, 10, 15);
        rider.Descriptor.Buffs.AddBuff(blazePreference, rider, null);
        return rider;
    }
    static void BlazeDauntingCases()
    {
        UnitEntityData near, other, rider = BlazeDaring(out near, out other);
        UnitEntityData far = FlameUnit("far", true, 0, 10, 16), blind = FlameUnit("blind", true, 0, 10, 10), blocked = FlameUnit("blocked", true, 0, 10, 10), ally = FlameUnit("ally", false, 0, 10, 10);
        BlazeCondition(blind, UnitCondition.Blindness, true); blazeBlocked.Add(blocked);
        BlazeCritical(rider, near);
        Check(BlazeShakenBy(near) && BlazeShakenBy(other) && BlazeCooldown(rider) == 6, "C07B-2 real time: one critical hit demoralizes each of two foes for one swift cooldown");
        Check(!BlazeShakenBy(far) && !BlazeShakenBy(blind) && !BlazeShakenBy(blocked) && !BlazeShakenBy(ally), "C07B-2 not one 16 feet away, blinded, without line of sight, or an ally");
        FlameBuff(near, blazeShaken).Remove(); rider.CombatState.Cooldown.SwiftAction = 0; BlazeCritical(rider, near);
        Check(!BlazeShakenBy(near) && BlazeCooldown(rider) == 0, "C07B-2 once per combat: the next critical hit neither demoralizes nor spends anything");
        BlazeFightEnds(); BlazeFightBegins(rider); FlameTime(6); BlazeCritical(rider, near); Check(BlazeShakenBy(near), "C07B-2 and again in the next fight");
        rider = BlazeDaring(out near, out other); rider.Descriptor.Buffs.GetBuff(blazePreference).Remove(); BlazeCritical(rider, near);
        Check(!BlazeShakenBy(near) && BlazeCooldown(rider) == 0 && BlazeHas(rider, blazeReaction), "C07B-2 with the toggle off nothing happens and nothing is used up");
        foreach (string shape in new[] { "an unconfirmed critical", "a critical absorbed by a mirror image", "a ranged critical", "the mount's critical" })
        {
            rider = BlazeDaring(out near, out other); UnitEntityData mount = FlameUnit("mount", false, 0, 30, 0); BlazeMount(rider, mount);
            BlazeCritical(shape == "the mount's critical" ? mount : rider, near, shape != "an unconfirmed critical", shape != "a critical absorbed by a mirror image", shape != "a ranged critical");
            Check(!BlazeShakenBy(near) && BlazeCooldown(rider) == 0, "C07B-2 " + shape + " does nothing");
        }
        rider = BlazeDaring(out near, out other); FlameMove(near, 60); FlameMove(other, 60); BlazeCritical(rider, near);
        Check(BlazeCooldown(rider) == 0 && BlazeHas(rider, blazeReaction), "C07B-2 without a foe in range nothing is spent or used up");
        rider = BlazeDaring(out near, out other); rider.CombatState.Cooldown.SwiftAction = 3f; BlazeCritical(rider, near); bool none = !BlazeShakenBy(near); rider.CombatState.Cooldown.SwiftAction = 0f; BlazeCritical(rider, near);
        Check(none && BlazeShakenBy(near), "C07B-2 without a swift action there is no attempt, and the use is kept for a later critical hit");
        rider = BlazeDaring(out near, out other); blazeDie = 1; var weak = rider.Stats.CheckIntimidate.AddModifier(-40, (Fact)null, "probe", ModifierDescriptor.UntypedStackable); BlazeCritical(rider, near); weak.Remove();
        Check(!BlazeShakenBy(near) && !BlazeShakenBy(other) && BlazeCooldown(rider) == 6, "C07B-2 each attempt is the native check: a failed one leaves the foe alone and the action spent");
        rider = BlazeDaring(out near, out other); var immune = new BlazeImmunity { Unit = near }; EventBus.Subscribe(immune); BlazeCritical(rider, near); EventBus.Unsubscribe(immune);
        Check(immune.Asked == 1 && !BlazeShakenBy(near) && BlazeShakenBy(other), "C07B-2 the native buff rule keeps a foe's immunity; the others are unaffected");
        // Turn-based: his own turn's swift, or the next one off his turn.
        rider = BlazeDaring(out near, out other); FlameModeSwitch(true); FlameTurn(rider); BlazeCritical(rider, near);
        Check(BlazeShakenBy(near) && BlazeCooldown(rider) == 6 && FlameBuff(rider, blazeOwed) == null, "C07B-2 turn-based, his own turn: this turn's swift action");
        rider = BlazeDaring(out near, out other); FlameModeSwitch(true); rider.CombatState.Cooldown.SwiftAction = 6f; FlameTurn(near); BlazeCritical(rider, near);
        Check(BlazeShakenBy(near) && FlameBuff(rider, blazeOwed) != null, "C07B-2 turn-based, another unit's turn: it borrows the next swift action, though the last turn's was used");
        rider.CombatState.Cooldown.SwiftAction = 0f; FlameTurn(rider); InvokeOn(blazeDefense, "HandleNewCombatRound", rider);
        Check(BlazeCooldown(rider) == 6 && FlameBuff(rider, blazeOwed) == null, "C07B-2 the debt is charged to that next turn by the Mounted Combat accounting");
        rider = BlazeDaring(out near, out other); FlameModeSwitch(true); FlameTurn(near); rider.Descriptor.Buffs.AddBuff(blazeOwed, rider, null); BlazeCritical(rider, near);
        Check(!BlazeShakenBy(near), "C07B-2 a swift action already borrowed (a Mounted Combat check) cannot be borrowed twice");
        // A real-time reaction, then an immediate switch to turn-based play: native clears the cooldown at his turn, the shared
        // accounting charges the running window again.
        rider = BlazeDaring(out near, out other); FlameOpener(rider, near); FlameHit(rider, near, 30); BlazeCritical(rider, near); FlameLife(near);
        bool paid = BlazeCooldown(rider) == 6 && FlameOffered(rider); FlameClock(1); FlameModeSwitch(true); FlameTurn(other); FlameClock(1);
        rider.CombatState.Cooldown.SwiftAction = 0f; InvokeOn(blazeDefense, "HandleNewCombatRound", rider);
        Check(paid && BlazeShakenBy(other) && BlazeCooldown(rider) == 6 && rider.CombatState.HasCooldownForCommand(UnitCommand.CommandType.Swift),
            "C07B-2 real-time reaction, then turn-based play: his turn 2 seconds later has no swift action, so the offered challenge cannot use it twice");
        rider = BlazeDaring(out near, out other); BlazeCritical(rider, near); rider.CombatState.Cooldown.SwiftAction = 0f;
        Check(!(bool)InvokeOn(blazeDefense, "TrySpendImmediate", rider), "C07B-2 a running real-time window refuses another reaction, whatever the cooldown shows");
        // Ferocity.
        rider = BlazeDaring(out near, out other); other.Descriptor.State.Features.Ferocity.Retain(); FlameHit(FlameUnit("assist", false, 0, 30, 0), other, 12); BlazeCritical(rider, near);
        Check(BlazeShakenBy(other), "C07B-2 a ferocious foe still fighting at -2 hit points sees him and is asked too");
        // The space he fills: feet-to-feet distances of 5.8 and 6 m, bodies of 0.5 and 0.9 m.
        foreach (bool riding in new[] { true, false })
        {
            rider = BlazeDaring(out near, out other); UnitEntityData steed = FlameUnit("steed", false, 0, 30, 0); flameBodies[rider] = flameBodies[near] = flameBodies[other] = 0.5f; flameBodies[steed] = 0.9f;
            FlameMove(near, 5.8f / 0.3048f); FlameMove(other, 6f / 0.3048f); if (riding) BlazeMount(rider, steed); BlazeCritical(rider, near);
            Check(BlazeShakenBy(near) == riding && !BlazeShakenBy(other), "C07B-2 " + (riding ? "mounted, the 15 feet are measured from the mount's larger body too" : "on foot only his own body counts"));
        }
        // With a Glorious drop on the same blow.
        rider = BlazeDaring(out near, out other); FlameOpener(rider, near); FlameHit(rider, near, 30); BlazeCritical(rider, near); FlameLife(near);
        Check(BlazeShakenBy(other) && !BlazeShakenBy(near) && FlameOffered(rider) && FlameMayTake(rider, other) && rider.CombatState.HasCooldownForCommand(UnitCommand.CommandType.Swift),
            "C07B-2 a critical hit that also fells the mark: the standing foe is demoralized, the challenge is offered, and its swift action must wait for the spent one");
    }
    sealed class BlazeImmunity : IInitiatorRulebookHandler<RuleApplyBuff>, IInitiatorRulebookSubscriber
    {
        public UnitEntityData Unit; public int Asked;
        public UnitEntityData GetSubscribingUnit() { return Unit; }
        public void OnEventAboutToTrigger(RuleApplyBuff evt) { Asked++; evt.Immunity = true; }
        public void OnEventDidTrigger(RuleApplyBuff evt) { }
    }

    static bool BlazeReady(UnitEntityData rider)
    {
        return blazeAbility.ComponentsArray.OfType<IAbilityCasterChecker>().Single().CorrectCaster(rider) && blazeAbility.ComponentsArray.OfType<IAbilityAvailabilityProvider>().Single().IsAvailableFor(FlameCast(rider, blazeAbility));
    }
    // The cast as the engine runs it: admission, its own spend of the resource, then the delivery.
    static bool BlazeCast(UnitEntityData rider)
    {
        if (!BlazeReady(rider)) return false;
        blazeAbility.ComponentsArray.OfType<AbilityResourceLogic>().Single().Spend(FlameCast(rider, blazeAbility));
        return FlameDeliver(rider, blazeAbility, rider);
    }
    static void BlazePays(UnitEntityData rider) { FlamePays(rider, blazeAbility); }
    // In turns: what the cast leaves of his turn (the move and the swift action), and whether the rounds reach his next one. The foe's turn and six seconds lie between.
    static void BlazeTurnCases()
    {
        foreach (int charisma in new[] { 6, 10, 12, 14 })
        {
            var rider = BlazeRider(); rider.Stats.Charisma.BaseValue = charisma; rider.Descriptor.Buffs.AddBuff(blazeCharge, rider, null); var foe = FlameUnit("foe", true, 0, 10, 10); FlameModeSwitch(true); FlameTurn(rider);
            float swift = rider.CombatState.Cooldown.SwiftAction; bool before = rider.HasStandardAction() && rider.HasFullRoundAction() && swift == 0f, cast = BlazeCast(rider); BlazePays(rider); int now = BlazeSpeed(rider);
            bool spent = !rider.HasStandardAction() && !rider.HasFullRoundAction() && rider.HasMoveAction() && rider.CombatState.Cooldown.SwiftAction == swift;
            FlameTurn(foe); int between = BlazeSpeed(rider); FlameClock(6); rider.CombatState.Cooldown.StandardAction = 0f; FlameTurn(rider); int then = BlazeSpeed(rider), attack = BlazeAttack(rider, foe, true, true, false, true, false); FlameModeSwitch(false);
            bool two = charisma == 14;
            Check(before && cast && spent && now == 40 && between == 40 && then == (two ? 40 : 30) && attack == (two ? 4 : 2) && rider.HasFullRoundAction(), "KI09C1 in turns, Charisma " + charisma + ": the cast spends the standard action and leaves the move and an unused swift action, and at the start of his next one " +
                (two ? "the second round lasts: +10 feet, +4 on a charge" : "the one round is over: no feet, the stock +2 on a charge") + " (" + now + "/" + between + "/" + then + " feet, +" + attack + ")");
        }
        // The same two turns mounted, with the mount, the rider or both on difficult ground: may the charge be ordered?
        const string ground = "Mounted Charge is not possible on difficult terrain.", spentAction = "Mounted Charge requires the rider's standard action.";
        foreach (int charisma in new[] { 10, 14 }) foreach (string slowed in new[] { "the mount", "the rider", "both" })
        {
            var rider = BlazeRider(); rider.Stats.Charisma.BaseValue = charisma; var foe = FlameUnit("foe", true, 0, 10, 10); UnitEntityData steed = FlameUnit("steed", false, 0, 30, 0); BlazeMount(rider, steed); FlameModeSwitch(true); FlameTurn(rider);
            Action<bool> slow = on => { if (slowed != "the rider") BlazeCondition(steed, UnitCondition.DifficultTerrain, on); if (slowed != "the mount") BlazeCondition(rider, UnitCondition.DifficultTerrain, on); };
            string clear = BlazeOrder(rider, steed); slow(true); string before = BlazeOrder(rider, steed);
            bool cast = BlazeCast(rider); BlazePays(rider); string spent = BlazeOrder(rider, steed);
            FlameTurn(foe); FlameClock(6); rider.CombatState.Cooldown.StandardAction = 0f; FlameTurn(rider); string then = BlazeOrder(rider, steed);
            slow(false); string after = BlazeOrder(rider, steed); FlameModeSwitch(false);
            bool two = charisma == 14;
            Check(clear == null && before == ground && cast && spent == spentAction && then == (two ? null : ground) && after == null, "KI09C1 mounted, " + slowed + " on difficult ground, Charisma " + charisma + ": no charge before the cast, none in the turn of the cast for want of the standard action, and in his next turn " +
                (two ? "the charge may be ordered" : "it is refused again") + " (" + string.Join(" | ", new[] { clear, before, spent, then, after }.Select(text => text ?? "allowed").ToArray()) + ")");
        }
    }
    // The product's own charge decision for the rider's button: its request and its rules, without the distance, which needs the scene. These
    // calls of it cannot run here and are answered as for an armed, free pair in its own turn; conditions, buffs, cooldowns and turn are read.
    static readonly Dictionary<string, string> BlazeOrderCalls = new Dictionary<string, string> { { "get_ChargeNativeWorldLoading", "BlazeNotLoading" }, { "get_Instance", "BlazeNoSelection" },
        { "GetFirstWeapon", "BlazeArmed" }, { "get_IsRanged", "BlazeMeleeWeapon" }, { "get_SettlementMove", "BlazeNoMove" }, { "get_PartnerContext", "BlazeNoPartner" }, { "CanAddressActor", "BlazeAddressed" }, { "get_IsDirectlyControllable", "BlazeAble" }, { "IsAbleToAct", "BlazeAble" } };
    static readonly HashSet<string> blazeOrderSeams = new HashSet<string>();
    public static bool BlazeNotLoading() { return false; }
    public static Kingmaker.UI.Selection.SelectionManager BlazeNoSelection() { return null; }
    public static ItemEntityWeapon BlazeArmed(UnitEntityData unit) { return FlameWeapon(true); }
    public static bool BlazeMeleeWeapon(Kingmaker.Blueprints.Items.Weapons.BlueprintItemWeapon weapon) { return false; }
    public static UnitMoveTo BlazeNoMove(object director) { return null; }
    public static TurnController BlazeNoPartner(object participant) { return null; }
    public static bool BlazeAddressed(object participant, UnitEntityData actor, TurnController turn) { return true; }
    public static bool BlazeAble(UnitEntityData unit) { return true; }
    static IEnumerable<Harmony12.CodeInstruction> BlazeOrderSeams(IEnumerable<Harmony12.CodeInstruction> instructions)
    {
        foreach (Harmony12.CodeInstruction instruction in instructions)
        {
            var called = instruction.operand as MethodInfo; string stand;
            if (called != null && BlazeOrderCalls.TryGetValue(called.Name, out stand) && (called.Name != "get_Instance" || called.ReturnType.Name == "SelectionManager"))
            { instruction.opcode = System.Reflection.Emit.OpCodes.Call; instruction.operand = typeof(CavalierChassisProbe).GetMethod(stand, F); blazeOrderSeams.Add(called.Name); }
            yield return instruction;
        }
    }
    // Null when the charge may be ordered, otherwise the product's reason.
    static string BlazeOrder(UnitEntityData rider, UnitEntityData mount)
    {
        Type controllerType = K("KingmakerMountedCombat.Integration.MountedCombatController"), serviceType = K("KingmakerMountedCombat.Integration.GameMountedRelationshipService");
        if (blazeOrderSeams.Count == 0)
        {
            flamePatches.Patch(controllerType.GetMethod("CaptureMountedChargeRequest", F), null, null, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("BlazeOrderSeams", F)));
            if (blazeOrderSeams.Count != BlazeOrderCalls.Count) throw new InvalidOperationException("the charge request differs: " + string.Join(",", BlazeOrderCalls.Keys.Except(blazeOrderSeams)));
            FlameStub(K("KingmakerMountedCombat.Integration.MountedChargeLease").GetMethod("BuffAvailabilityReason", F), "FlameSkip");
        }
        object controller = FormatterServicesBlank(controllerType), service = FormatterServicesBlank(serviceType);
        object runtime = FormatterServicesBlank(serviceType.GetField("runtime", F).FieldType), coordinator = FormatterServicesBlank(serviceType.GetField("coordinator", F).FieldType);
        FlameField(runtime, "rider", rider); FlameField(runtime, "mount", mount); FlameField(coordinator, "State", Enum.Parse(coordinator.GetType().GetProperty("State", F).PropertyType, "Mounted"));
        FlameField(service, "runtime", runtime); FlameField(service, "coordinator", coordinator);
        FlameField(controller, "relationship", service); FlameField(controller, "settings", Activator.CreateInstance(controllerType.GetField("settings", F).FieldType)); FlameField(controller, "logger", Recorder());
        object answer = InvokeOn(controller, "EvaluateMountedCharge", rider);
        return (bool)Get(answer, "IsEnabled") ? null : (string)Get(answer, "Reason");
    }
    static void BlazeGloryCases()
    {
        UnitEntityData rider = BlazeRider(false); Check(!BlazeReady(rider), "C07B-3 not available outside combat");
        foreach (int charisma in new[] { 6, 10, 12, 18 })
        {
            rider = BlazeRider(); rider.Stats.Charisma.BaseValue = charisma; int rounds = Math.Max(1, (charisma - 10) / 2);
            bool ready = BlazeReady(rider), cast = BlazeCast(rider);
            Check(ready && cast && FlameBuff(rider, blazeBuff).TimeLeft == TimeSpan.FromSeconds(6 * rounds) && BlazeSpeed(rider) == 40, "C07B-3 Charisma " + charisma + ": " + rounds + " round(s) of +10 feet");
            FlameTime(6 * rounds - 0.1); bool lasting = BlazeSpeed(rider) == 40; FlameTime(0.1);
            Check(lasting && BlazeSpeed(rider) == 30 && FlameBuff(rider, blazeBuff) == null, "C07B-3 Charisma " + charisma + ": and nothing after them");
        }
        BlazeJoins(rider); Check(!BlazeReady(rider) && !BlazeCast(rider) && FlameBuff(rider, blazeBuff) == null, "C07B-3 once per combat, however long the fight");
        BlazeFightEnds(); BlazeFightBegins(rider); Check(BlazeReady(rider), "C07B-3 available again in the next fight");
        rider = BlazeRider(); UnitEntityData mount = FlameUnit("mount", false, 0, 30, 0); mount.Stats.Speed.BaseValue = 50; BlazeMount(rider, mount); BlazeCast(rider); BlazeFollow(); BlazeFollow();
        Check(BlazeSpeed(mount) == 60 && BlazeSpeed(rider) == 30, "C07B-3 mounted: +10 feet on the mount, once");
        BlazeMount(null, null); BlazeFollow(); bool off = BlazeSpeed(mount) == 50 && BlazeSpeed(rider) == 40; BlazeMount(rider, mount); BlazeFollow();
        Check(off && BlazeSpeed(mount) == 60 && BlazeSpeed(rider) == 30, "C07B-3 dismounting and mounting again move it, never double it");
        FlameTime(6); Check(BlazeSpeed(mount) == 50 && BlazeSpeed(rider) == 30, "C07B-3 expiry takes it off the mount");
        rider = BlazeRider(); mount = FlameUnit("mount", false, 0, 30, 0); BlazeMount(rider, mount); BlazeCast(rider); rider.Descriptor.State.LifeState = UnitLifeState.Dead; FlameTime(0);
        Check(BlazeSpeed(mount) == 30 && BlazeSpeed(rider) == 30 && !BlazeHas(rider, blazeUse), "C07B-3 the cavalier's death ends the effect, not the fight's one use");
    }

    // The attack term through the genuine attack events: the stock charge component, the product's Blaze and a Banner-like morale bonus.
    static int BlazeAttack(UnitEntityData rider, UnitEntityData foe, bool charge, bool first, bool opportunity, bool melee, bool raised)
    {
        ItemEntityWeapon weapon = FlameWeapon(melee);
        var stats = FlameBlank<RuleCalculateWeaponStats>(); FlameField(stats, "Weapon", weapon);
        var attack = FlameBlank<RuleAttackWithWeapon>(); FlameField(attack, "IsCharge", charge); FlameField(attack, "IsFirstAttack", first); FlameField(attack, "IsAttackOfOpportunity", opportunity); FlameField(attack, "Initiator", rider); FlameField(attack, "Target", foe);
        var roll = FlameBlank<RuleAttackRoll>(); FlameField(roll, "Initiator", rider); FlameField(roll, "Target", foe); FlameField(roll, "RuleAttackWithWeapon", attack); FlameField(roll, "WeaponStats", stats);
        Type effects = K("KingmakerMountedCombat.Integration.CavalierChargeEffects");
        int bare = rider.Stats.AdditionalAttackBonus.ModifiedValue;
        RulebookEventBus.OnEventAboutToTrigger(roll);
        var bonus = FlameBlank<RuleCalculateAttackBonus>(); var inner = FlameBlank<RuleCalculateAttackBonusWithoutTarget>(); FlameField(inner, "Weapon", weapon); FlameField(inner, "BonusSources", new List<BonusSource>());
        FlameField(bonus, "m_InnerRule", inner); FlameField(bonus, "Initiator", rider); FlameField(bonus, "Target", foe);
        // Cavalier's Charge decides between the rule's construction and its trigger, through the product's own strike scope and call site.
        if (raised) BlazeStrike(rider, foe, attack, roll, bonus);
        if (raised != (bool)effects.GetMethod("IsQualifying", F).Invoke(null, new object[] { attack, rider })) throw new InvalidOperationException("the qualification does not match the case");
        RulebookEventBus.OnEventAboutToTrigger(bonus);
        int total = rider.Stats.AdditionalAttackBonus.ModifiedValue - bare + bonus.BonusSources.Sum(source => source.Bonus);
        RulebookEventBus.OnEventDidTrigger(roll); roll.OnDidTrigger();
        return total;
    }
    // The product types whose code calls a method of this name.
    static string[] BlazeCalls(string name)
    {
        var found = new HashSet<string>();
        foreach (Type type in kmc.GetTypes().Where(t => t.Namespace == "KingmakerMountedCombat.Integration"))
            foreach (MethodInfo method in type.GetMethods(F | BindingFlags.DeclaredOnly).Where(m => !m.IsAbstract && !m.ContainsGenericParameters && m.GetMethodBody() != null))
            {
                byte[] body = method.GetMethodBody().GetILAsByteArray(); int token = K("KingmakerMountedCombat.Integration.CavalierBlaze").GetMethod(name, F).MetadataToken;
                for (int i = 0; i + 4 < body.Length; i++) if (body[i] == 0x28 && BitConverter.ToInt32(body, i + 1) == token) { found.Add(type.Name); break; }
            }
        return found.OrderBy(n => n, StringComparer.Ordinal).ToArray();
    }
    static void BlazeStrike(UnitEntityData rider, UnitEntityData foe, RuleAttackWithWeapon attack, RuleAttackRoll roll, RuleCalculateAttackBonus bonus)
    {
        Type effects = K("KingmakerMountedCombat.Integration.CavalierChargeEffects");
        var command = (UnitAttack)FormatterServicesBlank(K("KingmakerMountedCombat.Integration.MountedPairAttackCommand"));
        FlameField(command, "Target", new Kingmaker.Utility.TargetWrapper(foe)); FlameField(command, "Executor", rider); FlameField(command, "LastAttackRule", attack); FlameField(attack, "Weapon", roll.Weapon);
        object source = rider.Descriptor.Progression.Features.RawFacts.Single(f => ReferenceEquals(f.Blueprint, Get(flameGraph, "Charge")));
        object scope = Activator.CreateInstance(effects, F, null, new object[] { command, rider, flameMount, foe, 7L, source, new Func<bool>(() => true), (Func<Action, bool>)(push => false) }, null);
        Buff root = FlameBlank<Buff>(); FlameField(root, "Owner", rider.Descriptor); FlameField(root, "Active", true);
        InvokeOn(scope, "Capture", root);
        effects.GetField("Delivering", F).SetValue(null, scope);
        try { K("KingmakerMountedCombat.Integration.MountedPatchController+PatchMethods").GetMethod("CavalierRoll", F).Invoke(null, new object[] { bonus, roll }); }
        finally { effects.GetField("Delivering", F).SetValue(null, null); }
    }
    static void BlazeChargeCases()
    {
        UnitEntityData rider = BlazeRider(), foe = FlameUnit("foe", true, 0, 10, 10); rider.Descriptor.Buffs.AddBuff(blazeCharge, rider, null);
        FlameFeature(rider, (BlueprintFeature)Get(flameGraph, "Charge")); UnitEntityData steed = FlameUnit("steed", false, 0, 30, 0);
        Action<bool> ride = on => { if (on) BlazeMount(rider, steed); else BlazeMount(null, null); BlazeFollow(); if ((BlazeRidden(rider) != null) != on) throw new InvalidOperationException("the case is not " + (on ? "mounted" : "on foot")); };
        ride(false); int stock = BlazeAttack(rider, foe, true, true, false, true, false); ride(true);
        Check(stock == 2 && BlazeAttack(rider, foe, true, true, false, true, true) == 4, "C07B-3 control without Blaze: the stock +2 on foot, +4 with Cavalier's Charge");
        BlazeCast(rider); int unraised = BlazeAttack(rider, foe, true, true, false, true, false);
        ride(false); Check(BlazeSpeed(rider) == 40 && BlazeSpeed(steed) == 30 && BlazeAttack(rider, foe, true, true, false, true, false) == 4, "C07B-3 on foot, riding nothing: +4 in total on the charge attack");
        ride(true); Check(unraised == 4, "C07B-3 mounted, where Cavalier's Charge does not raise the roll: +4 too");
        Check(BlazeAttack(rider, foe, true, true, false, true, true) == 4, "C07B-3 mounted with Cavalier's Charge: still +4, never +6");
        Check(BlazeAttack(rider, foe, true, false, false, true, false) == 2 && BlazeAttack(rider, foe, false, true, false, true, false) == 2 && BlazeAttack(rider, foe, true, true, true, true, false) == 0, "C07B-3 a follow-up and an ordinary attack in the charge round keep the stock +2, an attack of opportunity gets nothing");
        var morale = rider.Stats.AdditionalAttackBonus.AddModifier(3, (Fact)null, "banner", ModifierDescriptor.Morale);
        Check(rider.Stats.AdditionalAttackBonus.ModifiedValue == 3 && BlazeAttack(rider, foe, true, true, false, true, false) == 4, "C07B-3 an independent morale bonus on attacks adds to the +4"); morale.Remove();
        FlameTime(6); Check(BlazeAttack(rider, foe, true, true, false, true, false) == 2, "C07B-3 after expiry the stock term is back");

        // Difficult terrain on the mount: range and pace of a mounted charge only.
        Type geometry = K("KingmakerMountedCombat.Integration.MountedChargeGeometry");
        Func<UnitEntityData, int> feet = unit => (int)Math.Round((float)Invoke(geometry, "MaximumRange", unit) / 0.3048f);
        rider = BlazeRider(); UnitEntityData mount = FlameUnit("mount", false, 0, 30, 0), stray = FlameUnit("stray", false, 0, 30, 0); mount.Stats.Speed.BaseValue = 50; stray.Stats.Speed.BaseValue = 50; BlazeMount(rider, mount);
        int clear = feet(mount); BlazeCondition(mount, UnitCondition.DifficultTerrain, true); int slow = feet(mount); BlazeCast(rider); int blazing = feet(mount);
        Check(clear == 100 && slow == 50 && blazing == 120, "C07B-3 mounted charge range: 100 feet, 50 in difficult terrain, 120 there with Blaze (speed 60, unhalved)");
        Check(Math.Abs(mount.CombatSpeedMps - 60 * 0.3048f / 3f / 2f) < 0.001f, "C07B-3 the mount's ordinary speed stays halved in difficult terrain");
        BlazeCondition(mount, UnitCondition.DifficultTerrain, false); Check(feet(mount) == 120, "C07B-3 on normal ground only the +10 feet count");
        // Every other penalty stays, and the native floor of 5 feet applies last: slowed, staggered and in slowing weather, an eighth of 60.
        blazePenalty[mount] = 0.125f; int slowed = feet(mount); BlazeCondition(mount, UnitCondition.DifficultTerrain, true); int both = feet(mount); float plain = mount.CombatSpeedMps; blazePenalty[mount] = 0.05f; int floor = feet(mount); blazePenalty.Clear(); BlazeCondition(mount, UnitCondition.DifficultTerrain, false);
        Check(slowed == 15 && both == 15 && Math.Abs(plain - 5 * 0.3048f / 3f) < 0.001f && floor == 10, "C07B-3 at 7.5 feet the charge keeps its 15 feet of range in difficult terrain, ordinary speed is at the 5-foot floor, and below the floor the floor still holds");
        Check(!BlazeCalls("ChargeSpeedMps").Contains("MountedPairAttackCommand") && BlazeCalls("ChargeSpeedMps").SequenceEqual(new[] { "MountedChargeGeometry", "MountedChargeLease" }), "C07B-3 only the charge's range and pace read it; the time allowed for an ordinary chase does not: " + string.Join(",", BlazeCalls("ChargeSpeedMps")));
        BlazeCondition(stray, UnitCondition.DifficultTerrain, true); Check(feet(stray) == 50, "C07B-3 another animal in difficult terrain is still slowed");
        BlazeCondition(mount, UnitCondition.DifficultTerrain, true); BlazeMount(null, null); BlazeFollow(); Check(feet(mount) == 50, "C07B-3 after dismounting the animal is slowed again");
    }

    static void BlazePersistenceCases()
    {
        FlamePersistenceSeams();
        MarkSliceSetup();
        foreach (BlueprintBuff buff in new[] { blazeWindow, blazeOwed }) { buff.AssetGuid = "probe-" + names[buff]; persistLibrary[buff.AssetGuid] = buff; }
        UnitEntityData rider = BlazeRider(), mount = FlameUnit("mount", false, 0, 30, 0), foe = FlameUnit("foe", true, 0, 10, 10); rider.Stats.Charisma.BaseValue = 16; BlazeMount(rider, mount);
        rider.Descriptor.Buffs.AddBuff(blazePreference, rider, null); BlazeInitiative(rider, 20); BlazeCritical(rider, foe); bool waiting = !BlazeShakenBy(foe);
        rider.CombatState.Cooldown.Initiative = 0f; BlazeCritical(rider, foe); Check(waiting && BlazeShakenBy(foe), "C07B-2 no immediate action while he still waits to act; his critical hit afterwards has it");
        BlazeCast(rider); FlameTime(1);
        Check(BlazeSpeed(mount) == 50, "C07B control: Rush and Blaze both on the mount before the save"); bool savedClean = false;
        blazeSaved = () => savedClean = BlazeSpeed(mount) == 30;
        var kept = rider.Descriptor.Resources; bool spent = new[] { blazeRoll, blazeReaction, blazeUse }.All(use => kept.GetResourceAmount(use) == 0);
        FlameReload(rider); blazeSaved = null; var read = rider.Descriptor.Resources;
        Check(spent && !ReferenceEquals(read, kept) && new[] { blazeRoll, blazeReaction, blazeUse }.All(use => read.ContainsResource(use) && read.GetResourceAmount(use) == 0), "C07B the save holds all three uses as spent: the collection read back has each at 0 before any event");
        BlazeFollow();
        Check(savedClean, "C07B the mount carries no speed modifier while the save is written");
        Check(BlazeSpeed(mount) == 50 && BlazeSpeed(rider) == 30 && Math.Abs(FlameBuff(rider, blazeBuff).TimeLeft.TotalSeconds - 17) < 0.01, "C07B-3 mid-buff reload: the bonus is applied once again, with the remaining 17 seconds");
        FlameBuff(foe, blazeShaken).Remove(); rider.CombatState.Cooldown.SwiftAction = 0f; if (FlameBuff(rider, blazeWindow) != null) FlameBuff(rider, blazeWindow).Remove(); BlazeCritical(rider, foe); BlazeInitiative(rider, 20);
        Check(!BlazeReady(rider) && !BlazeShakenBy(foe) && rider.Descriptor.Buffs.Enumerable.Count(b => b.Blueprint == blazeRush) == 1, "C07B a load gives none of the three once-per-combat uses back");
        FlameTime(5); Check(BlazeSpeed(mount) == 40 && !BlazeRushed(rider), "C07B-1 the loaded Rush still ends six seconds after the roll");
        FlameField(flameGame.Player, "IsInCombat", false); bool none = new[] { blazeRoll, blazeReaction, blazeUse }.All(use => !BlazeHas(rider, use)); BlazeFightBegins(rider);
        Check(none && ReferenceEquals(rider.Descriptor.Resources, read) && new[] { blazeRoll, blazeReaction, blazeUse }.All(use => read.GetResourceAmount(use) == 1), "C07B the next fight renews each of the three read back");
        rider = BlazeRider(); foe = FlameUnit("foe", true, 0, 10, 10); BlazeInitiative(rider, 20); BlazeWalk(rider, 25); rider.CombatState.Cooldown.Initiative = 3f; bool rushed = BlazeRushed(rider); FlameReload(rider);
        Check(!rushed && !BlazeRushed(rider) && BlazeSpeed(rider) == 30, "C07B-1 a used-up Rush does not come back with a load");
        rider = BlazeRider(); mount = FlameUnit("mount", false, 0, 30, 0); BlazeMount(rider, mount); BlazeInitiative(rider, 20); BlazeWalk(mount, 25); FlameReload(rider); BlazeFollow();
        Check(BlazeRushed(rider) && BlazeSpeed(mount) == 30, "C07B-1 a loaded Rush whose move is used keeps only its defense");
        rider = BlazeRider(); mount = FlameUnit("mount", false, 0, 30, 0); BlazeMount(rider, mount); BlazeInitiative(rider, 20); BlazeWalk(mount, 25, false); FlameReload(rider); BlazeFollow();
        Check(BlazeSpeed(mount) == 30, "C07B-1 a save in the middle of the first move counts it as used");
    }

    // The three uses of a fight once more, with the three features that own them written and read back as well: a feature that loads and
    // turns on again over the spent uses gives none back, and the next fight is renewed by the features that were read.
    static void BlazeReloadedUses()
    {
        var owners = new[] { blazeRushFeature, blazeDauntingFeature, blazeFeature }; var uses = new[] { blazeRoll, blazeReaction, blazeUse };
        foreach (BlueprintFeature owner in owners) { persistLibrary[owner.AssetGuid] = owner; foreach (AddFacts grant in owner.ComponentsArray.OfType<AddFacts>()) grant.DoNotRestoreMissingFacts = true; }
        foreach (BlueprintAbilityResource use in uses) persistLibrary[use.AssetGuid] = use;
        UnitEntityData rider = BlazeRider(), foe = FlameUnit("foe", true, 0, 10, 10); rider.Descriptor.Buffs.AddBuff(blazePreference, rider, null);
        Func<string> amounts = () => string.Join("/", uses.Select(use => rider.Descriptor.Resources.GetResourceAmount(use).ToString()).ToArray());
        Func<Fact[]> held = () => owners.Select(owner => rider.Descriptor.Progression.Features.RawFacts.Single(fact => ReferenceEquals(fact.Blueprint, owner))).ToArray();
        Func<Fact, GameLogicComponent> renewal = fact => fact.Components.Single(part => part.GetType().Name == "CavalierCombatUse");
        string full = amounts(); BlazeInitiative(rider, 20); rider.CombatState.Cooldown.Initiative = 0f; BlazeCritical(rider, foe); BlazeCast(rider); string spent = amounts(); Fact[] old = held(); var parts = old.Select(renewal).ToArray();
        FlameReload(rider, null, owners); string loaded = amounts(); Fact[] read = held(); var renewed = read.Select(renewal).ToArray();
        bool fresh = read.All(fact => !old.Contains(fact) && fact.Active && fact.IsTurnedOn) && renewed.All(part => !parts.Contains(part) && EventBus.IsGloballySubscribed(part)) && !parts.Any(part => EventBus.IsGloballySubscribed(part));
        BlazeFightEnds(); string next = amounts();
        Check(full == "1/1/1" && spent == "0/0/0" && loaded == "0/0/0" && fresh && next == "1/1/1", "KI09C1 the three uses of a fight stay spent when the three features that own them are read back, loaded and turned on again, and the end of the fight renews each once (" + string.Join(", ", new[] { full, spent, loaded, next }) + (fresh ? "" : ", not the features read back") + ")");
    }

    // The order's five subscribers of the native event bus that belong to no unit's own events: on the bus exactly while their fact is
    // turned on (Test-Chunk7ReplaySubscriberContract counts on it). This world reads only the buffs back; a feature uses the same native way. After the cases above, whose seams a reload needs.
    static KeyValuePair<Fact, GameLogicComponent>[] BlazeWatchers(UnitEntityData rider)
    {
        var five = new[] { "CavalierDauntingSuccess", "CavalierFoolhardyRush", "CavalierGloriousChain", "CavalierGloriousOffer", "CavalierRush" };
        return rider.Descriptor.Progression.Features.RawFacts.Cast<Fact>().Concat(rider.Descriptor.Buffs.RawFacts.Cast<Fact>()).SelectMany(fact => fact.Components.Select(part => new KeyValuePair<Fact, GameLogicComponent>(fact, part)))
            .Where(pair => five.Contains(pair.Value.GetType().Name)).OrderBy(pair => pair.Value.GetType().Name, StringComparer.Ordinal).ToArray();
    }
    static void BlazeSubscriptionCases()
    {
        FlameSeam(typeof(FactCollection).GetMethod("RemoveFact", new[] { typeof(Fact) }), 1); FlameSeam(typeof(FactCollection).GetMethod("Dispose"), 1);
        Func<UnitEntityData> full = () =>
        {
            UnitEntityData unit = BlazeRider(); BlazeInitiative(unit, 20); unit.Descriptor.Buffs.AddBuff(flameOffer, unit, TimeSpan.FromSeconds(6)); FlameField(FlamePart(unit, flameOffer), "Targets", "somebody");
            FlameField(FlamePart(unit, flameOffer), "Available", true);
            return unit;
        };
        Func<KeyValuePair<Fact, GameLogicComponent>[], int> heard = all => all.Count(pair => EventBus.IsGloballySubscribed(pair.Value));
        UnitEntityData rider = full(); var parts = BlazeWatchers(rider); int on = heard(parts);
        foreach (var pair in parts) pair.Key.TurnOff(false); int off = heard(parts); foreach (var pair in parts) { pair.Key.TurnOn(); pair.Key.TurnOn(); } int again = heard(parts); foreach (var pair in parts) pair.Key.TurnOff(false); int once = heard(parts); foreach (var pair in parts) pair.Key.TurnOn();
        Check(parts.Length == 5 && on == 5 && off == 0 && again == 5 && once == 0, "C07 the order's five global subscribers are on the native bus while their facts are turned on, once each, and not while a save has them off (" + parts.Length + ": " + on + ", " + off + ", " + again + ", " + once + ")");
        FlameReload(rider); var loaded = BlazeWatchers(rider);
        var gone = parts.Where(old => !loaded.Any(pair => ReferenceEquals(old.Value, pair.Value))).ToArray();
        Check(loaded.Length == 5 && gone.Length == 2 && gone.All(old => old.Key is Buff) && heard(gone) == 0 && heard(loaded) == 5, "C07 after the two buffs were written and read back their new subscribers are there and the old are not (" + gone.Length + ", " + heard(gone) + ", " + heard(loaded) + ")");
        foreach (var pair in loaded) if (pair.Key is Buff) ((Buff)pair.Key).Remove(); else rider.Descriptor.Progression.Features.RemoveFact(pair.Key);
        Check(heard(loaded) == 0 && BlazeWatchers(rider).Length == 0, "C07 a lost feature (retraining) and an ended buff leave it (" + heard(loaded) + ")");
        rider = full(); parts = BlazeWatchers(rider); on = heard(parts); rider.Descriptor.Progression.Features.Dispose(); rider.Descriptor.Buffs.Dispose();
        Check(on == 5 && heard(parts) == 0, "C07 so does a unit that is disposed, as the copy a level-up shows is (" + heard(parts) + ")");
    }
}
