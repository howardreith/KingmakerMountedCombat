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
    //     ended where native ends its own (UnitCombatState.Clear). It starts from native's own holders. No order is kept: native's
    //     own collections give the order. Nothing reads it but the
    //     provocation loop below;
    //   - the riders native queued from a ranged weapon roll (Record), for as long as native's queue holds them.
    // For such a rider, native's provocation loop is given native's own collection, walked by native's own enumeration exactly as
    // native walks it, and after it the units that hold the rider at the body only, in the order native walks the mount's own
    // holders. An unmounted unit, a melee roll, an exempt roll and a spell's roll get native's own collection back. Unless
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
            return state != null && rider != null && state.Bodies.TryGetValue(rider, out body) ? body.Count : 0;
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
                        if (body == null && rider.IsInCombat)
                        {
                            // The rider's holders start from native's own (so a unit native already holds keeps holding the
                            // rider when it steps back to the body's edge, as native keeps a holder that stays in reach). A rider
                            // out of combat gets them when a unit first holds it (in that unit's refresh).
                            body = new Body(pair, rider.CombatState.EngagedBy);
                            state.Bodies[rider] = body;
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
                    var mount = entry.Pair.Mount;
                    var remembers = rider.Descriptor.State.IsConscious && RemembersAsEnemy(unit, rider);
                    // The rider's own terms matter only for a unit that could be admitted (it remembers the conscious rider as an
                    // enemy) or that already holds the rider (below), and that native holds, or is about to hold, against the mount:
                    // native's registration of the mount as it stands, or the game's own engagement test for the mount (with
                    // whatever another mod made of it), which native's refresh is about to apply. They are read now, before
                    // the refresh, as native reads its own.
                    // An existing hold: a holder as of its last refresh, or a unit native registers against the rider right now
                    // (a registration from before the holders were first read, which the game's collection may have left out).
                    var held = entry.Body != null && entry.Body.Holds(unit) || unit.CombatState.IsEngage(rider);
                    refresh.Held[index] = held;
                    if ((remembers || held) && (unit.CombatState.IsEngage(mount) || unit.IsEngage(mount)))
                    {
                        refresh.AtBody[index] = SeatedNow(entry) && RiderTermsHold(unit, rider);
                        // Whether native's own admission of the rider is due in this refresh: a remembered conscious enemy the
                        // unit engages at the rider's own position, by the game's own test and by nothing of this mod's.
                        refresh.ExpectRider[index] = remembers && unit.IsEngage(rider);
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
                    try
                    {
                        Refreshed(state, entry, unit, known && refresh.Read[index] && !refresh.Invalid[index], known && refresh.AtBody[index],
                            known && refresh.Remembers[index], known && refresh.ExpectRider[index], known && refresh.Held[index]);
                    }
                    catch (Exception error)
                    {
                        // One rider's reading failed: what this unit held of that rider is not vouched for any more and ends; the
                        // other riders are still decided.
                        try { if (entry.Body != null) entry.Body.Release(unit); } catch (Exception) { }
                        Report("one unit's hold on one rider could not be refreshed", error);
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

        // One unit's hold on one rider, after native refreshed the unit.
        private void Refreshed(State state, RiderOfTick entry, UnitEntityData unit, bool read, bool riderTermsHeld, bool remembered, bool riderAdmissionDue,
            bool heldBefore)
        {
            var nativeHolds = false;
            var registersMount = false;
            // Whether native's registrations after the refresh were read, whatever became of this mod's reading before it.
            var registrationsRead = true;
            // The readings below ask the game (sight, concealment, memory, the engagement test). If native ends somebody's
            // engagements while one of them runs (a callback that takes a unit out of combat), nothing of this refresh is written.
            var clears = state.Clears;
            try
            {
                nativeHolds = unit.CombatState != null && unit.CombatState.IsEngage(entry.Rider);
                registersMount = unit.CombatState != null && unit.CombatState.IsEngage(entry.Pair.Mount);
            }
            catch (Exception error)
            {
                read = false;
                registrationsRead = false;
                Report("one unit's hold on one rider could not be read", error);
            }
            var held = read && heldBefore || entry.Body != null && entry.Body.Holds(unit);
            // A refusal: native's admission of the rider was due before the refresh and is due after it, by the game's own test
            // both times, and native does not register the unit against the rider, while it keeps a registration of the unit
            // against the mount. That registration then is from before whatever refuses the unit, and does not show that native
            // would take the unit against the rider. It is noted for a unit that holds the rider too: the hold is kept as native
            // keeps a holder (for as long as it engages, whatever is refused to it now), and once the hold has ended the refusal
            // stops a new one. The refusal ends when native registers the unit against the rider, or no longer registers it
            // against the mount (only this refresh and native's Clear end such a registration; a later one is new).
            var stands = MountedRangedProvocationPolicy.RefusalStands(nativeHolds, registersMount);
            // This refresh's own refusal: the admission was due when this mod read it before the refresh, it still is after it, by
            // the game's own test both times, and native did not make it. It stops a new hold in this refresh; it is kept for
            // later refreshes while native keeps the earlier registration against the mount.
            var refusedNow = read && MountedRangedProvocationPolicy.RiderAdmissionRefused(riderAdmissionDue, nativeHolds) && AdmissionStillDue(unit, entry.Rider);
            var refused = entry.Body != null && entry.Body.Refused(unit) && !(registrationsRead && !stands) || refusedNow && stands;
            var atBody = read && MountedRangedProvocationPolicy.EngagesAtBody(riderTermsHeld, registersMount) && (held || !refusedNow && !refused);
            // A new hold at the body needs the rider's terms and the unit's memory of him as they are after the refresh as well as
            // before it: if something changed them in between, native's refresh saw one of the two states, and a hold is begun
            // only when both say so. (An existing hold is kept on the reading before the refresh, as it was.)
            if (atBody && !held && !nativeHolds && remembered && !NewHoldConfirmed(entry, unit)) atBody = false;
            if (state.Clears != clears)
            {
                // Native cleared a unit while this refresh was being read: what was read is from before that, the clearing has
                // already ended what it had to, and what this unit held of this rider is not vouched for any more.
                Body current;
                if (state.Bodies.TryGetValue(entry.Rider, out current)) current.Release(unit);
                return;
            }
            if (registrationsRead && entry.Body != null && !stands) entry.Body.Permit(unit);
            if (refusedNow && stands)
            {
                if (entry.Body == null)
                {
                    entry.Body = new Body(entry.Pair, entry.Rider.CombatState.EngagedBy);
                    state.Bodies[entry.Rider] = entry.Body;
                }
                entry.Body.Refuse(unit);
            }
            var remembers = read && remembered;
            switch (MountedRangedProvocationPolicy.Refresh(held, nativeHolds, remembers, atBody))
            {
                case MountedBodyHolderChange.Admit:
                case MountedBodyHolderChange.Keep:
                    if (entry.Body == null)
                    {
                        // A rider nobody held and that was out of combat: its holders start here, as native's own do.
                        entry.Body = new Body(entry.Pair, entry.Rider.CombatState.EngagedBy);
                        state.Bodies[entry.Rider] = entry.Body;
                    }
                    entry.Body.Hold(unit, atBody);
                    break;
                case MountedBodyHolderChange.Release:
                    if (entry.Body != null) entry.Body.Release(unit);
                    break;
            }
        }

        // The rider's own terms of native UnitEngagementExtension.IsEngage(unit, rider): the unit sees the rider and the rider is not
        // totally concealed from it. The rider is the one threatened, so sight and concealment are the rider's. The other terms (able
        // to act, a threat hand, reach) are native's for the mount, and are read as native's registration of the mount.
        private static bool RiderTermsHold(UnitEntityData unit, UnitEntityData rider)
        {
            return unit.HasLOS(rider) && UnitPartConcealment.Calculate(unit, rider) != Concealment.Total;
        }

        // Whether native's admission of the rider is still due after the refresh (something that ran between this mod's reading and
        // native's refresh may have changed what native saw; a refusal is noted only when both readings agree).
        private static bool AdmissionStillDue(UnitEntityData unit, UnitEntityData rider)
        {
            return rider.Descriptor.State.IsConscious && RemembersAsEnemy(unit, rider) && unit.IsEngage(rider);
        }

        // The rider's own terms and the unit's memory of him, read again after the refresh, for a hold that would begin now.
        private bool NewHoldConfirmed(RiderOfTick entry, UnitEntityData unit)
        {
            var rider = entry.Rider;
            return rider.Descriptor.State.IsConscious && RemembersAsEnemy(unit, rider) && SeatedNow(entry) && RiderTermsHold(unit, rider);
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
                if (state != null) state.Clears++;
                if (unit == null || state == null || state.Bodies.Count == 0 && state.Refreshes.Count == 0)
                {
                    return;
                }
                for (var running = 0; running < state.Refreshes.Count; running++)
                {
                    var refresh = state.Refreshes[running];
                    for (var index = 0; index < refresh.Count && index < state.Riders.Count; index++)
                    {
                        if (ReferenceEquals(refresh.Unit, unit) || ReferenceEquals(state.Riders[index].Rider, unit) ||
                            ReferenceEquals(state.Riders[index].Pair.Mount, unit)) refresh.Invalid[index] = true;
                    }
                }
                Body own;
                if (state.Bodies.TryGetValue(unit, out own))
                {
                    // Native's Clear empties the dictionary (its history with it). Inside a tick the rider's entry keeps the object.
                    own.ReleaseAll();
                    if (state.Depth == 0) state.Bodies.Remove(unit);
                }
                foreach (var held in state.Bodies)
                {
                    held.Value.Release(unit);
                    held.Value.Permit(unit);
                    // Native ended every engagement of the mount: nobody engages the rider at its body any more, and a unit that
                    // held the rider only there holds it no longer (it has to be admitted again, as after native's own Clear).
                    if (held.Value.MountIs(unit)) held.Value.MountCleared(held.Key);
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
                if (rule == null || rule.RuleAttackWithWeapon == null)
                {
                    return;
                }
                Queued(controller, unit, rule.Weapon?.Blueprint?.name);
            }
            catch (Exception error)
            {
                Report("a native ranged roll was not observed", error);
            }
        }

        // Called by the cast site right after native's own ProvokeAttackOfOpportunity(unit), so only for a cast native itself found to provoke.
        // A cast that native's queue does not hold now (another mod kept it out) is none, whatever queues the same rider later.
        // Known limit: native's queue holds a unit once. Was the rider in it before the cast, for getting up for example, then a cast
        // that another mod kept out cannot be told from one native accepted; it is taken for a cast, so that a real one is not lost.
        internal void ObserveNativeCastProvocation(UnitCombatEngagementController controller, UnitEntityData unit)
        {
            try
            {
                if (controller != null && unit != null && nativeQueueHolds(controller, unit)) Queued(controller, unit, "a spell");
            }
            catch (Exception error)
            {
                Report("a native cast was not observed", error);
            }
        }

        // Whether somebody holds this mounted rider at the pair's body only, which native's IsEngaged cannot say. The holders are those of
        // the last engagement tick, which must have returned: after one that threw, native's own answer stands.
        internal bool EngagedAtBodyOnly(UnitCombatEngagementController controller, UnitEntityData unit)
        {
            try
            {
                State state;
                Body body;
                if (controller == null || unit == null || unit.CombatState == null || !states.TryGetValue(controller, out state) ||
                    state.Depth != 0 || !state.Bodies.TryGetValue(unit, out body))
                {
                    return false;
                }
                var since = frameNumber() - state.TickFrame;
                var pair = pairOf(unit);
                return since >= 0 && since <= 1 && Applies(pair, unit) && body.Is(pair) && Added(body, unit, pair.Mount, unit.CombatState.EngagedBy).Count != 0;
            }
            catch (Exception error)
            {
                Report("whether a caster is held at the mount's body was not read", error);
                return false;
            }
        }

        private void Queued(UnitCombatEngagementController controller, UnitEntityData unit, string cause)
        {
            if (controller == null || unit == null)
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
            Record recorded;
            if (state.Depth > 0 && state.Records.TryGetValue(unit, out recorded) && recorded.Is(pair))
            {
                // A roll inside a running tick by a rider this tick still has a record for: native's queue holds the rider
                // once, for both rolls (the record ends where native clears it), and a walk in progress for it goes on.
                return;
            }
            state.Records[unit] = new Record(pair, cause, state.Tick, state.Depth > 0);
        }

        // Called by the tick site in place of the one EngagedBy read. native is that read's own result and is returned unchanged (the
        // same object) unless this exact unit is a recorded rider of this tick, in the same pair, that somebody holds at the body
        // only; then a sequence is returned that is native's own collection first, walked by native's own enumeration, and the
        // units the body adds after it (Sequence). Who holds the rider at the body is not decided here: that was decided around
        // the refresh, where native decided its own. Any failure here returns native's collection.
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
                // Nobody holds the rider at the body only: native's own collection is the whole answer, untouched.
                var added = Added(body, unit, pair.Mount, native);
                if (added.Count == 0)
                {
                    return native;
                }
                ContributedCandidateCount += added.Count;
                return new Sequence(this, state, native, body, record, unit, pair.Mount, added);
            }
            catch (Exception error)
            {
                Report("the units at the mount's body were not added", error);
                return native;
            }
        }

        // The units the body adds to what native asks: those that hold the rider at the body and that native's own collection for the
        // rider lacks (MountedRangedProvocationPolicy.AddedByBody), in the order native walks the mount's own holders. Both
        // collections are the game's as it runs, read through native's getters now, when native asks: what another mod makes of
        // them (Call of the Wild returns a copy without allies) is what native's loop reads, and is honoured here without knowing
        // the mod. A unit that cannot be read is not added.
        private static List<UnitEntityData> Added(Body body, UnitEntityData rider, UnitEntityData mount, IEnumerable<UnitEntityData> native)
        {
            var added = new List<UnitEntityData>();
            if (!body.AnyAtBody || mount.CombatState == null)
            {
                return added;
            }
            HashSet<UnitEntityData> own = null;
            foreach (var holder in mount.CombatState.EngagedBy)
            {
                if (holder == null || ReferenceEquals(holder, rider) || ReferenceEquals(holder, mount) || !body.HeldAtBody(holder) || added.Contains(holder))
                {
                    continue;
                }
                if (own == null)
                {
                    own = new HashSet<UnitEntityData>();
                    foreach (var unit in native)
                    {
                        if (unit != null) own.Add(unit);
                    }
                }
                try
                {
                    if (!own.Contains(holder) && holder.CombatState != null &&
                        MountedRangedProvocationPolicy.AddedByBody(true, holder.CombatState.IsEngage(mount), true, holder.CombatState.IsEngage(rider))) added.Add(holder);
                }
                catch (Exception)
                {
                    // Not added.
                }
            }
            return added;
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

        // What native is handed for a recorded rider that somebody holds at the body only: native's own collection first, walked by
        // native's own enumeration of it, and after it the units the body adds. The first walk adds the units found when the
        // sequence was handed over; any further walk (native makes none) finds them afresh.
        private sealed class Sequence : IEnumerable<UnitEntityData>
        {
            private readonly MountedRangedProvocationBridge bridge;
            private readonly State state;
            private readonly IEnumerable<UnitEntityData> native;
            private readonly Body body;
            private readonly Record record;
            private readonly UnitEntityData rider, mount;
            private List<UnitEntityData> added;

            internal Sequence(MountedRangedProvocationBridge bridge, State state, IEnumerable<UnitEntityData> native, Body body, Record record,
                UnitEntityData rider, UnitEntityData mount, List<UnitEntityData> added)
            {
                this.bridge = bridge;
                this.state = state;
                this.native = native;
                this.body = body;
                this.record = record;
                this.rider = rider;
                this.mount = mount;
                this.added = added;
            }

            public IEnumerator<UnitEntityData> GetEnumerator()
            {
                var extra = added;
                added = null;
                Body current;
                Record recorded;
                if (!state.Records.TryGetValue(rider, out recorded) || !ReferenceEquals(recorded, record) ||
                    !state.Bodies.TryGetValue(rider, out current) || !ReferenceEquals(current, body) || !bridge.StillThatPair(rider, record, body))
                {
                    // The shot, the pair or the holders it was handed over for have ended (a consumer that walks the sequence
                    // late, or again): native's own collection.
                    return native.GetEnumerator();
                }
                if (extra == null)
                {
                    try
                    {
                        extra = Added(body, rider, mount, native);
                    }
                    catch (Exception)
                    {
                        extra = null;
                    }
                    if (extra == null || extra.Count == 0)
                    {
                        return native.GetEnumerator();
                    }
                }
                // A line for a walk units were added to, in a build that traces, while the session's lines last.
                Trace trace = null;
                if (bridge.traceEnabled() && bridge.traceLines < MaximumTraceLines)
                {
                    try
                    {
                        // The line's units: native's own as they are now, then the added ones native does not have by now.
                        var asked = new List<UnitEntityData>();
                        foreach (var unit in native)
                        {
                            if (unit != null) asked.Add(unit);
                        }
                        var fromBody = new List<UnitEntityData>();
                        for (var index = 0; index < extra.Count; index++)
                        {
                            if (!asked.Contains(extra[index])) fromBody.Add(extra[index]);
                        }
                        asked.AddRange(fromBody);
                        if (fromBody.Count != 0) trace = new Trace(rider, mount, record.Weapon, asked, fromBody);
                    }
                    catch (Exception)
                    {
                        // No line for this walk; the walk itself is native's and is not touched.
                        trace = null;
                    }
                }
                return bridge.Walk(state, native, body, record, rider, mount, extra, trace).GetEnumerator();
            }

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        // The walk native makes. First native's own collection, by native's own enumeration of it: the same object the game's getter
        // returned, its own enumerator, its own steps and its own failure (when the collection changes while native walks it, the
        // step throws, native's tick ends there and its queue keeps the unit for the next tick). Nothing of this mod is asked, read
        // or changed while that lasts, so it is native's walk exactly, in native's order.
        // Then, native's own walk being over, the units the body added, in the order native walks the mount's own holders. A unit
        // that no longer holds the rider at the body when its turn comes (it died, left combat, the mount left combat), or whose
        // pair is no longer the pair the shot was recorded for (the mount died and the rider is on foot), is passed over. Nothing
        // here throws for a reason of this mod's own.
        // Each walk has its own trace, open exactly while it lasts; a walk that ends while native is still asking a unit (its
        // request threw) leaves that unit unanswered.
        private IEnumerable<UnitEntityData> Walk(
            State state,
            IEnumerable<UnitEntityData> native,
            Body body,
            Record record,
            UnitEntityData rider,
            UnitEntityData mount,
            List<UnitEntityData> added,
            Trace walked)
        {
            // More walks in progress than the diagnostics follow: this one is asked like any other and has no line.
            var trace = walked == null || state.Open.Count >= MaximumOpenTraces ? null : walked;
            var completed = false;
            try
            {
                if (trace != null) state.Open.Add(trace);
                // The units native's own walk yields (a unit another patch registers against the rider between the handing over
                // and this walk is native's by now, and is not asked a second time below).
                var yielded = new List<UnitEntityData>();
                foreach (var unit in native)
                {
                    yielded.Add(unit);
                    if (trace != null) trace.Current = unit;
                    yield return unit;
                    // Native came back for its next step: its request of that unit has returned.
                    if (trace != null) trace.Current = null;
                }
                for (var index = 0; index < added.Count; index++)
                {
                    var candidate = added[index];
                    if (yielded.Contains(candidate) || !StillAdded(state, body, record, rider, mount, candidate))
                    {
                        continue;
                    }
                    if (trace != null) trace.Current = candidate;
                    yield return candidate;
                    if (trace != null) trace.Current = null;
                }
                completed = true;
            }
            finally
            {
                if (trace != null)
                {
                    if (!completed) trace.Unanswer(trace.Current);
                    trace.Current = null;
                    state.Open.Remove(trace);
                    Emit(trace);
                }
            }
        }

        // Whether a unit the body added still is to be asked when its turn comes.
        private bool StillAdded(State state, Body body, Record record, UnitEntityData rider, UnitEntityData mount, UnitEntityData candidate)
        {
            try
            {
                Record recorded;
                Body current;
                // The shot and the holders are still the ones this walk was started for (a consumer that keeps the enumerator
                // past native's clearing of the shot gets no added unit).
                return state.Records.TryGetValue(rider, out recorded) && ReferenceEquals(recorded, record) &&
                    state.Bodies.TryGetValue(rider, out current) && ReferenceEquals(current, body) &&
                    body.HeldAtBody(candidate) && candidate.CombatState != null && candidate.CombatState.IsEngage(mount) && StillThatPair(rider, record, body);
            }
            catch (Exception)
            {
                return false;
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
            // The number of times native ended a unit's engagements (Clear) while a tick of this controller was running.
            internal long Clears;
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
            // Whether native's own admission of the rider by this unit is due in this refresh, and whether the unit already holds
            // the rider (both read before the refresh).
            internal bool[] ExpectRider = new bool[2], Held = new bool[2];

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
                    ExpectRider = new bool[riders];
                    Held = new bool[riders];
                }
                for (var index = 0; index < riders; index++)
                {
                    Skip[index] = false;
                    Read[index] = false;
                    Remembers[index] = false;
                    AtBody[index] = false;
                    Invalid[index] = false;
                    ExpectRider[index] = false;
                    Held[index] = false;
                }
            }
        }

        // The units that hold one rider of one pair as of their last refresh, natively or at the pair's body, and which of them
        // engage the rider at the body. No order is kept: when native asks, native's own collections give it.
        private sealed class Body
        {
            private readonly UnitEntityData mount;
            private readonly object owner;
            private readonly long generation;
            private readonly HashSet<UnitEntityData> holders = new HashSet<UnitEntityData>();
            private readonly HashSet<UnitEntityData> atBody = new HashSet<UnitEntityData>();
            // The units native refused to take against the rider while it kept an earlier registration of them against the mount,
            // for as long as native keeps that registration and does not take them against the rider.
            private readonly HashSet<UnitEntityData> refused = new HashSet<UnitEntityData>();

            internal Body(MountedProvocationPair pair, IEnumerable<UnitEntityData> nativeHolders)
            {
                mount = pair.Mount;
                owner = pair.Owner;
                generation = pair.Generation;
                foreach (var unit in nativeHolders)
                {
                    if (unit != null) holders.Add(unit);
                }
            }

            internal int Count => holders.Count;

            internal bool AnyAtBody => atBody.Count != 0;

            internal bool Is(MountedProvocationPair pair)
            {
                return MountedRangedProvocationPolicy.SamePair(ReferenceEquals(pair.Mount, mount), ReferenceEquals(pair.Owner, owner), generation, pair.Generation);
            }

            internal bool MountIs(UnitEntityData unit) => ReferenceEquals(unit, mount);

            internal bool Holds(UnitEntityData unit) => unit != null && holders.Contains(unit);

            internal bool HeldAtBody(UnitEntityData unit) => unit != null && atBody.Contains(unit);

            internal bool Refused(UnitEntityData unit) => unit != null && refused.Contains(unit);

            internal void Refuse(UnitEntityData unit)
            {
                if (unit != null) refused.Add(unit);
            }

            internal void Permit(UnitEntityData unit)
            {
                if (unit != null && refused.Count != 0) refused.Remove(unit);
            }

            internal void Hold(UnitEntityData unit, bool engagesAtBody)
            {
                holders.Add(unit);
                if (engagesAtBody) atBody.Add(unit);
                else atBody.Remove(unit);
            }

            internal void Release(UnitEntityData unit)
            {
                if (unit == null)
                {
                    return;
                }
                holders.Remove(unit);
                atBody.Remove(unit);
            }

            // Native's Clear of the mount: nobody engages the rider at its body, and only the units native registers against the
            // rider itself still hold it.
            internal void MountCleared(UnitEntityData rider)
            {
                atBody.Clear();
                refused.Clear();
                holders.RemoveWhere(holder => holder.CombatState == null || !holder.CombatState.IsEngage(rider));
            }

            // Native's Clear of the rider: nobody holds it any more.
            internal void ReleaseAll()
            {
                holders.Clear();
                atBody.Clear();
                refused.Clear();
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
