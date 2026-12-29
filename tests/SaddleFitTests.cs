using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // The saddle cut from a horse's tack and laid on another back, on synthetic bodies, and the rider's legs in it. How it looks on the
    // installed models is native and visual evidence (docs/MOUNT-SADDLES.md).
    internal static class SaddleFitTests
    {
        internal static void Register(TestRunner runner)
        {
            runner.Run("a saddle keeps seat, flaps, bags and bedroll of the horse's tack and leaves reins, girth, bridle and stirrups", Cut);
            runner.Run("a saddle laid on a wider back lies outside its coat, stands at its lift and is rigid on the seat's bone", Fits);
            runner.Run("a saddle lies along the back it is given, not along the model's own axes", Turned);
            runner.Run("a saddle is refused on bodies it cannot read, never half built", Refuses);
            runner.Run("the bone weights of a body that cannot be read come out of its drawn shape, or not at all", DrawnWeights);
            runner.Run("a rider in a saddle keeps its thighs forward and its feet beside the coat, for every body on every size of Bear and Boar", Legs);
            runner.Run("resized riders keep their own leg proportions and boots clear of the companion", ResizedLegs);
            runner.Run("a boot in the saddle keeps its sole along the back whatever the animation does to the foot", FlatBoots);
            runner.Run("a rider's boots follow a swaying back without jumps", SmoothLegs);
            runner.Run("a rider moves over to another saddle without a jump while its animal grows", EasedSaddle);
            runner.Run("a reduced rider's legs follow the loss and return of a saddle", ReducedRiderTransition);
            runner.Run("a rider in a saddle spreads its legs far less than the same rider bareback", LessSpread);
        }

        private static void DrawnWeights()
        {
            // Forty-one bones, as the Monitor Lizard has; each point on one to four of them.
            const int bones = 41, count = 300; var random = new Random(7); var rest = new float[count * 3]; var truth = new float[count, bones];
            for (var i = 0; i < rest.Length; i++) rest[i] = (float)(random.NextDouble() * 3 - 1.5);
            for (var p = 0; p < count; p++)
            {
                var held = Enumerable.Range(0, bones).OrderBy(_ => random.Next()).Take(1 + p % 4).ToArray(); var parts = held.Select(_ => 0.1 + random.NextDouble()).ToArray();
                for (var h = 0; h < held.Length; h++) truth[p, held[h]] = (float)(parts[h] / parts.Sum());
            }
            Func<float[][]> drawn = () => Enumerable.Range(0, (bones + 2) / 3).Select(g => { var shape = (float[])rest.Clone(); for (var p = 0; p < count; p++) for (var a = 0; a < 3 && g * 3 + a < bones; a++) shape[p * 3 + a] += truth[p, g * 3 + a]; return shape; }).ToArray();
            int[] index; float[] weight;
            TestRunner.True(SkinWeights.Solve(rest, drawn(), bones, out index, out weight) == null, "A sound drawn shape was refused.");
            for (var p = 0; p < count; p++)
            {
                var found = new float[bones]; for (var k = 0; k < 4; k++) found[index[p * 4 + k]] += weight[p * 4 + k];
                for (var b = 0; b < bones; b++) TestRunner.True(Math.Abs(found[b] - truth[p, b]) < 0.0001f, "Point " + p + " has another weight on bone " + b + ".");
                TestRunner.True(weight[p * 4] >= weight[p * 4 + 1] && weight[p * 4 + 1] >= weight[p * 4 + 2] && weight[p * 4 + 2] >= weight[p * 4 + 3], "The strongest bone is not first.");
            }
            Action<string, Func<float[][], float[][]>> refused = (what, change) => { TestRunner.True(SkinWeights.Solve(rest, change(drawn()), bones, out index, out weight) != null && index == null && weight == null, "Taken: " + what + "."); };
            refused("a shape that never moved", m => m.Select(_ => (float[])rest.Clone()).ToArray());
            refused("a missing shape", m => m.Take(m.Length - 1).ToArray());
            refused("a shorter shape", m => { m[3] = m[3].Take(9).ToArray(); return m; });
            refused("a point that is no number", m => { m[2][10] = float.NaN; return m; });
            refused("a point that jumps", m => { m[2][10] += 0.5f; return m; });
            refused("a point on five bones", m => { var held = Enumerable.Range(0, bones).Where(b => truth[3, b] > 0f).ToArray(); var free = Enumerable.Range(0, bones).First(b => truth[3, b] == 0f); m[held[0] / 3][9 + held[0] % 3] -= 0.05f; m[free / 3][9 + free % 3] += 0.05f; return m; });
        }

        // A barrel along z, its top at the origin's height: half width follows a circle.
        private static TackSourceMesh Barrel(float radius, float top)
        {
            var p = new List<float>(); var t = new List<int>(); const int around = 24, along = 25;
            for (var r = 0; r < along; r++) for (var c = 0; c < around; c++)
            {
                var angle = 2.0 * Math.PI * c / around;
                p.Add((float)(radius * Math.Sin(angle))); p.Add((float)(top - radius + radius * Math.Cos(angle))); p.Add(-1.2f + 0.1f * r);
            }
            for (var r = 0; r + 1 < along; r++) for (var c = 0; c < around; c++)
            {
                int a = r * around + c, b = r * around + (c + 1) % around; t.AddRange(new[] { a, b, a + around, b, b + around, a + around });
            }
            var count = p.Count / 3;
            return new TackSourceMesh { Positions = p.ToArray(), Triangles = t.ToArray(), BoneIndices = Enumerable.Range(0, count * 4).Select(i => i % 4 == 0 ? 2 : 0).ToArray(),
                BoneWeights = Enumerable.Range(0, count * 4).Select(i => i % 4 == 0 ? 1f : 0f).ToArray() };
        }

        // Sheets: a saddle with reins and girth in one piece, one pack behind it, and a loose piece at the head.
        private static SaddleSourceMesh Tack(float top)
        {
            var p = new List<float>(); var uv = new List<float>(); var t = new List<int>();
            Action<int, int, Func<float, float, float[]>> sheet = (rows, columns, at) =>
            {
                var first = p.Count / 3;
                for (var r = 0; r <= rows; r++) for (var c = 0; c <= columns; c++) { p.AddRange(at((float)r / rows, (float)c / columns)); uv.Add((float)r / rows); uv.Add((float)c / columns); }
                for (var r = 0; r < rows; r++) for (var c = 0; c < columns; c++) { var a = first + r * (columns + 1) + c; t.AddRange(new[] { a, a + columns + 1, a + 1, a + 1, a + columns + 1, a + columns + 2 }); }
            };
            // Draped from flank to flank; it runs on to z 0.9, which is the reins, and down to 0.7 below the top, which is the girth.
            sheet(26, 12, (r, c) => { var side = 2f * c - 1f; return new[] { side * 0.34f, top + 0.05f - 0.75f * side * side, -0.4f + 1.3f * r }; });
            sheet(10, 6, (r, c) => new[] { -0.2f + 0.4f * c, top + 0.1f, -0.38f + 0.2f * r });
            sheet(8, 8, (r, c) => new[] { -0.1f + 0.2f * c, top + 0.3f, 1.2f + 0.2f * r });
            return new SaddleSourceMesh { Positions = p.ToArray(), Uvs = uv.ToArray(), Triangles = t.ToArray() };
        }

        private static readonly PoseVector3 HorseSeat = new PoseVector3(0f, 1.8f, 0.2f);
        private static SaddlePattern Pattern()
        {
            string failure;
            var body = Barrel(0.3f, 1.75f); var tack = Tack(1.75f);
            for (var i = 2; i < tack.Positions.Length; i += 3) tack.Positions[i] += 0.2f;
            var pattern = SaddlePattern.Cut(body, tack, HorseSeat, out failure);
            TestRunner.True(pattern != null && failure == null, "The pattern was refused: " + failure);
            return pattern;
        }

        private static void Cut()
        {
            var pattern = Pattern(); var all = Tack(1.75f).Triangles.Length / 3;
            TestRunner.True(pattern.TriangleCount > 200 && pattern.TriangleCount < all - 128 - 150, "The cut kept " + pattern.TriangleCount + " of " + all + " triangles.");
            string failure;
            var fit = pattern.Fit(Barrel(0.3f, 1.75f), HorseSeat, Up, Ahead, 1, 1f, 0f, out failure);
            for (var i = 0; i < fit.PadVertexEnd; i++)
                TestRunner.True(fit.Positions[i * 3 + 2] - HorseSeat.Z < 0.4f && fit.Positions[i * 3 + 1] - HorseSeat.Y > -0.45f, "Reins, girth or bridle came along.");
        }

        private static void Fits()
        {
            var pattern = Pattern(); var seat = new PoseVector3(0.02f, 1.2f, -0.7f); string failure;
            foreach (var radius in new[] { 0.35f, 0.5f, 0.8f }) foreach (var scale in new[] { 0.36f, 0.55f, 0.9f })
            {
                var body = Barrel(radius, 1.2f); for (var i = 0; i < body.Positions.Length; i += 3) body.Positions[i] += 0.02f;
                var lift = 0.3f * scale; var fit = pattern.Fit(body, seat, Up, Ahead, 1, scale, lift, out failure);
                TestRunner.True(fit != null, "The saddle was refused: " + failure);
                TestRunner.Equal(fit.VertexCount * 4, fit.BoneWeights.Length, "Weights are incomplete.");
                TestRunner.True(Math.Abs(fit.SeatTopAtSeat - 1.2f - lift) < 0.0001f, "The seat is not at its lift.");
                var following = 0;
                for (var i = 0; i < fit.VertexCount; i++)
                {
                    var sum = 0f; for (var w = 0; w < 4; w++) { sum += fit.BoneWeights[i * 4 + w]; TestRunner.True(fit.BoneWeights[i * 4 + w] >= 0f, "A weight is negative."); }
                    TestRunner.True(Math.Abs(sum - 1f) < 0.0001f, "Weights do not sum to one."); TestRunner.Equal(1, fit.BoneIndices[i * 4], "The seat's bone is not first.");
                    float x = fit.Positions[i * 3] - seat.X, depth = seat.Y - fit.Positions[i * 3 + 1];
                    if (depth <= 0.02f) TestRunner.True(fit.BoneWeights[i * 4] == 1f, "The seat bends.");
                    if (fit.BoneWeights[i * 4] < 1f) following++;
                    // The twenty-four sided barrel lies up to a hundredth inside its circle.
                    if (i < fit.PadVertexEnd && depth > 0.03f && depth < radius)
                        TestRunner.True(Math.Abs(x) >= Math.Sqrt(radius * radius - (radius - depth) * (radius - depth)) - 0.10f * radius, "Leather lies in the coat at depth " + depth + ".");
                }
                foreach (var value in fit.Positions.Concat(fit.Normals).Concat(fit.Uvs)) TestRunner.True(!float.IsNaN(value) && !float.IsInfinity(value), "A value is not finite.");
                TestRunner.True(fit.SeatVertexEnd == fit.VertexCount && fit.PadVertexEnd < fit.VertexCount, "The pad is missing.");
                // The evidence tells front from rear by it.
                var blanket = Enumerable.Range(fit.PadVertexEnd, fit.VertexCount - fit.PadVertexEnd).Average(i => (double)fit.Positions[i * 3 + 2]) - seat.Z;
                TestRunner.True(Math.Abs(blanket / scale + 0.08) < 0.005, "The blanket's middle is " + blanket / scale + " ahead of the seat.");
                var again = pattern.Fit(body, seat, Up, Ahead, 1, scale, lift, out failure);
                TestRunner.True(fit.Positions.SequenceEqual(again.Positions), "Two fits of one animal differ.");
            }
        }

        private static void Turned()
        {
            // The Boar's back is turned about 7 degrees between its stored pose and its idle one. The same turned animal must get the same saddle, turned.
            string failure; var pattern = Pattern(); var seat = new PoseVector3(0f, 1.2f, 0f); var straight = Barrel(0.5f, 1.2f); var turned = Barrel(0.5f, 1.2f);
            float sin = (float)Math.Sin(0.12), cos = (float)Math.Cos(0.12);
            Func<float, float, float[]> turn = (x, z) => new[] { x * cos + z * sin, z * cos - x * sin };
            for (var i = 0; i < turned.Positions.Length; i += 3) { var p = turn(turned.Positions[i], turned.Positions[i + 2]); turned.Positions[i] = p[0]; turned.Positions[i + 2] = p[1]; }
            var ahead = turn(0f, 1f); var one = pattern.Fit(straight, seat, Up, Ahead, 1, 0.6f, 0.18f, out failure); var two = pattern.Fit(turned, seat, Up, new PoseVector3(ahead[0], 0f, ahead[1]), 1, 0.6f, 0.18f, out failure);
            for (var i = 0; i < one.Positions.Length; i += 3)
            {
                var p = turn(one.Positions[i], one.Positions[i + 2]);
                TestRunner.True(Math.Abs(p[0] - two.Positions[i]) < 0.002f && Math.Abs(one.Positions[i + 1] - two.Positions[i + 1]) < 0.002f && Math.Abs(p[1] - two.Positions[i + 2]) < 0.002f, "The saddle did not turn with its animal at " + i / 3 + ".");
            }
        }

        private static void Refuses()
        {
            string failure; var pattern = Pattern(); var body = Barrel(0.4f, 1.2f);
            TestRunner.True(SaddlePattern.Cut(null, Tack(1.75f), HorseSeat, out failure) == null && failure != null, "No horse was accepted.");
            TestRunner.True(SaddlePattern.Cut(body, new SaddleSourceMesh { Positions = body.Positions, Triangles = body.Triangles }, HorseSeat, out failure) == null && failure != null, "Tack without a texture was accepted.");
            TestRunner.True(SaddlePattern.Cut(body, new SaddleSourceMesh { Positions = body.Positions, Triangles = body.Triangles, Uvs = new float[body.Positions.Length / 3 * 2] }, HorseSeat, out failure) == null && failure != null, "Another model was accepted as tack.");
            TestRunner.True(pattern.Fit(null, HorseSeat, Up, Ahead, 0, 1f, 0f, out failure) == null && failure != null, "No animal was accepted.");
            TestRunner.True(pattern.Fit(body, HorseSeat, Up, Ahead, -1, 1f, 0f, out failure) == null && failure != null, "A missing bone was accepted.");
            TestRunner.True(pattern.Fit(body, HorseSeat, Up, Ahead, 0, float.NaN, 0f, out failure) == null && failure != null, "A size that is no number was accepted.");
            TestRunner.True(pattern.Fit(body, HorseSeat, Up, Ahead, 0, 1f, float.NaN, out failure) == null && failure != null, "A lift that is no number was accepted.");
            TestRunner.True(pattern.Fit(body, HorseSeat, Up, Up, 0, 1f, 0f, out failure) == null && failure != null, "A back without a direction was accepted.");
            body.Positions[4] = float.PositiveInfinity;
            TestRunner.True(pattern.Fit(body, HorseSeat, Up, Ahead, 0, 1f, 0f, out failure) == null && failure != null, "An endless body was accepted.");
        }

        // Thigh, shin and hip width in metres, as measured in the game (docs/BEAR-BOAR-SEATS.json, the elf from the left-handed plans): human, elf, dwarf,
        // Halfling, Halfling woman, Gnome, Gnome woman. The last four are Small.
        private const int FirstSmall = 3;
        private static readonly BarebackSeatProfile[] Backs = { MountedRiderPoseProfiles.BearBack, MountedRiderPoseProfiles.BoarBack, StockCompanionMounts.DogBack, StockCompanionMounts.WolfBack,
            StockCompanionMounts.ElkBack, StockCompanionMounts.SmilodonBack, StockCompanionMounts.LeopardBack, StockCompanionMounts.MonitorLizardBack };
        private static readonly float[][] Rigs = { new[] { 0.404f, 0.431f, 0.236f }, new[] { 0.465f, 0.493f, 0.214f }, new[] { 0.251f, 0.251f, 0.275f }, new[] { 0.170f, 0.181f, 0.117f },
            new[] { 0.154f, 0.170f, 0.124f }, new[] { 0.224f, 0.240f, 0.112f }, new[] { 0.214f, 0.237f, 0.135f } };
        private static readonly PoseVector3 Right = new PoseVector3(1f, 0f, 0f), Up = new PoseVector3(0f, 1f, 0f), Ahead = new PoseVector3(0f, 0f, 1f);

        private static void Legs()
        {
            foreach (var back in Backs) for (var rig = 0; rig < Rigs.Length; rig++) foreach (var scale in new[] { 1f, 1f / 0.66f, 1f / 0.4356f })
            {
                var small = rig >= FirstSmall; float thigh = Rigs[rig][0] / scale, shin = Rigs[rig][1] / scale, half = 0.5f * Rigs[rig][2] / scale; var top = new PoseVector3(0.01f, 1.2f, -0.3f);
                var hips = SaddleSeat.HipCentre(top, Up, Ahead, SaddleSeat.WorldScale(small) / scale, thigh);
                TestRunner.True(Math.Abs((hips.Y - top.Y) * scale - 0.3f * SaddleSeat.WorldScale(small) - 0.3f * Rigs[rig][0]) < 0.0001f, "The seat's height changed with the animal's size.");
                PoseVector3 knee, foot, otherKnee, otherFoot;
                SaddleSeat.Leg(back, top, Right, Up, Ahead, new PoseVector3(hips.X + half, hips.Y, hips.Z), 1f, SaddleSeat.WorldScale(small) / scale, thigh, shin, 2f * half, out knee, out foot);
                SaddleSeat.Leg(back, top, Right, Up, Ahead, new PoseVector3(hips.X - half, hips.Y, hips.Z), -1f, SaddleSeat.WorldScale(small) / scale, thigh, shin, 2f * half, out otherKnee, out otherFoot);
                TestRunner.True(Math.Abs((hips.Z - top.Z) * scale + 0.06f * SaddleSeat.WorldScale(small)) < 0.0001f, "The hips are not behind the seat's dip.");
                var hip = new PoseVector3(hips.X + half, hips.Y, hips.Z);
                TestRunner.True(Math.Abs((knee - hip).Magnitude - thigh) < 0.001f * thigh && Math.Abs((foot - knee).Magnitude - shin) < 0.001f * shin, "A limb changed its length.");
                TestRunner.True(knee.Z - hip.Z > 0.6f * thigh && knee.Y <= hip.Y + 0.0001f && foot.Y < knee.Y, "The knee is not forward or the foot not below it.");
                // The boot reaches below the ankle: the first dwarf in a saddle stood 13 cm deep in the Bear's back because only the ankle was kept out.
                // Toes reach ahead of it, where the Boar's back climbs: a Halfling's lay 10 cm deep there.
                var depth = top.Y - foot.Y + back.SoleDropFraction * 2f * half + (rig < 2 ? 0f : back.RiseAhead) * Math.Max(0f, foot.Z - top.Z + 0.6f * shin);
                TestRunner.True(depth < 0f || foot.X - top.X >= back.HalfWidthAt(depth), "A boot lies in the coat: rig " + rig + " scale " + scale + ".");
                TestRunner.True(Math.Abs(foot.X - top.X + (otherFoot.X - top.X)) < 0.0001f && Math.Abs(foot.Y - otherFoot.Y) < 0.0001f && Math.Abs(knee.Z - otherKnee.Z) < 0.0001f, "The legs are not mirror images.");
            }
        }

        private static void ResizedLegs()
        {
            foreach (var back in Backs) for (var rig = 0; rig < Rigs.Length; rig++)
            {
                var small = rig >= FirstSmall;
                var natural = small ? 3 : 4;
                var ordinaryMount = back == StockCompanionMounts.LeopardBack ? 3 : 4;
                // The saddle is fitted to the original rider. While mounted it can be worn at any of these legal sizes.
                for (var current = 0; current < 8; current++)
                for (var pet = Math.Max(natural, current) + 1; pet <= 8; pet++)
                {
                    var growth = (float)Math.Pow(1f / 0.66f, current - natural);
                    var scale = (float)Math.Pow(1f / 0.66f, pet - ordinaryMount);
                    var saddle = SaddleSeat.WorldScale(small) / scale;
                    float thigh = Rigs[rig][0] * growth / scale, shin = Rigs[rig][1] * growth / scale, width = Rigs[rig][2] * growth / scale;
                    var top = new PoseVector3();
                    var hip = SaddleSeat.HipCentre(top, Up, Ahead, saddle, thigh) + Right * (0.5f * width);
                    SaddleSeat.Leg(back, top, Right, Up, Ahead, hip, 1f, saddle, thigh, shin, width, growth, saddle, out var knee, out var foot);
                    var depth = -foot.Y + back.SoleDropFraction * width + (rig < 2 ? 0f : back.RiseAhead) * Math.Max(0f, foot.Z + 0.6f * shin);
                    var where = back.AnchorBoneName + " rig " + rig + " rider " + current + " on " + pet;
                    TestRunner.True(depth < 0f || foot.X >= back.HalfWidthAt(depth), "A resized boot lies in the coat: " + where);
                    TestRunner.True(Math.Abs((knee - hip).Magnitude - thigh) < 0.001f * thigh &&
                        Math.Abs((foot - knee).Magnitude - shin) < 0.001f * shin, "A resized limb changed length: " + where);
                }
            }
        }

        private static void FlatBoots()
        {
            double sin = Math.Sin(31.0 * Math.PI / 180.0);
            foreach (var side in new[] { 1f, -1f }) foreach (var tilt in new[] { 0.0, 35.0 })
            {
                PoseVector3 right, up, ahead; var t = tilt * Math.PI / 180.0; BarebackSeatSolver.BackFrame(new PoseVector3(0f, (float)Math.Cos(t), (float)-Math.Sin(t)), Ahead, out right, out up, out ahead);
                // Standing flat, on tiptoe in a sword stroke, toes in the air, turned in, turned far out, straight down, backward.
                foreach (var toes in new[] { ahead - up * 0.6f, ahead * -0.2f - up, ahead * 0.3f - up, ahead + up * 0.5f, ahead - right * (side * 0.8f), ahead * 0.2f + right * side, up * -1f, ahead * -1f })
                {
                    PoseVector3 level; float turn; var along = SaddleSeat.ToesAlong(toes, right, up, ahead, side, out level, out turn); var outward = Math.Atan2(PoseVector3.Dot(along, right) * side, PoseVector3.Dot(along, ahead)) * 180.0 / Math.PI;
                    TestRunner.True(Math.Abs(along.Magnitude - 1f) < 0.0001f && Math.Abs(PoseVector3.Dot(along, up) + sin) < 0.0001, "A sole does not lie along the back.");
                    TestRunner.True(outward > -0.01 && outward < 35.01, "A boot points " + outward + " degrees outward.");
                }
                // A boot that already lies flat and points a little outward is left as it is.
                var flat = ahead * (float)(Math.Cos(31.0 * Math.PI / 180.0) * Math.Cos(0.3)) + right * (float)(side * Math.Cos(31.0 * Math.PI / 180.0) * Math.Sin(0.3)) - up * (float)sin;
                PoseVector3 same; float none;
                TestRunner.True((SaddleSeat.ToesAlong(flat, right, up, ahead, side, out same, out none) - flat).Magnitude < 0.0001f && Math.Abs(none) < 0.01f, "A flat boot was turned.");
                // Any heading with any lift of the heel: the two turns bring the toes where they are said to go, the sole ends flat, and nothing jumps on the way round.
                // With the toes near straight down, and past it, a boot that points behind its leg cannot be told from one lifted over: there it faces ahead.
                foreach (var lift in new[] { -60, -31, 0, 20, 28, 45, 58, 60, 75 })
                {
                    var last = new PoseVector3(); var widest = lift > 28 ? 800 : 1800;
                    for (var step = -widest; step <= widest; step++)
                    {
                        double h = step * Math.PI / 1800.0, drop = (31.0 + lift) * Math.PI / 180.0; var heading = ahead * (float)Math.Cos(h) + right * (float)(side * Math.Sin(h));
                        PoseVector3 toes = heading * (float)Math.Cos(drop) - up * (float)Math.Sin(drop), sole = up * (float)Math.Cos(lift * Math.PI / 180.0) + heading * (float)Math.Sin(lift * Math.PI / 180.0), level; float turn;
                        var along = SaddleSeat.ToesAlong(toes, right, up, ahead, side, out level, out turn);
                        var across = PoseVector3.Cross(toes, level); var angle = Math.Atan2(across.Magnitude, PoseVector3.Dot(toes, level));
                        Func<PoseVector3, PoseVector3> both = v => Turned(across.Magnitude < 0.00001f ? v : Turned(v, across * (1f / across.Magnitude), angle), up, turn * Math.PI / 180.0);
                        TestRunner.True((both(toes) - along).Magnitude < 0.001f, "The two turns do not end where the boot should point: heading " + step * 0.1 + ", lift " + lift + ".");
                        TestRunner.True((both(sole) - up).Magnitude < 0.001f, "A sole ends askew at heading " + step * 0.1 + " and lift " + lift + ".");
                        TestRunner.True(step == -widest || (along - last).Magnitude < 0.005f, "A boot jumps at heading " + step * 0.1 + ".");
                        last = along;
                    }
                }
            }
        }

        private static PoseVector3 Turned(PoseVector3 v, PoseVector3 axis, double angle) =>
            v * (float)Math.Cos(angle) + PoseVector3.Cross(axis, v) * (float)Math.Sin(angle) + axis * (float)(PoseVector3.Dot(axis, v) * (1.0 - Math.Cos(angle)));

        private static void EasedSaddle()
        {
            TestRunner.True(SaddleSeat.Ease(0f, 0.9f, 0.01f) == 0.9f && SaddleSeat.Ease(0.9f, 0f, 0.01f) == 0f && SaddleSeat.Ease(0.9f, 0.6f, 0f) == 0.9f && SaddleSeat.Ease(0.9f, 0.899f, 0.01f) == 0.899f, "A first saddle, none, a pause or a small rest is wrong.");
            // A saddle fitted to the next size replaces the old one while the animal is still growing.
            // A rider already enlarged one category needs a correspondingly larger animal at the start.
            foreach (var back in Backs) for (var rig = 0; rig < Rigs.Length; rig++)
            foreach (var change in new[] { 0, 1, -1 })
            {
                var small = rig >= FirstSmall;
                var growth = (float)Math.Pow(1f / 0.66f, change);
                var before = (small ? 1f : 1f / 0.66f) * Math.Max(1f, growth);
                var drawn = before * 1.2f; var after = before / 0.66f;
                var fitted = SaddleSeat.WorldScale(small);
                float size = fitted / before * drawn, goal = fitted / after * drawn;
                float thigh = Rigs[rig][0] * growth / drawn, shin = Rigs[rig][1] * growth / drawn, width = Rigs[rig][2] * growth / drawn;
                var last = new PoseVector3(); var frames = 0;
                var top = new PoseVector3();
                for (; frames < 200; frames++)
                {
                    var hip = SaddleSeat.HipCentre(top, Up, Ahead, size / drawn, thigh) + Right * (0.5f * width);
                    SaddleSeat.Leg(back, top, Right, Up, Ahead, hip, 1f, size / drawn, thigh, shin, width, growth, fitted / drawn, out var knee, out var foot);
                    var step = (foot - last).Magnitude * drawn;
                    TestRunner.True(frames == 0 || step < 0.07f, "A foot moves " + step + " m in one frame of a changing saddle: rig " + rig + ", growth " + growth + ".");
                    var depth = -foot.Y + back.SoleDropFraction * width + (rig < 2 ? 0f : back.RiseAhead) * Math.Max(0f, foot.Z + 0.6f * shin);
                    TestRunner.True(depth < 0f || foot.X >= back.HalfWidthAt(depth), "A boot enters the coat during a saddle change: rig " + rig + ", growth " + growth + ".");
                    last = foot; if (size == goal) break; size = SaddleSeat.Ease(size, goal, 1f / 60f);
                }
                TestRunner.True(frames > 5 && frames < 60, "The rider needs " + frames + " frames for another saddle.");
            }
        }

        private static void ReducedRiderTransition()
        {
            const float growth = 0.66f, drawn = 1.2f;
            var top = new PoseVector3();
            foreach (var back in Backs) foreach (var angle in new[] { -25, 0, 25 }) for (var rig = 0; rig < FirstSmall; rig++)
            {
                var radians = angle * Math.PI / 180;
                BarebackSeatSolver.BackFrame(new PoseVector3((float)Math.Sin(radians), (float)Math.Cos(radians), 0f), Ahead,
                    out var right, out var up, out var forward);
                float thigh = Rigs[rig][0] * growth / drawn, shin = Rigs[rig][1] * growth / drawn, width = Rigs[rig][2] * growth / drawn;
                var worn = SaddleSeat.MediumScale * growth * drawn;
                var seat = new SaddleTransition();
                var hip = Right * (0.5f * width);
                var bare = BarebackSeatSolver.HipCentre(back, top, thigh) + hip;
                var seated = SaddleSeat.HipCentre(top, up, forward, worn / drawn, thigh) + hip;
                var lastFoot = top; var lastKnee = top;
                for (var frame = 0; frame <= 32; frame++)
                {
                    seat.Advance(frame == 0 || frame > 16 ? worn : 0f, true, 1f / 60f);
                    if (frame == 0 || frame == 16 || frame == 32)
                        TestRunner.True(seat.Share == (frame == 16 ? 0f : 1f), "The rider did not reach the intended seat.");
                    var now = bare + (seated - bare) * seat.Share;
                    PoseVector3 hint, foot;
                    if (seat.Share > 0f)
                        SaddleSeat.Leg(back, top, right, up, forward, now, 1f, seat.Size / drawn, thigh, shin, width,
                            growth, SaddleSeat.MediumScale / drawn, out hint, out foot, seat.Share);
                    else
                    {
                        foot = BarebackSeatSolver.FootTarget(back, top, right, up, forward, now, thigh + shin, width);
                        hint = BarebackSeatSolver.KneeHint(back, top, right, up, forward, now, thigh + shin);
                    }
                    var solved = TwoBonePoseSolver.Solve(now * drawn, foot * drawn, hint * drawn, thigh * drawn, shin * drawn);
                    TestRunner.True(!solved.TargetClamped && (frame == 0 || (solved.Target - lastFoot).Magnitude < 0.07f &&
                        (solved.Joint - lastKnee).Magnitude < 0.07f), "A leg jumped or could not reach the new seat.");
                    var depth = back.SoleDropFraction * width - PoseVector3.Dot(foot, up);
                    TestRunner.True(depth <= 0f || (back.HalfWidthAt(depth) - PoseVector3.Dot(foot, right)) * drawn <= 0.03f,
                        "A boot passed through the flank.");
                    lastFoot = solved.Target; lastKnee = solved.Joint;
                }
            }
        }

        private static void SmoothLegs()
        {
            // A back sways by some degrees as the animal breathes and walks. The boots must follow without jumps.
            foreach (var back in Backs) for (var rig = 0; rig < Rigs.Length; rig++)
            {
                var small = rig >= FirstSmall; var scale = small ? 1f : 1f / 0.66f; float thigh = Rigs[rig][0] / scale, shin = Rigs[rig][1] / scale, half = 0.5f * Rigs[rig][2] / scale, level = 0f; var last = new PoseVector3();
                for (var step = -500; step <= 500; step++)
                {
                    var tilt = step * 0.1 * Math.PI / 180.0; PoseVector3 right, up, ahead, knee, foot;
                    BarebackSeatSolver.BackFrame(new PoseVector3((float)Math.Sin(tilt), (float)Math.Cos(tilt), 0f), Ahead, out right, out up, out ahead);
                    var hips = SaddleSeat.HipCentre(new PoseVector3(), up, ahead, SaddleSeat.WorldScale(small) / scale, thigh);
                    var hip = new PoseVector3(hips.X + half, hips.Y, hips.Z);
                    SaddleSeat.Leg(back, new PoseVector3(), right, up, ahead, hip, 1f, SaddleSeat.WorldScale(small) / scale, thigh, shin, 2f * half, out knee, out foot);
                    if (step > -500) TestRunner.True((foot - last).Magnitude * scale < 0.02f, "The boot jumps " + (foot - last).Magnitude * scale + " m in a tenth of a degree at " + step * 0.1 + ": rig " + rig + ".");
                    last = foot;
                    // Its own side of the hips, also when the back has rolled so far that both hip joints stand over one half of it.
                    TestRunner.True(PoseVector3.Dot(foot - hip, right) > 0f, "A leg went to the other side at " + step * 0.1 + ": rig " + rig + ".");
                    // The thigh keeps its angle to the back: tied to the hip's present height, one knee went up while the other went down.
                    var slope = PoseVector3.Dot(knee - hip, up) / thigh; if (step == -500) level = slope;
                    TestRunner.True(Math.Abs(slope - level) < 0.001f, "The thigh pumps while the back rolls: rig " + rig + " at " + step * 0.1 + ".");
                }
            }
        }

        private static void LessSpread()
        {
            // The angle between the two lines from hip joint to foot, seen from ahead, for every pair the size rule allows. The owner's pictures of
            // 25 December show the bareback one: 106 degrees for a human on a Large Bear, 119 for a Halfling on a Medium Boar. The least gain is an elf's on a
            // Boar, 86 to 74, which was never a split. Until the measured rigs stood here the least gain asked was 15 degrees, met by an elf that does not exist.
            foreach (var back in Backs) for (var rig = 0; rig < Rigs.Length; rig++) foreach (var scale in new[] { 1f, 1f / 0.66f, 1f / 0.4356f })
            {
                var small = rig >= FirstSmall; if (!small && scale == 1f) continue;
                float thigh = Rigs[rig][0] / scale, shin = Rigs[rig][1] / scale, half = 0.5f * Rigs[rig][2] / scale; var top = new PoseVector3(0f, 1.2f, 0f);
                var bare = BarebackSeatSolver.HipCentre(back, top, thigh);
                var before = Spread(new PoseVector3(half, bare.Y, bare.Z), BarebackSeatSolver.FootTarget(back, top, new PoseVector3(half, bare.Y, bare.Z), 1f, thigh + shin, 2f * half));
                var hips = SaddleSeat.HipCentre(top, Up, Ahead, SaddleSeat.WorldScale(small) / scale, thigh); var hip = new PoseVector3(half, hips.Y, hips.Z); PoseVector3 knee, foot;
                SaddleSeat.Leg(back, top, Right, Up, Ahead, hip, 1f, SaddleSeat.WorldScale(small) / scale, thigh, shin, 2f * half, out knee, out foot);
                var after = Spread(hip, foot);
                // A Huge animal needs a mod whose growth adds up (Call of the Wild); its back is so broad that a human still sits at 98 degrees.
                // The Elk's and the Leopard's backs are so narrow that nobody's legs are split on them bareback either: there is nothing to gain below 65 degrees.
                TestRunner.True(after < (scale > 2f ? 99.0 : 88.0) && (after < before - 10.0 || after < 65.0 && (back == StockCompanionMounts.ElkBack || back == StockCompanionMounts.LeopardBack)), "Rig " + rig + " at scale " + scale + " spreads " + after + " degrees, bareback " + before + ".");
            }
        }

        private static double Spread(PoseVector3 hip, PoseVector3 foot) { return 2.0 * Math.Atan2(foot.X - hip.X, hip.Y - foot.Y) * 180.0 / Math.PI; }
    }
}
