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
        // The rider's synchronizer keeps the rider on its saddle point; between two of its writes the mount's own movement can carry
        // the saddle this far from the rider at most (well under any displacement a scene placement makes).
        public const float SeatedToleranceMetres = 0.5f;

        // The contribution exists only while every call site of the seam is bound, only for a roll native itself queued as provoking from
        // its ranged weapon roll handler, and only for the exact rider of a mounted pair that is where the pair's body is: on its saddle,
        // as its synchronizer keeps it. A rider the relationship still holds but a scene has placed elsewhere (a held placement, however
        // small) borrows nothing from the mount.
        public static bool Applies(
            bool everySiteBound,
            bool nativeQueuedRangedWeaponRoll,
            bool relationshipMounted,
            bool provokerIsExactRider,
            bool mountHasCombatState,
            bool riderSeated)
        {
            return everySiteBound && nativeQueuedRangedWeaponRoll && relationshipMounted && provokerIsExactRider && mountHasCombatState &&
                riderSeated;
        }

        // The synchronizer's own reading of "on the saddle": configured for this mounting, no scene placement held, and the rider's
        // position within the tolerance of the saddle point.
        public static bool RiderSeated(bool synchronizerConfigured, bool scenePlacementHeld, float horizontalMetresFromSaddle)
        {
            return synchronizerConfigured && !scenePlacementHeld && horizontalMetresFromSaddle >= 0f &&
                horizontalMetresFromSaddle <= SeatedToleranceMetres;
        }

        // A record made when native queued the roll is used only for the pair and binding it was made under: the same mount, the same
        // pair owner and generation, and call sites that have not been rebuilt since. A rider that changed mounts or remounted, or a
        // seam another patch rebuilt, before native enumerated its queue keeps native's own answer.
        public static bool SamePair(bool sameMount, bool sameOwner, long recordedGeneration, long currentGeneration, bool sameBinding)
        {
            return sameMount && sameOwner && recordedGeneration == currentGeneration && sameBinding;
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

        // The order native is given the candidates in, once units were added: the order native engaged them with the pair's body
        // (bodyOrder: the mount's own engaged-by collection, native's record of who came into the body's reach first), which is
        // the order the same units would hold around one body on foot; then any unit of native's rider collection that record
        // lacks, in native's order; then any added unit it lacks, in the order found. Every unit of either group appears exactly
        // once and no other unit appears.
        public static List<T> InBodyOrder<T>(IEnumerable<T> riderThreateners, IEnumerable<T> bodyOrder, IEnumerable<T> added) where T : class
        {
            var result = new List<T>();
            var wanted = new HashSet<T>(ReferenceComparer<T>.Instance);
            foreach (var group in new[] { riderThreateners, added })
            {
                if (group == null) continue;
                foreach (var unit in group)
                {
                    if (unit != null) wanted.Add(unit);
                }
            }
            foreach (var group in new[] { bodyOrder, riderThreateners, added })
            {
                if (group == null) continue;
                foreach (var unit in group)
                {
                    if (unit != null && wanted.Remove(unit)) result.Add(unit);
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
