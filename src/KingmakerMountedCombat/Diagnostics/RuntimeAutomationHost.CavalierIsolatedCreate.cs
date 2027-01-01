using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.GameModes;
using Kingmaker.UI;
using Kingmaker.UI.LoadingScreen;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine.SceneManagement;

namespace KingmakerMountedCombat.Diagnostics
{
    // Cavalier native milestone (2026-12-13): the lab-only creation of one disposable native campaign with ZERO input saves, and the
    // first real pair in it. Reachable only through a guarded schema-v1 no-save request for its own scenario name while the
    // launcher's transaction and publication authorization are live. At the empty main menu the run isolates every save in its own
    // root (IsolatedCampaignIsolation) before any world exists, then starts the authored native new game with the preset's own player
    // (the unchanged control), waits for the world, the engine's first autosave and an ordinary Default state (no story input is ever
    // given), and only then, inside the launcher's held authorization, publishes the Cavalier privately for the one native builder
    // operation: a human hired through the native builder takes Cavalier 1 with the Order of the Sword and the KMC Horse bond chosen
    // explicitly, one builder step per frame, with automatic level-up off inside the window. The publication is withdrawn right after
    // the commit and on every failure. It verifies the owner, its one Horse (after its native progression settles) and the control,
    // makes one native Manual save, waits for it to complete and finishes; the launcher's settlement restores everything outside the
    // isolated root. Every stage stops on an earlier failure.
    internal sealed partial class RuntimeAutomationHost
    {
        internal static bool IsCavalierIsolatedCreateScenario(string scenario) => RuntimeRequest.IsCavalierIsolatedCreateScenario(scenario);
        private const string CreateHumanRaceGuid = "0a5d473ead98b0646b94495af250fdc4";
        private const double CreateStoryWaitSeconds = 180.0;
        // The human case (cavalier-isolated-create): the campaign, the human pair and the save, twelve assertions. The Paw case
        // (cavalier-isolated-paw, selected by its own scenario name): the campaign, the Paw hire and its advancement
        // (RuntimeAutomationHost.CavalierIsolatedCreate.Paw.cs) and the save, ten assertions. Neither runs the other's stages.
        private bool CreatePawCase => RuntimeRequest.IsCavalierIsolatedPawScenario(request.Scenario);
        private int CreateExpectedAssertions => CavalierPublic.IsCreate(request.Scenario) ? PublicCreateAssertions : CreatePawCase ? 10 : 12; // the human and the Paladin cases both carry twelve
        private int createStage;
        private IsolatedCampaignIsolation createIsolation;
        private NativeCampaignBootstrapPreset createPreset;
        private readonly JObject createEvidence = new JObject();
        private readonly List<string> createFailures = new List<string>();
        private readonly JArray createWorldObservations = new JArray();
        private readonly JArray createPetCommits = new JArray();
        private int createPasses, createSteps;
        private bool createCallbackReturned, createSaveCallback, createFinished;
        private double createStageStarted = -1.0;
        private FileStream createHeldAuthorization;
        private Sprint8Build createBuild;
        private CavalierCreationProbe createProbe;
        private BlueprintCharacterClass[] createClassesBefore;
        private AutolevelupState? createAutoLevelOriginal;
        private UnitDescriptor createHired;
        private JObject createControlBefore;

        private void CreateAssert(bool condition, string text)
        {
            if (condition) createPasses++; else createFailures.Add(text);
            logger.Info("Cavalier isolated create " + (condition ? "PASS " : "FAIL ") + text);
        }

        private void CreateStage(int stage) { createStage = stage; createStageStarted = elapsedSeconds; }

        private void UpdateCavalierIsolatedCreate()
        {
            if (createFinished) return;
            var service = CavalierClass;
            var game = Game.Instance;
            if (OnlyFinish) { FinishCavalierIsolatedCreate(service); return; }
            try
            {
                // An unexpected native message box stops the unattended run at once: nobody is there to answer it.
                if (CavalierDialogShown()) { createFailures.Add("An unexpected native dialog is shown at stage " + createStage + "."); FinishCavalierIsolatedCreate(service); return; }
                // Every stage stops on an earlier failure: nothing later (a world, a publication, a hire, a save) follows it.
                if (createFailures.Count != 0) { FinishCavalierIsolatedCreate(service); return; }
                if (!PublicStands(service, createFailures)) { FinishCavalierIsolatedCreate(service); return; }
                switch (createStage)
                {
                    case 0:
                        if (service == null) { createFailures.Add("No Cavalier class service is bound to the runtime host."); FinishCavalierIsolatedCreate(null); return; }
                        if (service.State == CavalierClassState.Pending || horseCompanion.State == HorseCompanionBlueprintState.Pending) return;
                        if (service.State != CavalierClassState.Registered || service.Graph?.BondHorse == null || horseCompanion.State != HorseCompanionBlueprintState.Registered)
                        { createFailures.Add("The Cavalier or Horse service is not registered: " + service.State + " " + service.Failure + " / " + horseCompanion.State); return; }
                        if (!PublicBegin(createFailures) || !CreateMenuIdle(game)) return;
                        PublicMay("the isolation");
                        createPreset = NativeCampaignBootstrap.Resolve();
                        createEvidence["preset"] = new JObject { ["source"] = createPreset.Source, ["guid"] = createPreset.Preset.AssetGuid, ["area"] = createPreset.Area,
                            ["makeAutosave"] = createPreset.MakeAutosave, ["charGen"] = createPreset.CharGen, ["presetPlayer"] = createPreset.HasPlayerCharacter,
                            ["companions"] = createPreset.CompanionCount };
                        CreateAssert(createPreset.MakeAutosave, "the authored preset makes its first autosave (declared as the isolated autosave leaf)");
                        createIsolation = new IsolatedCampaignIsolation(request, saveAuthorization, createPreset.Area);
                        CreateStage(1);
                        return;
                    case 1:
                        PublicMay("the isolation");
                        if (!createIsolation.TryPrepare()) return;
                        createEvidence["isolation"] = new JObject { ["root"] = createIsolation.Authority.Root, ["savePath"] = game.SaveManager.SavePath,
                            ["runtimeBound"] = saveAuthorization.IsExactPersistenceScope(createIsolation.Authority), ["nativeBound"] = NativePersistenceIsolation.IsExactAuthority(createIsolation.Authority) };
                        CreateAssert(game.SaveManager.SavePath == createIsolation.Authority.Root && saveAuthorization.IsExactPersistenceScope(createIsolation.Authority) &&
                            NativePersistenceIsolation.IsExactAuthority(createIsolation.Authority), "every save is redirected to the run's own empty root before any world exists");
                        CreateStage(2);
                        return;
                    case 2:
                        if (!createIsolation.Ready || !CreateMenuIdle(game)) { createFailures.Add("Isolation or the idle main menu was lost before the native new game."); return; }
                        PublicMay("the new game");
                        // One native autosave slot, autosave on (getter patches over the isolated authority, no settings write), so the
                        // engine's first autosave is exactly the declared Auto_1 leaf whatever the owner's own settings are.
                        NativePersistenceIsolation.EnableNativeSlotRotation();
                        createIsolation.Authority.OpenBootstrapWindow();
                        CreateStage(3);
                        game.UI.MainMenu.EnterGame(() =>
                        {
                            try
                            {
                                if (createFinished || CavalierDialogShown() || game.CurrentlyLoadedArea != null || Game.NewGameUnit != null ||
                                    !NativePersistenceIsolation.IsExactAuthority(createIsolation.Authority) || game.SaveManager.SavePath != createIsolation.Authority.Root)
                                    throw new InvalidOperationException("The native new game was cancelled or met an unexpected state before its owned callback.");
                                PublicMay("the new world");
                                game.LoadNewGame(createPreset.Preset, null);
                            }
                            catch (Exception error) { createFailures.Add("Native new game: " + error.GetType().Name + ": " + error.Message); }
                            finally { createCallbackReturned = true; }
                        });
                        return;
                    case 3:
                        if (!createCallbackReturned || LoadingProcess.Instance == null || LoadingProcess.Instance.IsLoadingInProcess)
                        {
                            // The story clock starts only once loading has ended.
                            createStageStarted = elapsedSeconds;
                            return;
                        }
                        var main = game.Player?.MainCharacter.Value;
                        ObserveCreateWorld(game);
                        if (game.CurrentlyLoadedArea == null || main == null || createIsolation.Authority.BootstrapGameId == null || NativePersistenceIsolation.HasPendingWrites)
                        {
                            if (elapsedSeconds - createStageStarted > CreateStoryWaitSeconds) createFailures.Add("The native world, its main actor or its first autosave did not settle.");
                            return;
                        }
                        // Only the first autosave was the declared reason for one forced slot; the owner's own settings apply again.
                        if (NativePersistenceIsolation.NativeSlotRotationEnabled) NativePersistenceIsolation.DisableNativeSlotRotation();
                        // A native dialogue already fails the run above (no story input); a cutscene or a scheduled dialogue is waited out.
                        if (game.CurrentMode != GameModeType.Default || game.CutsceneLock || game.Player.Dialog?.Scheduled != null || main.View?.AgentASP == null)
                        {
                            if (elapsedSeconds - createStageStarted > CreateStoryWaitSeconds) createFailures.Add("The authored start never reached an ordinary Default state without story input.");
                            return;
                        }
                        createEvidence["world"] = new JObject { ["area"] = game.CurrentlyLoadedArea.AssetGuidThreadSafe, ["gameId"] = game.Player.GameId,
                            ["frozenGameId"] = createIsolation.Authority.BootstrapGameId, ["autosaveWrites"] = createIsolation.Authority.AdmittedNativeWriteRequests,
                            ["mainActor"] = main.UniqueId, ["mainBlueprint"] = main.Blueprint.AssetGuid };
                        CreateAssert(game.CurrentlyLoadedArea.AssetGuidThreadSafe == createPreset.Area && game.Player.GameId == createIsolation.Authority.BootstrapGameId &&
                            createIsolation.Authority.AdmittedNativeWriteRequests == 1, "the native new game loads the preset area and its first autosave freezes the engine-minted campaign");
                        createControlBefore = CreateControlFacts(main.Descriptor);
                        ObserveCreateControl("worldCapture", game);
                        // The Paw case goes to its own stages (10 to 16, then the save); the human case to its builder.
                        CreateStage(CavalierPublic.IsCreate(request.Scenario) ? 40 : CreatePawCase ? 10 : CreatePaladinCase ? 20 : 4);
                        return;
                    case 4:
                        ObserveCreateControl("beforePublication", game);
                        BeginCavalierBuilder(service);
                        if (createFailures.Count == 0) CreateStage(5);
                        return;
                    case 5:
                        // One native builder step per frame, as the ordinary screens advance.
                        if (++createSteps > 6) { createFailures.Add("The native builder chain did not end."); return; }
                        if (createBuild.CommitBuilderLevel()) return;
                        EndCavalierBuilder(service);
                        ObserveCreateControl("afterBuilderCommit", game);
                        if (createFailures.Count == 0) CreateStage(6);
                        return;
                    case 6:
                        if (!SettleCavalierPet(game)) return;
                        if (createFailures.Count == 0) { ObserveCreateControl("afterPetSettlement", game); VerifyCavalierPair(game, service.Graph); }
                        // The human case saves next; no Paw stage runs in it.
                        if (createFailures.Count == 0) CreateStage(7);
                        return;
                    case 7:
                        if (!game.SaveManager.IsSaveAllowed() || game.CurrentMode != GameModeType.Default)
                        {
                            if (elapsedSeconds - createStageStarted > 60.0) createFailures.Add("A native Manual save was not allowed in the created campaign.");
                            return;
                        }
                        // The human's benefits and claims as they stand immediately before the save (the cold reload compares them).
                        if (MammothComparison) RecordComparison(game, "atSave");
                        else if (CavalierPublic.IsCreate(request.Scenario)) PublicBeforeSave(service.Graph);
                        else if (!CreatePawCase && !CreatePaladinCase) createEvidence["benefits"] = CavalierBenefitObservation.Observe(createHired);
                        createSaveCallback = false;
                        PublicMay("the save");
                        var descriptor = game.SaveManager.CreateNewSave(IsolatedCampaignIsolation.ManualName);
                        game.SaveGame(descriptor, () => createSaveCallback = true);
                        CreateStage(8);
                        return;
                    case 8:
                        if (!createSaveCallback || NativePersistenceIsolation.HasPendingWrites || LoadingProcess.Instance.IsLoadingInProcess)
                        {
                            if (elapsedSeconds - createStageStarted > 120.0) createFailures.Add("The native Manual save never completed.");
                            return;
                        }
                        var manual = game.SaveManager.Where(save => save.Name == IsolatedCampaignIsolation.ManualName && save.HasFileOnDisk).ToArray();
                        var path = manual.Length == 1 ? manual[0].FolderName : null;
                        createEvidence["manual"] = manual.Length != 1 ? null : new JObject { ["fileName"] = manual[0].FileName, ["path"] = path, ["gameId"] = manual[0].GameId,
                            ["gameName"] = manual[0].GameName, ["area"] = manual[0].Area?.AssetGuidThreadSafe, ["sha256"] = CreateHash(path), ["length"] = new FileInfo(path).Length };
                        CreateAssert(manual.Length == 1 && manual[0].FileName == IsolatedCampaignIsolation.ManualLeaf && manual[0].GameId == createIsolation.Authority.BootstrapGameId &&
                            Path.GetDirectoryName(path) == createIsolation.Authority.Root && manual[0].OperationState == SaveInfo.StateType.None &&
                            createIsolation.Authority.AdmittedNativeWriteRequests == 2,
                            "one native Manual save completes as the declared leaf of the created campaign in the isolated root (two writes in all)");
                        if (CavalierPublic.IsCreate(request.Scenario)) { CreateStage(60); return; }
                        FinishCavalierIsolatedCreate(service);
                        return;
                    case 40: case 41: case 60:
                        if (MammothComparison) UpdateComparison(service, game);
                        else UpdateCavalierPublicCreate(service, game);
                        return;
                    default:
                        if (MammothComparison && createStage >= 20 && createStage <= 28) { UpdateComparison(service, game); return; }
                        if (CreatePaladinCase && createStage >= 20) { UpdateCavalierPaladin(service, game); return; }
                        if (!CreatePawCase) { createFailures.Add("Unknown isolated create stage " + createStage + "."); return; }
                        UpdateCavalierPaw(service, game);
                        return;
                }
            }
            catch (Exception exception)
            {
                createFailures.Add("Cavalier isolated create fault at stage " + createStage + ": " + exception.GetType().Name + ": " + exception.Message);
                // The builder's partial record survives a fault: committed levels and the level being filled when it happened.
                try
                {
                    if (createBuild != null)
                    {
                        createEvidence["builderLevels"] = createBuild.Levels;
                        if (createBuild.InProgressLevel != null) createEvidence["builderInProgress"] = createBuild.InProgressLevel.DeepClone();
                    }
                    // Only while the Paw builder itself runs: afterwards its list also holds the level-ups (recorded in ownLevels).
                    foreach (var hire in new[] { paladinA, paladinB })
                        if (hire?.Build != null && hire.Build.InProgressLevel != null) hire.Evidence["builderInProgress"] = hire.Build.InProgressLevel.DeepClone();
                    if (pawBuild != null && pawHired == null)
                    {
                        pawEvidence["builderLevels"] = pawBuild.Levels.DeepClone();
                        if (pawBuild.InProgressLevel != null) pawEvidence["builderInProgress"] = pawBuild.InProgressLevel.DeepClone();
                    }
                }
                catch (Exception recordFault) { createFailures.Add("Cavalier isolated create builder record fault: " + recordFault.GetType().Name + ": " + recordFault.Message); }
                FinishCavalierIsolatedCreate(service);
            }
        }

        // The publication window is exactly the native builder operation, inside the launcher's held authorization.
        private void BeginCavalierBuilder(CavalierClassService service)
        {
            var graph = service.Graph;
            var human = ResourcesLibrary.TryGetBlueprint<BlueprintRace>(CreateHumanRaceGuid);
            if (human == null || human.RaceId != Race.Human) { createFailures.Add("The native human race is unavailable."); return; }
            var authorization = OpenGuardedAuthorization(request.EvidenceRoot, request.RunId, request.TransactionToken);
            if (authorization == null) { createFailures.Add("No live guarded runtime transaction; the class is not published."); return; }
            createHeldAuthorization = authorization;
            var root = BlueprintRoot.Instance.Progression;
            createClassesBefore = root.CharacterClasses.ToArray();
            if (!LockStillHeld(request.EvidenceRoot)) { createFailures.Add("The launcher's lock was released before publication."); return; }
            var published = service.PublishPrivately(out var publishError, () => LockStillHeld(request.EvidenceRoot) && LaunchPhaseHeld(request.EvidenceRoot));
            CreateAssert(published && CavalierPublicSteps.InPlace(root.CharacterClasses, createClassesBefore, graph.Class),
                "the private publication adds exactly the Cavalier for the builder operation: " + publishError);
            if (createFailures.Count != 0) return;
            createAutoLevelOriginal = SettingsRoot.Instance.AutoLevelup.CurrentValue;
            SettingsRoot.Instance.AutoLevelup.CurrentValue = AutolevelupState.Off;
            createBuild = new Sprint8Build(logger) { Race = human, ClassFor = level => graph.Class, Name = "KMC Cavalier", AvoidOption = CreateFaultingForeignOption };
            createBuild.Choices[graph.OrderSelection.AssetGuid] = graph.Orders[CavalierOrder.Sword].AssetGuid;
            createBuild.Choices[graph.BondSelection.AssetGuid] = graph.BondHorse.AssetGuid;
            createProbe = new CavalierCreationProbe(() => createBuild.Hired, graph);
            createProbe.Install();
            createBuild.StartHire();
        }

        // The 2026-12-13 native run: TweakOrTreat's human alternate racial traits that replace the bonus feat carry RemoveSelection,
        // which calls the native UpdatePreview inside ApplyLevelup and faults the builder; such options are not taken (any other
        // legal option is, so the native level is still complete). Identified by the component's own type and assembly name.
        private static bool CreateFaultingForeignOption(BlueprintFeature feature) =>
            (feature.ComponentsArray ?? new BlueprintComponent[0]).Any(component => !ReferenceEquals(component, null) &&
                component.GetType().FullName == "TweakOrTreat.RemoveSelection" && component.GetType().Assembly.GetName().Name == "TweakOrTreat");

        private void EndCavalierBuilder(CavalierClassService service)
        {
            createEvidence["builderLevels"] = createBuild.Levels;
            var withdrawn = WithdrawCreatePublication(service);
            RestoreCreateAutoLevel();
            // Released as soon as nothing is published, as the publication scenario does.
            if (withdrawn) { createHeldAuthorization?.Dispose(); createHeldAuthorization = null; }
            CreateAssert(withdrawn && BlueprintRoot.Instance.Progression.CharacterClasses.SequenceEqual(createClassesBefore),
                "the publication is withdrawn after the builder commit and the class list is exactly restored");
            createHired = createBuild.Hired;
            if (createHired == null) { createFailures.Add("The native builder produced no hired character."); return; }
            // As a player would: the hired companion joins the party in the field, and its pet with it.
            Sprint8Build.BringToField(createHired.Unit, Game.Instance.Player.MainCharacter.Value.Position);
            createEvidence["hiredInGame"] = createHired.Unit.IsInGame;
        }

        // True once the Horse exists and its native progression has settled (its own native level commits made, one per frame).
        private bool SettleCavalierPet(Game game)
        {
            var pet = createHired.Pet;
            var addPet = createHired.Progression.Features.Enumerable.Select(fact => fact.Get<HorseCompanionAddPet>()).FirstOrDefault(value => value != null);
            if (pet == null || addPet == null || addPet.DeferredProgressionPending || !addPet.NativeProgressionReady)
            {
                if (elapsedSeconds - createStageStarted > 20.0) { createFailures.Add("The Horse or its native progression did not settle."); return true; }
                return false;
            }
            if (LevelUpController.CanLevelUp(pet.Descriptor))
            {
                if (createPetCommits.Count >= 4) { createFailures.Add("The Horse's native levels did not settle."); return true; }
                var petClass = pet.Blueprint.GetComponent<AddClassLevels>().CharacterClass;
                var record = NativeHorseFixtureAcquisition.CommitPetLevel(pet, petClass, horseCompanion.HorseUpgrade, logger);
                createPetCommits.Add(record);
                createEvidence["petLevelCommits"] = createPetCommits;
                if (record.Value<bool>("committed") != true) createFailures.Add("A native Horse level did not commit: " + record);
                return createFailures.Count != 0;
            }
            createEvidence["petProgression"] = new JObject { ["deferredFailed"] = addPet.DeferredProgressionFailed, ["ready"] = addPet.NativeProgressionReady };
            return true;
        }

        private static JObject ObserveChallenge(UnitDescriptor hired, CavalierClassGraph graph)
        {
            var resource = graph.ChallengeResource;
            return new JObject
            {
                ["feature"] = graph.Challenge != null && hired.Progression.Features.HasFact(graph.Challenge),
                ["featureCount"] = hired.Progression.Features.Enumerable.Count(fact => ReferenceEquals(fact.Blueprint, graph.Challenge)),
                ["abilities"] = hired.Abilities.Enumerable.Count(fact => ReferenceEquals(fact.Blueprint, graph.ChallengeAbility)),
                ["resourceMax"] = resource == null ? -1 : resource.GetMaxAmount(hired),
                ["resourceLeft"] = resource == null ? -1 : hired.Resources.GetResourceAmount(resource),
                ["marks"] = CavalierChallengeService.Current.Count,
            };
        }

        private void VerifyCavalierPair(Game game, CavalierClassGraph graph)
        {
            var hired = createHired;
            var owner = Sprint8Facts.Owner(horseCompanion, hired);
            createEvidence["owner"] = owner;
            var progression = hired.Progression;
            var orders = graph.Orders.Where(pair => progression.Features.HasFact(pair.Value)).Select(pair => pair.Key.ToString()).ToArray();
            var religion = hired.Stats.GetStat(StatType.SkillLoreReligion) as ModifiableValueSkill;
            createEvidence["orders"] = new JArray(orders);
            createEvidence["orderSkill"] = new JObject { ["skill"] = "SkillLoreReligion", ["classSkill"] = religion != null && (bool)religion.ClassSkill };
            CreateAssert(progression.Race?.RaceId == Race.Human, "the hired character is a native human");
            CreateAssert(progression.CharacterLevel == 1 && progression.GetClassLevel(graph.Class) == 1 && progression.Classes.Count == 1, "the character has exactly Cavalier 1");
            CreateAssert(orders.Length == 1 && orders[0] == CavalierOrder.Sword.ToString() && religion != null && (bool)religion.ClassSkill,
                "exactly one order, the Order of the Sword, with its class skill (Lore Religion)");
            var pet = hired.Pet;
            createEvidence["pet"] = pet == null ? null : Sprint8Facts.Pet(horseCompanion, pet);
            CreateAssert(pet != null && owner.Value<int>("ownedPets") == 1 && pet.Blueprint == horseCompanion.HorseUnit && pet.Descriptor.Master.Value == hired.Unit &&
                progression.Features.HasFact(graph.BondHorse), "exactly one KMC Horse whose master is the Cavalier and whose source is the Horse bond");
            CreateAssert(owner.Value<int>("rank") == 1 && pet != null && pet.Descriptor.Progression.CharacterLevel == 2, "companion rank 1 and a 2 HD Horse");
            // Observed only (compared with the cold reload by the final reader): the bond's copied pet benefits and its saved claims.
            createEvidence["benefits"] = CavalierBenefitObservation.Observe(hired);
            // Sprint 02A, observed only (the reader checks it; the twelve counted assertions are unchanged): the Challenge grant as the
            // native game reports it on the created Cavalier 1: the feature once, its ability once, and the resource's native maximum
            // and current amount (one use at level 1), with no mark open.
            createEvidence["challenge"] = ObserveChallenge(hired, graph);
            var mainAfter = CreateControlFacts(game.Player.MainCharacter.Value.Descriptor);
            createEvidence["control"] = new JObject { ["before"] = createControlBefore, ["after"] = mainAfter };
            CreateAssert(CreateControlUnchanged(createControlBefore, mainAfter) && mainAfter.Value<int>("cavalierLevel") == 0 && !mainAfter.Value<bool>("hasPet"),
                "the preset's main character (the control) is unchanged, with no Cavalier level and no pet");
        }

        // The control's features by identity at each bounded observation point (attempt 3 saw one feature added between the world
        // capture and the pair check): the full list at the world capture, then what was added or removed since the previous point.
        private JArray createControlFeaturesPrevious;
        private readonly JObject createControlStages = new JObject();

        private static JArray CreateFeatureRows(UnitDescriptor unit) => new JArray(unit.Progression.Features.Enumerable
            .Select(fact => new JObject { ["guid"] = fact.Blueprint?.AssetGuid, ["name"] = fact.Blueprint?.name, ["rank"] = fact.GetRank(),
                ["source"] = fact.Source?.AssetGuid, ["sourceName"] = fact.Source?.name })
            .OrderBy(row => (string)row["guid"] ?? "", StringComparer.Ordinal).ThenBy(row => (string)row["source"] ?? "", StringComparer.Ordinal));

        private void ObserveCreateControl(string point, Game game)
        {
            try
            {
                var main = game.Player?.MainCharacter.Value?.Descriptor;
                if (main == null) return;
                var rows = CreateFeatureRows(main);
                var record = new JObject { ["elapsed"] = Math.Round(elapsedSeconds, 1), ["count"] = rows.Count };
                if (createControlFeaturesPrevious == null) record["features"] = rows;
                else
                {
                    // A multiset difference: a second identical instance of a feature (same guid, rank and source) is reported too.
                    var before = createControlFeaturesPrevious.GroupBy(row => row.ToString(Newtonsoft.Json.Formatting.None), StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
                    var after = rows.GroupBy(row => row.ToString(Newtonsoft.Json.Formatting.None), StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
                    record["added"] = new JArray(after.Where(pair => pair.Value > (before.TryGetValue(pair.Key, out var was) ? was : 0))
                        .Select(pair => new JObject { ["row"] = JToken.Parse(pair.Key), ["before"] = before.TryGetValue(pair.Key, out var b) ? b : 0, ["after"] = pair.Value }));
                    record["removed"] = new JArray(before.Where(pair => pair.Value > (after.TryGetValue(pair.Key, out var now) ? now : 0))
                        .Select(pair => new JObject { ["row"] = JToken.Parse(pair.Key), ["before"] = pair.Value, ["after"] = after.TryGetValue(pair.Key, out var a) ? a : 0 }));
                }
                createControlFeaturesPrevious = rows;
                createControlStages[point] = record;
                createEvidence["controlStages"] = createControlStages;
            }
            catch (Exception exception)
            {
                createControlStages[point] = new JObject { ["fault"] = exception.GetType().Name + ": " + exception.Message };
                createEvidence["controlStages"] = createControlStages;
            }
        }

        // The one explained control transition, observed directly in cavalier-paladin-ac422b9b-live-1 (the feature appeared on the main
        // character between the world capture and the finish, before and without any Cavalier effect on it): a separately installed
        // mod (its blueprint registry: KMG.Summoning.AlignmentMode.Feature) adds this feature tens of seconds after load. Admitted only by
        // full identity (blueprint guid, rank, source, name), as exactly one added instance where none was present, with every other
        // feature identity (a multiset, so duplicates count) and every other control property identical. Missing identity data is
        // never treated as a match: only an exact comparison passes then.
        internal const string ExplainedControlFeature = CavalierControlContract.ExplainedFeatureName;
        internal const string ExplainedControlIdentity = CavalierControlContract.ExplainedIdentity;

        internal static string ControlFeatureIdentity(string guid, int rank, string source, string name) => CavalierControlContract.Identity(guid, rank, source, name);

        // The shared contract (CavalierControlContract) on the feature identities and names; every other control property must be equal.
        internal static bool ControlUnchangedOrExplained(JObject before, JObject after, out bool explained)
        {
            explained = false;
            if (before == null || after == null) return false;
            if (JToken.DeepEquals(before, after)) return true;
            var otherBefore = (JObject)before.DeepClone(); var otherAfter = (JObject)after.DeepClone();
            foreach (var name in new[] { "features", "featureIdentities", "featureCount" }) { otherBefore.Remove(name); otherAfter.Remove(name); }
            if (!JToken.DeepEquals(otherBefore, otherAfter)) return false;
            Func<JObject, string, List<string>> list = (o, key) => (o[key] as JArray)?.Select(value => (string)value).ToList();
            var verdict = CavalierControlContract.Compare(list(before, "featureIdentities"), list(after, "featureIdentities"), list(before, "features"), list(after, "features"),
                before.Value<int?>("featureCount") ?? -1, after.Value<int?>("featureCount") ?? -2);
            explained = verdict == CavalierControlContract.Verdict.Explained;
            return verdict != CavalierControlContract.Verdict.Refused;
        }

        private bool CreateControlUnchanged(JObject before, JObject after)
        {
            bool explained;
            var unchanged = ControlUnchangedOrExplained(before, after, out explained);
            if (unchanged && explained) createEvidence["controlExplainedTransition"] = ExplainedControlIdentity;
            return unchanged;
        }

        private JObject CreateControlFacts(UnitDescriptor unit) => new JObject {
            ["id"] = unit.Unit.UniqueId, ["blueprint"] = unit.Blueprint.AssetGuid, ["characterLevel"] = unit.Progression.CharacterLevel,
            ["classes"] = new JArray(unit.Progression.Classes.Select(data => data.CharacterClass.AssetGuid + ":" + data.Level)),
            ["featureCount"] = unit.Progression.Features.Enumerable.Count(),
            // The names too (attempt 3 saw the count move by one with no way to tell which feature): compared as strictly as the count.
            ["features"] = new JArray(unit.Progression.Features.Enumerable.Select(fact => fact.Blueprint?.name ?? "<null>").OrderBy(name => name, StringComparer.Ordinal)),
            // Full identities (guid, rank, source, name) for the explained-transition contract.
            ["featureIdentities"] = new JArray(unit.Progression.Features.Enumerable.Select(fact => ControlFeatureIdentity(fact.Blueprint?.AssetGuid, fact.GetRank(), fact.Source?.AssetGuid, fact.Blueprint?.name))
                .OrderBy(id => id, StringComparer.Ordinal)),
            ["cavalierLevel"] = CavalierClass?.Graph?.Class == null ? 0 : unit.Progression.GetClassLevel(CavalierClass.Graph.Class),
            ["hasPet"] = unit.Pet != null };

        private void ObserveCreateWorld(Game game)
        {
            if (createWorldObservations.Count >= 24 || frameCount % 60 != 0) return;
            createWorldObservations.Add(new JObject { ["elapsed"] = Math.Round(elapsedSeconds, 1), ["mode"] = game.CurrentMode.ToString(),
                ["area"] = game.CurrentlyLoadedArea?.AssetGuidThreadSafe, ["cutscene"] = game.CutsceneLock, ["dialog"] = game.IsModeActive(GameModeType.Dialog),
                ["scheduledDialog"] = game.Player?.Dialog?.Scheduled != null, ["frozen"] = createIsolation?.Authority?.BootstrapGameId != null,
                ["pendingWrites"] = NativePersistenceIsolation.HasPendingWrites });
            createEvidence["worldObservations"] = createWorldObservations;
        }

        // The mounted-control facts per candidate owner, from the control service's own population and lease policy, taken at the
        // finish, the moment the aggregate counters of the game result are taken (the readers compare the two).
        private JArray CaptureControlOwners()
        {
            try
            {
                return new JArray(nativeControls.CaptureOwnerObservations().Select(row => new JObject { ["unit"] = row.UnitId, ["hotbarSlots"] = row.HotbarSlots,
                    ["facts"] = new JArray(row.Facts.Select(fact => new JObject { ["guid"] = fact.AbilityGuid, ["ability"] = fact.Ability, ["kind"] = fact.Kind,
                        ["desired"] = fact.Desired, ["count"] = fact.Count })) }));
            }
            catch (Exception exception) { return new JArray(new JObject { ["fault"] = exception.GetType().Name + ": " + exception.Message }); }
        }

        private static bool CreateMenuIdle(Game game) =>
            game?.UI?.MainMenu != null && game.IsControllerMouse && SceneManager.GetSceneByName(SceneName.MainMenu).isLoaded && LoadingScreen.Instance != null &&
            LoadingProcess.Instance != null && !LoadingProcess.Instance.IsLoadingInProcess && game.CurrentlyLoadedArea == null &&
            Game.NewGameUnit == null && game.Player?.MainCharacter.Value == null && !Chunk7NativeBootstrapScenario.NativeMenuAlreadyEntering(game.UI.MainMenu);

        private static string CreateHash(string path)
        {
            if (path == null || !File.Exists(path)) return null;
            using (var stream = File.OpenRead(path)) using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        // Withdrawal retried within the call; a throwing attempt is recorded and retried, never let out. Under somebody else's open window only its rows wait
        // (ReleaseBuilder renews them once it is closed): the class itself leaves the game's list at once.
        private bool WithdrawCreatePublication(CavalierClassService service)
        {
            if (service == null) return true;
            for (var attempt = 0; attempt < 30 && service.PrivatelyPublished; attempt++)
            {
                CavalierLevelSessions.RowsHeld = ForeignBuilder();
                try { service.WithdrawPrivatePublication(out var _); }
                catch (Exception exception) { logger.Warning("Cavalier isolated create withdrawal attempt failed: " + exception.Message); }
                finally { CavalierLevelSessions.RowsHeld = false; }
            }
            return !service.PrivatelyPublished;
        }

        private void RestoreCreateAutoLevel(List<string> failures = null)
        {
            if (!createAutoLevelOriginal.HasValue) return;
            try { SettingsRoot.Instance.AutoLevelup.CurrentValue = createAutoLevelOriginal.Value; createAutoLevelOriginal = null; }
            catch (Exception exception) { (failures ?? createFailures).Add("Automatic level-up could not be restored: " + exception.Message); }
        }

        // Every finish withdraws a held publication first and always reaches Complete; a publication that could not be withdrawn
        // keeps the launcher's authorization held, and the host keeps withdrawing after completion until it is released.
        private void FinishCavalierIsolatedCreate(CavalierClassService service)
        {
            if (createFinished || SavesDraining(service, createFailures, createEvidence)) return;
            if (MammothComparison && !FinishComparison()) return;
            createFinished = true;
            PublicFinish(service, createFailures, createEvidence);
            try
            {
                var withdrawn = WithdrawCreatePublication(service);
                RestoreCreateAutoLevel();
                if (!withdrawn) { createFailures.Add("The Cavalier publication could not be withdrawn."); cavalierHeldAuthorization = createHeldAuthorization; createHeldAuthorization = null; }
                else { createHeldAuthorization?.Dispose(); createHeldAuthorization = null; }
                if (createStage < 3) createIsolation?.Authority?.CloseUnusedBootstrapWindow();
            }
            catch (Exception exception) { createFailures.Add("Cavalier isolated create cleanup fault: " + exception.GetType().Name + ": " + exception.Message); }
            if (createProbe != null)
            {
                try
                {
                    var observation = createProbe.Capture();
                    createEvidence["creationTrace"] = observation;
                    if (observation.Value<string>("finalSnapshotError") != null)
                        createFailures.Add("Cavalier final creation snapshot failed: " + observation.Value<string>("finalSnapshotError"));
                    if (observation.Value<string>("observerFault") != null) createFailures.Add(observation.Value<string>("observerFault"));
                    if (createHired != null) createEvidence["challengeAtFinish"] = ObserveChallenge(createHired, service.Graph);
                }
                catch (Exception error) { createFailures.Add("Cavalier creation observation failed: " + error.Message); }
                try { createProbe.Dispose(); }
                catch (Exception error) { createFailures.Add("Cavalier creation observer removal failed: " + error.Message); }
            }
            if (pawEvidence.Count != 0) createEvidence["paw"] = pawEvidence;
            if (paladinEvidence.Count != 0) createEvidence["paladin"] = paladinEvidence;
            // One last bounded observation of the control, whatever stage the run ended at.
            if (createControlFeaturesPrevious != null) ObserveCreateControl("atFinish", Game.Instance);
            createEvidence["controlOwners"] = CaptureControlOwners();
            createEvidence["assertionPassCount"] = createPasses;
            createEvidence["assertionFailCount"] = createFailures.Count;
            createEvidence["errors"] = new JArray(createFailures);
            createEvidence["stage"] = createStage;
            var passed = createFailures.Count == 0 && createPasses == CreateExpectedAssertions;
            Complete(passed ? "PASS" : "FAIL", passed ? new string[0] : createFailures.Count != 0 ? createFailures.ToArray() : new[] { "Not every isolated-create assertion ran." });
        }
    }
}
