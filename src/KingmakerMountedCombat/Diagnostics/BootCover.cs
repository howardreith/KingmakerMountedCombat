using System;
using System.Collections.Generic;

namespace KingmakerMountedCombat.Diagnostics
{
    // How much of a boot nobody can see from its own side: a point is covered when leather or coat lies both above it and outward of it. A saddle is an open shell,
    // which has no inside, so the depth under the closed skin says nothing of a boot between its flaps: in cav08-plan-small-enlarged-01 one lay buried there while
    // every joint was outside the coat. No engine type, so that SaddleFitTests runs this very code. All places are in one frame: x across, y up, z along.
    internal sealed class BootCover
    {
        // Farther than this a face is another part of the animal, its raised tail or its turned head.
        internal const float Reach = 0.30f;
        private readonly List<float[]> faces = new List<float[]>();
        internal int Faces { get { return faces.Count; } }

        internal void Add(float[] points, int[] triangles)
        {
            if (points == null || triangles == null || points.Length % 3 != 0 || triangles.Length % 3 != 0) throw new ArgumentException("A surface needs whole points and faces.");
            for (var index = 0; index < triangles.Length; index += 3)
            {
                var face = new float[9];
                for (var corner = 0; corner < 3; corner++) for (var axis = 0; axis < 3; axis++) face[3 * corner + axis] = points[3 * triangles[index + corner] + axis];
                faces.Add(face);
            }
        }

        // How far a point is from being seen, up or outward (1: to the right, -1: to the left); zero when either way is free.
        internal float Depth(float x, float y, float z, int outward) { return Depth(faces, x, y, z, outward); }

        private static float Depth(List<float[]> faces, float x, float y, float z, int outward)
        {
            if (outward != 1 && outward != -1) throw new ArgumentException("A boot needs its side.");
            float up = float.MaxValue, beside = float.MaxValue;
            foreach (var face in faces)
            {
                if (z < face[2] && z < face[5] && z < face[8] || z > face[2] && z > face[5] && z > face[8]) continue;
                float hit;
                if (Meets(face, 0, 1, x, z, out hit) && hit > y) up = Math.Min(up, hit - y);
                if (Meets(face, 1, 0, y, z, out hit) && (hit - x) * outward > 0f) beside = Math.Min(beside, (hit - x) * outward);
            }
            return up > Reach || beside > Reach ? 0f : Math.Min(up, beside);
        }

        // The faces that any of these points can meet within reach. A dog and its saddle have some 4,700, and to ask each of them for each of 160 points
        // held a slow machine at 17 frames a second, so that 25 seconds of the game did not fit into 40 of the clock (run 52676898056).
        private List<float[]> Near(IList<float[]> points)
        {
            var low = new[] { float.MaxValue, float.MaxValue, float.MaxValue }; var high = new[] { float.MinValue, float.MinValue, float.MinValue };
            foreach (var point in points) for (var axis = 0; axis < 3; axis++) { low[axis] = Math.Min(low[axis], point[axis]); high[axis] = Math.Max(high[axis], point[axis]); }
            for (var axis = 0; axis < 3; axis++) { low[axis] -= Reach + 0.001f; high[axis] += Reach + 0.001f; }
            var near = new List<float[]>();
            foreach (var face in faces)
            {
                var apart = false;
                for (var axis = 0; axis < 3 && !apart; axis++)
                    apart = face[axis] < low[axis] && face[3 + axis] < low[axis] && face[6 + axis] < low[axis] || face[axis] > high[axis] && face[3 + axis] > high[axis] && face[6 + axis] > high[axis];
                if (!apart) near.Add(face);
            }
            return near;
        }

        // Points, those covered by more than two centimetres of the world, and the deepest. The scale turns the frame's measure into metres.
        internal float[] Boot(IList<float[]> points, int outward, float scale)
        {
            float covered = 0f, deepest = 0f; var near = Near(points);
            foreach (var point in points)
            {
                var depth = Depth(near, point[0], point[1], point[2], outward) * scale;
                if (depth > 0.02f) covered++;
                deepest = Math.Max(deepest, depth);
            }
            return new[] { points.Count, covered, deepest };
        }

        // Where the line along one axis through (first, z) meets a face.
        private static bool Meets(float[] face, int first, int along, float at, float z, out float hit)
        {
            float a1 = face[first], a2 = face[2], b1 = face[3 + first], b2 = face[5], c1 = face[6 + first], c2 = face[8]; hit = 0f;
            var whole = (b2 - c2) * (a1 - c1) + (c1 - b1) * (a2 - c2);
            if (whole > -1e-12f && whole < 1e-12f) return false;
            var u = ((b2 - c2) * (at - c1) + (c1 - b1) * (z - c2)) / whole; var v = ((c2 - a2) * (at - c1) + (a1 - c1) * (z - c2)) / whole;
            if (u < 0f || v < 0f || u + v > 1f) return false;
            hit = u * face[along] + v * face[3 + along] + (1f - u - v) * face[6 + along];
            return true;
        }
    }

    // The looks between two observations: the worst share of either boot, and the least of what each look was made with. A look without the saddle or without
    // a boot covers nothing and proves nothing, so the reader has to see that none was (Codex, walk-fix round 15).
    internal sealed class BootCoverWatch
    {
        internal int Frames, LeastLeather, LeastCoat;
        internal readonly int[] LeastPoints = new int[2];
        internal readonly double[] Covered = new double[2];
        internal readonly string[] At = new string[2];

        internal void Add(int leather, int coat, int[] points, int[] covered, string where)
        {
            LeastLeather = Frames == 0 ? leather : Math.Min(LeastLeather, leather); LeastCoat = Frames == 0 ? coat : Math.Min(LeastCoat, coat);
            for (var side = 0; side < 2; side++)
            {
                var share = points[side] == 0 ? 1d : (double)covered[side] / points[side];
                LeastPoints[side] = Frames == 0 ? points[side] : Math.Min(LeastPoints[side], points[side]);
                if (Frames == 0 || share > Covered[side]) { Covered[side] = share; At[side] = where; }
            }
            Frames++;
        }
    }
}
