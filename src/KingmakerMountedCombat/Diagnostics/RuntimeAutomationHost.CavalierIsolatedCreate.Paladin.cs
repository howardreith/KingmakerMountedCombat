using System;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // Cavalier native milestone, the Paladin case (cavalier-isolated-paladin, its own scenario name, request and reader): in the same
    // isolated campaign, two native halfling Paladins are hired through the builder and advanced by native level-ups (after the
    // disclosed experience to each exact threshold, at a 100 percent rate) to Paladin 5 with the Divine Mount: A with the KMC Riding
    // Dog, B with the KMC Horse. Each baseline (owner, source fact, pet, master, rank, HD, both bonds' pet benefits and claims) is
    // recorded before any Cavalier step. Inside one guarded publication window: A takes its first Cavalier level with the Order of
    // the Paw and the continuation of that same dog (committed); B fills a complete Sword preview with the continuation of its Horse,
    // with Paw offered and refused before commit, and cancels it through the native cancellation path. The window is withdrawn and
    // the campaign saved (stages 7 and 8). Nothing is injected: every class level, order, bond and pet comes from native choices.
    internal sealed partial class RuntimeAutomationHost
    {
        private sealed class PaladinHire
        {
            internal string Key;
            internal string MountChoiceGuid;
            internal Sprint8Build Build;
            internal UnitDescriptor Unit;
            internal int BuilderSteps;
            internal readonly JArray OwnLevels = new JArray();
            internal readonly JArray PetCommits = new JArray();
            internal readonly JObject Evidence = new JObject();
        }

        private const int PaladinBaseLevel = 5;
        private readonly JObject paladinEvidence = new JObject();
        private PaladinHire paladinA, paladinB;
        private JObject paladinCaseASettled, paladinCaseBBefore;

        private bool CreatePaladinCase => RuntimeRequest.IsCavalierIsolatedPaladinScenario(request.Scenario);

        // Stages 20 to 34, only in the Paladin case, after the world capture (stage 3) and before the save (7 and 8).
        private void UpdateCavalierPaladin(CavalierClassService service, Game game)
        {
            var graph = service.Graph;
            switch (createStage)
            {
                case 20: paladinA = StartPaladinHire("caseA", HorseCompanionBlueprintService.DivineMountRidingDogGuid); if (createFailures.Count == 0) CreateStage(21); return;
                case 21: if (AdvancePaladinBuilder(paladinA, game)) CreateStage(22); return;
                case 22: if (AdvancePaladinLevels(paladinA, game)) CreateStage(23); return;
                case 23: if (SettleHirePet(paladinA)) { RecordPaladinBaseline(paladinA, horseCompanion.RidingDogUnit, "RidingDog"); if (createFailures.Count == 0) CreateStage(24); } return;
                case 24: paladinB = StartPaladinHire("caseB", HorseCompanionBlueprintService.DivineMountHorseGuid); if (createFailures.Count == 0) CreateStage(25); return;
                case 25: if (AdvancePaladinBuilder(paladinB, game)) CreateStage(26); return;
                case 26: if (AdvancePaladinLevels(paladinB, game)) CreateStage(27); return;
                case 27: if (SettleHirePet(paladinB)) { RecordPaladinBaseline(paladinB, horseCompanion.HorseUnit, "Horse"); if (createFailures.Count == 0) CreateStage(28); } return;
                case 28:
                    BeginPaladinPublication(service);
                    if (createFailures.Count == 0) CreateStage(29);
                    return;
                case 29:
                    // Case A: the first Cavalier level, Paw with the continuation of the Paladin's own dog, committed natively.
                    if (!GrantExactExperience(paladinA, PaladinBaseLevel + 1, game)) return;
                    paladinA.Build.ClassFor = level => level > PaladinBaseLevel ? graph.Class : horseCompanion.PaladinClass;
                    paladinA.Build.Choices[graph.OrderSelection.AssetGuid] = graph.Orders[CavalierOrder.Paw].AssetGuid;
                    paladinA.Build.Choices[graph.BondPawSelection.AssetGuid] = graph.BondContinueDog.AssetGuid;
                    paladinA.Evidence["cavalierLevel"] = paladinA.Build.CommitOwnLevel(paladinA.Unit);
                    CreateStage(30);
                    return;
                case 30:
                    if (!SettleHirePet(paladinA) || createFailures.Count != 0) return;
                    VerifyPaladinContinuation(graph);
                    paladinCaseASettled = PaladinSnapshot(paladinA);
                    CreateStage(31);
                    return;
                case 31:
                    if (elapsedSeconds - createStageStarted < 1.0) return;
                    var commitsBefore = paladinA.PetCommits.Count;
                    if (!SettleHirePet(paladinA)) return;
                    var again = PaladinSnapshot(paladinA);
                    paladinA.Evidence["secondPass"] = new JObject { ["before"] = paladinCaseASettled, ["after"] = again, ["petCommits"] = paladinA.PetCommits.Count - commitsBefore };
                    CreateAssert(createFailures.Count == 0 && paladinA.PetCommits.Count == commitsBefore && JToken.DeepEquals(paladinCaseASettled, again),
                        "a second settlement pass adds nothing to the continued Paladin/Cavalier or its dog");
                    if (createFailures.Count == 0) CreateStage(32);
                    return;
                case 32:
                    // Case B: the Paw, open to a halfling with any companion that advances: a complete preview continuing the Horse, then cancelled.
                    if (!GrantExactExperience(paladinB, PaladinBaseLevel + 1, game)) return;
                    paladinCaseBBefore = PaladinSnapshot(paladinB);
                    paladinB.Evidence["beforePreview"] = paladinCaseBBefore;
                    paladinB.Build.ClassFor = level => level > PaladinBaseLevel ? graph.Class : horseCompanion.PaladinClass;
                    paladinB.Build.Choices[graph.OrderSelection.AssetGuid] = graph.Orders[CavalierOrder.Paw].AssetGuid;
                    paladinB.Build.Choices[graph.BondPawSelection.AssetGuid] = graph.BondContinue.AssetGuid;
                    var preview = paladinB.Build.CancelOwnLevel(paladinB.Unit);
                    paladinB.Evidence["preview"] = preview;
                    var choices = (preview["choices"] as JArray)?.Select(value => (string)value).ToArray() ?? new string[0];
                    string[] Refused(string list) => (preview[list + "IllegalAttempts"] as JArray)?.Where(item => item.Value<bool>("accepted") == false).Select(item => (string)item["name"]).ToArray() ?? new string[0];
                    var animals = graph.BondGrants().Select(grant => grant.name).ToArray();
                    CreateAssert(preview.Value<bool?>("complete") == true && (preview[graph.OrderSelection.name + "IllegalAttempts"] as JArray)?.Count == 0 &&
                        animals.All(Refused(graph.BondPawSelection.name).Contains) && Refused(graph.BondPawSelection.name).Contains(graph.BondContinueDog.name) &&
                        choices.Contains(graph.OrderSelection.name + "=" + graph.Orders[CavalierOrder.Paw].name) &&
                        choices.Contains(graph.BondPawSelection.name + "=" + graph.BondContinue.name),
                        "the Paw continues the halfling Paladin's Horse in a complete native preview and refuses every second animal");
                    CreateStage(33);
                    return;
                case 33:
                    if (elapsedSeconds - createStageStarted < 1.0) return;
                    var after = PaladinSnapshot(paladinB);
                    paladinB.Evidence["afterCancel"] = after;
                    CreateAssert(JToken.DeepEquals(paladinCaseBBefore, after) && paladinB.Unit.Progression.GetClassLevel(graph.Class) == 0 &&
                        !graph.Orders.Values.Any(order => paladinB.Unit.Progression.Features.HasFact(order)) &&
                        !paladinB.Unit.Progression.Features.HasFact(graph.BondContinue),
                        "the cancelled preview leaves the Paladin, its Horse, rank, source, benefits and claims exactly as before, with no Cavalier fact");
                    CreateStage(34);
                    return;
                case 34:
                    EndPaladinPublication(service, game);
                    if (createFailures.Count == 0) CreateStage(7);
                    return;
                default:
                    createFailures.Add("Unknown Paladin case stage " + createStage + ".");
                    return;
            }
        }

        private PaladinHire StartPaladinHire(string key, string mountChoiceGuid)
        {
            var hire = new PaladinHire { Key = key, MountChoiceGuid = mountChoiceGuid };
            var halfling = CavalierClass.Graph.HalflingRace;
            if (halfling == null || halfling.RaceId != Race.Halfling || horseCompanion.PaladinClass == null || horseCompanion.DivineMountRidingDog == null)
            { createFailures.Add("The native halfling, the Paladin or the Divine Mount Riding Dog is unavailable."); return hire; }
            if (!createAutoLevelOriginal.HasValue) createAutoLevelOriginal = SettingsRoot.Instance.AutoLevelup.CurrentValue;
            SettingsRoot.Instance.AutoLevelup.CurrentValue = AutolevelupState.Off;
            hire.Build = new Sprint8Build(logger) { Race = halfling, ClassFor = level => horseCompanion.PaladinClass, Name = "KMC Paladin " + key, AvoidOption = CreateFaultingForeignOption };
            hire.Build.Choices[HorseCompanionBlueprintService.DivineBondSelectionGuid] = HorseCompanionBlueprintService.DivineMountSelectionGuid;
            hire.Build.Choices[HorseCompanionBlueprintService.DivineMountSelectionGuid] = mountChoiceGuid;
            paladinEvidence[key] = hire.Evidence;
            hire.Build.StartHire();
            return hire;
        }

        private bool AdvancePaladinBuilder(PaladinHire hire, Game game)
        {
            if (++hire.BuilderSteps > 8) { createFailures.Add("The native Paladin builder chain did not end (" + hire.Key + ")."); return false; }
            if (hire.Build.CommitBuilderLevel()) return false;
            hire.Evidence["builderLevels"] = hire.Build.Levels.DeepClone();
            hire.Unit = hire.Build.Hired;
            if (hire.Unit == null) { createFailures.Add("The native Paladin builder produced no hired character (" + hire.Key + ")."); return false; }
            Sprint8Build.BringToField(hire.Unit.Unit, game.Player.MainCharacter.Value.Position);
            return true;
        }

        // One native level per frame up to Paladin 5, each after the disclosed experience to exactly its threshold.
        private bool AdvancePaladinLevels(PaladinHire hire, Game game)
        {
            if (hire.Unit.Progression.CharacterLevel >= PaladinBaseLevel) return true;
            if (hire.OwnLevels.Count >= PaladinBaseLevel) { createFailures.Add("The Paladin did not reach level " + PaladinBaseLevel + " (" + hire.Key + ")."); return false; }
            if (!GrantExactExperience(hire, hire.Unit.Progression.CharacterLevel + 1, game)) return false;
            hire.OwnLevels.Add(hire.Build.CommitOwnLevel(hire.Unit));
            hire.Evidence["ownLevels"] = hire.OwnLevels;
            return false;
        }

        // The native grant is scaled by the experience rate: made only at 100 percent, and its exact result checked.
        private bool GrantExactExperience(PaladinHire hire, int level, Game game)
        {
            var rate = game.Player.ExperienceRatePercent;
            var target = BlueprintRoot.Instance.Progression.XPTable.GetBonus(level);
            var before = hire.Unit.Progression.Experience;
            var grants = hire.Evidence["experience"] as JArray;
            // Attached once: assigning an attached array again would store a copy and drop later rows.
            if (grants == null) { grants = new JArray(); hire.Evidence["experience"] = grants; }
            if (rate != 100) { createFailures.Add("The native experience rate is " + rate + " percent; the disclosed grant needs 100."); return false; }
            if (target > before) hire.Unit.Progression.GainExperience(target - before, false);
            grants.Add(new JObject { ["level"] = level, ["before"] = before, ["target"] = target, ["after"] = hire.Unit.Progression.Experience, ["rate"] = rate });
            if (hire.Unit.Progression.Experience != target) { createFailures.Add("The disclosed experience grant did not reach exactly the level-" + level + " threshold (" + hire.Key + ")."); return false; }
            return true;
        }

        // True once the pet exists and its native progression has settled (one native pet level commit per frame).
        private bool SettleHirePet(PaladinHire hire)
        {
            var pet = hire.Unit.Pet;
            var addPet = hire.Unit.Progression.Features.Enumerable.Select(fact => fact.Get<HorseCompanionAddPet>()).FirstOrDefault(value => value != null);
            if (pet == null || addPet == null || addPet.DeferredProgressionPending || !addPet.NativeProgressionReady)
            {
                if (elapsedSeconds - createStageStarted > 20.0) { createFailures.Add("The Paladin's mount or its native progression did not settle (" + hire.Key + ")."); return true; }
                return false;
            }
            if (LevelUpController.CanLevelUp(pet.Descriptor))
            {
                if (hire.PetCommits.Count >= 16) { createFailures.Add("The Paladin's mount levels did not settle (" + hire.Key + ")."); return true; }
                var petClass = pet.Blueprint.GetComponent<AddClassLevels>().CharacterClass;
                var upgrade = pet.Blueprint == horseCompanion.RidingDogUnit ? horseCompanion.RidingDogUpgrade : horseCompanion.HorseUpgrade;
                var record = NativeHorseFixtureAcquisition.CommitPetLevel(pet, petClass, upgrade, logger);
                hire.PetCommits.Add(record);
                hire.Evidence["petLevelCommits"] = hire.PetCommits;
                if (record.Value<bool>("committed") != true) createFailures.Add("A native mount level did not commit (" + hire.Key + "): " + record);
                return createFailures.Count != 0;
            }
            return true;
        }

        private JObject PaladinSnapshot(PaladinHire hire) => new JObject {
            ["owner"] = Sprint8Facts.Owner(horseCompanion, hire.Unit), ["pet"] = hire.Unit.Pet == null ? null : Sprint8Facts.Pet(horseCompanion, hire.Unit.Pet),
            ["features"] = new JArray(hire.Unit.Progression.Features.Enumerable.Select(fact => fact.Blueprint?.name ?? "<null>").OrderBy(name => name, StringComparer.Ordinal)),
            ["petFeatures"] = new JArray(hire.Unit.Pet?.Descriptor.Progression.Features.Enumerable.Select(fact => (fact.Blueprint?.name ?? "<null>") + ":" + fact.GetRank())
                .OrderBy(name => name, StringComparer.Ordinal) ?? Enumerable.Empty<string>()),
            ["cavalierBenefits"] = CavalierBenefitObservation.Observe(hire.Unit), ["divineBenefits"] = CavalierBenefitObservation.ObserveDivine(hire.Unit) };

        private void RecordPaladinBaseline(PaladinHire hire, Kingmaker.Blueprints.BlueprintUnit expectedPet, string mountChoice)
        {
            var snapshot = PaladinSnapshot(hire);
            hire.Evidence["baseline"] = snapshot;
            hire.Evidence["race"] = hire.Unit.Progression.Race?.RaceId.ToString();
            var owner = snapshot["owner"] as JObject;
            var pet = hire.Unit.Pet;
            CreateAssert(hire.Unit.Progression.Race?.RaceId == Race.Halfling && hire.Unit.Progression.CharacterLevel == PaladinBaseLevel &&
                hire.Unit.Progression.GetClassLevel(horseCompanion.PaladinClass) == PaladinBaseLevel && hire.Unit.Progression.Classes.Count == 1 &&
                owner.Value<string>("mountChoice") == mountChoice && owner.Value<int>("ownedPets") == 1 && owner.Value<int>("rank") == PaladinBaseLevel &&
                pet != null && pet.Blueprint == expectedPet && pet.Descriptor.Master.Value == hire.Unit.Unit && pet.Descriptor.Progression.CharacterLevel == PaladinBaseLevel &&
                hire.Unit.Progression.GetClassLevel(CavalierClass.Graph.Class) == 0,
                "a native halfling Paladin 5 with its Divine Mount " + mountChoice + " (rank 5, 5 HD) is the " + hire.Key + " baseline, before any Cavalier step");
        }

        private void BeginPaladinPublication(CavalierClassService service)
        {
            var graph = service.Graph;
            var authorization = OpenGuardedAuthorization(request.EvidenceRoot, request.RunId, request.TransactionToken);
            if (authorization == null) { createFailures.Add("No live guarded runtime transaction; the class is not published for the Paladin cases."); return; }
            createHeldAuthorization = authorization;
            var root = BlueprintRoot.Instance.Progression;
            createClassesBefore = root.CharacterClasses.ToArray();
            if (!LockStillHeld(request.EvidenceRoot)) { createFailures.Add("The launcher's lock was released before the Paladin publication."); return; }
            var published = service.PublishPrivately(out var publishError, () => LockStillHeld(request.EvidenceRoot) && LaunchPhaseHeld(request.EvidenceRoot));
            CreateAssert(published && CavalierPublicSteps.InPlace(root.CharacterClasses, createClassesBefore, graph.Class),
                "the private publication adds exactly the Cavalier for the Paladin cases: " + publishError);
        }

        private void EndPaladinPublication(CavalierClassService service, Game game)
        {
            // Automatic level-up stays off until the run's finish: B holds an unspent level after its cancelled preview.
            var withdrawn = WithdrawCreatePublication(service);
            if (withdrawn) { createHeldAuthorization?.Dispose(); createHeldAuthorization = null; }
            var control = CreateControlFacts(game.Player.MainCharacter.Value.Descriptor);
            createEvidence["control"] = new JObject { ["before"] = createControlBefore, ["after"] = control };
            paladinEvidence["owners"] = new JArray(paladinA?.Unit?.Unit?.UniqueId, paladinB?.Unit?.Unit?.UniqueId);
            CreateAssert(withdrawn && BlueprintRoot.Instance.Progression.CharacterClasses.SequenceEqual(createClassesBefore) && CreateControlUnchanged(createControlBefore, control),
                "the publication is withdrawn after the Paladin cases, the class list is exactly restored and the control is unchanged");
        }

        private void VerifyPaladinContinuation(CavalierClassGraph graph)
        {
            var baseline = paladinA.Evidence["baseline"] as JObject;
            var after = PaladinSnapshot(paladinA);
            paladinA.Evidence["afterContinuation"] = after;
            var unit = paladinA.Unit;
            var pet = unit.Pet;
            var owner = after["owner"] as JObject;
            var basePet = baseline?["pet"] as JObject;
            var orders = graph.Orders.Where(pair => unit.Progression.Features.HasFact(pair.Value)).Select(pair => pair.Key.ToString()).ToArray();
            paladinA.Evidence["orders"] = new JArray(orders);
            // The shared benefit: every untiered Divine Mount benefit claimed for this dog at the baseline whose feature the Cavalier
            // bond also carries (its copied stock benefits) must now be claimed by the Cavalier bond too (a join) and still by the
            // Divine Mount, held once at rank 1. A Divine-only benefit (no Cavalier counterpart, such as the Intelligence link) must
            // stay claimed by the Divine Mount. Without a qualifying baseline the join is unobserved (recorded, not counted).
            var baseDivine = (baseline?["divineBenefits"] as JArray ?? new JArray()).OfType<JObject>().Where(row => row.Value<bool>("untiered") && row.Value<bool>("claimsPet")).ToArray();
            var nowCavalier = (after["cavalierBenefits"] as JArray ?? new JArray()).OfType<JObject>().ToArray();
            var nowDivine = (after["divineBenefits"] as JArray ?? new JArray()).OfType<JObject>().ToArray();
            var cavalierFeatures = new System.Collections.Generic.HashSet<string>(nowCavalier.Select(c => (string)c["featureGuid"]), StringComparer.Ordinal);
            Func<JObject, bool> divineHolds = row => nowDivine.Any(d => (string)d["featureGuid"] == (string)row["featureGuid"] && d.Value<bool>("claimsPet") && d.Value<bool>("petHolds") && d.Value<int>("petRank") == 1);
            var joins = baseDivine.Where(row => cavalierFeatures.Contains((string)row["featureGuid"])).Select(row => new JObject { ["featureGuid"] = row["featureGuid"], ["feature"] = row["feature"],
                ["cavalierClaims"] = nowCavalier.Any(c => (string)c["featureGuid"] == (string)row["featureGuid"] && c.Value<bool>("claimsPet") && c.Value<bool>("petHolds") && c.Value<int>("petRank") == 1),
                ["divineStillClaims"] = divineHolds(row) }).ToArray();
            var divineOnly = baseDivine.Where(row => !cavalierFeatures.Contains((string)row["featureGuid"])).Select(row => new JObject { ["featureGuid"] = row["featureGuid"], ["feature"] = row["feature"],
                ["divineStillClaims"] = divineHolds(row) }).ToArray();
            paladinA.Evidence["sharedClaims"] = new JObject { ["observed"] = joins.Length != 0, ["joins"] = new JArray(joins), ["divineOnly"] = new JArray(divineOnly) };
            CreateAssert(pet != null && basePet != null && pet.UniqueId == (string)basePet["id"] && pet.Blueprint == horseCompanion.RidingDogUnit && pet.Descriptor.Master.Value == unit.Unit &&
                owner.Value<int>("ownedPets") == 1 && owner.Value<string>("mountChoice") == "RidingDog" && unit.Progression.Features.HasFact(horseCompanion.DivineMountRidingDog) &&
                unit.Progression.GetClassLevel(horseCompanion.PaladinClass) == PaladinBaseLevel && unit.Progression.GetClassLevel(graph.Class) == 1 && unit.Progression.Classes.Count == 2 &&
                orders.Length == 1 && orders[0] == CavalierOrder.Paw.ToString() && unit.Progression.Features.HasFact(graph.BondContinueDog) &&
                owner.Value<int>("rank") == PaladinBaseLevel + 1 && pet.Descriptor.Progression.CharacterLevel == PaladinBaseLevel + 1 &&
                joins.All(join => join.Value<bool>("cavalierClaims") && join.Value<bool>("divineStillClaims")) && divineOnly.All(row => row.Value<bool>("divineStillClaims")),
                "the first Cavalier level takes Paw and continues the Paladin's own Riding Dog: the same dog, master and Divine Mount source, one companion, Paladin 5 + Cavalier 1, rank 6 and 6 HD, shared claims joined");
        }
    }
}
