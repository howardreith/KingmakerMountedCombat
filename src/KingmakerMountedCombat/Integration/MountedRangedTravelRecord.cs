using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Optional companion to the strict mounted archive. The digest binds the exact archive (including
    // campaign, clock, actors and owners) and all rows together. No intervals are used on a partial read.
    internal static class MountedRangedTravelRecord
    {
        internal const int MaximumBytes = 131072;
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private static string Header(string archiveJson, string rows)
        {
            using (var hash = SHA256.Create())
                return "v1 " + Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(archiveJson + "\n" + rows)));
        }

        internal static string Encode(MountedArchiveData archive, string archiveJson,
            Func<SavedMountedPair, MountedRealTimeTravel> travel)
        {
            if (archive?.Combat?.TurnBased != false) return null;
            var rows = new StringBuilder();
            foreach (var pair in archive.Pairs)
            {
                var offsets = travel(pair).Capture();
                if (offsets.Length == 0) continue;
                if (rows.Length != 0) rows.Append('\n');
                rows.Append(pair.PairId).Append(' ').Append(pair.Generation.ToString(Invariant));
                foreach (var offset in offsets)
                {
                    rows.Append(' ').Append(offset.ToString("G17", Invariant));
                    if (rows.Length > MaximumBytes) throw new InvalidDataException("Mounted travel exceeds its bound.");
                }
            }
            if (rows.Length == 0) return null;
            var body = rows.ToString();
            var text = Header(archiveJson, body) + "\n" + body;
            if (text.Length > MaximumBytes) throw new InvalidDataException("Mounted travel exceeds its bound.");
            return text;
        }

        internal static Dictionary<string, double[]> Decode(MountedArchiveData archive, string archiveJson, string text)
        {
            if (text == null || archive?.Combat?.TurnBased != false) return null;
            var split = text.IndexOf('\n');
            if (text.Length > MaximumBytes || split < 0 || text.Substring(0, split) != Header(archiveJson, text.Substring(split + 1)))
                throw new InvalidDataException("Mounted travel is incomplete or belongs to a different archive.");

            var result = new Dictionary<string, double[]>(StringComparer.Ordinal);
            foreach (var row in text.Substring(split + 1).Split('\n'))
            {
                var fields = row.Split(' ');
                var pair = archive.Pairs.SingleOrDefault(p => p.PairId == fields[0]);
                if (fields.Length < 4 || pair == null || pair.Generation.ToString(Invariant) != fields[1] || result.ContainsKey(fields[0]))
                    throw new InvalidDataException("Invalid or duplicate mounted travel owner.");
                var offsets = new double[fields.Length - 2];
                for (var i = 0; i < offsets.Length; i++)
                    if (!double.TryParse(fields[i + 2], NumberStyles.Float, Invariant, out offsets[i]))
                        throw new InvalidDataException("Invalid mounted travel time.");
                if (!MountedRealTimeTravel.ValidOffsets(offsets))
                    throw new InvalidDataException("Invalid mounted travel intervals.");
                result.Add(pair.PairId, offsets);
            }
            return result;
        }
    }
}
