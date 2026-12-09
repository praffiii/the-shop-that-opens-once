using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Shop
{
    /// <summary>
    /// The sky and the coast seen from the end of Arlo's jetty, as the mockup fishing-water.html draws them: a stepped
    /// gradient with soft wavy edges, the sun or a full moon with its halo, three layers of cloud (or the overcast and
    /// rain far out at sea), the stars and a faint milky way; to the left the point, with Theo's studio on the cliff,
    /// what is left of the 1952 rope bridge and the small fog lighthouse whose beam sweeps the night; a far island.
    /// What does not move is painted once per light and kept.
    /// </summary>
    public static class FishingSky
    {
        const int W = FishingScene.W, Horizon = FishingScene.Horizon;
        /// <summary>The lighthouse: its foot on the point, and its lamp.</summary>
        static readonly int LighthouseX = 98, LampY = Horizon - PointHeight(98) - 18;

        static readonly Color32 Foam = Pix.Hex("#f2feff"), Beam = Pix.Hex("#fff6c8"), Flare = Pix.Hex("#fffbe6");
        static readonly Color32 StarWhite = Pix.Hex("#ffffff"), StarCross = Pix.Hex("#c2cdf5"), StarWarm = Pix.Hex("#fffbe6"), StarCool = Pix.Hex("#9aa6e0");
        static readonly Color32 MoonShade = Pix.Hex("#f6f0d8"), Crater = Pix.Hex("#e4dcc0"), MoonDark = Pix.Hex("#46508c");
        static readonly Color32[] Meteor = { Pix.Hex("#ffffff"), Pix.Hex("#e6ecff"), Pix.Hex("#c2cdf5"), Pix.Hex("#8a95dc"), Pix.Hex("#6a7fd6") };
        // what does not move, painted once per light: keyed "{part}|{light id}|...", and a blend's dropped when the next comes
        static readonly Dictionary<string, Pixmap> cache = new();
        static string blend;

        /// <summary>The sky and the coast; the far island raised by `lift` pixels as it breathes, or gone (Penyu Pulau).</summary>
        public static void Draw(Pixmap screen, FishLight L, float t, int lift = 0, bool islandGone = false)
        {
            if (L.Id.Contains('@') && L.Id != blend)
            {
                if (blend != null)
                    foreach (var key in cache.Keys.Where(k => k.Contains("|" + blend + "|")).ToList()) cache.Remove(key);
                blend = L.Id;
            }
            Copy(Cached($"sky|{L.Id}|", () => Gradient(L)), screen);
            if (L.Stars > 0) Night(screen, L, t);
            if (L.Sun is { } sun)
            {
                screen.Disc(sun.x, sun.y, L.SunRadius + 13, new Color32(255, 240, 210, 255), .08f);
                screen.Disc(sun.x, sun.y, L.SunRadius + 8, new Color32(255, 240, 210, 255), .12f);
                screen.Disc(sun.x, sun.y, L.SunRadius + 4, new Color32(255, 244, 220, 255), .18f);
                for (var i = 0; i < 3; i++) screen.Disc(sun.x, sun.y, L.SunRadius - i * 3, L.SunRings[i]);
            }
            if (L.Deck != null && L.DeckCover > 0) Overcast(screen, L, t);
            if (L.Cirrus > 0)
                for (var i = 0; i < 3; i++)
                {
                    var x0 = (Pix.Hash(i + 20) * W + t * .8f) % (W + 60) - 50;
                    for (var s = 0; s < 46; s++)
                        if (Pix.Hash(s * 1.3 + i) > .3f) screen.Mix(Pix.Round(x0 + s), Pix.Round(6 + i * 7 + Mathf.Sin(s * .14f + i) * 2.2f), L.Cloud[0], .45f * L.Cirrus);
                }
            for (var k = 0; k < L.Streaks.Length; k++) // long thin streaks low over the sea, one across the setting sun
            {
                var st = L.Streaks[k];
                var (y, len, cover) = (st[0], st[2], L.StreakCover?[k] ?? 1);
                var x0 = (st[1] + t * .5f) % (W + len) - len * .5f;
                for (var s = 0; s < len; s++)
                {
                    if (Pix.Dither(s, 0) < cover) screen.Put(Pix.Round(x0 + s), y, L.Cloud[0]);
                    if (s > 3 && s < len - 4 && Pix.Dither(s, 1) < cover) screen.Put(Pix.Round(x0 + s), y + 1, L.Cloud[1]);
                }
            }
            for (var k = 0; k < L.Cumulus.Length; k++)
            {
                var cu = L.Cumulus[k];
                var (seed, w, h) = ((int)cu[0], (int)cu[1], (int)cu[2]);
                var span = W + w + 40;
                screen.Over(Cached($"cu|{L.Id}|{seed}-{w}x{h}", () => Cumulus(L, seed, w, h)), Mathf.RoundToInt((Pix.Hash(seed) * span + t * cu[4]) % span) - w - 20, (int)cu[3], L.CumulusCover?[k] ?? 1);
            }
            if (L.Curtains != null && L.CurtainCover > 0) Curtains(screen, L, t);
            if (!islandGone)
            {
                var island = Cached($"island|{L.Id}|", () => Island(L));
                screen.Over(island, 0, 0);
                if (lift > 0) screen.Over(island, 0, -lift);
            }
            screen.Over(Cached($"coast|{L.Id}|", () => Coast(L)), 0, 0);
            if (L.Beam > 0) Lighthouse(screen, t, L.Beam);
        }

        /// <summary>The surf at the foot of the point, drawn over the sea.</summary>
        public static void Surf(Pixmap screen, FishLight L, float t)
        {
            for (var x = 0; x < 125; x++)
            {
                if (PointHeight(x) == 0) continue;
                if (Pix.Hash(Mathf.Floor((x + t * 3) / 3) * 1.7) > .62f) screen.Put(x, Horizon, Pix.Hash(x * 3.3) > .5f ? Foam : L.Hi);
                if (Pix.Hash(Mathf.Floor((x - t * 2) / 4) * 2.3 + 5) > .7f) screen.Put(x, Horizon + 1, L.Hi);
            }
            var ph = t % 2.6f / .8f; // now and then a wave breaks on the rocks
            if (ph < 1)
                for (var i = 0; i < 6; i++) screen.Put(110 + i * 2, Pix.Round(Horizon - 1 - Mathf.Sin(ph * Mathf.PI) * (3 + i % 3 * 2)), Foam);
        }

        static Pixmap Cached(string key, System.Func<Pixmap> paint)
        {
            if (!cache.TryGetValue(key, out var p)) cache[key] = p = paint();
            return p;
        }

        static void Copy(Pixmap from, Pixmap to) => System.Array.Copy(from.P, to.P, from.P.Length);

        // The palette's six keys stepped into eleven bands, their edges rippling a pixel or two; at night the milky way
        // across it, a faint lighter band thick with dim stars.
        static Pixmap Gradient(FishLight L)
        {
            var p = new Pixmap(W, Horizon);
            var n = L.Sky.Length * 2 - 1;
            var bh = Horizon / (float)n;
            var bands = new Color32[n];
            for (var b = 0; b < n; b++) bands[b] = Pix.Mix(L.Sky[b >> 1], L.Sky[Mathf.Min(L.Sky.Length - 1, (b >> 1) + 1)], (b & 1) * .5f);
            Color32 milk = Pix.Hex("#7a88d8"), star = Pix.Hex("#b0baf0");
            for (var y = 0; y < Horizon; y++)
                for (var x = 0; x < W; x++)
                {
                    var j = Mathf.Sin(x * .043f + y * .21f) * 1.1f + Mathf.Sin(x * .127f + y * .07f) * .6f;
                    var c = bands[Mathf.Clamp(Mathf.FloorToInt((y + j) / bh), 0, n - 1)];
                    if (L.Stars > 0)
                    {
                        var m = Mathf.Abs(x - (40 + y * 2.6f)) - 10 - Mathf.Sin(y * .3f + x * .05f) * 4;
                        if (m < 0 && Pix.Hash(x * .31 + y * 1.7) > .55f) c = Pix.Mix(c, milk, .28f);
                        if (m < 4 && Pix.Hash(x * 1.13 + y * 7.9) > .94f) c = Pix.Mix(c, star, .7f);
                    }
                    p.P[y * W + x] = c;
                }
            return p;
        }

        // Stars in three sizes, some twinkling; now and then a shooting star; the full moon with its craters and halo.
        static void Night(Pixmap screen, FishLight L, float t)
        {
            var moon = L.Moon ?? new Vector2Int(-99, -99);
            var stars = 110 + Pix.Round(80 * (1 - FishLight.Lit(L.MoonPhase))); // more show the darker the moon
            for (var i = 0; i < stars; i++)
            {
                int x = (int)(Pix.Hash(i) * W), y = (int)(Pix.Hash(i + 50) * (Horizon - 8));
                if (Mathf.Abs(x - moon.x) < 14 && Mathf.Abs(y - moon.y) < 14) continue;
                var kind = Pix.Hash(i + 99);
                var tw = Mathf.FloorToInt(t * 3 + i * 1.7f) % 7;
                if (kind > .95f)
                {
                    screen.Put(x, y, StarWhite);
                    if (tw < 3)
                    {
                        screen.Put(x - 1, y, StarCross);
                        screen.Put(x + 1, y, StarCross);
                        screen.Put(x, y - 1, StarCross);
                        screen.Put(x, y + 1, StarCross);
                    }
                }
                else if (tw != 0) screen.Put(x, y, kind > .7f ? StarWarm : StarCool);
            }
            var ph = t % 9;
            if (ph < .7f)
            {
                var n = Mathf.Floor(t / 9);
                float sx = 90 + Pix.Hash(n) * 180, sy = 6 + Pix.Hash(n + 3) * 18, k = ph / .7f;
                for (var j = 0; j < Meteor.Length; j++) screen.Put(Pix.Round(sx - 60 * k + j * 2.7f), Pix.Round(sy + 22 * k - j), Meteor[j]);
            }
            if (L.Moon is not { } m) return;
            var (r, day) = (L.MoonRadius, L.MoonPhase);
            var lit = FishLight.Lit(day);
            screen.Disc(m.x, m.y, r + 10, new Color32(220, 228, 255, 255), .07f * lit);
            screen.Disc(m.x, m.y, r + 6, new Color32(220, 228, 255, 255), .10f * lit);
            screen.Disc(m.x, m.y, r + 3, new Color32(240, 244, 255, 255), .14f * lit);
            // the day's shape: the lit part warm with its bright rim, the dark part a faint blue disc against the sky
            for (var dy = -r; dy <= r; dy++)
                for (var dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dy * dy > r * r) continue;
                    if (!FishLight.Lit(day, dx, dy, r)) screen.Mix(m.x + dx, m.y + dy, MoonDark, .55f);
                    else screen.Put(m.x + dx, m.y + dy, (dx - 1) * (dx - 1) + (dy - 1) * (dy - 1) <= (r - 1) * (r - 1) ? MoonShade : StarWarm);
                }
            foreach (var (dx, dy, s) in new[] { (-3, -2, 2), (2, 1, 2), (-1, 3, 1), (3, -3, 1), (-4, 2, 1) })
                for (var j = 0; j < s; j++)
                    for (var i = 0; i < s; i++)
                        if (FishLight.Lit(day, dx + i, dy + j, r)) screen.Put(m.x + dx + i, m.y + dy + j, Crater);
        }

        // The overcast: layers of grey deck, each with a soft lit lip, darker higher up.
        static void Overcast(Pixmap screen, FishLight L, float t)
        {
            for (var k = 0; k < L.Deck.Length; k++)
            {
                var (edge, col) = L.Deck[k];
                var lip = Pix.Mix(col, L.Sky[^1], .35f);
                for (var x = 0; x < W; x++)
                {
                    var u = x + t * (1.2f + k * .5f);
                    var e = Pix.Round(edge + Mathf.Sin(u * .045f + k) * 3 + Mathf.Sin(u * .13f + k * 2) * 1.5f + (Pix.Hash(Mathf.Floor(u / 3) + k * 50) > .7f ? 1 : 0));
                    if (L.DeckCover >= 1) screen.Fill(x, 0, 1, e, col);
                    else
                        for (var y = 0; y < e; y++)
                            if (Pix.Dither(x, y) < L.DeckCover) screen.Put(x, y, col);
                    if (Pix.Dither(x, e) < L.DeckCover) screen.Put(x, e, lip);
                }
            }
        }

        // Rain falling far out at sea: a soft veil hanging from the deck, thinning at its sides and toward the sea,
        // slanting with the wind and drifting slowly, with faint streaks running down through it.
        static void Curtains(Pixmap screen, FishLight L, float t)
        {
            const int Top = 30;
            var veil = L.Cloud[2];
            var streak = Pix.Mix(veil, new Color32(0, 0, 0, 255), .16f);
            for (var k = 0; k < L.Curtains.Length; k++)
            {
                var (x0, w) = L.Curtains[k];
                var cx = x0 + Mathf.Sin(t * .05f + k * 2) * 12;
                for (var y = Top; y < Horizon; y++)
                {
                    var f = (y - Top) / (float)(Horizon - Top);
                    var c = cx + (y - Top) * .35f;
                    var hw = w * .5f * (1 - .25f * f) * (1 + .15f * Mathf.Sin(y * .3f + k));
                    for (var x = Mathf.Max(0, Mathf.FloorToInt(c - hw)); x < Mathf.Min(W, Mathf.CeilToInt(c + hw)); x++)
                    {
                        var e = Mathf.Abs(x - c) / hw;
                        var fade = (1 - e * e) * Mathf.Min(1, (y - Top) / 6f) * (1 - f * .45f);
                        var sx = Pix.Round(x - (y - Top) * .35f); // streaks follow the slant
                        var line = Pix.Hash(sx * 1.37 + k * 9) > .55f && (y + Mathf.FloorToInt(t * 26) + Mathf.FloorToInt(Pix.Hash(sx * 2.1) * 9)) % 9 < 4;
                        screen.Mix(x, y, line ? streak : veil, (line ? .3f : .2f) * fade * L.CurtainCover);
                    }
                }
            }
        }

        // A cumulus: round lobes on a flat base; a pixel belongs to the front-most lobe holding it and is shaded by where
        // it sits on that lobe, so each lobe's lit top stands out against the one behind it, and the belly is in shade.
        static Pixmap Cumulus(FishLight L, int seed, int w, int h)
        {
            var p = new Pixmap(w, h);
            var n = 4 + (int)(Pix.Hash(seed) * 3);
            var bottom = h - 1;
            var lobes = new List<Vector3>();
            for (var i = 0; i < n; i++)
            {
                var f = i / (n - 1f);
                var r = h * (.34f + Pix.Hash(seed * 3 + i) * .3f) * (1 - Mathf.Abs(f - .5f) * .6f);
                lobes.Add(new Vector3(w * (.14f + .72f * f) + (Pix.Hash(seed + i * 7) - .5f) * 6, bottom - r * (.55f + Pix.Hash(seed + i) * .35f), r));
            }
            lobes.Add(new Vector3(w * .5f, bottom - h * .5f, h * .5f));
            var (lit, mid, shade) = (L.Cloud[0], L.Cloud[1], L.Cloud[2]);
            var side = L.Coast.Side;
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    Vector3? front = null;
                    foreach (var l in lobes)
                        if (y <= bottom && (x - l.x) * (x - l.x) + (y - l.y) * (y - l.y) <= l.z * l.z && (front == null || l.y > front.Value.y)) front = l;
                    if (front is not { } o) continue;
                    var light = -(y - o.y) / o.z * .85f + (x - o.x) / o.z * side * .45f;
                    var c = light > .5f ? lit : light < -.25f || y >= bottom - 1 ? shade : mid;
                    if (light > .3f && light <= .5f && (x + y) % 2 == 0) c = lit; // a dithered step between lit and middle
                    if (light < -.05f && light >= -.25f && (x + y) % 2 == 0) c = shade;
                    p.P[y * w + x] = c;
                }
            return p;
        }

        /// <summary>The point's height above the horizon: cliff, the gap where the rope bridge hung, the lower point falling to rocks.</summary>
        public static int PointHeight(int x)
        {
            if (x < 0 || x > 124) return 0;
            if (x < 56) return Pix.Round(23 + Mathf.Sin(x * .21f) * 1.4f + Mathf.Sin(x * .07f + 1) * 1.8f - Mathf.Max(0, x - 46) * .4f);
            if (x < 69) return 4 + (x % 5 == 0 ? 1 : 0);
            if (x < 105) return Pix.Round(15 - (x - 69) * .2f + Mathf.Sin(x * .3f) * .8f);
            return Mathf.Max(0, Pix.Round(5 - (x - 105) * .28f + Mathf.Sin(x * .9f) * 1.2f));
        }

        // The far island in the haze, in two layers, its trees on top: the shell of Penyu Pulau.
        static Pixmap Island(FishLight L)
        {
            var p = new Pixmap(W, Horizon);
            var C = L.Coast;
            var haze = L.Sky[^1];
            Color32 Tint(Color32 c, float k) => Pix.Mix(c, haze, k);
            for (var x = 138; x < 216; x++)
            {
                var h = Pix.Round(4 + 3 * Mathf.Sin((x - 138) / 78f * Mathf.PI) + (x % 7 < 3 ? 1 : 0));
                p.Fill(x, Horizon - h, 1, h, Tint(C.Rock, .62f));
            }
            for (var x = 158; x < 198; x++)
            {
                var h = Pix.Round(2 + 7 * Mathf.Pow(Mathf.Sin((x - 158) / 40f * Mathf.PI), .7f));
                p.Fill(x, Horizon - h, 1, h, Tint(C.Dark, .45f));
                p.Put(x, Horizon - h, Tint(x > 178 && C.Side > 0 ? C.Rim : C.Top, .45f));
            }
            foreach (var (cx, r) in new[] { (172, 3), (177, 4), (183, 3) }) p.Disc(cx, Horizon - 9 - r + 2, r, Tint(C.Tree, .45f));
            return p;
        }

        // The coast in the haze: the point with its strata, grass and trees, Theo's studio, the rope bridge's remains
        // and the lighthouse.
        static Pixmap Coast(FishLight L)
        {
            var p = new Pixmap(W, Horizon);
            var C = L.Coast;
            var haze = L.Sky[^1];
            Color32 Tint(Color32 c, float k) => Pix.Mix(c, haze, k);

            var face = Pix.Mix(C.Rock, C.Rim, .45f);
            for (var x = 0; x < 125; x++)
            {
                var h = PointHeight(x);
                if (h == 0) continue;
                bool down = PointHeight(x + 1) < h - 1, up = PointHeight(x - 1) < h - 1;
                for (var y = Horizon - h; y < Horizon; y++)
                {
                    var fromTop = y - (Horizon - h);
                    var c = fromTop > h * .62f + Mathf.Sin(x * .4f) * 1.5f ? Pix.Mix(C.Rock, C.Dark, .55f) : C.Rock;
                    if ((y + Mathf.FloorToInt(x * .18f + Mathf.Sin(x * .09f) * 2)) % 6 == 0 && Pix.Hash(Mathf.Floor(x / 4f) * 3.1 + y) > .35f) c = C.Dark;
                    if (Pix.Hash(x * 1.7) > .93f && fromTop > h * .3f && fromTop < h * .75f) c = C.Dark;
                    if (down && C.Side > 0 && fromTop < h * .8f) c = face; // a face turned to the light
                    if (up) c = C.Dark;
                    if (fromTop < (x > 56 && x < 69 ? 0 : 2)) c = fromTop == 0 && (down || (C.Side > 0 && PointHeight(x + 2) < h)) ? C.Rim : C.Top;
                    if (fromTop >= h - 2) c = C.Dark;
                    p.Put(x, y, Tint(c, .14f));
                }
            }
            foreach (var (x, r) in new[] { (5, 3), (11, 2), (17, 3), (38, 3), (44, 2), (78, 2), (84, 3) })
            {
                var y = Horizon - PointHeight(x) - r + 1;
                p.Disc(x, y, r, Tint(C.Tree, .22f));
                p.Put(x + 1, y - r + 1, Tint(C.Top, .22f));
            }

            { // Theo's studio on the cliff, its window lit from dusk
                int x = 24, y = Horizon - PointHeight(24);
                p.Fill(x - 4, y - 5, 9, 5, Tint(C.Wall, .22f));
                p.Fill(x - 4, y - 5, 1, 5, Tint(Pix.Hex("#b8a890"), .22f));
                for (var k = 0; k < 3; k++) p.Fill(x - 5 + k, y - 6 - k, 11 - 2 * k, 1, Tint(Pix.Hex("#a0584a"), .22f));
                p.Fill(x + 2, y - 9, 1, 2, Tint(Pix.Hex("#6a4a3a"), .22f));
                p.Fill(x - 1, y - 4, 2, 2, L.Window ? Pix.Hex("#ffd86a") : Tint(Pix.Hex("#5a6a8a"), .22f));
            }
            { // what is left of the rope bridge: a post on each side and the rope hanging down the cliff
                int ax = 55, ay = Horizon - PointHeight(55), bx = 70, by = Horizon - PointHeight(70);
                var rope = Tint(Pix.Hex("#6a4a36"), .22f);
                p.Fill(ax, ay - 4, 1, 4, rope);
                p.Fill(bx, by - 4, 1, 4, rope);
                p.Line(ax, ay - 3, ax + 2, ay + 3, rope);
                p.Line(ax + 2, ay + 3, ax + 3, ay + 9, rope);
                p.Line(bx, by - 3, bx - 2, by + 2, rope);
            }
            { // the fog lighthouse on the point: white banded red, a gallery, the lamp room, a red dome
                int x = LighthouseX, y = Horizon - PointHeight(x), top = y - 15;
                p.Fill(x - 3, y - 2, 7, 2, Tint(C.Dark, .22f));
                for (var yy = top; yy < y - 2; yy++)
                {
                    var band = (yy - top) % 8 >= 4;
                    var w = yy > top + 8 ? 5 : 4;
                    var x0 = x - (w >> 1);
                    p.Fill(x0, yy, w, 1, Tint(Pix.Hex(band ? "#d0544a" : "#f4f0e8"), .2f));
                    p.Put(x0 + w - 1, yy, Tint(Pix.Hex(band ? "#9a3a36" : "#b8b4c0"), .2f));
                }
                var iron = Tint(Pix.Hex("#4a4458"), .2f);
                var dome = Tint(Pix.Hex("#b84a44"), .2f);
                p.Fill(x - 3, top - 1, 7, 1, iron);
                p.Fill(x - 1, top - 4, 3, 3, L.Window ? Pix.Hex("#fff6c0") : Tint(Pix.Hex("#8fa0b8"), .2f));
                p.Fill(x - 2, top - 5, 5, 1, dome);
                p.Fill(x - 1, top - 6, 3, 1, dome);
                p.Fill(x, top - 8, 1, 2, iron);
            }
            return p;
        }

        // The lamp's beam sweeps round, a wedge of light across the sky, flaring when it turns to us.
        static void Lighthouse(Pixmap screen, float t, float on)
        {
            var a = t * .9f;
            float s = Mathf.Sin(a), c = Mathf.Cos(a), len = 130 * Mathf.Abs(s);
            var dir = s < 0 ? -1 : 1;
            int lx = LighthouseX, ly = LampY;
            for (var y = Mathf.Max(0, ly - 14); y < Mathf.Min(Horizon, ly + 14); y++)
                for (var x = 0; x < W; x++)
                {
                    var along = (x - lx) * dir;
                    if (along < 2 || along > len) continue;
                    var hw = .8f + along * .07f;
                    var dy = Mathf.Abs(y - ly - along * .015f);
                    if (dy >= hw) continue;
                    screen.Mix(x, y, Beam, (dy < hw * .45f ? .24f : .12f) * (1 - along / len * .7f) * on);
                }
            if (c <= .9f || on < .5f) return;
            var f = (c - .9f) / .1f;
            screen.Disc(lx, ly, 2 + Pix.Round(f * 3), new Color32(255, 246, 200, 255), .35f + f * .4f);
            screen.Fill(lx - 4 - Pix.Round(f * 4), ly, 9 + Pix.Round(f * 8), 1, Flare);
            screen.Fill(lx, ly - 3, 1, 7, Flare);
        }
    }
}
