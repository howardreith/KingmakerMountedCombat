using System;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityModManagerNet;

namespace KingmakerMountedCombat.Diagnostics
{
    // Sprint 08B, a new process with the class offered from the main menu on, as a player has it, over one copied save. PUB-COLD: the two
    // Cavaliers of PUB come back as they were saved, and the human takes level 2 from the public list. PRE: a campaign saved by an earlier build,
    // before any Cavalier existed in it, loads without one. REM: how a player gets out again - the removal check refuses while anything of the
    // class is left, a switch-off refuses during an open level, then both characters are retrained and the cleanup save is written.
    internal sealed partial class RuntimeAutomationHost
    {
        // With the two every cold run makes: the isolated root, and the campaign with its area and main character.
        private int PublicColdAssertions => request.Scenario == CavalierPublic.Cold ? 8 : request.Scenario == CavalierPublic.Older ? 6 : 11;

        private static UnitEntityData[] PublicUnits(Game game) => game.State.Units.Concat(game.Player.CrossSceneState.AllEntityData.OfType<UnitEntityData>()).Where(unit => unit?.Descriptor != null).Distinct().ToArray();

        private void PublicColdSteps(Game game, CavalierClassService service)
        {
            var graph = service.Graph;
            var source = request.CavalierCold;
            var units = PublicUnits(game);
            if (request.Scenario == CavalierPublic.Older)
            {
                var found = MountedRemovalPreparation.FindPermanentReferences(game, horseCompanion);
                publicEvidence["older"] = new JObject { ["units"] = units.Length, ["party"] = new JArray(game.Player.PartyCharacters.Select(unit => unit.Value?.UniqueId).ToArray()), ["references"] = new JArray(found.ToArray()),
                    ["main"] = CreateControlFacts(game.Player.MainCharacter.Value.Descriptor) };
                ColdAssert(units.Length != 0 && found.Count == 0, "the older campaign holds nothing of the mod");
            }
            else
            {
                JObject swordRow = new JObject(), pawRow = new JObject();
                publicEvidence["sword"] = swordRow;
                publicEvidence["paw"] = pawRow;
                var sword = units.Single(unit => unit.UniqueId == source.OwnerId).Descriptor;
                var paw = units.Single(unit => unit.UniqueId == source.PawOwnerId).Descriptor;
                ColdAssert(PublicPair(sword, graph, swordRow, "loaded", 1, horseCompanion.HorseUnit, 2) && sword.Pet.UniqueId == source.PetId, "the human and Horse are back");
                ColdAssert(PublicPair(paw, graph, pawRow, "loaded", 2, horseCompanion.RidingDogUnit, 3) && paw.Pet.UniqueId == source.PawPetId, "the halfling and Riding Dog are back");
                PublicQuietLevels();
                if (request.Scenario == CavalierPublic.Removal) PublicRemovalSteps(game, service, sword, paw, publicEvidence["removal"] = new JObject());
                else
                {
                    Then("human 2", () => {
                        PublicRaise(game, sword, 2, swordRow);
                        PublicBuild(graph, sword.Progression.Race, sword.CharacterName, CavalierOrder.Sword, swordRow).CommitOwnLevel(sword);
                    });
                    Then("Horse", () => PublicSettled(sword, horseCompanion.HorseUpgrade, swordRow), 20);
                    Then("human read", () => ColdAssert(PublicPair(sword, graph, swordRow, "advanced", 2, horseCompanion.HorseUnit, 3) && sword.Pet.UniqueId == source.PetId, "Cavalier 2, the Horse"));
                }
            }
            Then("close", () => {
                PublicClosed(service);
                var writes = request.Scenario == CavalierPublic.Removal ? 1 : 0;
                publicEvidence["files"] = PublicFiles();
                ColdAssert(coldIsolation.Authority.AdmittedNativeLoadRequests == 1 && coldIsolation.Authority.AdmittedNativeWriteRequests == writes &&
                    CreateHash(coldIsolation.Source.FolderName) == source.Manual.Sha256, "one load, " + writes + " writes, the save unchanged");
            });
        }

        private JObject PublicFiles()
        {
            var files = new JObject();
            foreach (var path in Directory.GetFileSystemEntries(coldIsolation.Authority.Root)) files[Path.GetFileName(path)] = CreateHash(path) ?? "folder";
            return files;
        }

        private void PublicSelect(UnitEntityData unit) => SelectionManager.Instance.SelectUnit(unit.View, true, true, false);

        private void PublicClick(UnitEntityData rider, BlueprintAbility ability, UnitEntityData target)
        {
            if (!Sprint5Fixture.Click(nativeControls, rider, ability, target)) throw new InvalidOperationException("The native click was refused: " + ability.name + ".");
        }

        // Will, the third save: cast as the ability's own button does, with its native action.
        private static UnitUseAbility PublicCast(UnitDescriptor paw)
        {
            var parent = PublicWard(paw);
            var cast = new UnitUseAbility(new AbilityData(parent.Data, parent.Blueprint.GetComponent<AbilityVariants>().Variants[2]), new TargetWrapper(paw.Unit));
            paw.Unit.Commands.Run(cast);
            return cast;
        }

        private static bool PublicLent(UnitDescriptor unit) => unit.ActivatableAbilities.Enumerable.Any(fact => fact.Blueprint.AssetGuid == CavalierBlueprintIds.Guid("Order.Paw.Ward.Toggle"));

        private static JArray PublicWards(Game game) => new JArray(PublicUnits(game).SelectMany(unit => unit.Descriptor.Buffs.Enumerable.Where(buff => buff.Blueprint.GetComponent<CavalierDangerWard>() != null)
            .Select(buff => unit.UniqueId + ":" + buff.Blueprint.name)).ToArray());

        private bool PublicMounted(UnitDescriptor rider) => relationship.World.Registry.FindActive(rider.Unit)?.Boundary.State == RelationshipState.Mounted;

        private void PublicRemovalSteps(Game game, CavalierClassService service, UnitDescriptor sword, UnitDescriptor paw, JToken into)
        {
            var graph = service.Graph;
            var main = game.Player.MainCharacter.Value.Descriptor;
            UnitUseAbility cast = null;
            var frames = 0;
            Func<JArray> memories = () => new JArray(PublicUnits(game).Where(unit => unit.Descriptor.UISettings != null).Select(unit => (object)new JArray(unit.UniqueId, CavalierPublicSteps.Memory(unit.Descriptor))).ToArray());
            Func<JObject> check = () => new JObject { ["accepted"] = removal.Begin(), ["state"] = removal.State.ToString(), ["status"] = removal.Status, ["references"] = new JArray(removal.LastAssessment.PermanentReferences.ToArray()) };

            // A ward on an ally who is no Cavalier: the toggle it lends stands on his action bar, and the bar may keep the slot after the ward.
            Then("cast", () => {
                game.IsPaused = false;
                cast = PublicCast(paw);
            });
            Then("toggle lent", () => { into["cast"] = cast.Result + "/" + cast.IsActed; return cast.IsFinished && PublicLent(main); }, 30);
            Then("select main", () => { into["wards"] = PublicWards(game); PublicSelect(main.Unit); });
            Then("toggle on the bar", () => (into["barWithWard"] = CavalierPublicSteps.Bar(main)).Any(), 15);
            // The pair mounts, through the native ability, so the refusal below can be seen to leave it alone.
            Then("mount", () => PublicClick(sword.Unit, nativeControls.MountAbility, sword.Pet));
            Then("mounted", () => PublicMounted(sword) && sword.Unit.Commands.Empty, 30);
            Then("ward ends", () => { game.IsPaused = false; return !PublicWards(game).Any() && !PublicLent(main); }, 120);
            Then("refusal", () => {
                into["barAfterWard"] = CavalierPublicSteps.Bar(main);
                var files = PublicFiles();
                var refusal = check();
                into["refusal"] = refusal;
                refusal["mounted"] = PublicMounted(sword);
                refusal["filesBefore"] = files;
                refusal["filesAfter"] = PublicFiles();
                ColdAssert(!refusal.Value<bool>("accepted") && refusal["references"].Any() && PublicMounted(sword), "refused, still mounted");
                PublicClick(sword.Unit, nativeControls.DismountAbility, sword.Unit);
            });
            Then("dismounted", () => !PublicMounted(sword) && sword.Unit.Commands.Empty, 30);

            // An open level that took the class holds the switch-off up; canceled, it does not.
            Then("experience", () => PublicRaise(game, sword, 2, (JObject)into));
            PublicOpenLevel(game, () => sword);
            Then("open level", () => {
                game.UI.CharacterBuildController.SetClass(graph.Class);
                var level = new JObject { ["pending"] = CavalierLevelSessions.Pending(), ["switchedOff"] = Main.InvokeRegisteredToggleForAutomation(false),
                    ["setting"] = UnityModManager.FindMod("KingmakerMountedCombat").Enabled, ["offered"] = service.PrivatelyPublished };
                into["openLevel"] = level;
                PublicCloseBuilder();
                level["pendingAfterCancel"] = CavalierLevelSessions.Pending();
                level["levelAfterCancel"] = sword.Progression.CharacterLevel;
                ColdAssert(level.Value<bool>("pending") && !level.Value<bool>("switchedOff") && level.Value<bool>("offered"), "the open level holds the switch-off up");
            });

            // Both are retrained with the game's own rebuild (Player.RespecCompanion, without the trainer's price and day); no choice of the mod is taken again.
            foreach (var unit in new[] { sword, paw })
            {
                Sprint8Build build = null;
                string pet = null;
                Then("retrain", () => {
                    pet = unit.Pet.UniqueId;
                    build = new Sprint8Build(logger) { Race = unit.Progression.Race, ClassFor = _ => graph.Fighter, Name = unit.CharacterName, AvoidOption = feature => CreateFaultingForeignOption(feature) || MountedRemovalPreparation.IsRegistered(feature) };
                    into["retrained" + unit.Progression.Race.RaceId] = build.Levels;
                    build.StartRespec(unit);
                });
                Then("rebuild", () => !build.CommitBuilderLevel(), 20);
                Then("companion gone", () => unit.Pet == null && PublicUnits(game).All(other => other.UniqueId != pet), 20);
                // The bar still shows what is gone until the character is selected once, as the refusal tells the player.
                Then("select", () => PublicSelect(unit.Unit));
                Then("bar drawn", () => ++frames % 30 == 0, 20);
            }
            Then("select main again", () => PublicSelect(main.Unit));
            Then("nothing left", () => { into["left"] = removal.Assess().Summary; return removal.LastAssessment.Safe; }, 60);

            // Accepted: one new save of the preparation's own name, admitted only now and only once.
            Then("acceptance", () => {
                into["sword"] = CavalierPublicSteps.Identity(sword, graph);
                into["paw"] = CavalierPublicSteps.Identity(paw, graph);
                ColdAssert(new[] { sword, paw }.All(unit => unit.Progression.GetClassLevel(graph.Class) == 0 && unit.Progression.CharacterLevel == 2), "both are retrained");
                into["memoryBefore"] = memories();
                coldIsolation.Authority.ReserveCavalierSpentManual(request.CavalierCold.Manual, game.SaveManager.FindUnusedSaveNumber(SaveInfo.SaveType.Manual));
                into["acceptance"] = check();
            });
            Then("cleanup save", () => { into["writing"] = removal.PendingDiagnostics; return removal.State != RemovalPreparationState.Saving && !NativePersistenceIsolation.HasPendingWrites; }, 150);
            Then("cleanup read", () => {
                into["memoryAfter"] = memories();
                var saved = game.SaveManager.SingleOrDefault(save => save.FileName == CavalierPublic.CleanupLeaf);
                into["cleanup"] = new JObject { ["state"] = removal.State.ToString(), ["status"] = removal.Status, ["hits"] = new JArray(removal.CleanupReferenceHits.ToArray()), ["members"] = removal.CleanupScannedMembers, ["checkedSha256"] = removal.CleanupSaveSha256,
                    ["fileName"] = saved?.FileName, ["internalName"] = saved?.Name, ["gameId"] = saved?.GameId, ["gameName"] = saved?.GameName, ["area"] = saved?.Area?.AssetGuidThreadSafe,
                    ["sha256"] = CreateHash(saved?.FolderName), ["length"] = saved == null ? 0 : new FileInfo(saved.FolderName).Length };
                ColdAssert(saved != null && removal.State == RemovalPreparationState.Ready && removal.CleanupReferenceHits.Count == 0, "one clean save");
            });
            Then("switch off", () => into["switchedOff"] = Main.InvokeRegisteredToggleForAutomation(false));
        }
    }
}
