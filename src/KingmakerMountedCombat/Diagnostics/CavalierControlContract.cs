using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // The diagnostic control contract of the Cavalier isolated-create scenarios (free of game and JSON types, so it is tested directly;
    // the result reader's Test-KmcCavalierControlUnchanged applies the same rules): the pet-less main character's features compared by
    // full identity (blueprint guid, rank, source, name) as a multiset. The only admitted change is exactly one added instance of the
    // explained feature (a separately installed mod's KMG.Summoning.AlignmentMode.Feature, observed natively at rank 1 with no source)
    // where none was present, every other identity unchanged. The caller compares the remaining control properties.
    internal static class CavalierControlContract
    {
        internal const string ExplainedFeatureName = "KMG_ExpandedSummoning_AlignmentMode_Feature";
        internal const string ExplainedIdentity = "3ade320ab096401b9da60c6279701458|1||KMG_ExpandedSummoning_AlignmentMode_Feature";

        internal static string Identity(string guid, int rank, string source, string name)
        {
            return (guid ?? "<null>") + "|" + rank + "|" + (source ?? "") + "|" + (name ?? "<null>");
        }

        internal enum Verdict { Identical, Explained, Refused }

        // Missing identity data (either list null) is never a match unless both sides are identical.
        internal static Verdict Compare(IList<string> beforeIds, IList<string> afterIds, IList<string> beforeNames, IList<string> afterNames, int beforeCount, int afterCount)
        {
            if (beforeIds != null && afterIds != null && beforeNames != null && afterNames != null && beforeCount == afterCount &&
                beforeIds.OrderBy(id => id, StringComparer.Ordinal).SequenceEqual(afterIds.OrderBy(id => id, StringComparer.Ordinal), StringComparer.Ordinal) &&
                beforeNames.SequenceEqual(afterNames, StringComparer.Ordinal))
                return Verdict.Identical;
            if (beforeIds == null || afterIds == null || beforeNames == null || afterNames == null) return Verdict.Refused;
            if (beforeIds.Contains(ExplainedIdentity) || afterIds.Count(id => id == ExplainedIdentity) != 1) return Verdict.Refused;
            var rest = afterIds.ToList();
            rest.Remove(ExplainedIdentity);
            if (!rest.OrderBy(id => id, StringComparer.Ordinal).SequenceEqual(beforeIds.OrderBy(id => id, StringComparer.Ordinal), StringComparer.Ordinal)) return Verdict.Refused;
            var names = afterNames.ToList();
            if (names.Count(name => name == ExplainedFeatureName) != beforeNames.Count(name => name == ExplainedFeatureName) + 1) return Verdict.Refused;
            names.Remove(ExplainedFeatureName);
            if (!names.SequenceEqual(beforeNames, StringComparer.Ordinal) || afterCount != beforeCount + 1) return Verdict.Refused;
            return Verdict.Explained;
        }
    }
}
