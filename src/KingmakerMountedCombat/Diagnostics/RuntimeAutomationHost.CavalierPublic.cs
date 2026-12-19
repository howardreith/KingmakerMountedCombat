using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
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
            if (!CavalierClassService.OfferedInOrdinaryPlay) failures.Add("This build is not the private candidate: its public switch is off, so no run can reach the public offer.");
            else if (!GuardedTransactionLive(request.EvidenceRoot, request.RunId, request.TransactionToken)) failures.Add("No live guarded runtime transaction; the public offer is not opened.");
            return failures.Count == 0;
        }

        // Asked before every step of a run, so also after every wait: once the offer was opened, its conditions hold until the run ends.
        private bool PublicStands(CavalierClassService service, List<string> failures)
        {
            if (publicOffer == null || publicClassesBefore == null) return true;
            if (publicOffer.Refusal() is string lost) failures.Add("The public offer lost its admission: " + lost + ".");
            else if (service.PrivatelyPublished && !publicOffer.IsOpen) failures.Add("The class is offered after the run had closed the offer.");
            return failures.Count == 0;
        }

        // Opens the admission and waits for the offer the composition root makes; true once it is there.
        private bool PublicOffered(CavalierClassService service, JObject evidence)
        {
            var root = BlueprintRoot.Instance.Progression;
            if (publicClassesBefore == null)
            {
                publicClassesBefore = root.CharacterClasses.ToArray();
                publicEvidence["classesBefore"] = CavalierPublicSteps.Ids(publicClassesBefore);
                evidence["public"] = publicEvidence;
                publicOffer.Open();
            }
            if (!service.PrivatelyPublished) return false;
            publicEvidence["classesOffered"] = CavalierPublicSteps.Ids(root.CharacterClasses);
            publicEvidence["privateAuthorization"] = createHeldAuthorization != null || cavalierHeldAuthorization != null || cavalierAuthorizationInUse != null;
            PublicAssert(root.CharacterClasses.SequenceEqual(publicClassesBefore.Concat(new[] { service.Graph.Class })) && CavalierLevelSessions.Offered, "the public offer adds exactly the Cavalier, last, to the native class list");
            return true;
        }

        private void PublicAssert(bool condition, string text)
        {
            if (CavalierPublic.IsCreate(request.Scenario)) CreateAssert(condition, text); else ColdAssert(condition, text);
        }

        private bool PublicNative(CavalierClassService service)
        {
            var now = BlueprintRoot.Instance.Progression.CharacterClasses;
            publicEvidence["classesAfter"] = CavalierPublicSteps.Ids(now);
            return !service.PrivatelyPublished && !CavalierLevelSessions.Offered && now.SequenceEqual(publicClassesBefore);
        }

        // Every end of a run closes the admission first, so nothing offers the class again behind it.
        private void PublicFinish(CavalierClassService service, List<string> failures, JObject evidence)
        {
            if (publicOffer == null) return;
            try
            {
                evidence["public"] = publicEvidence;
                publicOffer.Close();
                publicSteps.Clear();
                if (service == null || publicClassesBefore == null) return;
                if (!WithdrawCreatePublication(service) || !PublicNative(service)) failures.Add("The public offer could not be taken back to the exact native class list.");
                PublicCloseBuilder();
                RestoreCreateAutoLevel();
            }
            catch (Exception exception) { failures.Add("Public offer cleanup: " + exception.GetType().Name + ": " + exception.Message); }
        }

        // Only a level this run opened itself: no player is there to open another.
        private static void PublicCloseBuilder()
        {
            var window = Game.Instance?.UI?.CharacterBuildController;
            if (window == null || window.LevelUpController == null) return;
            window.LevelUpController.Cancel();
            window.Show(false);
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
            if (publicStepSince < 0) publicStepSince = elapsedSeconds;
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
            catch (Exception exception) { publicRows["problem"] = publicEvidence["step"] + ": " + exception.GetType().Name + ": " + exception.Message; }
            if (!ended || createFailures.Count != 0) return;
            PublicClosed(service);
            FinishCavalierIsolatedCreate(service);
        }

        private void PublicClosed(CavalierClassService service)
        {
            publicOffer.Close();
            PublicCloseBuilder();
            PublicAssert(WithdrawCreatePublication(service) && PublicNative(service), "the offer is taken back, the native class list is as before");
        }

        // The builder keeps what it did for the failure record; every order the character may take or not is read from the choice itself.
        private Sprint8Build PublicBuild(CavalierClassGraph graph, BlueprintRace race, string name, CavalierOrder order, JObject into)
        {
            var build = new Sprint8Build(logger) { Race = race, ClassFor = level => graph.Class, Name = name, AvoidOption = CreateFaultingForeignOption };
            build.Choices[graph.OrderSelection.AssetGuid] = graph.Orders[order].AssetGuid;
            build.Choices[graph.BondSelection.AssetGuid] = graph.BondHorse.AssetGuid;
            build.Choices[graph.BondPawSelection.AssetGuid] = graph.BondRidingDog.AssetGuid;
            build.OnSelection = (controller, state, record) => { if (ReferenceEquals(state.Selection, graph.OrderSelection)) into["ladder"] = CavalierPublicSteps.Ladder(controller, state, graph); };
            into["builder"] = build.Levels;
            return build;
        }

        private void PublicCreateSteps(CavalierClassService service, Game game)
        {
            var graph = service.Graph;
            JObject sword = new JObject(), paw = new JObject();
            var calls = 0;
            Action change = () => {
                // Asked twice for a level: before it is filled, and once more when it is complete, right before the commit. There the player
                // changes the Paw for the Sword and back.
                if (++calls != 2) return;
                var level = game.UI.CharacterBuildController.LevelUpController;
                var states = new JArray(CavalierPublicSteps.Preview(level, graph));
                paw["switch"] = states;
                states.Add(CavalierPublicSteps.TakeOrder(level, graph, CavalierOrder.Sword, graph.BondHorse));
                states.Add(CavalierPublicSteps.TakeOrder(level, graph, CavalierOrder.Paw, graph.BondRidingDog));
                if (!level.State.IsComplete()) throw new InvalidOperationException("The level is not complete after the order was changed and changed back.");
            };
            Then("offer", () => PublicOffered(service, createEvidence), 20);
            Then("hire the human", () => {
                publicEvidence["mods"] = new JArray(UnityModManager.modEntries.Where(entry => entry.Active).Select(entry => entry.Info.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray());
                publicEvidence["sword"] = sword;
                publicEvidence["paw"] = paw;
                PublicQuietLevels();
                createBuild = PublicBuild(graph, ResourcesLibrary.TryGetBlueprint<BlueprintRace>(CreateHumanRaceGuid), "KMC Cavalier", CavalierOrder.Sword, sword);
                createBuild.StartHire();
            });
            Then("build the human", () => !createBuild.CommitBuilderLevel(), 20);
            Then("field the human", () => Sprint8Build.BringToField((createHired = createBuild.Hired).Unit, game.Player.MainCharacter.Value.Position));
            Then("settle the Horse", () => PublicSettled(createHired, horseCompanion.HorseUpgrade, sword), 20);
            Then("hire the halfling", () => {
                CreateAssert(PublicPair(createHired, graph, sword, "created", 1, horseCompanion.HorseUnit, 2), "a Cavalier 1 with one Horse of 2 HD");
                pawBuild = PublicBuild(graph, graph.HalflingRace, "KMC Paw Gendarme", CavalierOrder.Paw, paw);
                pawBuild.Archetype = graph.Gendarme.AssetGuid;
                pawBuild.StartHire();
            });
            Then("build the halfling", () => !pawBuild.CommitBuilderLevel(change), 20);
            Then("field the halfling", () => Sprint8Build.BringToField((pawHired = pawBuild.Hired).Unit, game.Player.MainCharacter.Value.Position));
            Then("settle the Riding Dog", () => PublicSettled(pawHired, horseCompanion.RidingDogUpgrade, paw), 20);
            Then("level the halfling", () => {
                CreateAssert(PublicPair(pawHired, graph, paw, "created", 1, horseCompanion.RidingDogUnit, 2), "a Cavalier 1 with one Riding Dog of 2 HD");
                PublicRaise(game, pawHired, 2, paw);
                pawBuild.CommitOwnLevel(pawHired);
            });
            Then("settle the Riding Dog again", () => PublicSettled(pawHired, horseCompanion.RidingDogUpgrade, paw), 20);
            Then("control", () => {
                CreateAssert(PublicPair(pawHired, graph, paw, "advanced", 2, horseCompanion.RidingDogUnit, 3), "a Cavalier 2 with one Riding Dog of 3 HD");
                var control = CreateControlFacts(game.Player.MainCharacter.Value.Descriptor);
                createEvidence["control"] = new JObject { ["before"] = createControlBefore, ["after"] = control };
                CreateAssert(CreateControlUnchanged(createControlBefore, control), "the main character is unchanged");
            });
        }

        private static Ability PublicWard(UnitDescriptor unit) =>
            unit.Abilities.Enumerable.SingleOrDefault(fact => fact.Blueprint.AssetGuid == CavalierBlueprintIds.Guid("Order.Paw.Ward.Ability"));

        // Right before the save, so the run that loads it compares like with like.
        private void PublicBeforeSave(CavalierClassGraph graph) =>
            publicEvidence["saved"] = new JObject { ["sword"] = PublicIdentity(createHired, graph), ["paw"] = PublicIdentity(pawHired, graph) };

        private JObject PublicIdentity(UnitDescriptor unit, CavalierClassGraph graph)
        {
            var identity = CavalierPublicSteps.Identity(unit, graph);
            var owner = Sprint8Facts.Owner(horseCompanion, unit);
            foreach (var name in new[] { "pet", "ownedPets", "rank" }) identity[name] = owner[name];
            return identity;
        }

        // Order, archetype, bond, race and pools are in the record, and the readers judge them.
        private bool PublicPair(UnitDescriptor unit, CavalierClassGraph graph, JObject into, string name, int level, BlueprintUnit mount, int hitDice)
        {
            var identity = PublicIdentity(unit, graph);
            into[name] = identity;
            var pet = unit.Pet;
            return unit.Progression.CharacterLevel == level && unit.Progression.GetClassLevel(graph.Class) == level && identity.Value<int>("ownedPets") == 1 && identity.Value<int>("rank") == level &&
                pet != null && ReferenceEquals(pet.Blueprint, mount) && pet.Descriptor.Master.Value == unit.Unit && pet.Descriptor.Progression.CharacterLevel == hitDice;
        }

        // The disclosed setup: exactly the experience the level needs, at the native rate of 100 percent.
        private static void PublicRaise(Game game, UnitDescriptor unit, int level, JObject into)
        {
            var before = unit.Progression.Experience;
            var target = BlueprintRoot.Instance.Progression.XPTable.GetBonus(level);
            into["experience"] = new JObject { ["before"] = before, ["target"] = target, ["level"] = level, ["ratePercent"] = game.Player.ExperienceRatePercent };
            if (game.Player.ExperienceRatePercent != 100) throw new InvalidOperationException("The disclosed experience needs the native rate of 100 percent.");
            if (target > before) unit.Progression.GainExperience(target - before, false);
            if (unit.Progression.Experience != target) throw new InvalidOperationException("The experience is not exactly that of level " + level + ".");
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
            if (commits.Count > 12 || record.Value<bool?>("committed") != true) throw new InvalidOperationException("The native levels of the companion did not settle: " + record);
            return false;
        }

        // Opens the native window for a level, as its button does, and waits for its class rows to stand for a few frames.
        private void PublicOpenLevel(Game game, Func<UnitDescriptor> unit)
        {
            var window = game.UI.CharacterBuildController;
            var frames = 0;
            Then("open the level-up window", () => {
                if (window.LevelUpController != null || window.HideInterface) throw new InvalidOperationException("The native level-up window is busy or hidden.");
                EventBus.RaiseEvent<ILevelUpInitiateUIHandler>(handler => handler.HandleLevelUpStart(unit(), null, null, LevelUpState.CharBuildMode.LevelUp));
            });
            Then("class rows in the window", () => CavalierPublicSteps.Rows(window).Length != 0 && ++frames > 5, 15);
        }

        // The mouse window builds its class rows once and keeps them. A player opens it for the human, sees the class, takes it, takes the Fighter
        // instead; then the offer ends, a click on the row still shown changes nothing, and the window shows the class no more.
        private void PublicRowsSteps(CavalierClassService service, Game game, JObject into)
        {
            var graph = service.Graph;
            var window = game.UI.CharacterBuildController;
            var frames = 0;
            publicEvidence["classRows"] = into;
            into["cavalier"] = graph.Class.AssetGuid;
            into["fighter"] = graph.Fighter.AssetGuid;
            Action<string> shown = name => into[name] = CavalierPublicSteps.Ids(CavalierPublicSteps.Rows(window).Select(row => row.CharacterClass));
            Action<BlueprintCharacterClass, string> click = (item, name) => {
                CavalierPublicSteps.Click(CavalierPublicSteps.Rows(window).Single(row => ReferenceEquals(row.CharacterClass, item)));
                into[name] = window.LevelUpController.State.SelectedClass?.AssetGuid;
            };
            Then("experience for the window", () => PublicRaise(game, createHired, 2, into));
            PublicOpenLevel(game, () => createHired);
            Then("take the Cavalier row", () => { shown("rows"); click(graph.Class, "afterCavalier"); });
            Then("take the Fighter row", () => click(graph.Fighter, "afterFighter"));
            Then("click the late row", () => {
                var late = CavalierPublicSteps.Rows(window).Single(row => ReferenceEquals(row.CharacterClass, graph.Class));
                publicOffer.Close();
                into["withdrawn"] = WithdrawCreatePublication(service);
                CavalierPublicSteps.Click(late);
                into["afterLateClick"] = window.LevelUpController.State.SelectedClass?.AssetGuid;
            });
            Then("rows without the class", () => ++frames > 5, 15);
            Then("read the rows again", () => shown("rowsAfter"));
        }
    }
}
