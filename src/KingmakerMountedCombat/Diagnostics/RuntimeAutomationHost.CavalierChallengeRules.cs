using System;
using System.Collections;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Controllers.Combat;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        private IEnumerator challengeRulesSequence;
        private DiagnosticCombatTargetService challengeBystander;
        private readonly JArray challengeRefusals = new JArray();
        private readonly JArray challengeAttacks = new JArray();
        private readonly JArray challengeRollErrors = new JArray();

        // A later preview or confirmation can calculate another AC before the outer roll returns.
        // Pair by the native reference, never by target, order of arrival or a runtime hash.
        private sealed class ChallengeArmorSamples
        {
            private readonly System.Collections.Generic.List<Tuple<RuleCalculateAC, JArray>> samples =
                new System.Collections.Generic.List<Tuple<RuleCalculateAC, JArray>>();

            private readonly System.Collections.Generic.List<Tuple<RuleCalculateAC, string>> rejected =
                new System.Collections.Generic.List<Tuple<RuleCalculateAC, string>>();

            private void RequireNew(RuleCalculateAC armor)
            {
                if (armor == null) throw new InvalidOperationException("Null AC event.");
                if (Find(armor) != null || rejected.Any(p => ReferenceEquals(p.Item1, armor)))
                    throw new InvalidOperationException("Duplicate AC event for this command.");
                if (samples.Count + rejected.Count >= 32)
                    throw new InvalidOperationException("AC event capacity exceeded for this command.");
            }

            internal void Reject(RuleCalculateAC armor, string reason)
            {
                RequireNew(armor);
                rejected.Add(Tuple.Create(armor, reason));
            }

            internal string Status(RuleCalculateAC armor)
            {
                if (armor == null) return "missing-roll-ac";
                if (Find(armor) != null) return "observed";
                return rejected.FirstOrDefault(p => ReferenceEquals(p.Item1, armor))?.Item2 ??
                    (samples.Count != 0 ? "different-ac-reference" : rejected.Count != 0 ? "different-rejected-ac-reference" : "no-matching-ac-callback");
            }

            internal void Add(RuleCalculateAC armor, JArray sources)
            {
                RequireNew(armor);
                if (sources == null) throw new InvalidOperationException("Missing threat observations.");
                samples.Add(Tuple.Create(armor, sources));
            }

            internal JArray Find(RuleCalculateAC armor) =>
                samples.FirstOrDefault(p => ReferenceEquals(p.Item1, armor))?.Item2;
        }

        // Read each roll with the damage terms its own weapon statistics counted. A second
        // target or incidental reaction must never satisfy the exact command being demonstrated.
        private sealed class ChallengeRollObservation : IGlobalRulebookHandler<RuleAttackRoll>, IGlobalRulebookHandler<RuleCalculateAC>, IGlobalRulebookHandler<RuleCalculateWeaponStats>, IDisposable
        {
            private readonly UnitEntityData actor, victim;
            private readonly CavalierClassGraph graph;
            private readonly IDisposable subscription;
            private readonly JArray errors;
            private readonly UnitEntityData[] challengeSources;
            private readonly ChallengeArmorSamples armorSamples = new ChallengeArmorSamples();
            internal UnitCommand Command;
            internal Func<UnitCommand> ResolveMountedCommand;
            internal Func<JObject> CapturePair;
            internal RuleAttackWithWeapon WeaponRule;
            internal RuleAttackRoll LastRoll;
            internal bool ObserveStrikeBuff;
            internal bool ObserveGuest;
            internal readonly JArray Rolls = new JArray();

            internal ChallengeRollObservation(UnitEntityData actor, UnitEntityData victim, CavalierClassGraph graph, JArray errors, UnitEntityData[] sources = null)
            {
                this.errors = errors;
                this.actor = actor;
                this.victim = victim;
                this.graph = graph;
                challengeSources = sources;
                subscription = EventBus.Subscribe(this);
            }

            public void OnEventAboutToTrigger(RuleCalculateAC evt) { }
            public void OnEventDidTrigger(RuleCalculateAC evt)
            {
                try { ObserveArmor(evt); }
                catch (Exception error) { RecordFault("RuleCalculateAC", error); }
            }

            private void ObserveArmor(RuleCalculateAC evt)
            {
                if (challengeSources == null || evt.Initiator != actor || evt.Target != victim) return;
                string reason = Command == null ? "no-command" : !actor.Commands.Raw.Contains(Command) ?
                    "command-not-active" : Command.Target?.Unit != victim ? "command-target-changed" : null;
                if (reason != null) { armorSamples.Reject(evt, reason); return; }
                var threatAtArmor = new JArray(challengeSources.Select(source =>
                {
                    var buff = CavalierChallengeService.Current.SourceOf(source.UniqueId) as Buff;
                    var capability = NativeActorCapability.Read(source);
                    return new JObject { ["id"] = source.UniqueId, ["markedTarget"] = buff?.Owner?.Unit?.UniqueId,
                        ["level"] = source.Descriptor.Progression.GetClassLevel(graph.Class),
                        ["demanding"] = source.Descriptor.Progression.Features.HasFact(graph.DemandingChallenge),
                        ["conscious"] = source.Descriptor.State.IsConscious, ["capabilityKnown"] = capability.Known, ["canAttack"] = !capability.CanNotAttack,
                        ["engaged"] = source.CombatState.IsEngage(victim), ["enemy"] = source.IsEnemy(victim),
                        ["distance"] = Vector3.Distance(source.Position, victim.Position) };
                }));
                armorSamples.Add(evt, threatAtArmor);
            }

            public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt) { }
            public void OnEventDidTrigger(RuleCalculateWeaponStats evt) => CavalierDamageTerms.Observe(evt);
            public void OnEventAboutToTrigger(RuleAttackRoll evt) { }
            public void OnEventDidTrigger(RuleAttackRoll evt)
            {
                try { ObserveRoll(evt); }
                catch (Exception error) { RecordFault("RuleAttackRoll", error); }
            }

            private void ObserveRoll(RuleAttackRoll evt)
            {
                var weapon = evt.RuleAttackWithWeapon;
                if (Command == null && ResolveMountedCommand != null && evt.Initiator == actor && evt.Target == victim && weapon != null &&
                    !weapon.IsAttackOfOpportunity) Command = ResolveMountedCommand();
                if (Command == null || evt.Initiator != actor || evt.Target != victim || weapon == null ||
                    !actor.Commands.Raw.Contains(Command) || Command.Target?.Unit != victim ||
                    weapon.IsAttackOfOpportunity != (Command is UnitAttackOfOpportunity)) return;
                WeaponRule = weapon;
                LastRoll = evt;
                var ac = evt.ACRule;
                if (ac == null) throw new InvalidOperationException("Roll has no AC rule.");
                var charge = ObserveStrikeBuff ? StrikeBuff(victim) : null;
                var damage = CavalierDamageTerms.Of(weapon).Where(m => ReferenceEquals(m.Source?.Blueprint, graph.Challenge));
                var armor = ac.BonusSources.Where(b => ReferenceEquals(b.Source?.Blueprint, graph.Challenge) || ReferenceEquals(b.Source?.Blueprint, graph.ChallengeMark));
                Rolls.Add(new JObject { ["frame"] = Time.frameCount, ["roll"] = RuntimeHelpers.GetHashCode(evt),
                    ["guestBonus"] = !ObserveGuest ? (int?)null : evt.AttackBonusRule.BonusSources.Count(
                        b => ReferenceEquals(b.Source?.Blueprint, graph.Charge)),
                    ["strikeArmor"] = !ObserveStrikeBuff ? null : new JObject { ["buff"] = StrikeId(charge),
                        ["facts"] = StrikeArmorFacts(victim), ["active"] = charge?.Active, ["seconds"] = charge?.TimeLeft.TotalSeconds, ["ac"] = StrikeArmor(victim) },
                    ["weaponRule"] = RuntimeHelpers.GetHashCode(weapon), ["command"] = RuntimeHelpers.GetHashCode(Command),
                    ["actor"] = actor.UniqueId, ["target"] = victim.UniqueId, ["weapon"] = weapon.Weapon.Blueprint.AssetGuid,
                    ["melee"] = weapon.Weapon.Blueprint.IsMelee, ["opportunity"] = weapon.IsAttackOfOpportunity,
                    ["armorRule"] = RuntimeHelpers.GetHashCode(ac), ["mountedPair"] = CapturePair?.Invoke(),
                    ["sourceThreat"] = armorSamples.Find(ac),
                    ["sourceThreatStatus"] = challengeSources == null ? "not-requested" : armorSamples.Status(ac),
                    ["d20"] = (int)evt.Roll, ["hit"] = evt.IsHit, ["attackBonus"] = evt.AttackBonus, ["ac"] = ac.TargetAC,
                    ["damageModifiers"] = new JArray(damage.Select(m => new JObject { ["value"] = m.ModValue,
                        ["descriptor"] = m.ModDescriptor.ToString(), ["source"] = m.Source.Blueprint.AssetGuid })),
                    ["acBonuses"] = new JArray(armor.Select(b => new JObject { ["value"] = b.Bonus, ["source"] = b.Source.Blueprint.AssetGuid,
                        ["caster"] = (b.Source as Buff)?.MaybeContext?.MaybeCaster?.UniqueId })) });
            }

            private void RecordFault(string rule, Exception error)
            {
                if (errors.Count < 8) errors.Add(new JObject { ["rule"] = rule, ["actor"] = actor.UniqueId,
                    ["target"] = victim.UniqueId, ["frame"] = Time.frameCount, ["error"] = error.ToString() });
            }

            public void Dispose() => subscription.Dispose();
        }

        private void StartChallengeRuleSequence(bool beforeMark, CavalierClassGraph graph)
        {
            fixtureAdmission.AssertLive();
            challengeRulesSequence = beforeMark ? ChallengeBeforeMark(graph) : ChallengeAfterMark(graph);
            AdvanceChallengeFixture(beforeMark ? 6 : 7);
        }

        private void TickChallengeRules(bool beforeMark)
        {
            foreach (var service in new[] { fixtureTargets, challengeBystander })
                if (service?.Target != null && service.CombatMemoryQueued && !service.RefreshBidirectionalCombatMemoryLease())
                    throw new InvalidOperationException("Challenge rule combat memory changed: " + service.LastCombatMemoryLeaseFailure);
            if (challengeRulesSequence.MoveNext()) return;
            (challengeRulesSequence as IDisposable)?.Dispose();
            challengeRulesSequence = null;
            AdvanceChallengeFixture(beforeMark ? 3 : 5);
        }

        private IEnumerator ChallengeBeforeMark(CavalierClassGraph graph)
        {
            var rider = fixtureAdmission.Rider;
            var target = fixtureTargets.Target;
            fixtureEvidence["refusals"] = challengeRefusals;
            fixtureEvidence["attacks"] = challengeAttacks;
            challengeBystander = new DiagnosticCombatTargetService(logger);
            var other = challengeBystander.SpawnForCavalier(fixtureAdmission, ChallengeTargetPoint(rider, target), true);
            fixtureEvidence["bystander"] = new JObject { ["id"] = other.UniqueId, ["group"] = challengeBystander.CreatedRuntimeGroupId,
                ["noLoot"] = challengeBystander.TargetHasNoLoot, ["noXp"] = challengeBystander.NoExperienceReward,
                ["durability"] = challengeBystander.TargetDurabilityLeaseAmount };
            while (!challengeBystander.PrepareForPlayerClick(other)) yield return null;
            if (!challengeBystander.QueueBidirectionalCombatMemory(rider, other))
                throw new InvalidOperationException("Rules peer memory failed");
            foreach (var name in new[] { "self", "friendly", "hidden", "canceled" })
            {
                var subject = name == "self" ? rider : name == "friendly" ? fixtureAdmission.Horse : target;
                var seq = ChallengeRefusal(name, subject, graph);
                try { while (seq.MoveNext()) yield return null; }
                finally { (seq as IDisposable)?.Dispose(); }
            }
        }

        private IEnumerator ChallengeRefusal(string name, UnitEntityData subject, CavalierClassGraph graph)
        {
            var rider = fixtureAdmission.Rider;
            var ability = rider.Descriptor.Abilities.GetAbility(graph.ChallengeAbility).Data;
            var wrapper = new TargetWrapper(subject);
            while (!rider.Commands.Empty || rider.CombatState.Cooldown.SwiftAction > 0 || !rider.IsInCombat) yield return null;
            fixtureAdmission.AssertLive();
            var row = new JObject { ["case"] = name, ["actor"] = rider.UniqueId, ["target"] = subject.UniqueId,
                ["before"] = ObserveChallenge(rider.Descriptor, graph), ["swiftBefore"] = rider.CombatState.Cooldown.SwiftAction };
            row["available"] = ability.IsAvailable;
            row["targetCheck"] = CavalierChallengeService.MayChallenge(rider, subject, graph.ChallengeMark).ToString();
            challengeRefusals.Add(row);
            var command = new UnitUseAbility(ability, wrapper);
            row["command"] = RuntimeHelpers.GetHashCode(command);
            using (var acted = new ChallengeActObservation(command))
            using (var debits = new CavalierChallengeDebitObservation(command, graph.ChallengeResource))
            {
                row["events"] = acted.Acts;
                row["debits"] = debits.Boundaries;
                row["observerErrors"] = debits.Errors;
                row["canTargetAtIssue"] = ability.CanTarget(wrapper);
                try
                {
                    rider.Commands.Run(command);
                    if (name == "hidden")
                    {
                        subject.IsInFogOfWar = true;
                        subject.View.SetVisible(false, true);
                    }
                    row["visibleAtCheck"] = subject.IsVisibleForPlayer;
                    row["canTargetAtCheck"] = ability.CanTarget(wrapper);
                    row["frameIssued"] = Time.frameCount;
                    if (name == "canceled") command.Interrupt();
                    while (!command.IsFinished || rider.Commands.Raw.Contains(command)) yield return null;
                }
                finally
                {
                    if (name == "hidden" && !fixtureTargets.PrepareForPlayerClick(subject))
                        throw new InvalidOperationException("Foe visibility not restored");
                }
                row["acted"] = command.IsActed;
                row["finished"] = command.IsFinished;
                row["frameEnded"] = Time.frameCount;
                row["after"] = ObserveChallenge(rider.Descriptor, graph);
                row["swiftAfter"] = rider.CombatState.Cooldown.SwiftAction;
                var unaffordable = name == "unaffordable";
                if (name == "unconscious" && (string)row["targetCheck"] != "TargetNotConscious" ||
                    unaffordable && ((bool)row["available"] || (string)row["targetCheck"] != "None" || (int)row["before"]["resourceLeft"] != 0) ||
                    !unaffordable && ((bool)row["canTargetAtIssue"] != (name == "hidden" || name == "canceled") ||
                        (bool)row["canTargetAtCheck"] != (name == "canceled")) || name == "hidden" && (bool)row["visibleAtCheck"] ||
                    command.IsActed || acted.Acts.Count != 0 || debits.Boundaries.Count != 0 || debits.Errors.Count != 0 ||
                    !JToken.DeepEquals(row["before"], row["after"]) || (float)row["swiftAfter"] != 0f)
                    throw new InvalidOperationException("Refusal state mismatch for " + name);
            }
            fixtureStepStarted = elapsedSeconds;
        }

        private IEnumerator ChallengeAfterMark(CavalierClassGraph graph)
        {
            var rider = fixtureAdmission.Rider;
            var pet = fixtureAdmission.Horse;
            var target = fixtureTargets.Target;
            var other = challengeBystander.Target;
            var main = Game.Instance.Player.MainCharacter.Value;
            foreach (var seq in new[] {
                ChallengeRefusal("duplicate", target, graph), ChallengeRefusal("replacement", other, graph),
                ChallengeWeaponCase("own-melee-mark", rider, target, graph, 5, 0),
                ChallengeWeaponCase("own-opportunity-mark", rider, target, graph, 5, 0, true),
                ChallengeWeaponCase("own-melee-bystander", rider, other, graph, 0, 0),
                ChallengeRangedCase(rider, target, graph),
                ChallengeWeaponCase("pet-melee-mark", pet, target, graph, 0, 0),
                ChallengeWeaponCase("other-attacker-mark", main, target, graph, 0, 0),
                ChallengeWeaponCase("mark-attacks-caster", target, rider, graph, 0, 0),
                ChallengeWeaponCase("bystander-attacks-caster", other, rider, graph, 0, -2) })
            {
                try { while (seq.MoveNext()) yield return null; }
                finally { (seq as IDisposable)?.Dispose(); }
            }
            while (!challengeBystander.DestroyAndVerify()) yield return null;
            fixtureEvidence["bystanderRemoved"] = true;
        }

        private IEnumerator ChallengeRangedCase(UnitEntityData rider, UnitEntityData target, CavalierClassGraph graph)
        {
            fixtureAdmission.AssertLive();
            var original = rider.Body.CurrentHandEquipmentSetIndex;
            var before = rider.GetFirstWeapon();
            using (var equipment = new Phase3dRangedWeaponLease(rider))
            {
                equipment.AcquireCompatibleRanged();
                while (!equipment.IsReady || Game.Instance.HandsEquipmentController.IsUpdateScheduledFor(rider)) yield return null;
                var seq = ChallengeWeaponCase("own-ranged-mark", rider, target, graph, 0, 0, ranged: true);
                try { while (seq.MoveNext()) yield return null; }
                finally { (seq as IDisposable)?.Dispose(); }
            }
            while (Game.Instance.HandsEquipmentController.IsUpdateScheduledFor(rider)) yield return null;
            fixtureEvidence["rangedEquipmentRestored"] = rider.Body.CurrentHandEquipmentSetIndex == original && ReferenceEquals(before, rider.GetFirstWeapon());
            if (!(bool)fixtureEvidence["rangedEquipmentRestored"]) throw new InvalidOperationException("Ranged weapon not restored");
        }

        // A single player attack still establishes a manual target in real time. Once the exact
        // command is over, retire only its residual order on the idle, run-owned party member.
        private static JObject ChallengeOrderState(UnitEntityData actor)
        {
            var combat = actor.CombatState;
            return new JObject { ["manual"] = combat.ManualTarget?.UniqueId, ["last"] = combat.LastTarget?.UniqueId,
                ["idle"] = actor.Commands.Empty && actor.Commands.Queue.Count == 0, ["hold"] = actor.HoldState,
                ["standard"] = combat.Cooldown.StandardAction, ["move"] = combat.Cooldown.MoveAction,
                ["swift"] = combat.Cooldown.SwiftAction, ["reactions"] = combat.AttackOfOpportunityCount };
        }

        private void EndChallengeOrder(UnitEntityData actor, UnitEntityData victim, UnitCommand command, JObject attack)
        {
            fixtureAdmission.AssertLive();
            var combat = actor.CombatState;
            var before = ChallengeOrderState(actor);
            var order = new JObject { ["actor"] = actor.UniqueId, ["target"] = victim.UniqueId,
                ["command"] = RuntimeHelpers.GetHashCode(command), ["frame"] = Time.frameCount, ["before"] = before };
            attack["order"] = order;
            if (!command.IsActed || !command.IsFinished || !ReferenceEquals(command.Executor, actor) ||
                !ReferenceEquals(command.Target?.Unit, victim) || !(bool)before["idle"] || actor.HoldState ||
                !(fixturePair.Contains(actor) || ReferenceEquals(actor, Game.Instance.Player.MainCharacter.Value)) ||
                !actor.Group.IsPlayerParty || combat.ManualTarget != null && !ReferenceEquals(combat.ManualTarget, victim) ||
                combat.LastTarget != null && !ReferenceEquals(combat.LastTarget, victim))
                throw new InvalidOperationException("Idle order owner mismatch");
            var stop = combat.ManualTarget != null;
            order["stopped"] = stop;
            if (stop) actor.TryCancelCommands();
            var after = ChallengeOrderState(actor);
            order["after"] = after;
            if (combat.ManualTarget != null || stop && combat.LastTarget != null ||
                new[] { "idle", "hold", "standard", "move", "swift", "reactions" }.Any(k => !JToken.DeepEquals(before[k], after[k])))
                throw new InvalidOperationException("Order or budget changed on stop");
        }

        private void RecordChallengeWait(string name, UnitEntityData actor)
        {
            var wait = ChallengeOrderState(actor);
            wait["case"] = name;
            wait["actor"] = actor.UniqueId;
            wait["frame"] = Time.frameCount;
            wait["hands"] = actor.AreHandsBusyWithAnimation;
            wait["canAct"] = actor.CombatState.CanActInCombat;
            wait["combat"] = actor.IsInCombat;
            wait["commands"] = new JArray(actor.Commands.Raw.Concat(actor.Commands.Queue)
                .Where(c => c != null).Take(8).Select(c => c.GetType().Name));
            fixtureEvidence["waiting"] = wait;
        }

        private IEnumerator ChallengeWeaponCase(string name, UnitEntityData actor, UnitEntityData victim, CavalierClassGraph graph,
            int damage, int armor, bool opportunity = false, UnitEntityData[] sources = null, bool ranged = false)
        {
            while (!actor.Commands.Empty || actor.AreHandsBusyWithAnimation || !actor.CombatState.CanActInCombat ||
                !opportunity && actor.CombatState.Cooldown.StandardAction > 0f)
            {
                RecordChallengeWait(name, actor);
                yield return null;
            }
            fixtureEvidence.Remove("waiting");
            fixtureAdmission.AssertLive();
            if (!actor.Descriptor.State.IsConscious || !victim.Descriptor.State.IsConscious || !actor.IsEnemy(victim))
                throw new InvalidOperationException("The native attack subjects are ineligible: " + name);
            var row = new JObject { ["case"] = name, ["actor"] = actor.UniqueId, ["target"] = victim.UniqueId,
                ["onFoot"] = fixtureAdmission.MountedSelection ? !ExactChallengePairActive() : relationship.State == Domain.RelationshipState.Unmounted };
            challengeAttacks.Add(row);
            var isMain = ReferenceEquals(actor, Game.Instance.Player.MainCharacter.Value);
            var ordinaryLimit = fixtureAdmission.OverlapSelection ? 2 : 1;
            if (isMain && (!fixtureTargets.NonPairPartyAiLease.BeginDeclaredMemberCommand(actor, ordinaryLimit) ||
                challengeBystander != null && !challengeBystander.NonPairPartyAiLease.BeginDeclaredMemberCommand(actor, ordinaryLimit))) throw new InvalidOperationException("The control attack lease could not open.");
            using (var observer = new ChallengeRollObservation(actor, victim, graph, challengeRollErrors, sources))
            {
                bool guest = fixtureAdmission.Company && ReferenceEquals(actor, fixtureAdmission.SecondRider) &&
                    ReferenceEquals(victim, fixtureTargets.Target) && name == "guest-mark" && !opportunity;
                if (guest)
                {
                    void RequireUnpaired()
                    {
                        if (relationship.World.Registry.FindOwner(actor) != null || StrikeBuff(actor) != null ||
                            CavalierChargeEffects.Source(actor) != null || !ReferenceEquals(fixtureAdmission.Horse.Descriptor.Master.Value, fixtureAdmission.Rider) ||
                            !ReferenceEquals(CavalierChallengeService.LiveMarkOf(fixtureAdmission.Rider, graph.ChallengeMark), victim))
                            throw new InvalidOperationException("Unexpected Ranger charge state");
                    }
                    RequireUnpaired();
                    row["onFoot"] = true;
                    observer.ObserveGuest = true;
                    observer.CapturePair = () => { RequireUnpaired(); return CaptureChallengePair(); };
                }
                else if (fixtureAdmission.MountedSelection) observer.CapturePair = CaptureChallengePair;
                observer.ObserveStrikeBuff = fixtureAdmission.StrikeSelection && ReferenceEquals(victim, fixtureAdmission.Rider);
                row["rolls"] = observer.Rolls;
                if (opportunity)
                {
                    while (!actor.CombatState.IsEngage(victim) || !actor.CombatState.CanAttackOfOpportunity ||
                        actor.CombatState.AttackOfOpportunityCount < 1 || !actor.CombatState.AttackOfOpportunity(victim, true)) yield return null;
                    row["reactionsBefore"] = actor.CombatState.AttackOfOpportunityCount;
                    if (!actor.CombatState.AttackOfOpportunity(victim, false)) throw new InvalidOperationException("Native eligible opportunity refused.");
                    observer.Command = actor.Commands.Raw.OfType<UnitAttackOfOpportunity>().Single(c => ReferenceEquals(c.Target, victim));
                    row["reactionsAfter"] = actor.CombatState.AttackOfOpportunityCount;
                }
                else
                {
                    observer.Command = new UnitAttack(victim) { CreatedByPlayer = true, IsSingleAttack = true };
                    actor.Commands.Run(observer.Command);
                }
                row["command"] = RuntimeHelpers.GetHashCode(observer.Command);
                while (!observer.Command.IsFinished || !actor.Commands.Empty)
                {
                    RecordChallengeWait(name, actor);
                    yield return null;
                }
                fixtureEvidence.Remove("waiting");
                row["acted"] = observer.Command.IsActed;
                var roll = observer.Rolls.Count == 1 ? observer.Rolls[0] : null;
                var ordinary = observer.Command as UnitAttack;
                if (roll == null || !observer.Command.IsActed || ordinary != null && !ReferenceEquals(ordinary.LastAttackRule, observer.WeaponRule) ||
                    (bool)roll["opportunity"] != opportunity || (ranged && (bool)roll["melee"]) ||
                    (!ranged && !isMain && !(bool)roll["melee"]) ||
                    !ChallengeModifiersMatch((JArray)roll["damageModifiers"], damage) || !ChallengeModifiersMatch((JArray)roll["acBonuses"], armor) ||
                    (opportunity && (int)row["reactionsBefore"] - (int)row["reactionsAfter"] != 1))
                    throw new InvalidOperationException("Roll, modifier or reaction mismatch for " + name);
                if (guest && relationship.World.Registry.FindOwner(actor) != null) throw new InvalidOperationException("Guest changed");
                if (!opportunity && (guest || !fixtureAdmission.MountedSelection) && !ReferenceEquals(actor, fixtureTargets.Target) &&
                    !ReferenceEquals(actor, challengeBystander?.Target)) EndChallengeOrder(actor, victim, observer.Command, row);
            }
            if (isMain && (challengeBystander != null && !challengeBystander.NonPairPartyAiLease.EndDeclaredMemberCommand(actor) ||
                !fixtureTargets.NonPairPartyAiLease.EndDeclaredMemberCommand(actor))) throw new InvalidOperationException("Control AI lease leaked");
            fixtureStepStarted = elapsedSeconds;
        }

        private static bool ChallengeModifiersMatch(JArray rows, int expected) =>
            expected == 0 ? rows.Count == 0 : rows.Count == 1 && (int)rows[0]["value"] == expected;
    }
}
