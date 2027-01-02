using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Designers;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.TurnBasedMode;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // The closed step vocabulary of the native plan engine. Every order is one real native command, waited to its end; what the plan
    // arranges itself (positions, items, stats, facts, dice) is recorded as injected. An order the game refuses fails the run unless the
    // step declares the refusal.
    internal sealed partial class RuntimeAutomationHost
    {
        private static readonly Dictionary<string, string> PlanShapes = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "arena", "actor" }, { "equip", "actor item" }, { "place", "unit of min max lane beside least most seen behind model" }, { "rest", "actor" },
            { "inject", "unit stat set add fact remove seconds caster condition on damage kill body unseats owners with" }, { "spawn", "target as actor lane of min max peace" }, { "remove", "unit" },
            { "mount", "actor loses traced fades of left refuse target seatless" }, { "dismount", "actor" }, { "toggle", "actor ability on refuse" }, { "cast", "actor ability target refuse" },
            { "attack", "actor target full opportunity also hold refuse taker unseats" }, { "stop", "actor" }, { "charge", "actor target refuse follow opening during lane item meanwhile" }, { "move", "actor lane refuse step" }, { "mode", "turnBased" }, { "end", "actor" },
            { "wait", "for unit fact caster condition present count event within since" }, { "levelUp", "actor to class choices order mount" }, { "bench", "actor" },
            { "retrain", "actor class archetype order mount race choices next" }, { "observe", "units actor ability seat rules" }, { "save", "" },
            { "textures", "limit" }, { "rename", "unit name" }, { "shortcut", "actor to off" }, { "scene", "actor" }, { "use", "actor lane item riding then" }, { "window", "actor order" }
        };

        // Where the arena put the pair, and the far end of its straight clear lane.
        private Vector3? planHome;
        private Vector3 planLaneEnd;

        private static void PlanCheckShape(JObject step)
        {
            string allowed;
            if (string.IsNullOrEmpty((string)step["id"]) || !PlanShapes.TryGetValue((string)step["do"] ?? "", out allowed) ||
                step.Properties().Any(property => property.Name != "id" && property.Name != "do" && property.Name != "dice" && !allowed.Split(' ').Contains(property.Name)))
                throw new InvalidOperationException("Plan step " + step["id"] + " is outside the vocabulary");
        }

        private IEnumerator PlanStep(Game game, CavalierClassGraph graph, JObject step, JObject result)
        {
            var refuse = (bool?)step["refuse"] == true;
            var actor = step["actor"] == null ? null : PlanUnit(step["actor"]);
            var unit = step["unit"] == null ? null : PlanUnit(step["unit"]);
            var target = (string)step["do"] == "spawn" || step["target"] == null ? null : PlanUnit(step["target"]);
            switch ((string)step["do"])
            {
                case "arena": return PlanArena(game, actor, result);
                case "equip": return PlanEquip(actor, PlanBlueprint<BlueprintItemEquipment>(step["item"]), result);
                case "place": return PlanPlace(unit, PlanPoint(step, unit), step, result);
                case "rest":
                    result["injected"] = true;
                    Kingmaker.Controllers.Rest.RestController.ApplyRest(actor.Descriptor);
                    return PlanFrames(2);
                case "inject": return step["with"] != null ? PlanTogether(step, unit, result) : PlanInject(step, unit, result);
                case "spawn": return PlanSpawn(game, step, actor, result);
                case "remove": return PlanWithdraw(game, unit, result);
                case "mount": return (bool?)step["traced"] == true ? PlanTracedMount(actor, step, result) : refuse ? PlanRefusedMount(actor, target ?? actor.Descriptor.Pet, result) : step["loses"] == null ? PlanMount(actor, result) : PlanLateMount(actor, PlanBlueprint<BlueprintUnitFact>(step["loses"]), result);
                case "dismount": return PlanDismount(actor, result);
                case "toggle": return PlanToggle(actor, PlanBlueprint<BlueprintActivatableAbility>(step["ability"]), (bool)step["on"], refuse, result);
                case "cast": return PlanCast(actor, PlanBlueprint<BlueprintAbility>(step["ability"]), target ?? actor, refuse, result);
                case "attack": return PlanUnseating(step, target, result, () => PlanAttack(actor, target, (bool?)step["full"] == true, (bool?)step["opportunity"] == true, step["also"] == null ? null : PlanUnit(step["also"]), (bool?)step["hold"] == true, refuse, result));
                case "stop": return PlanStop(actor, result);
                case "charge": return (string)step["during"] == "use"
                    ? PlanChargePastBag(game, actor, target, (float)step["lane"], PlanBlueprint<Kingmaker.Blueprints.Items.BlueprintItem>(step["item"]), result)
                    : PlanCharge(actor, target, refuse, result, (string)step["opening"], (string)step["during"], null, step["meanwhile"] as JObject);
                case "move": return step["step"] == null ? PlanMove(actor, (float?)step["lane"] ?? 0f, refuse, result) :
                    PlanLeave(actor, PlanOnSurface(PlanLanePoint((float?)step["lane"] ?? 0f)), (bool)step["step"], result);
                case "mode": return PlanSetMode(game, (bool)step["turnBased"], result);
                case "end": return PlanEndTurn(game, actor);
                case "textures": return PlanTextures((int)step["limit"], result);
                case "rename": return PlanRename(PlanUnit(step["unit"]), (string)step["name"], result);
                case "shortcut": return step["to"] != null || step["off"] != null ? PlanMoveShortcut(actor, (int?)step["to"], result) : PlanShortcut(actor, result);
                case "wait": return PlanAwait(game, step, unit, result);
                case "levelUp": return PlanLevelUp(game, graph, step, actor, result);
                case "bench": return PlanBench(game, graph, step, actor, result);
                case "retrain": return PlanRetrain(game, graph, step, actor, result);
                case "observe":
                    result["units"] = PlanStates(step["units"].Select(PlanUnit));
                    // Whom the actor's ability could take now, by the native question alone: nothing is ordered.
                    if (step["ability"] != null) result["targets"] = PlanTargets(PlanAbility(actor, PlanBlueprint<BlueprintAbility>(step["ability"])), step["units"].Select(PlanUnit), PlanName);
                    // Bear and Boar: the seat of each named rider, measured and rendered (RuntimeAutomationHost.BarebackPlan.cs).
                    if (step["seat"] != null) return PlanSeat((string)step["seat"], step["units"].Select(PlanUnit).ToArray(), result);
                    // What the game makes of the rider's own point: how far it threatens and what it sees.
                    if (step["rules"] != null) return PlanRules(PlanUnit(step["units"][0]), PlanUnit(step["rules"]), result);
                    return PlanFrames(0);
                case "save": return PlanSave(game, graph, result);
                case "use": return PlanUse(game, actor, (float)step["lane"], PlanBlueprint<Kingmaker.Blueprints.Items.BlueprintItem>(step["item"]), (float?)step["riding"], (string)step["then"], result);
                case "scene": return PlanScene(game, actor, result);
                case "window": return PlanWindow(game, graph, step, actor, result);
            }
            throw new InvalidOperationException("Plan vocabulary");
        }

        // ---- places

        private static Vector3 PlanFlat(Vector3 value) { value.y = 0f; return value; }

        private static bool PlanGround(Vector3 wanted, out Vector3 point)
        {
            var near = ObstacleAnalyzer.GetNearestNode(wanted);
            point = near.clampedPosition;
            return near.node != null && near.node.Walkable && BannerDistance(point, wanted) <= .3f;
        }

        // The stock and hired targets occupy the same lane successively. Ask
        // PF2 for the actual provider mask and the final answer seen by its
        // callers. Only the paired sample is followed by an opportunity order.
        private void PlanPartnerCover(CavalierClassGraph graph, string step, JObject result)
        {
            if (step != "clear" && step != "stock-cover" && step != "foot-cover" && step != "between" && step != "settle") return;
            var assembly = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "ProperFlanking20");
            if (assembly.ManifestModule.ModuleVersionId != new Guid("980f03cb-a29f-4ed1-9903-086f5ab23328") ||
                !ProperFlankingCoverCompatibility.AnyBound ||
                !ProperFlankingCoverCompatibility.Resolve(assembly, out var cover, out var provider, out _))
                throw new InvalidOperationException("Missing the qualified PF2 cover methods");
            // PF2's own refusal must be in the native method. A disabled patch would let every opportunity attack pass.
            var reaction = typeof(Kingmaker.Controllers.Combat.UnitCombatState).GetMethod("AttackOfOpportunity", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            var refusals = ProperFlankingCoverCompatibility.BoundHarmony.GetPatchInfo(reaction)?.Prefixes
                .Count(patch => patch.patch.DeclaringType?.FullName == ProperFlankingCoverCompatibility.ReactionPatchTypeName) ?? 0;
            var registry = relationship.World.Registry;
            var samples = new JArray();
            PlanLive();
            void Sample(UnitEntityData subject, UnitEntityData foe, UnitEntityData helper, bool attacks)
            {
                var attacker = attacks ? subject : foe;
                var target = attacks ? foe : subject;
                var weapon = attacker.GetFirstWeapon();
                if (weapon == null || !weapon.Blueprint.IsMelee || !attacker.IsEnemy(target) || !helper.IsInGame ||
                    helper.View == null || !helper.Descriptor.State.IsConscious || !helper.IsAlly(subject))
                    throw new InvalidOperationException("No matching hostile, weapon or conscious cover provider");
                var pair = registry.FindActive(subject);
                var raw = Convert.ToInt32(provider.Invoke(null, new object[] { helper, target, attacker, AttackType.Melee }));
                var before = ProperFlankingCoverCompatibility.ActiveExcludedContributions;
                var effective = Convert.ToInt32(cover.Invoke(null, new object[] { target, attacker, AttackType.Melee, weapon }));
                samples.Add(new JObject {
                    ["module"] = assembly.ManifestModule.ModuleVersionId.ToString("D"), ["version"] = assembly.GetName().Version.ToString(),
                    ["refusals"] = refusals, ["subject"] = PlanFootControl(graph, subject), ["actor"] = attacker.UniqueId, ["target"] = target.UniqueId,
                    ["weapon"] = weapon.Blueprint.AssetGuid, ["provider"] = helper.UniqueId,
                    ["master"] = helper.Descriptor.Master.Value?.UniqueId, ["partner"] = pair != null && ReferenceEquals(pair, registry.FindActive(helper)),
                    ["providerPaired"] = registry.FindActive(helper) != null, ["raw"] = raw, ["effective"] = effective,
                    ["excluded"] = new JArray(before, ProperFlankingCoverCompatibility.ActiveExcludedContributions),
                    ["at"] = StrikeXYZ(subject.Position), ["body"] = StrikeXYZ(helper.Position), ["foe"] = StrikeXYZ(foe.Position)
                });
            }
            if (step == "between" || step == "settle")
                foreach (var attacks in new[] { true, false })
                    foreach (var name in new[] { "rider", "riderMount" })
                        Sample(planUnits[name], planUnits["t-close"],
                            planUnits[step == "between" ? "ownerMount" : name == "rider" ? "riderMount" : "rider"], attacks);
            else Sample(planUnits[step == "foot-cover" ? "rider" : "main"], planUnits["t-far"], planUnits["ownerMount"], false);
            result["cover"] = samples;
        }

        // A lane of 11 m over which the mover's body passes, with no unit outside the plan on it. The mover starts at its near end, its rider
        // stands behind it, and every other party member is put beside the lane.
        private IEnumerator PlanArena(Game game, UnitEntityData rider, JObject result)
        {
            var mover = rider.Descriptor.Pet;
            if (mover == null || PlanMounted(rider) || !PlanPeace(game)) throw new InvalidOperationException("The arena needs an idle dismounted pair");
            const float length = 11f;
            var width = mover.View.Corpulence + .4f;
            var strangers = game.State.Units.Where(u => u.IsInGame && u.View != null && PlanName(u) == null).ToArray();
            var others = planUnits.Values.Where(u => u.IsInState && u != rider && u != mover).ToArray();
            var name = (string)planDocument["name"];
            var rankRise = name == "reach-tb" || name == "reach-rt";
            var bestRise = float.NegativeInfinity;
            Vector3 bestHome = default(Vector3), bestEnd = default(Vector3), bestBack = default(Vector3);
            List<Vector3> bestTaken = null;
            foreach (var home in PlacementOrigins(mover.Position, 4f, 8f, 12f, 16f, 22f))
            {
                List<Vector3> barriers = null;
                for (var angle = 0; angle < 360; angle += 15)
                {
                    var along = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                    var side = Vector3.Cross(Vector3.up, along);
                    Vector3 end, back;
                    if (!PlanGround(home + along * length, out end) || ObstacleAnalyzer.TraceAlongNavmesh(home, end) != end || !PlanGround(home - along * 2.2f, out back)) continue;
                    // Rank terrain only for the independent reach plan. A rise
                    // never certifies rejection. Score the settled gate instead.
                    float rise = 0f;
                    if (rankRise)
                    {
                        Vector3 near;
                        if (!PlanGround(home + along * 1.6f, out near) ||
                            BannerDistance(ObstacleAnalyzer.TraceAlongNavmesh(home, back), back) > .05f) continue;
                        rise = PlanOnSurface(near).y - PlanOnSurface(home).y;
                        if (rise <= bestRise) continue;
                    }
                    // The seated rider is 1.4 m above his Horse. On a foe standing lower than the Horse, PF2 measures the height instead of
                    // the way and never asks about him: the last lane of the partner's cover must not fall.
                    if (name == "partner-cover" && PlanOnSurface(home + along * 6f).y < PlanOnSurface(home + along * 4.5f).y - .05f) continue;
                    // The same flank test as the product's charge policy (MountedChargeGeometry.FootprintClear), over the whole lane.
                    if (!Enumerable.Range(0, 12).All(m =>
                    {
                        var middle = Vector3.Lerp(home, end, m / length);
                        return new[] { width, -width }.All(w => BannerDistance(ObstacleAnalyzer.TraceAlongNavmesh(middle, middle + side * w), middle + side * w) < .05f);
                    })) continue;
                    // The product samples a lane more closely than every metre: ask its own body width every 10 cm too, and the centre line to each
                    // place where a charge may put its foe. A notch between two samples once refused every charge of a plan.
                    if (!Enumerable.Range(0, 111).All(m =>
                    {
                        var middle = Vector3.Lerp(home, end, m * .1f / length);
                        return new[] { mover.View.Corpulence, -mover.View.Corpulence }.All(w => BannerDistance(ObstacleAnalyzer.TraceAlongNavmesh(middle, middle + side * w), middle + side * w) < .05f);
                    })) continue;
                    if (!Enumerable.Range(14, 9).All(m => { Vector3 foe; return PlanGround(home + PlanFlat(end - home).normalized * (m * .5f), out foe) && ObstacleAnalyzer.TraceAlongNavmesh(home, foe) == foe; })) continue;
                    float Off(Vector3 p) { var d = PlanFlat(p - home); return (d - along * Mathf.Clamp(Vector3.Dot(d, along), -3f, length + 3f)).magnitude; }
                    if (strangers.Any(u => Off(u.Position) <= u.View.Corpulence + width + .5f)) continue;
                    var taken = new List<Vector3>();
                    foreach (var other in others)
                        foreach (var offset in new[] { 4f, -4f, 5.5f, -5.5f, 7f, -7f, 9f, -9f, 11f, -11f }.SelectMany(w => new[] { 0f, 3f, -3f, 6f, 9f }.Select(a => side * w + along * a)))
                        {
                            Vector3 p;
                            if (!PlanGround(home + offset, out p) || Off(p) < 3.2f || taken.Any(t => BannerDistance(t, p) < 2.2f)) continue;
                            taken.Add(p);
                            break;
                        }
                    if (taken.Count != others.Length) continue;
                    if (FlameBarrierPlan)
                    {
                        if (!PlanBarrierFree(home, end, strangers.Select(u => u.Position))) continue;
                        // At most one 3 x 72 search per walkable origin, independent
                        // of how many orientations the clear lane tries there.
                        if (barriers == null) barriers = PlanBarrierCandidates(home)
                            .Where(to => PlanBarrierFree(home, to, strangers.Select(u => u.Position))).ToList();
                        if (barriers.Count == 0) break;
                        if (ObstacleAnalyzer.TraceAlongNavmesh(back, home) != home || !barriers.Any(to => PlanBarrierFree(home, to, taken))) continue;
                    }
                    bestHome = home;
                    bestEnd = end;
                    bestBack = back;
                    bestTaken = taken;
                    bestRise = rise;
                    if (!rankRise) return PlaceArena();
                }
            }
            if (bestTaken == null)
                throw new InvalidOperationException(rankRise ? "UNQUALIFIED D2. No clear lane and retreat." : FlameBarrierPlan ? "No arena has both a clear lane and a native barrier" : "No clear lane for the plan's arena");
            return PlaceArena();

            IEnumerator PlaceArena()
            {
                planHome = bestHome;
                planLaneEnd = bestEnd;
                mover.Position = bestHome;
                rider.Position = bestBack;
                for (var i = 0; i < others.Length; i++) others[i].Position = bestTaken[i];
                result["injected"] = true;
                result["home"] = StrikeXYZ(bestHome);
                result["end"] = StrikeXYZ(bestEnd);
                if (rankRise) result["terrainRise"] = bestRise;
                return PlanFrames(10);
            }
        }

        private bool FlameBarrierPlan => (string)planDocument["name"] == "flame-barrier";

        // The other lane in the Flame control. Only existing ground counts. Find two walkable
        // ends separated by an interior navmesh break, well away from either endpoint. Keep
        // the entire segment free of other creatures, including the intended landing point.
        private static IEnumerable<Vector3> PlanBarrierCandidates(Vector3 from)
        {
            foreach (float length in new[] { 9f, 8f, 10f })
                for (int angle = 0; angle < 360; angle += 5)
                {
                    Vector3 to;
                    if (!PlanGround(from + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * length, out to)) continue;
                    var leg = PlanFlat(to - from);
                    var direction = leg.normalized;
                    float Along(Vector3 p) => Vector3.Dot(PlanFlat(p - from), direction);
                    var stop = ObstacleAnalyzer.TraceAlongNavmesh(from, to);
                    if (Along(stop) < 1.5f || Along(stop) > leg.magnitude - 3f) continue;
                    var reverse = ObstacleAnalyzer.TraceAlongNavmesh(to, from);
                    if (Along(reverse) < Along(stop) - .05f || Along(reverse) > leg.magnitude - 1.5f) continue;
                    yield return to;
                }
        }

        private static bool PlanBarrierFree(Vector3 from, Vector3 to, IEnumerable<Vector3> occupied)
        {
            var leg = PlanFlat(to - from);
            var direction = leg.normalized;
            foreach (var point in occupied)
            {
                var delta = PlanFlat(point - from);
                var nearest = direction * Mathf.Clamp(Vector3.Dot(delta, direction), 0f, leg.magnitude);
                if ((delta - nearest).magnitude < 2.5f) return false;
            }
            return true;
        }

        // Take the samples again at the native input, after all waits. No inference
        // from a rejected click, a creature at the goal or the original placement.
        private static JObject PlanBarrierTrace(UnitEntityData actor, UnitEntityData mount, UnitEntityData target)
        {
            Vector3 from = mount.Position, to = target.Position, ground;
            var others = Game.Instance.State.Units.Where(u => u.IsInGame && u.View != null &&
                u != actor && u != mount && u != target).Select(u => u.Position);
            return new JObject
            {
                ["frame"] = Time.frameCount, ["freeOfOthers"] = PlanBarrierFree(from, to, others),
                ["from"] = StrikeXYZ(from), ["to"] = StrikeXYZ(to),
                ["forward"] = StrikeXYZ(ObstacleAnalyzer.TraceAlongNavmesh(from, to)),
                ["reverse"] = StrikeXYZ(ObstacleAnalyzer.TraceAlongNavmesh(to, from)),
                ["walkable"] = PlanGround(from, out ground) && PlanGround(to, out ground),
                ["landingBlocked"] = MountedChargeGeometry.LandingBlocked(mount, actor, target),
                ["visible"] = target.IsVisibleForPlayer, ["attackable"] = actor.CanAttack(target)
            };
        }

        private Vector3 PlanLanePoint(float distance)
        {
            Vector3 point;
            if (planHome == null || !PlanGround(planHome.Value + PlanFlat(planLaneEnd - planHome.Value).normalized * distance, out point))
                throw new InvalidOperationException("No arena ground at " + distance + " m");
            return point;
        }

        // The point on the walking surface right above or below another one. The native nearest point keeps the height it is asked with, and a ground
        // order to a point off the surface ends at the surface's nearest point in space, which on a slope lies aside.
        private static Vector3 PlanOnSurface(Vector3 point)
        {
            var node = ObstacleAnalyzer.GetNearestNode(point).node as Pathfinding.TriangleMeshNode;
            if (node == null) throw new InvalidOperationException("No walking surface at the goal of the ground order");
            point.y = PlanHeight((Vector3)node.GetVertex(0), (Vector3)node.GetVertex(1), (Vector3)node.GetVertex(2), point);
            return point;
        }

        // The height of the plane through three points at the place of a fourth.
        private static float PlanHeight(Vector3 a, Vector3 b, Vector3 c, Vector3 at)
        {
            var normal = Vector3.Cross(b - a, c - a);
            return a.y - (normal.x * (at.x - a.x) + normal.z * (at.z - a.z)) / normal.y;
        }

        // A lane distance from the arena's start, or the first free visible point between min and max metres of another unit and, with
        // beside, also between least and most metres of a second one. With seen, that unit and the one it is measured from each see the point, and are
        // seen from it: who casts from where he stands asks native's sight from his own place, not from the other's.
        private Vector3 PlanPoint(JObject step, UnitEntityData moving)
        {
            if (step["lane"] != null) return PlanLanePoint((float)step["lane"]);
            var of = PlanUnit(step["of"]);
            if (step["behind"] != null) return PlanBehind(of, moving, (float)step["behind"]);
            if (FlameBarrierPlan && (string)step["id"] == "behind-wall" && moving == PlanUnit("t-foe"))
            {
                var rider = PlanUnit("rider");
                var others = Game.Instance.State.Units.Where(u => u.IsInGame && u.View != null &&
                    u != moving && u != of && u != rider).Select(u => u.Position).ToArray();
                foreach (var to in PlanBarrierCandidates(of.Position))
                    if (PlanBarrierFree(of.Position, to, others)) return to;
                throw new InvalidOperationException("No remaining native barrier at the pair's position");
            }
            var taken = planUnits.Values.Where(unit => unit.IsInState && unit != moving && unit != of).Select(unit => unit.Position).ToList();
            var beside = step["beside"] == null ? null : PlanUnit(step["beside"]);
            Func<Vector3, bool> within = null;
            if (beside != null) within = point => BannerDistance(point, beside.Position) >= (float)step["least"] && BannerDistance(point, beside.Position) <= (float)step["most"];
            if (step["seen"] != null)
            {
                var eyes = new[] { of, PlanUnit(step["seen"]) };
                var near = within;
                within = point => (near == null || near(point)) && eyes.All(unit => GameHelper.CheckLOS(unit.Position, point) && GameHelper.CheckLOS(point, unit.Position));
            }
            // A foe stands only on the ground of the unit it is measured from (PlanJoined); of the party's own places the joined ones come first.
            var feet = PlanFeet(of).Position;
            planUnjoined = new JArray();
            Func<Vector3, bool> joined = point =>
            {
                if (within != null && !within(point)) return false;
                if (PlanJoined(feet, point)) return true;
                if (planUnjoined.Count < 8) planUnjoined.Add(StrikeXYZ(point));
                return false;
            };
            var found = TacticianBand(of.Position, (float)step["min"], (float)step["max"], true, 0, taken, default(Vector3), 0f, joined);
            if (found == null && moving != null && !moving.IsPlayersEnemy)
                found = TacticianBand(of.Position, (float)step["min"], (float)step["max"], true, 0, taken, default(Vector3), 0f, within);
            return found ?? throw new InvalidOperationException("No free point near " + step["of"] + "; free but on other ground: " + planUnjoined.ToString(Newtonsoft.Json.Formatting.None));
        }

        // Straight behind a standing mount, so many metres beyond the reach its rider's melee order is measured by (both bodies and the weapon, from the
        // mount's own point). What the game's own order makes of that distance is the question of the step that follows.
        private Vector3 PlanBehind(UnitEntityData rider, UnitEntityData moving, float beyond)
        {
            var mount = PlanMountOf(rider);
            var hand = mount == null ? null : rider.GetThreatHand();
            if (hand == null || moving == null) throw new InvalidOperationException("Only a unit is put behind an armed mounted rider");
            var back = -mount.View.transform.forward; back.y = 0f; back.Normalize();
            var wanted = mount.Position + back * (mount.View.Corpulence + moving.View.Corpulence + hand.Weapon.AttackRange.Meters + beyond);
            if (!PlanGround(wanted, out var ground)) throw new InvalidOperationException("No ground straight behind the mount");
            return new Vector3(wanted.x, ground.y, wanted.z);
        }

        // One moment of an order at the edge of reach: the distances its admission compares, the mount's place, and what movement was spent.
        private static JObject PlanEdge(UnitEntityData rider, UnitEntityData mount, UnitEntityData target)
        {
            var reach = mount.View.Corpulence + target.View.Corpulence + rider.GetThreatHand().Weapon.AttackRange.Meters;
            var turn = Game.Instance.TurnBasedCombatController?.CurrentTurn;
            return new JObject
            {
                ["frame"] = Time.frameCount, ["mount"] = StrikeXYZ(mount.Position), ["heading"] = mount.Orientation, ["scale"] = mount.View.transform.lossyScale.y, ["reach"] = reach,
                ["pair"] = GeometryUtils.MechanicsDistance(mount.Position, target.Position), ["rider"] = GeometryUtils.MechanicsDistance(rider.Position, target.Position),
                ["threatened"] = rider.IsReach(target, rider.GetThreatHand()), ["target"] = StrikeXYZ(target.Position),
                ["moveSpent"] = new JArray(rider.CombatState.Cooldown.MoveAction, mount.CombatState.Cooldown.MoveAction),
                ["standard"] = rider.CombatState.Cooldown.StandardAction, ["turnOf"] = turn == null ? null : PlanUnitName(turn.Unit), ["stepped"] = turn?.MetersMovedByFiveFootStep
            };
        }
        private static string PlanUnitName(UnitEntityData unit) => unit?.UniqueId;

        // The otherwise free spots the last search passed over for their ground, at most eight, for the record of the step.
        private JArray planUnjoined;

        // Who walks for a unit: the mount of a mounted pair, whose rider sits above the ground, else the unit itself.
        private UnitEntityData PlanFeet(UnitEntityData unit) => relationship.World.Registry.FindActive(unit)?.Mount ?? unit;

        // Both points lie on one connected piece of the ground units walk on in real time. Native's own search never leaves the walker's piece: it ends at
        // the piece's nearest spot. An attack the player orders accepts such a short end, so its order stays open there for good.
        private static bool PlanJoined(Vector3 from, Vector3 to)
        {
            var ground = new Pathfinding.NNConstraint { graphMask = 1 };
            var start = global::AstarPath.active.GetNearest(from, ground);
            var end = global::AstarPath.active.GetNearest(to, ground);
            return start.node != null && end.node != null && start.node.Area == end.node.Area && BannerDistance(end.clampedPosition, to) <= 0.5f;
        }

        private IEnumerator PlanPlace(UnitEntityData unit, Vector3 point, JObject step, JObject result)
        {
            if (PlanMountOf(unit) != null) throw new InvalidOperationException("A mounted pair is never placed");
            result["injected"] = true;
            result["from"] = StrikeXYZ(unit.Position);
            result["to"] = StrikeXYZ(point);
            if (planUnjoined != null && planUnjoined.Count != 0) result["unjoined"] = planUnjoined;
            planUnjoined = null;
            // In its own turn a unit's model does not follow a changed position, and the game measures every way from the model (OLD LAPTOP run 52563603264).
            if (step["model"] != null) { unit.Translocate(point, null); result["model"] = StrikeXYZ(unit.View.transform.position); }
            else unit.Position = point;
            if (!FlameBarrierPlan) return PlanFrames(5);
            // An unseen foe is refused for that, before the charge asks about its line.
            var until = Time.frameCount + 5;
            return PlanWait(() => Time.frameCount >= until && unit.IsVisibleForPlayer, 5, "sight of the placed foe");
        }

        // What a unit's movement covered, frame by frame: metres, the game seconds of the frames in which it moved, and its speed. A speed that
        // changes on the way begins another part, so a walk at one speed is one part. With path, only the walk along the mover's path counts: the step
        // that ends the path is its last, whatever moves the unit afterwards is its shift, and a path that goes on begins another part.
        private sealed class PlanPace
        {
            private readonly bool path;
            private bool walked;
            private bool over;
            internal double Shift { get; private set; }
            private readonly UnitEntityData mover;
            private Vector3 last;
            private double at;
            internal readonly JArray Parts = new JArray();

            // What drove a charging mount in every frame it moved in: metres, frames, the speed its agent was given (null: none) at the start and at
            // the end of them, and whether the charge still owned it. In turn-based combat no game time measures the run.
            internal readonly JArray Drives = new JArray();
            private float? drive;
            private object driven;

            internal void Drive(float? now, bool owned)
            {
                var step = BannerDistance(mover.Position, last);
                if (step > 0f)
                {
                    object kind = Tuple.Create(drive, now, owned);
                    if (!kind.Equals(driven)) Drives.Add(new JArray(0d, 0, drive, now, owned));
                    driven = kind;
                    var part = (JArray)Drives.Last;
                    part[0] = (double)part[0] + step;
                    part[1] = (int)part[1] + 1;
                }
                drive = now;
            }

            internal PlanPace(UnitEntityData unit, bool path)
            {
                this.path = path;
                mover = unit;
                last = unit.Position;
                at = CavalierPlanTrace.Now;
            }

            // After the walk: a push counts as shift, and the parts stay as they are.
            internal void Rest()
            {
                Shift += BannerDistance(mover.Position, last);
                last = mover.Position;
            }

            internal void Sample()
            {
                var step = BannerDistance(mover.Position, last);
                var now = CavalierPlanTrace.Now;
                var walks = CavalierMoverSpeed.Walks(mover);
                if (step > 0f && path && over && !walks) Rest();
                else if (step > 0f)
                {
                    var speed = mover.Stats.Speed.ModifiedValue;
                    var part = Parts.Count == 0 ? null : (JArray)Parts[Parts.Count - 1];
                    if (part == null || over || (int)part[2] != speed) Parts.Add(part = new JArray(0d, 0d, speed, 0, 0));
                    part[0] = (double)part[0] + step;
                    part[1] = (double)part[1] + now - at;
                    // The frames it moved in, and in how many of them it was still on its path afterwards.
                    part[3] = (int)part[3] + 1;
                    if (walks) part[4] = (int)part[4] + 1;
                    last = mover.Position;
                }
                if (path)
                {
                    walked |= walks;
                    over = walked && !walks;
                }
                at = now;
            }
        }

        // A mounted charge as the mover's own native agent has it, in every frame from the order to its end.
        private sealed class PlanChargeWatch
        {
            private static readonly FieldInfo Braking = typeof(UnitMovementAgentBase).GetField("m_Acceleration", BindingFlags.Instance | BindingFlags.NonPublic);
            private readonly UnitEntityData mover;
            private readonly Func<int> frame;
            private readonly PlanPace pace;
            private readonly JObject into;
            private readonly JArray frames = new JArray();
            private readonly JArray ways = new JArray();
            private readonly JObject charging = new JObject { ["begun"] = 0, ["held"] = 0, ["bare"] = 0, ["loose"] = 0, ["ended"] = null };
            private Vector2? way;
            private bool final;
            private bool on;
            private Vector3 last;
            private double at;

            internal PlanChargeWatch(UnitEntityData unit, JObject result, Func<int> frame)
            {
                mover = unit;
                this.frame = frame;
                pace = new PlanPace(unit, false);
                last = unit.Position;
                at = CavalierPlanTrace.Now;
                into = result;
                result["run"] = pace.Parts;
                result["drives"] = pace.Drives;
                pace.Drive(unit.View.AgentASP.MaxSpeedOverride, true);
                result["braking"] = (float)Braking.GetValue(unit.View.AgentASP);
                result["frames"] = frames;
                result["ways"] = ways;
                result["charging"] = charging;
            }

            private void Count(string what) { charging[what] = (int)charging[what] + 1; }

            internal void Sample(bool owned)
            {
                // Both measurements share the previous position. Sample advances it.
                pace.Drive(mover.View.AgentASP.MaxSpeedOverride, owned);
                pace.Sample();
                var agent = mover.View.AgentASP;
                var speed = agent.MaxSpeedOverride;
                var now = CavalierPlanTrace.Now;
                var step = BannerDistance(mover.Position, last);
                // How often the charge began, the frames it lasted, those of them without a set speed, the moves outside it, and the frame it was over.
                if (agent.IsCharging)
                {
                    if (!on) Count("begun");
                    Count("held");
                    if (speed == null) Count("bare");
                }
                else
                {
                    if (on) charging["ended"] = frame();
                    if (step > 0f) Count("loose");
                }
                on = agent.IsCharging;
                // The point the mover steers to; with its last step native has dropped the path, and the point of the frame before was that step's.
                List<Vector3> path;
                int next;
                Vector2 point;
                if (MountedAgentSteering.TryRead(agent, out path, out next, out point))
                {
                    if (way != point) ways.Add(new JArray(point.x, point.y, path.Count - next));
                    way = point;
                    final = next >= path.Count - 1;
                }
                // Each frame of the run: its seconds and metres, how far that point was before it, whether it ends the path, and the speed set on the mover.
                if (step > 0f)
                    frames.Add(new JArray(Math.Round(now - at, 4), step, way == null ? (object)null : Vector2.Distance(new Vector2(last.x, last.z), way.Value), final, (object)speed));
                last = mover.Position;
                at = now;
            }
        }

        // The mounted pair (or one unit on foot) walks to a point of the arena's lane, by default its start, by the native ground order. Each
        // order's movement is one entry of walks. A declared refusal is one order after which nobody may have moved; what the player was told is recorded.
        private IEnumerator PlanMove(UnitEntityData actor, float lane, bool refuse, JObject result) =>
            PlanWalk(actor, PlanOnSurface(PlanLanePoint(lane)), result, refuse ? 1 : 3, false, refuse);

        // The mounted pair leaves a hostile that threatens both of them, on its own turn: by the native five-foot step, chosen as the player's
        // held key chooses it, or by an ordinary ride. Who threatened whom before and after is native's own engagement.
        private IEnumerator PlanLeave(UnitEntityData actor, Vector3 goal, bool step, JObject result)
        {
            var mount = PlanMountOf(actor);
            if (mount == null) throw new InvalidOperationException("Only a mounted pair leaves by step or ride");
            yield return PlanReady(actor, false);
            var foe = fixtureTargets.Target;
            JArray Engaged() => new JArray(foe.CombatState.IsEngage(actor), foe.CombatState.IsEngage(mount), BannerDistance(foe.Position, actor.Position), BannerDistance(foe.Position, mount.Position));
            yield return PlanWait(() => foe.CombatState.IsEngage(actor) && foe.CombatState.IsEngage(mount), 10, "the hostile that threatens both");
            result["engagedBefore"] = Engaged();
            // The row's own states are those of the units the step names; whether the hostile could react is asked of it here.
            result["foeBefore"] = planTrace.State(foe);
            SelectionManager.Instance.SelectUnit(actor.View, true, true, false);
            var turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
            if (step)
            {
                turn.ModifyMovementLimit(true);
                yield return PlanWait(() => turn.EnabledFiveFootStep, 10, "the five-foot step");
            }
            // The mount's own counters. The path preview passes the rider's choice on to them, but not while the pointer rests on the interface.
            var context = relationship.World.UnifiedTurn.PairedMovementContext(turn);
            if (context.Unit != mount) throw new InvalidOperationException("The pair's movement is not the mount's own");
            result["stepping"] = context.EnabledFiveFootStep;
            yield return PlanWalk(actor, goal, result, step ? 1 : 3, true);
            result["engagedAfter"] = Engaged();
            result["foeAfter"] = planTrace.State(foe);
            result["stepped"] = new JArray(context.MetersMovedByFiveFootStep, context.TimeMovedByFiveFootStep, context.TimeMoved);
            if (step) turn.ModifyMovementLimit(false);
        }

        // The player's whole input in turn-based combat: the pointer on the goal, the game's own preview to it, and the click. The preview is the
        // selected rider's; the horse still finds its own path, as it does for a player.
        private void PlanPointedOrder(UnitEntityData mover, Vector3 goal, JArray previews)
        {
            var turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
            var unit = relationship.World.UnifiedTurn.SelectedNativeInputContext(turn)?.Unit ?? turn.Unit;
            var held = PathVisualizer.Instance.CurrentPathForUnit(unit.View);
            var row = new JObject { ["before"] = held?.vectorPath?.Count };
            previews.Add(row);
            using (var input = new NativeOrdinaryAttackInput(goal))
            {
                input.Predict();
                var path = PathVisualizer.Instance.CurrentPathForUnit(unit.View);
                var points = path?.vectorPath == null ? new List<Vector3>() : new List<Vector3>(path.vectorPath);
                row["fresh"] = path != null && !ReferenceEquals(path, held);
                row["points"] = points.Count;
                if (points.Count != 0) row["off"] = BannerDistance(points[points.Count - 1], goal);
                if (!(bool)row["fresh"] || points.Count < 2 || (float)row["off"] > .5f)
                    throw new InvalidOperationException("The game draws no path to the point: " + row.ToString(Newtonsoft.Json.Formatting.None));
                row["clicked"] = input.Click();
                row["ignored"] = input.Ignored;
                var move = mover.Commands.GetCommand(UnitCommand.CommandType.Move) as UnitMoveTo;
                if (!(bool)row["clicked"] || move == null) throw new InvalidOperationException("The click on the ground gave no order: " + row.ToString(Newtonsoft.Json.Formatting.None));
            }
        }

        // What the product granted the pair's mount in each update of an order, and why: a refused tick ends the order without a word elsewhere.
        // An unchanged grant beside a moving agent means that no tick reached the mount's ledger. Unchanged beside a resting one, the tick was
        // refused before the ledger, there was no path, or something else ended the order: the order in the slot, the agent's wish and the first
        // points of its path are recorded for that (how the order ended is the trace's own command event).
        private void PlanGrant(UnitEntityData mover, JArray grants)
        {
            var turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
            var view = mover.View;
            var agent = view == null ? null : view.AgentASP;
            var combat = relationship.World.ForActor(mover)?.Combat;
            var points = agent?.Path?.vectorPath;
            var state = turn?.Status + "|" + agent?.IsReallyMoving + "|" + agent?.WantsToMove + "|" + mover.Commands.GetCommand(UnitCommand.CommandType.Move)?.Result + "|" +
                (points?.Count ?? -1) + ":" + (points == null ? "" : string.Join(" ", points.Take(2).Select(p => p.x.ToString("R") + "," + p.z.ToString("R")))) + "|" +
                combat?.ObservedMovementInput?.EnabledFiveFootStep + "|" + combat?.LastPairedMovementObservation;
            // The first dozen changes and the last one.
            if (grants.Count != 0 && (string)grants[grants.Count - 1][1] == state) return;
            var row = new JArray(Time.frameCount, state);
            if (grants.Count < 13) grants.Add(row);
            else grants[12] = row;
        }

        // Without the pointer this is for a mounted pair in turn-based combat: a unit on foot would follow the preview (PlanOwnPath).
        private IEnumerator PlanWalk(UnitEntityData actor, Vector3 goal, JObject result, int most = 3, bool pointed = false, bool refuse = false)
        {
            result["goal"] = StrikeXYZ(goal);
            var mover = PlanMountOf(actor) ?? actor;
            var walks = new JArray();
            result["walks"] = walks;
            var shifts = new JArray();
            result["shifts"] = shifts;
            var previews = new JArray();
            var grants = new JArray();
            if (pointed)
            {
                result["previews"] = previews;
                result["grants"] = grants;
                PlanGrant(mover, grants);
            }
            // An order that ends short of the point (a body in the way) is given again, three times at most.
            for (var order = 1; order == 1 || order <= most && BannerDistance(mover.Position, goal) >= 1f; order++)
            {
                yield return PlanReady(actor, false);
                SelectionManager.Instance.SelectUnit(actor.View, true, true, false);
                if (pointed) PlanPointedOrder(mover, goal, previews);
                else ClickGroundHandler.MoveSelectedUnitsToPoint(goal, false);
                result["orders"] = order;
                var given = elapsedSeconds;
                var pace = new PlanPace(mover, true);
                walks.Add(pace.Parts);
                yield return PlanWait(() => { pace.Sample(); if (pointed) PlanGrant(mover, grants); return elapsedSeconds - given > 1 && actor.Commands.Empty && mover.Commands.Empty; }, 20, "the ground order");
                // The walk is measured. Native ends the path and the order in one tick, and the product's ordinary pass, which sees the first move end,
                // comes after this one in the same update: what is recorded or ordered next waits for the next update.
                var updates = 0;
                yield return PlanWait(() => { pace.Rest(); return updates++ != 0; }, 5, "the update after the walk");
                shifts.Add(pace.Shift);
            }
            if (refuse)
            {
                result["said"] = combat.LastFeedback;
                PlanVerdict(((JArray)walks[0]).Count != 0, true, result, "The ground order");
                yield break;
            }
            if (BannerDistance(mover.Position, goal) >= 1f) throw new InvalidOperationException("The ground order ended " + BannerDistance(mover.Position, goal) + " m from its point of the lane");
            result["gap"] = BannerDistance(mover.Position, goal);
        }

        // A cold run has no arena or displacement permission. Find a clear
        // five-metre stretch from the actual restored horse on the navmesh.
        private static Vector3 LionGoal(Game game, UnitEntityData rider, UnitEntityData horse)
        {
            var start = horse.Position;
            var width = horse.View.Corpulence + .4f;
            var others = game.State.Units.Where(u => u != rider && u != horse && u.IsInGame && u.View != null).ToArray();
            for (int angle = 0; angle < 360; angle += 15)
            {
                var along = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                var side = Vector3.Cross(Vector3.up, along);
                Vector3 end;
                if (!PlanGround(start + along * 5f, out end) || ObstacleAnalyzer.TraceAlongNavmesh(start, end) != end) continue;
                if (others.Any(u => {
                    var delta = PlanFlat(u.Position - start);
                    return (delta - along * Mathf.Clamp(Vector3.Dot(delta, along), 0f, 5f)).magnitude <= width + u.View.Corpulence;
                })) continue;
                if (Enumerable.Range(0, 6).All(i => {
                    var p = Vector3.Lerp(start, end, i / 5f);
                    return new[] { width, -width }.All(w => BannerDistance(ObstacleAnalyzer.TraceAlongNavmesh(p, p + side * w), p + side * w) < .05f);
                })) return PlanOnSurface(end);
            }
            throw new InvalidOperationException("No clear Lion ground order from the restored location");
        }

        // Keep the untouched terminal restoration sample. Only now may the
        // diagnostic issue controls. Bind each order to the original objects.
        private IEnumerator LionRide(Game game, CavalierClassGraph graph, JObject use)
            => LionSelection(LionOrders(game, graph, use), use);

        private IEnumerator LionSelection(IEnumerator orders, JObject use)
        {
            planSelection = SelectionManager.Instance.SelectedUnits.ToArray();
            try { yield return orders; }
            finally
            {
                use["reselected"] = false;
                ReturnWhenClear("Lion cold selection", () =>
                {
                    if (!PlanReselect()) throw new InvalidOperationException("Lion cold selection was not restored");
                    use["reselected"] = true;
                });
                if (!(bool)use["reselected"]) coldFailures.Add("Lion cold selection stopped before restoration");
            }
        }

        private IEnumerator LionOrders(Game game, CavalierClassGraph graph, JObject use)
        {
            var loaded = relationship.World.Registry.Owners.Single();
            var rider = loaded.Rider;
            var horse = loaded.Mount;
            if (!ReferenceEquals(horse, rider.Descriptor.Pet) || !ReferenceEquals(horse.Descriptor.Master.Value, rider) ||
                !rider.Descriptor.Progression.Classes.Any(c => c.Archetypes.Any(a => a.AssetGuid == "25d03c8015ffc2c5485ec5a7251a176b")) ||
                loaded.Boundary.Runtime?.MovementAgent?.RiderOnSaddle() != true)
                throw new InvalidOperationException("No restored Lion on its own horse");
            var rows = new JArray();
            use["steps"] = rows;
            var current = loaded;
            foreach (var action in new[] { "down", "remount", "move", "finish" })
            {
                yield return PlanFrames(1);
                var result = new JObject();
                var row = new JObject { ["action"] = action, ["frame"] = Time.frameCount, ["rider"] = rider.UniqueId,
                    ["horse"] = horse.UniqueId, ["result"] = result };
                rows.Add(row);
                if (action == "remount")
                {
                    if (relationship.World.Registry.Owners.Any()) throw new InvalidOperationException("Stale Lion seat");
                    yield return PlanMount(rider, result);
                    current = relationship.World.Registry.Owners.Single();
                    if (current.Id == loaded.Id) throw new InvalidOperationException("Stale Lion relationship");
                }
                else if (action == "move")
                {
                    var start = horse.Position;
                    var walk = PlanFlatten(PlanWalk(rider, LionGoal(game, rider, horse), result), () =>
                    {
                        LionRideLive(game);
                        if (!ReferenceEquals(relationship.World.Registry.FindActive(rider), current) ||
                            !ReferenceEquals(current.Mount, horse) || !ReferenceEquals(current.Rider, rider))
                            throw new InvalidOperationException("Lion lost its mounted pair during the order");
                        if (result["moving"] == null && CavalierMoverSpeed.Walks(horse) && BannerDistance(start, horse.Position) > 1f)
                            result["moving"] = new JObject { ["frame"] = Time.frameCount, ["pairs"] = OwnPairs() };
                    });
                    yield return walk;
                    if (result["moving"] == null) throw new InvalidOperationException("No mounted Lion path observed");
                }
                else
                {
                    if (!ReferenceEquals(relationship.World.Registry.FindActive(rider), current) || !ReferenceEquals(current.Mount, horse))
                        throw new InvalidOperationException("Lion dismount targets another pair");
                    yield return PlanDismount(rider, result);
                }
                yield return PlanFrames(2);
                bool down = action == "down" || action == "finish";
                yield return PlanWait(() => PlanControlsSettled() && rider.Commands.Empty && horse.Commands.Empty &&
                    (down ? !relationship.World.Registry.Owners.Any() : ReferenceEquals(relationship.World.Registry.FindActive(rider), current) &&
                        current.Boundary.Runtime?.MovementAgent?.RiderOnSaddle() == true), 20, "settled Lion controls after " + action);
                if (!ReferenceEquals(rider.Descriptor.Pet, horse) || !ReferenceEquals(horse.Descriptor.Master.Value, rider))
                    throw new InvalidOperationException("Lion companion changed");
                row["state"] = OwnLook(game, graph, PartyUnits(game, request.CavalierCold.ChargeTargetId), true);
            }
        }

        // ---- injected setup

        private IEnumerator PlanEquip(UnitEntityData actor, BlueprintItemEquipment blueprint, JObject result)
        {
            yield return PlanWait(() => actor.Commands.Empty && !GameHandsPending(actor) && !actor.AreHandsBusyWithAnimation, 20, "idle hands");
            var item = blueprint.CreateEntity();
            item.Identify();
            if (!ReferenceEquals(actor.Inventory.Add(item, true), item)) throw new InvalidOperationException("The inventory replaced the plan's item");
            var hands = actor.Body.CurrentHandsEquipmentSet;
            var slot = item is ItemEntityWeapon ? hands.PrimaryHand : item is ItemEntityShield ? hands.SecondaryHand : item is ItemEntityArmor ? (ItemSlot)actor.Body.Armor : null;
            if (slot == null || !slot.CanInsertItem(item)) throw new InvalidOperationException("The native slot refused " + blueprint.name);
            slot.InsertItem(item);
            yield return PlanWait(() => !GameHandsPending(actor) && !actor.AreHandsBusyWithAnimation, 20, "the equipped item");
            if (!ReferenceEquals(slot.MaybeItem, item)) throw new InvalidOperationException("The item left its slot");
            result["injected"] = true;
            result["item"] = CavalierPlanTrace.Of(blueprint);
            result["weapon"] = CavalierPlanTrace.Of(actor.GetFirstWeapon()?.Blueprint);
            result["enchantments"] = new JArray(item.Enchantments.Select(e => (object)CavalierPlanTrace.Of(e.Blueprint)).ToArray());
        }

        private static void PlanAdd(ModifiableValue stat, int value) => stat.AddModifier(value, (Fact)null, null, ModifierDescriptor.UntypedStackable);

        // A companion's new name, by the service behind the sheet's Rename button; its dialog is not opened here.
        private IEnumerator PlanRename(UnitEntityData unit, string name, JObject result)
        {
            var service = CompanionNameService.Current; var before = service.Writes;
            result["injected"] = true;
            result["before"] = unit.CharacterName;
            result["verdict"] = service.Rename(unit, CompanionNameService.Subject(unit), name, out var refusal).ToString();
            result["refusal"] = refusal; result["writes"] = service.Writes - before;
            result["after"] = unit.CharacterName; result["customName"] = unit.Descriptor.CustomName;
            return PlanFrames(2);
        }

        // unseats: the injected change is declared to end the unit's mounted pair by its own invariants (a size lost while
        // seated). The step then waits for that end, which no order of the plan makes.
        private IEnumerator PlanInject(JObject step, UnitEntityData unit, JObject result) => PlanUnseating(step, unit, result, () => PlanInjectCore(step, unit, result));

        // The same for an attack on the ridden animal that is declared to throw it down.
        private IEnumerator PlanUnseating(JObject step, UnitEntityData unit, JObject result, Func<IEnumerator> change)
        {
            var unseats = (bool?)step["unseats"] == true;
            if (unseats && !PlanMounted(unit)) throw new InvalidOperationException("Only a mounted pair is unseated");
            yield return change();   // only now: another body ends the ride within the very call that gives it
            if (!unseats) yield break;
            // Up to a minute: the change may leave the pair legal until a timed effect of its own runs out.
            yield return PlanWait(() => !PlanMounted(unit) && PlanControlsSettled(), 60, "the pair unseated by the declared change");
            result["unseated"] = true;
        }

        private IEnumerator PlanInjectCore(JObject step, UnitEntityData unit, JObject result)
        {
            result["injected"] = true;
            var d = unit.Descriptor;
            if (step["stat"] != null)
            {
                var stat = d.Stats.GetStat((StatType)Enum.Parse(typeof(StatType), (string)step["stat"]));
                result["before"] = stat.ModifiedValue;
                if (step["set"] != null) stat.BaseValue = (int)step["set"]; else PlanAdd(stat, (int)step["add"]);
                result["after"] = stat.ModifiedValue;
            }
            else if (step["fact"] != null)
            {
                var fact = PlanBlueprint<BlueprintUnitFact>(step["fact"]);
                var buff = fact as BlueprintBuff;
                var seconds = (double?)step["seconds"];
                var alone = d.Pet == null;
                if (buff == null) d.AddFact(fact);
                else d.AddBuff(buff, step["caster"] == null ? unit : PlanUnit(step["caster"]), seconds == null ? (TimeSpan?)null : TimeSpan.FromSeconds(seconds.Value));
                if (!d.HasFact(fact)) throw new InvalidOperationException("The unit did not keep " + fact.name);
                // A companion feature on a unit without a companion: the game's own AddPet makes the pet, and the plan names it.
                if (buff == null && alone) return PlanAdopt(unit, result);
            }
            else if (step["body"] != null) return PlanBody(unit, (string)step["body"], result);
            else if (step["owners"] != null) return PlanOwners(unit, step["owners"].Select(name => (string)name == "nobody" ? null : PlanUnit(name)).ToArray(), result);
            else if (step["remove"] != null)
            {
                var taken = PlanBlueprint<BlueprintUnitFact>(step["remove"]);
                // The companion feature itself is taken back: the plan lets its named pet go first, then the game releases it
                // from its owner (RuntimeAutomationHost.BarebackPlan.cs).
                if (d.Pet != null && PlanName(unit) != null && taken.GetComponent<Kingmaker.UnitLogic.FactLogic.AddPet>() != null)
                    return PlanRelinquish(PlanName(unit), unit, taken, result);
                d.RemoveFact(taken);
            }
            else if (step["condition"] != null)
            {
                var condition = (UnitCondition)Enum.Parse(typeof(UnitCondition), (string)step["condition"]);
                if ((bool)step["on"]) d.State.AddCondition(condition); else d.State.RemoveCondition(condition);
                result["after"] = d.State.HasCondition(condition);
            }
            else if (step["damage"] != null) { unit.Damage = (int)step["damage"]; result["after"] = unit.HPLeft; }
            else if ((bool?)step["kill"] == true)
            {
                // A party member leaves the AI lease first, so its native death cannot fail the others' restoration.
                if (fixturePair.Contains(unit)) PlanLease(fixturePair.Where(member => member != unit).ToArray());
                d.State.ForceKill = true;
                return PlanWait(() => d.State.IsDead, 10, "the native death");
            }
            else throw new InvalidOperationException("Nothing to inject");
            return PlanFrames(2);
        }

        // ---- hostiles

        // At most two at a time. The blueprint, hit points, stats and facts are the plan's; everything else is the diagnostic target service's.
        private IEnumerator PlanSpawn(Game game, JObject step, UnitEntityData observer, JObject result)
        {
            var spec = (JObject)planDocument["targets"][(string)step["target"]];
            var first = fixtureTargets?.Target == null;
            if (!first && challengeBystander?.Target != null) throw new InvalidOperationException("Two hostiles are already present");
            var quiet = RuntimeRequest.QuietMark(request.RunId);
            var marked = RuntimeRequest.MarkWriter(request.RunId) || RuntimeRequest.ClosingWriter(request.RunId);
            var fight = marked && !quiet;
            if (marked && ((quiet ? (bool?)step["peace"] != true : step["peace"] != null) || (string)step["target"] != "kept" || (string)step["as"] != "t-kept" ||
                spec.Count != 1 || (string)spec["blueprint"] != MarkFoe || planKept != null || partyPeaceHeld))
                throw new InvalidOperationException("Only the declared persistent encounter can enter this save");
            var kept = fight || (bool?)step["peace"] == true;
            if (kept && (!first || !PlanPeace(game))) throw new InvalidOperationException("The hostile of the save needs a quiet world");
            if (kept && !fight) PartyPeace(true);
            fixtureAdmission.DeclarePlanTarget(!first, PlanBlueprint<BlueprintUnit>(spec["blueprint"]).AssetGuid);
            var service = new DiagnosticCombatTargetService(logger);
            if (first) fixtureTargets = service; else challengeBystander = service;
            var mount = observer.Descriptor.Pet;
            var target = service.SpawnForPlan(fixtureAdmission, observer, mount, fixturePair.Where(unit => unit != observer && unit != mount).ToArray(), PlanPoint(step, null), !first, kept);
            if (planUnjoined != null && planUnjoined.Count != 0) result["unjoined"] = planUnjoined;
            planUnjoined = null;
            PlanBind((string)step["as"], target);
            if (kept && request.OwnSave) result["created"] = OwnState(game, new[] { target, observer }, true);
            if (spec["hp"] != null) target.Stats.HitPoints.BaseValue = (int)spec["hp"];
            foreach (var fact in spec["facts"] ?? new JArray()) target.Descriptor.AddFact(PlanBlueprint<BlueprintUnitFact>(fact));
            foreach (var stat in (spec["stats"] as JObject)?.Properties() ?? Enumerable.Empty<JProperty>())
                PlanAdd(target.Stats.GetStat((StatType)Enum.Parse(typeof(StatType), stat.Name)), (int)stat.Value);
            var fit = spec["fit"] as JObject;
            result["injected"] = new JObject { ["hp"] = spec["hp"], ["stats"] = spec["stats"], ["facts"] = spec["facts"], ["fit"] = fit };
            if (fit != null) PlanFit(fit["by"] == null ? observer : PlanUnit(fit["by"]), target, fit, result);
            result["target"] = new JObject { ["name"] = step["as"], ["id"] = target.UniqueId, ["blueprint"] = CavalierPlanTrace.Of(target.Blueprint), ["group"] = service.CreatedRuntimeGroupId,
                ["hostile"] = service.BidirectionalHostilityVerified, ["noLoot"] = service.TargetHasNoLoot, ["noXp"] = service.NoExperienceReward, ["at"] = StrikeXYZ(target.Position),
                ["size"] = target.Descriptor.State.Size.ToString(), ["undead"] = target.Descriptor.IsUndead, ["canProne"] = target.CanBeKnockedOff(),
                ["stats"] = PlanStats(target, StatType.AC, StatType.HitPoints, StatType.SaveWill, StatType.SaveFortitude, StatType.SaveReflex, StatType.BaseAttackBonus),
                ["features"] = new JArray(target.Descriptor.Progression.Features.Enumerable.Select(f => (object)CavalierPlanTrace.Of(f.Blueprint)).ToArray()) };
            yield return PlanWait(() => service.PrepareForPlayerClick(target), 20, "a targetable hostile");
            if (kept) { planKept = target; if (!fight) yield break; }
            // Only the two opening fixtures issue their native order before
            // establishing the encounter. All other plans still start in combat.
            if (OpeningChargePlan || planDocument["steps"].Any(later => later["opening"] != null && (string)later["target"] == (string)step["as"])) yield break;
            if (!service.QueueBidirectionalCombatMemory(observer, target)) throw new InvalidOperationException("The hostile's combat memory was refused");
            yield return PlanWait(() => game.Player.IsInCombat && observer.IsInCombat && target.IsInCombat, 30, "combat");
        }

        // The hostile's armor class this far above the actor's own attack bonus with the weapon in hand, and its trip defense above the
        // actor's maneuver bonus: the declared dice then decide whatever build the native level-ups gave.
        private static void PlanFit(UnitEntityData actor, UnitEntityData target, JObject fit, JObject result)
        {
            var attack = Rulebook.Trigger(new RuleCalculateAttackBonusWithoutTarget(actor, actor.GetFirstWeapon(), 0)).Result;
            PlanAdd(target.Stats.AC, attack + (int)fit["AC"] - target.Stats.AC.ModifiedValue);
            var row = new JObject { ["attack"] = attack, ["ac"] = target.Stats.AC.ModifiedValue };
            result["fit"] = row;
            var exact = target.Stats.AC.ModifiedValue == attack + (int)fit["AC"];
            if (fit["CMD"] != null)
            {
                // The armor class is already raised: most of it counts in the maneuver defense too.
                int Defense() => Rulebook.Trigger(new RuleCalculateCMD(actor, target, CombatManeuver.Trip)).Result;
                var goal = Rulebook.Trigger(new RuleCalculateCMB(actor, target, CombatManeuver.Trip)).Result + (int)fit["CMD"];
                PlanAdd(target.Stats.AdditionalCMD, goal - Defense());
                row["cmd"] = Defense();
                exact &= (int)row["cmd"] == goal;
            }
            if (!exact) throw new InvalidOperationException("The hostile's defenses do not fit the plan's dice: " + row.ToString(Newtonsoft.Json.Formatting.None));
        }

        private IEnumerator PlanRemove(DiagnosticCombatTargetService service, JObject result)
        {
            yield return PlanWait(service.DestroyAndVerify, 20, "the hostile's removal");
            service.Dispose();
            result["removed"] = service.TargetEntityRemoved && service.RuntimeGroupRemoved && service.RuntimeFactionRemoved && service.CombatMemoryRemoved &&
                service.TargetBrainLeaseReleased && service.TargetSleeplessLeaseReleased && service.TargetDurabilityLeaseReleased && service.NonPairPartyAiLeaseRestored;
            if (!(bool)result["removed"]) throw new InvalidOperationException("The hostile left residue");
        }

        private IEnumerator PlanWithdraw(Game game, UnitEntityData unit, JObject result)
        {
            yield return PlanRemove(new[] { fixtureTargets, challengeBystander }.Single(s => s?.Target != null && ReferenceEquals(s.Target, unit)), result);
            if (fixtureTargets?.Target == null && challengeBystander?.Target == null) yield return PlanWait(() => PlanPeace(game), 40, "the end of combat");
        }

        // ---- native orders

        private static bool PlanTurnOf(UnitEntityData actor)
        {
            var turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
            return ReferenceEquals(turn?.Unit, actor) && Chunk7NativeFixture.ReadyForTurnInput(turn);
        }

        // Ready to take a native order: idle, able to act and, in real time, with the action free; in turn-based combat on its own turn.
        private IEnumerator PlanReady(UnitEntityData actor, bool fullRound, bool swift = false)
        {
            var mount = PlanMountOf(actor);
            // Preserve the actual short-circuit order. A missing check wasn't reached. Keep only
            // bounded observations of the two fights' handoff, including the last refusal on timeout.
            JObject watch = null, sample = null;
            if ((string)planDocument?["name"] == "charge-tb" &&
                (planTrace.Step == "strike-next" || planTrace.Step == "ready-recovery" || planTrace.Step == "mount-last"))
            {
                watch = new JObject { ["unit"] = PlanName(actor), ["paired"] = mount != null, ["fullRound"] = fullRound, ["swift"] = swift };
                plan["steps"].Last["result"]["readiness"] = watch;
            }
            bool Check(string key, bool value)
            {
                if (sample != null) sample[key] = value;
                return value;
            }
            bool Ready()
            {
                if (!Check("idle", actor.Commands.Empty) || mount != null && !Check("mountIdle", mount.Commands.Empty) ||
                    !Check("handsFree", !actor.AreHandsBusyWithAnimation) || !Check("handsSettled", !GameHandsPending(actor)) ||
                    !Check("able", actor.IsAbleToAct())) return false;
                var cooldown = actor.CombatState.Cooldown;
                if (actor.IsInCombat && CombatController.IsInTurnBasedCombat()) return Check("ownTurnInput", PlanTurnOf(actor));
                return (!actor.IsInCombat || Check("canActInCombat", actor.CombatState.CanActInCombat)) &&
                    Check(swift ? "swiftFree" : "standardFree", (swift ? cooldown.SwiftAction : cooldown.StandardAction) <= 0f) &&
                    (!fullRound || Check("moveFree", cooldown.MoveAction <= 0f) && Check("chargeGone", StrikeBuff(actor) == null));
            }
            return PlanWait(() =>
            {
                if (watch == null) return Ready();
                var c = actor.CombatState.Cooldown;
                sample = new JObject { ["f"] = planTrace.Frame, ["t"] = CavalierPlanTrace.Now, ["seconds"] = elapsedSeconds,
                    ["combat"] = actor.IsInCombat, ["turnBased"] = CombatController.IsInTurnBasedCombat(),
                    ["initiative"] = c.Initiative, ["waits"] = actor.CombatState.IsWaitingInitiative,
                    ["actions"] = new JArray(c.StandardAction, c.MoveAction, c.SwiftAction) };
                var turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
                if (turn != null) sample["turn"] = new JArray(PlanName(turn.Unit), turn.Status.ToString());
                var ready = Ready();
                if (watch["first"] == null) watch["first"] = sample;
                watch[ready ? "accepted" : "lastBlocked"] = sample;
                return ready;
            }, 40, "a ready " + PlanName(actor));
        }

        private static void PlanVerdict(bool acted, bool refuse, JObject result, string what)
        {
            result["acted"] = acted;
            if (acted == refuse) throw new InvalidOperationException(what + (acted ? " acted, but its refusal was declared: " : " was not completed natively: ") + result.ToString(Newtonsoft.Json.Formatting.None));
        }

        // An order leaves its target as the player's manual target, which the native brain keeps attacking even with the AI off.
        private static void PlanSettleOrder(UnitEntityData actor, JObject result)
        {
            if (actor.CombatState.ManualTarget == null) return;
            result["orderStopped"] = true;
            actor.TryCancelCommands();
            if (actor.CombatState.ManualTarget != null) throw new InvalidOperationException("The finished order did not stop");
        }

        // A mounted rider's point for the rules, and what it decides, by the game's own questions: from how far ahead of and behind the standing mount a
        // body like the named unit's is still in the rider's reach (UnitEngagementExtension.IsReach, the test behind every threatened enemy; it asks for distance and
        // sight only), and which of 1,440 fixed places within 8 m of the mount the rider sees. Nobody is moved.
        private IEnumerator PlanRules(UnitEntityData rider, UnitEntityData like, JObject result)
        {
            var mount = PlanMountOf(rider);
            var hand = mount == null ? null : rider.GetThreatHand();
            if (hand == null) throw new InvalidOperationException("The rules' point is that of an armed mounted rider");
            var body = mount.View.transform; var ahead = body.forward; ahead.y = 0f; ahead.Normalize();
            var rules = new JObject(); result["rules"] = rules;
            rules["mount"] = StrikeXYZ(mount.Position); rules["heading"] = mount.Orientation; rules["scale"] = body.lossyScale.y;
            rules["rider"] = StrikeXYZ(body.InverseTransformPoint(rider.Position)); rules["ahead"] = Vector3.Dot(rider.Position - mount.Position, ahead);
            rules["weapon"] = CavalierPlanTrace.Of(hand.Weapon.Blueprint); rules["bodies"] = rider.View.Corpulence + like.View.Corpulence; rules["range"] = hand.Weapon.AttackRange.Meters;
            var seen = new System.Text.StringBuilder();
            for (var turn = 0; turn < 90; turn++)
                for (var far = 1; far <= 16; far++)
                    seen.Append(rider.HasLOS(mount.Position + Quaternion.Euler(0f, turn * 4f, 0f) * Vector3.forward * (far * .5f) + Vector3.up) ? '1' : '0');
            rules["seen"] = seen.ToString();
            foreach (var way in new[] { 1f, -1f })
            {
                float near = .5f, off = 6f;
                while (off - near > .002f)
                {
                    var middle = (near + off) / 2f;
                    if (rider.IsReach(like, hand, mount.Position + ahead * (way * middle))) near = middle; else off = middle;
                }
                rules[way > 0f ? "threatAhead" : "threatBehind"] = Math.Round(near, 4);
            }
            yield return PlanFrames(2);
            rules["mountAfter"] = StrikeXYZ(mount.Position);
        }

        // The pair each rider's last mount order made: what a save at the plan's end has to be of.
        private readonly Dictionary<string, string> planPairs = new Dictionary<string, string>(StringComparer.Ordinal);
        private IEnumerator PlanMount(UnitEntityData rider, JObject result)
        {
            var mount = rider.Descriptor.Pet;
            yield return PlanReady(rider, false);
            var earlier = nativeControls.LastDispatchRefusal;
            if (!Sprint5Fixture.Click(nativeControls, rider, nativeControls.MountAbility, mount)) throw new InvalidOperationException("The native mount click was refused");
            yield return PlanWait(() =>
            {
                // The ability then ends in success without a pair: its reason belongs in the record.
                var refusal = nativeControls.LastDispatchRefusal;
                if (!ReferenceEquals(refusal, earlier) && refusal.Kind == NativeMountedControlKind.MountCompanion && refusal.CasterId == rider.UniqueId && refusal.TargetId == mount.UniqueId)
                    throw new InvalidOperationException("The mount was refused: " + refusal.Reason);
                return PlanMounted(rider) && rider.Commands.Empty && mount.Commands.Empty;
            }, 30, "the mounted pair");
            var owner = relationship.World.Registry.FindActive(rider);
            result["pair"] = new JObject { ["id"] = owner.Id.ToString("D"), ["generation"] = owner.Generation, ["rider"] = owner.Rider.UniqueId, ["mount"] = owner.Mount.UniqueId };
            planPairs[rider.UniqueId] = owner.Id.ToString("D");
        }

        // An ordinary mount order that is legal when given and no longer when it would begin: while the rider is still on the way, the companion loses
        // the declared growth. What the game and the mod then do is recorded; a mounted pair fails the step.
        private IEnumerator PlanLateMount(UnitEntityData rider, BlueprintUnitFact growth, JObject result)
        {
            var mount = rider.Descriptor.Pet;
            yield return PlanReady(rider, false);
            if (!mount.Descriptor.HasFact(growth)) throw new InvalidOperationException("The companion does not have " + growth.name);
            var earlier = nativeControls.LastDispatchRefusal; var before = ChallengeControlCounters();
            if (!Sprint5Fixture.Click(nativeControls, rider, nativeControls.MountAbility, mount)) throw new InvalidOperationException("The native mount click was refused");
            yield return PlanFrames(6);
            var order = rider.Commands.Raw.FirstOrDefault(command => command != null && !command.IsFinished);
            result["pending"] = new JObject { ["type"] = order?.GetType().Name, ["acted"] = order?.IsActed, ["apart"] = Math.Round((rider.Position - mount.Position).magnitude, 3), ["size"] = mount.Descriptor.State.Size.ToString(), ["mounted"] = PlanMounted(rider) };
            if (order == null || order.IsActed || PlanMounted(rider)) throw new InvalidOperationException("The mount order was over before the size could change");
            mount.Descriptor.RemoveFact(growth);
            result["size"] = mount.Descriptor.State.Size.ToString();
            yield return PlanWait(() => rider.Commands.Empty && mount.Commands.Empty && PlanControlsSettled(), 30, "the end of the late mount order");
            yield return PlanFrames(10);
            var refusal = nativeControls.LastDispatchRefusal; var after = ChallengeControlCounters();
            result["orderResult"] = order.Result.ToString(); result["orderActed"] = order.IsActed;
            result["refusal"] = ReferenceEquals(refusal, earlier) ? null : refusal.Reason;
            result["counted"] = new JObject(after.Properties().Select(value => new JProperty(value.Name, (long)value.Value - (long)before[value.Name])));
            result["mounted"] = PlanMounted(rider) || relationship.World.Registry.FindActive(rider) != null;
            if ((bool)result["mounted"]) throw new InvalidOperationException("The order mounted a companion of the wrong size");
        }

        private IEnumerator PlanDismount(UnitEntityData rider, JObject result)
        {
            var boundary = relationship.World.Registry.FindActive(rider)?.Boundary;
            if (boundary == null) throw new InvalidOperationException("Nobody rides: there is nothing to dismount from");
            yield return PlanWait(() => rider.Commands.Empty && nativeControls.Evaluate(NativeMountedControlKind.Dismount, rider).IsEnabled, 30, "the dismount control");
            if (!Sprint5Fixture.Click(nativeControls, rider, nativeControls.DismountAbility, rider)) throw new InvalidOperationException("The native dismount click was refused");
            yield return PlanWait(() => !PlanMounted(rider) && boundary.State == RelationshipState.Unmounted && !nativeControls.HasUnsettledShellFor(boundary) && rider.Commands.Empty, 30, "the dismounted pair");
            result["dismounted"] = true;
        }

        private IEnumerator PlanToggle(UnitEntityData actor, BlueprintActivatableAbility blueprint, bool on, bool refuse, JObject result)
        {
            var ability = actor.Descriptor.ActivatableAbilities.Enumerable.SingleOrDefault(value => ReferenceEquals(value.Blueprint, blueprint));
            result["ability"] = CavalierPlanTrace.Of(blueprint);
            result["held"] = ability != null;
            if (ability != null)
            {
                result["was"] = ability.IsOn;
                // The action bar's own click does exactly this (MechanicActionBarSlotActivableAbility.OnClick).
                ability.IsOn = on;
                yield return refuse ? PlanFrames(30) : PlanWait(() => ability.IsOn == on && ability.IsRunning == on, 10, "the toggle");
            }
            PlanVerdict(ability != null && ability.IsOn == on && ability.IsRunning == on, refuse, result, "The toggle");
        }

        private static AbilityData PlanAbility(UnitEntityData actor, BlueprintAbility blueprint)
        {
            var own = actor.Descriptor.Abilities.GetAbility(blueprint)?.Data;
            var parent = own == null && blueprint.Parent != null ? actor.Descriptor.Abilities.GetAbility(blueprint.Parent)?.Data : null;
            return parent == null ? own : new AbilityData(parent, blueprint);
        }

        private static JArray PlanTargets(AbilityData data, IEnumerable<UnitEntityData> units, Func<UnitEntityData, string> name) =>
            new JArray(units.Select(unit => (object)new JArray(name(unit), data?.IsAvailable == true, data?.CanTarget(new TargetWrapper(unit)) == true)).ToArray());

        private PlanStart planStart;

        private IEnumerator PlanCast(UnitEntityData actor, BlueprintAbility blueprint, UnitEntityData target, bool refuse, JObject result, bool stockCharge = false, string opens = null)
        {
            result["ability"] = CavalierPlanTrace.Of(blueprint);
            var data = PlanAbility(actor, blueprint);
            result["held"] = data != null;
            // Why it can or cannot be used, before anything is ordered: the caster's own conditions and the ability's pool.
            var pool = blueprint.GetComponent<AbilityResourceLogic>();
            result["checks"] = blueprint.CasterCheckers.All(check => check.CorrectCaster(actor));
            result["pool"] = pool == null ? null : new JArray(CavalierPlanTrace.Of(pool.RequiredResource), actor.Descriptor.Resources.GetResourceAmount(pool.RequiredResource), pool.Amount);
            result["available"] = data?.IsAvailableForCast;
            UnitUseAbility command = null;
            // The action bar offers no unavailable ability.
            if (data != null && (!refuse || data.IsAvailable))
            {
                var action = data.RuntimeActionType;
                if (!refuse) yield return PlanReady(actor, false, action == UnitCommand.CommandType.Swift);
                result["action"] = action.ToString();
                result["visible"] = data.IsVisible();
                result["available"] = data.IsAvailableForCast;
                result["canTarget"] = data.CanTarget(new TargetWrapper(target));
                // Whom an effect around the caster can reach: distance and sight by the native test, size, side and consciousness.
                result["field"] = new JArray(planUnits.Values.Where(unit => unit.IsInState).Select(unit => (object)new JArray(PlanName(unit), unit.DistanceTo(actor.Position), unit.View.Corpulence, unit.IsUnitInRange(actor.Position, 1000f, true),
                    unit == actor || actor.IsAlly(unit), unit.Descriptor.State.IsConscious)).ToArray());
                // The action bar runs an ability of the caster's own at once, mounted or not.
                if (PlanMountOf(actor) == null || data.TargetAnchor == AbilityTargetAnchor.Owner)
                {
                    command = new UnitUseAbility(data, new TargetWrapper(target));
                    if (!stockCharge) { actor.Commands.Run(command); PlanOwnPath(command, result); }
                    else
                    {
                        planTrace.ArmStockCharge(actor, target, command);
                        planStart = new PlanStart(actor, result);
                        try
                        {
                            if (opens != null) yield return PlanOpen(opens, new[] { actor, target }, result);
                            planStart.Mark("click");
                            actor.Commands.Run(command);
                        }
                        finally { if (opens == "paused") { EndHeldPause(); planStart.Mark("resume"); } }
                    }
                }
                else
                {
                    // A mounted rider casts as the player does: select, choose the ability, click the target.
                    SelectionManager.Instance.SelectUnit(actor.View, true, true, false);
                    nativeControls.Update();
                    var handler = Game.Instance.SelectedAbilityHandler;
                    handler.SetAbility(data);
                    try { result["clicked"] = handler.OnClick(target.View.gameObject, target.Position, 0, false, false); }
                    finally { handler.DropAbility(); }
                    command = actor.Commands.Raw.Concat(actor.Commands.Queue).OfType<UnitUseAbility>().SingleOrDefault(c => ReferenceEquals(c.Spell?.Blueprint, blueprint) && !c.IsFinished);
                }
            }
            if (command != null)
            {
                result["command"] = CavalierPlanTrace.Id(command);
                var join = PlanJoin(stockCharge ? opens : null, actor, target, () => command);
                yield return PlanWait(() =>
                {
                    if (stockCharge) planStart.Sample(command);
                    return join() && command.IsFinished && actor.Commands.Empty;
                }, 30, "the cast");
                result["result"] = command.Result.ToString();
                PlanSettleOrder(actor, result);
            }
            // A refused turn-based command also ends acted; only a native act event proves the cast.
            PlanVerdict(PlanCastDone(command), refuse, result, "The cast");
        }

        private bool PlanCastDone(UnitUseAbility command) => command != null && command.Result == UnitCommand.ResultType.Success && PlanActs(command) == 1;

        // Genuine acts that did not fail. An ability that engages (the stock charge) acts without a result yet and ends later in its success; a
        // command that native only forces to its end never acts here.
        private int PlanActs(UnitCommand command) => planTrace.Events.Count(row => (string)row["k"] == "command" && (string)row["phase"] == "act" && (string)row["result"] != "Fail" && (string)row["result"] != "Interrupt" && (int)row["command"] == CavalierPlanTrace.Id(command));

        private int PlanAttacks(UnitEntityData actor, UnitEntityData target, int since, bool? charge, bool ordinaryOnly = false) =>
            planTrace.Events.Skip(since).Count(row => (string)row["k"] == "attack" &&
                (string)row["by"] == PlanName(actor) && (string)row["to"] == PlanName(target) &&
                (charge == null || (bool)row["charge"] == charge) && (!ordinaryOnly || !(bool)row["opportunity"]));

        // also: a second unit on foot that gets the same order in the same frame. hold: a mounted pair's maintained order is left running for
        // the steps until a stop.
        private IEnumerator PlanAttack(UnitEntityData actor, UnitEntityData target, bool full, bool opportunity, UnitEntityData also, bool hold, bool refuse, JObject result)
        {
            var mount = PlanMountOf(actor);
            // The observed crowd controls attack from the saddle only.
            var name = mount == null ? null : (string)planDocument["name"];
            var crowd = name == "crowded-tb" || name == "crowded-rt" || name == "ordinary-tb" || name == "ordinary-rt" || name == "reach-tb" || name == "reach-rt";
            var since = planTrace.Events.Count;
            if (opportunity)
            {
                yield return PlanWait(() => actor.CombatState.IsEngage(target) && actor.Commands.Empty, 20, "the threatened target");
                result["reactions"] = actor.CombatState.AttackOfOpportunityCount;
                if (planTrace.AskOpportunity(actor, target))
                {
                    yield return PlanWait(() => planTrace.PlanAttacks != 0 && actor.Commands.Empty, 20, "the opportunity attack");
                }
            }
            else if (mount != null)
            {
                // One ordinary hostile click owns the maintained order of rider and mount; it is stopped after the rider's own attack.
                var pair = relationship.World.ForActor(actor).Combat;
                yield return PlanReady(actor, full);
                SelectionManager.Instance.SelectUnit(actor.View, true, true, false);
                var accepted = pair.StockAttackIntentStartCount + 1;
                planTrace.ArmAttack(actor, target, () => pair.StockAttackIntentStartCount == accepted && !pair.StockIntentIsAutomatic &&
                    ReferenceEquals(pair.CurrentStockIntentTarget, target) ? pair.CurrentPairCommand : null);
                var samples = crowd ? new JArray() : null;
                var origin = mount.Position;
                var victim = target.Position;
                var edge = name == "horse-rear" || name == "horse-rear-large" || name == "mammoth-rear-large" ? new JObject { ["before"] = PlanEdge(actor, mount, target), ["gates"] = new JArray() } : null;
                if (edge != null) result["edge"] = edge;
                var previousTarget = MountedPairSingleAttack.ObservedTarget;
                bool displaced = false, released = false;
                MountedPairAttackCommand observed = null;
                UnitMoveTo carrier = null;
                UnitMoveTo lastCarrier = null;
                var riderDispatches = pair.StockAttackRiderDispatchCount;
                var mountDispatches = pair.StockAttackMountDispatchCount;
                // Keep current/partner step counters attached to the same actors as Move.
                JArray Movement()
                {
                    var current = Game.Instance.TurnBasedCombatController.CurrentTurn;
                    var partner = pair.PairedPartnerContext;
                    var r = current?.Unit == actor ? current : partner;
                    var h = current?.Unit == mount ? current : partner;
                    return new JArray(actor.CombatState.Cooldown.MoveAction, mount.CombatState.Cooldown.MoveAction,
                        r?.Unit == actor ? r.MetersMovedByFiveFootStep : (float?)null,
                        h?.Unit == mount ? h.MetersMovedByFiveFootStep : (float?)null);
                }
                // Cooldowns and five-foot steps of both: the Horse spends its step through a context of its own.
                if (edge != null) edge["before"]["movement"] = Movement();
                UnitCommand previousSlot = null;
                bool slotLive = false;
                Vector3? stopped = null;
                // The attack and step mode of the turn at the click. No enemy is hovered here, so it is the turn's first mode, one attack and no
                // step, unless the real pointer rests on one: then native has chosen for that enemy.
                var own = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
                if (!crowd && own != null) result["mode"] = new JArray(own.EnabledFullAttack, own.EnabledFiveFootStep);
                try
                {
                    using (var input = new NativeOrdinaryAttackInput(target))
                    {
                        if (crowd)
                        {
                            result["samples"] = samples;
                            result["assignedTarget"] = target.UniqueId;
                            result["bodies"] = new JArray(actor.View.Corpulence, mount.View.Corpulence, target.View.Corpulence);
                            var turn = Game.Instance.TurnBasedCombatController.CurrentTurn;
                            if (turn != null)
                            {
                                result["preview"] = NativeOrdinaryAttackTrace.CapturePreview(turn, input);
                                result["predictionRadius"] = turn.ActionsStates.ApproachRadius;
                                result["step"] = turn.EnabledFiveFootStep;
                                result["full"] = turn.EnabledFullAttack;
                            }
                            origin = mount.Position;
                            victim = target.Position;
                            result["dispatchFrame"] = planTrace.Frame;
                            result["movementBefore"] = Movement();
                            result["turnBased"] = turn != null;
                            result["beforeClick"] = new JObject
                            {
                                ["horse"] = StrikeXYZ(origin), ["target"] = StrikeXYZ(victim), ["rider"] = StrikeXYZ(actor.Position),
                                ["eye"] = StrikeXYZ(actor.EyePosition), ["heading"] = mount.Orientation,
                                ["visible"] = actor.IsUnitInRange(victim, 1000f, true)
                            };
                            MountedPairSingleAttack.ObservedTarget = target.UniqueId;
                        }
                        var issued = pair.StockAttackIntentStartCount;
                        var participant = crowd ? relationship.World.UnifiedTurn.Find(actor) : null;
                        var overrides = participant?.AdmittedAttackClickCount;
                        result["clicked"] = input.Click();
                        if (crowd)
                        {
                            result["overrides"] = participant?.AdmittedAttackClickCount - overrides;
                            if (participant?.AdmittedAttackClickCount > overrides)
                                result["overrideReason"] = participant.LastAttackClickDecision;
                            result["inputKind"] = "assigned";
                            result["ignored"] = input.Ignored;
                            result["handler"] = input.Handler;
                            result["routed"] = pair.CurrentStockIntentTarget?.UniqueId;
                            result["observation"] = pair.LastStockAttackObservation;
                            result["intentStartsAtClick"] = pair.StockAttackIntentStartCount - issued;
                            result["intentsBefore"] = issued;
                        }
                    }
                    yield return PlanWait(() =>
                    {
                        if (edge != null && ((JArray)edge["gates"]).Count < 64)
                        {
                            var gate = pair.CurrentPairCommand == null ? "no order" : pair.CurrentPairCommand.LastNativeAdmissionState.ToString();
                            if ((string)(((JArray)edge["gates"]).Last as JObject)?["gate"] != gate)
                                ((JArray)edge["gates"]).Add(new JObject { ["gate"] = gate, ["frame"] = Time.frameCount, ["moved"] = BannerDistance(origin, mount.Position), ["heading"] = mount.Orientation });
                        }
                        // A reaction against this enemy can precede the ordered swing.
                        // Do not send Stop on the reaction and interrupt the paid order.
                        // The crowd plans count every ordinary swing at the target; the others only their own order's.
                        bool done = (crowd ? PlanAttacks(actor, target, since, false, ordinaryOnly: true) : planTrace.PlanAttacks) != 0 ||
                            !pair.HasStockAttackIntent && actor.Commands.Empty;
                        if (!crowd) return done;
                        var command = pair.CurrentPairCommand;
                        var move = command?.DelegatedMove;
                        var slot = mount.Commands.GetCommand(UnitCommand.CommandType.Move);
                        var live = slot != null && !slot.IsFinished;
                        var first = command?.FirstGate;
                        var captureGate = first != null && result["weaponGate"] == null;
                        var moved = BannerDistance(origin, mount.Position) > .05f;
                        var release = command?.StrikeReleased == true;
                        // Keep transitions after the dense window. An overflow is a failed observation.
                        var transition = command != observed || carrier != move || slot != previousSlot || slotLive != live ||
                            captureGate || (!displaced && moved) || (!released && release);
                        if (!displaced && BannerDistance(mount.Position, victim) < BannerDistance(origin, victim) - .001f)
                            result["inwardFirst"] = true;
                        if (move != null) lastCarrier = move;
                        var terminal = CrowdedMoveEnd.Capture(CavalierPlanTrace.Id(lastCarrier),
                            lastCarrier?.IsFinished == true, lastCarrier?.Result.ToString(), command?.StoppedInRange(lastCarrier) == true);
                        if (terminal != null && !stopped.HasValue) { stopped = mount.Position; transition = true; }
                        if (stopped.HasValue && Vector3.Distance(mount.Position, stopped.Value) > .01f)
                            result["unownedTravel"] = true;
                        if (Vector3.Distance(victim, target.Position) > .01f)
                            result["targetMoved"] = true;
                        if (samples.Count < 96 || transition || done)
                        {
                            if (samples.Count >= 128) throw new InvalidOperationException("Crowded trajectory transition overflow");
                            samples.Add(new JObject
                            {
                                ["frame"] = planTrace.Frame, ["order"] = CavalierPlanTrace.Id(command), ["move"] = CavalierPlanTrace.Id(move),
                                ["rider"] = StrikeXYZ(actor.Position), ["eye"] = StrikeXYZ(actor.EyePosition), ["horse"] = StrikeXYZ(mount.Position),
                                ["heading"] = mount.Orientation, ["target"] = StrikeXYZ(target.Position),
                                ["destination"] = move == null ? null : StrikeXYZ(move.ApproachPoint),
                                ["slot"] = CavalierPlanTrace.Id(slot), ["live"] = live,
                                ["end"] = terminal,
                                ["movement"] = Movement(),
                                ["debt"] = new JArray(actor.CombatState.Cooldown.StandardAction, actor.CombatState.Cooldown.MoveAction,
                                    mount.CombatState.Cooldown.StandardAction, mount.CombatState.Cooldown.MoveAction),
                                ["exact"] = command != null && command.Target == target && command.ActionActor == actor && command.Mount == mount,
                                ["started"] = command?.IsStarted, ["radius"] = command?.ApproachRadius, ["pairRadius"] = command?.PairApproachRadius,
                                ["gate"] = command?.LastNativeAdmissionState.ToString(), ["release"] = release
                            });
                            result["intentStarts"] = pair.StockAttackIntentStartCount - (long)result["intentsBefore"];
                            result["riderDispatches"] = pair.StockAttackRiderDispatchCount - riderDispatches;
                            result["mountDispatches"] = pair.StockAttackMountDispatchCount - mountDispatches;
                            result["cause"] = command?.ObservedEndCause.ToString();
                            result["proof"] = pair.LastClickProofDisposition;
                            result["route"] = pair.LastRouteRevalidation;
                            result["firstTick"] = pair.LastFirstTickDecision;
                        }
                        JObject Gate(MountedPairSingleAttack.GateSample firstGate) => new JObject
                            {
                                ["order"] = CavalierPlanTrace.Id(command), ["frame"] = firstGate.Frame, ["release"] = firstGate.Release,
                                ["rider"] = StrikeXYZ(firstGate.Rider), ["eye"] = StrikeXYZ(firstGate.Eye), ["horse"] = StrikeXYZ(firstGate.Horse),
                                ["target"] = StrikeXYZ(firstGate.Target), ["point"] = StrikeXYZ(firstGate.Point), ["radius"] = firstGate.Radius,
                                ["weapon"] = firstGate.Weapon, ["minimum"] = firstGate.Minimum, ["adapter"] = firstGate.Decision,
                                ["directSight"] = firstGate.DirectSight,
                                ["inRange"] = firstGate.InRange, ["shifted"] = firstGate.Shifted, ["state"] = firstGate.State.ToString()
                            };
                        if (captureGate) result["weaponGate"] = Gate(first);
                        if (release && !released && command.StrikeGate != null) result["strikeGate"] = Gate(command.StrikeGate);
                        previousSlot = slot;
                        slotLive = live;
                        observed = command;
                        carrier = move;
                        displaced |= moved;
                        released |= release;
                        return done;
                    }, 30, "the mounted attack");
                }
                finally
                {
                    if (crowd) MountedPairSingleAttack.ObservedTarget = previousTarget;
                    if (edge != null) { edge["after"] = PlanEdge(actor, mount, target); edge["after"]["movement"] = Movement(); }
                }
                if (!hold && (crowd || planTrace.PlanAttacks != 0)) yield return PlanStop(actor, result);
            }
            else
            {
                var actors = also == null ? new[] { actor } : new[] { actor, also };
                foreach (var one in actors) yield return PlanReady(one, full);
                // An animal's own weapons at this very order: a mod may give or take one between two steps.
                if (actor.Descriptor.IsPet) result["weapons"] = PlanNaturalWeapons(actor);
                var commands = actors.Select(_ => new UnitAttack(target) { CreatedByPlayer = true, IsSingleAttack = !full }).ToArray();
                result["command"] = CavalierPlanTrace.Id(commands[0]);
                for (var i = 0; i < actors.Length; i++)
                {
                    var command = commands[i];
                    planTrace.ArmAttack(actors[i], target, () => command);
                    actors[i].Commands.Run(command);
                    PlanOwnPath(command, result);
                }
                yield return PlanWait(() => commands.All(one => one.IsFinished) && actors.All(one => one.Commands.Empty), 30, "the attack");
                result["result"] = commands[0].Result.ToString();
                foreach (var one in actors) PlanSettleOrder(one, result);
            }
            result["attacks"] = !crowd ? planTrace.PlanAttacks : mount != null && !opportunity
                ? PlanAttacks(actor, target, since, false, ordinaryOnly: true)
                : PlanAttacks(actor, target, since, null);
            PlanVerdict((int)result["attacks"] != 0, refuse, result, "The attack");
        }

        // An order given without the pointer follows, in turn-based combat, the preview the game holds for the unit whose turn it is, and that
        // preview can lead to wherever the real mouse cursor lies. The order therefore gets the route of the game's own search to its own target,
        // as the preview of a player who points at that target has it. What the preview held is recorded; no complete route in reach is a failure.
        private static void PlanOwnPath(UnitCommand command, JObject result)
        {
            var actor = command.Executor;
            if (actor?.View == null || !actor.IsInCombat || !CombatController.IsInTurnBasedCombat() || command.IsFinished || !command.ShouldUnitApproach) return;
            var goal = command.ApproachPoint;
            var preview = PathVisualizer.Instance?.CurrentPathForUnit(actor.View)?.vectorPath;
            var row = new JObject
            {
                ["from"] = StrikeXYZ(actor.Position), ["to"] = StrikeXYZ(goal), ["radius"] = command.ApproachRadius,
                ["previewPoints"] = preview?.Count,
                ["previewShort"] = preview == null || preview.Count == 0 ? (float?)null : GeometryUtils.MechanicsDistance(preview[preview.Count - 1], goal)
            };
            result["approach"] = row;
            var path = actor.View.AgentASP.FindPath(goal, ignored => { }, command.ApproachRadius, command.NeedLoS, command.GetTargetLOSObjectId());
            if (path != null) AstarPath.WaitForPath(path);
            var points = path == null || path.error || path.vectorPath == null ? new List<Vector3>() : new List<Vector3>(path.vectorPath);
            row["state"] = path?.CompleteState.ToString();
            row["points"] = points.Count;
            row["metres"] = points.Skip(1).Select((point, index) => BannerDistance(points[index], point)).Sum();
            if (points.Count != 0) row["short"] = GeometryUtils.MechanicsDistance(points[points.Count - 1], goal);
            if (points.Count == 0 || path.CompleteState != PathCompleteState.Complete || (float)row["short"] > command.ApproachRadius)
            {
                command.Interrupt();
                throw new InvalidOperationException("The game finds no way on foot to the target: " + row.ToString(Newtonsoft.Json.Formatting.None));
            }
            command.ForcedPath = new Pathfinding.ForcedPath(points);
        }

        // The player's Stop for a mounted pair's maintained order.
        private IEnumerator PlanStop(UnitEntityData actor, JObject result)
        {
            var mount = PlanMountOf(actor);
            var pair = relationship.World.ForActor(actor).Combat;
            SelectionManager.Instance.SelectUnit(actor.View, true, true, false);
            SelectionManager.Instance.Stop();
            yield return PlanWait(() => !pair.HasStockAttackIntent && pair.CurrentPairCommand == null && PlanQuiet(actor) && PlanQuiet(mount), 20, "the stopped order");
            result["stopped"] = true;
        }

        // From the order of a charge to the first movement, by the frame, the real clock and the game's own.
        private sealed class PlanStart
        {
            private readonly UnitEntityData mover;
            private readonly JObject into = new JObject();
            private Vector3 from;

            internal PlanStart(UnitEntityData mover, JObject result) { this.mover = mover; result["start"] = into; }

            internal void Mark(string what)
            {
                if (into[what] != null) return;
                if (what == "click" || what == "resume") from = mover.Position;
                into[what] = new JArray(Time.frameCount, Math.Round((double)Time.realtimeSinceStartup, 4), CavalierPlanTrace.Now);
            }

            internal void Sample(UnitCommand order)
            {
                if (order?.IsStarted == true) Mark("order");
                if (mover.IsInCombat) Mark("combat");
                if (into["move"] != null || BannerDistance(from, mover.Position) <= 0.01f) return;
                into["initiative"] = !mover.IsInCombat || mover.CombatState.CanActInCombat;
                Mark("move");
            }
        }

        // A charge ordered outside combat, with the game running or paused.
        private IEnumerator PlanOpen(string opening, UnitEntityData[] units, JObject result)
        {
            var game = Game.Instance;
            if (opening == "paused")
            {
                tacticianHoldPause = true;
                game.IsPaused = true;
                yield return PlanWait(() => game.IsPaused, 5, "opening pause");
            }
            result["opening"] = !game.Player.IsInCombat && units.All(unit => !unit.IsInCombat);
            result["pausedInput"] = game.IsPaused;
            if (!(bool)result["opening"] || game.IsPaused != (opening == "paused"))
                throw new InvalidOperationException("Opening charge fixture entered combat or changed pause before input");
        }

        // The fight begins once the order has begun, as when the charged foe notices the charge.
        private Func<bool> PlanJoin(string opening, UnitEntityData actor, UnitEntityData target, Func<UnitCommand> order)
        {
            var due = opening != null;
            return () =>
            {
                if (!due || order()?.IsStarted != true) return !due;
                due = false;
                if (!fixtureTargets.QueueBidirectionalCombatMemory(actor, target)) throw new InvalidOperationException("The opening hostile's combat memory was refused");
                return true;
            };
        }

        // "during": "stop-then-move". Once the mount has carried the charge a metre the player's Stop is pressed, and when the ride is seen to go on in
        // two later frames one ground order is clicked, back to where the ride began. What the pair does with the two is recorded, not judged.
        // "during": "use". After the same metre a bag on the lane is clicked instead, once, and nothing else.
        private sealed class PlanRideOrders
        {
            private readonly MountedCombatController pair;
            private readonly UnitEntityData rider, mount;
            private readonly Vector3 from;
            private readonly JObject into = new JObject();
            private readonly JArray ride = new JArray();
            private readonly List<UnitMoveTo> moves = new List<UnitMoveTo>();
            private readonly PlanBag bag;
            private JObject click;
            private int stopped, waited;

            internal PlanRideOrders(MountedCombatController pair, UnitEntityData rider, UnitEntityData mount, JObject result, PlanBag bag)
            {
                this.bag = bag;
                this.pair = pair;
                this.rider = rider;
                this.mount = mount;
                from = mount.Position;
                into["from"] = StrikeXYZ(from);
                if (bag == null) into["ride"] = ride;
                else into["uses"] = bag.Uses;
                result["during"] = into;
            }

            private float Away => BannerDistance(from, mount.Position);
            private bool UnderWay(MountedPairAttackCommand order) => order != null && !order.IsFinished && pair.ChargeUnderWay && ReferenceEquals(pair.OwnedChargeCommand, order);
            private bool Moving => mount.View.AgentASP.IsReallyMoving;
            private bool Idle => rider.Commands.Empty && mount.Commands.Empty && !pair.HasActiveCommand;

            internal bool Given => into["given"] != null;
            // Without the click the charge ended before it, and the verdict names that.
            internal bool Done => click == null ? !pair.ChargeUnderWay && Idle : bag != null ? Given && bag.Uses.Count != 0 && Idle : Given && moves.Count != 0 && moves.All(move => move.IsFinished) && Idle;

            private void Select() => SelectionManager.Instance.SelectUnit(rider.View, true, true, false);

            // Every walk of the pair that is not the charge's own.
            private void See(MountedPairAttackCommand order)
            {
                foreach (var container in new[] { rider.Commands, mount.Commands })
                    foreach (var move in container.Raw.Concat(container.Queue).OfType<UnitMoveTo>())
                        if (!move.IsFinished && order?.OwnsChargeCarrier(move) != true && !moves.Contains(move)) moves.Add(move);
            }

            // Once a frame.
            internal void Sample(MountedPairAttackCommand order)
            {
                var frame = Time.frameCount;
                var under = UnderWay(order);
                bag?.CloseWindow();
                if (bag != null && click == null)
                {
                    if (!under || order.LastAttackRule != null || !mount.View.AgentASP.IsCharging || !Moving || Away < 1f) return;
                    click = new JObject { ["frame"] = frame, ["order"] = CavalierPlanTrace.Id(order), ["ridden"] = Away, ["charging"] = true, ["moving"] = true };
                    into["click"] = click;
                    Select();
                    click["clicked"] = bag.Click();
                    click["waits"] = pair.HasHeldChargeOrder;
                    click["feedback"] = pair.LastFeedback;
                    click["underWay"] = UnderWay(order);
                    click["struck"] = order.LastAttackRule != null;
                    click["uses"] = bag.Uses.Count;
                    return;
                }
                if (bag == null && into["stop"] == null)
                {
                    if (!under || order.LastAttackRule != null || !mount.View.AgentASP.IsCharging || !Moving || Away < 1f) return;
                    var stop = new JObject { ["frame"] = frame, ["order"] = CavalierPlanTrace.Id(order), ["ridden"] = Away, ["charging"] = true, ["moving"] = true };
                    into["stop"] = stop;
                    stopped = frame;
                    Select();
                    SelectionManager.Instance.Stop();
                    stop["underWay"] = UnderWay(order);
                    return;
                }
                if (click == null)
                {
                    if (frame <= stopped || !under || order.LastAttackRule != null) return;
                    ride.Add(new JArray(frame, Away, Moving));
                    if (ride.Count < 2 || !Moving) return;
                    click = new JObject { ["frame"] = frame, ["goal"] = StrikeXYZ(from), ["order"] = CavalierPlanTrace.Id(order), ["ridden"] = Away };
                    into["click"] = click;
                    Select();
                    ClickGroundHandler.MoveSelectedUnitsToPoint(from, false);
                    click["waits"] = pair.HasHeldChargeOrder;
                    click["feedback"] = pair.LastFeedback;
                    click["underWay"] = UnderWay(order);
                    click["struck"] = order.LastAttackRule != null;
                    See(order);
                    click["moves"] = moves.Count;
                    return;
                }
                See(order);
                if (Given) return;
                if (pair.HasHeldChargeOrder)
                {
                    into["waited"] = ++waited;
                    // Not one walk before the order that waits is given.
                    into["early"] = bag?.Uses.Count ?? moves.Count;
                    return;
                }
                var beside = pair.ChargeMountStrike;
                into["given"] = new JObject { ["frame"] = frame, ["underWay"] = under, ["finished"] = order.IsFinished, ["struck"] = order.LastAttackRule != null,
                    ["mountStriking"] = beside != null && !beside.IsFinished, ["gap"] = Away };
            }

            internal void Settle() => into["settled"] = bag != null ? new JObject { ["frame"] = Time.frameCount, ["owned"] = pair.HasChargeOwnership, ["waits"] = pair.HasHeldChargeOrder,
                ["uses"] = bag.Uses.Count, ["shown"] = bag.Shown, ["idle"] = Idle } : new JObject { ["frame"] = Time.frameCount, ["gap"] = Away, ["owned"] = pair.HasChargeOwnership, ["waits"] = pair.HasHeldChargeOrder,
                ["moves"] = new JArray(moves.Select(move => new JObject { ["command"] = CavalierPlanTrace.Id(move), ["unit"] = move.Executor?.UniqueId,
                    ["off"] = BannerDistance(from, move.Target), ["result"] = move.Result.ToString() })) };
        }

        // "meanwhile": one change in the middle of a mounted charge, in the frame that sees the named swing of rider or mount delivered. "kill" is the
        // charged foe's death, "give" and "take" the mount's Pounce, "stop" the player's Stop, "opportunity" one native reaction of the mount against the
        // unit. What was done and when is recorded; without a record it never happened, and the reader refuses the step.
        private const string PlanPounceFeature = "1a8149c09e0bdfc48a305ee6ac3729a8";
        private sealed class PlanMeanwhile
        {
            private readonly Func<int> swings;
            private readonly Func<JObject> act;
            private readonly int after;
            private readonly JObject result;
            internal PlanMeanwhile(int after, Func<int> swings, Func<JObject> act, JObject result) { this.after = after; this.swings = swings; this.act = act; this.result = result; }

            internal void Sample()
            {
                if (result["meanwhile"] != null) return;
                var seen = swings();
                if (seen < after) return;
                // Written before the change, so that an exception in it cannot repeat it.
                var row = new JObject { ["seen"] = seen };
                result["meanwhile"] = row;
                row.Merge(act());
            }
        }

        // Which living hostiles of the plan the standing mount reaches with its own weapon, by the native bodies: name, conscious, distance, reach.
        // The ordinary reach: the charge's 5 cm belong to its own strike at the charged enemy.
        private JArray PlanReached(UnitEntityData mount) => new JArray(planTrace.Hostiles(mount).Select(foe => (object)new JArray(PlanName(foe),
            foe.Descriptor.State.IsConscious && foe.HPLeft > 0, GeometryUtils.MechanicsDistance(mount.Position, foe.Position), PlanMountReach(mount, foe))).ToArray());

        private static float PlanMountReach(UnitEntityData mount, UnitEntityData foe) =>
            mount.View.Corpulence + foe.View.Corpulence + (mount.GetFirstWeapon()?.AttackRange.Meters ?? 0f);

        private PlanMeanwhile PlanDuringStrikes(JObject what, UnitEntityData rider, UnitEntityData mount, int since, JObject result)
        {
            if (what == null) return null;
            var by = (string)what["after"];
            var unit = what["unit"] == null ? null : PlanUnit(what["unit"]);
            return new PlanMeanwhile((int)what["swings"], () => planTrace.Events.Skip(since).Count(row => (string)row["k"] == "attack" && (string)row["by"] == by && !(bool)row["opportunity"]), () =>
            {
                var row = new JObject { ["event"] = planTrace.Events.Count, ["f"] = planTrace.Frame, ["t"] = CavalierPlanTrace.Now,
                    ["mountIdle"] = mount.Commands.Empty, ["mountStandard"] = mount.CombatState.Cooldown.StandardAction, ["others"] = PlanReached(mount) };
                switch ((string)what["do"])
                {
                    case "kill": unit.Descriptor.State.ForceKill = true; row["done"] = true; break;
                    case "give": unit.Descriptor.AddFact(PlanBlueprint<BlueprintUnitFact>(PlanPounceFeature)); row["done"] = (bool)unit.Descriptor.State.Features.Pounce; break;
                    case "take": unit.Descriptor.RemoveFact(PlanBlueprint<BlueprintUnitFact>(PlanPounceFeature)); row["done"] = !(bool)unit.Descriptor.State.Features.Pounce; break;
                    case "stop": SelectionManager.Instance.SelectUnit(rider.View, true, true, false); SelectionManager.Instance.Stop(); row["done"] = true; break;
                    case "opportunity": row["command"] = planTrace.AskAside(mount, unit); row["done"] = row["command"].Type == JTokenType.Integer; break;
                    default: throw new InvalidOperationException("Unknown change during a charge");
                }
                return row;
            }, result);
        }

        // The mounted pair's own charge, or the stock charge of a unit on foot. A hostile the charge policy refuses is moved along the
        // arena's lane to the first accepted distance (recorded); the pair itself is never moved.
        private bool OpeningChargePlan => (string)planDocument["name"] == "opening-rt" ||
            (string)planDocument["name"] == "opening-paused";

        private IEnumerator PlanCharge(UnitEntityData actor, UnitEntityData target, bool refuse, JObject result, string opens, string during, PlanBag bag, JObject meanwhile = null)
        {
            yield return PlanReady(actor, true);
            var since = planTrace.Events.Count;
            result["mounted"] = PlanMounted(actor);
            // The animal's own weapons at this very order, its own charge or its part in its rider's.
            var animal = actor.Descriptor.IsPet ? actor : PlanMountOf(actor);
            if (animal != null) result["weapons"] = PlanNaturalWeapons(animal);
            if (during != null && (during != (bag == null ? "stop-then-move" : "use") || refuse || !(bool)result["mounted"])) throw new InvalidOperationException("Only a delivered mounted charge has orders during its ride");
            if (!(bool)result["mounted"])
            {
                yield return PlanCast(actor, PlanBlueprint<BlueprintAbility>(MountedChargeSafetyPolicy.ChargeBlueprintId), target, refuse, result, true, opens);
                // The engine queues the charge's attack as a command of its own when the cast has ended.
                if (!refuse) yield return PlanWait(() => { planStart.Sample(null); return planTrace.PlanAttacks != 0 && PlanQuiet(actor); }, 20, "the charge's attack");
                // The native charge may end in an ordinary attack after a failed approach: only its own charged strike counts.
                result["attacks"] = planTrace.PlanAttacks;
                PlanVerdict((int)result["attacks"] != 0, refuse, result, "The charge");
                yield break;
            }
            var mount = PlanMountOf(actor);
            result["mountPounce"] = (bool)mount.Descriptor.State.Features.Pounce;
            var pair = relationship.World.ForActor(actor).Combat;
            var ready = pair.ObserveMountedChargeTarget(actor, target);
            if (!ready.IsAllowed && !refuse && planHome != null && !FlameBarrierPlan)
                foreach (var distance in new[] { 8.5f, 9f, 9.5f, 8f, 10f, 10.5f, 7.5f })
                {
                    target.Position = PlanLanePoint(distance);
                    ready = pair.ObserveMountedChargeTarget(actor, target);
                    result["injectedLane"] = distance;
                    if (ready.IsAllowed) break;
                }
            result["ability"] = CavalierPlanTrace.Of(nativeControls.MountedChargeAbility);
            result["policy"] = ready.Reason;
            // One refusal stands for the centre line and for the flanks: say which.
            if (!ready.IsAllowed && !refuse) result["line"] = new JObject { ["centre"] = ObstacleAnalyzer.TraceAlongNavmesh(mount.Position, target.Position) == target.Position,
                ["flanks"] = MountedChargeGeometry.FootprintClear(mount, actor, target), ["body"] = mount.View?.Corpulence };
            result["distance"] = BannerDistance(mount.Position, target.Position);
            result["range"] = MountedChargeGeometry.MaximumRange(mount);
            var admitted = pair.MountedChargeAdmittedCount;
            var opening = OpeningChargePlan;
            var pause = opening && (string)planDocument["name"] == "opening-paused";
            var clock = new PlanStart(mount, result);
            try
            {
                var game = Game.Instance;
                if (opens != null) yield return PlanOpen(opens, new[] { actor, mount, target }, result);
                if (pause)
                {
                    tacticianHoldPause = true;
                    game.IsPaused = true;
                    yield return PlanWait(() => game.IsPaused, 5, "opening pause");
                }
                if (opening)
                {
                    result["opening"] = !game.Player.IsInCombat && !actor.IsInCombat && !mount.IsInCombat && !target.IsInCombat;
                    result["pausedInput"] = game.IsPaused;
                    if (!(bool)result["opening"] || game.IsPaused != pause)
                        throw new InvalidOperationException("Opening charge fixture entered combat or changed pause before input");
                }
                if (FlameBarrierPlan)
                {
                    if (actor.Descriptor.Abilities.GetAbility(nativeControls.MountedChargeAbility)?.Data == null ||
                        game.SelectedAbilityHandler == null || target.View?.gameObject == null)
                        throw new InvalidOperationException("No native mounted charge input for the barrier control");
                    result["line"] = PlanBarrierTrace(actor, mount, target);
                }
                clock.Mark("click");
                result["clicked"] = Sprint5Fixture.Click(nativeControls, actor, nativeControls.MountedChargeAbility, target);
            }
            finally
            {
                Game.Instance.SelectedAbilityHandler?.DropAbility();
                if (pause || opens == "paused") { EndHeldPause(); clock.Mark("resume"); }
            }
            var shell = pair.OwnedChargeShell;
            MountedPairAttackCommand order = null;
            if (shell != null)
            {
                result["command"] = CavalierPlanTrace.Id(shell);
                planTrace.ArmAttack(actor, target, () => ReferenceEquals(pair.OwnedChargeShell, shell) ? pair.OwnedChargeCommand : null);
                // Beside the rider's strike, or after the charge when the mount could not strike then.
                planTrace.ArmFollowThrough(mount, () => pair.ChargeMountStrike ?? (pair.CurrentPairCommand?.ActionActor == mount ? pair.CurrentPairCommand : null));
                if (opening && !fixtureTargets.QueueBidirectionalCombatMemory(actor, target))
                    throw new InvalidOperationException("The opening hostile's combat memory was refused");
                var watch = new PlanChargeWatch(mount, result, () => Time.frameCount);
                var join = PlanJoin(opens, actor, target, () => shell);
                var change = PlanDuringStrikes(meanwhile, actor, mount, since, result);
                var riding = during == null ? null : new PlanRideOrders(pair, actor, mount, result, bag);
                // A strike of the mount is measured by its own command at the moment the game admits it; a bull rush may follow. The first distance of the
                // rider's strike stands beside it for information.
                float? struck = null, atRider = null;
                JObject carried = null;
                Action measure = () =>
                {
                    var own = pair.ChargeMountStrike ?? (pair.CurrentPairCommand?.ActionActor == mount ? pair.CurrentPairCommand : null);
                    if (own != null && own.MountChargeTarget == target && own.PairDistanceAtNativeStart > 0f) struck = own.PairDistanceAtNativeStart;
                    // An attack carried to another foe is an ordinary one, measured against that foe: from where the mount stood when the charged one fell.
                    if (carried == null && own != null && own.MountChargeTarget == null && own.PairDistanceAtNativeStart > 0f && own.Target != null && own.Target != target)
                        carried = new JObject { ["command"] = CavalierPlanTrace.Id(own), ["to"] = PlanName(own.Target), ["distance"] = own.PairDistanceAtNativeStart,
                            ["reach"] = PlanMountReach(mount, own.Target), ["admitted"] = own.PairApproachRadius, ["at"] = new JArray(mount.Position.x, mount.Position.z) };
                    if (atRider == null && pair.OwnedChargeCommand is MountedPairAttackCommand winding && winding.NativeSequenceStarted)
                        atRider = GeometryUtils.MechanicsDistance(mount.Position, target.Position);
                };
                yield return PlanWait(() =>
                {
                    clock.Sample(shell);
                    measure();
                    change?.Sample();
                    if (!join()) return false;
                    // The walk that waited is no part of the charge's run.
                    if (riding?.Given != true) watch.Sample(pair.HasChargeOwnership);
                    order = pair.OwnedChargeCommand ?? order;
                    riding?.Sample(order);
                    return shell.IsFinished && !pair.HasChargeOwnership && (order == null || order.IsFinished) && actor.Commands.Empty && mount.Commands.Empty;
                }, 40, "the mounted charge");
                result["order"] = CavalierPlanTrace.Id(order);
                result["result"] = order?.Result.ToString();
                result["sequence"] = order?.ChargeSequence;
                // The pair's next update hands the finished charge on to the mount. The step ends when its attack is over or was skipped:
                // an earlier end would leave that attack to the next step, or take it away with the hostile.
                // Without a strike of the mount the place where the charge ended decides, by the native bodies and its native weapon.
                var ended = GeometryUtils.MechanicsDistance(mount.Position, target.Position);
                var reach = PlanMountReach(mount, target) + MountedCombatSpatialPolicy.RangeTolerance;
                var stood = new JArray(mount.Position.x, mount.Position.z);
                yield return PlanWait(() => { measure(); change?.Sample(); riding?.Sample(order); return !pair.ChargeFollowThroughPending && actor.Commands.Empty && mount.Commands.Empty; }, 12, "the mount's attack after the charge");
                if (riding != null)
                {
                    yield return PlanWait(() => { riding.Sample(order); return riding.Done; }, 20, "the order that waited behind the charge");
                    // The product's ordinary pass, which sees the move end, comes after this one in the same update.
                    yield return PlanFrames(1);
                    riding.Settle();
                }
                var gap = struck ?? ended;
                result["follow"] = new JObject { ["strike"] = pair.LastChargeMountStrike, ["together"] = pair.LastChargeMountTogether, ["reason"] = pair.LastChargeMountReason,
                    ["distance"] = gap, ["measured"] = struck.HasValue ? "mount strike" : "charge end", ["atRider"] = atRider, ["reach"] = reach, ["within"] = gap <= reach, ["allowance"] = MountedCombatSpatialPolicy.RangeTolerance,
                    ["allowanceUsed"] = gap <= reach && gap > reach - MountedCombatSpatialPolicy.RangeTolerance, ["defense"] = PlanChargeDefense(actor, mount, target),
                    ["command"] = pair.LastChargeMountCommand == null ? null : (int?)CavalierPlanTrace.Id(pair.LastChargeMountCommand), ["stood"] = stood, ["carried"] = carried, ["others"] = PlanReached(mount) };
                PlanSettleOrder(actor, result);
            }
            result["admissions"] = pair.MountedChargeAdmittedCount - admitted;
            result["attacks"] = planTrace.PlanAttacks;
            PlanVerdict(order != null && order.IsActed && (int)result["admissions"] == 1 && PlanOneCharge(planTrace.Events.Skip(since), PlanName(actor), PlanName(target), (int)result["command"], (int)result["order"],
                actor.Descriptor.State.Features.Pounce), refuse, result, "The mounted charge");
        }

        // What the charge costs the mount in defense, as the game itself calculates it for an attack of the charged hostile on it, and whether the
        // rider's charge effect lasts at that moment. The sources of the combat maneuver defense come from the same native calculation.
        private static JObject PlanChargeDefense(UnitEntityData rider, UnitEntityData mount, UnitEntityData hostile)
        {
            var armor = Rulebook.Trigger(new RuleCalculateAC(hostile, mount, AttackType.Melee));
            var maneuver = Rulebook.Trigger(new RuleCalculateBaseCMD(mount));
            return new JObject { ["lasts"] = MountedChargeFixture.NativeBuffCount(rider) > 0, ["own"] = MountedChargeFixture.NativeBuffCount(mount), ["ac"] = armor.TargetAC,
                ["armor"] = CavalierPlanTrace.Sources(armor.BonusSources), ["maneuver"] = CavalierPlanTrace.Sources(maneuver.BonusSources) };
        }

        // What the trace must hold of one mounted charge: the rider's one ability act, the order's own, and at least one swing at the target, every one
        // of the rider's charged and by that order; more than one only by a rider with Pounce. The order started once, acted once for each swing and
        // ended once, in success. His opportunity attacks are not the charge's.
        private static bool PlanOneCharge(IEnumerable<JToken> rows, string rider, string target, int shell, int order, bool pounce)
        {
            var spent = rows.Where(row => (string)row["k"] == "command" && (string)row["phase"] == "act" && (string)row["unit"] == rider && (string)row["type"] == nameof(UnitUseAbility)).ToArray();
            var swings = rows.Where(row => (string)row["k"] == "attack" && (string)row["by"] == rider && !(bool)row["opportunity"]).ToArray();
            var ran = rows.Where(row => (string)row["k"] == "command" && (int)row["command"] == order).ToArray();
            int Phase(string phase) => ran.Count(row => (string)row["phase"] == phase);
            return spent.Length == 1 && (int)spent[0]["command"] == shell && (swings.Length == 1 || swings.Length > 1 && pounce) &&
                Phase("start") == 1 && Phase("act") == swings.Length && Phase("end") == 1 && (string)ran.Last()["phase"] == "end" && (string)ran.Last()["result"] == "Success" &&
                swings.All(row => (bool)row["charge"] && (string)row["to"] == target && (int)row["order"] == order);
        }

        // ---- time and turns

        private IEnumerator PlanSetMode(Game game, bool turns, JObject result)
        {
            // Each mode is the plan's own, whatever the installation prefers: the one before it is returned first, the last one at the finish.
            if (!PlanPeace(game)) throw new InvalidOperationException("The mode changes only out of combat");
            if (planMode != null) result["restored"] = PlanEndMode();
            planMode = new NativeModeTransitionProbe(turns);
            result["original"] = planMode.OriginalValue;
            planMode.DispatchTemporaryValueIfRequired();
            if (turns) planAutoEnd = new Phase3dHorseScenarioTranche.NativeAutomaticEndProbe(false);
            return PlanWait(() => planMode.TemporaryValueIsCurrent, 20, turns ? "turn-based mode" : "real-time mode");
        }

        // A scene in the pair's own turn takes everybody out of the fight and gives them back to their enemies: the game's own cutscene lock, which
        // starts and holds the Cutscene mode, without a cutscene asset. The lock is given back where a running scene's end takes effect, in front
        // of the game's next tick, so the game closes the old fight and starts the next one by itself. The game's own notices of both are recorded
        // with their frame and the number of plan frames before them. Each plan frame is one update of the mod, and each leaves a row.
        private sealed class SceneFights : Kingmaker.PubSubSystem.IPartyCombatHandler
        {
            private readonly Action<bool> seen;
            internal SceneFights(Action<bool> seen) { this.seen = seen; }
            public void HandlePartyCombatStateChanged(bool inCombat) => seen(inCombat);
        }

        private IEnumerator PlanScene(Game game, UnitEntityData actor, JObject result)
        {
            const Kingmaker.GameModes.GameModeType scene = Kingmaker.GameModes.GameModeType.Cutscene;
            var controller = game.TurnBasedCombatController;
            if (!PlanTurnOf(actor) || game.CurrentMode != Kingmaker.GameModes.GameModeType.Default || game.CutsceneLock) throw new InvalidOperationException("A scene needs the turn of " + PlanName(actor));
            var fighters = game.State.Units.Where(unit => unit.IsInCombat).ToArray();
            if (fighters.Any(unit => PlanName(unit) == null)) throw new InvalidOperationException("Foreign fighter");
            var old = controller.CurrentTurn;
            var began = controller.RoundStartTime;
            var rows = new JArray(); var notices = new JArray(); var updates = 0; var frames = 0;
            result["injected"] = true;
            result["fighters"] = new JArray(fighters.Select(PlanName).Cast<object>().ToArray());
            result["rows"] = rows;
            result["notices"] = notices;
            Action<string> row = what => rows.Add(new JObject { ["at"] = what, ["f"] = Time.frameCount, ["u"] = updates, ["mode"] = game.CurrentMode.ToString(), ["party"] = game.Player.IsInCombat,
                ["fight"] = controller.Initialized, ["round"] = controller.RoundNumber, ["turn"] = PlanName(controller.CurrentTurn?.Unit), ["oldTurn"] = old != null && ReferenceEquals(controller.CurrentTurn, old),
                ["fighting"] = fighters.Count(unit => unit.IsInCombat) });
            var locked = false;
            Action release = () => { if (locked) { locked = false; game.SetCutsceneLock(false); } };
            var fights = new SceneFights(inCombat => notices.Add(new JObject { ["party"] = inCombat, ["f"] = Time.frameCount, ["u"] = updates }));
            row("before");
            Kingmaker.PubSubSystem.EventBus.Subscribe(fights);
            try
            {
                locked = true;
                game.SetCutsceneLock(true);
                yield return PlanWait(() => { updates++; return game.CurrentMode == scene; }, 5, "the scene");
                foreach (var unit in fighters) unit.LeaveCombat();
                row("left");
                yield return PlanWait(() => { updates++; row("scene"); return ++frames > 5; }, 5, "the scene to go on");
                game.ScheduleAction(() => { if (PlayMayGoOn()) release(); });
                yield return PlanWait(() =>
                {
                    updates++;
                    if (rows.Count >= 1000) throw new InvalidOperationException("The next fight did not begin");
                    row(game.CurrentMode == scene ? "scene" : "after");
                    return game.CurrentMode != scene && game.Player.IsInCombat && controller.Initialized && fighters.All(unit => unit.IsInCombat);
                }, 10, "the next fight");
                result["another"] = controller.RoundStartTime != began;
            }
            finally
            {
                Kingmaker.PubSubSystem.EventBus.Unsubscribe(fights);
                if (locked) ReturnWhenClear("Scene", () =>
                {
                    release();
                    if (game.CutsceneLock || game.IsModeActive(scene)) coldFailures.Add("Scene: the game did not leave it at once");
                });
            }
        }

        // In Flame's opening wait the controller can already hold the rider's
        // first turn before its native start event. Wait for input on that turn
        // too, or the harness itself ends it. Later waits still require a new turn.
        private static bool PlanRequestedTurn(UnitEntityData actor, UnitEntityData active, bool alreadyCurrent, string name, JObject step)
        {
            return ReferenceEquals(active, actor) && (!alreadyCurrent ||
                (name == "flame-turns" && (string)step["id"] == "turn-one" && (string)step["unit"] == "rider") ||
                // The scene before it ends with the next fight, whose first turn may already stand.
                (name == "restart-tb" && (string)step["id"] == "turn-next" && (string)step["unit"] == "rider"));
        }

        private IEnumerator PlanNextTurn(Game game, UnitEntityData actor, double within, JObject result, JObject step)
        {
            var controller = game.TurnBasedCombatController;
            var current = controller.CurrentTurn;
            TurnController ended = null;
            var log = new JArray();
            result["ended"] = log;
            return PlanWait(() =>
            {
                var turn = controller.CurrentTurn;
                var unit = turn?.Unit;
                if (unit == null || !CombatController.IsInTurnBasedCombat()) return false;
                if (PlanRequestedTurn(actor, unit, ReferenceEquals(turn, current), (string)planDocument["name"], step))
                    return Chunk7NativeFixture.ReadyForTurnInput(turn) && actor.Commands.Empty && !actor.AreHandsBusyWithAnimation;
                if (ReferenceEquals(turn, ended) || !unit.IsDirectlyControllable || !unit.Commands.Empty || unit.AreHandsBusyWithAnimation || !turn.CanEndTurnAndNoActing() || controller.WaitingForUI ||
                    Phase3dHorseScenarioTranche.GetPendingNextUnit(controller) != null) return false;
                if (PlanName(unit) == null) throw new InvalidOperationException("Foreign turn");
                game.PauseBind();
                ended = turn;
                log.Add(new JArray(controller.RoundNumber, PlanName(unit)));
                return false;
            }, within, "the turn of " + PlanName(actor));
        }

        private IEnumerator PlanEndTurn(Game game, UnitEntityData actor)
        {
            var controller = game.TurnBasedCombatController;
            var turn = controller.CurrentTurn;
            if (!PlanTurnOf(actor)) throw new InvalidOperationException("Not the turn of " + PlanName(actor));
            yield return PlanWait(() => actor.Commands.Empty && turn.CanEndTurnAndNoActing() && !controller.WaitingForUI, 20, "an endable turn");
            game.PauseBind();
            yield return PlanWait(() => !ReferenceEquals(controller.CurrentTurn, turn), 20, "the end of the turn");
        }

        private IEnumerator PlanAwait(Game game, JObject step, UnitEntityData unit, JObject result)
        {
            var within = (double?)step["within"] ?? 40;
            var present = (bool?)step["present"] != false;
            var count = (double?)step["count"] ?? 1;
            var kind = (string)step["for"];
            var until = game.TimeController.GameTime.TotalSeconds + count * (kind == "round" ? 6 : 1);
            var turns = game.TurnBasedCombatController;
            var round = turns.RoundNumber;
            // An event that may already have happened is counted from the start of the earlier step that caused it.
            var since = step["since"] == null ? planTrace.Events.Count : (int)plan["steps"].Single(row => (string)row["id"] == (string)step["since"])["events"];
            var fact = step["fact"] == null ? null : PlanBlueprint<BlueprintUnitFact>(step["fact"]);
            var caster = step["caster"] == null ? null : PlanUnit(step["caster"]);
            var condition = step["condition"] == null ? default(UnitCondition) : (UnitCondition)Enum.Parse(typeof(UnitCondition), (string)step["condition"]);
            if (kind == "ready") return PlanReady(unit, true);
            if (kind == "pause") return PlanPause(game, (int)count, result);
            if (kind == "turn") return PlanNextTurn(game, unit, within, result, step);
            // A unit with nothing left to do or to answer, for this many frames: in turn-based combat no game time passes inside a turn.
            if (kind == "idle")
            {
                var quiet = planTrace.Frame;
                return PlanWait(() => { if (!PlanQuiet(unit)) quiet = planTrace.Frame; return planTrace.Frame - quiet >= count; }, within, "an idle " + PlanName(unit));
            }
            return PlanWait(() =>
            {
                switch (kind)
                {
                    case "seconds": return game.TimeController.GameTime.TotalSeconds >= until;
                    case "round": return CombatController.IsInTurnBasedCombat() ? turns.RoundNumber >= round + count : game.TimeController.GameTime.TotalSeconds >= until;
                    case "fact":
                        // Which instance of it the unit holds, for a fact that no state shows.
                        if (caster == null) result["instance"] = CavalierPlanTrace.Id(unit.Descriptor.GetFact(fact));
                        return present == (caster == null ? unit.Descriptor.HasFact(fact) :
                        unit.Descriptor.Buffs.Enumerable.Any(b => ReferenceEquals(b.Blueprint, fact) && ReferenceEquals(b.Context?.MaybeCaster, caster)));
                    case "condition": return present == (condition == UnitCondition.Prone ? unit.Descriptor.State.Prone.Active : unit.Descriptor.State.HasCondition(condition));
                    case "combat": return present ? game.Player.IsInCombat : PlanPeace(game);
                    // A die declared for the kept order's own attack: a reaction neither uses it nor ends the wait for it.
                    case "event": return planTrace.Events.Skip(since).Count(row => (string)row["k"] == (string)step["event"] &&
                        (step["dice"] == null || (string)row["k"] != "attack" || (bool?)row["opportunity"] != true) &&
                        (unit == null || (string)row["by"] == PlanName(unit) || (string)row["unit"] == PlanName(unit))) >= count;
                }
                throw new InvalidOperationException("Nothing to wait for");
            }, within, kind);
        }

        // The native pause for this many frames, with the game time at its two ends.
        private IEnumerator PlanPause(Game game, int frames, JObject result)
        {
            tacticianHoldPause = true;
            try
            {
                game.IsPaused = true;
                yield return PlanWait(() => game.IsPaused, 5, "the pause");
                var from = CavalierPlanTrace.Now;
                var until = planTrace.Frame + frames;
                yield return PlanWait(() => planTrace.Frame >= until, 20, "the paused frames");
                result["paused"] = new JArray(from, CavalierPlanTrace.Now, game.IsPaused);
            }
            finally { EndHeldPause(); }
            yield return PlanWait(() => !game.IsPaused, 5, "the end of the pause");
        }

        // ---- progression

        private static void RequireRestoredPublication(JObject publication)
        {
            if ((bool?)publication["withdrawnExact"] != true || (bool?)publication["autoLevelRestored"] != true)
                throw new InvalidOperationException("Plan did not restore the class list and auto-level setting");
        }

        private IEnumerator PlanLevelUp(Game game, CavalierClassGraph graph, JObject step, UnitEntityData actor, JObject result)
        {
            if (!PlanPeace(game)) throw new InvalidOperationException("No level-up in combat");
            var build = planBuilds[PlanName(actor)];
            var before = build.Levels.Count;
            var own = build.ClassFor(1);
            if (step["class"] == null && !ReferenceEquals(own, graph.Class)) yield return PlanOwnerLevel(game, actor, own, build, step, (int)step["to"], result);
            else
            {
                // Each SelectClass is a new choice. The offer used to hire this rider has
                // already been withdrawn. Use the same guarded scope around the native levels.
                var publication = new JObject();
                result["publication"] = publication;
                var levels = step["class"] == null ? PlanLevel(game, graph, actor, build, step, (int)step["to"], result)
                    : (string)step["class"] == "Cavalier" ? PlanContinue(game, graph, step, actor, build, result)
                    : PlanPaladinLevels(game, graph, step, actor, build, result);
                yield return PlanPublished(game, graph, publication, PlanFlatten(levels, PlanLive));
                RequireRestoredPublication(publication);
            }
            result["levels"] = new JArray(build.Levels.Skip(before));
            result["sheet"] = PlanSheet(actor, graph);
            result["granted"] = PlanGranted(actor);
            if (RetrainNextSave(request.RunId)) { yield return PlanFrames(30); result["bars"] = PlanBars(); }
        }

        // The game's own classes that take a stock animal companion by an ordinary choice of a level.
        private static Kingmaker.Blueprints.Classes.BlueprintCharacterClass PlanOwnerClass(string name) =>
            name == "Druid" ? PlanBlueprint<Kingmaker.Blueprints.Classes.BlueprintCharacterClass>("610d836f3a3a9ed42a4349b62f002e96") : name == "Ranger" ? PlanBlueprint<Kingmaker.Blueprints.Classes.BlueprintCharacterClass>("cda0615668a6df14eb36ba19ee881af6") : null;

        // Further levels of such an owner by the native builder. Its companion's level, rank and growth are the game's own work (AddPet), only recorded.
        private IEnumerator PlanOwnerLevel(Game game, UnitEntityData actor, Kingmaker.Blueprints.Classes.BlueprintCharacterClass own, Sprint8Build build, JObject step, int to, JObject into)
        {
            var progression = actor.Descriptor.Progression; var rows = new JArray(); into["companionLevels"] = rows;
            while (progression.CharacterLevel < to)
            {
                var pet = actor.Descriptor.Pet;
                fixtureAdmission.AssertTacticianHire(actor, pet);
                var next = progression.CharacterLevel + 1; var classes = progression.GetClassLevel(own); var due = Kingmaker.Blueprints.Root.BlueprintRoot.Instance.Progression.XPTable.GetBonus(next);
                if (next > fixtureAdmission.TacticianCeiling(actor) || game.Player.ExperienceRatePercent != 100 || progression.Experience > due) throw new InvalidOperationException("The owner is not due for level " + next);
                if (due > progression.Experience) progression.GainExperience(due - progression.Experience, false);
                PlanChoices(build, step, next);
                build.CommitOwnLevel(actor.Descriptor);
                yield return PlanFrames(4);
                if (progression.CharacterLevel != next || progression.GetClassLevel(own) != classes + 1 || !ReferenceEquals(actor.Descriptor.Pet, pet)) throw new InvalidOperationException("The owner's level or companion changed otherwise");
                rows.Add(PlanCompanionRow(actor));
            }
        }

        // The companion as its owner's chosen feature has it: the feature, the rank the owner's class gave, and what the game made of both.
        private static JObject PlanCompanionRow(UnitEntityData owner)
        {
            var fact = owner.Descriptor.Progression.Features.Enumerable.Single(value => value.Get<Kingmaker.UnitLogic.FactLogic.AddPet>() != null);
            var source = fact.Get<Kingmaker.UnitLogic.FactLogic.AddPet>(); var pet = owner.Descriptor.Pet;
            return new JObject { ["ownerLevel"] = owner.Descriptor.Progression.CharacterLevel, ["feature"] = fact.Blueprint.AssetGuid, ["rank"] = owner.Descriptor.GetFact(source.LevelRank)?.GetRank() ?? 0,
                ["upgradeAt"] = source.UpgradeLevel, ["id"] = pet.UniqueId, ["blueprint"] = pet.Blueprint.AssetGuid, ["level"] = pet.Descriptor.Progression.CharacterLevel,
                ["size"] = pet.Descriptor.State.Size.ToString(), ["upgraded"] = source.UpgradeFeature != null && pet.Descriptor.Progression.Features.HasFact(source.UpgradeFeature),
                ["ownership"] = PlanOwnership(owner, fact, source, pet) };
        }

        // The direct native respec (Player.RespecCompanion and the native builder's own commits; never its day advance and party rest), into
        // Fighter, into a Cavalier of either path, or into a Druid or Ranger whose declared choices take a stock companion. The rider's old
        // companion leaves natively; a new bond or choice brings its own.
        private IEnumerator PlanRetrain(Game game, CavalierClassGraph graph, JObject step, UnitEntityData actor, JObject result)
        {
            var sequence = PlanRetrainCore(game, graph, step, actor, result);
            if (request.CavalierPlan.Name != "lion-share" && !RuntimeRequest.KeepsLion(request.RunId)) { yield return sequence; yield break; }
            var trace = new RespecTrace(this, actor, result);
            if (HorseCompanionAddPet.RespecObservation != null) throw new InvalidOperationException("Respec trace busy");
            try
            {
                HorseCompanionAddPet.RespecObservation = trace.Observe;
                trace.Read("before");
                yield return sequence;
                yield return PlanWait(trace.HasControls, 10, "retrained rider controls");
                trace.Read("settled");
                trace.Verify();
            }
            finally
            {
                HorseCompanionAddPet.RespecObservation = null;
                trace.Read("exit");
            }
        }

        private IEnumerator PlanRetrainCore(Game game, CavalierClassGraph graph, JObject step, UnitEntityData actor, JObject result)
        {
            var key = PlanName(actor);
            var old = actor.Descriptor.Pet;
            var level = actor.Descriptor.Progression.CharacterLevel;
            if (!PlanPeace(game) || PlanMounted(actor) || !game.Player.Difficulty.RespecAllowed) throw new InvalidOperationException("Retraining needs a dismounted pair out of combat");
            fixtureAdmission.AssertTacticianHire(actor, old);
            PlanLease(fixturePair.Where(unit => unit != actor && unit != old).ToArray());
            var cavalier = (string)step["class"] == "Cavalier";
            var own = PlanOwnerClass((string)step["class"]);
            var build = cavalier ? PlanBuild(graph, step, actor.CharacterName) : new Sprint8Build(logger) { ClassFor = _ => own ?? graph.Fighter, Name = actor.CharacterName, Offers = own != null, AvoidOption = CreateFaultingForeignOption };
            build.Race = actor.Descriptor.Progression.Race;
            result["levels"] = build.Levels;   // live, so that a rebuilding that fails halfway still shows how far it came
            result["before"] = PlanSheet(actor, graph);
            var publication = new JObject();
            result["publication"] = publication;
            var button = new JArray(PlanButton(actor));
            result["button"] = button;   // the place of the Mount button on his bar before and after, -1 for none
            var next = new JArray();
            result["nextLevels"] = next;
            var placements = nativeControls?.InitialPlacements.Count ?? 0;
            yield return PlanPublished(game, graph, publication, PlanRebuild(game, step, actor, build, level, graph, next, (int)button[0]));
            RequireRestoredPublication(publication);
            if (step["next"] != null) { build.ClassFor = _ => own; build.Filled = null; build.Choices.Clear(); }
            var observe = HorseCompanionAddPet.RespecObservation;
            observe?.Invoke("withdrawn", null, null);
            planUnits.Remove(key + "Mount");
            planBuilds[key] = build;
            // Even an immediately valid-looking reference must outlive deferred cleanup.
            if (observe != null) yield return PlanFrames(2);
            int polls = 0;
            yield return PlanWait(() =>
            {
                var linked = actor.Descriptor.Pet;
                var ready = cavalier || own != null ? linked != null && linked.IsInState : linked == null;
                if (observe != null && (++polls == 1 || (polls & (polls - 1)) == 0 || ready))
                    observe(ready ? "returned" : "waiting", null, linked);
                // If the wait ends the run, the step keeps every animal whose master is the rider: a missing link differs from a missing animal.
                if (ready) result.Remove("waiting");
                else result["waiting"] = new JObject { ["linked"] = actor.Descriptor.PetUniqueId, ["animals"] = new JArray(game.State.Units.All.Where(unit => unit.Descriptor?.Master.UniqueId == actor.UniqueId)
                    .Select(unit => new JArray(unit.UniqueId, CavalierPlanTrace.Of(unit.Blueprint), unit.IsInGame, unit.IsInState, unit.Destroyed || unit.ShouldBeDestroyed))) };
                return ready;
            }, 20, "the companion after retraining");
            var pet = actor.Descriptor.Pet;
            // Read, not demanded: the plan's own reader decides what the button should have done.
            if (RetrainNextSave(request.RunId) && (int)button[0] >= 0) { var until = Time.frameCount + 120; yield return PlanWait(() => PlanButton(actor) != -1 || Time.frameCount >= until, 30, "a new Mount button"); }
            button.Add(PlanButton(actor));
            if (cavalier)
            {
                fixtureAdmission.AdmitPlanHire(actor, new UnitEntityData[0], Math.Max(level, PlanCeiling(key)), (string)step["mount"]);
                planNames.Remove(pet);
                PlanBind(key + "Mount", pet);
                yield return PlanLevel(game, graph, actor, build, step, level, result);
            }
            else if (own != null)
            {
                fixtureAdmission.AdmitPlanOwner(actor, own, Math.Max(level, PlanCeiling(key)), step["next"] == null ? 0 : 1);
                yield return PlanAdopt(actor, result);
                result["companionLevels"] = new JArray(PlanCompanionRow(actor));
            }
            result["levels"] = new JArray(build.Levels);   // from here a copy: a later level of this hire is not this step's
            result["sheet"] = PlanSheet(actor, graph);
            result["mount"] = new JArray(old.UniqueId, pet?.UniqueId);
            if (step["next"] != null) { result["after"] = PlanNextOwner(actor.Descriptor, graph); result["animals"] = PlanNextAnimals(actor); }
            if (RetrainNextSave(request.RunId)) { yield return PlanFrames(30); result["bars"] = PlanBars(); result["placements"] = PlanPlacements(actor, placements); result["owned"] = PlanGranted(actor); }
            yield return PlanWait(PlanIdle, 20, "an idle party");
            PlanLease(fixturePair.Concat(new[] { actor, pet }).Where(unit => unit != null).Distinct().ToArray());
        }

        private static int PlanButton(UnitEntityData unit) => PlanOnlyPlace((unit.UISettings?.Slots ?? new Kingmaker.UI.UnitSettings.MechanicActionBarSlot[0]).Select(
            slot => (slot as Kingmaker.UI.UnitSettings.MechanicActionBarSlotAbility)?.Ability?.Blueprint?.AssetGuid == NativeMountedControlService.MountStateAbilityGuid).ToArray());

        // Where the one button stands: -1 for none, and -2 for more than one, which no reader accepts.
        private static int PlanOnlyPlace(bool[] places)
        {
            var first = Array.IndexOf(places, true);
            return first == Array.LastIndexOf(places, true) ? first : -2;
        }

        private IEnumerator PlanRebuild(Game game, JObject step, UnitEntityData actor, Sprint8Build build, int level, CavalierClassGraph graph, JArray nextLevels, int place)
        {
            // The native chain opens a new builder for every level: only the one this retraining is filling is committed or cancelled.
            var ui = game.UI.CharacterBuildController;
            LevelUpController own = null;
            UnitDescriptor subject = null;
            bool opening = true;
            RetrainOpenings openings = null;
            bool Owns() => own != null && ReferenceEquals(ui, game.UI.CharacterBuildController) && ReferenceEquals(own, ui.LevelUpController) && ReferenceEquals(subject, ui.Unit);
            void Require()
            {
                PlanLive();
                if (!Owns() || CavalierDialogShown() || game.Player.IsInCombat) throw new InvalidOperationException("The retraining's native builder was replaced");
                HorseCompanionAddPet.RespecObservation?.Invoke(opening ? "opened" : "filled", null, null);
                opening = false;
            }
            // Taken in the same call that opened it, before anything else can run: after a wait only this controller is still the retraining's.
            // The first level fills a native copy under the same identity; its commit turns the actor itself into that copy.
            // It has to be the only one the window opened since the last: a listener may have replaced the game's own within that very call.
            void Take()
            {
                var next = ui.LevelUpController;
                var unit = ui.Unit;
                if (next == null || !ReferenceEquals(openings.Taken(), next) || ReferenceEquals(next, own) || !ReferenceEquals(ui, game.UI.CharacterBuildController) || !ReferenceEquals(next.Unit, unit) ||
                    (build.Levels.Count == 0 ? unit?.Unit?.UniqueId != actor.UniqueId : !ReferenceEquals(unit, actor.Descriptor)) || next.State.NextLevel != build.Levels.Count + 1) throw new InvalidOperationException("The retraining's native builder has a wrong successor");
                own = next;
                subject = unit;
                HoldBuilder(ui, own, subject);
                // What the game's own window has to go on in the frame it opens the next level: the character, and the copy it makes of him.
                // It was opened by the level before, or, where this level was opened already, by the event of the level-up button.
                if (build.Levels.Count > 0) nextLevels.Add(new JObject { ["level"] = next.State.NextLevel, ["by"] = nextLevels.Count != 0 && (int)nextLevels.Last["level"] == next.State.NextLevel ? "button" : "level", ["linked"] = next.Unit.PetUniqueId, ["copy"] = next.Preview.PetUniqueId,
                    ["row"] = graph.Class.MeetsPrerequisites(next.Unit, next.State) });
            }
            var ended = false;
            var further = step["next"] as JObject;
            var previews = new List<JObject>();
            try
            {
                // Held from before its first level until it is closed behind the last one: a level that somebody else opens in it is never the run's, and nothing is settled under it.
                HoldBuilder(ui, null, null);
                openings = new RetrainOpenings(ui);
                build.StartRespec(actor.Descriptor);
                Take();
                while (!ended)
                {
                    if (further == null || build.Levels.Count == 0) PlanChoices(build, step, build.Levels.Count + 1);
                    else
                    {
                        PlanNextChoices(build, graph, further, previews);
                        if ((bool?)further["close"] == true)
                        {
                            opening = true;
                            var closing = PlanCloseAndReopen(ui, openings, build, actor, graph, further, place, (JObject)nextLevels.Last, Require, Take);
                            while (closing.MoveNext()) { fixtureStepStarted = elapsedSeconds; yield return null; }
                            var reopened = PlanNextWindow(ui, Owns, own, graph, (JObject)nextLevels.Last);
                            while (reopened.MoveNext()) yield return null;
                        }
                    }
                    opening = true;
                    ended = !build.CommitBuilderLevel(Require);
                    if (ended) HoldBuilder(ui, null, null);
                    HorseCompanionAddPet.RespecObservation?.Invoke("committed", null, null);
                    if (further != null && previews.Count != 0) nextLevels.Last["previews"] = new JArray(previews.ToArray());
                    if (!ended) Take();
                    if (build.Levels.Count > level) throw new InvalidOperationException("The native retraining chain did not end");
                    fixtureStepStarted = elapsedSeconds;
                    yield return null;
                    // The click is judged on the copy. It has the id of the new animal, which comes among the game's units only when the window is closed.
                    if (!ended && Owns())
                    {
                        if (further == null) nextLevels.Last["click"] = graph.Class.MeetsPrerequisites(own.Preview, own.State);
                        else { var opened = PlanNextWindow(ui, Owns, own, graph, (JObject)nextLevels.Last); while (opened.MoveNext()) yield return null; }
                    }
                    HorseCompanionAddPet.RespecObservation?.Invoke("next-frame", null, null);
                }
                var closed = PlanWait(ReleaseBuilder, 20, "the closed level window after the retraining");
                while (closed.MoveNext()) yield return null;
            }
            // An early end closes the builder here if it can, and the fixture is not settled before it is closed (SettlePlan).
            finally { openings?.Dispose(); ReleaseBuilder(); }
        }
    }
}
