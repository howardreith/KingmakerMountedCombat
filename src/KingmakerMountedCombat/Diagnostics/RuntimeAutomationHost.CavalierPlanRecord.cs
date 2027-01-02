using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Formations;
using Kingmaker.GameModes;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using Kingmaker.Visual;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        // What the recorder reads in every frame: native fields, and the pair's own record, held since before the warm-up, whose fields cost the same on both sides
        // of a comparison. A search for the pair does not: the compared builds look it up in different ways.
        private sealed class PlanFrameWorld : IFrameWorld
        {
            private readonly Game game;
            private readonly UnitEntityData[] units;
            private readonly UnitEntityData rider, mount;
            private readonly Func<bool> riding;
            private readonly UnityModManager.UI loader;
            internal PlanFrameWorld(Game game, UnitEntityData[] units, UnitEntityData rider, UnitEntityData mount, Func<bool> riding, UnityModManager.UI loader) { this.game = game; this.units = units; this.rider = rider; this.mount = mount; this.riding = riding; this.loader = loader; }
            public int Frame => Time.frameCount;
            public float Delta => Time.unscaledDeltaTime;
            public int State => (game.IsPaused ? FrameRecorder.StatePaused : 0) | (game.Player.IsInCombat ? FrameRecorder.StateCombat : 0) |
                (Kingmaker.EntitySystem.Persistence.LoadingProcess.Instance.IsLoadingInProcess ? FrameRecorder.StateLoading : 0) | (Application.isFocused ? 0 : FrameRecorder.StateUnfocused) |
                (CombatController.IsInTurnBasedCombat() ? FrameRecorder.StateTurns : 0) | (mount != null && riding() ? FrameRecorder.StateMounted : 0) |
                (Mathf.Abs(Time.timeScale - 1f) > .001f ? FrameRecorder.StateScaled : 0) | (game.CurrentMode == GameModeType.Default ? 0 : FrameRecorder.StateOtherMode) |
                (loader.Opened ? FrameRecorder.StateModWindow : 0);
            public int Units => units.Length;
            public void Where(int unit, out float x, out float z) { var at = units[unit].Position; x = at.x; z = at.z; }
            public float Residual
            {
                get
                {
                    if (mount == null) return -1f;
                    Vector3 seat = rider.Position, under = mount.Position; float dx = seat.x - under.x, dz = seat.z - under.z;
                    return Mathf.Sqrt(dx * dx + dz * dz);
                }
            }
        }

        // Where the party's own character stood when the plan began: the walk's route is looked for from there, so that it is the same in every run.
        private Vector3? planOrigin;
        private FrameRecorder frameRecorder;
        // The recorded pair and the service of its orders, held for the length of a window so that the trace of an attack need not search for them.
        private UnitEntityData recordedRider, recordedMount;
        private MountedCombatController recordedCombat;
        // The last attack order that a mounted pair took from a plan step, and at whom.
        private long planHeldOrder;
        private UnitEntityData planHeldTarget;

        // One window of frames (docs/missions/cavalier/NATIVE-PLAN-ENGINE.md, record). idle: nobody is ordered anything. walk: the whole party walks up and
        // down one straight, by the player's own ground order, given again only when everybody has arrived. fight: a mounted pair's held attack goes on.
        // Warm-up and window are one uninterrupted workload; only the window is recorded, and nothing is moved by the plan itself.
        private IEnumerator PlanRecord(Game game, string workload, double warmup, double seconds, JObject result)
        {
            if (frameRecorder != null) throw new InvalidOperationException("One run records one window");
            var fight = workload == "fight"; var walk = workload == "walk";
            // Looked up here, before the warm-up: a game without this field ends a recorded run, and no other one.
            var shake = typeof(CameraRig).GetField("m_CameraShakeOffset", BindingFlags.Instance | BindingFlags.NonPublic);
            if (shake == null || shake.FieldType != typeof(Vector3)) throw new MissingFieldException("CameraRig.m_CameraShakeOffset");
            if (fight ? !game.Player.IsInCombat || CombatController.IsInTurnBasedCombat() : !PlanPeace(game) || !PlanIdle()) throw new InvalidOperationException("The party is not ready for the workload " + workload);
            // The mod loader opens its window when the game starts, and a player closes it before playing: it lies over the whole picture, and other mods work differently
            // under it. Closed for good and as the player does it; the loader writes no settings then. Every recorded frame tells whether it stayed closed.
            var loader = UnityModManager.UI.Instance; if (loader == null) throw new InvalidOperationException("The mod loader has no window");
            result["modWindow"] = new JObject { ["found"] = loader.Opened }; loader.ToggleWindow(false); yield return PlanFrames(5);
            if (loader.Opened) throw new InvalidOperationException("The mod loader's window did not close");
            result["modWindow"]["open"] = false;
            var party = fixturePair.Where(unit => unit.IsInState).ToArray();
            var rider = PlanMountedRider(); var mount = rider == null ? null : PlanMountOf(rider);
            Vector3 near = default(Vector3), far = default(Vector3);
            if (walk) { SelectionManager.Instance.SelectAll(); yield return PlanFrames(5); }
            var chosen = SelectionManager.Instance.SelectedUnits.ToArray();
            var goals = new Dictionary<UnitEntityData, Vector3>[2];
            if (walk) PlanRoute(planOrigin.Value, out near, out far, out goals[0], out goals[1]);
            var rig = game.UI.GetCameraRig();
            // The view stands still over the middle of the route, or over the party.
            rig.ScrollToImmediately(walk ? Vector3.Lerp(near, far, .5f) : planHome.Value);
            yield return PlanFrames(5);
            result["workload"] = workload;
            result["party"] = new JArray(party.Select(unit => (object)PlanName(unit)).ToArray());
            result["selected"] = new JArray(chosen.Select(unit => (object)PlanName(unit)).ToArray());
            result["pair"] = rider == null ? null : new JArray(PlanName(rider), PlanName(mount));
            result["arena"] = planHome == null ? null : new JArray(StrikeXYZ(planHome.Value), StrikeXYZ(planLaneEnd));
            if (walk) result["route"] = new JArray(StrikeXYZ(near), StrikeXYZ(far), BannerDistance(near, far));
            // Where the view is meant to be, without the shake that a blow gives to the rig or to the camera on it for a moment.
            Vector3 Lens() => rig.GetPosition() + rig.Camera.transform.position - rig.transform.position - (Vector3)shake.GetValue(rig);
            var view = rig.GetPosition(); var angle = rig.transform.rotation; var zoom = rig.Camera.fieldOfView;
            var lens = rig.Camera.transform; var eye = Lens();
            float drift = 0f, turn = 0f, zoomed = 0f, shaken = 0f; var shaking = 0;
            var pair = rider == null ? null : relationship.World.Registry.FindActive(rider); var generation = pair?.Generation ?? 0;
            bool Riding() => pair.State == MountedPairOwnershipState.Active && pair.Boundary.State == RelationshipState.Mounted && pair.Generation == generation && ReferenceEquals(pair.Rider, rider) && ReferenceEquals(pair.Mount, mount);
            planTrace.Ridden = unit => ReferenceEquals(unit, rider) ? mount : null;
            recordedRider = rider; recordedMount = mount; recordedCombat = rider == null ? null : relationship.World.ForActor(rider).Combat;
            // The held order as the step before gave it: the same one has to last to the end of the window.
            var order = planHeldOrder; var victim = planHeldTarget;
            bool Holding() => recordedCombat.HasStockAttackIntent && recordedCombat.StockAttackIntentStartCount == order && !recordedCombat.StockIntentIsAutomatic && ReferenceEquals(recordedCombat.CurrentStockIntentTarget, victim);
            if (fight && (victim == null || !Holding())) throw new InvalidOperationException("The pair holds no order of the player's");
            int[] held = new int[10], now = new int[10];

            var recorder = frameRecorder = new FrameRecorder(new PlanFrameWorld(game, party, rider, mount, rider == null ? null : (Func<bool>)Riding, loader));
            // The warm-up begins when the hooks stand and, in a walk, the first order is given; the clock of the plan is read once in each update.
            var warm = new Stopwatch(); if (!walk) warm.Start();
            var armed = false; var closed = false; var legs = new JArray(); var reselected = 0;
            result["legs"] = legs;
            // The one condition of every waiting frame: start the window when the warm-up is over, and look at the view, the pair and its order until the first
            // frame after the window. What it is compared with is read as the window opens and again as it closes.
            void Watch()
            {
                if (!armed && warm.Elapsed.TotalSeconds >= warmup)
                {
                    armed = true; result["warmup"] = warm.Elapsed.TotalSeconds; view = rig.GetPosition(); angle = rig.transform.rotation; zoom = rig.Camera.fieldOfView; eye = Lens();
                    result["camera"] = new JObject { ["at"] = StrikeXYZ(view), ["turn"] = angle.eulerAngles.y, ["zoom"] = zoom, ["lens"] = StrikeXYZ(eye) };
                    result["conditions"] = PlanFrameConditions(game, party);
                    PlanFrameSettings(held);
                    recorder.Arm(seconds);
                }
                if (recorder.Fault != null) throw new InvalidOperationException("The recording failed: " + recorder.Fault);
                if (!armed || closed) return;
                drift = Mathf.Max(drift, Vector3.Distance(rig.GetPosition(), view)); turn = Mathf.Max(turn, Quaternion.Angle(rig.transform.rotation, angle));
                zoomed = Mathf.Max(zoomed, Mathf.Abs(rig.Camera.fieldOfView - zoom)); 
                // Only what a recorded frame shows: neither the update that asks for the window nor the one that ends it.
                if (recorder.Recording) { var off = Vector3.Distance(lens.position, eye); shaken = Mathf.Max(shaken, off); if (off > .05f) shaking++; }
                PlanFrameSettings(now);
                for (var i = 0; i < held.Length; i++) if (held[i] != now[i]) throw new InvalidOperationException("A setting of the picture changed during the recording: number " + i);
                if (pair != null && !Riding()) throw new InvalidOperationException("The pair came apart during the recording");
                if (fight && !Holding()) throw new InvalidOperationException("The held order ended or was replaced during the recording");
                if (recorder.Complete) { closed = true; result["conditionsAfter"] = PlanFrameConditions(game, party); }
            }
            if (!walk) yield return PlanWait(() => { Watch(); return closed; }, warmup + seconds + 60, "the recorded window");
            else
                for (var to = far; !closed; to = to == far ? near : far)
                {
                    if (!SelectionManager.Instance.SelectedUnits.SequenceEqual(chosen)) { reselected++; SelectionManager.Instance.MultiSelect(chosen.Select(unit => unit.View), false); }
                    var leg = new JObject { ["f"] = Time.frameCount, ["armed"] = armed }; legs.Add(leg);
                    if (legs.Count > 200) throw new InvalidOperationException("The walk has too many legs");
                    ClickGroundHandler.MoveSelectedUnitsToPoint(to, to == far ? far - near : near - far);
                    recorder.Orders++; warm.Start();
                    // The native order runs each command at once, so what stands there now is this order's; any other move of the same leg is none of the workload.
                    var given = elapsedSeconds; var others = 0; var took = party.Select(unit => unit.Commands.Raw.OfType<UnitMoveTo>().FirstOrDefault(move => move.CreatedByPlayer)).ToArray();
                    yield return PlanWait(() =>
                    {
                        Watch();
                        var standing = true;
                        for (var i = 0; i < party.Length; i++)
                        {
                            if (!party[i].Commands.Empty) {
                                foreach (var command in party[i].Commands.Raw)
                                    if (command is UnitMoveTo && !ReferenceEquals(command, took[i])) others++;
                                standing = false;
                            }
                            else if (party[i].View.AgentASP != null && party[i].View.AgentASP.IsReallyMoving) standing = false;
                        }
                        return standing && elapsedSeconds - given > .5;
                    }, 45, "the party's arrival");
                    // The goal is the place in the formation, as worked out before the walk; aside is how far it lies from there. A mount walks to its selected rider's place.
                    leg["others"] = others;
                    var movers = Enumerable.Range(0, party.Length).Where(i => took[i] != null).ToArray();
                    leg["took"] = new JArray(movers.Select(i => (object)PlanName(party[i])).ToArray()); leg["by"] = new JArray(movers.Select(i => (object)PlanName(took[i].Executor)).ToArray()); leg["commands"] = new JArray(movers.Select(i => (object)CavalierPlanTrace.Id(took[i])).ToArray()); leg["short"] = new JArray(movers.Select(i => (object)BannerDistance(party[i].Position, took[i].Target)).ToArray()); leg["aside"] = new JArray(movers.Select(i => (object)(goals[to == far ? 1 : 0].TryGetValue(ReferenceEquals(party[i], mount) && chosen.Contains(rider) ? rider : party[i], out var goal) ? BannerDistance(took[i].Target, goal) : -1f)).ToArray()); leg["seconds"] = elapsedSeconds - given; leg["gap"] = party.Max(unit => BannerDistance(unit.Position, to));
                }
            if ((rider == null) != (PlanMountedRider() == null) || rider != null && !PlanMounted(rider)) throw new InvalidOperationException("The pair changed during the recording");
            result["reselected"] = reselected;
            result["camera"]["drift"] = drift; result["camera"]["turned"] = turn; result["camera"]["zoomed"] = zoomed; result["camera"]["shaken"] = shaken; result["camera"]["shaking"] = shaking;
            if (walk) result["places"] = new JArray(goals.Select(all => (object)new JObject(all.Select(item => (object)new JProperty(PlanName(item.Key), StrikeXYZ(item.Value))).ToArray())).ToArray());
            if (fight) result["order"] = new JArray(PlanName(victim), order);
            var moved = new JObject(); result["moved"] = moved;
            for (var i = 0; i < party.Length; i++) moved[PlanName(party[i])] = new JArray(recorder.Distance(i), recorder.LongestStill(i));
            result["pairTicks"] = recorder.PairTicks;
            // Its hooks go before anything is written, so that the file is no part of any measured work.
            PlanRecordEnd();
            var path = Path.Combine(request.EvidenceRoot, FrameRecorder.EvidenceFileName);
            recorder.Write(path, new Dictionary<string, string> { { "run", request.RunId }, { "token", request.TransactionToken }, { "commit", request.Commit }, { "dll", request.DllSha256 },
                { "mvid", request.DllMvid }, { "plan", request.CavalierPlan.Sha256 }, { "workload", workload } });
            result["file"] = new JObject { ["name"] = FrameRecorder.EvidenceFileName, ["bytes"] = new FileInfo(path).Length, ["sha256"] = CreateHash(path), ["rows"] = recorder.Count };
            yield return PlanWait(() => fight || PlanPeace(game) && PlanIdle(), 20, "the party at rest");
        }

        // On every path out of the plan (PlanRelease).
        private void PlanRecordEnd()
        {
            recordedRider = recordedMount = null; recordedCombat = null; if (planTrace != null) planTrace.Ridden = MountedPatchController.MountOf;
            if (frameRecorder == null || frameRecorder.Released) return;
            try { frameRecorder.Dispose(); }
            finally { plan["recorder"] = new JObject { ["released"] = frameRecorder.Released, ["complete"] = frameRecorder.Complete, ["fault"] = frameRecorder.Fault }; }
        }

        // The longest straight on open ground near the place where the party's own character began, wide enough for the party, whose places in the native formation
        // at both ends are free ground joined with the straight. Chosen from the ground alone, so that it is the same in every run; a stranger in its way ends the run before the warm-up.
        private void PlanRoute(Vector3 from, out Vector3 near, out Vector3 far, out Dictionary<UnitEntityData, Vector3> nearGoals, out Dictionary<UnitEntityData, Vector3> farGoals)
        {
            var origins = PlacementOrigins(from, 4f, 8f, 12f, 16f, 22f);
            var selected = SelectionManager.Instance.SelectedUnits; var all = Game.Instance.Player.ControllableCharacters.Where(unit => unit.IsDirectlyControllable).ToList();
            // Room for the whole formation first, for two abreast if there is none.
            foreach (var side in new[] { 3.5f, 2f })
            for (var length = 30f; length >= 11f; length -= 3f)
                foreach (var home in origins)
                    for (var angle = 0; angle < 360; angle += 15)
                    {
                        var along = Quaternion.Euler(0f, angle, 0f) * Vector3.forward; var across = Vector3.Cross(Vector3.up, along) * side; Vector3 end;
                        if (!PlanGround(home + along * length, out end) || ObstacleAnalyzer.TraceAlongNavmesh(home, end) != end) continue;
                        if (!Enumerable.Range(0, (int)length + 1).All(metre =>
                        {
                            var middle = Vector3.Lerp(home, end, metre / length);
                            return BannerDistance(ObstacleAnalyzer.TraceAlongNavmesh(middle, middle + across), middle + across) < .05f && BannerDistance(ObstacleAnalyzer.TraceAlongNavmesh(middle, middle - across), middle - across) < .05f;
                        })) continue;
                        if (!PlanJoined(from, home)) continue;
                        // On the walking surface: a ground order to a point above or below it ends beside its goal on a slope.
                        near = PlanOnSurface(home); far = PlanOnSurface(end);
                        nearGoals = PlanFormationGoals(near, near - far, all, selected); farGoals = PlanFormationGoals(far, far - near, all, selected);
                        if (nearGoals == null || farGoals == null) continue;
                        var middleOf = home;
                        var stranger = Game.Instance.State.Units.FirstOrDefault(unit => unit.IsInGame && unit.View != null && PlanName(unit) == null && BannerDistance(unit.Position,
                            middleOf + along * Mathf.Clamp(Vector3.Dot(PlanFlat(unit.Position - middleOf), along), -2f, length + 2f)) < side + unit.View.Corpulence);
                        if (stranger != null) throw new InvalidOperationException("The party's straight is blocked by " + stranger.Blueprint.name + " at " + stranger.Position);
                        return;
                    }
            throw new InvalidOperationException("No straight of 12 m for the party's walk");
        }

        // The places of the formation at this goal by its own offsets, as PartyFormationHelper.FillFormationPositions works them out before it looks at walls and at
        // other creatures; nothing unless each one is free ground in a straight line from the middle. Then native draws nothing together and moves nobody aside.
        private static Dictionary<UnitEntityData, Vector3> PlanFormationGoals(Vector3 goal, Vector3 direction, List<UnitEntityData> all, List<UnitEntityData> selected)
        {
            direction.y = 0f; var turn = Quaternion.LookRotation(direction); var formation = Game.Instance.Player.Formation;
            Vector3 Offset(int index) { var flat = formation.GetOffset(index); return new Vector3(flat.x, 0f, flat.y); }
            var front = Enumerable.Range(0, all.Count).Where(i => selected.Contains(all[i])).Max(i => Offset(i).z);
            var middle = ObstacleAnalyzer.GetNearestNode(goal - turn * new Vector3(0f, 0f, front)).clampedPosition;
            var places = new Dictionary<UnitEntityData, Vector3>();
            for (var i = 0; i < all.Count; i++)
            {
                Vector3 place = middle + turn * Offset(i), ground;
                if (!PlanGround(place, out ground) || BannerDistance(ObstacleAnalyzer.TraceAlongNavmesh(middle, place), place) > .05f) return null;
                if (selected.Contains(all[i])) places.Add(all[i], place);
            }
            return places;
        }

        // The settings of the picture that could change under a running window. Read in every frame, without making anything.
        private static void PlanFrameSettings(int[] into)
        {
            into[0] = Screen.width; into[1] = Screen.height; into[2] = (int)Screen.fullScreenMode; into[3] = Application.targetFrameRate; into[4] = QualitySettings.vSyncCount;
            into[5] = QualitySettings.GetQualityLevel(); into[6] = QualitySettings.masterTextureLimit; into[7] = Application.runInBackground ? 1 : 0; into[8] = (int)(Time.fixedDeltaTime * 1000000f); into[9] = Screen.currentResolution.refreshRate;
        }

        // What has to be the same in every run of one comparison. Read, never set.
        private JObject PlanFrameConditions(Game game, UnitEntityData[] party)
        {
            var service = CavalierClass; var graph = service?.Graph;
            return new JObject
            {
                ["area"] = game.CurrentlyLoadedArea.AssetGuidThreadSafe, ["screen"] = new JArray(Screen.width, Screen.height, Screen.currentResolution.refreshRate, Screen.fullScreenMode.ToString()),
                ["frameCap"] = Application.targetFrameRate, ["vSync"] = QualitySettings.vSyncCount, ["quality"] = QualitySettings.GetQualityLevel(), ["textures"] = QualitySettings.masterTextureLimit,
                ["background"] = Application.runInBackground, ["fixedDelta"] = Time.fixedDeltaTime, ["machine"] = SystemInfo.processorType + "; " + SystemInfo.graphicsDeviceName + "; " + SystemInfo.systemMemorySize,
                ["mods"] = new JArray(UnityModManagerNet.UnityModManager.modEntries.Where(mod => mod.Active).Select(mod => (object)new JObject { ["id"] = mod.Info.Id, ["version"] = mod.Info.Version }).ToArray()),
                ["units"] = game.State.Units.Count(unit => unit.IsInGame), ["pets"] = new JArray(party.Select(unit => (object)(PlanName(unit) + ":" + (PlanName(unit.Descriptor.Pet) ?? "none") + ":" + unit.Descriptor.State.Size)).ToArray()),
                ["actors"] = new JArray(party.Select(unit => (object)(PlanName(unit) + ":" + unit.Blueprint.AssetGuid + ":" + unit.Descriptor.Progression.CharacterLevel)).ToArray()),
                ["buffs"] = new JArray(party.Select(unit => (object)(PlanName(unit) + ":" + unit.Buffs.Enumerable.Count() + ":" + string.Join("+", unit.Buffs.Enumerable.Select(buff => buff.Blueprint.AssetGuid).OrderBy(id => id, StringComparer.Ordinal).ToArray()))).ToArray()),
                ["cavalier"] = new JObject
                {
                    ["state"] = service?.State.ToString(), ["privatelyPublished"] = service?.PrivatelyPublished, ["ordinaryOffer"] = CavalierClassService.OfferedInOrdinaryPlay, ["offered"] = CavalierLevelSessions.Offered,
                    ["rotation"] = graph?.BondStock.Count, ["stockOffered"] = graph?.BondStock.Count(grant => grant.Offered), ["patches"] = CavalierPatchPolicy.Problem, ["refusal"] = service?.OfferRefusal
                }
            };
        }
    }
}
