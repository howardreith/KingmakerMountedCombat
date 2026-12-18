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
// world's own stubs: the d20, line of sight, the product's pair registry and the speed halving outside its terrain term.
public static partial class CavalierChassisProbe
{
    static int blazeDie = 10;
    static readonly HashSet<object> blazeBlocked = new HashSet<object>();
    static object blazePair, blazeDefense;
    static BlueprintBuff blazeCombat, blazeRush, blazePreference, blazeBuff, blazeShaken, blazeOwed, blazeCharge;
    static BlueprintFeature blazeRushFeature, blazeDauntingFeature, blazeFeature;
    static BlueprintAbility blazeAbility;

    public static bool BlazeRoll(ref int __result) { __result = blazeDie; return false; }
    public static bool BlazeSight(UnitEntityData __instance, ref bool __result) { __result = !blazeBlocked.Contains(__instance); return false; }
    public static bool BlazeTerrain(UnitEntityData __instance, ref float __result) { __result = __instance.Descriptor.State.HasCondition(UnitCondition.DifficultTerrain) ? 0.5f : 1f; return false; }
    // RuleSkillCheck.OnTrigger draws from the engine's random source: its own arithmetic with the probe's die, for the native Demoralize.
    static RuleSkillCheck BlazeCheck(MechanicsContext context, RuleSkillCheck check)
    {
        FlameField(check, "StatValue", check.Initiator.Stats.GetStat(check.StatType).ModifiedValue); FlameField(check, "D20", (RulebookEvent.RollEntry)blazeDie);
        return check;
    }
    static bool BlazePairOf(UnitEntityData actor, ref object __result)
    {
        object relationship = blazePair == null ? null : Get(blazePair, "Relationship");
        __result = relationship != null && (ReferenceEquals(Get(relationship, "Rider"), actor) || ReferenceEquals(Get(relationship, "Mount"), actor)) ? blazePair : null;
        return false;
    }
    public static bool BlazePairStub<T>(UnitEntityData actor, ref T __result) { object found = null; BlazePairOf(actor, ref found); __result = (T)found; return false; }

    // MountedCombatDefenseService.SetBuff: its refusal message reads an engine name, so its native add and remove are repeated here.
    static bool BlazeSetBuff(object service, UnitEntityData rider, BlueprintBuff blueprint, bool present, bool wanted, TimeSpan? duration)
    {
        if (present == wanted) return true;
        if (!wanted) { rider.Descriptor.Buffs.GetBuff(blueprint).Remove(); return true; }
        return rider.Descriptor.Buffs.AddBuff(blueprint, rider, duration) != null;
    }

    static void BlazeMount(UnitEntityData rider, UnitEntityData mount)
    {
        if (mount == null) { blazePair = null; return; }
        object relationship = FormatterServicesBlank(K("KingmakerMountedCombat.Integration.GameMountedRelationshipService"));
        object coordinator = FormatterServicesBlank(K("KingmakerMountedCombat.Domain.MountedRelationshipCoordinator"));
        FlameField(coordinator, "State", Enum.Parse(K("KingmakerMountedCombat.Domain.RelationshipState"), "Mounted"));
        object runtime = FormatterServicesBlank(K("KingmakerMountedCombat.Integration.KingmakerMountedPairRuntime"));
        FlameField(runtime, "rider", rider); FlameField(runtime, "mount", mount);
        FlameField(relationship, "coordinator", coordinator); FlameField(relationship, "runtime", runtime);
        blazePair = FormatterServicesBlank(K("KingmakerMountedCombat.Integration.MountedPairServices"));
        FlameField(blazePair, "Relationship", relationship);
    }
    static object FormatterServicesBlank(Type type) { return System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type); }
    static BlueprintBuff BlazeNew(string name)
    {
        BlueprintBuff buff = New<BlueprintBuff>(name);
        buff.ComponentsArray = new BlueprintComponent[0]; buff.Stacking = StackingType.Replace;
        return buff;
    }

    static void BlazeOpen(Assembly product)
    {
        FlameOpen(product);
        FlameStub(typeof(RuleRollD20).GetMethod("Roll", F), "BlazeRoll");
        FlameStub(typeof(UnitEntityData).GetMethod("HasLOS", new[] { typeof(UnitEntityData) }), "BlazeSight");
        FlameStub(typeof(UnitEntityData).GetMethod("CalculateSpeedModifier", F), "BlazeTerrain");
        FlameSeam(typeof(Kingmaker.UnitLogic.Mechanics.Actions.Demoralize).GetMethod("RunAction"), 2);
        MethodInfo forActor = K("KingmakerMountedCombat.Integration.MountedWorldService").GetMethod("ForActor", F);
        flamePatches.Patch(forActor, new Harmony12.HarmonyMethod(typeof(CavalierChassisProbe).GetMethod("BlazePairStub", F).MakeGenericMethod(forActor.ReturnType)), null, null);
        FlameSeam(K("KingmakerMountedCombat.Integration.CavalierMoverSpeed").GetMethod("Follow", F), 1);
        FlameSeam(typeof(AttackOfOpportunityAttackBonus).GetMethod("OnEventAboutToTrigger", F), 1);
        FlameField(flameGame, "m_GameModes", new Stack<Kingmaker.GameModes.GameMode>());
        FlameField(flameGame.TurnBasedCombatController, "m_Units", new List<CombatController.TBUnitInfo>());
        object loader = FormatterServicesBlank(typeof(Game).GetField("m_SceneLoader", F).FieldType);
        FlameField(loader, "CurrentlyLoadedArea", New<Kingmaker.Blueprints.Area.BlueprintArea>("Field")); FlameField(flameGame, "m_SceneLoader", loader);

        Func<string, BlueprintFeature> only = level => (BlueprintFeature)((BlueprintFeatureBase[])Get(flameContent, level)).Single();
        blazeRushFeature = only("Level2"); blazeDauntingFeature = only("Level8"); blazeFeature = only("Level15");
        object initiative = blazeRushFeature.ComponentsArray.Single();
        blazeRush = (BlueprintBuff)Get(initiative, "Rush"); blazeCombat = (BlueprintBuff)Get(initiative, "Combat");
        blazePreference = (BlueprintBuff)Get(blazeDauntingFeature.ComponentsArray[1], "Preference");
        blazeAbility = (BlueprintAbility)blazeFeature.ComponentsArray.OfType<AddFacts>().Single().Facts.Single();
        blazeBuff = (BlueprintBuff)Get(blazeAbility.ComponentsArray.Single(), "Blaze");
        blazeShaken = ((Kingmaker.UnitLogic.Mechanics.Actions.Demoralize)((Kingmaker.ElementsSystem.ActionList)Get(blazeDauntingFeature.ComponentsArray[1], "Demoralize")).Actions.Single()).Buff;

        // The product's Mounted Combat accounting with its own state buffs; no rider here has that feat.
        Type blueprintsType = K("KingmakerMountedCombat.Integration.HorseCompanionBlueprintService");
        object blueprints = FormatterServicesBlank(blueprintsType);
        blazeOwed = BlazeNew("MountedCombatOwedBuff");
        FlameField(blueprints, "mountedCombatFeature", New<BlueprintFeature>("MountedCombat"));
        FlameField(blueprints, "mountedCombatSpentBuff", BlazeNew("MountedCombatSpentBuff")); FlameField(blueprints, "mountedCombatOwedBuff", blazeOwed); FlameField(blueprints, "mountedCombatWindowBuff", BlazeNew("MountedCombatWindowBuff"));
        Type defense = K("KingmakerMountedCombat.Integration.MountedCombatDefenseService");
        blazeDefense = FormatterServicesBlank(defense);
        FlameField(blazeDefense, "blueprints", blueprints); FlameField(blazeDefense, "world", FormatterServicesBlank(K("KingmakerMountedCombat.Integration.MountedWorldService")));
        FlameField(blazeDefense, "restorationPending", new Func<bool>(() => false)); FlameField(blazeDefense, "logger", Recorder()); FlameField(blazeDefense, "Enabled", true);
        FlameField(defense, "Current", blazeDefense);
        FlameSeam(defense.GetMethod("Apply", F), 3);

        // The stock charge buff's own attack component (2.1.7b ChargeBuff: +2, not on attacks of opportunity).
        blazeCharge = BlazeNew("ChargeBuff");
        var stock = New<AttackOfOpportunityAttackBonus>("$Charge"); stock.NotAttackOfOpportunity = true; stock.AttackBonus = 1; stock.Value = new ContextValue { Value = 2 };
        blazeCharge.ComponentsArray = new BlueprintComponent[] { stock }; componentNames[stock] = "$Charge";
    }

    static UnitEntityData BlazeRider(bool inFight = true)
    {
        FlameReset(); BlazeMount(null, null); blazeBlocked.Clear(); blazeDie = 10;
        ((IList)Get(flameGame.TurnBasedCombatController, "m_Units")).Clear(); FlameField(flameGame.TurnBasedCombatController, "m_HasSurpriseRound", false);
        UnitEntityData rider = FlameUnit("rider", false, 15, 100, 0);
        FlameFeature(rider, (BlueprintFeature)Get(flameGraph, "Challenge")); FlameFeature(rider, flameGlorious);
        FlameFeature(rider, blazeRushFeature); FlameFeature(rider, blazeDauntingFeature);
        if (!inFight) FlameField(rider.CombatState, "m_InCombat", false);
        return rider;
    }
    // The native condition counter itself; its status icon needs the loaded library.
    static void BlazeCondition(UnitEntityData unit, UnitCondition condition, bool on) { ((sbyte[])Get(unit.Descriptor.State, "m_Conditions"))[(int)condition] = (sbyte)(on ? 1 : 0); }
    static int BlazeSpeed(UnitEntityData unit) { return unit.Stats.Speed.ModifiedValue; }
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
            BlazeGloryCases();
            BlazeChargeCases();
            BlazePersistenceCases();
        }
        catch (Exception) { foreach (string fault in flameFaults) Console.WriteLine("    FAULT " + fault); throw; }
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
        Check(blazeRushFeature.AssetGuid == id("Order.Flame.Ability2") && blazeDauntingFeature.AssetGuid == id("Order.Flame.Ability8") && blazeFeature.AssetGuid == id("Order.Flame.Ability15") && blazeCombat.AssetGuid == id("Order.Flame.CombatBuff") &&
            blazeRush.AssetGuid == id("Order.Flame.RushBuff") && toggle.AssetGuid == id("Order.Flame.DauntingToggle") && blazePreference.AssetGuid == id("Order.Flame.DauntingBuff") && blazeAbility.AssetGuid == id("Order.Flame.BlazeAbility") && blazeBuff.AssetGuid == id("Order.Flame.BlazeBuff"),
            "C07B every blueprint carries its own stable identity");
        Check(!toggle.IsOnByDefault && toggle.ActivateImmediately && toggle.DeactivateImmediately && !toggle.OnlyInCombat && !toggle.DeactivateIfCombatEnded && toggle.Group == ActivatableAbilityGroup.None && ReferenceEquals(toggle.Buff, blazePreference) && blazePreference.IsHiddenInUI,
            "C07B-2 the automatic reaction is a free toggle, off by default, kept outside combat");
        Check(blazeAbility.ActionType == UnitCommand.CommandType.Standard && blazeAbility.CanTargetSelf && !blazeAbility.CanTargetEnemies && !blazeAbility.CanTargetFriends && blazeAbility.ComponentsArray.Length == 1, "C07B-3 Blaze of Glory is a native standard action on oneself");
        Check(blazeCombat.IsHiddenInUI && blazeCombat.StayOnDeath, "C07B the fight's used-up marker is hidden and outlasts death");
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
            string expected = !act ? "RiderCannotAct" : owed ? "SwiftOwed" : turnBased && !own ? "None" : !swift ? "SwiftUnavailable" : "None";
            string cost = expected != "None" ? "None" : !turnBased ? "RealTimeWindow" : own ? "SpendCurrentSwift" : "BorrowNextSwift";
            object done = policy.GetMethod("CommitImmediate", F).Invoke(null, new[] { state, args[5] }), after = Get(done, "State");
            right &= refusal == expected && commitment == cost && (bool)Get(done, "ChargeSwift") == (cost == "SpendCurrentSwift" || cost == "RealTimeWindow") &&
                (bool)Get(after, "Owed") == (owed || cost == "BorrowNextSwift") && (bool)Get(after, "Spent") == on(5) && (bool)Get(after, "Window") == on(6);
            rows++;
        }
        Check(right && rows == 128, "C07B-2 the immediate action: 128 combinations cost this turn's swift, the next one or the real-time cooldown, and never the Mounted Combat feat's own use");
    }

    static void BlazeInitiativeCases()
    {
        UnitEntityData rider = BlazeRider(); RuleInitiativeRoll rule = BlazeInitiative(rider, 10, 20);
        Check(rule.Result == 30 && !BlazeRushed(rider), "C07B-1 a natural 10 with a total of 30 gives nothing");
        rider = BlazeRider(); rule = BlazeInitiative(rider, 11, -5);
        Check(rule.Result == 6 && BlazeRushed(rider), "C07B-1 a natural 11 with a total of 6 gives the Rush");
        rider = BlazeRider(); BlazeInitiative(rider, 10); BlazeInitiative(rider, 20);
        Check(!BlazeRushed(rider), "C07B-1 only the first roll of a fight counts (a unit that falls and rejoins rolls again in real time)");
        rider = BlazeRider(); rule = BlazeInitiative(rider, 20, 0, 18);
        Check(rule.IsOverriden && !BlazeRushed(rider), "C07B-1 a repeated known result (a turn-based rejoin) rolls no die for him");
        rider = BlazeRider(); rule = BlazeInitiative(rider, 20); FlameBuff(rider, blazeRush).Remove(); EventBus.RaiseEvent<IUnitInitiativeHandler>(h => h.HandleUnitRollsInitiative(rule));
        BlazeInitiative(FlameUnit("late", true, 0, 10, 10), 20); FlameModeSwitch(true); FlameModeSwitch(false); EventBus.RaiseEvent<IPartyCombatHandler>(h => h.HandlePartyCombatStateChanged(true));
        Check(!BlazeRushed(rider), "C07B-1 a repeated callback, a new enemy's roll, a mode change and the party-entered-combat event start nothing");
        rider.Descriptor.State.LifeState = UnitLifeState.Dead; rider.Descriptor.Buffs.Tick(); rider.Descriptor.State.LifeState = UnitLifeState.Conscious; BlazeInitiative(rider, 20);
        Check(FlameBuff(rider, blazeCombat) != null && !BlazeRushed(rider), "C07B-1 a cavalier who died and was raised in the same fight does not start again");
        EventBus.RaiseEvent<IPartyCombatHandler>(h => h.HandlePartyCombatStateChanged(false)); BlazeInitiative(rider, 11);
        Check(BlazeRushed(rider), "C07B-1 the next fight's first roll counts again");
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
        BlazeCommand<UnitAttack>(rider, false); bool still = BlazeSpeed(rider) == 40; FlameMove(rider, 25); BlazeCommand<UnitMoveTo>(rider, true);
        Check(still && BlazeSpeed(rider) == 30 && !BlazeRushed(rider), "C07B-1 an action without movement keeps it, the first move uses it up");
        rider = BlazeRider(); UnitEntityData mount = FlameUnit("mount", false, 0, 30, 0), foe = FlameUnit("foe", true, 0, 10, 10); mount.Stats.Speed.BaseValue = 50; BlazeMount(rider, mount); BlazeInitiative(rider, 11);
        Check(BlazeSpeed(mount) == 60 && BlazeSpeed(rider) == 30, "C07B-1 mounted: the mount gets it, once, and the rider does not");
        FlameMove(foe, 20); BlazeCommand<UnitMoveTo>(foe, true); bool kept = BlazeSpeed(mount) == 60; FlameMove(mount, 40); BlazeCommand<UnitMoveTo>(mount, true);
        Check(kept && BlazeSpeed(mount) == 50 && BlazeRushed(rider), "C07B-1 mounted: the mount's first move uses it up, a foe's does not; the defense stays until the rider acts");
        BlazeCommand<UnitAttack>(rider, false); Check(!BlazeRushed(rider), "C07B-1 nothing is left after the first move and the first action");
        rider = BlazeRider(); mount = FlameUnit("mount", false, 0, 30, 0); BlazeMount(rider, mount); BlazeInitiative(rider, 11); BlazeMount(null, null); BlazeFollow();
        Check(BlazeSpeed(mount) == 30 && BlazeSpeed(rider) == 40, "C07B-1 dismounting first moves the bonus to the unit that now moves");
        rider = BlazeRider(); foe = FlameUnit("foe", true, 0, 10, 10); FlameModeSwitch(true); BlazeInitiative(rider, 11); FlameTurn(foe); TurnController own = FlameTurn(rider); bool during = BlazeSpeed(rider) == 40;
        FlameFinish(own, TurnController.TurnStatus.Ended); FlameTurn(foe);
        Check(during && BlazeSpeed(rider) == 30 && !BlazeRushed(rider), "C07B-1 turn-based: unused, it ends with his first turn");
        rider = BlazeRider(); BlazeInitiative(rider, 11); FlameTime(6); Check(BlazeSpeed(rider) == 30, "C07B-1 real time: unused, it ends after six seconds");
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
        EventBus.RaiseEvent<IPartyCombatHandler>(h => h.HandlePartyCombatStateChanged(false)); BlazeCritical(rider, near); Check(BlazeShakenBy(near), "C07B-2 and again in the next fight");
        rider = BlazeDaring(out near, out other); rider.Descriptor.Buffs.GetBuff(blazePreference).Remove(); BlazeCritical(rider, near);
        Check(!BlazeShakenBy(near) && BlazeCooldown(rider) == 0 && FlameBuff(rider, blazeCombat) == null, "C07B-2 with the toggle off nothing happens and nothing is used up");
        foreach (string shape in new[] { "an unconfirmed critical", "a critical absorbed by a mirror image", "a ranged critical", "the mount's critical" })
        {
            rider = BlazeDaring(out near, out other); UnitEntityData mount = FlameUnit("mount", false, 0, 30, 0); BlazeMount(rider, mount);
            BlazeCritical(shape == "the mount's critical" ? mount : rider, near, shape != "an unconfirmed critical", shape != "a critical absorbed by a mirror image", shape != "a ranged critical");
            Check(!BlazeShakenBy(near) && BlazeCooldown(rider) == 0, "C07B-2 " + shape + " does nothing");
        }
        rider = BlazeDaring(out near, out other); FlameMove(near, 60); FlameMove(other, 60); BlazeCritical(rider, near);
        Check(BlazeCooldown(rider) == 0 && FlameBuff(rider, blazeCombat) == null, "C07B-2 without a foe in range nothing is spent or used up");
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

    static bool BlazeReady(UnitEntityData rider) { return blazeAbility.ComponentsArray.OfType<IAbilityAvailabilityProvider>().Single().IsAvailableFor(FlameCast(rider, blazeAbility)); }
    static void BlazeGloryCases()
    {
        UnitEntityData rider = BlazeRider(false); Check(!BlazeReady(rider), "C07B-3 not available outside combat");
        foreach (int charisma in new[] { 6, 10, 12, 18 })
        {
            rider = BlazeRider(); rider.Stats.Charisma.BaseValue = charisma; int rounds = Math.Max(1, (charisma - 10) / 2);
            bool ready = BlazeReady(rider), cast = FlameDeliver(rider, blazeAbility, rider);
            Check(ready && cast && FlameBuff(rider, blazeBuff).TimeLeft == TimeSpan.FromSeconds(6 * rounds) && BlazeSpeed(rider) == 40, "C07B-3 Charisma " + charisma + ": " + rounds + " round(s) of +10 feet");
            FlameTime(6 * rounds - 0.1); bool lasting = BlazeSpeed(rider) == 40; FlameTime(0.1);
            Check(lasting && BlazeSpeed(rider) == 30 && FlameBuff(rider, blazeBuff) == null, "C07B-3 Charisma " + charisma + ": and nothing after them");
        }
        Check(!BlazeReady(rider) && !FlameDeliver(rider, blazeAbility, rider) && FlameBuff(rider, blazeBuff) == null, "C07B-3 once per combat, however long the fight");
        EventBus.RaiseEvent<IPartyCombatHandler>(h => h.HandlePartyCombatStateChanged(false)); Check(BlazeReady(rider), "C07B-3 available again in the next fight");
        rider = BlazeRider(); UnitEntityData mount = FlameUnit("mount", false, 0, 30, 0); mount.Stats.Speed.BaseValue = 50; BlazeMount(rider, mount); FlameDeliver(rider, blazeAbility, rider); BlazeFollow(); BlazeFollow();
        Check(BlazeSpeed(mount) == 60 && BlazeSpeed(rider) == 30, "C07B-3 mounted: +10 feet on the mount, once");
        BlazeMount(null, null); BlazeFollow(); bool off = BlazeSpeed(mount) == 50 && BlazeSpeed(rider) == 40; BlazeMount(rider, mount); BlazeFollow();
        Check(off && BlazeSpeed(mount) == 60 && BlazeSpeed(rider) == 30, "C07B-3 dismounting and mounting again move it, never double it");
        FlameTime(6); Check(BlazeSpeed(mount) == 50 && BlazeSpeed(rider) == 30, "C07B-3 expiry takes it off the mount");
        rider = BlazeRider(); mount = FlameUnit("mount", false, 0, 30, 0); BlazeMount(rider, mount); FlameDeliver(rider, blazeAbility, rider); rider.Descriptor.State.LifeState = UnitLifeState.Dead; FlameTime(0);
        Check(BlazeSpeed(mount) == 30 && BlazeSpeed(rider) == 30 && FlameBuff(rider, blazeCombat) != null, "C07B-3 the cavalier's death ends the effect, not the fight's one use");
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
        // Cavalier's Charge decides between the rule's construction and its trigger; a raised attack carries its identity and its +2.
        if (raised) { object strikes = Get(effects, "qualifying"); strikes.GetType().GetMethod("Add").Invoke(strikes, new object[] { attack, System.Runtime.Serialization.FormatterServices.GetUninitializedObject(strikes.GetType().GetGenericArguments()[1]) }); bonus.AddBonus(2, null); }
        RulebookEventBus.OnEventAboutToTrigger(bonus);
        int total = rider.Stats.AdditionalAttackBonus.ModifiedValue - bare + bonus.BonusSources.Sum(source => source.Bonus);
        RulebookEventBus.OnEventDidTrigger(roll); roll.OnDidTrigger();
        return total;
    }
    static void BlazeChargeCases()
    {
        UnitEntityData rider = BlazeRider(), foe = FlameUnit("foe", true, 0, 10, 10); rider.Descriptor.Buffs.AddBuff(blazeCharge, rider, null);
        Check(BlazeAttack(rider, foe, true, true, false, true, false) == 2 && BlazeAttack(rider, foe, true, true, false, true, true) == 4, "C07B-3 control without Blaze: the stock +2 on foot, +4 with Cavalier's Charge");
        FlameDeliver(rider, blazeAbility, rider);
        Check(BlazeAttack(rider, foe, true, true, false, true, false) == 4, "C07B-3 on foot: +4 in total on the charge attack");
        Check(BlazeAttack(rider, foe, true, true, false, true, true) == 4, "C07B-3 mounted with Cavalier's Charge: still +4, never +6");
        Check(BlazeAttack(rider, foe, true, false, false, true, false) == 2 && BlazeAttack(rider, foe, false, true, false, true, false) == 2 && BlazeAttack(rider, foe, true, true, true, true, false) == 0, "C07B-3 a follow-up and an ordinary attack in the charge round keep the stock +2, an attack of opportunity gets nothing");
        var morale = rider.Stats.AdditionalAttackBonus.AddModifier(3, (Fact)null, "banner", ModifierDescriptor.Morale);
        Check(rider.Stats.AdditionalAttackBonus.ModifiedValue == 3 && BlazeAttack(rider, foe, true, true, false, true, false) == 4, "C07B-3 an independent morale bonus on attacks adds to the +4"); morale.Remove();
        FlameTime(6); Check(BlazeAttack(rider, foe, true, true, false, true, false) == 2, "C07B-3 after expiry the stock term is back");

        // Difficult terrain on the mount: range and pace of a mounted charge only.
        Type geometry = K("KingmakerMountedCombat.Integration.MountedChargeGeometry");
        Func<UnitEntityData, int> feet = unit => (int)Math.Round((float)Invoke(geometry, "MaximumRange", unit) / 0.3048f);
        rider = BlazeRider(); UnitEntityData mount = FlameUnit("mount", false, 0, 30, 0), stray = FlameUnit("stray", false, 0, 30, 0); mount.Stats.Speed.BaseValue = 50; stray.Stats.Speed.BaseValue = 50; BlazeMount(rider, mount);
        int clear = feet(mount); BlazeCondition(mount, UnitCondition.DifficultTerrain, true); int slow = feet(mount); FlameDeliver(rider, blazeAbility, rider); int blazing = feet(mount);
        Check(clear == 100 && slow == 50 && blazing == 120, "C07B-3 mounted charge range: 100 feet, 50 in difficult terrain, 120 there with Blaze (speed 60, unhalved)");
        Check(Math.Abs(mount.CombatSpeedMps - 60 * 0.3048f / 3f / 2f) < 0.001f, "C07B-3 the mount's ordinary speed stays halved in difficult terrain");
        BlazeCondition(mount, UnitCondition.DifficultTerrain, false); Check(feet(mount) == 120, "C07B-3 on normal ground only the +10 feet count");
        BlazeCondition(stray, UnitCondition.DifficultTerrain, true); Check(feet(stray) == 50, "C07B-3 another animal in difficult terrain is still slowed");
        BlazeCondition(mount, UnitCondition.DifficultTerrain, true); BlazeMount(null, null); BlazeFollow(); Check(feet(mount) == 50, "C07B-3 after dismounting the animal is slowed again");
    }

    static void BlazePersistenceCases()
    {
        FlamePersistenceSeams();
        UnitEntityData rider = BlazeRider(), mount = FlameUnit("mount", false, 0, 30, 0), foe = FlameUnit("foe", true, 0, 10, 10); rider.Stats.Charisma.BaseValue = 16; BlazeMount(rider, mount);
        rider.Descriptor.Buffs.AddBuff(blazePreference, rider, null); BlazeInitiative(rider, 20); BlazeCritical(rider, foe); bool waiting = !BlazeShakenBy(foe);
        rider.CombatState.Cooldown.Initiative = 0f; BlazeCritical(rider, foe); Check(waiting && BlazeShakenBy(foe), "C07B-2 no immediate action while he still waits to act; his critical hit afterwards has it");
        FlameDeliver(rider, blazeAbility, rider); FlameTime(1);
        Check(BlazeSpeed(mount) == 50, "C07B control: Rush and Blaze both on the mount before the save"); bool savedClean = false;
        blazeSaved = () => savedClean = BlazeSpeed(mount) == 30;
        FlameReload(rider); blazeSaved = null; BlazeFollow();
        Check(savedClean, "C07B the mount carries no speed modifier while the save is written");
        Check(BlazeSpeed(mount) == 50 && BlazeSpeed(rider) == 30 && Math.Abs(FlameBuff(rider, blazeBuff).TimeLeft.TotalSeconds - 17) < 0.01, "C07B-3 mid-buff reload: the bonus is applied once again, with the remaining 17 seconds");
        FlameBuff(foe, blazeShaken).Remove(); rider.CombatState.Cooldown.SwiftAction = 0f; BlazeCritical(rider, foe); BlazeInitiative(rider, 20);
        Check(!BlazeReady(rider) && !BlazeShakenBy(foe) && rider.Descriptor.Buffs.Enumerable.Count(b => b.Blueprint == blazeRush) == 1, "C07B a load gives none of the three once-per-combat uses back");
        FlameTime(5); Check(BlazeSpeed(mount) == 40 && !BlazeRushed(rider), "C07B-1 the loaded Rush still ends six seconds after the roll");
        rider = BlazeRider(); foe = FlameUnit("foe", true, 0, 10, 10); BlazeInitiative(rider, 20); FlameMove(rider, 25); BlazeCommand<UnitMoveTo>(rider, true); rider.CombatState.Cooldown.Initiative = 3f; bool rushed = BlazeRushed(rider); FlameReload(rider);
        Check(!rushed && !BlazeRushed(rider) && BlazeSpeed(rider) == 30, "C07B-1 a used-up Rush does not come back with a load");
        rider = BlazeRider(); mount = FlameUnit("mount", false, 0, 30, 0); BlazeMount(rider, mount); BlazeInitiative(rider, 20); FlameMove(mount, 25); BlazeCommand<UnitMoveTo>(mount, true); FlameReload(rider); BlazeFollow();
        Check(BlazeRushed(rider) && BlazeSpeed(mount) == 30, "C07B-1 a loaded Rush whose move is used keeps only its defense");
    }
}
