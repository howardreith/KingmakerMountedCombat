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
    // The relationship facts the bridge reads for one unit: the pair's own state and exact actors.
    internal struct MountedProvocationPair
    {
        public bool Mounted;
        public UnitEntityData Rider, Mount;
    }

    // Mounted ranged provocation (owner report 2026-12-09; docs/MOUNTED-RANGED-AOO-PROVOCATION.md).
    //
    // Native owns the whole chain and keeps it: UnitCombatEngagementController.OnEventDidTrigger(RuleAttackRoll) decides that a ranged
    // roll provokes (attack type, RuleAttackRoll.DoNotProvokeAttacksOfOpportunity as Point-Blank Master and any other rule wrote it) and
    // queues the shooter; its Tick asks every unit in the shooter's CombatState.EngagedBy through UnitCombatState.AttackOfOpportunity,
    // which decides eligibility, spends the reaction and runs the UnitAttackOfOpportunity on the shooter.
    //
    // The bridge is bound at two exact call sites and adds one thing: for the exact rider of a mounted pair that native itself queued
    // from a ranged weapon roll, the units that threaten the mount's body and are missing from the rider's own collection are appended to
    // the candidates native enumerates on that tick. Nothing is written to any native collection, counter or cooldown, no attack rule or
    // command is built here, and an unmounted unit, a melee roll, an exempt roll and a spell's roll get native's own collection back.
    internal sealed class MountedRangedProvocationBridge
    {
        private const int MaximumReportedFaults = 3;
        private readonly Func<UnitEntityData, MountedProvocationPair> pairOf;
        private readonly IModLogger logger;
        // Riders native queued from a ranged weapon roll and has not yet enumerated, with the roll's weapon name for the trace. The queue
        // they shadow belongs to one native controller; entries never outlive that controller's next completed tick.
        private readonly Dictionary<UnitEntityData, string> rangedProvokers = new Dictionary<UnitEntityData, string>();
        private UnitCombatEngagementController queueOwner;
        private Trace open;
        private int reportedFaults;

        internal MountedRangedProvocationBridge(Func<UnitEntityData, MountedProvocationPair> pairOf, IModLogger logger)
        {
            this.pairOf = pairOf ?? throw new ArgumentNullException(nameof(pairOf));
            this.logger = logger;
        }

        internal int PendingRangedProvokerCount => rangedProvokers.Count;

        internal long ContributedCandidateCount { get; private set; }

        internal string LastTrace { get; private set; }

        // Called by the transpiled site right after native's own ProvokeAttackOfOpportunity(unit) in the RuleAttackRoll handler, so only for
        // a roll native classified as provoking. A roll outside a weapon attack (a spell's ranged touch) is not this repair's subject.
        internal void ObserveNativeRangedRollProvocation(UnitCombatEngagementController controller, UnitEntityData unit, RuleAttackRoll rule)
        {
            try
            {
                if (controller == null || unit == null || rule == null || rule.RuleAttackWithWeapon == null)
                {
                    return;
                }
                var pair = pairOf(unit);
                if (!MountedRangedProvocationPolicy.Applies(true, pair.Mounted, ReferenceEquals(pair.Rider, unit),
                    pair.Mount != null && pair.Mount.CombatState != null))
                {
                    return;
                }
                BindQueue(controller);
                rangedProvokers[unit] = rule.Weapon?.Blueprint?.name;
            }
            catch (Exception error)
            {
                Report("a native ranged roll was not observed", error);
            }
        }

        // Called by the transpiled site in place of the tick's one EngagedBy read. native is that read's own result and is returned
        // unchanged (the same object) unless this exact unit is a recorded mounted rider with mount-only threateners; then native's units
        // come first, in native's order, followed by the mount-only units. Any failure here returns native's collection.
        internal IEnumerable<UnitEntityData> Candidates(
            UnitCombatEngagementController controller,
            UnitEntityData unit,
            IEnumerable<UnitEntityData> native)
        {
            try
            {
                CloseTrace();
                string weapon;
                if (unit == null || rangedProvokers.Count == 0 || !ReferenceEquals(queueOwner, controller) ||
                    !rangedProvokers.TryGetValue(unit, out weapon))
                {
                    return native;
                }
                // The pair is read again now: a dismount or a changed mount between the roll and this tick ends the contribution.
                var pair = pairOf(unit);
                var mount = pair.Mount;
                if (!MountedRangedProvocationPolicy.Applies(true, pair.Mounted, ReferenceEquals(pair.Rider, unit),
                    mount != null && mount.CombatState != null))
                {
                    return native;
                }
                var riderThreateners = new List<UnitEntityData>(native);
                var mountOnly = MountedRangedProvocationPolicy.MountOnlyThreateners(
                    riderThreateners, mount.CombatState.EngagedBy, unit, mount, candidate => RiderTermsHold(candidate, unit));
                if (riderThreateners.Count == 0 && mountOnly.Count == 0)
                {
                    return native;
                }
                open = new Trace(unit, mount, weapon, riderThreateners, mountOnly);
                if (mountOnly.Count == 0)
                {
                    return native;
                }
                ContributedCandidateCount += mountOnly.Count;
                riderThreateners.AddRange(mountOnly);
                return riderThreateners;
            }
            catch (Exception error)
            {
                open = null;
                Report("the mount's threateners were not added", error);
                return native;
            }
        }

        // The terms of native engagement (UnitCombatEngagementController.TickUnit, UnitEngagementExtension.IsEngage) that belong to the
        // rider and not to the pair's body: the rider is conscious, the unit remembers the rider as an enemy, it sees the rider, and the
        // rider is not totally concealed from it. The unit's own terms (able to act, a threat hand) and reach are native's engagement of
        // the mount, refreshed earlier in the same tick.
        private static bool RiderTermsHold(UnitEntityData candidate, UnitEntityData rider)
        {
            if (candidate.CombatState == null || !rider.Descriptor.State.IsConscious || !candidate.HasLOS(rider))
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

        // Observation only: native's own answer to each request it made for the rider of the open trace.
        internal void ObserveNativeRequest(UnitEntityData attacker, UnitEntityData target, bool accepted)
        {
            var trace = open;
            if (trace == null || attacker == null || !ReferenceEquals(target, trace.Rider))
            {
                return;
            }
            trace.Observe(attacker, accepted);
        }

        // Native's tick completed and cleared its queue: the shadow of that queue ends with it. A tick that throws runs no postfix, and
        // native keeps its queue for the next tick; the shadow is kept with it. A completed tick of another controller means the one
        // the shadow was recorded for is gone (the game holds one): its entries apply to nothing and are dropped too.
        internal void CompleteNativeTick(UnitCombatEngagementController controller)
        {
            try
            {
                CloseTrace();
                rangedProvokers.Clear();
                if (!ReferenceEquals(queueOwner, controller))
                {
                    queueOwner = null;
                }
            }
            catch (Exception error)
            {
                open = null;
                rangedProvokers.Clear();
                Report("the tick's record was not closed", error);
            }
        }

        internal void Reset()
        {
            open = null;
            rangedProvokers.Clear();
            queueOwner = null;
        }

        // A new native controller (a new game or a load) starts with an empty queue; nothing recorded for the previous one applies to it.
        private void BindQueue(UnitCombatEngagementController controller)
        {
            if (ReferenceEquals(queueOwner, controller))
            {
                return;
            }
            rangedProvokers.Clear();
            open = null;
            queueOwner = controller;
        }

        private void CloseTrace()
        {
            var trace = open;
            if (trace == null)
            {
                return;
            }
            open = null;
            LastTrace = trace.Describe();
            logger?.Info(LastTrace);
        }

        private void Report(string what, Exception error)
        {
            if (reportedFaults >= MaximumReportedFaults)
            {
                return;
            }
            reportedFaults++;
            logger?.Exception("Mounted ranged provocation: " + what + " (native behavior is unchanged for this roll)", error);
        }

        // One line per provoking mounted ranged shot that had at least one threatener: who native already asked, who the mount's body
        // added, and native's answer to each request.
        private sealed class Trace
        {
            private readonly UnitEntityData mount;
            private readonly string weapon;
            private readonly List<UnitEntityData> riderThreateners, mountOnly;
            private readonly Dictionary<UnitEntityData, bool> answers = new Dictionary<UnitEntityData, bool>();
            private readonly int frame;

            internal Trace(UnitEntityData rider, UnitEntityData mount, string weapon, List<UnitEntityData> riderThreateners, List<UnitEntityData> mountOnly)
            {
                Rider = rider;
                this.mount = mount;
                this.weapon = weapon;
                this.riderThreateners = new List<UnitEntityData>(riderThreateners);
                this.mountOnly = new List<UnitEntityData>(mountOnly);
                frame = Time.frameCount;
            }

            internal UnitEntityData Rider { get; }

            internal void Observe(UnitEntityData attacker, bool accepted)
            {
                if (!riderThreateners.Contains(attacker) && !mountOnly.Contains(attacker))
                {
                    return;
                }
                bool earlier;
                answers[attacker] = accepted || answers.TryGetValue(attacker, out earlier) && earlier;
            }

            internal string Describe()
            {
                return "Mounted ranged provocation: rider=" + Rider.UniqueId + "; mount=" + mount.UniqueId + "; weapon=" + (weapon ?? "<unknown>") +
                    "; frame=" + frame + "; reactionTarget=rider; riderThreateners=[" + Requests(riderThreateners) +
                    "]; mountOnlyThreateners=[" + Requests(mountOnly) + "]";
            }

            private string Requests(List<UnitEntityData> units)
            {
                var parts = new List<string>(units.Count);
                foreach (var unit in units)
                {
                    bool accepted;
                    parts.Add(unit.UniqueId + ":" + (!answers.TryGetValue(unit, out accepted) ? "not-requested" : accepted ? "accepted" : "refused"));
                }
                return string.Join(",", parts.ToArray());
            }
        }
    }
}
