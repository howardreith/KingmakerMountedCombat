using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.UnitLogic.Buffs;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Lab-only: the save of plan bearboar-bear-savepaused and the run that loads it. In the pair's own turn, with the rider's action spent and the game paused, a save
    // is asked for and the mount's growth ends before the loader takes the save's first step: the one moment in which a save meets a pair that is too close in size and
    // has not been dismounted yet (MountedSizeExpiryPolicy.ShouldWaitForDismount). Every frame of the wait is recorded. The whole fight, as the product itself writes
    // it, is recorded after the commit and again in the first frame after the load; then the round is played to the rider's next turn in both processes.
    internal sealed partial class RuntimeAutomationHost
    {
        private bool ClosingReload => BearBoarReload && RuntimeRequest.ClosingCold(request.RunId);

        // One shot in front of the loader's own step, which runs a queued save. Armed, it acts once and is gone.
        private sealed class ClosingMoment : IDisposable
        {
            private const string HarmonyId = "KingmakerMountedCombat.Diagnostics.ClosingMoment";
            private static ClosingMoment armed;
            private readonly HarmonyInstance harmony = HarmonyInstance.Create(HarmonyId);
            private Action act;
            internal Exception Fault { get; private set; }
            internal bool Done { get; private set; }

            internal ClosingMoment(Action act)
            {
                if (armed != null) throw new InvalidOperationException("Another save is being watched");
                var step = typeof(LoadingProcess).GetMethod("TickLoading", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) ?? throw new MissingMethodException("LoadingProcess.TickLoading");
                this.act = act; armed = this;
                try { harmony.Patch(step, new HarmonyMethod(typeof(ClosingMoment).GetMethod(nameof(Before), BindingFlags.Static | BindingFlags.NonPublic))); }
                catch { Dispose(); throw; }
            }

            private static void Before()
            {
                var moment = armed; var now = moment?.act;
                if (now == null || !LoadingProcess.Instance.IsLoadingInProcess) return;
                moment.act = null;
                try { now(); moment.Done = true; } catch (Exception error) { moment.Fault = error; }
            }

            public void Dispose() { if (!ReferenceEquals(armed, this)) return; armed = null; act = null; harmony.UnpatchAll(HarmonyId); }
        }

        // What a frame says of the pair, the pause, the save and the turn.
        private JObject ClosingRow(Game game, UnitEntityData rider, UnitEntityData mount, string at)
        {
            var controller = game.TurnBasedCombatController; var turn = controller.CurrentTurn; var owner = relationship.World.Registry.FindActive(rider);
            Func<UnitEntityData, JArray> actions = unit => { var c = unit.CombatState.Cooldown; return new JArray(c.StandardAction, c.MoveAction, c.SwiftAction); };
            return new JObject { ["at"] = at, ["f"] = Time.frameCount, ["ticks"] = game.TimeController.GameTime.Ticks, ["paused"] = game.IsPaused, ["pair"] = owner?.Boundary.State.ToString(),
                ["sizes"] = new JArray(rider.Descriptor.State.Size.ToString(), mount.Descriptor.State.Size.ToString()), ["deferred"] = persistence.DeferredSaveCount,
                ["wait"] = persistence.LastSaveWaitOutcome?.ToString(), ["scope"] = persistence.HasActiveSaveScope, ["round"] = controller.RoundNumber, ["turn"] = turn?.Unit.UniqueId, ["status"] = turn?.Status.ToString(),
                ["rider"] = actions(rider), ["mount"] = actions(mount) };
        }

        // The pair, and the fight in the product's own saved form: roster, round, turn and what everybody has left. A pure read.
        private JObject ClosingState(Game game, UnitEntityData rider, UnitEntityData mount)
        {
            var state = BearBoarPair(game, rider, mount);
            state["row"] = ClosingRow(game, rider, mount, "state");
            state["fight"] = JObject.FromObject(persistence.ObserveCombat());
            state["deferred"] = persistence.DeferredSaveCount;
            return state;
        }

        private IEnumerator ClosingPlanSave(Game game, CavalierClassGraph graph, JObject result)
        {
            var rider = PlanUnit("rider"); var mount = rider.Descriptor.Pet; var target = planKept;
            if (!fixtureAdmission.BearBoarSave || mount == null || !ReferenceEquals(PlanUnit("riderMount"), mount)) throw new InvalidOperationException("The save needs the rider and its kept companion");
            BearBoarRoute(rider, mount);
            yield return PlanWait(() => PlanIdle() && !nativeControls.HasUnsettledRelationshipTransition && PlanTurnOf(rider) && persistence.SaveEffectsReady(), 20, "the pair's own turn at rest");
            PlanLive();
            var growth = mount.Descriptor.Buffs.Enumerable.Single(buff => buff.Blueprint.AssetGuid == BearBoarGrowth);
            var clear = new[] { PlanMounted(rider), fixtureTargets?.OwnsPersistentTarget(target) == true && challengeBystander == null, PaidEncounter(game, target, request.RunId, true), CombatController.IsInTurnBasedCombat(),
                planMode?.TemporaryValue == true, !rider.IsSurprising(), rider.CombatState.Cooldown.StandardAction > 0f, planTrace.Unused == 0, !CavalierDialogShown(), !game.CutsceneLock, game.CurrentMode == GameModeType.Default,
                !game.IsPaused, CavalierChallengeService.Current.Count == 0, !LoadingProcess.Instance.IsLoadingInProcess, !NativePersistenceIsolation.HasPendingWrites, checkpointDescriptor == null, game.SaveManager.IsSaveAllowed(),
                SavesOutstanding(out _) == null };
            if (clear.Contains(false)) throw new InvalidOperationException("The save is refused by condition " + Array.IndexOf(clear, false));
            fixtureEvidence["foe"] = new JObject { ["id"] = target.UniqueId, ["blueprint"] = target.Blueprint.AssetGuid };
            tacticianHoldPause = true;
            game.IsPaused = true;
            yield return PlanWait(() => game.IsPaused, 5, "the pause");
            yield return PlanFrames(5);
            var before = ClosingState(game, rider, mount);
            result["before"] = before;
            var rows = new JArray(); result["rows"] = rows;
            Action<string> row = at => rows.Add(ClosingRow(game, rider, mount, at));
            using (var moment = new ClosingMoment(() => { row("effect"); growth.Remove(); row("ended"); }))
            {
                row("asked");
                planSaving = true;
                WriteCavalierCheckpoint(game, ObserveChallenge(fixtureAdmission.Rider.Descriptor, graph));
                var frames = 0;
                yield return PlanWait(() =>
                {
                    if (moment.Fault != null) throw new InvalidOperationException("The moment of the save failed", moment.Fault);
                    // The frames of the wait begin with the loader's first step.
                    if (moment.Done && frames++ < 400) row("frame");
                    return moment.Done && PlanSaveEnded(game, graph);
                }, 60, "the native save");
                result["frames"] = frames;
            }
            planSaving = false;
            PlanLive();
            yield return PlanFrames(10);
            row("after");
            result["committed"] = ClosingState(game, rider, mount);
            var saved = new JObject { ["manual"] = fixtureEvidence["checkpoint"]["manual"].DeepClone(), ["riderId"] = rider.UniqueId, ["mountId"] = mount.UniqueId, ["pairId"] = before["pairId"], ["profile"] = before["profile"],
                ["foeId"] = target.UniqueId, ["gameSeconds"] = before["gameSeconds"] };
            result["saved"] = saved;
            EndHeldPause();
            yield return PlanWait(() => !game.IsPaused, 5, "the end of the pause");
            var round = new JObject(); result["round"] = round;
            yield return ClosingRound(game, rider, round);
        }

        // From the rider's saved turn to his next one. Everybody who is the player's ends his turn at once; the enemy plays its own. Each turn is noted as it begins.
        private IEnumerator ClosingRound(Game game, UnitEntityData rider, JObject into)
        {
            var controller = game.TurnBasedCombatController; var turns = new JArray(); into["turns"] = turns;
            TurnController seen = null, ended = null; var first = controller.RoundNumber; into["from"] = first;
            return PlanWait(() =>
            {
                ResumeLoadedFight(game);
                var turn = controller.CurrentTurn;
                if (turn?.Unit == null) return false;
                if (!ReferenceEquals(turn, seen))
                {
                    seen = turn;
                    turns.Add(new JObject { ["round"] = controller.RoundNumber, ["unit"] = turn.Unit.UniqueId, ["pair"] = relationship.World.Registry.FindActive(rider)?.Boundary.State.ToString() });
                }
                // Only the player's own turns wait for him; an enemy's is noted and left alone.
                if (!turn.Unit.IsDirectlyControllable || !Chunk7NativeFixture.ReadyForTurnInput(turn)) return false;
                if (turns.Last["ready"] == null) { var c = turn.Unit.CombatState.Cooldown; turns.Last["ready"] = new JArray(c.StandardAction, c.MoveAction, c.SwiftAction); }
                if (turn.Unit == rider && controller.RoundNumber > first) return true;
                if (ReferenceEquals(turn, ended) || !turn.Unit.Commands.Empty || turn.Unit.AreHandsBusyWithAnimation || !turn.CanEndTurnAndNoActing() || controller.WaitingForUI ||
                    Phase3dHorseScenarioTranche.GetPendingNextUnit(controller) != null) return false;
                game.PauseBind();
                ended = turn;
                return false;
            }, 120, "the rider's next turn");
        }

        // ---- the loading run

        // The saved turn-based fight can only come back in turn-based mode. The preference is lent before the load and given back at the finish (FinishCavalierIsolatedCold).
        private void ClosingLend()
        {
            planMode = new NativeModeTransitionProbe(true);
            bearBoarCold["modeBefore"] = planMode.OriginalValue;
            planMode.DispatchTemporaryValueIfRequired();
        }

        private void ClosingReturn()
        {
            if (planMode == null) return;
            bearBoarCold["mode"] = PlanEndMode();
        }

        // Once, in the first frame in which the product has given the fight back.
        private void ClosingWatchLoad(Game game)
        {
            if (bearBoarCold["loaded"] != null || persistence.SemanticRestoreCount == 0 || persistence.CombatRestorationPending || persistence.LoadInFlight || IsLoadingProcessActive() ||
                game.Player?.IsInCombat != true || !CombatController.IsInTurnBasedCombat() || game.TurnBasedCombatController.CurrentTurn == null || !persistence.SaveEffectsReady()) return;
            var rider = game.State.Units.FirstOrDefault(unit => unit.UniqueId == request.BearBoarCold.RiderId); var mount = game.State.Units.FirstOrDefault(unit => unit.UniqueId == request.BearBoarCold.MountId);
            if (rider?.View == null || mount?.View == null) return;
            bearBoarCold["loaded"] = ClosingState(game, rider, mount);
        }

        private IEnumerator ClosingColdSteps(Game game, UnitEntityData rider, UnitEntityData mount)
        {
            var quiet = 0;
            yield return PlanWait(() =>
            {
                ClosingWatchLoad(game);
                quiet = !IsLoadingProcessActive() && persistence.ControlPlacementSettled && !persistence.CombatRestorationPending && !nativeControls.HasUnsettledRelationshipTransition ? quiet + 1 : 0;
                return quiet >= 30;
            }, 60, "the settled restoration");
            bearBoarCold["restoration"] = BearBoarRestoration();
            if (bearBoarCold["loaded"] == null) throw new InvalidOperationException("The loaded fight was never complete");
            var target = game.State.Units.Single(unit => unit.UniqueId == request.CavalierCold.ChargeTargetId);
            var producer = RuntimeRequest.BearBoarProducer(request.RunId);
            bearBoarCold["encounter"] = PaidEncounter(game, target, producer, true);
            bearBoarCold["later"] = ClosingState(game, rider, mount);
            bearBoarCold["laterRow"] = PlanSeatRow(rider, false);
            planAutoEnd = new Phase3dHorseScenarioTranche.NativeAutomaticEndProbe(false);
            var round = new JObject(); bearBoarCold["round"] = round;
            yield return ClosingRound(game, rider, round);
            // The proven disposable enemy ends the fight by its death; nothing of the pair is touched.
            if (!PaidEncounter(game, target, producer, true)) throw new InvalidOperationException("Not the saved encounter any more");
            target.Descriptor.State.ForceKill = true;
            yield return PlanWait(() => { ResumeLoadedFight(game); return target.Descriptor.State.IsDead && !game.Player.IsInCombat && PlanControlsSettled(); }, 40, "the end of the loaded fight");
            yield return PlanFrames(10);
            bearBoarCold["dismountOrdered"] = false;
            bearBoarCold["final"] = new JObject { ["state"] = BearBoarPair(game, rider, mount), ["row"] = PlanSeatRow(rider, false) };
            bearBoarCold["restorationAfter"] = BearBoarRestoration();
            bearBoarCold["controls"] = ChallengeControlCounters();
            bearBoarCold["finished"] = true;
        }
    }
}
