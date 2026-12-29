using System;
using System.Collections;
using System.Linq;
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
    // Lab-only: the saves of plans bearboar-bear-savepaused and bearboar-bear-saveturns, and the runs that load them. A pair in a fight, the rider's action spent: the
    // mount's growth ends and in the same frame a save is asked for, before the pair has been dismounted: the one moment in which a save meets a pair that is too close
    // in size and still mounted (MountedSizeExpiryPolicy.ShouldWaitForDismount). The first plan does it in real time and in a pause, the second in the pair's own turn:
    // the game knows no pause in a fight in turns (Game.DoStartMode), so it has none. Every frame of the wait is recorded, and what the product says it waits for. The
    // fight, as the product itself writes it, is recorded after the commit and again in the first frame after the load; then both processes play on for a while.
    internal sealed partial class RuntimeAutomationHost
    {
        private bool ClosingReload => BearBoarReload && RuntimeRequest.ClosingCold(request.RunId);

        // What a frame says of the pair, the pause, the save and the turn.
        private JObject ClosingRow(Game game, UnitEntityData rider, UnitEntityData mount, string at)
        {
            var controller = game.TurnBasedCombatController; var turn = controller.CurrentTurn; var owner = relationship.World.Registry.FindActive(rider);
            Func<UnitEntityData, JArray> actions = unit => { var c = unit.CombatState.Cooldown; return new JArray(c.StandardAction, c.MoveAction, c.SwiftAction); };
            return new JObject { ["at"] = at, ["f"] = Time.frameCount, ["ticks"] = game.TimeController.GameTime.Ticks, ["paused"] = game.IsPaused, ["pair"] = owner?.Boundary.State.ToString(),
                ["sizes"] = new JArray(rider.Descriptor.State.Size.ToString(), mount.Descriptor.State.Size.ToString()), ["deferred"] = persistence.DeferredSaveCount,
                ["wait"] = persistence.LastSaveWaitOutcome?.ToString(), ["waitsFor"] = persistence.LastSaveWaitBlocker, ["scope"] = persistence.HasActiveSaveScope, ["round"] = controller.RoundNumber, ["turn"] = turn?.Unit.UniqueId, ["status"] = turn?.Status.ToString(),
                ["rider"] = actions(rider), ["mount"] = actions(mount) };
        }

        // Every pair the product's register still knows, ended ones that wait for the end of their round or owe a cleanup included.
        private JArray ClosingOwners()
        {
            var registry = relationship.World.Registry;
            return new JArray(registry.Owners.Concat(registry.EarlierWorldCleanupOwners).Select(owner => new JObject { ["id"] = owner.Id.ToString("D"), ["generation"] = owner.Generation,
                ["state"] = owner.State.ToString(), ["rider"] = owner.Rider?.UniqueId, ["mount"] = owner.Mount?.UniqueId }));
        }

        // The pair, and the fight in the product's own saved form: roster, round, turn and what everybody has left. A pure read.
        private JObject ClosingState(Game game, UnitEntityData rider, UnitEntityData mount)
        {
            var state = BearBoarPair(game, rider, mount);
            state["row"] = ClosingRow(game, rider, mount, "state");
            state["fight"] = JObject.FromObject(persistence.ObserveCombat());
            state["owners"] = ClosingOwners();
            state["deferred"] = persistence.DeferredSaveCount;
            return state;
        }

        private IEnumerator ClosingPlanSave(Game game, CavalierClassGraph graph, JObject result)
        {
            var rider = PlanUnit("rider"); var mount = rider.Descriptor.Pet; var target = planKept; var turns = RuntimeRequest.ClosingTurns(request.RunId);
            if (!fixtureAdmission.BearBoarSave || mount == null || !ReferenceEquals(PlanUnit("riderMount"), mount)) throw new InvalidOperationException("The save needs the rider and its kept companion");
            BearBoarRoute(rider, mount);
            result["turns"] = turns;
            // Something of the attack is still owed, with time enough to see that nothing gives it back.
            Func<bool> atRest = () => PlanIdle() && !nativeControls.HasUnsettledRelationshipTransition && (turns ? PlanTurnOf(rider) : rider.CombatState.Cooldown.StandardAction > 1.5f) && persistence.SaveEffectsReady();
            yield return PlanWait(() =>
            {
                if (!atRest()) return false;
                if (!turns) { tacticianHoldPause = true; game.IsPaused = true; }
                return true;
            }, 20, "the pair at rest after its attack");
            PlanLive();
            if (!turns) yield return PlanWait(() => game.IsPaused, 5, "the pause");
            yield return PlanFrames(5);
            var growth = mount.Descriptor.Buffs.Enumerable.Single(buff => buff.Blueprint.AssetGuid == BearBoarGrowth);
            var clear = new[] { PlanMounted(rider), fixtureTargets?.OwnsPersistentTarget(target) == true && challengeBystander == null, PaidEncounter(game, target, request.RunId, true), CombatController.IsInTurnBasedCombat() == turns,
                planMode?.TemporaryValue == turns, !turns || !rider.IsSurprising(), rider.CombatState.Cooldown.StandardAction > 0f, planTrace.Unused == 0, !CavalierDialogShown(), !game.CutsceneLock,
                game.CurrentMode == (turns ? GameModeType.Default : GameModeType.Pause), game.IsPaused == !turns, CavalierChallengeService.Current.Count == 0, !LoadingProcess.Instance.IsLoadingInProcess,
                !NativePersistenceIsolation.HasPendingWrites, checkpointDescriptor == null, game.SaveManager.IsSaveAllowed(), SavesOutstanding(out _) == null, atRest() };
            if (clear.Contains(false)) throw new InvalidOperationException("The save is refused by condition " + Array.IndexOf(clear, false));
            fixtureEvidence["foe"] = new JObject { ["id"] = target.UniqueId, ["blueprint"] = target.Blueprint.AssetGuid };
            var before = ClosingState(game, rider, mount);
            result["before"] = before;
            var rows = new JArray(); result["rows"] = rows; var dismounts = new JArray(); result["dismounts"] = dismounts;
            Action<string> row = at => rows.Add(ClosingRow(game, rider, mount, at));
            Action<GameMountedRelationshipService, CleanupTrigger> dismounting = (pair, trigger) => dismounts.Add(new JObject { ["f"] = Time.frameCount, ["paused"] = game.IsPaused, ["trigger"] = trigger.ToString(),
                ["rider"] = pair.Rider?.UniqueId, ["mount"] = pair.Mount?.UniqueId, ["deferred"] = persistence.DeferredSaveCount, ["scope"] = persistence.HasActiveSaveScope });
            var observed = ObserveChallenge(fixtureAdmission.Rider.Descriptor, graph);
            relationship.World.PairDismounting += dismounting;
            try
            {
                // All in one frame, and the product's first decision on the save falls inside the request itself (NativeDeferredSave.StartScreen).
                row("rest"); growth.Remove(); row("ended");
                planSaving = true;
                WriteCavalierCheckpoint(game, observed);
                row("asked");
                var frames = 0;
                yield return PlanWait(() => { if (frames++ < 400) row("frame"); return PlanSaveEnded(game, graph); }, 60, "the native save");
                result["frames"] = frames;
                planSaving = false;
                PlanLive();
                yield return PlanFrames(10);
                row("after");
            }
            finally { relationship.World.PairDismounting -= dismounting; }
            result["committed"] = ClosingState(game, rider, mount);
            result["saved"] = new JObject { ["manual"] = fixtureEvidence["checkpoint"]["manual"].DeepClone(), ["riderId"] = rider.UniqueId, ["mountId"] = mount.UniqueId, ["pairId"] = before["pairId"], ["profile"] = before["profile"],
                ["foeId"] = target.UniqueId, ["gameSeconds"] = before["gameSeconds"] };
            if (!turns) { EndHeldPause(); yield return PlanWait(() => !game.IsPaused, 5, "the end of the pause"); }
            yield return ClosingPlayOn(game, rider, mount, turns, result);
        }

        // The fight after the save, and after the load: in turns to the rider's next turn, in real time until everything owed at the save is past.
        private IEnumerator ClosingPlayOn(Game game, UnitEntityData rider, UnitEntityData mount, bool turns, JObject into)
        {
            if (turns) { var round = new JObject(); into["round"] = round; yield return ClosingRound(game, rider, round); round["owners"] = ClosingOwners(); yield break; }
            var clock = new JArray(); into["clock"] = clock; long? from = null; var last = 0L;
            yield return PlanWait(() =>
            {
                ResumeLoadedFight(game);
                var now = game.TimeController.GameTime.Ticks; if (from == null) from = now;
                if (clock.Count != 0 && now - last < TimeSpan.TicksPerSecond / 10) return false;
                last = now; clock.Add(ClosingRow(game, rider, mount, "clock"));
                return now - from >= 7 * TimeSpan.TicksPerSecond;
            }, 60, "seven seconds of the fight");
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

        // A saved fight can only come back in the mode it was saved in. The preference is lent before the load and given back at the finish (FinishCavalierIsolatedCold).
        private void ClosingLend()
        {
            planMode = new NativeModeTransitionProbe(RuntimeRequest.ClosingTurns(RuntimeRequest.BearBoarProducer(request.RunId)));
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
                game.Player?.IsInCombat != true || planMode.TemporaryValue && (!CombatController.IsInTurnBasedCombat() || game.TurnBasedCombatController.CurrentTurn == null) || !persistence.SaveEffectsReady()) return;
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
            if (planMode.TemporaryValue) planAutoEnd = new Phase3dHorseScenarioTranche.NativeAutomaticEndProbe(false);
            yield return ClosingPlayOn(game, rider, mount, planMode.TemporaryValue, bearBoarCold);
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
