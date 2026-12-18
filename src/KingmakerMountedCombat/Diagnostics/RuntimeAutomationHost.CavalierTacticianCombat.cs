using System;
using System.Collections;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Cavalier Sprint 03A combat action economy (lab-only; review R4.4, charter C03A-2; reached only from the guarded combat fixture for
    // cav03-tactician-combat-01/-02). A command label and a lower daily pool establish different facts, so every command records the
    // native action-economy state of its caster before and after it. Two Cavaliers are hired through the real level-up path: A to 9
    // (Greater Tactician: the swift form beside Challenge), B at 1 (the standard form only). In turn-based combat against one disposable
    // hostile: A's first turn, the Tactician swift share then Challenge; A's next turn, Challenge then the swift share; B's turn, one
    // standard share. Observation only: the engine owns every action budget, use and turn. Nothing here grants, refunds, clears, replays
    // or synthesizes an action or a use and nothing calls the native Prepare; the turn-based and automatic-End input preferences are
    // set in cache for the run and restored exactly, as the Sprint 02 turn-based Strike does; the two native rests are recorded.
    //
    // Native 2.1.7b contracts read (decompiled, read-only): UnitActionController.TickCommandTurnBased finishes a not-yet-started
    // command with ForceFinishForTurnBased(ResultType.Success) and clears the queue when its caster is in combat and
    // UnitCombatState.HasCooldownForCommand(command) holds (an unavailable ability is interrupted before that test instead);
    // UnitCommand.ForceFinish then sets IsActed although the command never ran: no act event (HandleUnitCommandDidAct) and no cooldown;
    // HasCooldownForCommand(CommandType) in turn-based combat is SwiftAction > 0 for Swift and !HasStandardAction() (or a running Move)
    // for Standard; UnitActionController.UpdateCooldowns calls UnitEntityData.UpdateCooldowns at the act, which adds 6 s to the
    // standard or swift cooldown; UnitCombatCooldownsController decrements cooldowns in turn-based combat only while time passes
    // between turns; TurnController.Prepare clears the cooldowns at the start of each turn; with AutoEndTurn off a directly
    // controllable unit keeps acting (TurnController.HasExtraAction). In real time ShouldStartCommand only delays a command while its
    // cooldown runs, so contention there is a delay, not a refusal (not observed by this scenario).
    internal sealed partial class RuntimeAutomationHost
    {
        // 1: each command's turn, native action state, pools, shares and act events (never run live). 2 (Pro review 2, F2): each command's
        // planned lease step, its pending frames and its settlement, and the main character outside both casters' ranges.
        private const int TacticianCombatVersion = 2;

        // The native action-economy state of one unit (UnitCombatState.Cooldown, the native predicates and the turn-based restrictions).
        private static JObject TacticianActions(UnitEntityData unit)
        {
            var combat = unit.CombatState;
            var cooldown = combat.Cooldown;
            var move = unit.Commands.GetCommand(UnitCommand.CommandType.Move);
            return new JObject { ["standard"] = cooldown.StandardAction, ["move"] = cooldown.MoveAction, ["swift"] = cooldown.SwiftAction,
                ["blockStandard"] = combat.HasCooldownForCommand(UnitCommand.CommandType.Standard), ["blockMove"] = combat.HasCooldownForCommand(UnitCommand.CommandType.Move),
                ["blockSwift"] = combat.HasCooldownForCommand(UnitCommand.CommandType.Swift), ["hasStandard"] = unit.HasStandardAction(),
                ["hasMove"] = unit.HasMoveAction(), ["hasSwift"] = unit.HasSwiftAction(), ["standardRestricted"] = unit.IsStandardActionRestricted(),
                ["moveRestricted"] = unit.IsMoveActionRestricted(), ["moveRunning"] = move != null && move.IsRunning, ["surprising"] = unit.IsSurprising(),
                ["canAct"] = combat.CanActInCombat, ["inCombat"] = unit.IsInCombat, ["stateCanAct"] = unit.Descriptor.State.CanAct,
                ["nauseated"] = unit.Descriptor.State.HasCondition(UnitCondition.Nauseated) };
        }

        // The control's native range facts for one caster; a control that could receive its share stops the run before any command.
        private static JObject TacticianControlRange(UnitEntityData caster, UnitEntityData control)
        {
            var row = TacticianRange(caster, control);
            if ((bool)row["inRange"] || (string)row["refusal"] != "OutOfRange") throw new InvalidOperationException("The main character is within share range of " + caster.UniqueId);
            return new JObject { ["caster"] = caster.UniqueId, ["row"] = row };
        }

        // Both daily pools of one unit and its own live Challenge mark.
        private static JObject TacticianPools(UnitEntityData unit, CavalierClassGraph graph)
        {
            var d = unit.Descriptor;
            return new JObject { ["id"] = unit.UniqueId, ["tactician"] = d.Resources.GetResourceAmount(graph.TacticianResource),
                ["tacticianMax"] = graph.TacticianResource.GetMaxAmount(d), ["challenge"] = d.Resources.GetResourceAmount(graph.ChallengeResource),
                ["challengeMax"] = graph.ChallengeResource.GetMaxAmount(d), ["mark"] = CavalierChallengeService.LiveMarkOf(unit, graph.ChallengeMark)?.UniqueId,
                ["marks"] = CavalierChallengeService.Current.Count };
        }

        // The native turn-based turn (a new TurnController per turn: CombatController.StartTurn).
        private static JObject TacticianTurn(Game game)
        {
            var controller = game.TurnBasedCombatController;
            var turn = controller.CurrentTurn;
            return new JObject { ["turnBased"] = CombatController.IsInTurnBasedCombat(), ["round"] = controller.RoundNumber, ["unit"] = turn?.Unit?.UniqueId,
                ["status"] = turn?.Status.ToString(), ["token"] = turn == null ? 0 : RuntimeHelpers.GetHashCode(turn), ["acting"] = turn != null && turn.IsActing };
        }

        // Wait for the actor's next turn (a turn other than the one given), ending every other directly controllable turn through the
        // native End input, exactly as the turn-based Strike does. Only the observed units may take such a turn.
        private IEnumerator TacticianCombatTurn(Game game, UnitEntityData actor, TurnController after, UnitEntityData[] known, JArray ended)
        {
            var controller = game.TurnBasedCombatController;
            TurnController endedTurn = null;
            var started = elapsedSeconds;
            while (true)
            {
                fixtureStepStarted = elapsedSeconds;
                if (elapsedSeconds - started > 150) throw new InvalidOperationException("The turn of " + actor.UniqueId + " never came");
                if (!fixtureTargets.RefreshBidirectionalCombatMemoryLease())
                    throw new InvalidOperationException("The combat memory lease changed: " + fixtureTargets.LastCombatMemoryLeaseFailure);
                if (!CombatController.IsInTurnBasedCombat() || !game.Player.IsInCombat) throw new InvalidOperationException("Turn-based combat ended early");
                var turn = controller.CurrentTurn;
                var unit = turn?.Unit;
                if (unit != null && ReferenceEquals(unit, actor) && !ReferenceEquals(turn, after) && Chunk7NativeFixture.ReadyForTurnInput(turn) &&
                    actor.Commands.Empty && !actor.AreHandsBusyWithAnimation) yield break;
                if (unit != null && !ReferenceEquals(turn, endedTurn) && unit.IsDirectlyControllable && unit.Commands.Empty && !unit.AreHandsBusyWithAnimation &&
                    turn.CanEndTurnAndNoActing() && !controller.WaitingForUI && Phase3dHorseScenarioTranche.GetPendingNextUnit(controller) == null)
                {
                    if (!known.Contains(unit)) throw new InvalidOperationException("Foreign turn");
                    game.PauseBind();
                    endedTurn = turn;
                    ended.Add(new JObject { ["unit"] = unit.UniqueId, ["round"] = controller.RoundNumber });
                }
                yield return null;
            }
        }

        // One command on the caster's own turn: the native state before, the dispatch, the act events, the native state after.
        private IEnumerator TacticianCombatCommand(Game game, CavalierClassGraph graph, UnitEntityData caster, AbilityData data, UnitEntityData target,
            string kind, string step, UnitEntityData[] observed, JObject into)
        {
            // Challenge names the foe; the Tactician share is personal (the caster), as TacticianCast casts it.
            var wrapper = new TargetWrapper(kind == "challenge" ? target : caster);
            into["kind"] = kind;
            into["caster"] = caster.UniqueId;
            into["ability"] = data.Blueprint.AssetGuid;
            into["target"] = wrapper.Unit.UniqueId;
            into["abilityAction"] = data.ActionType.ToString();
            into["runtimeAction"] = data.RuntimeActionType.ToString();
            into["available"] = data.IsAvailableForCast;
            into["canTarget"] = data.CanTarget(wrapper);
            into["range"] = new JArray(observed.Select(u => TacticianRange(caster, u)));
            into["turnBefore"] = TacticianTurn(game);
            into["nativeBefore"] = TacticianActions(caster);
            into["poolsBefore"] = TacticianPools(caster, graph);
            into["everyBefore"] = TacticianEveryShare();
            into["gameSecondsBefore"] = game.TimeController.GameTime.TotalSeconds;
            var command = new UnitUseAbility(data, wrapper);
            into["commandType"] = command.Type.ToString();
            into["runFault"] = JValue.CreateNull();
            into["interruptedUnfinished"] = false;
            // The hires are ordinary party members under the target service's AI lease, which refuses any pending command on every refresh.
            // Only this step of the declared plan, and only this command instance, is admitted while it is pending.
            var lease = fixtureTargets.NonPairPartyAiLease;
            into["planned"] = step;
            into["settled"] = false;
            if (!lease.BeginPlannedMemberCommand(caster, step, command)) throw new InvalidOperationException("The lease refused the planned command " + step + ": " + lease.LastError);
            var settled = false;
            try
            {
                using (var act = new ChallengeActObservation(command))
                {
                    into["acts"] = act.Acts;
                    into["dispatchFrame"] = Time.frameCount;
                    try { caster.Commands.Run(command); }
                    catch (Exception error) { into["runFault"] = error.GetType().Name + ": " + error.Message; }
                    // The other native turn-based refusals (UnitActionController.TickCommandTurnBased): a caster that cannot act or is nauseated, an
                    // ignored cooldown, or a command not close enough (the approach path). Read once the command is bound to its executor.
                    into["ignoreCooldown"] = command.IsIgnoreCooldown;
                    into["enoughClose"] = command.Executor != null && command.IsUnitEnoughClose;
                    into["foeDistance"] = Vector3.Distance(caster.Position, target.Position);
                    var started = elapsedSeconds;
                    var pending = 0;
                    // Until the command is finished and has left its native slot (a natively refused one does both: ForceFinish
                    // marks it acted, with no act event and no cooldown); not after a dispatch fault.
                    while (into["runFault"].Type == JTokenType.Null && (!command.IsFinished || !caster.Commands.Empty) && elapsedSeconds - started < 20)
                    {
                        pending++;
                        fixtureStepStarted = elapsedSeconds;
                        if (!fixtureTargets.RefreshBidirectionalCombatMemoryLease())
                            throw new InvalidOperationException("The combat memory lease changed: " + fixtureTargets.LastCombatMemoryLeaseFailure);
                        yield return null;
                    }
                    into["pendingFrames"] = pending;
                    into["acted"] = command.IsActed;
                    into["finished"] = command.IsFinished;
                    into["result"] = command.Result.ToString();
                    into["commandSpell"] = command.Spell?.Blueprint?.AssetGuid;
                    into["commandExecutor"] = command.Executor?.UniqueId;
                    if (!command.IsFinished)
                    {
                        caster.Commands.InterruptAll(own => ReferenceEquals(own, command));
                        into["interruptedUnfinished"] = true;
                    }
                    into["finishFrame"] = Time.frameCount;
                }
                settled = lease.EndPlannedMemberCommand(caster, step);
                into["settled"] = settled;
                if (!settled) throw new InvalidOperationException("The planned command " + step + " did not settle back into the lease: " + lease.LastError);
            }
            finally
            {
                // A fault mid-command: interrupt only this planned command and admit nothing more; the target service's cleanup then
                // restores every AI flag and verifies it once the slots are empty.
                if (!settled) { try { caster.Commands.InterruptAll(own => ReferenceEquals(own, command)); } finally { lease.AbandonPlannedMemberCommands(); } }
            }
            into["gameSecondsAfter"] = game.TimeController.GameTime.TotalSeconds;
            into["turnAfter"] = TacticianTurn(game);
            into["nativeAfter"] = TacticianActions(caster);
            into["poolsAfter"] = TacticianPools(caster, graph);
            into["everyAfter"] = TacticianEveryShare();
        }

        private static AbilityData TacticianCombatChallenge(UnitEntityData caster, CavalierClassGraph graph) =>
            caster.Descriptor.Abilities.Enumerable.Single(value => ReferenceEquals(value.Blueprint, graph.ChallengeAbility)).Data;

        private static AbilityData TacticianCombatVariant(UnitEntityData caster, CavalierClassGraph graph, bool swift)
        {
            var feat = caster.Descriptor.Progression.GetSelections(graph.TacticianSelection, 1).Single();
            var variant = graph.TacticianVariants[(swift ? graph.TeamworkFeats.Length : 0) + Array.IndexOf(graph.TeamworkFeats, feat)];
            return new AbilityData(caster.Descriptor.Abilities.GetAbility(variant.Parent).Data, variant);
        }

        // One turn of commands, in order, on the actor's next own turn.
        private IEnumerator TacticianCombatPair(Game game, CavalierClassGraph graph, UnitEntityData actor, TurnController after, UnitEntityData[] known,
            JArray ended, UnitEntityData target, UnitEntityData[] observed, string key, params string[] kinds)
        {
            var wait = TacticianCombatTurn(game, actor, after, known, ended);
            while (wait.MoveNext()) yield return null;
            var record = new JObject { ["actor"] = actor.UniqueId, ["turn"] = TacticianTurn(game) };
            var commands = new JArray();
            record["commands"] = commands;
            tactician[key] = record;
            tacticianCombatTurn = game.TurnBasedCombatController.CurrentTurn;
            foreach (var kind in kinds)
            {
                var row = new JObject();
                commands.Add(row);
                var data = kind == "challenge" ? TacticianCombatChallenge(actor, graph) : TacticianCombatVariant(actor, graph, kind == "swift");
                var step = TacticianCombatCommand(game, graph, actor, data, target, kind, key + "." + kind, observed, row);
                try { while (step.MoveNext()) yield return null; }
                finally { (step as IDisposable)?.Dispose(); }
            }
        }

        private TurnController tacticianCombatTurn;

        // Restores the turn-based preference and returns whether the delivery, the persisted value and the raw cache are all as before.
        private static bool TurnModeRestored(NativeModeTransitionProbe mode)
        {
            var prior = mode.OriginalRawCacheHadValue ? (bool?)mode.OriginalValue : null;
            mode.Dispose();
            return mode.TemporaryDeliveryAttempted == mode.RestoreDeliveryCompleted &&
                (mode.TemporaryDeliveryAttempted ? mode.PersistedValueUnchanged : mode.PersistedMatchesOriginal) && prior == mode.CurrentRawCacheValue;
        }

        private IEnumerator TacticianCombat(Game game, CavalierClassGraph graph)
        {
            fixtureEvidence["tactician"] = tactician;
            tactician["recordVersion"] = TacticianRecordVersion;
            tactician["combatVersion"] = TacticianCombatVersion;
            tactician["teamwork"] = TacticianTeamwork(graph);
            var owner = fixtureAdmission.Rider;
            var horse = fixtureAdmission.Horse;
            var main = game.Player.MainCharacter.Value;
            tactician["olderCheckpoint"] = TacticianFacts(owner, graph);
            var hires = TacticianHires(game, graph, 2, 9, null, new[] { 9, 1 }, new[] { 9, 1 });
            try { while (hires.MoveNext()) yield return null; }
            finally { (hires as IDisposable)?.Dispose(); }
            var a = tacticianHired[0];
            var b = tacticianHired[1];
            var feat = a.Descriptor.Progression.GetSelections(graph.TacticianSelection, 1).Single();
            tactician["feat"] = feat.AssetGuid + "/" + feat.name;
            // Levelling raises the native maxima without filling the pools; one native rest per hire fills them (recorded).
            var rests = new JArray();
            tactician["rests"] = rests;
            foreach (var hire in new[] { a, b })
            {
                var rest = new JObject { ["id"] = hire.UniqueId, ["before"] = TacticianPools(hire, graph) };
                Kingmaker.Controllers.Rest.RestController.ApplyRest(hire.Descriptor);
                rest["after"] = TacticianPools(hire, graph);
                rests.Add(rest);
            }
            var all = new[] { owner, horse, a, a.Descriptor.Pet, b, b.Descriptor.Pet, main };
            // A at the origin, the owner 2-3 m and B 3.2-4.4 m away (both visible), away from any other ally.
            var place = TacticianPlace(a, new[] { new[] { 2f, 3f, 1f }, new[] { 3.2f, 4.4f, 1f } }, "layout", all);
            a.Position = place[0];
            owner.Position = place[1];
            b.Position = place[2];
            // The main character is the unchanged ordinary control: beyond the 30-foot range of A and of B (at most 4.4 m from A), so neither
            // share can reach it. Its native range facts for both casters are recorded here and again at every command.
            main.Position = TacticianClearPoint(a.Position, b.Position, CavalierTacticianRules.ShareRangeFeet.Feet().Meters + main.View.Corpulence + 1f, place);
            var settle = TacticianFrames(10); while (settle.MoveNext()) yield return null;
            tactician["control"] = new JArray(TacticianControlRange(a, main), TacticianControlRange(b, main));
            tactician["beforeCombat"] = TacticianWorld(graph, all);
            var rewardsBefore = FixtureRewards(game, owner);
            tactician["rewardsBefore"] = rewardsBefore;
            var mode = new NativeModeTransitionProbe(true);
            Phase3dHorseScenarioTranche.NativeAutomaticEndProbe autoEnd = null;
            try
            {
                tactician["mode"] = new JObject { ["original"] = mode.OriginalValue, ["temporary"] = mode.TemporaryValue, ["changed"] = mode.TransitionRequired };
                mode.DispatchTemporaryValueIfRequired();
                autoEnd = new Phase3dHorseScenarioTranche.NativeAutomaticEndProbe(false);
                var waited = elapsedSeconds;
                while (!mode.TemporaryValueIsCurrent)
                {
                    fixtureStepStarted = elapsedSeconds;
                    if (elapsedSeconds - waited > 20) throw new InvalidOperationException("Turn-based mode never became current");
                    yield return null;
                }
                fixtureAdmission.AssertLive();
                // The foundation pair under the fixture AI lease (case 1's), every other party member under the target service's lease.
                fixturePair = new[] { owner, horse };
                var rawAi = PartyAi;
                if (rawAi?.FieldType != typeof(bool)) throw new InvalidOperationException("The native AI field changed.");
                fixturePairAi = new ScopedDiagnosticAiLease<UnitEntityData>(unit => unit.UniqueId,
                    unit => fixturePair.Contains(unit) && unit.IsInState && unit.Group == owner.Group && unit.Group.IsPlayerParty,
                    unit => unit.Commands.Empty, unit => (bool)rawAi.GetValue(unit), unit => unit.IsAIEnabled, (unit, value) => unit.IsAIEnabled = value);
                fixturePairAi.Acquire(fixturePair);
                var leased = new[] { a, a.Descriptor.Pet, b, b.Descriptor.Pet, main };
                var originalAi = leased.Select(unit => (bool)rawAi.GetValue(unit)).ToArray();
                fixtureTargets = new DiagnosticCombatTargetService(logger, false);
                var target = fixtureTargets.SpawnForCavalier(fixtureAdmission, ChallengeTargetPoint(owner, a, true, main, b));
                tactician["foe"] = new JObject { ["id"] = target.UniqueId, ["blueprint"] = target.Blueprint.AssetGuid, ["group"] = fixtureTargets.CreatedRuntimeGroupId,
                    ["noLoot"] = fixtureTargets.TargetHasNoLoot, ["noXp"] = fixtureTargets.NoExperienceReward, ["hostile"] = fixtureTargets.BidirectionalHostilityVerified,
                    ["distanceA"] = Vector3.Distance(a.Position, target.Position), ["distanceB"] = Vector3.Distance(b.Position, target.Position) };
                waited = elapsedSeconds;
                while (!fixtureTargets.PrepareForPlayerClick(target))
                {
                    fixtureStepStarted = elapsedSeconds;
                    if (elapsedSeconds - waited > 20) throw new InvalidOperationException("The foe never became targetable");
                    yield return null;
                }
                // Every command the two hires will run: A's four, then B's one. The lease refuses any other.
                if (!fixtureTargets.NonPairPartyAiLease.DeclareMemberCommandPlan(new[] { a, a, a, a, b },
                    new[] { "shareFirst.swift", "shareFirst.challenge", "challengeFirst.challenge", "challengeFirst.swift", "standardForm.standard" }))
                    throw new InvalidOperationException("The hires' command plan was refused: " + fixtureTargets.NonPairPartyAiLease.LastError);
                if (!fixtureTargets.QueueBidirectionalCombatMemory(owner, target)) throw new InvalidOperationException("Owner/foe memory failed");
                waited = elapsedSeconds;
                while (!game.Player.IsInCombat || !a.IsInCombat || !b.IsInCombat || !target.IsInCombat || !CombatController.IsInTurnBasedCombat())
                {
                    fixtureStepStarted = elapsedSeconds;
                    if (elapsedSeconds - waited > 30) throw new InvalidOperationException("Turn-based combat with both hires never started");
                    if (!fixtureTargets.RefreshBidirectionalCombatMemoryLease())
                        throw new InvalidOperationException("The combat memory lease changed: " + fixtureTargets.LastCombatMemoryLeaseFailure);
                    yield return null;
                }
                var known = all.Concat(new[] { target }).ToArray();
                var ended = new JArray();
                tactician["endedTurns"] = ended;
                // A's first turn: the swift share first, then Challenge. A Challenge first would leave A's own mark, which the product's
                // target checker refuses on the next turn, so the Challenge-first order runs on the second turn, before any mark exists.
                var first = TacticianCombatPair(game, graph, a, null, known, ended, target, known, "shareFirst", "swift", "challenge");
                try { while (first.MoveNext()) yield return null; }
                finally { (first as IDisposable)?.Dispose(); }
                var firstTurn = tacticianCombatTurn;
                var second = TacticianCombatPair(game, graph, a, firstTurn, known, ended, target, known, "challengeFirst", "challenge", "swift");
                try { while (second.MoveNext()) yield return null; }
                finally { (second as IDisposable)?.Dispose(); }
                // B's next turn after A's second: one standard share.
                var standard = TacticianCombatPair(game, graph, b, null, known, ended, target, known, "standardForm", "standard");
                try { while (standard.MoveNext()) yield return null; }
                finally { (standard as IDisposable)?.Dispose(); }
                tactician["afterCommands"] = TacticianWorld(graph, all);
                tactician["everyAfterCommands"] = TacticianEveryShare();
                waited = elapsedSeconds;
                while (!fixtureTargets.DestroyAndVerify())
                {
                    fixtureStepStarted = elapsedSeconds;
                    if (elapsedSeconds - waited > 20) throw new InvalidOperationException("The foe was not removed");
                    yield return null;
                }
                waited = elapsedSeconds;
                while (game.Player.IsInCombat || a.IsInCombat || b.IsInCombat || owner.IsInCombat)
                {
                    fixtureStepStarted = elapsedSeconds;
                    if (elapsedSeconds - waited > 30) throw new InvalidOperationException("Combat did not end after the foe was removed");
                    yield return null;
                }
                tactician["afterCombat"] = new JObject { ["inCombat"] = game.Player.IsInCombat, ["turnBased"] = CombatController.IsInTurnBasedCombat(),
                    ["marks"] = CavalierChallengeService.Current.Count, ["markOfA"] = CavalierChallengeService.LiveMarkOf(a, graph.ChallengeMark)?.UniqueId,
                    ["poolsA"] = TacticianPools(a, graph), ["poolsB"] = TacticianPools(b, graph) };
                tactician["rewardsAfter"] = FixtureRewards(game, owner);
                // The target service has returned every leased flag; the native end of turn-based combat (CombatController.HandleCombatEnd) then
                // turns AI on for every controllable character, so any flag that was off is returned once more. Recorded per unit.
                var flags = new JArray();
                for (var i = 0; i < leased.Length; i++)
                {
                    var row = new JObject { ["id"] = leased[i].UniqueId, ["original"] = originalAi[i], ["afterCombat"] = (bool)rawAi.GetValue(leased[i]) };
                    if ((bool)row["afterCombat"] != originalAi[i]) leased[i].IsAIEnabled = originalAi[i];
                    row["final"] = (bool)rawAi.GetValue(leased[i]);
                    flags.Add(row);
                }
                tactician["aiFlags"] = flags;
            }
            finally
            {
                try { autoEnd?.Dispose(); }
                finally
                {
                    tactician["modeRestored"] = TurnModeRestored(mode);
                    tactician["autoEndRestored"] = autoEnd != null && autoEnd.Restored && autoEnd.MatchesOriginal;
                }
            }
            tactician["final"] = TacticianWorld(graph, all);
            tactician["everyFinal"] = TacticianEveryShare();
            if (!(bool)tactician["modeRestored"] || !(bool)tactician["autoEndRestored"]) throw new InvalidOperationException("Turn-based mode restoration");
        }
    }
}
