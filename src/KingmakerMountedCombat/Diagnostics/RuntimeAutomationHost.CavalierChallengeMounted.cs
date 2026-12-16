using System;
using System.Collections;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost
    {
        private readonly JObject mountedChallenge = new JObject();
        private MountedPairOwner<UnitEntityData, GameMountedRelationshipService> mountedChallengeOwner;
        private UnitEntityData[] challengeSelectionBefore;
        private bool challengeMountRequested, challengeDismountRequested;

        private bool ExactChallengePairActive()
        {
            var owner = mountedChallengeOwner;
            return owner != null && owner.Boundary.State == RelationshipState.Mounted &&
                relationship.World.Registry.IsActiveOwner(owner, ChargeRider, ChargeHorse);
        }

        private JObject CaptureChallengePair()
        {
            if (!ExactChallengePairActive()) throw new InvalidOperationException("Challenge lost the exact mounted pair.");
            var rider = mountedChallengeOwner.Rider.UniqueId;
            var horse = mountedChallengeOwner.Mount.UniqueId;
            if (Guid.Parse(rider).ToString("N") != mountedChallengeOwner.RiderId || Guid.Parse(horse).ToString("N") != mountedChallengeOwner.MountId)
                throw new InvalidOperationException("Pair registry key mismatch");
            return new JObject { ["id"] = mountedChallengeOwner.Id.ToString("D"), ["generation"] = mountedChallengeOwner.Generation,
                ["rider"] = rider, ["horse"] = horse, ["riderKey"] = mountedChallengeOwner.RiderId,
                ["horseKey"] = mountedChallengeOwner.MountId, ["state"] = mountedChallengeOwner.Boundary.State.ToString() };
        }

        private JObject ChallengeControlCounters() => new JObject
        {
            ["shells"] = nativeControls.NativeRelationshipShellCount, ["bindings"] = nativeControls.NativeRelationshipProcessBindingCount,
            ["requests"] = nativeControls.NativeCastRequestCount, ["accepted"] = nativeControls.DispatchAcceptedCount,
            ["rejected"] = nativeControls.DispatchRejectedCount, ["refused"] = nativeControls.NativeRefusalCount
        };

        private IEnumerator MountChallengePair()
        {
            fixtureAdmission.AssertLive();
            var rider = ChargeRider;
            var horse = ChargeHorse;
            var registry = relationship.World.Registry;
            if (Game.Instance.Player.IsInCombat || registry.FindOwner(rider) != null || registry.FindOwner(horse) != null ||
                nativeControls == null || challengeMountRequested)
                throw new InvalidOperationException("Need fresh idle unmounted pair");
            while (!rider.Commands.Empty || !horse.Commands.Empty || rider.AreHandsBusyWithAnimation) yield return null;
            challengeSelectionBefore = SelectionManager.Instance.SelectedUnits.ToArray();
            fixtureEvidence["mounted"] = mountedChallenge;
            mountedChallenge["selectionBefore"] = new JArray(challengeSelectionBefore.Select(unit => unit.UniqueId));
            mountedChallenge["mountAbility"] = nativeControls.MountAbility.AssetGuid;
            mountedChallenge["controlsBeforeMount"] = ChallengeControlCounters();
            mountedChallenge["mountFrame"] = Time.frameCount;
            challengeMountRequested = true;
            if (!Sprint5Fixture.Click(nativeControls, rider, nativeControls.MountAbility, horse))
                throw new InvalidOperationException("The native mount click was refused.");
            while (registry.FindActive(rider)?.Boundary.State != RelationshipState.Mounted || !rider.Commands.Empty || !horse.Commands.Empty)
                yield return null;
            mountedChallengeOwner = registry.FindActive(rider);
            mountedChallenge["atMount"] = CaptureChallengePair();
            mountedChallenge["mountedFrame"] = Time.frameCount;
            mountedChallenge["controlsAfterMount"] = ChallengeControlCounters();
        }

        private UnitUseAbility ClickMountedChallenge(CavalierClassGraph graph, UnitEntityData target)
        {
            mountedChallenge["atCast"] = CaptureChallengePair();
            mountedChallenge["challengeAbility"] = graph.ChallengeAbility.AssetGuid;
            var actor = fixtureAdmission.Rider;
            if (!Sprint5Fixture.Click(nativeControls, actor, graph.ChallengeAbility, target))
                throw new InvalidOperationException("Mounted cast click refused");
            var command = actor.Commands.Raw.OfType<UnitUseAbility>().Single(c => ReferenceEquals(c.Spell?.Blueprint, graph.ChallengeAbility) &&
                ReferenceEquals(c.Target?.Unit, target) && ReferenceEquals(c.Executor, actor) && !c.IsActed);
            mountedChallenge["castCommand"] = RuntimeHelpers.GetHashCode(command);
            return command;
        }

        // Use native attack plans for geometry only. Neither plan is queued.
        private static float ChallengePairReach(UnitEntityData rider, UnitEntityData horse, UnitEntityData enemy)
        {
            float Reach(UnitEntityData unit)
            {
                var plan = new UnitAttack(enemy);
                plan.Init(unit);
                return plan.CreateFullAttack().Min(attack => attack.WeaponRange);
            }
            return horse.View.Corpulence + enemy.View.Corpulence + Math.Min(Reach(rider), Reach(horse));
        }

        // Test the actual swept corridor against bodies in the movement plane. A walkable
        // connected node alone does not establish clearance or put the endpoint in reach.
        private static float ChallengeHorizontalDistance(Vector3 a, Vector3 b)
        {
            var delta = a - b;
            delta.y = 0f;
            return delta.magnitude;
        }

        private static bool ChallengeEndpoint(UnitEntityData rider, UnitEntityData horse, UnitEntityData enemy,
            Vector3 goal, float reach, JObject route)
        {
            var graph = global::AstarPath.active;
            var origin = graph.GetNearest(horse.Position);
            var direction = goal - horse.Position;
            direction.y = 0;
            var clearance = horse.View.Corpulence + enemy.View.Corpulence;
            route["reach"] = reach; route["bodyRadius"] = clearance;
            bool Reject(string reason)
            {
                route["rejected"] = reason;
                return false;
            }
            if (origin.node == null || !origin.node.Walkable || ChallengeHorizontalDistance(origin.clampedPosition, horse.Position) > 1f)
                return Reject("origin");
            if (direction.magnitude < reach || reach <= clearance) return Reject("range");
            // Probe multiple insets inside the *same* ordinary attack envelope. Inspect
            // the returned endpoint itself after projection, including vertical offset.
            foreach (var fraction in new[] { .50f, .30f, .70f })
            {
                var desired = goal - direction.normalized * Mathf.Lerp(clearance, reach, fraction);
                var end = graph.GetNearest(desired);
                float distance = Vector3.Distance(end.clampedPosition, goal);
                if (end.node == null || !end.node.Walkable || distance > reach ||
                    ChallengeHorizontalDistance(end.clampedPosition, goal) <= clearance + .05f ||
                    ChallengeHorizontalDistance(end.clampedPosition, desired) > .5f ||
                    !Pathfinding.PathUtilities.IsPathPossible(origin.node, end.node))
                {
                    Reject("endpoint");
                    continue;
                }
                var travel = end.clampedPosition - horse.Position;
                travel.y = 0;
                var steps = Mathf.CeilToInt(travel.magnitude / .45f);
                if (steps < 1 || steps > 40) continue;
                var blocked = Game.Instance.State.Units.FirstOrDefault(u => {
                    if (u == horse || u == rider || !u.IsInGame || u.View == null) return false;
                    var t = Vector3.Dot(u.Position - horse.Position, travel) / travel.sqrMagnitude;
                    var nearest = horse.Position + travel * Mathf.Clamp01(t);
                    // A body behind us is closest at the already settled origin. Require
                    // actual clearance there and the extra margin at the first step away.
                    var limit = horse.View.Corpulence + u.View.Corpulence;
                    if (t <= 0f && ChallengeHorizontalDistance(u.Position, horse.Position) > limit)
                        nearest = horse.Position + travel / steps;
                    return ChallengeHorizontalDistance(u.Position, nearest) <= limit + .05f;
                });
                if (blocked != null)
                {
                    Reject("occupied");
                    route["lastBlocker"] = blocked.UniqueId;
                    continue;
                }
                bool connected = true;
                for (int i = 1; i <= steps; i++)
                {
                    var point = Vector3.Lerp(horse.Position, end.clampedPosition, (float)i / steps);
                    var node = graph.GetNearest(point);
                    if (node.node == null || !node.node.Walkable || ChallengeHorizontalDistance(node.clampedPosition, point) > .4f ||
                        Math.Abs(node.clampedPosition.y - point.y) > 1f ||
                        !Pathfinding.PathUtilities.IsPathPossible(origin.node, node.node))
                    { connected = false; break; }
                }
                if (!connected) { Reject("corridor"); continue; }
                route.Remove("rejected");
                route["endpointDistance"] = distance; route["clearSteps"] = steps;
                route["connected"] = true; route["checkedFrame"] = Time.frameCount;
                route["sweptClear"] = true; route["travel"] = travel.magnitude;
                return true;
            }
            return false;
        }

        private static Vector3 MountedReturnPoint(UnitEntityData rider, UnitEntityData horse, UnitEntityData mark,
            JArray trail, JObject route)
        {
            var graph = global::AstarPath.active;
            if (trail.Count < 2 || graph == null)
                throw new InvalidOperationException("No mounted travel trace");
            var reach = ChallengePairReach(rider, horse, mark);
            var reasons = new JObject();
            route["rejections"] = reasons;
            int candidates = 0;
            bool Fits(Vector3 goal, out Vector3 p)
            {
                route["candidates"] = ++candidates;
                var nearest = graph.GetNearest(goal);
                var spawn = p = nearest.clampedPosition;
                string reason;
                if (nearest.node == null || !nearest.node.Walkable || ChallengeHorizontalDistance(spawn, goal) > .5f ||
                    !MountedCombatSpatialPolicy.IsWithinDiagnosticSpawnBounds(ChallengeHorizontalDistance(spawn, rider.Position)) ||
                    ChallengeHorizontalDistance(mark.Position, spawn) < 6f) reason = "placement";
                else if (Game.Instance.State.Units.Any(u => u.IsInGame && u.View != null &&
                    ChallengeHorizontalDistance(spawn, u.Position) <= u.View.Corpulence + mark.View.Corpulence + .30f)) reason = "spawn-blocked";
                else if (ChallengeEndpoint(rider, horse, mark, spawn, reach, route)) return true;
                else reason = (string)route["rejected"] ?? "steps";
                reasons[reason] = ((int?)reasons[reason] ?? 0) + 1;
                return false;
            }
            // Prefer actual traversed positions, then scan all bearings from the settled Horse.
            Vector3 direction = Vector3.zero;
            foreach (var sample in trail)
            {
                var point = new Vector3((float)sample[0], (float)sample[1], (float)sample[2]);
                if (direction == Vector3.zero) { direction = point - horse.Position; direction.y = 0f; }
                if (Fits(point, out var selected)) { route["basis"] = "traversed"; return selected; }
            }
            foreach (var radius in new[] { 6.5f, 7.5f, 5.5f, 8.5f, 9.5f, 4.5f })
            for (int step = 0; step < 32; step++)
            {
                var point = horse.Position + Quaternion.Euler(0f, step * 11.25f, 0f) * direction.normalized * radius;
                if (Fits(point, out var candidate)) { route["basis"] = "radial"; return candidate; }
            }
            throw new InvalidOperationException("No clear mounted return point is available.");
        }

        private IEnumerator MountedChallengeAttacks(CavalierClassGraph graph)
        {
            var rider = fixtureAdmission.Rider;
            var mark = fixtureTargets.Target;
            mountedChallenge["atDelivery"] = CaptureChallengePair();
            var start = fixtureAdmission.Horse.Position;
            mountedChallenge["attacks"] = challengeAttacks;
            var first = MountedChallengeOrder(mark, graph, true);
            try { while (first.MoveNext()) yield return null; }
            finally { (first as IDisposable)?.Dispose(); }
            fixtureAdmission.AssertLive();
            if (!ExactChallengePairActive() || !ReferenceEquals(CavalierChallengeService.LiveMarkOf(rider, graph.ChallengeMark), mark))
                throw new InvalidOperationException("First order lost pair or mark");
            var route = new JObject { ["frame"] = Time.frameCount,
                ["firstDisplacement"] = Vector3.Distance(start, fixtureAdmission.Horse.Position) };
            mountedChallenge["returnRoute"] = route;
            var point = MountedReturnPoint(rider, fixtureAdmission.Horse, mark,
                (JArray)mountedChallenge["markedOrder"]["travelSamples"], route);
            route["nextDistance"] = Vector3.Distance(point, rider.Position);
            route["separation"] = Vector3.Distance(point, mark.Position);
            challengeBystander = new DiagnosticCombatTargetService(logger);
            var other = challengeBystander.SpawnForCavalier(fixtureAdmission, point, true);
            mountedChallenge["other"] = new JObject { ["id"] = other.UniqueId, ["group"] = challengeBystander.CreatedRuntimeGroupId,
                ["noLoot"] = challengeBystander.TargetHasNoLoot, ["noXp"] = challengeBystander.NoExperienceReward,
                ["durability"] = challengeBystander.TargetDurabilityLeaseAmount };
            while (!challengeBystander.PrepareForPlayerClick(other)) yield return null;
            if (!challengeBystander.QueueBidirectionalCombatMemory(rider, other)) throw new InvalidOperationException("Mounted peer memory failed");
            foreach (var action in new[] { MountedChallengeOrder(other, graph, false),
                ChallengeWeaponCase("mark-rider", mark, rider, graph, 0, 0), ChallengeWeaponCase("other-rider", other, rider, graph, 0, -2) })
            {
                try { while (action.MoveNext()) yield return null; }
                finally { (action as IDisposable)?.Dispose(); }
            }
            while (!challengeBystander.DestroyAndVerify()) yield return null;
            mountedChallenge["otherRemoved"] = true;
        }

        // In real time the selected rider's one ordinary hostile click owns both attacks.
        // Observe both wrappers before Stop can retire the maintained order.
        private IEnumerator MountedChallengeOrder(UnitEntityData victim, CavalierClassGraph graph, bool marked)
        {
            var rider = fixtureAdmission.Rider;
            var horse = fixtureAdmission.Horse;
            var combat = relationship.World.ForActor(rider)?.Combat;
            if (!ExactChallengePairActive() || combat == null || !ReferenceEquals(combat, relationship.World.ForActor(horse)?.Combat) ||
                nativeControls.RetiredPrimaryHelpersSelected)
                throw new InvalidOperationException("Pair controller mismatch");
            var actors = new[] { rider, horse };
            while (actors.Any(u => !u.Commands.Empty || !u.CombatState.CanActInCombat || u.CombatState.Cooldown.StandardAction > 0f) ||
                combat.CurrentPairCommand != null || combat.HasStockAttackIntent) yield return null;
            fixtureAdmission.AssertLive();
            MountedCombatActionKind ActionFor(UnitEntityData u) => ReferenceEquals(u, rider)
                ? MountedCombatActionKind.RiderMelee : MountedCombatActionKind.MountPrimaryNatural;
            MountedPairAttackCommand Resolve(UnitEntityData u)
            {
                var c = combat.CurrentPairCommand;
                return c != null && c.Action == ActionFor(u) && !c.ChargeMode && ReferenceEquals(c.TargetUnit, victim) &&
                    ReferenceEquals(c.Rider, rider) && ReferenceEquals(c.Mount, horse) && ReferenceEquals(c.ActionActor, u) &&
                    combat.HasStockAttackIntent && !combat.StockIntentIsAutomatic && ReferenceEquals(combat.CurrentStockIntentTarget, victim)
                    ? c : null;
            }
            JObject Dispatches() => new JObject { ["orders"] = combat.StockAttackIntentStartCount,
                ["rider"] = combat.StockAttackRiderDispatchCount, ["horse"] = combat.StockAttackMountDispatchCount,
                ["duplicates"] = combat.StockAttackDuplicateDispatchCount };
            var selection = SelectionManager.Instance;
            selection.SelectUnit(rider.View, true, true, false);
            if (!selection.SelectedUnits.SequenceEqual(new[] { rider }))
                throw new InvalidOperationException("Select only the rider");
            if (!marked)
            {
                var route = (JObject)mountedChallenge["returnRoute"];
                route["target"] = victim.UniqueId;
                if (!ChallengeEndpoint(rider, horse, victim, victim.Position, ChallengePairReach(rider, horse, victim), route))
                    throw new InvalidOperationException("No clear endpoint at click");
            }
            var order = new JObject { ["target"] = victim.UniqueId, ["principal"] = rider.UniqueId,
                ["clickFrame"] = Time.frameCount, ["before"] = Dispatches() };
            mountedChallenge[marked ? "markedOrder" : "otherOrder"] = order;
            var samples = new JArray();
            order["travelSamples"] = samples;
            var last = horse.Position;
            void Sample()
            {
                last = horse.Position;
                samples.Add(new JArray(last.x, last.y, last.z, Time.frameCount));
            }
            Sample();
            using (var own = new ChallengeRollObservation(rider, victim, graph, challengeRollErrors)
                { ResolveMountedCommand = () => Resolve(rider), CapturePair = CaptureChallengePair })
            using (var pet = new ChallengeRollObservation(horse, victim, graph, challengeRollErrors)
                { ResolveMountedCommand = () => Resolve(horse), CapturePair = CaptureChallengePair })
            {
                var observers = new[] { own, pet };
                var rows = actors.Select((u, i) => new JObject {
                    ["case"] = (i == 0 ? "rider-" : "horse-") + (marked ? "mark" : "other"),
                    ["actor"] = u.UniqueId, ["target"] = victim.UniqueId, ["onFoot"] = false,
                    ["action"] = ActionFor(u).ToString(), ["rolls"] = observers[i].Rolls }).ToArray();
                foreach (var row in rows) challengeAttacks.Add(row);
                using (var input = new NativeOrdinaryAttackInput(victim))
                    if (!input.Click()) throw new InvalidOperationException("The native rider click was refused.");
                while (observers.Any(o => o.Command == null || !o.Command.IsFinished))
                {
                    if (samples.Count < 48 && ChallengeHorizontalDistance(horse.Position, last) >= .30f) Sample();
                    order["observed"] = Dispatches();
                    order["status"] = combat.LastStockAttackObservation;
                    order["lastFrame"] = Time.frameCount;
                    order["lastRiderDistance"] = Vector3.Distance(rider.Position, victim.Position);
                    order["lastHorseDistance"] = Vector3.Distance(horse.Position, victim.Position);
                    if (!ExactChallengePairActive() || combat.StockIntentIsAutomatic || !ReferenceEquals(combat.CurrentStockIntentTarget, victim))
                        throw new InvalidOperationException("Maintained order changed");
                    yield return null;
                }
                for (var i = 0; i < rows.Length; i++)
                {
                    var observer = observers[i];
                    var command = (MountedPairAttackCommand)observer.Command;
                    rows[i]["command"] = RuntimeHelpers.GetHashCode(command);
                    rows[i]["acted"] = command.IsActed;
                    rows[i]["lastRoll"] = RuntimeHelpers.GetHashCode(observer.LastRoll);
                    if (!command.IsActed || !ReferenceEquals(command.LastAttackRule, observer.WeaponRule) || observer.Rolls.Count == 0 ||
                        observer.Rolls.Any(roll => !(bool)roll["melee"] || (bool)roll["opportunity"] ||
                            !ChallengeModifiersMatch((JArray)roll["damageModifiers"], marked && i == 0 ? 5 : 0) ||
                            !ChallengeModifiersMatch((JArray)roll["acBonuses"], 0)))
                        throw new InvalidOperationException("Mounted roll mismatch for " + rows[i]["case"]);
                }
                if (ReferenceEquals(own.Command, pet.Command) || !ExactChallengePairActive() ||
                    !selection.SelectedUnits.SequenceEqual(new[] { rider }) || combat.StockIntentIsAutomatic ||
                    !ReferenceEquals(combat.CurrentStockIntentTarget, victim))
                    throw new InvalidOperationException("Order lost before Stop");
                order["stopFrame"] = Time.frameCount;
                selection.Stop();
            }
            while (combat.HasStockAttackIntent || combat.CurrentPairCommand != null || !rider.Commands.Empty || !horse.Commands.Empty) yield return null;
            order["settledFrame"] = Time.frameCount;
            order["after"] = Dispatches();
            if (new[] { "orders", "rider", "horse" }.Any(key => (long)order["after"][key] != (long)order["before"][key] + 1) ||
                combat.StockAttackDuplicateDispatchCount != 0)
                throw new InvalidOperationException("Expected one dispatch per actor");
            fixtureStepStarted = elapsedSeconds;
        }

        private IEnumerator DismountChallengePair()
        {
            while (!SettleMountedChallenge()) yield return null;
        }

        // Also reached when a later step faults. Protect dialogs, commands and any replacement pair.
        private bool SettleMountedChallenge()
        {
            if (challengeSelectionBefore == null) return RestoreRangerHands();
            var rider = ChargeRider;
            var horse = ChargeHorse;
            var registry = relationship.World.Registry;
            if (CavalierDialogShown() || Game.Instance.Player.IsInCombat || rider.IsInCombat || !rider.Commands.Empty || !horse.Commands.Empty) return false;
            var owner = registry.FindOwner(rider);
            if (owner != null)
            {
                if (mountedChallengeOwner == null && registry.IsActiveOwner(owner, rider, horse)) mountedChallengeOwner = owner;
                if (!ReferenceEquals(owner, mountedChallengeOwner)) return false;
                if (owner.Boundary.State == RelationshipState.Mounted && !challengeDismountRequested)
                {
                    fixtureAdmission.AssertLive();
                    if (fixtureAdmission.StrikeTurns)
                    {
                        var availability = nativeControls.Evaluate(NativeMountedControlKind.Dismount, rider);
                        if (!availability.IsEnabled)
                        {
                            mountedChallenge["waitingDismount"] = availability.Reason;
                            return false;
                        }
                        mountedChallenge["dismountReady"] = true;
                    }
                    mountedChallenge["beforeDismount"] = CaptureChallengePair();
                    mountedChallenge["controlsBeforeDismount"] = ChallengeControlCounters();
                    mountedChallenge["dismountAbility"] = nativeControls.DismountAbility.AssetGuid;
                    challengeDismountRequested = true;
                    if (!Sprint5Fixture.Click(nativeControls, rider, nativeControls.DismountAbility, rider))
                        throw new InvalidOperationException("Native dismount click was refused.");
                    mountedChallenge["dismountFrame"] = Time.frameCount;
                    return false;
                }
                if (owner.Boundary.State != RelationshipState.Unmounted || registry.FindActive(horse) != null || registry.FindActive(rider) != null) return false;
            }
            if (mountedChallengeOwner != null && mountedChallengeOwner.Boundary.State != RelationshipState.Unmounted) return false;
            // Registrations and bindings are cumulative. Test command/process custody on
            // the same boundary separately and reconcile the counters with both deliveries.
            if (nativeControls.HasUnsettledRelationshipTransition ||
                mountedChallengeOwner != null && nativeControls.HasUnsettledShellFor(mountedChallengeOwner.Boundary) ||
                nativeControls.PoisonedExecutionContextCount != 0 ||
                pairedActivationPresentProvider() || pairedPartnerContextPresentProvider()) return false;
            var owners = nativeControls.CaptureOwnerObservations();
            var restored = owners.SingleOrDefault(row => row.UnitId == rider.UniqueId);
            bool Unmounted(NativeMountedControlOwnerObservation row) => row != null &&
                row.Facts.Select(f => f.Kind).OrderBy(kind => kind, StringComparer.Ordinal).SequenceEqual(new[] { "MountCompanion", "MountState" }) &&
                row.Facts.All(f => f.Desired && f.Count == 1);
            var other = fixtureAdmission.Ranger ? fixtureAdmission.Rider : fixtureAdmission.SecondRider;
            var caster = fixtureAdmission.OtherOwner ? owners.SingleOrDefault(row => row.UnitId == other.UniqueId) : null;
            if (!Unmounted(restored) || fixtureAdmission.OtherOwner && !Unmounted(caster) ||
                owners.Any(row => row != restored && row != caster && (row.Facts.Count != 0 || row.HotbarSlots != 0))) return false;
            if (fixtureAdmission.OtherOwner)
            {
                if (registry.FindOwner(other) != null || !RestoreRangerHands()) return false;
                if (fixtureAdmission.Dual) overlap["bothUnmounted"] = true;
                else strike["ranger"]["bothUnmounted"] = true;
            }
            if (challengeSelectionBefore.Any(unit => !unit.IsInState || unit.View == null)) return false;
            SelectionManager.Instance.MultiSelect(challengeSelectionBefore.Select(unit => unit.View), false);
            mountedChallenge["selectionAfter"] = new JArray(SelectionManager.Instance.SelectedUnits.Select(unit => unit.UniqueId));
            if (!SelectionManager.Instance.SelectedUnits.SequenceEqual(challengeSelectionBefore)) throw new InvalidOperationException("Mounted selection not restored");
            mountedChallenge["dismounted"] = challengeDismountRequested && registry.FindActive(rider) == null && registry.FindActive(horse) == null;
            mountedChallenge["dismountedFrame"] = Time.frameCount;
            mountedChallenge["controlsAfterDismount"] = ChallengeControlCounters();
            mountedChallenge["unsettledShell"] = mountedChallengeOwner != null && nativeControls.HasUnsettledShellFor(mountedChallengeOwner.Boundary);
            mountedChallenge["unsettledTransition"] = nativeControls.HasUnsettledRelationshipTransition;
            mountedChallenge["retiredHelpers"] = nativeControls.RetiredPrimaryHelpersSelected;
            mountedChallenge["controlEvents"] = new JArray(nativeControls.SnapshotAbilityActivations()
                .Where(record => record.Phase == NativeMountedAbilityActivationPhase.CastRequested ||
                    record.Phase == NativeMountedAbilityActivationPhase.DispatchCompleted)
                .Select(record => new JObject { ["sequence"] = record.Sequence, ["activation"] = record.ActivationId,
                    ["frame"] = record.Frame, ["phase"] = record.Phase.ToString(), ["kind"] = record.Kind.ToString(),
                    ["ability"] = record.AbilityGuid, ["caster"] = record.CasterId, ["target"] = record.TargetId,
                    ["accepted"] = record.DispatchAccepted }));
            challengeSelectionBefore = null;
            return true;
        }
    }
}
