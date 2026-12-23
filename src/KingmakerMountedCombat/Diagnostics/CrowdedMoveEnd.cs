using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // The game's default object serializer can discard unannotated members.
    // Build the exact wire record, including after native clears the slot.
    internal static class CrowdedMoveEnd
    {
        public static JObject Capture(int id, bool finished, string result, bool stoppedInRange)
        {
            if (!finished || id == 0) return null;
            var record = new JObject();
            record["id"] = id;
            record["result"] = result;
            record["stoppedInRange"] = stoppedInRange;
            return record;
        }
    }
}
