using System;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerMountedCombat.Domain;
using TurnBased.Controllers;

namespace KingmakerMountedCombat.Integration
{
    internal sealed partial class MountedPairTurnParticipant
    {
        private PairedActivation<UnitEntityData, TurnController> activation;
        private UnitEntityData armedRider;
        private UnitEntityData armedMount;
        private object activationSession;
        private TurnController partnerContext;
        private UnitEntityData preparingConfusionActor;
        private int splitReleaseRound = -1;
        // The activation whose fight is over while its removal is still held back: it leaves no wait behind in the next fight.
        private PairedActivation<UnitEntityData, TurnController> endedEncounter;
        private long pairedRenewalNotBefore;
        // The last round in which this mounted pair, unregistered in a running fight, was not together in it for the whole round. None: not such a pair.
        private int? apartRound;
        // The round in which native last prepared one of the two; null while that is unknown (a load, a change of mode, a pair made in a fight).
        private int? preparedRound;
        private TurnController resumingContext;
        private static readonly MethodInfo NativeToEnd = ResolveMethod(typeof(TurnController), "ToEnd", 0x06000C45, Type.EmptyTypes);
        internal static void CompleteNativeForfeitPhase(TurnController context) => NativeToEnd.Invoke(context, null);
        private static readonly MethodInfo NativeEnd = ResolveMethod(typeof(TurnController), "End", 0x06000C46, Type.EmptyTypes);
        private static readonly MethodInfo NativeContinueActing = ResolveMethod(typeof(TurnController), "ContinueActing", 0x06000C3D, Type.EmptyTypes);
        private static readonly MethodInfo NativeStatus = ResolveMethod(typeof(TurnController), "set_Status", 0x06000C0F, new[] { typeof(TurnController.TurnStatus) });
        private static readonly MethodInfo NativeConfusionTick = ResolveMethod(typeof(UnitConfusionController), "TickOnUnit", 0x06009131, new[] { typeof(UnitEntityData) });
        private static readonly FieldInfo SurpriseContext = ResolveField(typeof(TurnController), "m_ActingInSurpriseRound", 0x0400066D);

        internal bool PairedLifecycleEnabled => !disposed && settings.EnablePairedActivation;
        internal bool CanConfigurePairedActivation => !disposed &&
            relationship.State == RelationshipState.Unmounted &&
            Game.Instance?.Player?.IsInCombat != true &&
            Game.Instance?.TurnBasedCombatController?.Initialized != true &&
            activation == null && partnerContext == null && pendingSplitMount == null;
        internal string PairedConfigurationFeedback { get; private set; }

        internal bool TryConfigurePairedActivation(bool enabled)
        {
            if (world != null) return world.TryConfigurePairedActivation(enabled);
            if (enabled == settings.EnablePairedActivation) return true;
            if (!CanConfigurePairedActivation)
            {
                PairedConfigurationFeedback = "Configure paired activation outside combat while dismounted.";
                return false;
            }
            if (enabled && (settings.EnableUnifiedMountedTurn || settings.EnablePairedCommandScheduler))
            {
                PairedConfigurationFeedback = "Disable both legacy turn experiments before enabling paired activation.";
                return false;
            }
            // Configuration selects the next pre-combat relationship policy. It
            // never retires a live allocation, prepares an actor or changes debt.
            settings.EnablePairedActivation = enabled;
            PairedConfigurationFeedback = enabled ? "Paired activation enabled for pre-combat mounting." : "Paired activation disabled.";
            logger.Info(PairedConfigurationFeedback);
            return true;
        }
        internal string ActivationIdentity => activation?.Identity;
        // The mounted ranged-movement rule's authority for "this pair's current activation" (read only).
        internal string CurrentPairedGrant(UnitEntityData rider, UnitEntityData mount) => PairedLifecycleEnabled ?
            MountedRangedMovementPolicy.CurrentPairedGrant(activation, rider, mount) : null;
        internal bool ActivationSplit => activation?.Split == true;
        internal bool ActivationFinalized => activation?.Finalized == true;
        internal long ActivationSequence => activation?.Sequence ?? 0;
        internal TurnController PartnerContext => partnerContext;
        internal bool IsPartnerContext(TurnController turn) => turn != null && ReferenceEquals(partnerContext, turn);
        internal bool IsPreparingPairedActor(UnitEntityData actor) => PairedLifecycleEnabled &&
            activation?.IsPreparingActor(actor, Game.Instance?.TurnBasedCombatController?.CurrentTurn) == true;
        internal bool PairedActorEnded(UnitEntityData actor) => activation?.State(actor)?.Ended == true;

        internal bool CanAddressActor(UnitEntityData actor, TurnController turn)
        {
            return PairedLifecycleEnabled && activation != null && activation.CanAddress(actor, turn) &&
                (turn.Status == TurnController.TurnStatus.Preparing || turn.IsActing) &&
                relationship.State == RelationshipState.Mounted && relationship.Rider == activation.Principal &&
                relationship.Mount == activation.Partner;
        }

        // MMR-02 (review R3-F2): the mount movement a click may rely on, in paired execution's own terms: the same
        // eligibility as CanMovePairedMount (addressable partner, able to act, able to move) and the same effective mount
        // context (PairedMovementContext: the mirrored step / single-move choice), then the remaining granted distance of the
        // mount's allocation for that mode. A prone horse that must first stand (a Move) grants no approach here.
        // PR #70 R8-F5 (round 9): movementInput, when given, is the input context the executing movement adapter debits with; otherwise the
        // current PairedMovementContext is read as before.
        internal float PairedMountGrantedMetres(TurnController turn, out bool step, out bool singleMove, out string reason, TurnController movementInput = null)
        {
            bool stepCounterBinds;
            return PairedMountGrantedMetres(turn, out step, out singleMove, out reason, out stepCounterBinds, movementInput);
        }

        // PR #70 R14-F2 (round 15): the grant with its step-counter classification from the same speed observations (RemainingOrderMetres).
        internal float PairedMountGrantedMetres(TurnController turn, out bool step, out bool singleMove, out string reason, out bool stepCounterBinds,
            TurnController movementInput = null)
        {
            step = false; singleMove = false; stepCounterBinds = false;
            var mount = activation?.Partner;
            if (!CanAddressActor(mount, turn)) { reason = "mount-not-addressable"; return 0f; }
            if (PartnerCanGetUp) { reason = "mount-must-stand"; return 0f; }
            if (!mount.IsAbleToAct()) { reason = "mount-cannot-act"; return 0f; }
            if (!mount.Descriptor.State.CanMove) { reason = "mount-cannot-move"; return 0f; }
            var input = movementInput ?? PairedMovementContext(turn);
            step = input.EnabledFiveFootStep;
            singleMove = input.EnabledSingleActionMove;
            if (!movementState.HasGrantedMovement(mount, step, singleMove)) { reason = "mount-movement-spent"; return 0f; }
            // PR #70 R1-F6 (round 6): the restricted single-action move grants exactly ONE engine tick (MountedMovementState.FirstTickOnly),
            // whose length no click can know. The native ceiling (the remaining time at that tick's clamp) only bounds the click's route
            // search; the click becomes a provisional request whose carrier's first tick decides with the actual allowance
            // (MountedCombatController.DecideFirstTickProposal) before any debit or retirement.
            if (movementState.FirstTickOnly(mount, step, singleMove))
            {
                reason = "single-move-first-tick";
                return movementState.RemainingGrantedMetres(mount, step, singleMove);
            }
            reason = "granted";
            return movementState.RemainingOrderMetres(mount, step, singleMove, out stepCounterBinds);
        }

        // PR #70 R12-F1 (round 13): the paired mount's step tick of this length makes the native step counter final.
        internal bool PairedMountStepCounterFinal(float tick) => movementState.StepCounterFinal(activation?.Partner, tick);

        // PR #70 R1-F6 (round 6): a provisional replacement request binds (and releases) its first-tick gate on the mount's movement adapter.
        internal void BindMountFirstTickGate(IMountedFirstTickGate gate, bool bind)
        {
            if (bind) movementState.FirstTickGate = gate;
            else if (ReferenceEquals(movementState.FirstTickGate, gate)) movementState.FirstTickGate = null;
        }

        internal bool CanMovePairedMount(TurnController turn)
        {
            var mount = activation?.Partner;
            if (!CanAddressActor(mount, turn)) return false;
            var getUp = PartnerCanGetUp &&
                mount.HasMoveAction() && mount.Descriptor.State.CanStandUp;
            // Native ContinueActing accepts its get-up state while the prone
            // animation still prevents ordinary action. CanStandUp retains the
            // native helpless/dazed/stunned restriction; standing costs Move.
            if (!mount.IsAbleToAct() && !getUp) return false;
            if (!mount.Descriptor.State.CanMove && !getUp) return false;
            var input = PairedMovementContext(turn);
            // Native prone processing requires a real Move action. A remaining
            // free step cannot pay for standing up.
            var step = !getUp && input.EnabledFiveFootStep;
            return movementState.HasGrantedMovement(mount, step, !getUp && input.EnabledSingleActionMove) &&
                !(step && movementState.StepIsSpent(mount));
        }

        private static readonly MethodInfo NativeFindUnitInfo = ResolveMethod(typeof(CombatController),
            "FindUnitInfo", 0x06000BBB, new[] { typeof(UnitEntityData) });
        private static readonly FieldInfo NativeSurprised =
            ResolveField(typeof(CombatController.TBUnitInfo), "Surprised", 0x04007069);
        private static readonly FieldInfo NativeActingInSurpriseRound =
            ResolveField(typeof(CombatController.TBUnitInfo), "ActingInSurpriseRound", 0x0400706F);

        internal long MidEncounterAdoptionCount { get; private set; }

        internal long AdoptionPlanCount { get; private set; }

        internal long AdoptionRevalidationFailureCount { get; private set; }

        internal long AdoptionRollbackCount { get; private set; }

        internal string LastAdoptionObservation { get; private set; } = "not-requested";

        internal string LastAdoptionPlanObservation { get; private set; } = "not-planned";

        // Side-effect-free: usable from availability and from admission.
        internal MidEncounterAdoption ResolveMidEncounterAdoption(
            UnitEntityData rider, UnitEntityData mount, out string refusal)
        {
            MidEncounterAdoptionPlan ignored;
            return ObserveMidEncounterAdoption(rider, mount, out ignored, out refusal);
        }

        // Relationship attachment and encounter adoption must be one transaction,
        // so the admission path takes an immutable generation-bound plan here,
        // revalidates it immediately before the relationship commit, and carries it
        // into the commit. Returns false only when a required adoption cannot be
        // planned; when the paired lifecycle is not enabled there is nothing to
        // adopt and the plan is null.
        internal bool TryPlanMidEncounterAdoption(
            UnitEntityData rider, UnitEntityData mount, out MidEncounterAdoptionPlan plan, out string refusal)
        {
            plan = null;
            refusal = null;
            if (!PairedLifecycleEnabled) return true;
            var disposition = ObserveMidEncounterAdoption(rider, mount, out plan, out refusal);
            if (disposition == MidEncounterAdoption.Unavailable || plan == null)
            {
                if (string.IsNullOrWhiteSpace(refusal))
                {
                    refusal = "The mounted pair cannot take over this encounter's activation yet.";
                }
                plan = null;
                return false;
            }
            AdoptionPlanCount++;
            LastAdoptionPlanObservation = "planned;" + plan.Describe();
            return true;
        }

        // Exact revalidation: the live encounter is observed again and compared
        // field by field. Any difference refuses the transition before the
        // relationship is committed, so nothing has to be compensated.
        internal bool RevalidateMidEncounterAdoptionPlan(
            MidEncounterAdoptionPlan plan, UnitEntityData rider, UnitEntityData mount, out string refusal)
        {
            refusal = null;
            if (plan == null) return true;
            MidEncounterAdoptionPlan current;
            string observationRefusal;
            ObserveMidEncounterAdoption(rider, mount, out current, out observationRefusal);
            if (current == null || !plan.Matches(current))
            {
                AdoptionRevalidationFailureCount++;
                var difference = plan.DescribeDifference(current) ?? observationRefusal ?? "the encounter changed";
                refusal = "The encounter changed before this mount could be completed: " + difference + ".";
                LastAdoptionPlanObservation = "revalidation-failed;" + refusal + ";planned={" + plan.Describe() +
                    "};observed={" + (current == null ? "<none>" : current.Describe()) + "}";
                return false;
            }
            if (!plan.EncounterStillLive)
            {
                AdoptionRevalidationFailureCount++;
                refusal = "The encounter ended before this mount could be completed.";
                LastAdoptionPlanObservation = "revalidation-failed;" + refusal;
                return false;
            }
            LastAdoptionPlanObservation = "revalidated;" + plan.Describe();
            return true;
        }

        private MidEncounterAdoption ObserveMidEncounterAdoption(
            UnitEntityData rider, UnitEntityData mount, out MidEncounterAdoptionPlan plan, out string refusal)
        {
            plan = null;
            refusal = null;
            if (!PairedLifecycleEnabled)
            {
                refusal = "Paired activation is disabled.";
                return MidEncounterAdoption.Unavailable;
            }
            if (rider == null || mount == null || ReferenceEquals(rider, mount))
            {
                refusal = "Adoption requires two exact distinct actors.";
                return MidEncounterAdoption.Unavailable;
            }
            if (!CanReplaceActivationForAdoption())
            {
                refusal = "The pair's previous mounted participation is still resolving this round.";
                return MidEncounterAdoption.Unavailable;
            }

            var turnBased = CombatController.IsInTurnBasedCombat();
            var controller = Game.Instance?.TurnBasedCombatController;
            var turn = controller?.CurrentTurn;
            var riderIndex = -1;
            var mountIndex = -1;
            if (turnBased && controller != null)
            {
                var index = 0;
                foreach (var unit in controller.SortedUnits)
                {
                    if (ReferenceEquals(unit, rider)) riderIndex = index;
                    if (ReferenceEquals(unit, mount)) mountIndex = index;
                    index++;
                }
            }

            bool surprised = false;
            bool actingInSurpriseRound = false;
            if (turnBased && controller != null && mountIndex >= 0)
            {
                var info = NativeFindUnitInfo.Invoke(controller, new object[] { mount });
                if (info == null)
                {
                    refusal = "Rider and mount must both be in this encounter's initiative order to mount during it.";
                    return MidEncounterAdoption.Unavailable;
                }
                surprised = (bool)NativeSurprised.GetValue(info);
                actingInSurpriseRound = (bool)NativeActingInSurpriseRound.GetValue(info);
            }

            var currentTurnIsExactRider = turn != null && ReferenceEquals(turn.Unit, rider);
            var disposition = MidEncounterAdoptionPolicy.Resolve(
                turnBased,
                currentTurnIsExactRider,
                riderIndex,
                mountIndex,
                surprised,
                actingInSurpriseRound,
                mount.IsVisibleForPlayer);
            if (disposition == MidEncounterAdoption.Unavailable)
            {
                refusal = MidEncounterAdoptionPolicy.DescribeUnavailable(
                              turnBased, currentTurnIsExactRider, riderIndex, mountIndex) ??
                          "The mounted pair cannot take over this encounter's activation yet.";
                return disposition;
            }

            // Every observation above is recorded so a change between admission
            // and delivery is detected by exact comparison. Building the plan
            // writes nothing and reserves nothing.
            var game = Game.Instance;
            plan = new MidEncounterAdoptionPlan(
                disposition,
                relationship.MountedPairGeneration,
                game?.CurrentlyLoadedArea?.AssetGuidThreadSafe,
                rider.UniqueId,
                mount.UniqueId,
                turnBased,
                controller?.RoundNumber ?? -1,
                turn?.Unit?.UniqueId,
                riderIndex,
                mountIndex,
                surprised,
                actingInSurpriseRound,
                mount.IsVisibleForPlayer,
                rider.IsInCombat,
                mount.IsInCombat,
                game?.Player?.IsInCombat ?? false,
                rider.IsAbleToAct(),
                mount.IsAbleToAct(),
                rider.Descriptor?.State?.IsConscious ?? false,
                mount.Descriptor?.State?.IsConscious ?? false);
            return disposition;
        }

        // A split activation still governs the partner's participation until its
        // release round has passed. Until then a fresh voluntary combat Mount is
        // refused rather than layered on top of it.
        internal bool RetainsPairParticipation(UnitEntityData rider, UnitEntityData mount)
        {
            if (disposed) return false;
            if (pendingSplitMount != null && (ReferenceEquals(pendingSplitMount, rider) || ReferenceEquals(pendingSplitMount, mount)))
                return true;
            if (activation == null || !ReferenceEquals(activation.Principal, rider) || !ReferenceEquals(activation.Partner, mount))
                return false;
            return !CanReplaceActivationForAdoption();
        }

        // IsInTurnBasedCombat also reads false during a scene. The fight, its round and a split mount's wait go on until native ends it.
        private static bool NativeFightRuns => CombatController.IsInTurnBasedCombat() || Game.Instance?.TurnBasedCombatController?.Initialized == true;

        private bool CanReplaceActivationForAdoption()
        {
            if (activation == null) return partnerContext == null;
            if (!activation.Split) return false;
            if (!NativeFightRuns) return true;
            var round = Game.Instance?.TurnBasedCombatController?.RoundNumber ?? -1;
            return splitReleaseRound < 0 || round > splitReleaseRound;
        }

        // One explicit typed adoption for a pair created during a running
        // encounter. It calls no encounter-start code, no candidate selection, no
        // JoinCombat, and no preparation for the principal. The partner's single
        // native preparation runs only for the PreparePartnerThisRound
        // disposition, whose own later slot is then suppressed.
        // The commit half of the one combat-mount transaction. It runs only with
        // the immutable plan taken when the transition was admitted and already
        // revalidated field by field immediately before the relationship commit.
        //
        // Ordering contract: every failure path in this method precedes the single
        // native partner preparation. Nothing that can be refused happens after
        // partnerContext.Prepare(), because that call clears the partner's native
        // cooldowns and cannot be undone. A rollback therefore never has to
        // un-prepare an actor.
        internal string AdoptRunningEncounter(
            MidEncounterAdoptionPlan plan, UnitEntityData rider, UnitEntityData mount)
        {
            if (plan == null)
            {
                return "Adoption requires the plan taken when this transition was admitted.";
            }
            if (rider == null || mount == null ||
                !string.Equals(plan.RiderId, rider.UniqueId, StringComparison.Ordinal) ||
                !string.Equals(plan.MountId, mount.UniqueId, StringComparison.Ordinal))
            {
                return "Adoption requires the exact planned pair.";
            }
            var injected = ConsumeAdoptionFault(rider, mount);
            if (injected != null)
            {
                return injected;
            }
            if (plan.RelationshipGeneration != relationship.MountedPairGeneration)
            {
                return "The mounted relationship generation changed after this transition was planned.";
            }
            if (!string.Equals(plan.EncounterSessionId,
                    Game.Instance?.CurrentlyLoadedArea?.AssetGuidThreadSafe, StringComparison.Ordinal))
            {
                return "The area changed after this transition was planned.";
            }
            if (relationship.State != RelationshipState.Mounted ||
                !ReferenceEquals(relationship.Rider, rider) || !ReferenceEquals(relationship.Mount, mount))
            {
                return "Adoption requires the exact live mounted pair.";
            }
            if (!(Game.Instance?.Player?.IsInCombat ?? false) && !rider.IsInCombat && !mount.IsInCombat)
            {
                return "Adoption requires a live encounter.";
            }

            // The disposition is the one decision this commit depends on, and it is
            // resolved from scheduling state alone, so re-resolving it here cannot
            // be perturbed by the presentation the relationship commit just
            // attached. A change since the pre-commit revalidation is refused.
            string refusal;
            var disposition = ResolveMidEncounterAdoption(rider, mount, out refusal);
            if (disposition == MidEncounterAdoption.Unavailable)
            {
                return refusal;
            }
            if (disposition != plan.Disposition)
            {
                return "The companion's participation in this round changed from " + plan.Disposition +
                    " to " + disposition + " before the mount could be completed.";
            }

            if (activation != null)
            {
                // Its release round has passed; retire the detached record only.
                // Native cooldowns keep every observed cost; movement allocations
                // are left untouched so no real expenditure is discarded.
                DisposePartnerContext();
                nativePreparationCommands.Clear();
                activation = null;
                splitReleaseRound = -1;
                resumingContext = null;
            }

            armedRider = rider;
            armedMount = mount;
            activationSession = Game.Instance.Player;
            var adopted = new PairedActivation<UnitEntityData, TurnController>(rider, mount);
            var controller = Game.Instance.TurnBasedCombatController;
            var turn = controller?.CurrentTurn;
            if (disposition == MidEncounterAdoption.RealTimeOwnership)
            {
                activation = adopted;
                // This encounter is already running, exactly as when turn-based
                // mode is enabled mid-combat: a whole native resource period must
                // pass before the pair may renew.
                pairedRenewalNotBefore = Game.Instance.TimeController.GameTime.Ticks + TimeSpan.TicksPerSecond * 6;
               
                MidEncounterAdoptionCount++;
                LastAdoptionObservation = "adopted-real-time-ownership;identity=" + adopted.EncounterId +
                    ";principal=" + rider.UniqueId + ";partner=" + mount.UniqueId + ";no-grant;no-prepare";
                LastInitiativeObservation = LastAdoptionObservation;
                logger.Info("Paired activation adopted a running real-time encounter: " + LastAdoptionObservation + ".");
                return null;
            }

            if (!adopted.AdoptRunningBoundary(turn, disposition))
            {
                return "The rider's running native turn could not be adopted.";
            }
            activation = adopted;
            nativePreparationCommands.Clear();
            // The principal's native Prepare already ran at its own slot; the
            // observation records the debt it stands at, it does not reset it.
            ObservePairedCosts(rider);
           
            if (disposition == MidEncounterAdoption.RetainPartnerParticipation)
            {
                // The partner's slot in this round is already behind the running
                // turn, so its allocation is recorded as ended and it gets no
                // private native context at all. The observation records the debt
                // it genuinely stands at; nothing is cleared, refreshed or
                // replayed, and no native preparation or callback runs for it.
                if (partnerContext != null)
                {
                    activation = null;
                    return "A retained partner cannot own a private native turn context.";
                }
                ObservePairedCosts(mount);
                if (!activation.State(mount).Ended)
                {
                    activation = null;
                    return "A retained partner's spent allocation was not closed.";
                }
            }
            else
            {
                // The native Prepare prefix reserves this grant exactly once.
                // Reserving it here would make that prefix suppress the native body.
                DisposePartnerContext();
                // Identical to the accepted pre-combat path: this private native
                // context supplies the partner's ONE preparation and its actor
                // command callbacks. It is never Start()ed, Tick()ed or selected.
                partnerContext = new TurnController(mount);
                SurpriseContext.SetValue(partnerContext, controller.IsActingSurpriseCommands(rider));
                RefreshPartnerNativeState();
                partnerContext.Prepare();
                if (activation != adopted || partnerContext?.Unit != mount || !adopted.State(mount).Prepared)
                    return "The partner's native preparation did not complete.";
                SynchronizePartnerPhase(turn);
            }
            MidEncounterAdoptionCount++;
            LastAdoptionObservation = "adopted-running-turn;identity=" + activation.Identity +
                ";principal=" + rider.UniqueId + ";partner=" + mount.UniqueId +
                ";disposition=" + disposition + ";round=" + (controller?.RoundNumber ?? -1) +
                ";principalPrepareCalls=0;partnerPrepareCalls=" +
                (disposition == MidEncounterAdoption.PreparePartnerThisRound ? 1 : 0) +
                ";partnerEnded=" + (activation.State(mount)?.Ended == true) +
                ";partnerAddressable=" + CanAddressActor(mount, turn) +
                ";partnerContext=" + (partnerContext != null) +
                ";partnerStandardObserved=" + (activation.State(mount)?.StandardSpent ?? -1f) +
                ";partnerMoveObserved=" + (activation.State(mount)?.MoveSpent ?? -1f) +
                ";partnerSwiftObserved=" + (activation.State(mount)?.SwiftSpent ?? -1f);
            LastInitiativeObservation = LastAdoptionObservation;
            logger.Info("Paired activation adopted a running turn-based encounter: " + LastAdoptionObservation + ".");
            return null;
        }

        // Exact compensating cleanup for a combat Mount whose adoption did not
        // complete. It removes KMC bookkeeping only: the partial activation, the
        // private partner context, any preparation reservation, the armed pair and
        // the renewal floor. It writes no native cooldown, calls no native
        // preparation or end, and refunds nothing, so a native Move that Kingmaker
        // has already committed stays spent and pre-existing actor debt is
        // untouched. The mounted-pair generation is deliberately left advanced:
        // that is what retires every native shell created against the old
        // relationship, so a repeated delivery of the failed control is refused.
        internal void RollbackMidEncounterAdoption(string reason)
        {
            DisposePartnerContext();
            nativePreparationCommands.Clear();
            activation = null;
            armedRider = null;
            armedMount = null;
            activationSession = null;
            splitReleaseRound = -1;
            resumingContext = null;
            pairedRenewalNotBefore = 0;
            preparedRiderTurn = null;
            pendingSplitMount = null;
            pendingSplitRound = -1;
            AdoptionRollbackCount++;
            LastAdoptionObservation = "adoption-rolled-back;reason=" + (reason ?? "<none>") +
                ";activation=none;partnerContext=false;preparationCommands=0";
            LastInitiativeObservation = LastAdoptionObservation;
            logger.Error("Paired activation rolled back an incomplete mid-encounter adoption: " +
                (reason ?? "<none>"));
        }

        // A bounded diagnostic adoption fault. It exists so the combat-mount
        // transaction's compensating path is observable in the running game rather
        // than argued from source: it makes the adoption commit refuse at its first
        // check, before any state change and before the single native partner
        // preparation, exactly as a late invalidation would.
        //
        // It writes nothing and cannot widen anything: it arms only for two exact
        // distinct actors while the relationship is unmounted and the paired
        // lifecycle is enabled, only one may be armed, it is bound to those exact
        // actor identities, it is consumed by the first matching adoption commit,
        // and disposing it disarms it.
        private AdoptionFault adoptionFault;

        internal long AdoptionFaultConsumedCount { get; private set; }

        internal IDisposable ArmMidEncounterAdoptionFault(UnitEntityData rider, UnitEntityData mount)
        {
            if (!PairedLifecycleEnabled)
            {
                throw new InvalidOperationException("A diagnostic adoption fault requires the paired lifecycle.");
            }
            if (relationship.State != RelationshipState.Unmounted || activation != null || partnerContext != null)
            {
                throw new InvalidOperationException("A diagnostic adoption fault arms only on an idle unmounted pair.");
            }
            if (rider == null || mount == null || ReferenceEquals(rider, mount))
            {
                throw new InvalidOperationException("A diagnostic adoption fault requires two exact distinct actors.");
            }
            if (adoptionFault != null)
            {
                throw new InvalidOperationException("A diagnostic adoption fault is already armed.");
            }
            adoptionFault = new AdoptionFault(this, rider.UniqueId, mount.UniqueId);
            return adoptionFault;
        }

        private sealed class AdoptionFault : IDisposable
        {
            private readonly MountedPairTurnParticipant owner;
            internal readonly string RiderId;
            internal readonly string MountId;
            internal bool Consumed;

            internal AdoptionFault(MountedPairTurnParticipant owner, string riderId, string mountId)
            {
                this.owner = owner;
                RiderId = riderId;
                MountId = mountId;
            }

            public void Dispose()
            {
                if (ReferenceEquals(owner.adoptionFault, this)) { owner.adoptionFault = null; }
            }
        }

        private string ConsumeAdoptionFault(UnitEntityData rider, UnitEntityData mount)
        {
            var fault = adoptionFault;
            if (fault == null || fault.Consumed ||
                !string.Equals(fault.RiderId, rider?.UniqueId, StringComparison.Ordinal) ||
                !string.Equals(fault.MountId, mount?.UniqueId, StringComparison.Ordinal))
            {
                return null;
            }
            fault.Consumed = true;
            AdoptionFaultConsumedCount++;
            return "Injected diagnostic adoption fault: the planned encounter adoption was refused.";
        }

        // The adoption authority the relationship service binds. These are thin
        // explicit forwarders so the four operations above keep their internal
        // surface and their exact pinned signatures.
        bool IMidEncounterAdoptionAuthority.TryPlanMidEncounterAdoption(
            UnitEntityData rider, UnitEntityData mount,
            out MidEncounterAdoptionPlan plan, out string refusal) =>
            TryPlanMidEncounterAdoption(rider, mount, out plan, out refusal);

        bool IMidEncounterAdoptionAuthority.RevalidateMidEncounterAdoptionPlan(
            MidEncounterAdoptionPlan plan, UnitEntityData rider, UnitEntityData mount, out string refusal) =>
            RevalidateMidEncounterAdoptionPlan(plan, rider, mount, out refusal);

        string IMidEncounterAdoptionAuthority.AdoptRunningEncounter(
            MidEncounterAdoptionPlan plan, UnitEntityData rider, UnitEntityData mount) =>
            AdoptRunningEncounter(plan, rider, mount);

        void IMidEncounterAdoptionAuthority.RollbackMidEncounterAdoption(string reason) =>
            RollbackMidEncounterAdoption(reason);

        private void ArmPairedEncounter(UnitEntityData rider, UnitEntityData mount)
        {
            if (!UnifiedMountedTurnPolicy.ShouldArmPairedEncounter(PairedLifecycleEnabled, rider != null, mount != null,
                    rider?.IsInCombat ?? false, mount?.IsInCombat ?? false, Game.Instance?.Player?.IsInCombat ?? true)) return;
            // An unsettled charge can hold back native's end of the last fight. Its turn still stands then, and a start refuses to replace it.
            if (Game.Instance.TurnBasedCombatController?.CurrentTurn != null) return;
            armedRider = rider;
            armedMount = mount;
            activationSession = Game.Instance.Player;
            LastInitiativeObservation = "armed-before-encounter;rider-principal=" + rider.UniqueId;
        }

        // Travel-encounter repair: a pair re-attached by the retained-intent restore (RestoreSavedPair raises no
        // MountedPairActivated) is armed at once by the same out-of-combat arming MaintainPairedLifetime uses, so a native
        // combat start later in the same native tick finds it ready for paired initiative. Outside combat only (the arming
        // checks it); it prepares no actor and writes no native resource. True when the current pair is armed.
        internal bool ArmRestoredPairOutsideCombat()
        {
            if (activation == null && relationship.State == RelationshipState.Mounted)
                ArmPairedEncounter(relationship.Rider, relationship.Mount);
            return activation == null && armedRider != null && ReferenceEquals(armedRider, relationship.Rider) &&
                ReferenceEquals(armedMount, relationship.Mount);
        }

        // Native has just shut its turn-based combat down (CombatController.HandleCombatEnd), or an unsettled charge holds that end back
        // and the next start may replace it for good: nothing of the old fight may reach the next one either way. When a scene ends a fight, that happens
        // as Default mode comes back, and the same Game.Tick may start the next fight: no mod update runs between the two, and during
        // the scene the party still counted as fighting. So the ordinary out-of-combat maintenance runs here, before the next roster.
        // It is only that: a mode change inside a fight leaves the party fighting and changes nothing; no actor is prepared here.
        internal void CompleteNativeEncounterEnd()
        {
            if (disposed || !PairedLifecycleEnabled || Game.Instance?.Player == null || Game.Instance.Player.IsInCombat) return;
            var exclusion = pendingSplitMount?.UniqueId;
            MaintainPairedLifetime();
            if (relationship.State != RelationshipState.Mounted && exclusion == null) return;
            TryObserve(logger.Info, () => "Paired encounter end settled: rider=" + (relationship.Rider?.UniqueId ?? "none") + ";mount=" + (relationship.Mount?.UniqueId ?? "none") +
                ";armed=" + (armedRider != null && armedRider == relationship.Rider && armedMount == relationship.Mount) +
                ";riderInCombat=" + (relationship.Rider?.IsInCombat ?? false) + ";mountInCombat=" + (relationship.Mount?.IsInCombat ?? false) +
                ";activation=" + (activation?.Identity ?? "none") + ";releasedExclusion=" + (exclusion ?? "none") + ";frame=" + UnityEngine.Time.frameCount);
        }

        // A failing observation never decides a native boundary: a deferred one would keep that fault and hold the fight.
        private static void TryObserve(Action<string> write, Func<string> line)
        {
            try { write(line()); }
            catch (Exception) { }
        }

        // Native still holds this pair's own unfinished turn: only an end of the fight that an unsettled charge holds back leaves it standing.
        private bool OldTurnStands => activation?.Boundary != null && !activation.Finalized &&
            ReferenceEquals(Game.Instance?.TurnBasedCombatController?.CurrentTurn, activation.Boundary);

        // The turn ends as native ends it: costs, orders and the partner's context (FinishPairedActivation follows from End).
        private void EndPairedBoundary()
        {
            var boundary = activation?.Boundary;
            if (boundary == null || activation.Finalized) return;
            boundary.ForceToEnd();
            NativeEnd.Invoke(boundary, null);
        }

        // The party's start or end of a fight is about to reach native, which drops its current turn without ending it. The removals end the
        // pair's turn first, unless a held-back end was replaced. This comes before native decides: with turns switched off it starts nothing.
        // A mode change that was held back before it has ended the turn, but left the pair of that ended fight in place.
        internal void SettleOldTurn()
        {
            if (!PairedLifecycleEnabled || activation == null || !OldTurnStands && !ReferenceEquals(activation, endedEncounter)) return;
            try { EndPairedBoundary(); }
            finally { RetirePairedParticipation(); }
            LastSplitObservation = "held-back-end-superseded";
        }

        internal void BeginNativeEncounter(CombatController controller, bool isPartyCombatStateChanged)
        {
            if (!UnifiedMountedTurnPolicy.ShouldOwnNativeEncounterStart(PairedLifecycleEnabled, activation != null,
                    armedRider != null && armedMount != null, activationSession == Game.Instance?.Player,
                    relationship.State == RelationshipState.Mounted, relationship.Rider == armedRider && relationship.Mount == armedMount))
            {
                // Without an activation native schedules the two apart and the rider's mounted attacks are refused: say so once, here.
                if (PairedLifecycleEnabled && activation == null && relationship.State == RelationshipState.Mounted)
                {
                    // The held-back end of the last fight kept the pair from being registered in time. In a fight that only begins now nobody
                    // has been asked for a turn, so the pair may share its first one (ResumePairedEncounter), once the old costs have run out.
                    // Native still holds the ended turn of the old fight here and lets go of it before it asks anybody.
                    // A fight that has already run in real time has no such round: the pair shares from the next one on.
                    apartRound = preparedRound = isPartyCombatStateChanged ? -1 : (int?)null;
                    TryObserve(logger.Warning, () => "Mounted pair enters a native encounter without paired turns: rider=" + relationship.Rider?.UniqueId +
                        ";mount=" + relationship.Mount?.UniqueId + ";armedRider=" + (armedRider?.UniqueId ?? "none") + ";armedMount=" + (armedMount?.UniqueId ?? "none") +
                        ";sameSession=" + (activationSession == Game.Instance?.Player) + ";nativeCombatStart=" + isPartyCombatStateChanged +
                        ";split=" + LastSplitObservation + ";frame=" + UnityEngine.Time.frameCount);
                }
                return;
            }
            // The relationship was armed outside combat. This hook precedes the
            // controller roster and first native selection, including fixture TB entry.
            if (controller.CurrentTurn != null) throw new InvalidOperationException("Paired ownership cannot replace a running native turn.");
            activation = new PairedActivation<UnitEntityData, TurnController>(armedRider, armedMount);
            // Adopting an encounter that has already run in RT cannot manufacture
            // an immediate round/reaction grant. Native time must first advance a
            // whole resource period, and both actors' real debt must recover.
            pairedRenewalNotBefore = isPartyCombatStateChanged ? 0 :
                Game.Instance.TimeController.GameTime.Ticks + TimeSpan.TicksPerSecond * 6;
            // In a fight that only begins nobody has been prepared.
            preparedRound = isPartyCombatStateChanged ? -1 : (int?)null;
            LastInitiativeObservation = "encounter-owned;identity=" + activation.EncounterId +
                ";principal=" + armedRider.UniqueId + ";nativeCombatStart=" + isPartyCombatStateChanged;
        }

        // A pair that lost its shared turn in a fight that goes on (one of the two left it, or it began unregistered) and is together again.
        // Null when it is not to be shared at all. True once both have been in the fight since before this native round began.
        private bool? TogetherSinceLastRound()
        {
            var controller = Game.Instance?.TurnBasedCombatController;
            var rider = relationship.Rider; var mount = relationship.Mount;
            if (!PairedLifecycleEnabled || activation != null || partnerContext != null || controller?.Initialized != true ||
                relationship.State != RelationshipState.Mounted || rider == null || mount == null)
            {
                apartRound = null;
                if (activation == null || relationship.State != RelationshipState.Mounted) preparedRound = null;
                return null;
            }
            var round = controller.RoundNumber;
            // An unknown past counts as apart: one of them may already have acted in this round.
            if (!rider.IsInCombat || !mount.IsInCombat || apartRound == null || round < apartRound) apartRound = round;
            return round > apartRound;
        }

        // They came together in the middle of this round: neither has been prepared in it, and native still has to ask for both.
        private bool BothTurnsStillAhead(CombatController controller, int now)
        {
            if (preparedRound == null || preparedRound >= controller.RoundNumber || !relationship.Rider.IsInCombat || !relationship.Mount.IsInCombat) return false;
            var order = NativeCombatTurnPersistence.Order(controller);
            return now >= 0 && new[] { relationship.Rider, relationship.Mount }.All(unit =>
            {
                var place = order.FindIndex(info => info.Unit == unit);
                // Until its initiative is rolled native may still move it, also to a place that has passed.
                return place >= now && order[place].InitiativeProcessed && !order[place].Surprised && !NativeCombatTurnPersistence.ActsInSurpriseRound(order[place]);
            });
        }

        // Native asks for its next actor, and in this round neither of the two has been asked for: nobody's turn is taken back or given twice.
        // From here it is an ordinary paired fight. It prepares nobody: native's own next turn of the rider does, once both have recovered.
        private void ResumePairedEncounter(CombatController.TBUnitInfo candidate)
        {
            var together = TogetherSinceLastRound();
            var controller = Game.Instance.TurnBasedCombatController;
            if (together == null || together == false && !BothTurnsStillAhead(controller, NativeCombatTurnPersistence.Order(controller).IndexOf(candidate))) return;
            if (pendingSplitMount != null || combat.HasActiveCommand || combat.HasChargeOwnership || combat.HasActiveGroundMovement)
            {
                // This candidate may now act alone, so the whole round is lost for sharing.
                apartRound = preparedRound = Game.Instance.TurnBasedCombatController.RoundNumber;
                return;
            }
            armedRider = relationship.Rider; armedMount = relationship.Mount;
            activationSession = Game.Instance.Player;
            activation = new PairedActivation<UnitEntityData, TurnController>(armedRider, armedMount);
            // Both already have costs in this fight, and the shared turn waits for the later of them. A pair that owes nothing in a fight that only
            // begins (BeginNativeEncounter) has the first turn of any new fight instead, by its rider's initiative.
            pairedRenewalNotBefore = apartRound == -1 && !Owes(armedRider) && !Owes(armedMount) ? 0 : Math.Max(1, Game.Instance.TimeController.GameTime.Ticks);
            splitReleaseRound = -1; resumingContext = null; apartRound = null;
            LastInitiativeObservation = "encounter-rejoined;identity=" + activation.EncounterId + ";principal=" + armedRider.UniqueId;
            TryObserve(logger.Info, () => "Paired turns resumed in a running fight: rider=" + armedRider.UniqueId + ";mount=" + armedMount.UniqueId +
                ";round=" + Game.Instance.TurnBasedCombatController.RoundNumber + ";riderReadyIn=" + armedRider.GetTimeToNextTurn() +
                ";mountReadyIn=" + armedMount.GetTimeToNextTurn());
        }

        // The same question for the tracker, asked ahead and without deciding anything: would native's next question to one of the two bind them?
        private bool WillResumePairedEncounter(UnitEntityData unit)
        {
            var controller = Game.Instance?.TurnBasedCombatController;
            var rider = relationship.Rider; var mount = relationship.Mount;
            if (activation != null || partnerContext != null || pendingSplitMount != null || controller?.Initialized != true || relationship.State != RelationshipState.Mounted ||
                rider == null || mount == null || unit != mount || !rider.IsInCombat || !mount.IsInCombat ||
                combat.HasActiveCommand || combat.HasChargeOwnership || combat.HasActiveGroundMovement) return false;
            if (controller.RoundNumber > apartRound) return true;
            var asked = controller.CurrentTurn?.Unit ?? NativeNextCandidate(controller);
            return BothTurnsStillAhead(controller, NativeCombatTurnPersistence.Order(controller).FindIndex(info => info.Unit == asked) + 1);
        }

        private static bool Owes(UnitEntityData unit) => unit.CombatState.Cooldown.StandardAction > 0f || unit.CombatState.Cooldown.MoveAction > 0f;

        internal bool SuppressPairedCandidate(CombatController.TBUnitInfo candidate)
        {
            if (PairedLifecycleEnabled && pendingSplitMount != null)
            {
                if (Game.Instance.TurnBasedCombatController.RoundNumber > pendingSplitRound || !pendingSplitMount.IsInCombat)
                    pendingSplitMount = null;
                else if (candidate?.Unit == pendingSplitMount) return true;
            }
            ResumePairedEncounter(candidate);
            if (!PairedLifecycleEnabled || activation == null || candidate?.Unit != activation.Partner) return false;
            if (activation.Split && Game.Instance.TurnBasedCombatController.RoundNumber > splitReleaseRound)
            {
                // A new native round only releases participation. The actor still
                // waits for native readiness and receives its grant in Prepare.
                return false;
            }
            RedundantMountTurnSkipCount++;
            LastTurnCandidateObservation = "candidate-loop-excluded;activation=" + activation.Identity +
                ";mount=" + candidate.Unit.UniqueId;
            return true;
        }

        // Presentation mirror of SuppressPairedCandidate without its bookkeeping: the
        // tracker omits exactly the actor the native candidate loop will not schedule,
        // also while a pair waits to be bound by that loop (ResumePairedEncounter),
        // and shows it again from the round in which native scheduling releases it.
        internal bool HidesPairedTrackerEntry(UnitEntityData unit)
        {
            if (!PairedLifecycleEnabled || unit == null) return false;
            var round = Game.Instance.TurnBasedCombatController.RoundNumber;
            if (unit == pendingSplitMount) return round <= pendingSplitRound && pendingSplitMount.IsInCombat;
            if (activation == null) return WillResumePairedEncounter(unit);
            if (unit != activation.Partner) return false;
            return !activation.Split || round <= splitReleaseRound;
        }

        private bool BeginPairedPreparation(TurnController turn)
        {
            if (turn != null && (turn.Unit == relationship.Rider || turn.Unit == relationship.Mount))
                preparedRound = Game.Instance.TurnBasedCombatController.RoundNumber;
            if (activation == null || turn == null) return true;
            if (IsPartnerContext(turn))
            {
                if (!activation.BeginActorPreparation(turn.Unit, activation.Boundary)) return false;
                movementState.BeginGrantedPreparation(turn, activation.Identity);
                return true;
            }
            if (activation.Split || turn.Unit != activation.Principal ||
                !ReferenceEquals(Game.Instance.TurnBasedCombatController.CurrentTurn, turn)) return true;
            if (activation.Suspended)
            {
                if (!activation.Resume(turn)) throw new InvalidOperationException("Invalid paired native delay resume.");
                resumingContext = turn;
                LastInitiativeObservation = "native-delay-resumed-existing-grant;identity=" + activation.Identity;
                return true;
            }
            if (!activation.Begin(turn)) return false;
            nativePreparationCommands.Clear();
            if (!activation.BeginActorPreparation(turn.Unit, turn)) return false;
            movementState.BeginGrantedPreparation(turn, activation.Identity);
            return true;
        }

        private void CompletePairedPreparation(TurnController turn)
        {
            if (activation == null || activation.Split || turn == null) return;
            if (ReferenceEquals(resumingContext, turn))
            {
                resumingContext = null;
                SynchronizePartnerPhase(turn);
                return;
            }
            var actor = activation.State(turn.Unit);
            if (actor == null || !actor.Granted || actor.Prepared) return;
            activation.FinishActorPreparation(turn.Unit);
            ObservePairedCosts(turn.Unit);
            if (IsPartnerContext(turn)) { MountLedgerPrepareCount++; return; }
            if (!ReferenceEquals(activation.Boundary, turn)) return;
            DisposePartnerContext();
            // This native context supplies complete preparation and actor command
            // callbacks. It is never Start()ed, Tick()ed, selected, or CurrentTurn.
            partnerContext = new TurnController(activation.Partner);
            SurpriseContext.SetValue(partnerContext, Game.Instance.TurnBasedCombatController.IsActingSurpriseCommands(turn.Unit));
            RefreshPartnerNativeState();
            partnerContext.Prepare();
            SynchronizePartnerPhase(turn);
            logger.Info("Paired activation prepared: " + activation.Identity + ";principal=" + turn.Unit.UniqueId +
                ";partner=" + activation.Partner.UniqueId + ";native-preparations=2" + MountedTurnRestriction.Guarded(() =>
                    DescribeTurnRestriction(turn.Unit) + ";" + DescribeTurnRestriction(activation.Partner)) + ".");
        }

        // Read only: native's own answers right after its preparation of both actors.
        private string DescribeTurnRestriction(UnitEntityData unit)
        {
            // Either actor can be the turn's principal.
            var name = unit == relationship.Rider ? "rider" : "mount";
            var reason = MountedTurnRestriction.Describe(unit.IsMoveActionRestricted(), unit.IsSurprising() && !unit.IsActingSurpriseCommands(),
                unit.Descriptor.State.HasCondition(Kingmaker.UnitLogic.UnitCondition.Staggered));
            return name + "Restricted=" + (reason != null) + "(" + (reason ?? "none") + ");" + name + "Surprising=" + unit.IsSurprising() + ";" +
                name + "ActingSurprise=" + unit.IsActingSurpriseCommands() + ";" + name + "HasStandard=" + unit.HasStandardAction() +
                ";" + name + "HasMove=" + unit.HasMoveAction() + ";" + name + "HasFullRound=" + unit.HasFullRoundAction();
        }

        internal bool OwnsPartnerRoundEffects(UnitEntityData current, UnitEntityData actor)
        {
            var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            return PairedLifecycleEnabled && activation != null && turn != null &&
                current == turn.Unit && current == activation.Principal && actor == activation.Partner &&
                partnerContext?.Unit == actor && relationship.State == RelationshipState.Mounted &&
                relationship.Rider == current && relationship.Mount == actor &&
                activation.OwnsRoundEffects(actor, turn);
        }

        // The mount's own share of the pair's turn: from its native preparation until the turn ends, whoever the native current unit is.
        internal bool IsPartnerTurn(UnitEntityData actor, TurnController turn) => turn != null && actor == activation?.Partner &&
            (IsPreparingPairedActor(actor) || OwnsPartnerRoundEffects(turn.Unit, actor));

        internal bool NativeActorEligibleForCommand(UnitEntityData actor, UnitCommand command)
        {
            if (actor.IsCurrentUnit()) return true;
            var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            return OwnsNativePreparationCommand(actor, command, turn) ||
                CanAddressActor(actor, turn) && actor == activation.Partner &&
                command != null && command.Executor == actor &&
                // A cooldown-ignoring partner command is admitted only when it is a native ground move the pair owns exactly
                // (OwnsExactPairedNativeCommand below): the player's own UnitMoveTo or the pair's delegated approach move for a
                // door, a carried spell or a trap (MountedApproachMove, a UnitMoveTo). Sprint 3 r09: the exact-type test left
                // the delegated move pending for the whole rider turn, so no turn-based approach ever moved.
                (!command.IsIgnoreCooldown || command is UnitMoveTo) &&
                combat != null && combat.OwnsExactPairedNativeCommand(command);
        }

        internal void SynchronizePartnerPhase(TurnController turn)
        {
            if (!PairedLifecycleEnabled || activation == null || partnerContext == null ||
                !ReferenceEquals(turn, activation.Boundary) || activation.Split && !HasNativePreparationActivity(turn)) return;
            // A private native context has no Tick driver. Its phase follows the
            // actual principal transition so native command-end processing does
            // not return early in Preparing and omit movement cost finalization.
            if ((turn.IsActing || turn.IsEnding) && partnerContext.Status != turn.Status)
                NativeStatus.Invoke(partnerContext, new object[] { turn.Status });
        }

        internal bool HasPairedActivity(TurnController turn)
        {
            return turn.IsActed() || HasNativePreparationActivity(turn) || CanAddressActor(activation?.Partner, turn) &&
                (combat.HasActiveCommand || combat.HasActiveGroundMovement);
        }

        internal void TickPreparationConfusion(UnitConfusionController controller, TurnController turn)
        {
            if (!PairedLifecycleEnabled || activation == null || activation.State(turn.Unit) == null)
            { controller.Tick(); return; }
            if (preparingConfusionActor != null) throw new InvalidOperationException("Nested native confusion preparation.");
            preparingConfusionActor = turn.Unit;
            try
            {
                if (IsPartnerContext(turn))
                {
                    if (!IsPreparingPairedActor(turn.Unit))
                        throw new InvalidOperationException("Partner condition preparation has no pending native grant.");
                    PairedConfusionPreparation.Prepare(turn.Unit);
                }
                else NativeConfusionTick.Invoke(controller, new object[] { turn.Unit });
            }
            finally { preparingConfusionActor = null; }
        }

        private void ObservePairedCosts(UnitEntityData actor)
        {
            var state = activation?.State(actor);
            if (state == null || !state.Granted) return;
            var cooldown = actor.CombatState.Cooldown;
            state.Observe(cooldown.StandardAction, cooldown.MoveAction, cooldown.SwiftAction);
        }

        private bool PartnerHasAction(TurnController turn)
        {
            if (HasNativePreparationActivity(turn)) return true;
            if (!CanAddressActor(activation?.Partner, turn) || partnerContext == null) return false;
            // Native continuation includes its Auto End preference, remaining
            // action time, get-up exception and condition/AI completion policy.
            // An unused step alone does not override native automatic completion.
            // This runs only when the principal's native predicate would end;
            // the private context never ticks or becomes an activation driver.
            return (bool)NativeContinueActing.Invoke(partnerContext, null);
        }

        internal void ExtendPairedWaiting(TurnController turn, ref bool result)
        {
            if (!PairedLifecycleEnabled || activation == null || !ReferenceEquals(turn, activation.Boundary)) return;
            SynchronizePartnerPhase(turn);
            if (HasNativePreparationActivity(turn) || activation.Partner.IsInState && activation.Partner.IsAbleToAct() &&
                (activation.Partner.Commands.IsRunning() || combat.HasActiveCommand || combat.HasActiveGroundMovement)) result = true;
        }

        internal void ForfeitPairedActivation(TurnController turn, bool setCooldowns)
        {
            if (!PairedLifecycleEnabled || activation == null || !ReferenceEquals(turn, activation.Boundary)) return;
            if (ReferenceEquals(turn, nativeConditionForfeitContext)) return;
            if (!setCooldowns) return; // Native delay's false path is not an allocation forfeiture.
            activation.BeginEnding();
            ObservePairedCosts(turn.Unit); ObservePairedCosts(activation.Partner);
            InterruptNativePreparationCommands();
            combat.Cancel("native paired End Turn");
            if (partnerContext != null)
            {
                partnerContext.ForceToEnd();
            }
        }

        internal void EndPairedServiceParticipation()
        {
            if (!PairedLifecycleEnabled || activation == null) return;
            var boundary = activation.Boundary;
            if (boundary != null && !activation.Finalized)
            {
                // Disable/unload must finish the granted resources while the
                // native actor contexts and scoped adapters are still available.
                boundary.ForceToEnd();
                NativeEnd.Invoke(boundary, null);
            }
            nativePreparationCommands.Clear();
        }
        internal void FinishPairedActivation(TurnController turn)
        {
            if (!PairedLifecycleEnabled || activation == null || !ReferenceEquals(turn, activation.Boundary)) return;
            if (activation.Finalized) return;
            activation.BeginEnding();
            if (partnerContext != null) NativeEnd.Invoke(partnerContext, null);
            ObservePairedCosts(activation.Principal); ObservePairedCosts(activation.Partner);
            activation.EndActor(activation.Principal); activation.EndActor(activation.Partner);
            activation.FinalizeActivation();
            nativePreparationCommands.Clear();
            DisposePartnerContext();
            var identity = activation.Identity;
            TryObserve(logger.Info, () => "Paired activation ended: " + identity);
        }

        private void SplitPairedActivation(CleanupTrigger trigger) =>
            SplitPairedActivationAtRound(trigger, Game.Instance?.TurnBasedCombatController?.RoundNumber ?? -1);

        // The native round is observed once by the callback boundary. Detached
        // component probes supply that external observation without starting Unity.
        internal void SplitPairedActivationAtRound(CleanupTrigger trigger, int currentRound)
        {
            if (activation == null) { armedRider = null; armedMount = null; return; }
            ObservePairedCosts(activation.Principal); ObservePairedCosts(activation.Partner);
            // Retained owners still receive cleanup retries and life-state events.
            // Their original split already fixed the native exclusion boundary;
            // a later callback must never restart that round or grant anything.
            if (activation.Split) return;
            activation.Detach();
            splitReleaseRound = currentRound;
            LastSplitObservation = "split-retains-current-grant;activation=" + activation.Identity + ";trigger=" + trigger;
            logger.Info("Paired split retains mount participation until the next native round: " + LastSplitObservation);
        }

        // Diagnostics (preview.155 CM07-mount-load-rt measurement): every retirement of the paired activation by
        // the lifetime maintenance is recorded with the conditions that fired it, the frame and the native load
        // phase; the preview.154 real-time cold load lost its rebound activation here without any observation.
        internal long PairedLifetimeRetirementCount { get; private set; }
        internal long PairedLifetimeRetirementDeferredCount { get; private set; }
        internal string LastPairedLifetimeRetirement { get; private set; } = "none";

        // Area admission may retire a naturally completed encounter before the
        // next update. It cannot discard a live actor command, preparation or
        // split obligation, and it never clears the world expenditure ledger.
        internal bool TrySettleExplorationParticipation()
        {
            if (disposed || HasUnsettledPreparation) return false;
            if (activation == null && partnerContext == null && pendingSplitMount == null) return true;
            if (ParticipationActors.Any(actor => actor.IsInCombat || actor.Commands == null || !actor.Commands.Empty)) return false;
            MaintainPairedLifetime();
            return activation == null && partnerContext == null && pendingSplitMount == null && !HasUnsettledPreparation;
        }

        private void MaintainPairedLifetime()
        {
            var player = Game.Instance?.Player;
            var partyInCombat = player?.IsInCombat ?? false;
            if (!partyInCombat) pendingSplitMount = null;
            var sessionChanged = activationSession != null && activationSession != player;
            // A turn that native still holds is ended by the held-back removal, or by the start that replaces it. Dropping it here would lose
            // its costs and leave its orders.
            if (!partyInCombat && OldTurnStands) endedEncounter = activation;
            var encounterOver = activation != null && !partyInCombat && !OldTurnStands;
            if (sessionChanged || encounterOver)
            {
                var loading = Kingmaker.EntitySystem.Persistence.LoadingProcess.Instance?.IsLoadingInProcess ?? false;
                var description = ";sessionChanged=" + sessionChanged + ";partyInCombat=" + partyInCombat +
                    ";activation=" + (activation?.Identity ?? "none") + ";frame=" + UnityEngine.Time.frameCount + ";loading=" + loading;
                if (loading)
                {
                    // A rebound activation must not be judged "encounter over" while the native load is still
                    // restoring the party: the engine recomputes the non-serialized party combat flag from the
                    // group counters as the restored units re-enter combat. The judgement is deferred, never
                    // skipped; the same rule applies on the first tick after the load has completed.
                    PairedLifetimeRetirementDeferredCount++;
                    LastPairedLifetimeRetirement = "deferred-during-load;count=" + PairedLifetimeRetirementDeferredCount + description;
                    return;
                }
                PairedLifetimeRetirementCount++;
                LastPairedLifetimeRetirement = "retired;count=" + PairedLifetimeRetirementCount + description;
                TryObserve(logger.Info, () => "Paired lifetime retirement: " + LastPairedLifetimeRetirement);
                RetirePairedParticipation();
            }
            // Native removal can already have retired activation ownership while
            // the relationship survives combat exit. Arm the next encounter even
            // then; ArmPairedEncounter requires both actors and the party outside
            // combat and never prepares actors or writes native resources.
            if (activation == null && relationship.State == RelationshipState.Mounted)
                ArmPairedEncounter(relationship.Rider, relationship.Mount);
            TogetherSinceLastRound();
        }

        private void RetirePairedParticipation()
        {
            // Encounter participation is over. Native cooldowns continue to
            // represent any real-time recovery; removing these supplemental
            // references never clears or refunds those native costs.
            nativePreparationCommands.Clear();
            DisposePartnerContext(); activation = null; activationSession = null; endedEncounter = null;
            armedRider = null; armedMount = null; splitReleaseRound = -1; pairedRenewalNotBefore = 0; resumingContext = null;
        }

        private void DisposePartnerContext()
        {
            var context = partnerContext;
            partnerContext = null;
            pairedMovementInputContext = null;
            lastPresentedInputContext = null;
            hasMirroredGroundLimit = false;
            riderStepTarget = null; riderStepTurn = null; seatFollowsStep = false;
            mountStatesFilled = false;
            context?.Dispose();
        }
    }
}
