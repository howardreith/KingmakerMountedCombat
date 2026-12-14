using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // Issued only after the native cold-load assertions on the immutable producer. Recheck the
    // actual launcher, save authority, loaded campaign and reciprocal actors at every provisioning boundary.
    internal sealed class CavalierCombatFixtureAdmission
    {
        private readonly RuntimeRequest request;
        private readonly IsolatedCampaignColdIsolation isolation;
        private readonly RuntimeSaveAuthorization saves;
        private readonly CavalierClassGraph graph;
        internal readonly UnitEntityData Rider, Horse;
        internal string RunId => request.RunId;
        internal int LevelGoal => request.Scenario == RuntimeRequest.CavalierDemandingElevenScenario ? 11 :
            request.Scenario == RuntimeRequest.CavalierDemandingTwelveScenario ? 12 : 5;
        internal bool ThresholdSelection => LevelGoal >= 11;
        internal bool LifeSelection => request.Scenario == RuntimeRequest.CavalierChallengeLifeScenario;
        internal bool SpentSelection => request.Scenario == RuntimeRequest.CavalierChallengeSpentScenario;
        internal bool RulesSelection => request.Scenario == RuntimeRequest.CavalierChallengeRulesScenario;
        internal string TargetGroupKey(bool bystander)
        {
            if (!bystander) return RunId;
            if (!RulesSelection && !LifeSelection) throw new InvalidOperationException("This combat selection has no bystander.");
            return RunId + "-bystander";
        }

        internal CavalierCombatFixtureAdmission(RuntimeRequest request, IsolatedCampaignColdIsolation isolation,
            RuntimeSaveAuthorization saves, CavalierClassGraph graph, UnitEntityData rider, UnitEntityData horse)
        {
            this.request = request;
            this.isolation = isolation;
            this.saves = saves;
            this.graph = graph;
            Rider = rider;
            Horse = horse;
            AssertLive();
        }

        internal void AssertLive()
        {
            var source = request.CavalierCold;
            var game = Game.Instance;
            if (!RuntimeRequest.IsDeclaredCavalierCombat(request.Scenario, RunId) ||
                source?.ProducerRunId != "cav02-foundation-horse-01" ||
                source.Manual?.Sha256 != "eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba" ||
                !isolation.Ready || !isolation.RuntimeAuthorityHeld || !saves.IsExactPersistenceScope(isolation.Authority) ||
                !NativePersistenceIsolation.IsExactAuthority(isolation.Authority) || game.SaveManager.SavePath != isolation.Authority.Root ||
                !(SpentSelection ? isolation.Authority.MatchesCavalierSpentInput(source.Manual.FileName, source.Manual.Sha256, source.Manual.GameId, 1)
                    : isolation.Authority.MatchesLoadedIsolatedCampaignColdPlan(source.Manual.FileName, source.Manual.Sha256, source.Manual.GameId)) ||
                isolation.Authority.AdmittedNativeLoadRequests != 1 || isolation.Authority.AdmittedNativeWriteRequests != 0 ||
                game.Player.GameId != source.Manual.GameId || game.CurrentlyLoadedArea?.AssetGuidThreadSafe != source.Manual.Area ||
                game.Player.MainCharacter.Value?.UniqueId != source.MainId || Rider?.UniqueId != source.OwnerId || Horse?.UniqueId != source.PetId ||
                !Rider.IsInGame || !Horse.IsInGame || Rider.Destroyed || Horse.Destroyed || Rider.ShouldBeDestroyed || Horse.ShouldBeDestroyed ||
                !ReferenceEquals(Rider.Descriptor.Pet, Horse) || !ReferenceEquals(Horse.Descriptor.Master.Value, Rider) ||
                Horse.Blueprint.AssetGuid != HorseCompanionBlueprintService.UnitGuid || Rider.Descriptor.Progression.GetClassLevel(graph.Class) < 1 ||
                !Rider.Descriptor.Progression.Features.HasFact(graph.BondHorse) || !game.Player.PartyCharacters.Any(u => ReferenceEquals(u.Value, Rider)))
                throw new InvalidOperationException("The isolated Cavalier save, campaign, owner or Horse no longer matches the verified load.");

            var evidence = new DirectoryInfo(Path.GetFullPath(request.EvidenceRoot));
            if (evidence.Name != RunId || evidence.Parent?.Name != "runtime-evidence" || !RuntimeAutomationHost.LockStillHeld(evidence.FullName))
                throw new InvalidOperationException("The isolated Cavalier transaction lock is not held.");
            var statePath = Path.Combine(evidence.Parent.Parent.FullName, "runtime-state", "run-transactions", RunId + ".json");
            var state = JObject.Parse(File.ReadAllText(statePath));
            var launch = JObject.Parse(File.ReadAllText(Path.Combine(evidence.FullName, "orchestration.json")));
            var pinned = JObject.Parse(File.ReadAllText(Path.Combine(evidence.FullName, "runtime-request.json")));
            var owner = JObject.Parse(File.ReadAllText(Path.Combine(Directory.GetParent(isolation.Authority.Root).FullName, "owner.json")));
            var operations = owner["declaredOperations"] as JArray;
            int pid;
            using (var process = Process.GetCurrentProcess()) pid = process.Id;
            if ((string)owner["runId"] != RunId || (string)owner["transactionToken"] != request.TransactionToken ||
                (string)owner["scenario"] != request.Scenario || (string)owner["saveRoot"] != isolation.Authority.Root ||
                (string)owner["producerRunId"] != source.ProducerRunId || (string)owner["sourceSha256"] != source.Manual.Sha256 ||
                (string)owner["dllSha256"] != request.DllSha256 || operations?.Count != (SpentSelection ? 2 : 1) || (string)operations[0] != "native-menu-load" ||
                SpentSelection && (string)operations[1] != "spent-manual-save" ||
                (string)state["runId"] != RunId || (string)state["token"] != request.TransactionToken ||
                (string)state["phase"] != "prepared" || (string)state["mode"] != "no-save-v1" || (string)state["startupSmokeScenario"] != request.Scenario ||
                (string)launch["runId"] != RunId || (string)launch["scenario"] != request.Scenario || (string)launch["stage"] != "waiting-for-game-result" ||
                (int?)launch["kingmakerProcessId"] != pid ||
                (string)pinned["runId"] != RunId || (string)pinned["transactionToken"] != request.TransactionToken ||
                (string)pinned["commit"] != request.Commit || (string)pinned["dllSha256"] != request.DllSha256 ||
                (string)pinned["scenario"] != request.Scenario)
                throw new InvalidOperationException("The isolated Cavalier process, request, candidate or live transaction changed.");
        }

        internal bool BeginTarget(DiagnosticCombatTargetLifecycle lifecycle, string groupKey)
        {
            AssertLive();
            return (groupKey == RunId || (RulesSelection || LifeSelection) && groupKey == TargetGroupKey(true)) && lifecycle.BeginAdmittedCreate("pending:" + groupKey);
        }
    }
}
