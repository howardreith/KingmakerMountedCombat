using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Clicks;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic.Commands;
using KingmakerMountedCombat.Integration;
using Kingmaker.View;
using Kingmaker.View.MapObjects;
using Kingmaker.View.MapObjects.SriptZones;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        // An armed trap on the lane, laid as the game lays one for a random encounter (EntityCreationController.SpawnTrap on a script zone), of the
        // easiest kind the game keeps for that. That the party has found it is the plan's doing; everything after that is the game's. The pair and a
        // friend on foot walk away from it together, the friend's animal alone somewhere else. Then the player rests the mouse on the trap, sends the
        // friend, who has no Trickery, to it, and at last clicks it with both selected. then: what the player does once the rider is on the way.
        private IEnumerator PlanTrap(Game game, UnitEntityData actor, UnitEntityData friend, UnitEntityData other, float lane, string then, JObject result)
        {
            const float radius = 1.5f;
            if (!PlanPeace(game) || PlanMountOf(friend) != null) throw new InvalidOperationException("A trap is disarmed out of combat, beside a friend on foot");
            var mover = PlanMountOf(actor) ?? actor;
            var at = PlanOnSurface(PlanLanePoint(lane));
            yield return PlanReady(actor, false);
            var along = PlanFlat(PlanLanePoint(lane) - PlanLanePoint(0f)).normalized;
            var side = Vector3.Cross(Vector3.up, along);
            result["injected"] = true;
            result["at"] = StrikeXYZ(at);

            // Where the friend sets off beside the pair toward the start of the lane, and any other free way for the animal that nobody selects.
            // The arena has put the rest of the party beside the lane, so both are looked for along the lane and not only level with the pair.
            // The party's goals are the game's own: it is asked where a click with this heading would send each of the two, and gives no order.
            var start = PlanOnSurface(PlanLanePoint(0f));
            var heading = -along;
            var goals = new Dictionary<UnitEntityData, Vector3>();
            void Select(params UnitEntityData[] units)
            {
                for (var i = 0; i < units.Length; i++) SelectionManager.Instance.SelectUnit(units[i].View, i == 0, true, false);
            }
            Select(actor, friend);
            ClickGroundHandler.MoveSelectedUnitsToPoint(start, heading, false, false, 1f, true, (unit, point, limit, turn, delay, mark) => goals[unit] = point);
            if (goals.Count != 2 || !goals.ContainsKey(actor) || !goals.ContainsKey(friend)) throw new InvalidOperationException("The game would send " + string.Join(", ", goals.Keys.Select(PlanName)) + " there, not the two selected");
            result["goals"] = new JArray(StrikeXYZ(goals[actor]), StrikeXYZ(goals[friend]));
            var bystanders = game.State.Units.Where(u => u.IsInGame && u.View != null && u != friend && u != other && u != actor && u != mover).ToArray();
            var refusals = new SortedDictionary<string, int>(StringComparer.Ordinal);
            bool Refuse(string why) { int n; refusals.TryGetValue(why, out n); refusals[why] = n + 1; return false; }
            float Near(Vector3 point, Vector3 from, Vector3 to)
            {
                var way = PlanFlat(to - from);
                return PlanFlat(point - from - way * Mathf.Clamp01(Vector3.Dot(PlanFlat(point - from), way) / way.sqrMagnitude)).magnitude;
            }
            // How near two straight ways come to each other. Neither crosses the other if all their points keep apart; every half metre of 10 m is looked at.
            float Between(Vector3[] one, Vector3[] two) => Enumerable.Range(0, 21).Min(n => Near(Vector3.Lerp(one[0], one[1], n / 20f), two[0], two[1]));
            bool Free(Vector3 from, Vector3 to)
            {
                // The trap is not to be walked over, and the pair needs its own room at the beginning.
                if (Near(at, from, to) < radius + 2f) return Refuse("the trap");
                if (Near(mover.Position, from, to) < mover.View.Corpulence + 1f) return Refuse("the pair");
                var blocker = bystanders.FirstOrDefault(u => Near(u.Position, from, to) < u.View.Corpulence + 1f);
                if (blocker != null) return Refuse(PlanName(blocker) ?? blocker.CharacterName);
                return BannerDistance(ObstacleAnalyzer.TraceAlongNavmesh(from, to), to) < .1f || Refuse("the ground between");
            }
            IEnumerable<Vector3> SpotsBeside(int widest) =>
                from width in Enumerable.Range(5, widest - 4).Select(n => n * .5f)
                from back in new[] { 0f, 1f, 2f, 3f, 4f, 6f, 8f, -1f, -2f }
                from hand in new[] { 1f, -1f }
                select mover.Position + side * (hand * width) - along * back;
            Vector3 goal = ObstacleAnalyzer.GetNearestNode(goals[friend]).clampedPosition;
            if (BannerDistance(goal, goals[friend]) > .5f) throw new InvalidOperationException("The game would send the friend off the ground");
            // Every free way of the animal first: each of them may be the only one that goes with some way of the friend.
            var ways = new List<Vector3[]>();
            foreach (var place in SpotsBeside(30))
            {
                Vector3 from, to;
                if (!PlanGround(place, out from)) { Refuse("no ground for the animal"); continue; }
                foreach (var angle in new[] { 180f, 135f, 225f, 90f, 270f, 45f, 315f, 0f })
                {
                    if (!PlanGround(from + Quaternion.Euler(0f, angle, 0f) * along * 9f, out to)) { Refuse("no ground ahead of the animal"); continue; }
                    if (Free(from, to)) ways.Add(new[] { from, to });
                }
                if (ways.Count >= 400) break;
            }
            var pair = new[] { mover.Position, goals[actor] };
            Vector3[] beside = null, apart = null;
            foreach (var place in SpotsBeside(12))
            {
                Vector3 from;
                if (!PlanGround(place, out from)) { Refuse("no ground"); continue; }
                if (BannerDistance(from, goal) < 6f) { Refuse("too near to the goal"); continue; }
                if (!Free(from, goal)) continue;
                var way = new[] { from, goal };
                var with = ways.FirstOrDefault(one => Between(one, way) >= other.View.Corpulence + friend.View.Corpulence + 1f && Between(one, pair) >= other.View.Corpulence + mover.View.Corpulence + 1f);
                if (with == null) { Refuse("the animal's ways (" + ways.Count + ")"); continue; }
                beside = way;
                apart = with;
                break;
            }
            if (beside == null) throw new InvalidOperationException("No free ways for the friend and the animal: " + string.Join(", ", refusals.Select(one => one.Key + " " + one.Value)));
            result["friend"] = StrikeXYZ(beside[0]);
            friend.Position = beside[0];
            other.Position = apart[0];
            result["other"] = StrikeXYZ(apart[0]);
            result["otherTo"] = StrikeXYZ(apart[1]);
            yield return PlanFrames(5);

            var main = game.State.LoadedAreaState.MainState;
            var trapId = Guid.NewGuid();
            GameObject body = null;
            ScriptZone zone = null;
            TrapObjectView trap = null;
            DisableTrapInteractionComponent part = null;
            PlanTrapWatch watch = null;
            var hovering = false;
            var pointer = game.ClickEventsController;
            var change = typeof(PointerController).GetMethod("OnHoverChanged", BindingFlags.Instance | BindingFlags.NonPublic);
            var walkers = new[] { mover, friend, other };
            var hands = new[] { actor, friend, other };
            var ranks = hands.Select(unit => unit.Stats.SkillThievery.BaseValue).ToArray();
            // What the game's pointer does when the object under it changes (PointerController.Tick calls exactly this): it tells everybody, and the trap's own parts.
            void Hover(bool on)
            {
                hovering = on;
                change.Invoke(pointer, on ? new object[] { pointer.PointerOn, trap.gameObject } : new object[] { trap.gameObject, pointer.PointerOn });
            }
            // Everything of this step in the world, each thing by itself: what one of them throws does not keep the next from being done.
            void Retire()
            {
                if (part == null) return;
                foreach (var unit in hands)
                    foreach (var order in unit.Commands.Raw.Concat(unit.Commands.Queue).OfType<UnitInteractWithObject>().Where(order => ReferenceEquals(order.Interaction, part) && !order.IsFinished).ToArray())
                        order.Interrupt();
            }
            void RemoveActor()
            {
                if (trap != null && trap.Data != null) trap.Actor?.Destroy();
            }
            void RemoveTrap()
            {
                // By its number too: the game may have let it into the area before the call that made it failed.
                var data = trap != null ? trap.Data : game.State.MapObjects.FirstOrDefault(thing => thing.UniqueId == trapId.ToString());
                data?.Destroy();
            }
            void RemoveZone()
            {
                if (zone != null && zone.Data != null) zone.Data.Destroy();
                else if (body != null) UnityEngine.Object.Destroy(body);
            }
            void Rank(int i) => hands[i].Stats.SkillThievery.BaseValue = ranks[i];
            try
            {
                body = new GameObject("KMC plan trap");
                body.SetActive(false);
                body.transform.position = at;
                var shape = body.AddComponent<ScriptZoneCylinder>();
                shape.Radius = radius;
                zone = body.AddComponent<ScriptZone>();
                zone.UniqueId = Guid.NewGuid().ToString();
                zone.OnUnitEntered = new ScriptZone.UnitEvent();
                zone.OnUnitExited = new ScriptZone.UnitEvent();
                // Whoever the game itself finds on the trap's ground.
                var entered = new JArray();
                result["entered"] = entered;
                zone.OnUnitEntered.AddListener((unit, ground) => entered.Add(PlanName(unit) ?? unit.CharacterName));
                body.SetActive(true);
                game.EntityCreator.SpawnEntityWithView(zone, main);
                yield return PlanWait(() => game.State.MapObjects.Any(thing => ReferenceEquals(thing.View, zone)), 5, "the trap's ground");
                var kind = BlueprintRoot.Instance.RE.TrapsForRandomEncounters.Where(k => k != null).OrderBy(k => k.DisableDC).ThenBy(k => k.AssetGuid, StringComparer.Ordinal).First();
                trap = game.EntityCreator.SpawnTrap(kind, zone, main, null, trapId).View;
                // At once, before the game gives anybody a roll to find it.
                trap.Data.IsPerceptionCheckPassed = true;
                part = trap.GetComponent<DisableTrapInteractionComponent>();
                var attempts = new JArray();
                var stages = new JArray();
                result["attempts"] = attempts;
                result["stages"] = stages;
                // Mounted Combat's own count of the ways on which the mount carried the rider to something, and the one under way.
                // Its count of the stops that the game gave the rider and that reached the mount, and of the travels that an order had to end by itself.
                var services = ReferenceEquals(mover, actor) ? null : relationship.World.ForActor(actor);
                var service = services?.Relationship;
                var director = services?.Combat.Interactions;
                var carried = new PlanWayWatch(() => director?.ApproachMove, move => director?.CommandCarriedBy(move), PlanName);
                watch = new PlanTrapWatch(trap, (unit, what) =>
                {
                    var row = PlanUseRow(unit, what, actor, mover);
                    row["trapActive"] = trap.TrapActive;
                    // The way still under way at this moment; 0 once the mount has been let go.
                    row["way"] = carried.Live;
                    // Where the mover really stands, without the order's own word on it: the mod may move the point that the order goes to. ahead: the game's question before it
                    // stops at a trap, whether the next quarter of a metre of this body would touch its ground.
                    row["body"] = mover.View.Corpulence;
                    row["ahead"] = zone.ContainsPosition(mover.Position + (trap.transform.position - mover.Position).normalized * (mover.View.Corpulence + .25f));
                    row["on"] = zone.ContainsPosition(mover.Position);
                    row["walk"] = CavalierPlanTrace.Id(mover.Commands.Raw.OfType<UnitMoveTo>().FirstOrDefault(order => !order.IsFinished));
                    attempts.Add(row);
                }, coldFailures.Add);
                watch.Begin();
                // A bare failure is possible, setting it off is not: nobody is to be hurt before the next step. The die is the game's.
                var trickery = actor.Stats.SkillThievery;
                friend.Stats.SkillThievery.BaseValue = 0;
                other.Stats.SkillThievery.BaseValue = 0;
                trickery.BaseValue = 1;
                trickery.BaseValue += Math.Max(0, kind.DisableDC - kind.DisableTriggerMargin - trickery.ModifiedValue);
                // The party sees it in one of the game's next looks at what is visible.
                yield return PlanWait(() => trap.Data.IsRevealed && part.CanInteract(), 5, "the party sees the trap");
                yield return PlanFrames(5);
                result["trap"] = new JObject
                {
                    ["kind"] = CavalierPlanTrace.Of(kind), ["dc"] = trap.Data.DisableDC, ["margin"] = kind.DisableTriggerMargin, ["radius"] = radius,
                    ["trickery"] = trickery.ModifiedValue, ["armed"] = trap.TrapActive, ["revealed"] = trap.Data.IsRevealed, ["usable"] = part.CanInteract()
                };
                // The game's rule adds the difficulty's own number to the trap's.
                result["trap"]["dcShift"] = BlueprintRoot.Instance.DifficultyList.GetAdjustmentPreset(game.Player.Difficulty.StatsAdjustmentsType).SkillCheckDCBonus;
                JArray Places() => new JArray(StrikeXYZ(mover.Position), StrikeXYZ(friend.Position), StrikeXYZ(other.Position));
                // The walk each of the three is on, by the trace's number of the order; 0 for none.
                int Walk(UnitEntityData unit) => CavalierPlanTrace.Id(unit.Commands.Raw.OfType<UnitMoveTo>().FirstOrDefault(order => !order.IsFinished));
                JArray Walks() => new JArray(Walk(mover), Walk(friend), Walk(other));
                // Whether each of them really moves, and whether the walk has "started": the game starts a walk when it has arrived.
                JArray Moving() => new JArray(walkers.Select(unit => unit.View?.AgentASP?.IsReallyMoving == true));
                JArray Arrived() => new JArray(walkers.Select(unit => unit.Commands.Raw.OfType<UnitMoveTo>().Any(order => !order.IsFinished && order.IsStarted)));
                JObject Stage(string what)
                {
                    var stage = new JObject { ["what"] = what, ["frame"] = Time.frameCount, ["from"] = Places(), ["walks"] = Walks(), ["moving"] = Moving(), ["arrived"] = Arrived(), ["seenBefore"] = attempts.Count, ["approaches"] = new JArray(),
                        ["binds"] = director?.BindCount, ["terminals"] = director?.TerminalCount, ["stops"] = service?.TrapGroupStopForwardCount, ["replaced"] = director?.ReplacedTravelCount };
                    stages.Add(stage);
                    return stage;
                }
                void Carried(JObject stage) => carried.Look((JArray)stage["approaches"], Time.frameCount);
                void End(JObject stage)
                {
                    stage["to"] = Places();
                    stage["walksAfter"] = Walks();
                    Carried(stage);
                    stage["bindsAfter"] = director?.BindCount;
                    stage["terminalsAfter"] = director?.TerminalCount;
                    stage["stopsAfter"] = service?.TrapGroupStopForwardCount;
                    stage["replacedAfter"] = director?.ReplacedTravelCount;
                    stage["endFrame"] = Time.frameCount;
                    stage["seen"] = attempts.Count - (int)stage["seenBefore"];
                    stage["mounted"] = PlanMounted(actor);
                    stage["idle"] = new JArray(PlanQuiet(actor) && PlanQuiet(mover), PlanQuiet(friend), PlanQuiet(other));
                }
                UnitInteractWithObject Waiting(UnitEntityData unit) =>
                    unit.Commands.Standard is UnitInteractWithObject order && ReferenceEquals(order.Interaction, part) && !order.IsStarted && !order.IsFinished ? order : null;
                void Click(JObject stage, UnitEntityData by)
                {
                    stage["selected"] = new JArray(game.UI.SelectionManager.SelectedUnits.Select(PlanName));
                    stage["clicked"] = new ClickMapObjectHandler().OnClick(trap.gameObject, at, 0);
                    stage["order"] = CavalierPlanTrace.Id(Waiting(by));
                    stage["walksClicked"] = Walks();
                    Carried(stage);
                }
                // How the last of those ways ended, as Mounted Combat itself judged it.
                void Outcome(JObject stage)
                {
                    var last = director?.LastOutcome;
                    if (last != null) stage["outcome"] = new JObject { ["satisfied"] = last.Satisfied, ["moves"] = last.DelegatedMoveStartCount, ["result"] = last.Result };
                }
                // Quiet for two of the game's own seconds, so that something late would still be seen: while the game stands still nothing could show.
                var calledOffAt = Vector3.zero;
                IEnumerator Rest(JObject stage, string what)
                {
                    var since = game.Player.GameTime;
                    return PlanWait(() =>
                    {
                        Carried(stage);
                        if (stage["interrupted"] != null) stage["strayed"] = Math.Max((double?)stage["strayed"] ?? 0, BannerDistance(mover.Position, calledOffAt));
                        if (!PlanQuiet(actor) || !PlanQuiet(mover) || !PlanQuiet(friend) || !PlanQuiet(other)) since = game.Player.GameTime;
                        return (game.Player.GameTime - since).TotalSeconds > 2;
                    }, 30, what);
                }
                IEnumerator Going(UnitEntityData unit, float metres, string what, JObject stage = null)
                {
                    var from = unit.Position;
                    return PlanWait(() => { if (stage != null) Carried(stage); return BannerDistance(unit.Position, from) >= metres; }, 10, what);
                }

                // A walk of their own, not the mount's way to the trap.
                UnitMoveTo Ride(UnitEntityData unit) => unit.Commands.Raw.OfType<UnitMoveTo>().FirstOrDefault(order => !order.IsFinished && !(order is MountedApproachMove));
                var walk = Stage("walk");
                Select(actor, friend);
                walk["selected"] = new JArray(game.UI.SelectionManager.SelectedUnits.Select(PlanName));
                ClickGroundHandler.MoveSelectedUnitsToPoint(start, heading);
                Select(other);
                ClickGroundHandler.MoveSelectedUnitsToPoint(apart[1]);
                // All three at the same time, each with enough of the way left for the mouse, the refused order and the click.
                var set = walkers.Select(unit => unit.Position).ToArray();
                var left = new float[3];
                var went = new bool[3];
                yield return PlanWait(() =>
                {
                    var ready = true;
                    for (var i = 0; i < 3; i++)
                    {
                        var order = Ride(walkers[i]);
                        if (order == null && !went[i]) { ready = false; continue; }
                        went[i] = true;
                        left[i] = order == null ? 0f : BannerDistance(walkers[i].Position, order.Target);
                        if (left[i] < 2.5f) throw new InvalidOperationException("The walk of " + PlanName(walkers[i]) + " was nearly over before all three were on their way: " + string.Join(", ", left));
                        ready &= !order.IsStarted && walkers[i].View.AgentASP.IsReallyMoving && BannerDistance(walkers[i].Position, set[i]) >= .3f;
                    }
                    return ready;
                }, 10, "all three on their way");
                walk["left"] = new JArray(left);
                walk["targets"] = new JArray(walkers.Select(unit => StrikeXYZ(Ride(unit).Target)));
                End(walk);

                var hover = Stage("hover");
                Select(actor, friend);
                Hover(true);
                hover["highlighted"] = trap.Highlighted;
                hover["priority"] = new ClickMapObjectHandler().GetPriority(trap.gameObject, at);
                yield return PlanFrames(4);
                Hover(false);
                hover["highlightedAfter"] = trap.Highlighted;
                hover["hovers"] = new JArray(watch.Hovers);
                End(hover);

                var refused = Stage("refused");
                Select(friend);
                Click(refused, friend);
                yield return PlanFrames(4);
                End(refused);

                var click = Stage("click");
                Select(actor, friend);
                Click(click, actor);
                if (then != null)
                {
                    yield return Going(mover, 1f, "the way to the trap", click);
                    click["interrupted"] = StrikeXYZ(mover.Position);
                    click["calledOff"] = Time.frameCount;
                    calledOffAt = mover.Position;
                    click["pending"] = CavalierPlanTrace.Id(Waiting(actor));
                    Select(actor);
                    if (then == "walk")
                    {
                        ClickGroundHandler.MoveSelectedUnitsToPoint(start, false);
                        var ride = Ride(mover);
                        if (ride == null) throw new InvalidOperationException("The ground order gave the pair no ride");
                        click["ride"] = new JObject { ["order"] = CavalierPlanTrace.Id(ride), ["to"] = StrikeXYZ(ride.Target) };
                    }
                    else if (then == "hold") SelectionManager.Instance.Hold();
                    else SelectionManager.Instance.Stop();
                }
                yield return Rest(click, "the click on the trap");
                Outcome(click);
                End(click);
                if (then != null)
                {
                    var again = Stage("again");
                    Select(actor, friend);
                    Click(again, actor);
                    yield return Rest(again, "the second click on the trap");
                    Outcome(again);
                    End(again);
                }
                result["trap"]["after"] = trap.TrapActive;
                result["trap"]["shown"] = trap.Data.IsInGame;
                // The watch lets go before the trap does.
                watch.End();
                for (var i = 0; i < hands.Length; i++) Rank(i);
                RemoveActor();
                RemoveTrap();
                RemoveZone();
                yield return PlanWait(() => trap == null && zone == null, 5, "the trap is removed");
                result["removed"] = true;
            }
            finally
            {
                // In this order: an order for the trap must be over before the trap goes. Who was put where stays as it is: the run's own world ends with it.
                PlanTeardown.Release(() => watch?.End(), ReturnWhenClear, coldFailures.Add,
                    new KeyValuePair<string, Action>("Plan trap orders", Retire),
                    new KeyValuePair<string, Action>("Plan trap mouse", () => { if (hovering && trap != null) Hover(false); }),
                    new KeyValuePair<string, Action>("Plan trap actor", RemoveActor),
                    new KeyValuePair<string, Action>("Plan trap", RemoveTrap),
                    new KeyValuePair<string, Action>("Plan trap ground", RemoveZone),
                    new KeyValuePair<string, Action>("Plan trap skill of the rider", () => Rank(0)),
                    new KeyValuePair<string, Action>("Plan trap skill of the friend", () => Rank(1)),
                    new KeyValuePair<string, Action>("Plan trap skill of the animal", () => Rank(2)));
            }
        }
    }
}
