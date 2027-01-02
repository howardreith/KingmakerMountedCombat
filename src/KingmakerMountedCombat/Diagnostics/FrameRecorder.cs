using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Harmony12;
using KingmakerMountedCombat.Integration;

namespace KingmakerMountedCombat.Diagnostics
{
    // What the recorder asks of the running game, once at the start of each update. Offline tests bring their own.
    internal interface IFrameWorld
    {
        int Frame { get; }
        float Delta { get; }
        // FrameRecorder.State*, as bits.
        int State { get; }
        int Units { get; }
        void Where(int unit, out float x, out float z);
        // How far the rider is from their mount in the plane, or a negative number when nobody rides.
        float Residual { get; }
    }

    // Measures the frames of one window of a native plan run (step record; lab only). Nothing of it exists before the step: its own Harmony hooks on
    // Mounted Combat's methods are added by the step and removed by it, so an ordinary game has neither a check nor an allocation for it.
    // A frame starts where CompositionRoot.Update is entered. Row N holds what happens from there to the next entry: the rest of that update, the late
    // updates, the drawing and the wait. The entry that ends the window is the closing row. Every number goes to a buffer made before the window
    // and is written to one file after it. No collection is forced.
    internal sealed class FrameRecorder : IDisposable
    {
        internal const int Bound = 40000, Deep = 32;
        internal const int StatePaused = 1, StateCombat = 2, StateLoading = 4, StateUnfocused = 8, StateTurns = 16, StateMounted = 32, StateScaled = 64, StateOtherMode = 128, StateModWindow = 256;
        internal const string EvidenceFileName = "cavalier-frames.csv";
        internal const string EvidenceKind = "cavalier-frames";
        private const string HarmonyId = "kmc.diagnostics.frame-recorder";
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        internal struct Span { internal long Start; internal int Depth; }

        // The measured methods, by the name of their columns. Each has more than 20 bytes of IL on both sides of the comparison: a shorter one could already be
        // compiled into its caller. The first is the frame itself; host is the plan engine, with custody and trace inside it.
        internal static readonly string[] Names = { "update", "host", "custody", "trace", "controls", "shield", "companions", "feats", "cavalier", "stockCheck", "stockScan",
            "persistence", "pairs", "turn", "observer", "saddles", "riderSync", "riderPose", "hookMove", "hookAnimation", "hookPointer", "hookEngagement" };

        internal static MethodInfo[] Targets()
        {
            var patches = typeof(MountedPatchController).GetNestedType("PatchMethods", BindingFlags.NonPublic) ?? throw new MissingMemberException("PatchMethods");
            MethodInfo One(Type type, string name, int parameters)
            {
                var found = type.GetMethods(Any).Where(method => method.Name == name && method.GetParameters().Length == parameters).ToArray();
                if (found.Length != 1 || found[0].GetMethodBody().GetILAsByteArray().Length <= 20) throw new MissingMethodException(type.FullName, name);
                return found[0];
            }
            return new[]
            {
                One(typeof(CompositionRoot), "Update", 1), One(typeof(RuntimeAutomationHost), "Update", 1), One(typeof(RuntimeAutomationHost), "PlanLive", 0), One(typeof(CavalierPlanTrace), "Flush", 0),
                One(typeof(NativeMountedControlService), "Update", 0), One(typeof(MountedShieldService), "Update", 1), One(typeof(HorseCompanionBlueprintService), "Update", 0),
                One(typeof(HorseCompanionBlueprintService), "RefreshMountedArcheryPublicationReported", 0), One(typeof(CavalierClassService), "Update", 0),
                One(typeof(CavalierStockCompanions), "Unchanged", 3), One(typeof(CavalierStockCompanions), "Read", 3), One(typeof(MountedPersistenceService), "Update", 0),
                One(typeof(MountedWorldService), "UpdatePairs", 0), One(typeof(UnifiedMountedTurnCoordinator), "Update", 0), One(typeof(MountedExplorationObserver), "Update", 0),
                One(typeof(MountSaddleService), "Update", 0), One(typeof(RiderMovementAgent), "Synchronize", 1), One(typeof(MountedRiderPoseAdapter), "LateUpdate", 0),
                One(patches, "NativeMovementUpdatePrefix", 0), One(patches, "AnimationTickPrefix", 1), One(patches, "PointerTickPostfix", 0), One(patches, "EngagementTickPostfix", 1)
            };
        }

        private static FrameRecorder current;
        // The code of a method that is running while its hooks change must outlive that call: two of the measured methods are on the stack then.
        private static readonly List<object> kept = new List<object>();
        private readonly HarmonyInstance harmony = HarmonyInstance.Create(HarmonyId);
        private readonly MethodInfo[] targets;
        private readonly IFrameWorld world;
        private readonly int thread = Thread.CurrentThread.ManagedThreadId;
        private readonly long[] at = new long[Bound + 1], heap = new long[Bound + 1];
        private readonly int[] frame = new int[Bound + 1], gc = new int[Bound + 1], delta = new int[Bound + 1], state = new int[Bound + 1], own = new int[Bound + 1],
            moved = new int[Bound + 1], residual = new int[Bound + 1], orders = new int[Bound + 1];
        private readonly byte[] moving = new byte[Bound + 1];
        private readonly int[][] inclusive, exclusive;
        private readonly ushort[][] calls;
        private readonly long[] inner = new long[Deep];
        private readonly float[] x, z;
        private readonly double[] distance;
        private readonly long[] still;
        private long before;
        private int row = -1, depth;
        private long length;
        private bool armed;

        internal bool Recording { get; private set; }
        internal bool Complete { get; private set; }
        // Why the window cannot be used, or nothing. It is never cut short quietly.
        internal string Fault { get; private set; }
        internal int Count { get; private set; }
        internal int Orders;
        internal double PairTicks { get; private set; }
        internal bool Released { get; private set; }
        internal double Distance(int unit) => distance[unit];
        // The longest time in seconds that this unit stood still.
        internal double LongestStill(int unit) => still[unit * 2 + 1] / (double)Stopwatch.Frequency;

        internal FrameRecorder(IFrameWorld world)
        {
            if (current != null) throw new InvalidOperationException("A frame recorder is already installed");
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            targets = Targets();
            if (targets.Length != Names.Length) throw new InvalidOperationException("The measured methods and their names differ");
            inclusive = Names.Select(_ => new int[Bound + 1]).ToArray();
            exclusive = Names.Select(_ => new int[Bound + 1]).ToArray();
            calls = Names.Select(_ => new ushort[Bound + 1]).ToArray();
            x = new float[world.Units]; z = new float[world.Units]; distance = new double[world.Units]; still = new long[world.Units * 2];
            Calibrate();
            current = this;
            try
            {
                var begin = Hook(nameof(Begin));
                for (var index = 0; index < targets.Length; index++)
                    kept.Add(harmony.Patch(targets[index], index == 0 ? Hook(nameof(BeginFrame)) : begin, Hook("End" + index.ToString("00", CultureInfo.InvariantCulture))));
            }
            catch { Dispose(); throw; }
        }

        private static HarmonyMethod Hook(string name) => new HarmonyMethod(typeof(FrameRecorder).GetMethod(name, Any) ?? throw new MissingMethodException(name));

        // What one measured call costs the recorder itself, on the spare last row. Told, never subtracted.
        private void Calibrate()
        {
            const int rounds = 20000;
            row = Bound; Recording = true;
            var started = Stopwatch.GetTimestamp();
            for (var i = 0; i < rounds; i++) { Enter(out var span); Leave(1, span); }
            PairTicks = (Stopwatch.GetTimestamp() - started) / (double)rounds;
            Recording = false; row = -1; depth = 0;
            inclusive[1][Bound] = exclusive[1][Bound] = 0; calls[1][Bound] = 0;
        }

        // The window begins with the next frame and lasts at least this long.
        internal void Arm(double seconds)
        {
            if (armed || seconds <= 0) throw new InvalidOperationException("The recording window was already asked for, or is empty");
            armed = true;
            length = (long)(seconds * Stopwatch.Frequency);
        }

        private void Mark()
        {
            if (!armed || Complete || Fault != null) return;
            if (Thread.CurrentThread.ManagedThreadId != thread) { Fault = "a frame began on another thread"; Recording = false; return; }
            var now = Stopwatch.GetTimestamp();
            var collections = GC.CollectionCount(0);
            var next = row + 1;
            // What is known only now belongs to the frame that ends here: its length on the game's own clock, the orders given in it and the way walked in it.
            if (next > 0)
            {
                if (depth != 0) { Fault = "a measured call did not end in its frame"; Recording = false; return; }
                delta[row] = (int)(world.Delta * 1000000f); orders[row] = Orders; Motion(row, now - before);
            }
            else for (var i = 0; i < x.Length; i++) world.Where(i, out x[i], out z[i]);
            before = now;
            var last = next > 0 && now - at[0] >= length;
            if (next == Bound && !last) { Fault = "more than " + Bound + " frames"; Recording = false; return; }
            row = next; depth = 0;
            at[row] = now; gc[row] = collections; heap[row] = GC.GetTotalMemory(false); frame[row] = world.Frame; state[row] = world.State;
            if (last) { Recording = false; Complete = true; Count = row; return; }
            Recording = true;
            own[row] = (int)(Stopwatch.GetTimestamp() - now);
        }

        private void Motion(int into, long lasted)
        {
            double sum = 0; var walking = 0;
            for (var i = 0; i < x.Length; i++)
            {
                world.Where(i, out var nowX, out var nowZ);
                double dx = nowX - x[i], dz = nowZ - z[i], step = Math.Sqrt(dx * dx + dz * dz);
                x[i] = nowX; z[i] = nowZ;
                distance[i] += step; sum += step;
                if (step > .001) { walking++; still[i * 2] = 0; }
                else if ((still[i * 2] += lasted) > still[i * 2 + 1]) still[i * 2 + 1] = still[i * 2];
            }
            moved[into] = (int)Math.Round(sum * 1000); moving[into] = (byte)walking;
            var off = world.Residual;
            residual[into] = off < 0f ? -1 : (int)Math.Round(off * 1000f);
        }

        private void Enter(out Span span)
        {
            span = new Span { Depth = -1 };
            if (!Recording || Thread.CurrentThread.ManagedThreadId != thread) return;
            if (depth >= Deep) { Fault = "measured calls stand too deep"; Recording = false; return; }
            span.Depth = depth; inner[depth] = 0; depth++;
            span.Start = Stopwatch.GetTimestamp();
        }

        // Inclusive counts the measured calls inside this one, exclusive does not. A call that threw has no end: its time would be told as the outer one's own.
        private void Leave(int index, Span span)
        {
            if (!Recording || span.Start == 0 || span.Depth < 0) return;
            if (span.Depth != depth - 1) { Fault = "a measured call inside " + Names[index] + " did not end"; Recording = false; return; }
            var spent = Stopwatch.GetTimestamp() - span.Start;
            depth = span.Depth;
            if (depth > 0) inner[depth - 1] += spent;
            inclusive[index][row] += (int)spent; exclusive[index][row] += (int)(spent - inner[span.Depth]);
            if (calls[index][row] == ushort.MaxValue) { Fault = Names[index] + " was called too often in one frame"; Recording = false; return; }
            calls[index][row]++;
        }

        private static void BeginFrame(out Span __state) { __state = default(Span); var recorder = current; if (recorder == null) return; recorder.Mark(); recorder.Enter(out __state); }
        private static void Begin(out Span __state) { __state = default(Span); current?.Enter(out __state); }
        private static void End00(Span __state) => current?.Leave(0, __state);
        private static void End01(Span __state) => current?.Leave(1, __state);
        private static void End02(Span __state) => current?.Leave(2, __state);
        private static void End03(Span __state) => current?.Leave(3, __state);
        private static void End04(Span __state) => current?.Leave(4, __state);
        private static void End05(Span __state) => current?.Leave(5, __state);
        private static void End06(Span __state) => current?.Leave(6, __state);
        private static void End07(Span __state) => current?.Leave(7, __state);
        private static void End08(Span __state) => current?.Leave(8, __state);
        private static void End09(Span __state) => current?.Leave(9, __state);
        private static void End10(Span __state) => current?.Leave(10, __state);
        private static void End11(Span __state) => current?.Leave(11, __state);
        private static void End12(Span __state) => current?.Leave(12, __state);
        private static void End13(Span __state) => current?.Leave(13, __state);
        private static void End14(Span __state) => current?.Leave(14, __state);
        private static void End15(Span __state) => current?.Leave(15, __state);
        private static void End16(Span __state) => current?.Leave(16, __state);
        private static void End17(Span __state) => current?.Leave(17, __state);
        private static void End18(Span __state) => current?.Leave(18, __state);
        private static void End19(Span __state) => current?.Leave(19, __state);
        private static void End20(Span __state) => current?.Leave(20, __state);
        private static void End21(Span __state) => current?.Leave(21, __state);

        internal static string Columns => "row,frame,start,delta_us,gc,heap,state,moving,moved_mm,residual_mm,orders,own," + string.Join(",", Names.Select(name => name + "_n," + name + "_in," + name + "_ex").ToArray());

        // Once, after the window, to a file that does not exist yet. The first line names the run it belongs to, the last one says that the file is whole.
        internal void Write(string path, IEnumerable<KeyValuePair<string, string>> identity)
        {
            if (!Complete || Fault != null) throw new InvalidOperationException("The recording window is not whole: " + (Fault ?? "it has not ended"));
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)) { NewLine = "\n" })
            {
                writer.WriteLine("# kmc-frames 1 " + string.Join(" ", identity.Select(item => item.Key + "=" + item.Value)
                    .Concat(new[] { "frequency=" + Stopwatch.Frequency.ToString(CultureInfo.InvariantCulture), "rows=" + Count.ToString(CultureInfo.InvariantCulture) }).ToArray()));
                writer.WriteLine(Columns);
                var line = new StringBuilder(1024);
                for (var i = 0; i < Count; i++)
                {
                    line.Length = 0;
                    foreach (var value in new long[] { i, frame[i], at[i], delta[i], gc[i], heap[i], state[i], moving[i], moved[i], residual[i], orders[i], own[i] }) Add(line, value);
                    for (var span = 0; span < Names.Length; span++) { Add(line, calls[span][i]); Add(line, inclusive[span][i]); Add(line, exclusive[span][i]); }
                    writer.WriteLine(line.ToString());
                }
                writer.WriteLine("close," + string.Join(",", new long[] { frame[Count], at[Count], gc[Count], heap[Count], Count }.Select(value => value.ToString(CultureInfo.InvariantCulture)).ToArray()));
            }
        }

        private static void Add(StringBuilder line, long value)
        {
            if (line.Length != 0) line.Append(',');
            line.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        public void Dispose()
        {
            if (!ReferenceEquals(current, this)) return;
            Recording = false;
            current = null;
            harmony.UnpatchAll(HarmonyId);
            // Harmony answers only for a method that somebody has patched.
            Released = !harmony.GetPatchedMethods().Where(method => targets.Contains(method)).ToArray().Any(method => harmony.GetPatchInfo(method).Owners.Contains(HarmonyId));
        }
    }
}
