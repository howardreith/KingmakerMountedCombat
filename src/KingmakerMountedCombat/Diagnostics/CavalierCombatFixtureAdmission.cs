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
        internal UnitEntityData SecondRider { get; private set; }
        internal UnitEntityData SecondHorse { get; private set; }
        internal bool OverlapSelection => request.Scenario == RuntimeRequest.CavalierDemandingOverlapScenario;
        internal bool Dual => request.Scenario == "cavalier-strike-dual";
        internal bool Company => request.Scenario == "cavalier-strike-company";
        internal bool CotwComparison => Plan && request.CavalierPlan?.Name == "cotw-charge" &&
            (RunId == "cav08-plan-cotw-charge-01" || RunId == "cav08-plan-cotw-charge-02" ||
             RunId == "cav08-plan-cotw-charge-03" || RunId == "cav08-plan-cotw-charge-04");
        internal bool HasRanger => Ranger || Company || CotwComparison;
        internal bool SecondCavalier => OverlapSelection || Dual;
        internal bool OtherOwner => Dual || HasRanger;
        internal bool OnFoot => request.Scenario == "cavalier-strike-foot";
        internal bool Ranger => request.Scenario == "cavalier-strike-ranger";
        internal bool Miss => request.Scenario == "cavalier-strike-miss";
        internal bool BannerCharge => request.Scenario == RuntimeRequest.CavalierBannerChargeScenario;
        internal bool Multi => Miss || request.Scenario == "cavalier-strike-pounce" || BannerCharge;
        internal bool StrikeSelection => RuntimeRequest.IsCavalierStrike(request.Scenario);
        internal bool StrikeTurns => request.Scenario == "cavalier-strike-rider" || request.Scenario == "cavalier-strike-horse";
        internal bool TacticianSelection => RuntimeRequest.IsCavalierTactician(request.Scenario);
        internal bool BannerSelection => RuntimeRequest.IsCavalierBanner(request.Scenario);
        // The selections that hire fresh Cavaliers and leave the foundation owner at level 1.
        internal bool HireSelection => TacticianSelection || BannerSelection || PartySave || Plan;
        // Sprints 04 to 08: the reviewed native plan (RuntimeAutomationHost.CavalierPlan). Its hires are the pairs; its hostile blueprints are declared one by one.
        internal bool Plan => request.Scenario == RuntimeRequest.CavalierPlanScenario;
        private readonly string[] planTargets = new string[2];
        internal void DeclarePlanTarget(bool bystander, string blueprint)
        {
            AssertLive();
            if (!Plan || !RuntimeRequest.IsLowerHex(blueprint, 32)) throw new InvalidOperationException("Plan target admission");
            planTargets[bystander ? 1 : 0] = blueprint;
        }
        internal int LevelGoal => HireSelection ? 1 : StrikeSelection ? (Multi ? 6 : request.Scenario == "cavalier-strike-low" ? 2 :
            request.Scenario == "cavalier-strike-high" || Dual ? 12 : 3) : request.Scenario == RuntimeRequest.CavalierDemandingElevenScenario ? 11 :
            request.Scenario == RuntimeRequest.CavalierDemandingTwelveScenario || OverlapSelection ? 12 : 5;
        internal bool ThresholdSelection => LevelGoal >= 11;
        internal bool LifeSelection => request.Scenario == RuntimeRequest.CavalierChallengeLifeScenario;
        internal bool ChargeSave => request.Scenario == RuntimeRequest.StrikeSave;
        // Sprint 03: the party save run writes its one guarded Manual through the same checkpoint path.
        internal bool PartySave => request.Scenario == RuntimeRequest.PartySave;
        // Sprint 08: the one plan with a save step, the same way.
        internal bool OwnSave => request.OwnSave;
        // Bear and Boar: a plan that ends in save writes its one guarded Manual the same way.
        internal bool BearBoarSave => request.BearBoarSave;
        internal bool ClosingSave => BearBoarSave && RuntimeRequest.ClosingWriter(request.RunId);
        internal bool Checkpoint => ChargeSave || PartySave || OwnSave || BearBoarSave;
        private string committedCharge;
        internal void ConfirmChargeSave(string hash)
        {
            if (!Checkpoint || committedCharge != null || string.IsNullOrEmpty(hash)) throw new InvalidOperationException("Charge commit");
            committedCharge = hash;
            AssertLive();
        }
        internal bool SpentSelection => request.Scenario == RuntimeRequest.CavalierChallengeSpentScenario;
        internal bool TypedSelection => request.Scenario == RuntimeRequest.CavalierChallengeTypesScenario;
        internal const string SkeletonUnit = "63276a7a516ffbf4abc8b94d0874200a";
        internal const string ScarecrowUnit = "19a8d635157d1814fb55fe270e1b5ccc";
        // The stock unarmed skeleton has no dying interval. Keep the companion's native flag
        // on the separate secondary target for the unconsciousness and recovery control.
        internal string TargetBlueprint(bool bystander) => Plan ? planTargets[bystander ? 1 : 0] :
            TypedSelection ? (bystander ? ScarecrowUnit : SkeletonUnit) :
            LifeSelection && !bystander ? SkeletonUnit : KingmakerMountedPairRuntime.MammothBlueprintGuid;
        internal bool MountedSelection => StrikeSelection || request.Scenario == RuntimeRequest.CavalierChallengeMountedScenario;
        internal bool RulesSelection => request.Scenario == RuntimeRequest.CavalierChallengeRulesScenario;
        internal string TargetGroupKey(bool bystander)
        {
            if (!bystander) return RunId;
            if (!RulesSelection && !LifeSelection && !OverlapSelection && !MountedSelection && !TypedSelection && !Plan) throw new InvalidOperationException("This combat selection has no bystander.");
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
                !RuntimeRequest.Foundation(RunId, source) ||
                !isolation.Ready || !isolation.RuntimeAuthorityHeld || !saves.IsExactPersistenceScope(isolation.Authority) ||
                !NativePersistenceIsolation.IsExactAuthority(isolation.Authority) || game.SaveManager.SavePath != isolation.Authority.Root ||
                ChargeSave != isolation.Authority.ChargeCheckpoint || PartySave != isolation.Authority.PartyCheckpoint || OwnSave != isolation.Authority.OwnCheckpoint || BearBoarSave != isolation.Authority.BearBoarCheckpoint ||
                !(Checkpoint && committedCharge != null ? isolation.Authority.MatchesCompletedCharge(source.Manual.GameId, source.Manual.Sha256, committedCharge)
                    : SpentSelection || Checkpoint ? isolation.Authority.MatchesCavalierSpentInput(source.Manual.FileName, source.Manual.Sha256, source.Manual.GameId, 1)
                    : isolation.Authority.MatchesLoadedIsolatedCampaignColdPlan(source.Manual.FileName, source.Manual.Sha256, source.Manual.GameId)) ||
                isolation.Authority.AdmittedNativeLoadRequests != 1 || isolation.Authority.AdmittedNativeWriteRequests != (committedCharge != null ? 1 : 0) ||
                game.Player.GameId != source.Manual.GameId || game.CurrentlyLoadedArea?.AssetGuidThreadSafe != source.Manual.Area ||
                game.Player.MainCharacter.Value?.UniqueId != source.MainId || Rider?.UniqueId != source.OwnerId || Horse?.UniqueId != source.PetId ||
                !Rider.IsInGame || !Horse.IsInGame || Rider.Destroyed || Horse.Destroyed || Rider.ShouldBeDestroyed || Horse.ShouldBeDestroyed ||
                !ReferenceEquals(Rider.Descriptor.Pet, Horse) || !ReferenceEquals(Horse.Descriptor.Master.Value, Rider) ||
                Horse.Blueprint.AssetGuid != HorseCompanionBlueprintService.UnitGuid || Rider.Descriptor.Progression.GetClassLevel(graph.Class) < 1 ||
                !Rider.Descriptor.Progression.Features.HasFact(graph.BondHorse) || !game.Player.PartyCharacters.Any(u => ReferenceEquals(u.Value, Rider)))
                throw new InvalidOperationException("Load identity mismatch");

            var evidence = new DirectoryInfo(Path.GetFullPath(request.EvidenceRoot));
            if (evidence.Name != RunId || evidence.Parent?.Name != "runtime-evidence" || !RuntimeAutomationHost.LockStillHeld(evidence.FullName))
                throw new InvalidOperationException("Missing transaction lock");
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
                (string)owner["dllSha256"] != request.DllSha256 || operations?.Count != (SpentSelection || Checkpoint ? 2 : 1) || (string)operations[0] != "native-menu-load" ||
                SpentSelection && (string)operations[1] != "spent-manual-save" ||
                ChargeSave && (string)operations[1] != "charge-manual-save" || PartySave && (string)operations[1] != "party-manual-save" || OwnSave && (string)operations[1] != "own-manual-save" ||
                BearBoarSave && (string)operations[1] != "bearboar-manual-save" ||
                (string)state["runId"] != RunId || (string)state["token"] != request.TransactionToken ||
                (string)state["phase"] != "prepared" || (string)state["mode"] != "no-save-v1" || (string)state["startupSmokeScenario"] != request.Scenario ||
                (string)launch["runId"] != RunId || (string)launch["scenario"] != request.Scenario || (string)launch["stage"] != "waiting-for-game-result" ||
                (int?)launch["kingmakerProcessId"] != pid ||
                (string)pinned["runId"] != RunId || (string)pinned["transactionToken"] != request.TransactionToken ||
                (string)pinned["commit"] != request.Commit || (string)pinned["dllSha256"] != request.DllSha256 ||
                (string)pinned["scenario"] != request.Scenario)
                throw new InvalidOperationException("Process or transaction mismatch");
        }

        // Sprint 03A: at most two Cavaliers hired by the Tactician selections through the native one-level hire, each with its own
        // native Horse; each may be levelled only to its declared ceiling (life: the first hire 1, the second 9; combat: the first 9, the second 1; swift: one hire at 20; by hire order). Sprint 03B Banner: the same, one hire to 5 and one to 20.
        private readonly System.Collections.Generic.Dictionary<UnitEntityData, int> tacticianHires = new System.Collections.Generic.Dictionary<UnitEntityData, int>();
        internal int TacticianCeiling(UnitEntityData unit) => tacticianHires.TryGetValue(unit, out var ceiling) ? ceiling : 0;
        internal void AdmitTacticianHire(UnitEntityData unit, UnitEntityData[] priorParty, int ceiling)
        {
            AssertLive();
            var pet = unit?.Descriptor.Pet;
            if (!HireSelection || tacticianHires.Count >= 2 || unit == null || priorParty.Contains(unit) || ReferenceEquals(unit, Rider) ||
                !Game.Instance.Player.PartyCharacters.Any(u => ReferenceEquals(u.Value, unit)) || unit.Descriptor.Progression.GetClassLevel(graph.Class) != 1 ||
                unit.Descriptor.Progression.CharacterLevel != 1 || !unit.Descriptor.Progression.Features.HasFact(graph.BondHorse) || pet == null ||
                pet.Blueprint.AssetGuid != HorseCompanionBlueprintService.UnitGuid || !ReferenceEquals(pet.Descriptor.Master.Value, unit) ||
                ceiling < 1 || ceiling > 20 || (BannerSelection || PartySave ? (ceiling != 5 && ceiling != 20) || tacticianHires.ContainsValue(ceiling) :
                    request.Scenario == RuntimeRequest.CavalierTacticianShareScenario ? ceiling != 1 :
                    request.Scenario == RuntimeRequest.CavalierTacticianCombatScenario ? ceiling != (tacticianHires.Count == 0 ? 9 : 1) :
                    request.Scenario == RuntimeRequest.CavalierTacticianLifeScenario ? ceiling != (tacticianHires.Count == 0 ? 1 : 9) : ceiling != 20 || tacticianHires.Count != 0))
                throw new InvalidOperationException("Tactician hire admission");
            tacticianHires.Add(unit, ceiling);
        }
        // A plan's hire: one native Cavalier 1 with the one companion its declared bond grants, levelled only to its declared ceiling. A
        // retrained hire is admitted again with the companion its new bond grants.
        internal void AdmitPlanHire(UnitEntityData unit, UnitEntityData[] priorParty, int ceiling, string mount)
        {
            AssertLive();
            // The animal by its exact name: an unknown one is an error, never a Horse.
            var chosen = CavalierMounts.ByKey(mount) ?? throw new InvalidOperationException("Unknown plan mount " + mount);
            var grants = unit?.Descriptor.Progression.Features.Enumerable.Where(fact => fact.Get<Kingmaker.UnitLogic.FactLogic.AddPet>() != null).Select(fact => fact.Blueprint.AssetGuid).ToArray();
            var pet = unit?.Descriptor.Pet;
            var again = unit != null && tacticianHires.ContainsKey(unit);
            if (!Plan || unit == null || pet == null || ceiling < 1 || ceiling > 20 || !again && (tacticianHires.Count >= 2 || priorParty.Contains(unit)) ||
                ReferenceEquals(unit, Rider) || !Game.Instance.Player.PartyCharacters.Any(u => ReferenceEquals(u.Value, unit)) ||
                unit.Descriptor.Progression.GetClassLevel(graph.Class) != unit.Descriptor.Progression.CharacterLevel || !again && unit.Descriptor.Progression.CharacterLevel != 1 ||
                grants.Length != 1 || grants[0] != CavalierBlueprintIds.Guid(chosen.IdentityKey) || pet.Blueprint.AssetGuid != chosen.UnitGuid ||
                !ReferenceEquals(pet.Descriptor.Master.Value, unit))
                throw new InvalidOperationException("Plan hire admission");
            tacticianHires[unit] = ceiling;
        }
        // A plan's hire retrained natively into a class of the game that chose a stock companion (Druid, Ranger): the same unit, that class alone,
        // and the companion its own chosen feature made.
        internal void AdmitPlanOwner(UnitEntityData unit, Kingmaker.Blueprints.Classes.BlueprintCharacterClass own, int ceiling)
        {
            AssertLive();
            var pet = unit?.Descriptor.Pet;
            if (!Plan || own == null || pet == null || ceiling < 1 || ceiling > 20 || !tacticianHires.ContainsKey(unit) || ReferenceEquals(unit, Rider) ||
                !Game.Instance.Player.PartyCharacters.Any(u => ReferenceEquals(u.Value, unit)) || unit.Descriptor.Progression.GetClassLevel(own) != unit.Descriptor.Progression.CharacterLevel ||
                !ReferenceEquals(pet.Descriptor.Master.Value, unit) || unit.Descriptor.Progression.Features.Enumerable.Count(fact => fact.Get<Kingmaker.UnitLogic.FactLogic.AddPet>() != null) != 1)
                throw new InvalidOperationException("Plan owner admission");
            tacticianHires[unit] = ceiling;
        }
        // The plans named ally-*: the only ones that hire a Wizard, who has no companion until a declared level takes one by Call of the Wild's feat Animal Ally.
        internal bool AllyPlan => Plan && request.CavalierPlan?.Name != null && request.CavalierPlan.Name.StartsWith("ally-", StringComparison.Ordinal);
        internal void AdmitPlanWizard(UnitEntityData unit, UnitEntityData[] priorParty, Kingmaker.Blueprints.Classes.BlueprintCharacterClass own, int ceiling)
        {
            AssertLive();
            if (!AllyPlan || unit == null || own == null || ReferenceEquals(own, graph.Class) || ceiling < 1 || ceiling > 20 || tacticianHires.Count >= 2 || tacticianHires.ContainsKey(unit) || priorParty.Contains(unit) ||
                unit.Descriptor.Progression.CharacterLevel != 1 || unit.Descriptor.Progression.GetClassLevel(own) != 1)
                throw new InvalidOperationException("Plan Wizard admission");
            tacticianHires.Add(unit, ceiling);
            try { AssertPlanSingle(unit); }
            catch { tacticianHires.Remove(unit); throw; }
        }
        // The one companion each Wizard was admitted with: the animal itself, and the level and kind it was declared for.
        private sealed class PlanAlly { internal UnitEntityData Pet; internal Kingmaker.Blueprints.Classes.BlueprintCharacterClass Own; internal int Level; internal string Kind; }
        private readonly System.Collections.Generic.Dictionary<UnitEntityData, PlanAlly> planAllies = new System.Collections.Generic.Dictionary<UnitEntityData, PlanAlly>();
        // From no companion to one, at the declared level alone. The caller has just asserted the hire without one (AssertPlanAlly).
        internal void AdmitPlanAlly(UnitEntityData unit, Kingmaker.Blueprints.Classes.BlueprintCharacterClass own, int level, string kind)
        {
            AssertLive();
            if (!AllyPlan || own == null || unit?.Descriptor.Pet == null || !tacticianHires.ContainsKey(unit) || planAllies.ContainsKey(unit) || ReferenceEquals(unit, Rider) || !Game.Instance.Player.PartyCharacters.Any(u => ReferenceEquals(u.Value, unit)) ||
                unit.Descriptor.Progression.CharacterLevel != level)
                throw new InvalidOperationException("Plan Animal Ally admission");
            var ally = new PlanAlly { Pet = unit.Descriptor.Pet, Own = own, Level = level, Kind = kind };
            AssertAllyAcquired(unit, ally);
            planAllies.Add(unit, ally);
        }
        // A Wizard of an ally plan at any time: without a companion until one was admitted, and from then on with that very animal, by the same choice of the same level.
        internal void AssertPlanAlly(UnitEntityData unit)
        {
            PlanAlly ally;
            if (!AllyPlan || unit == null) throw new InvalidOperationException("Plan Animal Ally admission");
            if (!planAllies.TryGetValue(unit, out ally)) { AssertPlanSingle(unit); return; }
            AssertTacticianHire(unit, ally.Pet);
            AssertAllyAcquired(unit, ally);
        }
        // The plan itself lets the companion go, at its end. Nothing in the other plans, whose companions are admitted with their owners.
        internal void ReleasePlanAlly(UnitEntityData unit)
        {
            if (!AllyPlan) return;
            AssertPlanAlly(unit);
            if (!planAllies.Remove(unit)) throw new InvalidOperationException("Plan Animal Ally release");
        }
        private static void AssertAllyAcquired(UnitEntityData unit, PlanAlly ally)
        {
            var progression = unit.Descriptor.Progression;
            var sources = progression.Features.Enumerable.SelectMany(fact => fact.SelectComponents<Kingmaker.UnitLogic.FactLogic.AddPet>().Select(source => new { fact, source })).ToArray();
            Func<string, string[]> chosen = list =>
            {
                var selection = Kingmaker.Blueprints.ResourcesLibrary.TryGetBlueprint<Kingmaker.Blueprints.Classes.Selection.BlueprintFeatureSelection>(list);
                return selection == null ? null : progression.GetSelections(selection, ally.Level).Select(option => option.AssetGuid).ToArray();
            };
            var fault = AllyAcquisition.Fault(ally.Kind, progression.CharacterLevel, progression.GetClassLevel(ally.Own), sources.Select(row => row.fact.Blueprint.AssetGuid).ToArray(),
                chosen(AllyAcquisition.FeatSlotGuid), chosen(HorseCompanionBlueprintService.AnimalAllySelectionGuid), ally.Pet.Blueprint.AssetGuid, unit.UniqueId, ally.Pet.Descriptor.Master.Value?.UniqueId, unit.Descriptor.PetUniqueId,
                sources.Length == 1 ? CavalierExistingPetPrerequisite.SpawnedPetId(sources[0].source) : null,
                Game.Instance.State.Units.All.Where(other => other?.Descriptor != null && !other.Destroyed && !other.ShouldBeDestroyed && other.Descriptor.Master.UniqueId == unit.UniqueId).Select(other => other.UniqueId).ToArray());
            if (fault == null && unit.Descriptor.PetUniqueId != ally.Pet.UniqueId) fault = "the owner names another animal than the admitted one";
            if (fault != null) throw new InvalidOperationException("Plan Animal Ally admission: " + fault);
        }
        // The same hire retrained into a class without a companion: still the plan's own, in the party, and with no companion from anywhere.
        internal void AssertPlanSingle(UnitEntityData unit)
        {
            AssertLive();
            if (!Plan || unit == null || !tacticianHires.ContainsKey(unit) || ReferenceEquals(unit, Rider) || !unit.IsInGame || unit.Destroyed || unit.Descriptor.Pet != null || !string.IsNullOrEmpty(unit.Descriptor.PetUniqueId) || planAllies?.ContainsKey(unit) == true ||
                unit.Descriptor.Progression.Features.Enumerable.Any(fact => fact.Get<Kingmaker.UnitLogic.FactLogic.AddPet>() != null) ||
                !Game.Instance.Player.PartyCharacters.Any(u => ReferenceEquals(u.Value, unit)))
                throw new InvalidOperationException("Plan hire without a companion: identity changed");
        }
        internal void AssertTacticianHire(UnitEntityData unit, UnitEntityData pet)
        {
            AssertLive();
            PlanAlly ally;
            // In an ally plan a reciprocal tie is not enough: the animal must be the one that was admitted.
            if (AllyPlan && !(planAllies.TryGetValue(unit, out ally) && ReferenceEquals(ally.Pet, pet))) throw new InvalidOperationException("Plan companion was never admitted");
            if (!tacticianHires.ContainsKey(unit) || !unit.IsInGame || unit.Destroyed || !ReferenceEquals(unit.Descriptor.Pet, pet) ||
                !ReferenceEquals(pet?.Descriptor.Master.Value, unit) || !Game.Instance.Player.PartyCharacters.Any(u => ReferenceEquals(u.Value, unit)))
                throw new InvalidOperationException("Tactician hire identity changed");
        }

        internal void BindSecondPair(Sprint8Build builder, UnitEntityData[] priorParty)
        {
            AssertLive();
            var hired = builder?.Hired;
            if (!SecondCavalier || SecondRider != null || hired?.Pet == null || priorParty == null ||
                !priorParty.Contains(Rider) || priorParty.Contains(hired.Unit) || priorParty.Contains(hired.Pet) ||
                hired.Unit == Rider || hired.Pet == Horse || hired.Progression.CharacterLevel != 1 ||
                hired.Progression.GetClassLevel(graph.Class) != 1 || !hired.Progression.Features.HasFact(graph.BondHorse))
                throw new InvalidOperationException("Second pair not native-built");
            SecondRider = hired.Unit;
            SecondHorse = hired.Pet;
            AssertSecondPair();
        }

        internal void BindRanger(Sprint8Build builder, UnitEntityData[] roster)
        {
            AssertLive();
            var unit = builder?.Hired?.Unit;
            if (!HasRanger || SecondRider != null || roster == null || unit?.Descriptor.Pet == null ||
                !roster.Contains(Rider) || roster.Contains(unit) || roster.Contains(unit.Descriptor.Pet))
                throw new InvalidOperationException("Ranger hire custody");
            SecondRider = unit;
            SecondHorse = unit.Descriptor.Pet;
            AssertRanger();
        }

        internal void AssertRanger()
        {
            AssertLive();
            var r = SecondRider;
            var h = SecondHorse;
            if (!HasRanger || r == null || h == null || !r.IsInState || !h.IsInState || !r.IsInGame || !h.IsInGame ||
                r.Destroyed || h.Destroyed || r.ShouldBeDestroyed || h.ShouldBeDestroyed ||
                r.Descriptor.Progression.CharacterLevel != 4 ||
                !r.Descriptor.Progression.Classes.Any(c => c.CharacterClass.AssetGuid == Chunk7OrdinaryBuildDriver.RangerClassGuid && c.Level == 4) ||
                r.Descriptor.Progression.GetClassLevel(graph.Class) != 0 || r.Descriptor.Progression.Features.HasFact(graph.Charge) ||
                !ReferenceEquals(r.Descriptor.Pet,h) || !ReferenceEquals(h.Descriptor.Master.Value,r) ||
                h.Blueprint.AssetGuid != HorseCompanionBlueprintService.UnitGuid ||
                !Game.Instance.Player.PartyCharacters.Any(u => ReferenceEquals(u.Value,r)) ||
                new[] { Rider.UniqueId, Horse.UniqueId, r.UniqueId, h.UniqueId, request.CavalierCold.MainId }.Distinct().Count() != 5)
                throw new InvalidOperationException("Ranger pair mismatch");
        }

        internal void AssertSecondPair()
        {
            AssertLive();
            if (!SecondCavalier || SecondRider == null || SecondHorse == null ||
                !SecondRider.IsInState || !SecondHorse.IsInState || !SecondRider.IsInGame || !SecondHorse.IsInGame ||
                SecondRider.Destroyed || SecondHorse.Destroyed || SecondRider.ShouldBeDestroyed || SecondHorse.ShouldBeDestroyed ||
                !ReferenceEquals(SecondRider.Descriptor.Pet, SecondHorse) || !ReferenceEquals(SecondHorse.Descriptor.Master.Value, SecondRider) ||
                SecondHorse.Blueprint.AssetGuid != HorseCompanionBlueprintService.UnitGuid ||
                !SecondRider.Descriptor.Progression.Features.HasFact(graph.BondHorse) ||
                !Game.Instance.Player.PartyCharacters.Any(u => ReferenceEquals(u.Value, SecondRider)) ||
                new[] { Rider.UniqueId, Horse.UniqueId, SecondRider.UniqueId, SecondHorse.UniqueId, request.CavalierCold.MainId }.Distinct().Count() != 5)
                throw new InvalidOperationException("Second pair binding mismatch");
        }

        internal bool BeginTarget(DiagnosticCombatTargetLifecycle lifecycle, string groupKey)
        {
            AssertLive();
            return (groupKey == RunId || (RulesSelection || LifeSelection || OverlapSelection || MountedSelection || TypedSelection || Plan) && groupKey == TargetGroupKey(true)) && lifecycle.BeginAdmittedCreate("pending:" + groupKey);
        }
    }
}
