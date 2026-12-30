using System;

namespace KingmakerMountedCombat.Domain
{
    // Barding Training: each rank teaches the companion the next kind of armor (light, medium, heavy) that it cannot wear by any other right.
    // What it learns otherwise, before or after, never uses up a rank, so a rank is never paid for nothing.
    internal static class BardingTrainingPolicy
    {
        internal const int Kinds = 3;

        internal static bool[] Taught(bool[] otherwise, int ranks)
        {
            if (otherwise == null || otherwise.Length != Kinds) throw new ArgumentException("One answer for each kind of armor.", nameof(otherwise));
            var taught = new bool[Kinds];
            for (var kind = 0; kind < Kinds && ranks > 0; kind++)
                if (!otherwise[kind]) { taught[kind] = true; ranks--; }
            return taught;
        }

        // Whether another rank would still teach something.
        internal static bool HasMore(bool[] otherwise, int ranks) => Array.FindAll(otherwise, known => !known).Length > ranks;
    }
}
