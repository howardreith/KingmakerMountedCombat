namespace KingmakerMountedCombat.Diagnostics
{
    // A command can still reference the finished carrier after native has
    // removed it from the slot. Preserve its identity and actual terminal result.
    internal sealed class CrowdedMoveEnd
    {
        public int id { get; private set; }
        public string result { get; private set; }
        public bool stoppedInRange { get; private set; }

        public static CrowdedMoveEnd Capture(int id, bool finished, string result, bool stoppedInRange)
        {
            if (!finished || id == 0) return null;
            return new CrowdedMoveEnd { id = id, result = result, stoppedInRange = stoppedInRange };
        }
    }
}
