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
            runner.Run("a boot judged by the faces near it is judged as by all of them", BootCoverNear);
            runner.Run("the Riding Dog's saddle hides no boot of a rider it has outgrown, and the recorded poses in which it did are told from it", OutgrownDog);
            runner.Run("a rider's boots stay out of the Riding Dog's coat while it looks about on the alert, and the released seat is told from it", AlertRidingDog);
            runner.Run("a rider of any size the mod lets ride keeps its feet within reach of its legs on the Riding Dog", OutgrownDogExtremes);
            runner.Run("no leg is thrown on a rolling Riding Dog while rider or Dog change their size", OutgrownDogRolling);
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

        // The Riding Dog's saddle as an open shell, and the coat below its edge, from a handful of measured places: half width and height, one outline along the whole of it. A shell has no inside.
        private static readonly float[][] Leather = { new[] { 0f, 0.08f }, new[] { 0.05f, 0.08f }, new[] { 0.10f, 0.03f }, new[] { 0.155f, 0f }, new[] { 0.185f, -0.03f }, new[] { 0.208f, -0.06f }, new[] { 0.23f, -0.10f }, new[] { 0.24f, -0.14f }, new[] { 0.244f, -0.18f }, new[] { 0.27f, -0.24f }, new[] { 0.32f, -0.32f }, new[] { 0.36f, -0.40f } };
        private static readonly Diagnostics.BootCover Leathers = Shell();
        private static Diagnostics.BootCover Shell()
        {
            var points = new List<float>(); var faces = new List<int>();
            for (var side = -1; side <= 1; side += 2)
            {
                var first = points.Count / 3;
                foreach (var z in new[] { -0.22f, 0f, 0.21f }) foreach (var place in Leather) points.AddRange(new[] { side * place[0], place[1], z });
                for (var row = 0; row < 2; row++) for (var at = 0; at + 1 < Leather.Length; at++) { var a = first + row * Leather.Length + at; var b = a + Leather.Length; faces.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b }); }
            }
            var cover = new Diagnostics.BootCover(); cover.Add(points.ToArray(), faces.ToArray()); return cover;
        }
        // A Halfling's drawn boot from the ankle to the toes, its toes 31 degrees down and turned outward by so much. One share: how many points are covered by two centimetres.
        private static float Covered(PoseVector3 ankle, int side, float outward, float mount, float rider = 1f, float tilt = 0f)
        {
            var points = new List<float[]>(); float sine = (float)Math.Sin(outward * Math.PI / 180), cosine = (float)Math.Cos(outward * Math.PI / 180), tiltSine = (float)Math.Sin(tilt * Math.PI / 180), tiltCosine = (float)Math.Cos(tilt * Math.PI / 180);
            for (var along = -0.02f; along <= 0.1401f; along += 0.01f) for (var across = -0.025f; across <= 0.0251f; across += 0.0125f) for (var down = 0.02f; down <= 0.0601f; down += 0.01f)
            {
                float x = side * along * sine + across * cosine, y = -Math.Max(down, along * 0.6f);
                points.Add(new[] { ankle.X + (x * tiltCosine + y * tiltSine) * rider / mount, ankle.Y + (y * tiltCosine - x * tiltSine) * rider / mount, ankle.Z + (along * cosine - side * across * sine) * rider / mount });
            }
            var seen = Leathers.Boot(points, side, mount); return seen[1] / seen[0];
        }

        // The usual leg places of the four declared Small bodies on the Riding Dog, and how high they sit over its back.
        private static readonly string[] DogBodies = { "small-halfling-male-ridingdog-v1", "small-halfling-female-ridingdog-v1", "small-gnome-male-ridingdog-v1", "small-gnome-female-ridingdog-v1" };

        // One leg as the adapter solves it, in the frame of a level mount root, its back rolled: ankle and knee from the hip joint in world metres, and how much of the boot is covered.
        // The toes start from the animation's heading and level; as far as the leg is over the saddle they point along the back, never inward and at most 35 degrees outward.
        private static float DogLeg(int body, float mount, float rider, float spacing, float lean, float roll, int side, float heading, bool look, out PoseVector3 knee, out PoseVector3 foot, bool released = false)
        {
            var part = rider / mount; var rig = Rigs[FirstSmall + body]; var leg = side < 0 ? DogPoses[body].LeftLeg : DogPoses[body].RightLeg;
            var turn = roll * (float)Math.PI / 180f; var right = new PoseVector3((float)Math.Cos(turn), (float)Math.Sin(turn), 0f); var up = new PoseVector3(-(float)Math.Sin(turn), (float)Math.Cos(turn), 0f);
            var hip = up * (0.025f + (body < 2 ? 0.135f : 0.155f) * part) + new PoseVector3(lean * part + side * 0.5f * spacing * part, side * 0.5f * lean * part, 0.01f);
            var growth = GrownMountSeat.Proportion(mount, rider, 1f); var share = SaddleSeat.OutgrownTurn(growth);
            var seat = up * (0.025f + (body < 2 ? 0.135f : 0.155f) * part) + new PoseVector3(0f, 0f, 0.01f);
            var target = SaddleSeat.OnLeather(SaddleSeat.FootFromSeat(leg.FootTargetFromThigh * part, hip, seat, 0f), hip, new PoseVector3(), right, up, new PoseVector3(0f, 0f, 1f), side, (rig[0] + rig[1]) * part, growth, hip + leg.FootTargetFromThigh * part);
            if (released) target = hip + leg.FootTargetFromThigh * part; // 0.3.9 at the ordinary size: the foot hung from its own hip joint. None of today's foot calculation is asked.
            var solved = TwoBonePoseSolver.Solve(hip, target, hip + leg.KneeHintFromThigh * part, rig[0] * part, rig[1] * part);
            knee = (solved.Joint - hip) * mount; foot = (solved.Target - hip) * mount;
            return look ? Covered(new PoseVector3(PoseVector3.Dot(solved.Target, right), PoseVector3.Dot(solved.Target, up), solved.Target.Z), side,
                heading * (1f - share) + Math.Max(0f, Math.Min(35f, heading)) * share, mount, rider, roll * (1f - share)) : 0f;
        }
        private static readonly MountedRiderPoseProfile[] DogPoses = DogBodies.Select(id => MountedRiderProfileCatalog.Small.Single(profile => profile.Body.ProfileId == id).Pose).ToArray();

        // The most of this boot that is hidden while the pair has its ordinary proportion, at either size of the Dog and up to the end of the ordinary band. Never more than a quarter, or than
        // the released seat hid in the same pose.
        // Each pose counts once, however often and with however many sizes the loops below come back to it.
        private static readonly HashSet<string> hiddenNow = new HashSet<string>(), hiddenBefore = new HashSet<string>();
        private static float HiddenAtUsual(int body, float spacing, float lean, float roll, int side, float heading)
        {
            const float grown = 1f / 0.66f; PoseVector3 knee, foot; float most = 0f, before = 0f;
            foreach (var size in new[] { new[] { 1f, 1f }, new[] { 1.005f, 1f }, new[] { grown, grown }, new[] { grown, grown / 1.005f } })
            {
                most = Math.Max(most, DogLeg(body, size[0], size[1], spacing, lean, roll, side, heading, true, out knee, out foot));
                before = Math.Max(before, DogLeg(body, size[0], size[1], spacing, lean, roll, side, heading, true, out knee, out foot, true));
            }
            // On a level or slightly rolled back no boot is hidden at all. Rolled by eight degrees with the hips stuck to it, which no clip of the Dog does (there the hips stay upright), some are, on
            // both seats, and not always the same ones: those are counted against each other (at the end of this test).
            if (Math.Abs(roll) < 8f) TestRunner.True(most <= 0.25f, DogBodies[body] + ", hips " + spacing + ", lean " + lean + ", roll " + roll + ", side " + side + ", toes " + heading + ": " + most + " of the boot is covered at the ordinary size, " + before + " on the released seat.");
            var pose = body + "/" + spacing + "/" + lean + "/" + roll + "/" + side + "/" + heading;
            if (most > 0.25f) hiddenNow.Add(pose);
            if (before > 0.25f) hiddenBefore.Add(pose);
            return most;
        }

        // The faces out of reach are left out: every point has to give what it gives against all of them.
        private static void BootCoverNear()
        {
            var random = new Random(164); Func<float, float> about = half => (float)(random.NextDouble() * 2 - 1) * half; int covered = 0, open = 0;
            for (var round = 0; round < 60; round++)
            {
                var points = new List<float>(); var faces = new List<int>();
                for (var face = 0; face < 500; face++)
                {
                    float x = about(1f), y = about(1f), z = about(1f), size = face % 10 == 0 ? 0.8f : 0.15f;
                    for (var corner = 0; corner < 3; corner++) { faces.Add(points.Count / 3); points.AddRange(new[] { x + about(size), y + about(size), z + about(size) }); }
                }
                var cover = new Diagnostics.BootCover(); cover.Add(points.ToArray(), faces.ToArray());
                float bootX = about(0.6f), bootY = about(0.6f), bootZ = about(0.6f); var boot = Enumerable.Range(0, 60).Select(_ => new[] { bootX + about(0.05f), bootY + about(0.04f), bootZ + about(0.1f) }).ToList();
                foreach (var side in new[] { -1, 1 })
                {
                    var depths = boot.Select(point => cover.Depth(point[0], point[1], point[2], side) * 1.3f).ToArray(); var seen = cover.Boot(boot, side, 1.3f);
                    TestRunner.True(seen[0] == 60f && seen[1] == depths.Count(depth => depth > 0.02f) && seen[2] == depths.Max(), "The faces near a boot do not say what all faces say.");
                    covered += (int)seen[1]; open += 60 - (int)seen[1];
                }
            }
            TestRunner.True(covered > 500 && open > 500, "The surfaces tried hide " + covered + " points and leave " + open + " open.");
        }

        // Seven moments of the installed Dog's _alert clip, the one in which it looks about and twists its back up to 26 degrees: the time, the side looked at, the frame of the back (right, up,
        // forward), its top and the torso bone in the root's frame, and how wide the coat is on that side, by height below the top (-0.28 to 0.04) and by place ahead (-0.05 to 0.35).
        // Runs 52925027333 and 52930716826 found the covered boot in this clip alone, 0.2 to 0.8 seconds in.
        private static readonly float[][] AlertDog =
        {
            new[] { 0.45f, -1f, 0.9097f, 0.11885f, 0.39789f, -0.10611f, 0.99289f, -0.05399f, -0.40148f, 0.0069f, 0.91584f, -0.1704f, 0.7894f, 0.0011f, -0.1355f, 0.6817f, -0.0204f, 0.168f, 0.176f, 0.205f, 0.239f, 0.246f, 0.256f, 0.261f, 0.261f, 0.246f, 0.182f, 0.187f, 0.207f, 0.223f, 0.239f, 0.247f, 0.252f, 0.255f, 0.241f, 0.175f, 0.185f, 0.19f, 0.205f, 0.227f, 0.24f, 0.239f, 0.235f, 0.229f, 0.16f, 0.174f, 0.176f, 0.193f, 0.21f, 0.225f, 0.226f, 0.223f, 0.214f, 0.141f, 0.149f, 0.165f, 0.178f, 0.198f, 0.208f, 0.213f, 0.213f, 0.206f, 0.122f, 0.132f, 0.14f, 0.158f, 0.177f, 0.189f, 0.197f, 0.201f, 0.195f, 0.099f, 0.107f, 0.107f, 0.134f, 0.147f, 0.173f, 0.165f, 0.177f, 0.184f, 0.046f, 0.048f, 0.078f, 0.099f, 0.109f, 0.122f, 0.137f, 0.155f, 0.156f, 0f, 0f, 0f, 0f, 0.026f, 0.057f, 0.097f, 0.109f, 0.11f },
            new[] { 0.6f, -1f, 0.9067f, 0.09825f, 0.41017f, -0.1419f, 0.98686f, 0.0773f, -0.39718f, -0.12829f, 0.90873f, -0.1953f, 0.7222f, 0.1112f, -0.1566f, 0.6196f, 0.0756f, 0.171f, 0.267f, 0.285f, 0.293f, 0.3f, 0.301f, 0.302f, 0.295f, 0.268f, 0.178f, 0.184f, 0.276f, 0.285f, 0.298f, 0.299f, 0.3f, 0.3f, 0.274f, 0.169f, 0.183f, 0.195f, 0.25f, 0.273f, 0.283f, 0.293f, 0.293f, 0.27f, 0.157f, 0.173f, 0.182f, 0.223f, 0.262f, 0.273f, 0.273f, 0.263f, 0.252f, 0.141f, 0.148f, 0.16f, 0.179f, 0.22f, 0.242f, 0.249f, 0.246f, 0.221f, 0.122f, 0.126f, 0.136f, 0.156f, 0.173f, 0.186f, 0.203f, 0.208f, 0.209f, 0.094f, 0.1f, 0.107f, 0.132f, 0.145f, 0.164f, 0.164f, 0.182f, 0.187f, 0.046f, 0.048f, 0.077f, 0.097f, 0.108f, 0.121f, 0.14f, 0.156f, 0.158f, 0f, 0f, 0f, 0f, 0.012f, 0.05f, 0.096f, 0.111f, 0.112f },
            new[] { 0.675f, -1f, 0.91532f, -0.04618f, 0.40008f, -0.01879f, 0.98743f, 0.15696f, -0.4023f, -0.15119f, 0.90294f, -0.1839f, 0.6984f, 0.1452f, -0.1584f, 0.595f, 0.101f, 0.159f, 0.28f, 0.288f, 0.296f, 0.3f, 0.301f, 0.302f, 0.297f, 0.256f, 0.168f, 0.254f, 0.29f, 0.297f, 0.303f, 0.303f, 0.305f, 0.304f, 0.27f, 0.163f, 0.17f, 0.266f, 0.291f, 0.297f, 0.307f, 0.305f, 0.303f, 0.278f, 0.153f, 0.161f, 0.186f, 0.233f, 0.271f, 0.296f, 0.294f, 0.284f, 0.252f, 0.139f, 0.147f, 0.159f, 0.18f, 0.254f, 0.269f, 0.285f, 0.252f, 0.226f, 0.121f, 0.126f, 0.135f, 0.155f, 0.172f, 0.185f, 0.206f, 0.224f, 0.216f, 0.096f, 0.102f, 0.107f, 0.132f, 0.144f, 0.163f, 0.163f, 0.182f, 0.188f, 0.05f, 0.05f, 0.077f, 0.097f, 0.107f, 0.12f, 0.14f, 0.152f, 0.155f, 0f, 0f, 0f, 0f, 0.012f, 0.05f, 0.096f, 0.112f, 0.107f },
            new[] { 0.75f, -1f, 0.91725f, -0.16197f, 0.36388f, 0.08263f, 0.97109f, 0.22398f, -0.38964f, -0.17538f, 0.90412f, -0.169f, 0.6819f, 0.1701f, -0.155f, 0.5799f, 0.1182f, 0.157f, 0.275f, 0.284f, 0.296f, 0.297f, 0.298f, 0.301f, 0.288f, 0.241f, 0.161f, 0.26f, 0.295f, 0.295f, 0.302f, 0.302f, 0.305f, 0.304f, 0.261f, 0.156f, 0.162f, 0.268f, 0.292f, 0.302f, 0.309f, 0.308f, 0.307f, 0.274f, 0.149f, 0.157f, 0.186f, 0.266f, 0.286f, 0.299f, 0.304f, 0.287f, 0.237f, 0.137f, 0.145f, 0.157f, 0.212f, 0.254f, 0.29f, 0.281f, 0.267f, 0.224f, 0.109f, 0.125f, 0.134f, 0.153f, 0.17f, 0.193f, 0.235f, 0.228f, 0.214f, 0.087f, 0.102f, 0.107f, 0.125f, 0.142f, 0.161f, 0.167f, 0.183f, 0.191f, 0.032f, 0.051f, 0.077f, 0.095f, 0.105f, 0.119f, 0.139f, 0.154f, 0.158f, 0f, 0f, 0f, 0f, 0.011f, 0.05f, 0.096f, 0.11f, 0.11f },
            new[] { 0.825f, -1f, 0.93212f, -0.13378f, 0.33653f, 0.04573f, 0.96531f, 0.25707f, -0.35925f, -0.22423f, 0.9059f, -0.163f, 0.6829f, 0.1879f, -0.1459f, 0.5835f, 0.132f, 0.158f, 0.284f, 0.29f, 0.296f, 0.299f, 0.3f, 0.294f, 0.283f, 0.247f, 0.162f, 0.276f, 0.296f, 0.301f, 0.305f, 0.306f, 0.307f, 0.296f, 0.247f, 0.157f, 0.267f, 0.282f, 0.294f, 0.303f, 0.309f, 0.309f, 0.292f, 0.261f, 0.149f, 0.157f, 0.182f, 0.285f, 0.292f, 0.305f, 0.305f, 0.309f, 0.24f, 0.137f, 0.145f, 0.155f, 0.207f, 0.267f, 0.286f, 0.278f, 0.267f, 0.233f, 0.108f, 0.125f, 0.132f, 0.151f, 0.172f, 0.19f, 0.256f, 0.226f, 0.214f, 0.095f, 0.101f, 0.106f, 0.122f, 0.139f, 0.158f, 0.175f, 0.185f, 0.194f, 0.03f, 0.05f, 0.076f, 0.093f, 0.103f, 0.117f, 0.145f, 0.155f, 0.162f, 0f, 0f, 0f, 0f, 0.01f, 0.059f, 0.095f, 0.114f, 0.119f },
            new[] { 2.1f, 1f, 0.91317f, -0.1493f, -0.37924f, 0.29572f, 0.88303f, 0.36444f, 0.28047f, -0.44494f, 0.85051f, 0.0297f, 0.7705f, 0.0888f, -0.0028f, 0.6876f, 0.0156f, 0.316f, 0.224f, 0.251f, 0.294f, 0.309f, 0.318f, 0.322f, 0.303f, 0.253f, 0.212f, 0.215f, 0.225f, 0.266f, 0.298f, 0.31f, 0.314f, 0.299f, 0.25f, 0.21f, 0.205f, 0.206f, 0.245f, 0.273f, 0.287f, 0.282f, 0.279f, 0.227f, 0.19f, 0.191f, 0.193f, 0.224f, 0.254f, 0.268f, 0.254f, 0.244f, 0.22f, 0.171f, 0.17f, 0.179f, 0.184f, 0.216f, 0.233f, 0.218f, 0.216f, 0.216f, 0.144f, 0.146f, 0.161f, 0.163f, 0.185f, 0.191f, 0.209f, 0.213f, 0.214f, 0.113f, 0.123f, 0.138f, 0.142f, 0.15f, 0.163f, 0.185f, 0.199f, 0.2f, 0.06f, 0.065f, 0.085f, 0.096f, 0.114f, 0.133f, 0.156f, 0.183f, 0.185f, 0f, 0f, 0f, 0f, 0.032f, 0.07f, 0.11f, 0.126f, 0.153f },
            new[] { 2.25f, 1f, 0.88327f, -0.04726f, -0.46647f, 0.25483f, 0.88352f, 0.39301f, 0.39356f, -0.46601f, 0.79243f, 0.0363f, 0.776f, 0.0381f, 0.0041f, 0.6949f, -0.0371f, 0.302f, 0.271f, 0.254f, 0.272f, 0.305f, 0.314f, 0.316f, 0.31f, 0.275f, 0.28f, 0.21f, 0.223f, 0.247f, 0.298f, 0.315f, 0.315f, 0.314f, 0.281f, 0.205f, 0.2f, 0.209f, 0.241f, 0.279f, 0.303f, 0.299f, 0.302f, 0.26f, 0.181f, 0.192f, 0.191f, 0.209f, 0.259f, 0.29f, 0.278f, 0.269f, 0.206f, 0.163f, 0.172f, 0.181f, 0.187f, 0.223f, 0.25f, 0.254f, 0.217f, 0.207f, 0.14f, 0.148f, 0.157f, 0.167f, 0.188f, 0.189f, 0.218f, 0.219f, 0.208f, 0.116f, 0.125f, 0.127f, 0.146f, 0.154f, 0.166f, 0.181f, 0.192f, 0.198f, 0.04f, 0.067f, 0.086f, 0.099f, 0.112f, 0.134f, 0.158f, 0.178f, 0.179f, 0f, 0f, 0f, 0f, 0.019f, 0.072f, 0.113f, 0.115f, 0.153f },
        };
        private static float AlertCoat(float[] frame, float y, float z)
        {
            float row = (y + 0.28f) / 0.04f, at = (z + 0.05f) / 0.05f; if (row < 0f || row > 8f || at < 0f || at > 8f) return 0f;
            int r = Math.Min(7, (int)row), c = Math.Min(7, (int)at); float dy = row - r, dz = at - c; Func<int, int, float> of = (i, j) => frame[17 + i * 9 + j];
            return (of(r, c) * (1f - dz) + of(r, c + 1) * dz) * (1f - dy) + (of(r + 1, c) * (1f - dz) + of(r + 1, c + 1) * dz) * dy;
        }

        // How much of the boot lies two centimetres in that coat. released: the foot as it hung from its hip joint, along the Dog's root.
        private static float AlertBoot(float[] frame, int body, float spacing, float lean, float size, bool released, out float straight)
        {
            Func<int, PoseVector3> read = at => new PoseVector3(frame[at], frame[at + 1], frame[at + 2]); var side = frame[1]; PoseVector3 right = read(2), up = read(5), forward = read(8), top = read(11);
            var rig = Rigs[FirstSmall + body]; var leg = side < 0f ? DogPoses[body].LeftLeg : DogPoses[body].RightLeg;
            // The pelvis as SeatOnBone places it: at the torso bone, as high over it as the body sits.
            var seat = read(14) + new PoseVector3(0f, (body < 2 ? 1.05f : 1.07f) - 0.77f, 0.04f); var hip = seat + new PoseVector3(lean + side * 0.5f * spacing, side * 0.5f * lean, 0.007f);
            var turn = released ? 0f : SaddleSeat.TurnOfBack(forward); var foot = released ? hip + leg.FootTargetFromThigh : SaddleSeat.FootFromSeat(leg.FootTargetFromThigh, hip, seat, turn);
            var solved = TwoBonePoseSolver.Solve(hip, foot, hip + SaddleSeat.Turned(leg.KneeHintFromThigh, turn), rig[0], rig[1]); straight = (solved.Target - hip).Magnitude / leg.FootTargetFromThigh.Magnitude;
            int covered = 0, all = 0;
            for (var along = -0.02f; along <= 0.1401f; along += 0.02f) for (var across = -0.025f; across <= 0.0251f; across += 0.025f) for (var down = 0.02f; down <= 0.0601f; down += 0.02f)
            {
                var at = solved.Target + SaddleSeat.Turned(new PoseVector3(across, -Math.Max(down, along * 0.6f), along), turn) - top; var beside = PoseVector3.Dot(at, right) * side;
                all++; if (beside > 0f && (AlertCoat(frame, PoseVector3.Dot(at, up), PoseVector3.Dot(at, forward)) - beside) * size > 0.02f) covered++;
            }
            return covered / (float)all;
        }

        private static void AlertRidingDog()
        {
            float straight, worst = 0f, worstReleased = 0f; int told = 0, looks = 0; const float grown = 1f / 0.66f;
            foreach (var frame in AlertDog) for (var body = 0; body < 4; body++) foreach (var spacing in new[] { Rigs[FirstSmall + body][2], 0.0552f, 0.0393f }) foreach (var lean in new[] { -0.039f, 0f, 0.039f }) foreach (var size in new[] { 1f, grown })
            {
                var now = AlertBoot(frame, body, spacing, lean, size, false, out straight); looks++; worst = Math.Max(worst, now);
                TestRunner.True(now <= 0.25f && straight <= 1.0001f, DogBodies[body] + " at " + frame[0] + ", hips " + spacing + ", lean " + lean + ", size " + size + ": " + now + " of the boot is covered, the leg is stretched " + straight + ".");
                var before = AlertBoot(frame, body, spacing, lean, size, true, out straight); if (before > 0.25f) told++; worstReleased = Math.Max(worstReleased, before);
            }
            TestRunner.True(looks == 504 && told > 100 && worstReleased > 0.9f, "The released seat was told in " + told + " of " + looks + " looks, " + worstReleased + " at worst: these moments no longer show the fault.");
            // The turn itself: with the back, to either side, bounded, and none on a back that stands on end.
            TestRunner.True(Math.Abs(SaddleSeat.TurnOfBack(new PoseVector3(0.5f, 0f, 0.8660254f)) - 30f) < 0.001f && Math.Abs(SaddleSeat.TurnOfBack(new PoseVector3(-0.5f, 0f, 0.8660254f)) + 30f) < 0.001f && SaddleSeat.TurnOfBack(Ahead) == 0f &&
                SaddleSeat.TurnOfBack(new PoseVector3(1f, 0f, 0f)) == 40f && SaddleSeat.TurnOfBack(new PoseVector3(0.1f, 0.99f, 0f)) == 0f, "The legs do not turn with the back.");
            var turned = SaddleSeat.Turned(Ahead, 90f); TestRunner.True((turned - Right).Magnitude < 0.00001f, "A turn to the right does not go to the right.");
            // Hips that sway or close move no foot, unless the leg would have to be straighter than usual; the two sides are mirror images.
            var usual = new PoseVector3(0.24f, -0.235f, 0.046f); var here = new PoseVector3(0f, 1f, 0f); var foot = SaddleSeat.FootFromSeat(usual, here + Right * 0.058f, here, 10f);
            var closed = SaddleSeat.FootFromSeat(usual, here + Right * 0.045f, here, 10f); TestRunner.True(Math.Abs(closed.X - foot.X) < 0.00001f && Math.Abs(closed.Z - foot.Z) < 0.00001f && closed.Y >= foot.Y, "A foot followed its hip joint.");
            var other = SaddleSeat.FootFromSeat(new PoseVector3(-usual.X, usual.Y, usual.Z), here - Right * 0.058f, here, -10f); TestRunner.True(Math.Abs(other.X + foot.X) < 0.00001f && Math.Abs(other.Y - foot.Y) < 0.00001f && Math.Abs(other.Z - foot.Z) < 0.00001f, "The two feet are not mirror images.");
            foreach (var bad in new Action[] { () => SaddleSeat.TurnOfBack(new PoseVector3(float.NaN, 0f, 1f)), () => SaddleSeat.FootFromSeat(usual, here, here, 41f), () => SaddleSeat.FootFromSeat(new PoseVector3(), here, here, 0f) })
            {
                var refused = false; try { bad(); } catch (ArgumentException) { refused = true; } TestRunner.True(refused, "A foot without a place was accepted.");
            }
        }

        private static void OutgrownDog()
        {
            TestRunner.True(SaddleSeat.OrdinaryBand == GrownMountSeat.OrdinaryBand, "The two bounds of the ordinary size differ.");
            const float grown = 1f / 0.66f; PoseVector3 knee, foot;
            // Run cav08-plan-small-enlarged-01, beside and below the live saddle's own place: the control and the rider whose spell had ended, each with one boot in the flap
            // and the other to be seen; the second one's lay only 0.0518 in the coat. The toes of a posed foot keep the animation's heading, a little to the rider's left.
            TestRunner.True(Covered(new PoseVector3(0.148f, -0.081f, 0.05f), 1, -20f, grown) > 0.5f, "The control's buried boot was not told.");
            TestRunner.True(Covered(new PoseVector3(0.1343f, -0.052f, 0.05f), 1, -20f, grown) > 0.5f, "The boot buried after the spell was not told.");
            TestRunner.True(Covered(new PoseVector3(-0.32f, -0.10f, 0.05f), -1, 20f, 1f) == 0f, "A boot beside the flap was called covered.");
            TestRunner.True(Covered(new PoseVector3(0.17f, 0.09f, 0.05f), 1, 20f, grown) == 0f, "A boot standing on the leather was called covered.");
            // Codex's two poses of walk-fix round 16, which the solver before this one returned: mount 1.2, and the rider at 1.24 on the way back to its size.
            TestRunner.True(Covered(new PoseVector3(0.18435f, 0.00198f, 0.07889f), 1, 0f, 1.2f) > 0.25f && Covered(new PoseVector3(0.18105f, 0.00239f, 0.07765f), 1, 0f, grown, 1.24f) > 0.25f, "The poses of round 16 were not told.");
            // The four bodies, hip joints as wide as they stand and as close as the idle clips bring them (0.0552 and 0.0393 in that run, 0.21 of a thigh in others), leaning as recorded,
            // on a level and a rolled back, with the headings an animation gives. A boot that is to be seen at the ordinary size is to be seen at every size; one that the released
            // seat hides there comes out on the way, and is out from 1.205 times on.
            Action<int, float, float, float, float, float, int, float, float, string> judge = (body, mount, rider, spacing, lean, roll, side, heading, usual, when) =>
            {
                PoseVector3 k, f; var seen = DogLeg(body, mount, rider, spacing, lean, roll, side, heading, true, out k, out f); var growth = mount / rider;
                var where = when + DogBodies[body] + ", hips " + spacing + ", on " + mount + " by " + rider + ", lean " + lean + ", roll " + roll + ", side " + side + ", toes " + heading;
                TestRunner.True(seen <= 0.25f || growth < 1.205f && usual > 0.25f && seen <= usual + 0.02f, where + ": " + seen + " of the boot is covered, " + usual + " at the ordinary size.");
                TestRunner.True(f.X * side > 0f && k.Z > 0f, where + ": the leg crossed over or points back.");
            };
            var sizes = new[] { new[] { grown, 1f }, new[] { grown, 1.1f }, new[] { grown, 1.24f }, new[] { grown, 1.3f }, new[] { grown, 1.4f }, new[] { grown, 1.45f }, new[] { grown, 1.48f }, new[] { 1.3f, 1f }, new[] { 1.2f, 1f },
                new[] { 1.1f, 1f }, new[] { 1.06f, 1f }, new[] { 1.03f, 1f }, new[] { 1.01f, 1f }, new[] { 1f, 0.66f } };
            for (var body = 0; body < 4; body++)
                foreach (var spacing in new[] { Rigs[FirstSmall + body][2], 0.0552f, 0.0393f, 0.21f * Rigs[FirstSmall + body][0] })
                    foreach (var lean in new[] { -0.039f, -0.024f, 0f, 0.039f })
                        foreach (var roll in new[] { 0f, 8f, -8f })
                            foreach (var heading in new[] { -20f, 0f, 35f })
                                for (var side = -1; side <= 1; side += 2)
                                {
                                    var usual = HiddenAtUsual(body, spacing, lean, roll, side, heading);
                                    foreach (var size in sizes) judge(body, size[0], size[1], spacing, lean, roll, side, heading, usual, "");
                                }
            // The game goes a fifteenth of the way that is left in a thirtieth of a second (UnitEntityView.UpdateSizeScale). Every step of either size, both ways: how much of the
            // boot is hidden, and how far foot and knee go. A visible boot stays visible, no leg is thrown, and at the edge of the ordinary size nothing moves.
            // The limit is 36 mm for a thirtieth of a second on a level back, as it was before the lift, and 40 mm on a rolled one.
            Func<float, float[][][]> played = pace =>
            {
                var left = new float[pace > 0.05f ? 130 : 260]; left[0] = 1f; for (var step = 1; step < left.Length; step++) left[step] = left[step - 1] * (1f - pace);
                var sizes30 = left.Select(rest => 1f + (grown - 1f) * rest).ToArray();
                return new[] { sizes30.Select(size => new[] { size, 1f }).ToArray(), sizes30.Select(size => new[] { 1f + grown - size, 1f }).ToArray(), sizes30.Select(size => new[] { grown, size }).ToArray(), sizes30.Select(size => new[] { grown, 1f + grown - size }).ToArray() };
            };
            var ways = played(1f / 15f); var fine = played(1f / 30f); Func<int, float> small = step => ways[0][Math.Max(0, step)][0];
            // Codex's poses of walk-fix round 18: at the quarter while the pair is ordinary, over it in the first step of an expiry.
            foreach (var near in new[] { new[] { 0.0552f, -0.025f, 0f }, new[] { 0.117f, -0.031f, 4f }, new[] { 0.0552f, -0.024f, 0f }, new[] { 0.0393f, -0.039f, 0f } })
                for (var side = -1; side <= 1; side += 2)
                    foreach (var way in ways.Concat(fine)) for (var step = 0; step < 24; step++) if (way[step][0] > way[step][1] * 1.005f)
                        judge(0, way[step][0], way[step][1], near[0], near[1], near[2], side, 0f, HiddenAtUsual(0, near[0], near[1], near[2], side, 0f), "round 18, step " + step + ", ");
            for (var body = 0; body < 4; body++)
                foreach (var spacing in new[] { Rigs[FirstSmall + body][2], 0.0552f, 0.0393f })
                    foreach (var lean in new[] { -0.039f, -0.024f, 0f, 0.039f })
                        foreach (var roll in new[] { 0f, 4f, 8f })
                            for (var side = -1; side <= 1; side += 2)
                            {
                                var usual = HiddenAtUsual(body, spacing, lean, roll, side, 0f); var most = roll == 0f ? 0.036f : 0.040f;
                                foreach (var way in ways)
                                {
                                    PoseVector3 lastKnee = new PoseVector3(), lastFoot = new PoseVector3();
                                    for (var step = 0; step < way.Length; step++)
                                    {
                                        var growth = way[step][0] / way[step][1]; DogLeg(body, way[step][0], way[step][1], spacing, lean, roll, side, 0f, false, out knee, out foot);
                                        if (growth > 1.005f && growth < 1.35f && step % (step < 12 ? 1 : 4) == 0) judge(body, way[step][0], way[step][1], spacing, lean, roll, side, 0f, usual, "step " + step + ", ");
                                        TestRunner.True(step == 0 || (foot - lastFoot).Magnitude <= most && (knee - lastKnee).Magnitude <= most, "Step " + step + " on " + way[step][0] + " by " + way[step][1] + ", " + DogBodies[body] + ", hips " + spacing + ", lean " + lean + ", roll " + roll + ": the foot went " + (foot - lastFoot).Magnitude + " and the knee " + (knee - lastKnee).Magnitude + ".");
                                        lastKnee = knee; lastFoot = foot;
                                    }
                                }
                                // Both spells end shortly after each other (Codex, walk-fix round 17: nine frames apart). Inside the ordinary band the leg is where the released seat puts it,
                                // and it comes and goes there without a step: the same pair a hair on either side of the edge.
                                foreach (var apart in new[] { -10, -9, 1, 2, 5, 8, 9, 10, 11, 20 })
                                {
                                    PoseVector3 lastKnee = new PoseVector3(), lastFoot = new PoseVector3(), lastRefit = new PoseVector3(), lastKneeRefit = new PoseVector3(), plainKnee, plainFoot; var last = 1f;
                                    for (var step = 0; step < 125; step++)
                                    {
                                        float mount = small(step - Math.Max(0, apart)), rider = small(step - Math.Max(0, -apart)), growth = mount / rider; var on = SaddleSeat.IsOutgrown(GrownMountSeat.Proportion(mount, rider, 1f));
                                        TestRunner.True(on == growth > 1.005f + 1e-6f || Math.Abs(growth - 1.005f) < 2e-6f, "Both ending, " + apart + " apart, step " + step + ": the leg is refitted at " + growth + ".");
                                        DogLeg(body, mount, rider, spacing, lean, roll, side, 0f, false, out knee, out foot);
                                        DogLeg(body, 1f, 1f, spacing, lean, roll, side, 0f, false, out plainKnee, out plainFoot);
                                        var refit = foot - plainFoot * rider; var kneeRefit = knee - plainKnee * rider; // What the lift adds to the leg as large as its rider.
                                        TestRunner.True(step == 0 || Math.Max(growth, last) >= 1.008f || (refit - lastRefit).Magnitude <= 0.002f && (kneeRefit - lastKneeRefit).Magnitude <= 0.002f, "Both ending, " + apart + " apart, step " + step + " at " + growth + ", " + DogBodies[body] + ", hips " + spacing + ", lean " + lean + ", roll " + roll + ": near the ordinary size the lift moved the foot " + (refit - lastRefit).Magnitude + " and the knee " + (kneeRefit - lastKneeRefit).Magnitude + ".");
                                        TestRunner.True(step == 0 || (foot - lastFoot).Magnitude <= most && (knee - lastKnee).Magnitude <= most, "Both ending, " + apart + " apart, step " + step + " at " + growth + ", " + DogBodies[body] + ", hips " + spacing + ", lean " + lean + ", roll " + roll + ": the foot went " + (foot - lastFoot).Magnitude + " and the knee " + (knee - lastKnee).Magnitude + ".");
                                        TestRunner.True(on || (foot * (1f / rider) - plainFoot).Magnitude <= 1e-4f, "Inside the ordinary band the foot left its released place.");
                                        lastKnee = knee; lastFoot = foot; lastRefit = refit; lastKneeRefit = kneeRefit; last = growth;
                                    }
                                }
                                foreach (var edge in new[] { new[] { 1.00502f, 1f, 1.00498f, 1f }, new[] { grown, grown / 1.00502f, grown, grown / 1.00498f } })
                                {
                                    DogLeg(body, edge[0], edge[1], spacing, lean, roll, side, 0f, false, out var kneeOver, out var footOver); DogLeg(body, edge[2], edge[3], spacing, lean, roll, side, 0f, false, out knee, out foot);
                                    TestRunner.True((footOver - foot).Magnitude < 0.0005f && (kneeOver - knee).Magnitude < 0.0005f, "The leg jumps at the edge of the ordinary size: " + (footOver - foot).Magnitude + ", " + (kneeOver - knee).Magnitude + ".");
                                }
                            }
            TestRunner.True(hiddenBefore.Count > 250 && hiddenNow.Count * 3 < hiddenBefore.Count, "At the ordinary size this seat hides the boot in " + hiddenNow.Count + " poses and the released one in " + hiddenBefore.Count + ".");
            var place = new PoseVector3(0.24f, -0.05f, 0.05f); var joint = new PoseVector3(0.05f, 0.16f, 0.01f); var ahead1 = new PoseVector3(0f, 0f, 1f);
            Func<float, float, float, PoseVector3> laid = (side1, length, growth) => SaddleSeat.OnLeather(place, joint, new PoseVector3(), Right, Up, ahead1, side1, length, growth);
            TestRunner.True((laid(1f, 0.35f, 1.005f) - place).Magnitude == 0f && (laid(1f, 0.35f, 0.7f) - place).Magnitude == 0f, "A foot at or under the ordinary size was moved.");
            TestRunner.True((laid(1f, 0.35f, 1.0051f) - place).Magnitude < 0.0002f, "The foot jumps as the ordinary size ends.");
            var refused = 0; foreach (var bad in new[] { new[] { 0f, 0.35f, 1f }, new[] { 1f, 0f, 1f }, new[] { 1f, 0.35f, 28f }, new[] { 1f, 0.35f, -2f }, new[] { 1f, 0.35f, float.PositiveInfinity }, new[] { 1f, 0.35f, float.NaN } }) try { laid(bad[0], bad[1], bad[2]); } catch (ArgumentException) { refused++; }
            foreach (var bad in new[] { new[] { 0f, 1f, 1f }, new[] { 1f, 0f, 1f }, new[] { 1f, 1f, float.NaN }, new[] { float.PositiveInfinity, 1f, 1f } }) try { GrownMountSeat.Proportion(bad[0], bad[1], bad[2]); } catch (InvalidOperationException) { refused++; }
            TestRunner.True(refused == 10, "A boot without a side, a leg without a length or a pair without a size was accepted.");
        }

        // The twelve bodies declared for the Riding Dog, as measured in the game (docs/BEAR-BOAR-SEATS.json): thigh, shin and hip width.
        private static readonly string[] AllDogBodies = { "halfling-male", "halfling-female", "gnome-male", "gnome-female", "halfling-male-fat", "halfling-male-thin", "halfling-female-fat", "halfling-female-thin", "gnome-male-fat", "gnome-male-thin", "gnome-female-fat", "gnome-female-thin" };
        private static readonly float[][] AllDogRigs = { new[] { 0.170f, 0.181f, 0.117f }, new[] { 0.154f, 0.170f, 0.124f }, new[] { 0.224f, 0.240f, 0.112f }, new[] { 0.214f, 0.237f, 0.135f }, new[] { 0.169f, 0.181f, 0.127f }, new[] { 0.170f, 0.181f, 0.117f },
            new[] { 0.154f, 0.171f, 0.131f }, new[] { 0.154f, 0.171f, 0.116f }, new[] { 0.225f, 0.241f, 0.126f }, new[] { 0.224f, 0.240f, 0.112f }, new[] { 0.215f, 0.237f, 0.146f }, new[] { 0.214f, 0.237f, 0.121f } };
        private static readonly MountedRiderPoseProfile[] AllDogPoses = AllDogBodies.Select(id => MountedRiderProfileCatalog.Small.Single(profile => profile.Body.ProfileId == "small-" + id + "-ridingdog-v1").Pose).ToArray();

        // One leg in the Dog's own measure. Rolled: hips and back roll together, as in DogLeg. Upright, as the adapter places them (SeatOnBone, ObserveBack): the hips stay upright over the
        // spine bone while the top of the back, 0.184 above that bone, swings to the side under them. Pitched: the back dips forward by so many degrees.
        // Measured: the top where the game has it, a little before and beside the torso bone that carries the pelvis (the moments of AlertDog), and the hip joints as AlertBoot has them.
        private static void AnyDogLeg(int body, float mount, float rider, float spacing, float lean, float roll, bool upright, int side, out PoseVector3 hip, out PoseVector3 target, out PoseVector3 up, out TwoBonePoseSolution solved, float pitch = 0f, bool fromHip = false, float yaw = 0f, bool measured = false)
        {
            var part = rider / mount; var rig = AllDogRigs[body]; var leg = side < 0 ? AllDogPoses[body].LeftLeg : AllDogPoses[body].RightLeg; var high = AllDogBodies[body][0] == 'h' ? 0.135f : 0.155f;
            float turn = roll * (float)Math.PI / 180f, dip = pitch * (float)Math.PI / 180f, sine = (float)Math.Sin(turn), cosine = (float)Math.Cos(turn), low = (float)Math.Sin(dip), flat = (float)Math.Cos(dip);
            var right = new PoseVector3(cosine, sine, 0f); up = new PoseVector3(-sine * flat, cosine * flat, low); var forward = new PoseVector3(sine * low, -cosine * low, flat);
            // The back also turns aside under the rider: its axes alone, about the upright one.
            if (yaw != 0f) { right = SaddleSeat.Turned(right, yaw); up = SaddleSeat.Turned(up, yaw); forward = SaddleSeat.Turned(forward, yaw); }
            var sway = new PoseVector3(lean * part + side * 0.5f * spacing * part, side * 0.5f * lean * part, measured ? 0.0055f + 0.007f * part : upright ? 0.0055f : 0.01f);
            var top = measured ? right * -0.010435f + up * 0.109496f + forward * 0.034491f - Up * 0.109496f - Ahead * 0.034491f : upright ? (up - Up) * 0.184f : new PoseVector3();
            hip = sway + (upright ? Up * (0.036f + high * part) : up * (0.025f + high * part));
            var seat = upright ? Up * (0.036f + high * part) + new PoseVector3(0f, 0f, 0.0055f) : up * (0.025f + high * part) + new PoseVector3(0f, 0f, 0.01f); // As the adapter: the pelvis, which neither sways nor closes.
            // The turn is the adapter's own: of this back, for the foot by the seat; and as much of it as the leg keeps, for the place under the hip and for the knee.
            var growth = GrownMountSeat.Proportion(mount, rider, 1f); var turned = fromHip ? 0f : SaddleSeat.TurnOfBack(forward); var kept = SaddleSeat.LegTurn(growth, turned);
            target = SaddleSeat.OnLeather(fromHip ? hip + leg.FootTargetFromThigh * part : SaddleSeat.FootFromSeat(leg.FootTargetFromThigh * part, hip, seat, turned), hip, top, right, up, forward, side, (rig[0] + rig[1]) * part, growth, hip + SaddleSeat.Turned(leg.FootTargetFromThigh * part, kept));
            // In the adapter the solver works in world metres.
            solved = TwoBonePoseSolver.Solve(hip * mount, target * mount, (hip + SaddleSeat.Turned(leg.KneeHintFromThigh * part, kept)) * mount, rig[0] * rider, rig[1] * rider);
        }

        // Every size the mod lets ride, from a Fine rider on a Colossal Dog to a rider one size smaller than the Dog, and every way between two of them: the leg reaches the foot it is asked
        // for and keeps its lengths. Outside review of #164: the boot refused a proportion over 10, and the rider lost the whole pose.
        private static void OutgrownDogExtremes()
        {
            const int smallest = 0, largest = 8, ordinaryRider = 3, ordinaryDog = 4; Func<int, int, float> drawn = (size, ordinary) => (float)Math.Pow(1.0 / 0.66, size - ordinary);
            // Native Small -> Diminutive, native Medium -> Colossal.
            float diminutiveRiderScale = 0.66f * 0.66f, colossalDogScale = (float)Math.Pow(1f / 0.66f, 4), extremeRatio = GrownMountSeat.Proportion(colossalDogScale, diminutiveRiderScale, 1f);
            var extremeBoot = SaddleSeat.OnLeather(new PoseVector3(0.24f, -0.05f, 0.05f), new PoseVector3(0.05f, 0.16f, 0.01f), new PoseVector3(), Right, Up, Ahead, 1f, 0.35f / extremeRatio, extremeRatio);
            TestRunner.True(extremeBoot.IsFinite, "The size policy allowed a pair the pose could not draw.");
            TestRunner.True(SaddleSeat.LargestProportion == drawn(largest, smallest) && MountedSizePolicy.SizeName(largest) == "Colossal" && MountedSizePolicy.SizeName(largest + 1) == "larger than Colossal" && MountedSizePolicy.SizeName(smallest) == "Fine" && MountedSizePolicy.SizeName(smallest - 1) == "smaller than Fine", "The largest proportion is not that of the game's nine sizes.");
            PoseVector3 hip = new PoseVector3(), target, up; var solved = default(TwoBonePoseSolution); var four = drawn(4, 0);
            Action<int, float, float, float, float, float, bool, int, string> reach = (body, mount, rider, spacing, lean, roll, upright, side, when) =>
            {
                AnyDogLeg(body, mount, rider, spacing, lean, roll, upright, side, out hip, out target, out up, out solved);
                var rig = AllDogRigs[body]; var leg = (rig[0] + rig[1]) * rider; Func<string> where = () => when + AllDogBodies[body] + " on " + mount + " by " + rider + ", hips " + spacing + ", lean " + lean + ", roll " + roll + (upright ? ", upright" : "") + ", side " + side;
                if (!target.IsFinite || !solved.Joint.IsFinite || !solved.Target.IsFinite || solved.TargetClamped || solved.RequestedDistance > leg * 1.0001f) TestRunner.True(false, where() + ": the leg cannot reach its foot, " + solved.RequestedDistance / leg + " of its length.");
                if (PoseVector3.Dot(target - hip, up) * mount > (mount / rider > four * 0.9999f ? -0.5f : 0.20f) * leg) TestRunner.True(false, where() + ": the foot is too far above the hip.");
                if (Math.Abs((solved.Joint - hip * mount).Magnitude - rig[0] * rider) > 0.002f * rider || Math.Abs((solved.Target - solved.Joint).Magnitude - rig[1] * rider) > 0.002f * rider) TestRunner.True(false, where() + ": a limb changed its length.");
            };
            // One body reduced and the other grown: the fallback is not yet at work, so the usual place under the hip, wherever it is, changes nothing; a fiftieth further on it does. For a Halfling
            // woman on a back rolled by 8 degrees (Codex, round 30). Her foot stood at 0.1090, 0.9701, 0.1326 until the leg was kept from lying level (KI11B, 1 January 2027): 17 mm further out and 8 mm lower.
            var tiny = 0.66f * 0.66f; for (var side = -1; side <= 1; side += 2)
            {
                float tilt = -side * 8f * (float)Math.PI / 180f, sine = (float)Math.Sin(tilt), cosine = (float)Math.Cos(tilt); var leg = side < 0 ? AllDogPoses[1].LeftLeg : AllDogPoses[1].RightLeg;
                var joint = new PoseVector3(-side * 0.00496584f, 0.9653118f, 0.12f);
                Func<float, PoseVector3?, PoseVector3> foot = (growth, hanging) => SaddleSeat.OnLeather(joint + leg.FootTargetFromThigh * tiny, joint, new PoseVector3(side * 0.02557236f, 0.8769782f, 0.114491f), new PoseVector3(cosine, sine, 0f), new PoseVector3(-sine, cosine, 0f), Ahead, side, 0.324f * tiny, growth, hanging);
                var held = foot(1f / tiny, null); var elsewhere = new PoseVector3(0f, 0.5f, -0.3f);
                TestRunner.True((foot(1f / tiny, elsewhere) - held).Magnitude == 0f && (foot(1.02f / tiny, elsewhere) - foot(1.02f / tiny, null)).Magnitude > 0.001f, "The fallback is at work at two sizes from the ordinary, or not beyond them.");
                TestRunner.True((held - new PoseVector3(side * 0.0923179f, 0.9783737f, 0.1306227f)).Magnitude < 0.00001f, "A foot was held back two sizes from the ordinary: " + held.X + ", " + held.Y + ", " + held.Z + ".");
            }
            AnyDogLeg(1, 1f / 0.66f, 0.66f, 0.0393f, -0.039f, -8f, true, 1, out hip, out target, out up, out solved, 0f, true); // The pose with the highest foot among those below while the feet still hung from the hip joints, 0.2041 of the leg above the hip (0.1590 until KI11B): OnLeather alone is judged. Of the seat itself, below, none may come over 0.20; the highest is at 0.187.
            TestRunner.True(Math.Abs(PoseVector3.Dot(target - hip, up) / (0.324f * tiny) - 0.2041088f) < 0.0001f, "The highest foot two sizes from the ordinary was held back.");
            int pairs = 0, over = 0, ways = 0; var leans = new[] { -0.039f, 0f, 0.039f }; var rolls = new[] { 0f, 8f, -8f };
            for (var rider = smallest; rider <= largest; rider++) for (var dog = smallest; dog <= largest; dog++)
            {
                if (MountedSizePolicy.Refusal(rider, dog) != null) continue;
                pairs++; float riderScale = drawn(rider, ordinaryRider), dogScale = drawn(dog, ordinaryDog); if (dogScale / riderScale > 10f) over++;
                for (var body = 0; body < 12; body++) foreach (var spacing in new[] { AllDogRigs[body][2], 0.0552f, 0.0393f }) foreach (var lean in leans) foreach (var roll in rolls) foreach (var upright in new[] { false, true })
                    for (var side = -1; side <= 1; side += 2) reach(body, dogScale, riderScale, spacing, lean, roll, upright, side, "");
                for (var body = 0; body < 12; body++) // Mirror images on a level back.
                {
                    AnyDogLeg(body, dogScale, riderScale, AllDogRigs[body][2], 0f, 0f, true, 1, out hip, out target, out up, out solved); var one = solved; AnyDogLeg(body, dogScale, riderScale, AllDogRigs[body][2], 0f, 0f, true, -1, out hip, out target, out up, out solved);
                    TestRunner.True(Math.Abs(one.Target.X + solved.Target.X) <= 0.001f * riderScale && Math.Abs(one.Target.Y - solved.Target.Y) <= 0.001f * riderScale && Math.Abs(one.Target.Z - solved.Target.Z) <= 0.001f * riderScale, "The two legs of a " + rider + " on a " + dog + " are not mirror images.");
                }
            }
            TestRunner.True(pairs == 36 && over == 3, "The size policy has " + pairs + " pairs, " + over + " of them over ten times.");
            // One size up or down, as the game draws it (a fifteenth of the way that is left in a thirtieth of a second), of one body or both: the foot is reached at every step and no leg is
            // thrown. In the rider's own measure, for the whole leg of a Fine rider is 10 cm long.
            for (var rider = smallest; rider <= largest; rider++) for (var dog = rider + 1; dog <= largest; dog++) foreach (var change in new[] { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 }, new[] { -1, 1 }, new[] { 1, -1 }, new[] { 1, 1 }, new[] { -1, -1 } })
            {
                int nextRider = rider + change[0], nextDog = dog + change[1]; if (nextRider < smallest || nextDog > largest || nextDog <= nextRider) continue; ways++; var farthest = change[0] != 0 && change[1] != 0 ? StepOfBoth : StepOfOne;
                for (var body = 0; body < 12; body++) foreach (var lean in leans) foreach (var roll in rolls) foreach (var upright in new[] { false, true }) for (var side = -1; side <= 1; side += 2)
                {
                    PoseVector3 lastKnee = new PoseVector3(), lastFoot = new PoseVector3(); var left = 1f;
                    for (var step = 0; step < 60; step++, left *= 14f / 15f)
                    {
                        float riderScale = drawn(nextRider, ordinaryRider) + (drawn(rider, ordinaryRider) - drawn(nextRider, ordinaryRider)) * left, dogScale = drawn(nextDog, ordinaryDog) + (drawn(dog, ordinaryDog) - drawn(nextDog, ordinaryDog)) * left;
                        reach(body, dogScale, riderScale, AllDogRigs[body][2], lean, roll, upright, side, "step " + step + ", ");
                        var knee = (solved.Joint - hip * dogScale) * (1f / riderScale); var foot = (solved.Target - hip * dogScale) * (1f / riderScale);
                        if (step > 0 && ((foot - lastFoot).Magnitude > farthest || (knee - lastKnee).Magnitude > farthest)) TestRunner.True(false, "From " + rider + " on " + dog + " to " + nextRider + " on " + nextDog + ", step " + step + ", " + AllDogBodies[body] + ", lean " + lean + ", roll " + roll + ", side " + side + ": the foot went " + (foot - lastFoot).Magnitude + " and the knee " + (knee - lastKnee).Magnitude + " of an ordinary metre.");
                        lastKnee = knee; lastFoot = foot;
                    }
                }
            }
            TestRunner.True(ways == 210, "Of the 210 changes by one size " + ways + " were played.");
        }
        // The same changes while the back rolls to and fro under the rider, by up to two degrees in a thirtieth of a second, and Codex's own case (round 31), in which an earlier bound threw a
        // foot 73 mm in one step (before 14, now 2, and 6 in the longest step of that way). A second bound snapped a knee straight, from 61 to 5 degrees in one step, even at constant sizes (round 32): those are among the ways too.
        // And a fallback pose that lay in the tilting back turned a knee over by 117 mm when the back dipped by 19 degrees as well (round 33); now that leg does not move against the hip at all.
        // The seat before all bounds moved a foot by up to 0.134 and a knee by up to 0.099 of the rider's own metre and bent the knee by up to 48 degrees in a step, this one
        // by 0.063, 0.057 and 27. On a back that dips too it was 0.111, 0.107 and 52, and is 0.073, 0.060 and 28.
        private static float Aside(float degrees) => Math.Max(-25f, Math.Min(25f, degrees)); // As far as the Dog twists its back.
        private static void OutgrownDogRolling()
        {
            Func<int, int, float> drawn = (size, ordinary) => (float)Math.Pow(1.0 / 0.66, size - ordinary); int ways = 0; // Hips 0: as wide as that body stands.
            Action<int, int, int, int, int, float, bool, int, Func<int, float>, Func<int, float>, float, float, string, Func<int, float>, float, bool> move = (rider, dog, nextRider, nextDog, body, lean, upright, side, roll, pitch, footMost, kneeMost, when, yaw, hips, measured) =>
            {
                PoseVector3 lastKnee = new PoseVector3(), lastFoot = new PoseVector3(); float left = 1f, lastBend = 0f;
                for (var step = 0; step < 45; step++, left *= 14f / 15f)
                {
                    float riderScale = drawn(nextRider, 3) + (drawn(rider, 3) - drawn(nextRider, 3)) * left, dogScale = drawn(nextDog, 4) + (drawn(dog, 4) - drawn(nextDog, 4)) * left;
                    AnyDogLeg(body, dogScale, riderScale, hips == 0f ? AllDogRigs[body][2] : hips, lean, roll(step), upright, side, out var hip, out _, out _, out var solved, pitch(step), false, yaw(step), measured);
                    var knee = (solved.Joint - hip * dogScale) * (1f / riderScale); var foot = (solved.Target - hip * dogScale) * (1f / riderScale);
                    var bend = (float)(Math.Acos(Math.Max(-1.0, Math.Min(1.0, PoseVector3.Dot(knee, foot - knee) / (knee.Magnitude * (foot - knee).Magnitude)))) * 180.0 / Math.PI);
                    if (solved.TargetClamped || step > 0 && ((foot - lastFoot).Magnitude > footMost || (knee - lastKnee).Magnitude > kneeMost || Math.Abs(bend - lastBend) > 28.5f)) TestRunner.True(false, when + "from " + rider + " on " + dog + " to " + nextRider + " on " + nextDog + ", step " + step + ", " + AllDogBodies[body] + ", lean " + lean + (upright ? ", upright" : "") + ", side " + side + ": the foot went " + (foot - lastFoot).Magnitude + " and the knee " + (knee - lastKnee).Magnitude + " of an ordinary metre, and the knee bent from " + lastBend + " to " + bend + " degrees.");
                    lastKnee = knee; lastFoot = foot; lastBend = bend;
                }
                System.Threading.Interlocked.Increment(ref ways);
            };
            Action<int, int, int, int, int, float, bool, int, Func<int, float>, Func<int, float>, float, float, string, float, float> play = (rider, dog, nextRider, nextDog, body, lean, upright, side, roll, pitch, footMost, kneeMost, when, yaw, hips) =>
                move(rider, dog, nextRider, nextDog, body, lean, upright, side, roll, pitch, footMost, kneeMost, when, step => yaw, hips, false);
            // A back that turns aside while the sizes change, and its top where the game has it: 74 and 78 mm (review of KI11B after the drop was eased).
            move(2, 5, 3, 4, 6, -0.039f, true, -1, step => 8f * (float)Math.Sin(2.51f + 0.25f * step), step => 19f * (float)Math.Sin(3.27f + 0.17f * step), 0.073f, 0.061f, "a back that turns on, ", step => step == 0 ? 21.5f : 25f, 0.131f, false);
            move(2, 5, 3, 4, 2, 0.010f, true, -1, step => 8f * (float)Math.Sin(2.29f + 0.25f * step), step => 19f * (float)Math.Sin(3.22f + 0.17f * step), 0.073f, 0.061f, "a back that turns to and fro, ", step => 25f * (float)Math.Sin(-0.6f + 0.14f * step), 0.0393f, true);
            // The worst that a search over all of these movements found at the shape before, with the back turning by up to four degrees a step: 89 mm, and 76 and 79 mm early in a change.
            move(0, 3, 1, 2, 11, -0.01165399f, true, -1, step => 8f * (float)Math.Sin(2.230206f + 0.25f * step), step => 18.83335f * (float)Math.Sin(3.025859f + 0.17f * step), 0.070f, 0.058f, "the worst of the search, ", step => Aside(-20.12096f + 23.1456f * (float)Math.Sin(5.917251f + 0.172819f * step)), 0.046154f, true);
            move(1, 2, 0, 3, 10, 0.039f, true, 1, step => 8f * (float)Math.Sin(2.433358f + 0.25f * step), step => -19f, 0.070f, 0.058f, "a turning back as the Dog outgrows its rider, ", step => Aside(-6.772393f + 25f * (float)Math.Sin(5.968215f + 0.16f * step)), 0f, true);
            move(1, 3, 0, 4, 10, 0.03787355f, true, -1, step => 8f * (float)Math.Sin(5.836665f + 0.25f * step), step => 1.656174f, 0.070f, 0.058f, "a turning back from one size to three, ", step => Aside(-16.72749f + 21.83848f * (float)Math.Sin(2.594577f + 0.183163f * step)), 0.04028322f, true);
            // And the nearest that it found to the limits of the knee at the shapes that were not taken.
            move(0, 3, 1, 2, 3, 0.02315861f, true, 1, step => 8f * (float)Math.Sin(0.6470031f + 0.25f * step), step => 19f * (float)Math.Sin(5.010438f + 0.17f * step), 0.070f, 0.058f, "a knee on a turning back, ", step => Aside(-10.7797f + 9.706611f * (float)Math.Sin(6.240029f + 0.4094482f * step)), 0.1250955f, false);
            play(3, 7, 3, 8, 2, 0.039f, true, 1, step => step <= 4 ? 4f : step == 5 ? 5f : step == 6 ? 7f : 8f, step => 0f, 0.044f, 0.044f, "Codex's case, ", 0f, 0f);
            play(3, 8, 3, 8, 2, 0f, true, 1, step => 8f * (float)Math.Sin(0.25f * step), step => 19f, 0.0001f, 0.0001f, "Codex's case on a dipping back, ", 0f, 0f);
            // A back that is turned by 20 degrees as well, as a change of size begins that brings the rider from four sizes too small to two: the knee went 65 mm in the first step (review of KI11B).
            play(3, 8, 4, 7, 2, 0.039f, true, -1, step => 8f * (float)Math.Sin(1.6f + 0.25f * step), step => -19f, 0.040f, 0.030f, "the turned back of four sizes, ", 20f, 0f);
            // And hips as close as an idle clip brings them: a foot went 73.6 mm where the limit is 73 (the review after that).
            play(3, 6, 2, 7, 3, -0.039f, true, -1, step => 8f * (float)Math.Sin(1.75f + 0.25f * step), step => 19f, 0.071f, 0.050f, "closed hips on a turned back, ", 20f, 0.0552f);
            // Two Halflings on a dipping back, between the phases played below: 74 and 75 mm with a drop that begins with a jump.
            play(3, 6, 2, 7, 1, -0.039f, true, -1, step => 8f * (float)Math.Sin(3f + 0.25f * step), step => 19f, 0.071f, 0.050f, "a Halfling between the phases, ", 0f, 0f);
            play(3, 6, 2, 7, 6, -0.039f, true, -1, step => 8f * (float)Math.Sin(3.06f + 0.25f * step), step => 19f, 0.071f, 0.050f, "another Halfling between the phases, ", 0f, 0f);
            // A Gnome on a back that is turned by less than that: the knee went 64 mm, and bent by 32 degrees, out of a leg that was all but straight.
            play(3, 6, 2, 7, 3, 0.039f, true, 1, step => 8f * (float)Math.Sin(2.07f + 0.25f * step), step => -19f, 0.060f, 0.055f, "a leg all but straight, ", -14f, 0f);
            // Two sizes too small and a back that dips to and fro: 74 mm. And the worst that a search over all of these movements at once found before the drop of a level leg was eased: 82 mm,
            // as both come back to their ordinary sizes.
            play(3, 5, 2, 6, 8, -0.039f, true, -1, step => 8f * (float)Math.Sin(4.827f + 0.25f * step), step => 19f * (float)Math.Sin(5.527f + 0.17f * step), 0.060f, 0.050f, "a back that dips to and fro, ", 20f, 0.0393f);
            play(2, 5, 3, 4, 3, 0.0075f, true, 1, step => 8f * (float)Math.Sin(5.203f + 0.25f * step), step => 19f * (float)Math.Sin(2.47f + 0.17f * step), 0.070f, 0.050f, "both back to their sizes, ", 16.77f, 0.0393f);
            for (var rider = 0; rider <= 8; rider++) for (var dog = rider + 1; dog <= 8; dog++) for (var change = 0; change < 9; change++)
            {
                int nextRider = rider + change / 3 - 1, nextDog = dog + change % 3 - 1; if (nextRider < 0 || nextDog > 8 || nextDog <= nextRider) continue;
                for (var body = 0; body < 12; body++) foreach (var lean in new[] { -0.039f, 0f, 0.039f }) foreach (var upright in new[] { false, true }) for (var side = -1; side <= 1; side += 2)
                    foreach (var start in new[] { 0f, 1.6f, 3.1f, 4.7f }) foreach (var dip in new[] { 0f, 19f, -19f, 99f }) // 99: to and fro too
                        play(rider, dog, nextRider, nextDog, body, lean, upright, side, step => 8f * (float)Math.Sin(start + 0.25f * step), step => dip == 99f ? 19f * (float)Math.Sin(0.7f + start + 0.17f * step) : dip, dip == 0f ? 0.064f : 0.073f, dip == 0f ? 0.058f : 0.061f, dip == 0f ? "" : "back dipping by " + dip + ", ", 0f, 0f);
            }
            // Closely spaced phases over the changes that begin or end beyond three sizes, where the leg passes over to hanging still: with the hips as they stand and as an idle clip closes them,
            // on a back that dips and is straight or turned to either side, a little or much. Sizes that differ equally draw the same leg, so each difference is played once.
            var passing = (from apart in Enumerable.Range(1, 8) from change in Enumerable.Range(0, 9) let rider = Math.Max(0, 1 - change / 3) let dog = rider + apart let nextRider = rider + change / 3 - 1 let nextDog = dog + change % 3 - 1
                where dog <= 8 && nextDog <= 8 && nextDog > nextRider && Math.Max(apart, nextDog - nextRider) >= 4 && Math.Min(apart, nextDog - nextRider) <= 4 from body in Enumerable.Range(0, 12) select new[] { rider, dog, nextRider, nextDog, body }).ToArray();
            System.Threading.Tasks.Parallel.ForEach(passing, one =>
            {
                foreach (var close in new[] { 0f, 0.0552f, 0.0393f }) foreach (var lean in new[] { -0.039f, 0.039f }) for (var side = -1; side <= 1; side += 2) for (var phase = 0; phase < 63; phase++) foreach (var dip in new[] { 19f, -19f }) foreach (var yaw in new[] { 0f, 8f, -8f, 14f, -14f, 20f, -20f })
                    play(one[0], one[1], one[2], one[3], one[4], lean, true, side, step => 8f * (float)Math.Sin(0.1f * phase + 0.25f * step), step => dip, 0.073f, 0.061f, "back turned by " + yaw + ", dipping by " + dip + ", phase " + phase + ", hips " + close + ", ", yaw, close);
            });
            // A back that turns to and fro while the sizes change, by at most four degrees in a step, its top where the older model and where the game has it; every change up to five sizes apart.
            var turning = (from apart in Enumerable.Range(1, 5) from change in Enumerable.Range(0, 9) let rider = Math.Max(0, 1 - change / 3) let dog = rider + apart let nextRider = rider + change / 3 - 1 let nextDog = dog + change % 3 - 1
                where dog <= 8 && nextDog <= 8 && nextDog > nextRider from body in Enumerable.Range(0, 12) select new[] { rider, dog, nextRider, nextDog, body }).ToArray();
            System.Threading.Tasks.Parallel.ForEach(turning, one =>
            {
                foreach (var close in new[] { 0f, 0.0393f }) foreach (var lean in new[] { -0.039f, 0.039f }) for (var side = -1; side <= 1; side += 2) foreach (var measured in new[] { false, true }) foreach (var start in new[] { 0f, 1.6f, 3.1f, 4.7f })
                    foreach (var dip in new[] { 19f, -19f, 99f }) foreach (var turned in new[] { 0f, 1.6f, 3.1f, 4.7f, 5.9f, 2.5f })
                        move(one[0], one[1], one[2], one[3], one[4], lean, true, side, step => 8f * (float)Math.Sin(start + 0.25f * step), step => dip == 99f ? 19f * (float)Math.Sin(0.7f + start + 0.17f * step) : dip, 0.073f, 0.061f,
                            "back turning from " + turned + ", dipping by " + dip + ", phase " + start + ", hips " + close + (measured ? ", measured top, " : ", "), step => 25f * (float)Math.Sin(turned + 0.16f * step), close, measured);
            });
            TestRunner.True(ways == 566786 + 13 + passing.Length * 10584 + turning.Length * 1152, "Only " + ways + " ways were played.");
        }
        private const float StepOfOne = 0.044f, StepOfBoth = 0.060f; // The longest steps are those of the seat before this bound (0.0432 and 0.0586, between two and three sizes); its knees went 0.0451 and 0.0618.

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
