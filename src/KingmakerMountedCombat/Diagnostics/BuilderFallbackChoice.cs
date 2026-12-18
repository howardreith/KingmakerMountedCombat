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

        // A pinned selection takes exactly the pinned option, wherever it stands; the native controller then accepts or refuses it.
        internal static bool Pinned<T>(IDictionary<string, string> pins, string selection, IList<T> items, Func<T, string> key, out T chosen) where T : class
        {
            string wanted;
            var pinned = pins.TryGetValue(selection, out wanted);
            chosen = pinned ? items.Single(item => key(item) == wanted) : null;
            return pinned;
        }

        // F3: a pin meant for the first level only. A selection that returns at later levels (Tactician at 9 and 17) with rank-one options
        // would otherwise ask for the same option again and be refused; from here it takes the first legal option.
        internal static void ConsumeFirstLevelPin(IDictionary<string, string> pins, string selection) => pins.Remove(selection);
    }
}
