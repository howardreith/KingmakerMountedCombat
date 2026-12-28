using System;

namespace KingmakerMountedCombat.Domain
{
    // How the mount's walk for one order of the rider goes on: begun, waiting, tried again, stalled or given up. The order itself
    // stays unstarted meanwhile, however long the way is; the game's "longer than 1 round" interrupt applies only to started
    // commands. No engine types, so it also runs offline.
    public enum MountedApproachMoveState
    {
        None,
        Live,
        Finished
    }

    public enum MountedApproachAction
    {
        Wait,
        BeginMove,
        Satisfied,
        Retry,
        Stalled,
        Exhausted
    }

    // Sprint 2 (review 2026-10-31, turn-based clock). The supervision clock behind the approach, a moved door's settlement wait
    // and the recovery stall. Native turn-based GameTime is rewound to the turn's start on every frame of an acting turn
    // (CombatController.TickTime), so a cooldown or a stall bound measured in campaign seconds never elapses inside a
    // turn: a finished approach scheduled "0.4 s later" waited forever, a still mount accrued no stall time, a pending
    // graph update could not reach the settlement deadline. This clock accumulates the engine's own per-frame gameplay
    // timestep (TimeController.GameDeltaTime: zero while paused or outside gameplay modes, the movement timestep inside
    // a turn) on exactly the frames the supervised operation was ticked. It measures supervision only: it never
    // advances game time, grants movement, refunds anything or is itself a movement charge, and a frame the operation
    // was not ticked (off-turn, paused) adds nothing, so resuming never charges the waiting gap.
    public sealed class MountedApproachClock
    {
        private int lastFrame = int.MinValue;

        public double Seconds { get; private set; }
        public int ObservedFrames { get; private set; }
        public int SkippedSteps { get; private set; }

        // One observation per frame; a repeated observation in the same frame adds nothing. A non-finite, non-positive
        // or oversized step (an engine hitch, a resumed process) is skipped, never charged.
        public double Observe(int frame, float gameplayDeltaSeconds)
        {
            if (frame == lastFrame) return Seconds;
            lastFrame = frame;
            ObservedFrames++;
            if (float.IsNaN(gameplayDeltaSeconds) || float.IsInfinity(gameplayDeltaSeconds) || gameplayDeltaSeconds <= 0f) return Seconds;
            if (gameplayDeltaSeconds > MountedApproachPolicy.MaximumTickGapSeconds) { SkippedSteps++; return Seconds; }
            Seconds += gameplayDeltaSeconds;
            return Seconds;
        }
    }

    public sealed class MountedApproachObservation
    {
        // Operational seconds (MountedApproachClock), never campaign GameTime.
        public double NowSeconds { get; set; }
        public bool InRange { get; set; }
        public MountedApproachMoveState Move { get; set; }
        public string MoveResult { get; set; }
        public float DistanceToPoint { get; set; }
        public float DisplacementSinceLastTick { get; set; }
        public bool StallClockRuns { get; set; }
        // One uniform sample in [0, 1] for the native re-approach cooldown.
        public float ReapproachSample { get; set; }
        // Turn-based combat only: an opaque token identifying the acting turn this tick belongs to (null in real time).
        // An approach that ended on a turn is re-attempted on a later turn, never on the same one: the mount's movement
        // allocation for the turn is spent or the route failed, and the native re-approach cooldown (campaign time,
        // frozen inside a turn) defers the native rider approach the same way. Nothing here grants or spends movement.
        public object TurnToken { get; set; }
    }

    public sealed class MountedApproachLifecycle
    {
        private double nextApproachAt = double.NegativeInfinity;
        private object approachEndedOnTurn;
        private double lastStallSampleAt = double.NaN;
        private bool stallSampled;
        private float stalledSeconds;

        public bool Satisfied { get; private set; }
        public int MoveStarts { get; private set; }
        public int ApproachesWithoutProgress { get; private set; }
        public float BestDistance { get; private set; } = float.PositiveInfinity;
        public double? BeganAt { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public float StalledSeconds => stalledSeconds;
        public string ExhaustedReason { get; private set; }
        public string LastApproachEnd { get; private set; }

        public MountedApproachAction Tick(MountedApproachObservation o)
        {
            if (o == null) throw new ArgumentNullException(nameof(o));
            if (Satisfied) return MountedApproachAction.Satisfied;
            if (ExhaustedReason != null) return MountedApproachAction.Exhausted;
            if (o.InRange)
            {
                Satisfied = true;
                ElapsedSeconds = BeganAt.HasValue ? (float)(o.NowSeconds - BeganAt.Value) : 0f;
                return MountedApproachAction.Satisfied;
            }
            switch (o.Move)
            {
                case MountedApproachMoveState.None:
                    // Turn-based: the turn on which the last approach ended never re-attempts; a later turn does.
                    if (approachEndedOnTurn != null && o.TurnToken != null && ReferenceEquals(approachEndedOnTurn, o.TurnToken)) return MountedApproachAction.Wait;
                    if (o.NowSeconds < nextApproachAt) return MountedApproachAction.Wait;
                    approachEndedOnTurn = null;
                    MoveStarts++;
                    if (!BeganAt.HasValue) BeganAt = o.NowSeconds;
                    ResetStall();
                    return MountedApproachAction.BeginMove;
                case MountedApproachMoveState.Finished:
                    return RecordApproachEnd("ended outside range (" + (o.MoveResult ?? "unknown") + ")", o.DistanceToPoint, o.NowSeconds, o.ReapproachSample, o.TurnToken)
                        ? MountedApproachAction.Exhausted : MountedApproachAction.Retry;
                default:
                    return ObserveStall(o);
            }
        }

        private MountedApproachAction ObserveStall(MountedApproachObservation o)
        {
            if (!stallSampled || !o.StallClockRuns)
            {
                stallSampled = true;
                lastStallSampleAt = o.NowSeconds;
                return MountedApproachAction.Wait;
            }
            var elapsed = (float)(o.NowSeconds - lastStallSampleAt);
            lastStallSampleAt = o.NowSeconds;
            if (o.DisplacementSinceLastTick >= MountedApproachPolicy.DisplacementEpsilonMetres)
            {
                stalledSeconds = 0f;
                return MountedApproachAction.Wait;
            }
            // A step longer than one tick is re-sampled, never charged (the operational clock produces none; a guard).
            if (elapsed > MountedApproachPolicy.MaximumTickGapSeconds)
            {
                return MountedApproachAction.Wait;
            }
            stalledSeconds += Math.Max(0f, elapsed);
            if (!MountedApproachPolicy.MovementStalled(stalledSeconds, MountedApproachPolicy.StalledSecondsLimit, true))
            {
                return MountedApproachAction.Wait;
            }
            return RecordApproachEnd("stalled for " + stalledSeconds.ToString("F1") + " operational seconds", o.DistanceToPoint, o.NowSeconds, o.ReapproachSample, o.TurnToken)
                ? MountedApproachAction.Exhausted : MountedApproachAction.Stalled;
        }

        // True when the approach is exhausted; otherwise the next approach is scheduled after the native cooldown
        // (and, in turn-based combat, no earlier than a later turn).
        private bool RecordApproachEnd(string why, float distance, double now, float reapproachSample, object turnToken)
        {
            LastApproachEnd = why;
            approachEndedOnTurn = turnToken;
            if (MountedApproachPolicy.ApproachProgressed(BestDistance, distance, MountedApproachPolicy.ProgressEpsilonMetres))
            {
                BestDistance = distance;
                ApproachesWithoutProgress = 0;
            }
            else
            {
                ApproachesWithoutProgress++;
            }
            ResetStall();
            if (MountedApproachPolicy.ApproachExhausted(ApproachesWithoutProgress, MountedApproachPolicy.MaximumApproachesWithoutProgress))
            {
                ExhaustedReason = "The mount's approach cannot reach the exact interaction point: " + ApproachesWithoutProgress +
                    " approaches " + why + " without progress; nearest " + BestDistance.ToString("F2") + " m.";
                return true;
            }
            nextApproachAt = now + MountedApproachPolicy.ReapproachDelaySeconds(reapproachSample);
            return false;
        }

        private void ResetStall()
        {
            stallSampled = false;
            stalledSeconds = 0f;
            lastStallSampleAt = double.NaN;
        }
    }
}
