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
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Designers;
using Kingmaker.Enums;
using Kingmaker.Items;
using Kingmaker.Items.Slots;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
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
            { "arena", "actor" }, { "equip", "actor item" }, { "place", "unit of min max lane beside least most" }, { "rest", "actor" },
            { "inject", "unit stat set add fact remove seconds caster condition on damage kill body unseats" }, { "spawn", "target as actor lane of min max" }, { "remove", "unit" },
            { "mount", "actor loses" }, { "dismount", "actor" }, { "toggle", "actor ability on refuse" }, { "cast", "actor ability target refuse" },
            { "attack", "actor target full opportunity also hold refuse" }, { "stop", "actor" }, { "charge", "actor target refuse" }, { "move", "actor lane refuse" }, { "mode", "turnBased" }, { "end", "actor" },
            { "wait", "for unit fact caster condition present count event within since" }, { "levelUp", "actor to choices" },
            { "retrain", "actor class archetype order mount race choices" }, { "observe", "units actor ability seat" }, { "save", "" },
            { "textures", "limit" }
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
                case "place": return PlanPlace(unit, PlanPoint(step, unit), result);
                case "rest":
                    result["injected"] = true;
                    Kingmaker.Controllers.Rest.RestController.ApplyRest(actor.Descriptor);
                    return PlanFrames(2);
                case "inject": return PlanInject(step, unit, result);
                case "spawn": return PlanSpawn(game, step, actor, result);
                case "remove": return PlanWithdraw(game, unit, result);
                case "mount": return step["loses"] == null ? PlanMount(actor, result) : PlanLateMount(actor, PlanBlueprint<BlueprintUnitFact>(step["loses"]), result);
                case "dismount": return PlanDismount(actor, result);
                case "toggle": return PlanToggle(actor, PlanBlueprint<BlueprintActivatableAbility>(step["ability"]), (bool)step["on"], refuse, result);
                case "cast": return PlanCast(actor, PlanBlueprint<BlueprintAbility>(step["ability"]), target ?? actor, refuse, result);
                case "attack": return PlanAttack(actor, target, (bool?)step["full"] == true, (bool?)step["opportunity"] == true, step["also"] == null ? null : PlanUnit(step["also"]), (bool?)step["hold"] == true, refuse, result);
                case "stop": return PlanStop(actor, result);
                case "charge": return PlanCharge(actor, target, refuse, result);
                case "move": return PlanMove(actor, (float?)step["lane"] ?? 0f, refuse, result);
                case "mode": return PlanSetMode(game, (bool)step["turnBased"], result);
                case "end": return PlanEndTurn(game, actor);
                case "textures": return PlanTextures((int)step["limit"], result);
                case "wait": return PlanAwait(game, step, unit, result);
                case "levelUp": return PlanLevelUp(game, graph, step, actor, result);
                case "retrain": return PlanRetrain(game, graph, step, actor, result);
                case "observe":
                    result["units"] = PlanStates(step["units"].Select(PlanUnit));
                    // Whom the actor's ability could take now, by the native question alone: nothing is ordered.
                    if (step["ability"] != null) result["targets"] = PlanTargets(PlanAbility(actor, PlanBlueprint<BlueprintAbility>(step["ability"])), step["units"].Select(PlanUnit), PlanName);
                    // Bear and Boar: the seat of each named rider, measured and rendered (RuntimeAutomationHost.BarebackPlan.cs).
                    if (step["seat"] != null) return PlanSeat((string)step["seat"], step["units"].Select(PlanUnit).ToArray(), result);
                    return PlanFrames(0);
                // Bear and Boar: the plan's last step writes the one guarded Manual (RuntimeAutomationHost.BearBoarSave.cs).
                case "save": return PlanSave(game, graph, result);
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
                    // The same flank test as the product's charge policy (MountedChargeGeometry.FootprintClear), over the whole lane.
                    if (!Enumerable.Range(0, 12).All(m =>
                    {
                        var middle = Vector3.Lerp(home, end, m / length);
                        return new[] { width, -width }.All(w => BannerDistance(ObstacleAnalyzer.TraceAlongNavmesh(middle, middle + side * w), middle + side * w) < .05f);
                    })) continue;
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
                    bestHome = home;
                    bestEnd = end;
                    bestBack = back;
                    bestTaken = taken;
                    bestRise = rise;
                    if (!rankRise) return PlaceArena();
                }
            if (bestTaken == null)
                throw new InvalidOperationException(rankRise ? "UNQUALIFIED D2. No clear lane and retreat." : "No clear lane for the plan's arena");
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
        // beside, also between least and most metres of a second one.
        private Vector3 PlanPoint(JObject step, UnitEntityData moving)
        {
            if (step["lane"] != null) return PlanLanePoint((float)step["lane"]);
            var of = PlanUnit(step["of"]);
            var taken = planUnits.Values.Where(unit => unit.IsInState && unit != moving && unit != of).Select(unit => unit.Position).ToList();
            var beside = step["beside"] == null ? null : PlanUnit(step["beside"]);
            Func<Vector3, bool> within = null;
            if (beside != null) within = point => BannerDistance(point, beside.Position) >= (float)step["least"] && BannerDistance(point, beside.Position) <= (float)step["most"];
            return TacticianBand(of.Position, (float)step["min"], (float)step["max"], true, 0, taken, default(Vector3), 0f, within) ?? throw new InvalidOperationException("No free point near " + step["of"]);
        }

        private IEnumerator PlanPlace(UnitEntityData unit, Vector3 point, JObject result)
        {
            if (PlanMountOf(unit) != null) throw new InvalidOperationException("A mounted pair is never placed");
            result["injected"] = true;
            result["from"] = StrikeXYZ(unit.Position);
            result["to"] = StrikeXYZ(point);
            unit.Position = point;
            return PlanFrames(5);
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
                result["braking"] = (float)Braking.GetValue(unit.View.AgentASP);
                result["frames"] = frames;
                result["ways"] = ways;
                result["charging"] = charging;
            }

            private void Count(string what) { charging[what] = (int)charging[what] + 1; }

            internal void Sample()
            {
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
        private IEnumerator PlanMove(UnitEntityData actor, float lane, bool refuse, JObject result)
        {
            var goal = PlanOnSurface(PlanLanePoint(lane));
            result["goal"] = StrikeXYZ(goal);
            var mover = PlanMountOf(actor) ?? actor;
            var walks = new JArray();
            result["walks"] = walks;
            var shifts = new JArray();
            result["shifts"] = shifts;
            // An order that ends short of the point (a body in the way) is given again, three times at most.
            for (var order = 1; order == 1 || !refuse && order <= 3 && BannerDistance(mover.Position, goal) >= 1f; order++)
            {
                yield return PlanReady(actor, false);
                SelectionManager.Instance.SelectUnit(actor.View, true, true, false);
                ClickGroundHandler.MoveSelectedUnitsToPoint(goal, false);
                result["orders"] = order;
                var given = elapsedSeconds;
                var pace = new PlanPace(mover, true);
                walks.Add(pace.Parts);
                yield return PlanWait(() => { pace.Sample(); return elapsedSeconds - given > 1 && actor.Commands.Empty && mover.Commands.Empty; }, 20, "the ground order");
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

        // unseats: the injected change is declared to end the unit's mounted pair by its own invariants (a size lost while
        // seated). The step then waits for that end, which no order of the plan makes.
        private IEnumerator PlanInject(JObject step, UnitEntityData unit, JObject result)
        {
            var unseats = (bool?)step["unseats"] == true;
            if (unseats && !PlanMounted(unit)) throw new InvalidOperationException("Only a mounted pair is unseated");
            yield return PlanInjectCore(step, unit, result);
            if (!unseats) yield break;
            // Up to a minute: the change may leave the pair legal until a timed effect of its own runs out.
            yield return PlanWait(() => !PlanMounted(unit) && PlanControlsSettled(), 60, "the pair unseated by the injected change");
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
            fixtureAdmission.DeclarePlanTarget(!first, PlanBlueprint<BlueprintUnit>(spec["blueprint"]).AssetGuid);
            var service = new DiagnosticCombatTargetService(logger);
            if (first) fixtureTargets = service; else challengeBystander = service;
            var mount = observer.Descriptor.Pet;
            var target = service.SpawnForPlan(fixtureAdmission, observer, mount, fixturePair.Where(unit => unit != observer && unit != mount).ToArray(), PlanPoint(step, null), !first);
            PlanBind((string)step["as"], target);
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
            // Only the two opening fixtures issue their native order before
            // establishing the encounter. All other plans still start in combat.
            if (OpeningChargePlan) yield break;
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
            return PlanWait(() =>
            {
                if (!actor.Commands.Empty || mount != null && !mount.Commands.Empty || actor.AreHandsBusyWithAnimation || GameHandsPending(actor) || !actor.IsAbleToAct()) return false;
                var cooldown = actor.CombatState.Cooldown;
                if (actor.IsInCombat && CombatController.IsInTurnBasedCombat()) return PlanTurnOf(actor);
                return (!actor.IsInCombat || actor.CombatState.CanActInCombat) && (swift ? cooldown.SwiftAction : cooldown.StandardAction) <= 0f &&
                    (!fullRound || cooldown.MoveAction <= 0f && StrikeBuff(actor) == null);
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
            var boundary = relationship.World.Registry.FindActive(rider).Boundary;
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

        private IEnumerator PlanCast(UnitEntityData actor, BlueprintAbility blueprint, UnitEntityData target, bool refuse, JObject result)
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
                if (PlanMountOf(actor) == null || data.TargetAnchor == AbilityTargetAnchor.Owner) { command = new UnitUseAbility(data, new TargetWrapper(target)); actor.Commands.Run(command); }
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
                yield return PlanWait(() => command.IsFinished && actor.Commands.Empty, 30, "the cast");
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
            var since = planTrace.Events.Count;
            var mount = PlanMountOf(actor);
            if (opportunity)
            {
                yield return PlanWait(() => actor.CombatState.IsEngage(target) && actor.Commands.Empty, 20, "the threatened target");
                result["reactions"] = actor.CombatState.AttackOfOpportunityCount;
                if (actor.CombatState.AttackOfOpportunity(target, false)) yield return PlanWait(() => PlanAttacks(actor, target, since, null) != 0 && actor.Commands.Empty, 20, "the opportunity attack");
            }
            else if (mount != null)
            {
                // One ordinary hostile click owns the maintained order of rider and mount; it is stopped after the rider's own attack.
                var pair = relationship.World.ForActor(actor).Combat;
                yield return PlanReady(actor, full);
                SelectionManager.Instance.SelectUnit(actor.View, true, true, false);
                var name = (string)planDocument["name"];
                var crowd = name == "crowded-tb" || name == "crowded-rt" ||
                    name == "ordinary-tb" || name == "ordinary-rt" || name == "reach-tb" || name == "reach-rt";
                var samples = crowd ? new JArray() : null;
                var origin = mount.Position;
                var victim = target.Position;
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
                UnitCommand previousSlot = null;
                bool slotLive = false;
                Vector3? stopped = null;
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
                        // A reaction against this enemy can precede the ordered swing.
                        // Do not send Stop on the reaction and interrupt the paid order.
                        bool done = PlanAttacks(actor, target, since, false, ordinaryOnly: true) != 0 || !pair.HasStockAttackIntent && actor.Commands.Empty;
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
                }
                if (!hold) yield return PlanStop(actor, result);
            }
            else
            {
                var actors = also == null ? new[] { actor } : new[] { actor, also };
                foreach (var one in actors) yield return PlanReady(one, full);
                // An animal's own weapons at this very order: a mod may give or take one between two steps.
                if (actor.Descriptor.IsPet) result["weapons"] = PlanNaturalWeapons(actor);
                var commands = actors.Select(_ => new UnitAttack(target) { CreatedByPlayer = true, IsSingleAttack = !full }).ToArray();
                result["command"] = CavalierPlanTrace.Id(commands[0]);
                for (var i = 0; i < actors.Length; i++) actors[i].Commands.Run(commands[i]);
                yield return PlanWait(() => commands.All(one => one.IsFinished) && actors.All(one => one.Commands.Empty), 30, "the attack");
                result["result"] = commands[0].Result.ToString();
                foreach (var one in actors) PlanSettleOrder(one, result);
            }
            result["attacks"] = mount != null && !opportunity
                ? PlanAttacks(actor, target, since, false, ordinaryOnly: true)
                : PlanAttacks(actor, target, since, null);
            PlanVerdict((int)result["attacks"] != 0, refuse, result, "The attack");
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

        // The mounted pair's own charge, or the stock charge of a unit on foot. A hostile the charge policy refuses is moved along the
        // arena's lane to the first accepted distance (recorded); the pair itself is never moved.
        private bool OpeningChargePlan => (string)planDocument["name"] == "opening-rt" ||
            (string)planDocument["name"] == "opening-paused";

        private IEnumerator PlanCharge(UnitEntityData actor, UnitEntityData target, bool refuse, JObject result)
        {
            var since = planTrace.Events.Count;
            yield return PlanReady(actor, true);
            result["mounted"] = PlanMounted(actor);
            if (!(bool)result["mounted"])
            {
                yield return PlanCast(actor, PlanBlueprint<BlueprintAbility>(MountedChargeSafetyPolicy.ChargeBlueprintId), target, refuse, result);
                // The engine queues the charge's attack as a command of its own when the cast has ended.
                if (!refuse) yield return PlanWait(() => PlanAttacks(actor, target, since, null) != 0 && PlanQuiet(actor), 20, "the charge's attack");
                // The native charge may end in an ordinary attack after a failed approach: only its own charged strike counts.
                result["attacks"] = PlanAttacks(actor, target, since, true);
                PlanVerdict((int)result["attacks"] != 0, refuse, result, "The charge");
                result["order"] = planTrace.Events.Skip(since).Where(row => (string)row["k"] == "attack" && (string)row["by"] == PlanName(actor) && (bool)row["charge"]).Select(row => row["order"]).FirstOrDefault();
                yield break;
            }
            var mount = PlanMountOf(actor);
            var pair = relationship.World.ForActor(actor).Combat;
            var ready = pair.ObserveMountedChargeTarget(actor, target);
            if (!ready.IsAllowed && !refuse && planHome != null)
                foreach (var distance in new[] { 8.5f, 9f, 9.5f, 8f, 10f, 10.5f, 7.5f })
                {
                    target.Position = PlanLanePoint(distance);
                    ready = pair.ObserveMountedChargeTarget(actor, target);
                    result["injectedLane"] = distance;
                    if (ready.IsAllowed) break;
                }
            result["ability"] = CavalierPlanTrace.Of(nativeControls.MountedChargeAbility);
            result["policy"] = ready.Reason;
            result["distance"] = BannerDistance(mount.Position, target.Position);
            result["range"] = MountedChargeGeometry.MaximumRange(mount);
            var admitted = pair.MountedChargeAdmittedCount;
            var opening = OpeningChargePlan;
            var pause = opening && (string)planDocument["name"] == "opening-paused";
            try
            {
                var game = Game.Instance;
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
                result["clicked"] = Sprint5Fixture.Click(nativeControls, actor, nativeControls.MountedChargeAbility, target);
            }
            finally
            {
                Game.Instance.SelectedAbilityHandler?.DropAbility();
                if (pause) EndHeldPause();
            }
            var shell = pair.OwnedChargeShell;
            MountedPairAttackCommand order = null;
            if (shell != null)
            {
                result["command"] = CavalierPlanTrace.Id(shell);
                if (opening && !fixtureTargets.QueueBidirectionalCombatMemory(actor, target))
                    throw new InvalidOperationException("The opening hostile's combat memory was refused");
                var watch = new PlanChargeWatch(mount, result, () => Time.frameCount);
                yield return PlanWait(() =>
                {
                    watch.Sample();
                    order = pair.OwnedChargeCommand ?? order;
                    return shell.IsFinished && !pair.HasChargeOwnership && (order == null || order.IsFinished) && actor.Commands.Empty && mount.Commands.Empty;
                }, 40, "the mounted charge");
                result["order"] = CavalierPlanTrace.Id(order);
                result["result"] = order?.Result.ToString();
                result["sequence"] = order?.ChargeSequence;
                PlanSettleOrder(actor, result);
            }
            result["admissions"] = pair.MountedChargeAdmittedCount - admitted;
            result["attacks"] = PlanAttacks(actor, target, since, true);
            PlanVerdict(order != null && order.IsActed && (int)result["admissions"] == 1 && (int)result["attacks"] == 1, refuse, result, "The mounted charge");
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

        // The actor's next turn. Every other controllable turn of the plan's units is ended by the native End input.
        private IEnumerator PlanNextTurn(Game game, UnitEntityData actor, double within, JObject result)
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
                if (ReferenceEquals(unit, actor) && !ReferenceEquals(turn, current))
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
            if (kind == "turn") return PlanNextTurn(game, unit, within, result);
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
                    case "fact": return present == (caster == null ? unit.Descriptor.HasFact(fact) :
                        unit.Descriptor.Buffs.Enumerable.Any(b => ReferenceEquals(b.Blueprint, fact) && ReferenceEquals(b.Context?.MaybeCaster, caster)));
                    case "condition": return present == (condition == UnitCondition.Prone ? unit.Descriptor.State.Prone.Active : unit.Descriptor.State.HasCondition(condition));
                    case "combat": return present ? game.Player.IsInCombat : PlanPeace(game);
                    case "event": return planTrace.Events.Skip(since).Count(row => (string)row["k"] == (string)step["event"] &&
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

        private IEnumerator PlanLevelUp(Game game, CavalierClassGraph graph, JObject step, UnitEntityData actor, JObject result)
        {
            if (!PlanPeace(game)) throw new InvalidOperationException("No level-up in combat");
            var build = planBuilds[PlanName(actor)];
            var before = build.Levels.Count;
            var own = build.ClassFor(1);
            if (ReferenceEquals(own, graph.Class)) yield return PlanLevel(game, graph, actor, build, step, (int)step["to"], result);
            else yield return PlanOwnerLevel(game, actor, own, build, step, (int)step["to"], result);
            result["levels"] = new JArray(build.Levels.Skip(before));
            result["sheet"] = PlanSheet(actor, graph);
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
                var next = progression.CharacterLevel + 1; var due = Kingmaker.Blueprints.Root.BlueprintRoot.Instance.Progression.XPTable.GetBonus(next);
                if (next > fixtureAdmission.TacticianCeiling(actor) || game.Player.ExperienceRatePercent != 100 || progression.Experience > due) throw new InvalidOperationException("The owner is not due for level " + next);
                if (due > progression.Experience) progression.GainExperience(due - progression.Experience, false);
                PlanChoices(build, step, next);
                build.CommitOwnLevel(actor.Descriptor);
                yield return PlanFrames(4);
                if (progression.CharacterLevel != next || progression.GetClassLevel(own) != next || !ReferenceEquals(actor.Descriptor.Pet, pet)) throw new InvalidOperationException("The owner's level or companion changed otherwise");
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
                ["size"] = pet.Descriptor.State.Size.ToString(), ["upgraded"] = source.UpgradeFeature != null && pet.Descriptor.Progression.Features.HasFact(source.UpgradeFeature) };
        }

        // The direct native respec (Player.RespecCompanion and the native builder's own commits; never its day advance and party rest), into
        // Fighter, into a Cavalier of either path, or into a Druid or Ranger whose declared choices take a stock companion. The rider's old
        // companion leaves natively; a new bond or choice brings its own.
        private IEnumerator PlanRetrain(Game game, CavalierClassGraph graph, JObject step, UnitEntityData actor, JObject result)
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
            result["levels"] = new JArray(build.Levels);   // a copy: a later level of this hire is not this step's
            result["before"] = PlanSheet(actor, graph);
            var publication = new JObject();
            result["publication"] = publication;
            yield return PlanPublished(game, graph, publication, PlanRebuild(game, step, actor, build, level));
            planUnits.Remove(key + "Mount");
            planBuilds[key] = build;
            yield return PlanWait(() => cavalier || own != null ? actor.Descriptor.Pet != null && actor.Descriptor.Pet.IsInState : actor.Descriptor.Pet == null, 20, "the companion after retraining");
            var pet = actor.Descriptor.Pet;
            if (cavalier)
            {
                fixtureAdmission.AdmitPlanHire(actor, new UnitEntityData[0], Math.Max(level, PlanCeiling(key)), (string)step["mount"] == "RidingDog");
                planNames.Remove(pet);
                PlanBind(key + "Mount", pet);
                yield return PlanLevel(game, graph, actor, build, step, level, result);
            }
            else if (own != null)
            {
                fixtureAdmission.AdmitPlanOwner(actor, own, Math.Max(level, PlanCeiling(key)));
                yield return PlanAdopt(actor, result);
                result["companionLevels"] = new JArray(PlanCompanionRow(actor));
            }
            result["sheet"] = PlanSheet(actor, graph);
            result["mount"] = new JArray(old.UniqueId, pet?.UniqueId);
            yield return PlanWait(PlanIdle, 20, "an idle party");
            PlanLease(fixturePair.Concat(new[] { actor, pet }).Where(unit => unit != null).Distinct().ToArray());
        }

        private IEnumerator PlanRebuild(Game game, JObject step, UnitEntityData actor, Sprint8Build build, int level)
        {
            // The native chain opens a new builder for every level: only the one this retraining is filling is committed or cancelled.
            var ui = game.UI.CharacterBuildController;
            LevelUpController own = null;
            UnitDescriptor subject = null;
            bool Owns() => own != null && ReferenceEquals(ui, game.UI.CharacterBuildController) && ReferenceEquals(own, ui.LevelUpController) && ReferenceEquals(subject, ui.Unit);
            void Require()
            {
                PlanLive();
                if (!Owns() || CavalierDialogShown() || game.Player.IsInCombat) throw new InvalidOperationException("The retraining's native builder was replaced");
            }
            // Taken in the same call that opened it, before anything else can run: after a wait only this controller is still the retraining's.
            // The first level fills a native copy under the same identity; its commit turns the actor itself into that copy.
            void Take()
            {
                var next = ui.LevelUpController;
                var unit = ui.Unit;
                if (next == null || ReferenceEquals(next, own) || !ReferenceEquals(ui, game.UI.CharacterBuildController) || !ReferenceEquals(next.Unit, unit) ||
                    (build.Levels.Count == 0 ? unit?.Unit?.UniqueId != actor.UniqueId : !ReferenceEquals(unit, actor.Descriptor)) || next.State.NextLevel != build.Levels.Count + 1) throw new InvalidOperationException("The retraining's native builder has a wrong successor");
                own = next;
                subject = unit;
                HoldBuilder(ui, own, subject);
            }
            var ended = false;
            try
            {
                build.StartRespec(actor.Descriptor);
                Take();
                while (!ended)
                {
                    PlanChoices(build, step, build.Levels.Count + 1);
                    ended = !build.CommitBuilderLevel(Require);
                    if (!ended) Take();
                    if (build.Levels.Count > level) throw new InvalidOperationException("The native retraining chain did not end");
                    fixtureStepStarted = elapsedSeconds;
                    yield return null;
                }
            }
            // An early end closes the builder here if it can, and the fixture is not settled before it is closed (SettlePlan).
            finally { if (ended) HoldBuilder(null, null, null); else ReleaseBuilder(); }
        }
    }
}
