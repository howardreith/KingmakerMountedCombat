using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Loot;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.View;
using Kingmaker.View.MapObjects;
using Kingmaker.View.MapObjects.InteractionRestrictions;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Barding, Sprint 05: the three places with a named suit, entered by the game's own test start of the area. The step "site" looks at the one container, and lets a member of the party
    // walk up to it, open it by the game's own click and take things out of the game's own loot window. The area's enemies are put out of the game first: that is a cleared place, no played one.
    internal sealed partial class RuntimeAutomationHost
    {
        private IEnumerator PlanSite(Game game, JObject step, UnitEntityData unit, JObject result)
        {
            result["injected"] = true;
            var act = (string)step["act"]; result["act"] = act;
            if (act == "offer")
            {
                // From here on the mod offers its suits, as if it had only now been added to the campaign.
                result["before"] = SiteRows(); BardingOffer.Open = true;
                yield return PlanWait(() => SiteRows().Count == BardingFinds.All.Count(row => !row.Former), 10, "the rows of the finds");
                result["after"] = SiteRows(); yield break;
            }
            if (!PlanPeace(game) || !fixtureAdmission.Away) throw new InvalidOperationException("There is no place to look at");
            var find = BardingFinds.All.Single(row => row.Suit == (string)step["find"] && row.Former == (step["former"] != null && (bool)step["former"])); var suit = BardingBlueprintIds.Guid(find.Suit);
            if (act == "retire")
            {
                // As the story does with a place it has done with (MarkAreaFinished): what the game kept of it is thrown away, and its files stay. From another place only.
                var kept = game.State.SavedAreaStates.Where(state => state.Blueprint != null && state.Blueprint.AssetGuid == find.Area).ToArray();
                if (kept.Length != 1 || ReferenceEquals(kept[0], game.State.LoadedAreaState)) throw new InvalidOperationException("The game does not keep that place, or the party is in it");
                result["named"] = new JArray(BardingSites.References(game).Select(name => (object)name).ToArray());
                game.State.SavedAreaStates.Remove(kept[0]);
                result["namedAfter"] = new JArray(BardingSites.References(game).Select(name => (object)name).ToArray()); yield break;
            }
            var container = SiteContainer(game, find); var player = unit ?? game.Player.MainCharacter.Value;
            if (act == "quiet")
            {
                var foes = game.State.Units.Where(foe => SquareStands(foe) && foe.IsPlayersEnemy).ToArray();
                result["foes"] = new JArray(foes.Select(foe => (object)foe.CharacterName).ToArray());
                foreach (var foe in foes) foe.IsInGame = false;
                // The place's own story waits on the ground: whoever walks there starts a talk. That is the road, not the container.
                var zones = game.State.MapObjects.Select(thing => thing.View).OfType<Kingmaker.View.MapObjects.SriptZones.ScriptZone>().Where(zone => zone.Data != null && zone.IsActive).ToArray();
                result["zones"] = new JArray(zones.Select(zone => (object)zone.name).ToArray());
                foreach (var zone in zones) zone.IsActive = false;
                yield return PlanFrames(30); yield break;
            }
            if (act == "clear") { yield return PlanSiteClear(game, player, container, result); yield break; }
            result["before"] = SiteLook(game, find, container, player);
            if (act == "look") yield break;
            if (act != "open") throw new InvalidOperationException("Unknown act " + act);
            result["mounted"] = PlanMounted(player);
            if (!PlanMounted(player)) yield return PlanSiteWalk(player, container, result);
            yield return PlanSiteOpen(game, player, container, (string)step["take"], suit, (string)step["id"], result);
            result["after"] = SiteLook(game, find, container, player);
        }

        // Which of the game's lists has which of the mod's suits.
        private static JArray SiteRows() => new JArray(BardingFinds.All.SelectMany(find => (ResourcesLibrary.TryGetBlueprint<BlueprintLoot>(find.Loot)?.Items ?? new LootEntry[0]).Where(entry => BardingOwn(entry?.Item))
            .Select(entry => (object)(find.Loot + " " + entry.Item.AssetGuid + " " + entry.Count))).ToArray());

        private static LootComponent SiteContainer(Game game, BardingFind find)
        {
            if (game.CurrentlyLoadedArea.AssetGuid != find.Area) throw new InvalidOperationException("This is another place");
            return (LootComponent)game.State.MapObjects.Single(thing => thing.UniqueId == find.Container).View.GetComponent<LootComponent>();
        }

        private static JArray SiteItems(IEnumerable<ItemEntity> items) => new JArray(items.Select(item => new JObject { ["item"] = item.Blueprint.AssetGuid, ["name"] = item.Name, ["count"] = item.Count, ["id"] = CavalierPlanTrace.Id(item) }).ToArray());

        private static JObject SiteLook(Game game, BardingFind find, LootComponent container, UnitEntityData player)
        {
            var thing = container.MapObject.Data; var at = container.transform.position;
            var containers = game.State.MapObjects.Select(other => new { other.UniqueId, Loot = other.View == null ? null : other.View.GetComponent<LootComponent>() }).Where(other => other.Loot != null).ToArray();
            var foes = game.State.Units.Where(foe => SquareStands(foe) && foe.IsPlayersEnemy).ToArray();
            return new JObject
            {
                ["area"] = game.CurrentlyLoadedArea.AssetGuid, ["container"] = thing.UniqueId, ["name"] = container.name, ["at"] = StrikeXYZ(at), ["player"] = StrikeXYZ(player.Position), ["distance"] = Math.Round(BannerDistance(player.Position, at), 2),
                ["lists"] = new JArray(container.LootTables.Select(list => (object)list.Get()?.AssetGuid).ToArray()), ["revealed"] = thing.IsRevealed, ["noticed"] = thing.IsPerceptionCheckPassed, ["usable"] = container.CanInteract(), ["kind"] = container.LootContainerType.ToString(),
                ["unlocked"] = container.Data.AlreadyUnlocked, ["trap"] = container.Trap == null ? null : container.Trap.name,
                ["locks"] = new JArray(container.GetComponents<InteractionRestriction>().Select(SiteLock).ToArray()),
                ["items"] = SiteItems(container.Loot), ["noted"] = BardingSites.Noted(game.Player, find), ["had"] = BardingSites.Had((LootComponent.LootPersistentData)container.Data, find), ["remembers"] = new JArray(BardingSites.Names((LootComponent.LootPersistentData)container.Data).Select(name => (object)name).ToArray()),
                // Wherever else in this place a suit of the mod lies.
                ["elsewhere"] = new JArray(containers.Where(other => other.UniqueId != thing.UniqueId && other.Loot.Loot.Any(item => BardingOwn(item.Blueprint))).Select(other => (object)other.UniqueId).ToArray()),
                ["neighbours"] = new JArray(containers.Where(other => other.UniqueId != thing.UniqueId && BannerDistance(other.Loot.transform.position, at) < 12f).Select(other => new JObject { ["id"] = other.UniqueId, ["at"] = StrikeXYZ(other.Loot.transform.position), ["items"] = SiteItems(other.Loot.Loot) }).ToArray()),
                ["bags"] = SiteItems(game.Player.Inventory.Where(item => BardingOwn(item.Blueprint))), ["money"] = game.Player.Money,
                ["foes"] = foes.Length, ["foesNear"] = foes.Count(foe => BannerDistance(foe.Position, at) < 20f),
                ["references"] = new JArray(BardingSites.References(game).Select(name => (object)name).ToArray())
            };
        }

        private static JObject SiteLock(InteractionRestriction held)
        {
            var data = BardingMember(held, "Data"); var pick = held as DisableDeviceRestriction;
            return new JObject { ["kind"] = held.GetType().Name, ["dc"] = pick == null ? (int?)null : ((DisableDeviceRestriction.DisableDeviceRestrictionData)data).DCOverride == 0 ? pick.DC : ((DisableDeviceRestriction.DisableDeviceRestrictionData)data).DCOverride };
        }

        // What a player clears away first where a place has its container behind something: at the Fort a pile of boxes, one of the game's own checks. The member walks to it, and the game's own
        // click gives the order. How many spots from which the container can be opened there is a way to is read before and after, both times from where the member stood at the boxes.
        private IEnumerator PlanSiteClear(Game game, UnitEntityData player, LootComponent container, JObject result)
        {
            var at = container.transform.position;
            var pile = game.State.MapObjects.Where(thing => thing.View != null).Select(thing => thing.View.GetComponent<InteractionSkillCheck>()).Single(check => check != null && BannerDistance(check.transform.position, at) < 4f);
            var data = (SkillCheckData)pile.Data; var view = pile.MapObject;
            result["pile"] = new JObject { ["id"] = view.Data.UniqueId, ["name"] = pile.name, ["at"] = StrikeXYZ(pile.transform.position), ["skill"] = pile.Skill.ToString(), ["dc"] = data.DCOverride == 0 ? pile.DC : data.DCOverride, ["used"] = data.AlreadyUsed, ["passed"] = data.CheckPassed };
            result["player"] = StrikeXYZ(player.Position); yield return PlanSiteWalk(player, pile, result);
            var stood = player.Position; result["stood"] = StrikeXYZ(stood); result["reach"] = SiteReach(container, stood); var known = new HashSet<string>(game.State.Cutscenes.Select(scene => scene.UniqueId)); var scenes = new Dictionary<string, Kingmaker.AreaLogic.Cutscenes.CutscenePlayerData>();
            Kingmaker.UI.Selection.SelectionManager.Instance.SelectUnit(player.View, true, true, false); yield return PlanFrames(5);
            result["available"] = ClickMapObjectHandler.HasAvailableInteractions(view.gameObject);
            var orders = new HashSet<UnitInteractWithObject>(); var checks = new JArray(); result["checks"] = checks;
            using (Kingmaker.PubSubSystem.EventBus.Subscribe(new SiteLockWatch(checks)))
            {
                result["clicked"] = new ClickMapObjectHandler().OnClick(view.gameObject, view.transform.position, 0);
                yield return PlanWait(() => { foreach (var order in game.Player.Party.SelectMany(member => member.Commands.Raw).OfType<UnitInteractWithObject>()) orders.Add(order); return data.AlreadyUsed && orders.All(order => order.IsFinished); }, 60, "the check at the boxes");
            }
            result["orders"] = new JArray(orders.Select(order => new JObject { ["by"] = order.Executor.UniqueId, ["on"] = order.Interaction.MapObject.Data.UniqueId, ["result"] = order.Result.ToString() }).ToArray());
            result["passed"] = data.CheckPassed; if (!data.CheckPassed) throw new InvalidOperationException("The boxes did not give way: " + checks.ToString(Newtonsoft.Json.Formatting.None));
            // The game takes the boxes away by a small scene of its own, which also sets the party somewhere else a little later. So the step ends when every scene that began here is over and the
            // member has stood still for three seconds.
            var still = elapsedSeconds; var last = player.Position;
            yield return PlanWait(() =>
            {
                foreach (var scene in game.State.Cutscenes) if (!known.Contains(scene.UniqueId)) scenes[scene.UniqueId] = scene;
                if (BannerDistance(last, player.Position) > .05f || !PlanPeace(game) || !PlanIdle() || scenes.Values.Any(scene => !scene.IsFinished)) { last = player.Position; still = elapsedSeconds; }
                return elapsedSeconds - still > 3f && SiteReach(container, stood) > 0;
            }, 60, "the end of the scene at the boxes");
            result["scenes"] = new JArray(scenes.Values.Select(scene => (object)scene.Cutscene.name).ToArray()); result["reachAfter"] = SiteReach(container, stood); result["reachThere"] = SiteReach(container, player.Position); result["playerAfter"] = StrikeXYZ(player.Position);
        }

        // Spots on the walkable ground from which the game lets somebody open it, and to which there is a way from this place.
        private static int SiteReach(LootComponent container, Vector3 from)
        {
            var at = container.transform.position; var near = container.ProximityRadius > 0f ? container.ProximityRadius : 4f; var ground = new Pathfinding.NNConstraint { graphMask = 1 };
            return Enumerable.Range(0, 48).Select(turn => PlanOnSurface(at + Quaternion.Euler(0f, turn * 15f, 0f) * Vector3.forward * (near * (turn / 24 == 0 ? .6f : .9f)))).Select(point => global::AstarPath.active.GetNearest(point, ground)).Where(spot => spot.node != null)
                .Select(spot => spot.clampedPosition).Count(point => BannerDistance(point, at) <= near && PlanJoined(from, point));
        }

        // One ordinary walk to an arm's length from the container. Where the way is shut, the walk says so and the member is set there; the reader does not take that for a way.
        private IEnumerator PlanSiteWalk(UnitEntityData player, Component container, JObject result)
        {
            var at = container.transform.position; var walked = new JObject(); result["walk"] = walked;
            var goals = Enumerable.Range(0, 72).Select(turn => PlanOnSurface(at + Quaternion.Euler(0f, turn * 15f, 0f) * Vector3.forward * (1.2f + turn / 24 * .5f))).Where(point => BannerDistance(point, at) < 3f).ToArray();
            // Points on the walkable ground itself, or the walk ends short of one and never counts as there. The order to open begins only where the member also sees the container, as the game's own order asks
            // (UnitCommand.IsUnitEnoughClose).
            var ground = new Pathfinding.NNConstraint { graphMask = 1 }; Func<Vector3, bool> sees = point => !Kingmaker.Visual.FogOfWar.LineOfSightGeometry.Instance.HasObstacle(point + Kingmaker.Visual.FogOfWar.LineOfSightGeometry.EyeShift, at, container.transform.GetInstanceID());
            goals = goals.Select(point => global::AstarPath.active.GetNearest(point, ground)).Where(spot => spot.node != null).Select(spot => spot.clampedPosition).Where(point => BannerDistance(point, at) < 3f).ToArray();
            var seen = goals.Where(sees).ToArray(); walked["spots"] = goals.Length; walked["seen"] = seen.Length; if (seen.Length != 0) goals = seen;
            Func<Vector3[]> joined = () => goals.Where(point => PlanJoined(player.Position, point)).OrderBy(point => BannerDistance(point, at)).ThenBy(point => BannerDistance(point, player.Position)).ToArray();
            var open = joined();
            if (open.Length == 0)
            {
                // A gate the story opens lies between: the walk begins at the farthest of the game's own entry points on the container's side of it.
                var entries = Kingmaker.View.AreaEnterPoint.Instances.Where(entry => entry != null && entry.Blueprint?.Area == Game.Instance.CurrentlyLoadedArea)
                    .Select(entry => new { entry.Blueprint.name, at = PlanOnSurface(entry.transform.position) }).ToArray();
                walked["entries"] = new JArray(entries.Select(entry => new JObject { ["name"] = entry.name, ["at"] = StrikeXYZ(entry.at), ["joined"] = goals.Any(point => PlanJoined(entry.at, point)) }).ToArray());
                var inside = entries.Where(entry => goals.Any(point => PlanJoined(entry.at, point))).OrderByDescending(entry => BannerDistance(entry.at, at)).FirstOrDefault();
                if (inside != null) { var placed = new JObject { ["name"] = inside.name }; walked["entry"] = placed; yield return PlanPlace(player, inside.at, new JObject(), placed); open = joined(); }
            }
            walked["from"] = StrikeXYZ(player.Position); walked["joined"] = open.Length != 0;
            if (open.Length != 0)
            {
                var goal = open[0]; walked["goal"] = StrikeXYZ(goal); var begun = elapsedSeconds; var still = begun; var last = player.Position; var walk = new UnitMoveTo(goal, .3f) { CreatedByPlayer = true };
                player.Commands.Run(walk);
                yield return PlanWait(() =>
                {
                    if (BannerDistance(last, player.Position) > .5f) { last = player.Position; still = elapsedSeconds; }
                    if (!walk.IsFinished && elapsedSeconds - still > 8f) player.Commands.InterruptAll();
                    return walk.IsFinished && player.Commands.Empty;
                }, 140, "the walk to the container");
                walked["result"] = walk.Result.ToString(); walked["seconds"] = Math.Round(elapsedSeconds - begun, 1); walked["left"] = Math.Round(BannerDistance(player.Position, goal), 2);
            }
            walked["sees"] = sees(player.Position); walked["arrived"] = BannerDistance(player.Position, at) < 3.5f && (seen.Length == 0 || (bool)walked["sees"]);
            if (!(bool)walked["arrived"]) { var carried = new JObject(); walked["carried"] = carried; yield return PlanPlace(player, goals.First(), new JObject(), carried); }
            yield return PlanFrames(30);
        }

        private IEnumerator PlanSiteOpen(Game game, UnitEntityData player, LootComponent container, string take, string suit, string id, JObject result)
        {
            var window = game.UI.LootWindowController; var shots = new JArray(); result["shots"] = shots; var view = container.MapObject;
            Kingmaker.UI.Selection.SelectionManager.Instance.SelectUnit(player.View, true, true, false); yield return PlanFrames(5);
            result["available"] = ClickMapObjectHandler.HasAvailableInteractions(view.gameObject);
            var orders = new HashSet<UnitInteractWithObject>(); var locks = new JArray(); result["checks"] = locks;
            using (Kingmaker.PubSubSystem.EventBus.Subscribe(new SiteLockWatch(locks)))
            using (var overlay = MovementScreenshotCaptureCoordinator.AcquireClosedUmmLease())
            {
                // The place as a player sees it from the camera's own height, before anything is opened: what stands beside the container is for eyes.
                game.UI.GetCameraRig().ScrollToImmediately(container.transform.position); yield return PlanFrames(60); var there = new JArray(); result["there"] = there; yield return PlanWindowShot(overlay, there, id + "-there", "barding");
                result["clicked"] = new ClickMapObjectHandler().OnClick(view.gameObject, view.transform.position, 0); var since = elapsedSeconds;
                yield return PlanWait(() =>
                {
                    foreach (var order in game.Player.Party.SelectMany(member => member.Commands.Raw).OfType<UnitInteractWithObject>()) orders.Add(order);
                    return window.IsShow || elapsedSeconds - since > 3f && orders.All(order => order.IsFinished) && elapsedSeconds - since > 20f;
                }, 60, "the opened container");
                result["orders"] = new JArray(orders.Select(order => new JObject { ["by"] = order.Executor.UniqueId, ["on"] = order.Interaction.MapObject.Data.UniqueId, ["result"] = order.Result.ToString() }).ToArray()); result["near"] = Math.Round(BannerDistance(player.Position, container.transform.position), 2);
                if (!window.IsShow) throw new InvalidOperationException("The container did not open: " + locks.ToString(Newtonsoft.Json.Formatting.None));
                yield return PlanFrames(60);
                try
                {
                    var collector = BardingMember(window, "m_Collector"); var row = ((IEnumerable)BardingMember(collector, "ContextLoot")).Cast<object>().ToArray();
                    result["window"] = new JObject { ["mode"] = window.WindowMode.ToString(), ["containers"] = row.Length, ["bags"] = ((GameObject)BardingMember(window, "m_StashContainer")).activeInHierarchy, ["own"] = row.Length == 1 && ReferenceEquals(BardingMember(row[0], "ItemCollections"), container.Loot), ["title"] = (string)BardingMember(row[0], "DisplayName") };
                    var group = ((IEnumerable)BardingMember(collector, "m_LootObjects")).Cast<object>().First(held => (bool)BardingMember(held, "HasObject"));
                    yield return PlanWindowShot(overlay, shots, id, "barding");
                    if (take == "suit")
                    {
                        // The suit alone by one click on it. The window of such a container has no side for the bags: nothing can go back into it.
                        Component widget = null;
                        yield return BardingFind(group, item => item.Blueprint.AssetGuid == suit && item.HoldingSlot == null, result, found => widget = found);
                        if (widget == null) throw new InvalidOperationException("The loot window does not show the suit");
                        var thing = (ItemEntity)BardingMember(widget, "Item"); result["thing"] = CavalierPlanTrace.Id(thing); result["shown"] = thing.Name; result["identifiedBefore"] = thing.IsIdentified;
                        result["pick"] = BardingClick(widget, 1);
                        yield return PlanWait(() => ReferenceEquals(thing.Collection, game.Player.Inventory), 10, "the suit in the bags");
                        result["shownAfter"] = thing.Name; result["identified"] = thing.IsIdentified;
                    }
                    else if (take == "all")
                    {
                        var button = (Component)BardingMember(collector, "m_ButtonCollectAll"); result["pick"] = BardingTop(button);
                        if ((bool?)result["pick"]["reached"] != true) throw new InvalidOperationException("The button that takes everything is covered");
                        CavalierPublicSteps.PointerClick(button);
                        yield return PlanWait(() => !container.Loot.Any(item => item.IsLootable), 10, "the empty container");
                    }
                    yield return PlanFrames(30);
                    if (window.IsShow) yield return PlanWindowShot(overlay, shots, id + "-then", "barding");
                }
                finally { if (window.IsShow) window.OnButtonClose(); }
                yield return PlanWait(() => !window.IsShow && !window.gameObject.activeSelf, 10, "the closed loot window");
            }
            yield return PlanWait(() => PlanIdle(), 20, "the end of the order");
        }

        // The game's own checks at a lock.
        private sealed class SiteLockWatch : Kingmaker.PubSubSystem.IGlobalRulebookHandler<Kingmaker.RuleSystem.Rules.RuleSkillCheck>, Kingmaker.PubSubSystem.IGlobalRulebookSubscriber
        {
            private readonly JArray rows;
            internal SiteLockWatch(JArray rows) { this.rows = rows; }
            public void OnEventAboutToTrigger(Kingmaker.RuleSystem.Rules.RuleSkillCheck rule) { }
            public void OnEventDidTrigger(Kingmaker.RuleSystem.Rules.RuleSkillCheck rule)
            {
                if (rows.Count < 20) rows.Add(new JObject { ["by"] = rule.Initiator.UniqueId, ["stat"] = rule.StatType.ToString(), ["dc"] = rule.DC, ["d20"] = (int)rule.D20, ["value"] = rule.StatValue, ["passed"] = rule.IsPassed });
            }
        }
    }
}
