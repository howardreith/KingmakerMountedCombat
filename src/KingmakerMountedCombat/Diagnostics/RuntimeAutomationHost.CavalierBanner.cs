using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Controllers.Combat;
using Kingmaker.Designers;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.View.MapObjects.SriptZones;
using Kingmaker.Visual.FogOfWar;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Cavalier Sprint 03B native Banner observations (lab-only; reached only from the guarded combat fixture for its declared runs).
    // The placement is planned and checked in the loaded area before any hire (fixed footprint bounds for the hires), from the first
    // origin (the main character's position, then walkable points on rings around it) whose whole layout fits and whose Banner discs
    // hold no unobserved conscious ally. Two Cavaliers are then hired through the real level-up path (S5 to level 5, S20 to level 20,
    // every level recorded); the foundation's pre-Sprint-03 L1 Cavalier and its Horse are placed inside the 60-foot boundary of S5's
    // Banner, the main character well outside both. In each phase every observed unit's native range facts, the native areas' own
    // unit lists, every Banner effect in the area (census), the Banner listeners each unit holds and the effects' player-facing icon
    // are recorded and native rules are triggered on it: Will saves from a lab-only, never registered ability context (Fear, Charm,
    // Compulsion, Fear|Compulsion, none) and attack rolls carrying an untriggered weapon attack (plain, charge, attack of opportunity,
    // charged attack of opportunity), with the unit's existing morale modifiers and the difficulty floor recorded. Three edge phases
    // then place the foundation Horse just inside, on and just outside S5's native boundary (float32 ScriptZoneCylinder test, see
    // BannerEdgeBand) and record the native cylinder test, line of sight and grid bounds beside the area's own member list.
    // After the finish state the two hires' Banners end: S5 dies, S20 is dismissed and rejoins (each recorded with every effect, area
    // and listener). Observation only, except positions, those two ends and the disclosed injected conditions: Blindness on a member and on a source and Sleeping
    // on a source (Sleeping makes the native prone controller knock the source prone and interrupt its commands; the run waits until
    // it has stood up again). A rule kind or injection is skipped and the reason recorded when a unit holds a native handler with a
    // lasting response to it.
    internal sealed partial class RuntimeAutomationHost
    {
        private readonly JObject banner = new JObject();
        private readonly List<KeyValuePair<UnitEntityData, UnitCondition>> bannerInjected = new List<KeyValuePair<UnitEntityData, UnitCondition>>();

        // Footprint bounds assumed for the hires before they exist (a Medium humanoid and a Large Horse); checked after the hires.
        private const float BannerHumanoidCorpulenceBound = 1.0f;
        private const float BannerHorseCorpulenceBound = 1.5f;

        // Native membership is ScriptZoneCylinder.Contains: GeometryUtils.SqrDistance2D(center, point) <= (Radius + corpulence)^2 in
        // single precision (Radius = 60.Feet().Meters = 60 * 0.3048f, AreaEffectView), so the decision resolves to float32 rounding:
        // about 1e-4 m on coordinates up to 1 km (ULP(1024) = 1.2e-4). The edge phases aim 1 cm inside, exactly on and 1 cm outside;
        // the reader classes a realized margin within 1 mm as on the edge (8 ULP at 1 km), 1 mm to 5 cm as inside or outside.
        internal const float BannerEdgeBand = 0.001f;
        internal const float BannerEdgeAim = 0.01f;
        internal const float BannerEdgeReach = 0.05f;

        // Native handlers whose response outlives the rule or injection (actions run, buffs removed, parries, reserved images). A
        // ModifyD20 that dispels itself is consumed by any d20 roll, so it blocks both rule kinds.
        private static readonly string[] BannerSaveBlockers = { "AddInitiatorSavingThrowTrigger", "SaveSuccessIfBonus" };
        private static readonly string[] BannerAttackBlockers = { "AddInitiatorAttackRollTrigger", "AddTargetAttackRollTrigger", "AddTargetBeforeAttackRollTrigger",
            "DuelistParry", "SiezeTheMoment", "FastBombs", "IncreaseAttackerMissChance", "MissAgainstFactOwner" };
        private static readonly string[] BannerSleepBlockers = { "AddFallProneTrigger" };

        private static readonly KeyValuePair<string, SpellDescriptor>[] BannerSaveKinds =
        {
            new KeyValuePair<string, SpellDescriptor>("none", SpellDescriptor.None),
            new KeyValuePair<string, SpellDescriptor>("fear", SpellDescriptor.Fear),
            new KeyValuePair<string, SpellDescriptor>("charm", SpellDescriptor.Charm),
            new KeyValuePair<string, SpellDescriptor>("compulsion", SpellDescriptor.Compulsion),
            new KeyValuePair<string, SpellDescriptor>("fearCompulsion", SpellDescriptor.Fear | SpellDescriptor.Compulsion),
        };

        // The three edge phases: name, intended class and aimed margin (positive inside).
        private static readonly string[] BannerEdgePhases = { "Ein", "Eon", "Eout" };
        private static readonly string[] BannerEdgeClasses = { "in", "on", "out" };
        private static readonly float[] BannerEdgeAims = { BannerEdgeAim, 0f, -BannerEdgeAim };

        private sealed class BannerPlan
        {
            internal Vector3 Origin, OwnerIn, HorseOn, S5Horse, Far, S20Horse, Main, Near, OwnerOut, S5End, S5HorseEnd;
            internal Vector3[] Edges;
            internal float Limit, Away, EdgeBearing;
        }

        private static IEnumerable<Buff> BannerEffects(UnitEntityData unit, CavalierClassGraph graph) =>
            unit.Descriptor.Buffs.RawFacts.OfType<Buff>().Where(b => ReferenceEquals(b.Blueprint, graph.BannerEffect));

        // Each effect with its source and area, and its player-facing presentation (the member's buff icon, name and visibility).
        private static JArray BannerEffectRows(UnitEntityData unit, CavalierClassGraph graph) => new JArray(BannerEffects(unit, graph).Select(b => new JObject {
            ["caster"] = b.Context?.MaybeCaster?.UniqueId, ["area"] = b.SourceAreaEffectId, ["instance"] = RuntimeHelpers.GetHashCode(b),
            ["icon"] = b.Blueprint.Icon != null, ["name"] = b.Blueprint.Name, ["hidden"] = b.Blueprint.IsHiddenInUI }));

        // The Banner rule listeners the unit holds: CavalierBannerBonus components subscribed on its native initiator rulebook lists.
        private static readonly FieldInfo BannerListenerMap = typeof(RulebookSubscriptionManager<IInitiatorRulebookSubscriber>).GetField("m_Listeners",
            BindingFlags.Instance | BindingFlags.NonPublic);

        private static int BannerListenerCount(object manager, Type rule)
        {
            if (manager == null) return 0;
            if (BannerListenerMap == null || !typeof(IDictionary).IsAssignableFrom(BannerListenerMap.FieldType))
                throw new MissingFieldException("Exact native rulebook listener contract changed.");
            var map = (IDictionary)BannerListenerMap.GetValue(manager);
            var list = map.Contains(rule) ? map[rule] : null;
            if (list == null) return 0;
            var field = list.GetType().GetField("List", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null || !typeof(IList).IsAssignableFrom(field.FieldType)) throw new MissingFieldException("Exact native subscriber list contract changed.");
            return ((IList)field.GetValue(list)).OfType<CavalierBannerBonus>().Count();
        }

        private static JObject BannerListeners(UnitEntityData unit)
        {
            var manager = RulebookEventBus.InitiatorRulebookSubscribers.Get(unit);
            return new JObject { ["save"] = BannerListenerCount(manager, typeof(RuleSavingThrow)), ["attack"] = BannerListenerCount(manager, typeof(RuleAttackRoll)) };
        }

        private static bool BannerConscious(UnitEntityData unit)
        {
            var state = unit.Descriptor.State;
            return state.IsConscious && !state.HasCondition(UnitCondition.Sleeping) && !state.HasCondition(UnitCondition.Unconscious);
        }

        private static JObject BannerFacts(UnitEntityData unit, CavalierClassGraph graph)
        {
            var d = unit.Descriptor;
            return new JObject { ["id"] = unit.UniqueId, ["cavalier"] = d.Progression.GetClassLevel(graph.Class), ["character"] = d.Progression.CharacterLevel,
                ["banner"] = d.Progression.Features.HasFact(graph.Banner), ["greater"] = d.Progression.Features.HasFact(graph.GreaterBanner),
                ["aura"] = d.Buffs.HasFact(graph.BannerAura), ["lifeState"] = d.State.LifeState.ToString(), ["conscious"] = BannerConscious(unit),
                ["sleeping"] = d.State.HasCondition(UnitCondition.Sleeping), ["unconscious"] = d.State.HasCondition(UnitCondition.Unconscious),
                ["prone"] = d.State.Prone.Active, ["invisible"] = d.State.HasCondition(UnitCondition.Invisible), ["blind"] = d.State.HasCondition(UnitCondition.Blindness),
                ["seeInvisibility"] = d.State.HasCondition(UnitCondition.SeeInvisibility), ["effects"] = BannerEffectRows(unit, graph),
                ["listeners"] = BannerListeners(unit), ["position"] = new JArray(unit.Position.x, unit.Position.y, unit.Position.z) };
        }

        // The native facts membership and benefit are decided from, per source and unit (the reader derives the expectations).
        private static JObject BannerRange(CavalierClassGraph graph, UnitEntityData source, UnitEntityData unit) => new JObject { ["source"] = source.UniqueId, ["id"] = unit.UniqueId,
            ["isSource"] = ReferenceEquals(unit, source), ["ally"] = source.IsAlly(unit), ["distance"] = unit.DistanceTo(source.Position),
            ["corpulence"] = unit.View.Corpulence, ["inRange"] = unit.IsUnitInRange(source.Position, CavalierBannerRules.RangeFeet.Feet().Meters, false),
            ["los"] = GameHelper.CheckLOS(source.Position, unit.Position), ["blind"] = unit.Descriptor.State.HasCondition(UnitCondition.Blindness),
            ["seeInvisibility"] = unit.Descriptor.State.HasCondition(UnitCondition.SeeInvisibility), ["conscious"] = BannerConscious(unit),
            ["effects"] = BannerEffectRows(unit, graph) };

        // Every live native Banner area in the loaded area: its caster and the units the engine holds inside each.
        private static IEnumerable<AreaEffectEntityData> BannerLiveAreas(CavalierClassGraph graph) =>
            Game.Instance.State.AreaEffects.Where(a => a != null && ReferenceEquals(a.Blueprint, graph.BannerArea));

        private static JArray BannerAreas(CavalierClassGraph graph) => new JArray(BannerLiveAreas(graph)
            .Select(a => new JObject { ["id"] = a.UniqueId, ["caster"] = a.Context?.MaybeCaster?.UniqueId, ["ended"] = a.IsEnded,
                ["units"] = new JArray(a.UnitsInside.Where(u => u != null).Select(u => u.UniqueId)) }));

        // Every unit in the loaded area holding any Banner effect, observed or not, so a recipient outside the observed set shows.
        private static JArray BannerCensus(CavalierClassGraph graph) => new JArray(Game.Instance.State.Units.Where(u => u?.Descriptor != null && BannerEffects(u, graph).Any())
            .Select(u => new JObject { ["id"] = u.UniqueId, ["effects"] = BannerEffectRows(u, graph) }));

        private static string BannerSignature(IEnumerable<UnitEntityData> units, CavalierClassGraph graph) =>
            string.Join("|", units.Select(u => u.UniqueId + "=" + u.Descriptor.Buffs.HasFact(graph.BannerAura) + ":" + u.Descriptor.State.Prone.Active + ":" +
                string.Join(",", BannerEffects(u, graph).Select(b => b.Context?.MaybeCaster?.UniqueId + "/" + b.SourceAreaEffectId).OrderBy(s => s, StringComparer.Ordinal))));

        private static float BannerDistance(Vector3 a, Vector3 b)
        {
            var delta = a - b;
            delta.y = 0f;
            return delta.magnitude;
        }

        // A walkable point at the given horizontal distance (within the tolerance) that also satisfies the placement predicate.
        private static Vector3 BannerAt(Vector3 origin, Vector3 direction, float meters, Func<Vector3, bool> ok, string label)
        {
            foreach (var tolerance in new[] { 0.1f, 0.2f })
                for (var i = 0; i < 32; i++)
                {
                    var nearest = global::AstarPath.active.GetNearest(origin + Quaternion.Euler(0f, i * 11.25f, 0f) * direction * meters);
                    if (nearest.node != null && nearest.node.Walkable && Math.Abs(BannerDistance(nearest.clampedPosition, origin) - meters) <= tolerance &&
                        ok(nearest.clampedPosition)) return nearest.clampedPosition;
                }
            throw new InvalidOperationException("No walkable Banner point for " + label + " at " + meters + " m");
        }

        // The nearest walkable point at least the given horizontal distance away that satisfies the placement predicate.
        private static Vector3 BannerBeyond(Vector3 origin, float atLeast, Func<Vector3, bool> ok, string label)
        {
            for (var extra = 0f; extra <= 40f; extra += 1f)
                for (var i = 0; i < 16; i++)
                {
                    var nearest = PlacementNode(origin, i * 22.5f, atLeast + extra);
                    if (nearest.node != null && nearest.node.Walkable && BannerDistance(nearest.clampedPosition, origin) >= atLeast && ok(nearest.clampedPosition))
                        return nearest.clampedPosition;
                }
            throw new InvalidOperationException("No walkable Banner point for " + label + " beyond " + atLeast + " m");
        }

        // An exact point on the navmesh: the native movement graph (ObstacleAnalyzer.GetNearestNode, graphs[0] under its navmesh
        // constraint) must return the asked horizontal coordinates themselves (within 1 mm; native IsPointInsideNavMesh allows 1 cm) on
        // a walkable node, never a node centre; the ground height is the graph's. Null when the point is off the navmesh.
        internal const float BannerExactGap = 0.001f;

        private static Vector3? BannerExact(Vector3 wanted)
        {
            var nearest = Kingmaker.View.ObstacleAnalyzer.GetNearestNode(wanted);
            if (nearest.node == null || !nearest.node.Walkable || BannerDistance(nearest.clampedPosition, wanted) > BannerExactGap) return null;
            return new Vector3(wanted.x, nearest.clampedPosition.y, wanted.z);
        }

        // The edge line for the foundation Horse: one bearing 30 to 60 degrees off the world axes (inside the native grid-bounds
        // square of the area, whose GetInBounds query spans the radius without the footprint), the three aimed margins from the
        // origin, every point exact, walkable, in line of sight of the origin and acceptable to the predicate.
        private static bool BannerEdgeLine(Vector3 origin, float limit, float corpulence, Func<Vector3, bool> ok, out Vector3[] points, out float bearing)
        {
            foreach (var quadrant in new[] { 0f, 90f, 180f, 270f })
                foreach (var offset in new[] { 45f, 37.5f, 52.5f, 30f, 60f })
                {
                    bearing = quadrant + offset;
                    var direction = Quaternion.Euler(0f, bearing, 0f) * Vector3.forward;
                    points = new Vector3[BannerEdgeAims.Length];
                    var fits = true;
                    for (var k = 0; k < points.Length && fits; k++)
                    {
                        var exact = BannerExact(origin + direction * (limit + corpulence - BannerEdgeAims[k]));
                        fits = exact != null && GameHelper.CheckLOS(origin, exact.Value) && ok(exact.Value);
                        if (fits) points[k] = exact.Value;
                    }
                    if (fits) return true;
                }
            points = null;
            bearing = 0f;
            return false;
        }

        private static JArray BannerVector(Vector3 v) => new JArray(v.x, v.y, v.z);

        // Every point of the run from one origin. The foundation pair and the main character use their own footprints; the hires and
        // their Horses use the fixed bounds. The 'on' boundary Horse is placed about 30 degrees off the world axes. Teleports are the
        // shortest the separation allows (each search starts at its minimum distance). A source point (S5's origin, S20 near or far,
        // S5's finish) must keep both Banners' discs plus 8 m clear of every unobserved conscious ally.
        private static BannerPlan BannerPlanPoints(Vector3 origin, float ownerCorp, float horseCorp, float mainCorp, Func<Vector3, bool> clearSource)
        {
            var plan = new BannerPlan { Origin = origin, Limit = CavalierBannerRules.RangeFeet.Feet().Meters };
            var limit = plan.Limit;
            if (!clearSource(origin)) throw new InvalidOperationException("Banner origin near an unobserved ally");
            plan.Away = limit + 3f + Math.Max(Math.Max(BannerHumanoidCorpulenceBound, BannerHorseCorpulenceBound), Math.Max(ownerCorp, horseCorp));
            var away = plan.Away;
            plan.HorseOn = BannerAt(origin, Quaternion.Euler(0f, 30f, 0f) * Vector3.forward, limit + horseCorp - 0.3f, p => GameHelper.CheckLOS(origin, p), "Horse on the boundary");
            plan.OwnerIn = BannerAt(origin, Quaternion.Euler(0f, -30f, 0f) * Vector3.forward, limit + ownerCorp - 1f,
                p => GameHelper.CheckLOS(origin, p) && BannerDistance(p, plan.HorseOn) > 2f, "owner inside");
            var bearing = plan.OwnerIn - origin;
            bearing.y = 0f;
            bearing.Normalize();
            plan.S5Horse = BannerAt(origin, Quaternion.Euler(0f, 180f, 0f) * bearing, 3f, p => GameHelper.CheckLOS(origin, p), "S5 Horse");
            var members = new[] { origin, plan.OwnerIn, plan.HorseOn, plan.S5Horse };
            plan.Far = BannerBeyond(origin, away, p => members.All(m => BannerDistance(p, m) >= away) && clearSource(p), "S20 apart");
            plan.S20Horse = BannerAt(plan.Far, bearing, 3f, p => GameHelper.CheckLOS(plan.Far, p) && members.All(m => BannerDistance(p, m) >= away), "S20 Horse");
            var mainAway = limit + mainCorp + 10f;
            plan.Main = BannerBeyond(origin, mainAway, p => BannerDistance(p, plan.Far) >= mainAway && BannerDistance(p, plan.S20Horse) >= limit + 3f &&
                members.All(m => BannerDistance(p, m) >= limit + 3f), "main character apart");
            var centroid = (plan.OwnerIn + plan.HorseOn) * 0.5f - origin;
            centroid.y = 0f;
            plan.Near = BannerAt(origin, centroid.normalized, 2f, p => BannerDistance(p, plan.OwnerIn) < limit + ownerCorp - 0.1f &&
                BannerDistance(p, plan.HorseOn) < limit + horseCorp - 0.1f && GameHelper.CheckLOS(p, plan.OwnerIn) && GameHelper.CheckLOS(p, plan.HorseOn) &&
                BannerDistance(p, plan.Main) >= mainAway - 6f && clearSource(p), "S20 near");
            plan.OwnerOut = BannerAt(origin, bearing, limit + ownerCorp + 3f, p => BannerDistance(p, plan.Far) >= away && BannerDistance(p, plan.Main) >= 2f, "owner outside");
            var rest = new[] { plan.OwnerIn, plan.HorseOn, plan.Main };
            plan.S5End = BannerAt(plan.Far, Quaternion.Euler(0f, 90f, 0f) * bearing, 3f, p => rest.All(m => BannerDistance(p, m) >= away) && clearSource(p), "S5 finish");
            plan.S5HorseEnd = BannerAt(plan.Far, Quaternion.Euler(0f, -90f, 0f) * bearing, 4f, p => rest.All(m => BannerDistance(p, m) >= away), "S5 Horse finish");
            var taken = new[] { plan.OwnerIn, plan.S5Horse, origin };
            if (!BannerEdgeLine(origin, limit, horseCorp, p => taken.All(t => BannerDistance(p, t) > 2f) && BannerDistance(p, plan.Far) >= away,
                out plan.Edges, out plan.EdgeBearing)) throw new InvalidOperationException("No exact Banner edge line for the Horse");
            return plan;
        }

        // The first origin whose whole layout fits: the main character's position, then walkable points on rings of 12, 24, 36 and
        // 48 m around it (16 bearings each). An origin whose source discs would reach an unobserved conscious ally is refused.
        private static BannerPlan BannerPlanSearch(Vector3 start, float ownerCorp, float horseCorp, float mainCorp, Vector3[] bystanders, JObject search)
        {
            var reach = CavalierBannerRules.RangeFeet.Feet().Meters + 8f;
            Func<Vector3, bool> clear = p => bystanders.All(b => BannerDistance(b, p) > reach);
            var origins = PlacementOrigins(start, 12f, 24f, 36f, 48f);
            var crowded = 0;
            var errors = new List<string>();
            for (var o = 0; o < origins.Count; o++)
            {
                if (!clear(origins[o])) { crowded++; continue; }
                try
                {
                    var plan = BannerPlanPoints(origins[o], ownerCorp, horseCorp, mainCorp, clear);
                    BannerSearchRecord(search, origins.Count, bystanders.Length, o + 1, crowded, errors);
                    return plan;
                }
                catch (InvalidOperationException error) { if (errors.Count < 8) errors.Add(error.Message); }
            }
            BannerSearchRecord(search, origins.Count, bystanders.Length, origins.Count, crowded, errors);
            throw new InvalidOperationException("No Banner layout fits around the main character (" + origins.Count + " origins, " + crowded + " crowded)");
        }

        // The recorded geometry, built by pure functions of the inputs (the offline reader check calls them with fixed inputs).
        private static void BannerSearchRecord(JObject search, int candidates, int bystanders, int tried, int crowded, IEnumerable<string> errors)
        {
            search["candidates"] = candidates;
            search["bystanders"] = bystanders;
            search["originsTried"] = tried;
            search["crowdedOrigins"] = crowded;
            search["errors"] = new JArray(errors.Cast<object>().ToArray());
        }

        private static JObject BannerGeometryRecord(float ownerCorp, float horseCorp, float mainCorp) => new JObject {
            ["humanoidBound"] = BannerHumanoidCorpulenceBound, ["horseBound"] = BannerHorseCorpulenceBound,
            ["ownerCorpulence"] = ownerCorp, ["horseCorpulence"] = horseCorp, ["mainCorpulence"] = mainCorp };

        private static void BannerGeometryPlanned(JObject geometry, BannerPlan plan)
        {
            geometry["fits"] = true;
            geometry["plan"] = BannerPlanRecord(plan);
        }

        private static bool BannerGeometryHires(JObject geometry, float[] hireCorpulence)
        {
            geometry["hireCorpulence"] = new JArray(hireCorpulence.Cast<object>().ToArray());
            geometry["boundsHeld"] = hireCorpulence[0] <= BannerHumanoidCorpulenceBound && hireCorpulence[1] <= BannerHumanoidCorpulenceBound &&
                hireCorpulence[2] <= BannerHorseCorpulenceBound && hireCorpulence[3] <= BannerHorseCorpulenceBound;
            return (bool)geometry["boundsHeld"];
        }

        private static JObject BannerPlanRecord(BannerPlan plan) => new JObject { ["limit"] = plan.Limit, ["away"] = plan.Away,
            ["origin"] = BannerVector(plan.Origin), ["ownerIn"] = BannerVector(plan.OwnerIn), ["horseOn"] = BannerVector(plan.HorseOn),
            ["s5Horse"] = BannerVector(plan.S5Horse), ["far"] = BannerVector(plan.Far), ["s20Horse"] = BannerVector(plan.S20Horse), ["main"] = BannerVector(plan.Main),
            ["near"] = BannerVector(plan.Near), ["ownerOut"] = BannerVector(plan.OwnerOut), ["s5End"] = BannerVector(plan.S5End), ["s5HorseEnd"] = BannerVector(plan.S5HorseEnd),
            ["edgeBearing"] = plan.EdgeBearing, ["edges"] = new JArray(plan.Edges.Select(e => (object)BannerVector(e)).ToArray()),
            ["longestTeleport"] = new[] { BannerDistance(plan.Origin, plan.Main), BannerDistance(plan.Origin, plan.Far), BannerDistance(plan.Origin, plan.S5End) }.Max() };

        // One edge observation: the native cylinder's own centre, radius and test for the unit, the native line of sight from the
        // centre, whether the unit stands inside the square the native grid query spans, and the area's own member list.
        private static JObject BannerEdgeRecord(string intended, float aim, int attempts, string unit, string source, string area, Vector3 center, Vector3 at,
            float corpulence, float radius, bool contains, bool los, bool member) => new JObject {
            ["intended"] = intended, ["aim"] = aim, ["attempts"] = attempts, ["unit"] = unit, ["source"] = source, ["area"] = area,
            ["center"] = BannerVector(center), ["at"] = BannerVector(at), ["corpulence"] = corpulence, ["radius"] = radius,
            ["contains"] = contains, ["los"] = los, ["gridBounds"] = Math.Abs(at.x - center.x) <= radius && Math.Abs(at.z - center.z) <= radius, ["member"] = member };

        private static AreaEffectEntityData BannerAreaOf(CavalierClassGraph graph, UnitEntityData source)
        {
            var areas = BannerLiveAreas(graph).Where(a => !a.IsEnded && ReferenceEquals(a.Context?.MaybeCaster, source)).ToArray();
            if (areas.Length != 1 || areas[0].View == null || !(areas[0].View.Shape is ScriptZoneCylinder))
                throw new InvalidOperationException("The Banner source does not hold exactly one live cylinder area");
            return areas[0];
        }

        private static double BannerMargin(Vector3 center, Vector3 at, float radius, float corpulence)
        {
            double dx = (double)at.x - center.x, dz = (double)at.z - center.z;
            return (double)radius + corpulence - Math.Sqrt(dx * dx + dz * dz);
        }

        private static string BannerEdgeClass(double margin) =>
            Math.Abs(margin) <= BannerEdgeBand ? "on" : margin > BannerEdgeBand && margin <= BannerEdgeReach ? "in" :
            margin < -BannerEdgeBand && margin >= -BannerEdgeReach ? "out" : "far";

        // Frames until the Banner picture (auras, prone states and effect buffs) has been unchanged for 15 frames (at least 10 frames
        // and half a game second, so the native areas have ticked), bounded by 15 real seconds and 30 game seconds; recorded.
        private IEnumerator BannerSettle(Game game, CavalierClassGraph graph, UnitEntityData[] all, JObject into, Func<bool> until = null)
        {
            var started = elapsedSeconds;
            var gameStarted = game.TimeController.GameTime.TotalSeconds;
            var seen = BannerSignature(all, graph);
            var frames = 0;
            var stable = 0;
            while (true)
            {
                fixtureStepStarted = elapsedSeconds;
                yield return null;
                frames++;
                var now = BannerSignature(all, graph);
                stable = now == seen ? stable + 1 : 0;
                seen = now;
                var gameSeconds = game.TimeController.GameTime.TotalSeconds - gameStarted;
                var done = frames >= 10 && stable >= 15 && gameSeconds >= 0.5 && (until == null || until());
                if (done || elapsedSeconds - started > 15 || gameSeconds > 30)
                {
                    into["settle"] = new JObject { ["frames"] = frames, ["realSeconds"] = elapsedSeconds - started, ["gameSeconds"] = gameSeconds, ["settled"] = done };
                    yield break;
                }
            }
        }

        // Every fact on the unit itself: buffs, features, logic, activatable abilities and abilities.
        private static IEnumerable<Fact> CavalierUnitFacts(UnitEntityData unit)
        {
            var d = unit.Descriptor;
            return d.Buffs.RawFacts.Concat(d.Progression.Features.RawFacts).Concat(d.Logic.RawFacts).Concat(d.ActivatableAbilities.RawFacts).Concat(d.Abilities.RawFacts);
        }

        private static IEnumerable<Fact> BannerFactsOf(UnitEntityData unit)
        {
            var weapons = new[] { unit.Body.PrimaryHand.MaybeWeapon, unit.Body.SecondaryHand.MaybeWeapon }.Where(w => w != null);
            return CavalierUnitFacts(unit).Concat(weapons.SelectMany(w => w.Enchantments.Cast<Fact>()));
        }

        // Every native handler with a lasting response, on any party or observed unit.
        private static JArray BannerBlockers(IEnumerable<UnitEntityData> units, string[] names, bool mirrorImage, bool dispellingD20)
        {
            var hits = new JArray();
            foreach (var unit in units.Distinct())
            {
                foreach (var fact in BannerFactsOf(unit))
                    foreach (var component in (fact?.Components ?? new List<GameLogicComponent>()).Where(c => c != null))
                    {
                        var d20 = component as ModifyD20;
                        if (names.Contains(component.GetType().Name) || dispellingD20 && d20 != null && (d20.DispellOnRerollFinished || d20.DispellOn20))
                            hits.Add(unit.UniqueId + ":" + fact.Blueprint?.AssetGuid + ":" + component.GetType().Name);
                    }
                if (mirrorImage && unit.Get<UnitPartMirrorImage>() != null) hits.Add(unit.UniqueId + ":UnitPartMirrorImage");
            }
            return hits;
        }

        private static ItemEntityWeapon BannerWeapon(UnitEntityData unit) => unit.GetThreatHand()?.MaybeWeapon ?? unit.Body.EmptyHandWeapon ??
            unit.Body.AdditionalLimbs.Select(slot => slot.MaybeWeapon).FirstOrDefault(w => w != null);

        private static JObject BannerSideState(UnitEntityData unit) => new JObject { ["will"] = unit.Stats.SaveWill.ModifiedValue,
            ["attack"] = unit.Stats.AdditionalAttackBonus.ModifiedValue, ["hp"] = unit.Descriptor.HPLeft, ["buffs"] = unit.Descriptor.Buffs.RawFacts.Count };

        private static JArray BannerMorale(ModifiableValue stat) =>
            new JArray(stat.Modifiers.Where(m => m.ModDescriptor == ModifierDescriptor.Morale).Select(m => m.ModValue));

        // One native Will save from a lab-only ability context: DC -100 (no success-bonus path), AutoPass (no battle-log entry).
        private static JObject BannerSave(UnitEntityData unit, BlueprintAbility probe)
        {
            var context = new MechanicsContext(unit, unit.Descriptor, probe);
            var rule = new RuleSavingThrow(unit, SavingThrowType.Will, -100) { Reason = new RuleReason(context), AutoPass = true };
            Rulebook.Trigger(rule);
            return new JObject { ["value"] = rule.StatValue, ["descriptor"] = (long)context.SpellDescriptor, ["triggered"] = rule.IsTriggererd };
        }

        // One native attack roll carrying a weapon attack that is never triggered (no damage, no projectile): concealment ignored so
        // the attack bonus is always computed, no combat-log entry, no provocation.
        private static JObject BannerAttack(UnitEntityData attacker, UnitEntityData target, ItemEntityWeapon weapon, bool charge, bool opportunity)
        {
            var attack = new RuleAttackWithWeapon(attacker, target, weapon, 0) { IsCharge = charge, IsAttackOfOpportunity = opportunity };
            var roll = new RuleAttackRoll(attacker, target, weapon, 0) { RuleAttackWithWeapon = attack, IgnoreConcealment = true, SuspendCombatLog = true,
                DoNotProvokeAttacksOfOpportunity = true };
            Rulebook.Trigger(roll);
            return new JObject { ["value"] = roll.AttackBonus, ["computed"] = roll.AttackBonusRule != null, ["result"] = roll.Result.ToString(),
                ["charge"] = attack.IsCharge, ["opportunity"] = attack.IsAttackOfOpportunity, ["weaponRuleTriggered"] = attack.IsTriggererd };
        }

        private static JObject BannerMeasureUnit(CavalierClassGraph graph, UnitEntityData unit, UnitEntityData target, BlueprintAbility[] probes, bool saves, bool attacks)
        {
            // The native difficulty floor of RuleCalculateAttackBonus for a party attacker outside True Death: BAB - 2 (no penalty here).
            var floor = unit.IsPlayerFaction && !Game.Instance.Player.Difficulty.TrueDeath ? (JToken)((int)unit.Stats.BaseAttackBonus - 2) : JValue.CreateNull();
            var row = new JObject { ["id"] = unit.UniqueId, ["will"] = unit.Stats.SaveWill.ModifiedValueWithDisabledBonuses(),
                ["morale"] = new JObject { ["will"] = BannerMorale(unit.Stats.SaveWill), ["attack"] = BannerMorale(unit.Stats.AdditionalAttackBonus) },
                ["attackFloor"] = floor, ["effects"] = BannerEffectRows(unit, graph), ["before"] = BannerSideState(unit) };
            if (saves)
            {
                var into = new JObject();
                for (var i = 0; i < BannerSaveKinds.Length; i++) into[BannerSaveKinds[i].Key] = BannerSave(unit, probes[i]);
                row["saves"] = into;
            }
            else row["savesSkipped"] = "guard";
            var weapon = BannerWeapon(unit);
            if (attacks && weapon != null)
            {
                row["target"] = target.UniqueId;
                row["weapon"] = weapon.Blueprint.AssetGuid;
                row["attacks"] = new JObject { ["nonCharge"] = BannerAttack(unit, target, weapon, false, false), ["charge"] = BannerAttack(unit, target, weapon, true, false),
                    ["opportunityOnly"] = BannerAttack(unit, target, weapon, false, true), ["opportunity"] = BannerAttack(unit, target, weapon, true, true) };
            }
            else row["attackSkipped"] = attacks ? "no weapon" : "guard";
            row["after"] = BannerSideState(unit);
            return row;
        }

        // One phase: settle, then the sources, every unit's facts, the range rows to each source, the native areas, the census and the
        // rule values; an extra record (the edge observation) is taken in the same frame as the snapshot.
        private IEnumerator BannerPhase(Game game, CavalierClassGraph graph, string name, UnitEntityData[] all, UnitEntityData[] sources, UnitEntityData main,
            UnitEntityData owner, BlueprintAbility[] probes, bool saves, bool attacks, JArray into, Func<bool> until = null, Func<JObject> extra = null)
        {
            var phase = new JObject { ["name"] = name };
            into.Add(phase);
            var settle = BannerSettle(game, graph, all, phase, until);
            while (settle.MoveNext()) yield return null;
            phase["frame"] = Time.frameCount;
            phase["gameSeconds"] = game.TimeController.GameTime.TotalSeconds;
            phase["world"] = new JArray(all.Select(u => BannerFacts(u, graph)));
            phase["areas"] = BannerAreas(graph);
            phase["census"] = BannerCensus(graph);
            if (extra != null) phase["edge"] = extra();
            BannerMeasured(phase, graph, all, sources, main, owner, probes, saves, attacks);
        }

        // The sources, the range rows to each source and, last, every unit's rule values, in the frame of the snapshot they complete.
        private static void BannerMeasured(JObject into, CavalierClassGraph graph, UnitEntityData[] all, UnitEntityData[] sources, UnitEntityData main,
            UnitEntityData owner, BlueprintAbility[] probes, bool saves, bool attacks)
        {
            into["sources"] = new JArray(sources.Select(s => BannerFacts(s, graph)));
            into["range"] = new JArray(sources.SelectMany(s => all.Select(u => BannerRange(graph, s, u))));
            into["units"] = new JArray(all.Select(u => BannerMeasureUnit(graph, u, ReferenceEquals(u, main) ? owner : main, probes, saves, attacks)));
        }

        // Teleport the unit to the aimed margin from the source area's live centre (exact horizontal coordinates on the navmesh), wait
        // ten frames and, while the realized class is not the intended one, re-aim by the realized error (the unit's own settling and
        // the centre's are corrected together), at most three attempts.
        private IEnumerator BannerEdgePlace(CavalierClassGraph graph, UnitEntityData unit, UnitEntityData source, Vector3 direction, float aim, string intended, int[] attempts)
        {
            var correction = 0.0;
            for (var attempt = 1; attempt <= 3; attempt++)
            {
                attempts[0] = attempt;
                var area = BannerAreaOf(graph, source);
                var center = area.View.transform.position;
                var radius = ((ScriptZoneCylinder)area.View.Shape).Radius;
                var exact = BannerExact(center + direction * (float)(radius + unit.View.Corpulence - aim + correction));
                if (exact == null) throw new InvalidOperationException("The Banner edge point left the navmesh");
                unit.Position = exact.Value;
                var wait = TacticianFrames(10); while (wait.MoveNext()) yield return null;
                area = BannerAreaOf(graph, source);
                var realized = BannerMargin(area.View.transform.position, unit.Position, ((ScriptZoneCylinder)area.View.Shape).Radius, unit.View.Corpulence);
                if (BannerEdgeClass(realized) == intended) yield break;
                // Realized deeper inside than aimed: move outward by the difference (and inward when it settled further out).
                correction += realized - aim;
            }
        }

        private static JObject BannerEdgeObserve(CavalierClassGraph graph, UnitEntityData unit, UnitEntityData source, string intended, float aim, int attempts)
        {
            var area = BannerAreaOf(graph, source);
            var view = area.View;
            var center = view.transform.position;
            return BannerEdgeRecord(intended, aim, attempts, unit.UniqueId, source.UniqueId, area.UniqueId, center, unit.Position, unit.View.Corpulence,
                ((ScriptZoneCylinder)view.Shape).Radius, view.Shape.Contains(unit.Position, unit.View.Corpulence),
                !LineOfSightGeometry.Instance.HasObstacle(center, unit.Position), area.UnitsInside.Contains(unit));
        }

        private void BannerInject(UnitEntityData unit, UnitCondition condition, string phase)
        {
            var row = new JObject { ["phase"] = phase, ["unit"] = unit.UniqueId, ["condition"] = condition.ToString(), ["before"] = unit.Descriptor.State.HasCondition(condition) };
            ((JArray)banner["injections"]).Add(row);
            unit.Descriptor.State.AddCondition(condition);
            bannerInjected.Add(new KeyValuePair<UnitEntityData, UnitCondition>(unit, condition));
            row["during"] = unit.Descriptor.State.HasCondition(condition);
        }

        // Our one added count is removed before the tracking entry is dropped; the state after is recorded, never assumed.
        private void BannerRelease(UnitEntityData unit, UnitCondition condition)
        {
            var index = bannerInjected.FindIndex(p => ReferenceEquals(p.Key, unit) && p.Value == condition);
            if (index < 0) return;
            unit.Descriptor.State.RemoveCondition(condition);
            bannerInjected.RemoveAt(index);
            var row = ((JArray)banner["injections"]).OfType<JObject>().Last(r => (string)r["unit"] == unit.UniqueId && (string)r["condition"] == condition.ToString());
            row["after"] = unit.Descriptor.State.HasCondition(condition);
        }

        // Lab-only diagnostic context source: created in memory, never added to the blueprint library, destroyed after the run. It is
        // presented with the Banner effect's own name and icon so native combat text names it.
        private static BlueprintAbility BannerProbe(CavalierClassGraph graph, SpellDescriptor descriptor)
        {
            var probe = ScriptableObject.CreateInstance<BlueprintAbility>();
            probe.name = "KMC_Lab_BannerProbe";
            CavalierClassBlueprints.PresentAs(probe, graph.BannerEffect);
            if (descriptor == SpellDescriptor.None) probe.ComponentsArray = new BlueprintComponent[0];
            else
            {
                var component = ScriptableObject.CreateInstance<SpellDescriptorComponent>();
                component.Descriptor = new SpellDescriptorWrapper(descriptor);
                probe.ComponentsArray = new BlueprintComponent[] { component };
            }
            return probe;
        }

        private static void BannerDestroy(BlueprintAbility[] probes)
        {
            foreach (var probe in probes)
            {
                foreach (var component in probe.ComponentsArray) UnityEngine.Object.Destroy(component);
                UnityEngine.Object.Destroy(probe);
            }
        }

        // The whole Banner picture without rule probes, for the ends of a source (death, dismissal, retraining).
        private static JObject BannerState(JObject into, CavalierClassGraph graph, UnitEntityData[] units)
        {
            into["frame"] = Time.frameCount;
            into["world"] = new JArray(units.Select(u => BannerFacts(u, graph)));
            into["inGame"] = new JArray(units.Where(u => u.IsInGame).Select(u => u.UniqueId));
            into["finallyDead"] = new JArray(units.Where(u => u.Descriptor.State.IsFinallyDead).Select(u => u.UniqueId));
            into["areas"] = BannerAreas(graph);
            into["census"] = BannerCensus(graph);
            return into;
        }

        private IEnumerator BannerEnd(Game game, CavalierClassGraph graph, JObject ends, string name, UnitEntityData[] all, Func<bool> until, Action<JObject> measure = null)
        {
            var into = new JObject { ["name"] = name };
            ends[name] = into;
            var settle = BannerSettle(game, graph, all, into, until);
            while (settle.MoveNext()) yield return null;
            BannerState(into, graph, all);
            measure?.Invoke(into);
        }

        // One native pause and unpause: returning to the Default mode activates UnitBuffsController, which removes the buffs of areas
        // that no longer exist. The pause is always lifted again; what the game reported at each point is recorded.
        private IEnumerator BannerPauseCycle(Game game)
        {
            var before = game.IsPaused;
            var during = false;
            // Otherwise the fixture lifts any pause on its next update.
            tacticianHoldPause = true;
            try
            {
                game.IsPaused = true;
                for (var i = 0; i < 120 && !game.IsPaused; i++) { fixtureStepStarted = elapsedSeconds; yield return null; }
                var wait = TacticianFrames(5); while (wait.MoveNext()) yield return null;
                during = game.IsPaused;
            }
            finally { tacticianHoldPause = false; game.IsPaused = false; }
            for (var i = 0; i < 120 && game.IsPaused; i++) { fixtureStepStarted = elapsedSeconds; yield return null; }
            banner["pauseCycle"] = new JObject { ["before"] = before, ["during"] = during, ["after"] = game.IsPaused };
        }

        private IEnumerator BannerAura(Game game, CavalierClassGraph graph)
        {
            fixtureEvidence["banner"] = banner;
            banner["injections"] = new JArray();
            var owner = fixtureAdmission.Rider;
            var horse = fixtureAdmission.Horse;
            var main = game.Player.MainCharacter.Value;
            banner["olderCheckpoint"] = BannerFacts(owner, graph);
            // The geometry is checked before the hires: a run that cannot fit fails here, recorded, with nothing hired.
            BannerPlan plan;
            var geometry = BannerGeometryRecord(owner.View.Corpulence, horse.View.Corpulence, main.View.Corpulence);
            banner["geometry"] = geometry;
            var search = new JObject();
            geometry["search"] = search;
            var bystanders = PlacementBystanders(main, new[] { owner, horse, main }, true);
            try { plan = BannerPlanSearch(main.Position, owner.View.Corpulence, horse.View.Corpulence, main.View.Corpulence, bystanders, search); }
            catch (Exception error)
            {
                geometry["fits"] = false;
                geometry["error"] = error.Message;
                throw new InvalidOperationException("Banner geometry does not fit the loaded area: " + error.Message);
            }
            BannerGeometryPlanned(geometry, plan);

            var hires = CavalierHires(game, graph, new[] { CavalierBannerRules.BannerLevel, CavalierBannerRules.MaximumLevel }, banner, "KMC Banner ", false,
                unit => BannerFacts(unit, graph));
            try { while (hires.MoveNext()) yield return null; }
            finally { (hires as IDisposable)?.Dispose(); }
            var s5 = tacticianHired[0];
            var s20 = tacticianHired[1];
            var s5Horse = s5.Descriptor.Pet;
            var s20Horse = s20.Descriptor.Pet;
            banner["hires"] = new JObject { ["s5"] = s5.UniqueId, ["s20"] = s20.UniqueId, ["s5Horse"] = s5Horse.UniqueId, ["s20Horse"] = s20Horse.UniqueId };
            if (!BannerGeometryHires(geometry, new[] { s5.View.Corpulence, s20.View.Corpulence, s5Horse.View.Corpulence, s20Horse.View.Corpulence }))
                throw new InvalidOperationException("A Banner hire exceeds the planned footprint bound");
            var all = new[] { owner, horse, s5, s5Horse, s20, s20Horse, main };
            var sources = new[] { s5, s20 };
            var party = game.Player.Party.Concat(all).Where(u => u != null).ToArray();
            var saveBlockers = BannerBlockers(party, BannerSaveBlockers, false, true);
            var attackBlockers = BannerBlockers(party, BannerAttackBlockers, true, true);
            var sleepBlockers = BannerBlockers(party, BannerSleepBlockers, false, false);
            banner["guard"] = new JObject { ["save"] = saveBlockers, ["attack"] = attackBlockers, ["sleep"] = sleepBlockers };
            var saves = saveBlockers.Count == 0;
            var attacks = attackBlockers.Count == 0;
            var probes = BannerSaveKinds.Select(k => BannerProbe(graph, k.Value)).ToArray();
            var phases = new JArray();
            banner["phases"] = phases;
            try
            {
                var lease = TacticianLease(all);
                try
                {
                    s5.Position = plan.Origin;
                    s5Horse.Position = plan.S5Horse;
                    owner.Position = plan.OwnerIn;
                    horse.Position = plan.HorseOn;
                    s20.Position = plan.Far;
                    s20Horse.Position = plan.S20Horse;
                    main.Position = plan.Main;

                    Func<string, Func<bool>, IEnumerator> phase = (name, until) => BannerPhase(game, graph, name, all, sources, main, owner, probes, saves, attacks, phases, until);
                    IEnumerator step = phase("P1", null); while (step.MoveNext()) yield return null;
                    // P2: the stronger Banner joins the same members (native morale keeps the higher value once).
                    s20.Position = plan.Near;
                    step = phase("P2", null); while (step.MoveNext()) yield return null;
                    // P3: it leaves again; the weaker Banner remains.
                    s20.Position = plan.Far;
                    step = phase("P3", null); while (step.MoveNext()) yield return null;
                    // P4: an injected Blindness on a member (the foundation owner), then removed.
                    BannerInject(owner, UnitCondition.Blindness, "P4");
                    step = phase("P4", null); while (step.MoveNext()) yield return null;
                    BannerRelease(owner, UnitCondition.Blindness);
                    step = phase("P4restored", null); while (step.MoveNext()) yield return null;
                    // P5: an injected Sleeping on the S5 source (natively knocked prone), then removed; P5restored waits until it stands.
                    if (sleepBlockers.Count == 0) BannerInject(s5, UnitCondition.Sleeping, "P5");
                    step = phase("P5", null); while (step.MoveNext()) yield return null;
                    BannerRelease(s5, UnitCondition.Sleeping);
                    step = phase("P5restored", () => !s5.Descriptor.State.Prone.Active); while (step.MoveNext()) yield return null;
                    // P6: a member leaves and re-enters the area.
                    owner.Position = plan.OwnerOut;
                    step = phase("P6out", null); while (step.MoveNext()) yield return null;
                    owner.Position = plan.OwnerIn;
                    step = phase("P6back", null); while (step.MoveNext()) yield return null;
                    // P7: S20's own aura alone (its Horse beside it, far from S5).
                    step = phase("P7", null); while (step.MoveNext()) yield return null;
                    // P8: an injected Blindness on the conscious S5 source: it gains nothing from its own Banner, its sighted members keep it.
                    BannerInject(s5, UnitCondition.Blindness, "P8");
                    step = phase("P8", null); while (step.MoveNext()) yield return null;
                    BannerRelease(s5, UnitCondition.Blindness);
                    // Ein, Eon, Eout: the foundation Horse just inside, on and just outside S5's native boundary on the planned edge line.
                    var direction = Quaternion.Euler(0f, plan.EdgeBearing, 0f) * Vector3.forward;
                    for (var k = 0; k < BannerEdgePhases.Length; k++)
                    {
                        var attempts = new int[1];
                        var placed = BannerEdgePlace(graph, horse, s5, direction, BannerEdgeAims[k], BannerEdgeClasses[k], attempts);
                        while (placed.MoveNext()) yield return null;
                        var intended = BannerEdgeClasses[k];
                        var aim = BannerEdgeAims[k];
                        step = BannerPhase(game, graph, BannerEdgePhases[k], all, sources, main, owner, probes, saves, attacks, phases, null,
                            () => BannerEdgeObserve(graph, horse, s5, intended, aim, attempts[0]));
                        while (step.MoveNext()) yield return null;
                    }

                    // Finish: the hires and their Horses leave the foundation pair and the main character; their Banner effects must end.
                    s5.Position = plan.S5End;
                    s5Horse.Position = plan.S5HorseEnd;
                    var final = new JObject();
                    banner["final"] = final;
                    var observed = new[] { owner, horse, main };
                    var wait = BannerSettle(game, graph, all, final, () => observed.All(u => !BannerEffects(u, graph).Any()) && all.All(u => !u.Descriptor.State.Prone.Active));
                    while (wait.MoveNext()) yield return null;
                    final["sources"] = new JArray(sources.Select(s => BannerFacts(s, graph)));
                    final["world"] = new JArray(all.Select(u => BannerFacts(u, graph)));
                    final["range"] = new JArray(sources.SelectMany(s => all.Select(u => BannerRange(graph, s, u))));
                    final["areas"] = BannerAreas(graph);
                    final["census"] = BannerCensus(graph);
                    final["party"] = new JArray(game.Player.PartyCharacters.Select(u => u.Value?.UniqueId));

                    // The ends of a source, on the disposable hires standing in each other's Banner (nothing is saved). The AI lease is
                    // restored and verified first. S20 is dismissed (Player.RemoveCompanion: out of the game with its Horse) beside the living S5
                    // and rejoins. Natively both come back with the effects of S20's ended area; its Horse is put beyond both live Banners
                    // before the new area first ticks, measured there and back inside, and again after the native cleanup.
                    lease.Restore(all);
                    var ends = new JObject();
                    banner["ends"] = ends;
                    Action<JObject> measure = into => BannerMeasured(into, graph, all, sources, main, owner, probes, saves, attacks);
                    Func<bool> bothLive = () => sources.All(s => BannerLiveAreas(graph).Any(a => !a.IsEnded && ReferenceEquals(a.Context?.MaybeCaster, s) && a.UnitsInside.Contains(s)));
                    game.Player.RemoveCompanion(s20);
                    step = BannerEnd(game, graph, ends, "removed", all, () => !s20.IsInGame); while (step.MoveNext()) yield return null;
                    game.Player.AddCompanion(s20);
                    s20.IsInGame = true;
                    s20Horse.Position = new[] { plan.HorseOn, plan.Origin }.First(p => all.All(u => ReferenceEquals(u, s20Horse) || BannerDistance(u.Position, p) > 3f));
                    step = BannerEnd(game, graph, ends, "rejoinedOut", all, bothLive, measure); while (step.MoveNext()) yield return null;
                    s20Horse.Position = plan.S20Horse;
                    step = BannerEnd(game, graph, ends, "rejoinedIn", all, () => BannerAreaOf(graph, s20).UnitsInside.Contains(s20Horse), measure); while (step.MoveNext()) yield return null;
                    step = BannerPauseCycle(game); while (step.MoveNext()) yield return null;
                    step = BannerEnd(game, graph, ends, "cleaned", all, () => bothLive() && all.All(u => BannerEffects(u, graph).All(b => BannerLiveAreas(graph).Any(a => !a.IsEnded && a.UniqueId == b.SourceAreaEffectId))), measure);
                    while (step.MoveNext()) yield return null;
                    // S5 dies finally through UnitState.ForceKill, as GameHelper.KillUnit sets it: with Death's Door a MarkedForDeath companion
                    // is not finally dead, and out of combat UnitReturnToConsciousController, which ticks after UnitLifeController, revives
                    // it in the same tick (GameModesFactory 144-146).
                    s5.Descriptor.State.ForceKill = true;
                    step = BannerEnd(game, graph, ends, "death", all, () => s5.Descriptor.State.IsFinallyDead); while (step.MoveNext()) yield return null;
                }
                finally
                {
                    foreach (var injected in bannerInjected.ToArray())
                    {
                        try { BannerRelease(injected.Key, injected.Value); }
                        catch (Exception error) { coldFailures.Add("Banner condition release: " + error); }
                    }
                    banner["injectionsReleased"] = bannerInjected.Count == 0 &&
                        ((JArray)banner["injections"]).OfType<JObject>().All(r => r["after"] != null && r["after"].Type == JTokenType.Boolean && !(bool)r["after"]);
                    lease.Restore(all);
                    banner["aiRestored"] = lease.LastRestoreVerified;
                }
            }
            finally
            {
                BannerDestroy(probes);
            }
        }
    }
}
