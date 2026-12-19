using System;
using System.Collections.Generic;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Diagnostics
{
    public enum NativeMountedAbilityActivationPhase
    {
        TargetSelectionStarted,
        CastRequested,
        TargetSelectionEnded,
        CastRefused,
        DispatchStarted,
        DispatchCompleted,
        CommandTerminal,
        RelationshipEnded
    }

    public sealed class NativeMountedAbilityActivationRecord
    {
        public long Sequence;

        public long ActivationId;

        public NativeMountedAbilityActivationPhase Phase;

        public NativeMountedControlKind Kind;

        public string AbilityGuid;

        public int Frame;

        public string CasterId;

        public string ActiveSelectedUnitIds;

        public string TargetId;

        public bool TargetSelectionMode;

        public RelationshipState RelationshipStateAtStart;

        public RelationshipState RelationshipStateObserved;

        public string RiderIdAtStart;

        public string MountIdAtStart;

        public string RiderViewAtStart;

        public string MountViewAtStart;

        public string RiderViewObserved;

        public string MountViewObserved;

        public bool RiderViewChanged;

        public bool MountViewChanged;

        public bool InCombat;

        public bool TurnBased;

        public string GameMode;

        public string CurrentTurnUnitId;

        public long LifecycleSequenceAtStart;

        public long LifecycleSequenceObserved;

        public string LifecycleDeliveries;

        public CleanupTrigger? CleanupTrigger;

        public bool? DispatchAccepted;

        public bool RelationshipEnded;

        public bool RelationshipTransitionChanged;

        public string RelationshipTransitionResult;

        public string TerminalResult;
    }

    public sealed class NativeMountedAbilityActivationLedger
    {
        private const int MaximumRetainedRecords = 512;
        private readonly object gate = new object();
        private readonly List<NativeMountedAbilityActivationRecord> records =
            new List<NativeMountedAbilityActivationRecord>();
        private long sequence;
        private long activationSequence;

        public long BeginActivation()
        {
            lock (gate)
            {
                activationSequence++;
                return activationSequence;
            }
        }

        public void Record(NativeMountedAbilityActivationRecord record)
        {
            if (record == null)
            {
                throw new ArgumentNullException(nameof(record));
            }
            if (record.ActivationId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(record), "An activation record requires a positive activation identity.");
            }
            if (record.Kind == NativeMountedControlKind.None)
            {
                throw new ArgumentException("An activation record requires an exact KMC ability kind.", nameof(record));
            }

            lock (gate)
            {
                sequence++;
                record.Sequence = sequence;
                records.Add(record);
                if (records.Count > MaximumRetainedRecords)
                {
                    records.RemoveAt(0);
                }
            }
        }

        public IReadOnlyList<NativeMountedAbilityActivationRecord> Snapshot()
        {
            lock (gate)
            {
                return records.ToArray();
            }
        }
    }
}
