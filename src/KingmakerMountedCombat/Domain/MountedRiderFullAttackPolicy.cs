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
        // The mount can stop past the point where it came into reach: a bound approach by about 0.1 m, an automatic one by up to its last
        // tick. That much is allowed on travel already made, never on a prediction, so an attack shown as full is not lost to it.
        internal const float MinimumArrivalToleranceMetres = 0.25f;
        internal const float MaximumArrivalToleranceMetres = 0.5f;

        internal static bool TravelAllowsFullAttack(float travelledMetres, float lastTickMetres, float stepMetres) =>
            travelledMetres <= stepMetres + (lastTickMetres > MinimumArrivalToleranceMetres
                ? Math.Min(MaximumArrivalToleranceMetres, lastTickMetres) : MinimumArrivalToleranceMetres);

        // The mount's own movement in the pair's turn: observed displacement, the time not observed as displacement at the mount's speed (a
        // restored turn), and the step. Forced travel (a charge) is not counted here: a charge has its own single attack and closes the
        // turn's movement.
        internal static float TravelledMetres(float observedMetres, float unobservedSeconds, float speed, float stepMetres) =>
            observedMetres + stepMetres + (unobservedSeconds > UnobservedSecondsTolerance ? unobservedSeconds * speed : 0f);

        // The turn's seconds are sums of many small ticks; a difference this small is rounding.
        private const float UnobservedSecondsTolerance = 0.001f;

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
        internal static float CursorPathMetres(float travelledMetres, float lastTickMetres, float pairTravelMetres, float stepMetres)
        {
            if (pairTravelMetres <= 0f) return TravelAllowsFullAttack(travelledMetres, lastTickMetres, stepMetres) ? 0f : travelledMetres;
            var total = travelledMetres + pairTravelMetres;
            return total > stepMetres ? total : pairTravelMetres;
        }

        // The mount takes a five-foot step to the enemy, as a character on foot does, when native's cursor offers the attack with a step, the
        // path native drew ends in the rider's reach of this enemy, and it fits in what is left of the mount's own step. A path cut off at
        // the end of the step does not count, nor does an older path that native keeps when there is no way to the enemy.
        internal static bool StepsUpToAttack(bool cursorOffersStep, bool mountHasStep, bool pathReachesEnemy, float nativePathMetres, float remainingStepMetres) =>
            cursorOffersStep && mountHasStep && pathReachesEnemy && nativePathMetres < remainingStepMetres - 0.01f;

        // The way the mount was given needs more than is left of its step. A centimetre is the measuring error of the two.
        internal static bool WayOutrunsStep(float metresToReach, float remainingStepMetres) => metresToReach > remainingStepMetres + 0.01f;

        // A way whose end is this much short of the reach still counts as leading there.
        internal const float WayEndSlackMetres = 0.1f;

        // How far a straight leg (x, z) of this length is walked until a point (cx, cz), both seen from its start, is within the radius.
        internal static float MetresToDisc(float x, float z, float cx, float cz, float radius, float length, out bool arrives)
        {
            arrives = cx * cx + cz * cz <= radius * radius;
            if (arrives || !(length > 0f)) return 0f;
            var along = (cx * x + cz * z) / length;
            var aside = cx * cx + cz * cz - along * along;
            var enters = along - (float)Math.Sqrt(Math.Max(0f, radius * radius - aside));
            arrives = aside <= radius * radius && enters >= 0f && enters <= length;
            return arrives ? enters : length;
        }

        // Native's default attack for a hovered enemy (its first allowed variant), for a click whose hover ended before native chose one.
        internal static bool DefaultIsFull(bool changedManually, bool variantChosen, bool fullRoundOrSpellCombat, int estimatedAttacks,
            float cursorPathMetres, float stepMetres) =>
            !changedManually && !variantChosen && fullRoundOrSpellCombat && estimatedAttacks > 1 && cursorPathMetres <= stepMetres;

        // Whether the player's right-click chose a full attack. Native forgets the variant's index when the pointer leaves an enemy (-1) and
        // lowers a full attack that needs an approach on the next hover; the choice stands until the next right-click.
        internal static bool ChoseFull(bool changedManually, int index, bool indexIsFull, bool chosen) =>
            changedManually && (index < 0 ? chosen : indexIsFull);
    }
}
