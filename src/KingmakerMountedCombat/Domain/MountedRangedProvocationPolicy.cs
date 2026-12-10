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
    // point inside the mount's larger body, so an enemy that closed on the pair threatens the mount and is absent from the rider's
    // collection: native asks nobody.
    //
    // This policy names the units the native collection lacks for that one reason. It decides no exemption, eligibility, reaction budget or
    // attack: native asks each returned unit through its ordinary UnitCombatState.AttackOfOpportunity(rider), which owns all of those.
    public static class MountedRangedProvocationPolicy
    {
        // The contribution exists only for the exact rider of a mounted pair whose mount has combat state, and only for a roll native itself
        // queued as provoking from its ranged weapon roll handler.
        public static bool Applies(
            bool nativeQueuedRangedWeaponRoll,
            bool relationshipMounted,
            bool provokerIsExactRider,
            bool mountHasCombatState)
        {
            return nativeQueuedRangedWeaponRoll && relationshipMounted && provokerIsExactRider && mountHasCombatState;
        }

        // The units that threaten the mount's body, in the mount collection's own order, that native's rider collection does not already
        // hold. A unit native already asks is never returned (no second request); the pair's own actors are never returned; a unit is
        // returned once. riderTermsHold carries the terms of native engagement that belong to the rider itself and not to the pair's
        // body (the rider's consciousness, the unit's memory of the rider, its sight of the rider, the rider's concealment from it).
        public static List<T> MountOnlyThreateners<T>(
            IEnumerable<T> riderThreateners,
            IEnumerable<T> mountThreateners,
            T rider,
            T mount,
            Func<T, bool> riderTermsHold) where T : class
        {
            var result = new List<T>();
            if (mountThreateners == null || rider == null)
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

            foreach (var unit in mountThreateners)
            {
                if (unit == null || ReferenceEquals(unit, rider) || ReferenceEquals(unit, mount) || !seen.Add(unit))
                {
                    continue;
                }
                if (riderTermsHold != null && !riderTermsHold(unit))
                {
                    continue;
                }
                result.Add(unit);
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
