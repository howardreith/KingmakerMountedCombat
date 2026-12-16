using System;
using System.Collections;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        private readonly JObject strike = new JObject();
        private NativeModeTransitionProbe strikeMode;
        private Phase3dHorseScenarioTranche.NativeAutomaticEndProbe strikeEnd;
        private int? riderInit, horseInit;
        private TurnController endedStrikeTurn;

        private bool PrepareStrike(Game game)
        {
            if (!ReferenceEquals(fixtureEvidence["strike"], strike)) throw new InvalidOperationException("Strike evidence detached");
            if (!fixtureAdmission.StrikeTurns) return true;
            if (game.Player.IsInCombat) throw new InvalidOperationException("Strike preparation in combat");
            if (strikeMode == null) strikeMode = new NativeModeTransitionProbe(true);
            if (!strikeMode.TemporaryValueIsCurrent) { strikeMode.DispatchTemporaryValueIfRequired(); return false; }
            strikeEnd = new Phase3dHorseScenarioTranche.NativeAutomaticEndProbe(false);
            var rider = fixtureAdmission.Rider.Stats.Initiative;
            var horse = fixtureAdmission.Horse.Stats.Initiative;
            riderInit = rider.BaseValue;
            horseInit = horse.BaseValue;
            // Same pre-combat native initiative fixture as Sprint 7. No turn, action
            // or preparation is granted to either member.
            rider.BaseValue = request.Scenario == "cavalier-strike-rider" ? 40 : -40;
            horse.BaseValue = -rider.BaseValue;
            return true;
        }

        private void ReleaseStrikeMode()
        {
            if (strikeMode == null) return;
            try
            {
                try { if (riderInit.HasValue) fixtureAdmission.Rider.Stats.Initiative.BaseValue = riderInit.Value; }
                finally { if (horseInit.HasValue) fixtureAdmission.Horse.Stats.Initiative.BaseValue = horseInit.Value; }
            }
            finally
            {
                try { strikeEnd?.Dispose(); }
                finally { strikeMode.Dispose(); }
            }
            var prior = strikeMode.OriginalRawCacheHadValue ? (bool?)strikeMode.OriginalValue : null;
            strike["modeChanged"] = strikeMode.TemporaryDeliveryAttempted;
            strike["callbackRestored"] = strikeMode.RestoreDeliveryCompleted;
            strike["preferencesSame"] = strikeMode.TemporaryDeliveryAttempted ? strikeMode.PersistedValueUnchanged :
                strikeMode.PersistedMatchesOriginal;
            strike["modeCacheRestored"] = prior == strikeMode.CurrentRawCacheValue;
            strike["endCacheRestored"] = strikeEnd?.Restored == true && strikeEnd.MatchesOriginal;
            strike["restored"] = (bool)strike["endCacheRestored"] && (bool)strike["modeCacheRestored"] &&
                (bool)strike["preferencesSame"] && strikeMode.TemporaryDeliveryAttempted == strikeMode.RestoreDeliveryCompleted &&
                fixtureAdmission.Rider.Stats.Initiative.BaseValue == riderInit && fixtureAdmission.Horse.Stats.Initiative.BaseValue == horseInit;
            strikeMode = null;
            if (!(bool)strike["restored"]) throw new InvalidOperationException("Strike mode restoration");
        }

        private bool StrikeRiderTurn()
        {
            var controller = Game.Instance.TurnBasedCombatController;
            var turn = controller.CurrentTurn;
            var unit = turn?.Unit;
            if (unit == null || !CombatController.IsInTurnBasedCombat()) return false;
            if (unit == fixtureAdmission.Rider) return Chunk7NativeFixture.ReadyForTurnInput(turn);
            if (turn != endedStrikeTurn && unit.IsDirectlyControllable && unit.Commands.Empty && !unit.AreHandsBusyWithAnimation &&
                turn.CanEndTurnAndNoActing() && !controller.WaitingForUI && Phase3dHorseScenarioTranche.GetPendingNextUnit(controller) == null)
            {
                var lease = fixtureTargets.NonPairPartyAiLease;
                if (unit != fixtureAdmission.Horse && !(lease.OwnsExactMember(unit) && lease.ValidateActive()))
                    throw new InvalidOperationException("Foreign turn");
                Game.Instance.PauseBind();
                endedStrikeTurn = turn;
            }
            return false;
        }

        // Select a point before provisioning. Never move an actor to manufacture a lane.
        private Vector3 StrikePoint()
        {
            var start = fixtureAdmission.Horse.Position;
            foreach (float radius in new[] { 9f, 8f, 7.5f })
                for (int angle = 0; angle < 360; angle += 15)
                {
                    var wanted = start + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                    var near = ObstacleAnalyzer.GetNearestNode(wanted);
                    var point = near.clampedPosition;
                    if (near.node == null || !near.node.Walkable || (point - wanted).sqrMagnitude > .09f ||
                        ObstacleAnalyzer.TraceAlongNavmesh(start, point) != point) continue;
                    var travel = point - start;
                    travel.y = 0f;
                    if (travel.sqrMagnitude < 49f) continue;
                    if (Game.Instance.State.Units.Any(u =>
                    {
                        if (!u.IsInGame || u == fixtureAdmission.Rider || u == fixtureAdmission.Horse || u.View == null) return false;
                        float t = Vector3.Dot(u.Position - start, travel) / travel.sqrMagnitude;
                        float limit = u.View.Corpulence + fixtureAdmission.Horse.View.Corpulence;
                        // Retain actual clearance at the settled origin. Check the extra margin
                        // one step away only for bodies the pair is already moving away from.
                        var nearest = start + travel * Mathf.Clamp01(t);
                        if (t <= 0f && ChallengeHorizontalDistance(u.Position, start) > limit)
                            nearest = start + travel.normalized * .5f;
                        return ChallengeHorizontalDistance(u.Position, nearest) <= limit + .1f;
                    })) continue;
                    return point;
                }
            throw new InvalidOperationException("No charge corridor");
        }

        private static Buff StrikeBuff(UnitEntityData actor) => actor.Buffs.Enumerable.SingleOrDefault(
            b => ReferenceEquals(b.Blueprint, BlueprintRoot.Instance.SystemMechanics.ChargeBuff));

        private static int StrikeId(object value) => value == null ? 0 : RuntimeHelpers.GetHashCode(value);
        private static int StrikeArmor(UnitEntityData actor) => actor.Stats.AC.Modifiers.Where(m =>
            ReferenceEquals(m.Source?.Blueprint, BlueprintRoot.Instance.SystemMechanics.ChargeBuff)).Sum(m => m.ModValue);

        private sealed class StrikeRolls : IGlobalRulebookHandler<RuleAttackRoll>, IDisposable
        {
            private readonly RuntimeAutomationHost host;
            private readonly MountedCombatController combat;
            private readonly CavalierClassGraph graph;
            private readonly IDisposable subscription;
            internal readonly JArray Rows = new JArray();

            internal StrikeRolls(RuntimeAutomationHost host, MountedCombatController combat, CavalierClassGraph graph)
            {
                this.host = host;
                this.combat = combat;
                this.graph = graph;
                subscription = EventBus.Subscribe(this);
            }

            public void Dispose() => subscription.Dispose();
            public void OnEventAboutToTrigger(RuleAttackRoll roll) { }
            public void OnEventDidTrigger(RuleAttackRoll roll)
            {
                var rider = host.fixtureAdmission.Rider;
                var horse = host.fixtureAdmission.Horse;
                if (roll.Initiator != rider && roll.Initiator != horse) return;
                try
                {
                    if (Rows.Count >= 16) throw new InvalidOperationException("Strike roll bound");
                    var command = combat.OwnedChargeCommand;
                    var buff = StrikeBuff(rider);
                    var weapon = roll.RuleAttackWithWeapon;
                    // Stock AttackOfOpportunityAttackBonus adds a temporary stat modifier
                    // at the outer roll. Only the extra +2 belongs to the inner rule list.
                    var stock = rider.Stats.AdditionalAttackBonus.Modifiers.Where(m =>
                        ReferenceEquals(m.Source?.Blueprint, BlueprintRoot.Instance.SystemMechanics.ChargeBuff)).ToArray();
                    var bonuses = roll.AttackBonusRule.BonusSources;
                    var source = rider.Descriptor.GetFact(graph.Charge);
                    var row = new JObject {
                        ["frame"] = Time.frameCount, ["actor"] = roll.Initiator.UniqueId, ["target"] = roll.Target.UniqueId,
                        ["pair"] = host.CaptureChallengePair(), ["order"] = StrikeId(command),
                        ["attack"] = StrikeId(weapon), ["last"] = StrikeId(command?.LastAttackRule),
                        ["roll"] = StrikeId(roll), ["d20"] = (int)roll.Roll, ["hit"] = roll.IsHit,
                        ["weapon"] = roll.Weapon.Blueprint.AssetGuid, ["melee"] = roll.Weapon.Blueprint.IsMelee,
                        ["opportunity"] = weapon.IsAttackOfOpportunity, ["charge"] = weapon.IsCharge,
                        ["buff"] = StrikeId(buff), ["feature"] = StrikeId(source), ["ac"] = StrikeArmor(rider),
                        ["confirmed"] = roll.IsCriticalConfirmed, ["attackBonus"] = roll.AttackBonus,
                        ["stock"] = new JArray(stock.Select(m => new JObject {
                            ["id"] = StrikeId(m.Source), ["blueprint"] = m.Source.Blueprint.AssetGuid, ["value"] = m.ModValue })),
                        ["sources"] = new JArray(bonuses.Select(b => new JObject {
                            ["id"] = StrikeId(b.Source), ["blueprint"] = b.Source?.Blueprint.AssetGuid, ["value"] = b.Bonus })),
                        ["damage"] = new JArray(rider.Stats.AdditionalDamage.Modifiers
                            .Where(m => ReferenceEquals(m.Source?.Blueprint, graph.Challenge) || ReferenceEquals(m.Source?.Blueprint, graph.Charge))
                            .Select(m => new JObject { ["value"] = m.ModValue, ["source"] = m.Source.Blueprint.AssetGuid,
                                ["descriptor"] = m.ModDescriptor.ToString() })),
                        ["calculation"] = NativeAttackBonusEvidence.Capture(roll)
                    };
                    if (host.request.Scenario == "cavalier-strike-pounce")
                    {
                        row["marks"] = CavalierChallengeService.Current.Count;
                        row["targetMarks"] = roll.Target.Descriptor.Buffs.Enumerable.Count(v => ReferenceEquals(v.Blueprint, graph.ChallengeMark));
                    }
                    Rows.Add(row);
                    var plus = bonuses.Where(b => ReferenceEquals(b.Source?.Blueprint, graph.Charge)).ToArray();
                    int eligible = host.fixtureAdmission.LevelGoal >= 3 ? 1 : 0;
                    int expected = Rows.Count == 1 ? eligible : 0;
                    if ((Rows.Count > 1 && host.request.Scenario != "cavalier-strike-pounce") || command == null || !ReferenceEquals(weapon, command.LastAttackRule) ||
                        rider != roll.Initiator || roll.Target != host.fixtureTargets.Target || (Rows.Count == 1 && !weapon.IsCharge) ||
                        !roll.Weapon.Blueprint.IsMelee || weapon.IsAttackOfOpportunity || buff == null || !buff.Active ||
                        stock.Length != 1 || !ReferenceEquals(stock[0].Source, buff) || stock[0].ModValue != 2 ||
                        bonuses.Any(b => ReferenceEquals(b.Source, buff)) || plus.Length != expected ||
                        plus.Any(b => !ReferenceEquals(source, b.Source) || b.Bonus != 2) || StrikeArmor(rider) != (eligible == 0 ? -2 : 0))
                        throw new InvalidOperationException("Charge roll contribution");
                }
                catch (Exception e) { host.challengeRollErrors.Add(e.ToString()); }
            }
        }

        private Vector3 StrikeSide(UnitEntityData rider, UnitEntityData mark, UnitEntityData horse)
        {
            foreach (float radius in new[] { 3.5f, 4.5f, 5.5f })
                for (int step = 0; step < 16; step++)
                {
                    var point = horse.Position + Quaternion.Euler(0f, step * 22.5f, 0f) * Vector3.forward * radius;
                    var near = ObstacleAnalyzer.GetNearestNode(point);
                    var p = near.clampedPosition;
                    if (near.node != null && near.node.Walkable && (p-point).magnitude < .3f &&
                        ObstacleAnalyzer.TraceAlongNavmesh(horse.Position, p) == p &&
                        (p-mark.Position).magnitude > mark.View.Corpulence + 2f &&
                        Game.Instance.State.Units.All(u => !u.IsInGame || u.View == null ||
                            (p-u.Position).magnitude > u.View.Corpulence + mark.View.Corpulence + .1f)) return p;
                }
            throw new InvalidOperationException("No clear adjacent bystander placement");
        }

        private IEnumerator StrikeOrder(CavalierClassGraph graph)
        {
            var rider = fixtureAdmission.Rider;
            var horse = fixtureAdmission.Horse;
            var target = fixtureTargets.Target;
            var combat = relationship.World.ForActor(rider)?.Combat;
            var turns = fixtureAdmission.StrikeTurns;
            bool cancel = request.Scenario == "cavalier-strike-stop";
            var game = Game.Instance;
            mountedChallenge["atDelivery"] = CaptureChallengePair();
            if (combat == null || !ReferenceEquals(combat, relationship.World.ForActor(horse)?.Combat) || nativeControls.RetiredPrimaryHelpersSelected ||
                !ReferenceEquals(CavalierChallengeService.LiveMarkOf(rider, graph.ChallengeMark), target)) throw new InvalidOperationException("Strike admission");
            if (request.Scenario == "cavalier-strike-pounce")
            {
                var paid = CavalierChallengeService.Current.SourceOf(rider.UniqueId) as Buff;
                if (paid == null || !ReferenceEquals(paid.Owner.Unit, target) || !ReferenceEquals(paid.MaybeContext?.MaybeCaster, rider))
                    throw new InvalidOperationException("Pounce mark identity");
                strike["paid"] = StrikeId(paid);
                strike["removed"] = Time.frameCount;
                paid.Remove();
                while (target.Descriptor.Buffs.Enumerable.Contains(paid)) yield return null;
                strike["unmarked"] = ObserveChallenge(rider.Descriptor, graph);
                if (CavalierChallengeService.Current.Count != 0 || (int)strike["unmarked"]["marks"] != 0)
                    throw new InvalidOperationException("Pounce mark retained");
            }
            while (!rider.Commands.Empty || !horse.Commands.Empty || rider.AreHandsBusyWithAnimation ||
                rider.CombatState.Cooldown.StandardAction > 0f || rider.CombatState.Cooldown.MoveAction > 0f) yield return null;
            fixtureAdmission.AssertLive();
            var turn = game.TurnBasedCombatController.CurrentTurn;
            var start = horse.Position;
            var charge = nativeControls.MountedChargeAbility;
            var ready = combat.ObserveMountedChargeTarget(rider, target);
            var admitted = combat.MountedChargeAdmittedCount;
            strike["ability"] = charge.AssetGuid;
            strike["turns"] = CombatController.IsInTurnBasedCombat();
            strike["turn"] = turn?.Unit?.UniqueId;
            strike["riderInit"] = rider.CombatState.Initiative;
            strike["horseInit"] = horse.CombatState.Initiative;
            strike["beforeAC"] = StrikeArmor(rider);
            strike["feature"] = StrikeId(rider.Descriptor.GetFact(graph.Charge));
            strike["policy"] = ready.Reason;
            strike["click"] = Time.frameCount;
            if (!ready.IsAllowed || StrikeBuff(rider) != null || turns != CombatController.IsInTurnBasedCombat() ||
                (turns && (!ReferenceEquals(turn?.Unit, rider) || !Chunk7NativeFixture.ReadyForTurnInput(turn))) ||
                (fixtureAdmission.LevelGoal >= 3) != ((int)strike["feature"] != 0))
                throw new InvalidOperationException("Charge readiness");
            bool multi = request.Scenario == "cavalier-strike-pounce";
            var pounce = rider.Descriptor.State.Features.Pounce;
            if (multi)
            {
                strike["pounceBefore"] = pounce.Count;
                if (pounce.Count != 0 || horse.Descriptor.State.Features.Pounce)
                    throw new InvalidOperationException("Unexpected Pounce");
                pounce.Retain();
            }
            try
            {
                using (var allocation = new NativeActorAllocationTrace(rider, horse, combat))
                using (var rolls = new StrikeRolls(this, combat, graph))
                {
                    allocation.BeginEncounter(request.RunId);
                    strike["rolls"] = rolls.Rows;
                    strike["riderBefore"] = allocation.Snapshot(rider);
                    strike["horseBefore"] = allocation.Snapshot(horse);
                    var ability = rider.Descriptor.Abilities.GetAbility(charge)?.Data;
                    if (ability == null) throw new InvalidOperationException("No charge data");
                    strike["self"] = ability.CanTarget(rider);
                    strike["ally"] = ability.CanTarget(horse);
                    strike["foe"] = ability.CanTarget(target);
                    if ((bool)strike["self"] || (bool)strike["ally"] || !(bool)strike["foe"] ||
                        combat.HasChargeOwnership || combat.MountedChargeAdmittedCount != admitted)
                        throw new InvalidOperationException("Charge targeting");
                    try { strike["clicked"] = Sprint5Fixture.Click(nativeControls, rider, charge, target); }
                    finally { game.SelectedAbilityHandler?.DropAbility(); }
                    var shell = combat.OwnedChargeShell;
                    if (!(bool)strike["clicked"] || shell == null || !ReferenceEquals(shell.Executor, rider) ||
                        !ReferenceEquals(shell.Spell.Blueprint, charge) || !ReferenceEquals(shell.Target.Unit, target))
                        throw new InvalidOperationException("Charge click");
                    strike["shell"] = StrikeId(shell);
                    strike["fullRound"] = charge.IsFullRoundAction && shell.Spell.RequireFullRoundAction;
                    strike["shellType"] = shell.Type.ToString();
                    var samples = new JArray();
                    strike["travel"] = samples;
                    MountedPairAttackCommand order = null;
                    float peak = 0;
                    bool walk = false;
                    using (var act = new ChallengeActObservation(shell))
                    {
                        strike["acts"] = act.Acts;
                        do
                        {
                            var current = combat.OwnedChargeCommand;
                            if (current != null)
                            {
                                if (order != null && !ReferenceEquals(current, order)) throw new InvalidOperationException("Two orders");
                                order = current;
                                strike["order"] = StrikeId(current);
                            }
                            if (!ExactChallengePairActive() || !fixtureTargets.RefreshBidirectionalCombatMemoryLease())
                                throw new InvalidOperationException("Charge custody");
                            peak = Math.Max(peak, rider.CombatState.Cooldown.StandardAction);
                            walk |= rider.Commands.Raw.Any(c => c is UnitMoveTo);
                            if (samples.Count < 96 && (samples.Count == 0 || (float)samples.Last[1] + .1f < Vector3.Distance(start, horse.Position)))
                                samples.Add(new JArray(Time.frameCount, Vector3.Distance(start, horse.Position), horse.View.AgentASP.IsCharging));
                            if (cancel && strike["stop"] == null && order != null && horse.View.AgentASP.IsCharging &&
                                horse.View.AgentASP.IsReallyMoving && (float)samples.Last[1] >= 1f)
                            {
                                var effect = StrikeBuff(rider);
                                if (!shell.IsActed || order.LastAttackRule != null || rolls.Rows.Count != 0 ||
                                    order.Strike == null || effect == null || !effect.Active || StrikeArmor(rider) != 0 ||
                                    rider.CombatState.Cooldown.StandardAction <= 0f) throw new InvalidOperationException("Stop timing");
                                strike["stop"] = new JObject { ["frame"] = Time.frameCount, ["order"] = StrikeId(order),
                                    ["armed"] = true, ["buff"] = StrikeId(effect), ["ac"] = StrikeArmor(rider),
                                    ["moving"] = horse.View.AgentASP.IsReallyMoving, ["charging"] = horse.View.AgentASP.IsCharging,
                                    ["standard"] = rider.CombatState.Cooldown.StandardAction, ["pair"] = CaptureChallengePair() };
                                var selection = Kingmaker.UI.Selection.SelectionManager.Instance;
                                selection.SelectUnit(rider.View, true, true, false);
                                selection.Stop();
                            }
                            yield return null;
                        }
                        while (!shell.IsFinished || combat.HasChargeOwnership || order != null && !order.IsFinished);
                    }
                    if (cancel)
                    {
                        var denied = combat.ObserveMountedChargeTarget(rider, target);
                        if (denied.IsAllowed || denied.RejectionCode != KingmakerMountedCombat.Domain.MountedCombatRejectionCode.WrongActionState ||
                            denied.Reason != "Mounted Charge requires the rider's standard action." || game.SelectedAbilityHandler == null || target.View?.gameObject == null ||
                            !ReferenceEquals(ability, rider.Descriptor.Abilities.GetAbility(charge)?.Data) ||
                            nativeControls.NativeRefusalCount != 0 || rider.CombatState.Cooldown.StandardAction <= 0f)
                            throw new InvalidOperationException("Refusal readiness");
                        var refusal = new JObject { ["frame"] = Time.frameCount, ["actor"] = rider.UniqueId, ["target"] = target.UniqueId,
                            ["ability"] = charge.AssetGuid, ["allowed"] = denied.IsAllowed, ["reason"] = denied.Reason,
                            ["code"] = denied.RejectionCode?.ToString(), ["rider"] = allocation.Snapshot(rider), ["horse"] = allocation.Snapshot(horse) };
                        strike["refused"] = refusal;
                        long casts = nativeControls.NativeCastRequestCount;
                        try { refusal["clicked"] = Sprint5Fixture.Click(nativeControls, rider, charge, target); }
                        finally { game.SelectedAbilityHandler?.DropAbility(); }
                        refusal["casts"] = nativeControls.NativeCastRequestCount - casts;
                        refusal["events"] = nativeControls.NativeRefusalCount;
                        refusal["shell"] = combat.HasChargeOwnership;
                        var evt = nativeControls.SnapshotAbilityActivations().SingleOrDefault(v => v.Phase == NativeMountedAbilityActivationPhase.CastRefused);
                        if (evt != null) refusal["evidence"] = new JObject { ["frame"] = evt.Frame,
                            ["ability"] = evt.AbilityGuid, ["actor"] = evt.CasterId, ["target"] = evt.TargetId };
                        if ((bool)refusal["clicked"] || combat.HasChargeOwnership || (long)refusal["casts"] != 0 ||
                            nativeControls.NativeRefusalCount != 1 || evt == null || evt.AbilityGuid != charge.AssetGuid ||
                            evt.CasterId != rider.UniqueId || evt.TargetId != target.UniqueId || evt.Frame != Time.frameCount)
                            throw new InvalidOperationException("Spent charge accepted");
                    }
                    strike["riderAfter"] = allocation.Snapshot(rider);
                    strike["horseAfter"] = allocation.Snapshot(horse);
                    strike["allocationComplete"] = allocation.Complete;
                    strike["riderPrepares"] = allocation.GrantCount(rider);
                    strike["horsePrepares"] = allocation.GrantCount(horse);
                    strike["peakStandard"] = peak;
                    strike["riderMoveCommand"] = walk;
                    strike["admissions"] = combat.MountedChargeAdmittedCount - admitted;
                    strike["result"] = order?.Result.ToString();
                    strike["terminal"] = Time.frameCount;
                    strike["sequence"] = order?.ChargeSequence;
                    strike["lease"] = order?.CaptureChargeLeaseEvidence();
                    strike["sameTurn"] = ReferenceEquals(turn, game.TurnBasedCombatController.CurrentTurn);
                    strike["ownership"] = combat.LastDrainedChargeOwnership?.DeepClone();
                    var buff = StrikeBuff(rider);
                    strike["handed"] = StrikeId(buff);
                    strike["afterAC"] = StrikeArmor(rider);
                    if (multi)
                    {
                        strike["pounceAtEnd"] = pounce.Count;
                        strike["fullAttack"] = order.IsFullAttack;
                        strike["planned"] = order.AllAttacks.Count;
                        strike["horsePounce"] = (bool)horse.Descriptor.State.Features.Pounce;
                        if (!order.IsFullAttack || pounce.Count != 1 || horse.Descriptor.State.Features.Pounce ||
                            rolls.Rows.Count != order.AllAttacks.Count) throw new InvalidOperationException("Pounce sequence");
                    }
                    if (cancel)
                    {
                        strike["revoked"] = order != null && order.Strike == null;
                        strike["withoutAttack"] = order != null && order.LastAttackRule == null;
                    }
                    if (!(bool)strike["fullRound"] || shell.Type != UnitCommand.CommandType.Standard ||
                        rider.CombatState.Cooldown.StandardAction <= 0f || horse.CombatState.Cooldown.StandardAction > (float)strike["horseBefore"]["standard"] ||
                        turns && (rider.CombatState.Cooldown.StandardAction < 5.9f || rider.CombatState.Cooldown.MoveAction < 2.9f) ||
                        !allocation.Complete || allocation.GrantCount(rider) != 0 || allocation.GrantCount(horse) != 0 ||
                        order == null || !shell.IsActed || order.Strike != null ||
                        !order.ChargeMode || !order.ChargeSequenceLawful || !order.ChargeCleanupComplete || order.ChargeRevalidationFailed ||
                        !ReferenceEquals(order.Rider, rider) || !ReferenceEquals(order.Mount, horse) || !ReferenceEquals(order.TargetUnit, target) ||
                        peak <= 0 || walk || combat.MountedChargeAdmittedCount != admitted + 1 ||
                        (cancel ? strike["stop"] == null || buff != null || order.LastAttackRule != null || rolls.Rows.Count != 0 ||
                             order.Result != UnitCommand.ResultType.Interrupt || StrikeArmor(rider) != 0 :
                             !order.IsActed || order.Result != UnitCommand.ResultType.Success || (multi ? rolls.Rows.Count < 2 : rolls.Rows.Count != 1) ||
                             buff == null || !buff.Active || (int)rolls.Rows[0]["buff"] != StrikeId(buff)) ||
                        strike["acts"].Count() != 1 || (turns && !(bool)strike["sameTurn"]))
                        throw new InvalidOperationException("Charge terminal");
                }
            }
            finally
            {
                if (multi)
                {
                    pounce.Release();
                    strike["pounceAfter"] = pounce.Count;
                }
            }
            fixtureStepStarted = elapsedSeconds;
            if (fixtureAdmission.LevelGoal == 12)
            {
                mountedChallenge["attacks"] = challengeAttacks;
                challengeBystander = new DiagnosticCombatTargetService(logger);
                var other = challengeBystander.SpawnForCavalier(fixtureAdmission, StrikeSide(rider, target, horse), true);
                strike["other"] = other.UniqueId;
                while (!challengeBystander.PrepareForPlayerClick(other)) yield return null;
                if (!challengeBystander.QueueBidirectionalCombatMemory(rider, other)) throw new InvalidOperationException("Strike bystander");
                foreach (var action in new[] { ChallengeWeaponCase("mark-rider",target,rider,graph,0,0),
                    ChallengeWeaponCase("other-rider",other,rider,graph,0,-2) })
                {
                    try { while (action.MoveNext()) yield return null; }
                    finally { (action as IDisposable)?.Dispose(); }
                }
                while (!challengeBystander.DestroyAndVerify()) yield return null;
                strike["otherRemoved"] = true;
            }
            if (!turns)
            {
                while (StrikeBuff(rider) != null)
                {
                    if (!fixtureTargets.RefreshBidirectionalCombatMemoryLease()) throw new InvalidOperationException("Strike expiry");
                    yield return null;
                }
                strike["expiry"] = Time.frameCount;
                strike["expiredAC"] = StrikeArmor(rider);
            }
            strike["pair"] = CaptureChallengePair();
            strike["closed"] = !combat.HasChargeOwnership && !combat.HasActiveCommand;
            if (!(bool)strike["closed"]) throw new InvalidOperationException("Unsettled charge");
        }
    }
}
