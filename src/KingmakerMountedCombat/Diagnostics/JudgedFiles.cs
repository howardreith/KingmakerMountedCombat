using System;
using System.IO;

namespace KingmakerMountedCombat.Diagnostics
{
    // Small files that a check has read and judged. Every question reads each of them again from its path, to the last byte. While all bytes, paths and
    // the other things the judgement rests on are the very ones that were judged, the judgement stands; anything else has to be judged anew, from the
    // bytes read here. Nothing is kept open, so that the launcher can replace a file at any time.
    internal sealed class JudgedFiles
    {
        private readonly byte[][] held;
        private readonly string[] at;
        private readonly string[] by;
        private byte[] look = new byte[1 << 17];
        private bool judged;

        internal JudgedFiles(int files, int others) { held = new byte[files][]; at = new string[files]; by = new string[others]; }

        // To be asked for every file and every other thing, each time: none of them may be left out.
        internal void Look(int file, string path)
        {
            int length = 0, got;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                while ((got = stream.Read(look, length, look.Length - length)) > 0)
                    if ((length += got) == look.Length) Array.Resize(ref look, look.Length * 2);
            var was = held[file];
            var same = was != null && was.Length == length && string.Equals(at[file], path, StringComparison.Ordinal);
            for (var i = 0; same && i < length; i++) same = was[i] == look[i];
            if (same) return;
            judged = false;
            at[file] = path; held[file] = new byte[length]; Buffer.BlockCopy(look, 0, held[file], 0, length);
        }

        internal void Rest(int other, string value)
        {
            if (string.Equals(by[other], value, StringComparison.Ordinal)) return;
            judged = false;
            by[other] = value;
        }

        internal bool Stands => judged;
        internal void Judge() => judged = true;

        // As File.ReadAllText reads it.
        internal string Text(int file) { using (var reader = new StreamReader(new MemoryStream(held[file], false))) return reader.ReadToEnd(); }
    }
}
