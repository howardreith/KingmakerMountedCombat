using System;
using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    // The bone weights of a skinned body whose mesh cannot be read, from its drawn shape: once at rest, then once for every three bones with the first of
    // them moved one unit along x, the second along y and the third along z. Skinning adds up, so a point's own move along an axis is that bone's weight.
    public static class SkinWeights
    {
        public static string Solve(float[] rest, float[][] moved, int bones, out int[] indices, out float[] weights)
        {
            indices = null; weights = null;
            if (rest == null || rest.Length == 0 || rest.Length % 3 != 0 || bones < 1 || moved == null || moved.Length != (bones + 2) / 3) return "its drawn shape is incomplete";
            foreach (var shape in moved) if (shape == null || shape.Length != rest.Length) return "its drawn shape is incomplete";
            var count = rest.Length / 3; var best = new int[count * 4]; var most = new float[count * 4];
            for (var point = 0; point < count; point++)
            {
                var sum = 0f;
                for (var bone = 0; bone < bones; bone++)
                {
                    var weight = moved[bone / 3][point * 3 + bone % 3] - rest[point * 3 + bone % 3];
                    if (!(weight > -0.002f && weight < 1.002f)) return "a point of its drawn shape does not follow its bones";
                    if (weight < 0.002f) continue;
                    sum += weight;
                    // Four bones hold a point at most: the smallest of them makes room.
                    var slot = point * 4; for (var other = point * 4 + 1; other < point * 4 + 4; other++) if (most[other] < most[slot]) slot = other;
                    if (most[slot] > 0f) return "a point of its drawn shape follows more than four bones";
                    most[slot] = weight; best[slot] = bone;
                }
                if (!(Math.Abs(sum - 1f) <= 0.02f)) return "a point of its drawn shape does not follow its bones";
                // The strongest first, as Unity keeps them.
                for (var a = point * 4; a < point * 4 + 4; a++)
                {
                    for (var b = a + 1; b < point * 4 + 4; b++) if (most[b] > most[a]) { var w = most[a]; most[a] = most[b]; most[b] = w; var i = best[a]; best[a] = best[b]; best[b] = i; }
                    most[a] /= sum;
                }
            }
            indices = best; weights = most;
            return null;
        }
    }

    // The drawn tack of the game's own riding horse, in the horse's root space (x right, y up, z forward) in its stored pose.
    public sealed class SaddleSourceMesh
    {
        public float[] Positions { get; set; }
        public float[] Uvs { get; set; }
        public int[] Triangles { get; set; }
    }

    // Owner's order of 25 December: a companion its owner could ride wears a saddle, and the rider sits in it. Nothing is stored or
    // shipped: at run time the saddle, blanket, bags and bedroll are cut out of the horse tack of the player's own installation (the
    // bridle, reins, girth and stirrups stay behind) and laid on another animal's back. The saddle keeps its own shape and stands
    // raised on a pad, so that a wide back does not spread the rider's legs; only where the back is wider than the saddle is the
    // leather laid out on the coat. docs/MOUNT-SADDLES.md.
    public sealed class SaddlePattern
    {
        private const float SliceHalfDepth = 0.05f, Clearance = 0.012f, LargestOffset = 0.08f;
        // The seat's dip is the origin. Horse units (metres on the Large horse).
        private const float ReinsStart = 0.40f, GirthStart = -0.45f, PadBack = -0.40f, PadFront = 0.24f, PadHalfWidth = 0.24f;
        private const int LargePiece = 500, PadRows = 9, PadColumns = 11;
        // Below this depth the flaps begin to follow the coat; at the second they follow it entirely.
        private const float RigidDepth = 0.04f, FollowingDepth = 0.24f;

        private readonly float[] positions, uvs, offsets;
        private readonly int[] triangles;
        private readonly bool[] softTriangle;
        private readonly Coat horse;
        private readonly float[] clothU = new float[3], clothV = new float[3];

        private SaddlePattern(float[] positions, float[] uvs, float[] offsets, int[] triangles, bool[] softTriangle, Coat horse)
        { this.positions = positions; this.uvs = uvs; this.offsets = offsets; this.triangles = triangles; this.softTriangle = softTriangle; this.horse = horse; }

        public int TriangleCount => triangles.Length / 3;

        public static SaddlePattern Cut(TackSourceMesh horseBody, SaddleSourceMesh tack, PoseVector3 seat, out string failure)
        {
            failure = Check(horseBody?.Positions, horseBody?.Triangles) ?? Check(tack?.Positions, tack?.Triangles);
            if (failure != null) return null;
            var count = tack.Positions.Length / 3;
            if (tack.Uvs == null || tack.Uvs.Length != count * 2 || !seat.IsFinite) { failure = "the horse tack has no texture coordinates or seat"; return null; }
            var p = Centred(tack.Positions, seat);
            var piece = Pieces(p, tack.Triangles);
            var sizes = new Dictionary<int, int>(); var lowZ = new Dictionary<int, float>(); var highZ = new Dictionary<int, float>();
            for (var t = 0; t < tack.Triangles.Length; t += 3)
            {
                var id = piece[tack.Triangles[t]]; sizes.TryGetValue(id, out var size); sizes[id] = size + 1;
                for (var c = 0; c < 3; c++)
                {
                    var z = p[tack.Triangles[t + c] * 3 + 2];
                    lowZ[id] = lowZ.TryGetValue(id, out var low) ? Math.Min(low, z) : z; highZ[id] = highZ.TryGetValue(id, out var high) ? Math.Max(high, z) : z;
                }
            }
            var kept = new List<int>(); var soft = new List<bool>(); int saddle = 0, packs = 0;
            for (var t = 0; t < tack.Triangles.Length; t += 3)
            {
                int a = tack.Triangles[t], b = tack.Triangles[t + 1], c = tack.Triangles[t + 2], id = piece[a];
                if (sizes[id] > LargePiece)
                {
                    // One piece with the reins and the girth: only the saddle and its blanket are wanted.
                    if (Math.Max(p[a * 3 + 2], Math.Max(p[b * 3 + 2], p[c * 3 + 2])) >= ReinsStart || Math.Min(p[a * 3 + 1], Math.Min(p[b * 3 + 1], p[c * 3 + 1])) <= GirthStart) continue;
                    soft.Add(true); saddle++;
                }
                else if (highZ[id] < 0f) { soft.Add(false); packs++; }     // saddlebags and bedroll, behind the seat
                else continue;                                             // bridle, stirrups
                kept.Add(a); kept.Add(b); kept.Add(c);
            }
            if (saddle < 100 || packs < 100) { failure = "the horse tack is not the expected saddle (" + saddle + " and " + packs + " triangles)"; return null; }
            var coat = new Coat(Centred(horseBody.Positions, seat), horseBody.Triangles, 0.75f);
            var offsets = new float[count];
            foreach (var i in kept)
                offsets[i] = Math.Min(LargestOffset, Math.Max(0f, Math.Abs(p[i * 3]) - coat.HalfWidth(p[i * 3 + 1], p[i * 3 + 2], p[i * 3] >= 0f)));
            var pattern = new SaddlePattern(p, (float[])tack.Uvs.Clone(), offsets, kept.ToArray(), soft.ToArray(), coat);
            pattern.FindCloth();
            return pattern;
        }

        // scale: saddle size on this animal, in the animal's own units. lift: how high the seat's dip stands above the coat's top.
        // up and forward: the back's directions as the animal stands idle, given in the pose of this mesh. The saddle is rigid on the seat's bone, and
        // that bone may be turned a few degrees between the stored pose and the idle one, so laying it along the mesh's own axes would leave it askew.
        public TackMeshData Fit(TackSourceMesh animal, PoseVector3 seat, PoseVector3 up, PoseVector3 forward, int seatBone, float scale, float lift, out string failure)
        {
            failure = Check(animal?.Positions, animal?.Triangles);
            if (failure == null && (animal.BoneIndices == null || animal.BoneWeights == null || animal.BoneIndices.Length != animal.Positions.Length / 3 * 4 ||
                animal.BoneWeights.Length != animal.BoneIndices.Length)) failure = "the body mesh has no bone weights";
            if (failure == null && (!seat.IsFinite || seatBone < 0 || !(scale > 0.01f) || scale > 10f || !(lift >= 0f) || lift > 3f)) failure = "the saddle's place is out of bounds";
            if (failure == null && (!up.IsFinite || !forward.IsFinite || up.Magnitude < 0.5f || forward.Magnitude < 0.5f || PoseVector3.Cross(up.Normalized, forward.Normalized).Magnitude < 0.5f)) failure = "the back has no direction";
            if (failure != null) return null;
            BarebackSeatSolver.BackFrame(up, forward, out var right, out up, out forward);
            var body = Centred(animal.Positions, seat);
            for (var i = 0; i < body.Length; i += 3)
            {
                var point = new PoseVector3(body[i], body[i + 1], body[i + 2]);
                body[i] = PoseVector3.Dot(point, right); body[i + 1] = PoseVector3.Dot(point, up); body[i + 2] = PoseVector3.Dot(point, forward);
            }
            var coat = new Coat(body, animal.Triangles, 0.75f);
            var map = new Dictionary<int, int>();
            var v = new List<float>(); var uv = new List<float>(); var follow = new List<float>(); var tris = new List<int>();
            for (var t = 0; t < triangles.Length; t++)
            {
                var source = triangles[t]; var isSoft = softTriangle[t / 3];
                if (!map.TryGetValue(source, out var target))
                {
                    float x = positions[source * 3] * scale, y = positions[source * 3 + 1] * scale + lift, z = positions[source * 3 + 2] * scale;
                    var width = coat.HalfWidth(y, z, x >= 0f);
                    if (width > 0f) x = (x >= 0f ? 1f : -1f) * Math.Max(Math.Abs(x), width + scale * offsets[source] + Clearance);
                    target = v.Count / 3; map[source] = target;
                    v.Add(x); v.Add(y); v.Add(z); uv.Add(uvs[source * 2]); uv.Add(uvs[source * 2 + 1]);
                    follow.Add(isSoft ? Smooth((-y - RigidDepth) / (FollowingDepth - RigidDepth)) : 0f);
                }
                tris.Add(target);
            }
            var saddleEnd = v.Count / 3;
            AddPad(coat, scale, lift, v, uv, follow, tris);
            foreach (var value in v) if (float.IsNaN(value) || float.IsInfinity(value)) { failure = "a saddle point is not finite"; return null; }
            var data = new TackMeshData { Uvs = uv.ToArray(), Triangles = tris.ToArray(), BackHeightAtSeat = seat.Y, SeatTopAtSeat = seat.Y + lift, PadVertexEnd = saddleEnd, SeatVertexEnd = v.Count / 3 };
            Weigh(animal, body, seatBone, v, follow, data);
            for (var i = 0; i < v.Count; i += 3) { var point = seat + right * v[i] + up * v[i + 1] + forward * v[i + 2]; v[i] = point.X; v[i + 1] = point.Y; v[i + 2] = point.Z; }
            data.Positions = v.ToArray();
            data.Normals = NormalsOf(data.Positions, data.Triangles);
            return data;
        }

        // The pad between the raised saddle and the back: its top is the horse's own back, sized and lifted with the saddle; its front and
        // rear faces go down into the coat. It shows the blanket's own cloth.
        private void AddPad(Coat coat, float scale, float lift, List<float> v, List<float> uv, List<float> follow, List<int> tris)
        {
            var x = new float[PadRows, PadColumns]; var top = new float[PadRows, PadColumns]; var low = new float[PadRows, PadColumns]; var zs = new float[PadRows];
            for (var r = 0; r < PadRows; r++)
            {
                zs[r] = scale * (PadBack + (PadFront - PadBack) * r / (PadRows - 1));
                for (var c = 0; c < PadColumns; c++)
                {
                    var across = PadHalfWidth * (2f * c / (PadColumns - 1) - 1f);
                    x[r, c] = across * scale;
                    var under = coat.Top(x[r, c], zs[r]); low[r, c] = (float.IsNaN(under) ? 0f : under) - 0.03f;
                    var above = horse.Top(across, zs[r] / scale);
                    top[r, c] = float.IsNaN(above) ? low[r, c] : Math.Max(low[r, c], lift + scale * above - 0.012f);
                }
            }
            var first = v.Count / 3;
            for (var r = 0; r < PadRows; r++) for (var c = 0; c < PadColumns; c++) Point(x[r, c], top[r, c], zs[r], c, r, v, uv, follow);
            for (var r = 0; r + 1 < PadRows; r++) for (var c = 0; c + 1 < PadColumns; c++)
            {
                var a = first + r * PadColumns + c;
                Face(a, a + 1, a + PadColumns, 1, 1f, v, tris); Face(a + 1, a + PadColumns + 1, a + PadColumns, 1, 1f, v, tris);
            }
            foreach (var r in new[] { 0, PadRows - 1 })
            {
                var start = v.Count / 3;
                for (var c = 0; c < PadColumns; c++) { Point(x[r, c], top[r, c], zs[r], c, 0, v, uv, follow); Point(x[r, c], low[r, c], zs[r], c, PadRows - 1, v, uv, follow); }
                for (var c = 0; c + 1 < PadColumns; c++)
                {
                    var a = start + 2 * c; var outward = r == 0 ? -1f : 1f;
                    Face(a, a + 2, a + 1, 2, outward, v, tris); Face(a + 2, a + 3, a + 1, 2, outward, v, tris);
                }
            }
        }

        private void Point(float px, float py, float pz, int column, int row, List<float> v, List<float> uv, List<float> follow)
        {
            v.Add(px); v.Add(py); v.Add(pz); follow.Add(0f);
            // Inside the cloth's largest triangle on the texture, away from its edges.
            float a = 0.15f + 0.35f * column / (PadColumns - 1), b = 0.15f + 0.35f * row / (PadRows - 1), rest = 1f - a - b;
            uv.Add(a * clothU[0] + b * clothU[1] + rest * clothU[2]); uv.Add(a * clothV[0] + b * clothV[1] + rest * clothV[2]);
        }

        // A triangle whose drawn side (Unity: cross of its edges) looks the wanted way along one axis. Faces that have no area are left out.
        private static void Face(int a, int b, int c, int axis, float wanted, List<float> v, List<int> tris)
        {
            Cross(v, a, b, c, out var nx, out var ny, out var nz);
            if (nx * nx + ny * ny + nz * nz < 1e-14f) return;
            var facing = (axis == 1 ? ny : nz) * wanted >= 0f;
            tris.Add(a); tris.Add(facing ? b : c); tris.Add(facing ? c : b);
        }

        private void FindCloth()
        {
            var largest = -1f;
            for (var t = 0; t < triangles.Length; t += 3)
            {
                if (!softTriangle[t / 3]) continue;
                int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                // The blanket shows behind the seat, low on the flank.
                if (Math.Max(positions[a * 3 + 2], Math.Max(positions[b * 3 + 2], positions[c * 3 + 2])) > -0.05f ||
                    Math.Max(positions[a * 3 + 1], Math.Max(positions[b * 3 + 1], positions[c * 3 + 1])) > -0.10f) continue;
                var area = Math.Abs((uvs[b * 2] - uvs[a * 2]) * (uvs[c * 2 + 1] - uvs[a * 2 + 1]) - (uvs[c * 2] - uvs[a * 2]) * (uvs[b * 2 + 1] - uvs[a * 2 + 1]));
                if (area <= largest) continue;
                largest = area;
                clothU[0] = uvs[a * 2]; clothU[1] = uvs[b * 2]; clothU[2] = uvs[c * 2]; clothV[0] = uvs[a * 2 + 1]; clothV[1] = uvs[b * 2 + 1]; clothV[2] = uvs[c * 2 + 1];
            }
        }

        // The saddle is rigid on the bone the rider's seat rides on; only the low edge of its flaps follows the coat beside it.
        private static void Weigh(TackSourceMesh animal, float[] body, int seatBone, List<float> v, List<float> follow, TackMeshData data)
        {
            var count = v.Count / 3; data.BoneIndices = new int[count * 4]; data.BoneWeights = new float[count * 4];
            for (var i = 0; i < count; i++)
            {
                var share = follow[i];
                data.BoneIndices[i * 4] = seatBone; data.BoneWeights[i * 4] = 1f;
                if (share <= 0f) continue;
                var nearest = 0; var best = float.MaxValue;
                for (var j = 0; j < body.Length; j += 3)
                {
                    float dx = body[j] - v[i * 3], dy = body[j + 1] - v[i * 3 + 1], dz = body[j + 2] - v[i * 3 + 2], d = dx * dx + dy * dy + dz * dz;
                    if (d < best) { best = d; nearest = j / 3; }
                }
                var anchor = 1f - share; var used = 1; var total = 0f;
                for (var w = 0; w < 4; w++)
                {
                    var weight = animal.BoneWeights[nearest * 4 + w] * share; var bone = animal.BoneIndices[nearest * 4 + w];
                    if (weight <= 0f) continue;
                    if (bone == seatBone) { anchor += weight; continue; }
                    if (used == 4) continue;
                    data.BoneIndices[i * 4 + used] = bone; data.BoneWeights[i * 4 + used] = weight; used++;
                }
                data.BoneWeights[i * 4] = anchor;
                for (var w = 0; w < 4; w++) total += data.BoneWeights[i * 4 + w];
                for (var w = 0; w < 4; w++) data.BoneWeights[i * 4 + w] /= total;
            }
        }

        private static float Smooth(float t) { t = Math.Max(0f, Math.Min(1f, t)); return t * t * (3f - 2f * t); }

        private static float[] Centred(float[] source, PoseVector3 seat)
        {
            var result = new float[source.Length];
            for (var i = 0; i < source.Length; i += 3) { result[i] = source[i] - seat.X; result[i + 1] = source[i + 1] - seat.Y; result[i + 2] = source[i + 2] - seat.Z; }
            return result;
        }

        private static string Check(float[] positions, int[] triangles)
        {
            if (positions == null || triangles == null || positions.Length < 9 || positions.Length % 3 != 0 || triangles.Length < 3 || triangles.Length % 3 != 0) return "a mesh is incomplete";
            foreach (var value in positions) if (float.IsNaN(value) || float.IsInfinity(value)) return "a mesh position is not finite";
            foreach (var index in triangles) if (index < 0 || index >= positions.Length / 3) return "a mesh triangle is out of range";
            return null;
        }

        // Pieces that touch: vertices at one place count as one, for the texture's seams split them.
        private static int[] Pieces(float[] p, int[] triangles)
        {
            var count = p.Length / 3; var parent = new int[count]; var places = new Dictionary<string, int>();
            for (var i = 0; i < count; i++)
            {
                var key = Math.Round(p[i * 3], 3) + "|" + Math.Round(p[i * 3 + 1], 3) + "|" + Math.Round(p[i * 3 + 2], 3);
                if (places.TryGetValue(key, out var first)) parent[i] = first; else { places[key] = i; parent[i] = i; }
            }
            int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
            for (var t = 0; t < triangles.Length; t += 3) { var a = Find(triangles[t]); parent[Find(triangles[t + 1])] = a; parent[Find(triangles[t + 2])] = a; }
            var result = new int[count]; for (var i = 0; i < count; i++) result[i] = Find(i);
            return result;
        }

        private static void Cross(IList<float> p, int a, int b, int c, out float x, out float y, out float z)
        {
            float ux = p[b * 3] - p[a * 3], uy = p[b * 3 + 1] - p[a * 3 + 1], uz = p[b * 3 + 2] - p[a * 3 + 2], wx = p[c * 3] - p[a * 3], wy = p[c * 3 + 1] - p[a * 3 + 1], wz = p[c * 3 + 2] - p[a * 3 + 2];
            x = uy * wz - uz * wy; y = uz * wx - ux * wz; z = ux * wy - uy * wx;
        }

        internal static float[] NormalsOf(float[] p, int[] triangles)
        {
            var n = new float[p.Length];
            for (var t = 0; t < triangles.Length; t += 3)
            {
                Cross(p, triangles[t], triangles[t + 1], triangles[t + 2], out var x, out var y, out var z);
                for (var c = 0; c < 3; c++) { var i = triangles[t + c] * 3; n[i] += x; n[i + 1] += y; n[i + 2] += z; }
            }
            for (var i = 0; i < n.Length; i += 3)
            {
                var length = (float)Math.Sqrt(n[i] * n[i] + n[i + 1] * n[i + 1] + n[i + 2] * n[i + 2]);
                if (length > 1e-12f) { n[i] /= length; n[i + 1] /= length; n[i + 2] /= length; } else n[i + 1] = 1f;
            }
            return n;
        }

        // An animal's upper body, sampled on every triangle and sorted into slices along its length.
        private sealed class Coat
        {
            private static readonly float[][] Samples =
            {
                new[] { 1f, 0f, 0f }, new[] { 0f, 1f, 0f }, new[] { 0f, 0f, 1f }, new[] { 1f / 3f, 1f / 3f, 1f / 3f }, new[] { 0.6f, 0.2f, 0.2f }, new[] { 0.2f, 0.6f, 0.2f },
                new[] { 0.2f, 0.2f, 0.6f }, new[] { 0.5f, 0.5f, 0f }, new[] { 0f, 0.5f, 0.5f }, new[] { 0.5f, 0f, 0.5f }
            };
            private readonly Dictionary<int, List<float>> slices = new Dictionary<int, List<float>>();

            internal Coat(float[] p, int[] triangles, float deepest)
            {
                for (var t = 0; t < triangles.Length; t += 3)
                    foreach (var s in Samples)
                    {
                        int a = triangles[t] * 3, b = triangles[t + 1] * 3, c = triangles[t + 2] * 3;
                        var y = s[0] * p[a + 1] + s[1] * p[b + 1] + s[2] * p[c + 1]; if (y <= -deepest) continue;
                        var z = s[0] * p[a + 2] + s[1] * p[b + 2] + s[2] * p[c + 2]; var key = Slice(z);
                        if (!slices.TryGetValue(key, out var list)) slices[key] = list = new List<float>();
                        list.Add(s[0] * p[a] + s[1] * p[b] + s[2] * p[c]); list.Add(y); list.Add(z);
                    }
            }

            private static int Slice(float z) => (int)Math.Floor(z / SliceHalfDepth);

            // The widest the coat is at or above this height, on one side, in this slice. Zero above the coat.
            internal float HalfWidth(float y, float z, bool right)
            {
                var widest = 0f;
                for (var key = Slice(z) - 1; key <= Slice(z) + 1; key++)
                {
                    if (!slices.TryGetValue(key, out var list)) continue;
                    for (var i = 0; i < list.Count; i += 3)
                        if (list[i + 1] >= y && Math.Abs(list[i + 2] - z) < SliceHalfDepth && (right ? list[i] : -list[i]) > widest) widest = Math.Abs(list[i]);
                }
                return widest;
            }

            // The coat's height at one place, or not a number beside it.
            internal float Top(float x, float z)
            {
                var top = float.NaN;
                for (var key = Slice(z) - 1; key <= Slice(z) + 1; key++)
                {
                    if (!slices.TryGetValue(key, out var list)) continue;
                    for (var i = 0; i < list.Count; i += 3)
                        if (Math.Abs(list[i + 2] - z) < SliceHalfDepth && Math.Abs(list[i] - x) < SliceHalfDepth && !(list[i + 1] <= top)) top = list[i + 1];
                }
                return top;
            }
        }
    }
}
