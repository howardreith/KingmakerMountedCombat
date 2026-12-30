using System;
using System.Linq;
using System.Globalization;
using Kingmaker;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.EntitySystem.Entities;
using KingmakerMountedCombat.Domain;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // The mount's attack command at the end of a Mounted Charge, and the order identity every accepted pair command logs.
    //
    // The mount strikes when the rider does: its own native command starts with the rider's strike and spends the mount's own
    // Standard. What follows is the way out when it cannot strike at that moment (still recovering, or the rider's blow felled the
    // target first): the mount then gets its attack afterwards.
    //
    // A charge used to end with the rider's strike: admitting it retired the pair's ordinary order and queued the rider's
    // command alone, so nothing was left to give the mount its attack. The drained charge now hands on an ordinary pair
    // order whose rider has struck and whose mount is owed its attack: exactly the state MountedOrderHandoffLedger keeps
    // for an order carried past a fallen target. That order dispatches only the mount, only from where it stands, spends
    // the mount's own native Standard once and then completes. Nothing here grants, clears or refunds an action.
    internal sealed partial class MountedCombatController
    {
        private long orderSequence;
        private long intentOrderGeneration = -1;
        private long intentOrderId;
        private long chargeFollowThroughGeneration = -1;
        private UnitEntityData chargeFollowThroughTarget;
        private ChargeRecord chargeRecord;

        private sealed class ChargeRecord
        {
            internal long OrderId;
            internal MountedPairAttackCommand Command, MountCommand, LateCommand;
            internal UnitEntityData Rider, Mount, Target;
            internal bool TurnBased, Restricted, Terminal, Cancelled, Issued;
            internal string RiderStrike = "none", MountStrike;
            // What ended the charge while the mount's own strike still ran. The summary waits for that strike.
            internal string EndedBy;
            internal long Generation = -1;
            internal double Began;
        }

        // One id per order: every command one ordinary order issues carries its generation's id; a charge and the mount's
        // attack after it share the charge's.
        private long IntentOrderId()
        {
            if (intentOrderGeneration != stockIntent.Generation) BindIntentOrder(++orderSequence);
            return intentOrderId;
        }

        private void BindIntentOrder(long orderId)
        {
            intentOrderGeneration = stockIntent.Generation;
            intentOrderId = orderId;
        }

        private bool IsChargeFollowThroughOrder => HasStockAttackIntent && chargeFollowThroughGeneration == stockIntent.Generation;

        // The late strike of the order that follows a charge is still the charge's own, once and against the enemy it charged.
        private UnitEntityData LateChargeTarget(MountedCombatActionKind action, UnitEntityData target) =>
            IsChargeFollowThroughOrder && action == MountedCombatActionKind.MountPrimaryNatural && target == chargeFollowThroughTarget &&
            chargeRecord != null && (chargeRecord.MountStrike == null || chargeRecord.MountStrike == NotDelivered) ? target : null;

        // The enemy the mount's own strike of the charge under way is owed against: beside the rider's strike, or after it.
        private UnitEntityData ChargedByMount(UnitEntityData target) =>
            chargeOwner != null && ReferenceEquals(chargeOwner.Target, target) ? target : LateChargeTarget(MountedCombatActionKind.MountPrimaryNatural, target);

        private string DescribeOrder(bool ordinaryIntent, FirstTickProposal provisional)
        {
            var origin = MountedOrderOrigin.PlayerClick;
            long orderId;
            if (ordinaryIntent)
            {
                orderId = IntentOrderId();
                var charge = IsChargeFollowThroughOrder;
                origin = MountedOrderOriginPolicy.Resolve(stockIntent.Automatic,
                    orderHandoff.Carried(stockIntent.Generation) && !(charge && stockIntentTarget == chargeFollowThroughTarget),
                    charge, stockIntent.HasDispatched);
            }
            else
            {
                orderId = ++orderSequence;
                if (provisional != null) provisional.OrderId = orderId;
            }
            return "; origin=" + MountedOrderOriginPolicy.Text(origin) + "; orderId=" + orderId + "; frame=" + Time.frameCount;
        }

        private string BeginChargeRecord(MountedPairAttackCommand command, UnitEntityData rider, UnitEntityData mount, UnitEntityData target)
        {
            FlushChargeRecord("replaced by a new charge");
            chargeRecord = new ChargeRecord
            {
                OrderId = ++orderSequence, Command = command, Rider = rider, Mount = mount, Target = target,
                TurnBased = CombatController.IsInTurnBasedCombat(), Restricted = rider.IsMoveActionRestricted()
            };
            return "; origin=" + MountedOrderOriginPolicy.Text(MountedOrderOrigin.PlayerClick) + "; orderId=" + chargeRecord.OrderId +
                "; frame=" + Time.frameCount;
        }

        // Every attack terminal passes here: the charge's own strike, and the strike of the order that follows it.
        private void ObserveChargeStrike(MountedPairAttackCommand command, bool orderOwned, MountedAttackEndCause cause)
        {
            var record = chargeRecord;
            if (record == null) return;
            var strike = DescribeStrike(command);
            if (ReferenceEquals(record.Command, command))
            {
                record.Terminal = true;
                record.RiderStrike = strike;
                // A command that replaced the finished strike is judged at the hand-over: only a player's newer order counts.
                record.Cancelled = cause == MountedAttackEndCause.Cancelled || cause == MountedAttackEndCause.Fault;
            }
            else if (ReferenceEquals(record.MountCommand, command))
            {
                record.MountStrike = strike;
            }
            else if (orderOwned && record.Generation == stockIntent.Generation && command.Action == MountedCombatActionKind.MountPrimaryNatural)
            {
                record.MountStrike = strike;
                record.LateCommand = command;
            }
        }

        private static string DescribeStrike(MountedPairAttackCommand command) => !command.StrikeReleased ? NotDelivered
            : command.LastAttackRule?.AttackRoll == null ? "delivered" : command.LastAttackRule.AttackRoll.IsHit ? "hit" : "miss";

        private const string NotDelivered = "not-delivered";

        // The mount's strike beside the rider's charge strike, while it is live. The rider's stays the pair's active command.
        private MountedPairAttackCommand chargeMountStrike;
        internal MountedPairAttackCommand ChargeMountStrike => chargeMountStrike;

        // From the start of the rider's strike, at the end of the ride.
        private void StrikeWithRider(ChargeOwner owner)
        {
            var record = chargeRecord;
            if (owner == null || !ReferenceEquals(chargeOwner, owner) || record == null || record.MountCommand != null ||
                !ReferenceEquals(record.Command, owner.Command)) return;
            NativeSingleAttackWeaponSelection primary;
            var obstacle = JointStrikeObstacle(owner, out primary);
            if (obstacle != null)
            {
                TryLog(() => "Mounted charge: the mount does not strike with the rider: orderId=" + record.OrderId + "; reason=" + obstacle + ".");
                return;
            }
            var mount = owner.Mount;
            var strike = new MountedPairAttackCommand(relationship, owner.Rider, mount, owner.Target, MountedCombatActionKind.MountPrimaryNatural,
                primary, horsePrimaryAttackAnimation, logger, HandleChargeMountStrikeTerminal, false, true);
            strike.NativePartnerMovement = settings.EnablePairedActivation;
            strike.MountChargeTarget = owner.Target;
            // As for the later follow-through, StartNativeAttack checks Pounce after primary weapon admission.
            // The mount keeps no target of its own from this command.
            strike.DeferManualTargetWrite(true);
            var early = !CombatController.IsInTurnBasedCombat() && mount.IsInCombat && !mount.CombatState.CanActInCombat;
            if (early)
            {
                // The mount's initiative does not hold this strike back, as it does not hold the rider's. Native asks for the exemption
                // again when the strike lands and would then not charge the mount's action, so it ends as soon as the strike has started.
                strike.ChargeStrikeStarted = () => strike.IgnoreCooldown(TimeSpan.Zero);
                strike.IgnoreCooldown(TimeSpan.MaxValue);
            }
            record.MountCommand = chargeMountStrike = strike;
            try { mount.Commands.Run(strike); }
            catch (Exception exception) { TryLogException("Mounted charge joint strike", exception); }
            if (strike.IsFinished || ReferenceEquals(mount.Commands.Standard, strike))
            {
                TryLog(() => "Mounted charge: the mount strikes with the rider: orderId=" + record.OrderId + "; mountId=" + mount.UniqueId +
                    "; targetId=" + owner.Target.UniqueId + "; beforeInitiative=" + early + "; frame=" + Time.frameCount + ".");
                return;
            }
            // Never in its slot, so its own end reports it to nobody: the attack after the rider's strike remains.
            chargeMountStrike = null;
            record.MountCommand = null;
            mount.Commands.InterruptAll(command => ReferenceEquals(command, strike));
            TryLog(() => "Mounted charge: the mount's strike was not admitted: orderId=" + record.OrderId + ".");
        }

        // Null: the mount can strike now, beside the rider. The ordinary order's own checks, asked while the charge is the pair's live command.
        private string JointStrikeObstacle(ChargeOwner owner, out NativeSingleAttackWeaponSelection primary)
        {
            primary = null;
            var mount = owner.Mount;
            if (pairedCommandScheduler.RequiresLease(MountedCombatActionKind.MountPrimaryNatural)) return "the pair acts one after the other";
            if (!mount.Commands.Empty || mount.Commands.Queue.Count != 0) return "the mount has another command";
            var context = CaptureContext(MountedCombatActionKind.MountPrimaryNatural, owner.Target, out primary, false, true);
            context.TransactionIdle = !HasFaultedChargeCleanupOwner;
            var availability = MountedCombatActionEvaluator.Evaluate(context);
            if (!availability.IsAllowed) return availability.Feedback;
            if (CombatController.IsInTurnBasedCombat() && !unifiedTurn.CanAddressActor(mount, Game.Instance?.TurnBasedCombatController?.CurrentTurn))
                return "the mount cannot act on this turn";
            return FollowThroughStrikeAdmissibleNow(owner.Target) ? null : "the mount's strike is not possible from here: " + lastPlannedStrikeAdmission;
        }

        private void HandleChargeMountStrikeTerminal(MountedPairAttackCommand command, MountedPairAttackOutcome outcome)
        {
            if (ReferenceEquals(chargeMountStrike, command)) chargeMountStrike = null;
            TryContain("Charge strike record", () => ObserveChargeStrike(command, false, outcome.EndCause));
            TryLog(() => "Mounted charge: the mount's strike ended: strike=" + DescribeStrike(command) + "; result=" + outcome.Result +
                "; attacks=" + outcome.NativeCompletedAttackCount + "/" + outcome.NativePlannedAttackCount + "; fullAttack=" + outcome.NativeFullAttack +
                "; cause=" + outcome.EndCause + "; reason=" + (outcome.TerminalReason ?? "<none>") + "; frame=" + Time.frameCount + ".");
            var record = chargeRecord;
            if (record?.EndedBy != null && ReferenceEquals(record.MountCommand, command)) FlushChargeRecord(command.StrikeReleased ? null : record.EndedBy);
        }

        // Stop, dismount and every other hard boundary end it. A new order leaves a strike that has already landed to native.
        private void EndChargeMountStrike(string reason, bool ordinaryRetarget)
        {
            var strike = chargeMountStrike;
            if (strike == null || strike.IsFinished || ordinaryRetarget && strike.StrikeReleased) return;
            InterruptOwnedCommand(strike, MountedAttackEndCause.Cancelled, reason);
        }

        // Wait for the last planned blow, including the claws after the bite, before pushing the target out of reach.
        private Action pendingChargePush;

        private bool AfterMountStrike(ChargeOwner owner, Action push)
        {
            var strike = chargeMountStrike;
            if (strike == null || !strike.IsStarted || strike.IsFinished || strike.AttackPlanExhausted) return false;
            pendingChargePush = () => { if (!disposed && relationship.State == RelationshipState.Mounted && IsCurrentChargePair(owner)) push(); };
            return true;
        }

        private void SettleChargePush()
        {
            var push = pendingChargePush;
            var strike = chargeMountStrike;
            if (push == null || strike != null && !strike.IsFinished && !strike.AttackPlanExhausted) return;
            pendingChargePush = null;
            TryContain("Charge bull rush", push);
        }

        private ChargeOwner drainedCharge;
        private string drainedChargeTrigger;

        // Called once by the drain that settled the charge's ownership. A drain can run inside another order's admission,
        // a save or a cancellation, so nothing is begun here: the next pair update hands the order over, or drops it.
        private void FinishDrainedCharge(ChargeOwner owner, string trigger)
        {
            if (chargeRecord == null || owner.Command == null || !ReferenceEquals(chargeRecord.Command, owner.Command)) return;
            var endedBy = disposed ? "disposal" : MountedChargeFollowThroughPolicy.EndedBy(trigger);
            if (endedBy != null)
            {
                if (chargeMountStrike != null && !chargeMountStrike.IsStarted) EndChargeMountStrike(endedBy, false);
                if (chargeMountStrike != null && !chargeMountStrike.IsFinished) chargeRecord.EndedBy = "ended by " + endedBy;
                else FlushChargeRecord("ended by " + endedBy);
                return;
            }
            drainedCharge = owner;
            drainedChargeTrigger = trigger;
        }

        // Stop, a new order or a boundary between the drain and the hand-over.
        private void AbandonDrainedCharge(string reason)
        {
            if (drainedCharge == null) return;
            drainedCharge = null;
            FlushChargeRecord("ended by " + reason);
        }

        // From the pair update, before its ordinary order drive, which then dispatches the mount in the same update.
        private void HandOverDrainedCharge()
        {
            var owner = drainedCharge;
            if (owner == null) return;
            if (chargeMountStrike != null && !chargeMountStrike.IsFinished)
            {
                if (chargeMountStrike.IsStarted) return;
                // The rider is done and the mount could not even begin: it strikes afterwards, within that order's own time limit.
                EndChargeMountStrike("the rider's strike is over", false);
            }
            drainedCharge = null;
            var record = chargeRecord;
            if (record == null || !ReferenceEquals(record.Command, owner.Command)) return;
            if (record.MountStrike != null && record.MountStrike != NotDelivered) { FlushChargeRecord(null); return; }
            record.MountStrike = null;
            try
            {
                var reason = SkipChargeFollowThrough(owner, record, drainedChargeTrigger);
                if (reason != null)
                {
                    // The order begun for the mount could not go on.
                    if (IsChargeFollowThroughOrder) ClearStockAttackIntent("charge follow-through: " + reason, false);
                    FlushChargeRecord(reason);
                    // To the player this one skip looks like a mount that forgot to attack.
                    if (reason == MountedChargeFollowThroughPolicy.OutOfMountReach)
                        WarnPlayer(MountedChargeFollowThroughPolicy.OutOfMountReachFeedback(MountDisplayName), MountedCombatRejectionCode.OutsideSupportedRange);
                }
            }
            catch (Exception exception)
            {
                TryLogException("Mounted charge follow-through", exception);
                if (IsChargeFollowThroughOrder) ClearStockAttackIntent("charge follow-through fault", true);
                FlushChargeRecord("fault " + exception.GetType().Name);
            }
        }

        // Null: the order is begun and its mount may strike.
        private string SkipChargeFollowThrough(ChargeOwner owner, ChargeRecord record, string trigger)
        {
            var rider = relationship.Rider;
            var mount = relationship.Mount;
            var target = owner.Target;
            var turnBased = CombatController.IsInTurnBasedCombat();
            var turn = turnBased ? Game.Instance?.TurnBasedCombatController?.CurrentTurn : null;
            var skip = MountedChargeFollowThroughPolicy.SkipReason(new MountedChargeFollowThroughFacts
            {
                RiderStrikeDelivered = record.Terminal && owner.Command.StrikeReleased,
                ChargeCancelled = record.Cancelled || owner.AdmissionCompensation,
                EndedBy = MountedChargeFollowThroughPolicy.EndedBy(trigger),
                NewerOrder = MountedChargeFollowThroughPolicy.IsNewerOrder(trigger) || HasHeldChargeOrder || HasStockAttackIntent || HasActiveCommand ||
                    PendingReplacement || Interactions.HasLiveApproach || HasActiveGroundMovement || HasRiderPlayerOperation(relationship.Rider, relationship.Mount, true),
                MountReactionWaits = mount?.Commands?.Queue.Any(command => command is UnitAttackOfOpportunity) == true,
                SamePair = relationship.State == RelationshipState.Mounted && rider != null && mount != null && rider == owner.Rider &&
                    mount == owner.Mount && owner.Generation == relationship.MountedPairGeneration,
                SameCombatMode = turnBased == owner.AdmittedTurnBased,
                RiderTurnLive = !turnBased || turn != null && turn.Unit == rider && turn.IsActing,
                MountSharesTurn = !turnBased || settings.EnablePairedActivation || settings.UseLegacyUnifiedTurn
            });
            if (skip != null) return skip;
            record.Began = Game.Instance.TimeController.GameTime.TotalSeconds;
            skip = BeginChargeFollowThrough(rider, mount, target, turn, turnBased, record.OrderId);
            record.Generation = stockIntent.Generation;
            record.Issued = skip == null;
            return skip;
        }

        // Begins the order whose rider has struck and whose mount is owed one attack on the charged enemy, or on the enemy the
        // ordinary carry picks when the charged one fell. Returns why the mount has none; the caller then retires the order.
        private string BeginChargeFollowThrough(UnitEntityData rider, UnitEntityData mount, UnitEntityData target, TurnController turn, bool turnBased, long orderId)
        {
            stockIntent.Begin(target, turn, false, IsPairInCombat(), rider, mount, rider.GetFirstWeapon(), mount.GetFirstWeapon(),
                (int)MountedCombatActionKind.RiderMelee);
            var generation = stockIntent.Generation;
            retainedOrder.Begin(generation, false, true);
            BindIntentOrder(orderId);
            chargeFollowThroughGeneration = generation;
            chargeFollowThroughTarget = target;
            orderHandoff.ObserveStrike(generation, false);
            ObserveIntent("begin", rider, "charge follow-through");

            var state = target?.Descriptor?.State;
            if (target == null || !target.IsInState || state == null ||
                !UnifiedMountedStockAttackPolicy.TargetLifeAdmits(state.IsConscious, state.IsDead, state.IsFinallyDead, false))
            {
                // As for an ordinary pair order: the partner's attack is carried to an enemy the mount already reaches.
                return TryCarryOrderPastFallenTarget(turnBased) ? null : "the target fell and the mount reaches no other enemy";
            }
            // Turn-based, the mount's own admission is final now; in real time a mount still recovering strikes when ready.
            var admission = turnBased ? EvaluateStockActor(MountedCombatActionKind.MountPrimaryNatural, target) : null;
            if (admission != null && !admission.IsAllowed) return "mount: " + admission.Feedback;
            if (turnBased && !unifiedTurn.CanAddressActor(mount, turn)) return "the mount cannot act on this turn";
            if (!FollowThroughStrikeAdmissibleNow(target))
                return lastPlannedStrikeAdmission == MountedPairNativeAdmissionState.OutsidePairRange ||
                    lastPlannedStrikeAdmission == MountedPairNativeAdmissionState.OutsideNativeDistance
                    ? MountedChargeFollowThroughPolicy.OutOfMountReach : "the mount's strike is not possible from here: " + lastPlannedStrikeAdmission;
            orderHandoff.ObserveCarry(generation, false, MountedHandoffBinding.Partner, true, target, null, 0);
            return null;
        }

        // Once per charge, when the order that followed it is over (its generation ended) or was never begun.
        private void SettleChargeRecord()
        {
            if (chargeRecord == null || chargeRecord.Generation < 0) return;
            if (chargeRecord.Generation == stockIntent.Generation)
            {
                // Real time only: a mount that cannot act within one round of the charge has lost this attack, and the
                // rider's own automatic orders are not held back for it any longer.
                if (stockIntent.HasDispatched || CombatController.IsInTurnBasedCombat() ||
                    !MountedChargeFollowThroughPolicy.WaitExpired(Game.Instance.TimeController.GameTime.TotalSeconds - chargeRecord.Began)) return;
                const string expired = "the mount had no action within a round of the charge";
                ClearStockAttackIntent(expired, true);
                FlushChargeRecord(expired);
                return;
            }
            // A live order here is a later one, and the last observation is that order's.
            FlushChargeRecord(chargeRecord.MountStrike != null && chargeRecord.MountStrike != NotDelivered ? null
                : HasStockAttackIntent ? "a newer order" : LastStockAttackObservation);
        }

        // For the test engine only, read-only: whether a charge still owes its mount's attack, and how the last one ended.
        internal bool ChargeFollowThroughPending => drainedCharge != null || chargeRecord != null;
        internal string LastChargeMountStrike { get; private set; }
        internal string LastChargeMountReason { get; private set; }
        internal bool LastChargeMountTogether { get; private set; }
        internal MountedPairAttackCommand LastChargeMountCommand { get; private set; }

        private void FlushChargeRecord(string reason)
        {
            var record = chargeRecord;
            chargeRecord = null;
            if (record == null) return;
            var together = record.MountCommand != null && record.MountCommand.StrikeReleased;
            if (together) record.MountStrike = DescribeStrike(record.MountCommand);
            var issued = (record.Issued || together) && record.MountStrike != null;
            LastChargeMountStrike = issued ? record.MountStrike : "skipped";
            LastChargeMountTogether = together;
            LastChargeMountReason = reason;
            LastChargeMountCommand = !issued ? null : together ? record.MountCommand : record.LateCommand;
            TryLog(() => "Mounted charge summary: orderId=" + record.OrderId + "; riderId=" + (record.Rider?.UniqueId ?? "<none>") +
                "; mountId=" + (record.Mount?.UniqueId ?? "<none>") + "; targetId=" + (record.Target?.UniqueId ?? "<none>") +
                "; turnBased=" + record.TurnBased + "; restrictedTurn=" + record.Restricted + "; riderStrike=" + record.RiderStrike +
                "; mountStrike=" + (issued ? "issued(" + record.MountStrike + ")" : "skipped") + "; together=" + together + "; reason=" + (reason ?? "<none>") +
                "; riderStandard=" + Cooldown(record.Rider, true) + "; riderMove=" + Cooldown(record.Rider, false) +
                "; mountStandard=" + Cooldown(record.Mount, true) + "; mountMove=" + Cooldown(record.Mount, false) +
                "; frame=" + Time.frameCount + ".");
        }

        private static string Cooldown(UnitEntityData unit, bool standard)
        {
            var cooldown = unit?.CombatState?.Cooldown;
            return cooldown == null ? "<none>" : (standard ? cooldown.StandardAction : cooldown.MoveAction).ToString("0.###", CultureInfo.InvariantCulture);
        }

        private string lastRejectedChargeClick;

        // One line per target the player clicked during charge selection that the charge refused, with the delivery's fields.
        // Turn-based, native raises the refusal of one click twice in the same frame: its simulated click, then the real one.
        internal void LogRejectedChargeTarget(UnitEntityData caster, UnitEntityData target, string shown)
        {
            var click = Time.frameCount + "|" + caster?.UniqueId + "|" + target?.UniqueId;
            if (click == lastRejectedChargeClick) return;
            lastRejectedChargeClick = click;
            var request = CaptureMountedChargeRequest(caster, target);
            var availability = EvaluateMountedChargeRequest(request, caster);
            TryLog(() => "Mounted charge target rejected: casterId=" + (caster?.UniqueId ?? "<none>") + "; targetId=" + (target?.UniqueId ?? "<none>") +
                "; " + DescribeChargeRequest(request) + "; allowed=" + availability.IsAllowed +
                "; check=" + (availability.RejectionCode?.ToString() ?? "<none>") + "; reason=" + availability.Reason +
                "; shown=" + (shown ?? "<none>") + "; frame=" + Time.frameCount + ".");
        }

        private static string DescribeChargeRequest(MountedChargeRequest request) =>
            "turnBased=" + request.TurnBased + "; surprise=" + request.Surprising + "; ownShell=" + request.DeliveringOwnShell +
            "; riderStandardCooldown=" + request.RiderStandardCooldown.ToString("0.###", CultureInfo.InvariantCulture) +
            "; distance=" + request.Distance.ToString("0.###", CultureInfo.InvariantCulture) +
            "; minimum=" + request.MinimumRange.ToString("0.###", CultureInfo.InvariantCulture) +
            "; maximum=" + request.MaximumRange.ToString("0.###", CultureInfo.InvariantCulture) +
            "; straight=" + request.StraightRoute + "; landingBlocked=" + request.LandingBlocked;

        private string lastChargeRefusalKey;

        // Mounted Charge's availability refusal, once per change, in the form of the Mount and Dismount lines.
        private void ObserveChargeAvailability(UnitEntityData caster, MountedChargeRequest request, MountedChargeAvailability availability)
        {
            if (availability.IsAllowed) { lastChargeRefusalKey = null; return; }
            var key = caster?.UniqueId + "|" + availability.Reason;
            if (key == lastChargeRefusalKey) return;
            lastChargeRefusalKey = key;
            TryLog(() => "Mounted player action unavailable: action=MountedCharge; caster=" + (caster?.UniqueId ?? "none") +
                "; shown=" + MountedChargeSafetyPolicy.PresentPublicReason(availability.Reason) + "; evaluator=" + availability.RejectionCode +
                "; inCombat=" + request.InCombat + "; turnBased=" + request.TurnBased + "; surprise=" + request.Surprising +
                "; riderTurn=" + request.RiderTurn + "; riderStandard=" + Cooldown(relationship.Rider, true) + "; riderMove=" + Cooldown(relationship.Rider, false) +
                "; mountStandard=" + Cooldown(relationship.Mount, true) + "; mountMove=" + Cooldown(relationship.Mount, false) +
                "; mountMoved=" + request.MountHasMoved + "; mountIdle=" + request.MountCommandsIdle + ".");
        }

        private string lastStockChargeSlot, lastMountedChargeSlot;

        // The game's own turn-based check of the Charge slot, once per change: for the stock Charge the player sees and for the
        // mounted ability its click runs. The mod's refusals have the line above; this one shows a refusal only the game makes.
        internal void ObserveChargeSlot(UnitEntityData unit, bool mountedAbility, bool nativeUsable, bool standardUsable, bool usable)
        {
            var decision = "caster=" + unit.UniqueId + "; ability=" + (mountedAbility ? "mounted" : "stock") + "; native=" + nativeUsable +
                "; standardUsable=" + standardUsable + "; usable=" + usable + "; " + DescribeSurprise(unit);
            if (decision == (mountedAbility ? lastMountedChargeSlot : lastStockChargeSlot)) return;
            if (mountedAbility) lastMountedChargeSlot = decision; else lastStockChargeSlot = decision;
            TryLog(() => "Mounted charge slot decision: " + decision + "; frame=" + Time.frameCount + ".");
        }

        // One line per click on the Charge slot, whichever check answered it. A second click ends the selection: targeting=False.
        internal void ObserveChargeSlotClick(UnitEntityData unit, bool delivered, bool available, bool usable, bool targeting) =>
            TryLog(() => "Mounted charge slot click: caster=" + unit.UniqueId + "; mountedAbility=" + delivered + "; available=" + available +
                "; usable=" + usable + "; targeting=" + targeting + "; turnBased=" + CombatController.IsInTurnBasedCombat() + "; " +
                DescribeSurprise(unit) + "; frame=" + Time.frameCount + ".");

        private static string DescribeSurprise(UnitEntityData unit) =>
            "surprising=" + unit.IsSurprising() + "; actingSurprise=" + unit.IsActingSurpriseCommands();
    }
}
