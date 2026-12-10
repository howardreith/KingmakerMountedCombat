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
    // The bridge keeps two things for each engagement controller and writes nothing native:
    //   - for each rider of a mounted pair, the units that hold it engaged at the pair's body (Body): native's own engagement rule with
    //     the rider's body widened to the mount's, decided where native decides its own (around native's refresh of each unit) and
    //     ended where native ends its own (UnitCombatState.Clear). It starts from native's own holders and is kept in a dictionary
    //     as native keeps its own, so it is walked in the order native would walk the same history. Nothing reads it but the
    //     provocation loop below;
    //   - the riders native queued from a ranged weapon roll (Record), for as long as native's queue holds them.
    // For such a rider, native's provocation loop is given the rider's holders (native's own and the body's) instead of native's own
    // collection alone. An unmounted unit, a melee roll, an exempt roll and a spell's roll get native's own collection back. Unless
    // every site is bound it does nothing at all.
    internal sealed class MountedRangedProvocationBridge
    {
        private const int MaximumReportedFaults = 3;
        private const int MaximumOpenTraces = 8;
        // The trace is one line per shot the bridge added candidates to; a session logs at most this many and says so once.
        internal const int MaximumTraceLines = 200;
        private readonly Func<UnitEntityData, MountedProvocationPair> pairOf;
        private readonly Func<bool> everySiteBound;
        private readonly Action<List<UnitEntityData>> collectMountedRiders;
        private readonly Func<UnitCombatEngagementController, UnitEntityData, bool> nativeQueueHolds;
        private readonly IModLogger logger;
        // What is kept, for each engagement controller that was heard from. The table holds a controller's state only as long as
        // the controller itself lives; the bridge never keeps a controller, or what it kept for one, alive.
        private System.Runtime.CompilerServices.ConditionalWeakTable<UnitCombatEngagementController, State> states = new System.Runtime.CompilerServices.ConditionalWeakTable<UnitCombatEngagementController, State>();
        private readonly List<UnitEntityData> roster = new List<UnitEntityData>();
        // The controller whose tick started last.
        private WeakReference ticking;
        private int reportedFaults, traceLines;

        // pairOf: the relationship facts of a unit. everySiteBound: whether both rewritten methods are bound. collectMountedRiders:
        // adds the riders of the pairs that are mounted now to the list it is given. nativeQueueHolds: whether native's own
        // provocation queue holds a unit.
        internal MountedRangedProvocationBridge(
            Func<UnitEntityData, MountedProvocationPair> pairOf,
            Func<bool> everySiteBound,
            Action<List<UnitEntityData>> collectMountedRiders,
            Func<UnitCombatEngagementController, UnitEntityData, bool> nativeQueueHolds,
            IModLogger logger)
        {
            this.pairOf = pairOf ?? throw new ArgumentNullException(nameof(pairOf));
            this.everySiteBound = everySiteBound ?? throw new ArgumentNullException(nameof(everySiteBound));
            this.collectMountedRiders = collectMountedRiders ?? throw new ArgumentNullException(nameof(collectMountedRiders));
            this.nativeQueueHolds = nativeQueueHolds ?? throw new ArgumentNullException(nameof(nativeQueueHolds));
            this.logger = logger;
        }

        internal int PendingRangedProvokerCount => Ticking()?.Records.Count ?? 0;

        internal int BodyCount => Ticking()?.Bodies.Count ?? 0;

        internal int BodyHolderCount(UnitEntityData rider)
        {
            Body body;
            var state = Ticking();
            return state != null && rider != null && state.Bodies.TryGetValue(rider, out body) ? body.Holders.Count : 0;
        }

        // Whether anything at all is kept for this controller.
        internal bool Holds(UnitCombatEngagementController controller)
        {
            State state;
            return controller != null && states.TryGetValue(controller, out state) &&
                (state.Records.Count != 0 || state.Bodies.Count != 0 || state.Open.Count != 0 || state.Riders.Count != 0);
        }

        internal bool TraceOpen => (Ticking()?.Open.Count ?? 0) != 0;

        internal long ContributedCandidateCount { get; private set; }

        internal string LastTrace { get; private set; }

        // Prefix of native Tick. What was kept for the controller that ticked before ends when another one ticks. For this one:
        // records that the last tick may have drained without the helpers, records native's queue no longer holds and whatever
        // belonged to a pair that is no longer that pair end here; and the mounted riders of this tick are read once, each with its
        // holders, which start from native's own before native refreshes anybody.
        internal void NativeTickStarting(UnitCombatEngagementController controller)
        {
            try
            {
                if (controller == null)
                {
                    return;
                }
                var previous = ticking == null ? null : ticking.Target as UnitCombatEngagementController;
                if (!ReferenceEquals(previous, controller))
                {
                    State old;
                    if (previous != null && states.TryGetValue(previous, out old)) old.Forget();
                    ticking = new WeakReference(controller);
                }
                var state = states.GetOrCreateValue(controller);
                state.Riders.Clear();
                // A trace still open when a tick starts belongs to a walk nobody finished, unless this tick started inside another
                // one's walk (a tick that threw never reached its postfix: with no walk in progress it is over).
                if (state.Depth > 0 && state.Open.Count == 0) state.Depth = 0;
                if (state.Depth == 0) state.Open.Clear();
                state.Depth++;
                if (!everySiteBound())
                {
                    state.Forget();
                    return;
                }
                EndRecordsOfATickWithoutHelpers(state);
                state.Tick++;
                state.HelperSeen = false;
                EndRecordsNativeNoLongerQueues(controller, state);
                ReadMountedRiders(state);
            }
            catch (Exception error)
            {
                Report("the start of a native engagement tick was not observed", error);
            }
        }

        // The riders of this tick and their pairs, read once; a body for each (a new one starts from native's own holders, in the
        // order native walks them); records and bodies of anything that is no longer that pair end.
        private void ReadMountedRiders(State state)
        {
            roster.Clear();
            try
            {
                collectMountedRiders(roster);
                for (var index = 0; index < roster.Count; index++)
                {
                    var rider = roster[index];
                    if (rider == null || rider.CombatState == null || state.RidesThisTick(rider))
                    {
                        continue;
                    }
                    var pair = pairOf(rider);
                    if (!pair.Mounted || !ReferenceEquals(pair.Rider, rider) || pair.Mount == null || pair.Mount.CombatState == null)
                    {
                        continue;
                    }
                    Body body;
                    if (!state.Bodies.TryGetValue(rider, out body) || !body.Is(pair))
                    {
                        body = new Body(pair, rider.CombatState.EngagedBy);
                        state.Bodies[rider] = body;
                    }
                    state.Riders.Add(new RiderOfTick { Rider = rider, Pair = pair, Body = body });
                }
            }
            finally
            {
                roster.Clear();
            }
            if (state.Bodies.Count != state.Riders.Count)
            {
                foreach (var rider in new List<UnitEntityData>(state.Bodies.Keys))
                {
                    if (!state.RidesThisTick(rider)) state.Bodies.Remove(rider);
                }
            }
            if (state.Records.Count != 0)
            {
                foreach (var rider in new List<UnitEntityData>(state.Records.Keys))
                {
                    var entry = state.RiderOf(rider);
                    if (entry == null || !state.Records[rider].Is(entry.Pair)) state.Records.Remove(rider);
                }
            }
        }

        // Prefix of native TickUnit(unit): what native is about to read for its own decision is read here for each mounted rider at
        // the pair's body, before anything native does inside the refresh can change it. This runs for every unit native refreshes:
        // with nobody mounted it finds an empty list and returns.
        internal void NativeEngagementRefreshing(UnitCombatEngagementController controller, UnitEntityData unit)
        {
            var state = TickingState(controller);
            if (state == null || state.Riders.Count == 0)
            {
                return;
            }
            for (var index = 0; index < state.Riders.Count; index++)
            {
                var entry = state.Riders[index];
                entry.Unit = unit;
                entry.Read = false;
                entry.Remembers = false;
                entry.AtBody = false;
                try
                {
                    var rider = entry.Rider;
                    if (unit == null || ReferenceEquals(unit, rider) || ReferenceEquals(unit, entry.Pair.Mount) || unit.CombatState == null)
                    {
                        entry.Unit = null;
                        continue;
                    }
                    entry.Remembers = rider.Descriptor.State.IsConscious && RemembersAsEnemy(unit, rider);
                    // The terms at the body matter only for a unit that could be admitted or is already held.
                    if (entry.Remembers || entry.Body.Holds(unit))
                    {
                        entry.AtBody = entry.Pair.RiderSeated && EngagesAtBody(unit, rider, entry.Pair.Mount);
                    }
                    entry.Read = true;
                }
                catch (Exception error)
                {
                    Report("one unit's hold on one rider could not be read", error);
                }
            }
        }

        // Postfix of native TickUnit(unit): native has decided whom this unit engages. Native's own answer for each mounted rider is
        // read (not recomputed) and joined with what was read before the refresh, by native's own rule. A unit that could not be
        // read holds nobody at the body.
        internal void NativeEngagementRefreshed(UnitCombatEngagementController controller, UnitEntityData unit)
        {
            var state = TickingState(controller);
            if (state == null || state.Riders.Count == 0)
            {
                return;
            }
            for (var index = 0; index < state.Riders.Count; index++)
            {
                var entry = state.Riders[index];
                if (unit == null || !ReferenceEquals(entry.Unit, unit))
                {
                    continue;
                }
                entry.Unit = null;
                var read = entry.Read;
                var nativeHolds = false;
                try
                {
                    nativeHolds = unit.CombatState.IsEngage(entry.Rider);
                }
                catch (Exception error)
                {
                    read = false;
                    Report("one unit's hold on one rider could not be read", error);
                }
                var atBody = read && entry.AtBody;
                switch (MountedRangedProvocationPolicy.Refresh(entry.Body.Holds(unit), nativeHolds, read && entry.Remembers, atBody))
                {
                    case MountedBodyHolderChange.Admit:
                    case MountedBodyHolderChange.Keep:
                        entry.Body.Hold(unit, atBody);
                        break;
                    case MountedBodyHolderChange.Release:
                        entry.Body.Release(unit);
                        break;
                }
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
        // as held. The same ends here. A shot native still has queued for the unit stays recorded: its record ends with native's
        // queue. Outside a tick (combat ending, an area unloading) a body nobody holds any more is dropped altogether.
        internal void NativeEngagementCleared(UnitEntityData unit)
        {
            try
            {
                var state = Ticking();
                if (unit == null || state == null || state.Bodies.Count == 0)
                {
                    return;
                }
                Body own;
                if (state.Bodies.TryGetValue(unit, out own)) own.ReleaseAll();
                foreach (var body in state.Bodies.Values)
                {
                    body.Release(unit);
                }
                if (state.Riders.Count == 0) state.DropEmptyBodies();
            }
            catch (Exception error)
            {
                Report("the end of a unit's engagements was not observed", error);
            }
        }

        // Called by the roll site right after native's own ProvokeAttackOfOpportunity(unit) in the RuleAttackRoll handler, so only for a
        // roll native classified as provoking. A roll outside a weapon attack (a spell's ranged touch) is not this repair's subject.
        // The record belongs to the controller that received the roll, whether or not it has ticked yet.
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
                var state = states.GetOrCreateValue(controller);
                state.Records[unit] = new Record(pair, rule.Weapon?.Blueprint?.name, state.Tick);
            }
            catch (Exception error)
            {
                Report("a native ranged roll was not observed", error);
            }
        }

        // Called by the tick site in place of the one EngagedBy read. native is that read's own result and is returned unchanged (the
        // same object) unless this exact unit is a recorded rider of the same pair and units hold it at the pair's body that native's
        // collection lacks; then the rider's holders are returned, native's own and the body's, each once, in the order the holders
        // are kept. Nothing about the holders is decided here: that was decided around the refresh, where native decided its own.
        // Any failure here returns native's collection.
        internal IEnumerable<UnitEntityData> Candidates(
            UnitCombatEngagementController controller,
            UnitEntityData unit,
            IEnumerable<UnitEntityData> native)
        {
            try
            {
                State state;
                if (controller == null || !states.TryGetValue(controller, out state))
                {
                    return native;
                }
                // The tick that is running has its helpers.
                state.HelperSeen = true;
                Record record;
                Body body;
                if (unit == null || state.Records.Count == 0 || !state.Records.TryGetValue(unit, out record) || !state.Bodies.TryGetValue(unit, out body))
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
                var candidates = MountedRangedProvocationPolicy.Asked(body.Holders.Keys, body.HeldAtBody, native, unit, pair.Mount, added);
                if (added.Count == 0)
                {
                    return native;
                }
                ContributedCandidateCount += added.Count;
                var trace = traceLines < MaximumTraceLines ? new Trace(unit, pair.Mount, record.Weapon, candidates, added) : null;
                return Walk(state, native, body, candidates, trace);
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

        // The candidates as native's own loop walks them. Native walks a live collection: when it changes while native walks it,
        // native's next step throws, its tick ends there and its queue keeps the unit for the next tick. The same holds here, for
        // native's own collection and for the holders: both are stepped along with the candidates, through native's last step.
        // Each walk has its own trace, open exactly while it lasts; a walk that ends while native is still asking a unit (its
        // request threw) leaves that unit unanswered.
        private IEnumerable<UnitEntityData> Walk(State state, IEnumerable<UnitEntityData> native, Body body, List<UnitEntityData> candidates, Trace walked)
        {
            var trace = walked == null ? null : walked.Fresh();
            IEnumerator<UnitEntityData> nativeWalk = null;
            IEnumerator<KeyValuePair<UnitEntityData, bool>> bodyWalk = null;
            var completed = false;
            try
            {
                nativeWalk = native.GetEnumerator();
                bodyWalk = body.Holders.GetEnumerator();
                if (trace != null)
                {
                    if (state.Open.Count >= MaximumOpenTraces) state.Open.RemoveAt(0);
                    state.Open.Add(trace);
                }
                for (var index = 0; index < candidates.Count; index++)
                {
                    nativeWalk.MoveNext();
                    bodyWalk.MoveNext();
                    if (trace != null) trace.Current = candidates[index];
                    yield return candidates[index];
                    // Native came back for its next step: its request of that unit has returned.
                    if (trace != null) trace.Current = null;
                }
                nativeWalk.MoveNext();
                bodyWalk.MoveNext();
                completed = true;
            }
            finally
            {
                if (nativeWalk != null) nativeWalk.Dispose();
                if (bodyWalk != null) bodyWalk.Dispose();
                if (trace != null)
                {
                    if (!completed) trace.Unanswer(trace.Current);
                    trace.Current = null;
                    state.Open.Remove(trace);
                    Emit(trace);
                }
            }
        }

        // Observation only: native's own answer to the request it makes of the unit it is asking right now, for that rider, in the
        // walk that is asking (the innermost one that holds that unit). The last answer before native moves on is the request's own
        // (a request nested inside it returns first). Any other request, by any unit at any time, is not this shot's.
        internal void ObserveNativeRequest(UnitEntityData attacker, UnitEntityData target, bool accepted)
        {
            var state = Ticking();
            if (state == null || attacker == null)
            {
                return;
            }
            for (var index = state.Open.Count - 1; index >= 0; index--)
            {
                var trace = state.Open[index];
                if (ReferenceEquals(attacker, trace.Current) && ReferenceEquals(target, trace.Rider))
                {
                    trace.Answer(attacker, accepted);
                    return;
                }
            }
        }

        // Called by the clear site right after native's own Clear of its provocation queue: the records of that queue end exactly
        // there. A tick that throws before it keeps native's queue, and the records with it, for native's retry; a tick that throws
        // after it leaves nothing behind.
        internal void NativeQueueCleared(UnitCombatEngagementController controller)
        {
            try
            {
                State state;
                if (controller != null && states.TryGetValue(controller, out state))
                {
                    state.HelperSeen = true;
                    state.Records.Clear();
                }
            }
            catch (Exception error)
            {
                Report("the records of a cleared queue were not ended", error);
            }
        }

        // Postfix of native Tick (the tick returned): a tick that returned without calling a helper drained its queue without them,
        // and a record native's queue no longer holds is over, whatever the call sites did or were. The riders read for the tick are
        // let go, and bodies nobody holds are dropped (the next tick starts them again from native's own holders).
        internal void NativeTickCompleted(UnitCombatEngagementController controller)
        {
            try
            {
                State state;
                if (controller != null && states.TryGetValue(controller, out state))
                {
                    if (state.Depth > 0) state.Depth--;
                    state.Riders.Clear();
                    state.DropEmptyBodies();
                    EndRecordsOfATickWithoutHelpers(state);
                    EndRecordsNativeNoLongerQueues(controller, state);
                }
            }
            catch (Exception error)
            {
                Report("the end of a native engagement tick was not observed", error);
            }
        }

        internal void Reset()
        {
            states = new System.Runtime.CompilerServices.ConditionalWeakTable<UnitCombatEngagementController, State>();
            ticking = null;
            roster.Clear();
        }

        private State Ticking()
        {
            var controller = ticking == null ? null : ticking.Target as UnitCombatEngagementController;
            State state;
            return controller != null && states.TryGetValue(controller, out state) ? state : null;
        }

        private State TickingState(UnitCombatEngagementController controller)
        {
            State state;
            return controller != null && ticking != null && ReferenceEquals(ticking.Target, controller) && states.TryGetValue(controller, out state) ? state : null;
        }

        // A tick that started and called no helper ran without them (another patch rebuilt it), or threw before its first one; either
        // way the records made before it started can no longer be vouched for: native may have drained its queue, and the rider may
        // be queued again for another reason. They end; a shot made since stays.
        private static void EndRecordsOfATickWithoutHelpers(State state)
        {
            if (state.Tick == 0 || state.HelperSeen || state.Records.Count == 0)
            {
                return;
            }
            foreach (var rider in new List<UnitEntityData>(state.Records.Keys))
            {
                if (state.Records[rider].MadeAfterTick < state.Tick) state.Records.Remove(rider);
            }
        }

        private void EndRecordsNativeNoLongerQueues(UnitCombatEngagementController controller, State state)
        {
            if (state.Records.Count == 0)
            {
                return;
            }
            foreach (var rider in new List<UnitEntityData>(state.Records.Keys))
            {
                if (!nativeQueueHolds(controller, rider)) state.Records.Remove(rider);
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

        // What is kept for one engagement controller.
        private sealed class State
        {
            internal readonly Dictionary<UnitEntityData, Record> Records = new Dictionary<UnitEntityData, Record>();
            internal readonly Dictionary<UnitEntityData, Body> Bodies = new Dictionary<UnitEntityData, Body>();
            // The mounted riders of the tick that is running (read in its prefix, let go in its postfix).
            internal readonly List<RiderOfTick> Riders = new List<RiderOfTick>();
            // The traces of the walks native is in the middle of.
            internal readonly List<Trace> Open = new List<Trace>();
            // The number of ticks this controller has started, and whether the last one called a helper.
            internal long Tick;
            internal bool HelperSeen;
            // Ticks that started and have not returned (more than one: a tick started inside another's walk).
            internal int Depth;

            internal void Forget()
            {
                Records.Clear();
                Bodies.Clear();
                Riders.Clear();
                Open.Clear();
                Depth = 0;
            }

            internal RiderOfTick RiderOf(UnitEntityData rider)
            {
                for (var index = 0; index < Riders.Count; index++)
                {
                    if (ReferenceEquals(Riders[index].Rider, rider)) return Riders[index];
                }
                return null;
            }

            internal bool RidesThisTick(UnitEntityData rider) => RiderOf(rider) != null;

            internal void DropEmptyBodies()
            {
                if (Bodies.Count == 0)
                {
                    return;
                }
                foreach (var rider in new List<UnitEntityData>(Bodies.Keys))
                {
                    if (Bodies[rider].Holders.Count == 0) Bodies.Remove(rider);
                }
            }
        }

        // One mounted rider for the running tick, and what was read for the unit native is refreshing.
        private sealed class RiderOfTick
        {
            internal UnitEntityData Rider;
            internal MountedProvocationPair Pair;
            internal Body Body;
            internal UnitEntityData Unit;
            internal bool Read, Remembers, AtBody;
        }

        // The units that hold one rider of one pair. Kept as native keeps its own (a dictionary, added to on engaging and removed
        // from on disengaging), so its walking order is native's for the same history. The value: the unit engages the rider at the
        // pair's body as of its last refresh (a holder without it is native's own, and native's own collection speaks for it).
        private sealed class Body
        {
            private readonly UnitEntityData mount;
            private readonly object owner;
            private readonly long generation;
            internal readonly Dictionary<UnitEntityData, bool> Holders = new Dictionary<UnitEntityData, bool>();

            internal Body(MountedProvocationPair pair, IEnumerable<UnitEntityData> nativeHolders)
            {
                mount = pair.Mount;
                owner = pair.Owner;
                generation = pair.Generation;
                foreach (var unit in nativeHolders)
                {
                    if (unit != null && !Holders.ContainsKey(unit)) Holders.Add(unit, false);
                }
            }

            internal bool Is(MountedProvocationPair pair)
            {
                return MountedRangedProvocationPolicy.SamePair(ReferenceEquals(pair.Mount, mount), ReferenceEquals(pair.Owner, owner), generation, pair.Generation);
            }

            internal bool Holds(UnitEntityData unit) => unit != null && Holders.ContainsKey(unit);

            internal bool HeldAtBody(UnitEntityData unit)
            {
                bool atBody;
                return unit != null && Holders.TryGetValue(unit, out atBody) && atBody;
            }

            internal void Hold(UnitEntityData unit, bool atBody)
            {
                bool was;
                if (!Holders.TryGetValue(unit, out was)) Holders.Add(unit, atBody);
                else if (was != atBody) Holders[unit] = atBody;
            }

            internal void Release(UnitEntityData unit)
            {
                if (unit != null) Holders.Remove(unit);
            }

            internal void ReleaseAll()
            {
                if (Holders.Count != 0) Holders.Clear();
            }
        }

        private sealed class Record
        {
            private readonly UnitEntityData mount;
            private readonly object owner;
            private readonly long generation;
            internal readonly string Weapon;
            // The number of ticks the controller had started when native queued the roll.
            internal readonly long MadeAfterTick;

            internal Record(MountedProvocationPair pair, string weapon, long madeAfterTick)
            {
                mount = pair.Mount;
                owner = pair.Owner;
                generation = pair.Generation;
                Weapon = weapon;
                MadeAfterTick = madeAfterTick;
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

            // The same shot with no answers yet: each walk of the candidates answers for itself.
            internal Trace Fresh() => new Trace(Rider, mount, weapon, candidates, added);

            internal UnitEntityData Rider { get; }

            // The unit native's loop holds right now (null outside the walk).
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
