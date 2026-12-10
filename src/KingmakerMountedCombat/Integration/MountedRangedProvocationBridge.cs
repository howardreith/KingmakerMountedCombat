using System;
using System.Collections.Generic;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Parts;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // The relationship facts the bridge reads for one unit: the pair's own state, exact actors and pair generation.
    internal struct MountedProvocationPair
    {
        public bool Mounted;
        public UnitEntityData Rider, Mount;
        public long Generation;
    }

    // Mounted ranged provocation (owner report 2026-12-09; docs/MOUNTED-RANGED-AOO-PROVOCATION.md).
    //
    // Native owns the whole chain and keeps it: UnitCombatEngagementController.OnEventDidTrigger(RuleAttackRoll) decides that a ranged
    // roll provokes (attack type, RuleAttackRoll.DoNotProvokeAttacksOfOpportunity as Point-Blank Master and any other rule wrote it) and
    // queues the shooter; its Tick asks every unit in the shooter's CombatState.EngagedBy through UnitCombatState.AttackOfOpportunity,
    // which decides eligibility, spends the reaction and runs the UnitAttackOfOpportunity on the shooter; then it clears its queue.
    //
    // The bridge is reached from three exact call sites and adds one thing: for the exact rider of a mounted pair that native itself
    // queued from a ranged weapon roll, the units that threaten the rider at the pair's body and are missing from the rider's own
    // collection are appended to the candidates native enumerates. Nothing is written to any native collection, counter or cooldown, no
    // attack rule or command is built here, and an unmounted unit, a melee roll, an exempt roll and a spell's roll get native's own
    // collection back. Unless every site is bound it does nothing at all.
    internal sealed class MountedRangedProvocationBridge
    {
        private const int MaximumReportedFaults = 3;
        // The trace is one line per shot the bridge added candidates to; a session logs at most this many and says so once.
        internal const int MaximumTraceLines = 200;
        private readonly Func<UnitEntityData, MountedProvocationPair> pairOf;
        private readonly Func<bool> everySiteBound;
        private readonly IModLogger logger;
        // The riders in native's queue that native queued from a ranged weapon roll, each with the pair it was queued for. Entries are
        // added only inside native's own queueing call and removed only where native clears that queue.
        private readonly Dictionary<UnitEntityData, Record> rangedProvokers = new Dictionary<UnitEntityData, Record>();
        private UnitCombatEngagementController queueOwner;
        private Trace open;
        private int reportedFaults, traceLines;

        internal MountedRangedProvocationBridge(Func<UnitEntityData, MountedProvocationPair> pairOf, Func<bool> everySiteBound, IModLogger logger)
        {
            this.pairOf = pairOf ?? throw new ArgumentNullException(nameof(pairOf));
            this.everySiteBound = everySiteBound ?? throw new ArgumentNullException(nameof(everySiteBound));
            this.logger = logger;
        }

        internal int PendingRangedProvokerCount => rangedProvokers.Count;

        internal long ContributedCandidateCount { get; private set; }

        internal string LastTrace { get; private set; }

        // Called by the roll site right after native's own ProvokeAttackOfOpportunity(unit) in the RuleAttackRoll handler, so only for a
        // roll native classified as provoking. A roll outside a weapon attack (a spell's ranged touch) is not this repair's subject.
        internal void ObserveNativeRangedRollProvocation(UnitCombatEngagementController controller, UnitEntityData unit, RuleAttackRoll rule)
        {
            try
            {
                if (controller == null || unit == null || rule == null || rule.RuleAttackWithWeapon == null)
                {
                    return;
                }
                var pair = pairOf(unit);
                if (!Applies(pair, unit))
                {
                    return;
                }
                // A new native controller (a new game or a load) starts with an empty queue; nothing recorded for another one applies.
                if (!ReferenceEquals(queueOwner, controller))
                {
                    rangedProvokers.Clear();
                    open = null;
                    queueOwner = controller;
                }
                rangedProvokers[unit] = new Record(pair.Mount, pair.Generation, rule.Weapon?.Blueprint?.name);
            }
            catch (Exception error)
            {
                Report("a native ranged roll was not observed", error);
            }
        }

        // Called by the tick site in place of the one EngagedBy read. native is that read's own result and is returned unchanged (the
        // same object) unless this exact unit is a recorded mounted rider, still seated in the pair it was recorded for, with units
        // threatening it at the pair's body; then native's units come first, in native's order, followed by those units. Any failure
        // here returns native's collection.
        internal IEnumerable<UnitEntityData> Candidates(
            UnitCombatEngagementController controller,
            UnitEntityData unit,
            IEnumerable<UnitEntityData> native)
        {
            try
            {
                CloseTrace();
                Record record;
                if (unit == null || rangedProvokers.Count == 0 || !ReferenceEquals(queueOwner, controller) ||
                    !rangedProvokers.TryGetValue(unit, out record))
                {
                    return native;
                }
                // The pair is read again now: a dismount, another mount or a displaced rider since the roll ends the contribution.
                var pair = pairOf(unit);
                var mount = pair.Mount;
                if (!Applies(pair, unit) ||
                    !MountedRangedProvocationPolicy.SamePair(ReferenceEquals(mount, record.Mount), record.Generation, pair.Generation))
                {
                    return native;
                }
                var candidates = new List<UnitEntityData>(native);
                var asked = candidates.Count;
                var atBody = MountedRangedProvocationPolicy.BodyThreateners(
                    candidates, RememberedUnits(unit), unit, mount, candidate => ThreatensRiderAtBody(candidate, unit, mount));
                if (atBody.Count == 0)
                {
                    return native;
                }
                ContributedCandidateCount += atBody.Count;
                candidates.AddRange(atBody);
                open = new Trace(unit, mount, record.Weapon, candidates, asked);
                return candidates;
            }
            catch (Exception error)
            {
                open = null;
                Report("the units at the mount's body were not added", error);
                return native;
            }
        }

        private bool Applies(MountedProvocationPair pair, UnitEntityData unit)
        {
            var mount = pair.Mount;
            return MountedRangedProvocationPolicy.Applies(
                everySiteBound(), true, pair.Mounted, ReferenceEquals(pair.Rider, unit), mount != null && mount.CombatState != null,
                mount != null && mount.View != null && unit.DistanceTo(mount) <= mount.View.Corpulence);
        }

        // Every unit the rider's group remembers. Native's request requires only that the target remembers its attacker
        // (target.Memory.Contains), not that the target's group counts it an enemy; whether a unit threatens the rider is that unit's
        // own reading (ThreatensRiderAtBody). A unit the rider does not remember would be refused by native's own gate.
        private static IEnumerable<UnitEntityData> RememberedUnits(UnitEntityData rider)
        {
            var units = new List<UnitEntityData>();
            foreach (var remembered in rider.Memory.UnitsList)
            {
                units.Add(remembered.Unit);
            }
            return units;
        }

        // Native engagement of the rider by this unit, term for term (UnitCombatEngagementController.Tick and TickUnit,
        // UnitEngagementExtension.IsEngage), with one substitution: reach is measured to the mount's body, where the rider sits, by
        // native's own IsReach. The unit is alive and in combat (the units native refreshes), remembers the conscious rider as an
        // enemy, can act, holds a threat hand, reaches the pair's body, sees the rider, and the rider is not totally concealed from it.
        // The mount's own concealment plays no part: the rider is the one threatened.
        private static bool ThreatensRiderAtBody(UnitEntityData candidate, UnitEntityData rider, UnitEntityData mount)
        {
            if (candidate.CombatState == null || candidate.Descriptor.State.IsDead || !candidate.IsInCombat ||
                !rider.Descriptor.State.IsConscious || !candidate.Descriptor.State.CanAct)
            {
                return false;
            }
            var hand = candidate.GetThreatHand();
            if (hand == null || !candidate.IsReach(mount, hand) || !candidate.HasLOS(rider))
            {
                return false;
            }
            var remembered = false;
            foreach (var enemy in candidate.Memory.Enemies)
            {
                if (ReferenceEquals(enemy.Unit, rider))
                {
                    remembered = true;
                    break;
                }
            }
            return remembered && UnitPartConcealment.Calculate(candidate, rider) != Concealment.Total;
        }

        // Observation only: native's own answer to each request it makes for the rider while it enumerates that rider's candidates.
        // A request in any later frame (a forced or movement reaction after a tick that threw) belongs to another cause.
        internal void ObserveNativeRequest(UnitEntityData attacker, UnitEntityData target, bool accepted)
        {
            var trace = open;
            if (trace == null)
            {
                return;
            }
            if (trace.Frame != Time.frameCount)
            {
                CloseTrace();
                return;
            }
            if (attacker != null && ReferenceEquals(target, trace.Rider))
            {
                trace.Observe(attacker, accepted);
            }
        }

        // Called by the clear site right after native's own Clear of its provocation queue: the records of that queue end exactly
        // there. A tick that throws before it keeps native's queue, and the records with it, for native's retry; a tick that throws
        // after it leaves nothing behind; a tick another mod skips clears neither.
        internal void NativeQueueCleared(UnitCombatEngagementController controller)
        {
            CloseTrace();
            if (ReferenceEquals(queueOwner, controller))
            {
                rangedProvokers.Clear();
            }
        }

        internal void Reset()
        {
            open = null;
            rangedProvokers.Clear();
            queueOwner = null;
        }

        // Nothing the log does can reach native's loop or the candidates: formatting and both logger calls are contained here.
        private void CloseTrace()
        {
            var trace = open;
            if (trace == null)
            {
                return;
            }
            open = null;
            try
            {
                LastTrace = trace.Describe();
                if (traceLines >= MaximumTraceLines)
                {
                    return;
                }
                traceLines++;
                logger?.Info(LastTrace);
                if (traceLines == MaximumTraceLines)
                {
                    logger?.Info("Mounted ranged provocation: " + MaximumTraceLines + " lines logged; further shots are not logged this session.");
                }
            }
            catch (Exception)
            {
            }
        }

        private void Report(string what, Exception error)
        {
            if (reportedFaults >= MaximumReportedFaults)
            {
                return;
            }
            reportedFaults++;
            try
            {
                logger?.Exception("Mounted ranged provocation: " + what + " (native behavior is unchanged for this roll)", error);
            }
            catch (Exception)
            {
            }
        }

        private sealed class Record
        {
            internal readonly UnitEntityData Mount;
            internal readonly long Generation;
            internal readonly string Weapon;

            internal Record(UnitEntityData mount, long generation, string weapon)
            {
                Mount = mount;
                Generation = generation;
                Weapon = weapon;
            }
        }

        // One line for a provoking mounted shot the bridge added candidates to: who native already asked, who the pair's body added,
        // and native's answer to each request.
        private sealed class Trace
        {
            private readonly UnitEntityData mount;
            private readonly string weapon;
            private readonly List<UnitEntityData> candidates;
            private readonly int nativeCount;
            private readonly Dictionary<UnitEntityData, bool> answers = new Dictionary<UnitEntityData, bool>();

            internal Trace(UnitEntityData rider, UnitEntityData mount, string weapon, List<UnitEntityData> candidates, int nativeCount)
            {
                Rider = rider;
                this.mount = mount;
                this.weapon = weapon;
                this.candidates = new List<UnitEntityData>(candidates);
                this.nativeCount = nativeCount;
                Frame = Time.frameCount;
            }

            internal UnitEntityData Rider { get; }

            internal int Frame { get; }

            internal void Observe(UnitEntityData attacker, bool accepted)
            {
                if (candidates.Contains(attacker) && !answers.ContainsKey(attacker))
                {
                    answers[attacker] = accepted;
                }
            }

            internal string Describe()
            {
                return "Mounted ranged provocation: rider=" + Rider.UniqueId + "; mount=" + mount.UniqueId + "; weapon=" + (weapon ?? "<unknown>") +
                    "; frame=" + Frame + "; reactionTarget=rider; riderThreateners=[" + Requests(0, nativeCount) +
                    "]; mountBodyThreateners=[" + Requests(nativeCount, candidates.Count) + "]";
            }

            private string Requests(int from, int to)
            {
                var parts = new List<string>();
                for (var index = from; index < to; index++)
                {
                    bool accepted;
                    parts.Add(candidates[index].UniqueId + ":" +
                        (!answers.TryGetValue(candidates[index], out accepted) ? "not-requested" : accepted ? "accepted" : "refused"));
                }
                return string.Join(",", parts.ToArray());
            }
        }
    }
}
