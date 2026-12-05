using System.Collections.Generic;
using UnityEngine;

namespace Shop
{
    /// <summary>
    /// The AFK film's underwater shot, as the approved mock draws it: the jetty's posts going down into the sea, the
    /// light's shafts, the seabed and its weed, and the fish coming to the bait (its moves from <see cref="Underwater"/>).
    /// Whole pixels only; the light's colours come from <see cref="FishLight.Under"/>.
    /// </summary>
    public sealed partial class FishingScene
    {
        const int S = Underwater.Surface, Deck = Underwater.Deck;
        static readonly int[] DepthBands = { S + 3, 62, 84, 106, 128 }; // where each depth step begins
        static readonly int[] UnderPosts = { 52, 108, 164 };
        static readonly int[][] Weeds = { new[] { 18, 4, 26 }, new[] { 54, 3, 18 }, new[] { 128, 3, 22 }, new[] { 182, 4, 16 }, new[] { 244, 5, 30 }, new[] { 304, 3, 20 } };
        static readonly Color32 HookSteel = Hex("#e8f2ff"), HookShade = Hex("#c9d6ff"), Worm = Hex("#ff9fd0"), WormDark = Hex("#e07aa8");
        static readonly Color32 PoolLit = Hex("#ffe6a8"), PoolMid = Hex("#f2c98a"), PoolEdge = Hex("#c9a27a"), Star = Hex("#fffbe6"), StarBlue = Hex("#c2cdf5");
        readonly Dictionary<Color32[], Color32[]> mirrored = new();
        /// <summary>The two streams of bubbles off the bed: where (x) and their phase (s).</summary>
        static readonly (int x, float phase)[] BubbleStreams = { (70, 0f), (262, 1.1f) };

        /// <summary>The biting fish's mouth from its sprite's centre when it faces right: the head end, at half height.</summary>
        public Vector2 Mouth(Shot s)
        {
            var (_, w, _, _) = Sprite(s, 0);
            return new Vector2(w / 2f - 1, 0);
        }

        static int DepthBand(int y)
        {
            var i = 0;
            while (i + 1 < DepthBands.Length && y >= DepthBands[i + 1]) i++;
            return i;
        }

        static int Bed(int x) => 146 + Pix.Round(Mathf.Sin(x * .05f) * 3 + Mathf.Sin(x * .13f + 1) * 2);

        void DrawUnder(Shot s, FishLight light, string floatId, float below, float t)
        {
            var L = light.Under;
            var q = Mathf.Floor(t * 6) / 6; // the water moves at 6 steps a second
            // above the water: the sky's lowest bands, stars at night
            for (var i = 0; i < 4; i++) screen.Fill(0, i * 10, W, 10, light.Sky[light.Sky.Length - 4 + i]);
            if (light.Stars >= .5f)
                for (var i = 0; i < 14; i++) screen.Put((int)(Pix.Hash(i) * W), (int)(Pix.Hash(i + 50) * 24), Pix.Hash(i + 9) > .5f ? Star : StarBlue);
            // under it: depth in hard steps, the deck's shadow a step darker, a far ridge a step lighter
            for (var y = S; y < H; y++) screen.Fill(0, y, W, 1, L.Deep[DepthBand(y)]);
            for (var y = S; y < S + 34; y++) screen.Fill(0, y, Deck - 6 + Pix.Round((y - S) * .35f), 1, L.Deep[Mathf.Min(4, DepthBand(y) + 1)]);
            for (var x = 0; x < W; x++)
            {
                var top = 118 + Pix.Round(Mathf.Sin(x * .03f + 2) * 7 + Mathf.Sin(x * .09f) * 3);
                for (var y = top; y < 150; y++) screen.Put(x, y, L.Deep[Mathf.Max(0, DepthBand(y) - 1)]);
            }
            // a school of small fish far off, drifting
            for (var i = 0; i < 7; i++)
            {
                int x = Pix.Round((t * 9 + i * 13 + i % 2 * 5) % 380 - 30), y = 74 + i % 3 * 4 + Pix.Round(Mathf.Sin(t * 1.3f + i));
                screen.Fill(x, y, 3, 1, L.Deep[0]);
                screen.Put(x - 1, y - 1, L.Deep[0]);
                screen.Put(x - 1, y + 1, L.Deep[0]);
            }
            // light shafts from the surface, a step lighter than the water they cross, swaying a pixel
            for (var i = 0; i < L.Rays.Length; i++)
            {
                int ox = L.Rays[i][0], w = L.Rays[i][1], len = L.Rays[i][2];
                var sway = Pix.Round(Mathf.Sin(q * .7f + i * 1.7f) * 1.5f);
                for (var y = S + 3; y < S + len; y++)
                {
                    var d = y - S;
                    if (d > len - 12 && y % 2 == 1) continue; // the shaft ends in broken rows
                    var b = DepthBand(y);
                    screen.Fill(Pix.Round(ox + sway + d * .35f), y, Mathf.Max(1, Pix.Round(w * (.55f + .45f * (1 - d / (float)len)))), 1, b == 0 ? light.Hi : L.Deep[b - 1]);
                }
            }
            // the lantern's warm pool on the surface
            if (light.Lamp >= .5f)
            {
                screen.Fill(166, S + 1, 30, 2, PoolLit);
                screen.Fill(170, S + 3, 20, 1, PoolMid);
                screen.Fill(174, S + 4, 12, 1, PoolEdge);
            }
            // the surface from just below: a bright hem that ripples, glints along its underside
            for (var x = 0; x < W; x++)
            {
                var o = Pix.Round(Mathf.Sin(x * .16f + q * 2.4f));
                screen.Fill(x, S - 1 + o, 1, 2, light.Hi);
                if (Pix.Hash(x + Mathf.Floor(q * 3) * 7) > .93f) screen.Put(x, S + 2 + o, L.Glint);
            }
            // the seabed: sand with a lit edge, pebbles, two rocks
            for (var x = 0; x < W; x++)
            {
                var y = Bed(x);
                screen.Put(x, y, L.Sand[0]);
                screen.Fill(x, y + 1, 1, H - y, L.Sand[1]);
                screen.Fill(x, Mathf.Max(y + 1, 166), 1, H, L.Sand[2]);
                screen.Fill(x, Mathf.Max(y + 1, 174), 1, H, L.Sand[3]);
            }
            for (var i = 0; i < 9; i++)
            {
                var x = (int)(Pix.Hash(i + 20) * W);
                var y = Bed(x) + 3 + (int)(Pix.Hash(i + 30) * 8);
                screen.Fill(x, y, 2, 1, L.Sand[3]);
                screen.Put(x + 1, y - 1, L.Sand[2]);
            }
            Rock(L, 134, 141, 18, 9);
            Rock(L, 268, 145, 12, 7);
            foreach (var x in UnderPosts) UnderPost(light, x, t);
            UnderDeck(light);
            for (var i = 0; i < Weeds.Length; i++) Weed(L, Weeds[i][0], Weeds[i][1], Weeds[i][2], q, i);
            // drifting motes, and two streams of bubbles off the bed
            for (var i = 0; i < 10; i++)
            {
                var y = H - (t * (3 + Pix.Hash(i) * 3) + Pix.Hash(i + 3) * 140) % 130 - 12;
                if (y > S + 4) screen.Put(Pix.Round(Pix.Hash(i + 7) * W + Mathf.Sin(t * .8f + i) * 3), Pix.Round(y), light.Hi);
            }
            foreach (var (bx, ph) in BubbleStreams)
            {
                var k = (t + ph) % 2.6f / 2.6f;
                int y = Pix.Round(Bed(bx) - 4 - k * 104), x = bx + Pix.Round(Mathf.Sin(k * 9) * 1.5f);
                if (y <= S + 3) continue;
                screen.Fill(x, y - 1, 2, 1, light.Hi);
                screen.Fill(x - 1, y, 1, 2, light.Hi);
                screen.Fill(x + 2, y, 1, 2, light.Hi);
                screen.Fill(x, y + 2, 2, 1, light.Hi);
            }
            if (s.Fish != null) Bait(s, light, floatId, below, t);
        }

        // the float, the line, the bait, and the fish coming to it
        void Bait(Shot s, FishLight light, string floatId, float below, float t)
        {
            var L = light.Under;
            var fish = Underwater.Fish(below, Mouth(s));
            var hook = Underwater.Hook;
            var mouthAt = Underwater.Mouth(fish, Mouth(s));
            const int fx = Underwater.FloatX;
            // the float dips on a nibble and goes under once the fish is on
            var fy = S - 4 + fish.Bob;
            if (fish.Bob < 10) Blit(screen, Art.Texture("fish/float_" + floatId), fx, fy);
            else screen.Fill(fx - 1, S - 1, 7, 1, light.Hi); // a ring where it went under
            screen.Line(fx + 2, fish.Hooked ? S - 2 : fy, Deck + 6, -2, LineColour);
            if (fish.Hooked) screen.Line(fx + 2, S + 1, mouthAt.x, mouthAt.y, L.Glint);
            else
            {
                screen.Line(fx + 2, fy + 8, hook.x, hook.y - 3, light.Hi);
                screen.Fill(hook.x, hook.y - 3, 1, 3, HookSteel);
                screen.Put(hook.x + 1, hook.y, HookSteel);
                screen.Put(hook.x + 2, hook.y - 1, HookSteel);
                screen.Put(hook.x + 2, hook.y - 2, HookShade);
                screen.Put(hook.x - 1, hook.y + 1, Worm);
                screen.Put(hook.x - 2, hook.y, Worm);
                screen.Put(hook.x - 2, hook.y - 1, WormDark);
                screen.Put(hook.x - 1, hook.y - 2, Worm);
            }
            // the fish: its own swim strip, turned about its centre in whole steps, head toward where it faces
            var (src, w, h, left) = Sprite(s, Mathf.FloorToInt(below * fish.Fps) % 4);
            if (left == fish.Face > 0) src = Mirrored(src, w, h);
            screen.Turned(src, w, h, new Vector2(Pix.Round(fish.Centre.x), Pix.Round(fish.Centre.y)), new Vector2(w / 2f, h / 2f), fish.Angle);
            if (fish.Hooked) screen.Put(mouthAt.x, mouthAt.y, HookSteel); // the hook's glint in its lip
            // plankton lighting up round the bait when it is touched, and round the fish as it fights
            if (light.Glow && (fish.Bob > 0 || fish.Hooked))
                for (var i = 0; i < 8; i++)
                {
                    float a = i * .8f + below * 3, r = 5 + i % 3 * 4;
                    var c = fish.Hooked ? fish.Centre : (Vector2)hook;
                    screen.Put(Pix.Round(c.x + Mathf.Cos(a) * (r + (fish.Hooked ? 14 : 0))), Pix.Round(c.y + Mathf.Sin(a) * r), i % 2 == 1 ? Glow : GlowPale);
                }
            // bubbles shaken off as it fights
            if (fish.Hooked)
                for (var i = 0; i < 7; i++)
                {
                    var age = (below * 1.6f + i / 7f) % 1;
                    int yy = Pix.Round(fish.Centre.y - 4 - age * 40), xx = Pix.Round(fish.Centre.x - fish.Face * 10 + Mathf.Sin(i * 2.3f + age * 6) * 3);
                    if (yy > S + 2) screen.Fill(xx, yy, 1 + i % 2, 1 + i % 2, light.Hi);
                }
        }

        Color32[] Mirrored(Color32[] src, int w, int h)
        {
            if (mirrored.TryGetValue(src, out var m)) return m;
            m = new Color32[src.Length];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++) m[y * w + x] = src[y * w + w - 1 - x];
            return mirrored[src] = m;
        }

        void UnderDeck(FishLight light)
        {
            var wood = light.Under.Wood;
            screen.Fill(0, 27, Deck + 1, 10, Ink);
            screen.Fill(0, 28, Deck, 2, wood[0]);
            screen.Fill(0, 30, Deck, 4, wood[1]);
            screen.Fill(0, 34, Deck, 2, wood[2]);
            for (var x = 6; x < Deck; x += 9) screen.Fill(x, 28, 1, 8, wood[2]); // plank ends
            if (light.Lamp < .5f) return;
            screen.Fill(168, 12, 1, 15, Ink);
            screen.Fill(165, 16, 7, 7, Ink);
            screen.Fill(166, 17, 5, 5, PoolLit);
            screen.Fill(167, 18, 3, 3, Star);
        }

        void Rock(FishLight.UnderLight L, int x, int y, int w, int h)
        {
            int Inset(int r) => Pix.Round(Mathf.Max(0, 1 - r / 3f) * 3);
            for (var r = 0; r < h; r++) screen.Fill(x + Inset(r) - 1, y + r, w - 2 * Inset(r) + 2, 1, Ink);
            for (var r = 1; r < h; r++) screen.Fill(x + Inset(r), y + r, w - 2 * Inset(r), 1, r < 3 ? L.Sand[0] : r < h - 2 ? L.Sand[2] : L.Sand[3]);
            screen.Fill(x + 2, y + 2, 3, 1, L.Sand[0]);
        }

        // a post going down into the sea: dry above, wet below, barnacles and mussels at the waterline, light rippling down it
        void UnderPost(FishLight light, int x, float t)
        {
            var L = light.Under;
            var bottom = Bed(x + 4);
            screen.Fill(x - 1, 0, 10, bottom, Ink);
            for (var y = 0; y < bottom; y++)
            {
                var r = y < S ? L.Wood : L.Wet;
                screen.Fill(x, y, 2, 1, r[0]);
                screen.Fill(x + 2, y, 4, 1, r[1]);
                screen.Fill(x + 6, y, 2, 1, r[2]);
            }
            for (var y = 6; y < bottom; y += 13) screen.Fill(x, y, 8, 1, (y < S ? L.Wood : L.Wet)[2]); // the grain's few marks
            for (var i = 0; i < 6; i++) screen.Put(x + (int)(Pix.Hash(x + i) * 8), S + 2 + (int)(Pix.Hash(x + i + 9) * 8), light.Hi); // barnacles
            screen.Fill(x + 1, S + 9, 2, 3, L.Shell);
            screen.Fill(x + 5, S + 11, 2, 3, L.Shell);
            var c = Mathf.FloorToInt(t * 5) % 9;
            for (var y = S + 4 + c; y < S + 60; y += 9) screen.Fill(x + 1, y, 3, 1, L.Wet[0]);
        }

        // weed swaying in steps
        void Weed(FishLight.UnderLight L, int x, int n, int h, float q, int seed)
        {
            for (var b = 0; b < n; b++)
            {
                int bx = x + b * 3 - n, bh = h - b % 2 * 5, foot = Bed(bx) + 1;
                for (var r = 0; r < bh; r++)
                {
                    var sway = Pix.Round(Mathf.Sin(q * 1.6f + seed + b * .9f + r * .22f) * 2 * r / bh);
                    var y = foot - r;
                    screen.Put(bx + sway - 1, y, L.Weed[2]);
                    screen.Put(bx + sway, y, r > bh - 3 ? L.Weed[0] : L.Weed[1]);
                    screen.Put(bx + sway + 1, y, L.Weed[2]);
                }
            }
        }
    }
}
