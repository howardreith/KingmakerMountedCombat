using System;
using System.Collections.Generic;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Parts;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;

namespace KingmakerMountedCombat.Integration
{
    // The relationship facts the bridge reads for one unit: the pair's own state, exact actors, the pair owner and its generation,
    // and whether the rider's synchronizer has the rider on the saddle (no scene placement held).
    internal struct MountedProvocationPair
    {
        public bool Mounted, RiderSeated;
        public UnitEntityData Rider, Mount;
        public object Owner;
        public long Generation;
    }

    // Mounted ranged provocation (owner report 2026-12-09; docs/MOUNTED-RANGED-AOO-PROVOCATION.md).
    //
    // Native owns the whole chain and keeps it: UnitCombatEngagementController.OnEventDidTrigger(RuleAttackRoll) decides that a ranged
    // roll provokes (attack type, RuleAttackRoll.DoNotProvokeAttacksOfOpportunity as Point-Blank Master and any other rule wrote it) and
    // queues the shooter; its Tick asks every unit in the shooter's CombatState.EngagedBy through UnitCombatState.AttackOfOpportunity,
    // which decides eligibility, spends the reaction and runs the UnitAttackOfOpportunity on the shooter; then it clears its queue.
    //
    // The bridge is reached from three exact call sites and adds one thing: for the exact seated rider of a mounted pair that native
    // itself queued from a ranged weapon roll, the units that threaten the rider at the pair's body and are missing from the rider's
    // own collection are added to the candidates native enumerates. Nothing is written to any native collection, counter or
    // cooldown, no attack rule or command is built here, and an unmounted unit, a melee roll, an exempt roll and a spell's roll get
    // native's own collection back. Unless every site is bound it does nothing at all.
    internal sealed class MountedRangedProvocationBridge
    {
        private const int MaximumReportedFaults = 3;
        // The trace is one line per shot the bridge added candidates to; a session logs at most this many and says so once.
        internal const int MaximumTraceLines = 200;
        private readonly Func<UnitEntityData, MountedProvocationPair> pairOf;
        private readonly Func<int> boundEpoch;
        private readonly Func<IEnumerable<UnitEntityData>> refreshedUnits;
        private readonly IModLogger logger;
        // The riders in native's queue that native queued from a ranged weapon roll, each with the pair and binding it was queued
        // under. Entries are added only inside native's own queueing call and removed only where native clears that queue.
        private readonly Dictionary<UnitEntityData, Record> rangedProvokers = new Dictionary<UnitEntityData, Record>();
        private UnitCombatEngagementController queueOwner;
        private Trace open;
        private int reportedFaults, traceLines;

        // pairOf: the relationship facts of a unit. boundEpoch: zero unless every call site is bound, otherwise the number of the
        // current binding (it changes whenever a site is rebuilt). refreshedUnits: the units the engagement tick refreshes, in its
        // order (Game.State.Units).
        internal MountedRangedProvocationBridge(
            Func<UnitEntityData, MountedProvocationPair> pairOf,
            Func<int> boundEpoch,
            Func<IEnumerable<UnitEntityData>> refreshedUnits,
            IModLogger logger)
        {
            this.pairOf = pairOf ?? throw new ArgumentNullException(nameof(pairOf));
            this.boundEpoch = boundEpoch ?? throw new ArgumentNullException(nameof(boundEpoch));
            this.refreshedUnits = refreshedUnits ?? throw new ArgumentNullException(nameof(refreshedUnits));
            this.logger = logger;
        }

        internal int PendingRangedProvokerCount => rangedProvokers.Count;

        internal bool HoldsController => queueOwner != null;

        internal long ContributedCandidateCount { get; private set; }

        internal string LastTrace { get; private set; }

        // Called by the roll site right after native's own ProvokeAttackOfOpportunity(unit) in the RuleAttackRoll handler, so only for a
        // roll native classified as provoking. A roll outside a weapon attack (a spell's ranged touch) is not this repair's subject.
        internal void ObserveNativeRangedRollProvocation(UnitCombatEngagementController controller, UnitEntityData unit, RuleAttackRoll rule)
        {
            try
            {
                ReleaseReplacedController(controller);
                if (controller == null || unit == null || rule == null || rule.RuleAttackWithWeapon == null)
                {
                    return;
                }
                var epoch = boundEpoch();
                var pair = pairOf(unit);
                if (!Applies(pair, unit, epoch))
                {
                    return;
                }
                queueOwner = controller;
                rangedProvokers[unit] = new Record(pair, epoch, rule.Weapon?.Blueprint?.name);
            }
            catch (Exception error)
            {
                Report("a native ranged roll was not observed", error);
            }
        }

        // Called by the tick site in place of the one EngagedBy read. native is that read's own result and is returned unchanged (the
        // same object) unless this exact unit is a recorded rider, still seated in the pair and binding it was recorded under, with
        // units threatening it at the pair's body that native's collection lacks; then native's units and those units are returned
        // together, each once, in the order native engaged them with the pair's body. Any failure here returns native's collection.
        internal IEnumerable<UnitEntityData> Candidates(
            UnitCombatEngagementController controller,
            UnitEntityData unit,
            IEnumerable<UnitEntityData> native)
        {
            try
            {
                ReleaseReplacedController(controller);
                Record record;
                if (unit == null || rangedProvokers.Count == 0 || !ReferenceEquals(queueOwner, controller) ||
                    !rangedProvokers.TryGetValue(unit, out record))
                {
                    return native;
                }
                // The pair is read again now: a dismount, another mount or owner, a rebuilt binding or a displaced rider since the
                // roll ends the contribution.
                var epoch = boundEpoch();
                var pair = pairOf(unit);
                var mount = pair.Mount;
                if (!Applies(pair, unit, epoch) || !MountedRangedProvocationPolicy.SamePair(
                    ReferenceEquals(mount, record.Mount), ReferenceEquals(pair.Owner, record.Owner), record.Generation, pair.Generation, record.Epoch == epoch))
                {
                    return native;
                }
                var own = new List<UnitEntityData>(native);
                // Considered in native's own orders: first the units native holds engaged with the mount's body, in the order it
                // engaged them, then every unit its tick refreshes, in that order.
                var bodyOrder = new List<UnitEntityData>(mount.CombatState.EngagedBy);
                var considered = new List<UnitEntityData>(bodyOrder);
                considered.AddRange(refreshedUnits());
                var atBody = MountedRangedProvocationPolicy.BodyThreateners(
                    own, considered, unit, mount, candidate => ThreatensRiderAtBodyOrFalse(candidate, unit, mount));
                if (atBody.Count == 0)
                {
                    return native;
                }
                ContributedCandidateCount += atBody.Count;
                // Asked in the order native engaged them with the pair's body, as around one body on foot.
                var candidates = MountedRangedProvocationPolicy.InBodyOrder(own, bodyOrder, atBody);
                return traceLines < MaximumTraceLines ? Traced(candidates, new Trace(unit, mount, record.Weapon, candidates, atBody)) : candidates;
            }
            catch (Exception error)
            {
                Report("the units at the mount's body were not added", error);
                return native;
            }
        }

        private static bool Applies(MountedProvocationPair pair, UnitEntityData unit, int epoch)
        {
            return MountedRangedProvocationPolicy.Applies(
                epoch != 0, true, pair.Mounted, ReferenceEquals(pair.Rider, unit), pair.Mount != null && pair.Mount.CombatState != null,
                pair.RiderSeated);
        }

        // One unit whose state cannot be read is skipped and reported; the others are still evaluated.
        private bool ThreatensRiderAtBodyOrFalse(UnitEntityData candidate, UnitEntityData rider, UnitEntityData mount)
        {
            try
            {
                return ThreatensRiderAtBody(candidate, rider, mount);
            }
            catch (Exception error)
            {
                Report("one unit at the mount's body could not be evaluated", error);
                return false;
            }
        }

        // Native engagement of the rider by this unit, term for term, with one substitution: the distance is measured to the mount's
        // position and body, where the rider sits.
        //   UnitCombatEngagementController.Tick refreshes only living units in combat.
        //   TickUnit admits a remembered conscious enemy that IsEngage.
        //   UnitEngagementExtension.IsEngage: able to act, a threat hand, IsReach (the strict distance inequality over both
        //   corpulences and the hand weapon's range, and sight), and not total concealment. Sight and concealment are the
        //   rider's own: the rider is the one threatened, whatever hides the mount.
        // The target's memory of its attacker is native's request's own gate and is left to it. This is native's admission rule,
        // evaluated now; the bridge keeps no engagement history of its own (native keeps an already engaged unit while IsEngage
        // holds even after it forgets its target, and no native record says the rider was ever admitted at the body).
        private static bool ThreatensRiderAtBody(UnitEntityData candidate, UnitEntityData rider, UnitEntityData mount)
        {
            var state = candidate.CombatState;
            if (state == null || candidate.Descriptor.State.IsDead || !candidate.IsInCombat)
            {
                return false;
            }
            if (!rider.Descriptor.State.IsConscious || !RemembersAsEnemy(candidate, rider) || !candidate.Descriptor.State.CanAct)
            {
                return false;
            }
            var hand = candidate.GetThreatHand();
            if (hand == null ||
                !(candidate.DistanceTo(mount) < candidate.View.Corpulence + mount.View.Corpulence + hand.Weapon.AttackRange.Meters) ||
                !candidate.HasLOS(rider))
            {
                return false;
            }
            return UnitPartConcealment.Calculate(candidate, rider) != Concealment.Total;
        }

        private static bool RemembersAsEnemy(UnitEntityData unit, UnitEntityData target)
        {
            foreach (var enemy in unit.Memory.Enemies)
            {
                if (ReferenceEquals(enemy.Unit, target))
                {
                    return true;
                }
            }
            return false;
        }

        // The candidates as native's own loop walks them. The trace is open exactly while native enumerates: the unit native is
        // about to ask is the current one, and the enumeration's end (normal, or disposed by an exception in native's loop) closes it.
        private IEnumerable<UnitEntityData> Traced(List<UnitEntityData> candidates, Trace trace)
        {
            open = trace;
            try
            {
                for (var index = 0; index < candidates.Count; index++)
                {
                    trace.Current = candidates[index];
                    yield return candidates[index];
                }
            }
            finally
            {
                trace.Current = null;
                if (ReferenceEquals(open, trace))
                {
                    open = null;
                }
                Emit(trace);
            }
        }

        // Observation only: native's own answer to the request it makes of the unit it is asking right now, for that rider. Any other
        // request, by any unit at any time, is not this shot's.
        internal void ObserveNativeRequest(UnitEntityData attacker, UnitEntityData target, bool accepted)
        {
            var trace = open;
            if (trace != null && attacker != null && ReferenceEquals(attacker, trace.Current) && ReferenceEquals(target, trace.Rider))
            {
                trace.Answer(attacker, accepted);
            }
        }

        // Called by the clear site right after native's own Clear of its provocation queue: the records of that queue end exactly
        // there. A tick that throws before it keeps native's queue, and the records with it, for native's retry; a tick that throws
        // after it leaves nothing behind; a tick another mod skips clears neither.
        internal void NativeQueueCleared(UnitCombatEngagementController controller)
        {
            try
            {
                ReleaseReplacedController(controller);
                if (ReferenceEquals(queueOwner, controller))
                {
                    // Nothing is held between shots: no record, and no reference to the controller.
                    rangedProvokers.Clear();
                    queueOwner = null;
                }
            }
            catch (Exception error)
            {
                Report("the records of a cleared queue were not ended", error);
            }
        }

        internal void Reset()
        {
            open = null;
            rangedProvokers.Clear();
            queueOwner = null;
        }

        // The game runs one engagement controller, and all three sites are that controller's own methods. A call from another
        // controller than the one the records were made for means that one was replaced: its records apply to nothing, and neither
        // it nor its units are kept alive for them (the running controller's tick reaches the clear site every frame). The running
        // controller itself is the evidence. Game.CombatEngagementController is not read: native sets it only while the top game
        // mode is Default (it is null under Pause, Dialog and Cutscene), so it does not say which controller exists.
        private void ReleaseReplacedController(UnitCombatEngagementController running)
        {
            if (queueOwner != null && running != null && !ReferenceEquals(queueOwner, running))
            {
                rangedProvokers.Clear();
                queueOwner = null;
            }
        }

        // Nothing the log does can reach native's loop or the candidates: formatting and both logger calls are contained here.
        private void Emit(Trace trace)
        {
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
                // A failing log sink must not change what native is asked.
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
                logger?.Exception("Mounted ranged provocation: " + what + " (native behavior is unchanged for it)", error);
            }
            catch (Exception)
            {
                // As above.
            }
        }

        private sealed class Record
        {
            internal readonly UnitEntityData Mount;
            internal readonly object Owner;
            internal readonly long Generation;
            internal readonly int Epoch;
            internal readonly string Weapon;

            internal Record(MountedProvocationPair pair, int epoch, string weapon)
            {
                Mount = pair.Mount;
                Owner = pair.Owner;
                Generation = pair.Generation;
                Epoch = epoch;
                Weapon = weapon;
            }
        }

        // One line for a provoking mounted shot the bridge added candidates to: who native already asked, who the pair's body added
        // (each group in the order asked), and native's answer to each request.
        private sealed class Trace
        {
            private readonly UnitEntityData mount;
            private readonly string weapon;
            private readonly List<UnitEntityData> candidates;
            private readonly List<UnitEntityData> added;
            private readonly Dictionary<UnitEntityData, bool> answers = new Dictionary<UnitEntityData, bool>();

            internal Trace(UnitEntityData rider, UnitEntityData mount, string weapon, List<UnitEntityData> candidates, List<UnitEntityData> added)
            {
                Rider = rider;
                this.mount = mount;
                this.weapon = weapon;
                this.candidates = new List<UnitEntityData>(candidates);
                this.added = new List<UnitEntityData>(added);
            }

            internal UnitEntityData Rider { get; }

            // The unit native's loop holds right now (null outside the enumeration).
            internal UnitEntityData Current { get; set; }

            internal void Answer(UnitEntityData attacker, bool accepted)
            {
                if (!answers.ContainsKey(attacker))
                {
                    answers[attacker] = accepted;
                }
            }

            internal string Describe()
            {
                return "Mounted ranged provocation: rider=" + Rider.UniqueId + "; mount=" + mount.UniqueId + "; weapon=" + (weapon ?? "<unknown>") +
                    "; reactionTarget=rider; riderThreateners=[" + Requests(false) +
                    "]; mountBodyThreateners=[" + Requests(true) + "]";
            }

            private string Requests(bool addedGroup)
            {
                var parts = new List<string>();
                for (var index = 0; index < candidates.Count; index++)
                {
                    if (added.Contains(candidates[index]) != addedGroup)
                    {
                        continue;
                    }
                    bool accepted;
                    parts.Add(candidates[index].UniqueId + ":" +
                        (!answers.TryGetValue(candidates[index], out accepted) ? "not-requested" : accepted ? "accepted" : "refused"));
                }
                return string.Join(",", parts.ToArray());
            }
        }
    }
}
