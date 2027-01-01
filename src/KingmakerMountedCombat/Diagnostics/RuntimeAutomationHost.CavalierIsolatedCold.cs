using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.UnitLogic;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // Cavalier native milestone (2026-12-13): the cold reload of the isolated campaign a cavalier-isolated-create run produced. In a
    // fresh process, at the empty main menu, the run isolates its saves in its own root holding only an ordinary copy of that run's
    // verified Manual (IsolatedCampaignColdIsolation), loads it through the native main-menu load (the production persistence path),
    // and compares the stable identities the create run recorded: the campaign, the main actor (the control), the Cavalier owner (one
    // Cavalier 1 of the Sword with the Horse bond and its order skill) and its one KMC Horse (same id, master and 2 HD). The Cavalier
    // stays hidden: nothing is published, and the native class list does not hold it. One load, no write.
    internal sealed partial class RuntimeAutomationHost
    {
        internal static bool IsCavalierIsolatedColdScenario(string scenario) => RuntimeRequest.IsCavalierIsolatedColdScenario(scenario);
        private bool SpentReload => request.Scenario == RuntimeRequest.CavalierChallengeReloadScenario;
        private int ColdExpectedAssertions => CavalierPublic.IsCold(request.Scenario) ? PublicColdAssertions : SpentReload || ChargeReload ? 8 : 7;
        private int coldStage;
        private IsolatedCampaignColdIsolation coldIsolation;
        private readonly JObject coldEvidence = new JObject();
        private readonly List<string> coldFailures = new List<string>();
        private int coldPasses;
        private bool coldFinished;
        private double coldStageStarted;
        private int coldStableFrames;
        private readonly JArray chargeLoadFrames = new JArray();
        private CavalierChargeEffects.ArmorInspection armorProbe;

        private void OpenArmorProbe()
        {
            var a = new CavalierChargeEffects.ArmorInspection();
            if (System.Threading.Interlocked.CompareExchange(ref CavalierChargeEffects.Inspecting, a, null) != null)
                throw new InvalidOperationException("AC observation occupied");
            armorProbe = a;
            chargeCold["watchFrom"] = UnityEngine.Time.frameCount;
            coldEvidence["chargeCold"] = chargeCold;
        }

        private void CloseArmorProbe()
        {
            var a = armorProbe;
            if (a == null) return;
            armorProbe = null;
            if (!ReferenceEquals(System.Threading.Interlocked.CompareExchange(ref CavalierChargeEffects.Inspecting, null, a), a))
                throw new InvalidOperationException("AC observation lost");
            var receipt = new JObject { ["observed"] = a.Root != null, ["through"] = UnityEngine.Time.frameCount };
            chargeCold["activation"] = receipt;
            if (a.Root == null) return;
            receipt["guard"] = a.Guard;
            receipt["stock"] = a.Applies;
            receipt["buff"] = StrikeId(a.Root);
            receipt["rider"] = a.Rider?.UniqueId;
            receipt["child"] = (a.Child as Kingmaker.Blueprints.BlueprintScriptableObject)?.AssetGuid;
            receipt["parent"] = (a.Parent as Kingmaker.Blueprints.BlueprintScriptableObject)?.AssetGuid;
            receipt["graph"] = (a.Graph as Kingmaker.Blueprints.BlueprintScriptableObject)?.AssetGuid;
            receipt["progression"] = a.Progression;
            receipt["level"] = a.Level;
            receipt["active"] = a.Active;
            receipt["feature"] = StrikeId(a.Learned);
            receipt["childOwner"] = a.ChildOwner?.UniqueId;
            receipt["parentOwner"] = a.ParentOwner?.UniqueId;
            receipt["childCaster"] = a.ChildCaster?.UniqueId;
            receipt["parentCaster"] = a.ParentCaster?.UniqueId;
        }

        // IsPaused starts a native Pause mode. It cannot hold a Default-mode observation open.
        // Keep the same 30-frame barrier on corrected experiments and sample the unmodified clock.
        private bool ObserveChargeLoad(Game game)
        {
            if (chargeCold["loadFrames"] == null)
            {
                if (coldEvidence["chargeCold"] == null) coldEvidence["chargeCold"] = chargeCold;
                chargeCold["loadFrames"] = chargeLoadFrames;
                chargeCold["producer"] = request.CavalierCold.ProducerRunId;
            }
            var loader = LoadingProcess.Instance;
            bool idle = loader != null && !loader.IsLoadingInProcess;
            var area = idle ? game.CurrentlyLoadedArea : null;
            var main = area != null ? game.Player?.MainCharacter.Value : null;
            bool cutscene = game.CutsceneLock;
            var mode = game.CurrentMode;
            bool paused = game.IsPaused;
            var frame = UnityEngine.Time.frameCount;
            var state = new JObject { ["frame"] = frame, ["idle"] = idle, ["mode"] = mode.ToString(),
                ["paused"] = paused, ["cutscene"] = cutscene, ["area"] = area != null, ["main"] = main != null };
            if (!idle || area == null || main == null || mode != Kingmaker.GameModes.GameModeType.Default ||
                cutscene || paused)
            {
                coldEvidence["lastBlocked"] = state;
                if (chargeLoadFrames.Count > 0) chargeCold["interrupted"] = frame;
                chargeLoadFrames.Clear();
                return false;
            }
            if (chargeLoadFrames.Count != 0 && frame != (int)chargeLoadFrames.Last["frame"] + 1)
            {
                chargeCold["interrupted"] = frame - 1;
                chargeLoadFrames.Clear();
                coldStableFrames = 0;
            }
            state["ticks"] = game.TimeController.GameTime.Ticks;
            chargeLoadFrames.Add(state);
            bool inspect = armorProbe != null;
            if (chargeLoadFrames.Count == 1 || inspect)
            {
                var actor = game.Player.PartyCharacters.Select(x => x.Value).SingleOrDefault(u => u?.UniqueId == request.CavalierCold.OwnerId);
                if (inspect) state["rider"] = actor?.UniqueId;
                if (chargeLoadFrames.Count != 1 && (actor == null || chargeCold["firstRider"] != null)) return true;
                var first = new JObject { ["frame"] = frame, ["ticks"] = state["ticks"] };
                if (chargeCold["firstEligible"] == null) chargeCold["firstEligible"] = first;
                first["rider"] = actor?.UniqueId;
                if (actor != null)
                {
                    var root = StrikeBuff(actor);
                    first["end"] = root?.EndTime.Ticks;
                    first["standard"] = actor.CombatState.Cooldown.StandardAction;
                    first["armor"] = StrikeArmorFacts(actor);
                    if (inspect && chargeCold["firstRider"] == null) chargeCold["firstRider"] = first.DeepClone();
                }
                if (chargeLoadFrames.Count == 1) chargeCold["streakStart"] = first.DeepClone();
            }
            return true;
        }

        private void ColdAssert(bool condition, string text)
        {
            if (condition) coldPasses++; else coldFailures.Add(text);
            logger.Info("Cavalier isolated cold " + (condition ? "PASS " : "FAIL ") + text);
        }

        private void UpdateCavalierIsolatedCold()
        {
            if (coldFinished) return;
            var service = CavalierClass;
            var game = Game.Instance;
            var source = request.CavalierCold;
            // An ending that waits for the plan's one save: only the finish is called any more.
            if (OnlyFinish) { FinishCavalierIsolatedCold(); return; }
            try
            {
                if (CavalierDialogShown()) { coldFailures.Add("An unexpected native dialog is shown at stage " + coldStage + "."); }
                if (ReloadPaidMarks && !PlanHeld()) coldFailures.Add("The active encounter lost its read-only transaction.");
                if (PassageReload && !PlanHeld()) coldFailures.Add("The active party lost its read-only transaction.");
                if (RecoveryReload && !PlanHeld()) coldFailures.Add("The active recovery load lost its read-only transaction.");
                if (coldFailures.Count != 0) { FinishCavalierIsolatedCold(); return; }
                if (!PublicStands(service, coldFailures)) { FinishCavalierIsolatedCold(); return; }
                switch (coldStage)
                {
                    case 0:
                        if (service == null) { coldFailures.Add("No Cavalier class service is bound to the runtime host."); return; }
                        if (service.State == CavalierClassState.Pending || horseCompanion.State == HorseCompanionBlueprintState.Pending) return;
                        if (service.State != CavalierClassState.Registered || horseCompanion.State != HorseCompanionBlueprintState.Registered)
                        { coldFailures.Add("The Cavalier or Horse service is not registered: " + service.State + " / " + horseCompanion.State); return; }
                        // A lab run on a Cavalier whose patches are not all in place would measure something else.
                        if (CavalierPatchPolicy.Problem is string unfit) { coldFailures.Add("The Cavalier is unavailable: " + unfit + "."); return; }
                        if (!PublicBegin(coldFailures) || !CreateMenuIdle(game)) return;
                        PublicMay("the isolation");
                        coldIsolation = new IsolatedCampaignColdIsolation(request, saveAuthorization);
                        coldStage = 1; coldStageStarted = elapsedSeconds;
                        return;
                    case 1:
                        PublicMay("the isolation");
                        if (!coldIsolation.TryPrepare()) return;
                        coldEvidence["isolation"] = new JObject { ["root"] = coldIsolation.Authority.Root, ["savePath"] = game.SaveManager.SavePath,
                            ["runtimeBound"] = saveAuthorization.IsExactPersistenceScope(coldIsolation.Authority), ["nativeBound"] = NativePersistenceIsolation.IsExactAuthority(coldIsolation.Authority) };
                        ColdAssert(game.SaveManager.SavePath == coldIsolation.Authority.Root && saveAuthorization.IsExactPersistenceScope(coldIsolation.Authority) &&
                            NativePersistenceIsolation.IsExactAuthority(coldIsolation.Authority), "every save is redirected to the run's own root holding only the copied Manual");
                        coldStage = 2; coldStageStarted = elapsedSeconds;
                        return;
                    case 2:
                        if (!CreateMenuIdle(game)) { coldFailures.Add("The idle main menu was lost before the native load."); return; }
                        if (CavalierPublic.IsCold(request.Scenario) && !PublicOffered(service, coldEvidence))
                        {
                            if (elapsedSeconds - coldStageStarted > 20.0) coldFailures.Add("The class was not offered within 20 seconds.");
                            return;
                        }
                        coldStage = 3; coldStageStarted = elapsedSeconds;
                        if (ChargeReload && RuntimeRequest.ObserveOrigin(request.RunId)) OpenArmorProbe();
                        if (PartyReload) { coldEvidence["party"] = party; if (!ReloadPaidMarks || ReloadQuietMarks) PartyPeace(true); }
                        if (request.Scenario == CavalierPublic.CompareCold) PartyPeace(true);
                        if (ReloadPaidMarks) PaidLoadBoundary(game, loaded: false);
                        if (BearBoarReload) BearBoarAdmit(game);
                        if (ClosingReload) ClosingLend();
                        if (BearBoarLapses) BearBoarListen();
                        if (CavalierPublic.IsCold(request.Scenario)) PublicLoad(game); else game.UI.MainMenu.LoadGame(coldIsolation.Source);
                        return;
                    case 3:
                        // The world, an idle loader and an ordinary Default state held for 30 frames (the toolbar and pets settle first).
                        bool observeClock = ChargeReload && RuntimeRequest.UnpausedChargeLoad(request.RunId);
                        if (BearBoarReload) BearBoarWatchLoad(game);
                        if (observeClock ? !ObserveChargeLoad(game) : publicLoadPending ||
                            LoadingProcess.Instance == null || LoadingProcess.Instance.IsLoadingInProcess || game.CurrentlyLoadedArea == null || game.Player?.MainCharacter.Value == null ||
                            game.CurrentMode != Kingmaker.GameModes.GameModeType.Default || game.CutsceneLock)
                        {
                            coldStableFrames = 0;
                            if (elapsedSeconds - coldStageStarted > 240.0) coldFailures.Add("The native load did not reach a settled ordinary state.");
                            return;
                        }
                        if (ReloadPaidMarks) PaidLoadBoundary(game, loaded: true);
                        PartyColdFirst(game, service.Graph);
                        if (ReloadPaidMarks) PaidColdLive(game);
                        if (request.Scenario == CavalierPublic.CompareCold && publicEvidence["first"] == null)
                        {
                            RecordComparison(game, "first");
                            coldPause = game.IsPaused;
                            game.IsPaused = false;
                        }
                        if (ChargeReload && !observeClock && !coldPause.HasValue)
                        {
                            coldPause = game.IsPaused;
                            if (!game.IsPaused) game.IsPaused = true;
                        }
                        if (observeClock && elapsedSeconds - coldStageStarted > 240.0)
                            throw new InvalidOperationException("Charge load window");
                        if (++coldStableFrames < 30) return;
                        // The observation array is attached before the first update, including on timeout.
                        var main = game.Player.MainCharacter.Value;
                        coldEvidence["world"] = new JObject { ["gameId"] = game.Player.GameId, ["area"] = game.CurrentlyLoadedArea.AssetGuidThreadSafe, ["mainActor"] = main.UniqueId };
                        ColdAssert(game.Player.GameId == source.Manual.GameId && main.UniqueId == source.MainId && game.CurrentlyLoadedArea.AssetGuidThreadSafe == source.Manual.Area,
                            "the native load restores the created campaign, its area and its main actor (the control)");
                        if (CavalierPublic.IsCold(request.Scenario))
                        {
                            PublicColdSteps(game, service);
                            coldStage = 7;
                            return;
                        }
                        CloseArmorProbe();
                        VerifyColdPair(service, game);
                        if (ChargeReload && coldFailures.Count == 0 && coldPasses == 7)
                        {
                            StartChargeCold(game, service.Graph);
                            return;
                        }
                        if (PartyReload && coldFailures.Count == 0 && coldPasses == ColdExpectedAssertions)
                        {
                            partyCold = PartyColdRun(game, service.Graph);
                            coldStage = 6;
                            return;
                        }
                        // Bear and Boar: the loaded pair is observed, waited on and dismounted (RuntimeAutomationHost.BearBoarCold.cs).
                        if (BearBoarReload && coldFailures.Count == 0 && coldPasses == ColdExpectedAssertions)
                        {
                            partyCold = BearBoarColdRun(game);
                            coldStage = 6;
                            return;
                        }
                        if (RuntimeRequest.IsCavalierCombatScenario(request.Scenario) && coldFailures.Count == 0 && coldPasses == ColdExpectedAssertions)
                        {
                            StartChallengeFixture(game, service.Graph);
                            return;
                        }
                        FinishCavalierIsolatedCold();
                        return;
                    case 5:
                        AdvanceChargeCold(game, service.Graph);
                        return;
                    case 7:
                        if (PublicColdDone(game, service)) FinishCavalierIsolatedCold();
                        return;
                    case 6:
                        if (partyCold.MoveNext()) return;
                        FinishCavalierIsolatedCold();
                        return;
                    case 4:
                        UpdateChallengeFixture(game, service.Graph);
                        return;
                }
            }
            catch (Exception exception)
            {
                coldFailures.Add("Cavalier isolated cold fault at stage " + coldStage + ": " + exception.GetType().Name + ": " + exception.Message);
                FinishCavalierIsolatedCold();
            }
        }

        private void VerifyColdPair(CavalierClassService service, Game game)
        {
            var source = request.CavalierCold;
            var graph = service.Graph;
            var units = game.State.Units.Concat(game.Player.CrossSceneState.AllEntityData.OfType<UnitEntityData>()).Distinct().ToArray();
            var owner = units.FirstOrDefault(unit => unit.UniqueId == source.OwnerId);
            var facts = owner == null ? null : Sprint8Facts.Owner(horseCompanion, owner.Descriptor);
            coldEvidence["owner"] = facts;
            var progression = owner?.Descriptor.Progression;
            var orders = progression == null ? new string[0] : graph.Orders.Where(pair => progression.Features.HasFact(pair.Value)).Select(pair => pair.Key.ToString()).ToArray();
            var religion = owner?.Descriptor.Stats.GetStat(StatType.SkillLoreReligion) as ModifiableValueSkill;
            coldEvidence["orders"] = new JArray(orders);
            var level = ChargeReload ? 3 : SpentReload ? 5 : 1;
            ColdAssert(progression != null && progression.CharacterLevel == level && progression.GetClassLevel(graph.Class) == level && progression.Classes.Count == 1 &&
                progression.Race?.RaceId == Kingmaker.Blueprints.Race.Human, "the saved owner reloads as a human with exactly Cavalier " + level);
            ColdAssert(orders.Length == 1 && orders[0] == CavalierOrder.Sword.ToString() && religion != null && (bool)religion.ClassSkill && progression.Features.HasFact(graph.BondHorse),
                "the saved owner keeps exactly the Order of the Sword, its class skill and the Horse bond");
            var pet = owner?.Descriptor.Pet;
            coldEvidence["pet"] = pet == null ? null : Sprint8Facts.Pet(horseCompanion, pet);
            // Observed only (the final reader compares it with the producer's observation before the save).
            coldEvidence["benefits"] = owner == null ? new JArray() : CavalierBenefitObservation.Observe(owner.Descriptor);
            ColdAssert(pet != null && pet.UniqueId == source.PetId && pet.Blueprint == horseCompanion.HorseUnit && pet.Descriptor.Master.Value == owner &&
                facts.Value<int>("ownedPets") == 1 && facts.Value<int>("rank") == level &&
                (SpentReload || ChargeReload ? pet.Descriptor.Progression.CharacterLevel > 2 : pet.Descriptor.Progression.CharacterLevel == 2),
                "the same one KMC Horse reloads with its own master and native progression");
            if (SpentReload)
            {
                var after = owner == null ? null : ObserveChallenge(owner.Descriptor, graph);
                var nativeMarks = units.Where(u => u?.Descriptor != null).Sum(u => u.Descriptor.Buffs.Enumerable.Count(b => ReferenceEquals(b.Blueprint, graph.ChallengeMark)));
                coldEvidence["spentReload"] = new JObject { ["challenge"] = after, ["nativeMarks"] = nativeMarks,
                    ["sessionMarks"] = CavalierChallengeService.Current.Count,
                    ["control"] = CreateControlFacts(game.Player.MainCharacter.Value.Descriptor),
                    ["inputSha256"] = CreateHash(coldIsolation.Source.FolderName), ["producerRunId"] = source.ProducerRunId };
                ColdAssert(after != null && (bool)after["feature"] && (int)after["featureCount"] == 1 &&
                    (int)after["abilities"] == 1 && (int)after["resourceMax"] == 2 && (int)after["resourceLeft"] == 1 &&
                    (int)after["marks"] == 0 && CavalierChallengeService.Current.Count == 0 &&
                    nativeMarks == 0 &&
                    (string)coldEvidence["spentReload"]["inputSha256"] == source.Manual.Sha256,
                    "the same spent use reloads from the pinned checkpoint, without an active mark or session entry");
            }
            ColdAssert(!service.PrivatelyPublished && !BlueprintRoot.Instance.Progression.CharacterClasses.Contains(graph.Class),
                "the Cavalier stays hidden after the reload (nothing published, not in the native class list)");
            ColdAssert(coldIsolation.Authority.AdmittedNativeLoadRequests == 1 && coldIsolation.Authority.AdmittedNativeWriteRequests == 0,
                "exactly one native load and no write");
        }

        private void FinishCavalierIsolatedCold()
        {
            if (coldFinished || SavesDraining(CavalierClass, coldFailures, coldEvidence)) return;
            planSaving = false;
            // The party run's own finally blocks (the turn-based preferences) run before anything is restored.
            try { (partyCold as IDisposable)?.Dispose(); partyCold = null; }
            catch (Exception error) { coldFailures.Add("Party cleanup: " + error.Message); }
            // A recovery load that ended before its steps has the log of its load still open.
            try { if (RecoveryReload && planLog != null) PlanRecoveryBack(); }
            catch (Exception error) { coldFailures.Add("Recovery cleanup: " + error.Message); }
            try { if (ClosingReload) ClosingReturn(); else ClosingUnwitness(); }
            catch (Exception error) { coldFailures.Add("Turn mode: " + error.Message); }
            try { CloseArmorProbe(); }
            catch (Exception error) { coldFailures.Add(error.Message); }
            try { if (WaitForChallengeTargetCleanup()) return; }
            catch (Exception exception) { coldFailures.Add("Challenge target cleanup: " + exception); }
            foreach (var held in heldReturns) coldFailures.Add(held.Key + " was not returned: the run was stopped");
            if (heldLevel != null) coldFailures.Add("The native builder of an interrupted hire or retraining was not closed");
            try { SettleChallengeFixture(); }
            catch (Exception exception) { coldFailures.Add("Challenge fixture cleanup: " + exception); }
            PartyPeace(false);
            PublicFinish(CavalierClass, coldFailures, coldEvidence);
            if (coldPause == true) Game.Instance.IsPaused = true; else if (coldPause == false) ResumePlay();
            coldFinished = true;
            coldEvidence["controlOwners"] = CaptureControlOwners();
            coldEvidence["assertionPassCount"] = coldPasses;
            coldEvidence["assertionFailCount"] = coldFailures.Count;
            coldEvidence["errors"] = new JArray(coldFailures);
            coldEvidence["stage"] = coldStage;
            var passed = coldFailures.Count == 0 && coldPasses == ColdExpectedAssertions;
            Complete(passed ? "PASS" : "FAIL", passed ? new string[0] : coldFailures.Count != 0 ? coldFailures.ToArray() : new[] { "Not every isolated-cold assertion ran." });
        }
    }
}
