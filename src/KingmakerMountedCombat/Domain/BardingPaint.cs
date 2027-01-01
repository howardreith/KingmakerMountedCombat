using System;
using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    public enum BardingPattern { Leather, Rings, Mail, Plate, Stagrunner, Cartguard, LastOutrider, KingsCourier }

    // What a suit looks like: its shape by the weight class, its surface by the suit. Magic alone changes neither; a named suit has a surface of its own.
    public sealed class BardingLook
    {
        internal BardingLook(BardingStyle style, BardingPattern pattern) { Style = style; Pattern = pattern; }
        public BardingStyle Style { get; }
        public BardingPattern Pattern { get; }

        private static readonly Dictionary<string, BardingLook> BySuit = Make();
        public static BardingLook Of(string itemBlueprintGuid) => itemBlueprintGuid != null && BySuit.TryGetValue(itemBlueprintGuid, out var look) ? look : null;

        private static Dictionary<string, BardingLook> Make()
        {
            var looks = new Dictionary<string, BardingLook>(StringComparer.Ordinal);
            foreach (var suit in BardingSuits.All)
            {
                var style = suit.Group < 2 ? BardingStyle.Light : suit.Group == 2 ? BardingStyle.Medium : BardingStyle.Heavy;
                var pattern = suit.Key == "Stagrunner" ? BardingPattern.Stagrunner : suit.Key == "Cartguard" ? BardingPattern.Cartguard : suit.Key == "LastOutrider" ? BardingPattern.LastOutrider : suit.Key == "KingsCourier" ? BardingPattern.KingsCourier :
                    suit.Kind == "ChainShirt" ? BardingPattern.Rings : style == BardingStyle.Light ? BardingPattern.Leather : style == BardingStyle.Medium ? BardingPattern.Mail : BardingPattern.Plate;
                looks[BardingBlueprintIds.Guid(suit.Key)] = new BardingLook(style, pattern);
            }
            return looks;
        }
    }

    // The surfaces of the drawn armor: original pictures, computed from these few lines. The lower 82 hundredths of a picture are the cloth, leather or metal and repeat
    // along the armor, the upper 14 its edging (BardingShape lays them out so). No picture of the game goes into them.
    // The colors are darker than what they are meant for: the game's light brings them up to about twice as much.
    public static class BardingPaint
    {
        public const int Size = 512;

        // Red, green, blue and an opaque alpha for each point, the lowest row first.
        public static byte[] Draw(BardingPattern pattern)
        {
            var pixels = new byte[Size * Size * 4];
            for (var y = 0; y < Size; y++)
                for (var x = 0; x < Size; x++)
                {
                    var color = Point(pattern, x, y); var at = (y * Size + x) * 4;
                    pixels[at] = Byte(color.R); pixels[at + 1] = Byte(color.G); pixels[at + 2] = Byte(color.B); pixels[at + 3] = 255;
                }
            return pixels;
        }

        private static Shade Point(BardingPattern pattern, int x, int y)
        {
            // Two kinds of unevenness that fit together at the edges of the picture: a fine grain and broad stains.
            var grain = 0.93f + 0.07f * Noise(x, y, 3) + 0.10f * (Noise(x, y, 64) - 0.5f);
            if (y > 0.84f * Size) return Edging(pattern, x, y, grain);
            switch (pattern)
            {
                case BardingPattern.Leather: return Scale(Quilted(C(0.27f, 0.165f, 0.09f), C(0.46f, 0.37f, 0.20f), x, y), grain);
                case BardingPattern.Stagrunner: return Scale(Quilted(C(0.12f, 0.145f, 0.08f), C(0.38f, 0.31f, 0.17f), x, y), grain);
                case BardingPattern.Rings: return Scale(Ring(C(0.27f, 0.27f, 0.28f), x, y), grain);
                case BardingPattern.Mail: return Scale(Ring(C(0.37f, 0.38f, 0.40f), x, y), grain);
                case BardingPattern.Cartguard: return Scale(Wheel(x, y) ?? Ring(C(0.33f, 0.32f, 0.32f), x, y), grain);
                case BardingPattern.KingsCourier: return Scale(Ribbon(x, y) ?? Ring(C(0.42f, 0.40f, 0.34f), x, y), grain);
                case BardingPattern.LastOutrider: return Scale(Metal(C(0.16f, 0.19f, 0.25f), x, y), grain);
                default: return Scale(Metal(C(0.34f, 0.35f, 0.38f), x, y), grain);
            }
        }

        private static Shade Edging(BardingPattern pattern, int x, int y, float grain)
        {
            var base_ = pattern == BardingPattern.Plate ? C(0.42f, 0.32f, 0.13f) : pattern == BardingPattern.LastOutrider ? C(0.46f, 0.48f, 0.53f) :
                pattern == BardingPattern.Stagrunner ? C(0.24f, 0.17f, 0.08f) : pattern == BardingPattern.Cartguard ? C(0.32f, 0.08f, 0.06f) : pattern == BardingPattern.KingsCourier ? C(0.24f, 0.07f, 0.27f) : C(0.15f, 0.09f, 0.05f);
            // A row of rivets, or on leather a dashed seam.
            var middle = 0.92f * Size; var step = 32; float dx = x % step - step / 2f, dy = y - middle; var far = (float)Math.Sqrt(dx * dx + dy * dy);
            var metal = pattern == BardingPattern.Plate || pattern == BardingPattern.LastOutrider;
            if (far < 7f) return Scale(metal ? C(0.24f, 0.25f, 0.27f) : C(0.42f, 0.36f, 0.21f), 1.15f - 0.05f * far);
            return Scale(base_, grain * (Math.Abs(dy) > 0.045f * Size ? 0.72f : 1f));
        }

        // Leather with crossed seams and a rivet where they meet.
        private static Shade Quilted(Shade leather, Shade rivet, int x, int y)
        {
            const int step = 64; float a = (x + y) % step, b = (x - y + Size * 4) % step; float da = Math.Min(a, step - a), db = Math.Min(b, step - b);
            if (da * da + db * db < 34f) return Scale(rivet, 1.2f - 0.012f * (da * da + db * db));
            return Scale(leather, Math.Min(da, db) < 1.6f ? 0.55f : Math.Min(da, db) < 4f ? 0.86f : 1f);
        }

        // Rings in rows, every second row set off by half a ring.
        private static Shade Ring(Shade steel, int x, int y)
        {
            const float wide = 16f, high = 12f; var row = (int)(y / high); var px = (x + (row % 2) * wide / 2f) % wide - wide / 2f; var py = y - (row + 0.5f) * high;
            var off = (Math.Sqrt(px * px / 42.0 + py * py / 24.0) - 1.0) / 0.34;
            return Scale(steel, 0.30f + 0.80f * (float)Math.Exp(-off * off) * (1f + 0.02f * py));
        }

        // A spoked wheel in red on the mail, over and over along the armor.
        private static Shade? Wheel(int x, int y)
        {
            const int step = 256; float dx = x % step - step / 2f, dy = y - 0.40f * Size; var far = (float)Math.Sqrt(dx * dx + dy * dy); if (far > 58f) return null;
            var spoke = Math.Abs(Math.Sin(4.0 * Math.Atan2(dy, dx))) * far < 9.0;
            return far > 47f || far < 13f || spoke ? C(0.34f, 0.08f, 0.06f) : (Shade?)null;
        }

        // A king's ribbon in purple with a golden hem, slanting over the rings, over and over along the armor.
        private static Shade? Ribbon(int x, int y)
        {
            const int step = 256; var at = (x + y / 2 + Size) % step - step / 2f; var far = Math.Abs(at); if (far > 27f) return null;
            return far > 21f ? C(0.44f, 0.33f, 0.11f) : C(0.24f, 0.07f, 0.27f);
        }

        // Brushed plates that overlap along the armor: each is lighter toward its free edge, throws a shadow on the next one and is held by a row of rivets.
        private static Shade Metal(Shade steel, int x, int y)
        {
            const int plate = 128; var at = x % plate; float dx = at - (plate - 13f), dy = y % 48 - 24f; var far = dx * dx + dy * dy;
            var by = 0.90f + 0.10f * Noise(x / 24, y, 2);
            if (far < 20f) return Scale(steel, 1.65f - 0.025f * far);
            if (far < 34f) return Scale(steel, 0.55f);
            return Scale(steel, by * (at < 4 ? 0.28f : at < 16 ? 0.50f + 0.030f * (at - 4) : at >= plate - 4 ? 1.55f : 0.86f + 0.26f * at / plate));
        }

        // A color by value: a picture asks for more than half a million of them, and none may be left for the game to sweep up.
        private struct Shade { internal float R, G, B; }
        private static byte Byte(float value) => (byte)Math.Max(0f, Math.Min(255f, value * 255f + 0.5f));
        private static Shade C(float r, float g, float b) => new Shade { R = r, G = g, B = b };
        private static Shade Scale(Shade color, float by) => new Shade { R = color.R * by, G = color.G * by, B = color.B * by };

        // Smooth value noise in [0, 1] that repeats with the picture.
        private static float Noise(int x, int y, int cell)
        {
            var count = Math.Max(1, Size / cell); int x0 = x / cell, y0 = y / cell; float fx = (float)(x % cell) / cell, fy = (float)(y % cell) / cell;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float a = Hash(x0 % count, y0 % count), b = Hash((x0 + 1) % count, y0 % count), c = Hash(x0 % count, (y0 + 1) % count), d = Hash((x0 + 1) % count, (y0 + 1) % count);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        private static float Hash(int x, int y)
        {
            unchecked { var h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return (h ^ (h >> 16)) / (float)uint.MaxValue; }
        }
    }
}
