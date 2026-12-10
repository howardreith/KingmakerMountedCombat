using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace KingmakerMountedCombat.Domain
{
    // What one refresh decides about one unit as a holder of a rider at the pair's body.
    public enum MountedBodyHolderChange
    {
        None,
        Admit,
        Keep,
        Release
    }

    // Mounted ranged provocation (owner report 2026-12-09).
    //
    // Installed Kingmaker asks for the attacks of opportunity a ranged weapon roll provokes from one collection only: the shooter's own
    // CombatState.EngagedBy (UnitCombatEngagementController.Tick). A unit enters that collection when the shooter's own position is inside
    // its reach measured against the shooter's own body radius (UnitEngagementExtension.IsEngage). A seated rider's position is its saddle
    // point inside the mount's larger body, so an enemy that closed on the pair threatens the mount's body and is absent from the rider's
    // collection: native asks nobody.
    //
    // This policy holds the rules of the one thing the repair keeps: who holds a rider engaged at the pair's body, decided when native
    // decides its own engagement (once per unit in its refresh) and by native's own rule with one term widened. It decides no exemption,
    // eligibility, reaction budget or attack: native asks each holder through its ordinary UnitCombatState.AttackOfOpportunity(rider),
    // which owns all of those.
    public static class MountedRangedProvocationPolicy
    {
        // The rider's synchronizer writes the rider's position; the rider counts as where it was put while its position is within the
        // synchronizer's own residual of that last write.
        public const float SeatedResidualMetres = 0.10f;

        // A roll is recorded, and its record used, only while every call site of the seam is bound, only for a roll native itself queued
        // as provoking from its ranged weapon roll handler, and only for the exact rider of a mounted pair whose mount is in the game.
        public static bool Applies(
            bool everySiteBound,
            bool nativeQueuedRangedWeaponRoll,
            bool relationshipMounted,
            bool provokerIsExactRider,
            bool mountHasCombatState)
        {
            return everySiteBound && nativeQueuedRangedWeaponRoll && relationshipMounted && provokerIsExactRider && mountHasCombatState;
        }

        // The rider is at the pair's body while its synchronizer is configured for this mounting, holds no scene placement, and the
        // rider still is where the synchronizer last wrote it. However far the mount has carried the saddle since that write, the
        // rider is still seated; a rider anything else has moved is not, whatever the distance.
        public static bool RiderSeated(bool synchronizerConfigured, bool scenePlacementHeld, bool hasLastWrite, float metresFromLastWrite)
        {
            return synchronizerConfigured && !scenePlacementHeld && hasLastWrite && metresFromLastWrite >= 0f &&
                metresFromLastWrite <= SeatedResidualMetres;
        }

        // A record or a body made for one pair is used only for that pair: the same mount, the same pair owner and generation.
        public static bool SamePair(bool sameMount, bool sameOwner, long recordedGeneration, long currentGeneration)
        {
            return sameMount && sameOwner && recordedGeneration == currentGeneration;
        }

        // Native's own engagement rule (UnitCombatEngagementController.TickUnit), for one unit and one rider, with the rider's body
        // widened to the pair's: a unit that does not hold the rider is admitted when it remembers the conscious rider as an enemy and
        // engages it; a unit that holds the rider keeps holding it for as long as it engages it, whatever it remembers. "Engages" is
        // native's own answer for the rider (nativeHolds, read after native refreshed this unit) or the same terms at the pair's body
        // (read before native refreshed it, as native reads its own).
        public static MountedBodyHolderChange Refresh(bool held, bool nativeHolds, bool remembersConsciousRiderAsEnemy, bool engagesAtBody)
        {
            if (held)
            {
                return nativeHolds || engagesAtBody ? MountedBodyHolderChange.Keep : MountedBodyHolderChange.Release;
            }
            return nativeHolds || remembersConsciousRiderAsEnemy && engagesAtBody ? MountedBodyHolderChange.Admit : MountedBodyHolderChange.None;
        }

        // Whether a holder has been admitted as an enemy, by native's own evidence: it was in the rider's collection as the game gives
        // it (native's getter, with whatever another mod makes of it), or it remembered the conscious rider as an enemy in a refresh
        // in which it held the rider, natively or at the body. Native registering a unit as engaging the rider is not that evidence
        // by itself: another mod can register units native's collection then leaves out (Call of the Wild registers allies and
        // filters them out of EngagedBy).
        public static bool AdmittedAsEnemy(bool admittedBefore, bool inNativeCollection, bool remembersConsciousRiderAsEnemy, bool nativeHolds, bool engagesAtBody)
        {
            return admittedBefore || inNativeCollection || remembersConsciousRiderAsEnemy && (nativeHolds || engagesAtBody);
        }

        // The terms at the pair's body are read, in one refresh, for a unit that could be admitted there (it remembers the conscious
        // rider as an enemy), or that holds the rider, was admitted as an enemy and is still registered by native as engaging the
        // rider or the mount (native keeps a holder that has forgotten its target for as long as it engages it; a holder that has
        // forgotten the rider and that native registers against neither actor rests on nothing native). A holder without that
        // evidence holds the rider only as long as native registers it, and never at the body.
        public static bool ReadsBodyTerms(bool remembersConsciousRiderAsEnemy, bool heldAndAdmittedAsEnemy, bool nativeRegistersRiderOrMount)
        {
            return remembersConsciousRiderAsEnemy || heldAndAdmittedAsEnemy && nativeRegistersRiderOrMount;
        }

        // Whether native's own admission was refused for this unit in this refresh. Native engages a remembered conscious enemy its
        // unit IsEngage's, in the same refresh; so a unit for which that was true before the refresh (expected) and that native does
        // not register afterwards was kept from engaging by something native honours (another mod's veto of Engage: Call of the
        // Wild's "does not engage"). Such a unit holds nobody at the body in that refresh: on foot native would not hold it either.
        public static bool EngagementVetoed(bool expectedForRider, bool nativeRegistersRider, bool expectedForMount, bool nativeRegistersMount)
        {
            return expectedForRider && !nativeRegistersRider || expectedForMount && !nativeRegistersMount;
        }

        // For a holder the rider's collection (as the game gives it) does not have: whether the game's own collections leave it
        // out. A unit native registers as engaging the rider and that is absent from the rider's collection was left out by
        // whatever produced that collection; so was a unit native registers as engaging the mount and that is absent from the
        // mount's collection. Such a unit is never added: the body adds what mounting made invisible, not what the game excludes.
        public static bool LeftOutByNative(bool nativeRegistersForRider, bool nativeRegistersForMount, bool inMountCollection)
        {
            return nativeRegistersForRider || nativeRegistersForMount && !inMountCollection;
        }

        // The units native is given for a provoking rider: the holders in the order they are kept (the order native's own dictionary
        // would walk the same history of engaging and disengaging at the pair's body), each included when native's own collection
        // has it or when heldAtBody says so (the bridge's answer: it holds the rider at the pair's body and the game's own
        // collections do not leave it out, LeftOutByNative); then any unit of native's collection the holders lack, in native's
        // order. Every unit of native's collection is returned, each unit once, and the pair's own actors are never added. added
        // receives the units native's collection lacks.
        public static List<T> Asked<T>(
            IEnumerable<T> holdersInOrder,
            Func<T, bool> heldAtBody,
            IEnumerable<T> riderThreateners,
            T rider,
            T mount,
            List<T> added) where T : class
        {
            var result = new List<T>();
            var native = new HashSet<T>(ReferenceComparer<T>.Instance);
            if (riderThreateners != null)
            {
                foreach (var unit in riderThreateners)
                {
                    if (unit != null) native.Add(unit);
                }
            }
            var seen = new HashSet<T>(ReferenceComparer<T>.Instance);
            if (holdersInOrder != null)
            {
                foreach (var unit in holdersInOrder)
                {
                    if (unit == null || seen.Contains(unit))
                    {
                        continue;
                    }
                    if (native.Contains(unit))
                    {
                        seen.Add(unit);
                        result.Add(unit);
                    }
                    else if (!ReferenceEquals(unit, rider) && !ReferenceEquals(unit, mount) && heldAtBody != null && heldAtBody(unit))
                    {
                        seen.Add(unit);
                        result.Add(unit);
                        added?.Add(unit);
                    }
                }
            }
            if (riderThreateners != null)
            {
                foreach (var unit in riderThreateners)
                {
                    if (unit != null && seen.Add(unit)) result.Add(unit);
                }
            }
            return result;
        }

        // Whether what would be asked is native's own collection in native's own order (then native's object itself is returned).
        public static bool SameOrder<T>(IList<T> asked, IEnumerable<T> riderThreateners) where T : class
        {
            if (asked == null || riderThreateners == null)
            {
                return false;
            }
            var index = 0;
            foreach (var unit in riderThreateners)
            {
                if (index >= asked.Count || !ReferenceEquals(asked[index], unit)) return false;
                index++;
            }
            return index == asked.Count;
        }

        private sealed class ReferenceComparer<T> : IEqualityComparer<T> where T : class
        {
            internal static readonly ReferenceComparer<T> Instance = new ReferenceComparer<T>();

            public bool Equals(T left, T right) => ReferenceEquals(left, right);

            public int GetHashCode(T value) => RuntimeHelpers.GetHashCode(value);
        }
    }

    // The order in which a rider's holders are walked. Native keeps its own holders in a dictionary: a place for each in the order
    // they were first taken; a holder that leaves frees its place; the next holder takes the most recently freed place, or a new
    // one at the end; walking goes by place. This keeps the same thing explicitly (places, and the places freed, most recently
    // freed last), so that it can be made to agree with native's own collection without discarding the places freed: a holder
    // native has newly taken is put where native walks it, and where native walks it in a place nothing here freed, a place is
    // made there (native had freed one before the holders were first read).
    public sealed class MountedHolderOrder<T> where T : class
    {
        private readonly List<T> places = new List<T>();
        private readonly List<int> freed = new List<int>();

        public int Count { get; private set; }

        public bool Contains(T holder) => IndexOf(holder) >= 0;

        // The holders in walking order.
        public List<T> InOrder()
        {
            var result = new List<T>(Count);
            for (var index = 0; index < places.Count; index++)
            {
                if (places[index] != null) result.Add(places[index]);
            }
            return result;
        }

        // As a dictionary adds: the most recently freed place, or a new one at the end.
        public void Take(T holder)
        {
            if (holder == null || Contains(holder))
            {
                return;
            }
            if (freed.Count != 0)
            {
                places[freed[freed.Count - 1]] = holder;
                freed.RemoveAt(freed.Count - 1);
            }
            else
            {
                places.Add(holder);
            }
            Count++;
        }

        // As a dictionary removes: the place is freed.
        public bool Leave(T holder)
        {
            var index = IndexOf(holder);
            if (index < 0)
            {
                return false;
            }
            places[index] = null;
            freed.Add(index);
            Count--;
            return true;
        }

        // As a dictionary clears: no places, none freed.
        public void Clear()
        {
            places.Clear();
            freed.Clear();
            Count = 0;
        }

        // A holder native's own collection has (native, in native's walking order) takes the place native walks it in: between
        // its nearest neighbours in native's order that are holders here, the most recently freed place; none freed there and it
        // comes last, a new place at the end; none freed there and it does not come last, a place made just before its successor.
        // A holder native's collection does not have, or whose neighbours here are not in native's order, takes the next place.
        public void Place(T holder, IList<T> native)
        {
            if (holder == null || Contains(holder))
            {
                return;
            }
            var at = native == null ? -1 : Position(native, holder);
            if (at < 0)
            {
                Take(holder);
                return;
            }
            var before = -1;
            for (var index = at - 1; index >= 0 && before < 0; index--) before = IndexOf(native[index]);
            var after = -1;
            for (var index = at + 1; index < native.Count && after < 0; index++) after = IndexOf(native[index]);
            if (after < 0) after = places.Count;
            if (before >= after)
            {
                Take(holder);
                return;
            }
            for (var index = freed.Count - 1; index >= 0; index--)
            {
                if (freed[index] > before && freed[index] < after)
                {
                    places[freed[index]] = holder;
                    freed.RemoveAt(index);
                    Count++;
                    return;
                }
            }
            if (after == places.Count)
            {
                places.Add(holder);
                Count++;
                return;
            }
            places.Insert(after, holder);
            for (var index = 0; index < freed.Count; index++)
            {
                if (freed[index] >= after) freed[index]++;
            }
            Count++;
        }

        // The holders become native's own, by difference: a holder native's collection lacks, and that does not stay for another
        // reason (stays), leaves; a unit of native's collection that is not a holder is placed; and the holders native has are then
        // walked in native's order (exchanged among the places they hold, if they were not). No place is discarded.
        public void Follow(IList<T> native, Func<T, bool> stays)
        {
            for (var index = 0; index < places.Count; index++)
            {
                var holder = places[index];
                if (holder != null && Position(native, holder) < 0 && (stays == null || !stays(holder))) Leave(holder);
            }
            for (var index = 0; index < native.Count; index++) Place(native[index], native);
            var next = 0;
            for (var index = 0; index < places.Count; index++)
            {
                if (places[index] == null || Position(native, places[index]) < 0)
                {
                    continue;
                }
                while (next < native.Count && (native[next] == null || !Contains(native[next]))) next++;
                if (next >= native.Count)
                {
                    break;
                }
                if (!ReferenceEquals(places[index], native[next]))
                {
                    // Exchange: the holder native walks here comes here, and the one that was here goes where that one was.
                    var other = IndexOf(native[next]);
                    places[other] = places[index];
                    places[index] = native[next];
                }
                next++;
            }
        }

        private int IndexOf(T holder)
        {
            if (holder == null)
            {
                return -1;
            }
            for (var index = 0; index < places.Count; index++)
            {
                if (ReferenceEquals(places[index], holder)) return index;
            }
            return -1;
        }

        private static int Position(IList<T> units, T unit)
        {
            for (var index = 0; index < units.Count; index++)
            {
                if (ReferenceEquals(units[index], unit)) return index;
            }
            return -1;
        }
    }
}
