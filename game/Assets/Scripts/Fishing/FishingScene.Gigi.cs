using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Shop
{
    /// <summary>
    /// Si Gigi Batu in the fishing scene, as the approved mock moves him (docs/superpowers/specs/
    /// 2026-12-05-si-gigi-batu-animated-art/: mock.src.html's frame() and risen(), art.js's live parts). His painted parts
    /// are strips from ArtSource (fish/gigi_head, gigi_dorsal, gigi_gaze, gigi_lobe, gigi_hook); what moves with time is
    /// drawn here, each a function of the beat's seconds (Shot.GigiT), his swim's phase and the fight's lunge: the shadow
    /// under the sea, the fin sinking under its waterline, the heave and the breach, the collar and the wake of foam,
    /// spray, drips, rings, the tail's sweep and slap, the eye cut and the line to his jaw or to Father's free hook.
    /// </summary>
    public sealed partial class FishingScene
    {
        static readonly Color32 GFoamHi = new(236, 242, 255, 255), GFoamMid = new(176, 192, 232, 255), GFoamShade = new(114, 130, 186, 255);
        static readonly Color32 GLampHi = new(255, 242, 192, 255), GLampWarm = new(232, 206, 160, 255), GSeaMid = new(64, 74, 130, 255);
        static readonly Color32 GSeaDark = new(46, 55, 106, 255), GSubDeep = new(20, 25, 56, 255), GSubAbyss = new(13, 17, 42, 255);
        static readonly Color32 GSkinHi = new(202, 212, 240, 255), GSkinLight = new(156, 168, 214, 255), GSkinDeep = new(66, 74, 118, 255);
        static readonly Color32 GInk = new(42, 27, 34, 255);
        static readonly Color32[] FoamHiMid = { GFoamHi, GFoamMid }, Foam3 = { GFoamHi, GFoamMid, GFoamShade };

        // where the line ends on him this frame (null: the float has it), how slack it is, and what hangs at its end
        (Vector2 To, float Sag, bool Hook, bool Free)? gigiLine;
        readonly byte[] shadowField = new byte[W * H];
        readonly bool[] polyMask = new bool[W * H];
        readonly Dictionary<string, (JObject Art, Color32[] Px, int TexW, int TexH)> gigiArt = new();

        (JObject Art, Color32[] Px, int TexW, int TexH) GigiArt(string name)
        {
            if (gigiArt.TryGetValue(name, out var a)) return a;
            var tex = Art.Texture("fish/" + name);
            return gigiArt[name] = (Art.Json("fish/" + name), tex.GetPixels32(), tex.width, tex.height);
        }

        static float Clamp01(float v) => Mathf.Clamp01(v);
        static float Lerp(float a, float b, float k) => a + (b - a) * k;
        static float Span(float t, float a, float b) => Clamp01((t - a) / (b - a));
        static float Smooth(float t, float a, float b) { var k = Span(t, a, b); return k * k * (3 - 2 * k); }
        static float EaseOut(float k) => 1 - Mathf.Pow(1 - k, 3);
        static float EaseIn(float k) => k * k * k;
        static float EaseIO(float k) => k < .5f ? 4 * k * k * k : 1 - Mathf.Pow(-2 * k + 2, 3) / 2;
        static float BackOut(float k, float c = 1.35f) => 1 + (c + 1) * Mathf.Pow(k - 1, 3) + c * Mathf.Pow(k - 1, 2);

        /// <summary>The mock's integer hash, 0-1.</summary>
        public static float GHash(int n)
        {
            unchecked
            {
                var u = (uint)n;
                u = (u ^ 61) ^ (u >> 16);
                u += u << 3;
                u ^= u >> 4;
                u *= 0x27d4eb2d;
                u ^= u >> 15;
                return u / 4294967296f;
            }
        }

        void GPut(float x, float y, Color32 c, float k = 1)
        {
            if (k <= 0) return;
            int xi = Pix.Round(x), yi = Pix.Round(y);
            if ((uint)xi >= W || (uint)yi >= H) return;
            if (k >= 1) screen.P[yi * W + xi] = c;
            else screen.P[yi * W + xi] = Pix.Mix(screen.P[yi * W + xi], c, k);
        }

        // ---- the mock's pure-time droplets, rings and drips
        void GRing(float x, float y, float age, float reach = 12, float kMul = 1)
        {
            if (age < 0 || age > 1.5f) return;
            var r = Pix.Round(3 + EaseOut(age / 1.5f) * reach * 1.3f);
            var k = (1 - Mathf.Pow(age / 1.5f, 1.8f)) * kMul;
            if (k <= .02f) return;
            for (var dx = -r; dx <= r; dx++)
                if (Mathf.Abs(dx) > r - 3 || dx % 3 == 0) GPut(x + dx, y + Pix.Round(Mathf.Abs(dx) * .12f), Mathf.Abs(dx) > r - 2 ? GFoamHi : GFoamMid, k);
        }

        void GBurst(float t, float t0, int n, int seed, float x0, float x1, float y0, float vx0, float vx1, float vy0, float vy1, Color32[] cols, float g = 145, float floor = 148, float life = 2)
        {
            var age = t - t0;
            if (age < 0 || age > life) return;
            var fade = age > life * .72f ? 1 - Span(age, life * .72f, life) : 1;
            for (var i = 0; i < n; i++)
            {
                float R(int k) => GHash(seed * 997 + i * 13 + k);
                var x = Lerp(x0, x1, R(1)) + Lerp(vx0, vx1, R(2)) * age;
                var y = Lerp(y0, y0 + 2, R(3)) + Lerp(vy0, vy1, R(4)) * age + .5f * g * age * age;
                if (y > floor) continue;
                GPut(x, y, cols[i % cols.Length], fade);
                if (i % 3 == 0) GPut(x, y - 1, cols[(i + 1) % cols.Length], fade);
            }
        }

        void GDrips(float t, float a, float b, float rate, int seed, Func<float, float, Vector2> pts, float g = 215, float floor = 146)
        {
            var n = Mathf.CeilToInt((b - a) * rate);
            for (var i = 0; i < n; i++)
            {
                var t0 = a + (i + GHash(seed + i)) / rate;
                var age = t - t0;
                if (age < 0 || age > 1.3f) continue;
                var p = pts(t0, GHash(seed * 7 + i));
                var y = p.y + .5f * g * age * age;
                if (y <= floor)
                {
                    GPut(p.x, y, GFoamHi);
                    GPut(p.x, y - 1, GFoamMid);
                    continue;
                }
                var hitT = Mathf.Sqrt(Mathf.Max(0, 2 * (floor - p.y) / g));
                var splashAge = age - hitT;
                if (splashAge < 0 || splashAge >= .22f) continue;
                var sk = 1 - splashAge / .22f;
                var sp = Pix.Round(1 + splashAge * 14);
                GPut(p.x - sp, floor, GFoamMid, sk * .8f);
                GPut(p.x + sp, floor, GFoamMid, sk * .8f);
                if (splashAge < .1f) GPut(p.x, floor - 1, GFoamHi, sk);
            }
        }

        // ---- shapes: the mock's Catmull-Rom curve and a filled polygon's mask
        static List<Vector2> CatmullRom(IReadOnlyList<Vector2> pts, int steps)
        {
            var o = new List<Vector2>();
            var n = pts.Count;
            for (var i = 0; i < n - 1; i++)
            {
                Vector2 p0 = pts[Mathf.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(n - 1, i + 2)];
                for (var s = 0; s < steps; s++)
                {
                    float t = (float)s / steps, t2 = t * t, t3 = t2 * t;
                    o.Add(.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3));
                }
            }
            o.Add(pts[n - 1]);
            return o;
        }

        // even-odd scanline fill on whole rows, the points rounded as the mock's mask rounds them; the rows touched come back
        (int y0, int y1) Fill(List<Vector2> poly)
        {
            Array.Clear(polyMask, 0, polyMask.Length);
            var n = poly.Count;
            var p = new Vector2Int[n];
            int ymin = H, ymax = -1;
            for (var i = 0; i < n; i++)
            {
                p[i] = new Vector2Int(Pix.Round(poly[i].x), Pix.Round(poly[i].y));
                ymin = Mathf.Min(ymin, p[i].y);
                ymax = Mathf.Max(ymax, p[i].y);
            }
            ymin = Mathf.Max(0, ymin);
            ymax = Mathf.Min(H - 1, ymax);
            var xs = new List<float>();
            for (var y = ymin; y <= ymax; y++)
            {
                xs.Clear();
                for (var i = 0; i < n; i++)
                {
                    Vector2Int a = p[i], b = p[(i + 1) % n];
                    if (a.y == b.y || y < Mathf.Min(a.y, b.y) || y >= Mathf.Max(a.y, b.y)) continue;
                    xs.Add(a.x + (float)(y - a.y) * (b.x - a.x) / (b.y - a.y));
                }
                xs.Sort();
                for (var k = 0; k + 1 < xs.Count; k += 2)
                    for (int x = Mathf.Max(0, Mathf.CeilToInt(xs[k])), xe = Mathf.Min(W - 1, Mathf.FloorToInt(xs[k + 1])); x <= xe; x++)
                        polyMask[y * W + x] = true;
            }
            return (ymin, ymax);
        }

        bool M(int x, int y) => (uint)x < W && (uint)y < H && polyMask[y * W + x];

        // ---- his shadow under the sea (art.js fishShadowField), drawn as drawSeaShadow lays it
        (int x0, int x1, int y0, int y1) ShadowField(float headX, float headY, float len, float scaleY, float ph, float waveAmp, float pitch, float arch, float t)
        {
            var padY = Mathf.CeilToInt(28 * scaleY + Mathf.Abs(waveAmp) + Mathf.Abs(pitch * len) + 6);
            int x0 = Mathf.Max(0, Mathf.FloorToInt(headX - 10)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(headX + len + 10));
            int y0 = Mathf.Max(108, Mathf.FloorToInt(headY - padY)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(headY + padY));
            if (x0 > x1 || y0 > y1) return (0, -1, 0, -1);
            for (var y = y0; y <= y1; y++) Array.Clear(shadowField, y * W + x0, x1 - x0 + 1);
            var spineY = new float[W];
            for (var x = x0; x <= x1; x++)
            {
                var s = (x - headX) / len;
                var sc = Clamp01(s);
                var sway = waveAmp * (.14f * Mathf.Sin(-ph) + Mathf.Pow(sc, 1.35f) * Mathf.Sin(sc * 4.8f - ph));
                spineY[x] = headY + pitch * s * len + arch * Mathf.Sin(sc * Mathf.PI) + sway;
            }
            var sxRoot = headX + len * .27f;
            var syRoot = spineY[Mathf.Clamp(Pix.Round(sxRoot), x0, x1)];
            float FinDensity(int x, int y, int side)
            {
                var reachX = len * (side < 0 ? .18f : .21f);
                var reachY = (side < 0 ? -15.5f : 18.5f) * scaleY;
                var rootY = syRoot + side * 7.2f * scaleY;
                float dx = x - sxRoot, dy = y - rootY;
                if (dx < -7 || dx > reachX + 11) return 0;
                if (side < 0 && (dy > 5 || dy < reachY - 7)) return 0;
                if (side > 0 && (dy < -5 || dy > reachY + 7)) return 0;
                var u = Mathf.Clamp(dy / reachY, 0, 1.08f);
                if (u > 1) return 0;
                var cx = sxRoot + reachX * Mathf.Pow(u, .84f) + 2.8f * Mathf.Sin(u * Mathf.PI);
                var chordHalf = (side < 0 ? 8.8f : 10.4f) * (len / 104) * Mathf.Pow(1 - u, .58f) * (.58f + .42f * Mathf.Sin(Mathf.Min(1, u * 1.45f) * Mathf.PI * .5f));
                if (chordHalf < .8f) return 0;
                var dist = Mathf.Abs(x - cx) / chordHalf;
                if (dist >= 1) return 0;
                return Mathf.Pow(1 - dist, .7f) * Mathf.Pow(1 - u * .72f, .85f) * (side < 0 ? .68f : .8f);
            }
            for (var x = x0; x <= x1; x++)
            {
                var s = (x - headX) / len;
                var cy = spineY[x];
                var inBody = s > 0 && s < 1;
                float hwTop = 0, hwBot = 0, notchTop = 0, notchBot = 0, longFade = 1;
                if (inBody)
                {
                    if (s < .3f)
                    {
                        var b = 15.2f * Mathf.Pow(Mathf.Sin(s / .3f * Mathf.PI * .5f), .74f);
                        (hwTop, hwBot, longFade) = (b * .9f * scaleY, b * 1.06f * scaleY, .7f + .3f * Clamp01(s / .13f));
                    }
                    else if (s < .78f)
                    {
                        var u = (s - .3f) / .48f;
                        var b = 3.2f + 12 * Mathf.Pow(.5f + .5f * Mathf.Cos(u * Mathf.PI), 1.15f);
                        var bump = 1.2f * Mathf.Exp(-Mathf.Pow((s - .42f) / .11f, 2));
                        (hwTop, hwBot, longFade) = ((b * .9f + bump) * scaleY, b * 1.06f * scaleY, Lerp(1, .8f, Clamp01((s - .56f) / .22f)));
                    }
                    else
                    {
                        var v = (s - .78f) / .22f;
                        hwTop = Lerp(3, 13, Mathf.Pow(Clamp01(v), .66f)) * scaleY;
                        hwBot = (v <= .94f ? Lerp(3.2f, 11.4f, Mathf.Pow(Clamp01(v / .94f), .68f)) : 0) * scaleY;
                        if (v > .38f)
                        {
                            notchTop = Mathf.Pow((v - .38f) / .62f, .85f) * 10.6f * scaleY;
                            notchBot = Mathf.Pow(Clamp01((v - .38f) / .56f), .85f) * 9.4f * scaleY;
                        }
                        longFade = Lerp(.8f, .58f, v);
                    }
                }
                for (var y = y0; y <= y1; y++)
                {
                    float dens = 0;
                    if (inBody)
                    {
                        var dy = y - cy;
                        var hw = dy < 0 ? hwTop : hwBot;
                        var ady = Mathf.Abs(dy);
                        var notch = dy < 0 ? notchTop : notchBot;
                        if (hw > .5f && ady < hw)
                        {
                            if (notch <= 0)
                            {
                                var norm = ady / hw;
                                dens = Mathf.Pow(1 - norm * norm, .68f) * longFade;
                            }
                            else if (ady > notch)
                            {
                                var lobe = Mathf.Max(1.2f, hw - notch);
                                var lnorm = Mathf.Abs(ady - (hw + notch) * .5f) / (lobe * .5f);
                                if (lnorm < 1) dens = Mathf.Pow(1 - lnorm * lnorm, .65f) * longFade;
                            }
                        }
                    }
                    dens = Mathf.Max(dens, Mathf.Max(FinDensity(x, y, -1), FinDensity(x, y, 1)));
                    if (dens <= .015f) continue;
                    var rip = .045f * Mathf.Sin(x * .21f + y * .33f - t * 2.5f) + .03f * Mathf.Cos(x * .14f - y * .42f + t * 1.9f);
                    shadowField[y * W + x] = (byte)Pix.Round(Clamp01(dens + rip * (1 - dens * .6f)) * 255);
                }
            }
            return (x0, x1, y0, y1);
        }

        // three dithered depth tiers that the sea's own crests, rings and the lamp's reflection pass over; never under the jetty
        void SeaShadow((int x0, int x1, int y0, int y1) box, float t, float opacity, float calm)
        {
            if (opacity <= .01f) return;
            var drift = Mathf.FloorToInt(t * 7);
            for (var y = box.y0; y <= box.y1; y++)
                for (var x = Mathf.Max(box.x0, 199); x <= box.x1; x++)
                {
                    var raw = shadowField[y * W + x];
                    if (raw == 0) continue;
                    var dens = raw / 255f * opacity;
                    if (x < 206) dens *= (x - 199) / 7f;
                    if (dens <= .02f) continue;
                    var lvl = Mathf.Min(3, Mathf.FloorToInt(dens * 3.35f + Pix.Dither(x, y)));
                    if (lvl <= 0) continue;
                    var darkK = lvl == 1 ? .25f : lvl == 2 ? .46f : .66f;
                    var under = screen.P[y * W + x];
                    var lum = (under.r * 3 + under.g * 6 + under.b) * .1f;
                    var pass = lum > 120 ? .06f : lum > 72 ? .28f : under.r > under.b + 10 ? .14f : 1;
                    if (calm > .25f && lvl >= 2 && y % 6 == 2 && ((x + drift + y * 5) % 23 + 23) % 23 < 6) darkK *= .45f;
                    var k = darkK * pass;
                    if (k > .02f) screen.P[y * W + x] = Pix.Mix(under, GSubAbyss, k);
                }
        }

        // ---- foam: art.js's pockets and rings
        void FoamPockets((float x, float y, int w)[] pockets)
        {
            foreach (var (fx, fy, fw) in pockets)
                for (var dx = FloorDiv(-fw, 2); dx < FloorDiv(fw, 2) + 1; dx++)
                {
                    GPut(fx + dx, fy, Mathf.Abs(dx) < FloorDiv(fw, 3) ? GFoamHi : GFoamMid);
                    if (Mathf.Abs(dx) < FloorDiv(fw, 2)) GPut(fx + dx, fy + 1, GFoamMid);
                }
        }

        void FoamRings((float x, float y, int w)[] rings, Func<float, float, int, bool> skip)
        {
            foreach (var (rx, ry, w) in rings)
            {
                if (skip(rx, ry, w)) continue;
                for (var dx = FloorDiv(-w, 2); dx < FloorDiv(w, 2) + 1; dx++)
                    if (Mathf.Abs(dx) > FloorDiv(w, 2) - 2 || dx % 3 != 0) GPut(rx + dx, ry, Mathf.Abs(dx) < FloorDiv(w, 3) ? GFoamMid : GFoamShade);
            }
        }

        static int FloorDiv(int a, int b) => Mathf.FloorToInt((float)a / b);
        static bool InHudBar(float x, float y) => y >= 165 && x >= 66 && x <= 253;

        // a layer drawn with a cover, or only where keep says
        void GLayer(string name, int frame, int x, int y, float cover = 1, Func<int, int, bool> keep = null)
        {
            if (cover <= 0) return;
            var (art, px, tw, th) = GigiArt(name);
            int w = (int)art["w"], h = (int)art["h"];
            for (var ly = 0; ly < h; ly++)
            {
                var Y = y + ly;
                if ((uint)Y >= H) continue;
                var row = (th - 1 - ly) * tw + frame * w;
                for (var lx = 0; lx < w; lx++)
                {
                    var c = px[row + lx];
                    if (c.a < 128) continue;
                    var X = x + lx;
                    if ((uint)X >= W || keep != null && !keep(X, Y)) continue;
                    screen.P[Y * W + X] = cover >= 1 ? c : Pix.Mix(screen.P[Y * W + X], c, cover);
                }
            }
        }

        bool Painted(string name, int frame, int lx, int ly)
        {
            var (art, px, tw, th) = GigiArt(name);
            int w = (int)art["w"], h = (int)art["h"];
            return (uint)lx < w && (uint)ly < h && px[(th - 1 - ly) * tw + frame * w + lx].a >= 128;
        }

        /// <summary>Everything of him under the jetty, the ants and the lamp: the shadow, the fin, the breach, the head, the
        /// tail, the foam and the spray. Sets where the line ends on him.</summary>
        void GigiUnder(Shot s)
        {
            gigiLine = null;
            if (s.Gigi is not { } phase) return;
            var t = s.GigiT;
            var L = s.GigiLunge;
            switch (phase)
            {
                case GigiPhase.Fin:
                case GigiPhase.Breath:
                    Approach(phase == GigiPhase.Fin ? t : 6 + t, s.GigiSwim, s.Calm);
                    break;
                case GigiPhase.Bite:
                case GigiPhase.Fight:
                case GigiPhase.Coil:
                    Fighting(s, phase, t, L);
                    break;
                case GigiPhase.Rise:
                    Risen(s, t, L);
                    break;
                default:
                    Leaving(s, phase, t, L);
                    break;
            }
        }

        // the fin cutting in toward the float over his shadow, sinking, then the same fish gliding on beneath the calm
        void Approach(float mt, float ph, float calm)
        {
            var fxFin = 84 * (1 - EaseOut(Clamp01(mt / 4.8f))) - 6 * EaseIO(Span(mt, 4.65f, 5.85f));
            float headX, headY, scaleY, waveAmp = 1.9f;
            if (mt < 5) (headX, headY, scaleY) = (224 + fxFin, 144 + Mathf.Sin(mt * 2.1f) * .7f, 1.02f);
            else
            {
                var g = EaseIO(Span(mt, 5, 8.35f));
                var hover = Smooth(mt, 8.1f, 9) * Mathf.Sin((mt - 8.1f) * 3) * 1.4f;
                headX = Lerp(224 + fxFin, 212, g) + hover;
                headY = Lerp(144, 148, g) + Mathf.Sin(mt * 1.6f) * .9f;
                scaleY = Lerp(1.02f, 1, g);
                waveAmp = Lerp(1.9f, 1.6f, g);
            }
            SeaShadow(ShadowField(headX, headY, 104, scaleY, ph, waveAmp, 0, -1.8f, mt), mt, .88f, calm);
            if (mt >= 6.35f) return;
            var fx = Pix.Round(fxFin);
            var preLift = Mathf.Sin(Span(mt, 4.25f, 4.72f) * Mathf.PI) * -2.2f;
            var bob = (Mathf.Sin(mt * 2.5f) * 1.5f + Mathf.Sin(mt * 5.1f) * .5f) * (1 - Smooth(mt, 4.8f, 5.7f));
            var sink = 58 * EaseIn(Span(mt, 4.68f, 5.75f)) + preLift + bob;
            var wakeK = 1 - Smooth(mt, 5.25f, 6.22f);
            if (wakeK > .01f || sink < 57) Dorsal(mt, sink, wakeK, fx);
            GRing(266 + fx, 134, mt - 5.35f, 16, .85f);
            GRing(278 + fx, 136, mt - 5.65f, 14, .7f);
        }

        // art.js finSmooth: the fin's body under its live waterline, its outline in the air, runnels; the bow wave and wake
        void Dorsal(float t, float sink, float wakeK, int dx)
        {
            var sy = Pix.Round(sink);
            float Wl(int x) => 132.5f - 1.6f * Mathf.Sin((x - 248) * .11f + t * 2.2f) - (x - 248) * .045f;
            var (art, _, _, _) = GigiArt("gigi_dorsal");
            int ax = (int)art["x"], ay = (int)art["y"];
            bool Vis(int x, int y) => y > 0 && y <= Wl(x) + 1.5f && Painted("gigi_dorsal", 0, x - ax, y - sy - ay);
            if (sy < 58)
            {
                GLayer("gigi_dorsal", 0, ax + dx, ay + sy, 1, (X, Y) => Y <= Wl(X - dx) + 1.5f);
                for (var y = 75; y < 138; y++)
                    for (var x = 243; x < 315; x++)
                        if (!Vis(x, y) && y < Wl(x) - 1 && (Vis(x + 1, y) || Vis(x - 1, y) || Vis(x, y + 1) || Vis(x, y - 1))) GPut(x + dx, y, GInk);
                foreach (var (rx, ry, rlen) in new[] { (277, 89, 5), (291, 102, 4), (262, 114, 4) })
                    for (var k = 0; k < rlen; k++)
                    {
                        var yy = Pix.Round(ry + sy + t * 14 % 7 + k);
                        if (yy >= 76 && yy < Wl(rx) - 1 && Vis(rx, yy)) GPut(rx - FloorDiv(k, 3) + dx, yy, k < 2 ? GFoamHi : GFoamMid);
                    }
            }
            if (wakeK <= .02f) return;
            var flat = (1 - wakeK) * 6;
            var top = new[] { new Vector2(237, 134), new(244, 128 + flat), new(252, 125 + flat * 1.1f), new(261, 130 + flat * .7f), new(272, 129 + flat * .8f), new(286, 130 + flat * .6f), new(301, 127 + flat * .8f), new(312, 128 + flat * .6f), new(320, 126 + flat * .7f) };
            for (var k = 0; k < top.Length; k++) top[k].y += Mathf.Sin(t * 4.2f + k * 1.4f) * .9f * wakeK;
            var bot = new[] { new Vector2(320, 140 - flat * .3f), new(300, 140 - flat * .3f), new(282, 138 - flat * .2f), new(264, 138 - flat * .2f), new(248, 137 - flat * .2f), new(236, 135) };
            var poly = CatmullRom(top, 8);
            poly.AddRange(CatmullRom(bot, 8));
            Fill(poly);
            var tick = Mathf.FloorToInt(t * 8);
            for (var x = 234; x < W; x++)
            {
                var top0 = -1;
                for (var y = 120; y < 144; y++)
                {
                    if (!M(x, y)) continue;
                    if (top0 < 0) top0 = y;
                    if (wakeK < .7f && (x * 3 + y * 5 + tick) % 7 > wakeK * 9) continue;
                    var d = y - top0;
                    GPut(x + dx, y, d < 2 ? (wakeK > .45f ? GFoamHi : GFoamMid) : d < 4 + (x < 258 ? 1 : 0) ? GFoamMid : d < 7 ? GFoamShade : (x + y * 3 + tick) % 7 < 3 ? GFoamShade : GSeaMid);
                }
            }
            var fStep = Mathf.FloorToInt(t * 14);
            foreach (var (x0, y0, length, col) in new[] { (244, 139, 16, GFoamMid), (270, 141, 24, GFoamShade), (294, 143, 26, GFoamMid), (278, 125, 20, GFoamShade), (300, 123, 20, GFoamMid), (286, 148, 34, GFoamShade) })
                for (var k = 0; k < length; k++)
                    if ((k + fStep) % 6 != 4 && (wakeK > .5f || (k + fStep) % 3 == 0)) GPut(x0 + k + dx, y0 + (int)(k * .05f), wakeK > .45f ? col : GFoamShade);
            if (sy < 32 && wakeK > .35f)
                foreach (var (sx, sy0, vx, vy, count) in new[] { (248f, 125f, -1.6f, -2.1f, 5), (253f, 122f, -.9f, -2.5f, 4), (242f, 129f, -1.8f, -1.3f, 4) })
                    for (var i = 0; i < count; i++)
                    {
                        var age = (i * .9f + t * 2.6f) % (count * .9f);
                        GPut(sx + vx * age + dx, sy0 + vy * age + .25f * age * age, i < 2 ? GFoamHi : GFoamMid);
                    }
        }

        // where the bar's fish is: the shadow lunging in open water near the float, the line slicing the churned sea
        void Fighting(Shot s, GigiPhase phase, float t, Vector2 L)
        {
            var f = phase == GigiPhase.Bite ? t : 1 + t; // seconds since the bite (the fight starts about a second after)
            var env = phase == GigiPhase.Bite ? Smooth(t, .45f, 1.35f) : 1;
            var coil = phase == GigiPhase.Coil ? Smooth(t, 0, GigiBeats.Coil) : 0;
            var coilY = phase == GigiPhase.Coil ? Smooth(t, 0, .65f) * 3.2f - Smooth(t, .65f, .8f) * 4.5f : 0;
            var jolt = phase == GigiPhase.Bite ? Mathf.Sin(Span(t, 0, .35f) * Mathf.PI) * -2.2f : 0;
            var headX = 212 + L.x + jolt + coil * 10;
            var headY = 148 + L.y + coilY;
            var wave = Lerp(1.7f, 4.4f, Smooth(f, .1f, 1)) * (1 - .38f * coil);
            SeaShadow(ShadowField(headX, headY, Lerp(104, 90, coil), Lerp(1, .96f, coil), s.GigiSwim, wave, 0, Lerp(-1.8f, -3.2f, coil), f), f, .88f, s.Calm);
            var lineX = s.Land.x + L.x * .55f;
            Churn(f, lineX, L.x, env, s.GigiSwim);
            if (phase == GigiPhase.Bite)
            {
                GRing(s.Land.x, s.Land.y, t, 15);
                GRing(s.Land.x, s.Land.y, t - .25f, 10, .7f);
                GBurst(t, 0, 20, 3, s.Land.x - 4, s.Land.x + 4, s.Land.y - 1, -35, 35, -135, -65, FoamHiMid);
            }
            else foreach (var (bt, sd) in new[] { (1.35f, 11), (2.25f, 22), (3.15f, 33), (3.95f, 44) })
                GBurst(f % 4.4f, bt, 14, sd, lineX - 8, lineX + 10, 145, -38, 38, -105, -45, FoamHiMid);
            if (phase != GigiPhase.Bite || t >= .24f)
                gigiLine = (new Vector2(lineX, s.Land.y - 1 + (phase == GigiPhase.Coil ? Smooth(t, .1f, .8f) * 2 : 0)), 0, false, false);
        }

        void Churn(float t, float lineX, float fx, float env, float ph)
        {
            if (env <= .02f) return;
            var step = Mathf.FloorToInt(t * 10);
            int lx = Pix.Round(lineX), ly = 146;
            for (var dx = -12; dx <= 12; dx++)
            {
                var ad = Mathf.Abs(dx);
                var r = GHash((lx + dx) * 17 + step * 7);
                if (!(ad < 4 || ad < 9 && r < .65f || r < .35f)) continue;
                GPut(lx + dx, ly + Pix.Round(Mathf.Sin((dx + step) * .6f) * .8f), ad < 3 ? GFoamHi : ad < 7 ? GFoamMid : GFoamShade, env * (1 - ad / 15f));
                if (ad < 6 && r > .4f) GPut(lx + dx, ly + 1, GFoamShade, env * .7f);
            }
            for (var k = 0; k < 6; k++)
            {
                var cx = Pix.Round(234 + k * 14 + fx * .45f + Mathf.Sin(t * 3.1f + k * 2.1f) * 5);
                var cy = Pix.Round(142 + Mathf.Sin(cx * .052f - ph) * 4 + (k % 2 == 1 ? 4 : -2));
                var w = Pix.Round((4 + k % 3 * 2) * env);
                for (var dx = -w; dx <= w; dx++)
                {
                    if ((Mathf.Abs(dx) + step + k) % 4 == 3) continue;
                    GPut(cx + dx, cy, Mathf.Abs(dx) < w * .4f ? GFoamHi : Mathf.Abs(dx) < w * .75f ? GFoamMid : GFoamShade, env * .9f);
                    if (Mathf.Abs(dx) < w * .65f) GPut(cx + dx, cy + 1, GFoamShade, env * .65f);
                }
            }
            var swell = Mathf.Max(0, Mathf.Abs(fx - 8) - 8) / 10;
            if (swell <= .1f) return;
            int bx = Pix.Round(258 + fx * .5f), by = 141;
            for (var dx = -10; dx <= 10; dx++)
            {
                var h = Pix.Round(2 * Mathf.Cos(dx / 10f * Mathf.PI / 2));
                for (var dy = 0; dy <= h; dy++) GPut(bx + dx, by - dy, dy == h ? GSeaMid : GSkinDeep, swell * .75f);
            }
        }

        // got away: the shadow kicks and dives off into the deep, the line jerked off him and slack, Father's hook on it
        void Leaving(Shot s, GigiPhase phase, float d, Vector2 L)
        {
            var kick = EaseIn(Span(d, 0, 2));
            var shOp = (1 - Smooth(d, .35f, 2.05f)) * .86f;
            if (shOp > .01f)
                SeaShadow(ShadowField(212 + L.x + kick * 92, 148 + L.y + EaseIO(Span(d, .06f, 2)) * 22, Lerp(104, 92, Smooth(d, .2f, 2)),
                    Lerp(1, .76f, Smooth(d, .15f, 2)), s.GigiSwim, Lerp(5.4f, 2, Smooth(d, .3f, 1.7f)), .13f * Smooth(d, .05f, .7f), -1.8f, d), d, shOp, s.Calm);
            GBurst(d, .05f, 18, 29, 255 + L.x * .4f, 305, 144, -20, 55, -95, -40, Foam3, 145, 150, 1.4f);
            GRing(278 + L.x * .3f, 145, d - .05f, 20, .9f);
            if (phase == GigiPhase.Slack) return; // the float has the line: it bobs back up on its own
            var xStart = s.Land.x + L.x * .55f;
            var rec = EaseOut(Span(d, 0, .55f));
            var spring = Mathf.Sin(d * 10) * Mathf.Exp(-d * 3.5f);
            GRing(xStart, s.Land.y, d, 18);
            GRing(xStart, s.Land.y, d - .35f, 13);
            GBurst(d, 0, 24, 5, xStart - 6, xStart + 6, s.Land.y - 1, -45, 45, -120, -55, FoamHiMid);
            gigiLine = (new Vector2(Lerp(xStart, s.Land.x - 4, rec) + spring * 4, Lerp(s.Land.y - 1, s.Land.y - 2, rec) - Mathf.Abs(spring) * 6),
                14 * (1 - Mathf.Exp(-d * 6) * Mathf.Cos(d * 11)), false, true);
        }

        // ---- the met sequence (mock risen()): heave, breach, the head standing, the jaws' slam, the sink, the tail, the wake
        static readonly float[] ShutSteps = { -.08f, 0, .04f, .14f, .28f, .45f, .64f, .82f, .94f, 1 }, GillSteps = { 0, .35f, .7f, 1 };

        static float Nearest(float v, float[] steps)
        {
            var best = steps[0];
            foreach (var s in steps) if (Mathf.Abs(v - s) < Mathf.Abs(v - best)) best = s;
            return best;
        }

        public static Vector2Int HeadOffset(float r)
        {
            int ox = 0, oy = 152;
            if (r >= GigiBeats.Burst && r < GigiBeats.SinkFrom)
            {
                var upK = Span(r, GigiBeats.Burst, GigiBeats.Up);
                if (upK < 1)
                {
                    var c = BackOut(upK);
                    (ox, oy) = (Pix.Round(24 * (1 - c)), Pix.Round(148 * (1 - c)));
                }
                else
                {
                    var h = r - GigiBeats.Up;
                    var swayK = Smooth(h, 0, .45f);
                    ox = Pix.Round(swayK * (Mathf.Sin(h * 1.45f) * 1.4f + Mathf.Sin(h * .72f) * .6f));
                    oy = Pix.Round(swayK * (Mathf.Sin(h * 1.95f) * 1.5f + Mathf.Cos(h * .9f) * .5f));
                }
                if (r >= GigiBeats.Brace && r < GigiBeats.Snap) oy -= Pix.Round(2.2f * Smooth(r, GigiBeats.Brace, GigiBeats.Snap));
                else if (r >= GigiBeats.Snap && r < GigiBeats.SnapEnd) oy += Pix.Round(Lerp(-2.2f, 1.5f, EaseIn(Span(r, GigiBeats.Snap, GigiBeats.SnapEnd))));
                else if (r >= GigiBeats.SnapEnd)
                {
                    var dt = r - GigiBeats.SnapEnd;
                    oy += Pix.Round(Mathf.Exp(-dt * 7.5f) * Mathf.Cos(dt * 19) * 3.2f);
                }
            }
            else if (r >= GigiBeats.SinkFrom && r < GigiBeats.SinkTo)
            {
                var pre = Mathf.Sin(Span(r, GigiBeats.SinkFrom, GigiBeats.SinkFrom + .16f) * Mathf.PI) * -2.5f;
                var sk = Span(r, GigiBeats.SinkFrom + .14f, GigiBeats.SinkTo);
                (ox, oy) = (Pix.Round(28 * EaseIO(sk)), Pix.Round(pre + 168 * EaseIn(sk)));
            }
            return new Vector2Int(ox, oy);
        }

        static float CollarClipY(int x, float t, float boil) => (x < 214 ? 146 : x < 245 ? 140 : 141) + Mathf.Sin(t * 2.6f + x * .08f) * 1.2f - boil * 6.5f;

        void Risen(Shot s, float r, Vector2 L)
        {
            const float Corner0 = 255, Corner1 = 76, HookOff = GigiBeats.SinkFrom + .42f;
            float burst = GigiBeats.Burst, up = GigiBeats.Up;
            // the shadow pitching up under the heave and fading, from where the coil left him
            if (r < burst + .32f)
            {
                var lift = Span(r, 0, burst + .28f);
                var sh = (1 - Smooth(r, .16f, burst + .28f)) * .86f;
                SeaShadow(ShadowField(222 + L.x * .3f + lift * 5, 146.7f + L.y * .3f - lift * 4.5f, Lerp(90, 78, lift), Lerp(.96f, .9f, lift), s.GigiSwim, 2.4f, 0, -3.4f, r), r, sh, s.Calm);
            }
            // 1. the sea heaving before the breach, spray popping off it
            var bulgeH = r < burst ? 13.5f * EaseIn(Span(r, 0, burst)) : 13.5f * (1 - Span(r, burst, burst + .14f));
            var bulgeK = r < burst ? Smooth(r, 0, .12f) : 1 - Span(r, burst, burst + .14f);
            if (bulgeK > .02f) Bulge(bulgeH, r, bulgeK);
            GBurst(r, .26f, 22, 61, 226, 286, 138, -32, 32, -85, -35, FoamHiMid, 150, 148, .9f);
            // 2-3. the head's path, its jaw and gills
            var o = HeadOffset(r);
            float shut = 0, gill = 0;
            if (r < up) gill = .35f * Smooth(r, burst + .6f, up);
            else if (r < GigiBeats.Brace)
            {
                shut = Mathf.Sin((r - up) * 2.2f) > .35f ? .04f : 0;
                gill = .5f + .5f * Mathf.Sin((r - up) * 2.7f - .6f);
            }
            else if (r < GigiBeats.Snap) shut = Lerp(0, -.08f, Smooth(r, GigiBeats.Brace, GigiBeats.Snap));
            else if (r < GigiBeats.SnapEnd) shut = Mathf.Pow(Span(r, GigiBeats.Snap, GigiBeats.SnapEnd), 2.4f);
            else
            {
                shut = 1;
                var dt = r - GigiBeats.SnapEnd;
                gill = dt < .06f ? Span(dt, 0, .06f) : Mathf.Max(0, 1 - Span(dt, .06f, .42f));
            }
            var sKey = Nearest(shut, ShutSteps);
            var gKey = sKey == 0 || Mathf.Approximately(sKey, .04f) || Mathf.Approximately(sKey, 1) ? Nearest(gill, GillSteps) : 0;
            var headFrame = HeadFrame(sKey, gKey);
            // 4. the collar's boil
            float boil = 0;
            if (r < up) boil = Mathf.Max(Mathf.Exp(-Mathf.Pow((r - burst - .04f) / .48f, 2)) * 1.25f, (1 - Span(r, burst, up)) * .85f);
            else if (r >= GigiBeats.SinkFrom - .1f) boil = Mathf.Sin(Mathf.Min(1, Span(r, GigiBeats.SinkFrom, GigiBeats.SinkTo) * 1.15f) * Mathf.PI) * 1.15f;
            // 5. his shadow under the sea as he leaves
            if (r >= GigiBeats.SinkFrom + .4f && r < GigiBeats.FadeEnd)
            {
                var k = Smooth(r, GigiBeats.SinkFrom + .4f, GigiBeats.SinkTo - .05f) * (1 - Smooth(r, GigiBeats.TailDown + .25f, GigiBeats.FadeEnd - .15f));
                if (k > .01f) SeaShadow(ShadowField(218 + EaseIO(Span(r, GigiBeats.TailTop, GigiBeats.FadeEnd)) * 58, 151, 108, .94f, s.GigiSwim, 3, .05f, 1.5f, r), r, k * .82f, s.Calm);
            }
            // 6. the head, behind the collar's live waterline, water running off it
            if (r >= burst && r < GigiBeats.SinkTo)
            {
                var (art, _, _, _) = GigiArt("gigi_head");
                int hx = (int)art["x"] + o.x, hy = (int)art["y"] + o.y;
                bool Clip(int X, int Y) => Y < CollarClipY(X, r, boil);
                GLayer("gigi_head", headFrame, hx, hy, 1, Clip);
                if (r > burst + .35f && r < GigiBeats.SinkFrom + .25f) Runnels(r, headFrame, hx, hy, Clip);
            }
            // 7. the tail lobe pivoting up out of the sea and slapping down, spray whipping off its tip
            if (r >= GigiBeats.TailFrom && r < GigiBeats.TailEnd + .05f) Tail(r);
            // 8. the collar of foam round him, then the boiling wake he leaves
            var collarK = r < burst - .06f ? 0 : r < GigiBeats.SinkFrom + .55f ? Smooth(r, burst - .06f, burst + .06f) : 1 - Smooth(r, GigiBeats.SinkFrom + .55f, GigiBeats.SinkTo + .05f);
            if (collarK > .01f) Collar(r, boil, collarK);
            var wakeK = Smooth(r, GigiBeats.SinkFrom + .55f, GigiBeats.SinkTo + .02f) * (1 - Smooth(r, GigiBeats.TailEnd + .05f, GigiBeats.FadeEnd));
            if (wakeK > .01f)
            {
                var slap = Mathf.Exp(-Mathf.Pow((r - GigiBeats.TailEnd + .02f) / .22f, 2)) * 1.15f;
                var sinkSwell = Mathf.Exp(-Mathf.Pow((r - GigiBeats.SinkTo + .15f) / .35f, 2)) * .7f;
                Wake(r, Mathf.Max(slap, sinkSwell), wakeK);
            }
            // 9. the breach's curtain, drips off him, the slam's blast, the plunge and the slap
            GBurst(r, burst - .05f, 65, 1, 210, 308, 134, -72, 72, -230, -110, Foam3, 165, 150, 2.2f);
            GBurst(r, burst + .05f, 48, 2, 204, 250, 136, -62, 18, -175, -65, new[] { GLampHi, GLampWarm, GFoamHi }, 155, 150, 1.9f);
            GBurst(r, burst + .16f, 36, 4, 215, 290, 108, -55, 45, -135, -55, FoamHiMid, 165, 150, 1.6f);
            GRing(252, 147, r - burst, 32);
            GRing(262, 149, r - burst - .25f, 24, .75f);
            if (r > burst + .5f && r < GigiBeats.SinkFrom + .2f)
            {
                var drip = new[] { new Vector2(171, 22), new(178, 27), new(193, 41), new(213, 104), new(248, 72) };
                GDrips(r, burst + .5f, GigiBeats.SinkFrom, 6.5f, 41, (_, h) => drip[Mathf.FloorToInt(h * 5)] + (Vector2)o);
            }
            GBurst(r, GigiBeats.SnapEnd, 38, 9, 186, 248, 42, -92, -12, -55, 42, new[] { GFoamHi, GFoamMid, GLampHi }, 165, 146, 1.35f);
            GBurst(r, GigiBeats.SnapEnd + .02f, 18, 19, 268, 304, 86, 8, 55, -25, 35, FoamHiMid, 150, 146, .9f);
            GBurst(r, GigiBeats.SinkFrom + .3f, 56, 13, 205, 315, 136, -45, 45, -155, -60, Foam3, 150, 150, 1.9f);
            GBurst(r, GigiBeats.TailEnd - .07f, 46, 83, 256, 294, 132, -98, -18, -195, -80, Foam3, 165, 150, 1.6f);
            GBurst(r, GigiBeats.TailEnd - .05f, 40, 84, 286, 319, 132, 12, 85, -185, -75, Foam3, 165, 150, 1.6f);
            GBurst(r, GigiBeats.TailEnd - .02f, 24, 85, 240, 274, 134, -55, -12, -135, -55, new[] { GLampHi, GLampWarm, GFoamHi }, 160, 150, 1.3f);
            GRing(284, 146, r - (GigiBeats.TailEnd - .05f), 34);
            GRing(272, 149, r - (GigiBeats.TailEnd + .18f), 26, .75f);
            // 10. the line: into the heave, then into his jaw's corner with the brass hook; let go as he sinks, swinging free
            if (r < HookOff)
            {
                if (r >= burst)
                {
                    var hy = Mathf.Min(143, Corner1 + o.y);
                    gigiLine = (new Vector2(Corner0 + o.x, hy), 0, hy < 141, false);
                }
                else
                {
                    var k = Span(r, 0, burst);
                    var x0 = s.Land.x + L.x * .55f;
                    gigiLine = (new Vector2(Pix.Round(Lerp(x0, Corner0 + 24, k)), Pix.Round(Lerp(s.Land.y + 1, 143, k) - 13.5f * EaseIn(k) * .35f)), 0, false, false);
                }
            }
            else
            {
                var dt = r - HookOff;
                GBurst(r, HookOff, 10, 52, 256, 266, 138, -42, -10, -85, -35, new[] { GFoamHi, GLampHi }, 170, 148, .7f);
                var at = FreeHook(dt);
                gigiLine = (at, 14 * EaseOut(Span(dt, .05f, .65f)), false, true);
                GDrips(r, HookOff + .5f, GigiBeats.FadeEnd, 1.4f, 71, (_, _) => at + new Vector2(-1, 6), 180, 146);
            }
        }

        /// <summary>Where Father's hook hangs off the slack line, seconds after his jaw let it go: an arc up out of the foam,
        /// then a swing that dies away.</summary>
        public static Vector2 FreeHook(float dt)
        {
            var fly = EaseOut(Span(dt, 0, .58f));
            var arcY = Mathf.Sin(Clamp01(dt / .58f) * Mathf.PI) * -14;
            var swing = Mathf.Sin(dt * 5.2f) * Mathf.Exp(-dt * .55f) * 4.5f * Smooth(dt, .25f, .7f);
            return new Vector2(Lerp(262, 231, fly) + swing, Lerp(140, 117, fly) + arcY + Mathf.Abs(swing) * .25f);
        }

        int HeadFrame(float shut, float gill)
        {
            var steps = (JArray)GigiArt("gigi_head").Art["steps"];
            for (var i = 0; i < steps.Count; i++)
                if (Mathf.Approximately((float)steps[i][0], shut) && Mathf.Approximately((float)steps[i][1], gill)) return i;
            return 0;
        }

        // water running down the risen head in streaks, each on its own cycle, only over his skin
        void Runnels(float r, int frame, int hx, int hy, Func<int, int, bool> clip)
        {
            var (art, _, _, _) = GigiArt("gigi_head");
            int w = (int)art["w"], h = (int)art["h"], ax = (int)art["x"];
            for (var i = 0; i < 30; i++)
            {
                var cycle = 1.55f + GHash(i + 3) * .7f;
                var phase = r - GigiBeats.Burst + GHash(i * 11) * cycle;
                if (phase < 0) continue;
                var age = phase % cycle;
                var lx = Pix.Round(182 + GHash(i * 3 + 1) * 116) - ax;
                var top = 0;
                while (top < h && !Painted("gigi_head", frame, lx, top)) top++;
                if (top >= h) continue;
                var y = top + 5 + age * (22 + GHash(i + 9) * 18);
                var fade = (1 - age / cycle) * Clamp01(age / .15f);
                for (var k = 0; k < 5; k++)
                {
                    var ly = Pix.Round(y - k);
                    if (!Painted("gigi_head", frame, lx, ly)) continue;
                    int X = hx + lx, Y = hy + ly;
                    if (clip(X, Y)) GPut(X, Y, k < 2 ? GSkinHi : GSkinLight, fade);
                }
            }
        }

        // the heaving, broken foam mound the head is about to burst out of
        void Bulge(float h, float t, float k)
        {
            if (h <= .35f || k <= .02f) return;
            var st = Mathf.FloorToInt(t * 10);
            var grow = Clamp01(h / 13.5f);
            var cx = Lerp(262, 258, grow);
            var rx = Lerp(26, 52, Mathf.Pow(grow, .55f));
            for (int x = Mathf.Max(206, Mathf.FloorToInt(cx - rx - 3)), xe = Mathf.Min(W - 1, Mathf.CeilToInt(cx + rx + 3)); x <= xe; x++)
            {
                var d = (x - cx) / rx;
                if (Mathf.Abs(d) >= 1.02f) continue;
                var dc = Clamp01(Mathf.Abs(d));
                var dome = Mathf.Pow(Mathf.Cos(dc * Mathf.PI * .5f), 1.3f);
                var waveA = Mathf.Sin(x * .17f - t * 5.6f);
                var waveB = Mathf.Cos(x * .31f + t * 4.1f);
                var waveC = Mathf.Sin(x * .49f - t * 7.2f);
                var topF = 144.2f - (1.8f + h * .92f) * (.76f + .24f * waveA + .14f * waveB + .07f * waveC) * dome;
                var botF = 145.6f + Mathf.Pow(Mathf.Cos(dc * Mathf.PI * .5f), 1.1f) * (3.2f + h * .48f) + (1.6f * Mathf.Sin(x * .19f + t * 3.2f) + .9f * Mathf.Cos(x * .37f - t * 4.6f)) * (1 - .5f * dc * dc);
                int yTop = Mathf.FloorToInt(topF), yBot = Mathf.CeilToInt(botF);
                for (var y = yTop; y <= yBot; y++)
                {
                    var dd = y - topF;
                    var fromBot = botF - y;
                    var hp = GHash(x * 31 + y * 17 + st * 13);
                    if (dd < .75f && (dc > .55f ? hp < .55f : hp < .24f)) continue;
                    if (fromBot < 1.2f && (x + st + y * 3) % 5 >= 2) continue;
                    if (fromBot < 2.6f && (x + st * 2 + y * 5) % 7 >= 5) continue;
                    if (dc > .82f && hp < (dc - .82f) * 4.2f) continue;
                    var billow = 1.6f * Mathf.Sin(x * .24f - t * 4.5f + y * .2f);
                    Color32 col;
                    if (dd < 1.7f + Mathf.Max(0, waveB) * .5f) col = dc < .72f || hp > .4f ? GFoamHi : GFoamMid;
                    else if (dd < 3.6f + Mathf.Max(0, billow)) col = hp > .82f && dd < 3.2f ? GFoamHi : GFoamMid;
                    else if (dd < 6.5f + billow && fromBot > 1.8f) col = (x + y * 3 + st) % 9 == 0 ? GFoamMid : GFoamShade;
                    else col = (x + y * 5 + st) % 7 < 3 ? GFoamShade : (x + y * 3 - st) % 11 < 2 && (x + y * 3 - st) % 11 >= 0 ? GFoamMid : GSeaMid;
                    var edgeK = Clamp01(fromBot / 2.2f) * (1 - Clamp01((dc - .8f) / .22f) * .5f);
                    GPut(x, y, col, k * (.55f + .45f * edgeK));
                }
                if (dc < .75f && waveA > .65f && GHash(x * 43 + st * 19) > .86f) GPut(x, yTop - 1 - (GHash(x * 7 + st) > .5f ? 1 : 0), GFoamHi, k * .85f);
            }
            var rows = new[] { (cx - rx * .45f, 148 + Pix.Round(grow * 3), Pix.Round(10 + grow * 8)), (cx + rx * .1f, 150 + Pix.Round(grow * 4), Pix.Round(14 + grow * 10)),
                (cx - rx * -.52f, 148 + Pix.Round(grow * 2), Pix.Round(10 + grow * 7)), (cx - rx * .15f, 153 + Pix.Round(grow * 4), Pix.Round(12 + grow * 8)) };
            for (var i = 0; i < rows.Length; i++)
            {
                var (rx0, ry0, rw) = rows[i];
                var half = rw / 2;
                var shift = Pix.Round(Mathf.Sin(t * 2.4f + i * 1.9f) * 2);
                for (var dx = -half; dx <= half; dx++)
                {
                    if (Mathf.Abs(dx) < half - 1 && ((dx + st + i) % 3 + 3) % 3 == 0) continue;
                    GPut(rx0 + shift + dx, ry0, Mathf.Abs(dx) < half * .45f ? GFoamMid : GFoamShade, k * .75f);
                }
            }
        }

        // art.js collar(): the wave wall round his breach, heaving with the boil, warm where the lamp lights it
        void Collar(float f, float boil, float cover)
        {
            var sub = new List<Vector2> { new(214, 146), new(320, 144), new(320, 178), new(262, 178), new(255, 162), new(222, 161), new(214, 152) };
            Fill(sub);
            for (var y = 145; y < H; y++)
                for (var x = 212; x < W; x++)
                    if (M(x, y) && !(y >= 164 && x < 258))
                        GPut(x, y, y % 4 == 0 && (FloorDiv(x, 5) + y) % 3 == 0 ? GSeaMid : y % 2 == 0 && x < 248 ? GSeaDark : GSubDeep, cover);
            var crest = new[] { new Vector2(204, 150), new(210, 143), new(218, 137), new(228, 136), new(240, 137), new(256, 133), new(274, 141), new(292, 135), new(310, 142), new(320, 138) };
            for (var k = 0; k < crest.Length; k++) crest[k].y += 1.5f * Mathf.Sin(f * 2.6f + k * 1.7f) - boil * (9 + 4.5f * Mathf.Sin(k * 2.1f + f * 5.2f));
            var poly = CatmullRom(crest, 8);
            poly.AddRange(CatmullRom(new[] { new Vector2(320, 156), new(294, 158), new(264, 156), new(238, 158), new(214, 154), new(200, 151) }, 8));
            Fill(poly);
            for (var x = 198; x < W; x++)
            {
                var top = -1;
                for (var y = 92; y < 162; y++)
                {
                    if (!M(x, y)) continue;
                    if (top < 0) top = y;
                    var d = y - top;
                    var nearLamp = x < 226 && d < 4;
                    var billow = (int)(2.4f * Mathf.Sin(x * .22f - f * 3.3f));
                    var col = d < 2 ? nearLamp ? GLampHi : GFoamHi : d < 5 + Mathf.Max(0, billow) ? nearLamp && d == 2 ? GLampWarm : GFoamMid : d < 10 + billow ? GFoamShade
                        : y % 2 == 0 && (x + y * 5 + Mathf.FloorToInt(f * 6)) % 9 < 4 ? GFoamShade : y % 3 == 0 && ((x + y * 3 - Mathf.FloorToInt(f * 4)) % 11 + 11) % 11 < 3 ? GFoamMid : GSeaMid;
                    GPut(x, y, col, cover);
                }
            }
            if (cover < .5f) return; // the pockets, spray and rings come with the foam's full cover
            var j = Mathf.FloorToInt(f * 5);
            FoamPockets(new[] { (217f, 139f, 5), (229f, 138f, 6), (255f, 138f, 7), (275f, 146f, 6), (293f, 141f, 7), (311f, 147f, 5) }
                .Select((p, k) => (p.Item1 + (j + k) % 3 - 1, p.Item2 - Pix.Round(boil * 7), p.Item3)).ToArray());
            foreach (var (sx, sy, vx, vy, count, warm) in new[] { (214f, 122f, -1.6f, -2.5f, 7, true), (219f, 120f, -.8f, -2.8f, 6, true), (209f, 134f, -1.9f, -1.5f, 5, true), (288f, 134f, 1.2f, -2.4f, 5, false) })
                for (var i = 0; i < count; i++)
                {
                    var tt = (i * .9f + f * 2.2f) % (count * .9f);
                    float dx = sx + vx * tt, dy = sy - boil * 4 + vy * tt + .24f * tt * tt;
                    GPut(dx, dy, warm ? i < 3 ? GLampHi : GLampWarm : i < 3 ? GFoamHi : GFoamMid);
                    if (i < 2) GPut(dx + 1, dy, warm ? GLampWarm : GFoamMid);
                }
            FoamRings(new[] { (208f, 156f, 14), (242f, 160f, 20), (286f, 161f, 18), (272f, 167f, 16), (304f, 171f, 14) }
                .Select(p => (p.Item1 + Pix.Round(Mathf.Sin(f * 1.3f + p.Item2) * 2), p.Item2, p.Item3)).ToArray(), (rx, ry, w) => ry >= 164 && rx - FloorDiv(w, 2) < 258);
        }

        // art.js leaveWake(): the boiling patch he leaves, swelling at the sink and the slap
        void Wake(float f, float swell, float cover)
        {
            var crest = new[] { new Vector2(206, 146), new(214, 139), new(226, 134), new(242, 133), new(256, 128), new(270, 127), new(286, 130), new(304, 126), new(320, 127) };
            for (var k = 0; k < crest.Length; k++) crest[k].y += Mathf.Sin(f * 2.8f + k * 1.5f) * 1.1f - swell * (6.5f + 3 * Mathf.Sin(k * 2.2f + f * 5));
            var poly = CatmullRom(crest, 8);
            poly.AddRange(CatmullRom(new[] { new Vector2(320, 155), new(298, 156), new(274, 155), new(248, 157), new(226, 154), new(210, 151), new(204, 148) }, 8));
            Fill(poly);
            for (var x = 202; x < W; x++)
            {
                var top = -1;
                for (var y = 104; y < 159; y++)
                {
                    if (!M(x, y)) continue;
                    if (top < 0) top = y;
                    if (InHudBar(x, y)) continue;
                    var d = y - top;
                    var nearLamp = x < 228 && d < 4;
                    var boil = (int)(2.5f * Mathf.Sin(x * .28f + y * .14f - f * 3.4f));
                    var col = d < 2 ? nearLamp ? GLampHi : GFoamHi : d < 5 + Mathf.Max(0, boil) ? nearLamp && d == 2 ? GLampWarm : GFoamMid : d < 10 + boil ? GFoamShade
                        : y % 2 == 0 && (x + y * 5 + Mathf.FloorToInt(f * 6)) % 8 < 3 ? GFoamShade : y % 3 == 0 && ((x + y * 3 - Mathf.FloorToInt(f * 4)) % 10 + 10) % 10 < 3 ? GFoamMid : GSeaMid;
                    GPut(x, y, col, cover);
                }
            }
            if (cover < .5f) return;
            var j = Mathf.FloorToInt(f * 5);
            FoamPockets(new[] { (222f, 139f, 8), (238f, 136f, 10), (252f, 140f, 9), (232f, 146f, 11), (249f, 148f, 10), (264f, 132f, 9), (284f, 134f, 9), (304f, 131f, 8), (274f, 144f, 10), (296f, 146f, 9) }
                .Select((p, k) => (p.Item1 + (j + k) % 3 - 1, p.Item2 - Pix.Round(swell * 4), p.Item3)).ToArray());
            FoamRings(new[] { (214f, 155f, 16), (246f, 159f, 22), (284f, 159f, 22), (274f, 166f, 18), (304f, 169f, 16) }
                .Select(p => (p.Item1 + Pix.Round(Mathf.Sin(f * 1.4f + p.Item2) * 2), p.Item2, p.Item3)).ToArray(), (rx, ry, w) => InHudBar(rx - FloorDiv(w, 2), ry));
            foreach (var (sx, sy, vx, vy, count, warm) in new[] { (259f, 126f, -1.6f, -2.2f, 6, false), (264f, 122f, -.9f, -2.6f, 5, false), (226f, 134f, -1.2f, -1.8f, 4, true) })
                for (var i = 0; i < count; i++)
                {
                    var dt = (i * .85f + f * 2) % (count * .85f);
                    GPut(sx + vx * dt, sy - swell * 4 + vy * dt + .25f * dt * dt, warm ? i < 2 ? GLampHi : GLampWarm : i < 3 ? GFoamHi : GFoamMid);
                }
        }

        // the lobe's sweep: its angle and how far under the sea it is, at r into the met sequence
        public static (float Sink, float Angle) TailAt(float r)
        {
            if (r < GigiBeats.TailTop)
            {
                var u = EaseOut(Span(r, GigiBeats.TailFrom, GigiBeats.TailTop));
                return (Lerp(126, -3, u), Lerp(.22f, -.06f, u));
            }
            if (r < GigiBeats.TailDown)
            {
                var h = EaseIO(Span(r, GigiBeats.TailTop, GigiBeats.TailDown));
                return (Lerp(-3, -5, h), Lerp(-.06f, -.11f, h));
            }
            var dn = Mathf.Pow(Span(r, GigiBeats.TailDown, GigiBeats.TailEnd), 2.35f);
            return (Lerp(-5, 130, dn), Lerp(-.11f, .28f, dn));
        }

        void Tail(float r)
        {
            var (sink, angle) = TailAt(r);
            float Wl(int x) => 131.5f + 2.2f * Mathf.Sin((x - 258) * .14f + r * 1.8f);
            if (sink < 126)
            {
                var (art, _, _, _) = GigiArt("gigi_lobe");
                var angles = (JArray)art["angles"];
                var frame = 0;
                for (var i = 1; i < angles.Count; i++) if (Mathf.Abs((float)angles[i] - angle) < Mathf.Abs((float)angles[frame] - angle)) frame = i;
                var dy = Pix.Round(sink - (float)art["sink"]);
                GLayer("gigi_lobe", frame, (int)art["x"], (int)art["y"] + dy, 1, (X, Y) => Y <= Wl(X) + 2);
                if (sink < 96) // water curtains shedding off the lifted lobe
                {
                    float ca = Mathf.Cos(angle), sa = Mathf.Sin(angle);
                    foreach (var (sx0, sy0, vx, vy, count) in new[] { (312f, 24f, .9f, 2.3f, 6), (307f, 44f, .6f, 2.6f, 7), (294f, 82f, .3f, 2.8f, 6), (280f, 62f, -.8f, 2.4f, 5) })
                    {
                        float px = 292 + (sx0 - 292) * ca - (sy0 - 148) * sa, py = 148 + (sx0 - 292) * sa + (sy0 - 148) * ca + sink;
                        for (var i = 0; i < count; i++)
                        {
                            var dt = (i * .85f + r * 2.4f) % (count * .85f);
                            float x = px + vx * dt, y = py + vy * dt + .25f * dt * dt;
                            if (y < Wl(Pix.Round(x)) && y >= 0) GPut(x, y, i < 3 ? GFoamHi : GFoamMid);
                        }
                    }
                }
            }
            for (var i = 0; i < 18; i++) // spray whipping off the tip as it rises and slaps
            {
                var t0 = GigiBeats.TailFrom + .1f + i * .115f;
                if (t0 > GigiBeats.TailEnd - .04f) continue;
                var age = r - t0;
                if (age < 0 || age > .85f) continue;
                var (s0, a0) = TailAt(t0);
                if (s0 > 92) continue;
                float ca = Mathf.Cos(a0), sa = Mathf.Sin(a0);
                var tx0 = 292 + 21 * ca + 127 * sa + (GHash(i * 3) - .5f) * 6;
                var ty0 = 148 + 21 * sa - 127 * ca + s0;
                var vx = t0 >= GigiBeats.TailDown ? 14 + GHash(i) * 18 : -10 + GHash(i) * 16;
                float x = tx0 + vx * age, y = ty0 - 28 * age + 95 * age * age;
                if (y >= 138) continue;
                GPut(x, y, GFoamHi, 1 - age / .85f);
                GPut(x + 1, y, GFoamMid, 1 - age / .85f);
            }
        }

        /// <summary>Over the jetty and the ants: the slap's spray mist blowing across them.</summary>
        void GigiMist(Shot s)
        {
            if (s.Gigi != GigiPhase.Rise) return;
            var r = s.GigiT;
            GBurst(r, GigiBeats.TailEnd - .05f, 38, 109, 194, 224, 114, -155, -45, -96, -24, new[] { GFoamHi, GFoamMid, GLampHi }, 140, 123, 1);
            GBurst(r, GigiBeats.TailEnd + .06f, 22, 117, 140, 186, 102, -78, -16, -52, -10, FoamHiMid, 130, 123, .78f);
        }

        /// <summary>The line to him from the rod's tip: taut to the fight or his jaw (Father's brass hook in its corner), or
        /// slack with the hook hanging free on it.</summary>
        void GigiLine(Vector2Int tip)
        {
            if (gigiLine is not { } ln) return;
            var to = new Vector2Int(Pix.Round(ln.To.x), Pix.Round(ln.To.y));
            if (ln.Sag > .2f) Sag(tip, to, ln.Sag);
            else screen.Line(tip.x, tip.y, to.x, to.y, LineColour);
            if (ln.Hook) Mark("hook_small", to.x - 1, to.y - 1);
            if (ln.Free)
            {
                var (art, _, _, _) = GigiArt("gigi_hook");
                GLayer("gigi_hook", 0, to.x + (int)art["x"] - (int)art["at"][0], to.y + (int)art["y"] - (int)art["at"][1]);
            }
        }

        // ---- the eye cut: a dip through dark, the pupil narrowing, the membrane rolling up, water down his brow
        static readonly float[] PupilSteps = { -.06f, 0, .12f, .28f, .48f, .68f, .85f, 1 };

        /// <summary>The eye's frame in fish/gigi_gaze at r into the met sequence: a pupil step, then a membrane step.</summary>
        public static int GazeFrame(float r)
        {
            float qPre = Span(r, GigiBeats.EyeIn + .15f, GigiBeats.EyeIn + .35f), qFocus = EaseIO(Span(r, GigiBeats.EyeIn + .35f, GigiBeats.EyeIn + .92f));
            var q = qFocus > 0 ? Lerp(-.06f, 1, qFocus) : Lerp(0, -.06f, qPre);
            var m = EaseIO(Span(r, GigiBeats.EyeIn + 1, GigiBeats.EyeOut - .42f));
            if (m > .02f) return PupilSteps.Length + Mathf.Clamp(Pix.Round(m * 14) - 1, 0, 13);
            var best = 0;
            for (var i = 1; i < PupilSteps.Length; i++) if (Mathf.Abs(PupilSteps[i] - q) < Mathf.Abs(PupilSteps[best] - q)) best = i;
            return best;
        }

        /// <summary>How dark the cut is and how much of the eye shows, at r: 0.11 s down to dark, 0.02 s held, 0.11 s up into
        /// the eye, and the same back.</summary>
        public static (float Dark, float Show) EyeCut(float r)
        {
            float a = GigiBeats.EyeIn, b = GigiBeats.EyeOut;
            if (r < a || r >= b) return (0, 0);
            if (r < a + .11f) return (EaseIn(Span(r, a, a + .11f)), 0);
            if (r < a + .13f) return (1, 0);
            if (r < a + .25f) return (1, EaseOut(Span(r, a + .13f, a + .25f)));
            if (r > b - .11f) return (1 - EaseOut(Span(r, b - .11f, b)), 0);
            if (r > b - .13f) return (1, 0);
            if (r > b - .25f) return (1, 1 - EaseIn(Span(r, b - .25f, b - .13f)));
            return (1, 1);
        }

        /// <summary>Over everything: the frame cannot hold him.</summary>
        void GigiEye(Shot s)
        {
            if (s.Gigi != GigiPhase.Rise) return;
            var r = s.GigiT;
            var (dark, show) = EyeCut(r);
            if (dark > .01f)
                for (var i = 0; i < screen.P.Length; i++) screen.P[i] = Pix.Mix(screen.P[i], GInk, Clamp01(dark));
            if (show <= .01f) return;
            var dy = Pix.Round(Mathf.Sin((r - GigiBeats.EyeIn) * 1.45f) * 1.6f);
            var (art, _, _, _) = GigiArt("gigi_gaze");
            GLayer("gigi_gaze", GazeFrame(r), 0, (int)art["y"] + dy, Clamp01(show));
            var streams = new[] { (78, 12, 16, 11), (134, 8, 13, 9), (220, 14, 15, 10), (276, 36, 18, 12), (56, 78, 15, 10), (258, 116, 15, 11), (108, 140, 12, 9) };
            for (var i = 0; i < streams.Length; i++)
            {
                var (rx, ry0, rlen, spd) = streams[i];
                var cyc = 2.1f + GHash(i + 20) * .7f;
                var age = ((r - GigiBeats.EyeIn + GHash(i * 5) * cyc) % cyc + cyc) % cyc;
                var fade = Mathf.Sin(Clamp01(age / cyc) * Mathf.PI) * show;
                for (var k = 0; k < rlen; k++)
                {
                    var sy = Pix.Round(ry0 + age * spd + k);
                    float ex = (rx - 186) / 57f, ey = (sy - 98) / 36f;
                    if (ex * ex + ey * ey < 1.04f) continue;
                    GPut(rx, sy + dy, k < 4 || k == rlen - 1 ? GSkinHi : GSkinLight, fade * .9f);
                }
            }
            if (r < 4.95f) GPut(181, 103 + dy, .5f + .5f * Mathf.Sin(r * 11.5f) > .5f ? GLampHi : GLampWarm, show * .8f);
        }
    }
}
