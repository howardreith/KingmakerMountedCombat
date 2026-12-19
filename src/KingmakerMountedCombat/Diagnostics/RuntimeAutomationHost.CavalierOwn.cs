using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.UnitLogic.Buffs;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Cavalier Sprint 08 (lab-only): the state a player owns, over a save. The plan own-save writes its one guarded Manual with the one step
    // save, through the checkpoint path of the party save run and under the same one-load one-write authority; it has no write of its own.
    // Each run of cavalier-own-cold loads the Manual of its one save run and records the same state on the first eligible frame, settled,
    // three seconds later and at every change of a timed effect until the last has ended: in real time, or turn by turn. Observation only.
    internal sealed partial class RuntimeAutomationHost
    {
        private const double OwnHorizon = 120;
        private bool planSaving;
        private double ownUntil;
        private UnitEntityData planKept;
        private bool OwnReload => request?.Scenario == RuntimeRequest.OwnCold;

        private static JArray OwnRows<T>(IEnumerable<T> values, Func<T, object> row) => new JArray(values.Select(row).ToArray());
        private static double OwnRound(double value) => Math.Round(value, 3);
        private static string OwnId(UnitEntityData unit) => unit?.UniqueId;

        // Everything by native unique ID and blueprint GUID, so that two processes can be compared. An effect's end is absolute game time.
        private JObject OwnState(Game game, UnitEntityData[] all, bool whole) => new JObject {
            ["frame"] = Time.frameCount, ["gameSeconds"] = OwnRound(game.TimeController.GameTime.TotalSeconds), ["inCombat"] = game.Player.IsInCombat, ["paused"] = game.IsPaused,
            ["peaceful"] = Kingmaker.Controllers.Units.UnitMemoryController.Peaceful.Value, ["turnBased"] = CombatController.IsInTurnBasedCombat(),
            ["units"] = OwnRows(all, unit => OwnUnit(unit, whole)),
            ["pairs"] = OwnRows(relationship.World.Registry.Owners, pair => new JObject { ["rider"] = pair.Rider.UniqueId, ["mount"] = pair.Mount.UniqueId, ["state"] = pair.Boundary.State.ToString(),
                ["seated"] = pair.Boundary.Runtime?.MovementAgent?.RiderOnSaddle(), ["riderAt"] = StrikeXYZ(pair.Rider.Position), ["mountAt"] = StrikeXYZ(pair.Mount.Position) }) };

        private static JObject OwnUnit(UnitEntityData unit, bool whole)
        {
            var d = unit.Descriptor;
            var row = new JObject { ["id"] = unit.UniqueId, ["blueprint"] = CavalierPlanTrace.Of(unit.Blueprint), ["level"] = d.Progression.CharacterLevel, ["hp"] = unit.HPLeft,
                ["master"] = OwnId(d.Master.Value), ["pet"] = OwnId(d.Pet), ["ai"] = (bool)PartyAi.GetValue(unit),
                ["pools"] = OwnRows(d.Resources.PersistantResources, pool => new JArray(CavalierPlanTrace.Of(pool.Blueprint), pool.Amount)),
                ["toggles"] = OwnRows(d.ActivatableAbilities.Enumerable, toggle => new JArray(CavalierPlanTrace.Of(toggle.Blueprint), toggle.IsOn)),
                ["buffs"] = OwnRows(d.Buffs.RawFacts.OfType<Buff>(), buff => new JArray(CavalierPlanTrace.Of(buff.Blueprint), OwnId(buff.Context?.MaybeCaster),
                    CavalierPlanTrace.Of(buff.Context?.ParentContext?.AssociatedBlueprint), buff.GetRank(), buff.IsPermanent ? null : (double?)OwnRound(buff.EndTime.TotalSeconds))) };
            if (whole) row["features"] = OwnRows(d.Progression.Features.Enumerable, feature => CavalierPlanTrace.Of(feature.Blueprint) + ":" + feature.GetRank());
            return row;
        }

        // The effects that end within two minutes of the first record: what the plan cast, and nothing native that lasts for hours.
        private static Buff[] OwnTimed(IEnumerable<UnitEntityData> all, double until) =>
            all.SelectMany(unit => unit.Descriptor.Buffs.RawFacts.OfType<Buff>()).Where(buff => !buff.IsPermanent && buff.EndTime.TotalSeconds <= until).ToArray();

        // ---- the save

        // The state and the write of one frame. What has to be so stands here once: nothing of an order, a reaction, a die, a fight, a runtime
        // hostile or another save is left, the launcher still holds this launch, and the whole admission holds.
        private IEnumerator PlanSave(Game game, CavalierClassGraph graph, JObject result)
        {
            if (!fixtureAdmission.OwnSave) throw new InvalidOperationException("This plan declares no save");
            yield return PlanWait(() => PlanPeace(game) && PlanIdle() && PlanControlsSettled(), 20, "a quiet world");
            PlanLive();
            var clear = new[] { PlanPeace(game), PlanIdle(), PlanControlsSettled(), planTrace.Unused == 0, planMode?.TemporaryValue == false, !game.IsPaused, !CavalierDialogShown(), !game.CutsceneLock,
                game.CurrentMode == Kingmaker.GameModes.GameModeType.Default, partyPeaceHeld && planKept != null && ReferenceEquals(fixtureTargets?.Target, planKept) && challengeBystander?.Target == null,
                CavalierChallengeService.Current.Count == 0, !LoadingProcess.Instance.IsLoadingInProcess, !NativePersistenceIsolation.HasPendingWrites, checkpointDescriptor == null, game.SaveManager.IsSaveAllowed() };
            if (clear.Contains(false)) throw new InvalidOperationException("The save is refused by condition " + Array.IndexOf(clear, false));
            fixtureEvidence["foe"] = new JObject { ["id"] = planKept.UniqueId, ["blueprint"] = planKept.Blueprint.AssetGuid };
            result["atSave"] = OwnState(game, PartyUnits(game, planKept.UniqueId), true);
            planSaving = true;
            WriteCavalierCheckpoint(game, ObserveChallenge(fixtureAdmission.Rider.Descriptor, graph));
            yield return PlanWait(() => PollChallengeCheckpoint(game, graph), 60, "the native save");
            planSaving = false;
            PlanLive();
            result["committed"] = OwnState(game, PartyUnits(game, planKept.UniqueId), true);
        }

        // While the one write is under way the admission is neither of its two plans; its authority stays bound all the same.
        private bool PlanWriting()
        {
            if (!planSaving) return false;
            if (!coldIsolation.RuntimeAuthorityHeld || !saveAuthorization.IsExactPersistenceScope(coldIsolation.Authority) || !NativePersistenceIsolation.IsExactAuthority(coldIsolation.Authority)) throw new InvalidOperationException("The save's authority changed");
            return true;
        }

        // ---- the cold run

        private JObject PartyLook(Game game, CavalierClassGraph graph, UnitEntityData[] all, bool whole = true) => OwnReload ? OwnState(game, all, whole) : PartyState(game, graph, all);

        private bool PartyEffects(UnitEntityData[] all) => OwnReload ? OwnTimed(all, ownUntil).Length != 0 : TacticianEveryShare().Count != 0;

        // Which timed effects there are, for the expiry records: whose, on whom and until when.
        private string OwnPicture(UnitEntityData[] all) => string.Join(";", OwnTimed(all, ownUntil).Select(buff => buff.Owner.Unit.UniqueId + buff.Blueprint.AssetGuid + buff.EndTime.Ticks + OwnId(buff.Context?.MaybeCaster)).ToArray());
    }
}
