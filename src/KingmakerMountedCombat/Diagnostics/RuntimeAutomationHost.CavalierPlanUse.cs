using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Root;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.PubSubSystem;
using Kingmaker.UI.Selection;
using Kingmaker.View.MapObjects;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        // Who used this one thing, by the game's own event.
        private sealed class PlanUses : IInteractionHandler, IGlobalSubscriber
        {
            private readonly InteractionComponent thing;
            private readonly Action<UnitEntityData, string> seen;
            internal PlanUses(InteractionComponent thing, Action<UnitEntityData, string> seen) { this.thing = thing; this.seen = seen; }
            public void OnInteract(UnitEntityData unit, InteractionComponent interaction) { if (ReferenceEquals(thing, interaction)) seen(unit, "used"); }
            public void OnInteractionRestricted(UnitEntityData unit, InteractionComponent interaction) { if (ReferenceEquals(thing, interaction)) seen(unit, "refused"); }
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
            result["area"] = PlanThings(game, mover);
            var uses = new JArray();
            var stages = new JArray();
            result["uses"] = uses;
            result["stages"] = stages;
            var bag = game.EntityCreator.SpawnEntityView(BlueprintRoot.Instance.Prefabs.DroppedLootBag, at, Quaternion.identity, game.State.LoadedAreaState.MainState);
            var watch = new PlanUses(bag.GetComponent<LootComponent>(), (unit, what) => uses.Add(new JObject
            {
                ["by"] = PlanName(unit), ["what"] = what, ["frame"] = Time.frameCount, ["mounted"] = PlanMounted(actor),
                ["distance"] = BannerDistance(mover.Position, at), ["mover"] = StrikeXYZ(mover.Position)
            }));
            EventBus.Subscribe(watch);
            try
            {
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
                    stage["uses"] = uses.Count - (int)stage["usesBefore"];
                    stage["mounted"] = PlanMounted(actor);
                    stage["idle"] = PlanQuiet(actor) && PlanQuiet(mover);
                }
                void Click(JObject stage)
                {
                    SelectionManager.Instance.SelectUnit(actor.View, true, true, false);
                    stage["clicked"] = new ClickMapObjectHandler().OnClick(bag.gameObject, at, 0);
                }
                void Ride(float to)
                {
                    SelectionManager.Instance.SelectUnit(actor.View, true, true, false);
                    ClickGroundHandler.MoveSelectedUnitsToPoint(PlanOnSurface(PlanLanePoint(to)), false);
                }
                // Quiet for two seconds, so that something late would still be seen.
                IEnumerator Rest(string what)
                {
                    var since = elapsedSeconds;
                    return PlanWait(() => { if (!PlanQuiet(actor) || !PlanQuiet(mover)) since = elapsedSeconds; PlanCloseLoot(game); return elapsedSeconds - since > 2; }, 25, what);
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
                    if (then == "walk") Ride(0f);
                    else if (then == "hold") SelectionManager.Instance.Hold();
                    else SelectionManager.Instance.Stop();
                }
                yield return Rest("the click on the bag");
                End(first);
                if (then == null) yield break;
                var pass = Stage("pass");
                Ride(lane);
                yield return Rest("the ride over the bag");
                End(pass);
                var again = Stage("again");
                Click(again);
                yield return Rest("the second click on the bag");
                End(again);
            }
            finally
            {
                EventBus.Unsubscribe(watch);
                PlanCloseLoot(game);
                if (bag != null) bag.Data?.Destroy();
            }
        }

        private static void PlanCloseLoot(Game game)
        {
            var window = game.UI.LootWindowController;
            if (window != null && window.IsShow) window.Show(false);
        }

        // What else there is to use in this area, nearest first: for a later plan with a door or a chest of the game's own.
        private static JArray PlanThings(Game game, UnitEntityData from) => new JArray(UnityEngine.Object.FindObjectsOfType<InteractionComponent>()
            .Where(thing => thing.isActiveAndEnabled).OrderBy(thing => BannerDistance(thing.transform.position, from.Position)).Take(12)
            .Select(thing => new JObject
            {
                ["type"] = thing.GetType().Name, ["name"] = thing.name, ["distance"] = Math.Round(BannerDistance(thing.transform.position, from.Position), 1),
                ["usable"] = thing.Enabled, ["order"] = thing.Type.ToString()
            }));
    }
}
