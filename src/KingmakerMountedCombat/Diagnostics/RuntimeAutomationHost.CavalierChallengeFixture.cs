using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        private CavalierCombatFixtureAdmission fixtureAdmission;
        private DiagnosticCombatTargetService fixtureTargets;
        private ChallengeActObservation fixtureAct;
        private Sprint8Build fixtureBuilder;
        private CavalierChallengeDebitObservation fixtureDebits;
        private ScopedDiagnosticAiLease<UnitEntityData> fixturePairAi;
        private UnitEntityData[] fixturePair;
        private readonly JObject fixtureEvidence = new JObject();
        private readonly JArray fixtureLevels = new JArray();
        private readonly JArray fixturePetLevels = new JArray();
        private bool fixtureOriginalPause, fixtureSettled;
        private double fixtureStepStarted;
        private double? fixtureCleanupStarted;
        private int fixtureStep;
        private JObject fixtureBefore;

        private sealed class ChallengeActObservation : IUnitCommandActHandler, IDisposable
        {
            internal readonly UnitUseAbility Command;
            internal readonly JArray Acts = new JArray();
            private readonly IDisposable subscription;

            internal ChallengeActObservation(UnitUseAbility command)
            {
                Command = command;
                subscription = EventBus.Subscribe(this);
            }

            public void HandleUnitCommandDidAct(UnitCommand command)
            {
                if (!ReferenceEquals(command, Command)) return;
                Acts.Add(new JObject { ["actor"] = command.Executor?.UniqueId, ["target"] = command.Target?.Unit?.UniqueId,
                    ["command"] = RuntimeHelpers.GetHashCode(command), ["frame"] = Time.frameCount,
                    ["tick"] = Game.Instance.TimeController.GameTime.Ticks, ["actionType"] = command.Type.ToString() });
            }

            public void Dispose() => subscription.Dispose();
        }

        private void StartChallengeFixture(Game game, CavalierClassGraph graph)
        {
            var owner = game.Player.PartyCharacters.Select(unit => unit.Value).Single(unit => unit.UniqueId == request.CavalierCold.OwnerId);
            fixtureOriginalPause = game.IsPaused;
            fixtureAdmission = new CavalierCombatFixtureAdmission(request, coldIsolation, saveAuthorization, graph, owner, owner.Descriptor.Pet);
            coldEvidence["combatFixture"] = fixtureEvidence;
            fixtureEvidence["runId"] = request.RunId;
            fixtureEvidence["sourceRun"] = request.CavalierCold.ProducerRunId;
            fixtureEvidence["sourceSha256"] = request.CavalierCold.Manual.Sha256;
            fixtureEvidence["candidate"] = request.Commit;
            fixtureEvidence["dll"] = request.DllSha256;
            fixtureEvidence["rider"] = owner.UniqueId;
            fixtureEvidence["horse"] = fixtureAdmission.Horse.UniqueId;
            fixtureEvidence["control"] = game.Player.MainCharacter.Value.UniqueId;
            fixtureEvidence["initialChallenge"] = ObserveChallenge(owner.Descriptor, graph);
            fixtureEvidence["controlIdentityBefore"] = CreateControlFacts(game.Player.MainCharacter.Value.Descriptor);
            fixtureEvidence["controlBefore"] = ObserveChallenge(game.Player.MainCharacter.Value.Descriptor, graph);
            fixtureEvidence["levels"] = fixtureLevels;
            // A mode change can revisit preparation. Reassigning a parented token clones it.
            if (fixtureAdmission.StrikeSelection) fixtureEvidence.Add("strike", strike);
            fixtureEvidence["weaponObserverErrors"] = challengeRollErrors;
            fixtureEvidence["petLevels"] = fixturePetLevels;
            fixtureBuilder = new Sprint8Build(logger) { ClassFor = level => graph.Class, Race = owner.Descriptor.Progression.Race,
                Name = owner.CharacterName, AvoidOption = CreateFaultingForeignOption };
            coldStage = 4;
            AdvanceChallengeFixture(1);
        }

        private void AdvanceChallengeFixture(int step)
        {
            fixtureStep = step;
            fixtureStepStarted = elapsedSeconds;
            fixtureEvidence["stage"] = step;
        }

        private void CheckChallengeCombatSaveScope(Game game, UnitEntityData rider, UnitEntityData target, JObject before)
        {
            // The installed paired-persistence patch replaces the stock Player.IsInCombat save term.
            // Its menu permission and this isolated run's actual write authority are separate observations.
            var authority = coldIsolation.Authority;
            var scope = new JObject {
                ["partyInCombat"] = game.Player.IsInCombat, ["riderInCombat"] = rider.IsInCombat, ["targetInCombat"] = target.IsInCombat,
                ["pairedCombatBlocksSave"] = persistence.NativeCombatBlocksSave(game.Player),
                ["entries"] = authority.AssistedColdEntryCount, ["writableEntries"] = authority.AssistedColdWritableEntries,
                ["admittedLoads"] = authority.AdmittedNativeLoadRequests, ["admittedWrites"] = authority.AdmittedNativeWriteRequests,
                ["saveRequests"] = saveRequestCount
            };
            before["combatSaveScope"] = scope;
            before["saveAllowedInCombat"] = game.SaveManager.IsSaveAllowed();
            if (!(bool)scope["partyInCombat"] || !(bool)scope["riderInCombat"] || !(bool)scope["targetInCombat"] ||
                (bool)scope["pairedCombatBlocksSave"] || !(bool)before["saveAllowedInCombat"])
                throw new InvalidOperationException("Combat or paired menu mismatch");
            if ((int)scope["entries"] != 1 || (int)scope["writableEntries"] != 0 || (int)scope["admittedLoads"] != 1 ||
                (int)scope["admittedWrites"] != 0 || (int)scope["saveRequests"] != 0)
                throw new InvalidOperationException("Expected one read-only load, no save");
        }

        // visible: the point must also be in native line of sight of apartFrom (a caster whose ability needs it) and 3 m clear of every given unit.
        private static Vector3 ChallengeTargetPoint(UnitEntityData rider, UnitEntityData apartFrom = null, bool visible = false, params UnitEntityData[] clear)
        {
            var path = global::AstarPath.active;
            if (path == null) throw new InvalidOperationException("The native navigation graph is unavailable.");
            for (var i = 0; i < 16; i++)
            {
                var nearest = path.GetNearest(rider.Position + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * 8f);
                var delta = nearest.clampedPosition - rider.Position;
                delta.y = 0f;
                if (nearest.node != null && nearest.node.Walkable && Math.Abs(delta.magnitude - 8f) <= 1f &&
                    (apartFrom == null || Vector3.Distance(nearest.clampedPosition, apartFrom.Position) >= 6f) &&
                    clear.All(unit => Vector3.Distance(nearest.clampedPosition, unit.Position) >= 3f) && (!visible || Kingmaker.Designers.GameHelper.CheckLOS(apartFrom.Position, nearest.clampedPosition))) return nearest.clampedPosition;
            }
            throw new InvalidOperationException("No walkable target at 7-9 m");
        }

        private void CommitChallengeFixtureLevel(Game game, CavalierClassGraph graph, UnitEntityData actor, Sprint8Build builder, JArray levels)
        {
            fixtureAdmission.AssertLive();
            var tacticianCeiling = fixtureAdmission.TacticianCeiling(actor);
            if (tacticianCeiling > 0) fixtureAdmission.AssertTacticianHire(actor, actor.Descriptor.Pet);
            else if (ReferenceEquals(actor, fixtureAdmission.SecondRider)) fixtureAdmission.AssertSecondPair();
            else if (!ReferenceEquals(actor, fixtureAdmission.Rider)) throw new InvalidOperationException("Foreign level-up subject");
            var unit = actor.Descriptor;
            var progression = unit.Progression;
            var next = progression.CharacterLevel + 1;
            var before = progression.Experience;
            var threshold = BlueprintRoot.Instance.Progression.XPTable.GetBonus(next);
            var row = new JObject { ["level"] = next, ["xpBefore"] = before, ["threshold"] = threshold,
                ["rate"] = game.Player.ExperienceRatePercent };
            levels.Add(row);
            var terminalLevels = fixtureAdmission.TypedSelection && fixtureStep == 15 && ReferenceEquals(actor, fixtureAdmission.Rider);
            var ceiling = tacticianCeiling > 0 ? tacticianCeiling : terminalLevels ? 19 : fixtureAdmission.LevelGoal;
            if (next < 2 || next > ceiling || game.Player.ExperienceRatePercent != 100 || before > threshold)
                throw new InvalidOperationException("Ineligible for Cavalier XP");
            if (threshold > before) progression.GainExperience(threshold - before, false);
            row["xpAfter"] = progression.Experience;
            if (progression.Experience != threshold) throw new InvalidOperationException("XP threshold missed");
            row["builder"] = WhileOffered(graph, () => builder.CommitOwnLevel(unit));
            row["classLevel"] = progression.GetClassLevel(graph.Class);
            if (fixtureAdmission.ThresholdSelection || terminalLevels) row["demanding"] = progression.Features.HasFact(graph.DemandingChallenge);
            row["challenge"] = ObserveChallenge(unit, graph);
            if (progression.CharacterLevel != next || progression.GetClassLevel(graph.Class) != next ||
                graph.ChallengeResource.GetMaxAmount(unit) != CavalierChallengeRules.DailyUses(next) ||
                (terminalLevels && (int)row["challenge"]["resourceLeft"] != 0))
                throw new InvalidOperationException("Cavalier level or uses mismatch");
        }

        // A new choice of the class needs its offer at that moment (CavalierLevelSessions.Admits). A plan levels inside its hires' publication; any
        // other fixture gets the same guarded one here, for this one level, and it is gone again before the next frame.
        private JObject WhileOffered(CavalierClassGraph graph, Func<JObject> level)
        {
            var service = CavalierClass;
            if (service.PrivatelyPublished) return level();
            var classes = BlueprintRoot.Instance.Progression;
            var original = classes.CharacterClasses.ToArray();
            if (original.Contains(graph.Class)) throw new InvalidOperationException("The class is listed without an offer");
            var authorization = OpenGuardedAuthorization(request.EvidenceRoot, request.RunId, request.TransactionToken);
            if (authorization == null) throw new InvalidOperationException("Missing private level authority");
            try
            {
                if (!service.PublishPrivately(out var error, () => LockStillHeld(request.EvidenceRoot) && LaunchPhaseHeld(request.EvidenceRoot)) ||
                    !CavalierPublicSteps.InPlace(classes.CharacterClasses, original, graph.Class))
                    throw new InvalidOperationException("Guarded level publication failed: " + error);
                return level();
            }
            finally
            {
                var withdrawn = WithdrawCreatePublication(service);
                if (withdrawn) authorization.Dispose(); else cavalierHeldAuthorization = authorization;
                if (!withdrawn || !classes.CharacterClasses.SequenceEqual(original)) throw new InvalidOperationException("Level visibility leak");
            }
        }

        private bool ChallengePetSettled(UnitEntityData owner, UnitEntityData pet, JArray levels)
        {
            if (fixtureAdmission.TacticianCeiling(owner) > 0) fixtureAdmission.AssertTacticianHire(owner, pet);
            else if (ReferenceEquals(owner, fixtureAdmission.SecondRider))
            {
                if (fixtureAdmission.HasRanger) fixtureAdmission.AssertRanger(); else fixtureAdmission.AssertSecondPair();
                if (!ReferenceEquals(pet, fixtureAdmission.SecondHorse)) throw new InvalidOperationException("Foreign companion");
            }
            else if (!ReferenceEquals(owner, fixtureAdmission.Rider) || !ReferenceEquals(pet, fixtureAdmission.Horse))
                throw new InvalidOperationException("Foreign Horse level-up");
            if (!ReferenceEquals(owner.Descriptor.Pet, pet) || !ReferenceEquals(pet.Descriptor.Master.Value, owner))
                throw new InvalidOperationException("The native Horse progression link changed.");
            var source = owner.Descriptor.Progression.Features.Enumerable
                .Select(fact => fact.Get<HorseCompanionAddPet>()).Single(value => value != null);
            if (source.DeferredProgressionFailed) throw new InvalidOperationException("Deferred Horse progression failed");
            if (source.DeferredProgressionPending || !source.NativeProgressionReady) return false;
            var before = pet.Descriptor.Progression.CharacterLevel;
            var expected = source.ExpectedCharacterLevel;
            if (!ReferenceEquals(source.SpawnedPet, pet) || before > expected)
                throw new InvalidOperationException("Horse or bond level mismatch");
            if (!Kingmaker.UnitLogic.Class.LevelUp.LevelUpController.CanLevelUp(pet.Descriptor)) return before == expected;
            if (before >= expected || !source.NativeManualLevelingReady)
                throw new InvalidOperationException("Extra Horse level available");
            fixtureAdmission.AssertLive();
            var petClass = pet.Blueprint.GetComponent<AddClassLevels>().CharacterClass;
            var record = NativeHorseFixtureAcquisition.CommitPetLevel(pet, petClass,
                pet.Blueprint == horseCompanion.RidingDogUnit ? horseCompanion.RidingDogUpgrade : horseCompanion.HorseUpgrade, logger);
            levels.Add(record);
            if (record.Value<bool>("committed") != true || pet.Descriptor.Progression.CharacterLevel != before + 1)
                throw new InvalidOperationException("Horse did not gain one level");
            return false;
        }

        private static JObject FixtureRewards(Game game, UnitEntityData owner)
        {
            return new JObject { ["riderXp"] = owner.Descriptor.Progression.Experience,
                ["mainXp"] = game.Player.MainCharacter.Value.Descriptor.Progression.Experience, ["money"] = game.Player.Money,
                ["inventory"] = new JArray(game.Player.Inventory.Items.Select(item => item.Blueprint.AssetGuid + "/" + item.Count)
                    .OrderBy(value => value, StringComparer.Ordinal)) };
        }

        private void UpdateChallengeFixture(Game game, CavalierClassGraph graph)
        {
            var rider = fixtureAdmission.Rider;
            var target = fixtureTargets?.Target;
            if (challengeRollErrors.Count != 0) throw new InvalidOperationException("Challenge weapon observation failed: " + challengeRollErrors[0]);
            if (elapsedSeconds - fixtureStepStarted > 40) throw new InvalidOperationException("Timed out at Challenge fixture stage " + fixtureStep + ".");
            if (!fixtureSettled && !tacticianHoldPause) ResumePlay();
            switch (fixtureStep)
            {
                case 1:
                    if (!ChallengePetSettled(rider, fixtureAdmission.Horse, fixturePetLevels)) return;
                    if (rider.Descriptor.Progression.CharacterLevel < fixtureAdmission.LevelGoal) { CommitChallengeFixtureLevel(game, graph, rider, fixtureBuilder, fixtureLevels); return; }
                    if (fixtureAdmission.HireSelection)
                    {
                        if (game.Player.IsInCombat || rider.IsInCombat) throw new InvalidOperationException("Combat before Tactician provisioning");
                        if (fixtureAdmission.Plan) challengeRulesSequence = PlanFlatten(PlanRun(game, graph), PlanLive);
                        else challengeRulesSequence = fixtureAdmission.PartySave ? PartySave(game, graph) : fixtureAdmission.BannerSelection ? BannerAura(game, graph) :
                            request.Scenario == RuntimeRequest.CavalierTacticianShareScenario ? TacticianShare(game, graph) :
                            request.Scenario == RuntimeRequest.CavalierTacticianLifeScenario ? TacticianLife(game, graph) :
                            request.Scenario == RuntimeRequest.CavalierTacticianCombatScenario ? TacticianCombat(game, graph) : TacticianSwift(game, graph);
                        AdvanceChallengeFixture(13);
                        return;
                    }
                    if (fixtureAdmission.HasRanger && !rangerPrepared)
                    {
                        challengeRulesSequence = PrepareStrikeRanger(game);
                        AdvanceChallengeFixture(12);
                        return;
                    }
                    if (fixtureAdmission.SecondCavalier && !overlapPrepared)
                    {
                        challengeRulesSequence = PrepareDemandingSecondPair(game, graph);
                        AdvanceChallengeFixture(12);
                        return;
                    }
                    if (fixtureAdmission.MountedSelection && !fixtureAdmission.OnFoot && mountedChallengeOwner == null)
                    {
                        challengeRulesSequence = MountChallengePair();
                        AdvanceChallengeFixture(12);
                        return;
                    }
                    if (fixtureAdmission.StrikeSelection && !PrepareStrike(game)) return;
                    if (fixtureAdmission.RulesSelection || fixtureAdmission.SpentSelection || fixtureAdmission.LifeSelection || fixtureAdmission.ThresholdSelection || fixtureAdmission.MountedSelection || fixtureAdmission.TypedSelection)
                    {
                        if (game.Player.IsInCombat || rider.IsInCombat) throw new InvalidOperationException("Combat before provisioning");
                        var initialDaily = ObserveChallenge(rider.Descriptor, graph);
                        fixtureEvidence["dailyBeforeSetup"] = initialDaily;
                        var full = CavalierChallengeRules.DailyUses(fixtureAdmission.LevelGoal);
                        if ((int)initialDaily["resourceLeft"] < full) Kingmaker.Controllers.Rest.RestController.ApplyRest(rider.Descriptor);
                        fixtureEvidence["dailyAfterSetup"] = ObserveChallenge(rider.Descriptor, graph);
                        if ((int)fixtureEvidence["dailyAfterSetup"]["resourceLeft"] != full)
                            throw new InvalidOperationException("Unsettled L5 uses");
                    }
                    fixtureBefore = FixtureRewards(game, rider);
                    fixtureEvidence["beforeCombat"] = fixtureBefore;
                    fixtureAdmission.AssertLive();
                    FixtureLease(fixtureAdmission.SecondCavalier || fixtureAdmission.HasRanger
                        ? new[] { rider, fixtureAdmission.Horse, fixtureAdmission.SecondRider, fixtureAdmission.SecondHorse }
                        : new[] { rider, fixtureAdmission.Horse });
                    if (fixtureAdmission.TypedSelection) PrepareCavalierAreaItem();
                    fixtureTargets = new DiagnosticCombatTargetService(logger, fixtureAdmission.ThresholdSelection);
                    var proposed = fixtureAdmission.StrikeSelection ? StrikePoint() : ChallengeTargetPoint(rider);
                    var origin = rider.Position;
                    target = fixtureTargets.SpawnForCavalier(fixtureAdmission, proposed);
                    fixtureEvidence["foe"] = new JObject { ["id"] = target.UniqueId, ["blueprint"] = target.Blueprint.AssetGuid,
                        ["group"] = fixtureTargets.CreatedRuntimeGroupId, ["noLoot"] = fixtureTargets.TargetHasNoLoot,
                        ["noXp"] = fixtureTargets.NoExperienceReward, ["durability"] = fixtureTargets.TargetDurabilityLeaseAmount,
                        ["distance"] = Vector3.Distance(rider.Position, target.Position), ["hostile"] = fixtureTargets.BidirectionalHostilityVerified };
                    if (fixtureAdmission.StrikeSelection)
                    {
                        JArray Coordinates(Vector3 v) => new JArray(v.x, v.y, v.z);
                        strike["placement"] = new JObject { ["caster"] = rider.UniqueId, ["target"] = target.UniqueId,
                            ["before"] = Coordinates(origin), ["proposed"] = Coordinates(proposed),
                            ["atSpawn"] = Coordinates(rider.Position), ["actual"] = Coordinates(target.Position),
                            ["frame"] = Time.frameCount };
                        if (RuntimeRequest.RangerCorridor(request.RunId)) RangerLane(target);
                        float actual = Vector3.Distance(rider.Position, target.Position);
                        if (!(actual >= 7f && actual <= 10f)) throw new InvalidOperationException("Charge target outside 7-10m");
                    }
                    AdvanceChallengeFixture(2);
                    return;
                case 2:
                    if (!fixtureTargets.PrepareForPlayerClick(target)) return;
                    if (!fixtureTargets.QueueBidirectionalCombatMemory(rider, target))
                        throw new InvalidOperationException("Rider/foe memory failed");
                    if (fixtureAdmission.RulesSelection) StartChallengeRuleSequence(true, graph);
                    else AdvanceChallengeFixture(3);
                    return;
                case 3:
                    if (!fixtureTargets.RefreshBidirectionalCombatMemoryLease())
                        throw new InvalidOperationException("The combat memory lease changed: " + fixtureTargets.LastCombatMemoryLeaseFailure);
                    if (!game.Player.IsInCombat || !rider.IsInCombat || !target.IsInCombat || !rider.Commands.Empty || rider.CombatState.Cooldown.SwiftAction > 0f) return;
                    fixtureAdmission.AssertLive();
                    if (fixtureAdmission.StrikeTurns && !StrikeRiderTurn()) return;
                    var ability = rider.Descriptor.Abilities.Enumerable.Single(value => ReferenceEquals(value.Blueprint, graph.ChallengeAbility)).Data;
                    var wrapper = new TargetWrapper(target);
                    var before = ObserveChallenge(rider.Descriptor, graph);
                    before["swift"] = rider.CombatState.Cooldown.SwiftAction;
                    var mountedCaster = fixtureAdmission.MountedSelection && !fixtureAdmission.Ranger && !fixtureAdmission.OnFoot;
                    before["onFoot"] = mountedCaster ? !ExactChallengePairActive() : fixtureAdmission.Ranger ? relationship.World.Registry.FindOwner(rider) == null : relationship.State == RelationshipState.Unmounted;
                    before["turnBased"] = CombatController.IsInTurnBasedCombat();
                    before["visible"] = target.IsVisibleForPlayer;
                    before["canTarget"] = ability.CanTarget(wrapper);
                    before["available"] = ability.IsAvailable;
                    fixtureEvidence["beforeCommand"] = before;
                    CheckChallengeCombatSaveScope(game, rider, target, before);
                    if ((bool)before["onFoot"] == mountedCaster || (bool)before["turnBased"] != fixtureAdmission.StrikeTurns || !(bool)before["canTarget"] ||
                        !(bool)before["available"] || !(bool)before["visible"] || (int)before["marks"] != 0 ||
                        (int)before["resourceMax"] != CavalierChallengeRules.DailyUses(fixtureAdmission.LevelGoal) || (int)before["resourceLeft"] < 1)
                        throw new InvalidOperationException("Real-time cast not ready");
                    var command = mountedCaster || fixtureAdmission.Ranger ? ClickMountedChallenge(graph, target) : new UnitUseAbility(ability, wrapper);
                    fixtureDebits = new CavalierChallengeDebitObservation(command, graph.ChallengeResource);
                    fixtureEvidence["debits"] = fixtureDebits.Boundaries;
                    fixtureEvidence["observerErrors"] = fixtureDebits.Errors;
                    fixtureAct = new ChallengeActObservation(command);
                    fixtureEvidence["command"] = RuntimeHelpers.GetHashCode(command);
                    fixtureEvidence["events"] = fixtureAct.Acts;
                    fixtureEvidence["dispatchFrame"] = Time.frameCount;
                    if (!mountedCaster && !fixtureAdmission.Ranger) rider.Commands.Run(command);
                    AdvanceChallengeFixture(4);
                    return;
                case 4:
                    fixtureEvidence["peakSwift"] = Math.Max((float?)fixtureEvidence["peakSwift"] ?? 0f, rider.CombatState.Cooldown.SwiftAction);
                    if (!fixtureAct.Command.IsFinished) return;
                    var after = ObserveChallenge(rider.Descriptor, graph);
                    var buff = CavalierChallengeService.Current.SourceOf(rider.UniqueId) as Buff;
                    after["caster"] = buff?.MaybeContext?.MaybeCaster?.UniqueId;
                    after["markedTarget"] = CavalierChallengeService.LiveMarkOf(rider, graph.ChallengeMark)?.UniqueId;
                    after["acted"] = fixtureAct.Command.IsActed;
                    after["finished"] = fixtureAct.Command.IsFinished;
                    after["frame"] = Time.frameCount;
                    fixtureEvidence["afterCommand"] = after;
                    var swift = fixtureDebits.Boundaries.SingleOrDefault(row => (string)row["kind"] == "swift");
                    var spend = fixtureDebits.Boundaries.SingleOrDefault(row => (string)row["kind"] == "resource");
                    if (fixtureDebits.Errors.Count != 0 || fixtureDebits.Boundaries.Count != 2 || swift == null || spend == null ||
                        (float)swift["before"] != 0 || (float)swift["value"] <= 0 || (int)spend["amount"] != 1 ||
                        (int)spend["before"] != (int)fixtureEvidence["beforeCommand"]["resourceLeft"] ||
                        fixtureAct.Acts.Count != 1 || !fixtureAct.Command.IsActed || (int)after["resourceLeft"] + 1 != (int)fixtureEvidence["beforeCommand"]["resourceLeft"] ||
                        (float)fixtureEvidence["peakSwift"] <= 0f || (string)after["caster"] != rider.UniqueId || (string)after["markedTarget"] != target.UniqueId ||
                        (int)after["marks"] != 1) throw new InvalidOperationException("Cast, debit or mark mismatch");
                    if (fixtureAdmission.RulesSelection || fixtureAdmission.LifeSelection || fixtureAdmission.ThresholdSelection || fixtureAdmission.MountedSelection || fixtureAdmission.TypedSelection)
                    {
                        fixtureAct.Dispose();
                        fixtureAct = null;
                        fixtureDebits.Dispose();
                        fixtureDebits = null;
                        if (fixtureAdmission.LifeSelection || fixtureAdmission.ThresholdSelection || fixtureAdmission.MountedSelection || fixtureAdmission.TypedSelection)
                        {
                            challengeRulesSequence = fixtureAdmission.TypedSelection ? ChallengeTargetTypes(graph) :
                                fixtureAdmission.OnFoot ? FootCharge(graph) :
                                fixtureAdmission.BannerCharge ? BannerCharge(graph) :
                                fixtureAdmission.StrikeSelection ? StrikeOrder(graph) :
                                fixtureAdmission.MountedSelection ? MountedChallengeAttacks(graph) :
                                fixtureAdmission.OverlapSelection ? ChallengeOverlap(graph) :
                                fixtureAdmission.ThresholdSelection ? ChallengeThreshold(graph) : ChallengeLife(graph);
                            AdvanceChallengeFixture(11);
                        }
                        else StartChallengeRuleSequence(false, graph);
                    }
                    else AdvanceChallengeFixture(5);
                    return;
                case 12:
                case 13:
                case 14:
                case 15:
                case 11:
                    if (challengeRulesSequence.MoveNext()) return;
                    (challengeRulesSequence as IDisposable)?.Dispose();
                    challengeRulesSequence = null;
                    if (fixtureStep == 13 || fixtureStep == 14 || fixtureStep == 15)
                    {
                        VerifyChallengeControl(game);
                        FinishCavalierIsolatedCold();
                        return;
                    }
                    AdvanceChallengeFixture(fixtureStep == 12 ? 1 : 5);
                    return;
                case 6:
                case 7:
                    TickChallengeRules(fixtureStep == 6);
                    return;
                case 5:
                    if (!fixtureTargets.DestroyAndVerify()) return;
                    fixtureAdmission.AssertLive();
                    var rewards = FixtureRewards(game, rider);
                    fixtureEvidence["afterCombat"] = rewards;
                    fixtureEvidence["controlAfter"] = ObserveChallenge(game.Player.MainCharacter.Value.Descriptor, graph);
                    fixtureEvidence["markAfterRemoval"] = CavalierChallengeService.LiveMarkOf(rider, graph.ChallengeMark)?.UniqueId;
                    if (!JToken.DeepEquals(fixtureBefore, rewards) || (string)fixtureEvidence["markAfterRemoval"] != null ||
                        CavalierChallengeService.Current.Count != 0 || !JToken.DeepEquals(fixtureEvidence["controlBefore"], fixtureEvidence["controlAfter"]))
                        throw new InvalidOperationException("Removal left mark or changed rewards");
                    if (fixtureAdmission.MountedSelection && !fixtureAdmission.OnFoot)
                    {
                        if (game.Player.IsInCombat || rider.IsInCombat || !rider.Commands.Empty || !fixtureAdmission.Horse.Commands.Empty) return;
                        ReleaseStrikeMode();
                        challengeRulesSequence = fixtureAdmission.BannerCharge ? BannerDismounted(game, graph) : DismountChallengePair();
                        AdvanceChallengeFixture(14);
                        return;
                    }
                    if (fixtureAdmission.OverlapSelection)
                    {
                        if (game.Player.IsInCombat || rider.IsInCombat || game.CurrentMode != Kingmaker.GameModes.GameModeType.Default) return;
                        SettleChallengeFixture();
                        challengeRulesSequence = RespecDemandingSecond(game, graph);
                        AdvanceChallengeFixture(13);
                        return;
                    }
                    if (fixtureAdmission.TypedSelection)
                    {
                        if (game.Player.IsInCombat || rider.IsInCombat) return;
                        SettleChallengeFixture();
                        challengeRulesSequence = ChallengeFinalLevels(game, graph);
                        AdvanceChallengeFixture(15);
                        return;
                    }
                    if (fixtureAdmission.SpentSelection) { AdvanceChallengeFixture(9); return; }
                    if (fixtureAdmission.RulesSelection) { AdvanceChallengeFixture(8); return; }
                    VerifyChallengeControl(game);
                    FinishCavalierIsolatedCold();
                    return;
                case 9:
                    StartChallengeCheckpoint(game, graph);
                    return;
                case 10:
                    if (PollChallengeCheckpoint(game, graph)) FinishCavalierIsolatedCold();
                    return;
                case 8:
                    if (game.Player.IsInCombat || rider.IsInCombat || game.CurrentMode != Kingmaker.GameModes.GameModeType.Default) return;
                    fixtureAdmission.AssertLive();
                    var spent = ObserveChallenge(rider.Descriptor, graph);
                    fixtureEvidence["restBefore"] = spent;
                    if ((int)spent["resourceLeft"] != (int)fixtureEvidence["afterCommand"]["resourceLeft"] ||
                        (int)spent["resourceLeft"] >= (int)spent["resourceMax"] || (int)spent["marks"] != 0)
                        throw new InvalidOperationException("Spent use changed before rest");
                    Kingmaker.Controllers.Rest.RestController.ApplyRest(rider.Descriptor);
                    var restored = ObserveChallenge(rider.Descriptor, graph);
                    fixtureEvidence["restAfter"] = restored;
                    if ((int)restored["resourceLeft"] != 2 || (int)restored["resourceMax"] != 2 || (int)restored["marks"] != 0)
                        throw new InvalidOperationException("Rest did not restore uses");
                    VerifyChallengeControl(game);
                    FinishCavalierIsolatedCold();
                    return;
            }
        }

        private int checkpointCallbacks;
        private SaveInfo checkpointDescriptor, checkpointInput;

        private void StartChallengeCheckpoint(Game game, CavalierClassGraph graph)
        {
            var rider = fixtureAdmission.Rider;
            var manager = game.SaveManager;
            if (game.Player.IsInCombat || rider.IsInCombat || game.CutsceneLock || !rider.Commands.Empty ||
                game.CurrentMode != Kingmaker.GameModes.GameModeType.Default || !manager.IsSaveAllowed() ||
                LoadingProcess.Instance.IsLoadingInProcess || NativePersistenceIsolation.HasPendingWrites) return;
            fixtureAdmission.AssertLive();
            var observed = ObserveChallenge(rider.Descriptor, graph);
            if ((int)observed["resourceLeft"] != 1 || (int)observed["resourceMax"] != 2 || (int)observed["marks"] != 0 ||
                (int)fixtureEvidence["afterCommand"]["resourceLeft"] != 1 || !fixtureTargets.TargetEntityRemoved ||
                !fixtureTargets.RuntimeGroupRemoved || !fixtureTargets.RuntimeFactionRemoved || CavalierChallengeService.Current.Count != 0)
                throw new InvalidOperationException("Need one use, no mark or foe");
            VerifyChallengeControl(game);
            SettleChallengeFixture();
            if (fixturePairAi.LastRestoreVerified != true || !fixtureTargets.NonPairPartyAiLeaseRestored)
                throw new InvalidOperationException("Checkpoint AI");
            WriteCavalierCheckpoint(game, observed);
        }

        private void WriteCavalierCheckpoint(Game game, JObject observed)
        {
            var rider = fixtureAdmission.Rider;
            var manager = game.SaveManager;
            var input = request.CavalierCold.Manual;
            var authority = coldIsolation.Authority;
            checkpointInput = manager.Take(2).Count() == 1 ? manager.Single() : null;
            if (!manager.AreSavesUpToDate || checkpointInput == null || checkpointInput.Type != SaveInfo.SaveType.Manual ||
                checkpointInput.FileName != input.FileName || checkpointInput.GameId != input.GameId || checkpointInput.GameName != input.GameName ||
                checkpointInput.FolderName != coldIsolation.Source.FolderName || checkpointInput.Name != input.InternalName ||
                !checkpointInput.IsActuallySaved || checkpointInput.OperationState != SaveInfo.StateType.None ||
                !ReferenceEquals(game.Player.SavedInArea, game.CurrentlyLoadedArea) || NativePersistenceIsolation.NativeSlotRotationEnabled ||
                CreateHash(coldIsolation.Source.FolderName) != input.Sha256 || !manager.IsSaveAllowed())
                throw new InvalidOperationException("Checkpoint state changed");
            var number = manager.FindUnusedSaveNumber(SaveInfo.SaveType.Manual);
            var output = manager.CreateNewSave(authority.CheckpointName);
            if (output == null || output.IsActuallySaved || output.HasFileOnDisk || output.IsAutoLevelupSave ||
                output.Type != SaveInfo.SaveType.Manual ||
                output.Name != authority.CheckpointName || !ReferenceEquals(output.Area, game.CurrentlyLoadedArea))
                throw new InvalidOperationException("Expected new Manual slot");
            coldIsolation.Authority.ReserveCavalierSpentManual(input, number);
            checkpointDescriptor = output;
            fixtureEvidence["checkpoint"] = new JObject { ["before"] = observed, ["saveAllowed"] = manager.IsSaveAllowed(),
                ["inCombat"] = game.Player.IsInCombat, ["nativeNumber"] = number, ["inputSha256"] = input.Sha256,
                ["requestedFrame"] = Time.frameCount, ["owner"] = Sprint8Facts.Owner(horseCompanion, rider.Descriptor),
                ["pet"] = Sprint8Facts.Pet(horseCompanion, fixtureAdmission.Horse),
                ["benefits"] = CavalierBenefitObservation.Observe(rider.Descriptor) };
            if (!fixtureAdmission.Checkpoint) AdvanceChallengeFixture(10);
            game.SaveGame(output, () => checkpointCallbacks++);
        }

        private bool PollChallengeCheckpoint(Game game, CavalierClassGraph graph)
        {
            if (checkpointCallbacks == 0 || NativePersistenceIsolation.HasPendingWrites || LoadingProcess.Instance.IsLoadingInProcess ||
                !game.SaveManager.AreSavesUpToDate) return false;
            var authority = coldIsolation.Authority;
            var saves = game.SaveManager.ToArray();
            var saved = saves.SingleOrDefault(s => s.FileName == authority.CheckpointLeaf);
            var input = request.CavalierCold.Manual;
            var root = authority.Root;
            var completion = persistence.LastCompletedSave;
            if (checkpointCallbacks != 1 || saves.Length != 2 || !saves.Contains(checkpointInput) ||
                completion == null || completion.Sequence != 1 || persistence.CompletedSaveCount != 1 ||
                !ReferenceEquals(completion.Requested, checkpointDescriptor) || !ReferenceEquals(completion.Written, saved) ||
                saved == null || completion.Path != saved.FolderName || saved.GameId != input.GameId || saved.GameName != input.GameName ||
                saved.Name != authority.CheckpointName || saved.Area?.AssetGuidThreadSafe != input.Area ||
                saved.Type != SaveInfo.SaveType.Manual || !saved.IsActuallySaved || !saved.HasFileOnDisk ||
                saved.IsAutoLevelupSave || saved.OperationState != SaveInfo.StateType.None ||
                saved.FolderName != System.IO.Path.Combine(root, authority.CheckpointLeaf) ||
                !saveAuthorization.IsExactPersistenceScope(authority) || !NativePersistenceIsolation.IsExactAuthority(authority) ||
                game.SaveManager.SavePath != root || authority.AdmittedNativeWriteRequests != 1 || authority.AdmittedNativeLoadRequests != 1 ||
                CreateHash(coldIsolation.Source.FolderName) != input.Sha256)
                throw new InvalidOperationException("Manual pair commit failed");
            var cp = (JObject)fixtureEvidence["checkpoint"];
            cp["after"] = ObserveChallenge(fixtureAdmission.Rider.Descriptor, graph);
            if (!JToken.DeepEquals(cp["before"], cp["after"])) throw new InvalidOperationException("Saving changed the spent Challenge state.");
            cp["manual"] = new JObject { ["fileName"] = saved.FileName, ["internalName"] = saved.Name, ["gameId"] = saved.GameId,
                ["gameName"] = saved.GameName, ["area"] = saved.Area.AssetGuidThreadSafe, ["sha256"] = CreateHash(saved.FolderName),
                ["length"] = new System.IO.FileInfo(saved.FolderName).Length };
            cp["callbacks"] = checkpointCallbacks;
            cp["loads"] = authority.AdmittedNativeLoadRequests;
            cp["writes"] = authority.AdmittedNativeWriteRequests;
            cp["completedFrame"] = Time.frameCount;
            if (fixtureAdmission.Checkpoint) fixtureAdmission.ConfirmChargeSave((string)cp["manual"]["sha256"]);
            return true;
        }

        private void VerifyChallengeControl(Game game)
        {
            RecordChallengeControl(fixtureEvidence, CreateControlFacts(game.Player.MainCharacter.Value.Descriptor),
                fixtureStep == 15 && (bool?)challengeTypes["missingSplash"] == true);
        }

        private static void RecordChallengeControl(JObject fixtureEvidence, JObject after, bool missingSplash)
        {
            fixtureEvidence["controlIdentityAfter"] = after;
            bool explained;
            if (!ControlUnchangedOrExplained((JObject)fixtureEvidence["controlIdentityBefore"], after, out explained) ||
                (int)after["cavalierLevel"] != 0 || (bool)after["hasPet"])
                throw new InvalidOperationException("Main character identity changed");
            if (explained) fixtureEvidence["controlExplainedTransition"] = ExplainedControlIdentity;
            if (missingSplash) throw new InvalidOperationException("No secondary splash after payment");
        }

        // One AI lease over the given party members, restored by SettleChallengeFixture.
        private void FixtureLease(UnitEntityData[] units)
        {
            if (PartyAi?.FieldType != typeof(bool)) throw new InvalidOperationException("The native AI field changed.");
            fixturePair = units;
            var rider = fixtureAdmission.Rider;
            fixturePairAi = new ScopedDiagnosticAiLease<UnitEntityData>(unit => unit.UniqueId,
                unit => fixturePair.Contains(unit) && unit.IsInState && unit.Group == rider.Group && unit.Group.IsPlayerParty,
                unit => unit.Commands.Empty, unit => (bool)PartyAi.GetValue(unit), unit => unit.IsAIEnabled,
                (unit, value) => unit.IsAIEnabled = value);
            fixturePairAi.Acquire(fixturePair);
        }

        // A run that was stopped by a native dialog, or a plan whose whole admission (PlanLive) does not stand, stays as it is: nothing on its way
        // out, no finally block and no cleanup, lets the game go on, changes its combat mode, selects or gives an order. What could not be
        // returned then is recorded and fails.
        private bool PlayMayGoOn()
        {
            // An ending that waits for a save holds everything. PublicLost is the admission of the Sprint 08B runs, which have no fixture.
            if (CavalierDialogShown() || OnlyFinish || planSaving || PublicLost(true) != null) return false;
            if (OwnReload && RuntimeRequest.LoadsLion(request.RunId) && party?["ride"] is JObject ride)
            {
                try { LionRideLive(Game.Instance); return true; }
                catch (Exception error) { ride["custodyLost"] = error.Message; return false; }
            }
            if (RecoveryReload && coldIsolation?.Authority != null)
            {
                try { BearBoarCustody(Game.Instance); return !bearBoarTravelling; }
                catch (Exception error) { bearBoarCold["custodyLost"] = error.Message; return false; }
            }
            if (fixtureAdmission?.Plan != true) return true;
            if (fixtureAdmission.Travelling) return false;
            try { PlanLive(); return true; }
            catch (Exception error) { plan["custodyLost"] = error.Message; return false; }
        }

        // What a finally block has to return to the game: at once, or within the bounded cleanup (WaitForChallengeTargetCleanup) once the way is
        // clear. FinishCavalierIsolatedCold fails what is left.
        private readonly System.Collections.Generic.Queue<System.Collections.Generic.KeyValuePair<string, Action>> heldReturns =
            new System.Collections.Generic.Queue<System.Collections.Generic.KeyValuePair<string, Action>>();

        private void ReturnWhenClear(string name, Action action)
        {
            if (PlayMayGoOn()) action();
            else heldReturns.Enqueue(new System.Collections.Generic.KeyValuePair<string, Action>(name, action));
        }

        private bool ReturnHeld()
        {
            while (heldReturns.Count != 0)
            {
                if (!PlayMayGoOn()) return false;
                var held = heldReturns.Dequeue();
                try { held.Value(); }
                catch (Exception error) { coldFailures.Add(held.Key + ": " + error); }
            }
            return true;
        }

        private void ResumePlay() { if (Game.Instance.IsPaused && PlayMayGoOn()) Game.Instance.IsPaused = false; }

        private void EndHeldPause()
        {
            tacticianHoldPause = false;
            ResumePlay();
        }

        private bool WaitForChallengeTargetCleanup()
        {
            if (!fixtureCleanupStarted.HasValue)
            {
                fixtureCleanupStarted = elapsedSeconds;
                // Unwind command observers, fog and equipment while their actors still exist.
                var sequence = challengeRulesSequence as IDisposable;
                challengeRulesSequence = null;
                try { sequence?.Dispose(); }
                catch (Exception error) { coldFailures.Add("Challenge command cleanup: " + error); }
                try { if (strikeMode != null) ReturnWhenClear("Charge mode cleanup", ReleaseStrikeMode); }
                catch (Exception error) { coldFailures.Add("Charge mode cleanup: " + error); }
            }
            var returned = ReturnHeld();
            // Every hire and retraining, in a plan or not: nothing is settled while the native builder it left is open.
            if (!ReleaseBuilder()) returned = false;
            // As in normal fixture ticks, let the isolated world advance while a failed
            // turn-based case is still returning its actors. Never advance a dialog.
            if ((fixtureAdmission?.StrikeTurns == true || fixtureAdmission?.Plan == true) && !fixtureSettled) ResumePlay();
            if (overlapRetrain != null && !ReleaseOverlapRetrain(abort: true))
            {
                if (elapsedSeconds - fixtureCleanupStarted.Value < 8) return true;
                coldFailures.Add("The exact native respec selector or builder remained open at termination.");
            }
            if (fixtureTargets == null || fixtureSettled)
            {
                if (SettleMountedChallenge() && SettlePlan() && returned) return false;
                if (elapsedSeconds - fixtureCleanupStarted.Value < 8) return true;
                coldFailures.Add("The mounted fixture did not return its original relationship and selection.");
                return false;
            }
            if ((challengeBystander == null || challengeBystander.DestroyAndVerify()) && fixtureTargets.DestroyAndVerify() && SettleMountedChallenge() && SettlePlan() && returned) return false;
            if (elapsedSeconds - fixtureCleanupStarted.Value < 8) return true;
            coldFailures.Add("The disposable target did not settle within eight seconds of cleanup.");
            return false;
        }

        private void SettleChallengeFixture()
        {
            if (fixtureAdmission == null || fixtureSettled) return;
            var faults = new JArray();
            void Release(string name, Action release)
            {
                try { release(); }
                catch (Exception error) { faults.Add(name + ": " + error); }
            }
            Release("charge mode", ReleaseStrikeMode);
            Release("area item and original slots", ReleaseCavalierAreaItem);
            Release("active rule sequence", () => (challengeRulesSequence as IDisposable)?.Dispose());
            Release("bystander", () => challengeBystander?.Dispose());
            Release("act observer", () => fixtureAct?.Dispose());
            Release("debit observer", () => fixtureDebits?.Dispose());
            Release("unfinished builder record", () =>
            {
                if (fixtureBuilder?.InProgressLevel != null) fixtureEvidence["incompleteLevel"] = fixtureBuilder.InProgressLevel.DeepClone();
            });
            Release("target", () => fixtureTargets?.Dispose());
            Release("pair AI", () => fixturePairAi?.Restore(fixturePair));
            Release("pause", () => { if (fixtureOriginalPause) Game.Instance.IsPaused = true; else ResumePlay(); });
            fixtureEvidence["cleanup"] = new JObject { ["targetRemoved"] = fixtureTargets?.TargetEntityRemoved,
                ["groupRemoved"] = fixtureTargets?.RuntimeGroupRemoved, ["factionRemoved"] = fixtureTargets?.RuntimeFactionRemoved,
                ["peerMemoryRemoved"] = challengeBystander?.CombatMemoryRemoved,
                ["memoryRemoved"] = fixtureTargets?.CombatMemoryRemoved, ["brainReleased"] = fixtureTargets?.TargetBrainLeaseReleased,
                ["sleeplessReleased"] = fixtureTargets?.TargetSleeplessLeaseReleased, ["aiRestored"] = fixtureTargets?.NonPairPartyAiLeaseRestored,
                ["pairAiRestored"] = fixturePairAi?.LastRestoreVerified,
                ["pauseRestored"] = Game.Instance != null && Game.Instance.IsPaused == fixtureOriginalPause, ["errors"] = faults };
            fixtureSettled = true;
            if (faults.Count != 0) throw new InvalidOperationException("Challenge fixture cleanup failed: " + faults);
        }
    }
}
