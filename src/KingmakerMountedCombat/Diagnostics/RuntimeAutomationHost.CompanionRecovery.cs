using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Controllers.Clicks;
using Kingmaker.Controllers.Rest;
using Kingmaker.Controllers.Rest.State;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.GameModes;
using Kingmaker.UI.RestCamp;
using Kingmaker.UnitLogic;
using Kingmaker.View;
using Kingmaker.View.MapObjects;
using KingmakerMountedCombat.Domain;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Companion recovery (lab-only): the steps of a native plan that bring a companion to its death and the party to a real rest. A rest here is
    // the game's own party rest from the rest button to the end of the camp (or, at Oleg's, to the end of the area's own rest scene); the older
    // step "rest" is an injected ApplyRest of one actor and shows nothing about recovery. Nothing in this file revives, heals or moves a unit,
    // or touches a death flag. What it arranges (the death settings, rations, one quiet night, no autosave, the area) is recorded as injected.
    internal sealed partial class RuntimeAutomationHost
    {
        // Two plain areas of the game that allow a rest: a wilderness encounter map with nobody and no script on it, and Oleg's trading post,
        // whose rest button plays the area's own scene. Each is reached by the game's own area change, which asks for no autosave.
        private static readonly Dictionary<string, string[]> RecoveryAreas = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            // Where the foundation save stands: a save is written only there. No rest is allowed there, and none is ever asked for.
            { "home", new[] { "43c280d4c00933545a3ae91372f4efda", "c49315fe499f0e5468af6f19242499a2" } },
            { "field", new[] { "929dc89f0dcb5124aafb0b6dd933034f", "15204920895b4c54a9ac88c58cff10bf" } },
            { "olegs", new[] { "fd225a93828d26449803a4847947f8c1", "ead426a6c23d39548a670ee515d77df4" } }
        };
        // The flag that gives Oleg's its rest scene in play, once the bandits' attack is over (value 2).
        private const string RecoveryOlegsState = "9f2d1af5a6b262f4fb7cc00734da2b44";
        private NativeDeathPolicyLease planPolicy;
        private NativeAutosaveLease planAutosave;
        // Kept from the death settings of a plan, or from before the load of a recovery save, to the end of the run (CompanionRecoveryLog.cs).
        private CompanionRecoveryLog planLog;
        // The frame of the newest look at the living: what a rest finds is looked at in a later one.
        private int planLooked;
        // A companion that is to die leaves the common AI lease first; its AI is held here until it lives again, or the plan ends.
        // There is none until a plan declares its first death; every other plan, and the offline plan worlds, never have one.
        private Dictionary<UnitEntityData, bool> planFallen;

        // ---- the death settings

        // permanent: the dead stay dead after the fight and there is no Death's Door; door: they stay dead, the first death is Death's Door;
        // rise: they get up after the fight. Only the cached setting is held; the player's stored one is neither read as another nor written.
        private IEnumerator PlanPolicy(string death, JObject result)
        {
            if (planPolicy != null || !PlanPeace(Game.Instance)) throw new InvalidOperationException("The death settings are set once, in peace");
            if (planLog == null) plan["life"] = PlanOpenLog(PlanName);
            planPolicy = new NativeDeathPolicyLease(death == "rise", death == "door");
            result["injected"] = true;
            result["death"] = death;
            result["policy"] = planPolicy.Capture();
            return PlanFrames(2);
        }

        // ---- a death

        // The change is declared to kill the unit by the game's own life controller. The step waits for that death, never sets it.
        private IEnumerator PlanFatal(JObject step, UnitEntityData unit, JObject result, Func<IEnumerator> change)
        {
            if ((bool?)step["kills"] != true) { yield return change(); yield break; }
            if (planPolicy == null || unit.Descriptor.State.IsDead) throw new InvalidOperationException("A declared death needs a living unit under declared death settings");
            if (fixturePair != null && fixturePair.Contains(unit))   // a loading run leases nobody's AI
            {
                PlanLease(fixturePair.Where(member => member != unit).ToArray());
                (planFallen = planFallen ?? new Dictionary<UnitEntityData, bool>()).Add(unit, (bool)PartyAi.GetValue(unit));
                unit.IsAIEnabled = false;
            }
            var both = new[] { unit.Descriptor.Master.Value, unit }.Where(one => one != null).ToArray();
            try
            {
                yield return change();
                result["hurt"] = PlanLives(both);
                var enough = !Game.Instance.Player.Difficulty.TrueDeath || Game.Instance.Player.Difficulty.DeathDoorCondition;
                yield return PlanWait(() => unit.Descriptor.State.IsDead && (enough || unit.Descriptor.State.IsFinallyDead), 20, "the native death");
                result["killed"] = PlanLife(unit);
                result["left"] = PlanLives(both);
            }
            finally
            {
                // A death that never came leaves both as they were last: hurt and not awake, up again, or gone.
                if (result["killed"] == null) { try { result["last"] = PlanLives(both); } catch (Exception error) { result["last"] = error.GetType().Name + ": " + error.Message; } }
            }
        }

        // Before each step: a companion the game has brought back takes its place in the common lease again.
        private void PlanRejoin(string step)
        {
            if (planLog != null) planLog.Step = step;
            if (planFallen == null) return;
            foreach (var unit in planFallen.Keys.Where(unit => unit.IsInState && unit.Descriptor.State.IsConscious && !unit.Descriptor.State.IsFinallyDead && unit.Commands.Empty).ToArray())
            {
                unit.IsAIEnabled = planFallen[unit];
                planFallen.Remove(unit);
                PlanLease(fixturePair.Concat(new[] { unit }).ToArray());
            }
        }

        // On every path out of a plan: the AI of whoever stayed dead, the death settings and the autosave setting, each whatever became of the others.
        private void PlanRecoveryBack()
        {
            if (planPolicy == null && planAutosave == null && planLog == null) return;   // no death is declared without the settings
            planFallen = planFallen ?? new Dictionary<UnitEntityData, bool>();
            var receipt = new JObject();
            Exception first = null;
            Action<Action> each = back => { try { back(); } catch (Exception error) { first = first ?? error; } };
            foreach (var pair in planFallen.ToArray()) each(() => { if (pair.Key.IsInState) pair.Key.IsAIEnabled = pair.Value; });
            receipt["fallen"] = new JArray(planFallen.Keys.Select(unit => (object)PlanName(unit)).ToArray());
            planFallen.Clear();
            each(() => { var held = planPolicy; planPolicy = null; if (held != null) try { held.Dispose(); } finally { receipt["policy"] = held.Capture()["restoration"]; } });
            each(() => { var held = planAutosave; planAutosave = null; if (held != null) try { held.Dispose(); } finally { receipt["autosave"] = held.Capture(); } });
            each(() => { var kept = planLog; planLog = null; if (kept != null) try { kept.Dispose(); } finally { receipt["released"] = (bool)kept.Record["released"]; } });
            plan["recovery"] = receipt;
            if (RecoveryReload) bearBoarCold["recovery"] = receipt.DeepClone();
            if (first != null) throw first;
        }

        // ---- what a companion is

        // The engine's counter behind one reader: outside the engine no method that asks it can be compiled, and the offline probe counts its own.
        private static Func<int> planFrames = () => Time.frameCount;
        private static int PlanFrame() => planFrames();

        private JObject PlanOpenLog(Func<UnitEntityData, string> name)
        {
            planLog = new CompanionRecoveryLog(name, PlanFrame, () => Game.Instance.TimeController.GameTime.TotalSeconds, PlanVital, () => Game.Instance.Player.AllCharacters);
            return planLog.Record;
        }

        private JObject PlanVital(UnitEntityData unit) => CompanionRecoveryLog.Vital(unit, relationship?.World.Registry.FindActive(unit)?.Generation);

        // One unit's whole recovery state by native identity: its life, what the game may still do for it at a rest, whose it is, and what it
        // must keep over death and rest. n: the rows of the recovery log written before this look. Read only.
        private JObject PlanLife(UnitEntityData unit)
        {
            var d = unit.Descriptor;
            var attributes = StatTypeHelper.Attributes.Select(type => unit.Stats.GetStat<ModifiableValueAttributeStat>(type)).ToArray();
            var life = PlanVital(unit);
            life.Merge(new JObject
            {
                ["n"] = planLog?.Count, ["frame"] = PlanFrame(), ["seconds"] = Math.Round(Game.Instance.TimeController.GameTime.TotalSeconds, 3),
                ["name"] = unit.CharacterName, ["customName"] = d.CustomName, ["portrait"] = d.UISettings?.PortraitBlueprint?.AssetGuid,
                ["attributeDamage"] = attributes.Sum(stat => stat.Damage), ["attributeDrain"] = attributes.Sum(stat => stat.Drain),
                ["at"] = StrikeXYZ(unit.Position), ["level"] = d.Progression.CharacterLevel, ["experience"] = d.Progression.Experience,
                ["petsOfMaster"] = d.Master.Value == null ? null : new JArray(Game.Instance.Player.AllCharacters.Where(other => ReferenceEquals(other.Descriptor.Master.Value, d.Master.Value)).Select(other => (object)other.UniqueId).ToArray()),
                ["features"] = new JArray(d.Progression.Features.Enumerable.Select(fact => fact.Blueprint.AssetGuid + ":" + fact.GetRank()).OrderBy(text => text, StringComparer.Ordinal).Cast<object>().ToArray()),
                ["buffs"] = new JArray(d.Buffs.Enumerable.Select(buff => buff.Blueprint.AssetGuid).OrderBy(text => text, StringComparer.Ordinal).Cast<object>().ToArray()),
                ["equipment"] = new JArray(d.Body.EquipmentSlots.Where(slot => slot.HasItem).Select(slot => slot.Item.Blueprint.AssetGuid).OrderBy(text => text, StringComparer.Ordinal).Cast<object>().ToArray())
            });
            return life;
        }

        // Everybody the plan names, by name; a unit that is gone from the world is recorded as missing, with what its last object still says.
        private JObject PlanLives(IEnumerable<UnitEntityData> units)
        {
            var rows = new JObject();
            foreach (var unit in units)
            {
                if (unit.IsInState) { rows[PlanName(unit)] = PlanLife(unit); continue; }
                var gone = new JObject { ["missing"] = true, ["n"] = planLog?.Count, ["frame"] = PlanFrame(), ["id"] = unit.UniqueId };
                try { gone["last"] = PlanVital(unit); } catch (Exception error) { gone["last"] = error.GetType().Name; }
                rows[PlanName(unit)] = gone;
            }
            planLooked = PlanFrame();
            return rows;
        }

        // ---- an existing save

        // What a recovery save is for, asked in the frame of the write: its companion lies finally dead, or is up again after a rest of this very plan.
        private string RecoverySaveRefusal(UnitEntityData rider, UnitEntityData mount)
        {
            var state = mount.Descriptor.State;
            if (PlanMounted(rider)) return "the rider is mounted";
            if (request.RunId.Contains("-deadsave-")) return state.IsDead && state.IsFinallyDead ? null : "the companion does not lie finally dead";
            return state.IsConscious && !state.IsFinallyDead && ((JArray)plan["steps"]).Any(row => (string)row["do"] == "camp") ? null : "the companion is not up after a rest";
        }

        // The loaded save, whether its companion lies dead or stands: looked at as loaded and seven seconds later (a load revives nobody), taken to the
        // field, a full rest, a ride; then its death there, a second full rest and a second ride. Every death lasts until a rest. Nothing is written.
        private IEnumerator RecoveryColdSteps(Game game, UnitEntityData rider, UnitEntityData mount)
        {
            var units = game.State.Units.Concat(game.Player.CrossSceneState.AllEntityData.OfType<UnitEntityData>()).Where(unit => unit != null).Distinct().ToArray();
            foreach (var named in new[] { new[] { "owner", request.CavalierCold.OwnerId }, new[] { "ownerMount", request.CavalierCold.PetId }, new[] { "main", request.CavalierCold.MainId } })
            {
                var unit = units.Single(one => one.UniqueId == named[1]);
                planUnits[named[0]] = unit; planNames[unit] = named[0];
            }
            RecoveryColdArrived(game);
            var everybody = planUnits.Values.ToArray();
            var steps = new JArray();
            bearBoarCold["steps"] = steps;
            // As the steps of a plan: each says in which frame it ended.
            Action close = () => { if (steps.Count != 0 && steps.Last["done"] == null) steps.Last["done"] = new JObject { ["f"] = PlanFrame() }; };
            Func<string, string, JObject> begin = (id, kind) =>
            {
                close();
                planLog.Step = id;
                var row = new JObject { ["id"] = id, ["do"] = kind, ["f"] = PlanFrame(), ["result"] = new JObject() };
                steps.Add(row);
                return (JObject)row["result"];
            };
            try
            {
                yield return PlanPolicy("permanent", begin("settings", "policy"));
                var quiet = 0;
                yield return PlanWait(() => { quiet = BearBoarSettled() ? quiet + 1 : 0; return quiet >= 30; }, 60, "the settled restoration");
                bearBoarCold["restoration"] = BearBoarRestoration();
                begin("loaded", "observe")["life"] = PlanLives(everybody);
                var since = game.TimeController.GameTime.TotalSeconds;
                yield return PlanWait(() => game.TimeController.GameTime.TotalSeconds - since >= 7, 40, "seven seconds after the load");
                begin("still", "observe")["life"] = PlanLives(everybody);
                yield return PlanTravel(game, "field", begin("away", "travel"));
                yield return PlanCamp(game, "field", begin("camp", "camp"));
                begin("woke", "observe")["life"] = PlanLives(everybody);
                yield return RecoveryColdRide(rider, begin("up", "mount"), () => begin("off", "dismount"));
                yield return PlanInject(new JObject { ["id"] = "dies", ["do"] = "inject", ["damage"] = 900, ["kills"] = true }, mount, begin("dies", "inject"));
                since = game.TimeController.GameTime.TotalSeconds;
                yield return PlanWait(() => game.TimeController.GameTime.TotalSeconds - since >= 7, 40, "seven seconds after the death");
                begin("lying", "observe")["life"] = PlanLives(everybody);
                yield return PlanCamp(game, "field", begin("camp-again", "camp"));
                begin("woke-again", "observe")["life"] = PlanLives(everybody);
                yield return RecoveryColdRide(rider, begin("up-again", "mount"), () => begin("off-again", "dismount"));
                begin("end", "observe")["life"] = PlanLives(everybody);
            }
            finally
            {
                close();
                PlanRecoveryBack();
            }
            bearBoarCold["final"] = new JObject { ["state"] = BearBoarPair(game, rider, mount) };
            bearBoarCold["restorationAfter"] = BearBoarRestoration();
            bearBoarCold["loads"] = coldIsolation.Authority.AdmittedNativeLoadRequests; bearBoarCold["writes"] = coldIsolation.Authority.AdmittedNativeWriteRequests;
            bearBoarCold["controls"] = ChallengeControlCounters();
            bearBoarCold["finished"] = true;
        }

        private IEnumerator RecoveryColdRide(UnitEntityData rider, JObject up, Func<JObject> off)
        {
            yield return PlanMount(rider, up);
            var since = elapsedSeconds;
            yield return PlanWait(() => elapsedSeconds - since >= 3, 10, "the ride");
            up["held"] = PlanMounted(rider);
            yield return PlanDismount(rider, off());
            yield return PlanWait(() => PlanControlsSettled() && planUnits.Values.All(unit => !unit.IsInState || unit.Commands.Empty), 30, "the pair on foot");
        }

        // ---- the area

        private IEnumerator PlanTravel(Game game, string to, JObject result)
        {
            var enter = ResourcesLibrary.TryGetBlueprint<BlueprintAreaEnterPoint>(RecoveryAreas[to][0]);
            if (enter?.Area == null || enter.Area.AssetGuid != RecoveryAreas[to][1] || enter.Area.IsCapital || to != "home" && !enter.Area.CampingSettings.CampingAllowed || enter.Area == game.CurrentlyLoadedArea ||
                planUnits.Values.Any(PlanMounted) || !PlanPeace(game) || fixtureTargets?.Target != null || challengeBystander?.Target != null || persistence.AreaTransitionPending)
                throw new InvalidOperationException("The declared area is not open to a quiet party on foot");
            result["injected"] = true;
            result["to"] = to; result["from"] = game.CurrentlyLoadedArea.AssetGuid; result["entry"] = enter.AssetGuid; result["autoSave"] = AutoSaveMode.None.ToString();
            result["before"] = PlanLives(planUnits.Values.ToArray());
            var arrived = false;
            var quiet = 0;
            try
            {
                fixtureAdmission?.Travel(enter.Area.AssetGuid);
                bearBoarTravelling = true;
                game.LoadArea(enter, AutoSaveMode.None);
                yield return PlanWait(() =>
                {
                    quiet = game.CurrentlyLoadedArea == enter.Area && game.CurrentMode == GameModeType.Default && !game.CutsceneLock && BearBoarSettled() && planUnits.Values.All(unit => !unit.IsInState || unit.View != null) ? quiet + 1 : 0;
                    return quiet >= 30;
                }, 120, "the settled arrival");
                bearBoarTravelling = false;
                if (fixtureAdmission != null) fixtureAdmission.Arrived(); else RecoveryColdArrived(game, enter.Area.AssetGuid);
                arrived = true;
            }
            finally
            {
                // Only the wait for the declared arrival goes without the run's identities. Whatever ends it early closes the run: nothing after it, its
                // cleanup included, lets the game go on, selects or orders (PlayMayGoOn).
                if (!arrived) { bearBoarTravelling = false; if (fixtureAdmission != null) fixtureAdmission.Astray(); else recoveryAstray = true; }
            }
            // The lane of an earlier arena lies in the area that was left.
            planHome = null;
            result["area"] = game.CurrentlyLoadedArea.AssetGuid;
            result["after"] = PlanLives(planUnits.Values.ToArray());
        }

        // A loading run has no fixture admission: its own identities, in the loaded area and in every one it was taken to.
        private bool RecoveryReload => BearBoarReload && RuntimeRequest.RecoverySave(request.RunId);
        private bool recoveryAstray;
        private string recoveryArea;
        // Before the load: the record of the run stands in its evidence from here on, however early the run ends, and with it the log of the lives, kept
        // by the saved identities, so that a revival while the save loads is seen as well.
        private void RecoveryColdOpen()
        {
            if (!PlanHeld()) throw new InvalidOperationException("The recovery load has no launch phase");
            var cold = request.CavalierCold; var pick = request.BearBoarCold;
            coldEvidence["bearBoarCold"] = bearBoarCold;
            bearBoarCold["producer"] = cold.ProducerRunId; bearBoarCold["riderId"] = pick.RiderId; bearBoarCold["mountId"] = pick.MountId;
            var ids = new Dictionary<string, string> { { pick.RiderId, "rider" }, { pick.MountId, "riderMount" }, { cold.OwnerId, "owner" }, { cold.PetId, "ownerMount" }, { cold.MainId, "main" } };
            bearBoarCold["life"] = PlanOpenLog(unit => { string called; return unit.UniqueId != null && ids.TryGetValue(unit.UniqueId, out called) ? called : null; });
            planLog.Step = "load";
        }

        private void RecoveryColdArrived(Game game, string area = null)
        {
            recoveryArea = area ?? recoveryArea ?? request.CavalierCold.Manual.Area;
            RecoveryColdIdentity(game);
        }

        private void RecoveryColdIdentity(Game game)
        {
            if (recoveryAstray) throw new InvalidOperationException("The declared area change of this run did not arrive");
            if (bearBoarTravelling || recoveryArea == null) return;
            var rider = planUnits["rider"]; var mount = planUnits["riderMount"];
            if (game.CurrentlyLoadedArea?.AssetGuidThreadSafe != recoveryArea || game.Player.MainCharacter.Value?.UniqueId != request.CavalierCold.MainId ||
                rider.UniqueId != request.BearBoarCold.RiderId || mount.UniqueId != request.BearBoarCold.MountId || planUnits["owner"].UniqueId != request.CavalierCold.OwnerId || planUnits["ownerMount"].UniqueId != request.CavalierCold.PetId ||
                new[] { rider, mount, planUnits["owner"], planUnits["ownerMount"] }.Any(unit => unit.Destroyed || unit.ShouldBeDestroyed) ||
                !ReferenceEquals(rider.Descriptor.Pet, mount) || !ReferenceEquals(mount.Descriptor.Master.Value, rider) || !ReferenceEquals(planUnits["owner"].Descriptor.Pet, planUnits["ownerMount"]))
                throw new InvalidOperationException("The loading run's area or actors are not the declared ones");
        }

        // ---- the rest

        private IEnumerator PlanCamp(Game game, string at, JObject result)
        {
            // Companions that follow their owner on their own (the loading run holds no AI) come to rest first.
            yield return PlanWait(() => PlanPeace(game) && PlanIdle() && game.CurrentMode == GameModeType.Default, 20, "a quiet party");
            // What lay before this rest was looked at in an earlier frame, also when the party was quiet at once.
            yield return PlanWait(() => PlanFrame() > planLooked, 20, "a frame after the last look");
            if (game.CurrentlyLoadedArea.AssetGuid != RecoveryAreas[at][1] || planUnits.Values.Any(PlanMounted) || planAutosave != null || planLog == null)
                throw new InvalidOperationException("A rest needs a quiet party on foot in its declared area");
            result["injected"] = true;
            result["at"] = at; result["area"] = game.CurrentlyLoadedArea.AssetGuid;
            result["gameHoursBefore"] = Math.Round(game.TimeController.GameTime.TotalHours, 4);
            result["difficulty"] = new JObject { ["trueDeath"] = game.Player.Difficulty.TrueDeath, ["deathDoor"] = game.Player.Difficulty.DeathDoorCondition, ["removeNegativeEffectsOnRest"] = game.Player.Difficulty.RemoveNegativeEffectsOnRest };
            // This run may write no save: the game's own autosave after a rest asks this setting first.
            planAutosave = new NativeAutosaveLease();
            // The rest is the rows of the log between these two numbers.
            var from = planLog.Count;
            result["from"] = from;
            try
            {
                var phases = new JArray();
                result["phases"] = phases;
                Action watch = () =>
                {
                    var now = game.CurrentMode + "/" + game.RestController.CurrentPhase + "/" + game.UI.RestCampUI?.Mode + "/" + game.CutsceneLock;
                    if (phases.Count == 0 || (string)phases.Last[1] != now) phases.Add(new JArray(PlanFrame(), now));
                };
                result["before"] = PlanLives(planUnits.Values.ToArray());
                if (at == "olegs") yield return PlanCampScene(game, watch, from, result); else yield return PlanCampField(game, watch, from, result);
                var quiet = 0;
                yield return PlanWait(() =>
                {
                    watch();
                    quiet = game.CurrentMode == GameModeType.Default && !game.CutsceneLock && BearBoarSettled() && PlanPeace(game) && PlanIdle() && game.CurrentlyLoadedArea.AssetGuid == RecoveryAreas[at][1] ? quiet + 1 : 0;
                    return quiet >= 60;
                }, 90, "the settled party after the rest");
                result["to"] = planLog.Count;
                result["gameHoursAfter"] = Math.Round(game.TimeController.GameTime.TotalHours, 4);
                // Two looks a second of game time apart: whoever only got up for a moment is seen lying again.
                result["after"] = PlanLives(planUnits.Values.ToArray());
                var since = game.TimeController.GameTime.TotalSeconds;
                yield return PlanWait(() => game.TimeController.GameTime.TotalSeconds - since >= 6, 30, "six seconds after the rest");
                result["later"] = PlanLives(planUnits.Values.ToArray());
            }
            finally
            {
                // A rest that stopped on its way still says how far it came and who lay where.
                if (result["to"] == null) { try { result["to"] = planLog?.Count; result["last"] = PlanLives(planUnits.Values.ToArray()); } catch (Exception error) { result["last"] = error.GetType().Name + ": " + error.Message; } }
                var lease = planAutosave;
                planAutosave = null;
                try { lease?.Dispose(); }
                finally { result["autosave"] = lease?.Capture(); }
            }
            // The party woke in the places of the camp: an earlier arena's lane does not hold any more.
            planHome = null;
        }

        // The player's camp: the rest button, one click on free ground, one click on the camp, the window's own Start and Continue.
        private IEnumerator PlanCampField(Game game, Action watch, int from, JObject result)
        {
            var camping = game.Player.Camping;
            var item = game.BlueprintRoot.RestItem;
            var needed = RestController.CalculateNeededRations(camping.GetMinimumRestTime());
            var had = game.Player.Inventory.Count(item);
            if (had < needed) game.Player.Inventory.Add(item, needed - had);
            camping.DisableRandomEncountersOnce = true;
            var rations = new JObject { ["needed"] = needed, ["had"] = had, ["before"] = game.Player.Inventory.Count(item) };
            result["rations"] = rations;

            RestCampController.ShowRestUI();
            result["pointer"] = game.ClickEventsController.Mode.ToString();
            if (game.ClickEventsController.Mode != PointerMode.RestMarker) throw new InvalidOperationException("The rest button gave no camp to place");
            var handler = game.PlaceRestMarkerHandler;
            var main = game.Player.MainCharacter.Value;
            // Where the whole party can walk to and away from anybody's feet. The game turns a camp when it is placed, so its seats are looked at where
            // it stands. A camp with a seat that cannot be taken is moved on, and so is one to which the party did not come: as a player would do it.
            Func<bool> open = () => game.CurrentMode == GameModeType.Rest && game.UI.RestCampUI.Mode == RestCampController.RestUIMode.CampPreparing;
            var uneven = new JArray();
            var missed = new JArray();
            result["uneven"] = uneven;
            result["missed"] = missed;
            foreach (var spot in PlacementOrigins(main.Position, 5f, 7f, 9f, 12f, 16f, 20f, 25f, 30f, 35f).Where(point => handler.CanPlace(point) && PlanCampReached(game, point)).Take(24).ToArray())
            {
                handler.CursorValid = true;
                result["placed"] = handler.OnClick(null, PlanOnSurface(spot), 0);
                var camp = CampPlaceView.PlayerPlacedInstance;
                if (!(bool)result["placed"] || camp == null) throw new InvalidOperationException("The game placed no camp");
                yield return PlanFrames(5);
                var most = PlanCampUneven(game, camp);
                uneven.Add(Math.Round(most, 2));
                if (most > 1.5f) continue;
                result["camp"] = StrikeXYZ(camp.transform.position);
                camp.GetComponent<RestInteraction>().Interact(main);
                var sent = elapsedSeconds;
                yield return PlanWait(() => { watch(); return open() || elapsedSeconds - sent >= 25; }, 30, "the party at the camp");
                if (open()) break;
                var late = game.Player.ControllableCharacters.Where(unit => unit.Commands.Raw.Any(command => command != null && !command.IsFinished)).ToArray();
                missed.Add(new JObject { ["camp"] = result["camp"].DeepClone(), ["late"] = new JArray(late.Select(unit => (object)new JObject { ["unit"] = PlanName(unit), ["at"] = StrikeXYZ(unit.Position) }).ToArray()) });
                if (missed.Count >= 3) break;
                // An order that replaces a member's old one ends the whole old group's orders, and with them the new ones already given.
                foreach (var unit in late) unit.Commands.InterruptAll();
                yield return PlanFrames(5);
            }
            if (!open()) { game.ClickEventsController.ClearPointerMode(); throw new InvalidOperationException("The party found no camp near it where the rest window opens"); }
            var window = game.UI.RestCampUI;
            // Nobody hunts: an unlucky hunt has its own encounter. The rations come from the stash, as with the window's own switch.
            // (These two members and the Continue button have types of the game's own libraries that this project does not name.)
            ((IList)typeof(CampingState).GetField("Hunters").GetValue(camping)).Clear();
            camping.UseRationsFromStash = true;
            yield return PlanFrames(30);
            watch();
            result["window"] = new JObject { ["hours"] = window.RestTimeline.RestPeriod, ["minimumHours"] = window.RestTimeline.MinimumRestTime, ["startsRest"] = window.RestLog.WantStartRest,
                ["useSpells"] = camping.UseSpells, ["untilHealed"] = camping.RestUntilHealed, ["answer"] = RestController.CanRest(TimeSpan.FromHours(window.RestTimeline.RestPeriod)).ToString() };
            if (!window.RestLog.WantStartRest) throw new InvalidOperationException("The rest window would only let the time pass");
            var onward = (Behaviour)typeof(RestLog).GetField("ContinueButton").GetValue(window.RestLog);
            window.HandleSkipPhase();
            yield return PlanWait(() => { watch(); return window.Mode == RestCampController.RestUIMode.CampProcess && onward.isActiveAndEnabled || planLog.Since(from, "finished") != 0; }, 90, "the end of the evening");
            result["evening"] = PlanLives(planUnits.Values.ToArray());
            result["healedByParty"] = new JArray((game.RestController.CharactersToBeHealedOnRest ?? new List<UnitEntityData>()).Select(unit => (object)PlanName(unit)).ToArray());
            if (planLog.Since(from, "finished") != 0) throw new InvalidOperationException("The rest ended before the night");
            window.HandleSkipPhase();
            yield return PlanWait(() => { watch(); return planLog.Since(from, "finished") != 0; }, 90, "the end of the rest");
            rations["after"] = game.Player.Inventory.Count(item);
            result["quietNightUsed"] = !camping.DisableRandomEncountersOnce;
        }

        // How far the topmost ground lies above any seat that a member of this party gets in this camp: the game's own choice of seats, asked for in its
        // own order, first for the way to the camp (RestInteraction) and then for the posts (MoveParty). The rest of the camp's seats stay empty. A seat's place is found from the walking surface down. A member who walks there climbs what lies on that surface, a rock for one. Up to a metre and a half the game counts only the level
        // distance to a seat (GeometryUtils.MechanicsDistance); from two metres on whoever stands there never counts as arrived, and the rest window
        // stays shut.
        private static float PlanCampUneven(Game game, CampPlaceView camp)
        {
            var most = 0f;
            foreach (var members in new[] { game.Player.GetPartyCharactersForGroupCommand(camp.transform.position, false).ToArray(), game.Player.ControllableCharacters.Where(unit => !unit.Descriptor.State.IsDead).ToArray() })
            {
                var seats = new CampPositionsSelector(camp.gameObject);
                foreach (var member in members)
                {
                    var ground = seats.RequestPosition(member).Position;
                    most = Mathf.Max(most, Mathf.Abs(ground.y - Kingmaker.Utility.GeometryUtils.ProjectToGround(ground).y));
                }
            }
            return most;
        }

        private bool PlanCampReached(Game game, Vector3 point)
        {
            var area = ObstacleAnalyzer.GetArea(point);
            return game.Player.PartyCharacters.All(unit => unit.Value == null || ObstacleAnalyzer.GetArea(unit.Value.Position) == area) &&
                planUnits.Values.All(unit => !unit.IsInState || unit.Descriptor.State.IsDead || ObstacleAnalyzer.GetArea(unit.Position) == area);
        }

        // Oleg's: the same button. The area answers it with its own scene, which starts the game's scripted rest and is over; the camp's
        // window never comes. The one night of everybody follows a frame later, and then the rest's own end.
        private IEnumerator PlanCampScene(Game game, Action watch, int from, JObject result)
        {
            var flag = ResourcesLibrary.TryGetBlueprint<BlueprintUnlockableFlag>(RecoveryOlegsState);
            if (flag == null) throw new InvalidOperationException("Oleg's has no state");
            result["state"] = new JArray(flag.IsUnlocked, flag.IsUnlocked ? flag.Value : 0);
            if (!flag.IsUnlocked || flag.Value != 2) game.Player.UnlockableFlags.SetFlagValue(flag, 2);
            yield return PlanFrames(5);
            RestCampController.ShowRestUI();
            yield return PlanWait(() => { watch(); return planLog.Since(from, "scene") != 0 || game.CutsceneLock; }, 30, "the scene of the rest at Oleg's");
            result["scene"] = true;
            yield return PlanWait(() => { watch(); return planLog.Since(from, "finished") != 0 && !game.CutsceneLock && game.CurrentMode == GameModeType.Default; }, 90, "the end of the rest at Oleg's");
            result["pointer"] = game.ClickEventsController.Mode.ToString();
        }
    }
}
