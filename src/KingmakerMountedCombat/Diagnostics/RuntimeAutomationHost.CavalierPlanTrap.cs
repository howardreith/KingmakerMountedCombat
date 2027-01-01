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
        // What the game itself reports of this one trap: who tried it and how that ended, or why nobody was allowed to.
        private sealed class PlanTrapWatch : IDisarmTrapHandler, IInteractionRestrictionHandler, IMouseHoverHandler, IGlobalSubscriber
        {
            private readonly TrapObjectView trap;
            private readonly Action<UnitEntityData, string> seen;
            internal readonly JArray Hovers = new JArray();
            internal PlanTrapWatch(TrapObjectView trap, Action<UnitEntityData, string> seen) { this.trap = trap; this.seen = seen; }
            // The game's own word that the mouse came onto this trap or left it. It is sent before the trap hears it, so the highlight is still the earlier one.
            public void OnHoverObjectChanged(GameObject oldHover, GameObject newHover)
            {
                if (ReferenceEquals(oldHover, trap.gameObject)) Hovers.Add(new JObject { ["what"] = "off", ["frame"] = Time.frameCount, ["highlighted"] = trap.Highlighted });
                if (ReferenceEquals(newHover, trap.gameObject)) Hovers.Add(new JObject { ["what"] = "on", ["frame"] = Time.frameCount, ["highlighted"] = trap.Highlighted });
            }
            private void Saw(UnitEntityData unit, TrapObjectView view, string what) { if (ReferenceEquals(view, trap)) seen(unit, what); }
            public void HandleDisarmTrapSuccess(UnitEntityData unit, TrapObjectView view) => Saw(unit, view, "disarmed");
            public void HandleDisarmTrapFail(UnitEntityData unit, TrapObjectView view) => Saw(unit, view, "failed");
            public void HandleDisarmTrapCriticalFail(UnitEntityData unit, TrapObjectView view) => Saw(unit, view, "set off");
            public void HandleCantDisarmTrap(UnitEntityData unit, TrapObjectView view) => Saw(unit, view, "not allowed");
            public void HandleMissingTheiverySkill(UnitEntityData unit, MapObjectView view) => Saw(unit, view as TrapObjectView, "no skill");
            public void HandleAlreadyTriedToUnlock(UnitEntityData unit, MapObjectView view) { }
        }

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
            var start = PlanLanePoint(0f);
            var bystanders = game.State.Units.Where(u => u.IsInGame && u.View != null && u != friend && u != other && u != actor && u != mover).ToArray();
            var refusals = new SortedDictionary<string, int>(StringComparer.Ordinal);
            bool Refuse(string why) { int n; refusals.TryGetValue(why, out n); refusals[why] = n + 1; return false; }
            float Near(Vector3 point, Vector3 from, Vector3 to)
            {
                var way = PlanFlat(to - from);
                return PlanFlat(point - from - way * Mathf.Clamp01(Vector3.Dot(PlanFlat(point - from), way) / way.sqrMagnitude)).magnitude;
            }
            bool Free(Vector3 from, Vector3 to)
            {
                if (ObstacleAnalyzer.TraceAlongNavmesh(from, to) != to) return Refuse("the ground between");
                // The trap is not to be walked over, and the pair needs its own room at the beginning.
                if (Near(at, from, to) < radius + 2f) return Refuse("the trap");
                if (Near(mover.Position, from, to) < mover.View.Corpulence + 1f) return Refuse("the pair");
                var blocker = bystanders.FirstOrDefault(u => Near(u.Position, from, to) < u.View.Corpulence + 1f);
                return blocker == null || Refuse(PlanName(blocker) ?? blocker.CharacterName);
            }
            IEnumerable<Vector3> SpotsBeside(int widest) =>
                from width in Enumerable.Range(5, widest - 4).Select(n => n * .5f)
                from back in new[] { 0f, 1f, 2f, 3f, 4f, 6f, 8f, -1f, -2f }
                from hand in new[] { 1f, -1f }
                select mover.Position + side * (hand * width) - along * back;
            InvalidOperationException Nowhere(string what) =>
                new InvalidOperationException("No free way for " + what + ": " + string.Join(", ", refusals.Select(pair => pair.Key + " " + pair.Value)));
            Vector3[] beside = null, apart = null;
            foreach (var place in SpotsBeside(12))
            {
                Vector3 from, to;
                if (!PlanGround(place, out from)) { Refuse("no ground"); continue; }
                var way = PlanFlat(start - from);
                if (way.magnitude < 6f) { Refuse("too near to the start"); continue; }
                if (!PlanGround(from + way.normalized * 5f, out to)) { Refuse("no ground ahead"); continue; }
                if (Free(from, to)) { beside = new[] { from, to }; break; }
            }
            if (beside == null) throw Nowhere("the friend");
            result["friend"] = StrikeXYZ(beside[0]);
            refusals.Clear();
            foreach (var place in SpotsBeside(30))
            {
                Vector3 from, to;
                if (!PlanGround(place, out from)) { Refuse("no ground"); continue; }
                foreach (var angle in new[] { 180f, 135f, 225f, 90f, 270f, 45f, 315f, 0f })
                {
                    if (!PlanGround(from + Quaternion.Euler(0f, angle, 0f) * along * 7f, out to)) { Refuse("no ground ahead"); continue; }
                    // Clear of the ways of the friend and of the pair over its whole length.
                    if (Enumerable.Range(0, 8).Select(n => Vector3.Lerp(from, to, n / 7f)).Any(point => Near(point, beside[0], start) < other.View.Corpulence + 1f || Near(point, mover.Position, start) < other.View.Corpulence + 1f)) { Refuse("the others' way"); continue; }
                    if (Free(from, to)) { apart = new[] { from, to }; break; }
                }
                if (apart != null) break;
            }
            if (apart == null) throw Nowhere("the animal");
            friend.Position = beside[0];
            other.Position = apart[0];
            result["other"] = StrikeXYZ(apart[0]);
            result["otherTo"] = StrikeXYZ(apart[1]);
            yield return PlanFrames(5);

            var main = game.State.LoadedAreaState.MainState;
            var body = new GameObject("KMC plan trap");
            body.SetActive(false);
            body.transform.position = at;
            var shape = body.AddComponent<ScriptZoneCylinder>();
            shape.Radius = radius;
            var zone = body.AddComponent<ScriptZone>();
            zone.UniqueId = Guid.NewGuid().ToString();
            zone.OnUnitEntered = new ScriptZone.UnitEvent();
            zone.OnUnitExited = new ScriptZone.UnitEvent();
            body.SetActive(true);
            TrapObjectView trap = null;
            PlanTrapWatch watch = null;
            var trickery = new[] { actor, friend, other }.Select(unit => unit.Stats.SkillThievery).ToArray();
            var ranks = trickery.Select(stat => stat.BaseValue).ToArray();
            void Remove()
            {
                if (trap != null && trap.Data != null)
                {
                    trap.Actor?.Destroy();
                    trap.Data.Destroy();
                }
                if (zone != null && zone.Data != null) zone.Data.Destroy();
                else if (zone != null) UnityEngine.Object.Destroy(zone.gameObject);
            }
            void Ranks() { for (var i = 0; i < trickery.Length; i++) trickery[i].BaseValue = ranks[i]; }
            try
            {
                game.EntityCreator.SpawnEntityWithView(zone, main);
                yield return PlanWait(() => game.State.MapObjects.Any(thing => ReferenceEquals(thing.View, zone)), 5, "the trap's ground");
                var kind = BlueprintRoot.Instance.RE.TrapsForRandomEncounters.Where(k => k != null).OrderBy(k => k.DisableDC).ThenBy(k => k.AssetGuid, StringComparer.Ordinal).First();
                trap = game.EntityCreator.SpawnTrap(kind, zone, main, null, Guid.NewGuid()).View;
                var attempts = new JArray();
                var stages = new JArray();
                result["attempts"] = attempts;
                result["stages"] = stages;
                // Mounted Combat's own count of the ways on which the mount carried the rider to something, and the one under way.
                var director = ReferenceEquals(mover, actor) ? null : relationship.World.ForActor(actor).Combat.Interactions;
                var carried = new PlanWayWatch(() => director?.ApproachMove, move => director?.CommandCarriedBy(move), PlanName);
                watch = new PlanTrapWatch(trap, (unit, what) =>
                {
                    var row = PlanUseRow(unit, what, actor, mover);
                    row["trapActive"] = trap.TrapActive;
                    // The way still under way at this moment; 0 once the mount has been let go.
                    row["way"] = carried.Live;
                    row["walk"] = CavalierPlanTrace.Id(mover.Commands.Raw.OfType<UnitMoveTo>().FirstOrDefault(order => !order.IsFinished));
                    attempts.Add(row);
                });
                EventBus.Subscribe(watch);
                // A bare failure is possible, setting it off is not: nobody is to be hurt before the next step. The die is the game's.
                trickery[1].BaseValue = 0;
                trickery[2].BaseValue = 0;
                trickery[0].BaseValue = 1;
                trickery[0].BaseValue += Math.Max(0, kind.DisableDC - kind.DisableTriggerMargin - trickery[0].ModifiedValue);
                yield return PlanFrames(5);
                trap.Data.IsPerceptionCheckPassed = true;
                var part = trap.GetComponent<DisableTrapInteractionComponent>();
                result["trap"] = new JObject
                {
                    ["kind"] = CavalierPlanTrace.Of(kind), ["dc"] = trap.Data.DisableDC, ["margin"] = kind.DisableTriggerMargin, ["radius"] = radius,
                    ["trickery"] = trickery[0].ModifiedValue, ["armed"] = trap.TrapActive, ["revealed"] = trap.Data.IsRevealed, ["usable"] = part.CanInteract()
                };
                // The game's rule adds the difficulty's own number to the trap's.
                result["trap"]["dcShift"] = BlueprintRoot.Instance.DifficultyList.GetAdjustmentPreset(game.Player.Difficulty.StatsAdjustmentsType).SkillCheckDCBonus;
                JArray Places() => new JArray(StrikeXYZ(mover.Position), StrikeXYZ(friend.Position), StrikeXYZ(other.Position));
                // The walk each of the three is on, by the trace's number of the order; 0 for none.
                int Walk(UnitEntityData unit) => CavalierPlanTrace.Id(unit.Commands.Raw.OfType<UnitMoveTo>().FirstOrDefault(order => !order.IsFinished));
                JArray Walks() => new JArray(Walk(mover), Walk(friend), Walk(other));
                // Whether each of them really moves, and whether the walk has "started": the game starts a walk when it has arrived.
                var walkers = new[] { mover, friend, other };
                JArray Moving() => new JArray(walkers.Select(unit => unit.View?.AgentASP?.IsReallyMoving == true));
                JArray Arrived() => new JArray(walkers.Select(unit => unit.Commands.Raw.OfType<UnitMoveTo>().Any(order => !order.IsFinished && order.IsStarted)));
                JObject Stage(string what)
                {
                    var stage = new JObject { ["what"] = what, ["frame"] = Time.frameCount, ["from"] = Places(), ["walks"] = Walks(), ["moving"] = Moving(), ["arrived"] = Arrived(), ["seenBefore"] = attempts.Count, ["approaches"] = new JArray(),
                        ["binds"] = director?.BindCount, ["terminals"] = director?.TerminalCount };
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
                    stage["endFrame"] = Time.frameCount;
                    stage["seen"] = attempts.Count - (int)stage["seenBefore"];
                    stage["mounted"] = PlanMounted(actor);
                    stage["idle"] = new JArray(PlanQuiet(actor) && PlanQuiet(mover), PlanQuiet(friend), PlanQuiet(other));
                }
                UnitInteractWithObject Waiting(UnitEntityData unit) =>
                    unit.Commands.Standard is UnitInteractWithObject order && ReferenceEquals(order.Interaction, part) && !order.IsStarted && !order.IsFinished ? order : null;
                void Select(params UnitEntityData[] units)
                {
                    for (var i = 0; i < units.Length; i++) SelectionManager.Instance.SelectUnit(units[i].View, i == 0, true, false);
                }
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
                // Quiet for two seconds, so that something late would still be seen.
                IEnumerator Rest(JObject stage, string what)
                {
                    var since = elapsedSeconds;
                    return PlanWait(() =>
                    {
                        Carried(stage);
                        if (!PlanQuiet(actor) || !PlanQuiet(mover) || !PlanQuiet(friend) || !PlanQuiet(other)) since = elapsedSeconds;
                        return elapsedSeconds - since > 2;
                    }, 30, what);
                }
                IEnumerator Going(UnitEntityData unit, float metres, string what, JObject stage = null)
                {
                    var from = unit.Position;
                    return PlanWait(() => { if (stage != null) Carried(stage); return BannerDistance(unit.Position, from) >= metres; }, 10, what);
                }

                var walk = Stage("walk");
                Select(actor, friend);
                ClickGroundHandler.MoveSelectedUnitsToPoint(PlanOnSurface(PlanLanePoint(0f)), false);
                yield return Going(friend, .6f, "the friend's walk");
                yield return Going(mover, .3f, "the pair's walk");
                Select(other);
                ClickGroundHandler.MoveSelectedUnitsToPoint(apart[1], false);
                yield return Going(other, .3f, "the animal's own walk");
                End(walk);

                var hover = Stage("hover");
                Select(actor, friend);
                // What the game's pointer does when the object under it changes (PointerController.Tick calls exactly this): it tells everybody, and the trap's own parts.
                var pointer = game.ClickEventsController;
                var change = typeof(PointerController).GetMethod("OnHoverChanged", BindingFlags.Instance | BindingFlags.NonPublic);
                change.Invoke(pointer, new object[] { pointer.PointerOn, trap.gameObject });
                hover["highlighted"] = trap.Highlighted;
                hover["priority"] = new ClickMapObjectHandler().GetPriority(trap.gameObject, at);
                yield return PlanFrames(4);
                change.Invoke(pointer, new object[] { trap.gameObject, pointer.PointerOn });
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
                    click["pending"] = CavalierPlanTrace.Id(Waiting(actor));
                    Select(actor);
                    if (then == "walk") ClickGroundHandler.MoveSelectedUnitsToPoint(PlanOnSurface(PlanLanePoint(0f)), false);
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
                Ranks();
                Remove();
                yield return PlanWait(() => trap == null && zone == null, 5, "the trap is removed");
                result["removed"] = true;
            }
            finally
            {
                PlanTeardown.Release(() => { if (watch != null) EventBus.Unsubscribe(watch); }, ReturnWhenClear, coldFailures.Add,
                    new KeyValuePair<string, Action>("Plan trap", () => { if (trap != null || zone != null) Remove(); }),
                    new KeyValuePair<string, Action>("Plan trap skills", Ranks));
            }
        }
    }
}
