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
    // untrained allies. One paid standard cast at a placed 30-foot boundary, an immediate leaver and entrant, pause, a refused cast,
    // the second source and both expiries. swift: one hire through levels 1 to 20 (pool, form and picks at each level), cast at 20.
    // Every value is observed from the live units; nothing here grants, refunds or edits a resource, fact or buff.
    internal sealed partial class RuntimeAutomationHost
    {
        private readonly JObject tactician = new JObject();

        private static JObject TacticianFacts(UnitEntityData unit, CavalierClassGraph graph)
        {
            var d = unit.Descriptor;
            var picks = new JArray();
            for (var level = 1; level <= 40; level++)
                foreach (var feat in d.Progression.GetSelections(graph.TacticianSelection, level)) picks.Add(level + ":" + feat.AssetGuid);
            var feats = new JArray(graph.TeamworkFeats.Where(f => d.Progression.Features.HasFact(f)).Select(f => f.AssetGuid + "/" + RuntimeHelpers.GetHashCode(d.Progression.Features.GetFact(f))));
            var shares = new JArray();
            foreach (var buff in d.Buffs.RawFacts.OfType<Buff>())
                foreach (var holder in buff.SelectComponents<CavalierTacticianShare>())
                    shares.Add(new JObject { ["feat"] = holder.Feat.AssetGuid, ["caster"] = buff.Context?.MaybeCaster?.UniqueId, ["buff"] = buff.Blueprint.AssetGuid,
                        ["remaining"] = (buff.EndTime - Game.Instance.TimeController.GameTime).TotalSeconds, ["carries"] = holder.Carries,
                        ["carried"] = holder.Created == null ? 0 : RuntimeHelpers.GetHashCode(holder.Created) });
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
                ["poolMax"] = graph.TacticianResource.GetMaxAmount(d), ["picks"] = picks, ["feats"] = feats, ["shares"] = shares,
                ["visible"] = visible, ["standard"] = unit.CombatState.Cooldown.StandardAction, ["swift"] = unit.CombatState.Cooldown.SwiftAction,
                ["conscious"] = d.State.IsConscious, ["position"] = new JArray(unit.Position.x, unit.Position.y, unit.Position.z) };
        }

        private static JObject TacticianRange(UnitEntityData caster, UnitEntityData unit) => new JObject { ["id"] = unit.UniqueId,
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

        // Hire one Cavalier through the native one-level hire, as the Demanding overlap does, then level it with the real controller.
        private IEnumerator HireTactician(Game game, CavalierClassGraph graph, string name, string pick, int level, JArray levels, List<UnitEntityData> hired)
        {
            var human = ResourcesLibrary.TryGetBlueprint<BlueprintRace>(CreateHumanRaceGuid);
            var build = new Sprint8Build(logger) { Race = human, ClassFor = _ => graph.Class, Name = name, AvoidOption = CreateFaultingForeignOption };
            build.Choices[graph.OrderSelection.AssetGuid] = graph.Orders[CavalierOrder.Sword].AssetGuid;
            build.Choices[graph.BondSelection.AssetGuid] = graph.BondHorse.AssetGuid;
            if (pick != null) build.Choices[graph.TacticianSelection.AssetGuid] = pick;
            var hire = CommitFixtureHire(game, build);
            try { while (hire.MoveNext()) yield return null; }
            finally { (hire as IDisposable)?.Dispose(); }
            var unit = build.Hired.Unit;
            Sprint8Build.BringToField(unit, game.Player.MainCharacter.Value.Position);
            while (unit.Descriptor.Pet == null || !unit.Descriptor.Pet.IsInState) yield return null;
            var pet = unit.Descriptor.Pet;
            var petLevels = new JArray();
            while (true)
            {
                fixtureStepStarted = elapsedSeconds;
                if (!ChallengePetSettled(unit, pet, petLevels)) { yield return null; continue; }
                levels.Add(TacticianFacts(unit, graph));
                if (unit.Descriptor.Progression.CharacterLevel >= level) break;
                CommitChallengeFixtureLevel(game, graph, unit, build, new JArray());
                yield return null;
            }
            hired.Add(unit);
        }

        private IEnumerator TacticianHires(Game game, CavalierClassGraph graph, int count, int level)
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
                for (var i = 0; i < count; i++)
                {
                    var levels = new JArray();
                    tactician["hire" + i] = levels;
                    var step = HireTactician(game, graph, "KMC Tactician " + (char)('A' + i), pick, level, levels, hired);
                    try { while (step.MoveNext()) yield return null; }
                    finally { (step as IDisposable)?.Dispose(); }
                    // The first hire's native pick; the second takes the same feat through its own selection.
                    pick = hired[0].Descriptor.Progression.GetSelections(graph.TacticianSelection, 1).Single().AssetGuid;
                }
            }
            finally
            {
                try { SettingsRoot.Instance.AutoLevelup.CurrentValue = auto; }
                finally
                {
                    var withdrawn = WithdrawCreatePublication(service);
                    if (withdrawn) authorization.Dispose(); else cavalierHeldAuthorization = authorization;
                    tactician["withdrawnExact"] = withdrawn && classes.CharacterClasses.SequenceEqual(original);
                    if (!withdrawn) throw new InvalidOperationException("Tactician hire visibility leak");
                }
            }
            tacticianHired = hired.ToArray();
        }

        private UnitEntityData[] tacticianHired;

        private IEnumerator TacticianCast(UnitEntityData caster, BlueprintAbility variant, CavalierClassGraph graph, JObject into)
        {
            var parent = caster.Descriptor.Abilities.GetAbility(variant.Parent);
            var data = new AbilityData(parent.Data, variant);
            into["available"] = data.IsAvailableForCast;
            into["visible"] = data.IsVisible();
            into["before"] = TacticianFacts(caster, graph);
            var command = new UnitUseAbility(data, new TargetWrapper(caster));
            into["commandAction"] = command.Type.ToString();
            try { caster.Commands.Run(command); }
            catch (Exception error) { into["runFault"] = error.GetType().Name + ": " + error.Message; }
            var frames = 0;
            while (!command.IsFinished && frames++ < 600) { fixtureStepStarted = elapsedSeconds; yield return null; }
            into["acted"] = command.IsActed;
            into["finished"] = command.IsFinished;
            into["after"] = TacticianFacts(caster, graph);
        }

        private JArray TacticianWorld(CavalierClassGraph graph, params UnitEntityData[] units) => new JArray(units.Where(u => u != null).Select(u => TacticianFacts(u, graph)));

        private IEnumerator TacticianShare(Game game, CavalierClassGraph graph)
        {
            fixtureEvidence["tactician"] = tactician;
            var owner = fixtureAdmission.Rider;
            var horse = fixtureAdmission.Horse;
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
            var all = new[] { owner, horse, a, aHorse, b, bHorse, game.Player.MainCharacter.Value };
            var ai = typeof(UnitEntityData).GetField("m_AiEnabled", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var lease = new ScopedDiagnosticAiLease<UnitEntityData>(u => u.UniqueId, u => all.Contains(u) && u.IsInState && u.Group.IsPlayerParty,
                u => u.Commands.Empty, u => (bool)ai.GetValue(u), u => u.IsAIEnabled, (u, value) => u.IsAIEnabled = value);
            lease.Acquire(all);
            try
            {
                // The 30-foot boundary (9.144 m plus the recipient's footprint, native): the owner's Horse just inside, the second
                // hire's Horse just outside; both move across the boundary immediately after the cast.
                var origin = a.Position;
                var dir = Quaternion.Euler(0f, 90f, 0f) * Vector3.forward;
                var limit = CavalierTacticianRules.ShareRangeFeet.Feet().Meters;
                b.Position = TacticianPoint(origin, dir, 3f);
                owner.Position = TacticianPoint(origin, -dir, 5f);
                aHorse.Position = TacticianPoint(origin, Quaternion.Euler(0f, 45f, 0f) * dir, 3f);
                horse.Position = TacticianPoint(origin, Vector3.forward, limit + horse.View.Corpulence - 0.3f);
                bHorse.Position = TacticianPoint(origin, -Vector3.forward, limit + bHorse.View.Corpulence + 0.3f);
                for (var i = 0; i < 10; i++) { fixtureStepStarted = elapsedSeconds; yield return null; }
                tactician["beforeShare"] = TacticianWorld(graph, all);
                tactician["range"] = new JArray(all.Where(u => u != a).Select(u => TacticianRange(a, u)));
                var cast = new JObject();
                tactician["cast"] = cast;
                var castStep = TacticianCast(a, graph.TacticianVariants[index], graph, cast);
                while (castStep.MoveNext()) yield return null;
                cast["frame"] = Time.frameCount;
                cast["world"] = TacticianWorld(graph, all);
                // Movement after the snapshot changes nothing.
                horse.Position = TacticianPoint(origin, Vector3.forward, limit + horse.View.Corpulence + 3f);
                bHorse.Position = TacticianPoint(origin, -Vector3.forward, 3f);
                for (var i = 0; i < 30; i++) { fixtureStepStarted = elapsedSeconds; yield return null; }
                tactician["afterMovement"] = TacticianWorld(graph, all);
                tactician["rangeAfterMovement"] = new JArray(all.Where(u => u != a).Select(u => TacticianRange(a, u)));
                // Pause: no game time passes.
                game.IsPaused = true;
                var paused = TacticianWorld(graph, all);
                for (var i = 0; i < 60; i++) { fixtureStepStarted = elapsedSeconds; yield return null; game.IsPaused = true; }
                tactician["pause"] = new JObject { ["before"] = paused, ["after"] = TacticianWorld(graph, all) };
                game.IsPaused = false;
                // A cast with no use left is refused natively; the existing share stays.
                var refused = new JObject();
                tactician["refused"] = refused;
                var refusedStep = TacticianCast(a, graph.TacticianVariants[index], graph, refused);
                while (refusedStep.MoveNext()) yield return null;
                refused["world"] = TacticianWorld(graph, all);
                // The second source shares the same feat.
                var second = new JObject();
                tactician["second"] = second;
                var secondStep = TacticianCast(b, graph.TacticianVariants[index], graph, second);
                while (secondStep.MoveNext()) yield return null;
                second["world"] = TacticianWorld(graph, all);
                // Both expiries, observed in order (the first source's share was cast first).
                var expiries = new JArray();
                tactician["expiries"] = expiries;
                var waited = 0;
                var seen = TacticianWorld(graph, all).ToString();
                while (waited++ < 3000)
                {
                    fixtureStepStarted = elapsedSeconds;
                    yield return null;
                    var now = TacticianWorld(graph, all);
                    var text = now.ToString();
                    if (text == seen) continue;
                    var shares = now.Sum(u => ((JArray)u["shares"]).Count);
                    if (now.Sum(u => ((JArray)u["shares"]).Count) != JArray.Parse(seen).Sum(u => ((JArray)u["shares"]).Count) ||
                        now.Select(u => u["feats"].ToString()).SequenceEqual(JArray.Parse(seen).Select(u => u["feats"].ToString())) == false)
                        expiries.Add(new JObject { ["frame"] = Time.frameCount, ["gameSeconds"] = game.TimeController.GameTime.TotalSeconds, ["world"] = now });
                    seen = text;
                    if (shares == 0) break;
                }
                tactician["final"] = TacticianWorld(graph, all);
            }
            finally { lease.Restore(all); }
        }

        private IEnumerator TacticianSwift(Game game, CavalierClassGraph graph)
        {
            fixtureEvidence["tactician"] = tactician;
            tactician["olderCheckpoint"] = TacticianFacts(fixtureAdmission.Rider, graph);
            var hires = TacticianHires(game, graph, 1, 20);
            try { while (hires.MoveNext()) yield return null; }
            finally { (hires as IDisposable)?.Dispose(); }
            var a = tacticianHired[0];
            if (a.Descriptor.Resources.GetResourceAmount(graph.TacticianResource) < CavalierTacticianRules.DailyUses(20))
                Kingmaker.Controllers.Rest.RestController.ApplyRest(a.Descriptor);
            var feat = a.Descriptor.Progression.GetSelections(graph.TacticianSelection, 17).Single();
            var index = Array.IndexOf(graph.TeamworkFeats, feat);
            var owner = fixtureAdmission.Rider;
            owner.Position = TacticianPoint(a.Position, Vector3.forward, 4f);
            for (var i = 0; i < 10; i++) { fixtureStepStarted = elapsedSeconds; yield return null; }
            var cast = new JObject();
            tactician["cast"] = cast;
            var castStep = TacticianCast(a, graph.TacticianVariants[graph.TeamworkFeats.Length + index], graph, cast);
            while (castStep.MoveNext()) yield return null;
            cast["recipient"] = TacticianFacts(owner, graph);
        }
    }
}
