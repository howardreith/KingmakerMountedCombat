using System;
using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    public enum BardingStyle { Light, Medium, Heavy }

    // Where one kind of animal's armor begins and ends, in the frame of its back (x right, y up, z forward, the origin on the coat under a rider), in the units of its model.
    public sealed class BardingCut
    {
        public BardingCut(float rear, float front, float middle, float belly, float chestTop, float chestBottom, float chestMiddle, bool ridge = true)
        { Ridge = ridge; Rear = rear; Front = front; Middle = middle; Belly = belly; ChestTop = chestTop; ChestBottom = chestBottom; ChestMiddle = chestMiddle; }
        // The armor over the trunk goes from Rear to Front along the back; Middle is the height of the trunk's middle, Belly that of its lowest line.
        public float Rear { get; }
        public float Front { get; }
        public float Middle { get; }
        public float Belly { get; }
        // The piece before the chest, from its upper to its lower edge, around an upright line at ChestMiddle.
        public float ChestTop { get; }
        public float ChestBottom { get; }
        public float ChestMiddle { get; }
        // Whether plate has a ridge before the chest; an animal that carries its head low, right before it, has none.
        public bool Ridge { get; }
        // Against the Horse: how thick leather is, and how broad a lame.
        public float Size => (Front - Rear) / 1.58f;
        public bool IsSound => Rear < Front - 0.2f && Belly < Middle && Middle < 0f && ChestBottom < ChestTop && ChestMiddle > Rear &&
            !float.IsNaN(Rear + Front + Middle + Belly + ChestTop + ChestBottom + ChestMiddle) && !float.IsInfinity(Rear + Front + Middle + Belly + ChestTop + ChestBottom + ChestMiddle);
    }

    // Barding as it is drawn (docs/missions/barding): an original shape, built at run time around the outline of the animal that wears it and hung on that animal's own bones.
    // Leather hangs as a short scalloped cloth, mail as a long skirt with a pointed hem, plate as lames that lap over one another. Pure geometry; nothing here knows the game.
    public static class BardingShape
    {
        private const int Rows = 45, Around = 40, Across = 25, ChestRows = 15, ChestAround = 25;

        // A point of the outline, what holds it, and the way out of the body.
        private struct Node { internal float X, Y, Z, Nx, Ny, Nz; internal float[] Hold; }

        // seat: the saddle's size on this animal, in its units; where a saddle and the rider's thighs lie the armor is left open.
        public static TackMeshData Build(TackSourceMesh animal, bool[] head, PoseVector3 origin, PoseVector3 up, PoseVector3 forward, BardingCut cut, BardingStyle style, float saddle, int bones, out string failure)
        {
            failure = Check(animal, head, bones);
            if (failure == null && (cut == null || !cut.IsSound || !origin.IsFinite || !(saddle >= 0f && saddle < 10f))) failure = "the armor's place is out of bounds";
            if (failure == null && (!up.IsFinite || !forward.IsFinite || up.Magnitude < 0.5f || forward.Magnitude < 0.5f || PoseVector3.Cross(up.Normalized, forward.Normalized).Magnitude < 0.5f)) failure = "the back has no direction";
            if (failure != null) return null;
            BarebackSeatSolver.BackFrame(up, forward, out var right, out up, out forward);
            var body = new float[animal.Positions.Length];
            for (var i = 0; i < body.Length; i += 3)
            {
                var point = new PoseVector3(animal.Positions[i] - origin.X, animal.Positions[i + 1] - origin.Y, animal.Positions[i + 2] - origin.Z);
                body[i] = PoseVector3.Dot(point, right); body[i + 1] = PoseVector3.Dot(point, up); body[i + 2] = PoseVector3.Dot(point, forward);
            }
            var form = new Form(animal, body, head, bones);
            var trunk = Trunk(form, cut); var chest = trunk == null ? null : Chest(form, cut);
            if (chest == null) { failure = "the body has no outline where the armor goes"; return null; }
            var made = new Maker(bones, cut.Size);
            if (style == BardingStyle.Light) Leather(made, trunk, chest, cut, saddle);
            else if (style == BardingStyle.Medium) Mail(made, trunk, chest, cut, saddle);
            else Plate(made, trunk, chest, cut, saddle);
            var data = made.Finish(origin, right, up, forward, out failure);
            return data;
        }

        // ---- the three kinds. Along: 0 at the rear, 1 at the front. Down: -1 left hem, 0 the spine, 1 right hem.

        private static float At(BardingCut cut, float z) => Math.Max(0f, Math.Min(1f, (z - cut.Rear) / (cut.Front - cut.Rear)));
        // The saddle with its blanket and bags, and the rider's thighs before it.
        private static void Opening(BardingCut cut, float saddle, out float from, out float to) { from = At(cut, -0.43f * saddle); to = At(cut, 0.34f * saddle); }

        private static void Leather(Maker m, Node[,] trunk, Node[,] chest, BardingCut cut, float saddle)
        {
            Opening(cut, saddle, out var from, out var to);
            Func<float, float> dags = t => 1f - 0.10f * Math.Abs((float)Math.Sin(t * Math.PI * 9.0));
            Func<float, float, float> flat = (t, s) => 0.014f;
            m.Patch(trunk, 0f, from, -1f, 1f, 22, 28, flat, t => 0.74f * dags(t), 0.012f, false);
            m.Patch(trunk, to, 1f, -1f, 1f, 12, 28, flat, t => 0.74f * dags(t), 0.012f, false);
            // Two broad straps join them below the saddle.
            foreach (var side in new[] { -1f, 1f })
            {
                m.Patch(trunk, from - 0.02f, to + 0.02f, side * 0.62f, side * 0.72f, 12, 3, (t, s) => 0.020f, null, 0.010f, true);
                m.Patch(trunk, 0.01f, from, side * 0.50f, side * 0.56f, 14, 2, (t, s) => 0.022f, null, 0.008f, true);
            }
            m.Patch(trunk, from - 0.035f, from, -0.74f, 0.74f, 2, 28, (t, s) => 0.020f, null, 0.010f, true);
            m.Patch(trunk, to, to + 0.035f, -0.74f, 0.74f, 2, 28, (t, s) => 0.020f, null, 0.010f, true);
            m.Patch(chest, 0.15f, 0.72f, -1f, 1f, 9, 24, (t, s) => 0.018f, null, 0.012f, false);
            m.Patch(chest, 0.38f, 0.50f, -1f, 1f, 3, 24, (t, s) => 0.026f, null, 0.010f, true);
        }

        private static void Mail(Maker m, Node[,] trunk, Node[,] chest, BardingCut cut, float saddle)
        {
            Opening(cut, saddle, out var from, out var to);
            Func<float, float> points = t => { var saw = t * 13f % 1f; return 1f - 0.07f * Math.Abs(2f * saw - 1f); };
            Func<float, float, float> hang = (t, s) => 0.016f + 0.020f * Math.Max(0f, Math.Abs(s) - 0.55f);
            m.Patch(trunk, 0f, from, -1f, 1f, 26, 32, hang, points, 0.010f, false);
            m.Patch(trunk, to, 1f, -1f, 1f, 14, 32, hang, points, 0.010f, false);
            foreach (var side in new[] { -1f, 1f }) m.Patch(trunk, from, to, side * 0.60f, side, 16, 10, hang, points, 0.010f, false);
            // Leather edging around the opening, and a broad band along the flank.
            m.Patch(trunk, from - 0.03f, from, -0.62f, 0.62f, 2, 26, (t, s) => 0.024f, null, 0.010f, true);
            m.Patch(trunk, to, to + 0.03f, -0.62f, 0.62f, 2, 26, (t, s) => 0.024f, null, 0.010f, true);
            foreach (var side in new[] { -1f, 1f }) m.Patch(trunk, 0f, 1f, side * 0.60f, side * 0.67f, 34, 2, (t, s) => 0.026f, null, 0.010f, true);
            m.Patch(chest, 0.05f, 1f, -1f, 1f, 14, 26, (t, s) => 0.018f, null, 0.010f, false);
            m.Patch(chest, 0.28f, 0.44f, -0.5f, 0.5f, 4, 12, (t, s) => 0.030f, null, 0.012f, true);
        }

        private static void Plate(Maker m, Node[,] trunk, Node[,] chest, BardingCut cut, float saddle)
        {
            Opening(cut, saddle, out var from, out var to);
            const float hem = 0.86f; Func<float, float, float, Func<float, float, float>> lap = (a, b, dir) => (t, s) =>
            {
                var along = (t - a) / (b - a); if (dir < 0f) along = 1f - along;
                // Each lame rises towards the edge that lies over its neighbour, and stands off a little at its lower end.
                return 0.020f + 0.026f * along + 0.05f * Math.Max(0f, Math.Abs(s) - 0.55f);
            };
            // Over the haunches the lames lap to the rear, over the shoulders to the front.
            var rump = Math.Max(3, (int)Math.Round(from * (cut.Front - cut.Rear) / (0.13f * cut.Size))); var step = from / rump;
            for (var k = 0; k < rump; k++) m.Patch(trunk, k * step, (k + 1.12f) * step, -1f, 1f, 5, 30, lap(k * step, (k + 1.12f) * step, -1f), Rounded(k * step, (k + 1.12f) * step, hem), 0.016f, false);
            var shoulder = Math.Max(2, (int)Math.Round((1f - to) * (cut.Front - cut.Rear) / (0.13f * cut.Size))); step = (1f - to) / shoulder;
            for (var k = 0; k < shoulder; k++) m.Patch(trunk, to + (k - 0.12f) * step, to + (k + 1f) * step, -1f, 1f, 5, 30, lap(to + (k - 0.12f) * step, to + (k + 1f) * step, 1f), Rounded(to + (k - 0.12f) * step, to + (k + 1f) * step, hem), 0.016f, false);
            // Below the saddle two long plates, one over the other.
            foreach (var side in new[] { -1f, 1f }) for (var k = 0; k < 2; k++)
                m.Patch(trunk, from, to, side * (0.60f + 0.14f * k), side * (0.60f + 0.14f * k + 0.16f), 12, 4, (t, s) => 0.018f + 0.10f * Math.Max(0f, Math.Abs(s) - 0.58f), null, 0.012f, false);
            // The ridge along the spine, and the rims at the opening.
            m.Patch(trunk, 0f, from, -0.05f, 0.05f, 16, 2, (t, s) => 0.052f, null, 0.040f, true);
            m.Patch(trunk, from - 0.025f, from, -0.60f, 0.60f, 2, 26, (t, s) => 0.034f, null, 0.020f, true);
            m.Patch(trunk, to, to + 0.025f, -0.60f, 0.60f, 2, 26, (t, s) => 0.034f, null, 0.020f, true);
            for (var k = 0; k < 4; k++) m.Patch(chest, 0.02f + 0.24f * k, 0.02f + 0.24f * k + 0.27f, -1f, 1f, 4, 26, (t, s) => 0.022f + 0.016f * (1f - (t - 0.02f - 0.24f * k) / 0.27f) + 0.012f * (1f - Math.Abs(s)), null, 0.014f, false);
            if (cut.Ridge) m.Patch(chest, 0.02f, 0.98f, -0.045f, 0.045f, 14, 2, (t, s) => 0.062f, null, 0.040f, true);
        }

        private static Func<float, float> Rounded(float a, float b, float hem) => t => { var u = 2f * (t - a) / (b - a) - 1f; return hem * (1f - 0.09f * u * u); };

        // ---- the body's outline

        // Around the trunk: a cloth laid over it, so below the widest place it hangs instead of following the belly inwards.
        private static Node[,] Trunk(Form form, BardingCut cut)
        {
            var raw = new Node[Rows, Across * 2 + 1];
            for (var r = 0; r < Rows; r++)
            {
                var z = cut.Rear + (cut.Front - cut.Rear) * r / (Rows - 1); var plane = form.Slice(2, z);
                foreach (var side in new[] { -1, 1 })
                {
                    var line = new List<Node>(); var widest = 0f;
                    for (var a = 0; a <= Around; a++)
                    {
                        var angle = (float)(Math.PI * 0.86 * a / Around); float dx = side * (float)Math.Sin(angle), dy = (float)Math.Cos(angle);
                        if (!form.Outermost(plane, 0f, cut.Middle, dx, dy, out var far, out var hold)) continue;
                        var node = new Node { X = dx * far, Y = cut.Middle + dy * far, Z = z, Hold = hold }; var out_ = side * node.X;
                        if (line.Count > 0 && node.Y >= line[line.Count - 1].Y) continue;
                        widest = Math.Max(widest, out_); node.X = side * Math.Max(out_, widest - 0.10f * Math.Max(0f, cut.Middle - node.Y));
                        line.Add(node);
                    }
                    if (line.Count < 6) return null;
                    var last = line[line.Count - 1]; if (last.Y > cut.Belly) { last.Y = cut.Belly; line.Add(last); }
                    var middle = Along(line, cut.Belly, 0f); middle.X = 0f;
                    for (var c = 0; c <= Across; c++) { var node = c == 0 ? middle : Along(line, cut.Belly, (float)c / Across); if (c > 0 || side > 0) raw[r, Across + side * c] = node; }
                }
            }
            return Cover(Settle(raw, 0.03f * cut.Size), form, 2, 0.03f * cut.Size);
        }

        // Before the chest, from the foot of the neck down, around an upright line.
        private static Node[,] Chest(Form form, BardingCut cut)
        {
            var raw = new Node[ChestRows, ChestAround];
            for (var r = 0; r < ChestRows; r++)
            {
                var y = cut.ChestTop + (cut.ChestBottom - cut.ChestTop) * r / (ChestRows - 1); var plane = form.Slice(1, y); var found = new bool[ChestAround]; var any = false;
                for (var c = 0; c < ChestAround; c++)
                {
                    var angle = (float)(Math.PI * 0.5 * (2.0 * c / (ChestAround - 1) - 1.0)); float dx = (float)Math.Sin(angle), dz = (float)Math.Cos(angle);
                    if (!form.Outermost(plane, 0f, cut.ChestMiddle, dx, dz, out var far, out var hold)) continue;
                    raw[r, c] = new Node { X = dx * far, Y = y, Z = cut.ChestMiddle + dz * far, Hold = hold }; found[c] = any = true;
                }
                if (!any && r == 0) return null;
                for (var c = 0; c < ChestAround; c++)
                {
                    if (found[c]) continue;
                    var near = -1; for (var o = 0; o < ChestAround; o++) if (found[o] && (near < 0 || Math.Abs(o - c) < Math.Abs(near - c))) near = o;
                    var node = near >= 0 ? raw[r, near] : raw[r - 1, c]; node.Y = y; raw[r, c] = node;
                }
            }
            return Cover(Settle(raw, 0.03f * cut.Size), form, 1, 0.03f * cut.Size);
        }

        private static Node Along(List<Node> line, float belly, float share)
        {
            // By length from the spine to where the line reaches the belly's height.
            var total = 0f; var steps = new float[line.Count];
            for (var i = 1; i < line.Count; i++)
            {
                var a = line[i - 1]; var b = line[i]; if (a.Y <= belly) { steps[i] = total; continue; }
                if (b.Y < belly) { var t = (a.Y - belly) / (a.Y - b.Y); b = Mix(a, b, t); line[i] = b; }
                total += (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)); steps[i] = total;
            }
            var wanted = share * total;
            for (var i = 1; i < line.Count; i++) if (steps[i] >= wanted && steps[i] > steps[i - 1]) return Mix(line[i - 1], line[i], (wanted - steps[i - 1]) / (steps[i] - steps[i - 1]));
            return line[line.Count - 1];
        }

        private static Node Mix(Node a, Node b, float t)
        {
            var hold = new float[a.Hold.Length]; for (var i = 0; i < hold.Length; i++) hold[i] = a.Hold[i] + (b.Hold[i] - a.Hold[i]) * t;
            return new Node { X = a.X + (b.X - a.X) * t, Y = a.Y + (b.Y - a.Y) * t, Z = a.Z + (b.Z - a.Z) * t, Hold = hold };
        }

        // Smoothed in place and in what holds it, never drawn into the body; then the way out at each point.
        private static Node[,] Settle(Node[,] raw, float room)
        {
            int rows = raw.GetLength(0), columns = raw.GetLength(1), bones = raw[0, 0].Hold.Length; raw = Shorn(raw); var now = raw;
            for (var pass = 0; pass < 3; pass++)
            {
                var next = new Node[rows, columns];
                for (var r = 0; r < rows; r++) for (var c = 0; c < columns; c++)
                {
                    var sum = new Node { Hold = new float[bones] }; var weight = 0f;
                    for (var dr = -1; dr <= 1; dr++) for (var dc = -1; dc <= 1; dc++)
                    {
                        int rr = Math.Max(0, Math.Min(rows - 1, r + dr)), cc = Math.Max(0, Math.Min(columns - 1, c + dc)); var w = (dr == 0 ? 2f : 1f) * (dc == 0 ? 2f : 1f); var o = now[rr, cc];
                        sum.X += w * o.X; sum.Y += w * o.Y; sum.Z += w * o.Z; for (var b = 0; b < bones; b++) sum.Hold[b] += w * o.Hold[b]; weight += w;
                    }
                    sum.X /= weight; sum.Y /= weight; sum.Z /= weight; for (var b = 0; b < bones; b++) sum.Hold[b] /= weight;
                    next[r, c] = sum;
                }
                now = next;
            }
            Ways(now);
            for (var r = 0; r < rows; r++) for (var c = 0; c < columns; c++)
            {
                // Where the smooth sheet dips under the outline it was made from, it goes back out.
                var n = now[r, c]; var o = raw[r, c]; var under = (o.X - n.X) * n.Nx + (o.Y - n.Y) * n.Ny + (o.Z - n.Z) * n.Nz;
                if (under > 0f) { under = Math.Min(under, room); n.X += n.Nx * under; n.Y += n.Ny * under; n.Z += n.Nz * under; now[r, c] = n; }
            }
            Ways(now);
            return now;
        }

        // Between the lines the outline was asked at, a round chest or a muscle can still come through: where a piece of the coat stands less than room above the sheet, the sheet goes out over it.
        // axis: what stays the same along a row of the sheet.
        private static Node[,] Cover(Node[,] sheet, Form form, int axis, float room)
        {
            int rows = sheet.GetLength(0), columns = sheet.GetLength(1); var raise = new float[rows, columns]; Func<int, float> of = r => axis == 2 ? sheet[r, columns / 2].Z : sheet[r, columns / 2].Y;
            float start = of(0), step = (of(rows - 1) - start) / (rows - 1);
            foreach (var p in form.Coat())
            {
                var line = (int)Math.Round((p[axis] - start) / step); if (line < 0 || line >= rows) continue;
                int row = -1, column = -1; var least = float.MaxValue;
                for (var r = Math.Max(0, line - 1); r <= Math.Min(rows - 1, line + 1); r++) for (var c = 0; c < columns; c++)
                {
                    var n = sheet[r, c]; float x = p[0] - n.X, y = p[1] - n.Y, z = p[2] - n.Z, far = x * x + y * y + z * z; if (far < least) { least = far; row = r; column = c; }
                }
                var at = sheet[row, column]; float dx = p[0] - at.X, dy = p[1] - at.Y, dz = p[2] - at.Z, high = dx * at.Nx + dy * at.Ny + dz * at.Nz;
                // Straight above this place, not beside the sheet's edge.
                if (high <= 0f || high > room || least - high * high > 4f * room * room) continue;
                for (var r = Math.Max(0, row - 1); r <= Math.Min(rows - 1, row + 1); r++) for (var c = Math.Max(0, column - 1); c <= Math.Min(columns - 1, column + 1); c++) raise[r, c] = Math.Max(raise[r, c], high);
            }
            for (var r = 0; r < rows; r++) for (var c = 0; c < columns; c++) { var n = sheet[r, c]; n.X += n.Nx * raise[r, c]; n.Y += n.Ny * raise[r, c]; n.Z += n.Nz * raise[r, c]; sheet[r, c] = n; }
            Ways(sheet); return sheet;
        }

        // Tufts of a mane stand out of the outline as single spikes; each place takes the middle one of its neighbours'.
        private static Node[,] Shorn(Node[,] raw)
        {
            int rows = raw.GetLength(0), columns = raw.GetLength(1); var result = new Node[rows, columns]; float[] xs = new float[15], ys = new float[15], zs = new float[15];
            for (var r = 0; r < rows; r++) for (var c = 0; c < columns; c++)
            {
                var k = 0;
                for (var dr = -2; dr <= 2; dr++) for (var dc = -1; dc <= 1; dc++)
                {
                    // Along an edge both sides count alike, so the edge stays where it is.
                    int rr = r + dr, cc = c + dc; if (rr < 0 || rr >= rows || r - dr < 0 || r - dr >= rows) rr = r; if (cc < 0 || cc >= columns || c - dc < 0 || c - dc >= columns) cc = c;
                    xs[k] = raw[rr, cc].X; ys[k] = raw[rr, cc].Y; zs[k++] = raw[rr, cc].Z;
                }
                Array.Sort(xs); Array.Sort(ys); Array.Sort(zs); var node = raw[r, c]; node.X = xs[7]; node.Y = ys[7]; node.Z = zs[7]; result[r, c] = node;
            }
            return result;
        }

        private static void Ways(Node[,] sheet)
        {
            int rows = sheet.GetLength(0), columns = sheet.GetLength(1); float mx = 0f, my = 0f, mz = 0f;
            foreach (var n in sheet) { mx += n.X; my += n.Y; mz += n.Z; }
            mx /= sheet.Length; my /= sheet.Length; mz /= sheet.Length;
            for (var r = 0; r < rows; r++) for (var c = 0; c < columns; c++)
            {
                Node a = sheet[Math.Max(0, r - 1), c], b = sheet[Math.Min(rows - 1, r + 1), c], d = sheet[r, Math.Max(0, c - 1)], e = sheet[r, Math.Min(columns - 1, c + 1)], n = sheet[r, c];
                float ux = b.X - a.X, uy = b.Y - a.Y, uz = b.Z - a.Z, vx = e.X - d.X, vy = e.Y - d.Y, vz = e.Z - d.Z;
                float x = uy * vz - uz * vy, y = uz * vx - ux * vz, z = ux * vy - uy * vx, length = (float)Math.Sqrt(x * x + y * y + z * z);
                if (length < 1e-9f) { x = n.X; y = 0.01f; z = 0f; length = (float)Math.Sqrt(x * x + y * y); }
                if (x * (n.X - mx) + y * (n.Y - my) + z * (n.Z - mz) < 0f) length = -length;
                n.Nx = x / length; n.Ny = y / length; n.Nz = z / length; sheet[r, c] = n;
            }
        }

        // ---- the body, cut by planes

        private sealed class Form
        {
            private readonly TackSourceMesh animal; private readonly float[] p; private readonly bool[] left; private readonly int bones;
            internal Form(TackSourceMesh animal, float[] points, bool[] head, int bones)
            {
                this.animal = animal; p = points; this.bones = bones; left = new bool[points.Length / 3];
                for (var i = 0; i < left.Length; i++)
                {
                    var most = i * 4; for (var k = i * 4 + 1; k < i * 4 + 4; k++) if (animal.BoneWeights[k] > animal.BoneWeights[most]) most = k;
                    left[i] = head[animal.BoneIndices[most]];
                }
            }

            // The coat without the head: its corners, the middles of its triangles and of their sides.
            internal IEnumerable<float[]> Coat()
            {
                var t = animal.Triangles; Func<int, int, int, float[]> middle = (a, b, c) => new[] { (p[a * 3] + p[b * 3] + p[c * 3]) / 3f, (p[a * 3 + 1] + p[b * 3 + 1] + p[c * 3 + 1]) / 3f, (p[a * 3 + 2] + p[b * 3 + 2] + p[c * 3 + 2]) / 3f };
                for (var i = 0; i < left.Length; i++) if (!left[i]) yield return new[] { p[i * 3], p[i * 3 + 1], p[i * 3 + 2] };
                for (var i = 0; i < t.Length; i += 3)
                {
                    if (left[t[i]] || left[t[i + 1]] || left[t[i + 2]]) continue; yield return middle(t[i], t[i + 1], t[i + 2]);
                    for (var e = 0; e < 3; e++) { int a = t[i + e], b = t[i + (e + 1) % 3]; if (a < b) yield return new[] { (p[a * 3] + p[b * 3]) / 2f, (p[a * 3 + 1] + p[b * 3 + 1]) / 2f, (p[a * 3 + 2] + p[b * 3 + 2]) / 2f }; }
                }
            }

            // Pairs of crossings: first coordinate, second coordinate, the edge and the share along it.
            internal List<float[]> Slice(int axis, float at)
            {
                var result = new List<float[]>(); var t = animal.Triangles; int one = 0, two = axis == 2 ? 1 : 2;
                for (var i = 0; i < t.Length; i += 3)
                {
                    if (left[t[i]] || left[t[i + 1]] || left[t[i + 2]]) continue;
                    float[] first = null;
                    for (var e = 0; e < 3; e++)
                    {
                        int a = t[i + e], b = t[i + (e + 1) % 3]; float ha = p[a * 3 + axis] - at, hb = p[b * 3 + axis] - at;
                        if (ha >= 0f == hb >= 0f) continue;
                        var s = ha / (ha - hb); var hit = new[] { p[a * 3 + one] + (p[b * 3 + one] - p[a * 3 + one]) * s, p[a * 3 + two] + (p[b * 3 + two] - p[a * 3 + two]) * s, a, b, s };
                        if (first == null) first = hit; else { result.Add(first); result.Add(hit); break; }
                    }
                }
                return result;
            }

            internal bool Outermost(List<float[]> plane, float x, float y, float dx, float dy, out float far, out float[] hold)
            {
                far = 0f; hold = null; var at = -1; var share = 0f;
                for (var i = 0; i < plane.Count; i += 2)
                {
                    var a = plane[i]; var b = plane[i + 1]; float ex = b[0] - a[0], ey = b[1] - a[1], ax = a[0] - x, ay = a[1] - y, det = ex * dy - ey * dx;
                    if (Math.Abs(det) < 1e-9f) continue;
                    var s = (ay * dx - ax * dy) / det; if (s < -1e-4f || s > 1.0001f) continue;
                    var reach = (ax + ex * s) * dx + (ay + ey * s) * dy; if (reach > far) { far = reach; at = i; share = s; }
                }
                if (at < 0 || far <= 0.01f) return false;
                hold = new float[bones]; Add(hold, plane[at], 1f - share); Add(hold, plane[at + 1], share);
                return true;
            }

            private void Add(float[] hold, float[] hit, float share)
            {
                for (var end = 0; end < 2; end++)
                {
                    var vertex = (int)hit[2 + end] * 4; var part = share * (end == 0 ? 1f - hit[4] : hit[4]);
                    for (var k = 0; k < 4; k++) hold[animal.BoneIndices[vertex + k]] += part * animal.BoneWeights[vertex + k];
                }
            }
        }

        // ---- the mesh

        private sealed class Maker
        {
            private readonly int bones; private readonly float size;
            private readonly List<float> v = new List<float>(), uv = new List<float>(); private readonly List<float[]> hold = new List<float[]>(); private readonly List<int> tris = new List<int>();
            internal Maker(int bones, float size) { this.bones = bones; this.size = size; }

            // One piece of armor on a sheet: from a to b along its first direction, from c to d along its second, out from the coat by lift, as thick as it says, drawn on both sides.
            // reach shortens a piece that ends at a hem. An edging takes the edging's part of the texture.
            internal void Patch(Node[,] sheet, float a, float b, float c, float d, int along, int across, Func<float, float, float> lift, Func<float, float> reach, float thick, bool edging)
            {
                if (b - a < 0.005f) return;
                var first = v.Count / 3; int rows = along + 1, columns = across + 1;
                for (var layer = 0; layer < 2; layer++) for (var r = 0; r < rows; r++) for (var s = 0; s < columns; s++)
                {
                    var t = a + (b - a) * r / along; var limit = reach == null ? 1f : reach(t); var w = c + (d - c) * s / across;
                    // A hem moves with the reach; an inner edge stays.
                    w = Math.Abs(c) == 1f || Math.Abs(d) == 1f ? w * (1f + (limit - 1f) * Math.Abs(w)) : w;
                    var n = Sample(sheet, t, w); var up = size * (lift(t, w) - (layer == 0 ? 0f : thick));
                    v.Add(n.X + n.Nx * up); v.Add(n.Y + n.Ny * up); v.Add(n.Z + n.Nz * up); hold.Add(n.Hold);
                    if (edging) { var length = along >= across ? t * 3f : w * 1.5f; var over = along >= across ? (float)s / across : (float)r / along; uv.Add(length); uv.Add(0.86f + 0.12f * over); }
                    else { uv.Add(t); uv.Add(0.02f + 0.80f * Math.Abs(w)); }
                }
                var back = rows * columns; var outward = Facing(first, columns);
                for (var r = 0; r < along; r++) for (var s = 0; s < across; s++)
                {
                    var i = first + r * columns + s;
                    Quad(i, i + 1, i + columns, i + columns + 1, outward); Quad(i + back, i + back + 1, i + back + columns, i + back + columns + 1, !outward);
                }
                // The edges get corners of their own, so the light breaks there.
                var rim = new List<int>(); for (var s = 0; s < columns; s++) rim.Add(s); for (var r = 1; r < rows; r++) rim.Add(r * columns + across);
                for (var s = across - 1; s >= 0; s--) rim.Add(along * columns + s); for (var r = along - 1; r >= 1; r--) rim.Add(r * columns);
                var start = v.Count / 3; foreach (var i in rim) { Copy(first + i, edging); Copy(first + i + back, edging); }
                for (var k = 0; k < rim.Count; k++) { int x = start + 2 * k, y = start + 2 * ((k + 1) % rim.Count); Quad(x, y, x + 1, y + 1, !outward); }
            }

            private void Copy(int i, bool edging)
            {
                for (var k = 0; k < 3; k++) v.Add(v[i * 3 + k]); uv.Add(uv[i * 2]); uv.Add(edging ? uv[i * 2 + 1] : 0.84f); hold.Add(hold[i]);
            }

            private static Node Sample(Node[,] sheet, float t, float w)
            {
                int rows = sheet.GetLength(0), columns = sheet.GetLength(1); float r = Math.Max(0f, Math.Min(1f, t)) * (rows - 1), c = (Math.Max(-1f, Math.Min(1f, w)) + 1f) * 0.5f * (columns - 1);
                int r0 = Math.Min(rows - 2, (int)r), c0 = Math.Min(columns - 2, (int)c); float fr = r - r0, fc = c - c0; Node a = sheet[r0, c0], b = sheet[r0, c0 + 1], d = sheet[r0 + 1, c0], e = sheet[r0 + 1, c0 + 1];
                float wa = (1f - fr) * (1f - fc), wb = (1f - fr) * fc, wd = fr * (1f - fc), we = fr * fc; var held = new float[a.Hold.Length];
                for (var i = 0; i < held.Length; i++) held[i] = wa * a.Hold[i] + wb * b.Hold[i] + wd * d.Hold[i] + we * e.Hold[i];
                var n = new Node { X = wa * a.X + wb * b.X + wd * d.X + we * e.X, Y = wa * a.Y + wb * b.Y + wd * d.Y + we * e.Y, Z = wa * a.Z + wb * b.Z + wd * d.Z + we * e.Z,
                    Nx = wa * a.Nx + wb * b.Nx + wd * d.Nx + we * e.Nx, Ny = wa * a.Ny + wb * b.Ny + wd * d.Ny + we * e.Ny, Nz = wa * a.Nz + wb * b.Nz + wd * d.Nz + we * e.Nz, Hold = held };
                var length = (float)Math.Sqrt(n.Nx * n.Nx + n.Ny * n.Ny + n.Nz * n.Nz); if (length > 1e-6f) { n.Nx /= length; n.Ny /= length; n.Nz /= length; }
                return n;
            }

            // Whether corner, next in the row, next row turns outwards: asked of the whole piece, against its inner side.
            private bool Facing(int first, int columns)
            {
                var sum = 0f; var count = v.Count / 3 - first; var layer = count / 2;
                for (var i = first; i + columns + 1 < first + layer; i++)
                {
                    if ((i - first) % columns == columns - 1) continue;
                    float ux = v[(i + 1) * 3] - v[i * 3], uy = v[(i + 1) * 3 + 1] - v[i * 3 + 1], uz = v[(i + 1) * 3 + 2] - v[i * 3 + 2];
                    float wx = v[(i + columns) * 3] - v[i * 3], wy = v[(i + columns) * 3 + 1] - v[i * 3 + 1], wz = v[(i + columns) * 3 + 2] - v[i * 3 + 2]; var o = (i + layer) * 3;
                    sum += (uy * wz - uz * wy) * (v[i * 3] - v[o]) + (uz * wx - ux * wz) * (v[i * 3 + 1] - v[o + 1]) + (ux * wy - uy * wx) * (v[i * 3 + 2] - v[o + 2]);
                }
                return sum >= 0f;
            }

            private void Quad(int a, int b, int c, int d, bool asGiven)
            {
                tris.Add(a); tris.Add(asGiven ? b : c); tris.Add(asGiven ? c : b); tris.Add(b); tris.Add(asGiven ? d : c); tris.Add(asGiven ? c : d);
            }

            internal TackMeshData Finish(PoseVector3 origin, PoseVector3 right, PoseVector3 up, PoseVector3 forward, out string failure)
            {
                failure = null; var count = v.Count / 3; var data = new TackMeshData { Uvs = uv.ToArray(), Triangles = tris.ToArray(), BoneIndices = new int[count * 4], BoneWeights = new float[count * 4] };
                if (count == 0 || count > 65000) { failure = "the armor has " + count + " points"; return null; }
                foreach (var value in v) if (float.IsNaN(value) || float.IsInfinity(value)) { failure = "an armor point is not finite"; return null; }
                for (var i = 0; i < count; i++)
                {
                    var total = 0f;
                    for (var k = 0; k < 4; k++)
                    {
                        var most = -1; for (var b = 0; b < bones; b++) if (hold[i][b] > 0.01f && (most < 0 || hold[i][b] > hold[i][most]) && !Taken(data.BoneIndices, data.BoneWeights, i, k, b)) most = b;
                        if (most < 0) break;
                        data.BoneIndices[i * 4 + k] = most; data.BoneWeights[i * 4 + k] = hold[i][most]; total += hold[i][most];
                    }
                    if (!(total > 0f)) { failure = "an armor point hangs on no bone"; return null; }
                    for (var k = 0; k < 4; k++) data.BoneWeights[i * 4 + k] /= total;
                }
                var points = new float[v.Count];
                for (var i = 0; i < points.Length; i += 3) { var q = origin + right * v[i] + up * v[i + 1] + forward * v[i + 2]; points[i] = q.X; points[i + 1] = q.Y; points[i + 2] = q.Z; }
                data.Positions = points; data.Normals = SaddlePattern.NormalsOf(points, data.Triangles);
                return data;
            }

            private static bool Taken(int[] indices, float[] weights, int point, int used, int bone)
            {
                for (var k = 0; k < used; k++) if (indices[point * 4 + k] == bone && weights[point * 4 + k] > 0f) return true;
                return false;
            }
        }

        private static string Check(TackSourceMesh mesh, bool[] head, int bones)
        {
            if (mesh?.Positions == null || mesh.Triangles == null || mesh.Positions.Length < 9 || mesh.Positions.Length % 3 != 0 || mesh.Triangles.Length < 3 || mesh.Triangles.Length % 3 != 0) return "a mesh is incomplete";
            var count = mesh.Positions.Length / 3;
            if (bones < 1 || head == null || head.Length != bones || mesh.BoneIndices == null || mesh.BoneWeights == null || mesh.BoneIndices.Length != count * 4 || mesh.BoneWeights.Length != count * 4) return "the body mesh has no bone weights";
            foreach (var value in mesh.Positions) if (float.IsNaN(value) || float.IsInfinity(value)) return "a mesh position is not finite";
            foreach (var value in mesh.BoneWeights) if (!(value >= 0f && value <= 1.001f)) return "a bone weight is out of range";
            foreach (var index in mesh.Triangles) if (index < 0 || index >= count) return "a mesh triangle is out of range";
            foreach (var index in mesh.BoneIndices) if (index < 0 || index >= bones) return "a bone is out of range";
            return null;
        }
    }
}
