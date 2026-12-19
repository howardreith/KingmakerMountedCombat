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
        // 2 (review R4): fact instances with ranks, variant feats, the cast variant and command, the rest actor, fault and interruption
        // always written, the derived teamwork map and each expiry's previous unchanged sample.
        private const int TacticianRecordVersion = 2;
        private bool tacticianHoldPause;
        private UnitEntityData[] tacticianHired;
        private readonly List<Sprint8Build> tacticianBuilds = new List<Sprint8Build>();

        private static JObject TacticianFacts(UnitEntityData unit, CavalierClassGraph graph)
        {
            var d = unit.Descriptor;
            var picks = new JArray();
            for (var level = 1; level <= 40; level++)
                foreach (var feat in d.Progression.GetSelections(graph.TacticianSelection, level)) picks.Add(level + ":" + feat.AssetGuid);
            var feats = new JArray(graph.TeamworkFeats.Where(f => !ReferenceEquals(f, null) && d.Progression.Features.HasFact(f))
                .Select(f => f.AssetGuid + "/" + RuntimeHelpers.GetHashCode(d.Progression.Features.GetFact(f))));
            // Record version 2 (review R4): every teamwork fact instance (feats above is one lookup per blueprint, so it can never
            // show a duplicate), and each visible variant with the feat its earned-visibility component names and its native action.
            var teamwork = new HashSet<BlueprintFeature>(graph.TeamworkFeats.Where(f => !ReferenceEquals(f, null)));
            // A native duplicate grant is a rank (FeatureCollection.AddFact calls AddRank on the held instance), so each instance's rank is written.
            var featFacts = new JArray(d.Progression.Features.RawFacts.Where(fact => fact?.Blueprint is BlueprintFeature bf && teamwork.Contains(bf))
                .Select(fact => fact.Blueprint.AssetGuid + "/" + RuntimeHelpers.GetHashCode(fact) + "/" + ((fact as Feature)?.Rank ?? 0)));
            var visible = new JArray();
            var variantFeats = new JArray();
            foreach (var parent in new[] { graph.TacticianAbility, graph.TacticianSwiftAbility })
            {
                var fact = d.Abilities.GetAbility(parent);
                if (fact == null) continue;
                visible.Add(parent.AssetGuid + (fact.Data.IsVisible() ? ":shown" : ":hidden"));
                foreach (var variant in graph.TacticianVariants.Where(v => ReferenceEquals(v.Parent, parent)))
                {
                    var data = new AbilityData(fact.Data, variant);
                    if (!data.IsVisible()) continue;
                    var state = data.IsAvailableForCast ? "castable" : "unavailable";
                    visible.Add(variant.AssetGuid + ":" + state);
                    variantFeats.Add(new JObject { ["variant"] = variant.AssetGuid, ["parent"] = parent.AssetGuid,
                        ["feat"] = variant.GetComponent<CavalierTacticianEarned>()?.Feat?.AssetGuid, ["action"] = variant.ActionType.ToString(), ["state"] = state });
                }
            }
            return new JObject { ["id"] = unit.UniqueId, ["cavalier"] = d.Progression.GetClassLevel(graph.Class), ["character"] = d.Progression.CharacterLevel,
                ["tactician"] = d.Progression.Features.HasFact(graph.Tactician), ["greater"] = d.Progression.Features.HasFact(graph.GreaterTactician),
                ["master"] = d.Progression.Features.HasFact(graph.MasterTactician), ["pool"] = d.Resources.GetResourceAmount(graph.TacticianResource),
                ["poolMax"] = graph.TacticianResource.GetMaxAmount(d), ["picks"] = picks, ["feats"] = feats, ["featFacts"] = featFacts, ["shares"] = TacticianShares(unit),
                ["visible"] = visible, ["variantFeats"] = variantFeats, ["standard"] = unit.CombatState.Cooldown.StandardAction, ["swift"] = unit.CombatState.Cooldown.SwiftAction,
                ["conscious"] = d.State.IsConscious, ["position"] = new JArray(unit.Position.x, unit.Position.y, unit.Position.z) };
        }

        // Record version 2: the derived teamwork map (product key = native feat guid/name, in the graph's order), so each variant's and
        // share buff's key can be tied to its native feat.
        private static JArray TacticianTeamwork(CavalierClassGraph graph) => new JArray(Enumerable.Range(0, Math.Min(graph.TeamworkFeats.Length, CavalierTacticianFeats.Keys.Length))
            .Select(i => CavalierTacticianFeats.Keys[i] + "=" + (ReferenceEquals(graph.TeamworkFeats[i], null) ? "" : graph.TeamworkFeats[i].AssetGuid + "/" + graph.TeamworkFeats[i].name)));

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

        // A walkable point whose horizontal distance from the origin lies in [min, max] (with native line of sight when asked), over 48
        // bearings and five radii of the band (middle first); null when the area has none. The share-03 run (Sprint 03 ledger row 20) found no
        // point within 0.2 m of an exact boundary distance in the hub, so boundary units take a band and the native range is recorded.
        // Each band starts at its own bearing and keeps TacticianClearance from every point already chosen, so no two units touch.
        private const float TacticianClearance = 2f;

        // The navmesh node nearest to the point at this bearing (degrees) and horizontal radius from the origin.
        private static Pathfinding.NNInfo PlacementNode(Vector3 origin, float bearing, float radius) =>
            global::AstarPath.active.GetNearest(origin + Quaternion.Euler(0f, bearing, 0f) * Vector3.forward * radius);

        // The start itself, then the walkable points on each ring around it (16 bearings each).
        private static List<Vector3> PlacementOrigins(Vector3 start, params float[] rings)
        {
            var origins = new List<Vector3> { start };
            foreach (var ring in rings)
                for (var i = 0; i < 16; i++)
                {
                    var nearest = PlacementNode(start, i * 22.5f, ring);
                    if (nearest.node != null && nearest.node.Walkable) origins.Add(nearest.clampedPosition);
                }
            return origins;
        }

        // The positions of every living conscious ally of the unit outside the observed units (optionally only those in the game).
        private static Vector3[] PlacementBystanders(UnitEntityData unit, UnitEntityData[] observed, bool inGame) =>
            Game.Instance.State.Units.Where(u => u?.Descriptor != null && (!inGame || u.IsInGame) && !observed.Contains(u) && u.IsAlly(unit) &&
                u.Descriptor.State.IsConscious && !u.Descriptor.State.IsDead).Select(u => u.Position).ToArray();

        // The life run also asks for at least awayMin horizontal metres from away, and a plan for a point that meets a second condition.
        private static Vector3? TacticianBand(Vector3 origin, float min, float max, bool los, int start, List<Vector3> taken, Vector3 away = default(Vector3), float awayMin = 0f, Func<Vector3, bool> within = null)
        {
            foreach (var f in new[] { 0.5f, 0.25f, 0.75f, 0f, 1f })
                for (var k = 0; k < 48; k++)
                {
                    var i = (start + k) % 48;
                    var nearest = PlacementNode(origin, i * 7.5f, min + (max - min) * f);
                    var distance = BannerDistance(nearest.clampedPosition, origin);
                    if (nearest.node != null && nearest.node.Walkable && distance >= min && distance <= max && BannerDistance(nearest.clampedPosition, away) >= awayMin &&
                        taken.All(t => Vector3.Distance(t, nearest.clampedPosition) >= TacticianClearance) &&
                        (!los || GameHelper.CheckLOS(origin, nearest.clampedPosition)) && (within == null || within(nearest.clampedPosition))) return nearest.clampedPosition;
                }
            return null;
        }

        // Every point of one layout from one origin, or null if any is missing. Bands are (min, max, line of sight); the far band is open.
        private static Vector3[] TacticianLayout(Vector3 origin, float[][] bands)
        {
            var points = new Vector3[bands.Length];
            var taken = new List<Vector3> { origin };
            for (var i = 0; i < bands.Length; i++)
            {
                var found = TacticianBand(origin, bands[i][0], bands[i][1], bands[i][2] > 0f, i * 7, taken);
                if (found == null) return null;
                points[i] = found.Value;
                taken.Add(found.Value);
            }
            return points;
        }

        // The first origin (the caster's own position, then walkable points 6, 12 and 18 m around it) from which the whole layout fits;
        // the origin, the points' distances and the number of origins tried are recorded. Fails before any cast when none fits. An origin
        // with a conscious ally of the caster outside the observed units within 30 ft plus 8 m is skipped (it could receive a share and
        // fail the area-wide recipient comparison); the skipped count is recorded.
        private Vector3[] TacticianPlace(UnitEntityData caster, float[][] bands, string key, UnitEntityData[] observed)
        {
            var reach = CavalierTacticianRules.ShareRangeFeet.Feet().Meters + 8f;
            var bystanders = PlacementBystanders(caster, observed, false);
            var crowded = 0;
            var origins = PlacementOrigins(caster.Position, 6f, 12f, 18f);
            for (var o = 0; o < origins.Count; o++)
            {
                if (bystanders.Any(p => Vector3.Distance(p, origins[o]) <= reach)) { crowded++; continue; }
                var points = TacticianLayout(origins[o], bands);
                if (points == null) continue;
                var origin = origins[o];
                tactician[key] = new JObject { ["originsTried"] = o + 1, ["crowdedOrigins"] = crowded, ["bystanders"] = bystanders.Length, ["origin"] = new JArray(origin.x, origin.y, origin.z),
                    ["distances"] = new JArray(points.Select(pt => { var d = pt - origin; d.y = 0f; return (object)d.magnitude; }).ToArray()) };
                return new[] { origin }.Concat(points).ToArray();
            }
            tactician[key] = new JObject { ["originsTried"] = origins.Count, ["crowdedOrigins"] = crowded, ["bystanders"] = bystanders.Length, ["fits"] = false };
            throw new InvalidOperationException("No Tactician layout fits around the caster (" + origins.Count + " origins)");
        }

        // Any walkable point at least the given horizontal distance away (for a unit that must simply be out of range).
        private static Vector3 TacticianFarPoint(Vector3 origin, float atLeast, params Vector3[] taken) =>
            TacticianFindFarPoint(origin, atLeast, taken) ?? throw new InvalidOperationException("No walkable point beyond " + atLeast + " m");

        private static Vector3? TacticianFindFarPoint(Vector3 origin, float atLeast, params Vector3[] taken)
        {
            for (var extra = 0f; extra <= 12f; extra += 2f)
                for (var i = 0; i < 16; i++)
                {
                    var nearest = PlacementNode(origin, i * 22.5f, atLeast + extra);
                    if (nearest.node != null && nearest.node.Walkable && BannerDistance(nearest.clampedPosition, origin) >= atLeast &&
                        taken.All(t => Vector3.Distance(t, nearest.clampedPosition) >= TacticianClearance)) return nearest.clampedPosition;
                }
            return null;
        }

        // The nearest walkable point at least the given horizontal distance from both casters (the known receipts show the hub's ground
        // ending about 14 m from the hires, so a fixed margin measured from one caster alone could ask for ground that is not there).
        private static Vector3 TacticianClearPoint(Vector3 first, Vector3 second, float atLeast, params Vector3[] taken)
        {
            for (var radius = atLeast; radius <= atLeast + 16f; radius += 1f)
                for (var i = 0; i < 24; i++)
                {
                    var nearest = PlacementNode(first, i * 15f, radius);
                    if (nearest.node != null && nearest.node.Walkable && BannerDistance(nearest.clampedPosition, first) >= atLeast &&
                        BannerDistance(nearest.clampedPosition, second) >= atLeast &&
                        taken.All(t => Vector3.Distance(t, nearest.clampedPosition) >= TacticianClearance)) return nearest.clampedPosition;
                }
            throw new InvalidOperationException("No walkable point beyond " + atLeast + " m of both casters");
        }

        private IEnumerator TacticianFrames(int frames)
        {
            for (var i = 0; i < frames; i++) { fixtureStepStarted = elapsedSeconds; yield return null; }
        }

        // Hire one Cavalier through the native one-level hire, as the Demanding overlap does, then level it with the real controller to
        // reach (at most its admitted ceiling; the life run levels its second hire once more later, through the same builder).
        private IEnumerator HireTactician(Game game, CavalierClassGraph graph, string name, string pick, int ceiling, int reach, JArray levels, List<UnitEntityData> hired,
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
            // The pick is the level-1 choice only; the same selection returns at 9 and 17 for a different feat.
            BuilderFallbackChoice.ConsumeFirstLevelPin(build.Choices, graph.TacticianSelection.AssetGuid);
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
                if (unit.Descriptor.Progression.CharacterLevel >= reach) break;
                CommitChallengeFixtureLevel(game, graph, unit, build, new JArray());
                stepStarted = elapsedSeconds;
                yield return null;
            }
            hired.Add(unit);
            tacticianBuilds.Add(build);
        }

        // picks, reach and ceilings (life only): each hire's own Tactician choice (null: the native first legal pick), level reached now
        // and admitted ceiling. Without them the first hire takes the native first legal pick and the second the same feat.
        private IEnumerator TacticianHires(Game game, CavalierClassGraph graph, int count, int ceiling, string[] picks = null, int[] reach = null, int[] ceilings = null) =>
            CavalierHires(game, graph, ceilings ?? Enumerable.Repeat(ceiling, count).ToArray(), tactician, "KMC Tactician ", true, unit => TacticianFacts(unit, graph),
                picks, reach);

        // The guarded private publication, one native hire per ceiling (Tactician and Banner selections), auto-level off; the
        // publication is withdrawn and auto-level restored in finally, each recorded on the scenario's own evidence object.
        // picks and reach as TacticianHires describes (null: the shared pick rule and each hire's own ceiling).
        private IEnumerator CavalierHires(Game game, CavalierClassGraph graph, int[] ceilings, JObject into, string name, bool samePick,
            Func<UnitEntityData, JObject> facts, string[] picks = null, int[] reach = null, Func<IEnumerator> sequence = null)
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
                // A native plan (RuntimeAutomationHost.CavalierPlan) hires or retrains in its own sequence, under this same publication.
                var planned = sequence?.Invoke();
                try { while (planned != null && planned.MoveNext()) yield return null; }
                finally { (planned as IDisposable)?.Dispose(); }
                string pick = null;
                for (var i = 0; i < ceilings.Length; i++)
                {
                    var levels = new JArray();
                    into["hire" + i] = levels;
                    var step = HireTactician(game, graph, name + (char)('A' + i), picks != null ? picks[i] : pick, ceilings[i],
                        reach != null ? reach[i] : ceilings[i], levels, hired, facts);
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
            // Record version 2: the variant asked for, its earned feat and native action; the run fault and the forced interruption
            // are always written (null / false when they did not happen) instead of only when they happen.
            into["variant"] = variant.AssetGuid;
            into["variantFeat"] = variant.GetComponent<CavalierTacticianEarned>()?.Feat?.AssetGuid;
            into["variantAction"] = variant.ActionType.ToString();
            into["runFault"] = JValue.CreateNull();
            into["interruptedUnfinished"] = false;
            try { caster.Commands.Run(command); }
            catch (Exception error) { into["runFault"] = error.GetType().Name + ": " + error.Message; }
            var started = elapsedSeconds;
            while (!command.IsFinished && elapsedSeconds - started < 20) { fixtureStepStarted = elapsedSeconds; yield return null; }
            into["acted"] = command.IsActed;
            into["finished"] = command.IsFinished;
            into["result"] = command.Result.ToString();
            into["commandSpell"] = command.Spell?.Blueprint?.AssetGuid;
            into["commandExecutor"] = command.Executor?.UniqueId;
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
        // change of the share and fact picture. world writes each record's snapshot (default: the share and swift TacticianWorld; the
        // life run passes its own TacticianLifeWorld, whose units also carry the fact identities its reader checks).
        private IEnumerator TacticianExpiries(Game game, CavalierClassGraph graph, UnitEntityData[] all, JArray into, Func<UnitEntityData[], JArray> world = null)
        {
            if (world == null) world = observed => TacticianWorld(graph, observed);
            var units = Game.Instance.State.Units.Where(u => u?.Descriptor != null).ToArray();
            var end = units.SelectMany(u => u.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(b => b.SelectComponents<CavalierTacticianShare>().Any()))
                .Select(b => b.EndTime.TotalSeconds).DefaultIfEmpty(game.TimeController.GameTime.TotalSeconds).Max() + 3;
            if (OwnReload) end = ownUntil;
            var started = elapsedSeconds;
            var seen = OwnReload ? OwnPicture(all) : TacticianSignature(all, graph);
            // Record version 2: the game time and frame of the last sample before each change that still showed the earlier picture
            // (the reader requires it to be the frame just before the observation).
            var previous = game.TimeController.GameTime.TotalSeconds;
            var previousFrame = Time.frameCount;
            while (game.TimeController.GameTime.TotalSeconds < end && elapsedSeconds - started < 150)
            {
                fixtureStepStarted = elapsedSeconds;
                yield return null;
                var now = OwnReload ? OwnPicture(all) : TacticianSignature(all, graph);
                if (now == seen) { previous = game.TimeController.GameTime.TotalSeconds; previousFrame = Time.frameCount; continue; }
                seen = now;
                into.Add(new JObject { ["frame"] = Time.frameCount, ["previousFrame"] = previousFrame, ["previousGameSeconds"] = previous,
                    ["gameSeconds"] = game.TimeController.GameTime.TotalSeconds, ["world"] = world(all) });
                previous = game.TimeController.GameTime.TotalSeconds;
                previousFrame = Time.frameCount;
                if (!PartyEffects(all)) break;
            }
        }

        private ScopedDiagnosticAiLease<UnitEntityData> TacticianLease(UnitEntityData[] all)
        {
            var ai = PartyAi;
            if (ai?.FieldType != typeof(bool)) throw new InvalidOperationException("The native AI field changed.");
            var lease = new ScopedDiagnosticAiLease<UnitEntityData>(u => u.UniqueId, u => all.Contains(u) && u.IsInState && u.Group.IsPlayerParty,
                u => u.Commands.Empty, u => (bool)ai.GetValue(u), u => u.IsAIEnabled, (u, value) => u.IsAIEnabled = value);
            lease.Acquire(all);
            return lease;
        }

        private IEnumerator TacticianShare(Game game, CavalierClassGraph graph)
        {
            fixtureEvidence["tactician"] = tactician;
            tactician["recordVersion"] = TacticianRecordVersion;
            tactician["teamwork"] = TacticianTeamwork(graph);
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
                var limit = CavalierTacticianRules.ShareRangeFeet.Feet().Meters;
                var hIn = limit + horse.View.Corpulence;
                var bOut = limit + bHorse.View.Corpulence;
                // b, owner, a's Horse near and visible in distinct radius bands, each from its own bearing and 2 m clear of the others; the owner's Horse 0.5-1.5 m inside its footprint limit and visible; the second
                // hire's Horse 0.5-1.5 m outside; then the owner's Horse 2-4 m outside and the second Horse 6.2-7.5 m away, visible (after the cast).
                var place = TacticianPlace(a, new[] { new[] { 2f, 3f, 1f }, new[] { 4.6f, 6f, 1f }, new[] { 3.2f, 4.4f, 1f }, new[] { hIn - 1.5f, hIn - 0.5f, 1f },
                    new[] { bOut + 0.5f, bOut + 1.5f, 0f }, new[] { hIn + 2f, hIn + 4f, 0f }, new[] { 6.2f, 7.5f, 1f } }, "layout", all);
                var origin = place[0];
                a.Position = origin;
                b.Position = place[1];
                owner.Position = place[2];
                aHorse.Position = place[3];
                horse.Position = place[4];
                bHorse.Position = place[5];
                main.Position = TacticianFarPoint(origin, limit + main.View.Corpulence + 4f, place);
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
                horse.Position = place[6];
                bHorse.Position = place[7];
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
                finally { EndHeldPause(); }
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
            tactician["recordVersion"] = TacticianRecordVersion;
            tactician["teamwork"] = TacticianTeamwork(graph);
            var owner = fixtureAdmission.Rider;
            var main = game.Player.MainCharacter.Value;
            tactician["olderCheckpoint"] = TacticianFacts(owner, graph);
            var hires = TacticianHires(game, graph, 1, 20);
            try { while (hires.MoveNext()) yield return null; }
            finally { (hires as IDisposable)?.Dispose(); }
            var a = tacticianHired[0];
            var all = new[] { owner, fixtureAdmission.Horse, a, a.Descriptor.Pet, main };
            // Levelling raises the native maximum without filling the pool; one native rest fills it (recorded, as Demanding does).
            // Record version 2: the rested actor and its maximum are recorded, so one actor and pool run from level 20 through the cast.
            var rest = new JObject { ["id"] = a.UniqueId, ["poolBefore"] = a.Descriptor.Resources.GetResourceAmount(graph.TacticianResource),
                ["poolMax"] = graph.TacticianResource.GetMaxAmount(a.Descriptor) };
            Kingmaker.Controllers.Rest.RestController.ApplyRest(a.Descriptor);
            rest["poolAfter"] = a.Descriptor.Resources.GetResourceAmount(graph.TacticianResource);
            tactician["rest"] = rest;
            var feat = a.Descriptor.Progression.GetSelections(graph.TacticianSelection, 17).Single();
            var index = Array.IndexOf(graph.TeamworkFeats, feat);
            var lease = TacticianLease(all);
            try
            {
                var place = TacticianPlace(a, new[] { new[] { 3f, 5f, 1f } }, "layout", all);
                a.Position = place[0];
                owner.Position = place[1];
                main.Position = TacticianFarPoint(a.Position, CavalierTacticianRules.ShareRangeFeet.Feet().Meters + main.View.Corpulence + 4f, place);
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
