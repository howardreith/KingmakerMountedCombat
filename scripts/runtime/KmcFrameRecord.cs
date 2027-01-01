using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;

// One set of numbers for the published record of recorded windows (scripts/runtime/FrameRecord.ps1). Every length of a frame is the same one: from its start to the
// start of the next on the recorder's stopwatch, for the last frame to the closing row (KmcFrameFile.Intervals). Unity's own number stands beside it under its own
// name and decides nothing. Limits are compared before anything is rounded. C# 5: Windows PowerShell compiles it together with KmcFrameFile.cs.
public sealed class KmcFrameRow
{
    public int Index, SinceFrames = -1;      // frames since the last one with a collection; -1 before the first
    public long Frame, Start, End, HeapStart, HeapChange, State, Moving, MovedMm, ResidualMm, Orders;
    public double Ms, UnityMs, EndS, SinceMs;
    public bool Collection;
    // Microseconds: the recorder itself, each measured part with what it calls, and all parts without what they call, which overlap nowhere.
    public double RecorderUs, KmcUs, MeasuredMs, UnmeasuredMs;
    public double[] PartUs, AloneUs;
}

public sealed class KmcFrameRecord
{
    public static readonly double[] Limits = { 33.3, 50, 100 };
    // A stop this soon after a collection is told as a second stop.
    public const int Soon = 4;
    public readonly string[] Parts;
    public readonly KmcFrameRow[] Rows;
    public readonly bool Known;
    public readonly double Seconds;
    public readonly long CollectionsCounted;      // what the counter rose by; two in one frame are two here and one frame
    private readonly long frequency;

    public KmcFrameRecord(KmcFrameFile file, string[] parts)
    {
        Parts = parts; frequency = file.Frequency; Known = file.Collections() != "unknown"; CollectionsCounted = file.CloseGc - file.Column("gc")[0]; Rows = new KmcFrameRow[file.Rows];
        double[] each = file.Intervals(); var collected = file.Collected(); double perUs = file.Frequency / 1e6, perMs = file.Frequency / 1e3;
        long[] start = file.Column("start"), frame = file.Column("frame"), delta = file.Column("delta_us"), heap = file.Column("heap"), own = file.Column("own"), update = file.Column("update_in"), host = file.Column("host_in");
        long[] state = file.Column("state"), moving = file.Column("moving"), moved = file.Column("moved_mm"), residual = file.Column("residual_mm"), orders = file.Column("orders");
        var inside = parts.Select(part => file.Column(part + "_in")).ToArray(); var alone = parts.Select(part => file.Column(part + "_ex")).ToArray();
        int last = -1; long lastEnd = 0;
        for (var i = 0; i < file.Rows; i++)
        {
            var final = i == file.Rows - 1; var row = new KmcFrameRow();
            row.Index = i; row.Frame = frame[i]; row.Start = start[i]; row.End = final ? file.CloseAt : start[i + 1]; row.EndS = (row.End - start[0]) / (double)file.Frequency;
            row.Ms = each[i]; row.UnityMs = delta[i] / 1000.0; row.Collection = collected[i]; row.HeapStart = heap[i]; row.HeapChange = (final ? file.CloseHeap : heap[i + 1]) - heap[i];
            if (last >= 0) { row.SinceFrames = i - last; row.SinceMs = (start[i] - lastEnd) / perMs; }
            row.State = state[i]; row.Moving = moving[i]; row.MovedMm = moved[i]; row.ResidualMm = residual[i]; row.Orders = orders[i];
            row.RecorderUs = own[i] / perUs; row.KmcUs = (update[i] - host[i]) / perUs; row.PartUs = inside.Select(part => part[i] / perUs).ToArray();
            row.AloneUs = alone.Select(part => part[i] / perUs).ToArray();
            row.MeasuredMs = (alone.Sum(part => part[i]) + own[i]) / perMs; row.UnmeasuredMs = row.Ms - row.MeasuredMs;
            // The parts without what they call lie one after another inside the frame: together they cannot be longer than it.
            // And a part with what it calls cannot be longer than all parts without what they call.
            for (var p = 0; p < parts.Length; p++) if (inside[p][i] > alone.Sum(part => part[i])) throw new ArgumentException("Frame " + row.Frame + ": " + parts[p] + " with what it calls is longer than all measured parts together.");
            if (row.UnmeasuredMs < 0) throw new ArgumentException("Frame " + row.Frame + " is " + row.Ms + " ms long, but its parts take " + row.MeasuredMs + " ms.");
            Rows[i] = row;
            if (collected[i]) { last = i; lastEnd = row.End; }
        }
        Seconds = Rows[Rows.Length - 1].EndS;
    }

    public double PartUs(KmcFrameRow row, string part) { return row.PartUs[Array.IndexOf(Parts, part)]; }
    public KmcFrameRow[] Over(double limit) { return Rows.Where(row => row.Ms > limit).ToArray(); }
    // The measured parts that took more than 100 ms of this frame by themselves, without the measured parts that they called; each of them, joined by +.
    public string LongParts(KmcFrameRow row) { return string.Join("+", Parts.Where((part, p) => row.AloneUs[p] > 100000).ToArray()); }
    public KmcFrameRow[] Collections() { return Rows.Where(row => row.Collection).ToArray(); }
    public KmcFrameRow[] SecondStops() { return Rows.Where(row => row.Ms > 100 && !row.Collection && row.SinceFrames >= 1 && row.SinceFrames <= Soon).ToArray(); }
    // Where Unity's number and the stopwatch put a frame on different sides of a limit.
    public KmcFrameRow[] Split(double limit) { return Rows.Where(row => (row.Ms > limit) != (row.UnityMs > limit)).ToArray(); }

    // The rows of this length that hold a collection or not; none where that is not known.
    public KmcFrameRow[] Within(double above, double upTo, bool collection) { return Rows.Where(row => Known && row.Ms > above && row.Ms <= upTo && row.Collection == collection).ToArray(); }
    // The median in milliseconds of one part, or of kmc, unmeasured or whole, over these rows.
    public object MedianMs(KmcFrameRow[] rows, string part)
    {
        var at = Array.IndexOf(Parts, part); if (at < 0 && part != "kmc" && part != "unmeasured" && part != "whole") throw new ArgumentException(part);
        return Median(rows.Select(row => at >= 0 ? row.PartUs[at] / 1000 : part == "kmc" ? row.KmcUs / 1000 : part == "unmeasured" ? row.UnmeasuredMs : row.Ms));
    }

    // The most of these rows whose starts lie within so many seconds.
    public int Densest(KmcFrameRow[] rows, double seconds)
    {
        var most = 0; for (int from = 0, to = 0; to < rows.Length; to++) { while ((rows[to].Start - rows[from].Start) / (double)frequency > seconds) from++; most = Math.Max(most, to - from + 1); }
        return most;
    }

    // How many of these rows belong to at least one group of three whose starts all lie within so many seconds. Nothing depends on where a count begins.
    public int Grouped(KmcFrameRow[] rows, double seconds)
    {
        var inside = new bool[rows.Length];
        for (var i = 0; i + 2 < rows.Length; i++) if ((rows[i + 2].Start - rows[i].Start) / (double)frequency <= seconds) inside[i] = inside[i + 1] = inside[i + 2] = true;
        return inside.Count(x => x);
    }

    // For each collection, how many frames after it pass before the heap reading first rises by 16 KB or more in one frame.
    // A collection after which the window ends first tells nothing of it and is left out here.
    public int[] QuietHeap()
    {
        return Collections().Select(gc => { var i = gc.Index + 1; while (i < Rows.Length && Rows[i].HeapChange < 16384) i++; return i < Rows.Length ? i - gc.Index - 1 : -1; }).Where(n => n >= 0).ToArray();
    }

    public static object Median(IEnumerable<double> values)
    {
        var sorted = values.ToArray(); if (sorted.Length == 0) return null; Array.Sort(sorted);
        return (sorted[(sorted.Length - 1) / 2] + sorted[sorted.Length / 2]) / 2;
    }

    // One line of a CSV. Numbers keep six places, which for a clock of ten million ticks a second is every digit of a length in milliseconds.
    public static string Line(object[] values) { return string.Join(",", values.Select(Text).ToArray()); }
    private static string Text(object value)
    {
        if (value == null) return ""; if (value is bool) return (bool)value ? "1" : "0";
        if (value is double || value is float || value is decimal) return Convert.ToDouble(value).ToString("0.######", System.Globalization.CultureInfo.InvariantCulture);
        var text = Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
        return text.IndexOfAny(new[] { ',', '"', '\r', '\n' }) < 0 ? text : "\"" + text.Replace("\"", "\"\"") + "\"";
    }

    // Nearest rank, as the reader of the runs has it.
    private static double Rank(double[] sorted, double share) { return sorted[Math.Max(0, (int)Math.Ceiling(share * sorted.Length) - 1)]; }

    // The numbers of one run, all from the rows above. The heap is looked at once in a frame, so what it grew is an estimate from below of what was made.
    public OrderedDictionary Numbers()
    {
        var all = new OrderedDictionary(); var sorted = Rows.Select(row => row.Ms).ToArray(); Array.Sort(sorted); var longest = Rows.First(row => row.Ms == sorted[sorted.Length - 1]); var gc = Collections();
        all["seconds"] = Seconds; all["frames"] = Rows.Length; all["median_ms"] = Median(sorted); all["p95_ms"] = Rank(sorted, .95); all["p99_ms"] = Rank(sorted, .99); all["longest_ms"] = longest.Ms; all["longest_frame"] = longest.Frame;
        foreach (var limit in Limits) { var over = Over(limit); var name = "over" + (int)limit; all[name] = over.Length; all[name + "_per_min"] = over.Length / (Seconds / 60); all[name + "_with_collection"] = Known ? (object)over.Count(row => row.Collection) : null; }
        all["from33to50"] = Over(Limits[0]).Length - Over(Limits[1]).Length;
        all["collections"] = Known ? (object)CollectionsCounted : null; all["collection_frames"] = Known ? (object)gc.Length : null; all["collection_frame_ms_median"] = Median(gc.Select(row => row.Ms)); all["second_stops"] = Known ? (object)SecondStops().Length : null;
        // From the end of one frame with a collection to the end of the next; the heap from the first look after one to the last look before the next.
        var between = gc.Skip(1).Select((row, i) => new { Seconds = row.EndS - gc[i].EndS, Mb = (row.HeapStart - gc[i].HeapStart - gc[i].HeapChange) / 1048576.0 }).ToArray();
        all["seconds_between_median"] = Median(between.Select(x => x.Seconds)); all["heap_before_collection_mb_median"] = Median(gc.Select(row => row.HeapStart / 1048576.0));
        all["heap_grown_between_mb_median"] = Median(between.Select(x => x.Mb)); all["heap_growth_mb_per_s_median"] = Median(between.Select(x => x.Mb / x.Seconds));
        all["heap_growth_kb_per_frame_mean"] = Rows.Where(row => row.HeapChange > 0).Sum(row => (double)row.HeapChange) / 1024 / Rows.Length;
        var quiet = QuietHeap(); all["quiet_heap_frames_least"] = quiet.Length == 0 ? null : (object)quiet.Min(); all["quiet_heap_frames_most"] = quiet.Length == 0 ? null : (object)quiet.Max(); all["quiet_heap_end_not_seen"] = gc.Length - quiet.Length;
        all["kmc_us_mean"] = Rows.Average(row => row.KmcUs); all["kmc_us_median"] = Median(Rows.Select(row => row.KmcUs)); all["recorder_us_mean"] = Rows.Average(row => row.RecorderUs);
        for (var p = 0; p < Parts.Length; p++) { var part = p; all[Parts[p] + "_us_mean"] = Rows.Average(row => row.PartUs[part]); all[Parts[p] + "_us_median"] = Median(Rows.Select(row => row.PartUs[part])); }
        return all;
    }
}
