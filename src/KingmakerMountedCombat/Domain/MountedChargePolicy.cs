using System.Globalization;

namespace KingmakerMountedCombat.Domain
{
    // Per-owner, transient permission. It cannot be transferred to another shell or another game.
    public sealed class MountedChargeOpening
    {
        private readonly object player;
        private readonly object shell;
        public bool Joined { get; private set; }

        // The battle this order opens is turn-based. The paid ability then stays the rider's one running command, as the ordinary
        // Charge does, and the whole charge happens in the opening turn native gives the unit that opened the battle.
        public bool TurnBased { get; }

        // The battle has been asked for once.
        public bool Announced { get; set; }

        // The first look at the battle after it began has been logged.
        public bool TurnAwaited { get; set; }

        // Seconds. Native starts the battle on its next combat tick; a longer wait means that nothing answers the charge.
        public const double BattleWait = 3d;
        // The time without any unit's turn before the rider's: the start window, the scrolling and initiatives that pass.
        public const double TurnWait = 30d;
        // All the time native would have ended the opening turn and the charge kept it open: the gaps between ride and strikes.
        public const double TurnHold = 12d;

        public const string BattleBeganFirst = "The battle began before the charge did. Order the charge again on the rider's turn.";
        public const string NotReadyInTime = "The charge did not start: the rider and the mount were not ready in time. Order it again.";
        // A stop, a dismount or another order ended the charge before its delivery.
        public const string Cancelled = "The charge was cancelled.";
        public const string NoBattle = "The charge did not start: no battle began.";
        public const string Interrupted = "The charge was interrupted before the rider's turn. Order it again on the rider's turn.";
        public const string NoOpeningTurn = "The charge did not start: the rider has no turn in the surprise round. Order it again on the rider's turn.";

        public MountedChargeOpening(object player, object shell, bool turnBased = false)
        {
            this.player = player;
            this.shell = shell;
            TurnBased = turnBased;
        }

        // Native usually lets the unit that opened the battle act first, but can pass that place to a companion. The rider then
        // acts later in the same surprise round, with the ability still running. Only if that companion opens with an offensive
        // action of its own does native interrupt every other party member's ability, the ordinary Charge included.
        public static MountedChargeOpeningTurn DecideTurn(bool riderTurnActing, bool riderSurprising) =>
            riderTurnActing ? MountedChargeOpeningTurn.Ready :
                riderSurprising ? MountedChargeOpeningTurn.Waiting : MountedChargeOpeningTurn.Lost;

        public bool Matches(object currentPlayer, object currentShell) =>
            player != null && shell != null &&
            ReferenceEquals(player, currentPlayer) && ReferenceEquals(shell, currentShell);

        public bool Pending(object currentPlayer, object currentShell) => !Joined && Matches(currentPlayer, currentShell);

        public static bool CanContinue(bool residentChild, bool shellInActiveSlot, bool ownsLiveProcess) =>
            residentChild || shellInActiveSlot || ownsLiveProcess;

        public bool TryJoin(object currentPlayer, object currentShell)
        {
            if (!Pending(currentPlayer, currentShell)) return false;
            Joined = true;
            return true;
        }
    }

    public enum MountedChargeOpeningTurn
    {
        Waiting,
        Ready,
        Lost
    }

    // Chunk 6B increment 6B.2: the availability and targeting policy of the pair-owned Mounted Charge.
    // Pure: every input is a value read elsewhere from live native state, so the decision is unit-testable
    // and the same decision serves availability, prediction, targeting, click admission and execution
    // revalidation. Fails closed with one exact reason; never writes or approximates anything.
    //
    // The geometry inputs are read from the MOUNT, which is the mover: the stock charge reads caster
    // position, speed and corpulence, and for the pair the mount owns all three. The minimum range is the
    // stock one (turn-based: five-foot-step metres + GameConsts.MinWeaponRange + both corpulences;
    // real-time: ten feet + both corpulences) and the maximum is the stock mount CombatSpeedMps * 6.
    public sealed class MountedChargeRequest
    {
        public bool FeatureEnabled;
        public bool RelationshipMounted;
        public bool ExactPair;
        public bool RiderDirectlyControllable;
        public bool LifecycleBoundary;
        public bool InCombat;
        public bool OpeningReady;
        public bool OpeningDelivery;
        // The order was accepted before the battle and the pair's initiative has not come up yet. Like the ordinary Charge on foot, it moves now.
        public bool OpeningInitiativePending;
        public bool OpeningPaused;
        public bool TurnBasedSetting;
        // Read for an order that would open a turn-based battle. Native gives the opening turn to one unit, and only while no
        // other unit is selected; the mount can ride in it only when the pair shares its turn.
        public bool PairSharesTurn;
        public bool SeveralUnitsSelected;
        // Reported only. Stock Charge is made on a restricted turn of the surprise round with the one Standard action the
        // checks below already require, at its ordinary full distance; the mounted Charge follows it.
        public bool Surprising;
        public bool TurnBased;
        public bool RiderTurn;
        public bool TurnActingOrPreparing;

        // The pair's movement delegation, qualified in Chunk 6A, engages while the rider's turn is
        // acting, and - since increment 6B.3's bounded seam - also while it is preparing, for the
        // pair's own live charge transaction alone. Both halves are observed from the live turn, and
        // the preparing half is why a turn-based charge can now be delivered rather than refused.
        public bool TurnActing;
        public float TurnTimeMoved;
        public bool RiderCanActInCombat;
        public float RiderStandardCooldown;
        public float RiderMoveCooldown;

        // True only while this mod's own full-round charge shell is the ability being delivered for this
        // rider, observed from the live execution context. The native shell is the sole cost owner and has
        // already spent the rider's action through AbilityData.Spend by the time it asks this policy to
        // deliver, so the spent action must stop disqualifying the very action that spent it. Nothing is
        // written, cleared or refunded; absent proof of the executing shell the strict requirement stands.
        public bool DeliveringOwnShell;
        // The states in which the ordinary Charge cannot be ordered, read from both bodies that charge.
        public bool RiderFatigued;
        public bool MountFatigued;
        public bool RiderEntangled;
        public bool MountEntangled;
        public bool DifficultGround;
        public bool WeaponPresent;
        public bool WeaponIsRanged;
        public bool TargetValid;
        public bool TargetVisible;
        public bool TargetHostile;
        public bool TargetAttackable;
        public bool AlreadyActiveCommand;
        public bool MountCommandsIdle;
        public float Distance;
        public float MinimumRange;
        public float MaximumRange;
        public bool StraightRoute;
        public bool LandingBlocked;
        public bool MountAvoidanceDisabled;

        // The participant facts of the declared contract, read before anything is committed. The mount owns
        // the travel, so it must be able to move and, in turn-based combat, must not have moved or spent its
        // Standard action this activation. A target already in the rider's reach needs no charge.
        public bool MountCanMove = true;
        public bool MountAddressable = true;
        public bool MountHasMoved;
        public bool MountStandardSpent;
        public bool TargetAlreadyInReach;
    }

    public sealed class MountedChargeAvailability
    {
        public MountedChargeAvailability(bool isAllowed, string reason, MountedCombatRejectionCode? code)
        {
            IsAllowed = isAllowed;
            Reason = reason;
            RejectionCode = code;
        }

        public bool IsAllowed { get; }

        public string Reason { get; }

        public MountedCombatRejectionCode? RejectionCode { get; }
        public bool WaitForResume { get; internal set; }
    }

    public static class MountedChargePolicy
    {
        public const string AllowedReason = "Mounted Charge is available.";

        private static string Metres(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture) + " m";
        }

        private static MountedChargeAvailability Refuse(string reason, MountedCombatRejectionCode code)
        {
            return new MountedChargeAvailability(false, reason, code);
        }

        // While a turn-based opener waits for its turn: the reason why it can no longer be delivered, or null. It must end then.
        // Once native prepares the turn it charges the running ability, whether or not the charge is possible.
        public static string OpeningObstacle(MountedChargeRequest request)
        {
            // What the rider's own turn grants or decides.
            request.TurnBased = false;
            request.RiderCanActInCombat = request.DeliveringOwnShell = request.MountCommandsIdle = true;
            request.AlreadyActiveCommand = false;
            var result = Evaluate(request);
            return result.IsAllowed ? null : result.Reason;
        }

        // During another unit's turn only the loss of the target counts: somebody who crosses the lane may be gone by the rider's turn.
        public static string OpeningTargetObstacle(bool valid, bool hostile) => !valid ? NoTarget : hostile ? null : NotHostile;

        private const string NoTarget = "Mounted Charge requires a living target.";
        private const string NotHostile = "Mounted Charge requires a hostile target.";

        public static MountedChargeAvailability Evaluate(MountedChargeRequest request)
        {
            if (request == null)
            {
                return Refuse("Mounted Charge has no request to evaluate.", MountedCombatRejectionCode.FeatureDisabled);
            }

            if (!request.FeatureEnabled)
            {
                return Refuse("Mounted Charge is disabled.", MountedCombatRejectionCode.FeatureDisabled);
            }

            if (!request.RelationshipMounted || !request.ExactPair)
            {
                return Refuse("Mounted Charge requires the exact mounted pair.", MountedCombatRejectionCode.RelationshipInvalidated);
            }

            if (!request.RiderDirectlyControllable)
            {
                return Refuse("Mounted Charge requires the directly controllable rider.", MountedCombatRejectionCode.WrongActorOrSelection);
            }

            if (request.LifecycleBoundary)
            {
                return Refuse("Mounted Charge is unavailable across a mounted lifecycle boundary.", MountedCombatRejectionCode.LifecycleBoundary);
            }

            // Outside combat the native turn controller is inactive even when the setting is on. An order that opens a turn-based
            // battle is delivered in the opening turn, by the ordinary turn-based rules below. A real-time one never crosses over.
            if (!request.InCombat || request.OpeningDelivery)
            {
                if (request.TurnBased || request.OpeningDelivery && request.TurnBasedSetting)
                    return Refuse("Mounted Charge must wait for the rider's turn in turn-based mode.", MountedCombatRejectionCode.NotInCombat);
                if (request.TurnBasedSetting && !request.PairSharesTurn)
                    return Refuse("Mounted Charge can open a turn-based battle only when the rider and the mount share one turn.", MountedCombatRejectionCode.NotInCombat);
                if (request.TurnBasedSetting && request.SeveralUnitsSelected)
                    return Refuse("Mounted Charge can open a turn-based battle only while the rider alone is selected.", MountedCombatRejectionCode.WrongActorOrSelection);
                if (!request.OpeningReady || request.OpeningDelivery && !request.DeliveringOwnShell)
                    return Refuse("Mounted Charge requires a ready pair and the rider's Charge before combat.", MountedCombatRejectionCode.NotInCombat);
                if (!request.DeliveringOwnShell && request.RiderMoveCooldown > 0.001f ||
                    request.MountHasMoved || request.MountStandardSpent)
                    return Refuse("Mounted Charge requires both the rider and mount to have their actions available.", MountedCombatRejectionCode.WrongActionState);
            }

            if (!request.TargetValid)
            {
                return Refuse(NoTarget, MountedCombatRejectionCode.TargetInvalid);
            }

            if (!request.TargetVisible)
            {
                return Refuse("Mounted Charge requires a visible target.", MountedCombatRejectionCode.TargetNotVisible);
            }

            if (!request.TargetHostile)
            {
                return Refuse(NotHostile, MountedCombatRejectionCode.TargetNotHostile);
            }

            if (!request.TargetAttackable)
            {
                return Refuse("Mounted Charge requires an attackable target.", MountedCombatRejectionCode.TargetNotAttackable);
            }

            if (!request.WeaponPresent)
            {
                return Refuse("Mounted Charge requires a weapon in the rider's hands.", MountedCombatRejectionCode.NoEligibleWeapon);
            }

            if (request.WeaponIsRanged)
            {
                return Refuse("Mounted Charge requires a melee weapon.", MountedCombatRejectionCode.MountedRangedUnsupported);
            }

            // What refuses the ordinary Charge: read when it is ordered, never again once it is paid. The rider and the mount both charge.
            if (!request.DeliveringOwnShell)
            {
                if (request.RiderFatigued) return Refuse("A fatigued or exhausted rider cannot charge.", MountedCombatRejectionCode.WrongActionState);
                if (request.MountFatigued) return Refuse("A fatigued or exhausted mount cannot charge.", MountedCombatRejectionCode.WrongActionState);
                if (request.RiderEntangled) return Refuse("An entangled rider cannot charge.", MountedCombatRejectionCode.WrongActionState);
                if (request.MountEntangled) return Refuse("An entangled mount cannot charge.", MountedCombatRejectionCode.WrongActionState);
                if (request.DifficultGround) return Refuse("Mounted Charge is not possible on difficult terrain.", MountedCombatRejectionCode.WrongActionState);
            }

            if (request.AlreadyActiveCommand || !request.MountCommandsIdle)
            {
                return Refuse("Mounted Charge requires an idle pair.", MountedCombatRejectionCode.AlreadyActiveCommand);
            }

            var ownOpening = request.OpeningDelivery && request.DeliveringOwnShell;
            if (request.InCombat && !request.RiderCanActInCombat && !(ownOpening && request.OpeningInitiativePending))
            {
                return Refuse("Mounted Charge requires a rider who can act.", MountedCombatRejectionCode.WrongActionState);
            }

            // Availability, prediction and targeting are asked before the cast and require a free action.
            // Delivery is asked from inside the shell that has already paid, and must not re-demand it.
            if (!request.DeliveringOwnShell && request.RiderStandardCooldown > 0.001f)
            {
                return Refuse("Mounted Charge requires the rider's standard action.", MountedCombatRejectionCode.WrongActionState);
            }

            if (!request.MountCanMove)
            {
                return Refuse("Mounted Charge requires a mount that can move.", MountedCombatRejectionCode.WrongActionState);
            }

            if (request.TurnBased)
            {
                if (!request.RiderTurn || !request.TurnActingOrPreparing)
                {
                    return Refuse("Mounted Charge belongs to the rider's own turn.", MountedCombatRejectionCode.WrongTurn);
                }

                // The shell's own commitment is the rider's only spent action delivery may see.
                if (!request.DeliveringOwnShell && (request.RiderMoveCooldown > 0.001f || request.TurnTimeMoved > 0f))
                {
                    return Refuse("Mounted Charge requires the rider's whole turn.", MountedCombatRejectionCode.WrongActionState);
                }

                if (!request.MountAddressable)
                {
                    return Refuse("Mounted Charge needs a mount that can still act this turn.", MountedCombatRejectionCode.WrongActionState);
                }

                if (request.MountHasMoved)
                {
                    return Refuse("Mounted Charge needs a mount that has not moved this turn.", MountedCombatRejectionCode.WrongActionState);
                }

                if (request.MountStandardSpent)
                {
                    return Refuse("Mounted Charge needs a mount that has not spent its action this turn.", MountedCombatRejectionCode.WrongActionState);
                }
            }

            if (request.TargetAlreadyInReach)
            {
                return Refuse("The charge target is already within the rider's reach.", MountedCombatRejectionCode.OutsideSupportedRange);
            }

            if (request.Distance < request.MinimumRange)
            {
                return Refuse("The charge target is nearer than the minimum charge distance of " + Metres(request.MinimumRange) + ".", MountedCombatRejectionCode.OutsideSupportedRange);
            }

            if (request.Distance > request.MaximumRange)
            {
                return Refuse("The charge target is farther than the maximum charge distance of " + Metres(request.MaximumRange) + ".", MountedCombatRejectionCode.OutsideSupportedRange);
            }

            if (!request.StraightRoute)
            {
                return Refuse("The charge line to the target is obstructed.", MountedCombatRejectionCode.NoPath);
            }

            if (request.LandingBlocked && !request.MountAvoidanceDisabled)
            {
                return Refuse("Another creature blocks the charge landing point.", MountedCombatRejectionCode.NoPath);
            }

            // Still a refusal at the dispatch boundary. Only the original paid
            // iterator may wait, after every other admission check passed.
            if (ownOpening && request.OpeningPaused)
                return new MountedChargeAvailability(false, "Waiting for the game to resume.", MountedCombatRejectionCode.WrongActionState)
                    { WaitForResume = true };
            return new MountedChargeAvailability(true, AllowedReason, null);
        }
    }
}
