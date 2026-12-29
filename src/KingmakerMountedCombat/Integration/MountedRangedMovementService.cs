using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints.Facts;
using TurnBased.Controllers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // One attack roll's mounted ranged-movement reading, kept for diagnostics and native evidence.
    internal sealed class MountedRangedMovementRecord
    {
        internal string Rider, Mount, Weapon, Allocation;
        internal MountedRangedMovementOutcome Outcome;
        internal int Contribution, Round;
        internal float NormalTravelSeconds;
        internal bool OwnsMountedArchery, Counted;
        internal RuleCalculateAttackBonus Rule;
    }

    // The mounted ranged-motion rule (Domain MountedRangedMovementPolicy). It applies to every active mounted rider, with
    // or without Mounted Combat or Mounted Archery. The turn-based allocation and real-time movement window feed
    // the same per-roll decision. Neither path spends an action or changes a movement counter.
    //
    // The seam: the native RuleAttackRoll.OnTrigger triggers RuleCalculateAC, then exactly one RuleCalculateAttackBonus for
    // the roll, whose OnTrigger triggers RuleCalculateAttackBonusWithoutTarget; a native critical confirmation reuses that
    // AttackBonus and an extra Manyshot projectile reuses the whole AttackRoll. A global about-to-trigger handler on
    // RuleCalculateAttackBonus whose enclosing event is the same attacker's roll adds one BonusSource through the native
    // AddBonus. That includes a calculation a mod makes for the roll before its body runs (Gunslinger's Dead Shot, on an
    // auto-hit delivery whose own body computes no bonus), also when the mod stores it in the roll: the native calculation
    // then replaces it and needs the entry of its own. The entry is part of that one rule only: no stat modifier, no
    // aggregate AttackBonusPenalty, nothing to clean up. Character-sheet and tooltip previews have no enclosing roll and
    // never see it. However often a roll is calculated, it is counted once, and logged and observed once as long as the
    // judgement stays the same. A later calculation that judges otherwise is told too, because the roll keeps the last.
    internal sealed class MountedRangedMovementService : IGlobalRulebookHandler<RuleCalculateAttackBonus>, IDisposable
    {
        private readonly HorseCompanionBlueprintService blueprints;
        private readonly MountedWorldService world;
        private readonly IModLogger logger;
        private readonly HashSet<string> reportedFailures = new HashSet<string>(StringComparer.Ordinal);
        private bool disposed, enabled;
        private int movementFrame = -1;
        private readonly MountedBoundedFaultReport movementFault = new MountedBoundedFaultReport();
        // The record of each roll that was judged, for as long as the game keeps the roll. Rolls can nest.
        private readonly ConditionalWeakTable<RuleAttackRoll, MountedRangedMovementRecord> judged = new ConditionalWeakTable<RuleAttackRoll, MountedRangedMovementRecord>();

        internal MountedRangedMovementService(HorseCompanionBlueprintService blueprints, MountedWorldService world, IModLogger logger)
        {
            this.blueprints = blueprints ?? throw new ArgumentNullException(nameof(blueprints));
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            EventBus.Subscribe(this);
            Current = this;
        }

        internal static MountedRangedMovementService Current { get; private set; }
        internal bool Enabled
        {
            get => enabled;
            set { enabled = value; if (!value) ResetRealTime(); }
        }
        internal int AppliedCount { get; private set; }
        internal MountedRangedMovementRecord LastRecord { get; private set; }
        internal event Action<MountedRangedMovementRecord> Observed;

        internal void ResetRealTime()
        {
            movementFrame = -1;
            for (var i = 0; i < world.PairCount; i++)
                world.PairAt(i).Relationship.MountingInstance?.RealTimeTravel.Reset();
        }

        // UnitMoveController.Tick runs even for a stationary party. Advance the window once per gameplay frame,
        // before any of the individual movers, so waiting to fire expires old legs even without another move.
        internal void BeginMovementFrame(MountedPersistenceService persistence)
        {
            movementFrame = -1;
            if (!Enabled || disposed) return;
            try
            {
                var game = Game.Instance;
                if (game?.Player?.IsInCombat != true || game.IsPaused ||
                    (game.CurrentMode != GameModeType.Default && game.CurrentMode != GameModeType.Cutscene) ||
                    CombatController.IsInTurnBasedCombat()) return;
                var delta = game.TimeController.GameDeltaTime;
                var frame = Time.frameCount;
                persistence?.AdvancePendingRangedTravel(frame, delta);
                for (var i = 0; i < world.PairCount; i++)
                    world.PairAt(i).Relationship.MountingInstance?.RealTimeTravel.BeginFrame(frame, delta);
                // Unpaused cutscenes advance game time, but scripted movement earns no travel.
                if (game.CurrentMode == GameModeType.Default) movementFrame = frame;
            }
            catch (Exception error) { ReportMovementFault(error); }
        }

        internal struct MovementTick
        {
            internal MountedRealTimeTravel Travel;
            internal Vector3 Start;
        }

        // Observe the physical mount only. Force mode and charging can end inside the tick, so inspect them here.
        internal MovementTick BeforeMovement(UnitMovementAgent agent)
        {
            try
            {
                if (movementFrame < 0 || movementFrame != Time.frameCount) return default;
                var mount = agent.Unit?.EntityData;
                if (mount == null) return default;
                // The controller visits every moving creature. Scan the small roster by reference without formatting
                // an actor ID or allocating an owner query for each one.
                for (var i = 0; i < world.PairCount; i++)
                {
                    var pair = world.PairAt(i).Relationship;
                    if (pair.State != RelationshipState.Mounted || !ReferenceEquals(pair.Mount, mount)) continue;
                    if (!ReferenceEquals(mount.View?.MovementAgent, agent) ||
                        agent.IsCharging || MountedMovementStateAdapter.IsForcedMovement(agent) || ScriptedMovement(pair)) return default;
                    return new MovementTick { Travel = pair.MountingInstance.RealTimeTravel, Start = agent.transform.position };
                }
                return default;
            }
            catch (Exception error) { ReportMovementFault(error); return default; }
        }

        internal void AfterMovement(UnitMovementAgent agent, MovementTick tick)
        {
            if (tick.Travel == null) return;
            try
            {
                var end = agent.transform.position;
                tick.Travel.RecordMovement(Time.frameCount, end.x - tick.Start.x, end.z - tick.Start.z);
            }
            catch (Exception error) { ReportMovementFault(error); }
        }

        private void ReportMovementFault(Exception error) =>
            movementFault.Report(logger.Exception, "Mounted ranged movement observation", error);

        // A background scene runs in Default mode. Attribute its work to the native command on this actor.
        // Merely having a scene in progress or a command queued is insufficient.
        private static bool SceneCommand(UnitCommand command, UnitEntityData actor) =>
            command.Cutscene && !command.IsFinished && ReferenceEquals(command.Executor, actor) &&
            !command.CreatedByPlayer && command.AiAction == null && command.GetType().Assembly == typeof(UnitCommand).Assembly;

        private static bool ScriptedMovement(GameMountedRelationshipService pair)
        {
            var mount = pair.Mount;
            var commands = mount.Commands;
            if (commands == null) return false;
            // TickApproaching marks the steering command, including approaches outside the Move slot.
            foreach (var command in commands.Raw)
            {
                if (command?.IsMoveUnit != true) continue;
                if (SceneCommand(command, mount)) return true;
                // A delegated approach is marked CreatedByPlayer even when a scene ordered the rider's spell.
                var parent = pair.CombatOwner?.Interactions.CommandCarriedBy(command);
                if (parent != null && SceneCommand(parent, pair.Rider)) return true;
            }
            return false;
        }

        // UnitAttack.OnAction triggers its RuleAttackWithWeapon before advancing to the next planned weapon.
        // Reactions and independent rolls (e.g. Dead Shot probes) can use the same target and weapon.
        private static bool ScriptedAttack(RuleAttackRoll roll) =>
            roll.RuleAttackWithWeapon?.IsAttackOfOpportunity == false && roll.Initiator.Commands?.Standard is UnitAttack attack &&
            attack.IsStarted && SceneCommand(attack, roll.Initiator) &&
            ReferenceEquals(attack.TargetUnit, roll.Target) && ReferenceEquals(attack.PlannedAttack?.Weapon, roll.Weapon);

        public void OnEventAboutToTrigger(RuleCalculateAttackBonus evt)
        {
            if (disposed || !Enabled || evt == null) return;
            try { Apply(evt); }
            catch (Exception exception)
            {
                // The rulebook would swallow this; report each distinct fault once and leave the roll native.
                if (reportedFailures.Add(exception.GetType().FullName + ":" + exception.Message))
                    logger.Exception("Mounted ranged movement attack bonus", exception);
            }
        }

        public void OnEventDidTrigger(RuleCalculateAttackBonus evt) { }

        public void Dispose()
        {
            if (disposed) return;
            Enabled = false;
            disposed = true;
            if (ReferenceEquals(Current, this)) Current = null;
            EventBus.Unsubscribe(this);
        }

        private void Apply(RuleCalculateAttackBonus evt)
        {
            var roll = Rulebook.CurrentContext?.PreviousEvent as RuleAttackRoll;
            // A calculation for a committed roll: the roll's own, or one that a mod makes for it before its body.
            if (!MountedRangedMovementPolicy.CommittedRollCalculation(roll != null,
                roll != null && ReferenceEquals(roll.Initiator, evt.Initiator) && ReferenceEquals(roll.Target, evt.Target) && ReferenceEquals(roll.Weapon, evt.Weapon))) return;
            var rider = evt.Initiator;
            var pair = world.ForActor(rider)?.Relationship;
            var activeRider = pair != null && pair.State == RelationshipState.Mounted && ReferenceEquals(pair.Rider, rider) && pair.Mount != null;
            if (!activeRider) return;
            var weapon = evt.Weapon?.Blueprint;
            var qualifying = weapon != null && MountedRangedMovementPolicy.QualifyingRangedWeaponAttack(
                evt.Weapon.Wielder != null && ReferenceEquals(evt.Weapon.Wielder, rider.Descriptor), weapon.IsRanged, weapon.IsNatural,
                IsSpellProxyCategory(weapon.Category));
            if (!qualifying) return;

            var mount = pair.Mount;
            var turnBased = CombatController.IsInTurnBasedCombat();
            float travel = 0f;
            string allocation = null;
            bool current;
            if (turnBased)
                current = world.UnifiedTurn.TryReadCurrentMountTravel(mount, rider, out travel, out allocation);
            else
            {
                // As with movement orders, party combat suffices. The two actors can join at different times.
                if (Game.Instance?.Player?.IsInCombat != true || Game.Instance.CurrentMode == GameModeType.Cutscene ||
                    pair.MountingInstance == null || ScriptedAttack(roll)) return;
                travel = pair.MountingInstance.RealTimeTravel.NormalTravelSeconds;
                allocation = "last-6s";
                current = true;
            }
            var owns = blueprints.MountedArcheryFeature != null && rider.Descriptor.Progression.Features.HasFact(blueprints.MountedArcheryFeature);
            var facts = new MountedRangedMovementFacts
            {
                Available = blueprints.IsMountedArcheryAvailable(), ActiveRider = true, QualifyingAttack = true,
                CurrentAllocation = current, NormalTravelSeconds = travel, OwnsMountedArchery = owns
            };
            int contribution;
            var outcome = MountedRangedMovementPolicy.Evaluate(facts, out contribution);
            // Keep ordinary stationary real-time attacks out of the diagnostic log.
            if (outcome == MountedRangedMovementOutcome.Unavailable || (!turnBased && travel == 0f)) return;
            Fact source = null;
            if (contribution != 0)
            {
                source = owns ? blueprints.MountedRangedMovementReducedSource : blueprints.MountedRangedMovementSource;
                // A rule is triggered once; this refuses a second contribution should any path deliver it twice.
                if (evt.BonusSources != null && evt.BonusSources.Any(entry => ReferenceEquals(entry.Source, blueprints.MountedRangedMovementSource) ||
                    ReferenceEquals(entry.Source, blueprints.MountedRangedMovementReducedSource))) return;
                evt.AddBonus(contribution, source);
            }
            // Another calculation of a roll already judged: its record names the rule that the roll keeps, and nothing is told twice.
            var again = judged.TryGetValue(roll, out var known);
            if (again && known.Contribution == contribution)
            {
                known.Rule = evt;
                return;
            }
            var counted = again && known.Counted;
            if (contribution != 0 && !counted) AppliedCount++;
            var record = new MountedRangedMovementRecord
            {
                Rider = rider.UniqueId, Mount = mount.UniqueId, Weapon = weapon.name, Allocation = allocation, Outcome = outcome,
                Contribution = contribution, NormalTravelSeconds = travel, OwnsMountedArchery = owns, Rule = evt, Counted = counted || contribution != 0,
                Round = turnBased ? Game.Instance.TurnBasedCombatController?.RoundNumber ?? 0 : 0
            };
            judged.Remove(roll);
            judged.Add(roll, record);
            LastRecord = record;
            logger.Info("Mounted ranged movement: rider=" + record.Rider + ";mount=" + record.Mount + ";weapon=" + record.Weapon +
                ";mode=" + (turnBased ? "TB" : "RT") + ";allocation=" + (allocation ?? "none") + ";normalTravel=" + travel.ToString("R") +
                ";threshold=" + MountedRangedMovementPolicy.SecondMoveThresholdSeconds.ToString("R") + ";mountedArchery=" + owns +
                ";outcome=" + outcome + ";contribution=" + contribution + ";round=" + record.Round + ".");
            Observed?.Invoke(record);
        }

        // Proxy weapons that abilities create for rays, touch spells, kinetic blasts and alchemist bombs.
        private static bool IsSpellProxyCategory(WeaponCategory category) =>
            category == WeaponCategory.Ray || category == WeaponCategory.Touch || category == WeaponCategory.KineticBlast || category == WeaponCategory.Bomb;
    }
}
