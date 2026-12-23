using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // Chunk 6B increment 6B.2: the admission surface of the pair-owned Mounted Charge, kept in one removable
    // partial so the whole feature is one policy, one lease, one ability component and this file.
    //
    // The rider owns the native full-round Standard ability shell and therefore the cost; the mount owns the
    // forced path. The charge is admitted as an ordinary rider melee pair transaction carrying a charge lease,
    // which is why no new action kind, evaluator branch or admission path is introduced. The command is queued
    // first on the rider with IgnoreCooldown, exactly as the stock charge queues its attack, because the shell
    // has already paid and Commands.Run would interrupt the shell that is paying.
    internal sealed partial class MountedCombatController
    {
        internal const string MountedChargeDisabledReason = "Mounted Charge is not available.";

        // The exact reason the same shared decision gives for this target, for the native target refusal.
        internal string DescribeMountedChargeTargetRejection(UnitEntityData caster, UnitEntityData target) =>
            ChargeTargetReason(disposed ? null : EvaluateMountedChargeRequest(CaptureMountedChargeRequest(caster, target), caster));

        private static string ChargeTargetReason(MountedChargeAvailability result) =>
            result == null ? "Mounted combat services are not active." : result.IsAllowed ? "The target cannot be charged." : result.Reason;

        // The stock minimum charge distance, read from the mount because the mount is the mover, and from the
        // turn-based mode setting exactly as AbilityCustomCharge.GetMinRangeMeters reads it.
        internal float GetMountedChargeMinimumRange(UnitEntityData caster)
        {
            var mount = relationship.Mount;
            if (disposed || mount?.View == null || caster == null || caster != relationship.Rider)
            {
                return 0f;
            }

            return MountedChargeMinimumRange(mount, null);
        }

        private static float MountedChargeMinimumRange(UnitEntityData mount, UnitEntityData target)
        {
            var targetCorpulence = target?.View == null ? 0.5f : target.View.Corpulence;
            if (Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue)
            {
                return TurnController.MetersOfFiveFootStep + GameConsts.MinWeaponRange.Meters +
                    mount.View.Corpulence + targetCorpulence;
            }

            return 10.Feet().Meters + mount.View.Corpulence + targetCorpulence;
        }

        private static float MountedChargeMaximumRange(UnitEntityData mount)
        {
            return MountedChargeGeometry.MaximumRange(mount);
        }

        // The stock clearance check, read from the mount. The carried rider is never an obstacle to its own
        // mount, and the landing point is one rider weapon reach short of the target, as the stock check is.
        private bool MountedChargeLandingBlocked(UnitEntityData mount, UnitEntityData target)
        {
            return MountedChargeGeometry.LandingBlocked(mount, relationship.Rider, target);
        }

        // Delivery revalidation reaches this controller only from the Deliver of this mod's own charge
        // component, which the engine has already charged for. The fact is proven from the live execution
        // context rather than assumed from the call site: the executing ability must carry this mod's charge
        // component and its caster must be this pair's rider. Anything else is not a delivery of our shell.
        private bool DeliveringOwnChargeShell(AbilityExecutionContext context, UnitEntityData caster)
        {
            var blueprint = context == null || context.Ability == null ? null : context.Ability.Blueprint;
            return OwnsChargeDelivery(context) && blueprint != null && caster != null && caster == relationship.Rider &&
                context.Caster == caster && blueprint.GetComponent<MountedChargeAbilityLogic>() != null;
        }

        // What the shared decision called replaceable, ended from the shell's admission on: a running attack's next repath would
        // otherwise order the mount and read as a deliberate replacement of the charge. A brain proposal waits (AdmitChargeCommand).
        private void ReleaseReplaceablePairCommands()
        {
            ReleaseCarriedApproach("mounted charge admitted");
            var replaced = activeCommand;
            activeCommand = null;
            if (replaced != null && !replaced.IsFinished)
            {
                InterruptOwnedCommand(replaced, MountedAttackEndCause.Replaced, "mounted charge admitted");
            }
            relationship.Mount.Commands.InterruptAll(existing => true);
        }

        // Pre-initiative CanActInCombat is false by definition. Read ordinary actor state
        // and the active stock fact here, without querying availability recursively.
        private static bool OpeningPending(UnitEntityData rider, UnitEntityData mount) =>
            Game.Instance.CurrentMode == Kingmaker.GameModes.GameModeType.Pause ||
            rider.IsInCombat && !rider.CombatState.CanActInCombat || mount.IsInCombat && !mount.CombatState.CanActInCombat;

        private static bool OpeningExpired(ChargeOwner owner, double limit = 12d)
        {
            if (!owner.WaitStarted.HasValue) return false;
            var now = Game.Instance.TimeController.GameTime.TotalSeconds;
            var reversed = now < owner.LastWaitSample;
            owner.LastWaitSample = now;
            return reversed || !(now - owner.WaitStarted.Value < limit);
        }

        internal bool WaitForOpeningCharge(UnitEntityData caster, UnitEntityData target, AbilityExecutionContext context)
        {
            var owner = chargeOwner;
            if (owner?.Opening == null || caster != owner.Rider || target != owner.Target || !OwnsChargeDelivery(context))
                return false;
            if (owner.Opening.TurnBased) return WaitForOpeningTurn(owner);
            // Simulation time stands still in Pause. A broken transition cannot
            // hold the process forever or turn a timeout into another attempt.
            if (OpeningExpired(owner))
            {
                owner.Ownership.Retire();
                return false;
            }
            var request = CaptureMountedChargeRequest(caster, target, context);
            if (!MountedChargePolicy.Evaluate(request).WaitForInitiative)
            {
                owner.WaitStarted = null;
                return false;
            }
            if (!owner.WaitStarted.HasValue) owner.WaitStarted = owner.LastWaitSample = Game.Instance.TimeController.GameTime.TotalSeconds;
            return true;
        }

        // The paid order opens a turn-based battle. It asks native for the battle once, as every hostile ability does when it
        // reaches its target, then waits for the rider's turn in the surprise round. Nothing moves before that turn, so the mount rides on the
        // movement native granted it there. The ordinary turn-based rules decide the delivery.
        private bool WaitForOpeningTurn(ChargeOwner owner)
        {
            if (!owner.AdmittedTurnBased)
            {
                if (!HasLiveOpeningCharge(owner) || OpeningExpired(owner, MountedChargeOpening.BattleWait))
                    return LoseOpeningCharge(owner, MountedChargeOpening.NoBattle);
                if (!owner.Opening.Announced)
                {
                    owner.Opening.Announced = true;
                    AnnounceOpeningCharge(owner);
                }
            }
            else
            {
                var turn = ReadOpeningTurn(owner);
                if (turn == MountedChargeOpeningTurn.Ready)
                {
                    owner.WaitStarted = null;
                    BeginOpeningTurn(owner, Game.Instance.TurnBasedCombatController.CurrentTurn);
                    TryLog(() => "Mounted charge opening: the rider's opening turn; riderId=" + owner.Rider.UniqueId + ".");
                    return false;
                }
                // A companion's turn takes as long as the player likes. The surprise round itself bounds that wait.
                var current = Game.Instance.TurnBasedCombatController.CurrentTurn;
                if (current != null) owner.WaitStarted = null;
                if (turn == MountedChargeOpeningTurn.Lost || OpeningExpired(owner, MountedChargeOpening.TurnWait))
                    return LoseOpeningCharge(owner, MountedChargeOpening.NoOpeningTurn);
                var obstacle = MountedChargePolicy.OpeningObstacle(CaptureMountedChargeRequest(owner.Rider, owner.Target, startingChild: true),
                    current != null && current.Unit != owner.Rider);
                if (obstacle != null) return LoseOpeningCharge(owner, MountedChargeSafetyPolicy.PresentPublicReason(obstacle));
            }
            if (!owner.WaitStarted.HasValue) owner.WaitStarted = owner.LastWaitSample = Game.Instance.TimeController.GameTime.TotalSeconds;
            return true;
        }

        private bool LoseOpeningCharge(ChargeOwner owner, string message)
        {
            owner.Ownership.Retire();
            TryLog(() => "Mounted charge opening lost: " + message + " riderId=" + owner.Rider.UniqueId + "; joined=" + owner.AdmittedTurnBased + ".");
            WarnPlayer(message, MountedCombatRejectionCode.NotInCombat);
            return false;
        }

        private static bool TurnBasedSettingOn => Kingmaker.UI.SettingsUI.SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;

        private static MountedChargeOpeningTurn ReadOpeningTurn(ChargeOwner owner)
        {
            var controller = Game.Instance.TurnBasedCombatController;
            var turn = controller?.CurrentTurn;
            return MountedChargeOpening.DecideTurn(turn != null && turn.Unit == owner.Rider && turn.IsActing,
                controller != null && controller.IsSurprising(owner.Rider));
        }

        // The two notices OffensiveActionsController raises for a hostile ability at its target. The target's group learns of the
        // rider and native starts the battle, rolls initiative and chooses the turns itself.
        private void AnnounceOpeningCharge(ChargeOwner owner)
        {
            var rider = owner.Rider;
            var target = owner.Target;
            TryLog(() => "Mounted charge opening: turn-based battle asked for; riderId=" + rider.UniqueId + "; targetId=" + target.UniqueId + ".");
            Kingmaker.PubSubSystem.EventBus.RaiseEvent<Kingmaker.PubSubSystem.IUnitMakeOffensiveActionGlobalHandler>(
                handler => handler.HandleUnitMakeOffensiveAction(rider, target));
            Kingmaker.PubSubSystem.EventBus.RaiseEvent<Kingmaker.PubSubSystem.IUnitMakeOffensiveActionHandler>(rider,
                handler => handler.HandleUnitMakeOffensiveAction(target));
        }

        // The ordinary Charge keeps its ability command running until it has delivered. Native finds the opener, its opening turn
        // and its price by that command, so the paid shell of a turn-based opener does the same.
        internal bool HoldsOpeningShell => chargeOwner?.Opening?.TurnBased == true && chargeOwner.Shell?.IsFinished == false;

        private ChargeOwner openingTurnOwner;
        private TurnController openingTurn;
        private double openingTurnHeld;

        private void BeginOpeningTurn(ChargeOwner owner, TurnController turn)
        {
            openingTurnOwner = owner;
            openingTurn = turn;
            openingTurnHeld = 0d;
        }

        // Native ends the opening turn once its unit has been idle for a moment. The pair is not idle between the ride, the
        // rider's strike, the settling of the charge and the mount's strike. Asked once in every tick in which native would end
        // the turn. GameTime stands still during a turn, so the bound adds up the ticks themselves.
        internal bool HoldsOpeningTurn(TurnController turn)
        {
            if (turn == null || !ReferenceEquals(turn, openingTurn) || openingTurnHeld >= MountedChargeOpening.TurnHold ||
                !ReferenceEquals(chargeOwner, openingTurnOwner) && !ReferenceEquals(drainedCharge, openingTurnOwner) &&
                !(HasStockAttackIntent && IsChargeFollowThroughOrder)) return false;
            openingTurnHeld += Game.Instance.TimeController.GameDeltaTime;
            return true;
        }

        private static bool OpeningPairReady(UnitEntityData rider, UnitEntityData mount, bool delivering)
        {
            var game = Game.Instance;
            if (game?.Player == null || !delivering && game.Player.IsInCombat ||
                game.CurrentMode != Kingmaker.GameModes.GameModeType.Default && game.CurrentMode != Kingmaker.GameModes.GameModeType.Pause ||
                rider?.Descriptor?.State == null || mount?.Descriptor?.State == null || !delivering && mount.IsInCombat ||
                !rider.IsInState || !mount.IsInState || !rider.IsInGame || !mount.IsInGame ||
                !rider.Descriptor.State.IsConscious || !mount.Descriptor.State.IsConscious ||
                !rider.Descriptor.State.CanAct || !mount.Descriptor.State.CanAct ||
                rider.Descriptor.State.Prone.Active || mount.Descriptor.State.Prone.Active ||
                NativeActorCapability.Read(rider).CanNotAttack) return false;
            return rider.Descriptor.Abilities.Enumerable.Any(fact => fact.Active &&
                ReferenceEquals(fact.Data?.Caster?.Unit, rider) && MountedChargeSafetyService.IsExactNativeCharge(fact.Data));
        }

        private MountedChargeRequest CaptureMountedChargeRequest(UnitEntityData caster, UnitEntityData target,
            AbilityExecutionContext context = null, bool startingChild = false)
        {
            var rider = relationship.Rider;
            var mount = relationship.Mount;
            var turnBased = CombatController.IsInTurnBasedCombat();
            var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            var weapon = rider?.GetFirstWeapon();
            var targetState = target?.Descriptor?.State;
            var delivering = startingChild || DeliveringOwnChargeShell(context, caster);
            // Once a turn-based opener has its battle it is an ordinary turn-based charge.
            var openingDelivery = delivering && chargeOwner?.Opening != null && !chargeOwner.AdmittedTurnBased;
            var opening = rider != null && (!rider.IsInCombat || openingDelivery);
            var request = new MountedChargeRequest
            {
                FeatureEnabled = settings.EnableMountedCharge && settings.EnableUnsafeMovementExperiment,
                RelationshipMounted = relationship.State == RelationshipState.Mounted,
                ExactPair = rider != null && mount != null && caster == rider &&
                    target != null && target != rider && target != mount,
                RiderDirectlyControllable = rider != null && rider.IsDirectlyControllable,
                LifecycleBoundary = relationship.State == RelationshipState.Faulted || ChargeAdmissionFenced || ChargeNativeWorldLoading ||
                    chargeOwner?.Ownership.CleanupRequested == true,
                InCombat = rider != null && rider.IsInCombat,
                TurnBasedSetting = opening && TurnBasedSettingOn,
                PairSharesTurn = settings.EnablePairedActivation,
                // The order was given to the rider alone. What is selected afterwards is native's to judge.
                SeveralUnitsSelected = chargeOwner == null && SelectionManager.Instance?.SelectedUnits.Count > 1,
                OpeningDelivery = openingDelivery,
                OpeningInitiativePending = openingDelivery && OpeningPending(rider, mount),
                OpeningReady = opening && (!delivering || openingDelivery && HasLiveOpeningCharge(chargeOwner) &&
                    chargeOwner.Opening.Matches(Game.Instance?.Player, chargeOwner.Shell)) &&
                    OpeningPairReady(rider, mount, openingDelivery),
                Surprising = turnBased && rider != null && rider.IsSurprising(),
                TurnBased = turnBased,
                RiderTurn = turn != null && turn.Unit == rider,
                TurnActingOrPreparing = turn != null &&
                    (turn.Status == TurnController.TurnStatus.Preparing || turn.IsActing),
                TurnActing = turn != null && turn.IsActing,
                TurnTimeMoved = turn == null ? 0f : turn.TimeMoved,
                RiderCanActInCombat = rider != null && rider.CombatState.CanActInCombat && rider.IsAbleToAct(),
                RiderStandardCooldown = rider == null ? 0f : rider.CombatState.Cooldown.StandardAction,
                RiderMoveCooldown = rider == null ? 0f : rider.CombatState.Cooldown.MoveAction,
                WeaponPresent = weapon != null,
                WeaponIsRanged = weapon?.Blueprint != null && weapon.Blueprint.IsRanged,
                TargetValid = target != null && target.IsInState && targetState != null &&
                    targetState.IsConscious && !targetState.IsFinallyDead,
                TargetVisible = target != null && target.IsVisibleForPlayer,
                TargetHostile = rider != null && target != null && rider.IsEnemy(target),
                TargetAttackable = rider != null && target != null && rider.CanAttack(target),
                // Like the stock charge, a new charge replaces the pair's ordinary attack or move. The native brain has one running
                // most of the time in real-time combat. A door, a running charge or a mount's swing already released cannot be replaced.
                AlreadyActiveCommand = HasActiveDoorInteraction || pendingDoorSettlement?.RecoveryMove != null || !startingChild && context == null && chargeOwner?.Command != null ||
                    chargeOwner != null && context != null && !OwnsChargeDelivery(context),
                MountCommandsIdle = mount?.Commands != null && mount.Commands.Raw.All(command => command == null || command.IsInterruptible),
                DeliveringOwnShell = delivering,
                MountCanMove = mount?.Descriptor?.State != null && mount.Descriptor.State.CanMove,
                MountAddressable = !turnBased || unifiedTurn.CanAddressActor(mount, turn),
                MountHasMoved = mount != null && (mount.CombatState.Cooldown.MoveAction > 0.001f ||
                    unifiedTurn.PartnerContext != null && unifiedTurn.PartnerContext.TimeMoved > 0f),
                MountStandardSpent = mount != null && mount.CombatState.Cooldown.StandardAction > 0.001f
            };

            if (mount?.View != null && target?.View != null)
            {
                var endpoint = ObstacleAnalyzer.TraceAlongNavmesh(mount.Position, target.Position);
                request.Distance = (target.Position - mount.Position).magnitude;
                request.MinimumRange = MountedChargeMinimumRange(mount, target);
                request.MaximumRange = MountedChargeMaximumRange(mount);
                request.StraightRoute = endpoint == target.Position &&
                    MountedChargeGeometry.FootprintClear(mount, rider, target);
                request.TargetAlreadyInReach = MountedChargeGeometry.WithinRiderReach(mount, rider, target);
                request.MountAvoidanceDisabled = mount.View.MovementAgent != null && mount.View.MovementAgent.AvoidanceDisabled;
                request.LandingBlocked = MountedChargeLandingBlocked(mount, target);
            }
            else
            {
                request.StraightRoute = false;
            }

            return request;
        }

        // Availability has no target, so the geometry checks are deferred to targeting. Nothing is written.
        internal NativeMountedControlAvailability EvaluateMountedCharge(UnitEntityData caster)
        {
            if (disposed)
            {
                return new NativeMountedControlAvailability(false, false, "Mounted combat services are not active.");
            }

            if (!settings.EnableMountedCharge)
            {
                return new NativeMountedControlAvailability(false, false, MountedChargeDisabledReason);
            }

            var request = CaptureMountedChargeRequest(caster, null);
            request.TargetValid = true;
            request.TargetVisible = true;
            request.TargetHostile = true;
            request.TargetAttackable = true;
            request.ExactPair = relationship.Rider != null && relationship.Mount != null && caster == relationship.Rider;
            request.Distance = request.MinimumRange;
            request.StraightRoute = true;
            request.LandingBlocked = false;
            request.TargetAlreadyInReach = false;
            var availability = EvaluateMountedChargeRequest(request, caster);
            ObserveChargeAvailability(caster, request, availability);
            return new NativeMountedControlAvailability(true, availability.IsAllowed, availability.Reason);
        }

        internal bool CanMountedChargeTarget(UnitEntityData caster, UnitEntityData target)
        {
            if (disposed || target == null)
            {
                return false;
            }

            return EvaluateMountedChargeRequest(CaptureMountedChargeRequest(caster, target), caster).IsAllowed;
        }

        internal MountedChargeAvailability ObserveMountedChargeTarget(UnitEntityData caster, UnitEntityData target) =>
            EvaluateMountedChargeRequest(CaptureMountedChargeRequest(caster, target), caster);

        private static MountedChargeAvailability EvaluateMountedChargeRequest(MountedChargeRequest request, UnitEntityData caster)
        {
            var result = MountedChargePolicy.Evaluate(request);
            if (!result.IsAllowed) return result;
            var reason = MountedChargeLease.BuffAvailabilityReason(caster);
            return reason == null ? result : new MountedChargeAvailability(false, reason, MountedCombatRejectionCode.LifecycleBoundary);
        }

        internal string LastMountedChargeRefusal { get; private set; }

        internal int MountedChargeAdmittedCount { get; private set; }

        internal int MountedChargeRefusedCount { get; private set; }

        // The last admitted charge transaction, kept so a diagnostic observer can read its lease facts.
        internal MountedPairAttackCommand LastMountedChargeCommand { get; private set; }

        // Delivery from the rider's native full-round ability shell. The shell has already spent the rider's
        // action through Spell.Spend, so the pair transaction is queued first with IgnoreCooldown rather than
        // run, which is exactly what AbilityCustomCharge does with its own attack.
        internal MountedCombatClickResult TryExecuteMountedCharge(UnitEntityData caster, UnitEntityData target,
            AbilityExecutionContext context)
        {
            if (disposed)
            {
                return MountedCombatClickResult.NotHandled;
            }

            if (!OwnsChargeDelivery(context) || !ReferenceEquals(target, chargeOwner.Target) ||
                !ReferenceEquals(caster, chargeOwner.Rider))
                return RefuseMountedCharge("Mounted Charge has no live exact native shell ownership.",
                    MountedCombatRejectionCode.CommandAdmissionFailure);

            var request = CaptureMountedChargeRequest(caster, target, context);
            var availability = EvaluateMountedChargeRequest(request, caster);
            logger.Info("Mounted charge delivery observed: casterId=" + (caster?.UniqueId ?? "<none>") +
                "; targetId=" + (target?.UniqueId ?? "<none>") +
                "; " + DescribeChargeRequest(request) +
                "; allowed=" + availability.IsAllowed + "; reason=" + availability.Reason);
            if (!availability.IsAllowed)
            {
                // The lane was clear at the click and may not be any more once the battle has begun.
                if (chargeOwner.Opening?.TurnBased == true)
                    WarnPlayer(MountedChargeSafetyPolicy.PresentPublicReason(availability.Reason), availability.RejectionCode ?? MountedCombatRejectionCode.WrongActionState);
                return RefuseMountedCharge(availability.Reason, availability.RejectionCode ?? MountedCombatRejectionCode.WrongActionState);
            }

            if (HasStockAttackIntent)
            {
                ClearStockAttackIntent("mounted charge replaced stock attack intent", true);
                ClearObservedStockRequest();
            }

            NativeSingleAttackWeaponSelection mountPrimary = null;
            MountedPairAttackCommand command = null;
            var queuedOnRider = false;
            // The exact owner this admission queues onto, captured before the queue call so a later
            // lifecycle change cannot make compensation resolve the wrong actor.
            UnitEntityData queuedRider = null;
            UnitCommands queuedContainer = null;
            try
            {
                ReleaseReplaceablePairCommands();
                CaptureContext(MountedCombatActionKind.RiderMelee, target, out mountPrimary, false, false);
                command = new MountedPairAttackCommand(
                    relationship,
                    relationship.Rider,
                    relationship.Mount,
                    target,
                    MountedCombatActionKind.RiderMelee,
                    mountPrimary,
                    horsePrimaryAttackAnimation,
                    logger,
                    HandleCommandTerminal,
                    true,
                    // Only the rider's own native Pounce can lift the single attack; the engine decides from the rider alone.
                    !relationship.Rider.Descriptor.State.Features.Pounce,
                    true);
                command.NativePartnerMovement = settings.EnablePairedActivation;
                chargeOwner.Command = command;
                // The enclosing full-round shell owns the cost; the queued transaction must not be refused for
                // the action the shell has already spent, and must never be given an action of its own.
                command.IgnoreCooldown();
                var schedulerRequired = pairedCommandScheduler.RequiresLease(MountedCombatActionKind.RiderMelee);
                string schedulerReason;
                if (schedulerRequired && !pairedCommandScheduler.TryRegister(command, out schedulerReason))
                {
                    return RefuseMountedCharge(
                        "Mounted pair scheduler rejected the charge registration: " + schedulerReason + ".",
                        MountedCombatRejectionCode.CommandAdmissionFailure);
                }

                CancelPendingDoorSettlement("mounted charge admitted");
                activeCommand = command;
                unifiedTurn.RememberPairedMovementInput();
                LastOutcome = null;
                var rider = relationship.Rider;
                queuedRider = rider;
                queuedContainer = rider.Commands;
                queuedContainer.AddToQueueFirst(command);
                queuedOnRider = true;
                // The one diagnostics-only seam, for proving compensation from exactly here. Null in
                // production; an armed hook can only throw, which drives the refusal path below.
                MountedChargeAdmissionFault.FireAfterQueue();
                if (command.Executor != rider || command.IsFinished ||
                    (!rider.Commands.Contains(command) && !rider.Commands.Queue.Contains(command)))
                {
                    CompensateMountedChargeAdmission(command, queuedRider, queuedContainer,
                        "native charge queue admission failed");
                    return RefuseMountedCharge(
                        "Mounted charge failed to enter the rider command queue.",
                        MountedCombatRejectionCode.CommandAdmissionFailure);
                }

                if (schedulerRequired && !pairedCommandScheduler.ConfirmAdmission(command, out schedulerReason))
                {
                    CompensateMountedChargeAdmission(command, queuedRider, queuedContainer,
                        "mounted pair scheduler rejected the charge admission: " + schedulerReason);
                    return RefuseMountedCharge(
                        "Mounted pair scheduler rejected the charge admission: " + schedulerReason + ".",
                        MountedCombatRejectionCode.CommandAdmissionFailure);
                }

                OwnChargeManualTarget(rider, target);
                ArmCavalierStrike(command);
                LastMountedChargeCommand = command;
                var order = BeginChargeRecord(command, rider, relationship.Mount, target);
                MountedChargeAdmittedCount++;
                LastMountedChargeRefusal = null;
                LastRejectionCodes = new MountedCombatRejectionCode[0];
                LastFeedback = "Mounted charge accepted: the " + MountDisplayName + " carries the charge.";
                logger.Info("Mounted charge accepted: riderId=" + rider.UniqueId +
                    "; targetId=" + target.UniqueId + "; queuedFirst=true; ignoreCooldown=true" + order + ".");
                return MountedCombatClickResult.HandledAccepted;
            }
            catch (Exception exception)
            {
                TryLogException("Mounted charge admission", exception);
                if (command != null)
                {
                    // Whether or not the queue admission completed, every owner the attempt may have
                    // acquired is resolved here before the field is cleared.
                    // The captured owner, not relationship.Rider: the lifecycle may have changed since.
                    CompensateMountedChargeAdmission(command, queuedRider, queuedContainer,
                        "mounted charge admission threw " + exception.GetType().Name +
                        (queuedOnRider ? " after queue admission" : " before queue admission"));
                }
                else
                {
                    activeCommand = null;
                }

                return RefuseMountedCharge(
                    "Mounted charge admission failed: " + exception.GetType().Name + ".",
                    MountedCombatRejectionCode.CommandAdmissionFailure);
            }
        }

        // One helper for every charge failure after the command entered the rider queue. Each step resolves
        // a different native owner and every step runs even if an earlier one fails, because skipping one
        // strands it. activeCommand is cleared only as the final step, so native ownership is always
        // resolved first. Nothing is refunded: no cooldown, resource, preparation or turn is written here,
        // so a native shell cost that was already committed stands exactly as the engine took it.
        private MountedChargeCompensation CompensateMountedChargeAdmission(
            MountedPairAttackCommand command, UnitEntityData rider, UnitCommands container, string reason)
        {
            if (chargeOwner == null || !ReferenceEquals(chargeOwner.Command, command))
                throw new InvalidOperationException("Charge admission lost its exact durable owner.");
            ChargeCompensationCount++;
            chargeOwner.AdmissionCompensation = true;
            var owner = chargeOwner;
            TryDrainChargeOwnership(reason);
            return owner.Ownership.LastAttempt;
        }
        // Retained when compensation could not prove every owner resolved. Something must keep pointing
        // at native state that was left behind, and a later attempt can discharge it.
        internal bool HasFaultedChargeCleanupOwner => chargeOwner != null && chargeOwner.Ownership.CleanupRequested;

        internal string LastChargeCompensationUnmet { get; private set; }

        internal int ChargeCompensationCount { get; private set; }

        internal string LastChargeCompensation { get; private set; }

        internal bool LastChargeCompensationComplete { get; private set; }

        internal bool LastChargeCompensationCommandResident { get; private set; }

        internal bool LastChargeCompensationLeaseRestored { get; private set; }

        internal bool LastChargeCompensationActiveCommandCleared { get; private set; }

        private MountedCombatClickResult RefuseMountedCharge(string reason, MountedCombatRejectionCode code)
        {
            MountedChargeRefusedCount++;
            LastMountedChargeRefusal = reason;
            LastFeedback = reason;
            LastRejectionCodes = new[] { code };
            logger.Info("Rejected mounted charge: code=" + code + "; reason=" + reason);
            return MountedCombatClickResult.HandledRejected;
        }
    }
}
