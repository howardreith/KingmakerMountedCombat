using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace KingmakerMountedCombat.Domain
{
    // Mounted ranged provocation (owner report 2026-12-09).
    //
    // Installed Kingmaker asks for the attacks of opportunity a ranged weapon roll provokes from one collection only: the shooter's own
    // CombatState.EngagedBy (UnitCombatEngagementController.Tick). A unit enters that collection when the shooter's own position is inside
    // its reach measured against the shooter's own body radius (UnitEngagementExtension.IsEngage). A seated rider's position is its saddle
    // point inside the mount's larger body, so an enemy that closed on the pair threatens the mount's body and is absent from the rider's
    // collection: native asks nobody.
    //
    // This policy names the units the native collection lacks for that one reason. It decides no exemption, eligibility, reaction budget or
    // attack: native asks each returned unit through its ordinary UnitCombatState.AttackOfOpportunity(rider), which owns all of those.
    public static class MountedRangedProvocationPolicy
    {
        // The contribution exists only while every call site of the seam is bound, only for a roll native itself queued as provoking from
        // its ranged weapon roll handler, and only for the exact rider of a mounted pair that is where the pair's body is: seated inside
        // the mount's body. A rider the relationship still holds but a scene has placed elsewhere borrows nothing from the mount.
        public static bool Applies(
            bool everySiteBound,
            bool nativeQueuedRangedWeaponRoll,
            bool relationshipMounted,
            bool provokerIsExactRider,
            bool mountHasCombatState,
            bool riderInsideMountBody)
        {
            return everySiteBound && nativeQueuedRangedWeaponRoll && relationshipMounted && provokerIsExactRider && mountHasCombatState &&
                riderInsideMountBody;
        }

        // A record made when native queued the roll is used only for the pair it was made for: the same mount and the same pair
        // generation. A rider that changed mounts or remounted before native enumerated its queue keeps native's own answer.
        public static bool SamePair(bool sameMount, long recordedGeneration, long currentGeneration)
        {
            return sameMount && recordedGeneration == currentGeneration;
        }

        // The units that threaten the rider at the pair's body, in the order they are offered, that native's rider collection does not
        // already hold. A unit native already asks is never returned (no second request); the pair's own actors are never returned; a
        // unit is returned once. threatensRiderAtBody carries native's own engagement terms for the rider with the mount's body in
        // place of the rider's for reach.
        public static List<T> BodyThreateners<T>(
            IEnumerable<T> riderThreateners,
            IEnumerable<T> considered,
            T rider,
            T mount,
            Func<T, bool> threatensRiderAtBody) where T : class
        {
            var result = new List<T>();
            if (considered == null || rider == null || threatensRiderAtBody == null)
            {
                return result;
            }

            var seen = new HashSet<T>(ReferenceComparer<T>.Instance);
            if (riderThreateners != null)
            {
                foreach (var unit in riderThreateners)
                {
                    if (unit != null)
                    {
                        seen.Add(unit);
                    }
                }
            }

            foreach (var unit in considered)
            {
                if (unit == null || ReferenceEquals(unit, rider) || ReferenceEquals(unit, mount) || !seen.Add(unit))
                {
                    continue;
                }
                if (threatensRiderAtBody(unit))
                {
                    result.Add(unit);
                }
            }
            return result;
        }

        private sealed class ReferenceComparer<T> : IEqualityComparer<T> where T : class
        {
            internal static readonly ReferenceComparer<T> Instance = new ReferenceComparer<T>();

            public bool Equals(T left, T right) => ReferenceEquals(left, right);

            public int GetHashCode(T value) => RuntimeHelpers.GetHashCode(value);
        }
    }
}
