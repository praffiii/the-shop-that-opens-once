using UnityEngine;

namespace Shop
{
    /// <summary>A picture in memory, top row first, that the fishing scene paints pixel by pixel on the CPU.</summary>
    public sealed class Pixmap
    {
        public readonly int W, H;
        public readonly Color32[] P;

        public Pixmap(int w, int h) => (W, H, P) = (w, h, new Color32[w * h]);

        public void Clear() => System.Array.Clear(P, 0, P.Length);

        public void Put(int x, int y, Color32 c)
        {
            if ((uint)x < W && (uint)y < H) P[y * W + x] = c;
        }

        /// <summary>Paints over a pixel partly; on an empty pixel it leaves the colour with that much cover.</summary>
        public void Mix(int x, int y, Color32 c, float a)
        {
            if ((uint)x >= W || (uint)y >= H) return;
            var i = y * W + x;
            var under = P[i];
            if (under.a == 0) P[i] = new Color32(c.r, c.g, c.b, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255));
            else
            {
                var mixed = Color32.Lerp(under, c, a);
                mixed.a = under.a;
                P[i] = mixed;
            }
        }

        public void Fill(int x, int y, int w, int h, Color32 c)
        {
            for (var j = 0; j < h; j++)
                for (var i = 0; i < w; i++) Put(x + i, y + j, c);
        }

        public void FillMix(int x, int y, int w, int h, Color32 c, float a)
        {
            for (var j = 0; j < h; j++)
                for (var i = 0; i < w; i++) Mix(x + i, y + j, c, a);
        }

        public void Disc(int cx, int cy, int r, Color32 c) => Disc(cx, cy, r, c, 1);

        public void Disc(int cx, int cy, int r, Color32 c, float a)
        {
            for (var dy = -r; dy <= r; dy++)
            {
                var w = Pix.Round(Mathf.Sqrt(r * r - dy * dy));
                if (a >= 1) Fill(cx - w, cy + dy, w * 2 + 1, 1, c);
                else FillMix(cx - w, cy + dy, w * 2 + 1, 1, c, a);
            }
        }

        /// <summary>A ring lying flat on the water: rx across, ry deep.</summary>
        public void FlatRing(int cx, int cy, int rx, int ry, Color32 c)
        {
            for (var i = -rx; i <= rx; i++)
            {
                var h = Pix.Round(ry * Mathf.Sqrt(Mathf.Max(0, 1 - i * i / (float)(rx * rx))));
                Put(cx + i, cy - h, c);
                Put(cx + i, cy + h, c);
            }
        }

        public void Line(int x0, int y0, int x1, int y1, Color32 c) => Line(x0, y0, x1, y1, c, c, 0);

        /// <summary>A Bresenham line; every <paramref name="every"/>th pixel takes the second colour (a rod's nodes).</summary>
        public void Line(int x0, int y0, int x1, int y1, Color32 c, Color32 node, int every)
        {
            if ((Far(x0, y0) || Far(x1, y1)) && !Cut(ref x0, ref y0, ref x1, ref y1)) return;
            int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, e = dx + dy, i = 0;
            while (true)
            {
                Put(x0, y0, every > 0 && i++ % every == every - 1 ? node : c);
                if (x0 == x1 && y0 == y1) break;
                var e2 = 2 * e;
                if (e2 >= dy) { e += dy; x0 += sx; }
                if (e2 <= dx) { e += dx; y0 += sy; }
            }
        }

        /// <summary>
        /// Draws <paramref name="src"/> (w x h, row 0 at the top) turned by <paramref name="angle"/> (radians, y down) about
        /// <paramref name="pivot"/> (source px), the pivot landing at <paramref name="at"/>. Each pixel here samples the
        /// source through the inverse turn, as the mock's drawRot does; <paramref name="bend"/>(u) shifts source column u
        /// across the body, and <paramref name="mono"/> paints every pixel one colour.
        /// </summary>
        public void Turned(Color32[] src, int w, int h, Vector2 at, Vector2 pivot, float angle, System.Func<float, float> bend = null, Color32? mono = null, float cover = 1)
        {
            var (c, s) = (Mathf.Cos(angle), Mathf.Sin(angle));
            var rad = Mathf.Sqrt(Sq(Mathf.Max(pivot.x, w - pivot.x)) + Sq(Mathf.Max(pivot.y, h - pivot.y) + 8)) + 2; // 8 for the bend
            int x0 = Mathf.Max(0, Mathf.FloorToInt(at.x - rad)), x1 = Mathf.Min(W, Mathf.CeilToInt(at.x + rad));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(at.y - rad)), y1 = Mathf.Min(H, Mathf.CeilToInt(at.y + rad));
            const float Seam = 1e-4f; // a pixel on a seam between two source pixels lands the same way at every turn
            for (var y = y0; y < y1; y++)
                for (var x = x0; x < x1; x++)
                {
                    float dx = x + .5f - at.x, dy = y + .5f - at.y, u = dx * c + dy * s + pivot.x + Seam;
                    if (u < 0 || u >= w) continue;
                    var v = -dx * s + dy * c + pivot.y - (bend?.Invoke(u) ?? 0) + Seam;
                    if (v < 0 || v >= h) continue;
                    var p = src[(int)v * w + (int)u];
                    if (p.a == 0) continue;
                    if (mono is { } m) p = new Color32(m.r, m.g, m.b, p.a);
                    var a = p.a / 255f * cover;
                    if (a >= 1) P[y * W + x] = p;
                    else Mix(x, y, p, a);
                }
        }

        static float Sq(float v) => v * v;

        // An end past a margin of W + H round the picture is a runaway value (a NaN rounds to int.MinValue): the line is
        // cut to that margin first, so it is never walked across billions of pixels. Lines near the picture are untouched.
        bool Far(int x, int y) => x < -(W + H) || x > 2 * W + H || y < -(W + H) || y > W + 2 * H;

        // Liang-Barsky: the part of the line inside the margin, or false when none of it is
        bool Cut(ref int x0, ref int y0, ref int x1, ref int y1)
        {
            double m = W + H, dx = (double)x1 - x0, dy = (double)y1 - y0, t0 = 0, t1 = 1;
            bool Edge(double p, double q)
            {
                if (p == 0) return q >= 0;
                var r = q / p;
                if (p < 0) t0 = System.Math.Max(t0, r);
                else t1 = System.Math.Min(t1, r);
                return t0 <= t1;
            }
            if (!Edge(-dx, x0 + m) || !Edge(dx, W + m - x0) || !Edge(-dy, y0 + m) || !Edge(dy, H + m - y0)) return false;
            (x0, y0, x1, y1) = ((int)System.Math.Round(x0 + t0 * dx), (int)System.Math.Round(y0 + t0 * dy), (int)System.Math.Round(x0 + t1 * dx), (int)System.Math.Round(y0 + t1 * dy));
            return true;
        }

        /// <summary>Lays a layer of the same size over this one, by its cover.</summary>
        public void Over(Pixmap layer)
        {
            for (var i = 0; i < P.Length; i++)
            {
                var p = layer.P[i];
                if (p.a == 255) P[i] = p;
                else if (p.a > 0) P[i] = Color32.Lerp(P[i], new Color32(p.r, p.g, p.b, 255), p.a / 255f);
            }
        }

        /// <summary>
        /// Lays a smaller picture over this one with its top-left at (x, y); with <paramref name="cover"/> under 1 only that
        /// share of its pixels, in an ordered dissolve that travels with it.
        /// </summary>
        public void Over(Pixmap sprite, int x, int y, float cover = 1)
        {
            if (cover <= 0) return;
            for (var j = 0; j < sprite.H; j++)
                for (var i = 0; i < sprite.W; i++)
                {
                    var p = sprite.P[j * sprite.W + i];
                    if (p.a > 0 && (cover >= 1 || Pix.Dither(i, j) < cover)) Put(x + i, y + j, p);
                }
        }
    }

    /// <summary>The numbers the fishing scene's pixels are made from: the mockup's hash, rounding and colour mixing.</summary>
    public static class Pix
    {
        /// <summary>A repeatable 0-1 noise for any number.</summary>
        public static float Hash(double n)
        {
            var s = System.Math.Sin(n * 127.1 + 311.7) * 43758.5453;
            return (float)(s - System.Math.Floor(s));
        }

        /// <summary>Rounds half up, as the mockup's JavaScript does.</summary>
        public static int Round(float v) => Mathf.FloorToInt(v + .5f);

        public static Color32 Mix(Color32 a, Color32 b, float k) => new((byte)Mathf.Clamp(Mathf.Round(a.r + (b.r - a.r) * k), 0, 255), (byte)Mathf.Clamp(Mathf.Round(a.g + (b.g - a.g) * k), 0, 255), (byte)Mathf.Clamp(Mathf.Round(a.b + (b.b - a.b) * k), 0, 255), 255);

        public static Color32 Hex(string hex) => Art.Color(hex);

        static readonly float[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        /// <summary>A 4 x 4 ordered dither's threshold at a pixel, 0-1: a pixel shows in a dissolve while it is under the cover.</summary>
        public static float Dither(int x, int y) => (Bayer[(y & 3) * 4 + (x & 3)] + .5f) / 16;
    }
}
