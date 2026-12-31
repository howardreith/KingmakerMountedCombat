using System;
using System.Collections;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic.Commands;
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
        private sealed class PlanTrapWatch : IDisarmTrapHandler, IInteractionRestrictionHandler, IGlobalSubscriber
        {
            private readonly TrapObjectView trap;
            private readonly Action<UnitEntityData, string> seen;
            internal PlanTrapWatch(TrapObjectView trap, Action<UnitEntityData, string> seen) { this.trap = trap; this.seen = seen; }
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

            // Two free ways beside the lane, each with its beginning beside the pair and its end toward the start of the lane.
            var taken = 0f;
            Vector3[] Way(float farthest)
            {
                foreach (var width in Enumerable.Range(6, 16).Select(n => n * .5f).Where(w => w <= farthest))
                    foreach (var hand in new[] { 1f, -1f })
                    {
                        if (taken != 0f && Math.Abs(hand * width - taken) < 3f) continue;
                        Vector3 from, to;
                        if (!PlanGround(mover.Position + side * (hand * width), out from) || !PlanGround(from - along * 7f, out to) || ObstacleAnalyzer.TraceAlongNavmesh(from, to) != to ||
                            game.State.Units.Any(u => u.IsInGame && u.View != null && u != friend && u != other && Near(u.Position, from, to) < u.View.Corpulence + 1.5f)) continue;
                        taken = hand * width;
                        return new[] { from, to };
                    }
                throw new InvalidOperationException("No free way beside the lane");
            }
            float Near(Vector3 point, Vector3 from, Vector3 to)
            {
                var way = PlanFlat(to - from);
                return PlanFlat(point - from - way * Mathf.Clamp01(Vector3.Dot(PlanFlat(point - from), way) / way.sqrMagnitude)).magnitude;
            }
            var beside = Way(5f);
            var apart = Way(10.5f);
            friend.Position = beside[0];
            other.Position = apart[0];
            result["friend"] = StrikeXYZ(beside[0]);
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
                watch = new PlanTrapWatch(trap, (unit, what) => { var row = PlanUseRow(unit, what, actor, mover); row["trapActive"] = trap.TrapActive; attempts.Add(row); });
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
                JArray Places() => new JArray(StrikeXYZ(mover.Position), StrikeXYZ(friend.Position), StrikeXYZ(other.Position));
                JObject Stage(string what)
                {
                    var stage = new JObject { ["what"] = what, ["frame"] = Time.frameCount, ["from"] = Places(), ["seenBefore"] = attempts.Count };
                    stages.Add(stage);
                    return stage;
                }
                void End(JObject stage)
                {
                    stage["to"] = Places();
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
                }
                // Quiet for two seconds, so that something late would still be seen.
                IEnumerator Rest(string what)
                {
                    var since = elapsedSeconds;
                    return PlanWait(() =>
                    {
                        if (!PlanQuiet(actor) || !PlanQuiet(mover) || !PlanQuiet(friend) || !PlanQuiet(other)) since = elapsedSeconds;
                        return elapsedSeconds - since > 2;
                    }, 30, what);
                }
                IEnumerator Going(UnitEntityData unit, float metres, string what)
                {
                    var from = unit.Position;
                    return PlanWait(() => BannerDistance(unit.Position, from) >= metres, 10, what);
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
                trap.Highlighted = true;
                hover["priority"] = new ClickMapObjectHandler().GetPriority(trap.gameObject, at);
                yield return PlanFrames(4);
                trap.Highlighted = false;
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
                    yield return Going(mover, 1f, "the way to the trap");
                    click["interrupted"] = StrikeXYZ(mover.Position);
                    click["calledOff"] = Time.frameCount;
                    click["pending"] = CavalierPlanTrace.Id(Waiting(actor));
                    Select(actor);
                    if (then == "walk") ClickGroundHandler.MoveSelectedUnitsToPoint(PlanOnSurface(PlanLanePoint(0f)), false);
                    else if (then == "hold") SelectionManager.Instance.Hold();
                    else SelectionManager.Instance.Stop();
                }
                yield return Rest("the click on the trap");
                End(click);
                if (then != null)
                {
                    var again = Stage("again");
                    Select(actor, friend);
                    Click(again, actor);
                    yield return Rest("the second click on the trap");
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
                if (trap != null || zone != null) ReturnWhenClear("Plan trap", Remove);
                ReturnWhenClear("Plan trap skills", Ranks);
                if (watch != null) ReturnWhenClear("Plan trap watch", () => EventBus.Unsubscribe(watch));
            }
        }
    }
}
