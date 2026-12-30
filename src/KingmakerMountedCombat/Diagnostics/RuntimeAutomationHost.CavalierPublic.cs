using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Class.LevelUp;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityModManagerNet;

namespace KingmakerMountedCombat.Diagnostics
{
    // Sprint 08B, the public offer in a guarded run. PUB and BASE create the two Cavaliers a player would: a human Sword on a Horse and a
    // halfling Gendarme of the Paw with a Riding Dog, who reaches level 2. The campaign, its isolation and its one Manual are those of the
    // isolated create run (stages 0 to 3, 7 and 8). Here are the two hires (stages 40 and 41) and (60) the class rows of the native window, after
    // the save. The host publishes nothing itself: it opens the admission, and the composition root's own offer does the rest.
    internal sealed partial class RuntimeAutomationHost
    {
        private const int PublicCreateAssertions = 10;
        private readonly JObject publicEvidence = new JObject();
        private CavalierPublicOffer publicOffer;
        private BlueprintCharacterClass[] publicClassesBefore;
        private sealed class PublicStep { internal string Name; internal Func<bool> Done; internal double Seconds; }
        private readonly Queue<PublicStep> publicSteps = new Queue<PublicStep>();
        private double publicStepSince = -1;
        private JObject publicRows;
        private LevelUpController publicSession;
        private bool publicClosed;

        internal bool AdmitsPublicOffer => publicOffer != null && publicOffer.Admits();

        private PersistenceSaveAuthorization PublicSaves => createIsolation != null && createIsolation.Ready ? createIsolation.Authority :
            coldIsolation != null && coldIsolation.Ready ? coldIsolation.Authority : null;

        // Every run passes here before its isolation and its world. One that cannot get the offer ends here, with the reason.
        private bool PublicBegin(List<string> failures)
        {
            if (!CavalierPublic.Is(request.Scenario) || publicOffer != null) return true;
            publicOffer = new CavalierPublicOffer(request.Scenario, request.RunId, () => CavalierClassService.OfferedInOrdinaryPlay, () => {
                var saves = PublicSaves;
                return saves != null && saveAuthorization.IsExactPersistenceScope(saves) && NativePersistenceIsolation.IsExactAuthority(saves) && Game.Instance.SaveManager.SavePath == saves.Root;
            }, () => LockStillHeld(request.EvidenceRoot) && LaunchPhaseHeld(request.EvidenceRoot));
            publicEvidence["route"] = "Offer";
            publicEvidence["switchOn"] = CavalierClassService.OfferedInOrdinaryPlay;
            if (!CavalierClassService.OfferedInOrdinaryPlay) failures.Add(publicOffer.Refusal() + ".");
            else if (!GuardedTransactionLive(request.EvidenceRoot, request.RunId, request.TransactionToken)) failures.Add("No live guarded runtime transaction.");
            return failures.Count == 0;
        }

        // Opens the admission and waits for the offer the composition root makes; true once it is there.
        // Reassigning an already parented JObject can copy the row and
        // strand observations made after drain, including lease release.
        private void BindPublicEvidence(JObject evidence)
        {
            if (!ReferenceEquals(evidence["public"], publicEvidence)) evidence["public"] = publicEvidence;
        }

        private bool PublicOffered(CavalierClassService service, JObject evidence)
        {
            var root = BlueprintRoot.Instance.Progression;
            if (publicClassesBefore == null)
            {
                publicClassesBefore = root.CharacterClasses.ToArray();
                publicEvidence["classesBefore"] = CavalierPublicSteps.Ids(publicClassesBefore);
                BindPublicEvidence(evidence);
                PublicMay("the offer");
                publicOffer.Open();
            }
            publicEvidence["refusal"] = service.OfferRefusal;
            if (!service.PrivatelyPublished) return false;
            publicPublished = true;
            publicWithdrawals = service.WithdrawCalls;
            publicEvidence["classesOffered"] = CavalierPublicSteps.Ids(root.CharacterClasses);
            publicEvidence["classesListed"] = CavalierPublicSteps.Listed(root.CharacterClasses);
            publicEvidence["favoredLists"] = CavalierPublicSteps.Favored(service.Graph);
            publicEvidence["privateAuthorization"] = createHeldAuthorization != null || cavalierHeldAuthorization != null || cavalierAuthorizationInUse != null;
            if (root.CharacterClasses.Except(publicClassesBefore).Any(item => !ReferenceEquals(item, service.Graph.Class))) throw new InvalidOperationException(PublicInconclusive + "another mod added to the class list while the class was offered.");
            PublicAssert(CavalierPublicSteps.InPlace(root.CharacterClasses, publicClassesBefore, service.Graph.Class) && CavalierLevelSessions.Offered, "the Cavalier is offered, in its place among the base classes");
            return true;
        }

        // The first thing that is not so ends the run where it stands: nothing after it in the same step is done any more.
        private void PublicAssert(bool condition, string text)
        {
            if (!condition) throw new InvalidOperationException("Not so: " + text + ".");
            if (CavalierPublic.IsCreate(request.Scenario)) CreateAssert(true, text); else ColdAssert(true, text);
        }

        // The class is gone and the native list is as it was. A class another mod added meanwhile stays, as it must; what such a run shows about
        // the list is inconclusive, and it says so.
        private bool PublicNative(CavalierClassService service)
        {
            var now = BlueprintRoot.Instance.Progression.CharacterClasses;
            publicEvidence["classesAfter"] = CavalierPublicSteps.Ids(now);
            var foreign = now.Except(publicClassesBefore).Where(item => !ReferenceEquals(item, service.Graph.Class)).ToArray();
            if (service.PrivatelyPublished || CavalierLevelSessions.Offered || now.Contains(service.Graph.Class) || CavalierPublicSteps.FavoredLists(service.Graph).Length != 0 || !now.Except(foreign).SequenceEqual(publicClassesBefore)) return false;
            if (foreign.Length != 0) throw new InvalidOperationException(PublicInconclusive + "another mod added to the class list during the run: " + string.Join(", ", foreign.Select(item => item.AssetGuid).ToArray()) + ".");
            return true;
        }

        private const string PublicInconclusive = "INCONCLUSIVE, not a fault of the class: ";

        // The class is back already (SavesDraining). An open level is left as it is: closing its window would let the world under it go on, and
        // the game ends next.
        private void PublicFinish(CavalierClassService service, List<string> failures, JObject evidence)
        {
            if (publicOffer == null) return;
            publicSteps.Clear();
            RestoreCreateAutoLevel(failures);
            try { if (service != null && publicClassesBefore != null && !PublicNative(service)) failures.Add("The native class list is not restored."); }
            catch (Exception exception) { failures.Add("Public offer cleanup: " + exception.GetType().Name + ": " + exception.Message); }
        }

        // Only a level this run opened itself: no player is there to open another.
        // A window it opened can also have lost its level and still stand on the screen.
        private static void PublicCloseBuilder(bool opened = false)
        {
            var window = Game.Instance?.UI?.CharacterBuildController;
            if (window == null || window.LevelUpController == null && !(opened && PublicWindowShown(window))) return;
            window.LevelUpController?.Cancel();
            window.Show(false);
        }

        private void PublicRoster()
        {
            var activeMods = UnityModManager.modEntries.Where(entry => entry.Active).OrderBy(entry => entry.Info.Id, StringComparer.Ordinal).ToArray();
            publicEvidence["mods"] = new JArray(activeMods.Select(entry => entry.Info.Id).ToArray());
            var versions = new JArray();
            foreach (var mod in activeMods)
                versions.Add(new JObject { ["id"] = mod.Info.Id, ["version"] = mod.Info.Version });
            publicEvidence["modVersions"] = versions;
        }

        private void PublicQuietLevels()
        {
            if (!createAutoLevelOriginal.HasValue) createAutoLevelOriginal = SettingsRoot.Instance.AutoLevelup.CurrentValue;
            SettingsRoot.Instance.AutoLevelup.CurrentValue = AutolevelupState.Off;
        }

        // One step after the other, each asked once a frame until it is done. The step a run ended in is in its record.
        private void Then(string name, Func<bool> done, double seconds = 0) => publicSteps.Enqueue(new PublicStep { Name = name, Done = done, Seconds = seconds });

        private void Then(string name, Action act) => Then(name, () => { act(); return true; });

        private bool PublicStepped()
        {
            if (publicSteps.Count == 0) return true;
            var step = publicSteps.Peek();
            publicEvidence["step"] = step.Name;
            if (publicStepSince < 0) { PublicMay(step.Name); publicStepSince = elapsedSeconds; }
            if (step.Done()) { publicSteps.Dequeue(); publicStepSince = -1; }
            else if (elapsedSeconds - publicStepSince > step.Seconds) throw new InvalidOperationException("Not reached within " + step.Seconds + " seconds: " + step.Name + ".");
            return publicSteps.Count == 0;
        }

        private void UpdateCavalierPublicCreate(CavalierClassService service, Game game)
        {
            if (createStage == 40) { PublicCreateSteps(service, game); CreateStage(41); }
            if (createStage == 41)
            {
                if (PublicStepped() && createFailures.Count == 0) CreateStage(7);
                return;
            }
            // After the save. What goes wrong with the window alone is reported as not proved and does not cost the campaign two other runs need.
            if (publicRows == null) PublicRowsSteps(service, game, publicRows = new JObject());
            var ended = true;
            try { ended = PublicStepped(); }
            catch (Exception exception)
            {
                publicSteps.Clear(); // Do not retry an input while the failed window is closing.
                publicRows["problem"] = publicEvidence["step"] + ": " + exception.GetType().Name + ": " + exception.Message;
            }
            if (!ended || createFailures.Count != 0) return;
            if (!publicClosed) { PublicClosed(service); publicClosed = true; createStageStarted = elapsedSeconds; }
            // The window leaves the screen a little later than it closes; the record is taken back in ordinary play.
            if (game.CurrentMode != Kingmaker.GameModes.GameModeType.Default && elapsedSeconds - createStageStarted < 10) return;
            if (game.CurrentMode != Kingmaker.GameModes.GameModeType.Default)
            {
                // Many windows of the game share this mode: only the run's own level-up window, still shown with the run's own level in it, is no
                // fault of the campaign.
                var window = game.UI.CharacterBuildController;
                var open = new JObject { ["mode"] = game.CurrentMode.ToString(), ["shown"] = PublicWindowShown(window), ["ownLevel"] = publicSession != null && ReferenceEquals(window.LevelUpController, publicSession),
                    ["unit"] = window.Unit?.Unit.UniqueId };
                publicRows["stillOpen"] = open;
                if (!open.Value<bool>("shown") || !open.Value<bool>("ownLevel")) throw new InvalidOperationException("The run does not end in ordinary play, and not in its own level-up window: " + open.ToString(Newtonsoft.Json.Formatting.None));
                if (publicRows["problem"] == null) publicRows["problem"] = "The window did not close.";
            }
            FinishCavalierIsolatedCreate(service);
        }

        private static bool PublicWindowShown(Kingmaker.UI.LevelUp.CharacterBuildController window) => window.IsShow && new[] { window }.All(shown => shown.gameObject.activeInHierarchy);

        private void PublicClosed(CavalierClassService service)
        {
            PublicMay("the end of the offer");
            publicOffer.Close();
            var window = Game.Instance.UI.CharacterBuildController;
            if (window.LevelUpController != null && (!ReferenceEquals(window.LevelUpController, publicSession) || !ReferenceEquals(window.Unit, createHired)))
                throw new InvalidOperationException("The selector no longer belongs to the run.");
            PublicCloseBuilder(publicRows?["opened"] != null);
            PublicAssert(WithdrawCreatePublication(service) && PublicNative(service), "the offer is taken back");
        }

        // The mod's own feats stand in the same lists; a run about the class takes a native one.
        private static readonly string[] OwnFeats = { HorseCompanionBlueprintService.MountedCombatFeatureGuid, HorseCompanionBlueprintService.MountedArcheryFeatureGuid, HorseCompanionBlueprintService.MountedShieldFeatureGuid, HorseCompanionBlueprintService.BardingTrainingGuid };

        // The builder keeps what it did for the failure record; every order the character may take or not is read from the choice itself.
        private Sprint8Build PublicBuild(CavalierClassGraph graph, BlueprintRace race, string name, CavalierOrder order, JObject into)
        {
            var build = new Sprint8Build(logger) { Race = race, ClassFor = level => graph.Class, Name = name, AvoidOption = feature => CreateFaultingForeignOption(feature) || OwnFeats.Contains(feature.AssetGuid) };
            build.Choices[graph.OrderSelection.AssetGuid] = graph.Orders[order].AssetGuid;
            build.Choices[graph.BondSelection.AssetGuid] = graph.BondHorse.AssetGuid;
            build.Choices[graph.BondPawSelection.AssetGuid] = graph.BondRidingDog.AssetGuid;
            build.OnSelection = (controller, state, record) => {
                if (ReferenceEquals(state.Selection, graph.OrderSelection)) into["ladder"] = CavalierPublicSteps.Ladder(controller, state, graph);
                if (ReferenceEquals(state.Selection, graph.TacticianSelection) || ReferenceEquals(state.Selection, graph.CombatSelection)) into["offered"] = CavalierPublicSteps.Offered(controller, state);
            };
            into["builder"] = build.Levels;
            return build;
        }

        private void PublicCreateSteps(CavalierClassService service, Game game)
        {
            var graph = service.Graph;
            PublicParty();
            JObject sword = new JObject(), paw = new JObject();
            var calls = 0;
            Action change = () => {
                // Asked twice for a level: before it is filled, and once more when it is complete, right before the commit. There the player
                // changes the Paw for the Sword and back, and his favored class for the Cavalier and back.
                if (++calls != 2) return;
                var level = game.UI.CharacterBuildController.LevelUpController;
                var states = new JArray(CavalierPublicSteps.Preview(level, graph));
                paw["switch"] = states;
                states.Add(CavalierPublicSteps.TakeOrder(level, graph, CavalierOrder.Sword, graph.BondHorse));
                states.Add(CavalierPublicSteps.TakeOrder(level, graph, CavalierOrder.Paw, graph.BondRidingDog));
                paw["favored"] = CavalierPublicSteps.TakeFavored(level, graph);
                if (!level.State.IsComplete()) throw new InvalidOperationException("The level is not complete after the change.");
            };
            Then("offer", () => PublicOffered(service, createEvidence), 20);
            Then("human", () => {
                PublicRoster();
                publicEvidence["sword"] = sword;
                publicEvidence["paw"] = paw;
                PublicQuietLevels();
                createBuild = PublicBuild(graph, ResourcesLibrary.TryGetBlueprint<BlueprintRace>(CreateHumanRaceGuid), "KMC Cavalier", CavalierOrder.Sword, sword);
                createBuild.StartHire();
            });
            Then("human levels", () => !createBuild.CommitBuilderLevel(), 20);
            Then("human field", () => Sprint8Build.BringToField((createHired = createBuild.Hired).Unit, game.Player.MainCharacter.Value.Position));
            Then("Horse", () => PublicSettled(createHired, horseCompanion.HorseUpgrade, sword), 20);
            Then("halfling", () => {
                PublicAssert(PublicPair(createHired, graph, sword, "created", 1, horseCompanion.HorseUnit, 2), "Cavalier 1, one Horse");
                pawBuild = PublicBuild(graph, graph.HalflingRace, "KMC Paw Gendarme", CavalierOrder.Paw, paw);
                pawBuild.Archetype = graph.Gendarme.AssetGuid;
                pawBuild.StartHire();
            });
            Then("halfling levels", () => !pawBuild.CommitBuilderLevel(change), 20);
            Then("halfling field", () => Sprint8Build.BringToField((pawHired = pawBuild.Hired).Unit, game.Player.MainCharacter.Value.Position));
            Then("Riding Dog", () => PublicSettled(pawHired, horseCompanion.RidingDogUpgrade, paw), 20);
            Then("halfling 2", () => {
                PublicAssert(PublicPair(pawHired, graph, paw, "created", 1, horseCompanion.RidingDogUnit, 2), "Cavalier 1, one Riding Dog");
                PublicRaise(game, pawHired, 2, paw);
                pawBuild.CommitOwnLevel(pawHired);
            });
            Then("Riding Dog 2", () => PublicSettled(pawHired, horseCompanion.RidingDogUpgrade, paw), 20);
            Then("control", () => {
                PublicAssert(PublicPair(pawHired, graph, paw, "advanced", 2, horseCompanion.RidingDogUnit, 3) && pawHired.Pet.UniqueId == (string)paw["created"]["pet"]["id"], "Cavalier 2, the same Riding Dog");
                var control = CreateControlFacts(game.Player.MainCharacter.Value.Descriptor);
                createEvidence["control"] = new JObject { ["before"] = createControlBefore, ["after"] = control };
                PublicAssert(CreateControlUnchanged(createControlBefore, control), "the main character is unchanged");
            });
        }

        private static Ability PublicWard(UnitDescriptor unit) =>
            unit.Abilities.Enumerable.SingleOrDefault(fact => fact.Blueprint.AssetGuid == CavalierBlueprintIds.Guid("Order.Paw.Ward.Ability"));

        // Right before the save, so the run that loads it compares like with like.
        private void PublicBeforeSave(CavalierClassGraph graph) =>
            publicEvidence["saved"] = new JObject { ["sword"] = PublicIdentity(createHired, graph), ["paw"] = PublicIdentity(pawHired, graph), ["world"] = PublicWorld(Game.Instance) };

        private static JObject PublicWorld(Game game) => CavalierPublicSteps.World(PublicEveryone(game));

        private static IEnumerable<UnitEntityData> PublicEveryone(Game game) => PublicUnits(game).Concat(game.Player.AllCharacters.Where(unit => unit?.Descriptor != null)).Distinct();

        // The mounted controls are judged as those of the run's own Cavaliers. Anybody else with a mount the mod supports (a druid's mammoth, for
        // one) has them too, and by right: that party does not fit the run, and the run says so before it does anything. Who can have them is the
        // controls' own question: somebody who only stands on the map with such a beast gets none and is no obstacle.
        private void PublicParty(params string[] own)
        {
            var other = nativeControls.CandidateUnits().FirstOrDefault(unit => !own.Contains(unit.UniqueId) && unit.Descriptor?.Pet != null && SupportedMountedProfiles.IsSupported(unit.Descriptor.Pet));
            if (other != null) throw new InvalidOperationException(PublicInconclusive + "this party does not fit the run: " + other.CharacterName + " [" + other.UniqueId + "] has a mount of his own, " + other.Descriptor.Pet.Blueprint.name +
                " [" + other.Descriptor.Pet.Blueprint.AssetGuid + "], and with it the mounted controls. Use a campaign without one.");
        }

        private JObject PublicIdentity(UnitDescriptor unit, CavalierClassGraph graph)
        {
            var identity = CavalierPublicSteps.Identity(unit, graph);
            var owner = Sprint8Facts.Owner(horseCompanion, unit);
            foreach (var name in new[] { "pet", "ownedPets", "rank" }) identity[name] = owner[name];
            // Every mount of the two kinds in the world, whoever its master is: one that was replaced and left behind shows here.
            identity["mounts"] = new JArray(PublicUnits(Game.Instance).Where(other => ReferenceEquals(other.Blueprint, horseCompanion.HorseUnit) || ReferenceEquals(other.Blueprint, horseCompanion.RidingDogUnit))
                .Select(other => other.UniqueId + ":" + other.Blueprint.AssetGuid + ":" + other.Descriptor.Master.Value?.UniqueId).OrderBy(id => id, StringComparer.Ordinal).ToArray());
            return identity;
        }

        // Order, archetype, bond, race and pools are in the record, and the readers judge them.
        private bool PublicPair(UnitDescriptor unit, CavalierClassGraph graph, JObject into, string name, int level, BlueprintUnit mount, int hitDice)
        {
            var identity = PublicIdentity(unit, graph);
            into[name] = identity;
            var pet = unit.Pet;
            return unit.Progression.CharacterLevel == level && unit.Progression.GetClassLevel(graph.Class) == level && identity.Value<int>("ownedPets") == 1 && identity.Value<int>("rank") == level &&
                pet != null && ReferenceEquals(pet.Blueprint, mount) && pet.Descriptor.Master.Value == unit.Unit && pet.Descriptor.Progression.CharacterLevel == hitDice && identity["pet"].Value<int>("classLevel") == hitDice && !identity["pet"].Value<bool>("canLevelUp");
        }

        // The disclosed setup: exactly the experience the level needs, at the native rate of 100 percent.
        private static void PublicRaise(Game game, UnitDescriptor unit, int level, JObject into)
        {
            var before = unit.Progression.Experience;
            var target = BlueprintRoot.Instance.Progression.XPTable.GetBonus(level);
            into["experience"] = new JObject { ["before"] = before, ["target"] = target, ["level"] = level, ["ratePercent"] = game.Player.ExperienceRatePercent };
            if (game.Player.ExperienceRatePercent != 100) throw new InvalidOperationException("Experience rate");
            if (target > before) unit.Progression.GainExperience(target - before, false);
            if (unit.Progression.Experience != target) throw new InvalidOperationException("Experience");
        }

        // True once the pet is there and has made its own native levels, one a frame.
        private bool PublicSettled(UnitDescriptor owner, BlueprintFeature upgrade, JObject into)
        {
            var pet = owner.Pet;
            var source = owner.Progression.Features.Enumerable.Select(fact => fact.Get<HorseCompanionAddPet>()).FirstOrDefault(value => value != null);
            if (pet == null || source == null || source.DeferredProgressionPending || !source.NativeProgressionReady) return false;
            if (!LevelUpController.CanLevelUp(pet.Descriptor)) return true;
            var record = NativeHorseFixtureAcquisition.CommitPetLevel(pet, pet.Blueprint.GetComponent<AddClassLevels>().CharacterClass, upgrade, logger);
            var commits = into["petLevels"] as JArray;
            if (commits == null) into["petLevels"] = commits = new JArray();
            commits.Add(record);
            if (commits.Count > 12 || record.Value<bool?>("committed") != true) throw new InvalidOperationException("The companion did not settle: " + record);
            return false;
        }

        // Opens the native window for a level, as its button does, and waits for its class rows to stand for a few frames.
        private void PublicOpenLevel(Game game, Func<UnitDescriptor> unit)
        {
            var window = game.UI.CharacterBuildController;
            var frames = 0;
            Then("window", () => {
                if (window.LevelUpController != null || window.HideInterface) throw new InvalidOperationException("The level-up window is busy or hidden.");
                EventBus.RaiseEvent<ILevelUpInitiateUIHandler>(handler => handler.HandleLevelUpStart(unit(), null, null, LevelUpState.CharBuildMode.LevelUp));
                publicSession = window.LevelUpController;
            });
            Then("window rows", () => {
                publicEvidence["window"] = window.CurrentPhase + "/" + (window.LevelUpController != null) + "/" + CavalierPublicSteps.Rows(window).Length;
                return CavalierPublicSteps.Rows(window).Length != 0 && ++frames > 5;
            }, 15);
        }

        // The control is the stock Fighter row, in the very same window, level,
        // character and mod set. All choices are previews after the save.
        // PUB-COLD is the proof on the full mod list: a loaded campaign and a hire's next level, as a player has it. PUB builds its two level 1
        // characters without the window; Dice Roller answers such a build by refreshing the window with no level in it, and the native setup
        // then never ends. PUB therefore only records whether the window was usable before this run opened it.
        private void PublicRowsSteps(CavalierClassService service, Game game, JObject into, int level = 2)
        {
            var graph = service.Graph;
            var window = game.UI.CharacterBuildController;
            var frames = new JArray();
            var redraw = new JArray();
            publicEvidence["classRows"] = into;
            into["cavalier"] = graph.Class.AssetGuid;
            into["fighter"] = graph.Fighter.AssetGuid;
            into["readyFrames"] = frames;
            into["redrawFrames"] = redraw;
            Func<bool> ours = () => ReferenceEquals(window, game.UI.CharacterBuildController) && publicSession != null &&
                ReferenceEquals(window.LevelUpController, publicSession) && ReferenceEquals(window.Unit, createHired) &&
                ReferenceEquals(publicSession.Unit, createHired);
            Func<string, JObject> observe = name => {
                var state = CavalierPublicSteps.WindowState(window);
                into[name] = state;
                state["actor"] = window.Unit?.Unit?.UniqueId;
                state["ownLevel"] = ours();
                state["shown"] = PublicWindowShown(window);
                state["selected"] = window.LevelUpController?.State.SelectedClass?.AssetGuid;
                state["visible"] = CavalierPublicSteps.Ids(CavalierPublicSteps.Rows(window).Select(row => row.CharacterClass));
                return state;
            };
            Func<JObject, bool> open = state => state.Value<bool>("ownLevel") && state.Value<bool>("shown") &&
                !state.Value<bool>("warmup") && !state.Value<bool>("hidden") && !state.Value<bool>("inSetup") &&
                state.Value<string>("mode") == "LevelUp";
            Func<JObject, bool> ready = state => open(state) && state.Value<string>("phase") == "Class" &&
                state.Value<bool>("unlocked") && state["visible"].Any();
            Action<BlueprintCharacterClass, string, string> click = (item, name, result) => {
                var state = observe(name);
                if (!ready(state)) throw new InvalidOperationException("The class window changed before " + name + ".");
                var shownRow = CavalierPublicSteps.Rows(window).Single(row => ReferenceEquals(row.CharacterClass, item));
                if (!CavalierPublicSteps.Clickable(shownRow) || ReferenceEquals(publicSession.State.SelectedClass, item))
                    throw new InvalidOperationException("The row of " + item.name + " cannot be clicked to change the choice.");
                state["target"] = shownRow.CharacterClass.AssetGuid;
                if (name == "late") {
                    publicOffer.Close();
                    into["withdrawn"] = WithdrawCreatePublication(service);
                    if (!into.Value<bool>("withdrawn") || !PublicNative(service) || !ours() || !ReferenceEquals(shownRow.CharacterClass, item))
                        throw new InvalidOperationException("The class was not withdrawn from the same open level.");
                    // Keep the old row. A disabled or rebound toggle, or a choice
                    // already lost at withdrawal, cannot prove a stale click.
                    state["retained"] = shownRow.CharacterClass.AssetGuid;
                    state["beforeClick"] = publicSession.State.SelectedClass?.AssetGuid;
                    state["clickable"] = CavalierPublicSteps.Clickable(shownRow);
                    state["offered"] = CavalierLevelSessions.Offered;
                    if (!state.Value<bool>("clickable") || !ReferenceEquals(publicSession.State.SelectedClass, graph.Fighter))
                        throw new InvalidOperationException("The retained row or the Fighter choice changed during withdrawal.");
                    PublicMay("the stale class row");
                }
                CavalierPublicSteps.Click(shownRow);
                if (!ours()) throw new InvalidOperationException("The class window changed during " + name + ".");
                state["after"] = publicSession.State.SelectedClass?.AssetGuid;
                if (name == "stock") into["rows"] = state["visible"];
                into[result] = state["after"];
            };
            Then("experience", () => PublicRaise(game, createHired, level, into));
            Then("window", () => {
                if (window.LevelUpController != null || window.HideInterface || PublicWindowShown(window))
                    throw new InvalidOperationException("The level-up window is busy or hidden.");
                var before = CavalierPublicSteps.WindowState(window);
                into["before"] = before;
                if (before.Value<bool>("inSetup")) throw new InvalidOperationException("The level-up window was stuck in its own setup before this run opened it.");
                EventBus.RaiseEvent<ILevelUpInitiateUIHandler>(handler => handler.HandleLevelUpStart(createHired, null, null, LevelUpState.CharBuildMode.LevelUp));
                publicSession = window.LevelUpController;
                observe("opened");
            });
            Then("window rows", () => {
                var state = observe("last");
                var frame = state.Value<int>("frame");
                publicEvidence["window"] = state.Value<string>("phase") + "/" + (window.LevelUpController != null) + "/" + state["visible"].Count();
                if (!ready(state))
                {
                    // The window has to reach its Class page by itself, as it must for a player. The run never helps it there.
                    frames.Clear();
                    return false;
                }
                if (!frames.Any() || frame > (int)frames.Last) frames.Add(frame);
                return frames.Count == 6;
            }, 15);
            Then("stock Fighter row", () => click(graph.Fighter, "stock", "afterStock"));
            Then("Cavalier row", () => click(graph.Class, "take", "afterCavalier"));
            Then("Fighter row", () => click(graph.Fighter, "replace", "afterFighter"));
            Then("late row", () => click(graph.Class, "late", "afterLateClick"));
            Then("redraw", () => {
                var state = observe("redrawn");
                if (!ready(state)) { redraw.Clear(); return false; }
                var frame = state.Value<int>("frame");
                if (!redraw.Any() || frame > (int)redraw.Last) redraw.Add(frame);
                if (redraw.Count != 6) return false;
                into["rowsAfter"] = state["visible"];
                return true;
            }, 15);
        }
    }
}
