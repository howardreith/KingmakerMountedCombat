using System;

namespace KingmakerMountedCombat.Domain
{
    // How far two triangles in space are apart, zero where they cross. Fixture evidence: an antler against the drawn rider.
    // Points alone do not tell: a tine can pass through a cheek between two of its own corners.
    public static class TriangleGap
    {
        public static float Between(PoseVector3[] first, PoseVector3[] second)
        {
            if (first == null || second == null || first.Length != 3 || second.Length != 3) throw new ArgumentException("Two triangles are compared");
            var nearest = float.MaxValue;
            for (var edge = 0; edge < 3; edge++)
            {
                PoseVector3 from = first[edge], to = first[(edge + 1) % 3], otherFrom = second[edge], otherTo = second[(edge + 1) % 3];
                if (Cuts(from, to, second) || Cuts(otherFrom, otherTo, first)) return 0f;
                nearest = Math.Min(nearest, Math.Min(ToTriangle(from, second), ToTriangle(otherFrom, first)));
                for (var other = 0; other < 3; other++) nearest = Math.Min(nearest, Segments(from, to, second[other], second[(other + 1) % 3]));
            }
            return nearest;
        }

        // The part of a triangle at or above a height along up, measured from a point: none, one or two triangles.
        public static PoseVector3[][] Above(PoseVector3[] triangle, PoseVector3 from, PoseVector3 up, float height)
        {
            var kept = new System.Collections.Generic.List<PoseVector3>();
            for (var corner = 0; corner < 3; corner++)
            {
                PoseVector3 here = triangle[corner], next = triangle[(corner + 1) % 3];
                float a = PoseVector3.Dot(here - from, up) - height, b = PoseVector3.Dot(next - from, up) - height;
                if (a >= 0f) kept.Add(here);
                if (a >= 0f != b >= 0f) kept.Add(here + (next - here) * (a / (a - b)));
            }
            if (kept.Count < 3) return new PoseVector3[0][];
            return kept.Count == 3 ? new[] { kept.ToArray() } : new[] { new[] { kept[0], kept[1], kept[2] }, new[] { kept[0], kept[2], kept[3] } };
        }

        private static bool Cuts(PoseVector3 from, PoseVector3 to, PoseVector3[] triangle)
        {
            var along = to - from; var edge1 = triangle[1] - triangle[0]; var edge2 = triangle[2] - triangle[0];
            var h = PoseVector3.Cross(along, edge2); var det = PoseVector3.Dot(edge1, h);
            // In one plane, or without an area: the distances of the edges and corners decide.
            if (Math.Abs(det) < 1e-14f) return false;
            var start = from - triangle[0]; var u = PoseVector3.Dot(start, h) / det; if (u < 0f || u > 1f) return false;
            var q = PoseVector3.Cross(start, edge1); var v = PoseVector3.Dot(along, q) / det; if (v < 0f || u + v > 1f) return false;
            var t = PoseVector3.Dot(edge2, q) / det; return t >= 0f && t <= 1f;
        }

        // The distance to the triangle's own face; beside the face the edges are nearer, and those Segments measures.
        private static float ToTriangle(PoseVector3 point, PoseVector3[] triangle)
        {
            var edge1 = triangle[1] - triangle[0]; var edge2 = triangle[2] - triangle[0]; var normal = PoseVector3.Cross(edge1, edge2); var area = normal.SqrMagnitude;
            if (area < 1e-20f) return float.MaxValue;
            var from = point - triangle[0];
            var v = PoseVector3.Dot(PoseVector3.Cross(from, edge2), normal) / area; var w = PoseVector3.Dot(PoseVector3.Cross(edge1, from), normal) / area;
            return v < 0f || w < 0f || v + w > 1f ? float.MaxValue : (float)(Math.Abs(PoseVector3.Dot(from, normal)) / Math.Sqrt(area));
        }

        private static float Segments(PoseVector3 a, PoseVector3 b, PoseVector3 c, PoseVector3 d)
        {
            var one = b - a; var two = d - c; var between = a - c; float aa = one.SqrMagnitude, ee = two.SqrMagnitude, f = PoseVector3.Dot(two, between), s, t;
            if (aa <= 1e-14f && ee <= 1e-14f) return between.Magnitude;
            if (aa <= 1e-14f) { s = 0f; t = Clamp(f / ee); }
            else
            {
                var cc = PoseVector3.Dot(one, between);
                if (ee <= 1e-14f) { t = 0f; s = Clamp(-cc / aa); }
                else
                {
                    var bb = PoseVector3.Dot(one, two); var denominator = aa * ee - bb * bb;
                    s = denominator > 1e-14f ? Clamp((bb * f - cc * ee) / denominator) : 0f; t = (bb * s + f) / ee;
                    if (t < 0f) { t = 0f; s = Clamp(-cc / aa); } else if (t > 1f) { t = 1f; s = Clamp((bb - cc) / aa); }
                }
            }
            return ((a + one * s) - (c + two * t)).Magnitude;
        }

        private static float Clamp(float value) => value < 0f ? 0f : value > 1f ? 1f : value;
    }
}
