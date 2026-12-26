using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Bear and Boar (lab-only): a plan named bearboar-<animal>-save... ends in the one step save. It writes one guarded Manual through the
    // checkpoint path of the charge and party save runs (WriteCavalierCheckpoint, PollChallengeCheckpoint) under the same one-load one-write
    // authority; it has no write of its own. The pair may be mounted and its companion is kept: that is what the save is for. No hostile
    // may ever have been made by the plan, so nothing with a runtime faction can go into the save. Ported from the Cavalier own-save
    // (PlanSave), without its kept hostile, its Cavalier state and its public runs; the write is watched and an ending waits for it by
    // the same code (PlanWriting in RuntimeAutomationHost.CavalierOwn.cs, RuntimeAutomationHost.SaveDrain.cs). A run of bearboar-cold then loads that Manual (RuntimeAutomationHost.BearBoarCold.cs).
    internal sealed partial class RuntimeAutomationHost
    {
        // The state and the write of one frame. What has to be so stands here once: nothing of an order, a reaction, a die, a fight, a
        // hostile or another save is left, the game runs in real time and is not paused, the launcher still holds this launch, and the
        // whole admission holds. The numbered condition that refuses is named.
        private IEnumerator BearBoarPlanSave(Game game, CavalierClassGraph graph, JObject result)
        {
            if (!fixtureAdmission.BearBoarSave) throw new InvalidOperationException("This plan declares no save");
            UnitEntityData rider;
            if (!planUnits.TryGetValue("rider", out rider) || rider.Descriptor.Pet == null || !ReferenceEquals(PlanUnit("riderMount"), rider.Descriptor.Pet))
                throw new InvalidOperationException("The save needs the rider and its kept companion");
            var mount = rider.Descriptor.Pet;
            yield return PlanWait(() => PlanPeace(game) && PlanIdle() && PlanControlsSettled() && persistence.SaveEffectsReady(), 20, "a quiet world");
            PlanLive();
            var clear = PlanSaveConditions(game);
            if (clear.Contains(false)) throw new InvalidOperationException("The save is refused by condition " + Array.IndexOf(clear, false));
            result["atSave"] = BearBoarPair(game, rider, mount);
            planSaving = true;
            WriteCavalierCheckpoint(game, ObserveChallenge(fixtureAdmission.Rider.Descriptor, graph));
            yield return PlanWait(() => PlanSaveEnded(game, graph), 60, "the native save");
            planSaving = false;
            PlanLive();
            result["committed"] = BearBoarPair(game, rider, mount);
            // What binds the cold run: the Manual as the game wrote it, and the pair as it stood in the frame of the request.
            result["saved"] = new JObject { ["manual"] = fixtureEvidence["checkpoint"]["manual"].DeepClone(), ["riderId"] = rider.UniqueId, ["mountId"] = mount.UniqueId,
                ["mounted"] = result["atSave"]["mounted"], ["pairId"] = result["atSave"]["pairId"], ["profile"] = result["atSave"]["profile"],
                ["riderSize"] = result["atSave"]["rider"]["size"], ["mountSize"] = result["atSave"]["mount"]["size"], ["gameSeconds"] = result["atSave"]["gameSeconds"] };
        }

        // 0 to 2: peace, no order left, settled controls; 3: no declared die unused; 4, 5: real time, not paused; 6 to 8: no dialog, no
        // cutscene, the ordinary mode; 9: the plan never made a hostile; 10: no Challenge; 11 to 14: nothing loading, no write pending, no
        // save before it in this run, the native rule allows a save; 15, 16: the product's own save readiness, nothing outstanding.
        private bool[] PlanSaveConditions(Game game)
        {
            bool working;
            return new[] { PlanPeace(game), PlanIdle(), PlanControlsSettled(), planTrace.Unused == 0, planMode?.TemporaryValue == false, !game.IsPaused, !CavalierDialogShown(), !game.CutsceneLock,
                game.CurrentMode == GameModeType.Default, fixtureTargets == null && challengeBystander == null && !partyPeaceHeld,
                CavalierChallengeService.Current.Count == 0, !LoadingProcess.Instance.IsLoadingInProcess, !NativePersistenceIsolation.HasPendingWrites, checkpointDescriptor == null, game.SaveManager.IsSaveAllowed(),
                persistence.SaveEffectsReady(), SavesOutstanding(out working) == null };
        }

        private bool PlanSaveEnded(Game game, CavalierClassGraph graph)
        {
            bool working;
            return SavesOutstanding(out working) == null && PollChallengeCheckpoint(game, graph);
        }

        // One pair by native unique ID, for two processes to compare: who is there, whether the two are a live mounted pair, under which
        // profile, at which effective sizes, and what the product says where it refuses the pair.
        private JObject BearBoarPair(Game game, UnitEntityData rider, UnitEntityData mount)
        {
            var owner = rider == null ? null : relationship.World.Registry.FindActive(rider);
            var mounted = owner != null && owner.Boundary.State == RelationshipState.Mounted && ReferenceEquals(owner.Rider, rider);
            var both = rider != null && mount != null;
            return new JObject { ["frame"] = Time.frameCount, ["gameSeconds"] = Math.Round(game.TimeController.GameTime.TotalSeconds, 3), ["paused"] = game.IsPaused,
                ["inCombat"] = game.Player.IsInCombat, ["mode"] = game.CurrentMode.ToString(),
                ["rider"] = BearBoarUnit(rider), ["mount"] = BearBoarUnit(mount),
                ["petOfRider"] = rider?.Descriptor.Pet?.UniqueId, ["masterOfMount"] = mount?.Descriptor.Master.Value?.UniqueId,
                ["activePair"] = owner != null, ["pairState"] = owner?.Boundary.State.ToString(), ["mounted"] = mounted,
                ["pairId"] = mounted ? owner.Id.ToString("D") : null, ["pairGeneration"] = mounted ? (JToken)owner.Generation : null,
                ["pairRider"] = mounted ? owner.Rider.UniqueId : null, ["pairMount"] = mounted ? owner.Mount.UniqueId : null,
                ["profile"] = both ? SupportedMountedProfiles.Resolve(rider, mount)?.Id : null,
                ["refusal"] = both ? SupportedMountedProfiles.DescribeRefusal(rider, mount) : null,
                ["flatDistance"] = both ? (double?)Math.Round((PlanFlat(rider.Position) - PlanFlat(mount.Position)).magnitude, 3) : null };
        }

        private static JObject BearBoarUnit(UnitEntityData unit)
        {
            if (unit == null) return null;
            var state = unit.Descriptor.State;
            return new JObject { ["id"] = unit.UniqueId, ["blueprint"] = unit.Blueprint.AssetGuid, ["size"] = state.Size.ToString(), ["originalSize"] = unit.Descriptor.OriginalSize.ToString(),
                ["level"] = unit.Descriptor.Progression.CharacterLevel, ["hp"] = unit.HPLeft, ["conscious"] = state.IsConscious, ["dead"] = state.IsDead, ["name"] = unit.CharacterName, ["customName"] = unit.Descriptor.CustomName,
                ["inGame"] = unit.IsInGame, ["inState"] = unit.IsInState, ["commands"] = unit.Commands.Raw.Count(command => command != null),
                ["position"] = PlanVector(unit.Position) };
        }
    }
}
