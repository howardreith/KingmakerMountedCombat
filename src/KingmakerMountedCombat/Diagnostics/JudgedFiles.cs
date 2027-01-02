using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;

namespace KingmakerMountedCombat.Diagnostics
{
    // Small files that a check has read and judged. Every question reads each of them again from its path, to the last byte. While all bytes, paths and
    // the other things the judgement rests on are the very ones that were judged, the judgement stands; anything else has to be judged anew, from the
    // bytes read here. Nothing is kept open, so that the launcher can replace a file at any time. Windows is asked directly: a file stream for each
    // question, and an exception for each look at the lock, would leave garbage in every recorded frame and so bring collections into the measurement.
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
            var length = 0;
            var handle = CreateFileW(path, GenericRead, ShareRead, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
            if (handle == Invalid) throw new IOException("Cannot read " + path, new Win32Exception(Marshal.GetLastWin32Error()));
            try
            {
                while (true)
                {
                    if (!ReadFile(handle, ref look[length], look.Length - length, out var got, IntPtr.Zero)) throw new IOException("Cannot read " + path, new Win32Exception(Marshal.GetLastWin32Error()));
                    if (got == 0) break;
                    if ((length += got) == look.Length) Array.Resize(ref look, look.Length * 2);
                }
            }
            finally { CloseHandle(handle); }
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

        // Whether somebody holds this file so that nobody else may open it, as the launcher holds its transaction lock for the whole run. A file that can be
        // opened, is absent or refuses for any other reason is not held.
        // With besideAWriter the question is whether anybody at all may open it; without, whether it can be read while nobody writes, as for the launch phase.
        internal static bool HeldByAnother(string path, bool besideAWriter)
        {
            var handle = CreateFileW(path, GenericRead, besideAWriter ? ShareRead | ShareWrite : ShareRead, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
            if (handle == Invalid) return Marshal.GetLastWin32Error() == SharingViolation;
            CloseHandle(handle);
            return false;
        }

        private const uint GenericRead = 0x80000000, ShareRead = 1, ShareWrite = 2, OpenExisting = 3;
        private const int SharingViolation = 32;
        private static readonly IntPtr Invalid = new IntPtr(-1);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
        private static extern IntPtr CreateFileW(string name, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true, ExactSpelling = true)]
        private static extern bool ReadFile(IntPtr file, ref byte into, int count, out int got, IntPtr overlapped);
        [DllImport("kernel32.dll", SetLastError = true, ExactSpelling = true)]
        private static extern bool CloseHandle(IntPtr handle);
    }
    // The names of the files of custody, made from this run and its roots, and made again when any of these has changed.
    internal sealed class CustodyNames
    {
        private string evidenceOf, savesOf, runOf;
        internal string State { get; private set; }
        internal string Launch { get; private set; }
        internal string Pinned { get; private set; }
        internal string Owner { get; private set; }

        internal void For(string evidenceRoot, string saveRoot, string run)
        {
            if (runOf != null && string.Equals(evidenceOf, evidenceRoot, StringComparison.Ordinal) && string.Equals(savesOf, saveRoot, StringComparison.Ordinal) && string.Equals(runOf, run, StringComparison.Ordinal)) return;
            var evidence = new DirectoryInfo(Path.GetFullPath(evidenceRoot));
            if (evidence.Name != run || evidence.Parent?.Name != "runtime-evidence") throw new InvalidOperationException("Missing transaction lock");
            State = Path.Combine(Path.Combine(Path.Combine(evidence.Parent.Parent.FullName, "runtime-state"), "run-transactions"), run + ".json");
            Launch = Path.Combine(evidence.FullName, "orchestration.json"); Pinned = Path.Combine(evidence.FullName, "runtime-request.json");
            Owner = Path.Combine(Directory.GetParent(saveRoot).FullName, "owner.json");
            evidenceOf = evidenceRoot; savesOf = saveRoot; runOf = run;
        }
    }

    // The launcher's two locks as a recorded run asks for them in every frame: RuntimeAutomationHost.LaunchPhaseHeld and LockStillHeld without their exceptions.
    internal sealed class RecordedLocks
    {
        private string rootOf, launch, transaction;
        internal bool Launch(string evidenceRoot) => Names(evidenceRoot) && JudgedFiles.HeldByAnother(launch, false);
        internal bool Transaction(string evidenceRoot) => Names(evidenceRoot) && JudgedFiles.HeldByAnother(transaction, true);

        private bool Names(string evidenceRoot)
        {
            if (rootOf != null && string.Equals(rootOf, evidenceRoot, StringComparison.Ordinal)) return true;
            try
            {
                var parent = Path.GetDirectoryName(Path.GetFullPath(evidenceRoot ?? "").TrimEnd(Path.DirectorySeparatorChar)); var lab = parent == null ? null : Path.GetDirectoryName(parent);
                if (lab == null) return false;
                var state = Path.Combine(lab, "runtime-state"); launch = Path.Combine(state, "cavalier-publication-live.lock"); transaction = Path.Combine(state, "active-transaction.lock");
                rootOf = evidenceRoot; return true;
            }
            catch (Exception) { return false; }
        }
    }
}
