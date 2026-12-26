using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Cavalier Sprint 03 combined party and persistence (lab-only; reached only from the guarded combat fixture for the declared save
    // runs and from the isolated cold reload for the declared cold runs). The save run hires two Cavaliers through the real level-up
    // path (S5 to level 5: Banner; S20 to level 20: Greater Banner; S20's first Tactician pick is S5's feat, so S20 is a permanent
    // owner of the shared feat), places them, the foundation owner and Horse, the main character (no teamwork feat) and the hires'
    // Horses within 4.5 m of S5 (inside both Banners and both 30-foot shares), spawns the persistence-fixture hostile (a borrowed native
    // hostile faction, saved with the world) 7-9 m from S5, casts S5's standard share and S20's swift share of that feat, records the
    // state and native rule probes, then writes exactly one guarded Manual through the checkpoint path (no combat). The cold run loads
    // that Manual and records the same state on the first eligible frame, the settled frame and three seconds later, the probes again,
    // every share expiry in real time and the final state. Observation only, except positions, the casts, one native rest per hire and
    // the save itself.
    internal sealed partial class RuntimeAutomationHost
    {
        private readonly JObject party = new JObject();
        private IEnumerator partyCold;
        private bool partyPeaceHeld;
        private bool PartyReload => request.Scenario == RuntimeRequest.PartyCold || OwnReload;
        private static readonly FieldInfo PartyAi = typeof(UnitEntityData).GetField("m_AiEnabled", BindingFlags.Instance | BindingFlags.NonPublic);

        // The hostile stands inside the party's native vision, so UnitMemoryController.Tick would fill both groups' memory and
        // UnitCombatJoinController start combat by itself. Its own process-static counting guard (Peaceful, as native PeacefulZone
        // holds it) stops exactly that tick; areas, buffs, commands and factions never read it. Held once from before the spawn or
        // the load, released once: when turn-based mode is current, else at the finish after the hostile is gone. Each change logs
        // the guard's count before and after.
        private void PartyPeace(bool hold)
        {
            if (hold == partyPeaceHeld) return;
            var guard = Kingmaker.Controllers.Units.UnitMemoryController.Peaceful;
            var before = guard.GuardCount;
            guard.Value = partyPeaceHeld = hold;
            var log = MammothComparison ? publicEvidence : PartyReload ? party : fixtureAdmission.Plan ? plan : tactician;
            if (hold) log["peace"] = new JArray();
            ((JArray)log["peace"]).Add(before);
            ((JArray)log["peace"]).Add(guard.GuardCount);
            // A loaded hostile outlives the release: the finish then leaves the game paused, never live combat.
            if (!hold && (party["first"] != null || request.Scenario == CavalierPublic.CompareCold)) coldPause = true;
        }

        // Every party character, their pets, then the hostile (by id); the observed set of both runs.
        private static UnitEntityData[] PartyUnits(Game game, string hostile)
        {
            var people = game.Player.PartyCharacters.Select(u => u.Value).Where(u => u != null).ToArray();
            return people.Concat(people.Select(u => u.Descriptor.Pet).Where(p => p != null))
                .Concat(game.State.Units.Where(u => u != null && u.UniqueId == hostile)).ToArray();
        }

        // One state record: game time, combat and pause, each unit's Tactician facts (fact instances with rank, shares with remaining
        // time and carried instance) and Banner facts (effects with caster and area, Banner rule listeners), the range facts to each
        // Banner source, the live Banner areas with their native member lists and the area-wide Banner and share census.
        private static JObject PartyState(Game game, CavalierClassGraph graph, UnitEntityData[] all)
        {
            if (PartyAi?.FieldType != typeof(bool)) throw new InvalidOperationException("The native AI field changed.");
            var sources = all.Where(u => u.Descriptor.Progression.Features.HasFact(graph.Banner)).ToArray();
            return new JObject { ["frame"] = Time.frameCount, ["gameSeconds"] = game.TimeController.GameTime.TotalSeconds,
                ["inCombat"] = game.Player.IsInCombat, ["paused"] = game.IsPaused, ["peaceful"] = Kingmaker.Controllers.Units.UnitMemoryController.Peaceful.Value, ["tactician"] = TacticianWorld(graph, all),
                ["banner"] = new JArray(all.Select(u => BannerFacts(u, graph))), ["range"] = new JArray(sources.SelectMany(s => all.Select(u => BannerRange(graph, s, u)))),
                ["areas"] = BannerAreas(graph), ["census"] = BannerCensus(graph), ["everyShare"] = TacticianEveryShare(),
                // The serialized lab lease flags (UnitEntityData m_AiEnabled, IsBrainActive, Sleepless): id/ai/brain/sleepless.
                ["flags"] = new JArray(all.Select(u => u.UniqueId + "/" + PartyAi.GetValue(u) + "/" + u.IsBrainActive + "/" + u.Sleepless)) };
        }

        // Each expiry record's world, with the combat state at that sample appended to calm (one entry per record).
        private static Func<UnitEntityData[], JArray> PartyWorld(Game game, CavalierClassGraph graph, JArray calm) =>
            u => { calm.Add(!game.Player.IsInCombat); return TacticianWorld(graph, u); };

        // The cold run's custody, every frame: the one-load authority held and bound, the loaded plan exact, saves in the root.
        private void PartyCustody(Game game)
        {
            var a = coldIsolation.Authority;
            // Only an ended turn may pause (the native End input); a paused real-time wait would never finish.
            if (game.IsPaused && party["rounds"] == null) throw new InvalidOperationException("Party paused");
            if (game.CutsceneLock || !coldIsolation.RuntimeAuthorityHeld || !saveAuthorization.IsExactPersistenceScope(a) || !NativePersistenceIsolation.IsExactAuthority(a) ||
                !a.MatchesLoadedIsolatedCampaignColdPlan(request.CavalierCold.Manual.FileName, request.CavalierCold.Manual.Sha256, game.Player.GameId) ||
                game.SaveManager.SavePath != a.Root) throw new InvalidOperationException("Party cold custody");
        }

        // The cold ride has the launcher's live phase and a read-only load scope.
        // It never acquires the plan writer's publication or save authority.
        private void LionRideLive(Game game)
        {
            if (!PlanHeld()) throw new InvalidOperationException("Lion cold action lost its launch phase or transaction lock");
            PartyCustody(game);
            if (game.Player.IsInCombat || SavesOutstanding(out _) != null)
                throw new InvalidOperationException("Lion cold action encountered combat or a save");
        }

        // Native Will saves (Banner probe contexts) and attack rolls (an ally target, never the hostile) for every party unit. A handler
        // with a lasting response skips its category for the whole party; into["probeGuard"] names each (unit:fact:component).
        private static JArray PartyProbes(CavalierClassGraph graph, UnitEntityData[] all, UnitEntityData main, UnitEntityData other, string hostile, JObject into)
        {
            var units = all.Where(u => u.UniqueId != hostile).ToArray();
            var probes = BannerSaveKinds.Select(k => BannerProbe(graph, k.Value)).ToArray();
            try
            {
                var save = BannerBlockers(units, BannerSaveBlockers, false, true);
                var attack = BannerBlockers(units, BannerAttackBlockers, true, true);
                into["probeGuard"] = new JObject { ["save"] = save, ["attack"] = attack };
                var saves = save.Count == 0;
                var attacks = attack.Count == 0;
                return new JArray(units.Select(u => BannerMeasureUnit(graph, u, ReferenceEquals(u, main) ? other : main, probes, saves, attacks)));
            }
            finally { BannerDestroy(probes); }
        }

        private IEnumerator PartySave(Game game, CavalierClassGraph graph)
        {
            fixtureEvidence["party"] = tactician;
            tactician["recordVersion"] = 1;
            tactician["teamwork"] = TacticianTeamwork(graph);
            var owner = fixtureAdmission.Rider;
            var main = game.Player.MainCharacter.Value;
            var hires = TacticianHires(game, graph, 2, 0, null, null, new[] { CavalierBannerRules.BannerLevel, CavalierBannerRules.MaximumLevel });
            try { while (hires.MoveNext()) yield return null; }
            finally { (hires as IDisposable)?.Dispose(); }
            var s5 = tacticianHired[0];
            var s20 = tacticianHired[1];
            var feat = s5.Descriptor.Progression.GetSelections(graph.TacticianSelection, 1).Single();
            var index = Array.IndexOf(graph.TeamworkFeats, feat);
            tactician["feat"] = feat.AssetGuid;
            tactician["sources"] = new JArray(s5.UniqueId, s20.UniqueId);
            // Levelling raises the native maximum without filling the pool; one native rest per hire fills it (recorded).
            var rests = new JArray();
            foreach (var hire in tacticianHired)
            {
                var before = hire.Descriptor.Resources.GetResourceAmount(graph.TacticianResource);
                Kingmaker.Controllers.Rest.RestController.ApplyRest(hire.Descriptor);
                rests.Add(new JObject { ["id"] = hire.UniqueId, ["poolBefore"] = before, ["poolAfter"] = hire.Descriptor.Resources.GetResourceAmount(graph.TacticianResource) });
            }
            tactician["rests"] = rests;
            // The foundation pair under this run's AI lease; every other party member under the target service's own lease (as the
            // Tactician combat run does), so no unit is held by two leases.
            var leased = new[] { owner, fixtureAdmission.Horse };
            var all = PartyUnits(game, null);
            var lease = TacticianLease(leased);
            try
            {
                // S20, the main character, the owner, its Horse and the hires' Horses 2-4.5 m from S5, 2 m apart (every pair within 9 m).
                var place = TacticianPlace(s5, new[] { new[] { 2f, 3f, 1f }, new[] { 2.5f, 3.5f, 1f }, new[] { 3f, 4f, 1f }, new[] { 3.5f, 4.5f, 1f },
                    new[] { 2f, 4.5f, 1f }, new[] { 2f, 4.5f, 1f } }, "layout", all);
                var placed = new[] { s5, s20, main, owner, fixtureAdmission.Horse, s5.Descriptor.Pet, s20.Descriptor.Pet };
                for (var i = 0; i < placed.Length; i++) placed[i].Position = place[i];
                PartyPeace(true);
                fixtureTargets = new DiagnosticCombatTargetService(logger, false);
                var target = fixtureTargets.SpawnForCavalier(fixtureAdmission, ChallengeTargetPoint(s5, s20));
                fixtureEvidence["foe"] = new JObject { ["id"] = target.UniqueId, ["blueprint"] = target.Blueprint.AssetGuid, ["group"] = fixtureTargets.CreatedRuntimeGroupId,
                    ["hostile"] = fixtureTargets.BidirectionalHostilityVerified, ["distance"] = Vector3.Distance(s5.Position, target.Position) };
                tactician["hostile"] = target.UniqueId;
                var waited = elapsedSeconds;
                while (!fixtureTargets.PrepareForPlayerClick(target))
                {
                    fixtureStepStarted = elapsedSeconds;
                    if (elapsedSeconds - waited > 20) throw new InvalidOperationException("The hostile never settled");
                    yield return null;
                }
                all = PartyUnits(game, target.UniqueId);
                var first = new JObject();
                tactician["castS5"] = first;
                var step = TacticianCast(game, s5, graph.TacticianVariants[index], graph, first);
                while (step.MoveNext()) yield return null;
                var second = new JObject();
                tactician["castS20"] = second;
                step = TacticianCast(game, s20, graph.TacticianVariants[graph.TeamworkFeats.Length + index], graph, second);
                while (step.MoveNext()) yield return null;
                var settle = new JObject();
                tactician["settle"] = settle;
                step = BannerSettle(game, graph, all, settle);
                while (step.MoveNext()) yield return null;
                tactician["probes"] = PartyProbes(graph, all, main, owner, target.UniqueId, tactician);
                fixtureAdmission.AssertLive();
                if (game.Player.IsInCombat || !game.SaveManager.IsSaveAllowed() || NativePersistenceIsolation.HasPendingWrites)
                    throw new InvalidOperationException("Party save admission");
                tactician["atSave"] = PartyState(game, graph, all);
                WriteCavalierCheckpoint(game, ObserveChallenge(owner.Descriptor, graph));
                while (!PollChallengeCheckpoint(game, graph)) { fixtureStepStarted = elapsedSeconds; yield return null; }
                tactician["committed"] = PartyState(game, graph, all);
                // The same expiries in the save run's own world (the baseline the cold run's are compared with); the shared feat
                // leaves the main character before the fixture's final control check.
                var expiries = new JArray();
                tactician["expiries"] = expiries;
                tactician["expiryCalm"] = new JArray();
                step = TacticianExpiries(game, graph, all, expiries, PartyWorld(game, graph, (JArray)tactician["expiryCalm"]));
                while (step.MoveNext()) yield return null;
                tactician["final"] = PartyState(game, graph, all);
            }
            finally
            {
                lease.Restore(leased);
                tactician["aiRestored"] = lease.LastRestoreVerified;
            }
        }

        // The first eligible frame after the native load (stage 3's first idle Default frame), before any settling.
        private void PartyColdFirst(Game game, CavalierClassGraph graph)
        {
            if (OwnReload) OwnPairSeen();
            if (!PartyReload || party["first"] != null) return;
            party["hostile"] = request.CavalierCold.ChargeTargetId;
            // The serialized game clock (the save header's native GameSaveTime), the anchor of the load time.
            party["savedGameSeconds"] = coldIsolation.Source.GameSaveTime.TotalSeconds;
            ownUntil = game.TimeController.GameTime.TotalSeconds + OwnHorizon;
            party["first"] = PartyLook(game, graph, PartyUnits(game, request.CavalierCold.ChargeTargetId));
            // The loaded pause is recorded (first.paused); the run itself is unpaused and its finish paused (PartyPeace).
            coldPause = game.IsPaused;
            if (ReloadPaidMarks) coldPause = true;
            game.IsPaused = false;
        }

        // The cold run, after the ordinary cold assertions: the settled frame, three seconds later, the probes, every share expiry
        // in real time and the final state.
        private IEnumerator PartyColdRun(Game game, CavalierClassGraph graph)
        {
            if (ReloadPaidMarks)
            {
                var probe = ReadPaidMarks(game, graph);
                try { while (probe.MoveNext()) yield return null; }
                finally { (probe as IDisposable)?.Dispose(); }
                yield break;
            }
            var all = PartyUnits(game, request.CavalierCold.ChargeTargetId);
            party["settled"] = PartyLook(game, graph, all);
            var started = elapsedSeconds;
            while (elapsedSeconds - started < 3) { PartyCustody(game); yield return null; }
            PartyCustody(game);
            party["later"] = PartyLook(game, graph, all);
            var main = game.Player.MainCharacter.Value;
            var lion = RuntimeRequest.LoadsLion(request.RunId);
            if (!OwnReload) party["probes"] = PartyProbes(graph, all, main, all.First(u => u.UniqueId == request.CavalierCold.OwnerId), request.CavalierCold.ChargeTargetId, party);
            else if (!lion) OwnAnswered(game, all);
            var wait = lion ? PlanWait(PlanControlsSettled, 20, "the settled pair") :
                RuntimeRequest.PartyTurns(request.RunId) || RuntimeRequest.OwnTurns(request.RunId) ? PartyTurns(game, graph, all) : null;
            if (wait == null)
            {
                var expiries = new JArray();
                party["expiries"] = expiries;
                party["expiryCalm"] = new JArray();
                wait = TacticianExpiries(game, graph, all, expiries, OwnReload ? u => { ((JArray)party["expiryCalm"]).Add(!game.Player.IsInCombat); return new JArray(OwnState(game, u, false)); } : PartyWorld(game, graph, (JArray)party["expiryCalm"]));
            }
            PartyCustody(game);
            try { while (wait.MoveNext()) { PartyCustody(game); yield return null; } }
            finally { (wait as IDisposable)?.Dispose(); }
            // The turn-based run records its final state itself, before its preferences are restored.
            if (party["final"] == null) party["final"] = PartyLook(game, graph, all);
            if (lion)
            {
                var use = new JObject();
                party["ride"] = use;
                wait = PlanFlatten(LionRide(game, graph, use), () => LionRideLive(game));
                try { while (wait.MoveNext()) yield return null; }
                finally { (wait as IDisposable)?.Dispose(); }
            }
            // A mounted pair's turn and controls settle before the finish reads them.
            wait = OwnReload ? PlanWait(RuntimeRequest.OwnTurns(request.RunId) ? (Func<bool>)OwnAfterTurns : PlanControlsSettled, 20, "the settled pair") : null;
            while (wait?.MoveNext() == true) { PartyCustody(game); yield return null; }
            if (PassageReload)
            {
                var observation = ObservePassage(game, graph);
                try { while (observation.MoveNext()) yield return null; }
                finally { (observation as IDisposable)?.Dispose(); }
            }
        }

        // FinishPairedActivation retires the partner context but retains the finalized
        // identity until combat ends. Never wait for exploration during a native turn.
        private static bool OwnActorsEnded(bool final, bool split, bool rider, bool mount)
            => final && !split && rider && mount;

        private bool OwnPairEnded(string record = null)
        {
            var world = relationship.World;
            if (nativeControls.HasUnsettledRelationshipTransition || nativeControls.PoisonedExecutionContextCount != 0 ||
                world.UnifiedTurn.HasUnsettledPreparation || pairedPartnerContextPresentProvider()) return false;
            MountedPairServices ended = null;
            foreach (var pair in world.Pairs)
            {
                var participant = pair.Participant;
                if (participant == null || participant.PartnerContext != null) return false;
                if (participant.ActivationIdentity == null) continue;
                if (ended != null || !OwnActorsEnded(participant.ActivationFinalized, participant.ActivationSplit,
                    participant.PairedActorEnded(pair.Relationship.Rider), participant.PairedActorEnded(pair.Relationship.Mount))) return false;
                ended = pair;
            }
            if (ended == null) return false;
            if (record != null)
            {
                var actor = ended.Participant;
                if (world.UnifiedTurn.ActivationIdentity != actor.ActivationIdentity) return false;
                var boundary = ended.Relationship;
                var pair = world.Registry.FindActive(boundary.Rider);
                if (!world.Registry.IsActiveOwner(pair, boundary.Rider, boundary.Mount) || pair.Boundary != boundary) return false;
                party[record] = new JArray(pair.Rider.UniqueId, pair.Mount.UniqueId, actor.ActivationSequence,
                    actor.ActivationFinalized, actor.PartnerContext == null);
                party[record + "Key"] = new JArray(pair.Id.ToString("N"), pair.Generation, actor.ActivationIdentity);
            }
            return true;
        }

        private bool OwnAfterTurns() => PlanControlsSettled() ||
            (Game.Instance.Player.IsInCombat && Game.Instance.IsPaused && OwnPairEnded());

        private static bool OwnTurnComplete(bool effects, bool settled, bool participant, bool paired)
            => !effects && settled && participant && !paired;

        // Turn-based after the load: the persisted hostile is adopted as it was saved (brain inactive, hostile), the native turn-based
        // and automatic-End preferences are set in the settings cache and restored exactly, both groups remember each other (the
        // Tactician combat run's memory), and every directly controllable turn is ended through the native End input until every
        // share has expired; each new turn records its turn and the full state. No attack, command, rest, save or Prepare.
        private IEnumerator PartyTurns(Game game, CavalierClassGraph graph, UnitEntityData[] all)
        {
            var foe = all.Single(u => u.UniqueId == request.CavalierCold.ChargeTargetId);
            var owner = all.Single(u => u.UniqueId == request.CavalierCold.OwnerId);
            var mode = new NativeModeTransitionProbe(true);
            Phase3dHorseScenarioTranche.NativeAutomaticEndProbe autoEnd = null;
            var rounds = new JArray();
            party["rounds"] = rounds;
            try
            {
                mode.DispatchTemporaryValueIfRequired();
                autoEnd = new Phase3dHorseScenarioTranche.NativeAutomaticEndProbe(false);
                var controller = game.TurnBasedCombatController;
                TurnController seen = null, ended = null;
                var deadline = elapsedSeconds + 240;
                while (OwnReload || PartyEffects(all))
                {
                    if (elapsedSeconds > deadline || !foe.IsInState || !foe.IsEnemy(owner)) throw new InvalidOperationException("Party turns");
                    yield return null;
                    if (!mode.TemporaryValueIsCurrent) continue;
                    PartyPeace(false);
                    // The hostile as saved: sleepless, brain inactive; both sides awake (as the target service's memory lease does).
                    if (!foe.Sleepless || foe.IsBrainActive) throw new InvalidOperationException("Saved hostile state");
                    if (!foe.IsAwake) foe.Wake();
                    if (!owner.IsAwake) owner.Wake();
                    var now = game.TimeController.GameTime;
                    var a = owner.Group.Memory.Add(foe);
                    var b = foe.Group.Memory.Add(owner);
                    if (a == null || b == null) throw new InvalidOperationException("Party memory");
                    a.LastDetectTime = b.LastDetectTime = now;
                    var turn = controller.CurrentTurn;
                    var unit = turn?.Unit;
                    var inTurns = CombatController.IsInTurnBasedCombat() && game.Player.IsInCombat;
                    if (!inTurns && seen != null) throw new InvalidOperationException("Turn-based combat ended early");
                    if (!inTurns || turn == null) continue;
                    if (!ReferenceEquals(turn, seen))
                    {
                        seen = turn;
                        rounds.Add(new JObject { ["turn"] = TacticianTurn(game), ["real"] = elapsedSeconds, ["state"] = PartyLook(game, graph, all, false) });
                    }
                    // The last effect can expire on the rider's turn while the pair is still active.
                    // Pausing there strands the activation. Stay inside the bounded native End loop
                    // through a recorded non-pair turn, before restoring mode or pausing combat.
                    if (OwnReload && OwnTurnComplete(PartyEffects(all), OwnPairEnded(),
                        unit != null && all.Contains(unit), unit != null && relationship.World.ForActor(unit) != null) && OwnPairEnded("endedPair"))
                        break;
                    if (unit != null && !ReferenceEquals(turn, ended) && unit.IsDirectlyControllable && unit.Commands.Empty && !unit.AreHandsBusyWithAnimation &&
                        turn.CanEndTurnAndNoActing() && !controller.WaitingForUI && Phase3dHorseScenarioTranche.GetPendingNextUnit(controller) == null)
                    {
                        if (!all.Contains(unit)) throw new InvalidOperationException("Foreign turn");
                        game.PauseBind();
                        ended = turn;
                    }
                }
                // Before the preferences are restored: leaving turn-based mode in combat runs the native combat end (CombatController
                // HandleCombatEnd sets IsAIEnabled on every directly controllable unit, cancels commands and pauses).
                party["final"] = PartyLook(game, graph, all);
                // Same synchronous sample, before any mode restoration or End input.
                // A turn start can be shared by different actors.
                if (OwnReload) party["final"]["turn"] = TacticianTurn(game);
            }
            finally
            {
                party["mode"] = new JArray(mode.OriginalValue, mode.TemporaryValue, false, false);
                ReturnWhenClear("Turn-based mode", () =>
                {
                    try { autoEnd?.Dispose(); }
                    finally
                    {
                        var modeRestored = TurnModeRestored(mode);
                        party["mode"] = new JArray(mode.OriginalValue, mode.TemporaryValue, modeRestored,
                            autoEnd != null && autoEnd.Restored && autoEnd.MatchesOriginal);
                    }
                });
                // Never restore an unpaused state into live combat: the finish keeps the game paused while the party is in combat.
                if (game.Player.IsInCombat) game.IsPaused = (coldPause = true).Value;
            }
        }
    }
}
