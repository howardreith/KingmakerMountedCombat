namespace KingmakerMountedCombat.Domain
{
    // The height at which a unit is set down beside another. The game's own helper (FreePlaceSelector.GetRelaxedPosition) finds the free place on the walking
    // surface, then looks for its height from 5 km above: under a roof it finds the roof. What it found stands, unless it lies away from the walking surface
    // of the one the unit is set down beside.
    public static class SetDownHeightPolicy
    {
        // The walking surface is a coarse net over the ground: so far may the ground itself lie from it.
        public const float SurfaceTolerance = 1.5f;

        // found: the helper's height. surface: the walking surface at that place, or null when none was read there. beside: the height of the other unit, and
        // away: how far off the place is. The height near which the ground is to be looked for instead, or null: what the helper found stands.
        public static float? Correction(float found, float? surface, float beside, float away)
        {
            // Where two floors lie over each other the net may name the other one: more than 45 degrees above or below the one it is set down beside is not its floor.
            var level = surface.HasValue && Distance(surface.Value, beside) <= away + 0.5f ? surface.Value : beside;
            var tolerance = surface.HasValue && level == surface.Value ? SurfaceTolerance : away + 0.5f;
            return Distance(found, level) <= tolerance ? (float?)null : level;
        }

        private static float Distance(float one, float two) => one > two ? one - two : two - one;
    }
}
