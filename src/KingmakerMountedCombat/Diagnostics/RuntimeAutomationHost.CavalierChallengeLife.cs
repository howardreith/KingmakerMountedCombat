using System;
using System.Collections;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        private static JObject ChallengeLifeState(UnitEntityData unit)
        {
            return new JObject { ["id"] = unit.UniqueId, ["hp"] = unit.HPLeft, ["dead"] = unit.Descriptor.State.IsDead,
                ["conscious"] = unit.Descriptor.State.IsConscious, ["damage"] = unit.Damage, ["frame"] = Time.frameCount,
                ["temporaryHp"] = unit.Stats.TemporaryHitPoints.ModifiedValue };
        }

        private sealed class ChallengeRevivalObserver : IUnitResurrectedHandler, IUnitLifeStateChanged
        {
            private readonly UnitEntityData subject;
            internal readonly JArray Resurrections = new JArray();
            internal readonly JArray Transitions = new JArray();

            internal ChallengeRevivalObserver(UnitEntityData subject) { this.subject = subject; }

            public void HandleUnitResurrected(UnitEntityData unit)
            {
                if (ReferenceEquals(unit, subject)) Resurrections.Add(ChallengeLifeState(unit));
            }

            public void HandleUnitLifeStateChanged(UnitEntityData unit, UnitLifeState previous)
            {
                if (!ReferenceEquals(unit, subject)) return;
                var row = ChallengeLifeState(unit);
                row["previous"] = previous.ToString();
                Transitions.Add(row);
            }
        }

        private static JObject ChallengeRevivalState(UnitEntityData subject)
        {
            var row = ChallengeLifeState(subject);
            row["finallyDead"] = subject.Descriptor.State.IsFinallyDead;
            row["registered"] = subject.IsInState;
            row["inGame"] = subject.IsInGame;
            row["awake"] = subject.IsAwake;
            row["hasView"] = subject.View != null;
            row["destroying"] = subject.Destroyed || subject.ShouldBeDestroyed || subject.ShouldFadeOutViewAndDestroy;
            return row;
        }

        private static JObject ChallengeLifeAdmission(UnitEntityData unit)
        {
            var state = ChallengeLifeState(unit);
            state["blueprint"] = unit.Blueprint.AssetGuid;
            state["dying"] = unit.Descriptor.State.AllowDyingCondition.Count;
            state["immortal"] = (bool)unit.Descriptor.State.Immortality;
            state["pet"] = unit.Descriptor.IsPet;
            state["hasMaster"] = unit.Descriptor.Master.Value != null;
            state["constitution"] = unit.Stats.Constitution.ModifiedValue;
            return state;
        }

        // Only the two exact disposable targets receive a stimulus. Preparatory direct damage is
        // labelled separately from the real weapon roll needed for the attributed death.
        private JObject ChallengeLifeDamage(UnitEntityData target, int amount)
        {
            fixtureAdmission.AssertLive();
            if ((!ReferenceEquals(target, fixtureTargets.Target) && !ReferenceEquals(target, challengeBystander.Target)) ||
                amount <= 0 || target.Stats.TemporaryHitPoints.ModifiedValue != 0 || target.Descriptor.State.Immortality ||
                target.Descriptor.State.IsDead || target.Descriptor.Master.Value != null)
                throw new InvalidOperationException("Foreign or nonliving life subject");
            var before = ChallengeLifeState(target);
            var result = Rulebook.Trigger(new RuleDealDamage(fixtureAdmission.Rider, target,
                new DamageBundle(new DirectDamage(new DiceFormula(0, DiceType.Zero), amount))));
            if (result.IsFake || result.Damage != amount || !ReferenceEquals(result, target.LastHandledDamage) ||
                !ReferenceEquals(result.Initiator, fixtureAdmission.Rider) || result.AttackRoll != null)
                throw new InvalidOperationException("Direct damage mismatch");
            return new JObject { ["before"] = before, ["after"] = ChallengeLifeState(target), ["amount"] = result.Damage,
                ["source"] = result.Initiator.UniqueId, ["target"] = target.UniqueId, ["rule"] = RuntimeHelpers.GetHashCode(result) };
        }

        private IEnumerator ChallengeLife(CavalierClassGraph graph)
        {
            var rider = fixtureAdmission.Rider;
            var first = fixtureTargets.Target;
            var life = new JObject();
            var closures = new JArray();
            var kills = new JArray();
            var swings = new JArray();
            fixtureEvidence["life"] = life;
            life["closures"] = closures; life["kills"] = kills; life["weaponAttempts"] = swings;
            life["refusals"] = challengeRefusals; life["recoveryAttacks"] = challengeAttacks;
            var ledger = CavalierChallengeService.Current;
            RuleAttackRoll killingRoll = null;
            RuleDealDamage killingDamage = null;
            void Closed(string caster, string victim, CavalierChallengeLedger.CloseReason reason)
            {
                closures.Add(new JObject { ["caster"] = caster, ["target"] = victim, ["reason"] = reason.ToString(), ["frame"] = Time.frameCount });
            }
            void Killed(string target, string attacker, bool attributed, object attack)
            {
                killingRoll = attack as RuleAttackRoll;
                killingDamage = target == first.UniqueId ? first.LastHandledDamage : null;
                kills.Add(new JObject { ["target"] = target, ["attacker"] = attacker, ["attributed"] = attributed,
                    ["roll"] = attack == null ? (int?)null : RuntimeHelpers.GetHashCode(attack), ["frame"] = Time.frameCount });
            }

            challengeBystander = new DiagnosticCombatTargetService(logger);
            var other = challengeBystander.SpawnForCavalier(fixtureAdmission, ChallengeTargetPoint(rider, first), true);
            life["secondary"] = new JObject { ["id"] = other.UniqueId, ["group"] = challengeBystander.CreatedRuntimeGroupId,
                ["noLoot"] = challengeBystander.TargetHasNoLoot, ["noXp"] = challengeBystander.NoExperienceReward,
                ["durability"] = challengeBystander.TargetDurabilityLeaseAmount };
            while (!challengeBystander.PrepareForPlayerClick(other)) yield return null;
            fixtureAdmission.AssertLive();
            life["joined"] = new JObject();
            fixtureTargets.JoinLifeGroup(fixtureAdmission, challengeBystander, (JObject)life["joined"]);
            var memory = challengeBystander.QueueBidirectionalCombatMemory(rider, other);
            life["secondaryMemory"] = memory;
            life["primaryReady"] = ChallengeLifeAdmission(first);
            life["secondaryReady"] = ChallengeLifeAdmission(other);
            if (!memory) throw new InvalidOperationException("Life peer memory failed");
            foreach (var u in new[] { first, other })
                if (u.Blueprint.AssetGuid != fixtureAdmission.TargetBlueprint(ReferenceEquals(u, other)) ||
                    u.Descriptor.State.Immortality || u.Descriptor.IsPet || u.Descriptor.Master.Value != null ||
                    !u.Descriptor.State.IsConscious || u.HPLeft <= 0 || u.Stats.TemporaryHitPoints.ModifiedValue != 0)
                    throw new InvalidOperationException("Invalid disposable life subject " + u.UniqueId);
            if (first.Descriptor.State.AllowDyingCondition || first.HPLeft <= 1 || !first.Descriptor.IsUndead)
                throw new InvalidOperationException("Skeleton death setup invalid");
            if (other.Stats.Constitution.ModifiedValue <= 0 || other.Descriptor.IsUndead)
                throw new InvalidOperationException("No nonfatal zero HP window");
            var dying = other.Descriptor.State.AllowDyingCondition;
            var initialDying = dying.Count;
            var retained = false;
            ledger.Closed += Closed;
            ledger.MarkedTargetKilled += Killed;
            try
            {
                fixtureTargets.ObserveLifeGroup(fixtureAdmission, first, (JObject)life["primaryReady"]);
                life["prepareFirst"] = ChallengeLifeDamage(first, first.HPLeft - 1);
                if (first.HPLeft != 1 || !first.Descriptor.State.IsConscious) throw new InvalidOperationException("Expected 1 HP on first foe");
                for (var n = 0; n < 5 && !first.Descriptor.State.IsDead; n++)
                {
                    while (!rider.Commands.Empty || rider.AreHandsBusyWithAnimation || rider.CombatState.Cooldown.StandardAction > 0) yield return null;
                    fixtureAdmission.AssertLive();
                    using (var observer = new ChallengeRollObservation(rider, first, graph, challengeRollErrors))
                    {
                        var attack = new UnitAttack(first) { CreatedByPlayer = true, IsSingleAttack = true };
                        observer.Command = attack;
                        var attempt = new JObject { ["command"] = RuntimeHelpers.GetHashCode(attack), ["rolls"] = observer.Rolls };
                        swings.Add(attempt);
                        rider.Commands.Run(attack);
                        while (!attack.IsFinished || !rider.Commands.Empty) yield return null;
                        if (!attack.IsActed || observer.Rolls.Count != 1 || !ReferenceEquals(attack.LastAttackRule, observer.WeaponRule) ||
                            !(bool)observer.Rolls[0]["melee"] || !ChallengeModifiersMatch((JArray)observer.Rolls[0]["damageModifiers"], 5))
                            throw new InvalidOperationException("Paid rider melee roll missing");
                        attempt["acted"] = attack.IsActed;
                        EndChallengeOrder(rider, first, attack, attempt);
                        if (first.HPLeft <= 0)
                        {
                            while (first.Descriptor.State.IsConscious) yield return null;
                            if (!first.Descriptor.State.IsDead || !ReferenceEquals(observer.LastRoll, killingRoll))
                                throw new InvalidOperationException("Wrong killing blow owner");
                            var fatal = killingDamage;
                            if (fatal == null || fatal.IsFake || fatal.Damage <= 0 || fatal.Initiator != rider || fatal.Target != first ||
                                !ReferenceEquals(fatal.AttackRoll, killingRoll)) throw new InvalidOperationException("Fatal roll/damage mismatch");
                            attempt["fatalDamage"] = fatal.Damage;
                            attempt["damageRule"] = RuntimeHelpers.GetHashCode(fatal);
                        }
                    }
                    fixtureStepStarted = elapsedSeconds;
                }
                life["directDeath"] = ChallengeLifeState(first);
                if (!first.Descriptor.State.IsDead || kills.Count != 1 || closures.Count != 1 ||
                    (string)closures[0]["reason"] != "TargetDead" || (string)kills[0]["attacker"] != rider.UniqueId ||
                    (bool)kills[0]["attributed"] != true || ledger.Count != 0) throw new InvalidOperationException("Missing direct marked-attack death.");
                var revival = new ChallengeRevivalObserver(first);
                var trace = new JObject { ["before"] = ChallengeRevivalState(first),
                    ["resurrections"] = revival.Resurrections, ["transitions"] = revival.Transitions };
                life["revival"] = trace;
                fixtureTargets.ObserveLifeGroup(fixtureAdmission, first, (JObject)trace["before"]);
                using (EventBus.Subscribe(revival))
                {
                    first.Descriptor.Resurrect(1f, true);
                    trace["returned"] = ChallengeRevivalState(first);
                    fixtureTargets.ObserveLifeGroup(fixtureAdmission, first, (JObject)trace["returned"]);
                    if (revival.Resurrections.Count != 1 || first.HPLeft <= 0 || first.Descriptor.State.IsFinallyDead)
                        throw new InvalidOperationException("Resurrection HP mismatch");

                    // UnitLifeController ticks AwakeUnits. A detached or dying entity must never be replaced
                    // or forced conscious. Resume only this registered, resurrected encounter participant.
                    trace["reactivated"] = !first.IsInGame;
                    if (!first.IsInGame) first.IsInGame = true;
                    // The native groups controller owns the first post-return UpdateGroup.
                    // Inspect its binding on the next tick, before accepting any recovery observation.
                    first.Wake(2f);
                    do
                    {
                        yield return null;
                        trace["last"] = ChallengeRevivalState(first);
                        fixtureTargets.ObserveLifeGroup(fixtureAdmission, first, (JObject)trace["last"]);
                        if (first.Descriptor.State.IsFinallyDead || first.HPLeft <= 0)
                            throw new InvalidOperationException("Died again before control");
                    } while (!first.IsAwake || !first.Descriptor.State.IsConscious || first.View == null);
                }
                if (!first.IsInGame || revival.Resurrections.Count != 1 || revival.Transitions.Count != 1 ||
                    (string)revival.Transitions[0]["previous"] != "Dead" || !(bool)revival.Transitions[0]["conscious"] || ledger.Count != 0)
                    throw new InvalidOperationException("Unmarked native return missing");
                life["revived"] = ChallengeLifeState(first);
                // The stock skeleton has just 11 HP. Protect only this subsequent attack, after the real
                // death, resurrection and life callback. The dying-condition control keeps its own subject.
                fixtureTargets.BeginRevivedAttack(fixtureAdmission, first);
                try
                {
                    trace["protected"] = ChallengeLifeState(first);
                    var recovery = ChallengeWeaponCase("revived-unmarked", rider, first, graph, 0, 0);
                    try { while (recovery.MoveNext()) yield return null; }
                    finally { (recovery as IDisposable)?.Dispose(); }
                }
                finally { trace["released"] = fixtureTargets.EndRevivedAttack(first); }
                trace["afterAttack"] = ChallengeLifeState(first);
                if (!(bool)trace["released"] || !first.Descriptor.State.IsConscious || first.HPLeft <= 0 || ledger.Count != 0)
                    throw new InvalidOperationException("Invalid revived foe");

                // Respect an existing dying interval and release only a retention made here.
                if (initialDying == 0) { dying.Retain(); retained = true; }
                life["dyingBefore"] = initialDying; life["dyingDuring"] = dying.Count;
                life["prepareUnconscious"] = ChallengeLifeDamage(other, other.HPLeft);
                while (other.Descriptor.State.IsConscious) yield return null;
                life["unconsciousBeforeCast"] = ChallengeLifeState(other);
                if (other.Descriptor.State.IsDead) throw new InvalidOperationException("Peer did not enter dying");
                var refuse = ChallengeRefusal("unconscious", other, graph);
                try { while (refuse.MoveNext()) yield return null; }
                finally { (refuse as IDisposable)?.Dispose(); }
                var heal = Rulebook.Trigger(new RuleHealDamage(rider, other, other.Stats.HitPoints.ModifiedValue));
                while (!other.Descriptor.State.IsConscious) yield return null;
                life["recovered"] = ChallengeLifeState(other);
                life["healRule"] = RuntimeHelpers.GetHashCode(heal);
                var cast = ChallengeSecondCast(rider, other, graph, life, 1, 0);
                try { while (cast.MoveNext()) yield return null; }
                finally { (cast as IDisposable)?.Dispose(); }
                life["markedToUnconscious"] = ChallengeLifeDamage(other, other.HPLeft);
                while (other.Descriptor.State.IsConscious || ledger.Count != 0) yield return null;
                life["unconsciousMarked"] = ChallengeLifeState(other);
                if (other.Descriptor.State.IsDead || kills.Count != 1 || closures.Count != 2 ||
                    (string)closures[1]["reason"] != "TargetUnconscious") throw new InvalidOperationException("The mark did not end on unconsciousness.");
                life["laterDamage"] = ChallengeLifeDamage(other, checked(other.Stats.Constitution.ModifiedValue + Math.Max(0, other.HPLeft) + 2));
                while (!other.Descriptor.State.IsDead) yield return null;
                life["laterDeath"] = ChallengeLifeState(other);
                foreach (var service in new[] { fixtureTargets, challengeBystander })
                    if (service.Target.Descriptor.State.IsConscious && !service.RefreshBidirectionalCombatMemoryLease())
                        throw new InvalidOperationException("Survivor lost combat");
                var exhausted = ChallengeRefusal("unaffordable", first, graph);
                try { while (exhausted.MoveNext()) yield return null; }
                finally { (exhausted as IDisposable)?.Dispose(); }
                life["after"] = ObserveChallenge(rider.Descriptor, graph);
                if (kills.Count != 1 || closures.Count != 2 || (int)life["after"]["resourceLeft"] != 0 ||
                    (int)life["after"]["marks"] != 0) throw new InvalidOperationException("Late death changed credit or uses");
            }
            finally
            {
                ledger.Closed -= Closed;
                ledger.MarkedTargetKilled -= Killed;
                if (retained) dying.Release();
                life["dyingAfter"] = dying.Count;
                if (dying.Count != initialDying) throw new InvalidOperationException("Dying lease leaked");
            }
            while (!challengeBystander.DestroyAndVerify()) yield return null;
            life["secondaryRemoved"] = true;
            life["sharedGroupCleared"] = fixtureTargets.ConfirmLifePeerRemoved(fixtureAdmission, challengeBystander);
            life["primaryMemoryRetained"] = fixtureTargets.PlayerGroupMemoryContainsTarget && fixtureTargets.TargetGroupMemoryContainsRider;
        }

        private IEnumerator ChallengeSecondCast(UnitEntityData rider, UnitEntityData target, CavalierClassGraph graph, JObject evidence, int uses, int marks)
        {
            while (!rider.Commands.Empty || rider.CombatState.Cooldown.SwiftAction > 0 || !rider.IsInCombat) yield return null;
            fixtureAdmission.AssertLive();
            var ability = rider.Descriptor.Abilities.GetAbility(graph.ChallengeAbility).Data;
            var wrapper = new TargetWrapper(target);
            if (ReferenceEquals(rider, fixtureAdmission.SecondRider)) fixtureAdmission.AssertSecondPair();
            var pre = ObserveChallenge(rider.Descriptor, graph);
            if (!ability.IsAvailable || !ability.CanTarget(wrapper) || (int)pre["resourceLeft"] != uses || (int)pre["marks"] != marks)
                throw new InvalidOperationException("Invalid recovered target or uses");
            var command = new UnitUseAbility(ability, wrapper);
            using (var act = new ChallengeActObservation(command))
            using (var debit = new CavalierChallengeDebitObservation(command, graph.ChallengeResource))
            {
                var row = new JObject { ["command"] = RuntimeHelpers.GetHashCode(command), ["events"] = act.Acts,
                    ["debits"] = debit.Boundaries, ["errors"] = debit.Errors, ["before"] = pre, ["dispatchFrame"] = Time.frameCount };
                evidence["secondCast"] = row;
                if (fixtureAdmission.Dual)
                {
                    if (!ReferenceEquals(fixtureAdmission.SecondRider, rider) || relationship.World.Registry.FindOwner(rider) != null)
                        throw new InvalidOperationException("Second cast paired");
                    row["unpaired"] = true;
                }
                rider.Commands.Run(command);
                while (!command.IsFinished) yield return null;
                row["after"] = ObserveChallenge(rider.Descriptor, graph);
                row["finishedFrame"] = Time.frameCount;
                var spend = debit.Boundaries.SingleOrDefault(b => (string)b["kind"] == "resource");
                var swift = debit.Boundaries.SingleOrDefault(b => (string)b["kind"] == "swift");
                if (act.Acts.Count != 1 || !command.IsActed || debit.Errors.Count != 0 || debit.Boundaries.Count != 2 ||
                    spend == null || (int)spend["amount"] != 1 || (int)spend["before"] != uses || swift == null ||
                    (float)swift["before"] != 0 || (float)swift["value"] <= 0 || (int)row["after"]["resourceLeft"] != uses - 1 || (int)row["after"]["marks"] != marks + 1 ||
                    !ReferenceEquals(CavalierChallengeService.LiveMarkOf(rider, graph.ChallengeMark), target))
                    throw new InvalidOperationException("Recovered cast debit mismatch");
            }
            fixtureStepStarted = elapsedSeconds;
        }
    }
}
