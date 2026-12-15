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
                relationship.World.Registry.IsActiveOwner(owner, fixtureAdmission.Rider, fixtureAdmission.Horse);
        }

        private JObject CaptureChallengePair()
        {
            if (!ExactChallengePairActive()) throw new InvalidOperationException("Challenge lost the exact mounted pair.");
            var rider = mountedChallengeOwner.Rider.UniqueId;
            var horse = mountedChallengeOwner.Mount.UniqueId;
            if (Guid.Parse(rider).ToString("N") != mountedChallengeOwner.RiderId || Guid.Parse(horse).ToString("N") != mountedChallengeOwner.MountId)
                throw new InvalidOperationException("Registry keys differ from their exact native actors.");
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
            var rider = fixtureAdmission.Rider;
            var horse = fixtureAdmission.Horse;
            var registry = relationship.World.Registry;
            if (Game.Instance.Player.IsInCombat || registry.FindOwner(rider) != null || registry.FindOwner(horse) != null ||
                nativeControls == null || challengeMountRequested)
                throw new InvalidOperationException("Mounted Challenge requires a fresh unmounted pair out of combat.");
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
                throw new InvalidOperationException("The mounted rider's native ability click refused Challenge.");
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

        // Verify a walkable, clear approach endpoint. The controller still owns the actual path.
        private static bool ChallengeEndpoint(UnitEntityData rider, UnitEntityData horse, UnitEntityData enemy,
            Vector3 goal, float reach, JObject route)
        {
            var graph = global::AstarPath.active;
            var origin = graph.GetNearest(horse.Position);
            var direction = goal - horse.Position;
            direction.y = 0;
            if (origin.node == null || !origin.node.Walkable || Vector3.Distance(origin.clampedPosition, horse.Position) > 1f ||
                direction.magnitude < reach || reach <= horse.View.Corpulence + enemy.View.Corpulence) return false;
            var desired = goal - direction.normalized * (reach - .35f);
            var end = graph.GetNearest(desired);
            float distance = Vector3.Distance(end.clampedPosition, goal);
            float clearance = horse.View.Corpulence + enemy.View.Corpulence;
            if (end.node == null || !end.node.Walkable || distance > reach || distance <= clearance ||
                Vector3.Distance(end.clampedPosition, desired) > .4f ||
                !Pathfinding.PathUtilities.IsPathPossible(origin.node, end.node)) return false;
            var steps = Mathf.CeilToInt(Vector3.Distance(horse.Position, end.clampedPosition) / .45f);
            if (steps < 1 || steps > 40) return false;
            for (int i = 1; i <= steps; i++)
            {
                var point = Vector3.Lerp(horse.Position, end.clampedPosition, (float)i / steps);
                var node = graph.GetNearest(point);
                if (node.node == null || !node.node.Walkable || Vector3.Distance(node.clampedPosition, point) > .4f ||
                    !Pathfinding.PathUtilities.IsPathPossible(origin.node, node.node) ||
                    Game.Instance.State.Units.Any(u => u != horse && u != rider && u.IsInGame && u.View != null &&
                        Vector3.Distance(u.Position, node.clampedPosition) <= horse.View.Corpulence + u.View.Corpulence))
                    return false;
            }
            route["reach"] = reach; route["bodyRadius"] = clearance;
            route["endpointDistance"] = distance; route["clearSteps"] = steps;
            route["connected"] = true; route["checkedFrame"] = Time.frameCount;
            return true;
        }

        private static Vector3 MountedReturnPoint(UnitEntityData rider, UnitEntityData horse, UnitEntityData mark,
            Vector3 start, JObject route)
        {
            var direction = start - horse.Position;
            direction.y = 0f;
            if (direction.magnitude < 1f || global::AstarPath.active == null)
                throw new InvalidOperationException("The original mounted approach did not establish a return direction.");
            var reach = ChallengePairReach(rider, horse, mark);
            foreach (var radius in new[] { 5.5f, 6.5f, 8f, 4.5f })
            foreach (var angle in new[] { 0f, 15f, -15f, 30f, -30f, 45f, -45f, 60f, -60f, 75f, -75f })
            {
                var goal = horse.Position + Quaternion.Euler(0f, angle, 0f) * direction.normalized * radius;
                var nearest = global::AstarPath.active.GetNearest(goal);
                var p = nearest.clampedPosition;
                var delta = p - rider.Position;
                delta.y = 0f;
                if (nearest.node != null && nearest.node.Walkable && MountedCombatSpatialPolicy.IsWithinDiagnosticSpawnBounds(delta.magnitude) &&
                    Vector3.Distance(mark.Position, p) >= 6f && Vector3.Distance(p, goal) <= .5f &&
                    !Game.Instance.State.Units.Any(u => u.IsInGame && u.View != null &&
                        Vector3.Distance(p, u.Position) <= u.View.Corpulence + Math.Max(2f, mark.View.Corpulence)) &&
                    ChallengeEndpoint(rider, horse, mark, p, reach, route)) return p;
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
                throw new InvalidOperationException("The mounted pair or paid mark changed after its first attack.");
            var route = new JObject { ["frame"] = Time.frameCount,
                ["firstDisplacement"] = Vector3.Distance(start, fixtureAdmission.Horse.Position) };
            mountedChallenge["returnRoute"] = route;
            var point = MountedReturnPoint(rider, fixtureAdmission.Horse, mark, start, route);
            route["nextDistance"] = Vector3.Distance(point, rider.Position);
            route["separation"] = Vector3.Distance(point, mark.Position);
            challengeBystander = new DiagnosticCombatTargetService(logger);
            var other = challengeBystander.SpawnForCavalier(fixtureAdmission, point, true);
            mountedChallenge["other"] = new JObject { ["id"] = other.UniqueId, ["group"] = challengeBystander.CreatedRuntimeGroupId,
                ["noLoot"] = challengeBystander.TargetHasNoLoot, ["noXp"] = challengeBystander.NoExperienceReward,
                ["durability"] = challengeBystander.TargetDurabilityLeaseAmount };
            while (!challengeBystander.PrepareForPlayerClick(other)) yield return null;
            if (!challengeBystander.QueueBidirectionalCombatMemory(rider, other)) throw new InvalidOperationException("The mounted control foe did not enter combat memory.");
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
                throw new InvalidOperationException("The ordinary mounted controller is not the one for both subjects.");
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
                throw new InvalidOperationException("Only the exact rider may issue the real-time order.");
            if (!marked)
            {
                var route = (JObject)mountedChallenge["returnRoute"];
                route["target"] = victim.UniqueId;
                if (!ChallengeEndpoint(rider, horse, victim, victim.Position, ChallengePairReach(rider, horse, victim), route))
                    throw new InvalidOperationException("The bystander no longer has a clear in-range endpoint at click.");
            }
            var order = new JObject { ["target"] = victim.UniqueId, ["principal"] = rider.UniqueId,
                ["clickFrame"] = Time.frameCount, ["before"] = Dispatches() };
            mountedChallenge[marked ? "markedOrder" : "otherOrder"] = order;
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
                    order["observed"] = Dispatches();
                    order["status"] = combat.LastStockAttackObservation;
                    order["lastFrame"] = Time.frameCount;
                    order["lastRiderDistance"] = Vector3.Distance(rider.Position, victim.Position);
                    order["lastHorseDistance"] = Vector3.Distance(horse.Position, victim.Position);
                    if (!ExactChallengePairActive() || combat.StockIntentIsAutomatic || !ReferenceEquals(combat.CurrentStockIntentTarget, victim))
                        throw new InvalidOperationException("The rider's maintained order changed before both attacks completed.");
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
                        throw new InvalidOperationException("Mounted actor, command, last weapon rule or modifiers differ for " + rows[i]["case"]);
                }
                if (ReferenceEquals(own.Command, pet.Command) || !ExactChallengePairActive() ||
                    !selection.SelectedUnits.SequenceEqual(new[] { rider }) || combat.StockIntentIsAutomatic ||
                    !ReferenceEquals(combat.CurrentStockIntentTarget, victim))
                    throw new InvalidOperationException("The completed rider order lost exclusive ownership before Stop.");
                order["stopFrame"] = Time.frameCount;
                selection.Stop();
            }
            while (combat.HasStockAttackIntent || combat.CurrentPairCommand != null || !rider.Commands.Empty || !horse.Commands.Empty) yield return null;
            order["settledFrame"] = Time.frameCount;
            order["after"] = Dispatches();
            if (new[] { "orders", "rider", "horse" }.Any(key => (long)order["after"][key] != (long)order["before"][key] + 1) ||
                combat.StockAttackDuplicateDispatchCount != 0)
                throw new InvalidOperationException("One rider order must dispatch one command for each actor.");
            fixtureStepStarted = elapsedSeconds;
        }

        private IEnumerator DismountChallengePair()
        {
            while (!SettleMountedChallenge()) yield return null;
        }

        // Also reached when a later step faults. Protect dialogs, commands and any replacement pair.
        private bool SettleMountedChallenge()
        {
            if (challengeSelectionBefore == null) return true;
            var rider = fixtureAdmission.Rider;
            var horse = fixtureAdmission.Horse;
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
            if (restored == null || !restored.Facts.Select(f => f.Kind).OrderBy(kind => kind, StringComparer.Ordinal)
                .SequenceEqual(new[] { "MountCompanion", "MountState" }) ||
                restored.Facts.Any(f => !f.Desired || f.Count != 1) ||
                owners.Any(row => row != restored && (row.Facts.Count != 0 || row.HotbarSlots != 0))) return false;
            if (challengeSelectionBefore.Any(unit => !unit.IsInState || unit.View == null)) return false;
            SelectionManager.Instance.MultiSelect(challengeSelectionBefore.Select(unit => unit.View), false);
            mountedChallenge["selectionAfter"] = new JArray(SelectionManager.Instance.SelectedUnits.Select(unit => unit.UniqueId));
            if (!SelectionManager.Instance.SelectedUnits.SequenceEqual(challengeSelectionBefore)) throw new InvalidOperationException("The mounted fixture selection changed at restoration.");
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
