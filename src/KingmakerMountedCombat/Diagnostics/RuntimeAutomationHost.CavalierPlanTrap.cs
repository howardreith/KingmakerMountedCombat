using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Clicks;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Formations;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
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
        private Func<bool> planTrapGone;

        // Of a walk so much is left when the mouse comes to the trap, and so far from the trap a pair is clicked back that is then called off.
        private const float TrapWalkLeft = 2.5f, TrapRoom = 5.3f, TrapClick = 4f;

        // The pair has that room after so much of its way at the latest: the two others walk on meanwhile, and have to be under way still.
        private const float TrapRoomWithin = 2f;

        // Who walks keeps off the edge of the ground by half a metre, the movement radius of the game out of combat, and is pushed past a goal that lies nearer. With a margin of 0.3 m.
        private const float TrapGoalRoom = .8f;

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

            // Where the friend sets off beside the pair, and any other free way for the animal that nobody selects. The arena has put the rest of the
            // party beside the lane, so both are looked for along the lane and not only level with the pair. Where the two are sent is looked for, too: away from
            // the trap, straight back or aside, nearer or farther. The goals are the game's own: its formation is asked where a click with this heading
            // would send each of the two. Nobody gets an order by that and nothing is told to anybody.
            var start = PlanOnSurface(PlanLanePoint(0f));
            var crew = new[] { actor, mover, friend, other }.Distinct().ToArray();
            var earlier = new HashSet<UnitCommand>(crew.SelectMany(unit => unit.Commands.Raw.Concat(unit.Commands.Queue)).Where(order => order != null));
            var chosen = new List<UnitEntityData> { actor, friend };
            var party = game.Player.ControllableCharacters.Where(unit => unit.IsDirectlyControllable).ToList();
            if (!chosen.All(party.Contains)) throw new InvalidOperationException("The pair's rider and the friend are not both in the party's formation");
            void Select(params UnitEntityData[] units)
            {
                for (var i = 0; i < units.Length; i++) SelectionManager.Instance.SelectUnit(units[i].View, i == 0, true, false);
            }
            JArray Selected() => new JArray(game.UI.SelectionManager.SelectedUnits.Select(PlanName));
            var refusals = new SortedDictionary<string, int>(StringComparer.Ordinal);
            bool Refuse(string why) { int n; refusals.TryGetValue(why, out n); refusals[why] = n + 1; return false; }
            // A way is the game's own, point by point: everything below is measured along it, not along the straight line between its ends.
            IEnumerable<Vector3> Along(Vector3[] way, float step)
            {
                for (var i = 1; i < way.Length; i++)
                {
                    var parts = Math.Max(1, Mathf.CeilToInt(BannerDistance(way[i - 1], way[i]) / step));
                    for (var n = 0; n < parts; n++) yield return Vector3.Lerp(way[i - 1], way[i], n / (float)parts);
                }
                yield return way[way.Length - 1];
            }
            float Long(Vector3[] way) => way.Skip(1).Select((point, index) => BannerDistance(way[index], point)).Sum();
            // The first metres of a way.
            Vector3[] Cut(Vector3[] way, float metres)
            {
                var piece = new List<Vector3> { way[0] };
                for (var i = 1; i < way.Length; i++)
                {
                    var length = BannerDistance(way[i - 1], way[i]);
                    if (length >= metres) { piece.Add(Vector3.Lerp(way[i - 1], way[i], length > 0f ? metres / length : 0f)); break; }
                    metres -= length;
                    piece.Add(way[i]);
                }
                return piece.ToArray();
            }
            float Near(Vector3 point, params Vector3[] way) => Enumerable.Range(1, way.Length - 1).Min(i =>
            {
                var line = PlanFlat(way[i] - way[i - 1]);
                var off = PlanFlat(point - way[i - 1]);
                return line.sqrMagnitude < 1e-6f ? off.magnitude : (off - line * Mathf.Clamp01(Vector3.Dot(off, line) / line.sqrMagnitude)).magnitude;
            });
            // How near two ways come to each other, by every half metre of the first.
            float Between(Vector3[] one, Vector3[] two) => Along(one, .5f).Min(point => Near(point, two));
            // The game's own search for a walk out of combat (UnitMovementAgent.PathTo: the same seeker, its first graph, its modifiers), for the point the order will name: on a slope the
            // nearest ground to a point may belong to another level, and only this search knows of ledges. Its points, if it comes to the surface there. It gives nobody an order and no path to follow.
            var searched = new Dictionary<KeyValuePair<Vector3, Vector3>, Vector3[]>();
            Vector3[] Search(UnitEntityData unit, Vector3 from, Vector3 to)
            {
                var key = new KeyValuePair<Vector3, Vector3>(from, to);
                Vector3[] way;
                if (searched.TryGetValue(key, out way)) return way;
                var seeker = unit.View.transform.Find("_navigation")?.GetComponent<Seeker>();
                if (seeker == null) throw new InvalidOperationException("The game's own search was not found at " + PlanName(unit));
                if (!seeker.IsDone()) { Refuse("the game's search is busy"); return null; }
                seeker.traversableTags = -1;
                seeker.GetComponent<Pathfinding.RaycastModifier>().enabled = false;
                seeker.GetComponent<Pathfinding.FunnelModifier>().enabled = true;
                var path = seeker.StartPath(from, to, ignored => { }, 1);
                AstarPath.WaitForPath(path);
                // Out of turn-based combat the walker leaves out every corner past which the ground lets it go straight (UnitMovementAgent.OnPathComplete).
                if (!path.error && path.vectorPath != null) PathPostprocess.RemoveExcessPoints(path);
                way = path.error || path.vectorPath == null ? new Vector3[0] : path.vectorPath.ToArray();
                if (way.Length < 2 || path.CompleteState != PathCompleteState.Complete || Vector3.Distance(way[way.Length - 1], PlanOnSurface(to)) > .3f) way = null;
                seeker.ReleaseClaimedPath();
                return searched[key] = way;
            }
            IEnumerable<Vector3> SpotsBeside(int nearest, int widest, params float[] backs) =>
                from width in Enumerable.Range(nearest, widest - nearest + 1).Select(n => n * .5f)
                from back in backs
                from hand in new[] { 1f, -1f }
                select mover.Position + side * (hand * width) - along * back;
            var level = new[] { 0f, 1f, 2f, 3f, 4f, 6f, 8f, -1f, -2f };
            // On foot the rider's own horse stands where the lane begins, and that is where the two are to go: in run 53213115351 it left no layout at all. It waits aside, 8 m from the lane
            // or as far as there is ground to which its rider can walk afterwards.
            var idle = mover == actor ? actor.Descriptor.Pet : null;
            if (idle != null && idle != other && idle.View != null)
            {
                var most = 0f;
                var aside = Vector3.zero;
                foreach (var place in SpotsBeside(12, 30, 0f, 2f, 4f, 6f, 8f, 10f, 12f, -2f, -4f))
                {
                    Vector3 room;
                    if (!PlanGround(place, out room)) continue;
                    room = PlanOnSurface(room);
                    var off = Math.Min(Near(room, start, at), 8f);
                    if (off <= most + .1f || BannerDistance(room, at) < TrapClick ||
                        game.State.Units.Any(u => u.IsInGame && u.View != null && u != idle && BannerDistance(u.Position, room) < u.View.Corpulence + idle.View.Corpulence + .5f)) continue;
                    var walk = Search(actor, actor.Position, room);
                    if (walk == null || Long(walk) > 20f) continue;
                    most = off;
                    aside = room;
                }
                if (most > 0f)
                {
                    idle.Position = aside;
                    result["idle"] = StrikeXYZ(aside);
                }
            }
            var bystanders = game.State.Units.Where(u => u.IsInGame && u.View != null && u != friend && u != other && u != actor && u != mover).ToArray();
            bool Free(Vector3[] way, bool own = false)
            {
                // The trap is not to be walked over, and the pair needs its own room at the beginning. The pair itself starts where it stands.
                if (Near(at, way) < (own ? radius + 1.5f : radius + 2f)) return Refuse("the trap");
                if (!own && Near(mover.Position, way) < mover.View.Corpulence + 1f) return Refuse("the pair");
                var blocker = bystanders.FirstOrDefault(u => Near(u.Position, way) < u.View.Corpulence + 1f);
                return blocker == null || Refuse(PlanName(blocker) ?? blocker.CharacterName);
            }
            // The way on which the game would send this unit: about straight, and clear of the trap and of everybody else all along.
            Vector3[] Leads(UnitEntityData unit, Vector3 from, Vector3 to, bool own = false)
            {
                var way = Search(unit, from, to);
                if (way == null || Long(way) > 1.2f * BannerDistance(from, to)) { Refuse("no way of the game's own"); return null; }
                return Free(way, own) ? way : null;
            }
            bool Roomy(Vector3 point) => Enumerable.Range(0, 12).All(n =>
            {
                var end = point + Quaternion.Euler(0f, n * 30f, 0f) * Vector3.forward * TrapGoalRoom;
                return BannerDistance(ObstacleAnalyzer.TraceAlongNavmesh(point, end), end) < .1f;
            }) || Refuse("the edge of the ground at the animal's goal");
            // Every place from which the animal may have a free way, and in each direction the longest that may be one. The game's own search is asked later, for those that go with a way of the two.
            // Its walk has to outlast the click: of its way the animal had used four metres at the most by then (run 53189049293). It sets off at once and walks faster than the two, who set off a
            // moment later: where they need the room of a pair that is clicked back, seven metres could be too few.
            var fars = then == null || then == "walk" ? new[] { 9f, 8f, 7f } : new[] { 9f, 8f };
            var ways = new List<Vector3[]>();
            foreach (var place in SpotsBeside(5, 30, level))
            {
                Vector3 from, to;
                if (!PlanGround(place, out from)) { Refuse("no ground for the animal"); continue; }
                foreach (var angle in new[] { 180f, 135f, 225f, 90f, 270f, 45f, 315f, 0f })
                    foreach (var far in fars)
                    {
                        if (!PlanGround(from + Quaternion.Euler(0f, angle, 0f) * along * far, out to)) { Refuse("no ground ahead of the animal"); continue; }
                        if (!Free(new[] { from, to }) || !Roomy(to)) continue;
                        ways.Add(new[] { PlanOnSurface(from), PlanOnSurface(to) });
                        break;
                    }
            }
            // On the walking surface at its own height: an order to a point above or below it ends aside.
            bool Goal(Vector3 wanted, out Vector3 goal)
            {
                goal = ObstacleAnalyzer.GetNearestNode(wanted).clampedPosition;
                return BannerDistance(goal, wanted) <= .5f || Refuse("the goal is off the ground");
            }
            Vector3[] beside = null, apart = null, ridden = null;
            var anchor = Vector3.zero;
            var heading = -along;
            // The goals of the two as the formation gives them now, and the pair's way to its own.
            bool Goals(out Vector3[] pair, out Vector3 goal)
            {
                PartyFormationHelper.FillFormationPositions(anchor, FormationAnchor.Front, heading, party, chosen, 1f);
                ridden = new[] { PartyFormationHelper.ResultPositions[party.IndexOf(actor)], PartyFormationHelper.ResultPositions[party.IndexOf(friend)] };
                Vector3 one;
                pair = null;
                goal = Vector3.zero;
                if (!Goal(ridden[0], out one) || !Goal(ridden[1], out goal)) return false;
                if (BannerDistance(mover.Position, one) < 6f) return Refuse("too short a way for the pair");
                pair = Leads(mover, mover.Position, ridden[0], true);
                if (pair == null) return false;
                // The pair is clicked back only where it has the room asked for below.
                return BannerDistance(Cut(pair, TrapRoomWithin).Last(), at) >= (then == null || then == "walk" ? TrapClick : TrapRoom) + .1f || Refuse("the pair's way, too near to the trap");
            }
            // The friend's way does not cross the pair's: no two of their pieces have their ends on both sides of each other. The animal keeps off both ways and, where a ride calls the
            // attempt off, off all the ground that the pair then has to go: from where the lane begins to the trap.
            float Hand(Vector3 from, Vector3 to, Vector3 point) => Vector3.Dot(point - from, Vector3.Cross(Vector3.up, PlanFlat(to - from)));
            bool Over(float a, float b, float c, float d) => Math.Max(Math.Min(a, b), Math.Min(c, d)) <= Math.Min(Math.Max(a, b), Math.Max(c, d));
            // Two ways on one line have no sides of each other: they cross where they overlap.
            bool Crosses(Vector3[] way, Vector3[] pair) => Enumerable.Range(1, way.Length - 1).Any(i => Enumerable.Range(1, pair.Length - 1).Any(j =>
                Over(way[i - 1].x, way[i].x, pair[j - 1].x, pair[j].x) && Over(way[i - 1].z, way[i].z, pair[j - 1].z, pair[j].z) &&
                Hand(pair[j - 1], pair[j], way[i - 1]) * Hand(pair[j - 1], pair[j], way[i]) <= 0f && Hand(way[i - 1], way[i], pair[j - 1]) * Hand(way[i - 1], way[i], pair[j]) <= 0f));
            bool Apart(Vector3[] animal, Vector3[] pair) => Between(animal, pair) >= other.View.Corpulence + mover.View.Corpulence + 1f &&
                (then != "walk" || Between(animal, new[] { start, at }) >= other.View.Corpulence + mover.View.Corpulence + 1f);
            bool Clear(Vector3[] animal, Vector3[] way) => Between(animal, way) >= other.View.Corpulence + friend.View.Corpulence + 1f;
            // The animal's own way from one place to another beside the ways of the two. The straight line is asked first: it costs no search.
            bool Fits(Vector3 from, Vector3 to, Vector3[] way, Vector3[] pair)
            {
                if (!Apart(new[] { from, to }, pair) || !Clear(new[] { from, to }, way)) return false;
                var own = Leads(other, from, to);
                return own != null && Long(own) >= fars.Last() - .1f && Apart(own, pair) && Clear(own, way);
            }
            // The click stops the friend a few metres on. Where the pair then rides to the beginning of the lane and back, nobody stands on its way.
            bool Aside(Vector3[] way) => then != "walk" || Between(Cut(way, 3.5f), new[] { start, at }) >= friend.View.Corpulence + mover.View.Corpulence + .5f || Refuse("the friend on the ride back");
            // Every layout with this heading and distance: first each place of the friend with the first way of the animal that goes with it, then with the second, and so on.
            IEnumerable<bool> Layouts(float turn, float far)
            {
                heading = Quaternion.Euler(0f, turn, 0f) * -along;
                if (!PlanGround(mover.Position + heading * far, out anchor)) { Refuse("no ground where the two go"); yield break; }
                anchor = PlanOnSurface(anchor);
                Vector3[] pair;
                Vector3 goal;
                if (!Goals(out pair, out goal)) yield break;
                var left = ways.Where(way => Apart(way, pair)).ToList();
                if (left.Count == 0) { Refuse("the pair's way, for the animal"); yield break; }
                var more = true;
                for (var nth = 0; more; nth++)
                {
                    more = false;
                    foreach (var place in SpotsBeside(5, 12, level))
                    {
                        Vector3 from;
                        if (!PlanGround(place, out from)) { Refuse("no ground"); continue; }
                        if (BannerDistance(from, goal) < 6f) { Refuse("too near to the goal"); continue; }
                        from = PlanOnSurface(from);
                        if (!Free(new[] { from, goal })) continue;
                        var way = Leads(friend, from, ridden[1]);
                        if (way == null) continue;
                        if (Crosses(way, pair)) { Refuse("across the pair's way"); continue; }
                        if (!Aside(way)) continue;
                        var with = left.Where(two => Fits(two[0], two[1], way, pair)).Skip(nth).FirstOrDefault();
                        if (with == null) { Refuse("the animal's ways"); continue; }
                        beside = way;
                        apart = with;
                        more = true;
                        yield return true;
                    }
                }
            }
            // Where there is little room the game's formation makes way for whoever stands there. So the goals are asked again once the two stand where they set off.
            bool Holds()
            {
                Vector3[] pair;
                Vector3 goal;
                if (!Goals(out pair, out goal)) return false;
                var way = Leads(friend, friend.Position, ridden[1]);
                return way != null && BannerDistance(friend.Position, goal) >= 5.5f && !Crosses(way, pair) && Aside(way) && Fits(other.Position, apart[1], way, pair) || Refuse("the formation once they stood there");
            }
            var found = false;
            var tried = 0;
            foreach (var turn in new[] { 0f, 15f, -15f, 30f, -30f, 45f, -45f, 60f, -60f })
            {
                foreach (var far in new[] { 7f, 8f, 9f, 6.5f })
                {
                    foreach (var _ in Layouts(turn, far).Take(6))
                    {
                        tried++;
                        friend.Position = beside[0];
                        other.Position = apart[0];
                        yield return PlanFrames(5);
                        if (found = Holds()) break;
                    }
                    if (found) break;
                }
                if (found) break;
                yield return null;
            }
            // What was looked for and why it was refused, found or not: a preparation that fails explains itself, and can be repeated from this offline.
            result["search"] = new JObject
            {
                ["found"] = found, ["mounted"] = mover != actor, ["then"] = then, ["tried"] = tried, ["asked"] = searched.Count, ["animal"] = ways.Count, ["start"] = StrikeXYZ(start), ["mover"] = StrikeXYZ(mover.Position),
                ["others"] = new JArray(bystanders.Select(unit => new JArray(PlanName(unit) ?? unit.CharacterName, StrikeXYZ(unit.Position), unit.View.Corpulence))),
                ["refused"] = new JObject(refusals.Select(one => new JProperty(one.Key, one.Value)))
            };
            if (!found) throw new InvalidOperationException("No free ways for the three: " + string.Join(", ", refusals.Select(one => one.Key + " " + one.Value)));
            result["anchor"] = StrikeXYZ(anchor);
            result["goals"] = new JArray(ridden.Select(StrikeXYZ));
            result["friend"] = StrikeXYZ(friend.Position);
            result["other"] = StrikeXYZ(other.Position);
            result["otherTo"] = StrikeXYZ(apart[1]);

            var main = game.State.LoadedAreaState.MainState;
            var trapId = Guid.NewGuid();
            GameObject body = null;
            ScriptZone zone = null;
            TrapObjectView trap = null;
            DisableTrapInteractionComponent part = null;
            UnitEntityData trapActor = null;
            var zoneId = Guid.NewGuid().ToString();
            HashSet<string> known = null;
            var entered = new JArray();
            result["entered"] = entered;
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
            // What one of the four was told to do since the step began and has not done: a walk, a ride, or something with the trap. In the slot it is interrupted,
            // in the queue taken out, as the mod itself retires an order.
            bool Ours(UnitCommand order) => !earlier.Contains(order) && !order.IsFinished && (order is UnitMoveTo || part != null && order is UnitInteractWithObject use && ReferenceEquals(use.Interaction, part));
            void Retire(UnitEntityData unit) => MountedRiderOrders.Retire(unit.Commands, Ours, Ours, order =>
            {
                try { order.Interrupt(); }
                catch (Exception error) { coldFailures.Add("Plan trap orders: " + error); }
            });
            // A trap that was disarmed is out of the game with its ground, and the game's plain list leaves out such things: All has them.
            // By their numbers, in the area or still waiting to be let into it: the game queues what it makes, and may fail after that and before it returns the thing.
            EntityDataBase Made(string id) => game.State.MapObjects.All.Concat<EntityDataBase>(game.EntityCreator.CreationQueue.Select(entry => entry.Entity)).FirstOrDefault(thing => thing.UniqueId == id);
            IEnumerable<UnitEntityData> Units() => game.State.Units.All.Concat(game.EntityCreator.CreationQueue.Select(entry => entry.Entity).OfType<UnitEntityData>());
            // And what of it stands in the scene: the game numbers the trap's view while that is still switched off, before anybody is told of it, and may fail right then.
            IEnumerable<TrapObjectView> Views() => Resources.FindObjectsOfTypeAll<TrapObjectView>().Where(view => view.gameObject.scene.IsValid() && view.UniqueId == trapId.ToString());
            bool Gone() => Made(trapId.ToString()) == null && Made(zoneId) == null && (trapActor == null || trapActor.Destroyed) && body == null && !Views().Any();
            void RemoveActor()
            {
                var made = (trap != null ? trap.Data : null) ?? Made(trapId.ToString()) as TrapObjectView.TrapObjectData;
                if (made != null) trapActor = made.Actor ?? trapActor;
                // Made, but the trap had not yet been told whose it is.
                if (trapActor == null && known != null && made?.View != null && made.View.ActorBlueprint != null)
                {
                    var fresh = Units().Where(unit => !known.Contains(unit.UniqueId) && ReferenceEquals(unit.Blueprint, made.View.ActorBlueprint)).ToArray();
                    if (fresh.Length > 1) throw new InvalidOperationException("Which of " + fresh.Length + " new units is the trap's own cannot be told");
                    trapActor = fresh.FirstOrDefault();
                }
                trapActor?.Destroy();
            }
            void RemoveTrap()
            {
                var made = Made(trapId.ToString());
                if (made != null) made.Destroy();
                else foreach (var view in Views()) UnityEngine.Object.Destroy(view.gameObject);
            }
            void RemoveZone()
            {
                var made = Made(zoneId);
                if (made != null) made.Destroy();
                else if (body != null) UnityEngine.Object.Destroy(body);
            }
            // Whoever the game itself finds on the trap's ground. It hears the game's event before the trap does, so it must not throw into it.
            var listening = true;
            void Enter(UnitEntityData unit, ScriptZone ground)
            {
                if (!listening) return;
                try { entered.Add(PlanName(unit) ?? unit.CharacterName); }
                catch (Exception error) { coldFailures.Add("The trap's ground: " + error); }
            }
            void Deaf()
            {
                listening = false;
                try { if (zone != null) zone.OnUnitEntered.RemoveListener(Enter); }
                finally { watch?.End(); }
            }
            void Rank(int i) => hands[i].Stats.SkillThievery.BaseValue = ranks[i];
            // However this step ends, the run does not before these are gone.
            planTrapGone = Gone;
            try
            {
                body = new GameObject("KMC plan trap");
                body.SetActive(false);
                body.transform.position = at;
                var shape = body.AddComponent<ScriptZoneCylinder>();
                shape.Radius = radius;
                zone = body.AddComponent<ScriptZone>();
                // A zone made while the game runs has not even an empty reference here. Switched on without one it failed before it took its shape, and had no ground (run 53166718832).
                zone.Blueprint = null;
                zone.UniqueId = zoneId;
                zone.OnUnitEntered = new ScriptZone.UnitEvent();
                zone.OnUnitExited = new ScriptZone.UnitEvent();
                zone.OnUnitEntered.AddListener(Enter);
                body.SetActive(true);
                game.EntityCreator.SpawnEntityWithView(zone, main);
                yield return PlanWait(() => game.State.MapObjects.Any(thing => ReferenceEquals(thing.View, zone)), 5, "the trap's ground");
                // Its ground is there before anybody walks: its middle and the places just within its edge on four sides belong to it, none just outside does.
                int Ground(float metres) => new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }.Count(way => zone.ContainsPosition(at + way * metres));
                if (zone.Shapes.Count() != 1 || Ground(0) != 4 || Ground(radius - .05f) != 4 || Ground(radius + .05f) != 0) throw new InvalidOperationException("The trap has no ground: " + zone.Shapes.Count() + " shape(s)");
                var kind = BlueprintRoot.Instance.RE.TrapsForRandomEncounters.Where(k => k != null).OrderBy(k => k.DisableDC).ThenBy(k => k.AssetGuid, StringComparer.Ordinal).First();
                known = new HashSet<string>(Units().Select(unit => unit.UniqueId));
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
                    // stops at a trap, whether the next quarter of a metre of this body would touch its ground. The game asks it of the one who has the order, from where he sits;
                    // Mounted Combat asks it of the mount first. Either may stop the pair.
                    bool Ahead(UnitEntityData who) => zone.ContainsPosition(who.Position + (trap.transform.position - who.Position).normalized * (who.View.Corpulence + .25f));
                    row["body"] = mover.View.Corpulence;
                    row["ahead"] = Ahead(mover);
                    row["rider"] = new JObject { ["at"] = StrikeXYZ(actor.Position), ["body"] = actor.View.Corpulence, ["ahead"] = Ahead(actor) };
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
                    ["trickery"] = trickery.ModifiedValue, ["armed"] = trap.TrapActive, ["revealed"] = trap.Data.IsRevealed, ["usable"] = part.CanInteract(), ["ground"] = zone.Shapes.Count()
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
                // One thing the player does, in one call: who moved right before it and who still did right after. The game's stop takes the way from under a walk at once and
                // may leave the order itself as it is, to walk on a moment later: then only this shows it.
                JObject Input(string what, Action act)
                {
                    var row = new JObject { ["what"] = what, ["before"] = Moving() };
                    act();
                    row["after"] = Moving();
                    return row;
                }
                void Does(JObject stage, string what, Action act) => ((JArray)stage["inputs"]).Add(Input(what, act));
                // Who is selected for a stage is chosen before the first look at it: what that alone did to somebody's walk is not laid to the click.
                JObject Stage(string what, JObject pick = null)
                {
                    var stage = new JObject { ["what"] = what, ["inputs"] = pick == null ? new JArray() : new JArray(pick), ["frame"] = Time.frameCount, ["from"] = Places(), ["walks"] = Walks(), ["moving"] = Moving(), ["arrived"] = Arrived(), ["seenBefore"] = attempts.Count, ["approaches"] = new JArray(),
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
                    stage["selected"] = Selected();
                    Does(stage, "click", () => stage["clicked"] = new ClickMapObjectHandler().OnClick(trap.gameObject, at, 0));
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
                // The farthest the friend ever was from where the first click stopped them, in every picture since.
                Vector3? friendStood = null;
                var friendMost = 0f;
                void Friend(JObject stage) => stage["friendStrayed"] = friendMost = Math.Max(friendMost, BannerDistance(friend.Position, friendStood.Value));
                IEnumerator Rest(JObject stage, string what)
                {
                    var since = game.Player.GameTime;
                    return PlanWait(() =>
                    {
                        Carried(stage);
                        Friend(stage);
                        if (stage["interrupted"] != null) stage["strayed"] = Math.Max((double?)stage["strayed"] ?? 0, BannerDistance(mover.Position, calledOffAt));
                        if (!PlanQuiet(actor) || !PlanQuiet(mover) || !PlanQuiet(friend) || !PlanQuiet(other)) since = game.Player.GameTime;
                        return (game.Player.GameTime - since).TotalSeconds > 2;
                    }, 30, what);
                }
                // Nearer to the trap by so much since this very way was first seen in the mount's own slot, and in it all the time. Where the game finds the path anew the mount stands for a
                // moment on the same way: that is waited out, and it moves when it is called off.
                UnitMoveTo carrying = null;
                var carriedFrom = 0f;
                IEnumerator Closing(JObject stage, float metres) => PlanWait(() =>
                {
                    Carried(stage);
                    Friend(stage);
                    var move = director.ApproachMove;
                    if (move == null || move.IsFinished || !mover.Commands.Raw.Contains(move)) { carrying = null; return false; }
                    if (!ReferenceEquals(move, carrying)) { carrying = move; carriedFrom = BannerDistance(mover.Position, at); return false; }
                    return mover.View.AgentASP?.IsReallyMoving == true && carriedFrom - BannerDistance(mover.Position, at) >= metres;
                }, 10, "the way to the trap");

                // A walk of their own, not the mount's way to the trap.
                UnitMoveTo Ride(UnitEntityData unit) => unit.Commands.Raw.OfType<UnitMoveTo>().FirstOrDefault(order => !order.IsFinished && !(order is MountedApproachMove));
                var walk = Stage("walk");
                Select(actor, friend);
                walk["selected"] = Selected();
                ClickGroundHandler.MoveSelectedUnitsToPoint(anchor, heading);
                Select(other);
                walk["selectedOther"] = Selected();
                ClickGroundHandler.MoveSelectedUnitsToPoint(apart[1]);
                // All three at the same time, each with enough of the way left for the mouse, the refused order and the click, and each on the same order for three looks.
                var set = walkers.Select(unit => unit.Position).ToArray();
                var left = new float[3];
                var on = new UnitMoveTo[3];
                var steady = 0;
                yield return PlanWait(() =>
                {
                    var ready = true;
                    var same = true;
                    for (var i = 0; i < 3; i++)
                    {
                        var order = Ride(walkers[i]);
                        same &= ReferenceEquals(order, on[i]);
                        on[i] = order;
                        // Not given yet, or for a moment gone while the game puts another in its place.
                        if (order == null) { ready = false; continue; }
                        left[i] = BannerDistance(walkers[i].Position, order.Target);
                        if (left[i] < TrapWalkLeft) throw new InvalidOperationException("The walk of " + PlanName(walkers[i]) + " was nearly over before all three were on their way: " + string.Join(", ", left));
                        ready &= !order.IsStarted && walkers[i].View.AgentASP.IsReallyMoving && BannerDistance(walkers[i].Position, set[i]) >= .3f;
                    }
                    // Called off on the way, the pair needs room for a second way to the trap from there: it does not turn back before it has that.
                    // Also for the one click the reader wants a real way to the trap, of four metres at least: the mount may have begun nearer.
                    ready &= BannerDistance(mover.Position, at) >= (then == null || then == "walk" ? TrapClick : TrapRoom);
                    steady = ready && same ? steady + 1 : 0;
                    return steady >= 3;
                }, 10, "all three on their way");
                // From here to the click all three stay on these walks. A moment in which the game finds somebody's path anew is waited out, and each stage takes as
                // long as all three need for a tenth of a metre, however fast the pictures come.
                IEnumerator Onward(string what, float metres)
                {
                    var from = walkers.Select(unit => unit.Position).ToArray();
                    return PlanWait(() =>
                    {
                        for (var i = 0; i < 3; i++)
                        {
                            if (!ReferenceEquals(Ride(walkers[i]), on[i])) throw new InvalidOperationException("The walk of " + PlanName(walkers[i]) + " was replaced or over " + what);
                            if (BannerDistance(walkers[i].Position, on[i].Target) < .8f) throw new InvalidOperationException("The walk of " + PlanName(walkers[i]) + " was nearly over " + what);
                        }
                        return walkers.Select((unit, i) => !on[i].IsStarted && unit.View.AgentASP.IsReallyMoving && BannerDistance(unit.Position, from[i]) >= metres).All(yes => yes);
                    }, 5, "all three walking on " + what);
                }
                walk["left"] = new JArray(left);
                walk["targets"] = new JArray(on.Select(order => StrikeXYZ(order.Target)));
                End(walk);

                var hover = Stage("hover", Input("select", () => Select(actor, friend)));
                hover["selected"] = Selected();
                Does(hover, "on", () => Hover(true));
                hover["highlighted"] = trap.Highlighted;
                hover["priority"] = new ClickMapObjectHandler().GetPriority(trap.gameObject, at);
                yield return Onward("while the mouse rested on the trap", .1f);
                Does(hover, "off", () => Hover(false));
                hover["highlightedAfter"] = trap.Highlighted;
                hover["hovers"] = new JArray(watch.Hovers);
                End(hover);

                var refused = Stage("refused", Input("select", () => Select(friend)));
                Click(refused, friend);
                yield return Onward("after the refused order", .1f);
                End(refused);

                var click = Stage("click", Input("select", () => Select(actor, friend)));
                friendStood = friend.Position;
                Click(click, actor);
                Friend(click);
                if (then != null)
                {
                    yield return Closing(click, 1f);
                    Does(click, "select rider", () => Select(actor));
                    click["calledOffBy"] = Selected();
                    // The live way at this very moment, and the order it carries.
                    click["carrying"] = new JObject { ["move"] = CavalierPlanTrace.Id(carrying), ["order"] = CavalierPlanTrace.Id(director.CommandCarriedBy(carrying)), ["finished"] = carrying.IsFinished,
                        ["installed"] = ReferenceEquals(carrying, director.ApproachMove) && mover.Commands.Raw.Contains(carrying), ["moving"] = mover.View.AgentASP.IsReallyMoving, ["closed"] = Math.Round(carriedFrom - BannerDistance(mover.Position, at), 3) };
                    click["interrupted"] = StrikeXYZ(mover.Position);
                    click["calledOff"] = Time.frameCount;
                    calledOffAt = mover.Position;
                    click["pending"] = CavalierPlanTrace.Id(Waiting(actor));
                    if (then == "walk")
                    {
                        Does(click, "call off", () => ClickGroundHandler.MoveSelectedUnitsToPoint(start, false));
                        var ride = Ride(mover);
                        if (ride == null) throw new InvalidOperationException("The ground order gave the pair no ride");
                        click["ride"] = new JObject { ["order"] = CavalierPlanTrace.Id(ride), ["to"] = StrikeXYZ(ride.Target), ["asked"] = StrikeXYZ(start) };
                    }
                    else Does(click, "call off", () => { if (then == "hold") SelectionManager.Instance.Hold(); else SelectionManager.Instance.Stop(); });
                }
                yield return Rest(click, "the click on the trap");
                Outcome(click);
                End(click);
                if (then != null)
                {
                    var again = Stage("again", Input("select", () => Select(actor, friend)));
                    Click(again, actor);
                    yield return Rest(again, "the second click on the trap");
                    Outcome(again);
                    End(again);
                }
                result["trap"]["after"] = trap.TrapActive;
                result["trap"]["shown"] = trap.Data.IsInGame;
                // The watch lets go before the trap does.
                Deaf();
                for (var i = 0; i < hands.Length; i++) Rank(i);
                RemoveActor();
                RemoveTrap();
                RemoveZone();
                yield return PlanWait(() => trap == null && zone == null && Gone(), 5, "the trap is removed");
                result["removed"] = true;
            }
            finally
            {
                // In this order: an order for the trap must be over before the trap goes. Who was put where stays as it is: the run's own world ends with it.
                PlanTeardown.Release(Deaf, ReturnWhenClear, coldFailures.Add, crew.Select(unit => new KeyValuePair<string, Action>("Plan trap orders", () => Retire(unit))).Concat(new[]
                {
                    new KeyValuePair<string, Action>("Plan trap mouse", () => { if (hovering && trap != null) Hover(false); }),
                    new KeyValuePair<string, Action>("Plan trap actor", RemoveActor),
                    new KeyValuePair<string, Action>("Plan trap", RemoveTrap),
                    new KeyValuePair<string, Action>("Plan trap ground", RemoveZone),
                    new KeyValuePair<string, Action>("Plan trap skill of the rider", () => Rank(0)),
                    new KeyValuePair<string, Action>("Plan trap skill of the friend", () => Rank(1)),
                    new KeyValuePair<string, Action>("Plan trap skill of the animal", () => Rank(2))
                }).ToArray());
            }
        }
    }
}
