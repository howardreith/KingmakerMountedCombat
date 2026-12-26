using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.FactLogic;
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
    // three seconds later and at every change of a timed effect until the last has ended: in real time, or turn by turn. Observation only,
    // except one failed saving throw in real time, which an unused ward has to answer.
    internal sealed partial class RuntimeAutomationHost
    {
        private const double OwnHorizon = 120;
        private bool planSaving;
        private double ownUntil;
        private UnitEntityData planKept;
        private bool OwnReload => request?.Scenario == RuntimeRequest.OwnCold;

        private static JArray OwnRows<T>(IEnumerable<T> values, Func<T, object> row) => new JArray(values.Select(row).ToArray());
        private static string OwnId(UnitEntityData unit) => unit?.UniqueId;
        private static readonly FieldInfo OwnPicks = typeof(UnitProgressionData).GetField("m_Selections", BindingFlags.Instance | BindingFlags.NonPublic);

        // Observe the existing AddFact return, including ranks. Only the disposable
        // Mammoth in an OWN process. Keep method identities without stack file paths.
        private JArray ownGrants;
        internal static void ObserveOwnGrant(FeatureCollection collection, Fact fact)
        {
            var host = active;
            if (host?.request == null || !(host.OwnReload || host.request.OwnSave || host.MammothComparison)) return;
            try
            {
                var actor = collection.Owner.Unit;
                if (actor?.Blueprint?.AssetGuid != "e7aa96d15a45238438ae4cfb476f6bb9" || !(fact is Feature feature)) return;
                var calls = new JArray();
                foreach (var frame in new System.Diagnostics.StackTrace(false).GetFrames())
                {
                    var m = frame.GetMethod();
                    if (m?.DeclaringType == null || m.Module.Assembly.IsDynamic) continue;
                    calls.Add(m.Module.ModuleVersionId + "/" + m.DeclaringType.FullName + "/" + m.Name);
                    if (calls.Count == 24) break;
                }
                if (host.ownGrants == null) host.ownGrants = new JArray();
                host.ownGrants.Add(new JArray(actor.UniqueId, Time.frameCount, CavalierPlanTrace.Of(feature.Blueprint),
                    feature.GetRank(), CavalierPlanTrace.Of(feature.Source), calls));
            }
            catch (Exception error)
            {
                if (host.ownGrants == null) host.ownGrants = new JArray();
                host.ownGrants.Add(error.GetType().Name);
            }
        }

        // Correlate an ability to the exact AddFacts instance that applied it.
        private static readonly FieldInfo AppliedOwn = typeof(AddFacts).GetField("m_AppliedFacts", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static JArray OwnSource(Feature feature)
        {
            var linked = new JArray();
            foreach (var grant in feature.SelectComponents<AddFacts>())
                foreach (var fact in (List<Fact>)AppliedOwn.GetValue(grant) ?? new List<Fact>())
                    if (fact is Kingmaker.UnitLogic.ActivatableAbilities.ActivatableAbility ability)
                        linked.Add(new JArray(CavalierPlanTrace.Of(ability.Blueprint), feature.Owner.ActivatableAbilities.Enumerable.Any(a => ReferenceEquals(a, ability))));
            return new JArray(CavalierPlanTrace.Of(feature.Blueprint), feature.GetRank(), CavalierPlanTrace.Of(feature.Source), linked);
        }

        // Everything by native unique ID and blueprint GUID, so that two processes can be compared. An effect's end is absolute game time.
        private JObject OwnState(Game game, UnitEntityData[] all, bool whole) => new JObject {
            ["frame"] = Time.frameCount, ["gameSeconds"] = game.TimeController.GameTime.TotalSeconds, ["inCombat"] = game.Player.IsInCombat, ["paused"] = game.IsPaused,
            ["peaceful"] = Kingmaker.Controllers.Units.UnitMemoryController.Peaceful.Value, ["turnBased"] = CombatController.IsInTurnBasedCombat(),
            ["turnStart"] = CombatController.IsInTurnBasedCombat() ? (double?)game.TurnBasedCombatController.TurnStartTime.TotalSeconds : null,
            // The raw combat roster includes the mounted partner, even though it shares its rider's turn.
            ["roster"] = CombatController.IsInTurnBasedCombat() ? OwnRows(game.TurnBasedCombatController.SortedUnits, unit => unit.UniqueId) : null,
            ["units"] = OwnRows(all, unit => OwnUnit(unit, whole)),
            ["grants"] = whole ? (ownGrants ?? new JArray()).DeepClone() : null,
            // What is this mod's own, by identity: every blueprint it registers.
            ["registered"] = whole ? new JArray(MountedRemovalPreparation.RegisteredBlueprintGuids) : null,
            ["pairs"] = OwnPairs() };

        private JArray OwnPairs() => OwnRows(relationship.World.Registry.Owners, pair => new JObject { ["id"] = pair.Id.ToString("N"), ["generation"] = pair.Generation, ["rider"] = pair.Rider.UniqueId, ["mount"] = pair.Mount.UniqueId, ["state"] = pair.Boundary.State.ToString(),
                ["seated"] = pair.Boundary.Runtime?.MovementAgent?.RiderOnSaddle(), ["riderAt"] = StrikeXYZ(pair.Rider.Position), ["mountAt"] = StrikeXYZ(pair.Mount.Position) });

        private static JObject OwnUnit(UnitEntityData unit, bool whole)
        {
            var d = unit.Descriptor;
            var row = new JObject { ["id"] = unit.UniqueId, ["blueprint"] = CavalierPlanTrace.Of(unit.Blueprint), ["level"] = d.Progression.CharacterLevel, ["hp"] = unit.HPLeft,
                ["master"] = OwnId(d.Master.Value), ["pet"] = OwnId(d.Pet), ["ai"] = (bool)PartyAi.GetValue(unit),
                ["pools"] = OwnRows(d.Resources.PersistantResources, pool => new JArray(CavalierPlanTrace.Of(pool.Blueprint), pool.Amount)),
                ["toggles"] = OwnRows(d.ActivatableAbilities.Enumerable, toggle => new JArray(CavalierPlanTrace.Of(toggle.Blueprint), toggle.IsOn)),
                ["buffs"] = OwnRows(d.Buffs.RawFacts.OfType<Buff>(), buff => new JArray(CavalierPlanTrace.Of(buff.Blueprint), OwnId(buff.Context?.MaybeCaster),
                    CavalierPlanTrace.Of(buff.Context?.ParentContext?.AssociatedBlueprint), buff.GetRank(), buff.IsPermanent ? null : (double?)buff.EndTime.TotalSeconds)),
                // Each Tactician share: the feat it lends, and whether it brought the fact or found the unit's own.
                ["loans"] = OwnRows(d.Buffs.RawFacts.OfType<Buff>().SelectMany(buff => buff.SelectComponents<CavalierTacticianShare>()), loan => new JArray(CavalierPlanTrace.Of(loan.Feat), loan.Carries)) };
            if (!whole) return row;
            row["features"] = OwnRows(d.Progression.Features.Enumerable, feature => CavalierPlanTrace.Of(feature.Blueprint) + ":" + feature.GetRank());
            row["origins"] = OwnRows(d.Progression.Features.Enumerable, OwnSource);
            row["picks"] = OwnRows(((Dictionary<BlueprintFeatureSelection, FeatureSelectionData>)OwnPicks.GetValue(d.Progression)).SelectMany(made => made.Value.SelectionsByLevel.SelectMany(at => at.Value.Select(feature =>
                CavalierPlanTrace.Of(made.Key) + "/" + at.Key + "/" + CavalierPlanTrace.Of(feature)))), pick => pick);
            return row;
        }

        // The effects that end within two minutes of the first record: what the plan cast, and nothing native that lasts for hours.
        private static Buff[] OwnTimed(IEnumerable<UnitEntityData> all, double until) =>
            all.SelectMany(unit => unit.Descriptor.Buffs.RawFacts.OfType<Buff>()).Where(buff => !buff.IsPermanent && buff.EndTime.TotalSeconds <= until).ToArray();

        // The frame on which the loaded pair is first mounted: native may present it after the first eligible frame.
        private void OwnPairSeen()
        {
            if (party["pairSeen"] == null && relationship.World.Registry.Owners.Any(pair => pair.Boundary.State == RelationshipState.Mounted))
                party["pairSeen"] = new JObject { ["frame"] = Time.frameCount, ["pairs"] = OwnPairs() };
        }

        private void OwnAnswered(Game game, UnitEntityData[] all) { if (!RuntimeRequest.OwnTurns(request.RunId)) party["answer"] = OwnAnswer(game, all); }

        // The ally who agreed fails a Will save: his ward, restored with the grant it was cast from, has to answer it once. A natural 20 leaves
        // nothing to answer and is thrown again.
        private JObject OwnAnswer(Game game, UnitEntityData[] all)
        {
            var toggle = CavalierBlueprintIds.Guid("Order.Paw.Ward.Toggle");
            var unit = all.FirstOrDefault(u => u.Descriptor.ActivatableAbilities.Enumerable.Any(a => a.IsOn && a.Blueprint.AssetGuid == toggle));
            return unit == null ? null : new JObject { ["unit"] = unit.UniqueId, ["before"] = OwnState(game, all, false), ["saves"] = OwnFail(unit), ["after"] = OwnState(game, all, false) };
        }

        private static JArray OwnFail(UnitEntityData unit)
        {
            var saves = new JArray();
            do
            {
                var before = unit.CombatState.Cooldown.SwiftAction;
                var save = new RuleSavingThrow(unit, SavingThrowType.Will, 100);
                if (CavalierSaveReroll.Observed != null) throw new InvalidOperationException("Nested Ward probe.");
                int? prior;
                var sheet = unit.Stats.SaveWill.ModifiedValue;
                CavalierSaveReroll.BeforeWard = null;
                CavalierSaveReroll.Observed = save;
                try
                {
                    Rulebook.Trigger(save);
                    prior = CavalierSaveReroll.BeforeWard;
                }
                finally
                {
                    CavalierSaveReroll.Observed = null;
                    CavalierSaveReroll.BeforeWard = null;
                }
                saves.Add(new JObject { ["d20"] = CavalierPlanTrace.Dice(save.D20), ["reroll"] = save.D20.RerollSource, ["stat"] = save.StatValue, ["own"] = unit.Stats.SaveWill.ModifiedValue, ["dc"] = save.DifficultyClass,
                    ["sheet"] = sheet, ["beforeWard"] = prior,
                    ["passed"] = save.IsPassed, ["swift"] = new JArray(before, unit.CombatState.Cooldown.SwiftAction) });
                if (save.D20.RerollSource != null || !save.IsPassed) break;
            }
            while (saves.Count < 6);
            return saves;
        }

        // ---- the save

        // The state and the write of one frame. What has to be so stands here once: nothing of an order, a reaction, a die, a fight, a runtime
        // hostile or another save is left, the launcher still holds this launch, and the whole admission holds.
        private IEnumerator PlanSave(Game game, CavalierClassGraph graph, JObject result)
        {
            if (fixtureAdmission.BearBoarSave)
            {
                yield return BearBoarPlanSave(game, graph, result);
                yield break;
            }
            if (!fixtureAdmission.OwnSave) throw new InvalidOperationException("This plan declares no save");
            if (RuntimeRequest.MarkWriter(request.RunId))
            {
                yield return SavePaidMarks(game, graph, result);
                yield break;
            }
            yield return PlanWait(() => PlanPeace(game) && PlanIdle() && PlanControlsSettled() && persistence.SaveEffectsReady(), 20, "a quiet world");
            PlanLive();
            var clear = new[] { PlanPeace(game), PlanIdle(), PlanControlsSettled(), planTrace.Unused == 0, planMode?.TemporaryValue == false, !game.IsPaused, !CavalierDialogShown(), !game.CutsceneLock,
                game.CurrentMode == Kingmaker.GameModes.GameModeType.Default, partyPeaceHeld && planKept != null && ReferenceEquals(fixtureTargets?.Target, planKept) && challengeBystander?.Target == null,
                CavalierChallengeService.Current.Count == 0, !LoadingProcess.Instance.IsLoadingInProcess, !NativePersistenceIsolation.HasPendingWrites, checkpointDescriptor == null, game.SaveManager.IsSaveAllowed(),
                persistence.SaveEffectsReady(), SavesOutstanding(out _) == null };
            if (clear.Contains(false)) throw new InvalidOperationException("The save is refused by condition " + Array.IndexOf(clear, false));
            fixtureEvidence["foe"] = new JObject { ["id"] = planKept.UniqueId, ["blueprint"] = planKept.Blueprint.AssetGuid };
            result["atSave"] = OwnLook(game, graph, PartyUnits(game, planKept.UniqueId), true);
            planSaving = true;
            WriteCavalierCheckpoint(game, ObserveChallenge(fixtureAdmission.Rider.Descriptor, graph));
            yield return PlanWait(() => SavesOutstanding(out _) == null && PollChallengeCheckpoint(game, graph), 60, "the native save");
            planSaving = false;
            PlanLive();
            result["committed"] = OwnLook(game, graph, PartyUnits(game, planKept.UniqueId), true);
        }

        // While the one write is under way the admission is neither of its two plans; its authority stays bound all the same. This much is asked
        // only to go on watching that write: nothing acts on the world, and nothing lets the game go on (PlayMayGoOn), until it has ended. If
        // the step does not see its end, the ending does (SavesDraining), and the whole admission is asked again from there on.
        private bool PlanWriting()
        {
            if (!planSaving) return false;
            if (!coldIsolation.RuntimeAuthorityHeld || !saveAuthorization.IsExactPersistenceScope(coldIsolation.Authority) || !NativePersistenceIsolation.IsExactAuthority(coldIsolation.Authority)) throw new InvalidOperationException("The save's authority changed");
            return true;
        }

        // ---- the cold run

        private static JArray OwnFocus(IEnumerable<UnitEntityData> riders)
        {
            // Read the committed fact anew on each side of serialization.
            // The builder's preview and the saved pick do not carry its weapon.
            var focus = new JArray();
            foreach (var unit in riders)
                foreach (var fact in unit.Descriptor.Progression.Features.Enumerable.Where(
                    f => f.Blueprint.AssetGuid == "1e1f627d26ad36f43bbd26cc2bf8ac7e"))
                {
                    var weapon = fact.Param?.WeaponCategory;
                    focus.Add(new JObject {
                        ["owner"] = unit.UniqueId, ["feature"] = CavalierPlanTrace.Of(fact.Blueprint),
                        ["source"] = CavalierPlanTrace.Of(fact.Source), ["rank"] = fact.GetRank(),
                        ["weapon"] = weapon.HasValue && Enum.IsDefined(typeof(Kingmaker.Enums.WeaponCategory), weapon.Value)
                            ? weapon.Value.ToString() : null });
                }
            return focus;
        }

        // Only the Lion persistence probe has one Gendarme. Resolve it again
        // from the loaded party, even on a frame before the pair is seated.
        private JObject OwnLook(Game game, CavalierClassGraph graph, UnitEntityData[] all, bool whole)
        {
            var state = OwnState(game, all, whole);
            if (whole)
            {
                // Read the native donor independently of the copied components and the pet's grants.
                var donor = ResourcesLibrary.TryGetBlueprint<BlueprintFeatureSelection>(HorseCompanionBlueprintService.RangerSelectionGuid);
                state["donor"] = new JObject {
                    ["selection"] = donor.AssetGuid,
                    ["benefits"] = new JArray(donor.ComponentsArray.OfType<AddFeatureToCompanion>().Select(c => c.Feature.AssetGuid).ToArray())
                };
            }
            if (whole && !RuntimeRequest.KeepsLion(request.RunId) && !RuntimeRequest.LoadsLion(request.RunId))
            {
                state["weaponFocus"] = OwnFocus(all.Where(u => u.Descriptor.Progression.GetClassLevel(graph.Class) == 15));
            }
            if (RuntimeRequest.KeepsLion(request.RunId) || RuntimeRequest.LoadsLion(request.RunId))
            {
                var rider = all.Single(u => u.Descriptor.Progression.Classes.Any(c =>
                    c.Archetypes.Any(a => a.AssetGuid == "25d03c8015ffc2c5485ec5a7251a176b")));
                state["lion"] = PlanSheet(rider, graph);
                state["worldIds"] = new JArray(game.State.Units.Concat(game.Player.CrossSceneState.AllEntityData.OfType<UnitEntityData>())
                    .Distinct().Select(u => u.UniqueId).ToArray());
                new RespecTrace(this, rider, state).Read("settled");
            }
            return state;
        }

        private JObject PartyLook(Game game, CavalierClassGraph graph, UnitEntityData[] all, bool whole = true) => OwnReload ? OwnLook(game, graph, all, whole) : PartyState(game, graph, all);

        private bool PartyEffects(UnitEntityData[] all) => OwnReload ? OwnTimed(all, ownUntil).Length != 0 : TacticianEveryShare().Count != 0;

        // Which timed effects there are, for the expiry records: whose, on whom and until when.
        private string OwnPicture(UnitEntityData[] all) => string.Join(";", OwnTimed(all, ownUntil).Select(buff => buff.Owner.Unit.UniqueId + buff.Blueprint.AssetGuid + buff.EndTime.Ticks + OwnId(buff.Context?.MaybeCaster)).ToArray());
    }
}
