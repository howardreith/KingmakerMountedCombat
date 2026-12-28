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
        // The story hub, a plain area this fixture's save can be sent to without an autosave. The carried pair gets off under a roof there, if there is one to ride to.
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
            if (selection.Transfer != "none") bearBoarCold["coveredBefore"] = BearBoarCovered(mount, out _);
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
                bearBoarCold["dismount"] = dismount;
                if (selection.Transfer == "carry")
                {
                    var covered = BearBoarCovered(mount, out var goal);
                    bearBoarCold["covered"] = covered;
                    if (goal != null)
                    {
                        var ride = new JObject();
                        covered["ride"] = ride;
                        yield return PlanWalk(rider, goal.Value, ride);
                    }
                }
                yield return PlanDismount(rider, dismount);
                var place = SetDownPlace.Last;
                if (place != null) dismount["place"] = new JObject { ["found"] = StrikeXYZ(place.Found), ["surface"] = place.Surface, ["chosen"] = StrikeXYZ(place.Chosen), ["beside"] = StrikeXYZ(place.Beside), ["corrected"] = place.Corrected };
            }
            yield return PlanWait(() => PlanControlsSettled() && rider.Commands.Empty && mount.Commands.Empty, 30, "the settled pair on foot");
            yield return PlanFrames(10);
            if (selection.Transfer != "none") yield return BearBoarGround(rider, mount);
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

        // The places the mount can walk to, up to 25 m off, that have something at least 2.5 m over them and over most of what lies 2 m around them. The nearest
        // one is the goal of a ride.
        private static JObject BearBoarCovered(UnitEntityData mount, out Vector3? goal)
        {
            Func<Vector3, float> over = point => Kingmaker.Utility.GeometryUtils.ProjectToGround(point).y - point.y;
            var from = ObstacleAnalyzer.GetNearestNode(mount.Position).node;
            var near = new List<Vector3>(); var nodes = 0;
            foreach (var graph in AstarPath.active.graphs.Where(graph => graph != null))
                graph.GetNodes(node =>
                {
                    nodes++;
                    if (node.Walkable && from != null && node.Area == from.Area && BannerDistance((Vector3)node.position, mount.Position) <= 25f) near.Add((Vector3)node.position);
                    return true;
                });
            var covered = near.Where(point => over(point) >= 2.5f).ToArray();
            var goals = covered.Where(point => Enumerable.Range(0, 8).Count(turn => over(PlanOnSurface(point + Quaternion.Euler(0f, turn * 45f, 0f) * Vector3.forward * 2f)) >= 2.5f) >= 6)
                .OrderBy(point => BannerDistance(point, mount.Position)).ToArray();
            goal = goals.Length == 0 ? (Vector3?)null : goals[0];
            return new JObject { ["nodes"] = nodes, ["near"] = near.Count, ["covered"] = covered.Length, ["goals"] = goals.Length, ["goal"] = goal == null ? null : StrikeXYZ(goal.Value), ["roof"] = goal == null ? (double?)null : Math.Round(over(goal.Value), 3) };
        }

        // Where the rider was set down after the ride, and where one ordinary walk of a few metres around the mount takes it: the heights of the unit and of its
        // drawn body beside that of the walking surface under them and of the mount. The arrival's place lies under a roof.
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
                .Where(point => BannerDistance(ObstacleAnalyzer.TraceAlongNavmesh(mount.Position, point), point) < .05f)
                .OrderByDescending(point => BannerDistance(point, rider.Position)).Cast<Vector3?>().FirstOrDefault();
            if (goal == null) throw new InvalidOperationException("No free place to walk to around the mount");
            var walk = new UnitMoveTo(PlanOnSurface(goal.Value), .3f) { CreatedByPlayer = true };
            rider.Commands.Run(walk);
            yield return PlanWait(() => walk.IsFinished && rider.Commands.Empty, 30, "the walk of the rider on foot");
            yield return PlanFrames(10);
            read("walked");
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
