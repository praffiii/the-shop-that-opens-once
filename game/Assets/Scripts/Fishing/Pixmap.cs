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

        /// <summary>Lays a smaller picture over this one with its top-left at (x, y).</summary>
        public void Over(Pixmap sprite, int x, int y)
        {
            for (var j = 0; j < sprite.H; j++)
                for (var i = 0; i < sprite.W; i++)
                {
                    var p = sprite.P[j * sprite.W + i];
                    if (p.a > 0) Put(x + i, y + j, p);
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
    }
}
