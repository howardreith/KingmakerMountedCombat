using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // Bear and Boar (lab-only): scenario bearboar-cold. A fresh process loads the Manual that its one plan run wrote with the step save
    // (RuntimeAutomationHost.BearBoarSave.cs), through the ordinary isolated cold load (RuntimeAutomationHost.CavalierIsolatedCold.cs):
    // one read-only leaf in the run's own root, one load, no write. After the ordinary cold assertions it waits until the product's
    // restoration has settled and records the pair; lets the declared game time pass and records it again; orders the ordinary Dismount
    // if the pair is still mounted and records the rider on foot. No hire, no retraining, no hostile, no injected fact. Each record is
    // the pair's state (BearBoarPair) and the seat observation of the plans (PlanSeat: PlanSeatRow with the whole rig, and its renders).
    internal sealed partial class RuntimeAutomationHost
    {
        private bool BearBoarReload => request?.Scenario == RuntimeRequest.BearBoarColdScenario;
        private readonly JObject bearBoarCold = new JObject();

        // The cold run's custody, before every resumption: the one-load authority held and bound, the loaded plan exact, saves in the root.
        private void BearBoarCustody(Game game)
        {
            var a = coldIsolation.Authority;
            if (game.CutsceneLock || !coldIsolation.RuntimeAuthorityHeld || !saveAuthorization.IsExactPersistenceScope(a) || !NativePersistenceIsolation.IsExactAuthority(a) ||
                !a.MatchesLoadedIsolatedCampaignColdPlan(request.CavalierCold.Manual.FileName, request.CavalierCold.Manual.Sha256, game.Player.GameId) ||
                game.SaveManager.SavePath != a.Root) throw new InvalidOperationException("Bear and Boar cold custody");
        }

        private IEnumerator BearBoarColdRun(Game game) => PlanFlatten(BearBoarColdSteps(game), () => BearBoarCustody(game));

        // Nothing of the load or of the product's restoration is under way any more.
        private bool BearBoarSettled() => !IsLoadingProcessActive() && persistence.ControlPlacementSettled && !persistence.CombatRestorationPending &&
            !persistence.AreaTransitionPending && PlanControlsSettled();

        private JObject BearBoarRestoration() => new JObject { ["phase"] = persistence.ArchiveRestorePhase, ["semanticRestores"] = persistence.SemanticRestoreCount,
            ["presentationRestores"] = persistence.PresentationRestoreCount, ["nativeLoadFailures"] = persistence.NativeLoadFailureCount,
            ["nativeLoadFailure"] = persistence.NativeLoadFailure, ["loadInFlight"] = persistence.LoadInFlight };

        private IEnumerator BearBoarColdSteps(Game game)
        {
            var selection = request.BearBoarCold;
            coldEvidence["bearBoarCold"] = bearBoarCold;
            bearBoarCold["producer"] = request.CavalierCold.ProducerRunId;
            bearBoarCold["expect"] = selection.Expect;
            bearBoarCold["waitSeconds"] = selection.WaitSeconds;
            bearBoarCold["riderId"] = selection.RiderId;
            bearBoarCold["mountId"] = selection.MountId;
            bearBoarCold["profileId"] = selection.ProfileId;
            // The serialized game clock (the save header's native GameSaveTime) and the clock the load arrived with.
            bearBoarCold["savedGameSeconds"] = coldIsolation.Source.GameSaveTime.TotalSeconds;
            bearBoarCold["loadedGameSeconds"] = Math.Round(game.TimeController.GameTime.TotalSeconds, 3);
            // The loaded pause is recorded; the run itself is unpaused, and its finish returns what it found.
            bearBoarCold["loadedPaused"] = game.IsPaused;
            coldPause = game.IsPaused;
            game.IsPaused = false;

            var units = game.State.Units.Concat(game.Player.CrossSceneState.AllEntityData.OfType<UnitEntityData>()).Where(unit => unit != null).Distinct().ToArray();
            var rider = units.FirstOrDefault(unit => unit.UniqueId == selection.RiderId);
            var mount = units.FirstOrDefault(unit => unit.UniqueId == selection.MountId);
            bearBoarCold["riderFound"] = rider != null;
            bearBoarCold["mountFound"] = mount != null;
            if (rider == null || mount == null) throw new InvalidOperationException("The saved rider or its mount is not in the loaded world");
            // The seat observation names its rows and renders by the plan's unit names; nothing else of a plan run exists here.
            planUnits["rider"] = rider; planNames[rider] = "rider";
            planUnits["riderMount"] = mount; planNames[mount] = "riderMount";

            var started = elapsedSeconds;
            var quiet = 0;
            yield return PlanWait(() => { quiet = BearBoarSettled() ? quiet + 1 : 0; return quiet >= 30; }, 60, "the settled restoration");
            bearBoarCold["settleSeconds"] = Math.Round(elapsedSeconds - started, 2);
            bearBoarCold["restoration"] = BearBoarRestoration();

            var first = new JObject();
            bearBoarCold["first"] = first;
            yield return BearBoarLook(game, rider, mount, "cold-first-rig", first);

            // Game time, not real time: only that lets a timed effect run out.
            var since = game.TimeController.GameTime.TotalSeconds;
            yield return PlanWait(() => game.TimeController.GameTime.TotalSeconds - since >= selection.WaitSeconds, selection.WaitSeconds + 40, "the game time after the load");
            bearBoarCold["waitedGameSeconds"] = Math.Round(game.TimeController.GameTime.TotalSeconds - since, 3);
            var later = new JObject();
            bearBoarCold["later"] = later;
            yield return BearBoarLook(game, rider, mount, "cold-later-rig", later);

            // The ordinary Dismount control, only for a pair that is still mounted.
            var ordered = PlanMounted(rider);
            bearBoarCold["dismountOrdered"] = ordered;
            if (ordered)
            {
                var dismount = new JObject();
                bearBoarCold["dismount"] = dismount;
                yield return PlanDismount(rider, dismount);
            }
            yield return PlanWait(() => PlanControlsSettled() && rider.Commands.Empty && mount.Commands.Empty, 30, "the settled pair on foot");
            yield return PlanFrames(10);
            bearBoarCold["final"] = new JObject { ["state"] = BearBoarPair(game, rider, mount), ["row"] = PlanSeatRow(rider, false) };
            bearBoarCold["restorationAfter"] = BearBoarRestoration();
            bearBoarCold["controls"] = ChallengeControlCounters();
            bearBoarCold["finished"] = true;
        }

        // One record: the pair's state, then the plans' own seat observation with its renders.
        private IEnumerator BearBoarLook(Game game, UnitEntityData rider, UnitEntityData mount, string label, JObject into)
        {
            into["state"] = BearBoarPair(game, rider, mount);
            yield return PlanSeat(label, new[] { rider }, into);
            into["stateAfterRenders"] = BearBoarPair(game, rider, mount);
        }
    }
}
