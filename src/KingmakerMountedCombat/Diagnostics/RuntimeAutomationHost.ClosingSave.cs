using System;
using System.Collections;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands.Base;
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
        // The game's own announcements for everybody in the fight, from before the save and from before the load: a new round of somebody's own (raised by each native
        // preparation of a turn, also of one that is not the current turn, and in real time as a standard action has run off), the start of a turn, an action charged, a
        // reaction taken. The start of a turn also says what everybody owes at that moment and how the clocks of the fight stand. It changes nothing. A fault is
        // written down and refused by the reader.
        private sealed class ClosingWitness : IUnitNewCombatRoundHandler, ITurnBasedModeHandler, IUnitCommandActHandler, IAttackOfOpportunityHandler, IDisposable
        {
            private readonly IDisposable subscription;
            internal readonly JArray Rows = new JArray();
            internal ClosingWitness() { subscription = EventBus.Subscribe(this); }
            public void Dispose() => subscription.Dispose();

            private void Add(string kind, UnitEntityData unit)
            {
                if (Rows.Count >= 4000) return;
                try
                {
                    var controller = Game.Instance.TurnBasedCombatController; var state = unit.CombatState;
                    var row = new JObject { ["n"] = Rows.Count + 1, ["f"] = Time.frameCount, ["ticks"] = Game.Instance.TimeController.GameTime.Ticks, ["k"] = kind, ["unit"] = unit.UniqueId, ["round"] = controller.RoundNumber,
                        ["current"] = controller.CurrentTurn?.Unit.UniqueId, ["left"] = new JArray(state.Cooldown.StandardAction, state.Cooldown.MoveAction, state.Cooldown.SwiftAction), ["reactions"] = state.AttackOfOpportunityCount, ["most"] = state.AttackOfOpportunityPerRound };
                    if (kind == "turn") { row["all"] = ClosingFighters(Game.Instance); row["time"] = ClosingTime(controller); }
                    Rows.Add(row);
                }
                catch (Exception error) { Rows.Add(new JObject { ["n"] = Rows.Count + 1, ["k"] = "fault", ["error"] = error.Message }); }
            }

            public void HandleNewCombatRound(UnitEntityData unit) => Add("prepared", unit);
            public void HandleTurnStarted(UnitEntityData unit) => Add("turn", unit);
            public void HandleUnitCommandDidAct(UnitCommand command) { if (command.Executor?.IsInCombat == true) Add("act", command.Executor); }
            public void HandleAttackOfOpportunity(UnitEntityData attacker, UnitEntityData target) => Add("reaction", attacker);
            public void HandleSurpriseRoundStarted() { }
            public void HandleRoundStarted(int round) { }
            public void HandleUnitControlChanged(UnitEntityData unit) { }
            public void HandleUnitNotSurprised(UnitEntityData unit, RuleSkillCheck perceptionCheck) { }
        }

        private ClosingWitness closingWitness;
        private void ClosingUnwitness() { var witness = closingWitness; closingWitness = null; witness?.Dispose(); }

        // What everybody in the fight owes and may still do, and how far the six seconds of his own round are: standard, move and swift action, initiative, reaction,
        // reactions left and at most, the clock of the round.
        private static JObject ClosingFighters(Game game)
        {
            var all = new JObject();
            foreach (var unit in game.State.Units.Where(unit => unit.IsInCombat && unit.IsInState).OrderBy(unit => unit.UniqueId, StringComparer.Ordinal))
            {
                var c = unit.CombatState.Cooldown;
                all[unit.UniqueId] = new JArray(c.StandardAction, c.MoveAction, c.SwiftAction, c.Initiative, c.AttackOfOpportunity, unit.CombatState.AttackOfOpportunityCount, unit.CombatState.AttackOfOpportunityPerRound, unit.TimeToNextRoundTick);
            }
            return all;
        }

        // The clocks of a fight in turns, as the game keeps them: when the fight, the round and the turn began, how long it has gone on and what is left of the round.
        private static JObject ClosingTime(CombatController controller) => new JObject { ["now"] = Game.Instance.TimeController.GameTime.Ticks, ["start"] = NativeCombatTurnPersistence.CurrentStartTicks(controller),
            ["round"] = controller.RoundStartTime.Ticks, ["turn"] = controller.TurnStartTime.Ticks, ["since"] = controller.TimeSinceStart, ["until"] = controller.TimeToNextRound };

        private bool ClosingReload => BearBoarReload && RuntimeRequest.ClosingCold(request.RunId);

        // What a frame says of the pair, the pause, the save and the turn.
        private JObject ClosingRow(Game game, UnitEntityData rider, UnitEntityData mount, string at)
        {
            var controller = game.TurnBasedCombatController; var turn = controller.CurrentTurn; var owner = relationship.World.Registry.FindActive(rider);
            Func<UnitEntityData, JArray> actions = unit => { var c = unit.CombatState.Cooldown; return new JArray(c.StandardAction, c.MoveAction, c.SwiftAction); };
            return new JObject { ["at"] = at, ["f"] = Time.frameCount, ["ticks"] = game.TimeController.GameTime.Ticks, ["paused"] = game.IsPaused, ["pair"] = owner?.Boundary.State.ToString(),
                ["sizes"] = new JArray(rider.Descriptor.State.Size.ToString(), mount.Descriptor.State.Size.ToString()), ["deferred"] = persistence.DeferredSaveCount,
                ["wait"] = persistence.LastSaveWaitOutcome?.ToString(), ["waitsFor"] = persistence.LastSaveWaitBlocker, ["scope"] = persistence.HasActiveSaveScope, ["round"] = controller.RoundNumber, ["turn"] = turn?.Unit.UniqueId, ["status"] = turn?.Status.ToString(),
                ["rider"] = actions(rider), ["mount"] = actions(mount), ["all"] = ClosingFighters(game) };
        }

        // Every pair the product's register still knows, ended ones that wait for the end of their round or owe a cleanup included.
        private JArray ClosingOwners()
        {
            var registry = relationship.World.Registry;
            return new JArray(registry.Owners.Concat(registry.EarlierWorldCleanupOwners).Select(owner => new JObject { ["id"] = owner.Id.ToString("D"), ["generation"] = owner.Generation,
                ["state"] = owner.State.ToString(), ["rider"] = owner.Rider?.UniqueId, ["mount"] = owner.Mount?.UniqueId }));
        }

        // What decides between two with one initiative as the game sorts each new round, and the saved fight does not hold: the initiative bonus, Dexterity and, last, the hash of
        // the object, which is another in every process (CombatController.UnitsOrderComaprer).
        private static JObject ClosingTies(Game game)
        {
            var all = new JObject();
            foreach (var unit in game.State.Units.Where(unit => unit.IsInCombat && unit.IsInState).OrderBy(unit => unit.UniqueId, StringComparer.Ordinal))
                all[unit.UniqueId] = new JArray(unit.Stats.Initiative.ModifiedValue, unit.Stats.Dexterity.ModifiedValue, unit.GetHashCode());
            return all;
        }

        // The pair, and the fight in the product's own saved form: roster, round, turn and what everybody has left. A pure read.
        private JObject ClosingState(Game game, UnitEntityData rider, UnitEntityData mount)
        {
            var state = BearBoarPair(game, rider, mount);
            state["row"] = ClosingRow(game, rider, mount, "state");
            state["fight"] = ClosingFightRecord.Of(persistence.ObserveCombat());
            state["owners"] = ClosingOwners();
            state["ties"] = ClosingTies(game);
            // The end of a growth takes Constitution, and hit points with it: a hurt is told by the damage.
            state["damage"] = new JObject { ["rider"] = rider.Damage, ["mount"] = mount.Damage };
            state["deferred"] = persistence.DeferredSaveCount;
            return state;
        }

        private IEnumerator ClosingPlanSave(Game game, CavalierClassGraph graph, JObject result)
        {
            closingWitness = new ClosingWitness(); result["events"] = closingWitness.Rows;
            try { yield return ClosingPlanSaveSteps(game, graph, result); }
            finally { ClosingUnwitness(); }
        }

        private IEnumerator ClosingPlanSaveSteps(Game game, CavalierClassGraph graph, JObject result)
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
            var clock = into["clock"] as JArray; if (clock == null) into["clock"] = clock = new JArray();
            long? from = null;
            yield return PlanWait(() =>
            {
                ResumeLoadedFight(game);
                ClosingClock(game, rider, mount, clock);
                var now = game.TimeController.GameTime.Ticks; if (from == null) from = now;
                return now - from >= 7 * TimeSpan.TicksPerSecond;
            }, 60, "seven seconds of the fight");
        }

        // One look in every frame. Nobody has an order, the party's AI is off and the enemy's brain asleep, in both processes: every clock can only run off.
        private void ClosingClock(Game game, UnitEntityData rider, UnitEntityData mount, JArray clock)
        {
            if (clock.Count >= 6000 || clock.Count != 0 && (int)clock.Last["f"] == Time.frameCount) return;
            var row = ClosingRow(game, rider, mount, "clock");
            clock.Add(new JObject { ["f"] = row["f"], ["ticks"] = row["ticks"], ["pair"] = row["pair"], ["all"] = row["all"] });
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
                if (turn?.Unit == null)
                {
                    // Between two turns, at least once: what the last one cost, before the next one's wait and its fresh start hide it.
                    if (turns.Count != 0 && turns.Last["over"] == null) turns.Last["over"] = new JObject { ["time"] = ClosingTime(controller), ["all"] = ClosingFighters(game) };
                    return false;
                }
                if (!ReferenceEquals(turn, seen))
                {
                    seen = turn;
                    turns.Add(new JObject { ["round"] = controller.RoundNumber, ["unit"] = turn.Unit.UniqueId, ["pair"] = relationship.World.Registry.FindActive(rider)?.Boundary.State.ToString() });
                }
                // Only the player's own turns wait for him; an enemy's is noted and left alone.
                if (!turn.Unit.IsDirectlyControllable || !Chunk7NativeFixture.ReadyForTurnInput(turn)) return false;
                if (turns.Last["ready"] == null) { var c = turn.Unit.CombatState.Cooldown; turns.Last["ready"] = new JArray(c.StandardAction, c.MoveAction, c.SwiftAction); turns.Last["all"] = ClosingFighters(game); }
                if (turn.Unit == rider && controller.RoundNumber > first) { into["until"] = Time.frameCount; return true; }
                if (ReferenceEquals(turn, ended) || !turn.Unit.Commands.Empty || turn.Unit.AreHandsBusyWithAnimation || !turn.CanEndTurnAndNoActing() || controller.WaitingForUI ||
                    Phase3dHorseScenarioTranche.GetPendingNextUnit(controller) != null) return false;
                turns.Last["ended"] = ClosingFighters(game);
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
            bearBoarCold["modeRefreshes"] = 0;
            closingWitness = new ClosingWitness(); bearBoarCold["events"] = closingWitness.Rows;
        }

        // The game forgets every lent switch as it reads its settings again, which a load does (SettingsRoot.HandleSettingsUpdated). Called from that very place, for the
        // run that lent it and only while it is lent: the lent value is put back, nothing is written.
        private bool ClosingRefreshed()
        {
            if (!ClosingReload || planMode == null || coldFinished) return false;
            bearBoarCold["modeRefreshes"] = (int)bearBoarCold["modeRefreshes"] + 1;
            return planMode.ReapplyTemporaryCacheAfterNativeRefresh();
        }

        private void ClosingReturn()
        {
            ClosingUnwitness();
            if (planMode == null) return;
            bearBoarCold["mode"] = PlanEndMode();
        }

        // Once, in the first frame in which the product has given the fight back.
        private void ClosingWatchLoad(Game game)
        {
            if (bearBoarCold["loaded"] != null)
            {
                // From here to the end of the seven seconds, without a gap; in turns the round itself is watched. A fight that comes back paused goes on now: the run
                // waits for the ordinary mode, and a pause would never let it come.
                ResumeLoadedFight(game);
                if (!planMode.TemporaryValue && closingPair != null) ClosingClock(game, closingPair[0], closingPair[1], (JArray)bearBoarCold["clock"]);
                return;
            }
            if (planMode != null && !planMode.TemporaryValueIsCurrent) throw new InvalidOperationException("The lent combat mode was lost before the fight came back");
            if (persistence.SemanticRestoreCount == 0 || persistence.CombatRestorationPending || persistence.LoadInFlight || IsLoadingProcessActive() ||
                game.Player?.IsInCombat != true || planMode.TemporaryValue && (!CombatController.IsInTurnBasedCombat() || game.TurnBasedCombatController.CurrentTurn == null) || !persistence.SaveEffectsReady()) return;
            var rider = game.State.Units.FirstOrDefault(unit => unit.UniqueId == request.BearBoarCold.RiderId); var mount = game.State.Units.FirstOrDefault(unit => unit.UniqueId == request.BearBoarCold.MountId);
            if (rider?.View == null || mount?.View == null) return;
            bearBoarCold["loaded"] = ClosingState(game, rider, mount);
            closingPair = new[] { rider, mount };
            if (!planMode.TemporaryValue) bearBoarCold["clock"] = new JArray();
        }

        private UnitEntityData[] closingPair;

        // What the game asks before it ends a fight (UnitLifeController, UnitCombatLeaveController, UnitGroup.IsInCombat), and what this run asks besides. A pure read.
        private JObject ClosingEnding(Game game, UnitEntityData target)
        {
            var controller = game.TurnBasedCombatController; var state = target.Descriptor.State; var turn = controller.CurrentTurn;
            return new JObject { ["f"] = Time.frameCount, ["ticks"] = game.TimeController.GameTime.Ticks, ["mode"] = game.CurrentMode.ToString(), ["paused"] = game.IsPaused, ["waitsForUi"] = (bool)controller.WaitingForUI,
                ["inCombat"] = game.Player.IsInCombat, ["inTurns"] = CombatController.IsInTurnBasedCombat(), ["passing"] = CombatController.IsPassing(), ["hasEnemy"] = controller.HasEnemyInCombat, ["hadEnemy"] = controller.HadEnemyAtSomePoint,
                ["turn"] = turn?.Unit.UniqueId, ["status"] = turn?.Status.ToString(), ["roster"] = new JArray(controller.SortedUnits.Select(unit => unit.UniqueId)),
                ["target"] = new JObject { ["life"] = state.LifeState.ToString(), ["finally"] = state.IsFinallyDead, ["killing"] = state.ForceKill, ["awake"] = game.State.AwakeUnits.Contains(target), ["inState"] = target.IsInState, ["inCombat"] = target.IsInCombat },
                ["fighting"] = new JArray(game.State.Units.Where(unit => unit.IsInCombat).Select(unit => new JObject { ["id"] = unit.UniqueId, ["offensive"] = unit.HasOffensiveCommand() })),
                // The registered groups themselves, those without a fighter left included: a unit's own Group would join it to one again.
                ["groups"] = new JArray(game.UnitGroups.Where(group => group.IsInCombat || Enumerable.Range(0, group.Count).Any(index => group[index]?.IsInCombat == true)).Select(group => new JObject { ["id"] = group.Id, ["inCombat"] = (bool)group.IsInCombat, ["counted"] = group.IsInCombat.GuardCount, ["timer"] = group.LeaveCombatTimer,
                    ["units"] = group.Count, ["fighters"] = new JArray(Enumerable.Range(0, group.Count).Where(index => group[index]?.IsInCombat == true).Select(index => (object)group[index].UniqueId).ToArray()) })),
                ["transition"] = nativeControls.HasUnsettledRelationshipTransition, ["poisoned"] = nativeControls.PoisonedExecutionContextCount, ["activation"] = pairedActivationPresentProvider(), ["partner"] = pairedPartnerContextPresentProvider() };
        }

        private IEnumerator ClosingColdSteps(Game game, UnitEntityData rider, UnitEntityData mount)
        {
            var quiet = 0;
            yield return PlanWait(() =>
            {
                ClosingWatchLoad(game);
                quiet = !IsLoadingProcessActive() && persistence.ControlPlacementSettled && !persistence.CombatRestorationPending && !nativeControls.HasUnsettledRelationshipTransition ? quiet + 1 : 0;
                // The fight can be written down only between two actions, and in real time the enemy may be striking just now.
                return quiet >= 30 && persistence.SaveEffectsReady();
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
            var ending = new JArray(); bearBoarCold["ending"] = ending; var began = Time.frameCount;
            target.Descriptor.State.ForceKill = true;
            yield return PlanWait(() =>
            {
                ResumeLoadedFight(game);
                var over = target.Descriptor.State.IsDead && !game.Player.IsInCombat && PlanControlsSettled();
                // Every one of the first frames, then one in thirty, and always the latest, also when the wait runs out: a fight that does not end says why.
                var now = ClosingEnding(game, target); now["over"] = over; now["settled"] = PlanControlsSettled(); bearBoarCold["endingLatest"] = now;
                if (over || Time.frameCount - began < 10 || Time.frameCount % 30 == 0 && ending.Count < 200) ending.Add(now.DeepClone());
                return over;
            }, 40, "the end of the loaded fight");
            yield return PlanFrames(10);
            bearBoarCold["dismountOrdered"] = false;
            var end = BearBoarPair(game, rider, mount); end["owners"] = ClosingOwners();
            bearBoarCold["final"] = new JObject { ["state"] = end, ["row"] = PlanSeatRow(rider, false) };
            bearBoarCold["restorationAfter"] = BearBoarRestoration();
            bearBoarCold["controls"] = ChallengeControlCounters();
            bearBoarCold["finished"] = true;
        }
    }
}
