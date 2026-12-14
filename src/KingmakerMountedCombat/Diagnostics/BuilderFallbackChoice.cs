using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // The diagnostic builder's generic fallback choice (Sprint8Build.Choose for an unpinned selection), free of game types so its
    // behavior is testable: of the options that exist, are eligible, are not avoided and are legal, the first by ordinal key that the
    // native controller accepts. Avoided options are reported and never offered to the controller. Null when nothing is accepted.
    internal static class BuilderFallbackChoice
    {
        internal static T Pick<T>(IList<T> items, Func<T, bool> present, Func<T, bool> eligible, Func<T, bool> avoid, Func<T, bool> legal,
            Func<T, string> key, Func<T, bool> select, out T[] avoided) where T : class
        {
            var skipped = avoid == null ? new T[0] : items.Where(item => present(item) && avoid(item)).ToArray();
            avoided = skipped;
            return items.Where(item => present(item) && eligible(item) && !skipped.Contains(item) && legal(item))
                .OrderBy(key, StringComparer.Ordinal).FirstOrDefault(select);
        }
    }
}
