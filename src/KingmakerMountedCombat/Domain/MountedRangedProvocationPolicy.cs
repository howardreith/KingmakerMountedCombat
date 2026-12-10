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
        // rider as an enemy) or that holds the rider and was admitted as an enemy. A holder without that evidence holds the rider
        // only as long as native registers it, and never at the body.
        public static bool ReadsBodyTerms(bool remembersConsciousRiderAsEnemy, bool heldAndAdmittedAsEnemy)
        {
            return remembersConsciousRiderAsEnemy || heldAndAdmittedAsEnemy;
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
}
