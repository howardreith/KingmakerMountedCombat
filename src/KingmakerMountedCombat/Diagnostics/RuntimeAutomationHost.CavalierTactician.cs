using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Root;
using Kingmaker.Designers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Cavalier Sprint 03A native observations (lab-only; reached only from the guarded combat fixture for its declared runs).
    // share: two L1 Cavaliers hired through the real level-up path (the first takes the native first legal teamwork pick, the second
    // the same feat, so it is a permanent owner and a second source). The foundation's pre-Sprint-03 L1 Cavalier and the horses are
    // untrained allies; the main character is placed beyond 30 feet. One paid standard share at a placed 30-foot boundary, an
    // immediate leaver and entrant, a held pause, a refused cast, the second source and both expiries. swift: one hire through levels
    // 1 to 20 (pool, form and picks at each level), one native rest (recorded), one swift share at 20 and its expiry. Observation only:
    // nothing here grants, refunds or edits a resource, fact or buff except the recorded native rest.
    internal sealed partial class RuntimeAutomationHost
    {
        private readonly JObject tactician = new JObject();
        private bool tacticianHoldPause;
        private UnitEntityData[] tacticianHired;

        private static JObject TacticianFacts(UnitEntityData unit, CavalierClassGraph graph)
        {
            var d = unit.Descriptor;
            var picks = new JArray();
            for (var level = 1; level <= 40; level++)
                foreach (var feat in d.Progression.GetSelections(graph.TacticianSelection, level)) picks.Add(level + ":" + feat.AssetGuid);
            var feats = new JArray(graph.TeamworkFeats.Where(f => !ReferenceEquals(f, null) && d.Progression.Features.HasFact(f))
                .Select(f => f.AssetGuid + "/" + RuntimeHelpers.GetHashCode(d.Progression.Features.GetFact(f))));
            var visible = new JArray();
            foreach (var parent in new[] { graph.TacticianAbility, graph.TacticianSwiftAbility })
            {
                var fact = d.Abilities.GetAbility(parent);
                if (fact == null) continue;
                visible.Add(parent.AssetGuid + (fact.Data.IsVisible() ? ":shown" : ":hidden"));
                foreach (var variant in graph.TacticianVariants.Where(v => ReferenceEquals(v.Parent, parent)))
                {
                    var data = new AbilityData(fact.Data, variant);
                    if (data.IsVisible()) visible.Add(variant.AssetGuid + (data.IsAvailableForCast ? ":castable" : ":unavailable"));
                }
            }
            return new JObject { ["id"] = unit.UniqueId, ["cavalier"] = d.Progression.GetClassLevel(graph.Class), ["character"] = d.Progression.CharacterLevel,
                ["tactician"] = d.Progression.Features.HasFact(graph.Tactician), ["greater"] = d.Progression.Features.HasFact(graph.GreaterTactician),
                ["master"] = d.Progression.Features.HasFact(graph.MasterTactician), ["pool"] = d.Resources.GetResourceAmount(graph.TacticianResource),
                ["poolMax"] = graph.TacticianResource.GetMaxAmount(d), ["picks"] = picks, ["feats"] = feats, ["shares"] = TacticianShares(unit),
                ["visible"] = visible, ["standard"] = unit.CombatState.Cooldown.StandardAction, ["swift"] = unit.CombatState.Cooldown.SwiftAction,
                ["conscious"] = d.State.IsConscious, ["position"] = new JArray(unit.Position.x, unit.Position.y, unit.Position.z) };
        }

        private static JArray TacticianShares(UnitEntityData unit)
        {
            var shares = new JArray();
            foreach (var buff in unit.Descriptor.Buffs.RawFacts.OfType<Buff>())
                foreach (var holder in buff.SelectComponents<CavalierTacticianShare>())
                    shares.Add(new JObject { ["feat"] = holder.Feat?.AssetGuid, ["caster"] = buff.Context?.MaybeCaster?.UniqueId, ["buff"] = buff.Blueprint.AssetGuid,
                        ["remaining"] = (buff.EndTime - Game.Instance.TimeController.GameTime).TotalSeconds, ["carries"] = holder.Carries,
                        ["carried"] = holder.Created == null ? 0 : RuntimeHelpers.GetHashCode(holder.Created) });
            return shares;
        }

        // Every unit in the area holding any Tactician share (not only the observed ones), so a recipient outside the observed set shows.
        private static JArray TacticianEveryShare() => new JArray(Game.Instance.State.Units.Where(u => u?.Descriptor != null)
            .Select(u => new JObject { ["id"] = u.UniqueId, ["shares"] = TacticianShares(u) }).Where(row => ((JArray)row["shares"]).Count > 0));

        // The native facts each recipient condition is decided from, recorded independently of the product's refusal (which is also kept).
        private static JObject TacticianRange(UnitEntityData caster, UnitEntityData unit) => new JObject { ["id"] = unit.UniqueId,
            ["isCaster"] = ReferenceEquals(unit, caster), ["ally"] = unit.IsAlly(caster), ["conscious"] = unit.Descriptor.State.IsConscious && !unit.Descriptor.State.IsDead,
            ["blind"] = unit.Descriptor.State.HasCondition(UnitCondition.Blindness),
            ["casterHidden"] = caster.Descriptor.State.HasCondition(UnitCondition.Invisible) && !unit.Descriptor.State.HasCondition(UnitCondition.SeeInvisibility),
            ["distance"] = Vector3.Distance(caster.Position, unit.Position), ["corpulence"] = unit.View.Corpulence,
            ["inRange"] = unit.IsUnitInRange(caster.Position, CavalierTacticianRules.ShareRangeFeet.Feet().Meters, false),
            ["los"] = GameHelper.CheckLOS(caster.Position, unit.Position), ["refusal"] = CavalierTacticianService.Refusal(caster, unit).ToString() };

        // A walkable point at the given horizontal distance, trying the requested bearing first and then 15 others. The native range
        // actually reached is recorded separately; the readers compare recipients with it, not with these targets.
        private static Vector3 TacticianPoint(Vector3 origin, Vector3 direction, float meters)
        {
            for (var i = 0; i < 16; i++)
            {
                var nearest = global::AstarPath.active.GetNearest(origin + Quaternion.Euler(0f, i * 22.5f, 0f) * direction * meters);
                var delta = nearest.clampedPosition - origin;
                delta.y = 0f;
                if (nearest.node != null && nearest.node.Walkable && Math.Abs(delta.magnitude - meters) <= 0.2f) return nearest.clampedPosition;
            }
            throw new InvalidOperationException("No walkable point at " + meters + " m");
        }

        // Any walkable point at least the given horizontal distance away (for a unit that must simply be out of range).
        private static Vector3 TacticianFarPoint(Vector3 origin, float atLeast)
        {
            for (var extra = 0f; extra <= 12f; extra += 2f)
                for (var i = 0; i < 16; i++)
                {
                    var nearest = global::AstarPath.active.GetNearest(origin + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * (atLeast + extra));
                    var delta = nearest.clampedPosition - origin;
                    delta.y = 0f;
                    if (nearest.node != null && nearest.node.Walkable && delta.magnitude >= atLeast) return nearest.clampedPosition;
                }
            throw new InvalidOperationException("No walkable point beyond " + atLeast + " m");
        }

        private IEnumerator TacticianFrames(int frames)
        {
            for (var i = 0; i < frames; i++) { fixtureStepStarted = elapsedSeconds; yield return null; }
        }

        // Hire one Cavalier through the native one-level hire, as the Demanding overlap does, then level it with the real controller.
        private IEnumerator HireTactician(Game game, CavalierClassGraph graph, string name, string pick, int ceiling, JArray levels, List<UnitEntityData> hired,
            Func<UnitEntityData, JObject> facts)
        {
            var human = ResourcesLibrary.TryGetBlueprint<BlueprintRace>(CreateHumanRaceGuid);
            var build = new Sprint8Build(logger) { Race = human, ClassFor = _ => graph.Class, Name = name, AvoidOption = CreateFaultingForeignOption };
            build.Choices[graph.OrderSelection.AssetGuid] = graph.Orders[CavalierOrder.Sword].AssetGuid;
            build.Choices[graph.BondSelection.AssetGuid] = graph.BondHorse.AssetGuid;
            if (pick != null) build.Choices[graph.TacticianSelection.AssetGuid] = pick;
            var prior = game.Player.PartyCharacters.Select(u => u.Value).ToArray();
            var hire = CommitFixtureHire(game, build);
            try { while (hire.MoveNext()) yield return null; }
            finally { (hire as IDisposable)?.Dispose(); }
            var unit = build.Hired.Unit;
            Sprint8Build.BringToField(unit, game.Player.MainCharacter.Value.Position);
            var waited = elapsedSeconds;
            while (unit.Descriptor.Pet == null || !unit.Descriptor.Pet.IsInState)
            {
                if (elapsedSeconds - waited > 20) throw new InvalidOperationException("Tactician hire's Horse never appeared");
                yield return null;
            }
            fixtureAdmission.AdmitTacticianHire(unit, prior, ceiling);
            var pet = unit.Descriptor.Pet;
            var petLevels = new JArray();
            var stepStarted = elapsedSeconds;
            while (true)
            {
                fixtureStepStarted = elapsedSeconds;
                if (elapsedSeconds - stepStarted > 30) throw new InvalidOperationException("Tactician hire level step stalled");
                if (!ChallengePetSettled(unit, pet, petLevels)) { yield return null; continue; }
                levels.Add(facts(unit));
                if (unit.Descriptor.Progression.CharacterLevel >= ceiling) break;
                CommitChallengeFixtureLevel(game, graph, unit, build, new JArray());
                stepStarted = elapsedSeconds;
                yield return null;
            }
            hired.Add(unit);
        }

        private IEnumerator TacticianHires(Game game, CavalierClassGraph graph, int count, int ceiling) =>
            CavalierHires(game, graph, Enumerable.Repeat(ceiling, count).ToArray(), tactician, "KMC Tactician ", true, unit => TacticianFacts(unit, graph));

        // The guarded private publication, one native hire per ceiling (Tactician and Banner selections), auto-level off; the
        // publication is withdrawn and auto-level restored in finally, each recorded on the scenario's own evidence object.
        private IEnumerator CavalierHires(Game game, CavalierClassGraph graph, int[] ceilings, JObject into, string name, bool samePick,
            Func<UnitEntityData, JObject> facts)
        {
            var service = CavalierClass;
            var classes = BlueprintRoot.Instance.Progression;
            var original = classes.CharacterClasses.ToArray();
            if (service.PrivatelyPublished || original.Contains(graph.Class) || game.Player.IsInCombat || game.UI.CharacterBuildController.LevelUpController != null)
                throw new InvalidOperationException("Tactician hire needs an idle private field");
            var auto = SettingsRoot.Instance.AutoLevelup.CurrentValue;
            var authorization = OpenGuardedAuthorization(request.EvidenceRoot, request.RunId, request.TransactionToken);
            if (authorization == null) throw new InvalidOperationException("Missing private hire authority");
            var hired = new List<UnitEntityData>();
            try
            {
                if (!service.PublishPrivately(out var error, () => LockStillHeld(request.EvidenceRoot) && LaunchPhaseHeld(request.EvidenceRoot)) ||
                    !classes.CharacterClasses.SequenceEqual(original.Concat(new[] { graph.Class })))
                    throw new InvalidOperationException("Guarded Tactician publication failed: " + error);
                SettingsRoot.Instance.AutoLevelup.CurrentValue = AutolevelupState.Off;
                string pick = null;
                for (var i = 0; i < ceilings.Length; i++)
                {
                    var levels = new JArray();
                    into["hire" + i] = levels;
                    var step = HireTactician(game, graph, name + (char)('A' + i), pick, ceilings[i], levels, hired, facts);
                    try { while (step.MoveNext()) yield return null; }
                    finally { (step as IDisposable)?.Dispose(); }
                    // The first hire's native pick; the second takes the same feat through its own selection.
                    if (samePick) pick = hired[0].Descriptor.Progression.GetSelections(graph.TacticianSelection, 1).Single().AssetGuid;
                }
            }
            finally
            {
                try { SettingsRoot.Instance.AutoLevelup.CurrentValue = auto; }
                finally
                {
                    var withdrawn = WithdrawCreatePublication(service);
                    if (withdrawn) authorization.Dispose(); else cavalierHeldAuthorization = authorization;
                    into["withdrawnExact"] = withdrawn && classes.CharacterClasses.SequenceEqual(original);
                    into["autoLevelRestored"] = SettingsRoot.Instance.AutoLevelup.CurrentValue == auto;
                    if (!withdrawn || !(bool)into["autoLevelRestored"]) throw new InvalidOperationException("Tactician hire visibility or auto-level leak");
                }
            }
            tacticianHired = hired.ToArray();
        }

        private IEnumerator TacticianCast(Game game, UnitEntityData caster, BlueprintAbility variant, CavalierClassGraph graph, JObject into)
        {
            var parent = caster.Descriptor.Abilities.GetAbility(variant.Parent);
            var data = new AbilityData(parent.Data, variant);
            into["available"] = data.IsAvailableForCast;
            into["visible"] = data.IsVisible();
            into["before"] = TacticianFacts(caster, graph);
            into["everyBefore"] = TacticianEveryShare();
            into["gameSecondsBefore"] = game.TimeController.GameTime.TotalSeconds;
            var command = new UnitUseAbility(data, new TargetWrapper(caster));
            into["commandAction"] = command.Type.ToString();
            try { caster.Commands.Run(command); }
            catch (Exception error) { into["runFault"] = error.GetType().Name + ": " + error.Message; }
            var started = elapsedSeconds;
            while (!command.IsFinished && elapsedSeconds - started < 20) { fixtureStepStarted = elapsedSeconds; yield return null; }
            into["acted"] = command.IsActed;
            into["finished"] = command.IsFinished;
            into["result"] = command.Result.ToString();
            if (!command.IsFinished)
            {
                caster.Commands.InterruptAll();
                into["interruptedUnfinished"] = true;
            }
            into["gameSecondsAfter"] = game.TimeController.GameTime.TotalSeconds;
            into["after"] = TacticianFacts(caster, graph);
            into["everyAfter"] = TacticianEveryShare();
        }

        private static JArray TacticianWorld(CavalierClassGraph graph, IEnumerable<UnitEntityData> units) => new JArray(units.Where(u => u != null).Select(u => TacticianFacts(u, graph)));

        private static string TacticianSignature(IEnumerable<UnitEntityData> units, CavalierClassGraph graph) =>
            string.Join("|", units.Select(u => u.Descriptor.Buffs.RawFacts.OfType<Buff>().Count(b => b.SelectComponents<CavalierTacticianShare>().Any()) + ":" +
                graph.TeamworkFeats.Count(f => !ReferenceEquals(f, null) && u.Descriptor.Progression.Features.HasFact(f)) + ":" +
                u.Descriptor.Buffs.RawFacts.OfType<Buff>().SelectMany(b => b.SelectComponents<CavalierTacticianShare>()).Count(h => h.Carries)));

        // Wait in game time until every share has ended (bounded by the latest end time plus 3 s and 150 real seconds), recording each
        // change of the share and fact picture.
        private IEnumerator TacticianExpiries(Game game, CavalierClassGraph graph, UnitEntityData[] all, JArray into)
        {
            var units = Game.Instance.State.Units.Where(u => u?.Descriptor != null).ToArray();
            var end = units.SelectMany(u => u.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(b => b.SelectComponents<CavalierTacticianShare>().Any()))
                .Select(b => b.EndTime.TotalSeconds).DefaultIfEmpty(game.TimeController.GameTime.TotalSeconds).Max() + 3;
            var started = elapsedSeconds;
            var seen = TacticianSignature(all, graph);
            while (game.TimeController.GameTime.TotalSeconds < end && elapsedSeconds - started < 150)
            {
                fixtureStepStarted = elapsedSeconds;
                yield return null;
                var now = TacticianSignature(all, graph);
                if (now == seen) continue;
                seen = now;
                into.Add(new JObject { ["frame"] = Time.frameCount, ["gameSeconds"] = game.TimeController.GameTime.TotalSeconds, ["world"] = TacticianWorld(graph, all) });
                if (TacticianEveryShare().Count == 0) break;
            }
        }

        private ScopedDiagnosticAiLease<UnitEntityData> TacticianLease(UnitEntityData[] all)
        {
            var ai = typeof(UnitEntityData).GetField("m_AiEnabled", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (ai?.FieldType != typeof(bool)) throw new InvalidOperationException("The native AI field changed.");
            var lease = new ScopedDiagnosticAiLease<UnitEntityData>(u => u.UniqueId, u => all.Contains(u) && u.IsInState && u.Group.IsPlayerParty,
                u => u.Commands.Empty, u => (bool)ai.GetValue(u), u => u.IsAIEnabled, (u, value) => u.IsAIEnabled = value);
            lease.Acquire(all);
            return lease;
        }

        private IEnumerator TacticianShare(Game game, CavalierClassGraph graph)
        {
            fixtureEvidence["tactician"] = tactician;
            var owner = fixtureAdmission.Rider;
            var horse = fixtureAdmission.Horse;
            var main = game.Player.MainCharacter.Value;
            tactician["olderCheckpoint"] = TacticianFacts(owner, graph);
            var hires = TacticianHires(game, graph, 2, 1);
            try { while (hires.MoveNext()) yield return null; }
            finally { (hires as IDisposable)?.Dispose(); }
            var a = tacticianHired[0];
            var b = tacticianHired[1];
            var aHorse = a.Descriptor.Pet;
            var bHorse = b.Descriptor.Pet;
            var feat = a.Descriptor.Progression.GetSelections(graph.TacticianSelection, 1).Single();
            var index = Array.IndexOf(graph.TeamworkFeats, feat);
            tactician["feat"] = feat.AssetGuid + "/" + feat.name;
            var all = new[] { owner, horse, a, aHorse, b, bHorse, main };
            var lease = TacticianLease(all);
            try
            {
                // The 30-foot boundary (9.144 m plus the recipient's footprint, native): the owner's Horse about 1 m inside, the second
                // hire's Horse about 1 m outside; both cross the boundary immediately after the cast. The main character stays 20 m away.
                var origin = a.Position;
                var dir = Quaternion.Euler(0f, 90f, 0f) * Vector3.forward;
                var limit = CavalierTacticianRules.ShareRangeFeet.Feet().Meters;
                b.Position = TacticianPoint(origin, dir, 3f);
                owner.Position = TacticianPoint(origin, -dir, 5f);
                aHorse.Position = TacticianPoint(origin, Quaternion.Euler(0f, 45f, 0f) * dir, 3f);
                horse.Position = TacticianPoint(origin, Vector3.forward, limit + horse.View.Corpulence - 1f);
                bHorse.Position = TacticianPoint(origin, -Vector3.forward, limit + bHorse.View.Corpulence + 1f);
                main.Position = TacticianFarPoint(origin, limit + main.View.Corpulence + 4f);
                var settle = TacticianFrames(10); while (settle.MoveNext()) yield return null;
                tactician["beforeShare"] = TacticianWorld(graph, all);
                tactician["range"] = new JArray(all.Select(u => TacticianRange(a, u)));
                var cast = new JObject();
                tactician["cast"] = cast;
                var castStep = TacticianCast(game, a, graph.TacticianVariants[index], graph, cast);
                while (castStep.MoveNext()) yield return null;
                cast["frame"] = Time.frameCount;
                cast["world"] = TacticianWorld(graph, all);
                // Movement after the snapshot changes nothing.
                horse.Position = TacticianPoint(origin, Vector3.forward, limit + horse.View.Corpulence + 3f);
                bHorse.Position = TacticianPoint(origin, -Vector3.forward, 3f);
                settle = TacticianFrames(30); while (settle.MoveNext()) yield return null;
                tactician["afterMovement"] = TacticianWorld(graph, all);
                tactician["everyAfterMovement"] = TacticianEveryShare();
                tactician["rangeAfterMovement"] = new JArray(all.Select(u => TacticianRange(a, u)));
                // A held pause: no game time passes.
                tacticianHoldPause = true;
                game.IsPaused = true;
                try
                {
                    var pausedAt = game.TimeController.GameTime.TotalSeconds;
                    var paused = TacticianWorld(graph, all);
                    settle = TacticianFrames(60); while (settle.MoveNext()) yield return null;
                    tactician["pause"] = new JObject { ["before"] = paused, ["after"] = TacticianWorld(graph, all), ["held"] = game.IsPaused,
                        ["gameSecondsBefore"] = pausedAt, ["gameSecondsAfter"] = game.TimeController.GameTime.TotalSeconds };
                }
                finally { tacticianHoldPause = false; game.IsPaused = false; }
                // A cast with no use left is refused natively; the existing share stays.
                var refused = new JObject();
                tactician["refused"] = refused;
                var refusedStep = TacticianCast(game, a, graph.TacticianVariants[index], graph, refused);
                while (refusedStep.MoveNext()) yield return null;
                refused["world"] = TacticianWorld(graph, all);
                // The second source shares the same feat.
                var second = new JObject();
                tactician["second"] = second;
                second["range"] = new JArray(all.Select(u => TacticianRange(b, u)));
                var secondStep = TacticianCast(game, b, graph.TacticianVariants[index], graph, second);
                while (secondStep.MoveNext()) yield return null;
                second["world"] = TacticianWorld(graph, all);
                // Both expiries in game time (the first source's share was cast first).
                var expiries = new JArray();
                tactician["expiries"] = expiries;
                var wait = TacticianExpiries(game, graph, all, expiries);
                while (wait.MoveNext()) yield return null;
                tactician["final"] = TacticianWorld(graph, all);
                tactician["everyFinal"] = TacticianEveryShare();
            }
            finally
            {
                lease.Restore(all);
                tactician["aiRestored"] = lease.LastRestoreVerified;
            }
        }

        private IEnumerator TacticianSwift(Game game, CavalierClassGraph graph)
        {
            fixtureEvidence["tactician"] = tactician;
            var owner = fixtureAdmission.Rider;
            var main = game.Player.MainCharacter.Value;
            tactician["olderCheckpoint"] = TacticianFacts(owner, graph);
            var hires = TacticianHires(game, graph, 1, 20);
            try { while (hires.MoveNext()) yield return null; }
            finally { (hires as IDisposable)?.Dispose(); }
            var a = tacticianHired[0];
            var all = new[] { owner, fixtureAdmission.Horse, a, a.Descriptor.Pet, main };
            // Levelling raises the native maximum without filling the pool; one native rest fills it (recorded, as Demanding does).
            var rest = new JObject { ["poolBefore"] = a.Descriptor.Resources.GetResourceAmount(graph.TacticianResource) };
            Kingmaker.Controllers.Rest.RestController.ApplyRest(a.Descriptor);
            rest["poolAfter"] = a.Descriptor.Resources.GetResourceAmount(graph.TacticianResource);
            tactician["rest"] = rest;
            var feat = a.Descriptor.Progression.GetSelections(graph.TacticianSelection, 17).Single();
            var index = Array.IndexOf(graph.TeamworkFeats, feat);
            var lease = TacticianLease(all);
            try
            {
                owner.Position = TacticianPoint(a.Position, Vector3.forward, 4f);
                main.Position = TacticianFarPoint(a.Position, CavalierTacticianRules.ShareRangeFeet.Feet().Meters + main.View.Corpulence + 4f);
                var settle = TacticianFrames(10); while (settle.MoveNext()) yield return null;
                tactician["range"] = new JArray(all.Select(u => TacticianRange(a, u)));
                tactician["beforeShare"] = TacticianWorld(graph, all);
                var cast = new JObject();
                tactician["cast"] = cast;
                var castStep = TacticianCast(game, a, graph.TacticianVariants[graph.TeamworkFeats.Length + index], graph, cast);
                while (castStep.MoveNext()) yield return null;
                cast["recipient"] = TacticianFacts(owner, graph);
                cast["world"] = TacticianWorld(graph, all);
                var expiries = new JArray();
                tactician["expiries"] = expiries;
                var wait = TacticianExpiries(game, graph, all, expiries);
                while (wait.MoveNext()) yield return null;
                tactician["final"] = TacticianWorld(graph, all);
                tactician["everyFinal"] = TacticianEveryShare();
            }
            finally
            {
                lease.Restore(all);
                tactician["aiRestored"] = lease.LastRestoreVerified;
            }
        }
    }
}
