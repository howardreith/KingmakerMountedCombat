using System;
using System.Collections.Generic;
using System.Reflection;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Controllers.Combat;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UI.SettingsUI;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // Pair-scoped actor records survive dismount/reselection. No live synthetic
    // TurnController, rider cooldown projection, selection mutation or turn reset.
    internal sealed partial class MountedMovementStateAdapter
    {
        private sealed class Allocation
        {
            internal object Controller;
            internal int Round;
            internal long RoundStart;
            internal string GrantIdentity;
            internal bool Prepared;
            internal float MoveUsed;
            internal bool StandardUsed;
            internal MountedMovementState Movement = new MountedMovementState();
            // The turn that was last shown this step as used up although a rounding remnant is left. What it holds then is no count.
            internal TurnController StepShownSpentIn;
            // PR #70 R9-F3 (round 11): the last step tick's start position and its reserved physical bound, replaced by the steered displacement
            // the installed mover actually executed once it is observed (the next tick or allowance read).
            internal bool StepTickPending;
            internal Vector3 StepTickStart;
            internal float StepTickReserved;
            // The same movement in metres (MountedMovementStateAdapter.MountMetres.cs).
            internal readonly MoveTravelRecord MoveTravel = new MoveTravelRecord();
            internal void SettleStepTravel(Vector3 position)
            {
                if (!StepTickPending) return;
                Movement.MetresStepTravelled = StepTravelAt(position);
                StepTickPending = false;
            }
            // What settling at this position would record, without recording it.
            internal float StepTravelAt(Vector3 position)
            {
                if (!StepTickPending) return Movement.MetresStepTravelled;
                var dx = position.x - StepTickStart.x; var dz = position.z - StepTickStart.z;
                return Math.Max(0f, Movement.MetresStepTravelled - StepTickReserved + (float)Math.Sqrt(dx * dx + dz * dz));
            }
        }
        // R11-F9 (round 12): the speed facts read once at the start of a movement tick (TickDelegated); every allowance read of that tick's
        // decision and debit uses them, never a later read that could succeed or fail differently.
        private UnitEntityData speedScopeActor;
        private float speedScopePhysical, speedScopeNominal;
        private void ReadSpeeds(UnitEntityData actor, out float physical, out float nominal)
        {
            if (actor != null && ReferenceEquals(actor, speedScopeActor)) { physical = speedScopePhysical; nominal = speedScopeNominal; return; }
            physical = PhysicalSpeedOf(actor);
            nominal = NominalSpeedOf(actor);
        }
        // The speeds a mode needs: the physical speed (MaxSpeed) always; the nominal speed (CurrentSpeedMps) only for a step's native counter.
        private static bool SpeedsReadable(float physical, float nominal, bool step) => physical > 0f && (!step || nominal > 0f);
        // The nominal speed handed to the step arithmetic: an ordinary Move never uses it, a step without it gets no allowance.
        private static float NominalForMode(float physical, float nominal, bool step) => nominal > 0f ? nominal : step ? 0f : physical;
        private readonly Dictionary<UnitEntityData, Allocation> allocations = new Dictionary<UnitEntityData, Allocation>();
        // PR #70 R1-F6 (round 6): the pair's pending provisional replacement request (owned by that request, never by an allocation). It
        // applies only to a tick of the exact carrier the request installed; the request binds and releases it.
        internal IMountedFirstTickGate FirstTickGate;
        private readonly ActorAllocationLifetime<UnitEntityData, Allocation> lifetime;
        private TurnController preparingTurn;

        internal MountedMovementStateAdapter()
        {
            lifetime = new ActorAllocationLifetime<UnitEntityData, Allocation>(allocations);
        }

        internal int TrackedActorCount => allocations.Count;
        internal bool HasUnsettledPreparation => preparingTurn != null;

        internal void MaintainLifetimes()
        {
            var player = Game.Instance?.Player;
            if (player == null) return;
            if (lifetime.SynchronizeSession(player, player.GameId) != 0) preparingTurn = null;
            if (player.IsInCombat || allocations.Count == 0) return;
            var settled = new List<UnitEntityData>();
            foreach (var entry in allocations)
            {
                var actor = entry.Key;
                var cooldown = actor.CombatState?.Cooldown;
                if (cooldown == null || actor.Commands == null) continue;
                // An explicit paired grant ends with the encounter, even if
                // actor removal already disposed its activation. Native debt
                // remains on the actor and continues its normal RT recovery.
                // Dismount, selection and mode conversion are not this boundary.
                if (!actor.IsInCombat && actor.Commands.Empty && (entry.Value.GrantIdentity != null || cooldown.StandardAction <= 0f &&
                    cooldown.MoveAction <= 0f && cooldown.SwiftAction <= 0f &&
                    (entry.Value.Prepared || entry.Value.MoveUsed <= 0f)))
                    settled.Add(actor);
            }
            lifetime.RetireSettledActors(settled);
        }

        internal void RetireDestroyedActor(UnitEntityData actor)
        {
            if (actor == null) return;
            lifetime.RetireDestroyedActor(actor);
            if (preparingTurn?.Unit == actor) preparingTurn = null;
        }

        internal void RetireCompletedEncounterActor(UnitEntityData actor)
        {
            if (actor != null && !(Game.Instance?.Player?.IsInCombat ?? true) &&
                !actor.IsInCombat && actor.Commands.Empty) lifetime.RetireDestroyedActor(actor);
        }

        internal void Clear()
        {
            preparingTurn = null;
            lifetime.Clear();
        }

        internal void BeginPreparation(TurnController turn, UnitEntityData activeMount)
        {
            MaintainLifetimes();
            preparingTurn = turn != null && CombatController.IsInTurnBasedCombat() &&
                (turn.Unit == activeMount || Owns(turn.Unit)) ? turn : null;
        }

        internal void BeginGrantedPreparation(TurnController turn, string identity)
        {
            if (turn == null) return;
            MaintainLifetimes();
            var controller = Game.Instance.TurnBasedCombatController;
            allocations[turn.Unit] = new Allocation { Controller = controller, Round = controller.RoundNumber,
                RoundStart = controller.RoundStartTime.Ticks, GrantIdentity = identity };
            preparingTurn = turn;
        }

        internal void BeforeNativeRoundState(UnitCombatState state)
        {
            var turn = preparingTurn;
            if (turn == null || state?.Unit != turn.Unit ||
                Game.Instance?.TurnBasedCombatController?.CurrentTurn != turn && Get(turn.Unit).GrantIdentity == null ||
                !CombatController.IsInTurnBasedCombat()) return;
            // Exact native order: Clear -> reapply acting-command costs ->
            // reaction fields -> OnNewRound -> round/AI/fact/readiness callbacks.
            // Reconcile here, before the callbacks, without replaying any of them.
            Prepared(turn, turn.Unit);
        }

        internal void EndPreparation(TurnController turn)
        {
            if (ReferenceEquals(preparingTurn, turn)) preparingTurn = null;
        }
        private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly PropertyInfo[] TurnMovementProperties = {
            Property("TimeMoved"), Property("TimeMovedInForceMode"), Property("TimeMovedByFiveFootStep"),
            Property("MetersMovedByFiveFootStep"), Property("ImmuneAttackOfOpportunityOnDisengage") };
        private static readonly FieldInfo AiStepField = Field("m_AIUsedFiveFootStep");
        private static readonly FieldInfo AutoStopField = Field("m_AutoStopAfterFirstMoveAction");
        private static readonly FieldInfo ForceModeField = AgentField("m_IsInForceMode", 0x040011AE, typeof(bool));
        private static readonly FieldInfo SavedMinSpeedField = AgentField("m_SavedMinSpeed", 0x040011B6, typeof(float?));
        private static readonly FieldInfo MinSpeedField = AgentField("m_MinSpeed", 0x040011CB, typeof(float));
        private static readonly FieldInfo WarmupField = AgentField("m_WarmupTime", 0x04001191, typeof(float));
        private static readonly FieldInfo SlowdownField = AgentField("m_SlowDownTime", 0x040011AC, typeof(float));

        internal bool Owns(UnitEntityData actor) => actor != null && allocations.ContainsKey(actor);

        // Diagnostic read without lifetime maintenance: a copy, never the live record.
        internal MountedMovementState PeekMovement(UnitEntityData actor)
        {
            Allocation allocation;
            if (actor == null || !allocations.TryGetValue(actor, out allocation)) return null;
            var movement = allocation.Movement;
            return new MountedMovementState { TimeMoved = movement.TimeMoved, TimeForced = movement.TimeForced,
                TimeStepped = movement.TimeStepped, MetresStepped = movement.MetresStepped, StepImmune = movement.StepImmune,
                AiStep = movement.AiStep, AutoStopPending = movement.AutoStopPending };
        }

        internal void ResetTransientStepImmunity(TurnController context)
        {
            if (context == null) return;
            Allocation allocation;
            if (allocations.TryGetValue(context.Unit, out allocation)) allocation.Movement.StepImmune = false;
            TurnMovementProperties[4].SetValue(context, false, null);
        }

        internal static void MarkStepImmune(TurnController context) => TurnMovementProperties[4].SetValue(context, true, null);

        private Allocation Get(UnitEntityData mount)
        {
            MaintainLifetimes();
            var controller = Game.Instance.TurnBasedCombatController;
            Allocation allocation;
            if (!allocations.TryGetValue(mount, out allocation) || allocation.Controller != controller ||
                allocation.GrantIdentity == null &&
                (allocation.Round != controller.RoundNumber || allocation.RoundStart != controller.RoundStartTime.Ticks))
            {
                allocation = new Allocation { Controller = controller, Round = controller.RoundNumber,
                    RoundStart = controller.RoundStartTime.Ticks };
                allocations[mount] = allocation;
            }
            return allocation;
        }

        internal void ObserveNativeMovement(TurnController turn, UnitEntityData mount)
        {
            if (turn == null || turn.Unit != mount || mount == null || !CombatController.IsInTurnBasedCombat()) return;
            var allocation = Get(mount);
            allocation.MoveUsed = Math.Max(allocation.MoveUsed, mount.CombatState.Cooldown.MoveAction);
            allocation.StandardUsed |= mount.CombatState.Cooldown.StandardAction > 0f;
            var state = allocation.Movement;
            state.TimeMoved = turn.TimeMoved;
            state.TimeForced = turn.TimeMovedInForceMode;
            state.TimeStepped = turn.TimeMovedByFiveFootStep;
            // A step shown as used up is not read back: the count stays what was charged.
            if (!ShowsSpentStep(allocation, turn)) state.MetresStepped = turn.MetersMovedByFiveFootStep;
            state.StepImmune = turn.ImmuneAttackOfOpportunityOnDisengage;
            state.AiStep = (bool)AiStepField.GetValue(turn);
            state.AutoStopPending = (bool)AutoStopField.GetValue(turn);
        }

        internal void ObserveAction(UnitCommand command)
        {
            if (command?.Executor == null || !Owns(command.Executor) || !CombatController.IsInTurnBasedCombat()) return;
            var allocation = Get(command.Executor);
            allocation.StandardUsed |= command.Executor.CombatState.Cooldown.StandardAction > 0f;
            allocation.MoveUsed = Math.Max(allocation.MoveUsed, command.Executor.CombatState.Cooldown.MoveAction);
        }

        internal void Prepared(TurnController turn, UnitEntityData activeMount)
        {
            if (turn == null || !CombatController.IsInTurnBasedCombat() ||
                turn.Unit != activeMount && !Owns(turn.Unit)) return;
            var mount = turn.Unit;
            var allocation = Get(mount);
            if (allocation.GrantIdentity != null)
            {
                // Native Clear and acting-command reapplication have run once at
                // this explicit grant. Previous grant floors must not be restored.
                allocation.MoveUsed = mount.CombatState.Cooldown.MoveAction;
                allocation.StandardUsed = mount.CombatState.Cooldown.StandardAction > 0f;
            }
            // A native allocation remains authoritative. Only expenditure made
            // within this native epoch survives its later Prepare; no early refresh.
            mount.CombatState.Cooldown.MoveAction = Math.Max(mount.CombatState.Cooldown.MoveAction, allocation.MoveUsed);
            if (allocation.StandardUsed) mount.CombatState.Cooldown.StandardAction = Math.Max(6f, mount.CombatState.Cooldown.StandardAction);
            allocation.Prepared = true;
            allocation.MoveUsed = mount.CombatState.Cooldown.MoveAction;
            var state = allocation.Movement;
            TurnMovementProperties[0].SetValue(turn, state.TimeMoved, null);
            TurnMovementProperties[1].SetValue(turn, state.TimeForced, null);
            TurnMovementProperties[2].SetValue(turn, state.TimeStepped, null);
            TurnMovementProperties[3].SetValue(turn, state.MetresStepped, null);
            TurnMovementProperties[4].SetValue(turn, state.StepImmune, null);
            AiStepField.SetValue(turn, state.AiStep);
            AutoStopField.SetValue(turn, state.AutoStopPending);
        }

        // attacker: whose ordered attack the mount is carried to, its rider's or its own; null for any other movement.
        internal string TickDelegated(TurnController inputTurn, UnitEntityData mount, ref float deltaTime, UnitEntityData attacker = null)
        {
            var allocation = Get(mount);
            // PR #70 R1-F6 (round 6): the carrier of a provisional replacement request reaches its first tick here, with this frame's actual
            // delta (UnitMoveController.Tick passes TimeController.DeltaTime). Its allowance is what Advance would grant for it under the
            // selected limit (MountedMovementState.Remaining, clamped by the tick); the request decides BEFORE any debit. A refusal (or a
            // commit in place) zeroes the tick, so nothing moves and nothing is debited.
            // Round 10 (R9-F3/R9-F4/R9-F5): the agent's own speed (MaxSpeed) converts time and distance for the allowance, the step ledger and the
            // debit, as native's shift does; a speed that cannot be read (a throwing getter included) is contained here: a gated carrier is then
            // refused by its decision and any other tick gets no movement (never an assumed speed).
            var physicalSpeed = PhysicalSpeedOf(mount);
            // R9-F3 (round 11): the installed step counter's unit (CurrentSpeedMps); the previous step tick's steered displacement settles first.
            var nominalSpeed = NominalSpeedOf(mount);
            // R11-F9 (round 12): the speeds this tick's mode requires are validated here, before any decision, and the same facts price the
            // decision's allowance reads and the debit (an ordinary Move does not need CurrentSpeedMps).
            var stepMode = inputTurn.EnabledFiveFootStep;
            var speedsReadable = SpeedsReadable(physicalSpeed, nominalSpeed, stepMode);
            var nominalUsed = NominalForMode(physicalSpeed, nominalSpeed, stepMode);
            allocation.SettleStepTravel(mount.Position);
            allocation.MoveTravel.Settle(mount.Position);
            speedScopeActor = mount; speedScopePhysical = physicalSpeed; speedScopeNominal = nominalSpeed;
            try
            {
            var gatedTick = false;
            var approvedTick = float.NaN;
            var frameDelta = deltaTime;
            // PR #70 round 16 (R13-F5, R15-F1, R15-F2): the executable current tick is resolved BEFORE any decision or debit. A step tick's
            // permitted duration (the frame's delta within the allocation's Remaining, the limit Advance applies) is shortened to the longest
            // duration whose installed tick (the waypoint native selects at that duration, skipping included; its steering; endpoint completion
            // only on a selected last segment) settles within the physical step remainder (StepExecutableTick). A gated carrier's decision then
            // evaluates exactly that executable tick (its allowance and its tick: a step's native-counter finality is judged for the duration
            // actually executed), with the same physical remainder for every candidate; after a commit the approved duration is returned and
            // debited unchanged. Ordinary movement (and its NearTheEnd borrowed time) is unchanged.
            var stepTravelLeft = float.PositiveInfinity;
            var endpointDetail = "";
            // Round 17 follow-up (R14-F2 single-read rule): the steering facts of this tick are read ONCE here and serve both the step bound and
            // the first-tick decision; neither reads a speed or steering input again.
            var steering = ReadSteeringFacts(mount.View?.AgentASP);
            if (stepMode && speedsReadable && deltaTime > 0f)
            {
                var stepAgent = mount.View?.AgentASP;
                if (stepAgent != null && !(bool)ForceModeField.GetValue(stepAgent))
                {
                    stepTravelLeft = Math.Max(0f, TurnController.MetersOfFiveFootStep - allocation.Movement.MetresStepTravelled);
                    var permitted = Math.Max(0f, Math.Min(deltaTime, allocation.Movement.Remaining(physicalSpeed, nominalUsed, TurnController.MetersOfFiveFootStep,
                        Math.Max(mount.CombatState.Cooldown.MoveAction, allocation.MoveUsed), allocation.StandardUsed || mount.UsedStandardAction(),
                        mount.IsMoveActionRestricted(), true, inputTurn.EnabledSingleActionMove)));
                    // Round 22 (R20-F1): each result of the step bound is handled explicitly. Bounded: the verified executable duration (at most
                    // the permitted one) is the tick. Unestablished: the executable displacement could not be established (steering unreadable
                    // or not modelled, no readable path, a search finding no representable legal move, or a fault while establishing it): no
                    // movement and no debit this tick; the hook's zero return takes native's denial branch, which ends the step promptly.
                    // NoBoundApplies: the ordinary limits (Advance) only. No result lets the frame's own delta through unverified.
                    var executable = 0f;
                    string stepDetail;
                    StepBound bound;
                    try { bound = StepExecutableTick(stepAgent, steering, mount.Position, stepTravelLeft, physicalSpeed, permitted, out executable, out stepDetail); }
                    catch (Exception error)
                    {
                        bound = StepBound.Unestablished;
                        executable = 0f;
                        stepDetail = ";stepExecutable(fault=" + error.GetType().Name + ";tick=0;result=Unestablished)";
                    }
                    endpointDetail = stepDetail;
                    switch (bound)
                    {
                        case StepBound.Bounded: deltaTime = Math.Min(deltaTime, executable); break;
                        case StepBound.Unestablished: deltaTime = 0f; break;
                        case StepBound.NoBoundApplies: break;
                        default: deltaTime = 0f; break;
                    }
                }
                else if (stepAgent == null)
                {
                    // Round 22 (R20-F1): a step tick whose agent cannot be read has no established displacement: no movement, no debit.
                    deltaTime = 0f;
                    endpointDetail = ";stepExecutable(agent-unavailable;tick=0;result=Unestablished)";
                }
                // A forced line (a charge's) is not an applicable delegated step: NoBoundApplies, its own semantics unchanged.
            }
            var gate = FirstTickGate;
            if (gate != null && gate.Carrier != null && ReferenceEquals(mount.Commands?.GetCommand(UnitCommand.CommandType.Move), gate.Carrier))
            {
                var gateRemaining = allocation.Movement.Remaining(physicalSpeed > 0f ? physicalSpeed : 0f, nominalUsed, TurnController.MetersOfFiveFootStep,
                    Math.Max(mount.CombatState.Cooldown.MoveAction, allocation.MoveUsed), allocation.StandardUsed || mount.UsedStandardAction(),
                    mount.IsMoveActionRestricted(), inputTurn.EnabledFiveFootStep, inputTurn.EnabledSingleActionMove);
                // Round 9 (R8-F6): the installed shift is MaxSpeed x the delta this hook returns (MountedAgentSteering). Round 17 (R16-F4): the
                // decision receives the permitted DURATION exactly as this hook would return it and the MaxSpeed captured for this tick (NaN when
                // unreadable: the decision refuses any moving commit), and approves a duration that is returned as it is (no metres round trip).
                var frameAllowance = Math.Max(0f, Math.Min(frameDelta, gateRemaining));
                var allowedTick = Math.Max(0f, Math.Min(deltaTime, gateRemaining));
                var allowedMetres = speedsReadable ? allowedTick * physicalSpeed : float.NaN;   // reporting only
                string gateDetail;
                float decidedTick;
                var verdict = gate.Decide(inputTurn, allowedTick, deltaTime, speedsReadable ? physicalSpeed : float.NaN, steering, stepTravelLeft, frameAllowance, out decidedTick, out gateDetail);
                // PR #70 R6-F2 (round 8): a commit on the restricted tick grants only the travel to its predicted stop; the tick is shortened to
                // it (the agent moves and is debited exactly that), so the stop never depends on how the agent would round a waypoint.
                // R11-F5 (round 12): the duration the decision approved is the duration returned and debited, also inside native's NearTheEnd
                // endpoint correction (which may not lengthen this approved tick; later ticks keep the native tolerance).
                if (verdict == MountedFirstTickVerdict.Commit && physicalSpeed > 0f)
                {
                    // The approved duration is one of the decision's candidates (each at most the permitted duration): returned as it is.
                    approvedTick = decidedTick;
                    deltaTime = Math.Min(deltaTime, Math.Max(0f, decidedTick));
                    gatedTick = true;
                }
                if (verdict != MountedFirstTickVerdict.Commit)
                {
                    var tick = frameDelta;
                    deltaTime = 0f;
                    return "mountMove=first-tick-" + (verdict == MountedFirstTickVerdict.Refuse ? "refused" : verdict == MountedFirstTickVerdict.Defer ? "deferred" : "committed-in-place") + ";tick=" + tick.ToString("R") +
                        ";allowedTick=" + allowedTick.ToString("R") + ";allowedMetres=" + allowedMetres.ToString("R") + ";frameAllowance=" + frameAllowance.ToString("R") + endpointDetail + ";" + gateDetail;
                }
            }
            if (!speedsReadable)
            {
                var tick = deltaTime;
                deltaTime = 0f;
                return "mountMove=speed-unreadable;tick=" + tick.ToString("R");
            }
            // A way may name the place it starts from twice. The first tick then moves nobody, and a whole frame of a ride to an enemy would be
            // charged for standing still, which can be the frame the blow needs. As for a step, the shortest tick is granted there.
            if (!stepMode && !gatedTick && attacker != null && deltaTime > 0f && PassesItsPoint(mount, steering, physicalSpeed, deltaTime))
                deltaTime = Math.Min(deltaTime, PairedAttackClickProbe.StepMarginMetres / physicalSpeed);
            var cooldown = mount.CombatState.Cooldown;
            var before = cooldown.MoveAction;
            // Within a prepared allocation native time passing must not turn an
            // already-spent Standard into a second mounted movement conversion.
            var standardUsed = allocation.StandardUsed || mount.UsedStandardAction();
            var used = Math.Max(before, allocation.MoveUsed);
            float debit;
            var agent = mount.View.AgentASP;
            var forced = (bool)ForceModeField.GetValue(agent);
            var nearEnd = agent.NearTheEnd && !gatedTick;
            // Native lends the last few centimetres of a way the whole frame. At the end of the first Move that loan would take the Standard action
            // that the mount's own attack needs on arrival, although the rest of the Move brings it there. The tick ends with the Move instead.
            if (ReferenceEquals(attacker, mount) && MountedMovementState.SecondsKeepingStandard(used, standardUsed, mount.IsMoveActionRestricted()) > 0f) nearEnd = false;
            var heldTerminal = MountedCarrierApproachLedger.ConstraintOfDelivery(agent, agent.Path);
            if (!gatedTick && !forced && !allocation.Movement.AutoStopPending && deltaTime > 0f &&
                heldTerminal is PairedAttackClickProbe.QualifiedTerminal terminal)
            {
                var remaining = allocation.Movement.Remaining(physicalSpeed, nominalUsed, TurnController.MetersOfFiveFootStep,
                    used, standardUsed, mount.IsMoveActionRestricted(), stepMode, inputTurn.EnabledSingleActionMove);
                var permitted = nearEnd && !stepMode && remaining > 0f ? deltaTime : Math.Min(deltaTime, remaining);
                if (permitted > 0f && !PairedAttackClickProbe.DeliveredTerminalAdmits(terminal, agent, mount.Position, permitted, physicalSpeed, steering))
                {
                    deltaTime = 0f;
                    return "mountMove=manufactured-terminal-refused;tick=" + permitted.ToString("R") + endpointDetail;
                }
            }
            var steppedBefore = allocation.Movement.MetresStepTravelled;
            deltaTime = allocation.Movement.Advance(deltaTime, physicalSpeed, nominalUsed,
                TurnController.MetersOfFiveFootStep, used, standardUsed, mount.IsMoveActionRestricted(),
                inputTurn.EnabledFiveFootStep, inputTurn.EnabledSingleActionMove,
                forced, nearEnd,
                SettingsRoot.Instance.AutoStopAfterFirstMoveAction.CurrentValue, out debit);
            // A forced line reaches here only as a charge, whose native shell paid for its caster and not for this mover. The
            // record never takes the Standard the mount strikes with after the charge (MountedChargeTravelPolicy).
            if (forced) debit = MountedChargeTravelPolicy.MoveDebit(deltaTime, used, mount.IsSurprising() && !mount.IsActingSurpriseCommands(),
                mount.Descriptor.State.HasCondition(Kingmaker.UnitLogic.UnitCondition.Staggered));
            // Round 16: the approved duration is returned and debited unchanged (it lies within the frame and Remaining; NearTheEnd's borrowed
            // time is excluded for it). A difference is reported, never silently absorbed.
            if (gatedTick && deltaTime != approvedTick) endpointDetail += ";approvedTickAltered=" + approvedTick.ToString("R") + "->" + deltaTime.ToString("R");
            if (allocation.Movement.MetresStepTravelled > steppedBefore)
            {
                allocation.StepTickPending = true;
                allocation.StepTickStart = mount.Position;
                allocation.StepTickReserved = allocation.Movement.MetresStepTravelled - steppedBefore;
            }
            if (!forced && !stepMode) allocation.MoveTravel.Begin(mount.Position, deltaTime, physicalSpeed);
            cooldown.MoveAction = used + debit;
            // PR #70 R13-F3 (round 17), R18-F2 (round 19): the positive tick moved the mount along the agent's current path; it is credited only to
            // the carrier whose own delivered request that path is (MountedCarrierApproachLedger), never to the Move-slot occupant, so a
            // predecessor's path moving the mount credits no new carrier. Issuance and delivery are recorded where native issues and delivers.
            if (deltaTime > 0f)
            {
                MountedCarrierApproachLedger.RecordMovement(agent, agent.Path);
                if (heldTerminal is PairedAttackClickProbe.QualifiedTerminal qualified)
                    qualified.RecordSourceWindow(agent, mount.Position, deltaTime, physicalSpeed, steering);
            }
            allocation.MoveUsed = allocation.Prepared ? cooldown.MoveAction : allocation.MoveUsed + debit;
            // Before Prepare only the new debit belongs to this allocation; an
            // old native Standard is not converted into a guessed fresh action.
            if (allocation.Prepared) allocation.StandardUsed |= mount.CombatState.Cooldown.StandardAction > 0f;
            if (deltaTime > 0f && !forced)
            {
                // Match the native allowed-movement pacing boundary. The next
                // native TickMovement restores the saved minimum speed. Skipping
                // this adds warm-up/slowdown action time to delegated short paths.
                SavedMinSpeedField.SetValue(agent, MinSpeedField.GetValue(agent));
                MinSpeedField.SetValue(agent, 1f);
                WarmupField.SetValue(agent, 0f);
                SlowdownField.SetValue(agent, 0f);
            }
            return "mountMove=" + before.ToString("R") + "->" + cooldown.MoveAction.ToString("R") +
                ";mountTime=" + allocation.Movement.TimeMoved.ToString("R") +
                ";mountStepMetres=" + allocation.Movement.MetresStepped.ToString("R") +
                ";mountStepTravelled=" + allocation.Movement.MetresStepTravelled.ToString("R") +
                ";nativePrepared=" + allocation.Prepared + ";round=" + allocation.Round +
                ";physicalDelta=" + frameDelta.ToString("R") + "->" + deltaTime.ToString("R") + (gatedTick ? ";approvedTick=True" : "") + endpointDetail;
            }
            finally { speedScopeActor = null; }
        }

        // PR #70 round 16 (R13-F5, R15-F1, R15-F2): the step-executable duration of the current tick, read from the agent's own path, cursor and
        // installed steering facts (MoveDirection, m_CombatAngularSpeed, m_Speed for skipping, m_FollowPrecomputedPath) and the shift's speed
        // (MaxSpeed): PairedAttackClickProbe.StepExecutableDuration (the installed tick at each candidate duration, SimulateTick). Round 17
        // follow-up: the steering facts are the tick's single read (ReadSteeringFacts in TickDelegated), never read again here.
        // Round 21 (R20-F1): an end within the physical remainder does not exempt the tick (an interior waypoint can carry the mount farther than
        // the end is from it; a duration limited by the nearly exhausted native counter can round its stop back onto the origin).
        // Round 22 (R20-F1): the result is explicit (StepBound) and no exemption remains:
        // - NoBoundApplies: not an applicable delegated step (a forced line, or no physical step remainder: physicalLeft +Infinity).
        // - Bounded: a verified positive executable duration (possibly the permitted one): the float-representable settled stop of the waypoint
        //   native selects at it displaces at least the 0.01 mm floor and no more than the physical remainder, the completion margin kept;
        //   the permitted duration already holds the native counter's own limit.
        // - Unestablished (executable 0): the displacement could not be established: no readable path, steering unreadable, non-combat or with
        //   a negative/non-finite combat angular speed, or a search finding no representable legal move. Whether the end is affordable plays
        //   no part.
        // A readable ZERO combat angular speed is distinct from an unreadable one. Installed TickMovement (pinned in IL by the native contract)
        // steers to Lerp(MoveDirection, toWaypoint, 0.5) by RotateTowards(m_CombatAngularSpeed x delta), and on the last segment raises the
        // angular speed by 2 x turnTime / arrivalTime with turnTime = angle / angular speed; its SlowDown returns at once in turn-based combat.
        // With 0 and any non-zero required turn that raise is 0 x Infinity (NaN) on the last segment and a zero-angle rotation that rescales
        // the shift elsewhere: not established here. Only an exactly zero required turn is established: the selected tick's unit direction to
        // its waypoint equals MoveDirection component for component, so the steering target equals MoveDirection, the angle is exactly 0, the
        // raise is skipped (0 / 0 is unordered) and the shift is MoveDirection x speed x delta, which SimulateTick computes. No angular speed
        // is invented.
        internal static StepBound StepExecutableTick(Kingmaker.View.UnitMovementAgent agent, MountedSteeringFacts steering, Vector3 position, float physicalLeft, float speed, float permitted,
            out float executable, out string detail)
        {
            executable = 0f; detail = "";
            if (float.IsPositiveInfinity(physicalLeft)) { executable = permitted; return StepBound.NoBoundApplies; }
            if (steering.Readable && steering.ForceMode) { executable = permitted; detail = ";stepExecutable(forced;result=NoBoundApplies)"; return StepBound.NoBoundApplies; }
            List<Vector3> path; int cursor; Vector2 waypoint;
            if (agent == null || !(speed > 0f) || !(permitted > 0f) || !MountedAgentSteering.TryRead(agent, out path, out cursor, out waypoint) || path == null || path.Count == 0)
            {
                detail = ";stepExecutable(physicalLeft=" + physicalLeft.ToString("R") + ";permitted=" + permitted.ToString("R") + ";path-or-speed-unavailable;tick=0;result=Unestablished)";
                return StepBound.Unestablished;
            }
            var end = path[path.Count - 1];
            var toEnd = Kingmaker.Utility.GeometryUtils.MechanicsDistance(position, end);
            var affordableEnd = toEnd <= physicalLeft;
            var angular = steering.CombatAngularSpeed;
            // Round 24 (R22-F2, R23-F1): the installed direction rule of this tick (PairedAttackClickProbe.RuleOf). A direct tick moves straight
            // toward the waypoint native selects (no steering, any angular speed); a steering tick needs combat steering with a modelled
            // angular speed (a readable zero only for an exactly forward-collinear target: TurnEstablished).
            var rule = PairedAttackClickProbe.RuleOf(steering);
            if (!steering.Readable || !rule.DirectDirection && (!steering.InCombat || float.IsNaN(angular) || float.IsInfinity(angular) || angular < 0f))
            {
                detail = ";stepExecutable(toEnd=" + toEnd.ToString("R") + ";physicalLeft=" + physicalLeft.ToString("R") + ";steering-unsupported(readable=" + steering.Readable +
                    ";inCombat=" + steering.InCombat + ";combatAngular=" + angular.ToString("R") + ");tick=0" + (affordableEnd ? ";affordableEnd" : "") + ";result=Unestablished)";
                return StepBound.Unestablished;
            }
            PairedAttackClickProbe.NativeTick selected;
            int evaluated;
            var heading = new Vector2(steering.HeadingX, steering.HeadingZ);
            // The path's next point is exactly where the mount stands (a search may name its start twice). The game's first tick then moves
            // nobody and goes on to the next point, however short it is. The search below would find no movement and end the step here
            // (docs/STEP-PREVIEW-AND-EXECUTION.md). The shortest tick is granted, so that standing still costs nothing worth naming.
            var passing = Math.Min(permitted, PairedAttackClickProbe.StepMarginMetres / speed);
            if (PairedAttackClickProbe.OnlyPassesItsPoint(PairedAttackClickProbe.SimulateTick(path, cursor, position, heading, speed, steering.AgentSpeed, angular, passing, rule, waypoint), position))
            {
                executable = passing;
                detail = ";stepExecutable(toEnd=" + toEnd.ToString("R") + ";cursor=" + cursor + ";tick=" + executable.ToString("R") + ";the next point is where the mount stands;result=Bounded)";
                return StepBound.Bounded;
            }
            var found = PairedAttackClickProbe.StepExecutableDuration(path, cursor, position, heading, speed, steering.AgentSpeed,
                angular, rule, physicalLeft, permitted, out selected, out evaluated, waypoint);
            var zeroTurn = !rule.DirectDirection && !(angular > 0f);
            // Round 23 (R22-F2): the search itself applies the exact-alignment requirement to every zero-angular-speed candidate (ClassifyStep:
            // a non-aligned candidate is TooLong, so a shorter aligned executable duration is kept); the returned tick is re-checked here.
            var aligned = PairedAttackClickProbe.TurnEstablished(selected, heading, angular);
            var established = found > 0f && (!zeroTurn || aligned);
            executable = established ? found : 0f;
            detail = ";stepExecutable(toEnd=" + toEnd.ToString("R") + ";physicalLeft=" + physicalLeft.ToString("R") + ";cursor=" + cursor + ";permitted=" + permitted.ToString("R") +
                ";tick=" + executable.ToString("R") + ";selected=" + selected + ";settledTravel=" +
                Kingmaker.Utility.GeometryUtils.MechanicsDistance(position, selected.Stop).ToString("R") + ";evaluated=" + evaluated + (affordableEnd ? ";affordableEnd" : "") +
                ";rule=" + rule + (zeroTurn ? ";zeroCombatAngular(searched=" + found.ToString("R") + ";forwardCollinear=" + aligned + ")" : "") + ";result=" + (established ? "Bounded" : "Unestablished") + ")";
            return established ? StepBound.Bounded : StepBound.Unestablished;
        }

        // Whether the shortest tick would only go on to the next point of the way, because this one is where the mount stands.
        private static bool PassesItsPoint(UnitEntityData mount, MountedSteeringFacts steering, float speed, float permitted)
        {
            List<Vector3> path; int cursor; Vector2 waypoint;
            if (!(speed > 0f) || !steering.Readable || steering.ForceMode || !MountedAgentSteering.TryRead(mount.View?.AgentASP, out path, out cursor, out waypoint) || path == null || path.Count == 0) return false;
            return PairedAttackClickProbe.OnlyPassesItsPoint(PairedAttackClickProbe.SimulateTick(path, cursor, mount.Position, new Vector2(steering.HeadingX, steering.HeadingZ), speed, steering.AgentSpeed,
                steering.CombatAngularSpeed, Math.Min(permitted, PairedAttackClickProbe.StepMarginMetres / speed), PairedAttackClickProbe.RuleOf(steering), waypoint), mount.Position);
        }

        // Round 22 (R20-F1): the explicit result of the step bound (StepExecutableTick).
        internal enum StepBound { NoBoundApplies, Bounded, Unestablished }

        // Round 17 follow-up: the installed steering facts of one tick, read once (MountedAgentSteering.TryReadSteering, contained); Readable
        // false when any is unreadable (no assumed value).
        internal static MountedSteeringFacts ReadSteeringFacts(Kingmaker.View.UnitMovementAgent agent)
        {
            Vector2 heading; float combatAngular, agentSpeed, velocitySqr; bool follow, forceMode, inCombat, firstTick, obstacles;
            // Round 24: the direction-rule facts are part of the same single read; unreadable facts leave the tick unreadable.
            if (agent == null || !MountedAgentSteering.TryReadSteering(agent, out heading, out combatAngular, out agentSpeed, out follow, out forceMode, out inCombat) ||
                !MountedAgentSteering.TryReadDirectionFacts(agent, out firstTick, out velocitySqr, out obstacles))
                return new MountedSteeringFacts { Readable = false, HeadingX = float.NaN, HeadingZ = float.NaN, CombatAngularSpeed = float.NaN, AgentSpeed = float.NaN };
            return new MountedSteeringFacts { Readable = true, HeadingX = heading.x, HeadingZ = heading.y, CombatAngularSpeed = combatAngular, AgentSpeed = agentSpeed,
                FollowPrecomputedPath = follow, ForceMode = forceMode, InCombat = inCombat, FirstTick = firstTick, VelocitySqr = velocitySqr, NavmeshObstacles = obstacles };
        }

        // The agent's own speed (MaxSpeed), contained; NaN when unreadable.
        internal static float PhysicalSpeedOf(UnitEntityData actor)
        {
            try { return MountedAgentSteering.PhysicalSpeed(actor?.View?.AgentASP); }
            catch (Exception) { return float.NaN; }
        }

        // R9-F3 (round 11): the unit's CurrentSpeedMps, the installed step counter's unit, contained; NaN when unreadable.
        internal static float NominalSpeedOf(UnitEntityData actor)
        {
            try { return actor == null ? float.NaN : actor.CurrentSpeedMps; }
            catch (Exception) { return float.NaN; }
        }

        internal void CopyGrantedMovementToContext(TurnController turn)
        {
            if (turn == null || !allocations.ContainsKey(turn.Unit)) return;
            var state = allocations[turn.Unit].Movement;
            TurnMovementProperties[0].SetValue(turn, state.TimeMoved, null);
            TurnMovementProperties[1].SetValue(turn, state.TimeForced, null);
            TurnMovementProperties[2].SetValue(turn, state.TimeStepped, null);
            // With the mount selected the game asks this turn whether a step is left. A rounding remnant, which no order may use, is none; the
            // allocation itself stays exact.
            var spent = StepIsSpent(turn.Unit) && state.MetresStepped < TurnController.MetersOfFiveFootStep;
            allocations[turn.Unit].StepShownSpentIn = spent ? turn : null;
            TurnMovementProperties[3].SetValue(turn, spent ? TurnController.MetersOfFiveFootStep : state.MetresStepped, null);
            TurnMovementProperties[4].SetValue(turn, state.StepImmune, null);
            AiStepField.SetValue(turn, state.AiStep);
            AutoStopField.SetValue(turn, state.AutoStopPending);
        }

        private static bool ShowsSpentStep(Allocation allocation, TurnController turn) =>
            ReferenceEquals(allocation.StepShownSpentIn, turn) && turn.MetersMovedByFiveFootStep == TurnController.MetersOfFiveFootStep;

        // The metres of the step that were charged, also where this turn was shown a used-up one. For a save.
        internal float ChargedStepMetres(TurnController turn)
        {
            Allocation allocation;
            return turn.Unit != null && allocations.TryGetValue(turn.Unit, out allocation) && ShowsSpentStep(allocation, turn) ? allocation.Movement.MetresStepped : turn.MetersMovedByFiveFootStep;
        }

        // The same allocation's remaining granted movement as distance (Remaining is time; native distance = time x speed).
        internal float RemainingGrantedMetres(UnitEntityData actor, bool step, bool singleMove)
        {
            Allocation allocation;
            if (actor == null || !allocations.TryGetValue(actor, out allocation) || !allocation.Prepared) return 0f;
            float speed, nominal;
            ReadSpeeds(actor, out speed, out nominal);
            if (!SpeedsReadable(speed, nominal, step)) return float.NaN;
            allocation.SettleStepTravel(actor.Position);
            return allocation.Movement.Remaining(speed, NominalForMode(speed, nominal, step), TurnController.MetersOfFiveFootStep,
                Math.Max(allocation.MoveUsed, actor.CombatState.Cooldown.MoveAction),
                allocation.StandardUsed || actor.UsedStandardAction(), actor.IsMoveActionRestricted(), step, singleMove) * speed;
        }

        // Review R6-F3: the distance the same allocation grants across one order (into the Standard conversion when the
        // native limits allow it), with the native auto-stop setting Advance itself honors.
        // PR #70 R14-F2 (round 15): stepCounterBinds is the step-counter classification computed from the SAME speed observations that priced
        // this grant (MountedMovementState.StepCounterFinal with an unbounded tick: the native counter binds the step, so a debit of it can be
        // final), carried with the priced grant so the click never rereads the speeds to classify it. Unreadable speeds price NaN (no grant)
        // and classify a step conservatively as binding (the provisional request, which changes nothing before its debit).
        internal float RemainingOrderMetres(UnitEntityData actor, bool step, bool singleMove, out bool stepCounterBinds)
        {
            stepCounterBinds = false;
            Allocation allocation;
            if (actor == null || !allocations.TryGetValue(actor, out allocation) || !allocation.Prepared) return 0f;
            // Round 10 (R9-F3/R9-F4): physical metres for an ordinary Move (time x the agent's own speed). Round 11 (R9-F3): a step's remaining
            // time is bounded by the installed counter (nominal metres / CurrentSpeedMps) and by the physical travel left (metres / MaxSpeed), so
            // the product is the physical distance the mover may still travel within both limits.
            float speed, nominal;
            ReadSpeeds(actor, out speed, out nominal);
            if (!SpeedsReadable(speed, nominal, step)) { stepCounterBinds = step; return float.NaN; }
            allocation.SettleStepTravel(actor.Position);
            stepCounterBinds = step && allocation.Movement.StepCounterFinal(speed, nominal, TurnController.MetersOfFiveFootStep, float.MaxValue);
            return allocation.Movement.RemainingAcrossOrder(speed, NominalForMode(speed, nominal, step), TurnController.MetersOfFiveFootStep,
                Math.Max(allocation.MoveUsed, actor.CombatState.Cooldown.MoveAction),
                allocation.StandardUsed || actor.UsedStandardAction(), actor.IsMoveActionRestricted(), step, singleMove,
                SettingsRoot.Instance.AutoStopAfterFirstMoveAction.CurrentValue) * speed;
        }

        // How far the actor may still walk, a step apart, and then attack by itself: at the speed of its mover, or at the one the game counts by.
        internal float MetresKeepingStandard(UnitEntityData actor, bool counted)
        {
            Allocation allocation;
            if (actor == null || !allocations.TryGetValue(actor, out allocation) || !allocation.Prepared) return 0f;
            float speed, nominal;
            ReadSpeeds(actor, out speed, out nominal);
            return MountedMovementState.SecondsKeepingStandard(Math.Max(allocation.MoveUsed, actor.CombatState.Cooldown.MoveAction),
                allocation.StandardUsed || actor.UsedStandardAction(), actor.IsMoveActionRestricted()) * (counted ? nominal : speed);
        }

        // PR #70 R1-F6: the allocation is in the state where native grants exactly one frame's tick (MountedMovementState.FirstTickOnly).
        internal bool FirstTickOnly(UnitEntityData actor, bool step, bool singleMove)
        {
            Allocation allocation;
            if (actor == null || !allocations.TryGetValue(actor, out allocation) || !allocation.Prepared) return false;
            return allocation.Movement.FirstTickOnly(Math.Max(allocation.MoveUsed, actor.CombatState.Cooldown.MoveAction),
                allocation.StandardUsed || actor.UsedStandardAction(), actor.IsMoveActionRestricted(), step, singleMove);
        }

        // PR #70 R12-F1 (round 13): whether a step tick of this length makes the native step counter final (MountedMovementState.StepCounterFinal),
        // with this tick's speed facts and the completed step travel settled first.
        internal bool StepCounterFinal(UnitEntityData actor, float tick)
        {
            Allocation allocation;
            if (actor == null || !allocations.TryGetValue(actor, out allocation) || !allocation.Prepared) return false;
            float speed, nominal;
            ReadSpeeds(actor, out speed, out nominal);
            if (!SpeedsReadable(speed, nominal, true)) return false;
            allocation.SettleStepTravel(actor.Position);
            return allocation.Movement.StepCounterFinal(speed, nominal, TurnController.MetersOfFiveFootStep, tick);
        }

        internal bool HasGrantedMovement(UnitEntityData actor, bool step, bool singleMove)
        {
            Allocation allocation;
            if (actor == null || !allocations.TryGetValue(actor, out allocation) || !allocation.Prepared) return false;
            // R11-F2 / R11-F9 (round 12): completed step travel is settled to its steered displacement before this availability check, and the
            // speeds are the contained reads the mode needs (a step without a readable CurrentSpeedMps has no allowance; an ordinary Move is time).
            float speed, nominal;
            ReadSpeeds(actor, out speed, out nominal);
            if (step && !SpeedsReadable(speed, nominal, true)) return false;
            allocation.SettleStepTravel(actor.Position);
            return allocation.Movement.Remaining(speed > 0f ? speed : 0f, NominalForMode(speed, nominal, step), TurnController.MetersOfFiveFootStep,
                Math.Max(allocation.MoveUsed, actor.CombatState.Cooldown.MoveAction),
                allocation.StandardUsed || actor.UsedStandardAction(), actor.IsMoveActionRestricted(), step, singleMove) > 0f;
        }

        // How far the actor's step can still carry it at its mover's own speed (MountedMovementState.StepMetresLeft). Without a prepared allocation or
        // readable speeds no number. The cursor asks this: it reads and never settles a step tick.
        internal float StepMetresLeft(UnitEntityData actor)
        {
            Allocation allocation;
            if (actor == null || !allocations.TryGetValue(actor, out allocation) || !allocation.Prepared) return float.NaN;
            float speed, nominal;
            ReadSpeeds(actor, out speed, out nominal);
            return !SpeedsReadable(speed, nominal, true) ? float.NaN : MountedMovementState.StepMetresLeft(allocation.Movement.MetresStepped, allocation.StepTravelAt(actor.Position),
                speed, nominal, TurnController.MetersOfFiveFootStep);
        }

        // The actor's step has nothing left but a rounding remnant (MountedMovementState.StepIsSpent). Without a prepared allocation or readable
        // speeds nothing is said. The preview asks this while the pointer moves: it reads and never settles a step tick.
        internal bool StepIsSpent(UnitEntityData actor)
        {
            Allocation allocation;
            if (actor == null || !allocations.TryGetValue(actor, out allocation) || !allocation.Prepared) return false;
            float speed, nominal;
            ReadSpeeds(actor, out speed, out nominal);
            return SpeedsReadable(speed, nominal, true) && MountedMovementState.StepIsSpent(allocation.Movement.MetresStepped, allocation.StepTravelAt(actor.Position),
                speed, nominal, TurnController.MetersOfFiveFootStep);
        }

        internal float MoverSpeed(UnitEntityData actor) => PhysicalSpeedOf(actor);

        private static PropertyInfo Property(string name) => typeof(TurnController).GetProperty(name, Flags) ??
            throw new MissingMemberException(typeof(TurnController).FullName, name);
        private static FieldInfo Field(string name) => typeof(TurnController).GetField(name, Flags) ??
            throw new MissingFieldException(typeof(TurnController).FullName, name);
        private static FieldInfo AgentField(string name, int token, Type fieldType)
        {
            var field = typeof(UnitMovementAgent).GetField(name, Flags);
            if (field == null || field.MetadataToken != token || field.FieldType != fieldType)
                throw new MissingFieldException(typeof(UnitMovementAgent).FullName, name);
            return field;
        }
    }
}
