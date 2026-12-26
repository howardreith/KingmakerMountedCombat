using System;
using System.Collections;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints.Root;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.UI.SettingsUI;
using KingmakerMountedCombat.Domain;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        private readonly JObject strike = new JObject();
        private NativeModeTransitionProbe strikeMode;
        private Phase3dHorseScenarioTranche.NativeAutomaticEndProbe strikeEnd;
        private int? riderInit, horseInit;
        private TurnController endedStrikeTurn;

        private bool ChargeReload => request.Scenario == RuntimeRequest.StrikeCold;
        private readonly JObject chargeCold = new JObject();
        private UnitEntityData savedRider, savedHorse, savedTarget;
        private Buff savedRoot;
        private MountedCombatController savedCombat;
        private double? savedDeadline;
        private bool? coldPause;

        // Process-local object IDs bind one roll to one buff. The archive, actor IDs, unique
        // blueprint instance, absolute end and game clock provide the cross-process link.
        private JObject ChargeBoundary(Game game, UnitEntityData r, UnitEntityData h, UnitEntityData victim)
        {
            var world = relationship.World;
            var pair = world.Registry.FindOwner(r);
            var combat = world.ForActor(r)?.Combat;
            var root = StrikeBuff(r);
            return new JObject {
                ["frame"] = Time.frameCount, ["ticks"] = game.TimeController.GameTime.Ticks,
                ["rider"] = r.UniqueId, ["horse"] = h.UniqueId, ["target"] = victim.UniqueId,
                ["targetHp"] = victim.Stats.HitPoints.BaseValue, ["targetDamage"] = victim.Damage,
                ["faction"] = victim.Faction?.AssetGuid, ["group"] = victim.GroupId,
                ["targetBlueprint"] = victim.Blueprint.AssetGuid, ["alive"] = victim.Descriptor.State.IsConscious,
                ["hostile"] = r.IsEnemy(victim) || victim.IsEnemy(r),
                ["pair"] = pair?.Id.ToString("D"), ["generation"] = pair?.Generation,
                ["mounted"] = pair != null && pair.Boundary.State == RelationshipState.Mounted &&
                    world.Registry.IsActiveOwner(pair, r, h) && ReferenceEquals(combat, world.ForActor(h)?.Combat),
                ["feature"] = StrikeId(CavalierChargeEffects.Source(r)), ["armor"] = StrikeArmorFacts(r),
                ["root"] = root?.Blueprint.AssetGuid, ["stock"] = StrikeArmor(r), ["end"] = root?.EndTime.Ticks,
                ["seconds"] = root?.TimeLeft.TotalSeconds, ["standard"] = r.CombatState.Cooldown.StandardAction,
                ["move"] = r.CombatState.Cooldown.MoveAction, ["swift"] = r.CombatState.Cooldown.SwiftAction,
                ["horseMove"] = h.CombatState.Cooldown.MoveAction, ["horseSwift"] = h.CombatState.Cooldown.SwiftAction,
                ["horseStandard"] = h.CombatState.Cooldown.StandardAction,
                ["combat"] = game.Player.IsInCombat && r.IsInCombat && victim.IsInCombat,
                ["admitted"] = (savedCombat ?? combat)?.MountedChargeAdmittedCount,
                ["idle"] = r.Commands.Empty && h.Commands.Empty && (savedCombat ?? combat) != null && !(savedCombat ?? combat).HasChargeOwnership &&
                    !(savedCombat ?? combat).HasActiveCommand && !nativeControls.HasUnsettledRelationshipTransition,
                ["controls"] = ChallengeControlCounters()
            };
        }

        // Observe the native member from the actual writer and the restored archive separately.
        // The asynchronous save can snapshot between request and callback.
        private JObject ChargeArchive(MountedArchiveData data)
        {
            var input = request.CavalierCold;
            var pair = data.Pairs.Single();
            var rider = pair.Rider;
            var mount = pair.Mount;
            var actors = data.Combat.Actors;
            var victim = ChargeReload ? input.ChargeTargetId : fixtureTargets.Target.UniqueId;
            if (data.SchemaVersion != MountedArchiveData.Schema || data.CampaignId != input.Manual.GameId ||
                data.AreaId != input.Manual.Area || rider.Id != input.OwnerId || mount.Id != input.PetId ||
                data.Combat.TurnBased || data.Combat.Paired?.Activation != null ||
                !actors.Single(a => a.Native.Id == victim).InCombat || rider.Standard <= 0)
                throw new InvalidOperationException("Charge archive scope");
            foreach (var unit in new[] { rider, mount })
            {
                var a = actors.Single(x => x.Native.Id == unit.Id);
                if (!a.InCombat || a.Native.Standard != unit.Standard || a.Native.Move != unit.Move || a.Native.Swift != unit.Swift)
                    throw new InvalidOperationException("Saved debt differs");
            }
            return new JObject {
                ["ticks"] = data.GameTimeTicks, ["pair"] = pair.PairId, ["generation"] = pair.Generation,
                ["rider"] = rider.Id, ["horse"] = mount.Id, ["target"] = victim,
                ["standard"] = rider.Standard, ["move"] = rider.Move, ["swift"] = rider.Swift,
                ["horseStandard"] = mount.Standard, ["horseMove"] = mount.Move, ["horseSwift"] = mount.Swift
            };
        }

        private void StartChargeCold(Game game, CavalierClassGraph graph)
        {
            var input = request.CavalierCold;
            if (coldEvidence["chargeCold"] == null) coldEvidence["chargeCold"] = chargeCold;
            var all = game.State.Units.Concat(game.Player.CrossSceneState.AllEntityData.OfType<UnitEntityData>()).Distinct().ToArray();
            savedRider = all.Single(u => u.UniqueId == input.OwnerId);
            savedHorse = all.Single(u => u.UniqueId == input.PetId);
            savedTarget = all.Single(u => u.UniqueId == input.ChargeTargetId);
            var state = ChargeBoundary(game, savedRider, savedHorse, savedTarget);
            chargeCold["loaded"] = state;
            if (!persistence.LoadedArchiveCanRestore || persistence.LoadedArchiveKind != MountedSaveReadKind.Current)
                throw new InvalidOperationException("Cold charge archive");
            chargeCold["archive"] = ChargeArchive(persistence.LoadedArchive);
            chargeCold["input"] = CreateHash(coldIsolation.Source.FolderName);
            chargeCold["producer"] = input.ProducerRunId;
            chargeCold["control"] = CreateControlFacts(game.Player.MainCharacter.Value.Descriptor);
            chargeCold["challenge"] = ObserveChallenge(savedRider.Descriptor, graph);
            chargeCold["marks"] = all.Where(u => u.Descriptor != null).Sum(u => u.Descriptor.Buffs.Enumerable.Count(
                b => ReferenceEquals(b.Blueprint, graph.ChallengeMark)));
            savedRoot = StrikeBuff(savedRider);
            savedCombat = relationship.World.ForActor(savedRider)?.Combat;
            mountedChallengeOwner = relationship.World.Registry.FindOwner(savedRider);
            if (!(bool)state["mounted"] || !(bool)state["idle"] || !(bool)state["combat"] ||
                savedRoot == null || !savedRoot.Active || (float)state["standard"] <= 0 ||
                !ReferenceEquals(savedHorse.Descriptor.Master.Value, savedRider) ||
                savedTarget.Blueprint.AssetGuid != KingmakerMountedPairRuntime.MammothBlueprintGuid ||
                !(bool)state["alive"] || !(bool)state["hostile"] || (int)state["targetHp"] != 256 ||
                (string)chargeCold["input"] != input.Manual.Sha256 ||
                savedCombat.MountedChargeAdmittedCount != 0 || !savedTarget.IsInGame || !savedTarget.IsInState)
                throw new InvalidOperationException("Restored charge state");
            coldStage = 5;
            savedDeadline = elapsedSeconds + 35;
        }

        private void AdvanceChargeCold(Game game, CavalierClassGraph graph)
        {
            if (!savedDeadline.HasValue || elapsedSeconds > savedDeadline || game.CutsceneLock ||
                game.CurrentMode != Kingmaker.GameModes.GameModeType.Default ||
                !ReferenceEquals(relationship.World.ForActor(savedRider)?.Combat, savedCombat) && !challengeDismountRequested ||
                savedCombat.HasChargeOwnership || savedCombat.MountedChargeAdmittedCount != 0 ||
                !coldIsolation.RuntimeAuthorityHeld || !saveAuthorization.IsExactPersistenceScope(coldIsolation.Authority) ||
                !NativePersistenceIsolation.IsExactAuthority(coldIsolation.Authority) ||
                !coldIsolation.Authority.MatchesLoadedIsolatedCampaignColdPlan(request.CavalierCold.Manual.FileName,
                    request.CavalierCold.Manual.Sha256, game.Player.GameId) || game.SaveManager.SavePath != coldIsolation.Authority.Root)
                throw new InvalidOperationException("Cold charge custody");
            if (game.IsPaused)
            {
                if (RuntimeRequest.UnpausedChargeLoad(request.RunId)) throw new InvalidOperationException("Cold pause");
                game.IsPaused = false;
            }
            var current = StrikeBuff(savedRider);
            if (!challengeDismountRequested)
            {
                if (!relationship.World.Registry.IsActiveOwner(mountedChallengeOwner, savedRider, savedHorse) ||
                    !savedRider.Commands.Empty || !savedHorse.Commands.Empty || savedCombat.HasActiveCommand)
                    throw new InvalidOperationException("Replayed charge");
                if (current != null)
                {
                    if (!ReferenceEquals(current, savedRoot) || chargeCold["expired"] != null ||
                        StrikeArmor(savedRider) != (int)chargeCold["loaded"]["stock"]) throw new InvalidOperationException("Restored root replaced");
                    return;
                }
                if (chargeCold["expired"] == null)
                    chargeCold["expired"] = ChargeBoundary(game, savedRider, savedHorse, savedTarget);
                if (savedRider.CombatState.Cooldown.StandardAction > 0 || savedRider.CombatState.Cooldown.MoveAction > 0 ||
                    !nativeControls.Evaluate(NativeMountedControlKind.Dismount, savedRider).IsEnabled) return;
                chargeCold["ready"] = ChargeBoundary(game, savedRider, savedHorse, savedTarget);
                challengeDismountRequested = true;
                if (!Sprint5Fixture.Click(nativeControls, savedRider, nativeControls.DismountAbility, savedRider))
                    throw new InvalidOperationException("Cold next action");
                return;
            }
            if (current != null) throw new InvalidOperationException("Regranted charge");
            if (mountedChallengeOwner.Boundary.State != RelationshipState.Unmounted ||
                nativeControls.HasUnsettledRelationshipTransition || nativeControls.HasUnsettledShellFor(mountedChallengeOwner.Boundary) ||
                !savedRider.Commands.Empty || !savedHorse.Commands.Empty) return;
            chargeCold["after"] = ChargeBoundary(game, savedRider, savedHorse, savedTarget);
            chargeCold["afterUses"] = ObserveChallenge(savedRider.Descriptor, graph);
            chargeCold["events"] = new JArray(nativeControls.SnapshotAbilityActivations()
                .Where(e => e.Phase == NativeMountedAbilityActivationPhase.CastRequested ||
                    e.Phase == NativeMountedAbilityActivationPhase.DispatchCompleted)
                .Select(e => new JObject { ["frame"] = e.Frame, ["phase"] = e.Phase.ToString(), ["activation"] = e.ActivationId,
                    ["kind"] = e.Kind.ToString(), ["ability"] = e.AbilityGuid, ["accepted"] = e.DispatchAccepted, ["caster"] = e.CasterId, ["target"] = e.TargetId }));
            var final = new JObject {
                ["exempt"] = (int)chargeCold["loaded"]["stock"] == 0, ["expired"] = StrikeArmor(savedRider) == 0,
                ["clean"] = nativeControls.PoisonedExecutionContextCount == 0,
                ["noPairTurn"] = !pairedActivationPresentProvider(), ["noPartner"] = !pairedPartnerContextPresentProvider(),
                ["riderOut"] = relationship.World.Registry.FindActive(savedRider) == null,
                ["horseOut"] = relationship.World.Registry.FindActive(savedHorse) == null,
                ["noMarks"] = (int)chargeCold["marks"] == 0, ["emptyLedger"] = CavalierChallengeService.Current.Count == 0
            };
            chargeCold["final"] = final;
            ColdAssert(final.Properties().All(p => (bool)p.Value), "loaded charge armor, expiry and next action");
            FinishCavalierIsolatedCold();
        }

        private bool PrepareStrike(Game game)
        {
            if (!ReferenceEquals(fixtureEvidence["strike"], strike)) throw new InvalidOperationException("Strike evidence detached");
            if (!fixtureAdmission.StrikeTurns) return true;
            if (game.Player.IsInCombat) throw new InvalidOperationException("Strike preparation in combat");
            if (strikeMode == null) strikeMode = new NativeModeTransitionProbe(true);
            if (!strikeMode.TemporaryValueIsCurrent) { strikeMode.DispatchTemporaryValueIfRequired(); return false; }
            strikeEnd = new Phase3dHorseScenarioTranche.NativeAutomaticEndProbe(false);
            var rider = fixtureAdmission.Rider.Stats.Initiative;
            var horse = fixtureAdmission.Horse.Stats.Initiative;
            riderInit = rider.BaseValue;
            horseInit = horse.BaseValue;
            // Same pre-combat native initiative fixture as Sprint 7. No turn, action
            // or preparation is granted to either member.
            rider.BaseValue = request.Scenario == "cavalier-strike-rider" ? 40 : -40;
            horse.BaseValue = -rider.BaseValue;
            return true;
        }

        private void ReleaseStrikeMode()
        {
            if (strikeMode == null) return;
            if (!PlayMayGoOn()) throw new InvalidOperationException("Strike mode kept: the run was stopped");
            try
            {
                try { if (riderInit.HasValue) fixtureAdmission.Rider.Stats.Initiative.BaseValue = riderInit.Value; }
                finally { if (horseInit.HasValue) fixtureAdmission.Horse.Stats.Initiative.BaseValue = horseInit.Value; }
            }
            finally
            {
                try { strikeEnd?.Dispose(); }
                finally { strikeMode.Dispose(); }
            }
            var prior = strikeMode.OriginalRawCacheHadValue ? (bool?)strikeMode.OriginalValue : null;
            strike["modeChanged"] = strikeMode.TemporaryDeliveryAttempted;
            strike["callbackRestored"] = strikeMode.RestoreDeliveryCompleted;
            strike["preferencesSame"] = strikeMode.TemporaryDeliveryAttempted ? strikeMode.PersistedValueUnchanged :
                strikeMode.PersistedMatchesOriginal;
            strike["modeCacheRestored"] = prior == strikeMode.CurrentRawCacheValue;
            strike["endCacheRestored"] = strikeEnd?.Restored == true && strikeEnd.MatchesOriginal;
            strike["restored"] = (bool)strike["endCacheRestored"] && (bool)strike["modeCacheRestored"] &&
                (bool)strike["preferencesSame"] && strikeMode.TemporaryDeliveryAttempted == strikeMode.RestoreDeliveryCompleted &&
                fixtureAdmission.Rider.Stats.Initiative.BaseValue == riderInit && fixtureAdmission.Horse.Stats.Initiative.BaseValue == horseInit;
            strikeMode = null;
            if (!(bool)strike["restored"]) throw new InvalidOperationException("Strike mode restoration");
        }

        private bool StrikeRiderTurn()
        {
            var controller = Game.Instance.TurnBasedCombatController;
            var turn = controller.CurrentTurn;
            var unit = turn?.Unit;
            if (unit == null || !CombatController.IsInTurnBasedCombat()) return false;
            if (unit == fixtureAdmission.Rider) return Chunk7NativeFixture.ReadyForTurnInput(turn);
            if (turn != endedStrikeTurn && unit.IsDirectlyControllable && unit.Commands.Empty && !unit.AreHandsBusyWithAnimation &&
                turn.CanEndTurnAndNoActing() && !controller.WaitingForUI && Phase3dHorseScenarioTranche.GetPendingNextUnit(controller) == null)
            {
                var lease = fixtureTargets.NonPairPartyAiLease;
                if (unit != fixtureAdmission.Horse && !(lease.OwnsExactMember(unit) && lease.ValidateActive()))
                    throw new InvalidOperationException("Foreign turn");
                Game.Instance.PauseBind();
                endedStrikeTurn = turn;
            }
            return false;
        }

        private static JArray StrikeXYZ(Vector3 p) => new JArray(p.x, p.y, p.z);

        // Use the hire's initial field placement only. A registered party member
        // already on the field stays where the engine put it.
        private static bool RangerFresh(int party, int area, bool state, bool active) =>
            party == 0 && area == 0 && !state && !active;

        private Vector3 RangerFieldOrigin(Game game, UnitEntityData actor, Vector3 fallback)
        {
            var center = fixtureAdmission.Rider.Position;
            float best = 0f;
            var pick = fallback;
            foreach (float radius in new[] { 3.5f, 2.75f, 4.25f })
                for (int n = 0; n < 24; n++)
                {
                    var wanted = center + Quaternion.Euler(0, n * 15, 0) * Vector3.forward * radius;
                    var node = ObstacleAnalyzer.GetNearestNode(wanted);
                    var p = node.clampedPosition;
                    if (node.node == null || !node.node.Walkable || (p-wanted).sqrMagnitude > .09f ||
                        ObstacleAnalyzer.TraceAlongNavmesh(center,p) != p) continue;
                    var gap = game.State.Units.Where(u => u != actor && u.IsInGame && u.View != null)
                        .Select(u => ChallengeHorizontalDistance(p,u.Position) - u.View.Corpulence).DefaultIfEmpty(0f).Min();
                    if (gap <= best || gap < 1.6f) continue;
                    for (int k = 0; k < 24; k++)
                    {
                        var aim = p + Quaternion.Euler(0, k * 15, 0) * Vector3.forward * 8f;
                        var range = Vector3.Distance(center, aim);
                        if (range < 7.65f || range > 8.85f || ObstacleAnalyzer.TraceAlongNavmesh(p,aim) != aim) continue;
                        best = gap;
                        pick = p;
                        break;
                    }
                }
            return pick;
        }

        private static string RangerRejection(float caster, float travel, bool walk, bool projected, bool trace, float clearance)
        {
            if (caster < 7.5f || caster > 9f) return "caster";
            if (!walk) return "node";
            if (!projected) return "projection";
            if (!trace) return "trace";
            if (travel < 7f) return "travel";
            return clearance <= .1f ? "body" : "clear";
        }

        // Same horizontal sweep as StrikePoint. A body behind the start must
        // still clear the actual origin before the half-metre margin test.
        private static double RangerGap(double dx, double dz, double x, double z, double limit)
        {
            var length2 = dx * dx + dz * dz;
            var t = length2 > 0 ? (x * dx + z * dz) / length2 : 0;
            var start = Math.Sqrt(x*x + z*z);
            t = t <= 0 && start > limit && length2 >= .25 ? .5 / Math.Sqrt(length2) : Math.Max(0, Math.Min(1,t));
            x -= t*dx;
            z -= t*dz;
            return Math.Sqrt(x*x + z*z) - limit;
        }

        // Intersect the Horse's travel ring with the Cavalier's distance band on
        // both sides. These are proposals only. Terrain and the actual spawn
        // each have to pass the full three-dimensional range and lane tests.
        private static double RangerBearing(int index, double radius, double dx, double dz)
        {
            double distance = Math.Sqrt(dx*dx + dz*dz);
            int pair = (index % 24) / 2;
            // Keep five mirrored pairs for slopes like Ranger-05. A drop
            // near five metres can put even 7.5 horizontal metres out of range.
            double band = pair < 7
                ? 8.2 + (pair % 2 == 0 ? -1 : 1) * ((pair+1)/2) * .2
                : 7.35 - (pair-7) * .35;
            double cosine = distance > .001 ? (distance*distance + radius*radius - band*band)/(2*distance*radius) : 2;
            if (Math.Abs(cosine) > 1) return index%24 * Math.PI/12;
            return Math.Atan2(dx,dz) + (index%2 == 0 ? 1 : -1) * Math.Acos(cosine);
        }

        // Same horizontal lane sampler, centre interpolation and navmesh tolerance as
        // MountedChargeGeometry. Before spawn there is only a prefab, never a moved target.
        private static bool RangerFootprint(JObject p, Vector3 start, Vector3 end, float radius, float reach)
        {
            var line = (end - start).To2D();
            var total = line.magnitude;
            var unit = line.normalized;
            var landing = total - reach;
            p["landing"] = StrikeXYZ(Vector3.Lerp(start, end, total > 0 ? landing / total : 0f));
            p["stop"] = landing;
            int samples = 0;
            float last = 0f, lateral = 0f;
            bool Side(Vector3 center, float along, float offset)
            {
                var wanted = center + (new Vector2(-unit.y, unit.x) * offset).To3D();
                var actual = ObstacleAnalyzer.TraceAlongNavmesh(center, wanted);
                samples++;
                last = along;
                lateral = offset;
                if ((actual.To2D() - wanted.To2D()).sqrMagnitude < .0025f) return true;
                p["blocked"] = new JObject { ["along"]=along, ["offset"]=offset,
                    ["wanted"]=StrikeXYZ(wanted), ["actual"]=StrikeXYZ(actual) };
                return false;
            }
            bool clear = MountedChargeLane.Clear(total, reach, radius, (along, offset) => {
                var center = Vector3.Lerp(start, end, along / total);
                return Side(center, along, offset) && Side(center, along, -offset);
            });
            p["samples"] = samples;
            p["lastAlong"] = last;
            p["lastOffset"] = lateral;
            p["flanks"] = clear;
            return clear;
        }

        private Vector3 RangerLane(UnitEntityData victim, bool targeting = false)
        {
            var mover = ChargeHorse;
            bool screen = RuntimeRequest.RangerFlanks(request.RunId);
            var name = targeting ? "targetCheck" : victim == null ? "approach" : "spawnCheck";
            var view = victim?.View;
            if (screen && victim == null)
                view = ResourcesLibrary.TryGetBlueprint<BlueprintUnit>(KingmakerMountedPairRuntime.MammothBlueprintGuid)?.Prefab?.Load();
            var weapon = ChargeRider.GetFirstWeapon();
            var start = mover.Position;
            if (screen)
            {
                var check = new JObject { ["frame"]=Time.frameCount, ["origin"]=StrikeXYZ(start), ["horseView"]=mover.View != null,
                    ["targetView"]=view != null, ["riderView"]=ChargeRider.View != null };
                strike[name] = check;
                if (victim != null) check["at"]=StrikeXYZ(victim.Position);
                if (mover.View == null || view == null || ChargeRider.View == null || weapon?.Blueprint?.IsMelee != true ||
                    view.Corpulence <= 0 || mover.View.Corpulence <= 0 || weapon.AttackRange.Meters <= 0 ||
                    (victim != null && victim.Blueprint.AssetGuid != KingmakerMountedPairRuntime.MammothBlueprintGuid))
                    throw new InvalidOperationException("Ranger geometry input");
            }
            var caster = fixtureAdmission.Rider.Position;
            var bodies = Game.Instance.State.Units.Where(u => u.IsInGame && u.View != null &&
                u != ChargeRider && u != mover && u != victim).ToArray();
            var points = new JArray();
            var counts = new JObject();
            var lane = new JObject {
                ["frame"]=Time.frameCount, ["mover"]=mover.UniqueId, ["radius"]=mover.View.Corpulence,
                ["rider"]=ChargeRider.UniqueId, ["riderAt"]=StrikeXYZ(ChargeRider.Position),
                ["caster"]=fixtureAdmission.Rider.UniqueId, ["origin"]=StrikeXYZ(start), ["casterAt"]=StrikeXYZ(caster),
                ["bodies"]=new JArray(bodies.Select(u => new JObject { ["id"]=u.UniqueId, ["at"]=StrikeXYZ(u.Position),
                    ["radius"]=u.View.Corpulence, ["party"]=Game.Instance.Player.PartyCharacters.Any(c => c.Value == u) })),
                ["party"]=new JArray(Game.Instance.Player.PartyCharacters.Select(c => c.Value)
                    .Where(u => u != null && u.IsInGame && u.View != null && u != ChargeRider && u != mover && u != victim)
                    .Select(u => u.UniqueId)),
                ["points"]=points, ["reasons"]=counts
            };
            strike[name]=lane;
            if (screen)
            {
                lane["horseView"]=mover.View != null;
                lane["targetView"]=view != null;
                lane["riderView"]=ChargeRider.View != null;
                lane["prefab"]=victim == null;
                lane["blueprint"]=KingmakerMountedPairRuntime.MammothBlueprintGuid;
                lane["targetRadius"]=view.Corpulence;
                lane["weapon"]=weapon.Blueprint.AssetGuid;
                lane["reach"]=weapon.AttackRange.Meters;
                bool turnSetting = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
                lane["turnSetting"]=turnSetting;
                float baseRange = turnSetting ? TurnController.MetersOfFiveFootStep + GameConsts.MinWeaponRange.Meters : 10.Feet().Meters;
                lane["baseRange"]=baseRange;
                lane["minimum"]=baseRange + mover.View.Corpulence + view.Corpulence;
                if (victim != null) lane["targetAt"]=StrikeXYZ(victim.Position);
                lane["maximum"]=MountedChargeGeometry.MaximumRange(mover);
                if (victim != null && ((float)strike["approach"]["targetRadius"] != view.Corpulence ||
                    (float)strike["approach"]["radius"] != mover.View.Corpulence ||
                    (float)strike["approach"]["reach"] != weapon.AttackRange.Meters))
                    lane["changed"]=true;
            }
            if (victim != null) lane["target"]=victim.UniqueId;
            bool ground = RuntimeRequest.RangerGround(request.RunId) && victim == null;
            var radii = ground ? new[] {8f,7.5f,9f} : new[] {9f,8f,7.5f};
            for (int index=0;index<(victim == null ? 72 : 1);index++)
            {
                float radius = radii[index/24];
                float angle = ground ? (float)(RangerBearing(index, radius, caster.x-start.x, caster.z-start.z) * 180 / Math.PI) : (index%24)*15f;
                var radial = victim != null ? victim.Position :
                    start + Quaternion.Euler(0f,angle,0f) * Vector3.forward * radius;
                var wanted = ground ? GeometryUtils.ProjectToGround(radial) : radial;
                var near = ObstacleAnalyzer.GetNearestNode(wanted);
                var point = victim != null ? wanted : near.clampedPosition;
                var walk = near.node != null && near.node.Walkable;
                bool projected = (near.clampedPosition-wanted).sqrMagnitude <= .09f;
                var range = Vector3.Distance(caster, point);
                var travel = ChallengeHorizontalDistance(start, point);
                var endpoint = walk ? ObstacleAnalyzer.TraceAlongNavmesh(start,point) : start;
                bool trace = walk && endpoint == point;
                double minimum = double.MaxValue;
                string closest = null;
                foreach (var u in bodies)
                {
                    var gap = RangerGap(point.x-start.x,point.z-start.z,u.Position.x-start.x,u.Position.z-start.z,
                        u.View.Corpulence+mover.View.Corpulence);
                    if (gap < minimum) { minimum=gap; closest=u.UniqueId; }
                }
                var reason = RangerRejection(range,travel,walk,projected,trace,(float)minimum);
                float surfaceRange = Vector3.Distance(caster,wanted);
                if (ground && reason == "clear" && (surfaceRange < 7.5f || surfaceRange > 9f)) reason="caster";
                points.Add(new JObject { ["wanted"]=StrikeXYZ(wanted), ["clamped"]=StrikeXYZ(near.clampedPosition),
                    ["point"]=StrikeXYZ(point), ["range"]=range, ["travel"]=travel, ["walk"]=walk,
                    ["projected"]=projected, ["trace"]=trace, ["clearance"]=minimum, ["nearest"]=closest, ["reason"]=reason });
                if (ground)
                {
                    points.Last["radial"]=StrikeXYZ(radial);
                    points.Last["surfaceRange"]=surfaceRange;
                }
                if (screen)
                {
                    var p = (JObject)points.Last;
                    var distance = Vector3.Distance(start,point);
                    p["distance"]=distance;
                    p["endpoint"]=StrikeXYZ(endpoint);
                    p["ground"]=StrikeXYZ(GeometryUtils.ProjectToGround(point));
                    float reach = mover.View.Corpulence + view.Corpulence + weapon.AttackRange.Meters;
                    bool clear = trace && RangerFootprint(p,start,point,mover.View.Corpulence,reach);
                    if (reason == "clear")
                    {
                        if (lane["changed"] != null) reason="geometry";
                        else if (distance < (float)lane["minimum"] || distance > (float)lane["maximum"] ||
                            GeometryUtils.MechanicsDistance(start,point) <= reach) reason="range";
                        else if (travel - reach <= mover.View.Corpulence) reason="range";
                        else if (!clear) reason="flank";
                    }
                    p["reason"]=reason;
                }
                counts[reason]=(int?)counts[reason]+1 ?? 1;
                if (reason == "clear") return point;
            }
            throw new InvalidOperationException("No Ranger corridor");
        }

        // Select a point before provisioning. Never move an actor to manufacture a lane.
        private Vector3 StrikePoint()
        {
            if (RuntimeRequest.RangerCorridor(request.RunId)) return RangerLane(null);
            var mover = fixtureAdmission.OnFoot ? ChargeRider : ChargeHorse;
            var start = mover.Position;
            var radii = fixtureAdmission.OnFoot ? new[] { 7.75f, 7.5f, 8f } : new[] { 9f, 8f, 7.5f };
            foreach (float radius in radii)
                for (int angle = 0; angle < 360; angle += 15)
                {
                    var wanted = start + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
                    var near = ObstacleAnalyzer.GetNearestNode(wanted);
                    var point = near.clampedPosition;
                    float casterDistance = Vector3.Distance(point, fixtureAdmission.Rider.Position);
                    if (fixtureAdmission.Ranger && (casterDistance < 7.5f || casterDistance > 9f)) continue;
                    if (fixtureAdmission.OnFoot && (casterDistance < 7.25f || casterDistance > 8.1f)) continue;
                    if (near.node == null || !near.node.Walkable || (point - wanted).sqrMagnitude > .09f ||
                        ObstacleAnalyzer.TraceAlongNavmesh(start, point) != point) continue;
                    var travel = point - start;
                    travel.y = 0f;
                    if (travel.sqrMagnitude < 49f) continue;
                    if (Game.Instance.State.Units.Any(u =>
                    {
                        if (!u.IsInGame || u == ChargeRider || (!fixtureAdmission.OnFoot && u == ChargeHorse) || u.View == null) return false;
                        float t = Vector3.Dot(u.Position - start, travel) / travel.sqrMagnitude;
                        float limit = u.View.Corpulence + mover.View.Corpulence;
                        // Retain actual clearance at the settled origin. Check the extra margin
                        // one step away only for bodies the pair is already moving away from.
                        var nearest = start + travel * Mathf.Clamp01(t);
                        if (t <= 0f && ChallengeHorizontalDistance(u.Position, start) > limit)
                            nearest = start + travel.normalized * .5f;
                        return ChallengeHorizontalDistance(u.Position, nearest) <= limit + .1f;
                    })) continue;
                    return point;
                }
            throw new InvalidOperationException("No charge corridor");
        }

        private static Buff StrikeBuff(UnitEntityData actor) => actor.Buffs.Enumerable.SingleOrDefault(
            b => ReferenceEquals(b.Blueprint, BlueprintRoot.Instance.SystemMechanics.ChargeBuff));

        private static int StrikeId(object value) => value == null ? 0 : RuntimeHelpers.GetHashCode(value);
        private static int StrikeArmor(UnitEntityData actor) => actor.Stats.AC.Modifiers.Where(m =>
            (int)m.ModDescriptor == 0 && ReferenceEquals(m.Source?.Blueprint, BlueprintRoot.Instance.SystemMechanics.ChargeBuff)).Sum(m => m.ModValue);

        // A contextual modifier may offset a penalty numerically. Keep the actual handles,
        // descriptors and values, even when the resulting armor contribution is zero.
        private static JObject StrikeArmorFacts(UnitEntityData actor)
        {
            var root = StrikeBuff(actor);
            var ability = CavalierChallengeService.ActiveGraph;
            return new JObject { ["actor"] = actor.UniqueId, ["frame"] = Time.frameCount, ["buff"] = StrikeId(root),
                ["active"] = root != null && root.Active,
                ["entries"] = new JArray(actor.Stats.AC.Modifiers.Where(m => m.Source != null &&
                    (ReferenceEquals(m.Source.Blueprint, BlueprintRoot.Instance.SystemMechanics.ChargeBuff) ||
                     ReferenceEquals(m.Source.Blueprint, ability.Challenge) || ReferenceEquals(m.Source.Blueprint, ability.ChallengeMark)))
                    .Select(m => new JArray(StrikeId(m.Source), m.Source.Blueprint.AssetGuid, (int)m.ModDescriptor, m.ModValue))) };
        }

        private Kingmaker.EntitySystem.Stats.ModifiableValue.Modifier strikeDefense;

        private sealed class StrikeRolls : IGlobalRulebookHandler<RuleAttackRoll>, IGlobalRulebookHandler<RuleDealDamage>, IGlobalRulebookHandler<RuleCalculateWeaponStats>, IDisposable
        {
            private readonly RuntimeAutomationHost host;
            private readonly MountedCombatController combat;
            private readonly CavalierClassGraph graph;
            private readonly IDisposable subscription;
            internal readonly JArray Rows = new JArray();

            internal StrikeRolls(RuntimeAutomationHost host, MountedCombatController combat, CavalierClassGraph graph)
            {
                this.host = host;
                this.combat = combat;
                this.graph = graph;
                subscription = EventBus.Subscribe(this);
            }

            public void Dispose() => subscription.Dispose();
            private RuleAttackRoll observed;
            internal UnitAttack FootOrder { get; private set; }
            internal bool FootSettled() => FootOrder != null && FootOrder.IsActed && FootOrder.IsFinished &&
                FootOrder.Result == UnitCommand.ResultType.Success && FootOrder.IsCharge &&
                ReferenceEquals(FootOrder.Executor, host.ChargeRider) && ReferenceEquals(FootOrder.Target, host.fixtureTargets.Target) &&
                observed != null && ReferenceEquals(FootOrder.LastAttackRule, observed.RuleAttackWithWeapon);
            public void OnEventAboutToTrigger(RuleCalculateWeaponStats stats) { }
            public void OnEventDidTrigger(RuleCalculateWeaponStats stats) => CavalierDamageTerms.Observe(stats);
            public void OnEventAboutToTrigger(RuleDealDamage damage) { }
            public void OnEventDidTrigger(RuleDealDamage damage)
            {
                if (!(host.fixtureAdmission.OtherOwner || host.fixtureAdmission.OnFoot || host.fixtureAdmission.Miss) || damage.Initiator != host.ChargeRider) return;
                try
                {
                    var delivered = Rows.Cast<JObject>().SingleOrDefault(r => (int)r["roll"] == StrikeId(damage.AttackRoll));
                    if (delivered == null || observed == null || !observed.IsHit || !ReferenceEquals(observed, damage.AttackRoll) ||
                        !ReferenceEquals(observed.Target, damage.Target) || delivered["packet"] != null || damage.IsFake)
                        throw new InvalidOperationException("Unattributed charge damage");
                    delivered["packet"] = new JObject { ["actor"] = damage.Initiator.UniqueId, ["target"] = damage.Target.UniqueId,
                        ["frame"] = Time.frameCount, ["roll"] = StrikeId(observed), ["attack"] = StrikeId(observed.RuleAttackWithWeapon),
                        ["rule"] = StrikeId(damage), ["beforeDifficulty"] = damage.DamageBeforeDifficulty, ["damage"] = damage.Damage };
                }
                catch (Exception e) { host.challengeRollErrors.Add(e.ToString()); }
            }

            public void OnEventAboutToTrigger(RuleAttackRoll roll) { }
            public void OnEventDidTrigger(RuleAttackRoll roll)
            {
                var rider = host.ChargeRider;
                var horse = host.ChargeHorse;
                if (roll.Initiator != rider && roll.Initiator != horse) return;
                try
                {
                    if (host.fixtureAdmission.OnFoot && host.relationship.World.Registry.FindOwner(rider) != null)
                        throw new InvalidOperationException("Unexpected pair");
                    if (Rows.Count >= 16) throw new InvalidOperationException("Strike roll bound");
                    UnitAttack command = host.fixtureAdmission.OnFoot ?
                        rider.Commands.Raw.OfType<UnitAttack>().Single(c => c.IsCharge && c.Target == host.fixtureTargets.Target &&
                            ReferenceEquals(c.Executor, rider) && ReferenceEquals(c.LastAttackRule, roll.RuleAttackWithWeapon)) :
                        combat.OwnedChargeCommand;
                    var buff = StrikeBuff(rider);
                    var weapon = roll.RuleAttackWithWeapon;
                    // Stock AttackOfOpportunityAttackBonus adds a temporary stat modifier
                    // at the outer roll. Only the extra +2 belongs to the inner rule list.
                    var stock = rider.Stats.AdditionalAttackBonus.Modifiers.Where(m =>
                        ReferenceEquals(m.Source?.Blueprint, BlueprintRoot.Instance.SystemMechanics.ChargeBuff)).ToArray();
                    var bonuses = roll.AttackBonusRule.BonusSources;
                    var source = rider.Descriptor.GetFact(graph.Charge);
                    var row = new JObject {
                        ["frame"] = Time.frameCount, ["actor"] = roll.Initiator.UniqueId, ["target"] = roll.Target.UniqueId,
                        ["pair"] = host.fixtureAdmission.OnFoot ? null : host.CaptureChallengePair(), ["order"] = StrikeId(command),
                        ["attack"] = StrikeId(weapon), ["last"] = StrikeId(command?.LastAttackRule),
                        ["roll"] = StrikeId(roll), ["d20"] = (int)roll.Roll, ["hit"] = roll.IsHit,
                        ["weapon"] = roll.Weapon.Blueprint.AssetGuid, ["melee"] = roll.Weapon.Blueprint.IsMelee,
                        ["opportunity"] = weapon.IsAttackOfOpportunity, ["charge"] = weapon.IsCharge,
                        ["buff"] = StrikeId(buff), ["feature"] = StrikeId(source), ["ac"] = StrikeArmor(rider),
                        ["confirmed"] = roll.IsCriticalConfirmed, ["attackBonus"] = roll.AttackBonus,
                        ["stock"] = new JArray(stock.Select(m => new JObject {
                            ["id"] = StrikeId(m.Source), ["blueprint"] = m.Source.Blueprint.AssetGuid, ["value"] = m.ModValue })),
                        ["sources"] = new JArray(bonuses.Select(b => new JObject {
                            ["id"] = StrikeId(b.Source), ["blueprint"] = b.Source?.Blueprint.AssetGuid, ["value"] = b.Bonus })),
                        ["damage"] = new JArray(CavalierDamageTerms.Of(weapon)
                            .Where(m => ReferenceEquals(m.Source?.Blueprint, graph.Challenge) || ReferenceEquals(m.Source?.Blueprint, graph.Charge))
                            .Select(m => new JObject { ["value"] = m.ModValue, ["source"] = m.Source.Blueprint.AssetGuid,
                                ["descriptor"] = m.ModDescriptor.ToString() })),
                        ["calculation"] = NativeAttackBonusEvidence.Capture(roll), ["penalty"] = roll.AttackBonusPenalty,
                        ["armor"] = StrikeArmorFacts(rider), ["defense"] = roll.TargetAC, ["result"] = roll.Result.ToString(),
                        ["autoHit"] = roll.AutoHit, ["autoMiss"] = roll.AutoMiss,
                        ["defenseRule"] = StrikeId(roll.ACRule), ["calculatedAC"] = roll.ACRule?.TargetAC,
                        ["adjustment"] = host.strikeDefense != null && roll.Target.Stats.AC.Modifiers.Contains(host.strikeDefense)
                            ? StrikeId(host.strikeDefense) : 0,
                        // Since the Sprint 03B Banner (level 5): the attacker's Banner effects with their sources' Cavalier levels, its
                        // blindness, and the Banner's roll-scoped morale modifiers, so the reader attributes the Banner term.
                        ["bannerEffects"] = StrikeBannerEffects(roll.Initiator, graph),
                        ["bannerBlind"] = roll.Initiator.Descriptor.State.HasCondition(UnitCondition.Blindness),
                        ["bannerSeeInvisibility"] = roll.Initiator.Descriptor.State.HasCondition(UnitCondition.SeeInvisibility),
                        ["banner"] = StrikeBannerModifiers(roll.Initiator, graph),
                        // Row shape version: 2 = the Banner fields above are written (a row without it predates the Banner).
                        ["recordVersion"] = 2
                    };
                    if (host.fixtureAdmission.Multi)
                    {
                        row["marks"] = CavalierChallengeService.Current.Count;
                        row["targetMarks"] = roll.Target.Descriptor.Buffs.Enumerable.Count(v => ReferenceEquals(v.Blueprint, graph.ChallengeMark));
                    }
                    if (host.fixtureAdmission.Dual)
                    {
                        row["marks"] = host.SimultaneousMarks(graph);
                        if (!JToken.DeepEquals(row["marks"], host.overlap["marks"])) throw new InvalidOperationException("Changed paid marks");
                    }
                    Rows.Add(row);
                    observed = roll;
                    if (host.fixtureAdmission.OnFoot) FootOrder = command;
                    var plus = bonuses.Where(b => ReferenceEquals(b.Source?.Blueprint, graph.Charge)).ToArray();
                    int eligible = !host.fixtureAdmission.OnFoot && !host.fixtureAdmission.Ranger && host.fixtureAdmission.LevelGoal >= 3 ? 1 : 0;
                    int expected = Rows.Count == 1 ? eligible : 0;
                    if ((Rows.Count > 1 && !host.fixtureAdmission.Multi) || command == null || !ReferenceEquals(weapon, command.LastAttackRule) ||
                        rider != roll.Initiator || roll.Target != host.fixtureTargets.Target || (Rows.Count == 1 && !weapon.IsCharge) ||
                        !roll.Weapon.Blueprint.IsMelee || weapon.IsAttackOfOpportunity || buff == null || !buff.Active ||
                        stock.Length != 1 || !ReferenceEquals(stock[0].Source, buff) || stock[0].ModValue != 2 ||
                        bonuses.Any(b => ReferenceEquals(b.Source, buff)) || plus.Length != expected ||
                        plus.Any(b => !ReferenceEquals(source, b.Source) || b.Bonus != 2) || StrikeArmor(rider) != (eligible == 0 ? -2 : 0))
                        throw new InvalidOperationException("Charge roll contribution");
                }
                catch (Exception e) { host.challengeRollErrors.Add(e.ToString()); }
            }
        }

        // Each Banner effect's source at the roll: its Cavalier level, the conditions the Banner rules read (consciousness, sleep,
        // unconsciousness, invisibility) and whether the attacker is the source itself or its ally.
        private static JArray StrikeBannerEffects(UnitEntityData actor, CavalierClassGraph graph) => new JArray(actor.Descriptor.Buffs.Enumerable
            .Where(b => ReferenceEquals(b.Blueprint, graph.BannerEffect)).Select(b =>
            {
                var source = b.Context?.MaybeCaster;
                var state = source?.Descriptor.State;
                return new JObject { ["caster"] = source?.UniqueId, ["level"] = source?.Descriptor.Progression.GetClassLevel(graph.Class) ?? 0,
                    ["conscious"] = state != null && state.IsConscious, ["sleeping"] = state != null && state.HasCondition(UnitCondition.Sleeping),
                    ["unconscious"] = state != null && state.HasCondition(UnitCondition.Unconscious), ["invisible"] = state != null && state.HasCondition(UnitCondition.Invisible),
                    ["self"] = ReferenceEquals(source, actor), ["ally"] = source != null && (ReferenceEquals(source, actor) || actor.IsAlly(source)) };
            }));

        private static JArray StrikeBannerModifiers(UnitEntityData actor, CavalierClassGraph graph) => new JArray(actor.Stats.AdditionalAttackBonus.Modifiers
            .Where(m => ReferenceEquals(m.Source?.Blueprint, graph.BannerEffect)).Select(m => new JObject { ["value"] = m.ModValue,
                ["descriptor"] = m.ModDescriptor.ToString(), ["caster"] = (m.Source as Buff)?.Context?.MaybeCaster?.UniqueId }));

        private Vector3 StrikeSide(UnitEntityData rider, UnitEntityData mark, UnitEntityData horse)
        {
            foreach (float radius in new[] { 3.5f, 4.5f, 5.5f })
                for (int step = 0; step < 16; step++)
                {
                    var point = horse.Position + Quaternion.Euler(0f, step * 22.5f, 0f) * Vector3.forward * radius;
                    var near = ObstacleAnalyzer.GetNearestNode(point);
                    var p = near.clampedPosition;
                    if (near.node != null && near.node.Walkable && (p-point).magnitude < .3f &&
                        ObstacleAnalyzer.TraceAlongNavmesh(horse.Position, p) == p &&
                        (p-mark.Position).magnitude > mark.View.Corpulence + 2f &&
                        Game.Instance.State.Units.All(u => !u.IsInGame || u.View == null ||
                            (p-u.Position).magnitude > u.View.Corpulence + mark.View.Corpulence + .1f)) return p;
                }
            throw new InvalidOperationException("No clear adjacent bystander placement");
        }

        private UnitEntityData ChargeRider => fixtureAdmission.Ranger ? fixtureAdmission.SecondRider : fixtureAdmission.Rider;
        private UnitEntityData ChargeHorse => fixtureAdmission.Ranger ? fixtureAdmission.SecondHorse : fixtureAdmission.Horse;
        private bool rangerPrepared;
        private int rangerHands = -1;
        private object rangerWeapon;

        private bool RestoreRangerHands()
        {
            if (rangerHands < 0) return true;
            if (!PlayMayGoOn()) return false;
            fixtureAdmission.AssertRanger();
            var rider = fixtureAdmission.SecondRider;
            if (Game.Instance.Player.IsInCombat || !rider.Commands.Empty || GameHandsPending(rider)) return false;
            if (rider.Body.CurrentHandEquipmentSetIndex != rangerHands)
            {
                rider.Body.CurrentHandEquipmentSetIndex = rangerHands;
                return false;
            }
            if (!ReferenceEquals(rangerWeapon, rider.GetFirstWeapon())) throw new InvalidOperationException("Ranger hands changed");
            var restored = StrikeEquipment(Game.Instance);
            strike["ranger"]["restoredItems"] = restored;
            if (!JToken.DeepEquals(strike["collateral"][1]["items"], restored))
                throw new InvalidOperationException("Ranger equipment changed");
            strike["ranger"]["handsRestored"] = true;
            rangerHands = -1;
            return true;
        }

        private static JArray StrikeEquipment(Game game) => new JArray(
            game.Player.Inventory.Items.OrderBy(i => i.Blueprint.AssetGuid + "/" + i.Count, StringComparer.Ordinal)
                    .ThenBy(i => StrikeId(i)).Select(i => new JObject {
                        ["item"] = StrikeId(i), ["blueprint"] = i.Blueprint.AssetGuid, ["count"] = i.Count,
                        ["actor"] = i.HoldingSlot?.Owner?.Unit?.UniqueId, ["slot"] = StrikeId(i.HoldingSlot),
                        ["type"] = i.HoldingSlot?.GetType().Name,
                        ["bound"] = i.HoldingSlot != null && ReferenceEquals(i.HoldingSlot.MaybeItem, i)
                    }));

        // Ranger-03 observed these six individual starter items on the hire commit.
        // Compare every original item (including its owner and slot), then freeze the entire post-hire state.
        private static bool StrikeHireInventory(JArray trace, string actor)
        {
            var original = (JArray)trace[0]["items"];
            var equipped = (JArray)trace[1]["items"];
            var kit = new[] {
                "201f6150321e09048bd59e9b7f558cb0/HandSlot",
                "238ac092fad27144c9514f82917fbec9/HandSlot",
                "a85d51d0fb905f940b951eec60388bac/HandSlot",
                "afbe88d27a0eb544583e00fa78ffb2c7/ArmorSlot",
                "bc93a78d71bef084fa155e529660ed0d/UsableSlot",
                "d52566ae8cbe8dc4dae977ef51c27d91/UsableSlot",
            };
            var added = equipped.Where(i => (string)i["actor"] == actor).ToArray();
            if (original.Any(i => (string)i["actor"] == actor) ||
                equipped.Any(i => (int)i["item"] == 0) ||
                equipped.Select(i => (int)i["item"]).Distinct().Count() != equipped.Count ||
                equipped.Where(i => (int)i["slot"] != 0).GroupBy(i => (int)i["slot"]).Any(g => g.Count() != 1) ||
                !JToken.DeepEquals(original, new JArray(equipped.Where(i => (string)i["actor"] != actor))) ||
                added.Any(i => (int)i["count"] != 1 || !(bool)i["bound"] || (int)i["slot"] == 0) ||
                !added.Select(i => (string)i["blueprint"] + "/" + (string)i["type"]).SequenceEqual(kit)) return false;
            var before = trace[0]["rewards"];
            var hire = trace[1]["rewards"];
            return new[] { "money", "riderXp", "mainXp" }.All(k => JToken.DeepEquals(before[k], hire[k])) &&
                trace.Skip(2).All(t => JToken.DeepEquals(t["rewards"], hire) && JToken.DeepEquals(t["items"], equipped));
        }

        private IEnumerator PrepareStrikeRanger(Game game)
        {
            fixtureAdmission.AssertLive();
            var roster = game.Player.PartyCharacters.Select(c => c.Value).ToArray();
            var build = new Sprint8Build(logger)
            {
                Race = ResourcesLibrary.TryGetBlueprint<BlueprintRace>(CreateHumanRaceGuid),
                ClassFor = level => ResourcesLibrary.TryGetBlueprint<BlueprintCharacterClass>(Chunk7OrdinaryBuildDriver.RangerClassGuid),
                Name = "KMC Ranger", AvoidOption = CreateFaultingForeignOption
            };
            build.Choices[HorseCompanionBlueprintService.HuntersBondGuid] = HorseCompanionBlueprintService.RangerSelectionGuid;
            build.Choices[HorseCompanionBlueprintService.RangerSelectionGuid] = HorseCompanionBlueprintService.FeatureGuid;
            var ui = game.UI.CharacterBuildController;
            if (game.Player.IsInCombat || ui == null || ui.LevelUpController != null || CavalierDialogShown() ||
                CavalierClass.PrivatelyPublished) throw new InvalidOperationException("Hire not ready");
            var auto = SettingsRoot.Instance.AutoLevelup.CurrentValue;
            var collateral = new JArray();
            strike["collateral"] = collateral;
            // Keep the first differing stage, even if advancement never produces a final Ranger row.
            void Snapshot(string stage)
            {
                var rewards = FixtureRewards(game, fixtureAdmission.Rider);
                var items = StrikeEquipment(game);
                collateral.Add(new JObject { ["phase"] = stage, ["frame"] = Time.frameCount,
                    ["actor"] = build.Hired?.Unit?.UniqueId, ["owner"] = fixtureAdmission.Rider.UniqueId,
                    ["main"] = game.Player.MainCharacter.Value.UniqueId, ["levels"] = build.Levels.Count,
                    ["private"] = CavalierClass.PrivatelyPublished, ["auto"] = (int)SettingsRoot.Instance.AutoLevelup.CurrentValue,
                    ["rewards"] = rewards, ["items"] = items });
            }
            Snapshot("before");
            try
            {
                SettingsRoot.Instance.AutoLevelup.CurrentValue = AutolevelupState.Off;
                var hire = CommitFixtureHire(game, build);
                try { while (hire.MoveNext()) yield return null; }
                finally { (hire as IDisposable)?.Dispose(); }
            }
            finally { SettingsRoot.Instance.AutoLevelup.CurrentValue = auto; }
            Snapshot("hire");
            if (SettingsRoot.Instance.AutoLevelup.CurrentValue != auto || build.Hired == null || roster.Contains(build.Hired.Unit))
                throw new InvalidOperationException("Ranger commit");
            var actor = build.Hired.Unit;
            var prog = actor.Descriptor.Progression;
            var registration = new JObject { ["rider"] = actor.UniqueId, ["commit"] = Time.frameCount };
            var stages = new JArray();
            strike["registration"] = registration;
            registration["stages"] = stages;
            // A Hire commit need not coincide with native area registration. No new
            // level may touch the descriptor until the exact new actor is in play.
            yield return null;
            fixtureAdmission.AssertLive();
            if (actor.Destroyed || actor.ShouldBeDestroyed || !ReferenceEquals(actor.Descriptor, build.Hired) ||
                roster.Contains(actor) || prog.CharacterLevel != 1 || game.Player.IsInCombat || CavalierDialogShown())
                throw new InvalidOperationException("Lost fresh Ranger");
            var near = game.Player.MainCharacter.Value.Position;
            var screened = RuntimeRequest.RangerCorridor(request.RunId) || fixtureAdmission.CotwComparison;
            if (screened)
            {
                registration["hireAt"] = StrikeXYZ(actor.Position);
                var party = game.Player.PartyCharacters.Count(c => ReferenceEquals(c.Value, actor));
                var area = game.State.Units.Count(u => ReferenceEquals(u, actor));
                var fresh = RangerFresh(party,area,actor.IsInState,actor.IsInGame);
                registration["initialParty"] = party;
                registration["initialArea"] = area;
                registration["initialState"] = actor.IsInState;
                registration["initialActive"] = actor.IsInGame;
                registration["fresh"] = fresh;
                if (party > 1 || area > 1) throw new InvalidOperationException("Duplicate hire");
                if (fresh)
                {
                    near = RangerFieldOrigin(game, actor, near);
                    registration["initialPlacement"] = StrikeXYZ(near);
                    Sprint8Build.BringToField(actor, near);
                }
                else
                {
                    // Register the new hire without writing Position, then wait
                    // for both collections and a live view before a native move.
                    if (party == 0) game.Player.AddCompanion(actor);
                    if (!actor.IsInGame) actor.IsInGame = true;
                }
                registration["enteredAt"] = StrikeXYZ(actor.Position);
            }
            else Sprint8Build.BringToField(actor, near);
            registration["field"] = Time.frameCount;
            Snapshot("field");
            if (screened)
            {
                do
                {
                    yield return null;
                    fixtureAdmission.AssertLive();
                    if (actor.Destroyed || actor.ShouldBeDestroyed || !ReferenceEquals(build.Hired.Unit,actor) ||
                        game.Player.IsInCombat || actor.IsInCombat || CavalierDialogShown()) throw new InvalidOperationException("Field lost");
                } while (!actor.IsInGame || !actor.IsInState || actor.View?.AgentASP == null || !actor.Commands.Empty ||
                    game.Player.PartyCharacters.Count(c => ReferenceEquals(c.Value,actor)) != 1 ||
                    game.State.Units.Count(u => ReferenceEquals(u, actor)) != 1);
                registration["activeFrame"] = Time.frameCount;
                registration["activeAt"] = StrikeXYZ(actor.Position);
                if (!(bool)registration["fresh"])
                {
                    var destination = RangerFieldOrigin(game, actor, actor.Position);
                    if (ChallengeHorizontalDistance(destination,actor.Position) > .75f)
                    {
                        var move = new UnitMoveTo(destination,.25f) { CreatedByPlayer=true };
                        registration["moveTo"] = StrikeXYZ(destination);
                        registration["move"] = RuntimeHelpers.GetHashCode(move);
                        actor.Commands.Run(move);
                        do
                        {
                            yield return null;
                            fixtureAdmission.AssertLive();
                            if (actor.Destroyed || !actor.IsInGame || game.Player.IsInCombat || !ReferenceEquals(build.Hired.Unit,actor))
                                throw new InvalidOperationException("Hire move lost");
                        } while (!move.IsFinished || !actor.Commands.Empty);
                        registration["moveFinished"] = Time.frameCount;
                    }
                }
                registration["settledAt"] = StrikeXYZ(actor.Position);
                registration["settledFrame"] = Time.frameCount;
            }
            for (int next = 2; next <= 4; next++)
            {
                int xp = BlueprintRoot.Instance.Progression.XPTable.GetBonus(next);
                var step = new JObject { ["next"] = next, ["threshold"] = xp };
                stages.Add(step);
                do
                {
                    yield return null;
                    fixtureAdmission.AssertLive();
                    step["frame"] = Time.frameCount;
                    step["level"] = prog.CharacterLevel;
                    step["xp"] = prog.Experience;
                    step["rate"] = game.Player.ExperienceRatePercent;
                    step["state"] = actor.IsInState;
                    step["active"] = actor.IsInGame;
                    step["registered"] = game.Player.PartyCharacters.Count(c => ReferenceEquals(c.Value,actor));
                    step["view"] = actor.View?.AgentASP != null;
                    if (actor.Destroyed || actor.ShouldBeDestroyed || !ReferenceEquals(actor.Descriptor, build.Hired) ||
                        !ReferenceEquals(actor.Descriptor.Progression, prog) || !ReferenceEquals(build.Hired.Unit,actor) ||
                        roster.Contains(actor) || game.Player.IsInCombat || (int)step["registered"] > 1)
                        throw new InvalidOperationException("Ranger replaced");
                    if (prog.CharacterLevel != next - 1 || prog.Experience >= xp || game.Player.ExperienceRatePercent != 100)
                        throw new InvalidOperationException("Ranger XP");
                }
                while (!actor.IsInState || !actor.IsInGame || (int)step["registered"] != 1 || !(bool)step["view"]);
                prog.GainExperience(xp - prog.Experience, false);
                if (prog.Experience != xp) throw new InvalidOperationException("Ranger threshold");
                build.CommitOwnLevel(actor.Descriptor);
                yield return null;
                step["xpAfter"] = prog.Experience;
                Snapshot("level" + next);
                if (prog.Experience != xp || prog.CharacterLevel != next || prog.GetClassLevel(build.ClassFor(next)) != next) throw new InvalidOperationException("Ranger class");
            }
            while (actor.Descriptor.Pet == null || !actor.Descriptor.Pet.IsInState || !actor.Descriptor.Pet.IsInGame) yield return null;
            fixtureAdmission.BindRanger(build,roster);
            var pet = new JArray();
            var companion = fixtureAdmission.SecondHorse;
            while (!ChallengePetSettled(actor, companion, pet)) yield return null;
            Snapshot("settled");
            if (build.Levels.Count != 4 || !StrikeHireInventory(collateral, actor.UniqueId) ||
                CavalierClass.PrivatelyPublished || SettingsRoot.Instance.AutoLevelup.CurrentValue != auto)
                throw new InvalidOperationException("Ranger collateral");
            strike["ranger"] = new JObject { ["rider"] = actor.UniqueId, ["horse"] = companion.UniqueId,
                ["horseBlueprint"] = companion.Blueprint.AssetGuid, ["master"] = companion.Descriptor.Master.Value.UniqueId,
                ["class"] = build.ClassFor(4).AssetGuid, ["level"] = prog.CharacterLevel, ["levels"] = build.Levels,
                ["ordinary"] = CavalierChargeEffects.Source(actor) == null, ["private"] = !CavalierClass.PrivatelyPublished,
                ["autoRestored"] = true, ["otherRewardsUnchanged"] = true };
            while (GameHandsPending(actor)) yield return null;
            rangerHands = actor.Body.CurrentHandEquipmentSetIndex;
            rangerWeapon = actor.GetFirstWeapon();
            if (actor.GetFirstWeapon()?.Blueprint.IsMelee != true)
            {
                // Only the fresh hire's existing hand sets. No changes to items.
                var sets = actor.Body.HandsEquipmentSets;
                int nextSet = Enumerable.Range(0, sets.Count)
                    .Where(n => sets[n].PrimaryHand.MaybeWeapon?.Blueprint.IsMelee == true || sets[n].IsEmpty())
                    .OrderBy(n => sets[n].IsEmpty()).First();
                actor.Body.CurrentHandEquipmentSetIndex = nextSet;
                yield return null;
                while (GameHandsPending(actor)) yield return null;
            }
            if (actor.GetFirstWeapon()?.Blueprint.IsMelee != true) throw new InvalidOperationException("Ranger melee unavailable");
            strike["ranger"]["weapon"] = actor.GetFirstWeapon().Blueprint.AssetGuid;
            rangerPrepared = true;
        }

        // The native stock ability creates its own separate UnitAttack. Require the
        // native roll's weapon-rule backlink, instead of treating the shell as that attack.
        private IEnumerator FootCharge(CavalierClassGraph graph)
        {
            var rider = fixtureAdmission.Rider;
            var target = fixtureTargets.Target;
            var ability = rider.Descriptor.Abilities.Enumerable.Single(x =>
                x.Blueprint.AssetGuid == MountedChargeSafetyPolicy.ChargeBlueprintId).Data;
            var start = rider.Position;
            var command = new UnitUseAbility(ability, new Kingmaker.Utility.TargetWrapper(target));
            while (!rider.Commands.Empty || rider.AreHandsBusyWithAnimation || rider.CombatState.Cooldown.StandardAction > 0f ||
                rider.CombatState.Cooldown.MoveAction > 0f) yield return null;
            if (!ability.CanTarget(target) || StrikeBuff(rider) != null || CavalierChargeEffects.Source(rider) == null ||
                !ReferenceEquals(CavalierChallengeService.LiveMarkOf(rider, graph.ChallengeMark), target))
                throw new InvalidOperationException("Foot charge unavailable");
            strike["ability"] = ability.Blueprint.AssetGuid;
            strike["shell"] = StrikeId(command);
            strike["click"] = Time.frameCount;
            strike["feature"] = StrikeId(CavalierChargeEffects.Source(rider));
            using (var act = new ChallengeActObservation(command))
            using (var rolls = new StrikeRolls(this, null, graph))
            {
                strike["acts"] = act.Acts;
                strike["rolls"] = rolls.Rows;
                rider.Commands.Run(command);
                do
                {
                    if (relationship.World.Registry.FindOwner(rider) != null || !fixtureTargets.RefreshBidirectionalCombatMemoryLease())
                        throw new InvalidOperationException("Foot charge lost custody");
                    yield return null;
                }
                while (!command.IsFinished || !rider.Commands.Empty);
                strike["terminal"] = Time.frameCount;
                strike["travel"] = Vector3.Distance(start, rider.Position);
                strike["order"] = StrikeId(rolls.FootOrder);
                strike["orderSettled"] = rolls.FootSettled() && !ReferenceEquals(command, rolls.FootOrder);
                if (!(bool)strike["orderSettled"]) throw new InvalidOperationException("Foot attack ownership");
                strike["success"] = command.IsActed && command.Result == UnitCommand.ResultType.Success;
                if (!(bool)strike["success"] || rolls.Rows.Count != 1 || act.Acts.Count != 1)
                    throw new InvalidOperationException("Foot charge incomplete");
            }
            while (StrikeBuff(rider) != null)
            {
                if (!fixtureTargets.RefreshBidirectionalCombatMemoryLease()) throw new InvalidOperationException("Foot expiry");
                yield return null;
            }
            strike["expiry"] = Time.frameCount;
            strike["expiredAC"] = StrikeArmor(rider);
            strike["unpaired"] = relationship.World.Registry.FindOwner(rider) == null;
            strike["controls"] = ChallengeControlCounters();
        }

        private JObject SimultaneousMarks(CavalierClassGraph graph)
        {
            var a = ChargeRider;
            var b = fixtureAdmission.SecondRider;
            var target = fixtureTargets.Target;
            Buff Source(UnitEntityData unit)
            {
                var mark = CavalierChallengeService.Current.SourceOf(unit.UniqueId) as Buff;
                if (mark == null || !ReferenceEquals(mark.MaybeContext?.MaybeCaster, unit) ||
                    !ReferenceEquals(mark.Owner.Unit, target) || !ReferenceEquals(CavalierChallengeService.LiveMarkOf(unit, graph.ChallengeMark), target) ||
                    unit.Descriptor.Resources.GetResourceAmount(graph.ChallengeResource) != 3 ||
                    !unit.Descriptor.Progression.Features.HasFact(graph.DemandingChallenge)) throw new InvalidOperationException("Dual source");
                return mark;
            }
            if (relationship.World.Registry.FindOwner(b) != null) throw new InvalidOperationException("Second source paired");
            var left = Source(a);
            var right = Source(b);
            if (ReferenceEquals(left,right) || CavalierChallengeService.Current.Count != 2) throw new InvalidOperationException("Distinct marks");
            return new JObject { ["a"] = a.UniqueId, ["b"] = b.UniqueId, ["target"] = target.UniqueId, ["unpaired"] = true,
                ["aBuff"] = StrikeId(left), ["bBuff"] = StrikeId(right), ["count"] = CavalierChallengeService.Current.Count };
        }

        private IEnumerator StrikeOrder(CavalierClassGraph graph)
        {
            var rider = ChargeRider;
            var horse = ChargeHorse;
            var target = fixtureTargets.Target;
            var combat = relationship.World.ForActor(rider)?.Combat;
            var turns = fixtureAdmission.StrikeTurns;
            bool cancel = request.Scenario == "cavalier-strike-stop";
            var game = Game.Instance;
            if (fixtureAdmission.HasRanger) fixtureAdmission.AssertRanger();
            if (fixtureAdmission.Dual)
            {
                fixtureAdmission.AssertSecondPair();
                var ally = fixtureAdmission.SecondRider;
                while (!ally.IsInCombat || !ally.CombatState.CanActInCombat || !ally.IsAbleToAct() || ally.AreHandsBusyWithAnimation)
                {
                    if (!fixtureTargets.RefreshBidirectionalCombatMemoryLease()) throw new InvalidOperationException("Dual memory");
                    yield return null;
                }
                var otherCast = ChallengeSecondCast(ally, target, graph, overlap, 4, 1);
                try { while (otherCast.MoveNext()) yield return null; }
                finally { (otherCast as IDisposable)?.Dispose(); }
                overlap["marks"] = SimultaneousMarks(graph);
            }
            mountedChallenge["atDelivery"] = CaptureChallengePair();
            if (combat == null || !ReferenceEquals(combat, relationship.World.ForActor(horse)?.Combat) || nativeControls.RetiredPrimaryHelpersSelected ||
                !ReferenceEquals(CavalierChallengeService.LiveMarkOf(fixtureAdmission.Rider, graph.ChallengeMark), target)) throw new InvalidOperationException("Strike admission");
            if (fixtureAdmission.Multi)
            {
                var paid = CavalierChallengeService.Current.SourceOf(rider.UniqueId) as Buff;
                if (paid == null || !ReferenceEquals(paid.Owner.Unit, target) || !ReferenceEquals(paid.MaybeContext?.MaybeCaster, rider))
                    throw new InvalidOperationException("Pounce mark identity");
                strike["paid"] = StrikeId(paid);
                strike["removed"] = Time.frameCount;
                paid.Remove();
                while (target.Descriptor.Buffs.Enumerable.Contains(paid)) yield return null;
                strike["unmarked"] = ObserveChallenge(rider.Descriptor, graph);
                if (CavalierChallengeService.Current.Count != 0 || (int)strike["unmarked"]["marks"] != 0)
                    throw new InvalidOperationException("Pounce mark retained");
            }
            while (!rider.Commands.Empty || !horse.Commands.Empty || rider.AreHandsBusyWithAnimation ||
                rider.CombatState.Cooldown.StandardAction > 0f || rider.CombatState.Cooldown.MoveAction > 0f) yield return null;
            if (fixtureAdmission.Ranger)
            {
                // The original caster acting does not establish the hire's initiative.
                do
                {
                    fixtureAdmission.AssertRanger();
                    if (!ExactChallengePairActive() || !fixtureTargets.RefreshBidirectionalCombatMemoryLease() ||
                        !ReferenceEquals(CavalierChallengeService.LiveMarkOf(fixtureAdmission.Rider, graph.ChallengeMark), target))
                        throw new InvalidOperationException("Lost Ranger or mark");
                    if (rider.IsInCombat && rider.CombatState.CanActInCombat && rider.IsAbleToAct() &&
                        rider.Commands.Empty && horse.Commands.Empty && !rider.AreHandsBusyWithAnimation &&
                        rider.CombatState.Cooldown.StandardAction <= 0f && rider.CombatState.Cooldown.MoveAction <= 0f) break;
                    yield return null;
                } while (true); // Bounded by the overall fixture step.
                strike["ranger"]["ready"] = Time.frameCount;
            }
            fixtureAdmission.AssertLive();
            var turn = game.TurnBasedCombatController.CurrentTurn;
            var start = horse.Position;
            var charge = nativeControls.MountedChargeAbility;
            var ready = combat.ObserveMountedChargeTarget(rider, target);
            var admitted = combat.MountedChargeAdmittedCount;
            strike["ability"] = charge.AssetGuid;
            strike["turns"] = CombatController.IsInTurnBasedCombat();
            strike["turn"] = turn?.Unit?.UniqueId;
            strike["riderInit"] = rider.CombatState.Initiative;
            strike["horseInit"] = horse.CombatState.Initiative;
            strike["beforeAC"] = StrikeArmor(rider);
            strike["feature"] = StrikeId(rider.Descriptor.GetFact(graph.Charge));
            strike["policy"] = ready.Reason;
            if (RuntimeRequest.RangerFlanks(request.RunId))
            {
                strike["policyFrame"] = Time.frameCount;
                strike["allowed"] = ready.IsAllowed;
                RangerLane(target, true);
            }
            if (!ready.IsAllowed || StrikeBuff(rider) != null || turns != CombatController.IsInTurnBasedCombat() ||
                (turns && (!ReferenceEquals(turn?.Unit, rider) || !Chunk7NativeFixture.ReadyForTurnInput(turn))) ||
                (!fixtureAdmission.Ranger && fixtureAdmission.LevelGoal >= 3) != ((int)strike["feature"] != 0))
                throw new InvalidOperationException("Charge readiness");
            bool multi = fixtureAdmission.Multi;
            var pounce = rider.Descriptor.State.Features.Pounce;
            if (multi)
            {
                strike["pounceBefore"] = pounce.Count;
                if (pounce.Count != 0 || horse.Descriptor.State.Features.Pounce)
                    throw new InvalidOperationException("Unexpected Pounce");
                pounce.Retain();
            }
            var defense = target.Stats.AC;
            try
            {
                if (fixtureAdmission.Miss)
                {
                    var proof = new JObject { ["target"] = target.UniqueId, ["frame"] = Time.frameCount,
                        ["before"] = defense.ModifiedValue };
                    strike["defense"] = proof;
                    strikeDefense = defense.AddModifier(80, (GameLogicComponent)null, Kingmaker.Enums.ModifierDescriptor.UntypedStackable);
                    proof["modifier"] = StrikeId(strikeDefense);
                    proof["during"] = defense.ModifiedValue;
                    if (!defense.Modifiers.Contains(strikeDefense) || defense.ModifiedValue - (int)proof["before"] != 80)
                        throw new InvalidOperationException("AC setup");
                }
                using (var allocation = new NativeActorAllocationTrace(rider, horse, combat))
                using (var rolls = new StrikeRolls(this, combat, graph))
                {
                    allocation.BeginEncounter(request.RunId);
                    strike["rolls"] = rolls.Rows;
                    strike["riderBefore"] = allocation.Snapshot(rider);
                    strike["horseBefore"] = allocation.Snapshot(horse);
                    var ability = rider.Descriptor.Abilities.GetAbility(charge)?.Data;
                    if (ability == null) throw new InvalidOperationException("No charge data");
                    strike["self"] = ability.CanTarget(rider);
                    strike["ally"] = ability.CanTarget(horse);
                    strike["foe"] = ability.CanTarget(target);
                    if ((bool)strike["self"] || (bool)strike["ally"] || !(bool)strike["foe"] ||
                        combat.HasChargeOwnership || combat.MountedChargeAdmittedCount != admitted)
                        throw new InvalidOperationException("Charge targeting");
                    strike["click"] = Time.frameCount;
                    try { strike["clicked"] = Sprint5Fixture.Click(nativeControls, rider, charge, target); }
                    finally { game.SelectedAbilityHandler?.DropAbility(); }
                    var shell = combat.OwnedChargeShell;
                    if (!(bool)strike["clicked"] || shell == null || !ReferenceEquals(shell.Executor, rider) ||
                        !ReferenceEquals(shell.Spell.Blueprint, charge) || !ReferenceEquals(shell.Target.Unit, target))
                        throw new InvalidOperationException("Charge click");
                    strike["shell"] = StrikeId(shell);
                    strike["fullRound"] = charge.IsFullRoundAction && shell.Spell.RequireFullRoundAction;
                    strike["shellType"] = shell.Type.ToString();
                    var samples = new JArray();
                    strike["travel"] = samples;
                    MountedPairAttackCommand order = null;
                    float peak = 0;
                    bool walk = false;
                    using (var act = new ChallengeActObservation(shell))
                    {
                        strike["acts"] = act.Acts;
                        do
                        {
                            var current = combat.OwnedChargeCommand;
                            if (current != null)
                            {
                                if (order != null && !ReferenceEquals(current, order)) throw new InvalidOperationException("Two orders");
                                order = current;
                                strike["order"] = StrikeId(current);
                            }
                            if (!ExactChallengePairActive() || !fixtureTargets.RefreshBidirectionalCombatMemoryLease())
                                throw new InvalidOperationException("Charge custody");
                            peak = Math.Max(peak, rider.CombatState.Cooldown.StandardAction);
                            walk |= rider.Commands.Raw.Any(c => c is UnitMoveTo);
                            if (samples.Count < 96 && (samples.Count == 0 || (float)samples.Last[1] + .1f < Vector3.Distance(start, horse.Position)))
                                samples.Add(new JArray(Time.frameCount, Vector3.Distance(start, horse.Position), horse.View.AgentASP.IsCharging));
                            if (cancel && strike["stop"] == null && order != null && horse.View.AgentASP.IsCharging &&
                                horse.View.AgentASP.IsReallyMoving && (float)samples.Last[1] >= 1f)
                            {
                                var effect = StrikeBuff(rider);
                                if (!shell.IsActed || order.LastAttackRule != null || rolls.Rows.Count != 0 ||
                                    order.Strike == null || effect == null || !effect.Active || StrikeArmor(rider) != 0 ||
                                    rider.CombatState.Cooldown.StandardAction <= 0f) throw new InvalidOperationException("Stop timing");
                                strike["stop"] = new JObject { ["frame"] = Time.frameCount, ["order"] = StrikeId(order),
                                    ["armed"] = true, ["buff"] = StrikeId(effect), ["ac"] = StrikeArmor(rider),
                                    ["moving"] = horse.View.AgentASP.IsReallyMoving, ["charging"] = horse.View.AgentASP.IsCharging,
                                    ["standard"] = rider.CombatState.Cooldown.StandardAction, ["pair"] = CaptureChallengePair() };
                                var selection = Kingmaker.UI.Selection.SelectionManager.Instance;
                                selection.SelectUnit(rider.View, true, true, false);
                                selection.Stop();
                            }
                            yield return null;
                        }
                        while (!shell.IsFinished || combat.HasChargeOwnership || order != null && !order.IsFinished);
                    }
                    if (cancel)
                    {
                        var denied = combat.ObserveMountedChargeTarget(rider, target);
                        if (denied.IsAllowed || denied.RejectionCode != KingmakerMountedCombat.Domain.MountedCombatRejectionCode.WrongActionState ||
                            denied.Reason != "Mounted Charge requires the rider's standard action." || game.SelectedAbilityHandler == null || target.View?.gameObject == null ||
                            !ReferenceEquals(ability, rider.Descriptor.Abilities.GetAbility(charge)?.Data) ||
                            nativeControls.NativeRefusalCount != 0 || rider.CombatState.Cooldown.StandardAction <= 0f)
                            throw new InvalidOperationException("Refusal readiness");
                        var refusal = new JObject { ["frame"] = Time.frameCount, ["actor"] = rider.UniqueId, ["target"] = target.UniqueId,
                            ["ability"] = charge.AssetGuid, ["allowed"] = denied.IsAllowed, ["reason"] = denied.Reason,
                            ["code"] = denied.RejectionCode?.ToString(), ["rider"] = allocation.Snapshot(rider), ["horse"] = allocation.Snapshot(horse) };
                        strike["refused"] = refusal;
                        long casts = nativeControls.NativeCastRequestCount;
                        try { refusal["clicked"] = Sprint5Fixture.Click(nativeControls, rider, charge, target); }
                        finally { game.SelectedAbilityHandler?.DropAbility(); }
                        refusal["casts"] = nativeControls.NativeCastRequestCount - casts;
                        refusal["events"] = nativeControls.NativeRefusalCount;
                        refusal["shell"] = combat.HasChargeOwnership;
                        var evt = nativeControls.SnapshotAbilityActivations().SingleOrDefault(v => v.Phase == NativeMountedAbilityActivationPhase.CastRefused);
                        if (evt != null) refusal["evidence"] = new JObject { ["frame"] = evt.Frame,
                            ["ability"] = evt.AbilityGuid, ["actor"] = evt.CasterId, ["target"] = evt.TargetId };
                        if ((bool)refusal["clicked"] || combat.HasChargeOwnership || (long)refusal["casts"] != 0 ||
                            nativeControls.NativeRefusalCount != 1 || evt == null || evt.AbilityGuid != charge.AssetGuid ||
                            evt.CasterId != rider.UniqueId || evt.TargetId != target.UniqueId || evt.Frame != Time.frameCount)
                            throw new InvalidOperationException("Spent charge accepted");
                    }
                    strike["riderAfter"] = allocation.Snapshot(rider);
                    strike["horseAfter"] = allocation.Snapshot(horse);
                    strike["allocationComplete"] = allocation.Complete;
                    strike["riderPrepares"] = allocation.GrantCount(rider);
                    strike["horsePrepares"] = allocation.GrantCount(horse);
                    strike["peakStandard"] = peak;
                    strike["riderMoveCommand"] = walk;
                    strike["admissions"] = combat.MountedChargeAdmittedCount - admitted;
                    strike["result"] = order?.Result.ToString();
                    strike["terminal"] = Time.frameCount;
                    strike["sequence"] = order?.ChargeSequence;
                    strike["lease"] = order?.CaptureChargeLeaseEvidence();
                    strike["sameTurn"] = ReferenceEquals(turn, game.TurnBasedCombatController.CurrentTurn);
                    strike["ownership"] = combat.LastDrainedChargeOwnership?.DeepClone();
                    var buff = StrikeBuff(rider);
                    strike["handed"] = StrikeId(buff);
                    strike["seconds"] = buff?.TimeLeft.TotalSeconds;
                    strike["afterAC"] = StrikeArmor(rider);
                    strike["armor"] = StrikeArmorFacts(rider);
                    if (multi)
                    {
                        strike["pounceAtEnd"] = pounce.Count;
                        strike["fullAttack"] = order.IsFullAttack;
                        strike["planned"] = order.AllAttacks.Count;
                        strike["horsePounce"] = (bool)horse.Descriptor.State.Features.Pounce;
                        if (!order.IsFullAttack || pounce.Count != 1 || horse.Descriptor.State.Features.Pounce ||
                            rolls.Rows.Count != order.AllAttacks.Count) throw new InvalidOperationException("Pounce sequence");
                    }
                    if (cancel)
                    {
                        strike["revoked"] = order != null && order.Strike == null;
                        strike["withoutAttack"] = order != null && order.LastAttackRule == null;
                    }
                    if (!(bool)strike["fullRound"] || shell.Type != UnitCommand.CommandType.Standard ||
                        rider.CombatState.Cooldown.StandardAction <= 0f || horse.CombatState.Cooldown.StandardAction > (float)strike["horseBefore"]["standard"] ||
                        turns && (rider.CombatState.Cooldown.StandardAction < 5.9f || rider.CombatState.Cooldown.MoveAction < 2.9f) ||
                        !allocation.Complete || allocation.GrantCount(rider) != 0 || allocation.GrantCount(horse) != 0 ||
                        order == null || !shell.IsActed || order.Strike != null ||
                        !order.ChargeMode || !order.ChargeSequenceLawful || !order.ChargeCleanupComplete || order.ChargeRevalidationFailed ||
                        !ReferenceEquals(order.Rider, rider) || !ReferenceEquals(order.Mount, horse) || !ReferenceEquals(order.TargetUnit, target) ||
                        peak <= 0 || walk || combat.MountedChargeAdmittedCount != admitted + 1 ||
                        (cancel ? strike["stop"] == null || buff != null || order.LastAttackRule != null || rolls.Rows.Count != 0 ||
                             order.Result != UnitCommand.ResultType.Interrupt || StrikeArmor(rider) != 0 :
                             !order.IsActed || order.Result != UnitCommand.ResultType.Success || (multi ? rolls.Rows.Count < 2 : rolls.Rows.Count != 1) ||
                             buff == null || !buff.Active || (int)rolls.Rows[0]["buff"] != StrikeId(buff)) ||
                        strike["acts"].Count() != 1 || (turns && !(bool)strike["sameTurn"]))
                        throw new InvalidOperationException("Charge terminal");
                }
            }
            finally
            {
                try
                {
                    if (strikeDefense != null)
                    {
                        var proof = strike["defense"];
                        proof["atRelease"] = defense.ModifiedValue;
                        defense.RemoveModifier(strikeDefense);
                        proof["after"] = defense.ModifiedValue;
                        proof["removed"] = !defense.Modifiers.Contains(strikeDefense);
                        proof["release"] = Time.frameCount;
                        strikeDefense = null;
                        if (!(bool)proof["removed"] || (int)proof["atRelease"] - defense.ModifiedValue != 80)
                            throw new InvalidOperationException("AC release");
                    }
                }
                finally
                {
                    if (multi)
                    {
                        pounce.Release();
                        strike["pounceAfter"] = pounce.Count;
                    }
                }
            }
            if (fixtureAdmission.Miss && ((bool)strike["rolls"][0]["hit"] ||
                (bool)strike["rolls"][0]["confirmed"] || strike["rolls"][0]["packet"] != null))
                throw new InvalidOperationException("First roll did not miss cleanly");
            fixtureStepStarted = elapsedSeconds;
            if (fixtureAdmission.Dual)
            {
                fixtureAdmission.AssertSecondPair();
                overlap["atHandoff"] = SimultaneousMarks(graph);
                if (!JToken.DeepEquals(overlap["atHandoff"], overlap["marks"])) throw new InvalidOperationException("Dual handoff");
            }
            if (fixtureAdmission.LevelGoal == 12 && !fixtureAdmission.Dual || fixtureAdmission.Company)
            {
                mountedChallenge["attacks"] = challengeAttacks;
                challengeBystander = new DiagnosticCombatTargetService(logger);
                var other = challengeBystander.SpawnForCavalier(fixtureAdmission, StrikeSide(rider, target, horse), true);
                strike["other"] = other.UniqueId;
                while (!challengeBystander.PrepareForPlayerClick(other)) yield return null;
                if (!challengeBystander.QueueBidirectionalCombatMemory(rider, other)) throw new InvalidOperationException("Strike bystander");
                var incoming = new[] { ChallengeWeaponCase("mark-rider",target,rider,graph,0,0),
                    ChallengeWeaponCase("other-rider",other,rider,graph,0,-2) };
                foreach (var action in incoming.Skip(fixtureAdmission.Company ? 1 : 0))
                {
                    try { while (action.MoveNext()) yield return null; }
                    finally { (action as IDisposable)?.Dispose(); }
                }
                while (!challengeBystander.DestroyAndVerify()) yield return null;
                strike["otherRemoved"] = true;
            }
            if (fixtureAdmission.ChargeSave)
            {
                fixtureAdmission.AssertLive();
                var observed = ObserveChallenge(rider.Descriptor, graph);
                var state = ChargeBoundary(game, rider, horse, target);
                strike["atSave"] = state;
                if (!game.Player.IsInCombat || !rider.IsInCombat || !target.IsInCombat || !target.Descriptor.State.IsConscious ||
                    target.Stats.HitPoints.BaseValue != 256 || persistence.NativeCombatBlocksSave(game.Player) ||
                    !game.SaveManager.IsSaveAllowed() || game.CutsceneLock || !rider.Commands.Empty || !horse.Commands.Empty ||
                    game.CurrentMode != Kingmaker.GameModes.GameModeType.Default || NativePersistenceIsolation.HasPendingWrites ||
                    LoadingProcess.Instance.IsLoadingInProcess || combat.HasChargeOwnership || combat.HasActiveCommand ||
                    (int)observed["resourceLeft"] != 0 || (int)observed["marks"] != 1 ||
                    !ReferenceEquals(CavalierChallengeService.LiveMarkOf(rider, graph.ChallengeMark), target) ||
                    (int)state["armor"]["buff"] != (int)strike["handed"] || !(bool)state["armor"]["active"] ||
                    (float)state["standard"] <= 0 || (double)state["seconds"] <= 0 || (int)state["stock"] != 0)
                    throw new InvalidOperationException("Charge save admission");
                VerifyChallengeControl(game);
                WriteCavalierCheckpoint(game, observed);
                while (!PollChallengeCheckpoint(game, graph)) yield return null;
                strike["committed"] = ChargeBoundary(game, rider, horse, target);
                var archive = NativeMountedSaveStorage.ReadArchive(persistence.LastCompletedSave.Written.Saver);
                if (archive.Kind != MountedSaveReadKind.Current || archive.SourceSchema != MountedArchiveData.Schema)
                    throw new InvalidOperationException("Charge readback");
                strike["archive"] = ChargeArchive(archive.Data);
            }
            if (!turns)
            {
                while (StrikeBuff(rider) != null)
                {
                    if (!fixtureTargets.RefreshBidirectionalCombatMemoryLease()) throw new InvalidOperationException("Strike expiry");
                    yield return null;
                }
                strike["expiry"] = Time.frameCount;
                strike["expiredAC"] = StrikeArmor(rider);
                strike["expiryArmor"] = StrikeArmorFacts(rider);
            }
            if (fixtureAdmission.Company)
            {
                fixtureAdmission.AssertRanger();
                var guest = fixtureAdmission.SecondRider;
                var example = ChallengeWeaponCase("guest-mark",guest,target,graph,0,0);
                try { while (example.MoveNext()) yield return null; }
                finally { (example as IDisposable)?.Dispose(); }
                if (CavalierChargeEffects.Source(guest) != null || StrikeBuff(guest) != null ||
                    guest.GetFirstWeapon()?.Blueprint.AssetGuid != (string)strike["ranger"]["weapon"])
                    throw new InvalidOperationException("Guest equipment or source");
                strike["ranger"]["noGrant"] = true;
            }
            if (fixtureAdmission.HasRanger)
            {
                fixtureAdmission.AssertRanger();
                if (CavalierChallengeService.LiveMarkOf(fixtureAdmission.Rider, graph.ChallengeMark) != target)
                    throw new InvalidOperationException("Ranger changed mark");
                strike["markOwner"] = fixtureAdmission.Rider.UniqueId;
            }
            strike["pair"] = CaptureChallengePair();
            strike["closed"] = !combat.HasChargeOwnership && !combat.HasActiveCommand;
            if (!(bool)strike["closed"]) throw new InvalidOperationException("Unsettled charge");
        }
    }
}
