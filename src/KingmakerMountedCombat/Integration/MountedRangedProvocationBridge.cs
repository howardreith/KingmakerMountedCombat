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
    // and whether the rider is where its synchronizer put it (no scene placement held).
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
    // queues the shooter; its Tick refreshes every unit's engagement (TickUnit), then asks every unit in the shooter's
    // CombatState.EngagedBy through UnitCombatState.AttackOfOpportunity, which decides eligibility, spends the reaction and runs the
    // UnitAttackOfOpportunity on the shooter; then it clears its queue.
    //
    // The bridge keeps two things and writes nothing native:
    //   - for each rider of a mounted pair, the units that hold it engaged at the pair's body (Body): native's own engagement rule with
    //     the rider's body widened to the mount's, decided where native decides its own, right after native refreshed each unit, and
    //     ended where native ends its own (UnitCombatState.Clear). Nothing reads it but the provocation loop below;
    //   - the riders native queued from a ranged weapon roll (Record), for as long as native's queue holds them.
    // For such a rider, native's provocation loop is given the rider's holders (native's own and the body's, in the order they came to
    // hold it) instead of native's own collection alone. An unmounted unit, a melee roll, an exempt roll and a spell's roll get native's
    // own collection back. Unless every site is bound it does nothing at all.
    internal sealed class MountedRangedProvocationBridge
    {
        private const int MaximumReportedFaults = 3;
        // The trace is one line per shot the bridge added candidates to; a session logs at most this many and says so once.
        internal const int MaximumTraceLines = 200;
        private readonly Func<UnitEntityData, MountedProvocationPair> pairOf;
        private readonly Func<bool> everySiteBound;
        private readonly Func<IList<UnitEntityData>> mountedRiders;
        private readonly Func<UnitCombatEngagementController, UnitEntityData, bool> nativeQueueHolds;
        private readonly IModLogger logger;
        private readonly Dictionary<UnitEntityData, Record> rangedProvokers = new Dictionary<UnitEntityData, Record>();
        private readonly Dictionary<UnitEntityData, Body> bodies = new Dictionary<UnitEntityData, Body>();
        private readonly List<UnitEntityData> scratch = new List<UnitEntityData>();
        // The engagement controller this state belongs to. Weak: the bridge never keeps a controller alive.
        private WeakReference controllerOwner;
        private Trace open;
        private int reportedFaults, traceLines;

        // pairOf: the relationship facts of a unit. everySiteBound: whether both rewritten methods are bound. mountedRiders: the
        // riders of the pairs that are mounted now (read by index at once; the list may be reused by its owner). nativeQueueHolds:
        // whether native's own provocation queue holds a unit.
        internal MountedRangedProvocationBridge(
            Func<UnitEntityData, MountedProvocationPair> pairOf,
            Func<bool> everySiteBound,
            Func<IList<UnitEntityData>> mountedRiders,
            Func<UnitCombatEngagementController, UnitEntityData, bool> nativeQueueHolds,
            IModLogger logger)
        {
            this.pairOf = pairOf ?? throw new ArgumentNullException(nameof(pairOf));
            this.everySiteBound = everySiteBound ?? throw new ArgumentNullException(nameof(everySiteBound));
            this.mountedRiders = mountedRiders ?? throw new ArgumentNullException(nameof(mountedRiders));
            this.nativeQueueHolds = nativeQueueHolds ?? throw new ArgumentNullException(nameof(nativeQueueHolds));
            this.logger = logger;
        }

        internal int PendingRangedProvokerCount => rangedProvokers.Count;

        internal int BodyCount => bodies.Count;

        internal int BodyHolderCount(UnitEntityData rider)
        {
            Body body;
            return rider != null && bodies.TryGetValue(rider, out body) ? body.Holders.Count : 0;
        }

        internal bool HoldsAnything => rangedProvokers.Count != 0 || bodies.Count != 0 || open != null;

        internal bool TraceOpen => open != null;

        internal long ContributedCandidateCount { get; private set; }

        internal string LastTrace { get; private set; }

        // Prefix of native Tick. The controller that ticks owns the state; whatever was kept for another controller, for a pair that
        // is no longer that pair, or for a rider native's queue no longer holds (a tick that drained it without the helpers) ends here.
        internal void NativeTickStarting(UnitCombatEngagementController controller)
        {
            try
            {
                if (controller == null)
                {
                    return;
                }
                if (!Owns(controller))
                {
                    Forget();
                    controllerOwner = new WeakReference(controller);
                }
                open = null;
                if (!everySiteBound())
                {
                    Forget();
                    return;
                }
                EndRecordsNativeNoLongerQueues(controller);
                EndBodiesOfFormerPairs();
            }
            catch (Exception error)
            {
                Report("the start of a native engagement tick was not observed", error);
            }
        }

        // Postfix of native TickUnit(unit): native has just decided whom this unit engages. The same decision is made here for each
        // mounted rider at its pair's body. Native's own answer for the rider is read, not recomputed.
        internal void NativeEngagementRefreshed(UnitCombatEngagementController controller, UnitEntityData unit)
        {
            if (unit == null || !Owns(controller))
            {
                return;
            }
            // This runs for every unit native refreshes, every tick: with nobody mounted it reads one list and returns.
            IList<UnitEntityData> riders;
            try
            {
                riders = mountedRiders();
                if (riders == null || riders.Count == 0 || !everySiteBound())
                {
                    return;
                }
            }
            catch (Exception error)
            {
                Report("the mounted riders could not be read", error);
                return;
            }
            for (var index = 0; index < riders.Count; index++)
            {
                var rider = riders[index];
                try
                {
                    Refresh(unit, rider);
                }
                catch (Exception error)
                {
                    // One pair or one unit that cannot be read is skipped; the others are still decided.
                    Report("one unit's hold on one rider could not be refreshed", error);
                }
            }
        }

        private void Refresh(UnitEntityData unit, UnitEntityData rider)
        {
            if (rider == null || ReferenceEquals(unit, rider))
            {
                return;
            }
            var pair = pairOf(rider);
            var mount = pair.Mount;
            if (!pair.Mounted || !ReferenceEquals(pair.Rider, rider) || mount == null || mount.CombatState == null || ReferenceEquals(unit, mount))
            {
                return;
            }
            Body body;
            if (bodies.TryGetValue(rider, out body) && !body.Is(pair))
            {
                bodies.Remove(rider);
                body = null;
            }
            var state = unit.CombatState;
            if (state == null || rider.CombatState == null)
            {
                return;
            }
            var held = body != null && body.IndexOf(unit) >= 0;
            var nativeHolds = state.IsEngage(rider);
            var remembers = rider.Descriptor.State.IsConscious && RemembersAsEnemy(unit, rider);
            if (!held && !nativeHolds && !remembers)
            {
                return;
            }
            var atBody = pair.RiderSeated && EngagesAtBody(unit, rider, mount);
            switch (MountedRangedProvocationPolicy.Refresh(held, nativeHolds, remembers, atBody))
            {
                case MountedBodyHolderChange.Admit:
                    if (body == null)
                    {
                        if (!atBody)
                        {
                            // Native's own collection already says everything about a rider nobody holds at the body.
                            return;
                        }
                        // The holders so far are native's own, in native's order (this unit among them when native holds it).
                        body = new Body(pair, rider.CombatState.EngagedBy);
                        bodies[rider] = body;
                    }
                    body.Hold(unit, atBody);
                    break;
                case MountedBodyHolderChange.Keep:
                    body.Hold(unit, atBody);
                    break;
                case MountedBodyHolderChange.Release:
                    body.Release(unit);
                    break;
            }
        }

        // Native UnitEngagementExtension.IsEngage(unit, rider), term for term, with one substitution: the distance of IsReach is
        // measured to the mount's position and body, where the rider sits. Able to act; a threat hand; the strict distance inequality
        // over both corpulences and the hand weapon's range; sight; not total concealment. Sight and concealment are the rider's own:
        // the rider is the one threatened, whatever hides the mount.
        private static bool EngagesAtBody(UnitEntityData unit, UnitEntityData rider, UnitEntityData mount)
        {
            if (!unit.Descriptor.State.CanAct)
            {
                return false;
            }
            var hand = unit.GetThreatHand();
            if (hand == null ||
                !(unit.DistanceTo(mount) < unit.View.Corpulence + mount.View.Corpulence + hand.Weapon.AttackRange.Meters) ||
                !unit.HasLOS(rider))
            {
                return false;
            }
            return UnitPartConcealment.Calculate(unit, rider) != Concealment.Total;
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

        // Postfix of native UnitCombatState.Clear (leaving combat): native has just ended every engagement of this unit, as holder and
        // as held. The same ends here, and with it anything recorded for the unit as a rider.
        internal void NativeEngagementCleared(UnitEntityData unit)
        {
            try
            {
                if (unit == null || bodies.Count == 0 && rangedProvokers.Count == 0)
                {
                    return;
                }
                bodies.Remove(unit);
                rangedProvokers.Remove(unit);
                foreach (var body in bodies.Values)
                {
                    body.Release(unit);
                }
            }
            catch (Exception error)
            {
                Report("the end of a unit's engagements was not observed", error);
            }
        }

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
                if (controllerOwner == null || controllerOwner.Target == null)
                {
                    Forget();
                    controllerOwner = new WeakReference(controller);
                }
                // A roll delivered to another controller than the one that ticks changes nothing here.
                var pair = pairOf(unit);
                if (!Owns(controller) || !Applies(pair, unit))
                {
                    return;
                }
                rangedProvokers[unit] = new Record(pair, rule.Weapon?.Blueprint?.name);
            }
            catch (Exception error)
            {
                Report("a native ranged roll was not observed", error);
            }
        }

        // Called by the tick site in place of the one EngagedBy read. native is that read's own result and is returned unchanged (the
        // same object) unless this exact unit is a recorded rider of the same pair and units hold it at the pair's body that native's
        // collection lacks; then the rider's holders are returned, native's own and the body's, each once: native's own units in
        // native's own order, the body's at the place they came to hold the rider. Nothing about the holders is decided here: that
        // was decided in the refresh, where native decided its own. Any failure here returns native's collection.
        internal IEnumerable<UnitEntityData> Candidates(
            UnitCombatEngagementController controller,
            UnitEntityData unit,
            IEnumerable<UnitEntityData> native)
        {
            try
            {
                Record record;
                Body body;
                if (unit == null || rangedProvokers.Count == 0 || !Owns(controller) || !rangedProvokers.TryGetValue(unit, out record) ||
                    !bodies.TryGetValue(unit, out body))
                {
                    return native;
                }
                // The pair is read again now: a dismount, another mount or another owner since the roll ends the contribution.
                var pair = pairOf(unit);
                if (!Applies(pair, unit) || !record.Is(pair) || !body.Is(pair))
                {
                    return native;
                }
                var added = new List<UnitEntityData>();
                var holders = new List<UnitEntityData>(body.Holders.Count);
                for (var index = 0; index < body.Holders.Count; index++)
                {
                    holders.Add(body.Holders[index].Unit);
                }
                var candidates = MountedRangedProvocationPolicy.Asked(holders, body.HeldAtBody, native, unit, pair.Mount, added);
                if (added.Count == 0)
                {
                    return native;
                }
                ContributedCandidateCount += added.Count;
                return traceLines < MaximumTraceLines ? Traced(unit, pair.Mount, record.Weapon, candidates, added) : candidates;
            }
            catch (Exception error)
            {
                Report("the units at the mount's body were not added", error);
                return native;
            }
        }

        private bool Applies(MountedProvocationPair pair, UnitEntityData unit)
        {
            return MountedRangedProvocationPolicy.Applies(
                everySiteBound(), true, pair.Mounted, ReferenceEquals(pair.Rider, unit), pair.Mount != null && pair.Mount.CombatState != null);
        }

        // The candidates as native's own loop walks them, one trace for each enumeration. The trace is open exactly while native
        // enumerates: the unit native holds is the current one, and the end of the enumeration closes it. An enumeration native
        // abandons with an exception leaves the unit it was asking unanswered.
        private IEnumerable<UnitEntityData> Traced(UnitEntityData rider, UnitEntityData mount, string weapon, List<UnitEntityData> candidates, List<UnitEntityData> added)
        {
            var trace = new Trace(rider, mount, weapon, candidates, added);
            var outer = open;
            open = trace;
            var completed = false;
            try
            {
                for (var index = 0; index < candidates.Count; index++)
                {
                    trace.Current = candidates[index];
                    yield return candidates[index];
                }
                completed = true;
            }
            finally
            {
                if (!completed)
                {
                    trace.Unanswer(trace.Current);
                }
                trace.Current = null;
                if (ReferenceEquals(open, trace))
                {
                    open = outer;
                }
                Emit(trace);
            }
        }

        // Observation only: native's own answer to the request it makes of the unit it is asking right now, for that rider. The last
        // answer before native moves on is the request's own (a request nested inside it returns first). Any other request, by any
        // unit at any time, is not this shot's.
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
        // after it leaves nothing behind.
        internal void NativeQueueCleared(UnitCombatEngagementController controller)
        {
            try
            {
                if (Owns(controller))
                {
                    rangedProvokers.Clear();
                    open = null;
                }
            }
            catch (Exception error)
            {
                Report("the records of a cleared queue were not ended", error);
            }
        }

        // Postfix of native Tick (the tick returned): whatever its call sites did or were, a record native's queue no longer holds is over.
        internal void NativeTickCompleted(UnitCombatEngagementController controller)
        {
            try
            {
                if (Owns(controller))
                {
                    open = null;
                    EndRecordsNativeNoLongerQueues(controller);
                }
            }
            catch (Exception error)
            {
                Report("the end of a native engagement tick was not observed", error);
            }
        }

        internal void Reset()
        {
            Forget();
            controllerOwner = null;
        }

        private bool Owns(UnitCombatEngagementController controller)
        {
            return controller != null && controllerOwner != null && ReferenceEquals(controllerOwner.Target, controller);
        }

        private void Forget()
        {
            open = null;
            rangedProvokers.Clear();
            bodies.Clear();
        }

        private void EndRecordsNativeNoLongerQueues(UnitCombatEngagementController controller)
        {
            if (rangedProvokers.Count == 0)
            {
                return;
            }
            scratch.Clear();
            foreach (var rider in rangedProvokers.Keys)
            {
                if (!nativeQueueHolds(controller, rider))
                {
                    scratch.Add(rider);
                }
            }
            for (var index = 0; index < scratch.Count; index++)
            {
                rangedProvokers.Remove(scratch[index]);
            }
            scratch.Clear();
        }

        private void EndBodiesOfFormerPairs()
        {
            if (bodies.Count == 0)
            {
                return;
            }
            scratch.Clear();
            foreach (var entry in bodies)
            {
                var pair = pairOf(entry.Key);
                if (!pair.Mounted || !ReferenceEquals(pair.Rider, entry.Key) || !entry.Value.Is(pair) || entry.Value.Holders.Count == 0)
                {
                    scratch.Add(entry.Key);
                }
            }
            for (var index = 0; index < scratch.Count; index++)
            {
                bodies.Remove(scratch[index]);
            }
            scratch.Clear();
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

        private struct Holder
        {
            internal UnitEntityData Unit;
            internal bool AtBody;
        }

        // The units that hold one rider of one pair, in the order they came to hold it. AtBody: the unit engages the rider at the
        // pair's body as of its last refresh (a holder without it is native's own, and native's own collection speaks for it).
        private sealed class Body
        {
            private readonly UnitEntityData mount;
            private readonly object owner;
            private readonly long generation;
            internal readonly List<Holder> Holders = new List<Holder>();

            internal Body(MountedProvocationPair pair, IEnumerable<UnitEntityData> nativeHolders)
            {
                mount = pair.Mount;
                owner = pair.Owner;
                generation = pair.Generation;
                foreach (var unit in nativeHolders)
                {
                    if (unit != null && IndexOf(unit) < 0) Holders.Add(new Holder { Unit = unit });
                }
            }

            internal bool Is(MountedProvocationPair pair)
            {
                return MountedRangedProvocationPolicy.SamePair(ReferenceEquals(pair.Mount, mount), ReferenceEquals(pair.Owner, owner), generation, pair.Generation);
            }

            internal int IndexOf(UnitEntityData unit)
            {
                for (var index = 0; index < Holders.Count; index++)
                {
                    if (ReferenceEquals(Holders[index].Unit, unit)) return index;
                }
                return -1;
            }

            internal bool HeldAtBody(UnitEntityData unit)
            {
                var index = IndexOf(unit);
                return index >= 0 && Holders[index].AtBody;
            }

            internal void Hold(UnitEntityData unit, bool atBody)
            {
                var index = IndexOf(unit);
                if (index < 0) Holders.Add(new Holder { Unit = unit, AtBody = atBody });
                else Holders[index] = new Holder { Unit = unit, AtBody = atBody };
            }

            internal void Release(UnitEntityData unit)
            {
                var index = IndexOf(unit);
                if (index >= 0) Holders.RemoveAt(index);
            }
        }

        private sealed class Record
        {
            private readonly UnitEntityData mount;
            private readonly object owner;
            private readonly long generation;
            internal readonly string Weapon;

            internal Record(MountedProvocationPair pair, string weapon)
            {
                mount = pair.Mount;
                owner = pair.Owner;
                generation = pair.Generation;
                Weapon = weapon;
            }

            internal bool Is(MountedProvocationPair pair)
            {
                return MountedRangedProvocationPolicy.SamePair(ReferenceEquals(pair.Mount, mount), ReferenceEquals(pair.Owner, owner), generation, pair.Generation);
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
                answers[attacker] = accepted;
            }

            internal void Unanswer(UnitEntityData attacker)
            {
                if (attacker != null) answers.Remove(attacker);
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
