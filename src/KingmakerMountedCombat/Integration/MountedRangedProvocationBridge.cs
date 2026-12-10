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
        // The trace is one line per shot the bridge added candidates to, written only by a build that traces (a diagnostic
        // candidate; a release writes none); a session logs at most this many and says so once.
        internal const int MaximumTraceLines = 200;
        private readonly Func<UnitEntityData, MountedProvocationPair> pairOf;
        private readonly Func<bool> everySiteBound;
        private readonly Action<List<UnitEntityData>> collectMountedRiders;
        private readonly Func<UnitCombatEngagementController, UnitEntityData, bool> nativeQueueHolds;
        private readonly Func<int> frameNumber;
        private readonly IModLogger logger;
        private readonly Func<bool> traceEnabled;
        // What is kept, for each engagement controller that was heard from. The table holds a controller's state only as long as
        // the controller itself lives; the bridge never keeps a controller, or what it kept for one, alive.
        private System.Runtime.CompilerServices.ConditionalWeakTable<UnitCombatEngagementController, State> states =
            new System.Runtime.CompilerServices.ConditionalWeakTable<UnitCombatEngagementController, State>();
        // The controllers that have state (weakly), so that one that stopped being heard from can be let go.
        private readonly List<WeakReference> heard = new List<WeakReference>();
        private readonly List<UnitEntityData> roster = new List<UnitEntityData>();
        // The controller whose tick started last.
        private WeakReference ticking;
        private int reportedFaults, traceLines;

        // pairOf: the relationship facts of a unit. everySiteBound: whether both rewritten methods are bound. collectMountedRiders:
        // adds the riders of the pairs that are mounted now to the list it is given. nativeQueueHolds: whether native's own
        // provocation queue holds a unit. frameNumber: the engine's frame count. traceEnabled: whether this build writes the
        // per-shot trace line at all (a diagnostic candidate does; a release does not: BuildIdentity.RangedProvocationTrace).
        internal MountedRangedProvocationBridge(
            Func<UnitEntityData, MountedProvocationPair> pairOf,
            Func<bool> everySiteBound,
            Action<List<UnitEntityData>> collectMountedRiders,
            Func<UnitCombatEngagementController, UnitEntityData, bool> nativeQueueHolds,
            Func<int> frameNumber,
            IModLogger logger,
            Func<bool> traceEnabled)
        {
            this.traceEnabled = traceEnabled ?? throw new ArgumentNullException(nameof(traceEnabled));
            this.pairOf = pairOf ?? throw new ArgumentNullException(nameof(pairOf));
            this.everySiteBound = everySiteBound ?? throw new ArgumentNullException(nameof(everySiteBound));
            this.collectMountedRiders = collectMountedRiders ?? throw new ArgumentNullException(nameof(collectMountedRiders));
            this.nativeQueueHolds = nativeQueueHolds ?? throw new ArgumentNullException(nameof(nativeQueueHolds));
            this.frameNumber = frameNumber ?? throw new ArgumentNullException(nameof(frameNumber));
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
                (state.Records.Count != 0 || state.Bodies.Count != 0 || state.Open.Count != 0 || state.Riders.Count != 0 || state.Refreshes.Count != 0);
        }

        internal bool TraceOpen => (Ticking()?.Open.Count ?? 0) != 0;

        internal long ContributedCandidateCount { get; private set; }

        internal string LastTrace { get; private set; }

        // Prefix of native Tick. A controller that is no longer heard from is let go. For this one: records that the last tick may
        // have drained without the helpers, records native's queue no longer holds and whatever belonged to a pair that is no longer
        // that pair end here; and the mounted riders of this tick are read once, each with its holders, which start from native's
        // own before native refreshes anybody. A tick started inside this controller's own tick is part of that tick.
        internal void NativeTickStarting(UnitCombatEngagementController controller)
        {
            try
            {
                if (controller == null)
                {
                    return;
                }
                var frame = frameNumber();
                var state = StateOf(controller);
                state.HeardFrame = frame;
                LetGoOfControllersNotHeardFrom(controller, frame);
                if (ticking == null || !ReferenceEquals(ticking.Target, controller)) ticking = new WeakReference(controller);
                // A tick of an earlier frame that never returned threw: it is over.
                if (state.Depth > 0 && state.TickFrame != frame) state.Unwind();
                if (state.Depth > 0)
                {
                    state.Depth++;
                    return;
                }
                state.Unwind();
                state.Depth = 1;
                state.TickFrame = frame;
                if (!everySiteBound())
                {
                    state.Forget();
                    return;
                }
                EndRecordsOfATickWithoutHelpers(state);
                state.Tick++;
                state.HelperSeen = false;
                state.ClearSeen = false;
                EndRecordsNativeNoLongerQueues(controller, state);
                ReadMountedRiders(state);
            }
            catch (Exception error)
            {
                Report("the start of a native engagement tick was not observed", error);
            }
        }

        // The riders of this tick and their pairs, read once. A rider that is engaged or in combat gets its holders if it has none
        // for this pair (they start from native's own, in the order native walks them); holders are kept for as long as the pair is
        // that pair, also while nobody holds the rider, as native keeps its own dictionary. A rider whose pair cannot be read is not
        // a rider of this tick. Records and holders of anything that is not a rider of this tick end.
        private void ReadMountedRiders(State state)
        {
            roster.Clear();
            try
            {
                collectMountedRiders(roster);
                for (var index = 0; index < roster.Count; index++)
                {
                    var rider = roster[index];
                    try
                    {
                        if (rider == null || rider.CombatState == null || state.RiderOf(rider) != null)
                        {
                            continue;
                        }
                        var pair = pairOf(rider);
                        if (!pair.Mounted || !ReferenceEquals(pair.Rider, rider) || pair.Mount == null || pair.Mount.CombatState == null)
                        {
                            continue;
                        }
                        Body body;
                        if (state.Bodies.TryGetValue(rider, out body) && !body.Is(pair))
                        {
                            state.Bodies.Remove(rider);
                            body = null;
                        }
                        if (body == null && (rider.IsInCombat || rider.CombatState.EngagedBy.Count != 0))
                        {
                            body = new Body(pair, rider, rider.CombatState.EngagedBy);
                            state.Bodies[rider] = body;
                        }
                        else if (body != null && !body.Diverged)
                        {
                            // Nobody has been held at the body only: the holders are native's own. Each refresh already made
                            // native's change to them; anything native changed elsewhere since is made here, as a difference (a
                            // holder that left is removed, a new one added), so the places native's dictionary freed stay freed.
                            body.FollowNative(rider, rider.CombatState.EngagedBy);
                        }
                        state.Riders.Add(new RiderOfTick { Rider = rider, Pair = pair, Body = body });
                    }
                    catch (Exception error)
                    {
                        Report("one mounted rider could not be read at the start of a native engagement tick", error);
                    }
                }
            }
            finally
            {
                roster.Clear();
            }
            if (state.Bodies.Count != 0)
            {
                foreach (var rider in new List<UnitEntityData>(state.Bodies.Keys))
                {
                    if (state.RiderOf(rider) == null) state.Bodies.Remove(rider);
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
            var refresh = state.Begin(unit);
            for (var index = 0; index < state.Riders.Count; index++)
            {
                var entry = state.Riders[index];
                try
                {
                    var rider = entry.Rider;
                    if (unit == null || ReferenceEquals(unit, rider) || ReferenceEquals(unit, entry.Pair.Mount) || unit.CombatState == null)
                    {
                        refresh.Skip[index] = true;
                        continue;
                    }
                    var remembers = rider.Descriptor.State.IsConscious && RemembersAsEnemy(unit, rider);
                    // The terms at the body matter only for a unit that could be admitted there, or that holds the rider and was
                    // admitted as an enemy (a unit native merely registers is native's own business and never held at the body).
                    if (MountedRangedProvocationPolicy.ReadsBodyTerms(remembers, entry.Body != null && entry.Body.Admitted(unit)))
                    {
                        refresh.AtBody[index] = SeatedNow(entry) && EngagesAtBody(unit, rider, entry.Pair.Mount);
                    }
                    refresh.Remembers[index] = remembers;
                    refresh.Read[index] = true;
                }
                catch (Exception error)
                {
                    Report("one unit's hold on one rider could not be read", error);
                }
            }
        }

        // Whether the rider is on its saddle now, in the pair it was read in at the tick's start.
        private bool SeatedNow(RiderOfTick entry)
        {
            var pair = pairOf(entry.Rider);
            return pair.Mounted && ReferenceEquals(pair.Rider, entry.Rider) && pair.RiderSeated &&
                MountedRangedProvocationPolicy.SamePair(ReferenceEquals(pair.Mount, entry.Pair.Mount), ReferenceEquals(pair.Owner, entry.Pair.Owner),
                    entry.Pair.Generation, pair.Generation);
        }

        // Postfix of native TickUnit(unit): native has decided whom this unit engages. Native's own answer for each mounted rider is
        // read (not recomputed) and joined with what was read before this same refresh, by native's own rule. A unit that could not
        // be read, or whose refresh has no reading of its own, holds nobody at the body.
        internal void NativeEngagementRefreshed(UnitCombatEngagementController controller, UnitEntityData unit)
        {
            var state = TickingState(controller);
            if (state == null || state.Riders.Count == 0)
            {
                return;
            }
            var refresh = state.End(unit);
            try
            {
                // A refresh of this unit that started later has already returned and decided: this older one decides nothing.
                if (refresh != null && refresh.Superseded)
                {
                    return;
                }
                state.Supersede(unit);
                for (var index = 0; index < state.Riders.Count; index++)
                {
                    var entry = state.Riders[index];
                    var known = refresh != null && index < refresh.Count;
                    if (unit == null || ReferenceEquals(unit, entry.Rider) || ReferenceEquals(unit, entry.Pair.Mount) || known && refresh.Skip[index])
                    {
                        continue;
                    }
                    var read = known && refresh.Read[index] && !refresh.Invalid[index];
                    var nativeHolds = false;
                    try
                    {
                        nativeHolds = unit.CombatState != null && unit.CombatState.IsEngage(entry.Rider);
                    }
                    catch (Exception error)
                    {
                        read = false;
                        Report("one unit's hold on one rider could not be read", error);
                    }
                    var atBody = read && refresh.AtBody[index];
                    var remembers = read && refresh.Remembers[index];
                    var held = entry.Body != null && entry.Body.Holds(unit);
                    switch (MountedRangedProvocationPolicy.Refresh(held, nativeHolds, remembers, atBody))
                    {
                        case MountedBodyHolderChange.Admit:
                        case MountedBodyHolderChange.Keep:
                            if (entry.Body == null)
                            {
                                // A rider nobody held and that was out of combat: its holders start here, as native's own do.
                                entry.Body = new Body(entry.Pair, entry.Rider, entry.Rider.CombatState.EngagedBy);
                                state.Bodies[entry.Rider] = entry.Body;
                            }
                            // The holders are about to differ from native's for the first time: what native has right now, in
                            // native's order, is what they start from.
                            if (!nativeHolds && !entry.Body.Diverged) entry.Body.FollowNative(entry.Rider, entry.Rider.CombatState.EngagedBy, unit);
                            // The same change native made to its own dictionary in this refresh, made to this one right after it:
                            // the two dictionaries go through the same additions and removals in the same order.
                            entry.Body.Hold(unit, atBody, remembers, nativeHolds);
                            // Held where native does not hold: from here on the holders' history is not native's own any more.
                            if (!nativeHolds) entry.Body.Diverged = true;
                            break;
                        case MountedBodyHolderChange.Release:
                            entry.Body.Release(unit);
                            break;
                    }
                }
            }
            catch (Exception error)
            {
                Report("one unit's hold on the mounted riders could not be refreshed", error);
            }
            finally
            {
                state.Recycle(refresh);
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
        // as held. The same ends here, and what was read before a refresh that is still running no longer stands for the unit. A shot
        // native still has queued for the unit stays recorded: its record ends with native's queue.
        internal void NativeEngagementCleared(UnitEntityData unit)
        {
            try
            {
                var state = Ticking();
                if (unit == null || state == null || state.Bodies.Count == 0 && state.Refreshes.Count == 0)
                {
                    return;
                }
                for (var running = 0; running < state.Refreshes.Count; running++)
                {
                    var refresh = state.Refreshes[running];
                    for (var index = 0; index < refresh.Count && index < state.Riders.Count; index++)
                    {
                        if (ReferenceEquals(refresh.Unit, unit) || ReferenceEquals(state.Riders[index].Rider, unit)) refresh.Invalid[index] = true;
                    }
                }
                Body own;
                if (state.Bodies.TryGetValue(unit, out own))
                {
                    // Native's Clear empties the dictionary (its history with it). Inside a tick the rider's entry keeps the object.
                    own.ReleaseAll();
                    if (state.Depth == 0) state.Bodies.Remove(unit);
                }
                foreach (var body in state.Bodies.Values)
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
                var state = StateOf(controller);
                state.HeardFrame = frameNumber();
                state.Records[unit] = new Record(pair, rule.Weapon?.Blueprint?.name, state.Tick, state.Depth > 0);
            }
            catch (Exception error)
            {
                Report("a native ranged roll was not observed", error);
            }
        }

        // Called by the tick site in place of the one EngagedBy read. native is that read's own result and is returned unchanged (the
        // same object) unless this exact unit is a recorded rider of this tick, in the same pair, whose holders are not native's own
        // collection in native's own order; then the rider's holders are returned, native's own and the body's, each once, in the
        // order the holders are kept. Nothing about the holders is decided here: that was decided around the refresh, where native
        // decided its own. Any failure here returns native's collection.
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
                if (unit == null || state.Records.Count == 0 || !state.Records.TryGetValue(unit, out record))
                {
                    return native;
                }
                // Only a rider read at the start of this tick, whose holders this tick's refresh decided.
                var entry = state.RiderOf(unit);
                var body = entry == null ? null : entry.Body;
                if (body == null)
                {
                    return native;
                }
                // The pair is read again now: a dismount, another mount or another owner since the roll ends the contribution.
                var pair = pairOf(unit);
                if (!Applies(pair, unit) || !record.Is(pair) || !body.Is(pair))
                {
                    return native;
                }
                // While every holder has always been native's own, native's collection is the answer, in native's own order.
                if (!body.Diverged)
                {
                    return native;
                }
                var added = new List<UnitEntityData>();
                var candidates = MountedRangedProvocationPolicy.Asked(body.Holders.Keys, Addable(body, unit, pair.Mount), native, unit, pair.Mount, added);
                if (added.Count == 0 && MountedRangedProvocationPolicy.SameOrder(candidates, native))
                {
                    return native;
                }
                ContributedCandidateCount += added.Count;
                return new Sequence(this, state, native, body, record, unit, pair.Mount, candidates, added);
            }
            catch (Exception error)
            {
                Report("the units at the mount's body were not added", error);
                return native;
            }
        }

        // Which holders, absent from the rider's own collection, the body adds: those that hold the rider at the body and that the
        // game's own collections do not leave out. The collections are the game's as it runs, read through native's getters: what
        // another mod makes of them (Call of the Wild returns a copy without allies) is what native's loop reads, and is honoured
        // here without knowing the mod. A unit that cannot be read is not added.
        private static Func<UnitEntityData, bool> Addable(Body body, UnitEntityData rider, UnitEntityData mount)
        {
            HashSet<UnitEntityData> mountHolders = null;
            return holder =>
            {
                try
                {
                    if (!body.HeldAtBody(holder) || holder.CombatState == null)
                    {
                        return false;
                    }
                    var forRider = holder.CombatState.IsEngage(rider);
                    var forMount = !forRider && holder.CombatState.IsEngage(mount);
                    if (forMount && mountHolders == null) mountHolders = new HashSet<UnitEntityData>(mount.CombatState.EngagedBy);
                    return !MountedRangedProvocationPolicy.LeftOutByNative(forRider, forMount, forMount && mountHolders.Contains(holder));
                }
                catch (Exception)
                {
                    return false;
                }
            };
        }

        // Whether the rider is, right now, the rider of the pair the record and the holders were made for.
        private bool StillThatPair(UnitEntityData rider, Record record, Body body)
        {
            try
            {
                var pair = pairOf(rider);
                return Applies(pair, rider) && record.Is(pair) && body.Is(pair);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private bool Applies(MountedProvocationPair pair, UnitEntityData unit)
        {
            return MountedRangedProvocationPolicy.Applies(
                everySiteBound(), true, pair.Mounted, ReferenceEquals(pair.Rider, unit), pair.Mount != null && pair.Mount.CombatState != null);
        }

        // What native is handed. Native takes its enumerator once, when it is handed the collection, and so does the first walk of
        // this sequence: the watched enumerator of native's own collection and the candidates are those of the handoff. Any further
        // walk (native makes none) starts afresh from the holders and native's collection as they are then.
        private sealed class Sequence : IEnumerable<UnitEntityData>
        {
            private readonly MountedRangedProvocationBridge bridge;
            private readonly State state;
            private readonly IEnumerable<UnitEntityData> native;
            private readonly Body body;
            private readonly Record record;
            private readonly UnitEntityData rider, mount;
            private List<UnitEntityData> candidates, added;
            private IEnumerator<UnitEntityData> nativeWalk;

            internal Sequence(MountedRangedProvocationBridge bridge, State state, IEnumerable<UnitEntityData> native, Body body, Record record,
                UnitEntityData rider, UnitEntityData mount, List<UnitEntityData> candidates, List<UnitEntityData> added)
            {
                this.bridge = bridge;
                this.state = state;
                this.native = native;
                this.body = body;
                this.record = record;
                this.rider = rider;
                this.mount = mount;
                this.candidates = candidates;
                this.added = added;
                nativeWalk = native.GetEnumerator();
            }

            public IEnumerator<UnitEntityData> GetEnumerator()
            {
                var walkNative = nativeWalk;
                var asked = candidates;
                var extra = added;
                nativeWalk = null;
                candidates = null;
                added = null;
                if (asked == null)
                {
                    Body current;
                    Record recorded;
                    if (!state.Records.TryGetValue(rider, out recorded) || !ReferenceEquals(recorded, record) ||
                        !state.Bodies.TryGetValue(rider, out current) || !ReferenceEquals(current, body) || !body.Diverged || !bridge.StillThatPair(rider, record, body))
                    {
                        // The shot, the pair or the holders it was handed over for have ended: native's own collection.
                        return native.GetEnumerator();
                    }
                    extra = new List<UnitEntityData>();
                    asked = MountedRangedProvocationPolicy.Asked(body.Holders.Keys, Addable(body, rider, mount), native, rider, mount, extra);
                    walkNative = native.GetEnumerator();
                }
                // A line for a walk units were added to (not for one whose order alone differs), in a build that traces, while the
                // session's lines last.
                var trace = bridge.traceEnabled() && extra.Count != 0 && bridge.traceLines < MaximumTraceLines ? new Trace(rider, mount, record.Weapon, asked, extra) : null;
                return bridge.Walk(state, walkNative, body, asked, extra, trace).GetEnumerator();
            }

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        // The candidates as native's own loop walks them. Native walks its own collection: when that collection changes while native
        // walks it, native's next step throws, its tick ends there and its queue keeps the unit for the next tick. That is native's
        // own failure and it is kept: native's own enumerator (whatever the game's getter returned: the live collection, or another
        // mod's copy, which never changes) is stepped along with the candidates, through native's last step. A change to the holders
        // this mod keeps is not native's and throws nothing: a unit the body added that no longer holds the rider at the body when
        // its turn comes (it died, left combat, the pair ended) is passed over, and native goes on to the next unit.
        // Each walk has its own trace, open exactly while it lasts; a walk that ends while native is still asking a unit (its
        // request threw) leaves that unit unanswered.
        private IEnumerable<UnitEntityData> Walk(
            State state,
            IEnumerator<UnitEntityData> nativeWalk,
            Body body,
            List<UnitEntityData> candidates,
            List<UnitEntityData> added,
            Trace walked)
        {
            // More walks in progress than the diagnostics follow: this one is asked like any other and has no line.
            var trace = walked == null || state.Open.Count >= MaximumOpenTraces ? null : walked;
            var completed = false;
            try
            {
                if (trace != null) state.Open.Add(trace);
                for (var index = 0; index < candidates.Count; index++)
                {
                    nativeWalk.MoveNext();
                    var candidate = candidates[index];
                    if (added.Contains(candidate) && !body.HeldAtBody(candidate))
                    {
                        continue;
                    }
                    if (trace != null) trace.Current = candidate;
                    yield return candidate;
                    // Native came back for its next step: its request of that unit has returned.
                    if (trace != null) trace.Current = null;
                }
                nativeWalk.MoveNext();
                completed = true;
            }
            finally
            {
                nativeWalk.Dispose();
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
                    state.ClearSeen = true;
                    state.Records.Clear();
                }
            }
            catch (Exception error)
            {
                Report("the records of a cleared queue were not ended", error);
            }
        }

        // Postfix of native Tick (the tick returned): a tick that returned without calling a helper drained its queue without them,
        // and a record native's queue no longer holds is over, whatever the call sites did or were. What was read for the tick is
        // let go.
        internal void NativeTickCompleted(UnitCombatEngagementController controller)
        {
            try
            {
                State state;
                if (controller == null || !states.TryGetValue(controller, out state))
                {
                    return;
                }
                if (state.Depth > 1)
                {
                    state.Depth--;
                    return;
                }
                state.Unwind();
                // A tick that returned cleared native's queue. If the clear helper was not what cleared it, the queue was drained
                // without it and nothing recorded before can be vouched for.
                if (!state.ClearSeen) state.Records.Clear();
                EndRecordsOfATickWithoutHelpers(state);
                EndRecordsNativeNoLongerQueues(controller, state);
            }
            catch (Exception error)
            {
                Report("the end of a native engagement tick was not observed", error);
            }
        }

        internal void Reset()
        {
            states = new System.Runtime.CompilerServices.ConditionalWeakTable<UnitCombatEngagementController, State>();
            heard.Clear();
            ticking = null;
            roster.Clear();
        }

        private State StateOf(UnitCombatEngagementController controller)
        {
            State state;
            if (!states.TryGetValue(controller, out state))
            {
                state = states.GetOrCreateValue(controller);
                heard.Add(new WeakReference(controller));
            }
            return state;
        }

        // A controller that was replaced stops ticking and receiving rolls. What was kept for one that has not been heard from for
        // more than a frame ends (two controllers that both keep ticking keep their own).
        private void LetGoOfControllersNotHeardFrom(UnitCombatEngagementController current, int frame)
        {
            for (var index = heard.Count - 1; index >= 0; index--)
            {
                var other = heard[index].Target as UnitCombatEngagementController;
                State state;
                if (other == null || !states.TryGetValue(other, out state))
                {
                    heard.RemoveAt(index);
                }
                else if (!ReferenceEquals(other, current) && (frame - state.HeardFrame > 1 || frame < state.HeardFrame))
                {
                    state.Forget();
                    heard.RemoveAt(index);
                    states.Remove(other);
                }
            }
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
        // way the records made before it started, or while it ran, can no longer be vouched for: native may have drained its queue,
        // and the rider may be queued again for another reason. They end; a shot made since stays.
        private static void EndRecordsOfATickWithoutHelpers(State state)
        {
            if (state.Tick == 0 || state.HelperSeen || state.Records.Count == 0)
            {
                return;
            }
            foreach (var rider in new List<UnitEntityData>(state.Records.Keys))
            {
                var record = state.Records[rider];
                if (record.MadeAfterTick < state.Tick || record.MadeAfterTick == state.Tick && record.MadeInsideTick) state.Records.Remove(rider);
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
            // The mounted riders of the tick that is running (read in its prefix, let go when it returns).
            internal readonly List<RiderOfTick> Riders = new List<RiderOfTick>();
            // The refreshes (native TickUnit calls) that have started and not returned, innermost last.
            internal readonly List<Refresh> Refreshes = new List<Refresh>();
            private readonly List<Refresh> spare = new List<Refresh>();
            // The traces of the walks native is in the middle of.
            internal readonly List<Trace> Open = new List<Trace>();
            // The number of ticks this controller has started, and whether the last one called a helper.
            internal long Tick;
            internal bool HelperSeen, ClearSeen;
            // Ticks that started and have not returned (more than one: a tick started inside another), the frame the outermost
            // started in, and the last frame this controller ticked or received a roll.
            internal int Depth, TickFrame, HeardFrame;

            // What belongs to a tick that is over: its riders, its unfinished refreshes and walks.
            internal void Unwind()
            {
                Depth = 0;
                Riders.Clear();
                for (var index = 0; index < Refreshes.Count; index++) Recycle(Refreshes[index], false);
                Refreshes.Clear();
                Open.Clear();
            }

            internal void Forget()
            {
                Unwind();
                Records.Clear();
                Bodies.Clear();
                spare.Clear();
            }

            internal RiderOfTick RiderOf(UnitEntityData rider)
            {
                for (var index = 0; index < Riders.Count; index++)
                {
                    if (ReferenceEquals(Riders[index].Rider, rider)) return Riders[index];
                }
                return null;
            }

            internal Refresh Begin(UnitEntityData unit)
            {
                Refresh refresh;
                if (spare.Count != 0)
                {
                    refresh = spare[spare.Count - 1];
                    spare.RemoveAt(spare.Count - 1);
                }
                else
                {
                    refresh = new Refresh();
                }
                refresh.Start(unit, Riders.Count);
                Refreshes.Add(refresh);
                return refresh;
            }

            // The reading of the refresh of this unit that is returning: the innermost one for it. Readings above it belong to
            // refreshes that never returned; they go with it. None: this refresh has no reading of its own.
            internal Refresh End(UnitEntityData unit)
            {
                for (var index = Refreshes.Count - 1; index >= 0; index--)
                {
                    if (!ReferenceEquals(Refreshes[index].Unit, unit))
                    {
                        continue;
                    }
                    var refresh = Refreshes[index];
                    for (var above = Refreshes.Count - 1; above > index; above--) Recycle(Refreshes[above], false);
                    Refreshes.RemoveRange(index, Refreshes.Count - index);
                    return refresh;
                }
                return null;
            }

            // The refreshes of this unit that are still running started before one that has just returned.
            internal void Supersede(UnitEntityData unit)
            {
                for (var index = 0; index < Refreshes.Count; index++)
                {
                    if (ReferenceEquals(Refreshes[index].Unit, unit)) Refreshes[index].Superseded = true;
                }
            }

            internal void Recycle(Refresh refresh, bool remove = true)
            {
                if (refresh == null)
                {
                    return;
                }
                if (remove) Refreshes.Remove(refresh);
                refresh.Unit = null;
                if (spare.Count < 4) spare.Add(refresh);
            }
        }

        // One mounted rider for the running tick.
        private sealed class RiderOfTick
        {
            internal UnitEntityData Rider;
            internal MountedProvocationPair Pair;
            internal Body Body;
        }

        // What was read, for each rider of the tick, before one refresh of one unit.
        private sealed class Refresh
        {
            internal UnitEntityData Unit;
            internal int Count;
            // Superseded: a later refresh of the same unit has returned. Invalid: native's Clear ended what this reading was about
            // (set by Clear only, so a reading still being taken cannot undo it).
            internal bool Superseded;
            internal bool[] Skip = new bool[2], Read = new bool[2], Remembers = new bool[2], AtBody = new bool[2], Invalid = new bool[2];

            internal void Start(UnitEntityData unit, int riders)
            {
                Unit = unit;
                Count = riders;
                Superseded = false;
                if (Skip.Length < riders)
                {
                    Skip = new bool[riders];
                    Read = new bool[riders];
                    Remembers = new bool[riders];
                    AtBody = new bool[riders];
                    Invalid = new bool[riders];
                }
                for (var index = 0; index < riders; index++)
                {
                    Skip[index] = false;
                    Read[index] = false;
                    Remembers[index] = false;
                    AtBody[index] = false;
                    Invalid[index] = false;
                }
            }
        }

        // The units that hold one rider of one pair. Kept as native keeps its own (a dictionary, added to on engaging and removed
        // from on disengaging, emptied by Clear), so its walking order is native's for the same history; only a unit starting or
        // ceasing to hold changes it. Which holders engage the rider at the pair's body as of their last refresh is kept beside it
        // (a holder without it is native's own, and native's own collection speaks for it).
        private sealed class Body
        {
            private readonly UnitEntityData mount;
            private readonly object owner;
            private readonly long generation;
            private readonly HashSet<UnitEntityData> atBody = new HashSet<UnitEntityData>();
            // The holders admitted as enemies (MountedRangedProvocationPolicy.AdmittedAsEnemy). Only they can be held at the body.
            private readonly HashSet<UnitEntityData> admitted = new HashSet<UnitEntityData>();
            private readonly List<UnitEntityData> gone = new List<UnitEntityData>();
            internal readonly Dictionary<UnitEntityData, bool> Holders = new Dictionary<UnitEntityData, bool>();
            // Whether a unit has held the rider here while native did not hold it (since the holders last started from native's).
            // Until then every holder is native's own and native's collection, in native's order, is the whole answer.
            internal bool Diverged;

            internal Body(MountedProvocationPair pair, UnitEntityData rider, IEnumerable<UnitEntityData> nativeHolders)
            {
                mount = pair.Mount;
                owner = pair.Owner;
                generation = pair.Generation;
                FollowNative(rider, nativeHolders);
            }

            // The holders follow native's own collection (the game's getter, with whatever another mod makes of it) by difference: a
            // holder native's collection no longer has and native no longer registers for the rider is removed, and a unit of
            // native's collection that is not a holder is added, in native's order. Nothing else moves: a dictionary keeps the
            // places it has freed and gives the next addition the most recently freed one, so removing and adding exactly what
            // native removed and added leaves this dictionary walking in native's order, freed places included. (When the holders
            // are first read, places native freed before are not known; from the moment the holders diverge, this dictionary's
            // own history decides.) A unit of native's collection is admitted as an enemy by that fact.
            // keep: a holder that stays whatever native's collection says (the unit whose refresh is being applied).
            // If, after that, the holders native's collection has are not walked in native's order (places native freed before the
            // holders were first read), the holders are put in native's order, the others after them.
            internal void FollowNative(UnitEntityData rider, IEnumerable<UnitEntityData> nativeHolders, UnitEntityData keep = null)
            {
                var native = nativeHolders as ICollection<UnitEntityData>;
                if (Holders.Count != 0)
                {
                    gone.Clear();
                    foreach (var holder in Holders.Keys)
                    {
                        if (ReferenceEquals(holder, keep) || (native != null ? native.Contains(holder) : Among(nativeHolders, holder)))
                        {
                            continue;
                        }
                        if (holder.CombatState == null || !holder.CombatState.IsEngage(rider)) gone.Add(holder);
                    }
                    for (var index = 0; index < gone.Count; index++) Release(gone[index]);
                    gone.Clear();
                }
                foreach (var unit in nativeHolders)
                {
                    if (unit == null)
                    {
                        continue;
                    }
                    if (!Holders.ContainsKey(unit)) Holders.Add(unit, false);
                    admitted.Add(unit);
                }
                if (InNativeOrder(nativeHolders, native))
                {
                    return;
                }
                // The others: holders native's collection does not have (kept, or registered by native and left out of its collection).
                gone.Clear();
                foreach (var holder in Holders.Keys)
                {
                    if (!(native != null ? native.Contains(holder) : Among(nativeHolders, holder))) gone.Add(holder);
                }
                Holders.Clear();
                foreach (var unit in nativeHolders)
                {
                    if (unit != null && !Holders.ContainsKey(unit)) Holders.Add(unit, false);
                }
                for (var index = 0; index < gone.Count; index++)
                {
                    if (!Holders.ContainsKey(gone[index])) Holders.Add(gone[index], false);
                }
                gone.Clear();
            }

            // Whether the holders native's collection has are walked in the order native's collection walks them.
            private bool InNativeOrder(IEnumerable<UnitEntityData> nativeHolders, ICollection<UnitEntityData> native)
            {
                using (var walk = nativeHolders.GetEnumerator())
                {
                    foreach (var holder in Holders.Keys)
                    {
                        if (!(native != null ? native.Contains(holder) : Among(nativeHolders, holder)))
                        {
                            continue;
                        }
                        do
                        {
                            if (!walk.MoveNext()) return false;
                        }
                        while (walk.Current == null);
                        if (!ReferenceEquals(walk.Current, holder)) return false;
                    }
                }
                return true;
            }

            private static bool Among(IEnumerable<UnitEntityData> units, UnitEntityData unit)
            {
                foreach (var other in units)
                {
                    if (ReferenceEquals(other, unit)) return true;
                }
                return false;
            }

            internal bool Is(MountedProvocationPair pair)
            {
                return MountedRangedProvocationPolicy.SamePair(ReferenceEquals(pair.Mount, mount), ReferenceEquals(pair.Owner, owner), generation, pair.Generation);
            }

            internal bool Holds(UnitEntityData unit) => unit != null && Holders.ContainsKey(unit);

            internal bool Admitted(UnitEntityData unit) => unit != null && Holders.ContainsKey(unit) && admitted.Contains(unit);

            internal bool HeldAtBody(UnitEntityData unit) => unit != null && Holders.ContainsKey(unit) && atBody.Contains(unit);

            // A unit holds the rider as of its refresh: it takes its place if it has none, and whether it engages at the body, and
            // whether it has been admitted as an enemy, are kept beside it.
            internal void Hold(UnitEntityData unit, bool engagesAtBody, bool remembersConsciousRiderAsEnemy, bool nativeHolds)
            {
                if (!Holders.ContainsKey(unit)) Holders.Add(unit, false);
                if (MountedRangedProvocationPolicy.AdmittedAsEnemy(admitted.Contains(unit), false, remembersConsciousRiderAsEnemy, nativeHolds, engagesAtBody)) admitted.Add(unit);
                if (engagesAtBody && admitted.Contains(unit)) atBody.Add(unit);
                else atBody.Remove(unit);
            }

            internal void Release(UnitEntityData unit)
            {
                if (unit == null)
                {
                    return;
                }
                Holders.Remove(unit);
                atBody.Remove(unit);
                admitted.Remove(unit);
            }

            // Native's Clear: the dictionary is emptied, its freed places with it, and the history starts again as native's own.
            internal void ReleaseAll()
            {
                Holders.Clear();
                atBody.Clear();
                admitted.Clear();
                Diverged = false;
            }
        }

        private sealed class Record
        {
            private readonly UnitEntityData mount;
            private readonly object owner;
            private readonly long generation;
            internal readonly string Weapon;
            // The number of ticks the controller had started when native queued the roll, and whether one was running.
            internal readonly long MadeAfterTick;
            internal readonly bool MadeInsideTick;

            internal Record(MountedProvocationPair pair, string weapon, long madeAfterTick, bool madeInsideTick)
            {
                mount = pair.Mount;
                owner = pair.Owner;
                generation = pair.Generation;
                Weapon = weapon;
                MadeAfterTick = madeAfterTick;
                MadeInsideTick = madeInsideTick;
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
            private readonly string offset;

            internal Trace(UnitEntityData rider, UnitEntityData mount, string weapon, List<UnitEntityData> candidates, List<UnitEntityData> added)
            {
                Rider = rider;
                this.mount = mount;
                this.weapon = weapon;
                this.candidates = new List<UnitEntityData>(candidates);
                this.added = new List<UnitEntityData>(added);
                // The horizontal distance between the rider's position (its saddle point) and the mount's, when the walk started.
                // A diagnostic only: a position that cannot be read is reported as unknown.
                try
                {
                    var between = rider.Position - mount.Position;
                    offset = Math.Sqrt(between.x * between.x + between.z * between.z).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                }
                catch (Exception)
                {
                    offset = "?";
                }
            }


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
                    "; riderFromMount=" + offset + "m; reactionTarget=rider; riderThreateners=[" + Requests(false) +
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
