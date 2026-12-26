using System;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using KingmakerMountedCombat.Logging;
using TurnBased.Controllers;
using UnityEngine;

// Drive actual game callbacks with two mounted pairs. Observe the bonus sources
// delivered to each attack, never the internal clock or its reset methods.
public static class MountedRangedMovementBehavior
{
    private const float Tick = 1f / 16f;
    private static readonly MountedWorldService World = new MountedWorldService();
    private static readonly HorseCompanionBlueprintService Blueprints = new HorseCompanionBlueprintService();
    private static readonly GameMountedRelationshipService First = World.AddPair(), Second = World.AddPair();
    private static UnitMovementAgent Horse => First.Mount.View.MovementAgent;
    private static UnitMovementAgent Other => Second.Mount.View.MovementAgent;
    private static int passed, failed, told, observed;
    private static MountedRangedMovementService Service;

    private class Logger : IModLogger
    {
        public void Info(string message) => told++;
        public void Warning(string message) => Check(message, false);
        public void Error(string message) => Check(message, false);
        public void Exception(string context, Exception exception) => Check(context + " " + exception, false);
    }

    private static void Check(string label, bool ok)
    {
        if (ok) passed++; else failed++;
        Console.WriteLine((ok ? "PASS " : "FAIL ") + label);
    }

    private static void Frame()
    {
        Time.frameCount++;
        Game.Instance.TimeController.GameDeltaTime = Tick;
        Hooks.NativeMovementUpdatePrefix();
    }

    private static void Move(UnitMovementAgent agent, float x = 0.25f, float y = 0f, float z = 0f)
    {
        Hooks.RangedMovementPrefix(agent, out var state);
        agent.transform.position.x += x;
        agent.transform.position.y += y;
        agent.transform.position.z += z;
        // Native movement can clear both flags before returning.
        agent.IsCharging = agent.Forced = false;
        Hooks.RangedMovementPostfix(agent, state);
    }

    private static void Advance(float seconds, params UnitMovementAgent[] agents)
    {
        for (var elapsed = 0f; elapsed < seconds; elapsed += Tick)
        {
            Frame();
            foreach (var agent in agents) Move(agent);
        }
    }

    private static RuleCalculateAttackBonus Shot(string label, UnitEntityData actor, int expected,
        Action<RuleAttackRoll> change = null, bool preview = false, bool duplicate = false)
    {
        var roll = new RuleAttackRoll { Initiator = actor, Target = new UnitEntityData(),
            Weapon = new Weapon { Wielder = actor.Descriptor }, RuleAttackWithWeapon = new RuleAttackWithWeapon() };
        var rule = new RuleCalculateAttackBonus { Initiator = actor, Target = roll.Target, Weapon = roll.Weapon };
        change?.Invoke(roll);
        Rulebook.CurrentContext.PreviousEvent = preview ? null : roll;
        for (var i = 0; i < (duplicate ? 2 : 1); i++)
            EventBus.Raise<IGlobalRulebookHandler<RuleCalculateAttackBonus>>(handler => handler.OnEventAboutToTrigger(rule));
        Rulebook.CurrentContext.PreviousEvent = null;
        var source = expected == -2 ? Blueprints.MountedRangedMovementReducedSource : Blueprints.MountedRangedMovementSource;
        var entries = rule.BonusSources;
        Check(label + " (expected " + expected + ", received " + entries.Sum(entry => entry.Bonus) + ")",
            expected == 0 ? entries.Count == 0 : entries.Count == 1 && entries[0].Bonus == expected && entries[0].Source == source);
        return rule;
    }

    // One roll whose attack bonus is worked out several times, as when another mod does so before the roll's own body and leaves the
    // result in the roll. The last calculation is the one the roll keeps. A second roll can happen inside the first.
    private static void Recalculated(string label, UnitEntityData actor, int expected, bool nested = false, bool twice = false)
    {
        RuleAttackRoll New() => new RuleAttackRoll { Initiator = actor, Target = new UnitEntityData(),
            Weapon = new Weapon { Wielder = actor.Descriptor }, RuleAttackWithWeapon = new RuleAttackWithWeapon() };
        void Calculate(RuleAttackRoll roll)
        {
            var rule = new RuleCalculateAttackBonus { Initiator = actor, Target = roll.Target, Weapon = roll.Weapon };
            Rulebook.CurrentContext.PreviousEvent = roll;
            for (var i = 0; i < (twice ? 2 : 1); i++)
                EventBus.Raise<IGlobalRulebookHandler<RuleCalculateAttackBonus>>(handler => handler.OnEventAboutToTrigger(rule));
            Rulebook.CurrentContext.PreviousEvent = null;
            roll.AttackBonusRule = rule;
            var source = expected == -2 ? Blueprints.MountedRangedMovementReducedSource : Blueprints.MountedRangedMovementSource;
            Check(label + ": each calculation has the one entry", expected == 0 ? rule.BonusSources.Count == 0 :
                rule.BonusSources.Count == 1 && rule.BonusSources[0].Bonus == expected && rule.BonusSources[0].Source == source);
        }
        int applied = Service.AppliedCount, lines = told, seen = observed, rolls = nested ? 2 : 1;
        RuleAttackRoll first = New(), inner = New();
        Calculate(first);
        if (nested) { Calculate(inner); Calculate(inner); }
        Calculate(first);
        Calculate(first);
        Check(label + ": counted, logged and observed once for each roll", Service.AppliedCount - applied == (expected == 0 ? 0 : rolls) &&
            told - lines == rolls && observed - seen == rolls);
        Check(label + ": the record names the rule the roll keeps", Service.LastRecord.Rule == (nested ? inner : first).AttackBonusRule);
    }

    // The rider's feat changes between two calculations of one roll: each entry is right, the roll counts once, and the last judgement is told.
    private static void Rejudged(UnitEntityData actor)
    {
        var roll = new RuleAttackRoll { Initiator = actor, Target = new UnitEntityData(),
            Weapon = new Weapon { Wielder = actor.Descriptor }, RuleAttackWithWeapon = new RuleAttackWithWeapon() };
        int Calculate()
        {
            var rule = new RuleCalculateAttackBonus { Initiator = actor, Target = roll.Target, Weapon = roll.Weapon };
            Rulebook.CurrentContext.PreviousEvent = roll;
            EventBus.Raise<IGlobalRulebookHandler<RuleCalculateAttackBonus>>(handler => handler.OnEventAboutToTrigger(rule));
            Rulebook.CurrentContext.PreviousEvent = null;
            roll.AttackBonusRule = rule;
            return rule.BonusSources.Count == 1 ? rule.BonusSources[0].Bonus : 0;
        }
        int applied = Service.AppliedCount, lines = told, seen = observed;
        var first = Calculate();
        actor.Descriptor.Progression.Features.Add(Blueprints.MountedArcheryFeature);
        var second = Calculate();
        actor.Descriptor.Progression.Features.Remove(Blueprints.MountedArcheryFeature);
        Check("A judgement that changes between two calculations of a roll", first == -4 && second == -2);
        Check("The roll counts once, and the log ends with what it keeps", Service.AppliedCount - applied == 1 && told - lines == 2 &&
            observed - seen == 2 && Service.LastRecord.Contribution == -2 && Service.LastRecord.Rule == roll.AttackBonusRule);
    }

    private static void Party(bool inCombat)
    {
        Game.Instance.Player.IsInCombat = inCombat;
        EventBus.Raise<IPartyCombatHandler>(handler => handler.HandlePartyCombatStateChanged(inCombat));
    }

    private static void TurnBased(bool enabled)
    {
        CombatController.IsTurnBased = enabled;
        World.Visit(pair => pair.Relationship.ObserveNativeTurnBasedModeChanged(enabled));
    }

    private static void CombatBoundaries()
    {
        Advance(4, Horse, Other);
        Shot("Four seconds of normal movement", First.Rider, -4);
        Shot("Same travel with Mounted Archery", Second.Rider, -2);
        First.Mount.IsInCombat = false;
        EventBus.Raise<IUnitCombatHandler>(handler => handler.HandleUnitLeaveCombat(First.Mount));
        Check("Only the departing unit's pair cancels its command", First.Cancellations == 1 && Second.Cancellations == 0);
        Shot("The horse left combat while its rider kept shooting", First.Rider, -4);
        Shot("The other rider is unaffected", Second.Rider, -2);
        First.Mount.IsInCombat = true;
        EventBus.Raise<IUnitCombatHandler>(handler => handler.HandleUnitJoinCombat(First.Mount));
        Shot("The horse rejoined the same encounter", First.Rider, -4);
        Second.Rider.IsInCombat = false;
        EventBus.Raise<IUnitCombatHandler>(handler => handler.HandleUnitLeaveCombat(Second.Rider));
        Second.Rider.IsInCombat = true;
        EventBus.Raise<IUnitCombatHandler>(handler => handler.HandleUnitJoinCombat(Second.Rider));
        Shot("The rider rejoined the same encounter", Second.Rider, -2);
        Party(true);
        Shot("Another party join notification preserves travel", First.Rider, -4);
        Party(false);
        Advance(4, Other);
        Party(true);
        Shot("Leaving combat clears prior travel", First.Rider, 0);
        Shot("Exploration movement is free in the next encounter", Second.Rider, 0);
    }

    private static void SceneClock()
    {
        Advance(4, Other);
        Game.Instance.IsPaused = true;
        Advance(8, Horse);
        Game.Instance.IsPaused = false;
        Shot("Pause freezes the clock", Second.Rider, -2);
        Shot("Pause excludes displacement", First.Rider, 0);
        Game.Instance.CurrentMode = GameModeType.Cutscene;
        Shot("Scripted rolls are exempt", Second.Rider, 0);
        Advance(2.75f - Tick, Horse);
        Game.Instance.CurrentMode = GameModeType.Default;
        Shot("A short scene keeps the unexpired part of the ride", Second.Rider, -2);
        Game.Instance.CurrentMode = GameModeType.Cutscene;
        Advance(Tick, Horse);
        Game.Instance.CurrentMode = GameModeType.Default;
        Shot("At 2.75 seconds idle exactly 3.25 seconds remain", Second.Rider, 0);
        Advance(4, Other);
        Game.Instance.CurrentMode = GameModeType.Cutscene;
        Advance(10, Horse);
        Game.Instance.CurrentMode = GameModeType.Default;
        Shot("An unpaused ten-second scene expires the whole prior ride", Second.Rider, 0);
        Shot("Scripted travel during that scene earns no penalty", First.Rider, 0);
    }

    private static void BackgroundScenes()
    {
        // A background cutscene can run native commands without leaving Default mode.
        var scriptedMove = new UnitMoveTo { Executor = First.Mount, Cutscene = true, IsMoveUnit = true };
        First.Mount.Commands.Move = scriptedMove;
        Second.Mount.Commands.Move = new UnitMoveTo { Executor = Second.Mount, CreatedByPlayer = true, IsMoveUnit = true };
        Second.Mount.Commands.Queue.AddLast(new UnitMoveTo { Executor = Second.Mount, Cutscene = true });
        Advance(4, Horse, Other);
        First.Mount.Commands.Move = Second.Mount.Commands.Move = null;
        Second.Mount.Commands.Queue.Clear();
        Shot("Background scene movement earns no travel for a later player shot", First.Rider, 0);
        Shot("Simultaneous player movement with a scene move queued", Second.Rider, -2);

        var attack = new UnitAttack { Executor = Second.Rider, Cutscene = true };
        Second.Rider.Commands.Standard = attack;
        Action<RuleAttackRoll> matchAttack = roll =>
        {
            attack.TargetUnit = roll.Target;
            attack.PlannedAttack.Weapon = roll.Weapon;
        };
        Shot("A scripted attack waiting to start does not exempt other shots", Second.Rider, -2, matchAttack);
        attack.IsStarted = true;
        Shot("Background scene attack after ordinary travel", Second.Rider, 0, matchAttack);
        Shot("Another target during a scripted attack", Second.Rider, -2, roll => attack.PlannedAttack.Weapon = roll.Weapon);
        Shot("Another weapon during a scripted attack", Second.Rider, -2, roll => attack.TargetUnit = roll.Target);
        Shot("An independent reaction to the same target", Second.Rider, -2, roll =>
        {
            matchAttack(roll);
            roll.RuleAttackWithWeapon.IsAttackOfOpportunity = true;
        });
        Shot("An independent roll without a weapon attack parent", Second.Rider, -2, roll =>
        {
            matchAttack(roll);
            roll.RuleAttackWithWeapon = null;
        });
        attack.IsFinished = true;
        Shot("A completed scripted attack does not exempt the next shot", Second.Rider, -2, matchAttack);
        attack = new UnitAttack { Executor = Second.Rider, IsStarted = true, Cutscene = true, CreatedByPlayer = true };
        Second.Rider.Commands.Standard = attack;
        Shot("A player order created in a cutscene context remains eligible", Second.Rider, -2, matchAttack);
        Second.Rider.Commands.Standard = null;
        Shot("Ordinary shot retains prior travel after a scripted attack", Second.Rider, -2);

        // A Standard command can also steer the mount during its approach. Only that movement is scripted.
        Second.Mount.Commands.Standard = new UnitAttack { Executor = Second.Mount, Cutscene = true, IsMoveUnit = true };
        Shot("The rider can still fire normally during the mount's scripted approach", Second.Rider, -2);
        Advance(3, Other);
        Second.Mount.Commands.Standard = null;
        Shot("Travel expires during a background scene approach", Second.Rider, 0);
        scriptedMove.IsMoveUnit = false;
        First.Mount.Commands.Move = scriptedMove;
        Second.Mount.Commands.Move = new UnitMoveTo { Executor = Second.Mount, Cutscene = true, IsMoveUnit = true, AiAction = new object() };
        Advance(4, Horse, Other);
        First.Mount.Commands.Move = Second.Mount.Commands.Move = null;
        Shot("A scene command that has not begun steering leaves ordinary travel intact", First.Rider, -4);
        Shot("AI movement in a cutscene context remains eligible", Second.Rider, -2);
        Advance(6);
    }

    private static void CarriedSpellApproaches()
    {
        void Begin(GameMountedRelationshipService pair, bool scripted)
        {
            var spell = new UnitUseAbility { Executor = pair.Rider, Cutscene = scripted, CreatedByPlayer = !scripted };
            var move = new UnitMoveTo { Executor = pair.Mount, CreatedByPlayer = true, IsMoveUnit = true };
            pair.Rider.Commands.Standard = spell;
            pair.Mount.Commands.Move = move;
            pair.carriedApproach = new MountedCarriedApproach { Command = spell, DelegatedMove = move };
        }

        void Interrupt(GameMountedRelationshipService pair)
        {
            var approach = pair.carriedApproach;
            approach.Command.IsFinished = approach.DelegatedMove.IsFinished = true;
            pair.Rider.Commands.Standard = null;
            if (pair.Mount.Commands.Move == approach.DelegatedMove) pair.Mount.Commands.Move = null;
            pair.carriedApproach = null;
        }

        Begin(First, true);
        Begin(Second, false);
        Advance(4, Horse, Other);
        Interrupt(First);
        Interrupt(Second);
        Shot("Interrupted scripted spell approach adds no movement to the next shot", First.Rider, 0);
        Shot("Simultaneous player spell approach still counts with Mounted Archery", Second.Rider, -2);
        Advance(6);

        Advance(3.25f, Horse);
        Begin(First, true);
        Advance(2, Horse);
        // The first tick of a replacement player move takes the rider just over the allowance.
        First.Mount.Commands.Move = new UnitMoveTo { Executor = First.Mount, CreatedByPlayer = true, IsMoveUnit = true };
        Advance(Tick, Horse);
        Interrupt(First);
        First.Mount.Commands.Move = null;
        Shot("Player movement before and after the script counts even during a handoff", First.Rider, -4);
        Advance(6);
    }

    private static void AttackRolls()
    {
        Advance(3.25f, Horse);
        var before = Shot("One move plus the endpoint allowance", First.Rider, 0);
        Advance(Tick, Horse);
        Shot("First penalty after the allowance, delivered twice", First.Rider, -4, duplicate: true);
        Check("Earlier attack remains final", before.BonusSources.Count == 0);
        Shot("Stationary second pair", Second.Rider, 0);
        Shot("The mount's attack", First.Mount, 0);
        Shot("Unrelated unit", new UnitEntityData(), 0);
        Shot("Preview", First.Rider, 0, preview: true);
        Shot("A roll that already holds an earlier calculation", First.Rider, -4, roll => roll.AttackBonusRule = new RuleCalculateAttackBonus());
        Recalculated("Calculated three times", First.Rider, -4);
        Recalculated("Calculated three times, each delivered twice", First.Rider, -4, twice: true);
        Recalculated("Calculated again after a roll inside it", First.Rider, -4, nested: true);
        Rejudged(First.Rider);
        Shot("Different target", First.Rider, 0, roll => roll.Target = new UnitEntityData());
        Shot("Unwielded weapon", First.Rider, 0, roll => roll.Weapon.Wielder = null);
        Shot("Natural attack", First.Rider, 0, roll => roll.Weapon.Blueprint.IsNatural = true);
        Shot("Melee attack", First.Rider, 0, roll => roll.Weapon.Blueprint.IsRanged = false);
        foreach (var category in new[] { WeaponCategory.Ray, WeaponCategory.Touch, WeaponCategory.Bomb, WeaponCategory.KineticBlast })
            Shot("Proxy " + category, First.Rider, 0, roll => roll.Weapon.Blueprint.Category = category);
        Blueprints.Available = false;
        Shot("Feat withdrawn", First.Rider, 0);
        Blueprints.Available = true;
        Advance(2.75f - Tick);
        Shot("Stopped to shoot", First.Rider, -4);
        Advance(Tick);
        Shot("Expired while stationary", First.Rider, 0);
    }

    private static void MovementFilters()
    {
        for (var elapsed = 0f; elapsed < 4; elapsed += Tick)
        {
            Frame();
            Horse.Forced = Other.IsCharging = true;
            Move(Horse);
            Move(Other);
        }
        Shot("Force mode ended inside a movement tick", First.Rider, 0);
        Shot("Charge ended inside a movement tick", Second.Rider, 0);
        for (var elapsed = 0f; elapsed < 4; elapsed += Tick)
        {
            Frame();
            Move(Horse, 0);
            Move(Other, 0, 1);
        }
        Shot("Blocked mount", First.Rider, 0);
        Shot("Vertical displacement only", Second.Rider, 0);
        Advance(4, new UnitMovementAgent { Unit = First.Mount.View }, Second.Rider.View.MovementAgent);
        Shot("Stale movement agent", First.Rider, 0);
        Shot("Moving the rider's own agent", Second.Rider, 0);
        Advance(2, Horse, Horse);
        Shot("Repeated callbacks in one frame", First.Rider, 0);
        Advance(1);
        Advance(2, Horse);
        Shot("Two trips separated by a stop", First.Rider, -4);
        First.State = RelationshipState.Unmounted;
        Shot("Dismounted rider", First.Rider, 0);
        First.MountAgain();
        First.State = RelationshipState.Mounted;
        Shot("Remount with the same actor IDs", First.Rider, 0);
    }

    private static void Modes(MountedRangedMovementService service)
    {
        PatchBridge.Persistence.CombatRestorationPending = true;
        Advance(4, Horse);
        PatchBridge.Persistence.CombatRestorationPending = false;
        Shot("Displacement while restoring combat", First.Rider, 0);
        Advance(4, Horse);
        service.Enabled = false;
        Shot("Disabled during combat", First.Rider, 0);
        service.Enabled = true;
        Shot("Re-enabled without old travel", First.Rider, 0);
        First.Mount.IsInCombat = Second.Rider.IsInCombat = false;
        Advance(4, Horse, Other);
        First.Mount.IsInCombat = Second.Rider.IsInCombat = true;
        Shot("Mount joined late", First.Rider, -4);
        Shot("Rider joined late", Second.Rider, -2);
        TurnBased(true);
        Shot("No turn grant despite earlier real-time movement", First.Rider, 0);
        World.UnifiedTurn.Grant(First, 3.25f);
        Shot("Turn-based allowance", First.Rider, 0);
        World.UnifiedTurn.Grant(First, 4);
        World.UnifiedTurn.Grant(Second, 4);
        Shot("Turn-based penalty", First.Rider, -4);
        Shot("Turn-based Mounted Archery", Second.Rider, -2);
        Recalculated("Turn-based, calculated three times", First.Rider, -4);
        Recalculated("Turn-based with Mounted Archery, calculated three times", Second.Rider, -2, nested: true);
        World.UnifiedTurn.Grant(First, 3);
        Recalculated("Turn-based after one move, calculated three times", First.Rider, 0);
        World.UnifiedTurn.Grant(First, 5, step: 0.375f, force: 1.5f);
        Shot("Five-foot step and forced travel excluded", First.Rider, 0);
        World.UnifiedTurn.Grant(First, 4, stale: true);
        Shot("Stale allocation", First.Rider, 0);
        TurnBased(false);
        Shot("Mode change clears real-time history", First.Rider, 0);
        Shot("Turn travel cannot substitute for real-time travel", Second.Rider, 0);
        for (var elapsed = 0f; elapsed < 4; elapsed += Tick) { Frame(); Move(Horse, 0, 0, 1); }
        Shot("Ordinary travel along the Z axis", First.Rider, -4);
    }

    public static int Main()
    {
        PatchBridge.World = World;
        Second.Rider.Descriptor.Progression.Features.Add(Blueprints.MountedArcheryFeature);
        EventBus.Subscribe(new Lifecycle());
        using (var service = new MountedRangedMovementService(Blueprints, World, new Logger()) { Enabled = true })
        {
            Service = service;
            service.Observed += record => observed++;
            CombatBoundaries();
            SceneClock();
            BackgroundScenes();
            CarriedSpellApproaches();
            AttackRolls();
            MovementFilters();
            Modes(service);
        }
        Shot("Disposed service", First.Rider, 0);
        Console.WriteLine("MOUNTED RANGED MOVEMENT BEHAVIOR PASS=" + passed + " FAIL=" + failed + " (simulated game)");
        return failed == 0 && passed > 0 ? 0 : 1;
    }
}
