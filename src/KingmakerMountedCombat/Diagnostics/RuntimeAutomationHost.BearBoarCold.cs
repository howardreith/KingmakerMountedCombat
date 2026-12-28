using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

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
        // The story hub, a plain area this fixture's save can be sent to without an autosave. Only the run that declares it (BearBoarColdSelection.Roof) puts a roof over the pair there.
        private const string BearBoarEntry = "104849f5f7ea36748aeeb036551047a9", BearBoarArrival = "fd1b6fa9f788ca24e86bd922a10da080";
        private const string BearBoarGrowth = "3fca5d38053677044a7ffd9a872d3a0a";
        private bool bearBoarTravelling;

        // The cold run's custody, before every resumption: the one-load authority held and bound, the loaded plan exact, saves in the root.
        private void BearBoarCustody(Game game)
        {
            var a = coldIsolation.Authority;
            if (game.CutsceneLock && !bearBoarTravelling || !coldIsolation.RuntimeAuthorityHeld || !saveAuthorization.IsExactPersistenceScope(a) || !NativePersistenceIsolation.IsExactAuthority(a) ||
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

            bearBoarCold["transferMode"] = selection.Transfer;
            if (selection.Transfer != "none") yield return BearBoarTransfer(game, rider, mount, selection.Transfer == "expire");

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
                bearBoarCold["dismount"] = dismount; dismount["rider"] = rider.UniqueId;
                GameObject roof = null;
                try
                {
                    if (selection.Roof) { roof = BearBoarRoof(mount.Position, out var made); bearBoarCold["roof"] = made; yield return PlanFrames(5); }
                    var before = SetDownPlace.Last;
                    yield return PlanDismount(rider, dismount);
                    var place = SetDownPlace.Last;
                    if (place != null && !ReferenceEquals(place, before))
                        dismount["place"] = new JObject
                        {
                            ["unit"] = place.Unit, ["found"] = StrikeXYZ(place.Found), ["floor"] = place.Floor, ["surfaces"] = place.Surfaces == null ? null : new JArray(place.Surfaces),
                            ["chosen"] = StrikeXYZ(place.Chosen), ["beside"] = StrikeXYZ(place.Beside), ["corrected"] = place.Corrected
                        };
                    if (roof != null) yield return BearBoarGround(rider, mount);
                }
                finally { if (roof != null) UnityEngine.Object.Destroy(roof); }
            }
            yield return PlanWait(() => PlanControlsSettled() && rider.Commands.Empty && mount.Commands.Empty, 30, "the settled pair on foot");
            yield return PlanFrames(10);
            bearBoarCold["final"] = new JObject { ["state"] = BearBoarPair(game, rider, mount), ["row"] = PlanSeatRow(rider, false) };
            bearBoarCold["restorationAfter"] = BearBoarRestoration();
            bearBoarCold["controls"] = ChallengeControlCounters();
            bearBoarCold["finished"] = true;
        }

        // One area change by the game's own call, asking for no autosave (the run may write nothing). With expire, the mount's timed
        // growth is made to run out after the pair was suspended and before it arrives: the clock is advanced by the game's own method
        // and the mount's effects are ticked once. That is a forced case for the arrival's own size check; a local area change takes no
        // game time, so play reaches it only by longer journeys.
        private IEnumerator BearBoarTransfer(Game game, UnitEntityData rider, UnitEntityData mount, bool expire)
        {
            var row = new JObject();
            bearBoarCold["transfer"] = row;
            var enter = ResourcesLibrary.TryGetBlueprint<BlueprintAreaEnterPoint>(BearBoarEntry);
            if (enter?.Area == null || enter.Area.AssetGuid != BearBoarArrival || enter.Area.IsCapital || enter.Area == game.CurrentlyLoadedArea || !PlanMounted(rider) ||
                persistence.AreaSuspensionCount != 0 || persistence.AreaResumeCount != 0 || persistence.AreaTransitionPending)
                throw new InvalidOperationException("The declared area change is not available to a mounted pair");
            row["from"] = game.CurrentlyLoadedArea.AssetGuid; row["entry"] = BearBoarEntry; row["autoSave"] = AutoSaveMode.None.ToString();
            row["gameSecondsBefore"] = Math.Round(game.TimeController.GameTime.TotalSeconds, 3);
            bearBoarTravelling = true;
            game.LoadArea(enter, AutoSaveMode.None);
            if (expire)
            {
                yield return PlanWait(() => persistence.AreaSuspensionCount == 1 && persistence.AreaTransitionPending || persistence.AreaResumeCount != 0, 60, "the suspended pair");
                if (persistence.AreaResumeCount != 0) throw new InvalidOperationException("The pair arrived before its growth could run out");
                var growth = mount.Descriptor.Buffs.Enumerable.Single(buff => buff.Blueprint.AssetGuid == BearBoarGrowth);
                var step = growth.TimeLeft + TimeSpan.FromSeconds(1);
                row["forced"] = new JObject { ["advancedSeconds"] = Math.Round(step.TotalSeconds, 3), ["sizeBefore"] = mount.Descriptor.State.Size.ToString() };
                game.AdvanceGameTime(step);
                mount.Descriptor.Buffs.Tick();
                row["forced"]["sizeAfter"] = mount.Descriptor.State.Size.ToString();
            }
            var quiet = 0;
            yield return PlanWait(() =>
            {
                quiet = game.CurrentlyLoadedArea == enter.Area && game.CurrentMode == GameModeType.Default && !game.CutsceneLock && BearBoarSettled() ? quiet + 1 : 0;
                return quiet >= 30;
            }, 120, "the settled arrival");
            bearBoarTravelling = false;
            row["area"] = game.CurrentlyLoadedArea.AssetGuid;
            row["gameSecondsAfter"] = Math.Round(game.TimeController.GameTime.TotalSeconds, 3);
            row["suspensions"] = persistence.AreaSuspensionCount; row["resumes"] = persistence.AreaResumeCount; row["retiredPairs"] = persistence.AreaRetiredPairCount; row["failedPairs"] = persistence.FailedAreaPairCount;
            row["loads"] = coldIsolation.Authority.AdmittedNativeLoadRequests; row["writes"] = coldIsolation.Authority.AdmittedNativeWriteRequests;
            // A pair whose views were not ready on arrival is put back a little later by the retained route, counted there.
            row["retainedRestores"] = persistence.RetainedRestoreCount; row["viewDeferrals"] = persistence.ArrivalViewDeferralCount;
            row["sameUnits"] = game.State.Units.Concat(game.Player.CrossSceneState.AllEntityData.OfType<UnitEntityData>()).Distinct().Count(unit => ReferenceEquals(unit, rider) || ReferenceEquals(unit, mount)) == 2;
        }

        // A forced case: the arrival's hall has nothing overhead, so the run puts a slab over the pair, 12 m by 12 m and 5 m up, unseen but solid to the game's own
        // search for the ground (layer 8). It is gone again after the walk.
        private static GameObject BearBoarRoof(Vector3 over, out JObject made)
        {
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            // If the run is broken off without its own cleanup, gone after two minutes of game time (not while the game is paused).
            UnityEngine.Object.Destroy(roof, 120f);
            roof.name = "KMC test roof"; roof.layer = 8; roof.GetComponent<Renderer>().enabled = false;
            roof.transform.localScale = new Vector3(12f, .4f, 12f); roof.transform.position = over + Vector3.up * 5f;
            made = new JObject { ["forced"] = true, ["over"] = StrikeXYZ(over), ["top"] = Math.Round(over.y + 5.2f, 4), ["bottom"] = Math.Round(over.y + 4.8f, 4) };
            return roof;
        }

        // Where the rider was set down after the ride, and where one ordinary walk of a few metres around the mount takes it: the heights of the unit and of its
        // drawn body beside that of the walking surface under them and of the mount.
        private IEnumerator BearBoarGround(UnitEntityData rider, UnitEntityData mount)
        {
            var rows = new JArray();
            bearBoarCold["ground"] = rows;
            Action<string> read = when =>
            {
                var surface = new Vector3(rider.Position.x, mount.Position.y, rider.Position.z);
                rows.Add(new JObject { ["when"] = when, ["rider"] = StrikeXYZ(rider.Position), ["drawn"] = StrikeXYZ(rider.View.transform.position), ["mount"] = StrikeXYZ(mount.Position), ["surface"] = Math.Round(PlanOnSurface(surface).y, 4) });
            };
            read("set down");
            var goal = Enumerable.Range(0, 24).Select(turn => mount.Position + Quaternion.Euler(0f, turn * 15f, 0f) * Vector3.forward * 3.5f)
                .Where(point => BannerDistance(ObstacleAnalyzer.TraceAlongNavmesh(mount.Position, point), point) < .05f && BannerDistance(ObstacleAnalyzer.TraceAlongNavmesh(rider.Position, point), point) < .05f)
                .OrderByDescending(point => BannerDistance(point, rider.Position)).Cast<Vector3?>().FirstOrDefault();
            if (goal == null) throw new InvalidOperationException("No free place to walk to around the mount");
            var walk = new UnitMoveTo(PlanOnSurface(goal.Value), .3f) { CreatedByPlayer = true };
            rider.Commands.Run(walk);
            yield return PlanWait(() => walk.IsFinished && rider.Commands.Empty, 30, "the walk of the rider on foot");
            yield return PlanFrames(10);
            read("walked");
            rows[1]["goal"] = StrikeXYZ(goal.Value); rows[1]["result"] = walk.Result.ToString();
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
