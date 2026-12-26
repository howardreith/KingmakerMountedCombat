namespace KingmakerMountedCombat
{
    internal static class BuildIdentity
    {
        internal const string ProductVersion = "0.2.30";

        // The last commit that changed the mod's own source, stamped by the project file (target StampBuildCommit), or "unknown" for a build
        // without one. An alpha's private build names its own switch commit, whose parent is the published source.
        internal static string CommitOf(System.Reflection.Assembly assembly)
        {
            foreach (var entry in assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), false))
                if (entry is System.Reflection.AssemblyMetadataAttribute stamp && stamp.Key == "BuildCommit" && !string.IsNullOrEmpty(stamp.Value)) return stamp.Value;
            return "unknown";
        }

        // Whether this build writes the mounted ranged provocation trace (one log line per shot the repair added a unit to, at most
        // 200 a session) and the mounted reaction trace (MountedReactionTrace: rolls, provocation walks, requests, Proper Flanking
        // cover answers and attacks of opportunity around a mounted pair, at most 400 lines a session). True only in a diagnostic
        // candidate handed to the owner for a playtest; a release sets it false, and scripts/QualificationPackaging.ps1 refuses an
        // unqualified (release-named) package while it is true.
        internal const bool RangedProvocationTrace = false;
    }
}
