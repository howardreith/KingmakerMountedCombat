using System;
using System.Collections;
using Kingmaker;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using Kingmaker.View.MapObjects;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        // Who used this one thing, and how often the game asked for its loot to be shown, by the game's own events; not whether a window was seen.
        private sealed class PlanUses : IInteractionHandler, ILootInterractionHandler, IGlobalSubscriber
        {
            private readonly InteractionComponent thing;
            private readonly Action<UnitEntityData, string> seen;
            internal PlanUses(InteractionComponent thing, Action<UnitEntityData, string> seen) { this.thing = thing; this.seen = seen; }
            internal int Shown { get; private set; }
            // The window shows what was opened last.
            internal bool Showing { get; private set; }
            public void OnInteract(UnitEntityData unit, InteractionComponent interaction) { if (ReferenceEquals(thing, interaction)) seen(unit, "used"); }
            public void OnInteractionRestricted(UnitEntityData unit, InteractionComponent interaction) { if (ReferenceEquals(thing, interaction)) seen(unit, "refused"); }
            public void HandleLootInterraction(UnitEntityData unit, EntityViewBase[] objects, LootContainerType containerType, Action closeCallback)
            {
                Showing = Array.Exists(objects, shown => ReferenceEquals(shown, thing.MapObject));
                if (Showing) Shown++;
            }
            public void HandleLootInterraction(UnitEntityData unit, ItemsCollection loot, string lootContainerName) { Showing = false; }
            public void HandleZoneLootInterraction(AreaTransition areaTransition) { Showing = false; }
        }

        // A bag on the lane, made as the game makes one for a dropped item, and what the game reports of it. For a click during a charge.
        private sealed class PlanBag
        {
            private readonly DroppedLoot bag;
            private readonly PlanUses watch;
            private readonly Vector3 at;
            internal readonly JArray Uses = new JArray();
            internal PlanBag(Game game, Vector3 at, BlueprintItem item, Func<UnitEntityData, string, JObject> row)
            {
                this.at = at;
                bag = game.EntityCreator.SpawnEntityView(BlueprintRoot.Instance.Prefabs.DroppedLootBag, at, Quaternion.identity, game.State.LoadedAreaState.MainState);
                watch = new PlanUses(bag.GetComponent<LootComponent>(), (unit, what) => Uses.Add(row(unit, what)));
                EventBus.Subscribe(watch);
                bag.Loot = new ItemsCollection();
                bag.Loot.Add(item);
                bag.IsDroppedByPlayer = true;
            }
            internal bool PeaceOnly => bag.GetComponent<LootComponent>().NotInCombat;
            internal int Shown => watch.Shown;
            internal bool Gone => bag == null;
            internal bool Click() => new ClickMapObjectHandler().OnClick(bag.gameObject, at, 0);
            // Only a window that shows this bag.
            internal void CloseWindow()
            {
                var window = Game.Instance.UI.LootWindowController;
                if (watch.Showing && window != null && window.IsShow) window.Show(false);
            }
            internal void Remove() { if (bag != null) bag.Data?.Destroy(); }
            internal void Forget() => EventBus.Unsubscribe(watch);
        }

        // A mounted charge over a bag that lies on its way; during the ride the player clicks the bag.
        private IEnumerator PlanChargePastBag(Game game, UnitEntityData actor, UnitEntityData target, float lane, BlueprintItem item, JObject result)
        {
            var at = PlanOnSurface(PlanLanePoint(lane));
            var mover = PlanMountOf(actor) ?? actor;
            var bag = new PlanBag(game, at, item, (unit, what) => PlanUseRow(unit, what, actor, mover));
            result["bag"] = new JObject { ["at"] = StrikeXYZ(at), ["peaceOnly"] = bag.PeaceOnly };
            try
            {
                yield return PlanFrames(5);
                yield return PlanCharge(actor, target, false, result, null, "use", bag);
                bag.CloseWindow();
                bag.Remove();
                yield return PlanWait(() => bag.Gone, 5, "the bag is removed");
                result["bag"]["removed"] = true;
                result["bag"]["mounted"] = PlanMounted(actor);
            }
            finally
            {
                ReturnWhenClear("Plan charge bag window", bag.CloseWindow);
                ReturnWhenClear("Plan charge bag", bag.Remove);
                // Last, so that a window that has to stay open for now is still known to be this bag's.
                ReturnWhenClear("Plan charge bag watch", bag.Forget);
            }
        }

        private JObject PlanUseRow(UnitEntityData unit, string what, UnitEntityData actor, UnitEntityData mover)
        {
            var order = unit.Commands.Standard as UnitInteractWithObject;
            return new JObject
            {
                ["by"] = PlanName(unit), ["what"] = what, ["order"] = CavalierPlanTrace.Id(order), ["frame"] = Time.frameCount, ["mounted"] = PlanMounted(actor),
                ["mover"] = StrikeXYZ(mover.Position), ["inReach"] = order?.IsUnitEnoughClose, ["radius"] = order?.ApproachRadius,
                ["riderDistance"] = order == null ? (float?)null : BannerDistance(unit.Position, order.ApproachPoint),
                ["seat"] = BannerDistance(actor.Position, mover.Position), ["riderWalks"] = actor.View.AgentASP.enabled
            };
        }

        // The player clicks a bag that lies on the lane. The bag is made as the game makes one for a dropped item, and the click goes to the
        // game's own click handler. riding: a ground order to that point of the lane is under way when the click comes. then: what the player
        // does once the unit is on its way; after that the unit goes right over the bag, and a second click shows that nothing is stuck.
        private IEnumerator PlanUse(Game game, UnitEntityData actor, float lane, BlueprintItem item, float? riding, string then, JObject result)
        {
            if (!PlanPeace(game)) throw new InvalidOperationException("A thing is used out of combat only");
            var mover = PlanMountOf(actor) ?? actor;
            var at = PlanOnSurface(PlanLanePoint(lane));
            yield return PlanReady(actor, false);
            result["injected"] = true;
            result["at"] = StrikeXYZ(at);
            var uses = new JArray();
            var stages = new JArray();
            result["uses"] = uses;
            result["stages"] = stages;
            var bag = game.EntityCreator.SpawnEntityView(BlueprintRoot.Instance.Prefabs.DroppedLootBag, at, Quaternion.identity, game.State.LoadedAreaState.MainState);
            PlanUses watch = null;
            // Only a window that shows this bag. Once nobody listens any more, nothing is closed that could be another's.
            void CloseWindow()
            {
                var window = game.UI.LootWindowController;
                if (watch != null && watch.Showing && window != null && window.IsShow) window.Show(false);
            }
            try
            {
                watch = new PlanUses(bag.GetComponent<LootComponent>(), (unit, what) => uses.Add(PlanUseRow(unit, what, actor, mover)));
                EventBus.Subscribe(watch);
                // Whether the game would let anybody use it in a fight, which a use during a charge would need.
                result["peaceOnly"] = bag.GetComponent<LootComponent>().NotInCombat;
                bag.Loot = new ItemsCollection();
                bag.Loot.Add(item);
                bag.IsDroppedByPlayer = true;
                yield return PlanFrames(5);
                JObject Stage(string what)
                {
                    var stage = new JObject { ["what"] = what, ["from"] = StrikeXYZ(mover.Position), ["frame"] = Time.frameCount, ["usesBefore"] = uses.Count };
                    stages.Add(stage);
                    return stage;
                }
                void End(JObject stage)
                {
                    stage["to"] = StrikeXYZ(mover.Position);
                    stage["shown"] = watch.Shown;
                    stage["uses"] = uses.Count - (int)stage["usesBefore"];
                    stage["mounted"] = PlanMounted(actor);
                    stage["idle"] = PlanQuiet(actor) && PlanQuiet(mover);
                }
                // The rider's order for this very bag that has not begun.
                UnitInteractWithObject Waiting() =>
                    actor.Commands.Standard is UnitInteractWithObject order && ReferenceEquals(order.Interaction, bag.GetComponent<LootComponent>()) && !order.IsStarted && !order.IsFinished ? order : null;
                void Click(JObject stage)
                {
                    SelectionManager.Instance.SelectUnit(actor.View, true, true, false);
                    stage["clicked"] = new ClickMapObjectHandler().OnClick(bag.gameObject, at, 0);
                    stage["order"] = CavalierPlanTrace.Id(Waiting());
                }
                void Ride(float to)
                {
                    SelectionManager.Instance.SelectUnit(actor.View, true, true, false);
                    ClickGroundHandler.MoveSelectedUnitsToPoint(PlanOnSurface(PlanLanePoint(to)), false);
                }
                // Quiet for two seconds, so that something late would still be seen. strayed: the farthest the mover was from where the
                // stage began; receded: how much farther from the bag than it began.
                IEnumerator Rest(JObject stage, string what)
                {
                    var since = elapsedSeconds;
                    var from = mover.Position;
                    float strayed = 0f, receded = 0f;
                    return PlanWait(() =>
                    {
                        if (!PlanQuiet(actor) || !PlanQuiet(mover)) since = elapsedSeconds;
                        strayed = Math.Max(strayed, BannerDistance(mover.Position, from));
                        receded = Math.Max(receded, BannerDistance(mover.Position, at) - BannerDistance(from, at));
                        stage["strayed"] = strayed;
                        stage["receded"] = receded;
                        CloseWindow();
                        return elapsedSeconds - since > 2;
                    }, 25, what);
                }
                IEnumerator UnderWay(string what)
                {
                    var from = mover.Position;
                    return PlanWait(() => BannerDistance(mover.Position, from) >= 1.2f, 10, what);
                }
                if (riding != null)
                {
                    var ride = Stage("ride");
                    Ride(riding.Value);
                    yield return UnderWay("the ride before the click");
                    End(ride);
                }
                var first = Stage("click");
                Click(first);
                if (then != null)
                {
                    yield return UnderWay("the way to the bag");
                    first["interrupted"] = StrikeXYZ(mover.Position);
                    first["calledOff"] = Time.frameCount;
                    first["pending"] = CavalierPlanTrace.Id(Waiting());
                    if (then == "walk") Ride(0f);
                    else if (then == "hold") SelectionManager.Instance.Hold();
                    else SelectionManager.Instance.Stop();
                }
                yield return Rest(first, "the click on the bag");
                End(first);
                if (then != null)
                {
                    var pass = Stage("pass");
                    Ride(lane);
                    yield return Rest(pass, "the ride over the bag");
                    End(pass);
                    var again = Stage("again");
                    Click(again);
                    yield return Rest(again, "the second click on the bag");
                    End(again);
                }
                bag.Data.Destroy();
                yield return PlanWait(() => bag == null, 5, "the bag is removed");
                result["removed"] = true;
            }
            finally
            {
                if (bag != null)
                {
                    ReturnWhenClear("Plan bag window", CloseWindow);
                    ReturnWhenClear("Plan bag", () => { if (bag != null) bag.Data?.Destroy(); });
                }
                // Last, so that a window that has to stay open for now is still known to be this bag's.
                if (watch != null) ReturnWhenClear("Plan bag watch", () => EventBus.Unsubscribe(watch));
            }
        }
    }
}
