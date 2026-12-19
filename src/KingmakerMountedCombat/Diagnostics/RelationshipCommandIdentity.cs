using System;

namespace KingmakerMountedCombat.Diagnostics
{
    // Immutable identity of one native request. A process does not exist at Init/click;
    // the complete identity is frozen when native OnAction creates it. Earlier samples
    // are compared by reference to its command and shell, never filled in retroactively.
    internal sealed class RelationshipCommandIdentity
    {
        internal RelationshipCommandIdentity(object command, string control, object process,
            object context, string caster, string target, long generation, string action, string ability)
        {
            Command = command; Control = control; Process = process; Context = context;
            Caster = caster; Target = target; Generation = generation; Action = action; Ability = ability;
        }
        internal readonly object Command;
        internal readonly string Control;
        internal readonly object Process;
        internal readonly object Context;
        internal readonly string Caster;
        internal readonly string Target;
        internal readonly long Generation;
        internal readonly string Action;
        internal readonly string Ability;
        internal bool Complete => Command != null && Process != null && Context != null &&
            !string.IsNullOrEmpty(Control) && !string.IsNullOrEmpty(Caster) &&
            !string.IsNullOrEmpty(Target) && Action == "Move" && !string.IsNullOrEmpty(Ability);

        internal bool UnactedRequestComplete => Command != null && Process == null && Context == null &&
            !string.IsNullOrEmpty(Control) && !string.IsNullOrEmpty(Caster) &&
            !string.IsNullOrEmpty(Target) && Action == "Move" && !string.IsNullOrEmpty(Ability);
        internal bool MatchesUnacted(RelationshipCommandIdentity sample) => UnactedRequestComplete &&
            sample?.UnactedRequestComplete == true && ReferenceEquals(Command, sample.Command) &&
            Control == sample.Control && Caster == sample.Caster && Target == sample.Target &&
            Generation == sample.Generation && Action == sample.Action && Ability == sample.Ability;

        internal bool Matches(RelationshipCommandIdentity sample, bool beforeProcess)
        {
            if (!Complete || sample == null || !ReferenceEquals(Command, sample.Command) ||
                Control != sample.Control || Caster != sample.Caster || Target != sample.Target ||
                Generation != sample.Generation || Action != sample.Action || Ability != sample.Ability)
                return false;
            return beforeProcess && sample.Process == null && sample.Context == null ||
                ReferenceEquals(Process, sample.Process) && ReferenceEquals(Context, sample.Context);
        }
    }

    internal static class NativeResourceWindowPolicy
    {
        internal static bool EndpointConserved(double before, double after, double elapsed,
            bool turnBased, double tolerance)
        {
            if (double.IsNaN(before) || double.IsNaN(after) || double.IsNaN(elapsed) ||
                double.IsInfinity(before) || double.IsInfinity(after) || double.IsInfinity(elapsed) ||
                elapsed < 0 || tolerance < 0) return false;
            var expected = turnBased ? before : Math.Max(0, before - elapsed);
            return Math.Abs(after - expected) <= tolerance;
        }

        internal static bool IncapacityActionBridge(double before, double entry,
            double exit, double after, long beforeTicks, long clearTicks,
            long afterTicks, double tolerance)
        {
            if (clearTicks < beforeTicks || afterTicks < clearTicks) return false;
            var beforeElapsed = (clearTicks - beforeTicks) / (double)TimeSpan.TicksPerSecond;
            var afterElapsed = (afterTicks - clearTicks) / (double)TimeSpan.TicksPerSecond;
            return EndpointConserved(before, entry, beforeElapsed, false, tolerance) &&
                Math.Abs(exit - entry) <= 0.0001 &&
                EndpointConserved(exit, after, afterElapsed, false, tolerance);
        }

        internal static bool ExactMoveCallback(bool acted, bool inCombat, bool turnBased,
            double timeSinceStart, double beforeMove, double afterMove,
            double beforeStandard, double afterStandard, double beforeSwift, double afterSwift)
        {
            if (!acted || double.IsNaN(timeSinceStart) || timeSinceStart < 0) return false;
            var expected = !inCombat ? beforeMove : turnBased ? beforeMove + 3 : 3 - timeSinceStart;
            return Math.Abs(afterMove - expected) <= 0.0001 &&
                Math.Abs(afterStandard - beforeStandard) <= 0.0001 &&
                Math.Abs(afterSwift - beforeSwift) <= 0.0001;
        }
    }

    // Pinned UnitCombatCooldownsController 0600934A/06009349 and Prepare 06000C3C.
    // These are expected observations only; this type cannot write an engine resource.
    internal sealed class NativeReactionResources
    {
        internal NativeReactionResources(int allowance, double cooldown, double initiativeCooldown, int initiativeOrder)
        { Allowance = allowance; Cooldown = cooldown; InitiativeCooldown = initiativeCooldown; InitiativeOrder = initiativeOrder; }
        internal readonly int Allowance;
        internal readonly double Cooldown;
        internal readonly double InitiativeCooldown;
        internal readonly int InitiativeOrder;
        internal bool Matches(NativeReactionResources other) => other != null && Allowance == other.Allowance &&
            InitiativeOrder == other.InitiativeOrder && Math.Abs(Cooldown - other.Cooldown) <= 0.0001 &&
            Math.Abs(InitiativeCooldown - other.InitiativeCooldown) <= 0.0001;
        internal NativeReactionResources Clear() => new NativeReactionResources(Allowance, 0, 0, InitiativeOrder);
        internal NativeReactionResources ClearInitiativeOnly() =>
            new NativeReactionResources(Allowance, Cooldown, 0, InitiativeOrder);
        internal NativeReactionResources LeaveCombat() =>
            new NativeReactionResources(Allowance, Cooldown, InitiativeCooldown, 0);
        internal NativeReactionResources Prepare(int perRound) => new NativeReactionResources(
            perRound > 0 && Allowance <= perRound ? perRound : Allowance, 0, 0, InitiativeOrder);
        internal NativeReactionResources Tick(double delta, bool turnBased, bool inCombat,
            bool passing, bool surprised, bool waitingInitiative, int perRound)
        {
            if (double.IsNaN(delta) || double.IsInfinity(delta) || delta < 0) return null;
            var initiative = InitiativeCooldown;
            var cooldown = Cooldown;
            if (turnBased && inCombat)
            {
                if (!passing) return this;
                if (initiative > 0 && !surprised)
                {
                    var consumed = Math.Min(delta, initiative);
                    initiative -= consumed; delta -= consumed;
                }
                if (delta > 0) cooldown = Math.Max(0, cooldown - delta);
                // Passing TB time does not replenish the discrete allowance.
                return new NativeReactionResources(Allowance, cooldown, initiative, InitiativeOrder);
            }
            if (turnBased && !passing) return this;
            if (waitingInitiative)
                return new NativeReactionResources(Allowance, cooldown, Math.Max(0, initiative - delta), InitiativeOrder);
            cooldown = Math.Max(0, cooldown - delta);
            var allowance = cooldown <= 0 && perRound > 0 && Allowance <= perRound ? perRound : Allowance;
            return new NativeReactionResources(allowance, cooldown, initiative, InitiativeOrder);
        }
    }
}
