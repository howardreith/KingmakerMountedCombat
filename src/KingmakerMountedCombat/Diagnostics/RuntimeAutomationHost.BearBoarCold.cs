using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
            // A recovery load goes on to play: it stands under the launcher's revocable launch phase from before the load to the end of its cleanup.
            if (RecoveryReload)
            {
                if (!PlanHeld()) throw new InvalidOperationException("The recovery load lost its launch phase or transaction lock");
                RecoveryColdIdentity(game);
            }
            if (game.CutsceneLock && !bearBoarTravelling || !coldIsolation.RuntimeAuthorityHeld || !saveAuthorization.IsExactPersistenceScope(a) || !NativePersistenceIsolation.IsExactAuthority(a) ||
                !a.MatchesLoadedIsolatedCampaignColdPlan(request.CavalierCold.Manual.FileName, request.CavalierCold.Manual.Sha256, game.Player.GameId) ||
                game.SaveManager.SavePath != a.Root) throw new InvalidOperationException("Bear and Boar cold custody");
        }

        // Before the one load: the launcher still holds this launch, and the root is this run's own, made for this producer, pair and build.
        private void BearBoarAdmit(Game game)
        {
            var evidence = new DirectoryInfo(Path.GetFullPath(request.EvidenceRoot));
            if (evidence.Name != request.RunId || evidence.Parent?.Name != "runtime-evidence" || !LockStillHeld(evidence.FullName)) throw new InvalidOperationException("Bear and Boar cold run without its transaction lock");
            // A list, or a group asked for whole, reads as its JSON text.
            Func<string, Func<string, string>> read = path =>
            {
                if (!File.Exists(path)) return null;
                var record = JObject.Parse(File.ReadAllText(path));
                return name => { var value = record.SelectToken(name); return value is JContainer ? value.ToString(Newtonsoft.Json.Formatting.None) : (string)value; };
            };
            int pid; using (var process = System.Diagnostics.Process.GetCurrentProcess()) pid = process.Id;
            var refusal = BearBoarColdCustody.Refusal(request, coldIsolation.Authority.Root, read(Path.Combine(Directory.GetParent(coldIsolation.Authority.Root).FullName, "owner.json")),
                read(Path.Combine(evidence.Parent.Parent.FullName, "runtime-state", "run-transactions", request.RunId + ".json")), read(Path.Combine(evidence.FullName, "runtime-request.json")),
                read(Path.Combine(evidence.FullName, "orchestration.json")), pid);
            if (refusal != null) throw new InvalidOperationException("Bear and Boar cold custody before the load: " + refusal);
            if (RecoveryReload) RecoveryColdOpen();
            bearBoarCold["admitted"] = true;
        }

        // The most either has shown as spent and the fewest reactions left, once a frame. The first watch begins in the first frame after the product gave
        // both their saved state back, before the shared loader has waited for anything, and ends with the first order; the second runs from there to the
        // end. A cost that runs off again between two records is seen here.
        private readonly Dictionary<UnitEntityData, JObject> bearBoarSpent = new Dictionary<UnitEntityData, JObject>();
        private int bearBoarSpentFrame = -1, bearBoarUnrestored = -1, bearBoarMissed;
        private JObject bearBoarWatched;
        private void BearBoarWatchFrom(string name, UnitEntityData rider, UnitEntityData mount)
        {
            // unrestored: the last frame in which nothing had been given back yet; missed: frames after that without one of the two. until and gap: the last
            // frame looked at and the most frames between two looks.
            bearBoarSpent.Clear(); var spent = new JObject { ["from"] = Time.frameCount, ["until"] = Time.frameCount, ["gap"] = 0, ["unrestored"] = bearBoarUnrestored, ["missed"] = bearBoarMissed,
                ["semanticRestores"] = persistence.SemanticRestoreCount }; bearBoarCold[name] = bearBoarWatched = spent;
            foreach (var pair in new[] { new KeyValuePair<string, UnitEntityData>("rider", rider), new KeyValuePair<string, UnitEntityData>("mount", mount) })
            {
                var row = BearBoarWatchRow(pair.Value);
                spent[pair.Key] = row; bearBoarSpent[pair.Value] = row;
            }
            bearBoarSpentFrame = -1; if (BearBoarLapses) BearBoarWatchParty(); BearBoarWatch();
        }

        // Every place the product itself takes a saved unit from, so that none is ready for it and not yet for the watch.
        private static UnitEntityData[] BearBoarSavedUnits()
        {
            var game = Game.Instance;
            return (game.State?.Units ?? Enumerable.Empty<UnitEntityData>()).Concat(game.Player?.CrossSceneState?.AllEntityData.OfType<UnitEntityData>() ?? Enumerable.Empty<UnitEntityData>())
                .Concat(game.Player?.AllCharacters ?? Enumerable.Empty<UnitEntityData>()).Where(unit => unit != null).Distinct().ToArray();
        }

        // Called from every frame of the shared wait for the loaded world.
        private void BearBoarWatchLoad(Game game)
        {
            if (ClosingReload) ClosingWatchLoad(game);
            if (bearBoarSpent.Count != 0)
            {
                BearBoarWatch();
                if (BearBoarLapses) BearBoarLapse(bearBoarSpent.Keys.First(unit => unit.UniqueId == request.BearBoarCold.RiderId), bearBoarSpent.Keys.First(unit => unit.UniqueId == request.BearBoarCold.MountId));
                return;
            }
            if (persistence.SemanticRestoreCount == 0) { bearBoarUnrestored = Time.frameCount; return; }
            var units = BearBoarSavedUnits();
            var rider = units.FirstOrDefault(unit => unit.UniqueId == request.BearBoarCold.RiderId); var mount = units.FirstOrDefault(unit => unit.UniqueId == request.BearBoarCold.MountId);
            if (rider == null || mount == null) { bearBoarMissed++; return; }
            BearBoarWatchFrom("spent", rider, mount);
            if (BearBoarLapses) BearBoarLapse(rider, mount);
        }

        // "first" and "at": what it owed when the watch found it, and the game's clock then; "reactions" and "mostReactions": the fewest and the most it had since.
        private static JObject BearBoarWatchRow(UnitEntityData unit)
        {
            var c = unit.CombatState.Cooldown; var left = unit.CombatState.AttackOfOpportunityCount;
            return new JObject { ["id"] = unit.UniqueId, ["most"] = new JArray(0.0, 0.0, 0.0, 0.0), ["reactions"] = left, ["looks"] = 0, ["mostReactions"] = left, ["at"] = Math.Round(Game.Instance.TimeController.GameTime.TotalSeconds, 3),
                ["first"] = new JArray(new[] { c.StandardAction, c.MoveAction, c.SwiftAction, c.AttackOfOpportunity }.Select(value => (object)Math.Round(value, 3)).ToArray()) };
        }

        private void BearBoarWatch()
        {
            if (bearBoarSpent.Count == 0 && RuntimeRequest.RecoverySave(request.RunId)) return;   // nobody rode at that save: nothing is given back and nothing watched
            if (Time.frameCount == bearBoarSpentFrame) return;
            bearBoarSpentFrame = Time.frameCount;
            bearBoarWatched["gap"] = Math.Max((int)bearBoarWatched["gap"], Time.frameCount - (int)bearBoarWatched["until"]); bearBoarWatched["until"] = Time.frameCount;
            foreach (var row in bearBoarSpent)
            {
                var c = row.Key.CombatState.Cooldown; var seen = new[] { c.StandardAction, c.MoveAction, c.SwiftAction, c.AttackOfOpportunity }; var most = (JArray)row.Value["most"];
                for (var i = 0; i < 4; i++) if (Math.Round(seen[i], 3) > (double)most[i]) most[i] = Math.Round(seen[i], 3);
                if (row.Key.CombatState.AttackOfOpportunityCount > (int)row.Value["mostReactions"]) row.Value["mostReactions"] = row.Key.CombatState.AttackOfOpportunityCount;
                if (row.Key.CombatState.AttackOfOpportunityCount < (int)row.Value["reactions"]) row.Value["reactions"] = row.Key.CombatState.AttackOfOpportunityCount;
                row.Value["looks"] = (int)row.Value["looks"] + 1;
            }
        }

        private IEnumerator BearBoarColdRun(Game game) => PlanFlatten(BearBoarColdSteps(game), () => { BearBoarCustody(game); planPolicy?.VerifyEffective(); BearBoarWatch(); });

        // Nothing of the load or of the product's restoration is under way any more.
        private bool BearBoarSettled() => !IsLoadingProcessActive() && persistence.ControlPlacementSettled && !persistence.CombatRestorationPending &&
            !persistence.AreaTransitionPending && PlanControlsSettled();

        private JObject BearBoarRestoration() => new JObject { ["phase"] = persistence.ArchiveRestorePhase, ["semanticRestores"] = persistence.SemanticRestoreCount,
            ["presentationRestores"] = persistence.PresentationRestoreCount, ["nativeLoadFailures"] = persistence.NativeLoadFailureCount,
            ["nativeLoadFailure"] = persistence.NativeLoadFailure, ["loadInFlight"] = persistence.LoadInFlight };

        private IEnumerator BearBoarColdSteps(Game game)
        {
            var selection = request.BearBoarCold;
            // A recovery load has its record there since before the load; a second assignment would put a copy in its place.
            if (bearBoarCold.Parent == null) coldEvidence["bearBoarCold"] = bearBoarCold;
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
            BearBoarRoute(rider, mount);
            // The seat observation names its rows and renders by the plan's unit names; nothing else of a plan run exists here.
            planUnits["rider"] = rider; planNames[rider] = "rider";
            planUnits["riderMount"] = mount; planNames[mount] = "riderMount";

            if (RuntimeRequest.RecoverySave(request.RunId)) { yield return RecoveryColdSteps(game, rider, mount); RecoveryColdClosed(game, rider); yield break; }
            if (!bearBoarSpent.ContainsKey(rider) || !bearBoarSpent.ContainsKey(mount)) throw new InvalidOperationException("The saved rider and its mount were not watched from their restoration on");
            if (ClosingReload) { yield return ClosingColdSteps(game, rider, mount); yield break; }

            var started = elapsedSeconds;
            var quiet = 0;
            yield return PlanWait(() => { quiet = BearBoarSettled() ? quiet + 1 : 0; return quiet >= 30; }, 60, "the settled restoration");
            bearBoarCold["settleSeconds"] = Math.Round(elapsedSeconds - started, 2);
            bearBoarCold["restoration"] = BearBoarRestoration();

            yield return BearBoarSettle();
            var first = new JObject();
            bearBoarCold["first"] = first;
            yield return BearBoarLook(game, rider, mount, "cold-first-rig", first);
            if (BearBoarLapses) { bearBoarCold["slots"] = BearBoarSlots(rider); yield return BearBoarOtherLook(game, "first"); }

            bearBoarCold["transferMode"] = selection.Transfer;
            if (selection.Transfer != "none" && !BearBoarLapses) yield return BearBoarTransfer(game, rider, mount, selection.Transfer == "expire");

            // Game time, not real time: only that lets a timed effect run out.
            var since = game.TimeController.GameTime.TotalSeconds;
            yield return PlanWait(() => game.TimeController.GameTime.TotalSeconds - since >= selection.WaitSeconds, selection.WaitSeconds + 40, "the game time after the load");
            bearBoarCold["waitedGameSeconds"] = Math.Round(game.TimeController.GameTime.TotalSeconds - since, 3);
            yield return BearBoarSettle();
            var later = new JObject();
            bearBoarCold["later"] = later;
            yield return BearBoarLook(game, rider, mount, "cold-later-rig", later);
            if (BearBoarLapses) yield return BearBoarOtherLook(game, "later");

            // The ordinary Dismount control, only for a pair that is still mounted.
            var ordered = PlanMounted(rider);
            BearBoarWatchFrom("ordered", rider, mount);
            bearBoarCold["restorationLater"] = BearBoarRestoration();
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
            if (BearBoarLapses) yield return BearBoarOtherOff(game);
            yield return PlanWait(() => PlanControlsSettled() && rider.Commands.Empty && mount.Commands.Empty, 30, "the settled pair on foot");
            yield return PlanFrames(10);
            bearBoarCold["final"] = new JObject { ["state"] = BearBoarPair(game, rider, mount), ["row"] = PlanSeatRow(rider, false) };
            // A pair that was carried here still mounted gets on again by the ordinary Mount control, is looked at, and gets off: the seat a
            // load restores and the seat a new mounting makes have to be one.
            if (ordered)
            {
                var again = new JObject { ["mount"] = new JObject(), ["dismount"] = new JObject() };
                bearBoarCold["again"] = again;
                yield return PlanMount(rider, (JObject)again["mount"]);
                var since2 = elapsedSeconds;
                yield return PlanWait(() => elapsedSeconds - since2 >= 3, 10, "the new seat");
                yield return BearBoarSettle();
                yield return BearBoarLook(game, rider, mount, "cold-again-rig", again);
                yield return PlanDismount(rider, (JObject)again["dismount"]);
                yield return PlanWait(() => PlanControlsSettled() && rider.Commands.Empty && mount.Commands.Empty, 30, "the pair on foot again");
                yield return PlanFrames(10);
                again["final"] = new JObject { ["state"] = BearBoarPair(game, rider, mount), ["row"] = PlanSeatRow(rider, false) };
            }
            bearBoarCold["restorationAfter"] = BearBoarRestoration();
            bearBoarCold["controls"] = ChallengeControlCounters();
            if (BearBoarLapses) bearBoarCold["heard"] = new JObject { ["until"] = Time.frameCount, ["rows"] = closingWitness.Rows };
            bearBoarCold["finished"] = true;
        }

        // The Horse's fixed seat settles on the standing pose over the first seconds after a mounting, a load and an arrival; the plans wait eight there.
        private IEnumerator BearBoarSettle()
        {
            if (!RuntimeRequest.DwarfHorseSave(request.RunId)) yield break;
            var since = elapsedSeconds;
            yield return PlanWait(() => elapsedSeconds - since >= 8, 20, "the settled Horse seat");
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
