using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

// Reads the frame file of one recorded window (Diagnostics/FrameRecorder.cs) and refuses everything that is not whole. C# 5: Windows PowerShell compiles it.
public sealed class KmcFrameFile
{
    public readonly Dictionary<string, string> Identity = new Dictionary<string, string>(StringComparer.Ordinal);
    public string[] Columns;
    public long[][] Data;
    public int Rows;
    public long CloseFrame, CloseAt, CloseGc, CloseHeap, Frequency;

    public long[] Column(string name)
    {
        var index = Array.IndexOf(Columns, name);
        if (index < 0) throw new InvalidDataException("The frame file has no column " + name + ".");
        return Data[index];
    }

    private static long Number(string text, string where)
    {
        long value;
        if (!long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value) || value.ToString(CultureInfo.InvariantCulture) != text)
            throw new InvalidDataException("The frame file holds no whole number at " + where + ".");
        return value;
    }

    public static KmcFrameFile Read(string path, string columns, int bound)
    {
        var text = File.ReadAllText(path);
        if (!text.EndsWith("\n", StringComparison.Ordinal) || text.IndexOf('\r') >= 0) throw new InvalidDataException("The frame file is cut off or was changed.");
        var lines = text.Substring(0, text.Length - 1).Split('\n');
        var file = new KmcFrameFile();
        var head = lines[0].Split(' ');
        if (lines.Length < 4 || head.Length < 4 || head[0] != "#" || head[1] != "kmc-frames" || head[2] != "1") throw new InvalidDataException("This is no frame file of version 1.");
        for (var i = 3; i < head.Length; i++)
        {
            var cut = head[i].IndexOf('=');
            if (cut <= 0 || file.Identity.ContainsKey(head[i].Substring(0, cut))) throw new InvalidDataException("The frame file's first line is malformed.");
            file.Identity.Add(head[i].Substring(0, cut), head[i].Substring(cut + 1));
        }
        if (lines[1] != columns) throw new InvalidDataException("The frame file has other columns.");
        file.Columns = columns.Split(',');
        file.Rows = lines.Length - 3;
        string rows, frequency;
        if (!file.Identity.TryGetValue("rows", out rows) || !file.Identity.TryGetValue("frequency", out frequency) || Number(rows, "rows") != file.Rows) throw new InvalidDataException("The frame file does not hold the rows it names.");
        file.Frequency = Number(frequency, "frequency");
        if (file.Frequency < 1000000 || file.Rows > bound) throw new InvalidDataException("The clock is too coarse, or the recording overflowed.");
        file.Data = new long[file.Columns.Length][];
        for (var c = 0; c < file.Data.Length; c++) file.Data[c] = new long[file.Rows];
        for (var r = 0; r < file.Rows; r++)
        {
            var cells = lines[r + 2].Split(',');
            if (cells.Length != file.Columns.Length) throw new InvalidDataException("Row " + r + " of the frame file is not whole.");
            for (var c = 0; c < cells.Length; c++) file.Data[c][r] = Number(cells[c], "row " + r + ", " + file.Columns[c]);
            if (file.Data[0][r] != r) throw new InvalidDataException("Row " + r + " of the frame file is dropped, repeated or out of order.");
        }
        var close = lines[lines.Length - 1].Split(',');
        if (close.Length != 6 || close[0] != "close" || Number(close[5], "close") != file.Rows) throw new InvalidDataException("The frame file has no closing row.");
        file.CloseFrame = Number(close[1], "close"); file.CloseAt = Number(close[2], "close"); file.CloseGc = Number(close[3], "close"); file.CloseHeap = Number(close[4], "close");
        long[] frame = file.Column("frame"), start = file.Column("start"), gc = file.Column("gc"), heap = file.Column("heap"), delta = file.Column("delta_us"), own = file.Column("own");
        double told = 0;
        for (var r = 0; r < file.Rows; r++)
        {
            var last = r == file.Rows - 1;
            if ((last ? file.CloseFrame : frame[r + 1]) != frame[r] + 1) throw new InvalidDataException("A frame is dropped or repeated after frame " + frame[r] + ".");
            var next = last ? file.CloseAt : start[r + 1];
            if (start[r] <= 0 || next <= start[r]) throw new InvalidDataException("The clock stands or runs back at frame " + frame[r] + ".");
            if ((last ? file.CloseGc : gc[r + 1]) < gc[r] || heap[r] <= 0) throw new InvalidDataException("The memory counters are impossible at frame " + frame[r] + ".");
            if (own[r] < 0 || own[r] > next - start[r]) throw new InvalidDataException("The recorder's own time is impossible at frame " + frame[r] + ".");
            if (delta[r] < 0) throw new InvalidDataException("The game's clock runs back at frame " + frame[r] + ".");
            told += delta[r];
        }
        // The game's own clock tells the same time for the whole window, the last frame included.
        var taken = (file.CloseAt - start[0]) * 1000000.0 / file.Frequency;
        if (Math.Abs(told - taken) > 100000 + taken * .02) throw new InvalidDataException("The game's clock and the recorder's differ: " + (long)(told / 1000) + " and " + (long)(taken / 1000) + " ms.");
        for (var c = 0; c < file.Columns.Length; c++)
        {
            if (!file.Columns[c].EndsWith("_n", StringComparison.Ordinal)) continue;
            var name = file.Columns[c].Substring(0, file.Columns[c].Length - 2); long[] calls = file.Data[c], whole = file.Column(name + "_in"), alone = file.Column(name + "_ex");
            for (var r = 0; r < file.Rows; r++)
                if (calls[r] < 0 || calls[r] > ushort.MaxValue || alone[r] < 0 || whole[r] < alone[r] || calls[r] == 0 && whole[r] != 0 || whole[r] > (r == file.Rows - 1 ? file.CloseAt : start[r + 1]) - start[r])
                    throw new InvalidDataException("The time of " + name + " is impossible at frame " + frame[r] + ".");
        }
        // These run inside the update itself, one after another, so their time is none of its own.
        long[] update = file.Column("update_in"), alone0 = file.Column("update_ex");
        var inside = new[] { file.Column("host_in"), file.Column("companions_in"), file.Column("cavalier_in"), file.Column("persistence_in"), file.Column("controls_in"), file.Column("saddles_in"), file.Column("pairs_in"), file.Column("observer_in"), file.Column("turn_in"), file.Column("shield_in") };
        long[] host = file.Column("host_in"), hostAlone = file.Column("host_ex"), custody = file.Column("custody_in"), trace = file.Column("trace_in");
        for (var r = 0; r < file.Rows; r++)
        {
            long sum = 0; foreach (var part in inside) sum += part[r];
            if (sum > update[r] - alone0[r]) throw new InvalidDataException("The parts of the update are told to have taken longer than it left for them at frame " + frame[r] + ".");
            if (own[r] + update[r] > (r == file.Rows - 1 ? file.CloseAt : start[r + 1]) - start[r]) throw new InvalidDataException("The recorder and the update are told to have taken longer than the frame " + frame[r] + ".");
            if (custody[r] + trace[r] > host[r] - hostAlone[r]) throw new InvalidDataException("The parts of the plan engine are told to have taken longer than it left for them at frame " + frame[r] + ".");
        }
        return file;
    }

    // The first frame whose count of orders is not the number of the told orders given up to it, or nothing.
    public string OrderFault(long[] given)
    {
        var frame = Column("frame"); var orders = Column("orders"); var known = 0;
        for (var i = 1; i < given.Length; i++) if (given[i] <= given[i - 1]) return "an order at frame " + given[i] + " told after a later one";
        for (var r = 0; r < Rows; r++) { while (known < given.Length && given[known] <= frame[r]) known++; if (orders[r] != known) return "frame " + frame[r] + " with " + orders[r] + " orders, not " + known; }
        return null;
    }

    // The first frame in which more walked than there are, somebody walked no way, or a way was covered by nobody; or nothing.
    public string MotionFault(int party)
    {
        var frame = Column("frame"); var moving = Column("moving"); var moved = Column("moved_mm");
        for (var r = 0; r < Rows; r++) if (moving[r] < 0 || moving[r] > party || moved[r] < moving[r] || moving[r] == 0 && moved[r] > party) return "frame " + frame[r] + ": " + moving[r] + " walking, " + moved[r] + " mm";
        return null;
    }

    // Start to start: the work of frame N stands in the interval from N to N+1.
    public double[] Intervals()
    {
        var start = Column("start"); var all = new double[Rows];
        for (var r = 0; r < Rows; r++) all[r] = ((r == Rows - 1 ? CloseAt : start[r + 1]) - start[r]) * 1000.0 / Frequency;
        return all;
    }

    // counted: collections were seen. none: the counter never moved and the heap never shrank. unknown: the heap shrank and the counter did not move, so it does not count here.
    public string Collections()
    {
        var gc = Column("gc"); var heap = Column("heap");
        if (CloseGc != gc[0]) return "counted";
        for (var r = 0; r < Rows; r++) if (heap[r] - (r == Rows - 1 ? CloseHeap : heap[r + 1]) > 0) return "unknown";
        return "none";
    }

    public bool[] Collected()
    {
        var gc = Column("gc"); var all = new bool[Rows];
        for (var r = 0; r < Rows; r++) all[r] = (r == Rows - 1 ? CloseGc : gc[r + 1]) != gc[r];
        return all;
    }

    public long Sum(string name) { long sum = 0; foreach (var value in Column(name)) sum += value; return sum; }
    public int Without(string name) { var count = 0; foreach (var value in Column(name)) if (value == 0) count++; return count; }
    public int WithState(long bits) { var count = 0; foreach (var value in Column("state")) if ((value & bits) != 0) count++; return count; }

    // The seconds in which each of so many stood still, added up.
    public double Standing(int party)
    {
        var moving = Column("moving"); var each = Intervals(); double sum = 0;
        for (var r = 0; r < Rows; r++) sum += (party - moving[r]) * each[r];
        return sum / 1000;
    }

    // The share of frames in which at least this many walked, and the longest time in seconds without one of them.
    public double[] Walking(int least)
    {
        var moving = Column("moving"); var each = Intervals(); double walked = 0, all = 0, still = 0, longest = 0;
        for (var r = 0; r < Rows; r++)
        {
            all += each[r];
            if (moving[r] >= least) { walked += each[r]; still = 0; } else { still += each[r]; if (still > longest) longest = still; }
        }
        return new[] { walked / all, longest / 1000 };
    }
}
