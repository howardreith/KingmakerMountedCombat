using System;

namespace KingmakerMountedCombat.Domain
{
    // Turn-based only (owner decision, 2026-12-23): the tabletop rule for a mounted melee rider. The rider makes its full attack only
    // when the mount has moved no farther than a five-foot step in the pair's turn; after more travel it makes one attack. The step is
    // the game's own (TurnController.MetersOfFiveFootStep, 7.5 feet), the limit native uses for a character on foot. Ranged riders,
    // the mount's own attacks and real time are not touched. Native still plans every attack and pays every cost: these rules only
    // answer native's "is the full attack restricted by movement?" and tell its cursor how far the pair has to travel.
    internal static class MountedRiderFullAttackPolicy
    {
        // The mount stops a little inside its reach (a bound approach within about 0.1 m, an automatic one at the end of a frame, 0.27 m
        // at 8 m/s and 30 frames). This much is allowed on travel already made, never on a prediction, so an attack shown as full is
        // not lost to it.
        internal const float ArrivalToleranceMetres = 0.25f;

        internal static bool TravelAllowsFullAttack(float travelledMetres, float stepMetres) =>
            Finite(travelledMetres) && travelledMetres <= stepMetres + ArrivalToleranceMetres;

        // The mount's own movement in the pair's turn: observed displacement, the time not yet observed as displacement at the
        // mount's speed (a restored turn, or a move native made itself), and the step. Forced travel (a charge) is not counted here:
        // a charge has its own single attack and closes the turn's movement.
        internal static float TravelledMetres(float observedMetres, float normalSeconds, float observedSeconds, float speed, float stepMetres) =>
            Math.Max(0f, observedMetres) + Math.Max(0f, normalSeconds - observedSeconds) * Math.Max(0f, speed) + Math.Max(0f, stepMetres);

        // How far the pair must still travel to strike. Native previews the path to the rider's own reach (rider size + target size +
        // weapon), but the pair strikes from the mount's size, and only the mount moves.
        internal static float PairTravelMetres(float nativePathMetres, float distance, float riderRadius, float riderCorpulence, float mountCorpulence)
        {
            var path = Math.Max(0f, nativePathMetres);
            var difference = mountCorpulence - riderCorpulence;
            var pairRadius = riderRadius + difference;
            // Within the rider's own reach a path exists only to get around an obstacle to the line of sight.
            if (distance <= riderRadius && distance <= pairRadius) return path;
            if (distance <= pairRadius) return 0f;
            // Native previews no path at all to an enemy in the rider's own reach.
            return path > 0f ? Math.Max(distance - pairRadius, path - difference) : distance - pairRadius;
        }

        // The path length for native's cursor update (UpdateSmartCursorVariants). Native offers the full attack only up to a
        // five-foot step, so travel already made in this turn counts with the travel still needed.
        internal static float CursorPathMetres(float travelledMetres, float pairTravelMetres, float stepMetres)
        {
            if (pairTravelMetres <= 0f) return TravelAllowsFullAttack(travelledMetres, stepMetres) ? 0f : travelledMetres;
            var total = travelledMetres + pairTravelMetres;
            return total > stepMetres ? total : pairTravelMetres;
        }

        internal enum ManualMode { Keep, SuspendFull, ResumeFull }

        // After a right-click native leaves the attack mode alone. A chosen full attack is shown and planned as a single one while the
        // hovered enemy is too far for it, and is the player's choice again on the next enemy that is not. A chosen single stays.
        internal static ManualMode ResolveManual(bool changedManually, bool fullSelected, bool suspended, float cursorPathMetres, float stepMetres)
        {
            if (!changedManually) return ManualMode.Keep;
            var tooFar = cursorPathMetres > stepMetres;
            if (fullSelected && tooFar) return ManualMode.SuspendFull;
            return suspended && !fullSelected && !tooFar ? ManualMode.ResumeFull : ManualMode.Keep;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
