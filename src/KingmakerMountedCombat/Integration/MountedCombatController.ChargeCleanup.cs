using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Controllers;
using Kingmaker.RuleSystem.Rules.Abilities;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerMountedCombat.Domain;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    internal sealed partial class MountedCombatController
    {
        // One owner from native shell admission through final postconditions. These references
        // are never rediscovered through a replacement relationship or serialized.
        private sealed class ChargeOwner
        {
            internal UnitEntityData Rider, Mount, Target;
            internal UnitCommands RiderCommands, MountCommands;
            internal long Generation;
            internal MountedPairOwner<UnitEntityData, GameMountedRelationshipService> PairOwner;
            internal UnitUseAbility Shell;
            internal object Process;
            internal AbilityExecutionContext Context;
            internal Kingmaker.Controllers.Combat.UnitCombatState ManualTargetState;
            internal bool ManualTargetOwned;
            internal Func<bool> ProcessEnded;
            internal MountedPairAttackCommand Command;
            internal MountedChargeOwnership Ownership;
            internal int AdmissionFrame;
            internal bool AdmissionCompensation;
            internal bool NativeActionInProgress;
            internal bool NativeActionFailed;
            internal RuleCastSpell NativeRule;
            internal AbilityExecutionController NativeExecutor;
            internal readonly List<AbilityExecutionProcess> Processes = new List<AbilityExecutionProcess>();
            internal bool ProcessObservationPending;
            internal string ProcessObservationError;
            internal bool Committed => Shell != null && Shell.IsActed;
            internal bool AdmittedTurnBased;
            internal MountedChargeOpening Opening;
            internal double? WaitStarted;
            internal double LastWaitSample;
            internal bool TurnBegan;
            internal bool ShellHeld;
            internal string Told;
        }

        private ChargeOwner chargeOwner;
        private object chargeAdmissionFence;
        internal bool HasChargeOwnership => chargeOwner != null;
        internal bool ChargeAdmissionFenced => chargeAdmissionFence != null || ChargeNativeBoundaryPending;
        internal string ChargeCleanupStatus => chargeOwner?.Ownership.LastAttempt?.Describe() ?? "settled";
        internal int ChargeCleanupAttemptCount { get; private set; }
        internal MountedPairAttackCommand OwnedChargeCommand => chargeOwner?.Command;
        internal UnitUseAbility OwnedChargeShell => chargeOwner?.Shell;
        internal JObject LastDrainedChargeOwnership { get; private set; }

        internal JObject CaptureChargeOwnership() => DescribeChargeOwner(chargeOwner);

        private JObject DescribeChargeOwner(ChargeOwner owner)
        {
            if (owner == null) return new JObject { ["owned"] = false, ["fenced"] = ChargeAdmissionFenced };
            return new JObject
            {
                ["owned"] = true, ["fenced"] = ChargeAdmissionFenced,
                ["identity"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(owner),
                ["shellIdentity"] = owner.Shell == null ? (int?)null : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(owner.Shell),
                ["ruleIdentity"] = owner.NativeRule == null ? (int?)null : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(owner.NativeRule),
                ["executorIdentity"] = owner.NativeExecutor == null ? (int?)null : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(owner.NativeExecutor),
                ["contextIdentity"] = owner.Context == null ? (int?)null : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(owner.Context),
                ["processes"] = new JArray(owner.Processes.Select(p => new JObject
                {
                    ["identity"] = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(p),
                    ["contextIdentity"] = p.Context == null ? (int?)null : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(p.Context),
                    ["ended"] = p.IsEnded
                })),
                ["rider"] = owner.Rider?.UniqueId, ["mount"] = owner.Mount?.UniqueId, ["target"] = owner.Target?.UniqueId,
                ["generation"] = owner.Generation, ["state"] = owner.Ownership.State.ToString(), ["admittedTurnBased"] = owner.AdmittedTurnBased,
                ["opening"] = owner.Opening != null, ["joined"] = owner.Opening?.Joined == true,
                ["cleanupRequested"] = owner.Ownership.CleanupRequested, ["attempts"] = owner.Ownership.AttemptCount,
                ["committed"] = owner.Committed, ["commandTerminal"] = owner.Command == null || owner.Command.IsFinished,
                ["riderSlotReleased"] = owner.Command == null || owner.RiderCommands.Standard != owner.Command,
                ["riderContainerReleased"] = Absent(owner.RiderCommands, owner.Command),
                ["schedulerAbsent"] = owner.Command == null || !pairedCommandScheduler.HasRegistration(owner.Command),
                ["carrierDrained"] = owner.Command == null || owner.Command.ChargeCarrierDrained,
                ["leaseDrained"] = owner.Command == null || owner.Command.ChargeCleanupComplete,
                ["lease"] = owner.Command?.CaptureChargeLeaseEvidence(),
                ["debt"] = owner.Command?.ChargeCleanupDebt,
                ["shellTerminal"] = owner.Shell == null || owner.Shell.IsFinished,
                ["shellContainerReleased"] = Absent(owner.RiderCommands, owner.Shell),
                ["processObserved"] = owner.Process != null, ["nativeActionInProgress"] = owner.NativeActionInProgress,
                ["nativeActionFailed"] = owner.NativeActionFailed,
                ["processCount"] = owner.Processes.Count,
                ["nativeRuleObserved"] = owner.NativeRule != null,
                ["nativeExecutorObserved"] = owner.NativeExecutor != null,
                ["shellProcessAssigned"] = owner.Shell?.ExecutionProcess != null,
                ["ruleProcessAssigned"] = owner.NativeRule?.ExecutionProcess != null,
                ["processObservationPending"] = owner.ProcessObservationPending,
                ["processObservationError"] = owner.ProcessObservationError,
                ["manualTargetOwned"] = owner.ManualTargetOwned,
                ["manualTargetReleased"] = !owner.ManualTargetOwned,
                ["processEnded"] = ChargeProcessesEnded(owner),
                ["attempt"] = owner.Ownership.LastAttempt?.Describe()
            };
        }

        private static bool IsMountedChargeShell(UnitCommand command)
        {
            var ability = command as UnitUseAbility;
            return ability?.Spell?.Blueprint?.AssetGuid == NativeMountedControlService.MountedChargeAbilityGuid;
        }

        // Nobody ordered it: the brain's own command, or an attack of opportunity the game made. Native queues the latter while
        // the charge's landed strike still plays, so it is often what releases the charge.
        private static string ReleaseTrigger(UnitCommand command, string playersOrder) =>
            command?.AiAction != null ? MountedChargeFollowThroughPolicy.OverAutomaticRequest :
                command is UnitAttackOfOpportunity ? MountedChargeFollowThroughPolicy.OverReaction : playersOrder;

        // A charge in flight: not retired, its attack not finished, and its shell not interrupted before delivering one.
        private static bool ChargeLive(ChargeOwner owner) => !owner.Ownership.CleanupRequested &&
            (owner.Command != null ? !owner.Command.IsFinished : owner.Shell == null || owner.Shell.Result != UnitCommand.ResultType.Interrupt);

        private static bool IsChargeUnderWay(ChargeOwner owner) => owner != null && MountedChargeRequestPolicy.UnderWay(ChargeLive(owner),
            owner.Command != null, owner.Committed,
            owner.Opening != null && (owner.WaitStarted.HasValue || owner.Opening.TurnBased && !owner.TurnBegan));

        // The shell may finish before the first delivery poll. The committed
        // opener owns the captured process independently of the wait clock.
        private static bool ChargeAttackWaiting(ChargeOwner owner, bool mountContainer) =>
            owner.Command != null ? !owner.Command.IsStarted && !owner.Command.IsFinished :
                mountContainer || owner.Opening != null && owner.Committed && !ChargeProcessesEnded(owner);

        // The same decision for a native attack of opportunity that has not been asked for yet: native pays for one even when its Run is
        // refused. While the unit cannot be interrupted native queues it, and a live charge keeps a queued command back until it ends, so
        // that is asked as the promotion it will be. Nothing is changed here. A finished charge that still has to drain answers no until the bounded update drains it.
        internal bool AdmitsReaction(UnitCommands container)
        {
            var current = chargeOwner;
            if (current == null || !ReferenceEquals(container, current.RiderCommands) && !ReferenceEquals(container, current.MountCommands)) return true;
            var mountContainer = ReferenceEquals(container, current.MountCommands);
            var route = container.HasUniterrapitble() ? MountedChargeRequestRoute.QueuePromotion : MountedChargeRequestRoute.Run;
            return MountedChargeRequestPolicy.Decide(route, false, ChargeLive(current), ChargeAttackWaiting(current, mountContainer), mountContainer, false) == MountedChargeRequestDecision.Pass;
        }

        // Called before any native queue mutation. Reentrant Run/AddToQueue for the same exact
        // shell is lawful; an independent request may not steal or overwrite this owner, and
        // nothing is destroyed here for a live charge: see MountedChargeRequestPolicy.
        internal bool AdmitChargeCommand(UnitCommands container, UnitCommand command, MountedChargeRequestRoute route = MountedChargeRequestRoute.Run)
        {
            var current = chargeOwner;
            if (current != null &&
                (ReferenceEquals(container, current.RiderCommands) || ReferenceEquals(container, current.MountCommands)))
            {
                var ownedRequest = ReferenceEquals(command, current.Shell) || ReferenceEquals(command, current.Command) ||
                    ReferenceEquals(command, chargeMountStrike) || current.Command?.OwnsChargeCarrier(command) == true;
                // The mount is also spoken for from the shell's admission: delivery's carrier would end whatever it was just given.
                var mountContainer = ReferenceEquals(container, current.MountCommands);
                // A finished shell can still own a paid process. Preserve queued
                // rider followers, but refuse a competing Run before it can pay.
                var follower = !mountContainer && current.Command == null && route == MountedChargeRequestRoute.Enqueue;
                var attackWaiting = !follower && ChargeAttackWaiting(current, mountContainer);
                var waits = !ownedRequest && command != null && command.AiAction == null && IsChargeUnderWay(current) &&
                    WaitsForCharge(container, command, route, ChargeAttackWaiting(current, mountContainer));
                switch (MountedChargeRequestPolicy.Decide(route, ownedRequest, ChargeLive(current), attackWaiting, mountContainer,
                    command?.AiAction != null, route == MountedChargeRequestRoute.Run && mountContainer && container.HasUniterrapitble(), waits))
                {
                    case MountedChargeRequestDecision.HoldUntilOver: HoldForCharge(container, command, mountContainer); return false;
                    case MountedChargeRequestDecision.Refuse: return false;
                    case MountedChargeRequestDecision.RefuseMountEnqueue:
                        LastFeedback = "The mount is carrying a charge. Give it its next order after the charge."; return false;
                    case MountedChargeRequestDecision.RefuseStarting:
                        LastFeedback = "The charge is starting. Stop it, or give the next order once it is under way."; return false;
                    case MountedChargeRequestDecision.ReturnToQueue:
                        container.Queue.AddFirst(command); return false;
                    case MountedChargeRequestDecision.DrainElseReturnToQueue:
                        if (TryDrainChargeOwnership(ReleaseTrigger(command, MountedChargeFollowThroughPolicy.OverSuccessor))) break;
                        container.Queue.AddFirst(command); return false;
                    case MountedChargeRequestDecision.DrainThenRefuse:
                        TryDrainChargeOwnership("charge-over-owned-request"); return false;
                    case MountedChargeRequestDecision.DrainThenPass:
                        if (!TryDrainChargeOwnership(ReleaseTrigger(command, MountedChargeFollowThroughPolicy.OverNewRequest))) return false;
                        break;
                }
            }
            if (!IsMountedChargeShell(command)) return true;
            if (disposed || ChargeAdmissionFenced || !settings.EnableMountedCharge || ChargeNativeWorldLoading) return false;
            var shell = (UnitUseAbility)command;
            if (chargeOwner != null)
                return ReferenceEquals(chargeOwner.Shell, shell) && ReferenceEquals(container, chargeOwner.RiderCommands) &&
                    chargeOwner.Generation == relationship.MountedPairGeneration && IsCurrentChargePair(chargeOwner) &&
                    ReferenceEquals(chargeOwner.Rider, relationship.Rider) && ReferenceEquals(chargeOwner.Mount, relationship.Mount) &&
                    (shell.Executor == null || ReferenceEquals(shell.Executor, chargeOwner.Rider)) &&
                    ReferenceEquals(shell.Spell.Caster?.Unit, chargeOwner.Rider) && ReferenceEquals(shell.Target?.Unit, chargeOwner.Target) &&
                    !chargeOwner.Ownership.CleanupRequested;
            var rider = relationship.Rider;
            if (rider == null || !relationship.IsExactActivePairUnit(rider) || relationship.Mount == null ||
                container != rider.Commands || shell.Spell.Caster?.Unit != rider)
                return false;
            // A queue request cannot replace earlier work. Claiming ownership
            // here would put a predecessor back in front of us on every promotion.
            // Direct Run still has its ordinary replaceable-command semantics.
            if (route == MountedChargeRequestRoute.Enqueue && (!container.Empty || container.Queue.Count != 0 ||
                !relationship.Mount.Commands.Empty || relationship.Mount.Commands.Queue.Count != 0) ||
                route == MountedChargeRequestRoute.Run && container.HasUniterrapitble()) return false;
            // Only a request the shared decision allows may end the pair's accepted work. Whatever reaches this
            // Run, including an automatic caster or a route without the click's own target check, is refused here first.
            if (shell.AiAction != null || !EvaluateMountedChargeRequest(CaptureMountedChargeRequest(rider, shell.Target?.Unit), rider).IsAllowed) return false;
            CaptureNativeChargeOwner(rider, container, shell);
            try { ReleaseReplaceablePairCommands(); }
            catch (Exception exception)
            {
                // Review of fa533e97 (R20): ownership retires before any diagnostic, and the diagnostic is contained.
                chargeOwner.Ownership.Retire();
                TryLogException("Charge admission release", exception);
            }
            return true;
        }

        // Keep the Unity clock at the native admission boundary, outside the independently
        // testable exact-container admission/cleanup decisions.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private void CaptureNativeChargeOwner(UnitEntityData rider, UnitCommands container, UnitUseAbility shell)
        {
            chargeOwner = CreateChargeOwner(rider, relationship.Mount, shell.Target?.Unit, container,
                relationship.Mount.Commands, shell, relationship.MountedPairGeneration, Time.frameCount);
            chargeOwner.PairOwner = relationship.Ownership.FindActive(rider);
            chargeOwner.AdmittedTurnBased = TurnBased.Controllers.CombatController.IsInTurnBasedCombat();
            if (!rider.IsInCombat && !chargeOwner.AdmittedTurnBased)
                chargeOwner.Opening = new MountedChargeOpening(Kingmaker.Game.Instance.Player, shell, TurnBasedSettingOn);
        }

        // Native AddToQueue runs at once when the slot is free, and that Run interrupts the paired slot: for a live charge it would
        // displace what was asked only to follow it. A rider's request is queued as asked; the mount's is refused by the same decision.
        internal bool AdmitChargeEnqueueOrRun(UnitCommands container, UnitCommand command, bool first)
        {
            if (!AdmitChargeCommand(container, command, MountedChargeRequestRoute.Enqueue)) return false;
            var current = chargeOwner;
            if (current == null || !ChargeLive(current) || !ReferenceEquals(container, current.RiderCommands) ||
                ReferenceEquals(command, current.Shell) || container.GetCommand(command.Type) != null) return true;
            // With Standard free, native AddToQueueFirst calls Run(false, false)
            // and discards the waiting rider order. Insert only the committed
            // opener's child ahead of that order. Leave promotion to native.
            if (ReferenceEquals(command, current.Command) &&
                (current.Opening == null || !current.Committed || !first || container.Queue.Count == 0)) return true;
            if (command.Executor == null) command.Init(current.Rider);
            if (first) container.Queue.AddFirst(command); else container.Queue.AddLast(command);
            return false;
        }

        internal Action<bool> BeginChargeNativeAction(UnitUseAbility shell)
        {
            var owner = chargeOwner;
            if (owner == null || !ReferenceEquals(owner.Shell, shell)) return null;
            if (owner.NativeActionInProgress) throw new InvalidOperationException("Reentered exact charge action.");
            Action<bool> complete = returned => CompleteChargeNativeAction(owner, returned);
            owner.NativeActionInProgress = true;
            owner.ProcessObservationPending = true;
            return complete;
        }

        // Runs from the native body's finally, including exceptions before the shell
        // receives ExecutionProcess. Never replace the original native exception.
        private void CompleteChargeNativeAction(ChargeOwner owner, bool returned)
        {
            if (!returned)
            {
                owner.NativeActionFailed = true;
                owner.Ownership.Retire();
            }
            try { ObserveChargeProcesses(owner); }
            catch (Exception error) { RetainChargeProcessObservation(owner, error); }
            finally { owner.NativeActionInProgress = false; }
        }

        internal bool CaptureChargeNativeRule(UnitUseAbility shell, RuleCastSpell rule, AbilityExecutionController executor)
        {
            var owner = chargeOwner;
            if (owner == null || !ReferenceEquals(owner.Shell, shell)) return false;
            if (!owner.NativeActionInProgress || owner.NativeRule != null || rule == null || rule.Context == null || executor == null)
                throw new InvalidOperationException("Charge native rule requires one exact live action scope.");
            owner.NativeRule = rule;
            owner.Context = rule.Context;
            owner.NativeExecutor = executor;
            owner.ProcessObservationPending = true;
            return true;
        }

        internal bool OwnsChargeNativeAction(UnitUseAbility shell) => chargeOwner != null &&
            ReferenceEquals(chargeOwner.Shell, shell) && chargeOwner.NativeActionInProgress;

        internal void ObserveChargeProcess(UnitUseAbility shell)
        {
            var owner = chargeOwner;
            if (owner == null || !ReferenceEquals(owner.Shell, shell)) return;
            try { ObserveChargeProcesses(owner); }
            catch (Exception error) { RetainChargeProcessObservation(owner, error); }
        }

        private static void RetainChargeProcessObservation(ChargeOwner owner, Exception error)
        {
            owner.ProcessObservationPending = true;
            owner.ProcessObservationError = error.GetType().Name + ": " + error.Message;
            owner.Ownership.Retire();
        }

        private static void ObserveChargeProcesses(ChargeOwner owner)
        {
            owner.ProcessObservationPending = true;
            MountedChargeAdmissionFault.FireCleanup("observe-process");
            RetainChargeProcess(owner, owner.Shell?.ExecutionProcess);
            RetainChargeProcess(owner, owner.NativeRule?.ExecutionProcess);
            if (owner.NativeExecutor != null)
                foreach (var process in NativeSaveEffectBoundary.CaptureAbilities(owner.NativeExecutor, owner.Context))
                    RetainChargeProcess(owner, process);
            owner.ProcessObservationError = null;
            owner.ProcessObservationPending = false;
        }

        private static void RetainChargeProcess(ChargeOwner owner, AbilityExecutionProcess process)
        {
            if (process == null) return;
            // Retain even an unexpected replacement before refusing further delivery.
            if (!owner.Processes.Contains(process)) owner.Processes.Add(process);
            owner.ProcessEnded = () => owner.Processes.All(p => p.IsEnded);
            if (owner.Process == null) owner.Process = process;
            if (owner.Context == null) owner.Context = process.Context;
            if (!ReferenceEquals(owner.Process, process) || !ReferenceEquals(owner.Context, process.Context))
                owner.Ownership.Retire();
        }

        private static bool ChargeProcessesEnded(ChargeOwner owner) => !owner.NativeActionInProgress &&
            !owner.ProcessObservationPending && (owner.ProcessEnded == null || owner.ProcessEnded());

        internal bool AllowChargeExecution(UnitCommand command)
        {
            // The native Start and Tick guards both run here. The paid child
            // may already be resident when the party enters combat.
            var owner = chargeOwner;
            if (owner?.Opening != null && !owner.AdmittedTurnBased && command != null && ReferenceEquals(owner.Command, command) && !command.IsStarted)
            {
                if (!HasLiveOpeningCharge(owner) || TurnBased.Controllers.CombatController.IsInTurnBasedCombat() || OpeningExpired(owner))
                {
                    owner.Ownership.Retire();
                    return false;
                }
                // Recheck before child Start. By the first displacement the
                // native Move and force-path lease may already be installed.
                var request = CaptureMountedChargeRequest(owner.Rider, owner.Target, startingChild: true);
                var eligibility = EvaluateMountedChargeRequest(request, owner.Rider);
                if (eligibility.IsAllowed) { owner.WaitStarted = null; return true; }
                if (!eligibility.WaitForResume) owner.Ownership.Retire();
                else if (!owner.WaitStarted.HasValue) owner.WaitStarted = owner.LastWaitSample = Kingmaker.Game.Instance.TimeController.GameTime.TotalSeconds;
                return false;
            }
            if (!IsMountedChargeShell(command)) return true;
            return !disposed && !ChargeAdmissionFenced && settings.EnableMountedCharge && !ChargeNativeWorldLoading &&
                chargeOwner != null && chargeOwner.AdmittedTurnBased == TurnBased.Controllers.CombatController.IsInTurnBasedCombat() && ReferenceEquals(chargeOwner.Shell, command) &&
                !chargeOwner.Ownership.CleanupRequested && chargeOwner.Generation == relationship.MountedPairGeneration && IsCurrentChargePair(chargeOwner);
        }

        private bool IsCurrentChargePair(ChargeOwner owner) => owner?.PairOwner != null &&
            relationship.Ownership.Owns(owner.PairOwner) && owner.PairOwner.State == MountedPairOwnershipState.Active &&
            ReferenceEquals(relationship.Ownership.FindActive(owner.Rider), owner.PairOwner) &&
            ReferenceEquals(relationship.Ownership.FindActive(owner.Mount), owner.PairOwner);

        private bool OwnsChargeDelivery(AbilityExecutionContext context)
        {
            var owner = chargeOwner;
            if (owner != null) ObserveChargeProcess(owner.Shell);
            return owner != null && context != null && ReferenceEquals(owner.Context, context) &&
                !owner.Ownership.CleanupRequested && !ChargeAdmissionFenced && !ChargeNativeWorldLoading &&
                !owner.ProcessObservationPending && !owner.NativeActionFailed &&
                (owner.Shell == null || owner.Shell.Result != UnitCommand.ResultType.Interrupt) &&
                owner.Command == null && owner.Generation == relationship.MountedPairGeneration && IsCurrentChargePair(owner) &&
                ReferenceEquals(owner.Rider, relationship.Rider) && ReferenceEquals(owner.Mount, relationship.Mount);
        }

        private ChargeOwner CreateChargeOwner(UnitEntityData rider, UnitEntityData mount, UnitEntityData target,
            UnitCommands container, UnitCommands mountContainer, UnitUseAbility shell, long generation, int admissionFrame)
        {
            var owner = new ChargeOwner { Rider = rider, Mount = mount, Target = target,
                RiderCommands = container, MountCommands = mountContainer, Shell = shell,
                Generation = generation, AdmissionFrame = admissionFrame };
            owner.Ownership = new MountedChargeOwnership(owner, new[]
            {
                new MountedChargeCompensationStep("retire-command", () => owner.Command?.RequestChargeCleanup()),
                new MountedChargeCompensationStep("release-manual-target", () => ReleaseChargeManualTarget(owner)),
                new MountedChargeCompensationStep("abandon-scheduler", () =>
                {
                    MountedChargeAdmissionFault.FireCleanup("abandon-scheduler");
                    pairedCommandScheduler.AbandonRegistration(owner.Command, "charge ownership barrier");
                }),
                new MountedChargeCompensationStep("interrupt-command", () => InterruptExact(owner.Command)),
                new MountedChargeCompensationStep("dequeue-command", () => RemoveExact(owner.RiderCommands, owner.Command)),
                new MountedChargeCompensationStep("stop-carrier", () => owner.Command?.TryDrainChargeCarrier()),
                new MountedChargeCompensationStep("restore-lease", () => owner.Command?.TryDischargeChargeCleanupDebt()),
                new MountedChargeCompensationStep("interrupt-shell", () => InterruptExact(owner.Shell)),
                new MountedChargeCompensationStep("dequeue-shell", () => RemoveExact(owner.RiderCommands, owner.Shell)),
                new MountedChargeCompensationStep("observe-process", () => ObserveChargeProcesses(owner))
            }, new[]
            {
                new MountedChargePostcondition("command-terminal", () => owner.Command == null || owner.Command.IsFinished),
                new MountedChargePostcondition("manual-target-released", () => !owner.ManualTargetOwned),
                new MountedChargePostcondition("standard-slot-released", () => owner.Command == null || owner.RiderCommands.Standard != owner.Command),
                new MountedChargePostcondition("container-released", () => Absent(owner.RiderCommands, owner.Command)),
                new MountedChargePostcondition("scheduler-registration-absent", () => owner.Command == null || !pairedCommandScheduler.HasRegistration(owner.Command)),
                new MountedChargePostcondition("carrier-terminal-and-removed", () => owner.Command == null || owner.Command.ChargeCarrierDrained),
                new MountedChargePostcondition("lease-restored-or-absent", () => owner.Command == null || owner.Command.ChargeCleanupComplete),
                new MountedChargePostcondition("no-lease-cleanup-debt", () => owner.Command == null || string.IsNullOrEmpty(owner.Command.ChargeCleanupDebt)),
                new MountedChargePostcondition("shell-terminal", () => owner.Shell == null || owner.Shell.IsFinished),
                new MountedChargePostcondition("shell-container-released", () => Absent(owner.RiderCommands, owner.Shell)),
                // No native process cancel API exists. Retired delivery refuses and the process
                // must finish through its ordinary native tick; no manual coroutine advancement.
                new MountedChargePostcondition("execution-process-ended", () => ChargeProcessesEnded(owner))
            });
            return owner;
        }

        private void OwnChargeManualTarget(UnitEntityData rider, UnitEntityData target)
        {
            var owner = chargeOwner;
            if (owner == null || !ReferenceEquals(owner.Rider, rider) || !ReferenceEquals(owner.Target, target) ||
                owner.Ownership.CleanupRequested || owner.ManualTargetOwned)
                throw new InvalidOperationException("Charge manual target requires its exact live owner.");
            owner.ManualTargetState = rider.CombatState;
            owner.ManualTargetOwned = true; // retain custody before the native mutation
            owner.ManualTargetState.ManualTarget = target;
        }

        private static void ReleaseChargeManualTarget(ChargeOwner owner)
        {
            if (!owner.ManualTargetOwned) return;
            MountedChargeAdmissionFault.FireCleanup("release-manual-target");
            // A later independent input is not ours. Never restore a previous attack intent:
            // this one-shot charge must not restart ordinary native AI after cancellation.
            if (ReferenceEquals(owner.ManualTargetState.ManualTarget, owner.Target))
                owner.ManualTargetState.ManualTarget = null;
            if (ReferenceEquals(owner.ManualTargetState.ManualTarget, owner.Target))
                throw new InvalidOperationException("Charge manual target remains owned.");
            owner.ManualTargetOwned = false;
        }

        private static void InterruptExact(UnitCommand command)
        {
            if (command != null && !command.IsFinished)
            {
                MountedChargeAdmissionFault.FireCleanup(command is MountedPairAttackCommand ? "rider-interrupt" : "shell-interrupt");
                (command as MountedPairAttackCommand)?.RecordEndCause(MountedAttackEndCause.Cancelled, "charge cleanup");
                command.Interrupt(false);
            }
        }

        private static bool Absent(UnitCommands commands, UnitCommand command) => command == null ||
            commands != null && !commands.Contains(command) && !commands.Queue.Contains(command);

        private static void RemoveExact(UnitCommands commands, UnitCommand command)
        {
            if (command == null || commands == null) return;
            MountedChargeAdmissionFault.FireCleanup(command is MountedPairAttackCommand ? "rider-remove" : "shell-remove");
            // Pinned native InterruptAll(predicate) removes only matching raw/queued entries.
            // Unlike RemoveFinishedAndUpdateQueue it never promotes unrelated queued work.
            commands.InterruptAll(candidate => ReferenceEquals(candidate, command));
        }

        internal bool TryDrainChargeOwnership(string trigger)
        {
            var owner = chargeOwner;
            if (owner == null) return true;
            var complete = owner.Ownership.TryDrain(trigger);
            ChargeCleanupAttemptCount++;
            if (owner.AdmissionCompensation)
            {
                LastChargeCompensation = owner.Ownership.LastAttempt?.Describe();
                LastChargeCompensationComplete = complete;
                LastChargeCompensationCommandResident = !Absent(owner.RiderCommands, owner.Command);
                LastChargeCompensationLeaseRestored = owner.Command == null || owner.Command.ChargeLeaseRestored;
                LastChargeCompensationUnmet = owner.Ownership.LastAttempt == null ? "not-attempted" :
                    string.Join("|", owner.Ownership.LastAttempt.UnmetPostconditions);
                LastChargeCompensationActiveCommandCleared = complete;
            }
            TryLog(() => "Charge ownership barrier: generation=" + owner.Generation + ";trigger=" + trigger +
                ";committed=" + owner.Committed + ";shellStarted=" + owner.Shell?.IsStarted + ";shellResult=" + owner.Shell?.Result + ";" + owner.Ownership.LastAttempt?.Describe());
            if (!complete) return false;
            LastDrainedChargeOwnership = DescribeChargeOwner(owner);
            if (ReferenceEquals(activeCommand, owner.Command)) activeCommand = null;
            if (ReferenceEquals(finishedCommandPendingSweep, owner.Command)) finishedCommandPendingSweep = null;
            chargeOwner = null;
            try { ChargeOwnershipDrained?.Invoke(); }
            catch (Exception exception) { TryLogException("Charge drain observer", exception); }
            FinishDrainedCharge(owner, trigger);
            return true;
        }

        internal event Action ChargeOwnershipDrained;

        internal bool AcquireChargeSaveFence(object operation)
        {
            if (operation == null) throw new ArgumentNullException(nameof(operation));
            if (chargeAdmissionFence != null && !ReferenceEquals(chargeAdmissionFence, operation))
                throw new InvalidOperationException("Overlapping charge serialization fences.");
            chargeAdmissionFence = operation;
            return TryDrainChargeOwnership("save-before-enumeration") && !ChargeNativeBoundaryPending && TellRolledInitiative();
        }

        internal bool ContinueChargeSaveFence(object operation) => operation != null &&
            ReferenceEquals(chargeAdmissionFence, operation) && chargeOwner == null;

        internal void ReleaseChargeSaveFence(object operation)
        {
            if (ReferenceEquals(chargeAdmissionFence, operation)) chargeAdmissionFence = null;
        }

        internal void UpdateChargeCleanup()
        {
            if (ChargeSerializationBusy) return;
            ObserveHeldStart();
            ForgetOpeningTurn();
            var owner = chargeOwner;
            if (owner == null) { ResumeChargeNativeBoundaries(); return; }
            ObserveChargeProcess(owner.Shell);
            ExplainInterruptedOpening(owner);
            if (owner.Ownership.CleanupRequested || !settings.EnableMountedCharge || !settings.EnableUnsafeMovementExperiment ||
                owner.AdmittedTurnBased != TurnBased.Controllers.CombatController.IsInTurnBasedCombat() ||
                owner.Generation != relationship.MountedPairGeneration || owner.Rider != relationship.Rider || owner.Mount != relationship.Mount ||
                owner.Command != null && owner.Command.IsFinished ||
                owner.Command == null && owner.ProcessEnded != null && owner.ProcessEnded() ||
                owner.Command == null && owner.Shell != null && owner.Shell.Result == UnitCommand.ResultType.Interrupt ||
                // Native Run cleared its queue without ending the waiting attack. It can never start now.
                owner.Command != null && !owner.Command.IsStarted && Absent(owner.RiderCommands, owner.Command) ||
                owner.Command == null && owner.Process == null && Time.frameCount > owner.AdmissionFrame && Absent(owner.RiderCommands, owner.Shell))
                TryDrainChargeOwnership(MountedChargeFollowThroughPolicy.OrdinaryUpdate);
            ResumeChargeNativeBoundaries();
        }
    }
}
