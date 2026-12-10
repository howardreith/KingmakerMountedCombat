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
        // native's own answer for the rider (nativeHolds, read after native refreshed this unit) or the same terms at the pair's body.
        public static MountedBodyHolderChange Refresh(bool held, bool nativeHolds, bool remembersConsciousRiderAsEnemy, bool engagesAtBody)
        {
            if (held)
            {
                return nativeHolds || engagesAtBody ? MountedBodyHolderChange.Keep : MountedBodyHolderChange.Release;
            }
            return nativeHolds || remembersConsciousRiderAsEnemy && engagesAtBody ? MountedBodyHolderChange.Admit : MountedBodyHolderChange.None;
        }

        // The units native is given for a provoking rider. The holders are walked in the order they came to hold the rider: a
        // holder native's own collection has stands for one of native's places, and native's own units fill those places in
        // native's own order (the order native enumerates its collection, which is what native would ask in); a holder native's
        // collection lacks is included, at its place, when it holds the rider at the pair's body. Any unit of native's collection
        // left over follows. So native's own units are always all returned, in native's own order among themselves, each unit
        // once, and the pair's own actors are never added. added receives the units native's collection lacks.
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
            var nativeOrder = new List<T>();
            if (riderThreateners != null)
            {
                foreach (var unit in riderThreateners)
                {
                    if (unit != null && native.Add(unit)) nativeOrder.Add(unit);
                }
            }
            var next = 0;
            var seen = new HashSet<T>(ReferenceComparer<T>.Instance);
            if (holdersInOrder != null)
            {
                foreach (var unit in holdersInOrder)
                {
                    if (unit == null || !seen.Add(unit))
                    {
                        continue;
                    }
                    if (native.Contains(unit))
                    {
                        result.Add(nativeOrder[next++]);
                    }
                    else if (!ReferenceEquals(unit, rider) && !ReferenceEquals(unit, mount) && heldAtBody != null && heldAtBody(unit))
                    {
                        result.Add(unit);
                        added?.Add(unit);
                    }
                }
            }
            while (next < nativeOrder.Count)
            {
                result.Add(nativeOrder[next++]);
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
