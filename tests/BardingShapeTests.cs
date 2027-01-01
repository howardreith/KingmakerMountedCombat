using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // The drawn barding, on a made-up animal: a round trunk with four legs, a neck and a head. How it looks on the installed models is native and visual
    // evidence (docs/missions/barding).
    internal static class BardingShapeTests
    {
        private const int Trunk = 1, Head = 2, Leg = 3, Bones = 5;
        private const float Radius = 0.35f;
        private static readonly PoseVector3 Back = new PoseVector3(0.1f, 1.6f, -0.2f), Up = new PoseVector3(0f, 1f, 0f), Ahead = new PoseVector3(0f, 0f, 1f);
        private static readonly BardingCut Cut = new BardingCut(-0.9f, 0.6f, -0.35f, -0.75f, -0.15f, -0.68f, 0.35f);
        private static readonly BardingStyle[] Styles = { BardingStyle.Light, BardingStyle.Medium, BardingStyle.Heavy };

        internal static void Register(TestRunner runner)
        {
            runner.Run("barding hangs outside the coat, on the animal's bones, in three shapes that are told apart", Shapes);
            runner.Run("barding leaves the saddle and the rider's thighs free, and covers the back of an animal nobody sits on", Opening);
            runner.Run("barding takes its measure from the trunk, never from the head, and from the place it is given", Measure);
            runner.Run("barding is refused on a body it cannot read, never half made", Refuses);
            runner.Run("a suit's look follows its class, magic changes nothing, and the three named suits are their own", Looks);
            runner.Run("every animal that may wear barding has a place for it, and no other has", Places);
            runner.Run("the surfaces are whole, opaque, the same each time, and seven different ones", Surfaces);
        }

        private static TackSourceMesh Animal(float bigHead = 0.16f)
        {
            var p = new List<float>(); var t = new List<int>(); var bone = new List<int>();
            Action<float, float, float, float, float, float, int> ball = (x, y, z, rx, ry, rz, on) =>
            {
                var first = p.Count / 3; const int around = 24, rows = 16;
                for (var r = 0; r <= rows; r++) for (var c = 0; c < around; c++)
                {
                    double a = Math.PI * r / rows, b = 2.0 * Math.PI * c / around;
                    // Blunt at both ends, as a trunk is.
                    var wide = Math.Pow(Math.Sin(a), 0.5);
                    p.Add(Back.X + x + rx * (float)(wide * Math.Sin(b))); p.Add(Back.Y + y + ry * (float)(wide * Math.Cos(b))); p.Add(Back.Z + z + rz * (float)Math.Cos(a)); bone.Add(on);
                }
                for (var r = 0; r < rows; r++) for (var c = 0; c < around; c++)
                {
                    int i = first + r * around + c, j = first + r * around + (c + 1) % around; t.AddRange(new[] { i, j, i + around, j, j + around, i + around });
                }
            };
            ball(0f, -Radius, -0.15f, Radius, Radius, 1f, Trunk); ball(0f, 0.15f, 1f, bigHead, bigHead, bigHead * 1.6f, Head);
            foreach (var x in new[] { -0.18f, 0.18f }) foreach (var z in new[] { -0.8f, 0.45f }) ball(x, -1f, z, 0.08f, 0.5f, 0.08f, Leg);
            return new TackSourceMesh { Positions = p.ToArray(), Triangles = t.ToArray(), BoneIndices = bone.SelectMany(b => new[] { b, 0, 0, 0 }).ToArray(), BoneWeights = bone.SelectMany(_ => new[] { 1f, 0f, 0f, 0f }).ToArray() };
        }

        private static bool[] Heads => Enumerable.Range(0, Bones).Select(b => b == Head).ToArray();
        private static TackMeshData Make(BardingStyle style, float saddle = 0.8f, TackSourceMesh animal = null)
        {
            var data = BardingShape.Build(animal ?? Animal(), Heads, Back, Up, Ahead, Cut, style, saddle, Bones, out var failure);
            TestRunner.True(data != null && failure == null, style + " was refused: " + failure); return data;
        }
        private static IEnumerable<PoseVector3> Points(TackMeshData data) { for (var i = 0; i < data.Positions.Length; i += 3) yield return new PoseVector3(data.Positions[i] - Back.X, data.Positions[i + 1] - Back.Y, data.Positions[i + 2] - Back.Z); }

        private static void Shapes()
        {
            var made = Styles.Select(style => Make(style)).ToArray();
            foreach (var data in made)
            {
                var count = data.VertexCount;
                TestRunner.True(count > 1000 && count < 12000, "An armor of " + count + " points.");
                TestRunner.True(data.Triangles.Length % 3 == 0 && data.Triangles.All(i => i >= 0 && i < count) && data.Normals.Length == count * 3 && data.Uvs.Length == count * 2, "The mesh is not whole.");
                TestRunner.True(data.Positions.Concat(data.Normals).Concat(data.Uvs).All(v => !float.IsNaN(v) && !float.IsInfinity(v)), "A value is no number.");
                for (var i = 0; i < count; i++)
                {
                    TestRunner.True(Math.Abs(Enumerable.Range(0, 4).Sum(k => data.BoneWeights[i * 4 + k]) - 1f) < 0.001f, "A point is held by more or less than one whole.");
                    for (var k = 0; k < 4; k++) TestRunner.True(data.BoneWeights[i * 4 + k] <= 0f || data.BoneIndices[i * 4 + k] != Head, "A point hangs on the head.");
                    TestRunner.True(data.Uvs[i * 2 + 1] >= 0f && data.Uvs[i * 2 + 1] <= 1f, "A point is off its picture.");
                    var length = Math.Sqrt(data.Normals[i * 3] * data.Normals[i * 3] + data.Normals[i * 3 + 1] * data.Normals[i * 3 + 1] + data.Normals[i * 3 + 2] * data.Normals[i * 3 + 2]);
                    TestRunner.True(Math.Abs(length - 1.0) < 0.01, "A direction is not of length one.");
                }
                // Over the long middle of the trunk, above its widest place, nothing lies under the coat nor far from it.
                foreach (var q in Points(data).Where(q => q.Z > -0.6f && q.Z < 0.2f && q.Y > -Radius))
                {
                    var wide = Math.Sqrt(Math.Sqrt(1.0 - Math.Pow(q.Z + 0.15f, 2.0))); var far = Math.Sqrt(q.X * q.X + (q.Y + Radius) * (q.Y + Radius));
                    TestRunner.True(far > Radius * wide - 0.012 && far < Radius * wide + 0.12, "A point lies " + (far - Radius * wide).ToString("F3") + " from the coat at " + q.Z.ToString("F2") + ".");
                }
            }
            TestRunner.True(made.Select(data => data.VertexCount).Distinct().Count() == 3, "Two kinds have the same shape.");
            var hem = made.Select(data => Points(data).Where(q => q.Z > -0.6f && q.Z < 0.1f).Min(q => q.Y)).ToArray();
            TestRunner.True(hem[0] > hem[2] + 0.05f && hem[0] > hem[1] + 0.05f, "Leather hangs as low as metal.");
            var again = Make(BardingStyle.Heavy); TestRunner.True(again.Positions.SequenceEqual(made[2].Positions) && again.BoneWeights.SequenceEqual(made[2].BoneWeights), "The same animal got another armor.");
        }

        private static void Opening()
        {
            foreach (var style in Styles)
            {
                Func<TackMeshData, float, int> over = (data, saddle) => Points(data).Count(q => q.Z > -0.40f * saddle && q.Z < 0.31f * saddle && Math.Abs(q.X) < 0.25f && q.Y > -0.25f);
                TestRunner.Equal(0, over(Make(style, 0.8f), 0.8f), style + " under the saddle");
                TestRunner.True(over(Make(style, 0f), 0.8f) > 40, style + " leaves the bare back of an animal nobody sits on open.");
            }
        }

        private static void Measure()
        {
            foreach (var style in Styles)
            {
                var plain = Make(style); var big = Make(style, 0.8f, Animal(0.45f));
                TestRunner.True(plain.Positions.SequenceEqual(big.Positions), style + " was measured on the head.");
                // Turned and moved as a whole, the armor goes along.
                var animal = Animal(); var turned = (float[])animal.Positions.Clone();
                for (var i = 0; i < turned.Length; i += 3) { turned[i] = animal.Positions[i + 2] + 3f; turned[i + 1] = animal.Positions[i + 1] - 1f; turned[i + 2] = -animal.Positions[i]; }
                var moved = BardingShape.Build(new TackSourceMesh { Positions = turned, Triangles = animal.Triangles, BoneIndices = animal.BoneIndices, BoneWeights = animal.BoneWeights }, Heads,
                    new PoseVector3(Back.Z + 3f, Back.Y - 1f, -Back.X), Up, new PoseVector3(1f, 0f, 0f), Cut, style, 0.8f, Bones, out _);
                TestRunner.Equal(plain.VertexCount, moved.VertexCount, "Points of the turned armor");
                for (var i = 0; i < plain.Positions.Length; i += 3)
                    TestRunner.True(Math.Abs(moved.Positions[i] - plain.Positions[i + 2] - 3f) < 0.002f && Math.Abs(moved.Positions[i + 1] - plain.Positions[i + 1] + 1f) < 0.002f && Math.Abs(moved.Positions[i + 2] + plain.Positions[i]) < 0.002f, "The armor did not turn with the animal.");
            }
        }

        private static void Refuses()
        {
            Action<string, Func<TackSourceMesh, TackSourceMesh>, BardingCut, float> no = (what, change, cut, saddle) =>
            {
                foreach (var style in Styles)
                {
                    var data = BardingShape.Build(change(Animal()), Heads, Back, Up, Ahead, cut, style, saddle, Bones, out var failure);
                    TestRunner.True(data == null && !string.IsNullOrEmpty(failure), "Taken: " + what + ".");
                }
            };
            no("no body", _ => null, Cut, 0.8f); no("a body without weights", m => { m.BoneWeights = null; return m; }, Cut, 0.8f);
            no("a point that is no number", m => { m.Positions[4] = float.NaN; return m; }, Cut, 0.8f); no("a bone that is not there", m => { m.BoneIndices[0] = Bones; return m; }, Cut, 0.8f);
            no("a triangle that is not there", m => { m.Triangles[0] = m.Positions.Length; return m; }, Cut, 0.8f); no("no cut", m => m, null, 0.8f);
            no("a cut inside out", m => m, new BardingCut(0.6f, -0.9f, -0.35f, -0.75f, -0.15f, -0.68f, 0.35f), 0.8f); no("a cut behind the animal", m => m, new BardingCut(-4f, -3f, -0.35f, -0.75f, -0.15f, -0.68f, -3.2f), 0.8f);
            no("a saddle of no size", m => m, Cut, float.NaN);
            var lost = BardingShape.Build(Animal(), Heads, Back, Up, Up, Cut, BardingStyle.Light, 0.8f, Bones, out var why); TestRunner.True(lost == null && why != null, "Taken: a back without a direction.");
            var all = BardingShape.Build(Animal(), Enumerable.Repeat(true, Bones).ToArray(), Back, Up, Ahead, Cut, BardingStyle.Light, 0.8f, Bones, out why); TestRunner.True(all == null && why != null, "Taken: an animal that is all head.");
        }

        private static void Looks()
        {
            Func<string, BardingLook> look = key => BardingLook.Of(BardingBlueprintIds.Guid(key));
            TestRunner.Equal(29, BardingSuits.All.Count(suit => look(suit.Key) != null), "Suits with a look");
            foreach (var suit in BardingSuits.All) TestRunner.Equal(new[] { BardingStyle.Light, BardingStyle.Light, BardingStyle.Medium, BardingStyle.Heavy }[suit.Group], look(suit.Key).Style, suit.Key);
            foreach (var kind in new[] { "StuddedLeather", "ChainShirt", "Breastplate", "FullPlate" }) for (var magic = 1; magic < 6; magic++) TestRunner.Equal(look(kind).Pattern, look(kind + "." + magic).Pattern, kind + " with magic");
            var named = new[] { "Stagrunner", "Cartguard", "LastOutrider", "KingsCourier" }.Select(key => look(key).Pattern).ToArray();
            TestRunner.True(named.Distinct().Count() == 4 && !BardingSuits.Ordinary.Any(suit => named.Contains(look(suit.Key).Pattern)), "A named suit looks like another one.");
            TestRunner.True(BardingLook.Of(null) == null && BardingLook.Of("9f76e9a3353e914479c5ddb4b4a82fb4") == null && BardingLook.Of(BardingBlueprintIds.Guid("Training")) == null, "Something else than a suit has a look.");
        }

        private static void Places()
        {
            TestRunner.Equal(12, BardingWearerPolicy.UnitGuids.Count(guid => BardingFits.Of(guid) != null), "Animals with a place for barding");
            foreach (var guid in BardingWearerPolicy.UnitGuids)
            {
                var fit = BardingFits.Of(guid);
                TestRunner.True(fit.Cut.IsSound && fit.Cut.Size > 0.3f && fit.Cut.Size < 1.5f && fit.Saddle > 0.3f && fit.Saddle <= 1f && !string.IsNullOrEmpty(fit.Anchor), guid + " has no sound place.");
                TestRunner.True(Math.Abs(fit.Up.Magnitude - 1f) < 0.01f && Math.Abs(fit.Forward.Magnitude - 1f) < 0.01f && Math.Abs(PoseVector3.Dot(fit.Up, fit.Forward)) < 0.03f, guid + " has a crooked back.");
                // Room for the saddle inside the armor, and armor before and behind it.
                TestRunner.True(-0.43f * fit.Saddle > fit.Cut.Rear && 0.34f * fit.Saddle < fit.Cut.Front, guid + " has no armor beside its saddle.");
            }
            // The two dogs have one body and two places: what one of them wears is never cut for the other. The two wolves have one place.
            BardingBodyFit stock = BardingFits.Of("918939943bf32ba4a95470ea696c2ba5"), riding = BardingFits.Of("b7a14f25d3c94e0d8e6f1a2c5d90e431");
            TestRunner.True(!ReferenceEquals(stock, riding) && stock.Anchor != riding.Anchor && BardingWearerPolicy.UnitGuids.Select(BardingFits.Of).Distinct().Count() == 11 && ReferenceEquals(BardingFits.Of("eab864d9ca3415644a792792fd81bf87"), BardingFits.Of("ef4e6551044872b4cb99dff10f707971")), "Two kinds share a place, or two wolves do not.");
            // Only the Mammoth never has a saddle: its back is closed until somebody sits there. Every other one opens for its saddle, ridden or not, and for a rider who sits there without one (a reduced rider on an animal too small for a saddle).
            foreach (var guid in BardingWearerPolicy.UnitGuids)
            {
                var fit = BardingFits.Of(guid); var bare = guid == "e7aa96d15a45238438ae4cfb476f6bb9"; TestRunner.True(fit.Bareback == bare, guid + ": is it without a saddle?");
                TestRunner.True(fit.Opening(false, false) == 0f && fit.Opening(true, true) == fit.Saddle && fit.Opening(true, false) == (bare ? 0f : fit.Saddle) && fit.Opening(false, true) == fit.Saddle, guid + " opens at the wrong time.");
            }
            TestRunner.True(BardingFits.Of(null) == null && BardingFits.Of("f9df16ffd0c8cec4d99a0ae6f025a3f8") == null, "A Giant Centipede has a place for barding.");
        }

        private static void Surfaces()
        {
            var patterns = (BardingPattern[])Enum.GetValues(typeof(BardingPattern)); const int size = BardingPaint.Size;
            var drawn = patterns.Select(BardingPaint.Draw).ToArray();
            for (var k = 0; k < drawn.Length; k++)
            {
                TestRunner.Equal(size * size * 4, drawn[k].Length, patterns[k] + " is not whole");
                for (var i = 3; i < drawn[k].Length; i += 4) if (drawn[k][i] != 255) throw new InvalidOperationException(patterns[k] + " is not opaque.");
                var sum = 0L; for (var i = 0; i < drawn[k].Length; i++) if (i % 4 != 3) sum += drawn[k][i];
                var mean = sum / (3.0 * size * size); TestRunner.True(mean > 25 && mean < 190, patterns[k] + " is nearly black or white: " + mean.ToString("F0"));
                for (var other = 0; other < k; other++) { var far = 0L; for (var i = 0; i < drawn[k].Length; i += 5) far += Math.Abs(drawn[k][i] - drawn[other][i]); TestRunner.True(far / (drawn[k].Length / 5.0) > 5, patterns[k] + " looks like " + patterns[other]); }
            }
            TestRunner.True(BardingPaint.Draw(BardingPattern.Mail).SequenceEqual(drawn[(int)BardingPattern.Mail]), "The same surface came out differently.");
        }
    }
}
