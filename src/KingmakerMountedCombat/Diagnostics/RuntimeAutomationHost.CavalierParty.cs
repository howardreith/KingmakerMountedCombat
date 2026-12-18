using System;
using System.Collections;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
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
        private bool PartyReload => request.Scenario == RuntimeRequest.PartyCold;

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
            var sources = all.Where(u => u.Descriptor.Progression.Features.HasFact(graph.Banner)).ToArray();
            return new JObject { ["frame"] = Time.frameCount, ["gameSeconds"] = game.TimeController.GameTime.TotalSeconds,
                ["inCombat"] = game.Player.IsInCombat, ["paused"] = game.IsPaused, ["tactician"] = TacticianWorld(graph, all),
                ["banner"] = new JArray(all.Select(u => BannerFacts(u, graph))), ["range"] = new JArray(sources.SelectMany(s => all.Select(u => BannerRange(graph, s, u)))),
                ["areas"] = BannerAreas(graph), ["census"] = BannerCensus(graph), ["everyShare"] = TacticianEveryShare() };
        }

        // Native Will saves (Banner probe contexts) and attack rolls (an ally target, never the hostile) for every party unit.
        private static JArray PartyProbes(CavalierClassGraph graph, UnitEntityData[] all, UnitEntityData main, UnitEntityData other, string hostile)
        {
            var units = all.Where(u => u.UniqueId != hostile).ToArray();
            var probes = BannerSaveKinds.Select(k => BannerProbe(graph, k.Value)).ToArray();
            try
            {
                var saves = BannerBlockers(units, BannerSaveBlockers, false, true).Count == 0;
                var attacks = BannerBlockers(units, BannerAttackBlockers, true, true).Count == 0;
                return new JArray(units.Select(u => BannerMeasureUnit(graph, u, ReferenceEquals(u, main) ? other : main, probes, saves, attacks)));
            }
            finally
            {
                foreach (var probe in probes)
                {
                    foreach (var component in probe.ComponentsArray) UnityEngine.Object.Destroy(component);
                    UnityEngine.Object.Destroy(probe);
                }
            }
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
                tactician["probes"] = PartyProbes(graph, all, main, owner, target.UniqueId);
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
                step = TacticianExpiries(game, graph, all, expiries);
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
            if (!PartyReload || party["first"] != null) return;
            coldEvidence["party"] = party;
            party["hostile"] = request.CavalierCold.ChargeTargetId;
            party["first"] = PartyState(game, graph, PartyUnits(game, request.CavalierCold.ChargeTargetId));
        }

        // The cold run, after the ordinary cold assertions: the settled frame, three seconds later, the probes, every share expiry
        // in real time and the final state.
        private IEnumerator PartyColdRun(Game game, CavalierClassGraph graph)
        {
            var all = PartyUnits(game, request.CavalierCold.ChargeTargetId);
            party["settled"] = PartyState(game, graph, all);
            var started = elapsedSeconds;
            while (elapsedSeconds - started < 3) yield return null;
            party["later"] = PartyState(game, graph, all);
            var main = game.Player.MainCharacter.Value;
            party["probes"] = PartyProbes(graph, all, main, all.First(u => u.UniqueId == request.CavalierCold.OwnerId), request.CavalierCold.ChargeTargetId);
            var expiries = new JArray();
            party["expiries"] = expiries;
            var wait = TacticianExpiries(game, graph, all, expiries);
            while (wait.MoveNext()) yield return null;
            party["final"] = PartyState(game, graph, all);
        }
    }
}
