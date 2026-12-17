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

        internal const string ExplainedGuid = "3ade320ab096401b9da60c6279701458";

        // The name parts of the identities equal the names as a multiset, and both equal the count.
        private static bool Consistent(IList<string> ids, IList<string> names, int count)
        {
            if (ids.Count != names.Count || ids.Count != count || ids.Any(id => id == null || id.Split('|').Length != 4) || names.Any(name => name == null)) return false;
            var idNames = ids.Select(id => id.Split('|')[3]).OrderBy(name => name, StringComparer.Ordinal);
            return idNames.SequenceEqual(names.OrderBy(name => name, StringComparer.Ordinal), StringComparer.Ordinal);
        }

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
            // Each side's identities, names and count must agree (no feature without an identity, no inconsistent record).
            if (!Consistent(beforeIds, beforeNames, beforeCount) || !Consistent(afterIds, afterNames, afterCount)) return Verdict.Refused;
            // No prior instance of the explained blueprint at all (by guid or by name, whatever its rank or source): the admission is the
            // first and only instance; and exactly one after.
            if (beforeIds.Any(id => id == null || id.StartsWith(ExplainedGuid + "|", StringComparison.Ordinal) || id.EndsWith("|" + ExplainedFeatureName, StringComparison.Ordinal)) ||
                beforeNames.Any(name => string.Equals(name, ExplainedFeatureName, StringComparison.Ordinal))) return Verdict.Refused;
            if (afterIds.Count(id => string.Equals(id, ExplainedIdentity, StringComparison.Ordinal)) != 1 ||
                afterNames.Count(name => string.Equals(name, ExplainedFeatureName, StringComparison.Ordinal)) != 1) return Verdict.Refused;
            var rest = afterIds.ToList();
            rest.RemoveAt(rest.FindIndex(id => string.Equals(id, ExplainedIdentity, StringComparison.Ordinal)));
            if (!rest.OrderBy(id => id, StringComparer.Ordinal).SequenceEqual(beforeIds.OrderBy(id => id, StringComparer.Ordinal), StringComparer.Ordinal)) return Verdict.Refused;
            var names = afterNames.ToList();
            names.RemoveAt(names.FindIndex(name => string.Equals(name, ExplainedFeatureName, StringComparison.Ordinal)));
            if (!names.SequenceEqual(beforeNames, StringComparer.Ordinal) || afterCount != beforeCount + 1) return Verdict.Refused;
            return Verdict.Explained;
        }
    }
}
