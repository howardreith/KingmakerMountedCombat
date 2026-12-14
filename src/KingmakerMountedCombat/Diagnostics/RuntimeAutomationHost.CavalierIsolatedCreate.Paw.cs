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
    // Cavalier native milestone, second hire of the isolated create run (after the human pair is verified, before the Manual save):
    // a native halfling hired through the native builder takes Cavalier 1 with the Order of the Paw and the KMC Riding Dog bond chosen
    // explicitly, then advances to Cavalier 4 through native level-ups after a disclosed experience grant to the level-4 threshold.
    // The same private publication window covers the hire and the level-ups and is withdrawn after the last one (and on any failure,
    // by the run's finish). It verifies the Riding Dog at rank 1 and 2 HD, the same dog at rank 4 and 4 HD, and that a second
    // settlement pass adds nothing. Every stage stops on an earlier failure.
    internal sealed partial class RuntimeAutomationHost
    {
        private const int PawTargetLevel = 4;
        private readonly JObject pawEvidence = new JObject();
        private readonly JArray pawPetCommits = new JArray();
        private readonly JArray pawOwnLevels = new JArray();
        private Sprint8Build pawBuild;
        private UnitDescriptor pawHired;
        private string pawDogId;
        private int pawSteps;
        private JObject pawSettledSnapshot;

        // Stages 10 to 16, only in the Paw case (cavalier-isolated-paw), after the world capture (stage 3) and before the save (7 and 8).
        private void UpdateCavalierPaw(CavalierClassService service, Game game)
        {
            var graph = service.Graph;
            switch (createStage)
            {
                case 10:
                    BeginPawBuilder(service);
                    if (createFailures.Count == 0) CreateStage(11);
                    return;
                case 11:
                    if (++pawSteps > 6) { createFailures.Add("The native Paw builder chain did not end."); return; }
                    if (pawBuild.CommitBuilderLevel()) return;
                    // A copy: the builder's own list keeps growing with the level-ups below (their records are kept in ownLevels).
                    pawEvidence["builderLevels"] = pawBuild.Levels.DeepClone();
                    pawHired = pawBuild.Hired;
                    if (pawHired == null) { createFailures.Add("The native Paw builder produced no hired character."); return; }
                    Sprint8Build.BringToField(pawHired.Unit, game.Player.MainCharacter.Value.Position);
                    CreateStage(12);
                    return;
                case 12:
                    if (!SettlePawPet()) return;
                    if (createFailures.Count != 0) return;
                    VerifyPawFirstLevel(graph);
                    if (createFailures.Count != 0) return;
                    // The disclosed experience setup: exactly the native threshold of the target level, nothing granted beyond it.
                    // The native grant is scaled by the experience rate, so it is made only at 100 percent and its result is checked.
                    var table = BlueprintRoot.Instance.Progression.XPTable;
                    var before = pawHired.Progression.Experience;
                    var target = table.GetBonus(PawTargetLevel);
                    var rate = game.Player.ExperienceRatePercent;
                    pawEvidence["experienceSetup"] = new JObject { ["before"] = before, ["targetThreshold"] = target, ["targetLevel"] = PawTargetLevel, ["experienceRatePercent"] = rate };
                    if (rate != 100) { createFailures.Add("The native experience rate is " + rate + " percent; the disclosed grant needs 100."); return; }
                    if (target > before) pawHired.Progression.GainExperience(target - before, false);
                    pawEvidence["experienceSetup"]["after"] = pawHired.Progression.Experience;
                    if (pawHired.Progression.Experience != target) { createFailures.Add("The disclosed experience grant did not reach exactly the level-" + PawTargetLevel + " threshold."); return; }
                    CreateStage(13);
                    return;
                case 13:
                    if (pawHired.Progression.CharacterLevel >= PawTargetLevel) { CreateStage(15); return; }
                    if (pawOwnLevels.Count >= PawTargetLevel - 1) { createFailures.Add("The Paw Cavalier's native levels did not reach " + PawTargetLevel + "."); return; }
                    pawOwnLevels.Add(pawBuild.CommitOwnLevel(pawHired));
                    pawEvidence["ownLevels"] = pawOwnLevels;
                    CreateStage(14);
                    return;
                case 14:
                    // The rank the level added reaches the dog through its native progression, settled before the next level.
                    if (!SettlePawPet()) return;
                    if (createFailures.Count == 0) CreateStage(13);
                    return;
                case 15:
                    EndPawBuilder(service);
                    if (createFailures.Count != 0) return;
                    VerifyPawAdvanced(game, graph);
                    if (createFailures.Count != 0) return;
                    pawSettledSnapshot = PawSnapshot();
                    CreateStage(16);
                    return;
                case 16:
                    // The second pass, a little later: the settlement runs again and must add nothing (no rank, level or pet).
                    if (elapsedSeconds - createStageStarted < 1.0) return;
                    var commitsBefore = pawPetCommits.Count;
                    if (!SettlePawPet()) return;
                    var again = PawSnapshot();
                    pawEvidence["secondPass"] = new JObject { ["before"] = pawSettledSnapshot, ["after"] = again, ["petCommits"] = pawPetCommits.Count - commitsBefore };
                    CreateAssert(createFailures.Count == 0 && pawPetCommits.Count == commitsBefore && JToken.DeepEquals(pawSettledSnapshot, again),
                        "a second settlement pass adds nothing to the Paw Cavalier or its Riding Dog");
                    if (createFailures.Count == 0) CreateStage(7);
                    return;
                default:
                    createFailures.Add("Unknown isolated create stage " + createStage + ".");
                    return;
            }
        }

        private void BeginPawBuilder(CavalierClassService service)
        {
            var graph = service.Graph;
            var halfling = graph.HalflingRace;
            if (halfling == null || halfling.RaceId != Race.Halfling || graph.BondPawSelection == null || graph.BondRidingDog == null || horseCompanion.RidingDogUnit == null)
            { createFailures.Add("The native halfling race, the Paw bond or the KMC Riding Dog is unavailable."); return; }
            var authorization = OpenGuardedAuthorization(request.EvidenceRoot, request.RunId, request.TransactionToken);
            if (authorization == null) { createFailures.Add("No live guarded runtime transaction; the class is not published for the Paw hire."); return; }
            createHeldAuthorization = authorization;
            var root = BlueprintRoot.Instance.Progression;
            createClassesBefore = root.CharacterClasses.ToArray();
            if (!LockStillHeld(request.EvidenceRoot)) { createFailures.Add("The launcher's lock was released before the Paw publication."); return; }
            var published = service.PublishPrivately(out var publishError, () => LockStillHeld(request.EvidenceRoot) && LaunchPhaseHeld(request.EvidenceRoot));
            CreateAssert(published && root.CharacterClasses.SequenceEqual(createClassesBefore.Concat(new[] { graph.Class })),
                "the private publication appends exactly the Cavalier again for the Paw hire and its level-ups: " + publishError);
            if (createFailures.Count != 0) return;
            createAutoLevelOriginal = SettingsRoot.Instance.AutoLevelup.CurrentValue;
            SettingsRoot.Instance.AutoLevelup.CurrentValue = AutolevelupState.Off;
            pawBuild = new Sprint8Build(logger) { Race = halfling, ClassFor = level => graph.Class, Name = "KMC Paw Cavalier", AvoidOption = CreateFaultingForeignOption };
            pawBuild.Choices[graph.OrderSelection.AssetGuid] = graph.Orders[CavalierOrder.Paw].AssetGuid;
            pawBuild.Choices[graph.BondPawSelection.AssetGuid] = graph.BondRidingDog.AssetGuid;
            pawBuild.StartHire();
        }

        private void EndPawBuilder(CavalierClassService service)
        {
            var withdrawn = WithdrawCreatePublication(service);
            RestoreCreateAutoLevel();
            if (withdrawn) { createHeldAuthorization?.Dispose(); createHeldAuthorization = null; }
            CreateAssert(withdrawn && BlueprintRoot.Instance.Progression.CharacterClasses.SequenceEqual(createClassesBefore),
                "the publication is withdrawn after the Paw level-ups and the class list is exactly restored");
        }

        // True once the dog exists and its native progression has settled (its native level commits made, one per frame).
        private bool SettlePawPet()
        {
            var pet = pawHired.Pet;
            var addPet = pawHired.Progression.Features.Enumerable.Select(fact => fact.Get<HorseCompanionAddPet>()).FirstOrDefault(value => value != null);
            if (pet == null || addPet == null || addPet.DeferredProgressionPending || !addPet.NativeProgressionReady)
            {
                if (elapsedSeconds - createStageStarted > 20.0) { createFailures.Add("The Riding Dog or its native progression did not settle."); return true; }
                return false;
            }
            if (LevelUpController.CanLevelUp(pet.Descriptor))
            {
                if (pawPetCommits.Count >= 12) { createFailures.Add("The Riding Dog's native levels did not settle."); return true; }
                var petClass = pet.Blueprint.GetComponent<AddClassLevels>().CharacterClass;
                var record = NativeHorseFixtureAcquisition.CommitPetLevel(pet, petClass, horseCompanion.RidingDogUpgrade, logger);
                pawPetCommits.Add(record);
                pawEvidence["petLevelCommits"] = pawPetCommits;
                if (record.Value<bool>("committed") != true) createFailures.Add("A native Riding Dog level did not commit: " + record);
                return createFailures.Count != 0;
            }
            return true;
        }

        private JObject PawSnapshot() => new JObject {
            ["owner"] = Sprint8Facts.Owner(horseCompanion, pawHired), ["pet"] = pawHired.Pet == null ? null : Sprint8Facts.Pet(horseCompanion, pawHired.Pet),
            ["features"] = pawHired.Progression.Features.Enumerable.Count(), ["petFeatures"] = pawHired.Pet?.Descriptor.Progression.Features.Enumerable.Count() ?? 0,
            ["benefits"] = CavalierBenefitObservation.Observe(pawHired) };

        private string[] PawOrders(CavalierClassGraph graph) =>
            graph.Orders.Where(pair => pawHired.Progression.Features.HasFact(pair.Value)).Select(pair => pair.Key.ToString()).ToArray();

        private void VerifyPawFirstLevel(CavalierClassGraph graph)
        {
            var owner = Sprint8Facts.Owner(horseCompanion, pawHired);
            var pet = pawHired.Pet;
            var orders = PawOrders(graph);
            pawDogId = pet?.UniqueId;
            pawEvidence["first"] = new JObject { ["owner"] = owner, ["pet"] = pet == null ? null : Sprint8Facts.Pet(horseCompanion, pet), ["orders"] = new JArray(orders),
                ["race"] = pawHired.Progression.Race?.RaceId.ToString(), ["benefits"] = CavalierBenefitObservation.Observe(pawHired) };
            CreateAssert(pawHired.Progression.Race?.RaceId == Race.Halfling && pawHired.Progression.CharacterLevel == 1 && pawHired.Progression.GetClassLevel(graph.Class) == 1 &&
                pawHired.Progression.Classes.Count == 1 && orders.Length == 1 && orders[0] == CavalierOrder.Paw.ToString(),
                "the second hire is a native halfling with exactly Cavalier 1 and the Order of the Paw");
            CreateAssert(pet != null && owner.Value<int>("ownedPets") == 1 && pet.Blueprint == horseCompanion.RidingDogUnit && pet.Descriptor.Master.Value == pawHired.Unit &&
                pawHired.Progression.Features.HasFact(graph.BondRidingDog) && owner.Value<int>("rank") == 1 && pet.Descriptor.Progression.CharacterLevel == 2,
                "exactly one new KMC Riding Dog from the Paw bond, its master the halfling, at companion rank 1 and 2 HD");
        }

        private void VerifyPawAdvanced(Game game, CavalierClassGraph graph)
        {
            // The control again, after the Paw hire, its publication and its level-ups.
            var control = CreateControlFacts(game.Player.MainCharacter.Value.Descriptor);
            pawEvidence["controlAfter"] = control;
            createEvidence["control"] = new JObject { ["before"] = createControlBefore, ["after"] = control };
            var owner = Sprint8Facts.Owner(horseCompanion, pawHired);
            var pet = pawHired.Pet;
            var orders = PawOrders(graph);
            pawEvidence["advanced"] = new JObject { ["owner"] = owner, ["pet"] = pet == null ? null : Sprint8Facts.Pet(horseCompanion, pet), ["orders"] = new JArray(orders),
                ["benefits"] = CavalierBenefitObservation.Observe(pawHired) };
            CreateAssert(pawHired.Progression.CharacterLevel == PawTargetLevel && pawHired.Progression.GetClassLevel(graph.Class) == PawTargetLevel && pawHired.Progression.Classes.Count == 1 &&
                orders.Length == 1 && orders[0] == CavalierOrder.Paw.ToString() && pet != null && pet.UniqueId == pawDogId && pet.Blueprint == horseCompanion.RidingDogUnit &&
                pet.Descriptor.Master.Value == pawHired.Unit && owner.Value<int>("ownedPets") == 1 && owner.Value<int>("rank") == PawTargetLevel && pet.Descriptor.Progression.CharacterLevel == 4 &&
                CreateControlUnchanged(createControlBefore, control),
                "native level-ups take the same Riding Dog, not replaced, from rank 1 and 2 HD to rank 4 and 4 HD with Cavalier 4 and the one Paw order, and the control stays unchanged");
        }
    }
}
