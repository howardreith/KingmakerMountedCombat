// Optimal-parse DEFLATE (RFC 1951) in a zlib wrapper (RFC 1950) for the embedded images: a shortest-path choice of literals and matches
// under the block's own Huffman costs, iterated, with entropy-driven block splitting. Ordinary output that every inflater reads.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

public static class OptimalDeflate
{
    const int Window = 32768, Max = 258;
    static readonly int[] LenSym = new int[259], LenExtra = new int[259], LenBase = new int[259];
    static readonly byte[] DistSymbol = new byte[Window + 1]; static readonly int[] DistExtra = new int[30], DistBase = new int[30];
    static OptimalDeflate()
    {
        int[] lb = { 3,4,5,6,7,8,9,10,11,13,15,17,19,23,27,31,35,43,51,59,67,83,99,115,131,163,195,227,258 }, le = { 0,0,0,0,0,0,0,0,1,1,1,1,2,2,2,2,3,3,3,3,4,4,4,4,5,5,5,5,0 };
        for (int s = 0; s < 29; s++) for (int l = lb[s]; l < (s == 28 ? 259 : lb[s + 1]); l++) { LenSym[l] = 257 + s; LenExtra[l] = le[s]; LenBase[l] = lb[s]; }
        int at = 1; for (int s = 0; s < 30; s++) { DistExtra[s] = s < 4 ? 0 : s / 2 - 1; DistBase[s] = at; for (int k = 0; k < 1 << DistExtra[s]; k++, at++) if (at <= Window) DistSymbol[at] = (byte)s; }
    }

    sealed class Parse { public List<ushort> Len = new List<ushort>(); public List<ushort> Dist = new List<ushort>(); public int[] Lit = new int[288], Dst = new int[30]; }
    sealed class Block { public int From, To; public Parse Best; public long Bits; }
    static byte[] d; static int[] first; static ushort[] mLen, mDist;

    // For each position, every match length that a farther match makes longer, with its nearest distance.
    static void Matches(int chain)
    {
        int n = d.Length; first = new int[n + 1]; var len = new List<ushort>(n * 2); var dst = new List<ushort>(n * 2);
        var head = new int[1 << 16]; for (int i = 0; i < head.Length; i++) head[i] = -1; var prev = new int[n];
        for (int i = 0; i < n; i++)
        {
            first[i] = len.Count;
            if (i + 2 >= n) continue;
            int h = ((d[i] << 10) ^ (d[i + 1] << 5) ^ d[i + 2] ^ (d[i] << 3)) & 0xFFFF, best = 2, limit = Math.Min(Max, n - i), c = chain;
            for (int p = head[h]; p >= 0 && i - p <= Window && c-- > 0; p = prev[p])
            {
                if (best < limit && d[p + best] != d[i + best]) continue;
                int l = 0; while (l < limit && d[p + l] == d[i + l]) l++;
                if (l > best) { best = l; len.Add((ushort)l); dst.Add((ushort)(i - p - 1)); if (l == limit) break; }
            }
            prev[i] = head[h]; head[h] = i;
        }
        first[n] = len.Count; mLen = len.ToArray(); mDist = dst.ToArray();
    }

    static double[] Costs(int[] count, double floor)
    {
        double sum = count.Sum(x => (double)x); var c = new double[count.Length];
        for (int i = 0; i < c.Length; i++) c[i] = count[i] == 0 ? floor : Math.Max(1, Math.Log(sum / count[i], 2));
        return c;
    }

    static Parse Best(int a, int b, double[] lit, double[] dist)
    {
        int n = b - a; var cost = new float[n + 1]; var len = new ushort[n + 1]; var dis = new ushort[n + 1];
        for (int i = 1; i <= n; i++) cost[i] = float.MaxValue;
        var lc = new float[259]; for (int l = 3; l <= 258; l++) lc[l] = (float)(lit[LenSym[l]] + LenExtra[l]);
        var dc = new float[30]; for (int s = 0; s < 30; s++) dc[s] = (float)(dist[s] + DistExtra[s]);
        for (int i = 0; i < n; i++)
        {
            float at = cost[i], t = at + (float)lit[d[a + i]];
            if (t < cost[i + 1]) { cost[i + 1] = t; len[i + 1] = 1; }
            int l = 3, room = n - i;
            for (int m = first[a + i]; m < first[a + i + 1]; m++)
            {
                int top = Math.Min(mLen[m], room); float w = at + dc[DistSymbol[mDist[m] + 1]];
                for (; l <= top; l++) { float v = w + lc[l]; if (v < cost[i + l]) { cost[i + l] = v; len[i + l] = (ushort)l; dis[i + l] = mDist[m]; } }
            }
        }
        var p = new Parse(); for (int i = n; i > 0; i -= len[i]) { p.Len.Add(len[i]); p.Dist.Add(dis[i]); }
        p.Len.Reverse(); p.Dist.Reverse(); Count(p, a); return p;
    }
    static void Count(Parse p, int a)
    {
        p.Lit = new int[288]; p.Dst = new int[30]; int at = a;
        for (int i = 0; i < p.Len.Count; i++) { int l = p.Len[i]; if (l == 1) p.Lit[d[at]]++; else { p.Lit[LenSym[l]]++; p.Dst[DistSymbol[p.Dist[i] + 1]]++; } at += l; }
        p.Lit[256] = 1;
    }

    // Length-limited Huffman code lengths (package-merge).
    static int[] Lengths(int[] count, int limit)
    {
        var used = Enumerable.Range(0, count.Length).Where(i => count[i] > 0).OrderBy(i => count[i]).ThenBy(i => i).ToArray(); var r = new int[count.Length];
        if (used.Length == 0) return r; if (used.Length == 1) { r[used[0]] = 1; return r; }
        var leaves = used.Select(i => new KeyValuePair<long, int[]>(count[i], new[] { i })).ToList(); var level = leaves;
        for (int k = 1; k < limit; k++)
        {
            var packs = new List<KeyValuePair<long, int[]>>(); for (int i = 0; i + 1 < level.Count; i += 2) packs.Add(new KeyValuePair<long, int[]>(level[i].Key + level[i + 1].Key, level[i].Value.Concat(level[i + 1].Value).ToArray()));
            var next = new List<KeyValuePair<long, int[]>>(); int x = 0, y = 0;
            while (x < leaves.Count || y < packs.Count) next.Add(y >= packs.Count || x < leaves.Count && leaves[x].Key <= packs[y].Key ? leaves[x++] : packs[y++]);
            level = next;
        }
        foreach (var item in level.Take(2 * used.Length - 2)) foreach (int s in item.Value) r[s]++;
        return r;
    }

    sealed class Header { public List<int[]> Codes = new List<int[]>(); public int[] Cl; public int Hlit, Hdist, Hclen; public long Bits; }
    static readonly int[] Order = { 16,17,18,0,8,7,9,6,10,5,11,4,12,3,13,2,14,1,15 };
    static Header Tree(int[] lit, int[] dst)
    {
        Header best = null;
        for (int mode = 0; mode < 8; mode++)
        {
            var h = new Header { Hlit = 286, Hdist = 30 }; while (h.Hlit > 257 && lit[h.Hlit - 1] == 0) h.Hlit--; while (h.Hdist > 1 && dst[h.Hdist - 1] == 0) h.Hdist--;
            var all = lit.Take(h.Hlit).Concat(dst.Take(h.Hdist)).ToArray();
            for (int i = 0; i < all.Length;)
            {
                int v = all[i], run = 1; while (i + run < all.Length && all[i + run] == v) run++;
                i += run;
                if (v == 0) { while (run >= 11 && (mode & 1) == 0) { int t = Math.Min(run, 138); h.Codes.Add(new[] { 18, t - 11, 7 }); run -= t; } while (run >= 3 && (mode & 2) == 0) { int t = Math.Min(run, 10); h.Codes.Add(new[] { 17, t - 3, 3 }); run -= t; } }
                else if (run >= 4 && (mode & 4) == 0) { h.Codes.Add(new[] { v, 0, 0 }); run--; while (run >= 3) { int t = Math.Min(run, 6); if (run - t == 1 || run - t == 2) { if (run >= 6) t = Math.Max(3, run - 3 < 3 ? t : Math.Min(6, run - 3)); } h.Codes.Add(new[] { 16, t - 3, 2 }); run -= t; } }
                while (run-- > 0) h.Codes.Add(new[] { v, 0, 0 });
            }
            var c = new int[19]; foreach (var x in h.Codes) c[x[0]]++;
            h.Cl = Lengths(c, 7); h.Hclen = 19; while (h.Hclen > 4 && h.Cl[Order[h.Hclen - 1]] == 0) h.Hclen--;
            h.Bits = 14 + 3 * h.Hclen + h.Codes.Sum(x => (long)h.Cl[x[0]] + x[2]);
            if (best == null || h.Bits < best.Bits) best = h;
        }
        return best;
    }
    static void Codes(Parse p, out int[] lit, out int[] dst) { lit = Lengths(p.Lit, 15); dst = Lengths(p.Dst, 15); if (dst.All(x => x == 0)) dst[0] = 1; }
    static long Size(Parse p)
    {
        int[] lit, dst; Codes(p, out lit, out dst); long b = 3 + Tree(lit, dst).Bits;
        for (int i = 0; i < 286; i++) b += (long)p.Lit[i] * lit[i]; for (int s = 0; s < 29; s++) { int l = s == 28 ? 258 : 0; if (l == 0) for (l = 3; LenSym[l] != 257 + s; l++) { } b += (long)p.Lit[257 + s] * LenExtra[l]; }
        for (int s = 0; s < 30; s++) b += (long)p.Dst[s] * (dst[s] + DistExtra[s]);
        return b;
    }

    static void Improve(Block k, Parse start, int rounds)
    {
        var p = start; var random = new Random(1); k.Best = null; k.Bits = long.MaxValue; int stale = 0; double[] lit = null, dst = null;
        for (int r = 0; r < rounds; r++)
        {
            var l = Costs(p.Lit, 14); var s = Costs(p.Dst, 14);
            if (lit != null && r > 4) { for (int i = 0; i < l.Length; i++) l[i] = (l[i] + lit[i]) / 2; for (int i = 0; i < s.Length; i++) s[i] = (s[i] + dst[i]) / 2; }
            lit = l; dst = s; p = Best(k.From, k.To, lit, dst); long bits = Size(p);
            if (bits < k.Bits) { k.Bits = bits; k.Best = p; stale = 0; }
            else if (++stale > 5) break;
        }
    }

    // Entropy estimate of symbols [x, y) of a parse, with its table.
    static long Part(Parse p, int[] pos, int x, int y)
    {
        var q = new Parse { Len = p.Len.GetRange(x, y - x), Dist = p.Dist.GetRange(x, y - x) }; Count(q, pos[x]); return Size(q);
    }
    static void Split(Parse p, int[] pos, int x, int y, long whole, List<int> cuts)
    {
        if (y - x < 600) return; int lo = x + 200, hi = y - 200, at = -1; long best = long.MaxValue;
        while (hi - lo > 8)
        {
            var tries = Enumerable.Range(1, 12).Select(i => lo + (int)((long)(hi - lo) * i / 13)).Distinct().ToArray(); var v = new long[tries.Length];
            Parallel.For(0, tries.Length, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => { v[i] = Part(p, pos, x, tries[i]) + Part(p, pos, tries[i], y); });
            int b = Array.IndexOf(v, v.Min()); if (v[b] >= best) break; best = v[b]; at = tries[b];
            lo = b == 0 ? lo : tries[b - 1]; hi = b == tries.Length - 1 ? hi : tries[b + 1];
        }
        if (at < 0 || best >= whole) return;
        Split(p, pos, x, at, Part(p, pos, x, at), cuts); cuts.Add(at); Split(p, pos, at, y, Part(p, pos, at, y), cuts);
    }
    static int[] Positions(Parse p, int a) { var r = new int[p.Len.Count + 1]; r[0] = a; for (int i = 0; i < p.Len.Count; i++) r[i + 1] = r[i] + p.Len[i]; return r; }

    sealed class Bits { public MemoryStream S = new MemoryStream(); ulong b; int n; public void Put(int v, int c) { b |= (ulong)(uint)v << n; n += c; while (n >= 8) { S.WriteByte((byte)b); b >>= 8; n -= 8; } } public void End() { if (n > 0) { S.WriteByte((byte)b); n = 0; b = 0; } } }
    static int[] Canonical(int[] len)
    {
        var r = new int[len.Length]; int code = 0;
        for (int l = 1; l <= 15; l++) { for (int i = 0; i < len.Length; i++) if (len[i] == l) { int v = code++, x = 0; for (int k = 0; k < l; k++) { x = x << 1 | v & 1; v >>= 1; } r[i] = x; } code <<= 1; }
        return r;
    }

    public static byte[] Compress(byte[] data, int chain, int rounds)
    {
        d = data; Matches(chain); int n = d.Length;
        // A first parse under its own whole-stream costs, split, then each block on its own; split once more from the better parse.
        var flat = new Parse(); for (int i = 0; i < 288; i++) flat.Lit[i] = 1; for (int i = 0; i < 30; i++) flat.Dst[i] = 1;
        var p = Best(0, n, Costs(flat.Lit, 14), Costs(flat.Dst, 14)); for (int r = 0; r < 4; r++) p = Best(0, n, Costs(p.Lit, 14), Costs(p.Dst, 14));
        List<Block> blocks = null;
        for (int pass = 0; pass < 2; pass++)
        {
            var pos = Positions(p, 0); var cuts = new List<int>(); Split(p, pos, 0, p.Len.Count, Part(p, pos, 0, p.Len.Count), cuts); cuts.Insert(0, 0); cuts.Add(p.Len.Count);
            var next = new List<Block>(); var starts = new List<Parse>();
            for (int i = 0; i + 1 < cuts.Count; i++) { var q = new Parse { Len = p.Len.GetRange(cuts[i], cuts[i + 1] - cuts[i]), Dist = p.Dist.GetRange(cuts[i], cuts[i + 1] - cuts[i]) }; Count(q, pos[cuts[i]]); starts.Add(q); next.Add(new Block { From = pos[cuts[i]], To = pos[cuts[i + 1]] }); }
            Parallel.For(0, next.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => Improve(next[i], starts[i], rounds));
            if (blocks == null || next.Sum(b => b.Bits) < blocks.Sum(b => b.Bits)) blocks = next;
            p = new Parse(); foreach (var b in blocks) { p.Len.AddRange(b.Best.Len); p.Dist.AddRange(b.Best.Dist); }
        }
        var o = new Bits(); o.Put(0x78, 8); o.Put(0xDA, 8);
        for (int k = 0; k < blocks.Count; k++)
        {
            var q = blocks[k].Best; int[] lit, dst; Codes(q, out lit, out dst); var h = Tree(lit, dst);
            o.Put(k == blocks.Count - 1 ? 1 : 0, 1); o.Put(2, 2); o.Put(h.Hlit - 257, 5); o.Put(h.Hdist - 1, 5); o.Put(h.Hclen - 4, 4);
            for (int i = 0; i < h.Hclen; i++) o.Put(h.Cl[Order[i]], 3);
            var cc = Canonical(h.Cl); foreach (var c in h.Codes) { o.Put(cc[c[0]], h.Cl[c[0]]); o.Put(c[1], c[2]); }
            int[] lc = Canonical(lit), dc = Canonical(dst); int at = blocks[k].From;
            for (int i = 0; i < q.Len.Count; i++)
            {
                int l = q.Len[i]; if (l == 1) o.Put(lc[d[at]], lit[d[at]]);
                else { int s = LenSym[l], t = DistSymbol[q.Dist[i] + 1]; o.Put(lc[s], lit[s]); o.Put(l - LenBase[l], LenExtra[l]); o.Put(dc[t], dst[t]); o.Put(q.Dist[i] + 1 - DistBase[t], DistExtra[t]); }
                at += l;
            }
            o.Put(lc[256], lit[256]);
        }
        o.End(); uint a1 = 1, a2 = 0; foreach (byte v in d) { a1 = (a1 + v) % 65521; a2 = (a2 + a1) % 65521; }
        o.S.Write(new[] { (byte)(a2 >> 8), (byte)a2, (byte)(a1 >> 8), (byte)a1 }, 0, 4); return o.S.ToArray();
    }
    public static int Main(string[] a) { File.WriteAllBytes(a[1], Compress(File.ReadAllBytes(a[0]), a.Length > 2 ? int.Parse(a[2]) : 2000, a.Length > 3 ? int.Parse(a[3]) : 20)); return 0; }
}
