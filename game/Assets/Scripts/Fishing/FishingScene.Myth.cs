using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Shop
{
    /// <summary>
    /// The later mythics in the fishing scene (<see cref="Myth"/>, <see cref="MythBeats"/>). Each one's risen drawing and
    /// eye are baked from Gemini Neon's approved stills (ArtSource/mythics: fish/&lt;id&gt;_risen, &lt;id&gt;_gaze); what
    /// moves with time is drawn here: his first sign, the hush of the held breath, his shadow under the sea through the
    /// bite and the fight, his rise out of the sea and his leaving (the risen drawing moved and dissolved in or out), the
    /// line to Father's brass hook in his jaw, and the cut to his eye.
    /// </summary>
    public sealed partial class FishingScene
    {
        // where the line ends this frame (null: the float has it), how slack it is, and whether the hook shows at its end
        (Vector2 To, float Sag, bool Hook)? mythLine;
        readonly Dictionary<string, (JObject Art, Color32[] Px, int W, int H, int Stride)> mythArt = new();

        // Naga Kabut's scales and frill, from his drawing (ArtSource/mythics/naga_kabut.py)
        static readonly Color32 NScaleDeep = new(30, 60, 76, 255), NScaleMid = new(64, 126, 128, 255), NScaleHi = new(148, 210, 186, 255);
        static readonly Color32 NFrill = new(204, 108, 126, 255), NFrillHi = new(250, 208, 202, 255), NShadow = new(36, 58, 74, 255);
        // Si Mata Malam's skin and ink, from his drawing (ArtSource/mythics/si_mata_malam.py)
        static readonly Color32 SPale = new(238, 196, 204, 255), SMid = new(198, 128, 156, 255), SDeep = new(122, 62, 98, 255);
        static readonly Color32 SInk = new(34, 20, 46, 255), SShadow = new(44, 22, 56, 255);
        readonly Dictionary<string, int[]> mythFoot = new();
        // Lentera Laut's lights and the plankton's glow, from its drawing (ArtSource/mythics/lentera_laut.py)
        static readonly Color32 WGold = new(252, 226, 140, 255), WCyan = new(120, 230, 226, 255), WShadow = new(26, 32, 80, 255);
        // Penyu Pulau's skin under the sea and the island's birds (ArtSource/mythics/penyu_pulau.py)
        static readonly Color32 TShadow = new(30, 64, 60, 255), TBird = new(58, 52, 60, 255);

        /// <summary>A baked layer, its pixels top row first, a frame's size and a row's length, read once.</summary>
        (JObject Art, Color32[] Px, int W, int H, int Stride) MythArt(string name)
        {
            if (mythArt.TryGetValue(name, out var a)) return a;
            var (tex, art) = (Art.Texture("fish/" + name), Art.Json("fish/" + name));
            var (src, tw, th) = (tex.GetPixels32(), tex.width, tex.height);
            var px = new Color32[src.Length];
            for (var y = 0; y < th; y++) System.Array.Copy(src, (th - 1 - y) * tw, px, y * tw, tw);
            return mythArt[name] = (art, px, (int)art["w"], (int)art["h"], tw);
        }

        void MythUnder(Shot s, FishLight L, float t)
        {
            mythLine = null;
            if (s.Myth is not { } m || s.MythBeat is not { } phase) return;
            var k = s.MythT;
            switch (phase)
            {
                case MythPhase.Sign:
                    MythSign(m, s, L, k, t);
                    break;
                case MythPhase.Breath:
                    MythHush(m, L, Mathf.Clamp01(k / 1.2f), t);
                    if (m == Myths.PenyuPulau) IslandBirds(k);
                    break;
                case MythPhase.Bite:
                case MythPhase.Fight:
                    MythHush(m, L, 1, t);
                    MythShadow(m, s, k, t);
                    break;
                case MythPhase.Rise:
                case MythPhase.Gaze:
                    MythHush(m, L, 1, t);
                    if (m == Myths.PenyuPulau && phase == MythPhase.Rise) FlipperPass(k);
                    MythRisen(m, phase == MythPhase.Rise ? MythBeats.Up(k) : 1, false);
                    break;
                case MythPhase.Leave when m.Dives:
                    MythHush(m, L, 1 - MythBeats.Out(k), t);
                    MythDive(m, k);
                    break;
                case MythPhase.Leave:
                    var gone = MythBeats.Out(k);
                    MythHush(m, L, 1 - gone, t);
                    MythRisen(m, 1 - gone, true);
                    break;
                case MythPhase.Away:
                    MythHush(m, L, 1 - Mathf.Clamp01(k / MythBeats.Away), t);
                    break;
            }
        }

        // ---- his first sign, out on the water while the float waits
        void MythSign(Myth m, Shot s, FishLight L, float k, float t)
        {
            if (m == Myths.NagaKabut) NagaHumps(s, L, k, t);
            else if (m == Myths.SiMataMalam) SquidTip(k, t);
            else if (m == Myths.LenteraLaut) WhaleLights(k, t);
            else if (m == Myths.PenyuPulau && IslandLift(k) > 0) // the sea foaming at the island's foot as it rises
                for (var x = 140; x < 214; x++)
                    if ((x + (int)(t * 4)) % 3 != 0) screen.Put(x, Horizon, Foam);
        }

        /// <summary>How far the far island is raised as it breathes, at seconds into the sign: up two pixels and down
        /// again, slowly.</summary>
        static int IslandLift(float k) => Pix.Round(1 - Mathf.Cos(k * 1.3f));

        /// <summary>The far island this frame: raised as Penyu Pulau breathes, gone once he has swum to the jetty, and
        /// gone the rest of the day he is met.</summary>
        static (int Lift, bool Gone) Island(Shot s)
        {
            if (Catches.Met(Myths.PenyuPulau.Id)?.MetDay == Game.Day) return (0, true);
            if (s.Myth != Myths.PenyuPulau) return (0, false);
            return s.MythBeat switch
            {
                MythPhase.Sign => (IslandLift(s.MythT), false),
                MythPhase.Rise or MythPhase.Gaze or MythPhase.Leave => (0, true),
                _ => (0, false),
            };
        }

        // the island's birds flushed up off it in the held breath, flapping away to either side
        void IslandBirds(float k)
        {
            for (var i = 0; i < 7; i++)
            {
                var way = i % 2 == 0 ? -1 : 1;
                var (x, y) = (Pix.Round(162 + i * 5 + way * k * (6 + i * 2)), Pix.Round(62 - k * (8 + i % 3 * 2)));
                var up = (int)(k * 6 + i) % 2 == 0;
                screen.Put(x, y, TBird);
                screen.Put(x - 1, up ? y - 1 : y, TBird);
                screen.Put(x + 1, up ? y - 1 : y, TBird);
            }
        }

        // a giant flipper sweeping by under the jetty before his head comes up
        void FlipperPass(float k)
        {
            var u = Span(k, 0, 1.4f);
            if (u is <= 0 or >= 1) return;
            float cx = Mathf.Lerp(300, 120, u), cy = 156 + Mathf.Sin(u * Mathf.PI) * 4;
            for (var y = Water + 2; y < H; y++)
                for (var x = Pix.Round(cx - 34); x <= Pix.Round(cx + 34); x++)
                {
                    if ((uint)x >= W) continue;
                    var (dx, dy) = ((x - cx) / 34f, (y - cy - (x - cx) * .18f) / 7f); // long and tilted, its tip forward
                    if (dx * dx + dy * dy > 1) continue;
                    screen.P[y * W + x] = Pix.Mix(screen.P[y * W + x], TShadow, .55f * Mathf.Sin(u * Mathf.PI));
                }
        }

        // its lights in rows under the sea past the island, drifting toward the jetty and twinkling
        void WhaleLights(float k, float t)
        {
            var on = Smooth(k, 0, 1.5f);
            var head = Mathf.Lerp(300, 236, Smooth(k, 0, MythBeats.Sign));
            for (var i = 0; i < 9; i++)
            {
                var (x, y) = (Pix.Round(head + i * 7 + Mathf.Sin(i * 1.7f) * 2), Horizon + 6 + i % 3 * 2 + Pix.Round(Mathf.Sin(t * .8f + i) * .6f));
                var lit = on * (.55f + .45f * Mathf.Sin(t * 2.3f + i * 1.9f));
                if (lit <= .15f || (uint)x >= W) continue;
                var c = i % 3 == 1 ? WCyan : WGold;
                screen.P[y * W + x] = Pix.Mix(screen.P[y * W + x], c, lit);
                if (lit > .7f && x + 1 < W) screen.P[y * W + x + 1] = Pix.Mix(screen.P[y * W + x + 1], c, lit * .5f);
            }
        }

        // a pale arm's tip curling up out of the sea in the lantern's light, then gone again
        void SquidTip(float k, float t)
        {
            var up = Mathf.Sin(Mathf.PI * Span(k, 1.5f, 4.5f));
            if (up <= .02f) return;
            const int n = 16;
            float bx = LampX + 7, by = Water + 13, h = up * 15;
            for (var i = n; i >= 0; i--)
            {
                var u = i / (float)n;
                var x = bx - u * u * 6 + Mathf.Sin(t * 2.4f + u * 3) * u * 1.5f;
                var y = by - u * h + (u > .8f ? (u - .8f) * 18 : 0); // the curl at its tip
                var r = Mathf.Lerp(2.4f, .6f, u);
                for (var dy = -Pix.Round(r); dy <= Pix.Round(r); dy++)
                    for (var dx = -Pix.Round(r); dx <= Pix.Round(r); dx++)
                    {
                        if (dx * dx + dy * dy > r * r + .5f) continue;
                        var c = dx < 0 ? SMid : dx > 0 ? SDeep : SPale;
                        if (dx * dx + dy * dy > r * r - 1.5f) c = Ink;
                        screen.Put(Pix.Round(x) + dx, Pix.Round(y) + dy, c);
                    }
                if (i % 4 == 2) screen.Put(Pix.Round(x) - 1, Pix.Round(y), SPale); // a sucker on its inner side
            }
            for (var x = -5; x <= 5; x++) // the water ringing round it
                if ((x + (int)(t * 5)) % 3 != 0) screen.Put(Pix.Round(bx) + x, Pix.Round(by) + 2, Foam);
        }

        // the arches of his back, finned in rose, rising and sinking in turn through the fog as he swims to the float
        void NagaHumps(Shot s, FishLight L, float k, float t)
        {
            var veil = FogColour(L);
            var head = Mathf.Lerp(338, s.Land.x + 10, Smooth(k, 0, MythBeats.Sign));
            var y0 = Pix.Round(Mathf.Lerp(128, s.Land.y - 6, Smooth(k, 0, MythBeats.Sign)));
            for (var i = 0; i < 4; i++)
            {
                var up = Mathf.Sin(t * 2.1f - i * 1.25f);
                if (up <= .05f) continue;
                int cx = Pix.Round(head + i * 15), rx = 5 - (i == 3 ? 1 : 0), ry = Pix.Round(up * (4 - i * .5f)) + 1;
                for (var y = -ry; y <= 0; y++)
                {
                    var half = Pix.Round(rx * Mathf.Sqrt(Mathf.Max(0, 1 - (float)(y * y) / (ry * ry))));
                    for (var x = -half; x <= half; x++)
                    {
                        var c = y == -ry ? NScaleHi : x < 0 ? NScaleMid : NScaleDeep;
                        if (x == -half || x == half || y == -ry) c = y == -ry && x != -half && x != half ? NScaleHi : Ink;
                        screen.Put(cx + x, y0 + y, Pix.Mix(c, veil, .38f));
                    }
                }
                for (var j = -1; j <= 1; j++) // the frill's spines along the top of the arch
                {
                    var sx = cx + j * 3;
                    var top = y0 - ry - 2 + (j == 0 ? -1 : 0);
                    screen.Put(sx, top, Pix.Mix(NFrillHi, veil, .38f));
                    screen.Put(sx, top + 1, Pix.Mix(NFrill, veil, .38f));
                }
                for (var x = -rx - 2; x <= rx + 2; x++) // the water parting round it
                    if ((x + (int)(t * 6)) % 3 != 0) screen.Put(cx + x, y0 + 1, Pix.Mix(Foam, veil, .3f));
            }
        }

        // ---- the held breath's hush, held through his rise and lifted as he leaves (0-1)
        void MythHush(Myth m, FishLight L, float k, float t)
        {
            if (k <= 0) return;
            if (m == Myths.NagaKabut) NagaFog(L, k, t);
            else if (m == Myths.SiMataMalam) SquidInk(k, t);
            else if (m == Myths.LenteraLaut) PlanktonRoad(k, t);
            else if (m == Myths.PenyuPulau) LongSwell(k, t);
        }

        // long swells rolling in from the island to the jetty, one after another, each a pale lifted line on the sea
        void LongSwell(float k, float t)
        {
            for (var n = 0; n < 2; n++)
            {
                var u = (t * .22f + n * .5f) % 1; // 0 at the horizon, 1 at the jetty
                var y = Pix.Round(Horizon + 3 + u * u * (H - Horizon - 6));
                var a = Mathf.Round(k * Mathf.Sin(u * Mathf.PI) * .7f * 4) / 4;
                if (a <= 0) continue;
                for (var x = 0; x < W; x++)
                {
                    var at = (y + Pix.Round(Mathf.Sin(x * .05f + n) * (1 + u * 2))) * W + x;
                    if (at >= 0 && at < screen.P.Length) screen.P[at] = Pix.Mix(screen.P[at], Foam, a * (Pix.Hash(x * 3 + n) > .3f ? 1 : .4f));
                }
            }
        }

        // the plankton lighting up in a road across the sea, from past the island to the jetty's end
        void PlanktonRoad(float k, float t)
        {
            for (var y = Horizon + 2; y < H; y++)
            {
                var u = (y - Horizon) / (float)(H - Horizon); // 0 far, 1 near
                var (mid, half) = (Mathf.Lerp(262, JettyEnd + 22, u), Mathf.Lerp(6, 46, u));
                var reach = Smooth(k, u * .6f, u * .6f + .5f); // it lights from far to near
                for (var x = Pix.Round(mid - half); x <= Pix.Round(mid + half); x++)
                {
                    if ((uint)x >= W) continue;
                    var edge = 1 - Mathf.Abs(x - mid) / half;
                    var speck = Pix.Hash(x * 7 + y * 131 + (int)(t * 3) * 17);
                    var a = Mathf.Round(Mathf.Clamp01(edge * 1.6f) * reach * (speck > .55f ? .75f : .28f) * 4) / 4;
                    if (a > 0) screen.P[y * W + x] = Pix.Mix(screen.P[y * W + x], speck > .93f ? WGold : WCyan, a);
                }
            }
        }

        // dark purple ink spreading out from under the lantern, swallowing the stars on the sea
        void SquidInk(float k, float t)
        {
            float cx = LampX, cy = Water + 10, rx = 30 + k * 150, ry = 8 + k * 30;
            for (var y = Horizon; y < H; y++)
                for (var x = 0; x < W; x++)
                {
                    var (dx, dy) = ((x - cx) / rx, (y - cy) / ry);
                    var d = Mathf.Sqrt(dx * dx + dy * dy) + .25f * (Mathf.Sin(x * .09f + t * .7f) + Mathf.Sin(y * .3f - t * .5f)) * .5f;
                    var a = Mathf.Round(Mathf.Clamp01((1.15f - d) * 2.5f) * .8f * k * 6) / 6;
                    if (a > 0) screen.P[y * W + x] = Pix.Mix(screen.P[y * W + x], SInk, a);
                }
        }

        // the fog thickening till the lighthouse is gone: a veil over sky and far sea, banks drifting in it
        void NagaFog(FishLight L, float k, float t)
        {
            var veil = FogColour(L);
            for (var y = 0; y < Horizon + 44; y++)
            {
                var at = y < Horizon ? .42f + .2f * (y / (float)Horizon) : .62f * (1 - (y - Horizon) / 44f);
                var band = y / 4;
                var (len, at0, speed) = (.015f + .01f * Pix.Hash(band + 40), Pix.Hash(band + 43) * 6.3f, .12f + .12f * Pix.Hash(band + 47));
                for (var x = 0; x < W; x++)
                {
                    var bank = Mathf.Clamp01(Mathf.Sin(x * len + t * speed + at0) * 1.6f - .5f);
                    var a = Mathf.Round(Mathf.Clamp01((at + .22f * bank) * k) * 6) / 6;
                    if (a > 0) screen.P[y * W + x] = Pix.Mix(screen.P[y * W + x], veil, a);
                }
            }
            // the lighthouse goes first
            for (var y = 30; y < Horizon; y++)
                for (var x = 84; x < 114; x++)
                {
                    var edge = Mathf.Min(x - 84, 113 - x, y - 30) / 6f;
                    screen.P[y * W + x] = Pix.Mix(screen.P[y * W + x], veil, Mathf.Clamp01(k * Mathf.Min(1, .5f + edge)));
                }
        }

        // ---- his shadow under the sea from the bite through the fight: a long dark shape that runs with the bar's fish,
        // the line taut to its head
        void MythShadow(Myth m, Shot s, float k, float t)
        {
            var head = new Vector2(s.Land.x - 4 + s.MythLunge.x, s.Land.y + 4 + s.MythLunge.y);
            var (len, shade) = m == Myths.NagaKabut ? (64, NShadow) : m == Myths.LenteraLaut ? (80, WShadow) : m == Myths.PenyuPulau ? (90, TShadow) : (48, SShadow);
            for (var i = 0; i < len; i++)
            {
                var u = i / (float)len;
                var x = head.x + i * 1.1f;
                var y = head.y + Mathf.Sin(t * 5 - i * .22f) * 3 * u + i * .12f;
                var r = Mathf.Lerp(3.2f, .8f, u);
                for (var dy = -Pix.Round(r); dy <= Pix.Round(r); dy++)
                {
                    var py = Pix.Round(y) + dy;
                    if (py <= Water || py >= H) continue;
                    var at = py * W + Pix.Round(x);
                    if (Pix.Round(x) is >= 0 and < W) screen.P[at] = Pix.Mix(screen.P[at], shade, .5f * (1 - u * .5f));
                }
            }
            mythLine = (head, 0, false);
        }

        // ---- his risen drawing, `up` of the way risen (0 under the sea, 1 risen); leaving, the same in reverse
        void MythRisen(Myth m, float up, bool leaving)
        {
            var (art, px, w, h, stride) = MythArt(m.Id + "_risen");
            int x0 = (int)art["x"], y0 = (int)art["y"], water = (int)art["water"];
            var hook = new Vector2((float)art["hook"][0], (float)art["hook"][1]);
            var low = 1 - up;
            var cover = up * up * (3 - 2 * up);
            // Naga Kabut: the trunk on the right rises out of the sea, the neck and head come down out of the fog (and go
            // back up into it); the fog and the sea round him part in. Anything else rises out of the sea, each part out
            // of its own waterline: a column's lowest painted row above the sea row
            int Shift(int x) => m == Myths.NagaKabut && x < 250 ? -Pix.Round(low * 70) : Pix.Round(low * 95);
            var foot = MythFoot(m.Id + "_risen");
            for (var ly = 0; ly < h; ly++)
                for (var lx = 0; lx < w; lx++)
                {
                    var c = px[ly * stride + lx];
                    if (c.a < 128) continue;
                    int x = x0 + lx, y = y0 + ly;
                    if (y >= water) // the sea's part: dissolved in where he breaks it
                    {
                        if (Pix.Dither(x, y) < cover) screen.P[y * W + x] = c;
                        continue;
                    }
                    var shift = Shift(x);
                    var to = y + shift;
                    if (shift > 0 && to > Mathf.Min(water - 1, foot[lx]) || to < 0 || to >= H) continue; // under the sea yet, or off the frame
                    if (shift < 0 && Pix.Dither(x, y) >= cover) continue; // in the fog yet
                    screen.P[to * W + x] = c;
                }
            var hookAt = hook + new Vector2(0, Shift(Pix.Round(hook.x)));
            mythLine = leaving && up < .7f ? (new Vector2(hook.x + 18, Water + 14), 10, true) : (hookAt, 0, false);
        }

        /// <summary>His leaving's frame at seconds into it (fish/&lt;id&gt;_leave): his tail half out, raised before the moon,
        /// then sliding under, then gone (-1).</summary>
        public static int DiveFrame(float k) => k < 1 ? 0 : k < 2.6f ? 1 : k < 3.6f ? 2 : -1;

        // his tail rising and diving, each frame of it dissolving in over the last; the line slack, the hook free on it
        void MythDive(Myth m, float k)
        {
            mythLine = (new Vector2(JettyEnd + 20, Water + 14), 10, true);
            var frame = DiveFrame(k);
            if (frame < 0) return;
            var (_, px, w, h, stride) = MythArt(m.Id + "_leave");
            var cover = frame == 0 ? Smooth(k, 0, .5f) : 1;
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var c = px[y * stride + frame * w + x];
                    if (c.a >= 128 && Pix.Dither(x, y) < cover) screen.P[y * W + x] = c;
                }
        }

        // each column of a risen drawing: its lowest painted row above the sea row, in the scene
        int[] MythFoot(string name)
        {
            if (mythFoot.TryGetValue(name, out var foot)) return foot;
            var (art, px, w, h, stride) = MythArt(name);
            int y0 = (int)art["y"], water = (int)art["water"];
            foot = new int[w];
            for (var lx = 0; lx < w; lx++)
            {
                foot[lx] = water - 1;
                for (var ly = Mathf.Min(h, water - y0) - 1; ly >= 0; ly--)
                    if (px[ly * stride + lx].a >= 128) { foot[lx] = y0 + ly; break; }
            }
            return mythFoot[name] = foot;
        }

        /// <summary>The line to him from the rod's tip: taut to his shadow or his jaw, or slack with Father's hook free on it.</summary>
        void MythLine(Vector2Int tip)
        {
            if (mythLine is not { } ln) return;
            var to = new Vector2Int(Pix.Round(ln.To.x), Pix.Round(ln.To.y));
            if (ln.Sag > .2f) Sag(tip, to, ln.Sag);
            else screen.Line(tip.x, tip.y, to.x, to.y, LineColour);
            if (ln.Hook) Mark("hook_small", to.x - 1, to.y - 1);
        }

        /// <summary>How dark the cut to his eye is and how much of the eye shows, at seconds into the gaze.</summary>
        public static (float Dark, float Show) MythCut(float g)
        {
            const float span = MythBeats.GazeOut - MythBeats.GazeIn, down = MythBeats.Cut * .9f;
            if (g < 0 || g >= span) return (0, 0);
            if (g < down) return (Span(g, 0, down), 0);
            if (g < MythBeats.Cut) return (1, 0);
            if (g < MythBeats.Cut + .12f) return (1, Span(g, MythBeats.Cut, MythBeats.Cut + .12f));
            if (g > span - down) return (1 - Span(g, span - down, span), 0);
            if (g > span - MythBeats.Cut - .12f) return (1, 1 - Span(g, span - MythBeats.Cut - .12f, span - MythBeats.Cut));
            return (1, 1);
        }

        /// <summary>Over everything: his eye fills the frame.</summary>
        void MythEye(Shot s)
        {
            if (s.Myth is not { } m || s.MythBeat != MythPhase.Gaze) return;
            var (dark, show) = MythCut(s.MythT);
            if (dark > .01f)
                for (var i = 0; i < screen.P.Length; i++) screen.P[i] = Pix.Mix(screen.P[i], Ink, Mathf.Clamp01(dark));
            if (show <= .01f) return;
            var (_, px, w, h, stride) = MythArt(m.Id + "_gaze");
            var frame = MythBeats.GazeFrame(s.MythT);
            var bob = Pix.Round(Mathf.Sin(s.MythT * 1.3f) * 1.2f);
            for (var y = 0; y < H; y++)
            {
                var sy = Mathf.Clamp(y - bob, 0, h - 1);
                for (var x = 0; x < W; x++)
                {
                    var c = px[sy * stride + frame * w + x];
                    screen.P[y * W + x] = show >= 1 ? c : Pix.Mix(screen.P[y * W + x], c, show);
                }
            }
        }
    }
}
