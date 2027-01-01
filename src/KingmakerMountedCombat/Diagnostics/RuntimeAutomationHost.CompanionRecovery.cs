using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Area;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Controllers.Clicks;
using Kingmaker.Controllers.Rest;
using Kingmaker.Controllers.Rest.State;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.GameModes;
using Kingmaker.UI.RestCamp;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Parts;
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
            if (planPolicy == null && planAutosave == null && planLog == null && planFallen == null) return;   // no death is declared without the settings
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
                ["ai"] = (bool)PartyAi.GetValue(unit), ["name"] = unit.CharacterName, ["customName"] = d.CustomName, ["portrait"] = d.UISettings?.PortraitBlueprint?.AssetGuid,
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

        // Everybody in the world who belongs to the player's side or to an owner and is not one of the plan's units now: an animal its owner no longer has, a
        // summoned creature. Read only.
        private JArray PlanStrangers(Game game)
        {
            var rows = new JArray();
            foreach (var unit in game.State.Units.Concat(game.Player.CrossSceneState.AllEntityData.OfType<UnitEntityData>()).Concat(game.Player.AllCharacters).Where(unit => unit?.Descriptor != null).Distinct().ToArray())
            {
                var part = unit.Descriptor.Get<UnitPartSummonedMonster>();
                if (planUnits.Values.Any(known => ReferenceEquals(known, unit)) || !unit.IsPlayerFaction && part == null && string.IsNullOrEmpty(unit.Descriptor.Master.UniqueId)) continue;
                var row = PlanVital(unit);
                row["masterId"] = unit.Descriptor.Master.UniqueId; row["summoner"] = part?.Summoner?.UniqueId; row["leaving"] = unit.Destroyed || unit.ShouldBeDestroyed; row["level"] = unit.Descriptor.Progression.CharacterLevel;
                rows.Add(row);
            }
            return rows;
        }

        // The owner's companion rank and what it makes of the animal: where the rank comes from, the level it entitles the animal to, and the level and
        // experience the animal has. Read only; after each level of a retraining, and at both of its ends.
        private const string RecoveryRank = "1670990255e4fe948a863bafd5dbda5d";
        private static JObject PlanRank(UnitEntityData owner)
        {
            var progression = owner.Descriptor.Progression;
            var rank = ResourcesLibrary.TryGetBlueprint<BlueprintFeature>(RecoveryRank);
            if (rank == null) throw new InvalidOperationException("The game has no companion rank");
            var fact = progression.Features.GetFact(rank) as Kingmaker.UnitLogic.Feature;
            var table = Game.Instance.BlueprintRoot.Progression.XPTable;
            var pet = owner.Descriptor.Pet;
            var level = pet?.Descriptor.Progression.CharacterLevel;
            return new JObject
            {
                ["frame"] = PlanFrame(), ["owner"] = owner.UniqueId, ["level"] = progression.CharacterLevel, ["experience"] = progression.Experience, ["rank"] = fact?.GetRank() ?? 0, ["source"] = fact?.Source?.AssetGuid,
                // Every progression of the owner that gives the rank, and the owner's levels at which it does.
                ["givers"] = new JArray(progression.Features.Enumerable.Select(one => one.Blueprint).OfType<BlueprintProgression>().Select(one => new { one.AssetGuid, At = (one.LevelEntries ?? new LevelEntry[0]).Where(entry => entry.Features.Contains(rank)).Select(entry => entry.Level).ToArray() })
                    .Where(one => one.At.Length != 0).Select(one => (object)new JObject { ["progression"] = one.AssetGuid, ["levels"] = new JArray(one.At.Cast<object>().ToArray()) }).ToArray()),
                ["grants"] = new JArray(progression.Features.Enumerable.Where(one => one.Get<AddPet>() != null).Select(one => (object)one.Blueprint.AssetGuid).ToArray()),
                ["due"] = HorseCompanionProgressionPolicy.ExpectedCharacterLevel(fact?.GetRank() ?? 0),
                ["pet"] = pet?.UniqueId, ["petLevel"] = level, ["petExperience"] = pet?.Descriptor.Progression.Experience, ["petNext"] = level == null ? null : (JToken)table.GetBonus(level.Value + 1)
            };
        }

        // A creature the actor's own spell calls up: named by the plan from then on, held still, and dead or gone by the game's own rules alone.
        private IEnumerator PlanSummon(Game game, UnitEntityData actor, string name, JObject result, IEnumerator cast)
        {
            Func<UnitEntityData[]> called = () => game.State.Units.Where(unit => unit?.Descriptor?.Get<UnitPartSummonedMonster>()?.Summoner == actor && unit.IsInState).ToArray();
            if (planPolicy == null || called().Length != 0) throw new InvalidOperationException("A summoning needs the declared death settings and no earlier creature");
            yield return cast;
            yield return PlanWait(() => called().Length != 0, 10, "the summoned creature");
            yield return PlanFrames(2);
            var creature = called().Single();
            creature.IsAIEnabled = false;
            creature.Commands.InterruptAll();
            PlanBind(name, creature);
            planOthers = true;
            result["summoned"] = PlanLife(creature);
            result["summoner"] = creature.Descriptor.Get<UnitPartSummonedMonster>().Summoner.UniqueId;
        }

        // ---- an existing save

        // The plan holds everybody's own mind still, and the game writes that switch into its saves. For the write each unit has its own value back,
        // whatever it was before the plan took it; after the write the plan holds it again.
        private JObject RecoveryMinds(bool own) =>
            RecoveryMindsOf(fixturePairAi.States.Select(state => new KeyValuePair<UnitEntityData, bool>(state.Unit, state.RawAiBefore)).Concat((planFallen ?? new Dictionary<UnitEntityData, bool>()).Where(pair => pair.Key.IsInState)), own, PlanName);

        private static JObject RecoveryMindsOf(IEnumerable<KeyValuePair<UnitEntityData, bool>> minds, bool own, Func<UnitEntityData, string> name)
        {
            var rows = new JObject();
            foreach (var mind in minds.ToArray())
            {
                var found = (bool)PartyAi.GetValue(mind.Key);
                mind.Key.IsAIEnabled = own && mind.Value;
                rows.Add(name(mind.Key), new JObject { ["own"] = mind.Value, ["found"] = found, ["now"] = (bool)PartyAi.GetValue(mind.Key) });
            }
            return rows;
        }

        // A recovery save may follow a fight: its hostile, and every group, faction and memory made for it, must be gone, and no unit of the world or of the
        // party may stand in a faction that the game's library does not have, for that one could not be read again.
        private bool RecoveryFoeGone(Game game) =>
            new[] { fixtureTargets, challengeBystander }.All(one => one == null || one.Target == null && one.TargetEntityRemoved && one.RuntimeGroupRemoved && one.RuntimeFactionRemoved && one.CombatMemoryRemoved) &&
            game.State.Units.Concat(game.Player.CrossSceneState.AllEntityData.OfType<UnitEntityData>()).Where(unit => unit?.Descriptor != null)
                .All(unit => !string.IsNullOrEmpty(unit.Descriptor.Faction?.AssetGuid) && ReferenceEquals(ResourcesLibrary.TryGetBlueprint(unit.Descriptor.Faction.AssetGuid), unit.Descriptor.Faction));

        // What a recovery save is for, asked in the frame of the write: its companion lies finally dead, or is up again after a rest of this very plan.
        private string RecoverySaveRefusal(UnitEntityData rider, UnitEntityData mount)
        {
            var state = mount.Descriptor.State;
            if (PlanMounted(rider)) return "the rider is mounted";
            if (request.RunId.Contains("-deadsave-")) return state.IsDead && state.IsFinallyDead ? null : "the companion does not lie finally dead";
            var after = request.RunId.Contains("-newsave-") || RuntimeRequest.RecoveryAgain(request.RunId) ? "retrain" : "camp";
            return state.IsConscious && !state.IsFinallyDead && ((JArray)plan["steps"]).Any(row => (string)row["do"] == after) ? null : "the companion is not up after a " + (after == "camp" ? "rest" : "retraining");
        }

        // The loaded save, whether its companion lies dead or stands: looked at as loaded and seven seconds later (a load revives nobody), taken to the
        // field, a full rest, a ride and a walk of its owner; then its death there by a hostile in a fight, a second full rest and a second ride. Every
        // death lasts until a rest. Nothing is written.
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
                var first = begin("loaded", "observe");
                first["life"] = PlanLives(everybody); first["rank"] = PlanRank(rider);
                var since = game.TimeController.GameTime.TotalSeconds;
                yield return PlanWait(() => game.TimeController.GameTime.TotalSeconds - since >= 7, 40, "seven seconds after the load");
                begin("still", "observe")["life"] = PlanLives(everybody);
                yield return PlanTravel(game, "field", begin("away", "travel"));
                yield return PlanCamp(game, "field", begin("camp", "camp"));
                begin("woke", "observe")["life"] = PlanLives(everybody);
                yield return RecoveryColdRide(rider, begin("up", "mount"), () => begin("off", "dismount"));
                yield return RecoveryColdFollow(rider, mount, begin("follow", "walk"));
                yield return RecoveryColdStrike(game, rider, mount, begin("dies", "strike"));
                since = game.TimeController.GameTime.TotalSeconds;
                yield return PlanWait(() => game.TimeController.GameTime.TotalSeconds - since >= 7, 40, "seven seconds after the death");
                begin("lying", "observe")["life"] = PlanLives(everybody);
                yield return PlanCamp(game, "field", begin("camp-again", "camp"));
                begin("woke-again", "observe")["life"] = PlanLives(everybody);
                yield return RecoveryColdRide(rider, begin("up-again", "mount"), () => begin("off-again", "dismount"));
                var final = begin("end", "observe");
                final["life"] = PlanLives(everybody); final["rank"] = PlanRank(rider);
            }
            finally
            {
                close();
                PlanRecoveryBack();
            }
        }

        // The end of every loading run, whichever way it took.
        private void RecoveryColdClosed(Game game, UnitEntityData rider)
        {
            bearBoarCold["final"] = new JObject { ["state"] = BearBoarPair(game, rider, planUnits["riderMount"]) };
            bearBoarCold["restorationAfter"] = BearBoarRestoration();
            bearBoarCold["loads"] = coldIsolation.Authority.AdmittedNativeLoadRequests; bearBoarCold["writes"] = coldIsolation.Authority.AdmittedNativeWriteRequests;
            bearBoarCold["controls"] = ChallengeControlCounters();
            bearBoarCold["finished"] = true;
        }

        // The player's own ground orders on foot. First the owner alone goes nine metres on: the game has no rule that sends a companion after its owner, so
        // it stays where it is. Then both are selected and ordered together, as a player moves them, and the companion comes along by its own move.
        private IEnumerator RecoveryColdFollow(UnitEntityData rider, UnitEntityData mount, JObject result) => HeldSelection(RecoveryFollowOrders(rider, mount, result), result, "Recovery cold selection");

        private IEnumerator RecoveryFollowOrders(UnitEntityData rider, UnitEntityData mount, JObject result)
        {
            result["ai"] = (bool)PartyAi.GetValue(mount);
            yield return RecoveryWalk(new[] { rider }, rider, mount, points => points.OrderByDescending(point => BannerDistance(point, mount.Position)), result);
            var together = new JObject();
            result["together"] = together;
            yield return RecoveryWalk(new[] { rider, mount }, rider, mount, points => points.OrderBy(point => BannerDistance(point, mount.Position)), together);
        }

        private IEnumerator RecoveryWalk(UnitEntityData[] ordered, UnitEntityData rider, UnitEntityData mount, Func<IEnumerable<Vector3>, IEnumerable<Vector3>> first, JObject result)
        {
            Func<JArray> places = () => new JArray(StrikeXYZ(rider.Position), StrikeXYZ(mount.Position), Math.Round(BannerDistance(rider.Position, mount.Position), 2));
            var goal = first(PlacementOrigins(rider.Position, 9f).Where(point => BannerDistance(rider.Position, point) > 7 && ObstacleAnalyzer.GetArea(point) == ObstacleAnalyzer.GetArea(rider.Position) &&
                BannerDistance(ObstacleAnalyzer.TraceAlongNavmesh(rider.Position, point), point) < .3f)).Select(point => (Vector3?)point).FirstOrDefault();
            if (goal == null) throw new InvalidOperationException("The owner has no clear way of nine metres");
            result["goal"] = StrikeXYZ(goal.Value); result["before"] = places();
            SelectionManager.Instance.SelectUnit(ordered[0].View, true, true, false);
            foreach (var unit in ordered.Skip(1)) SelectionManager.Instance.SelectUnit(unit.View, false, true, false);
            result["selected"] = new JArray(SelectionManager.Instance.SelectedUnits.Select(unit => (object)PlanName(unit)).ToArray());
            ClickGroundHandler.MoveSelectedUnitsToPoint(PlanOnSurface(goal.Value), false);
            var orders = new JArray();
            result["orders"] = orders;
            Action watch = () => { foreach (var command in mount.Commands.Raw.Where(command => command != null)) { var kind = command.GetType().Name; if (!orders.Any(one => (string)one == kind)) orders.Add(kind); } };
            var given = elapsedSeconds;
            yield return PlanWait(() => { watch(); return elapsedSeconds - given > 1 && ordered.All(unit => unit.Commands.Empty); }, 25, "the walk");
            var still = elapsedSeconds; var at = mount.Position;
            yield return PlanWait(() => { watch(); if (BannerDistance(mount.Position, at) > .1f) { at = mount.Position; still = elapsedSeconds; } return elapsedSeconds - still >= 2; }, 25, "the companion at rest");
            result["after"] = places();
        }

        private bool recoveryFights;   // PlanTick then undoes the pause that the player's options put at the start of a fight

        // A second death as in a plan's fight: a disposable hostile, the game's own combat, and damage of that hostile through the game's own damage rule, as
        // large as the difficulty in force needs. The companion's life is the game's to end; then the hostile goes, and the fight is over.
        private IEnumerator RecoveryColdStrike(Game game, UnitEntityData rider, UnitEntityData mount, JObject result)
        {
            yield return PlanWait(() => PlanPeace(game) && PlanIdle() && game.Player.PartyCharacters.All(unit => unit.Value == null || unit.Value.Commands.Empty), 20, "a quiet party");
            var held = new[] { rider, mount }.ToDictionary(unit => unit, unit => (bool)PartyAi.GetValue(unit));
            var service = new DiagnosticCombatTargetService(logger);
            fixtureTargets = service;
            recoveryFights = true;
            try
            {
                foreach (var unit in held.Keys) unit.IsAIEnabled = false;
                var point = PlacementOrigins(rider.Position, 5f, 6f, 7f).First(spot => BannerDistance(spot, rider.Position) > 3.5f && BannerDistance(spot, mount.Position) > 3f && ObstacleAnalyzer.GetArea(spot) == ObstacleAnalyzer.GetArea(rider.Position));
                var foe = service.Spawn(rider, mount, point, request.RunId, true, false);
                foe.Stats.HitPoints.BaseValue = 256;
                result["foe"] = new JObject { ["id"] = foe.UniqueId, ["blueprint"] = foe.Blueprint.AssetGuid, ["hostile"] = service.BidirectionalHostilityVerified };
                yield return PlanWait(() => service.PrepareForPlayerClick(foe), 20, "a targetable hostile");
                if (!service.QueueBidirectionalCombatMemory(rider, foe)) throw new InvalidOperationException("The hostile's combat memory was refused");
                yield return PlanWait(() => game.Player.IsInCombat && new[] { rider, mount, foe }.All(unit => unit.IsInCombat), 30, "combat");
                var share = game.Player.Difficulty.DamageToParty;
                var asked = (int)Math.Ceiling((mount.Stats.HitPoints.ModifiedValue + mount.Stats.Constitution.ModifiedValue + mount.Stats.TemporaryHitPoints.ModifiedValue - mount.Damage + 10) / (double)share);
                yield return PlanFatal(new JObject { ["kills"] = true }, mount, result, () =>
                {
                    result["fight"] = new JArray(game.Player.IsInCombat, rider.IsInCombat, mount.IsInCombat, foe.IsInCombat);
                    result["ready"] = PlanLives(new[] { rider, mount });   // The last look before the blow; "hurt" is the first one after it.
                    var before = mount.HPLeft;
                    var deal = Rulebook.Trigger(new RuleDealDamage(foe, mount, new DamageBundle(new DirectDamage(new DiceFormula(0, DiceType.Zero), asked))));
                    result["deal"] = new JObject { ["by"] = deal.Initiator.UniqueId, ["to"] = deal.Target.UniqueId, ["asked"] = asked, ["share"] = share, ["damage"] = deal.Damage, ["from"] = before, ["left"] = mount.HPLeft };
                    return PlanFrames(0);
                });
                yield return PlanWait(service.DestroyAndVerify, 20, "the hostile's removal");
                result["removed"] = service.TargetEntityRemoved && service.RuntimeGroupRemoved && service.RuntimeFactionRemoved && service.CombatMemoryRemoved && service.NonPairPartyAiLeaseRestored;
                if (!(bool)result["removed"]) throw new InvalidOperationException("The hostile left residue");
                service.Dispose();
                fixtureTargets = null;
                yield return PlanWait(() => PlanPeace(game), 40, "the end of combat");
                result["peace"] = PlanFrame();
            }
            finally
            {
                recoveryFights = false;
                // A unit with its own mind acts: like the selection, that goes back only while the run may go on.
                result["mindsReturned"] = false;
                ReturnWhenClear("Recovery cold minds", () => { foreach (var one in held) if (one.Key.IsInState) one.Key.IsAIEnabled = one.Value; result["mindsReturned"] = true; });
            }
        }

        private IEnumerator RecoveryColdRide(UnitEntityData rider, JObject up, Func<JObject> off)
        {
            yield return PlanMount(rider, up);
            var since = elapsedSeconds;
            yield return PlanWait(() => elapsedSeconds - since >= 3, 10, "the ride");
            up["held"] = PlanMounted(rider);
            var registry = relationship.World.Registry; var owner = registry.FindActive(rider); var down = off();
            // The mod lets a pair go in an update of its own, once nothing of it is owed. Seen in every frame from the click on.
            Func<int> owned = () => registry.Owners.Length + registry.EarlierWorldCleanupOwners.Length;
            var watch = RecoveryLetGo(() => !PlanMounted(rider) && owner.Boundary.State == RelationshipState.Unmounted, owned, PlanFrame, () => elapsedSeconds, down,
                () => new JObject { ["state"] = owner.State.ToString(), ["owes"] = owner.RetainsObligations(), ["prepared"] = !owner.Boundary.Runtime.NoPreparedPairResidue });
            yield return PlanDismount(rider, down, watch);
            yield return PlanWait(() => { watch(); return PlanControlsSettled() && planUnits.Values.All(unit => !unit.IsInState || unit.Commands.Empty); }, 30, "the pair on foot");
            down["letGo"]["settled"] = PlanFrame();
            yield return PlanWait(() => { watch(); return down["letGo"]["free"] != null; }, 10, "the pair to be let go");
        }

        // The first frame in which nobody rides any more, with what the mod still held then, and the first one in which it holds nothing.
        private static Action RecoveryLetGo(Func<bool> down, Func<int> owned, Func<int> frame, Func<double> seconds, JObject result, Func<JObject> about)
        {
            var from = 0d;
            return () =>
            {
                var gone = (JObject)result["letGo"];
                if (gone == null)
                {
                    if (!down()) return;
                    from = seconds(); gone = about();
                    gone["off"] = frame(); gone["owned"] = owned(); result["letGo"] = gone;
                }
                if (gone["free"] != null || owned() != 0) return;
                gone["free"] = frame(); gone["frames"] = (int)gone["free"] - (int)gone["off"]; gone["seconds"] = Math.Round(seconds() - from, 3);
            };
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
        private Dictionary<string, string> recoveryIds;
        // Before the load: the record of the run stands in its evidence from here on, however early the run ends, and with it the log of the lives, kept
        // by the saved identities, so that a revival while the save loads is seen as well.
        private void RecoveryColdOpen()
        {
            if (!PlanHeld()) throw new InvalidOperationException("The recovery load has no launch phase");
            var cold = request.CavalierCold; var pick = request.BearBoarCold;
            coldEvidence["bearBoarCold"] = bearBoarCold;
            bearBoarCold["producer"] = cold.ProducerRunId; bearBoarCold["riderId"] = pick.RiderId; bearBoarCold["mountId"] = pick.MountId;
            recoveryIds = new Dictionary<string, string> { { pick.RiderId, "rider" }, { pick.MountId, "riderMount" }, { cold.OwnerId, "owner" }, { cold.PetId, "ownerMount" }, { cold.MainId, "main" } };
            bearBoarCold["life"] = PlanOpenLog(unit => { string called; return unit.UniqueId != null && recoveryIds.TryGetValue(unit.UniqueId, out called) ? called : null; });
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

        // cancel: the player closes the rest window instead of starting the rest. Nobody sleeps, and the game says that the rest came to nothing.
        private IEnumerator PlanCamp(Game game, string at, JObject result, bool cancel = false)
        {
            if (cancel && at != "field") throw new InvalidOperationException("Only a camp with its window can be cancelled");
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
                PlanCampLook(game, result, "before");
                if (at == "olegs") yield return PlanCampScene(game, watch, from, result); else yield return PlanCampField(game, watch, from, result, cancel);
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
                PlanCampLook(game, result, "after");
                var since = game.TimeController.GameTime.TotalSeconds;
                yield return PlanWait(() => game.TimeController.GameTime.TotalSeconds - since >= 6, 30, "six seconds after the rest");
                PlanCampLook(game, result, "later");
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

        // One look of a rest at everybody the plan names, and once the plan has lost or called up somebody, at whoever it does not name.
        private bool planOthers;
        private void PlanCampLook(Game game, JObject result, string name)
        {
            result[name] = PlanLives(planUnits.Values.ToArray());
            if (!planOthers) return;
            if (result["others"] == null) result["others"] = new JObject();
            result["others"][name] = PlanStrangers(game);
        }

        // The player's camp: the rest button, one click on free ground, one click on the camp, the window's own Start and Continue.
        private IEnumerator PlanCampField(Game game, Action watch, int from, JObject result, bool cancel)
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
            if (cancel)
            {
                // The window's own closing, as with the escape key: a first call may only close the list of posts before it.
                for (var press = 0; press < 3 && game.CurrentMode == GameModeType.Rest; press++) { window.HandleCloseRestCamp(); result["closed"] = press + 1; yield return PlanFrames(10); watch(); }
                yield return PlanWait(() => { watch(); return planLog.Since(from, "finished") != 0 && game.CurrentMode == GameModeType.Default; }, 30, "the closed rest window");
                rations["after"] = game.Player.Inventory.Count(item);
                camping.DisableRandomEncountersOnce = false;
                result["cancelled"] = true;
                yield break;
            }
            var onward = (Behaviour)typeof(RestLog).GetField("ContinueButton").GetValue(window.RestLog);
            window.HandleSkipPhase();
            yield return PlanWait(() => { watch(); return window.Mode == RestCampController.RestUIMode.CampProcess && onward.isActiveAndEnabled || planLog.Since(from, "finished") != 0; }, 90, "the end of the evening");
            PlanCampLook(game, result, "evening");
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
