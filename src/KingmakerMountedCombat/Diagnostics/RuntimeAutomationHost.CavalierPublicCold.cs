using System;
using System.IO;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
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
        private int PublicColdAssertions => request.Scenario == CavalierPublic.Cold ? 8 : request.Scenario == CavalierPublic.Older || request.Scenario == CavalierPublic.CompareCold ? 6 : 11;

        private static UnitEntityData[] PublicUnits(Game game) => game.State.Units.Concat(game.Player.CrossSceneState.AllEntityData.OfType<UnitEntityData>()).Where(unit => unit?.Descriptor != null).Distinct().ToArray();

        private void PublicColdSteps(Game game, CavalierClassService service)
        {
            var graph = service.Graph;
            var source = request.CavalierCold;
            var units = PublicUnits(game);
            publicEvidence["world"] = PublicWorld(game);
            PublicParty(source.OwnerId, source.PawOwnerId);
            if (request.Scenario == CavalierPublic.CompareCold)
            {
                PublicRoster();
                RecordComparison(game, "settled");
                var start = elapsedSeconds;
                Then("quiet comparison", () => elapsedSeconds - start >= 3, 10);
                Then("later", () => RecordComparison(game, "later"));
                Then("final", () => {
                    RecordComparison(game, "final");
                    PublicAssert(!game.Player.IsInCombat && !game.IsPaused, "the non-Cavalier party stayed out of combat");
                });
            }
            else if (request.Scenario == CavalierPublic.Older)
            {
                var found = MountedRemovalPreparation.FindPermanentReferences(game, horseCompanion);
                publicEvidence["older"] = new JObject { ["units"] = units.Length, ["unitIds"] = new JArray(units.Select(unit => unit.UniqueId).OrderBy(id => id, StringComparer.Ordinal).ToArray()), ["party"] = new JArray(game.Player.PartyCharacters.Select(unit => unit.Value?.UniqueId).ToArray()), ["references"] = new JArray(found.ToArray()),
                    ["main"] = CreateControlFacts(game.Player.MainCharacter.Value.Descriptor) };
                PublicAssert(units.Length != 0 && found.Count == 0, "the older campaign holds nothing of the mod");
            }
            else
            {
                JObject swordRow = new JObject(), pawRow = new JObject();
                publicEvidence["sword"] = swordRow;
                publicEvidence["paw"] = pawRow;
                var sword = units.Single(unit => unit.UniqueId == source.OwnerId).Descriptor;
                var paw = units.Single(unit => unit.UniqueId == source.PawOwnerId).Descriptor;
                PublicAssert(PublicPair(sword, graph, swordRow, "loaded", 1, horseCompanion.HorseUnit, 2) && sword.Pet.UniqueId == source.PetId, "the human and Horse are back");
                PublicAssert(PublicPair(paw, graph, pawRow, "loaded", 2, horseCompanion.RidingDogUnit, 3) && paw.Pet.UniqueId == source.PawPetId, "the halfling and Riding Dog are back");
                PublicQuietLevels();
                if (request.Scenario == CavalierPublic.Removal) PublicRemovalSteps(game, service, sword, paw, publicEvidence["removal"] = new JObject());
                else
                {
                    Then("human 2", () => {
                        PublicRaise(game, sword, 2, swordRow);
                        PublicBuild(graph, sword.Progression.Race, sword.CharacterName, CavalierOrder.Sword, swordRow).CommitOwnLevel(sword);
                    });
                    Then("Horse", () => PublicSettled(sword, horseCompanion.HorseUpgrade, swordRow), 20);
                    Then("world read", () => publicEvidence["worldAdvanced"] = PublicWorld(game));
                    Then("human read", () => PublicAssert(PublicPair(sword, graph, swordRow, "advanced", 2, horseCompanion.HorseUnit, 3) && sword.Pet.UniqueId == source.PetId, "Cavalier 2, the Horse"));
                }
            }
            // PUB-COLD looks at the native window first (PublicColdDone).
            if (request.Scenario != CavalierPublic.Cold) PublicColdClose(game, service);
        }

        private void PublicColdClose(Game game, CavalierClassService service)
        {
            Then("close", () => {
                PublicClosed(service);
                var writes = request.Scenario == CavalierPublic.Removal ? 1 : 0;
                publicEvidence["files"] = PublicFiles();
                PublicAssert(coldIsolation.Authority.AdmittedNativeLoadRequests == 1 && coldIsolation.Authority.AdmittedNativeWriteRequests == writes &&
                    CreateHash(coldIsolation.Source.FolderName) == request.CavalierCold.Manual.Sha256, "one load, " + writes + " writes, the save unchanged");
            });
            // The window leaves the screen a little later than it closes.
            if (publicRows != null) Then("ordinary play", () => game.CurrentMode == Kingmaker.GameModes.GameModeType.Default, 10);
        }

        // The hire's next level in the native window comes last. A window that opens blank is reported as not proved and does not take the load
        // back, which was judged before it; one that does not close again fails the run.
        private bool PublicColdDone(Game game, CavalierClassService service)
        {
            if (request.Scenario != CavalierPublic.Cold || publicClosed) return PublicStepped();
            if (publicRows == null)
            {
                if (!PublicStepped()) return false;
                createHired = PublicUnits(game).Single(unit => unit.UniqueId == request.CavalierCold.OwnerId).Descriptor;
                PublicRowsSteps(service, game, publicRows = new JObject(), 3);
            }
            try { if (!PublicStepped()) return false; }
            catch (Exception exception)
            {
                publicSteps.Clear();
                publicStepSince = -1;
                publicRows["problem"] = publicEvidence["step"] + ": " + exception.GetType().Name + ": " + exception.Message;
            }
            publicClosed = true;
            PublicColdClose(game, service);
            return false;
        }

        // The native menu loads the save in a callback a few frames later (MainMenu.LoadGame); the run asks once more right there.
        private void PublicLoad(Game game)
        {
            PublicMay("the load");
            publicLoadPending = true;
            game.UI.MainMenu.EnterGame(() => {
                try { PublicMay("the loaded world"); game.LoadGameFromMainMenu(coldIsolation.Source); }
                catch (Exception exception) { coldFailures.Add("Native load: " + exception.GetType().Name + ": " + exception.Message); }
                finally { publicLoadPending = false; }
            });
        }

        // What retraining costs a player is read and reported, never judged; a part that cannot be read costs the run nothing.
        private static JObject PublicBelongings(Game game, UnitDescriptor sword, UnitDescriptor paw)
        {
            try
            {
                return new JObject { ["sword"] = CavalierPublicSteps.Belongings(sword), ["paw"] = CavalierPublicSteps.Belongings(paw), ["money"] = game.Player.Money, ["days"] = game.TimeController.GameTime.TotalDays,
                    ["pets"] = new JArray(new[] { sword.Pet, paw.Pet }.Where(pet => pet != null).Select(pet => (object)new JObject { ["id"] = pet.UniqueId, ["name"] = pet.CharacterName, ["has"] = CavalierPublicSteps.Belongings(pet.Descriptor) }).ToArray()) };
            }
            catch (Exception exception) { return new JObject { ["problem"] = exception.GetType().Name + ": " + exception.Message }; }
        }

        private static bool PublicBarFilling() => Kingmaker.UI.SettingsUI.SettingsRoot.Instance.AutofillActionbarSlots.CurrentValue;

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

        // The ward is for the caster and his allies; who else stands on this map is the map's business, but no one hostile or indifferent has it.
        private static JArray PublicWardedNoAlly(Game game, UnitDescriptor caster) => new JArray(PublicUnits(game).Where(unit => !ReferenceEquals(unit, caster.Unit) && !caster.Unit.IsAlly(unit) &&
            unit.Descriptor.Buffs.Enumerable.Any(buff => buff.Blueprint.GetComponent<CavalierDangerWard>() != null)).Select(unit => unit.UniqueId).ToArray());

        // What the manager's own checkbox does: it writes its setting first and asks the mod after that. It saves the setting at exit, so the run
        // puts it back in the same step.
        private static JObject PublicSwitchOff()
        {
            var entry = UnityModManager.FindMod("KingmakerMountedCombat");
            var seen = new JObject { ["activeBefore"] = entry.Active, ["settingBefore"] = entry.Enabled };
            try
            {
                entry.Enabled = false;
                entry.Active = false;
                seen["active"] = entry.Active;
                seen["setting"] = entry.Enabled;
            }
            finally { entry.Enabled = true; }
            return seen;
        }

        private bool PublicMounted(UnitDescriptor rider) => relationship.World.Registry.FindActive(rider.Unit)?.Boundary.State == RelationshipState.Mounted;

        // Every suit on the two merchants' tables, and what the campaign remembers of them.
        private static JObject PublicTables(Game game) => new JObject
        {
            ["stand"] = new JArray(new[] { BardingTable, SquareTable }.SelectMany(table => game.Player.SharedVendorTables.GetTable(PlanBlueprint<Kingmaker.Blueprints.Items.BlueprintSharedVendorTable>(table)).Items
                .Where(item => BardingOwn(item.Blueprint)).Select(item => table + " has " + item.Blueprint.AssetGuid + "x" + item.Count)).OrderBy(line => line, StringComparer.Ordinal).ToArray()),
            ["remembered"] = new JArray(BardingMerchantMemory.Record(game.Player.SharedVendorTables).OrderBy(line => line, StringComparer.Ordinal).ToArray())
        };

        // Barding, review R2: the campaign meets both merchants' tables with the mod's suits on them. A suit in the bags stops the preparation by its name; sold back it does not, and the
        // suits on the tables are no reason at all. The clean save is written with them there, and the game without the mod loads it in the run after this one.
        private void PublicBardingSteps(Game game, JToken into, Func<JObject> check)
        {
            UnitEntityData trader = null; JObject barding = null;
            Then("barding", () => {
                if (BardingBlueprints.Retained.Count == 0 || !BardingOffer.Open) { into["barding"] = "not offered"; return; }
                into["barding"] = barding = new JObject { ["tables"] = PublicTables(game) };
                var suit = PlanBlueprint<Kingmaker.Blueprints.Items.Armors.BlueprintItemArmor>(BardingBlueprintIds.Guid("Leather")); var money = game.Player.Money; if (money < suit.Cost) game.Player.GainMoney(suit.Cost - money);
                trader = game.EntityCreator.SpawnUnit(PlanBlueprint<BlueprintUnit>(BardingTrader), game.Player.MainCharacter.Value.Position + UnityEngine.Vector3.right * 2f, UnityEngine.Quaternion.identity, game.State.LoadedAreaState.MainState);
                try
                {
                barding["moneyBefore"] = game.Player.Money;
                game.Vendor.BeginTrading(trader);
                try { game.Vendor.AddForBuy(trader.VendorInventory.Items.Single(item => ReferenceEquals(item.Blueprint, suit)), 1); game.Vendor.Deal(); } finally { game.Vendor.EndTraiding(); }
                barding["moneyBought"] = game.Player.Money; barding["bags"] = new JArray(game.Player.Inventory.Items.Where(item => BardingOwn(item.Blueprint)).Select(item => (object)(item.Blueprint.AssetGuid + "x" + item.Count)).ToArray());
                var files = PublicFiles(); barding["refusal"] = check(); barding["refusal"]["filesBefore"] = files; barding["refusal"]["filesAfter"] = PublicFiles();
                game.Vendor.BeginTrading(trader);
                try { game.Vendor.AddForSell(game.Player.Inventory.Items.Single(item => ReferenceEquals(item.Blueprint, suit)), 1); game.Vendor.Deal(); } finally { game.Vendor.EndTraiding(); }
                barding["moneySold"] = game.Player.Money; barding["bagsAfter"] = game.Player.Inventory.Items.Count(item => BardingOwn(item.Blueprint)); barding["tablesSold"] = PublicTables(game);
                }
                finally { trader.Destroy(); }
            });
            Then("trader gone", () => trader == null || !trader.IsInState, 10);
        }

        private void PublicRemovalSteps(Game game, CavalierClassService service, UnitDescriptor sword, UnitDescriptor paw, JToken into)
        {
            var graph = service.Graph;
            var main = game.Player.MainCharacter.Value.Descriptor;
            UnitUseAbility cast = null;
            var frames = 0;
            Func<JArray> memories = () => new JArray(PublicUnits(game).Where(unit => unit.Descriptor.UISettings != null).Select(unit => (object)new JArray(unit.UniqueId, CavalierPublicSteps.Memory(unit.Descriptor))).ToArray());
            Func<JObject> check = () => new JObject { ["accepted"] = removal.Begin(), ["state"] = removal.State.ToString(), ["status"] = removal.Status, ["references"] = new JArray(removal.LastAssessment.PermanentReferences.ToArray()),
                ["reasons"] = new JArray(removal.LastAssessment.Reasons.ToArray()), ["worldReasons"] = new JArray(RemovalReadinessPolicy.WorldReasons(removal.LastAssessment.World).ToArray()) };
            into["registered"] = new JArray(MountedRemovalPreparation.RegisteredBlueprintGuids);
            into["toggleTitle"] = MountedRemovalPreparation.Title((BlueprintUnitFact)ResourcesLibrary.TryGetBlueprint(CavalierBlueprintIds.Guid("Order.Paw.Ward.Toggle")));

            // A ward on an ally who is no Cavalier: the toggle it lends stands on his action bar, and the bar may keep the slot after the ward.
            Then("cast", () => {
                ResumePlay();
                into["cast"] = new JObject { ["caster"] = paw.Unit.UniqueId, ["poolsBefore"] = CavalierPublicSteps.Identity(paw, graph)["pools"] };
                cast = PublicCast(paw);
            });
            Then("toggle lent", () => {
                into["cast"]["result"] = cast.Result.ToString();
                into["cast"]["acted"] = cast.IsActed;
                into["cast"]["executor"] = cast.Executor?.UniqueId;
                into["cast"]["ability"] = cast.Spell?.Blueprint.name;
                into["cast"]["abilityId"] = cast.Spell?.Blueprint.AssetGuid;
                return cast.IsFinished && PublicLent(main);
            }, 30);
            Then("select main", () => { into["wards"] = PublicWards(game); into["wardedNoAlly"] = PublicWardedNoAlly(game, paw); into["worldWithWard"] = PublicWorld(game); into["cast"]["poolsAfter"] = CavalierPublicSteps.Identity(paw, graph)["pools"]; PublicSelect(main.Unit); });
            // A player may have the automatic filling off, or no free slot: then nothing is shown about a kept slot, and the record says why.
            Then("toggle on the bar", () => {
                if ((into["barWithWard"] = CavalierPublicSteps.Bar(main)).Any()) return true;
                into["barFilling"] = PublicBarFilling();
                return elapsedSeconds - publicStepSince > 10;
            }, 15);
            // The pair mounts, through the native ability, so the refusal below can be seen to leave it alone.
            Then("mount", () => PublicClick(sword.Unit, nativeControls.MountAbility, sword.Pet));
            Then("mounted", () => PublicMounted(sword) && sword.Unit.Commands.Empty, 30);
            Then("ward ends", () => { ResumePlay(); return !PublicWards(game).Any() && !PublicLent(main); }, 120);
            Then("world ready", () => { removal.Assess(); into["notReady"] = new JArray(RemovalReadinessPolicy.WorldReasons(removal.LastAssessment.World).ToArray()); return !into["notReady"].Any(); }, 30);
            Then("refusal", () => {
                into["barAfterWard"] = CavalierPublicSteps.Bar(main);
                var files = PublicFiles();
                var refusal = check();
                into["refusal"] = refusal;
                refusal["mounted"] = PublicMounted(sword);
                refusal["world"] = PublicWorld(game);
                refusal["filesBefore"] = files;
                refusal["filesAfter"] = PublicFiles();
                PublicAssert(!refusal.Value<bool>("accepted") && refusal["references"].Any() && !refusal["worldReasons"].Any() && PublicMounted(sword), "refused, still mounted");
                PublicClick(sword.Unit, nativeControls.DismountAbility, sword.Unit);
            });
            Then("dismounted", () => !PublicMounted(sword) && sword.Unit.Commands.Empty, 30);

            Then("controls", () => into["controls"] = ChallengeControlCounters());

            // An open level that took the class holds the switch-off up; canceled, it does not.
            Then("experience", () => PublicRaise(game, sword, 2, (JObject)into));
            PublicOpenLevel(game, () => sword);
            Then("open level", () => {
                game.UI.CharacterBuildController.SetClass(graph.Class);
                var level = new JObject { ["pending"] = CavalierLevelSessions.Pending(), ["switchOff"] = PublicSwitchOff(), ["offered"] = service.PrivatelyPublished };
                into["openLevel"] = level;
                PublicCloseBuilder();
                level["pendingAfterCancel"] = CavalierLevelSessions.Pending();
                level["levelAfterCancel"] = sword.Progression.CharacterLevel;
                PublicAssert(level.Value<bool>("pending") && level["switchOff"].Value<bool>("active") && level["switchOff"].Value<bool>("setting") && level.Value<bool>("offered"), "the open level holds the switch-off up");
            });

            // Both are retrained with the game's own rebuild (Player.RespecCompanion, without the trainer's price and day); no choice of the mod is taken again.
            Then("belongings", () => { into["belongingsBefore"] = PublicBelongings(game, sword, paw); into["memoryAtFirst"] = memories(); });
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
            PublicBardingSteps(game, into, check);
            Then("nothing left", () => { into["left"] = removal.Assess().Summary; return removal.LastAssessment.Safe; }, 60);

            // Accepted: one new save of the preparation's own name, admitted only now and only once.
            Then("acceptance", () => {
                into["belongingsAfter"] = PublicBelongings(game, sword, paw);
                into["sword"] = CavalierPublicSteps.Identity(sword, graph);
                into["paw"] = CavalierPublicSteps.Identity(paw, graph);
                PublicAssert(new[] { sword, paw }.All(unit => unit.Progression.GetClassLevel(graph.Class) == 0 && unit.Progression.CharacterLevel == 2), "both are retrained");
                into["memoryBefore"] = memories();
                PublicMay("the cleanup save");
                coldIsolation.Authority.ReserveCavalierSpentManual(request.CavalierCold.Manual, game.SaveManager.FindUnusedSaveNumber(SaveInfo.SaveType.Manual));
                into["worldRetrained"] = PublicWorld(game);
                into["acceptance"] = check();
            });
            Then("cleanup save", () => { into["writing"] = removal.PendingDiagnostics; return removal.State != RemovalPreparationState.Saving && !NativePersistenceIsolation.HasPendingWrites; }, 150);
            Then("cleanup read", () => {
                into["memoryAfter"] = memories();
                var saved = game.SaveManager.SingleOrDefault(save => save.FileName == CavalierPublic.CleanupLeaf);
                into["cleanup"] = new JObject { ["state"] = removal.State.ToString(), ["status"] = removal.Status, ["hits"] = new JArray(removal.CleanupReferenceHits.ToArray()), ["members"] = removal.CleanupScannedMembers, ["checkedSha256"] = removal.CleanupSaveSha256,
                    ["fileName"] = saved?.FileName, ["internalName"] = saved?.Name, ["gameId"] = saved?.GameId, ["gameName"] = saved?.GameName, ["area"] = saved?.Area?.AssetGuidThreadSafe,
                    ["sha256"] = CreateHash(saved?.FolderName), ["length"] = saved == null ? 0 : new FileInfo(saved.FolderName).Length };
                PublicAssert(saved != null && removal.State == RemovalPreparationState.Ready && removal.CleanupReferenceHits.Count == 0, "one clean save");
                // The goods go back on the tables of the running game once the clean save is written.
                if (into["barding"] is JObject barding) barding["tablesAfter"] = PublicTables(game);
            });
            // The manager asks a mod that is switched off for no more frames, so it is switched on again at once; the run needs its last ones.
            Then("switch off", () => {
                publicOffer.Close();
                var off = PublicSwitchOff();
                into["switchOff"] = off;
                off["offered"] = service.PrivatelyPublished;
                var entry = UnityModManager.FindMod("KingmakerMountedCombat");
                entry.Active = true;
                off["activeAgain"] = entry.Active;
            });
        }
    }
}
