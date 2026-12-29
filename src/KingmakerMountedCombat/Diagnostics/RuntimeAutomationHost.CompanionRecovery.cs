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
using Kingmaker.PubSubSystem;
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
        // A companion that is to die leaves the common AI lease first; its AI is held here until it lives again, or the plan ends.
        // There is none until a plan declares its first death; every other plan, and the offline plan worlds, never have one.
        private Dictionary<UnitEntityData, bool> planFallen;

        // ---- the death settings

        // permanent: the dead stay dead after the fight and there is no Death's Door; door: they stay dead, the first death is Death's Door;
        // rise: they get up after the fight. Only the cached setting is held; the player's stored one is neither read as another nor written.
        private IEnumerator PlanPolicy(string death, JObject result)
        {
            if (planPolicy != null || !PlanPeace(Game.Instance)) throw new InvalidOperationException("The death settings are set once, in peace");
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
            yield return change();
            var enough = !Game.Instance.Player.Difficulty.TrueDeath || Game.Instance.Player.Difficulty.DeathDoorCondition;
            yield return PlanWait(() => unit.Descriptor.State.IsDead && (enough || unit.Descriptor.State.IsFinallyDead), 20, "the native death");
            result["killed"] = PlanLife(unit);
        }

        // Before each step: a companion the game has brought back takes its place in the common lease again.
        private void PlanRejoin()
        {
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
            if (planPolicy == null && planAutosave == null) return;   // no death is declared without the settings
            planFallen = planFallen ?? new Dictionary<UnitEntityData, bool>();
            var receipt = new JObject();
            Exception first = null;
            Action<Action> each = back => { try { back(); } catch (Exception error) { first = first ?? error; } };
            foreach (var pair in planFallen.ToArray()) each(() => { if (pair.Key.IsInState) pair.Key.IsAIEnabled = pair.Value; });
            receipt["fallen"] = new JArray(planFallen.Keys.Select(unit => (object)PlanName(unit)).ToArray());
            planFallen.Clear();
            each(() => { if (planPolicy != null) { planPolicy.Dispose(); receipt["policy"] = planPolicy.Capture()["restoration"]; planPolicy = null; } });
            each(() => { if (planAutosave != null) { planAutosave.Dispose(); receipt["autosave"] = planAutosave.Capture(); planAutosave = null; } });
            plan["recovery"] = receipt;
            if (first != null) throw first;
        }

        // ---- what a companion is

        // One unit's whole recovery state by native identity: its life, what the game may still do for it at a rest, whose it is, and what it
        // must keep over death and rest. Read only.
        private static JObject PlanLife(UnitEntityData unit)
        {
            var d = unit.Descriptor;
            var state = d.State;
            var attributes = StatTypeHelper.Attributes.Select(type => unit.Stats.GetStat<ModifiableValueAttributeStat>(type)).ToArray();
            return new JObject
            {
                ["frame"] = Time.frameCount, ["seconds"] = Math.Round(Game.Instance.TimeController.GameTime.TotalSeconds, 3),
                ["id"] = unit.UniqueId, ["blueprint"] = unit.Blueprint.AssetGuid, ["name"] = unit.CharacterName, ["customName"] = d.CustomName, ["portrait"] = d.UISettings?.PortraitBlueprint?.AssetGuid,
                ["life"] = state.LifeState.ToString(), ["conscious"] = state.IsConscious, ["dead"] = state.IsDead, ["finallyDead"] = state.IsFinallyDead,
                ["deathDoor"] = state.HasCondition(UnitCondition.DeathDoor), ["resurrectOnRest"] = state.ResurrectOnRest.Count, ["forceKill"] = (bool)state.ForceKill,
                ["hp"] = unit.HPLeft, ["damage"] = unit.Damage, ["maxHp"] = unit.Stats.HitPoints.ModifiedValue,
                ["attributeDamage"] = attributes.Sum(stat => stat.Damage), ["attributeDrain"] = attributes.Sum(stat => stat.Drain),
                ["controllable"] = unit.IsDirectlyControllable, ["inGame"] = unit.IsInGame, ["inState"] = unit.IsInState, ["hidden"] = unit.IsHiddenBecauseDead,
                ["view"] = unit.View != null, ["at"] = StrikeXYZ(unit.Position), ["level"] = d.Progression.CharacterLevel, ["experience"] = d.Progression.Experience,
                ["master"] = d.Master.Value?.UniqueId, ["pet"] = d.Pet?.UniqueId,
                ["petsOfMaster"] = d.Master.Value == null ? null : new JArray(Game.Instance.Player.AllCharacters.Where(other => ReferenceEquals(other.Descriptor.Master.Value, d.Master.Value)).Select(other => (object)other.UniqueId).ToArray()),
                ["features"] = new JArray(d.Progression.Features.Enumerable.Select(fact => fact.Blueprint.AssetGuid + ":" + fact.GetRank()).OrderBy(text => text, StringComparer.Ordinal).Cast<object>().ToArray()),
                ["buffs"] = new JArray(d.Buffs.Enumerable.Select(buff => buff.Blueprint.AssetGuid).OrderBy(text => text, StringComparer.Ordinal).Cast<object>().ToArray()),
                ["equipment"] = new JArray(d.Body.EquipmentSlots.Where(slot => slot.HasItem).Select(slot => slot.Item.Blueprint.AssetGuid).OrderBy(text => text, StringComparer.Ordinal).Cast<object>().ToArray())
            };
        }

        // Everybody the plan names, by name; a unit that is gone from the world is recorded as gone.
        private JObject PlanLives(IEnumerable<UnitEntityData> units)
        {
            var rows = new JObject();
            foreach (var unit in units) rows[PlanName(unit)] = unit.IsInState ? PlanLife(unit) : null;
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
            var everybody = planUnits.Values.ToArray();
            var steps = new JArray();
            bearBoarCold["steps"] = steps;
            Func<string, string, JObject> begin = (id, kind) =>
            {
                var row = new JObject { ["id"] = id, ["do"] = kind, ["f"] = Time.frameCount, ["result"] = new JObject() };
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
                PlanRecoveryBack();
                bearBoarCold["recovery"] = plan["recovery"];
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
            result["before"] = PlanLives(planUnits.Values.Where(unit => unit.IsInState).ToArray());
            fixtureAdmission?.Travel(enter.Area.AssetGuid);
            bearBoarTravelling = true;
            game.LoadArea(enter, AutoSaveMode.None);
            var quiet = 0;
            yield return PlanWait(() =>
            {
                quiet = game.CurrentlyLoadedArea == enter.Area && game.CurrentMode == GameModeType.Default && !game.CutsceneLock && BearBoarSettled() && planUnits.Values.All(unit => !unit.IsInState || unit.View != null) ? quiet + 1 : 0;
                return quiet >= 30;
            }, 120, "the settled arrival");
            bearBoarTravelling = false;
            fixtureAdmission?.Arrived();
            // The lane of an earlier arena lies in the area that was left.
            planHome = null;
            result["area"] = game.CurrentlyLoadedArea.AssetGuid;
            result["after"] = PlanLives(planUnits.Values.Where(unit => unit.IsInState).ToArray());
        }

        // ---- the rest

        // Heard from the game itself: whom it brought back, whom it rested, and that the camp came to its end.
        private sealed class RestWitness : IRestFinishedHandler, IUnitResurrectedHandler, IUnitRestHandler, IDisposable
        {
            private readonly Func<UnitEntityData, string> name;
            private readonly IDisposable subscription;
            internal readonly JArray Finished = new JArray(), Resurrected = new JArray(), Rested = new JArray();

            internal RestWitness(Func<UnitEntityData, string> name) { this.name = name; subscription = EventBus.Subscribe(this); }

            private JObject Row(UnitEntityData unit) => new JObject { ["unit"] = name(unit), ["id"] = unit.UniqueId, ["frame"] = Time.frameCount, ["phase"] = Game.Instance.RestController.CurrentPhase.ToString(),
                ["life"] = unit.Descriptor.State.LifeState.ToString(), ["hp"] = unit.HPLeft };

            public void HandleUnitResurrected(UnitEntityData unit) => Resurrected.Add(Row(unit));

            public void HandleUnitRest(UnitEntityData unit) => Rested.Add(Row(unit));

            public void HandleRestFinished(RestStatus status) => Finished.Add(new JObject { ["frame"] = Time.frameCount, ["result"] = status.Result.ToString(), ["succeeded"] = status.RestSucceeded, ["applied"] = status.ApplyRest,
                ["skipped"] = status.SkipTime, ["sleepHours"] = Math.Round(status.SleepTime.TotalHours, 3), ["nightEncounter"] = status.NightRandomEncounter, ["huntingEncounter"] = status.HuntingRandomEncounter,
                ["rationsNeeded"] = status.RationsNeeded, ["special"] = status.SpecialCampingEncounter == null ? null : status.SpecialCampingEncounter.AssetGuid });

            public void Dispose() => subscription.Dispose();
        }

        private IEnumerator PlanCamp(Game game, string at, JObject result)
        {
            // Companions that follow their owner on their own (the loading run holds no AI) come to rest first.
            yield return PlanWait(() => PlanPeace(game) && PlanIdle() && game.CurrentMode == GameModeType.Default, 20, "a quiet party");
            if (game.CurrentlyLoadedArea.AssetGuid != RecoveryAreas[at][1] || planUnits.Values.Any(PlanMounted) || planAutosave != null)
                throw new InvalidOperationException("A rest needs a quiet party on foot in its declared area");
            result["injected"] = true;
            result["at"] = at; result["area"] = game.CurrentlyLoadedArea.AssetGuid;
            result["gameHoursBefore"] = Math.Round(game.TimeController.GameTime.TotalHours, 4);
            result["difficulty"] = new JObject { ["trueDeath"] = game.Player.Difficulty.TrueDeath, ["deathDoor"] = game.Player.Difficulty.DeathDoorCondition, ["removeNegativeEffectsOnRest"] = game.Player.Difficulty.RemoveNegativeEffectsOnRest };
            // This run may write no save: the game's own autosave after a rest asks this setting first.
            planAutosave = new NativeAutosaveLease();
            var witness = new RestWitness(PlanName);
            try
            {
                result["finished"] = witness.Finished; result["resurrected"] = witness.Resurrected; result["rested"] = witness.Rested;
                var phases = new JArray();
                result["phases"] = phases;
                Action watch = () =>
                {
                    var now = game.CurrentMode + "/" + game.RestController.CurrentPhase + "/" + game.UI.RestCampUI?.Mode + "/" + game.CutsceneLock;
                    if (phases.Count == 0 || (string)phases.Last[1] != now) phases.Add(new JArray(Time.frameCount, now));
                };
                result["before"] = PlanLives(planUnits.Values.Where(unit => unit.IsInState).ToArray());
                if (at == "olegs") yield return PlanCampScene(game, watch, witness, result); else yield return PlanCampField(game, watch, witness, result);
                var quiet = 0;
                yield return PlanWait(() =>
                {
                    watch();
                    quiet = game.CurrentMode == GameModeType.Default && !game.CutsceneLock && BearBoarSettled() && PlanPeace(game) && PlanIdle() && game.CurrentlyLoadedArea.AssetGuid == RecoveryAreas[at][1] ? quiet + 1 : 0;
                    return quiet >= 60;
                }, 90, "the settled party after the rest");
                result["gameHoursAfter"] = Math.Round(game.TimeController.GameTime.TotalHours, 4);
                // Two looks a second of game time apart: whoever only got up for a moment is seen lying again.
                result["after"] = PlanLives(planUnits.Values.Where(unit => unit.IsInState).ToArray());
                var since = game.TimeController.GameTime.TotalSeconds;
                yield return PlanWait(() => game.TimeController.GameTime.TotalSeconds - since >= 6, 30, "six seconds after the rest");
                result["later"] = PlanLives(planUnits.Values.Where(unit => unit.IsInState).ToArray());
            }
            finally
            {
                witness.Dispose();
                var lease = planAutosave;
                planAutosave = null;
                lease?.Dispose();
                result["autosave"] = lease?.Capture();
            }
            // The party woke in the places of the camp: an earlier arena's lane does not hold any more.
            planHome = null;
        }

        // The player's camp: the rest button, one click on free ground, one click on the camp, the window's own Start and Continue.
        private IEnumerator PlanCampField(Game game, Action watch, RestWitness witness, JObject result)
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
            // Where the whole party can walk to, and away from anybody's feet.
            var spot = PlacementOrigins(main.Position, 5f, 7f, 9f, 12f, 16f).Where(point => handler.CanPlace(point) && PlanCampReached(game, point)).Cast<Vector3?>().FirstOrDefault();
            if (spot == null) { game.ClickEventsController.ClearPointerMode(); throw new InvalidOperationException("No free ground for a camp near the party"); }
            handler.CursorValid = true;
            result["placed"] = handler.OnClick(null, PlanOnSurface(spot.Value), 0);
            var camp = CampPlaceView.PlayerPlacedInstance;
            if (!(bool)result["placed"] || camp == null) throw new InvalidOperationException("The game placed no camp");
            result["camp"] = StrikeXYZ(camp.transform.position);
            yield return PlanFrames(5);
            camp.GetComponent<RestInteraction>().Interact(main);
            yield return PlanWait(() => { watch(); return game.CurrentMode == GameModeType.Rest && game.UI.RestCampUI.Mode == RestCampController.RestUIMode.CampPreparing; }, 60, "the open rest window");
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
            yield return PlanWait(() => { watch(); return window.Mode == RestCampController.RestUIMode.CampProcess && onward.isActiveAndEnabled || witness.Finished.Count != 0; }, 90, "the end of the evening");
            result["evening"] = PlanLives(planUnits.Values.Where(unit => unit.IsInState).ToArray());
            result["healedByParty"] = new JArray((game.RestController.CharactersToBeHealedOnRest ?? new List<UnitEntityData>()).Select(unit => (object)PlanName(unit)).ToArray());
            if (witness.Finished.Count != 0) throw new InvalidOperationException("The rest ended before the night: " + witness.Finished.ToString(Newtonsoft.Json.Formatting.None));
            window.HandleSkipPhase();
            yield return PlanWait(() => { watch(); return witness.Finished.Count != 0; }, 90, "the end of the rest");
            rations["after"] = game.Player.Inventory.Count(item);
            result["quietNightUsed"] = !camping.DisableRandomEncountersOnce;
        }

        private bool PlanCampReached(Game game, Vector3 point)
        {
            var area = ObstacleAnalyzer.GetArea(point);
            return game.Player.PartyCharacters.All(unit => unit.Value == null || ObstacleAnalyzer.GetArea(unit.Value.Position) == area) &&
                planUnits.Values.All(unit => !unit.IsInState || unit.Descriptor.State.IsDead || ObstacleAnalyzer.GetArea(unit.Position) == area);
        }

        // Oleg's: the same button. The area answers it with its own scene, which rests the whole party at once; the camp's window and its end
        // never come, so each living member's own rest is the proof that it did.
        private IEnumerator PlanCampScene(Game game, Action watch, RestWitness witness, JObject result)
        {
            var flag = ResourcesLibrary.TryGetBlueprint<BlueprintUnlockableFlag>(RecoveryOlegsState);
            if (flag == null) throw new InvalidOperationException("Oleg's has no state");
            result["state"] = new JArray(flag.IsUnlocked, flag.IsUnlocked ? flag.Value : 0);
            if (!flag.IsUnlocked || flag.Value != 2) game.Player.UnlockableFlags.SetFlagValue(flag, 2);
            yield return PlanFrames(5);
            RestCampController.ShowRestUI();
            yield return PlanWait(() => { watch(); return witness.Rested.Count != 0 || game.CutsceneLock; }, 30, "the scene of the rest at Oleg's");
            result["scene"] = true;
            yield return PlanWait(() => { watch(); return witness.Rested.Count != 0 && !game.CutsceneLock && game.CurrentMode == GameModeType.Default; }, 90, "the end of the rest at Oleg's");
            result["pointer"] = game.ClickEventsController.Mode.ToString();
        }
    }
}
