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
            return new JObject { ["id"] = mountedChallengeOwner.Id.ToString("D"), ["generation"] = mountedChallengeOwner.Generation,
                ["rider"] = mountedChallengeOwner.RiderId, ["horse"] = mountedChallengeOwner.MountId, ["state"] = mountedChallengeOwner.Boundary.State.ToString() };
        }

        private JObject ChallengeControlCounters() => new JObject
        {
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

        private IEnumerator MountedChallengeAttacks(CavalierClassGraph graph)
        {
            var rider = fixtureAdmission.Rider;
            var horse = fixtureAdmission.Horse;
            var mark = fixtureTargets.Target;
            mountedChallenge["atDelivery"] = CaptureChallengePair();
            challengeBystander = new DiagnosticCombatTargetService(logger);
            var other = challengeBystander.SpawnForCavalier(fixtureAdmission, ChallengeTargetPoint(rider, mark), true);
            mountedChallenge["other"] = new JObject { ["id"] = other.UniqueId, ["group"] = challengeBystander.CreatedRuntimeGroupId,
                ["noLoot"] = challengeBystander.TargetHasNoLoot, ["noXp"] = challengeBystander.NoExperienceReward,
                ["durability"] = challengeBystander.TargetDurabilityLeaseAmount };
            while (!challengeBystander.PrepareForPlayerClick(other)) yield return null;
            if (!challengeBystander.QueueBidirectionalCombatMemory(rider, other)) throw new InvalidOperationException("The mounted control foe did not enter combat memory.");
            mountedChallenge["attacks"] = challengeAttacks;
            foreach (var action in new[] { MountedChallengeAttack("rider-mark", rider, mark, graph, 5),
                MountedChallengeAttack("horse-mark", horse, mark, graph, 0), MountedChallengeAttack("rider-other", rider, other, graph, 0),
                ChallengeWeaponCase("mark-rider", mark, rider, graph, 0, 0), ChallengeWeaponCase("other-rider", other, rider, graph, 0, -2) })
            {
                try { while (action.MoveNext()) yield return null; }
                finally { (action as IDisposable)?.Dispose(); }
            }
            while (!challengeBystander.DestroyAndVerify()) yield return null;
            mountedChallenge["otherRemoved"] = true;
        }

        private IEnumerator MountedChallengeAttack(string name, UnitEntityData actor, UnitEntityData victim, CavalierClassGraph graph, int damage)
        {
            var rider = fixtureAdmission.Rider;
            var horse = fixtureAdmission.Horse;
            var combatOwner = relationship.World.ForActor(rider)?.Combat;
            if (!ExactChallengePairActive() || combatOwner == null || !ReferenceEquals(combatOwner, relationship.World.ForActor(horse)?.Combat))
                throw new InvalidOperationException("The mounted combat controller is not the one for both subjects.");
            var expected = ReferenceEquals(actor, rider) ? MountedCombatActionKind.RiderMelee : MountedCombatActionKind.MountPrimaryNatural;
            while (!rider.Commands.Empty || !horse.Commands.Empty || combatOwner.CurrentPairCommand != null || combatOwner.HasStockAttackIntent ||
                !actor.CombatState.CanActInCombat || actor.CombatState.Cooldown.StandardAction > 0f) yield return null;
            fixtureAdmission.AssertLive();
            MountedPairAttackCommand Resolve()
            {
                var c = combatOwner.CurrentPairCommand;
                return c != null && c.Action == expected && !c.ChargeMode && ReferenceEquals(c.TargetUnit, victim) &&
                    ReferenceEquals(c.Rider, rider) && ReferenceEquals(c.Mount, horse) && ReferenceEquals(c.ActionActor, actor) ? c : null;
            }
            var row = new JObject { ["case"] = name, ["actor"] = actor.UniqueId, ["target"] = victim.UniqueId, ["onFoot"] = false,
                ["action"] = expected.ToString(), ["clickFrame"] = Time.frameCount };
            challengeAttacks.Add(row);
            using (var observer = new ChallengeRollObservation(actor, victim, graph, challengeRollErrors) { ResolveMountedCommand = () => Resolve(), CapturePair = CaptureChallengePair })
            {
                row["rolls"] = observer.Rolls;
                SelectionManager.Instance.SelectUnit(actor.View, true, true, false);
                if (!SelectionManager.Instance.SelectedUnits.SequenceEqual(new[] { actor }))
                    throw new InvalidOperationException("The mounted attack selected an unrelated unit.");
                using (var input = new NativeOrdinaryAttackInput(victim))
                    if (!input.Click()) throw new InvalidOperationException("The native hostile click was refused: " + name);
                while (observer.Command == null || !observer.Command.IsFinished) yield return null;
                var command = (MountedPairAttackCommand)observer.Command;
                row["command"] = RuntimeHelpers.GetHashCode(command);
                row["acted"] = command.IsActed;
                row["lastRoll"] = observer.LastRoll == null ? (int?)null : RuntimeHelpers.GetHashCode(observer.LastRoll);
                if (!command.IsActed || !ReferenceEquals(command.LastAttackRule, observer.WeaponRule) || observer.Rolls.Count == 0 ||
                    observer.Rolls.Any(roll => !(bool)roll["melee"] || (bool)roll["opportunity"] ||
                        !ChallengeModifiersMatch((JArray)roll["damageModifiers"], damage) || !ChallengeModifiersMatch((JArray)roll["acBonuses"], 0)))
                    throw new InvalidOperationException("Mounted actor, command, last weapon rule or modifiers differ: " + name);
            }
            // End the ordinary maintained attack order through the selected actor's native Stop.
            SelectionManager.Instance.SelectUnit(actor.View, true, true, false);
            SelectionManager.Instance.Stop();
            while (combatOwner.HasStockAttackIntent || combatOwner.CurrentPairCommand != null || !rider.Commands.Empty || !horse.Commands.Empty) yield return null;
            row["settledFrame"] = Time.frameCount;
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
            if (nativeControls.HasUnsettledRelationshipTransition || nativeControls.NativeRelationshipShellCount != 0 ||
                nativeControls.NativeRelationshipProcessBindingCount != 0 || nativeControls.PoisonedExecutionContextCount != 0 ||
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
