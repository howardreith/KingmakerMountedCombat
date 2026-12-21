using System;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // A second, empty-root campaign. Reuse the two native Divine Mount
    // baselines and stop before either Paladin takes a Cavalier level.
    internal sealed partial class RuntimeAutomationHost
    {
        private bool MammothComparison => request?.Scenario == CavalierPublic.Comparison || request?.Scenario == CavalierPublic.CompareCold;
        private DiagnosticCombatTargetService comparisonTarget;
        private double? comparisonCleanupStart;

        internal bool BeginComparisonTarget(DiagnosticCombatTargetService target, DiagnosticCombatTargetLifecycle lifecycle,
            string run, UnitEntityData rider, UnitEntityData horse)
        {
            if (!ReferenceEquals(active, this) || request?.Scenario != CavalierPublic.Comparison ||
                !CavalierPublic.Declared(request.Scenario, run) || request.RunId != run || createStage != 28 ||
                publicOffer == null || !publicOffer.IsOpen || !PublicKept(CavalierClass) ||
                !partyPeaceHeld || !ReferenceEquals(comparisonTarget, target) || target.Target != null ||
                createIsolation?.Ready != true || !ReferenceEquals(PublicSaves, createIsolation.Authority) ||
                PublicSaves.BootstrapGameId != Game.Instance.Player.GameId || PublicSaves.AdmittedNativeWriteRequests != 1 ||
                PublicSaves.AdmittedNativeLoadRequests != 0 || SavesOutstanding(out _) != null ||
                !ReferenceEquals(paladinB?.Unit?.Unit, rider) || !ReferenceEquals(rider.Descriptor.Pet, horse) ||
                !ReferenceEquals(horse.Descriptor.Master.Value, rider) || horse.Blueprint != horseCompanion.HorseUnit ||
                rider.Descriptor.Progression.GetClassLevel(horseCompanion.PaladinClass) != PaladinBaseLevel ||
                !Game.Instance.Player.PartyCharacters.Any(u => ReferenceEquals(u.Value, rider)) ||
                Game.Instance.Player.IsInCombat || PartyUnits(Game.Instance, null).Any(u => u.Descriptor.Progression.GetClassLevel(CavalierClass.Graph.Class) != 0))
                return false;
            PublicMay("the kept Mammoth");
            return lifecycle.BeginAdmittedCreate("pending:" + run);
        }

        private void UpdateComparison(CavalierClassService service, Game game)
        {
            PublicMay("the isolated Paladin comparison");
            if (createStage == 40)
            {
                PublicParty();
                if (PublicOffered(service, createEvidence)) { PublicRoster(); PublicQuietLevels(); CreateStage(20); }
                else if (elapsedSeconds - createStageStarted > 20) throw new InvalidOperationException("Missing ordinary offer");
                return;
            }
            if (createStage >= 20 && createStage < 28) { UpdateCavalierPaladin(service, game); return; }
            if (createStage == 28)
            {
                var rider = paladinB.Unit.Unit;
                var pet = paladinB.Unit.Pet;
                if (comparisonTarget == null)
                {
                    if (SavesOutstanding(out _) != null || game.IsPaused || !PlanControlsSettled() ||
                        PartyUnits(game, null).Any(u => !u.Commands.Empty))
                    {
                        if (elapsedSeconds - createStageStarted > 30) throw new InvalidOperationException("No quiet Paladin party");
                        return;
                    }
                    var others = PartyUnits(game, null).Where(u => u != rider && u != pet).ToArray();
                    var point = TacticianBand(rider.Position, 7f, 10f, true, 0, others.Concat(new[] { pet }).Select(u => u.Position).ToList(),
                        default(UnityEngine.Vector3), 0f, null) ?? throw new InvalidOperationException("No free Mammoth site");
                    PartyPeace(true);
                    comparisonTarget = new DiagnosticCombatTargetService(logger);
                    var foe = comparisonTarget.SpawnComparison(this, rider, pet, point, request.RunId, others);
                    publicEvidence["hostile"] = foe.UniqueId;
                    publicEvidence["injected"] = new JObject { ["blueprint"] = foe.Blueprint.AssetGuid, ["group"] = comparisonTarget.CreatedRuntimeGroupId,
                        ["at"] = StrikeXYZ(foe.Position), ["noLoot"] = comparisonTarget.TargetHasNoLoot, ["noXp"] = comparisonTarget.NoExperienceReward,
                        ["hostile"] = comparisonTarget.BidirectionalHostilityVerified };
                }
                if (!comparisonTarget.PrepareForPlayerClick(comparisonTarget.Target) || game.IsPaused || !game.SaveManager.IsSaveAllowed())
                {
                    if (elapsedSeconds - createStageStarted > 60) throw new InvalidOperationException("Mammoth did not settle");
                    return;
                }
                PublicAssert(comparisonTarget.TargetHasNoLoot && comparisonTarget.NoExperienceReward &&
                    comparisonTarget.BidirectionalHostilityVerified && !game.Player.IsInCombat, "one peaceful kept hostile");
                CreateStage(7);
                return;
            }
            if (createStage != 60) throw new InvalidOperationException("Unknown comparison stage");
            if (SavesOutstanding(out _) != null) return;
            if (publicEvidence["committed"] == null) RecordComparison(game, "committed");
            if (!FinishComparison() || createFailures.Count != 0) return;
            PublicAssert((bool)publicEvidence["removed"], "the kept Mammoth and its leases were released");
            PublicClosed(service);
            FinishCavalierIsolatedCreate(service);
        }

        private void ReleaseComparisonOnDispose()
        {
            if (!MammothComparison || comparisonTarget == null && !partyPeaceHeld) return;
            if (SavesOutstanding(out _) != null || !FinishComparison())
                throw new InvalidOperationException("Comparison retains custody until save and target cleanup finish.");
            if (request.Scenario == CavalierPublic.CompareCold) Game.Instance.IsPaused = true;
        }

        private bool FinishComparison()
        {
            if (comparisonTarget != null)
            {
                if (!comparisonCleanupStart.HasValue) comparisonCleanupStart = elapsedSeconds;
                var t = comparisonTarget;
                bool clean = false;
                try
                {
                    clean = t.DestroyAndVerify();
                    if (!clean)
                    {
                        if (elapsedSeconds - comparisonCleanupStart.Value < 30) return false;
                        throw new InvalidOperationException("Mammoth cleanup did not finish");
                    }
                }
                catch (Exception e)
                {
                    createFailures.Add("Mammoth removal: " + e.Message);
                }
                comparisonTarget = null;
                // Only a pending retry retains the service. Dispose also
                // unwinds its subscription and AI lease on a failed destroy.
                try { t.Dispose(); }
                catch (Exception e) { clean = false; createFailures.Add("Mammoth disposal: " + e.Message); }
                publicEvidence["removed"] = clean && t.TargetEntityRemoved && t.RuntimeGroupRemoved && t.RuntimeFactionRemoved &&
                    t.CombatMemoryRemoved && t.TargetBrainLeaseReleased && t.TargetSleeplessLeaseReleased &&
                    t.TargetDurabilityLeaseReleased && t.NonPairPartyAiLeaseRestored;
                if (!(bool)publicEvidence["removed"])
                {
                    createFailures.Add("Mammoth residue or cleanup failure");
                    Game.Instance.IsPaused = true;
                }
            }
            PartyPeace(false);
            return true;
        }

        private void RecordComparison(Game game, string name)
        {
            PublicMay("the " + name + " comparison");
            var writer = request.Scenario == CavalierPublic.Comparison;
            var id = writer ? comparisonTarget.Target.UniqueId : request.CavalierCold.ChargeTargetId;
            var all = PartyUnits(game, id);
            var graph = CavalierClass.Graph;
            var foe = all.Single(u => u.UniqueId == id);
            if (!partyPeaceHeld || game.Player.IsInCombat || !PlanControlsSettled() ||
                foe.Blueprint.AssetGuid != KingmakerMountedPairRuntime.MammothBlueprintGuid ||
                all.Length != 6 || all.Any(u => u.Descriptor.Progression.GetClassLevel(graph.Class) != 0) ||
                relationship.World.Registry.Owners.Any()) throw new InvalidOperationException("Wrong non-Cavalier comparison party");
            publicEvidence["hostile"] = id;
            if (!writer) publicEvidence["savedGameSeconds"] = coldIsolation.Source.GameSaveTime.TotalSeconds;
            var state = OwnState(game, all, true);
            state["classes"] = new JArray(all.Select(u => new JObject {
                ["id"] = u.UniqueId, ["cavalier"] = u.Descriptor.Progression.GetClassLevel(graph.Class),
                ["paladin"] = u.Descriptor.Progression.GetClassLevel(horseCompanion.PaladinClass) }).ToArray());
            publicEvidence[name] = state;
            if (writer && name == "atSave")
            {
                publicEvidence["horseRider"] = paladinB.Unit.Unit.UniqueId;
                publicEvidence["horse"] = paladinB.Unit.Pet.UniqueId;
                publicEvidence["dogRider"] = paladinA.Unit.Unit.UniqueId;
                publicEvidence["dog"] = paladinA.Unit.Pet.UniqueId;
            }
        }
    }
}
