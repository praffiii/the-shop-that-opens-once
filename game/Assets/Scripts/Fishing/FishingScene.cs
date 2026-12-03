using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Shop
{
    /// <summary>What the fishing scene shows in one frame. FishingView sets it from where the cast is.</summary>
    public sealed class Shot
    {
        /// <summary>The courier's pose, and Arlo's (null when he is not on the jetty).</summary>
        public string Courier, Arlo;
        /// <summary>The courier's step back from the jetty end, in art px (negative leans back).</summary>
        public int Lean;
        /// <summary>The rod's angle (radians, y down) when it is straight, or how far a fish bends it (0-1).</summary>
        public float? Rod, Bend;
        /// <summary>The blur of the rod as it is thrown: earlier angles, drawn pale.</summary>
        public float[] Smear;
        public bool RodDown;
        /// <summary>Where the float lands, how far it dips (null when it is not on the water) and 0-1 of its flight.</summary>
        public Vector2Int Land;
        public int? Dip;
        public float? Flight;
        public float Sag;
        /// <summary>The fish's shadow under the water as it fights.</summary>
        public Vector2Int? Under;
        /// <summary>0-1 of the fish's tumble up out of the water.</summary>
        public float? Lift;
        public bool Held;
        /// <summary>Seconds since the fish was let back into the water (it goes in at 0.85 s, where it enters).</summary>
        public float? Drop;
        public bool Excl, Doze, Flash, Sparks;
        /// <summary>The tension arc (0-1, below 0 for none) and the good holds so far.</summary>
        public float Tension;
        public int Holds;
        public string Fish;
        public FishSize Size;
        public Morph Morph;
        /// <summary>Seconds into the beat.</summary>
        public float Tau;

        public void Clear()
        {
            (Courier, Arlo, Lean, Rod, Bend, Smear, RodDown) = ("idle", null, 0, null, null, null, false);
            (Dip, Flight, Sag, Under, Lift, Held, Drop) = (null, null, 5, null, null, false, null);
            (Excl, Doze, Flash, Sparks, Tension, Holds) = (false, false, false, false, -1, 0);
        }
    }

    /// <summary>
    /// The fishing view's picture: 176 x 99 art px drawn on the CPU each frame, as the mockup fishing-anim.html draws it.
    /// Sky and sea come in bands from fish/view.json; the jetty, Arlo, Satria and the rod are drawn on their own layer so
    /// the water can mirror them; then the splashes, the float, the line and the fish in the air go over the top.
    /// </summary>
    public sealed class FishingScene
    {
        public const int W = 176, H = 99;
        public const int Feet = 72, CourierX = 80;
        const int Horizon = 44, Water = 82, ArloX = 44, RodLength = 24;
        const int Cell = 40, FeetX = 20, FeetY = 37;
        /// <summary>Where a released fish goes back into the water.</summary>
        public static readonly Vector2Int Entry = new(CourierX + 20, 87);
        /// <summary>Where the held fish was last drawn, in scene px (top row first); the catch's tag hangs from it.</summary>
        public RectInt HeldAt { get; private set; }

        static readonly Color32 Ink = Hex("#2a1b22"), Pupil = Hex("#1b1016"), White = Hex("#ffffff"), Line = Hex("#fffaf0");
        static readonly Color32 Foam = Hex("#f2feff"), Spray = Hex("#b3f1f5"), Ripple = Hex("#b4c8ff"), Smear = Hex("#ffd9a0");
        static readonly Color32 Pull = Hex("#ff8a7a"), Glow = Hex("#7fe8ff"), GlowPale = Hex("#d8fbff"), Moonlight = Hex("#fffbe6");
        static readonly Color32 AntShadow = new(60, 50, 110, 255), Rain = Hex("#e6ecf8");
        static readonly Color32[] Trail = { Hex("#ffffff"), Hex("#fff0a8"), Hex("#ffd3a8"), Hex("#e79ab5") };
        static readonly Color32[] Arc = { Hex("#86d964"), Hex("#f7cf6a"), Hex("#f2545b") };

        public readonly Texture2D Texture;
        readonly Color32[] screen = new Color32[W * H], props = new Color32[W * H];
        readonly Dictionary<Texture2D, Color32[]> pixels = new();
        readonly List<(Vector2Int at, float start, int n, float power)> splashes = new();
        readonly List<(Vector2Int at, float start)> rings = new();
        float clock;

        public FishingScene() => Texture = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        /// <summary>A crown of spray where something hits the water, <paramref name="after"/> seconds from now.</summary>
        public void Splash(Vector2Int at, int n, float power, float after = 0) => splashes.Add((at, clock + after, n, power));

        /// <summary>A ring spreading where the float twitched or a fish swam off.</summary>
        public void Ring(Vector2Int at) => rings.Add((at, clock));

        public void Clear()
        {
            splashes.Clear();
            rings.Clear();
        }

        /// <summary>Draws a frame; <paramref name="dt"/> moves the scene's own clock on (sped up with the view's).</summary>
        public void Draw(Shot s, JObject light, string rod, string floatId, float dt)
        {
            clock += dt;
            var q = Mathf.Floor(clock * 8) / 8;
            var fr = (int)(q * 8) % 4;
            Sky(light, q);

            // the jetty, the ants and the rod
            System.Array.Clear(props, 0, props.Length);
            Blit(props, Art.Texture((bool)light["lamp"] ? "fish/jetty_lit" : "fish/jetty"), 0, 0);
            var rodColours = (JArray)Art.Json("fish/view")["rods"][rod];
            var (cane, node) = (Hex((string)rodColours[0]), Hex((string)rodColours[1]));
            if (s.RodDown) Bres(props, CourierX - 26, Feet - 1, CourierX - 4, Feet - 2, i => i % 7 == 6 ? node : cane);
            if (s.Arlo != null) Ant(props, "arlo", s.Arlo, q, ArloX, Feet);
            var hand = Ant(props, "courier", s.Courier, q, CourierX + s.Lean, Feet);
            Vector2Int? tip = null;
            if (s.Smear != null)
                foreach (var th in s.Smear) RodLine(props, hand, th, Smear, Smear);
            if (s.Bend is { } bend) tip = RodBent(props, hand, s.Lift != null || s.Held ? new Vector2(118, 40) : s.Under is { } u ? new Vector2(u.x - 8, 86) : s.Land, bend, cane, node);
            else if (s.Rod is { } theta) tip = RodLine(props, hand, theta, cane, node);
            var held = Vector2Int.zero;
            if (s.Held)
            {
                var (tex, r) = FishPixels(s, fr);
                held = new Vector2Int(hand.x - r.height / 2, hand.y - r.width + 8);
                Blit(props, tex, r, held.x, held.y, 1);
                HeldAt = new RectInt(held.x, held.y, (int)r.height, (int)r.width);
            }

            // the water mirrors that layer, wobbling more toward the camera
            for (var y = Water; y < H; y++)
            {
                var k = (y - Water) / (float)(H - Water);
                var dx = Mathf.RoundToInt(Mathf.Sin(y * .8f + Mathf.Floor(q * 4)) * (1 + k * 2));
                var src = (2 * Water - y) * W;
                for (var x = 0; x < W; x++)
                {
                    var p = props[src + x];
                    if (p.a > 0) Mix(screen, x + dx, y, p, .38f * p.a / 255f);
                }
            }

            // on the water
            Rings(light);
            if (s.Dip != null)
                for (var k = 0; k < 2; k++)
                    FlatRing(screen, s.Land.x, s.Land.y + 1, 3 + (int)((q * 3 + k * 2) % 6), 1, k > 0 ? Hex((string)light["glint"][0]) : Ripple);
            var lamp = (bool)light["lamp"];
            for (var i = splashes.Count - 1; i >= 0; i--)
            {
                var (at, start, n, power) = splashes[i];
                var age = clock - start;
                if (age > 1.8f) splashes.RemoveAt(i);
                else
                {
                    Crown(at, age, n, power);
                    if (lamp) GlowBits(at, age, n * 2, i + n);
                }
            }
            var shadow = Hex((string)light["shadow"]);
            if (s.Under is { } under)
            {
                var (tex, r) = FishPixels(s, fr);
                Blit(screen, tex, r, under.x - 6, under.y - 8, 0, shadow);
                var ex = under.x - 8;
                for (var i = 0; i < 3; i++)
                {
                    var ph = (q * 2 + i / 3f) % 1;
                    Put(screen, ex + (i - 1) * 3, 85 - Mathf.RoundToInt(Mathf.Sin(ph * Mathf.PI) * 4), Foam);
                }
                FlatRing(screen, ex, 86, 2 + (int)(q * 8) % 3, 1, Foam);
            }
            if (s.Drop is { } drop) Release(s, drop, fr, q, shadow);
            if (s.Dip is { } dip) Blit(screen, Art.Texture("fish/float_" + floatId), s.Land.x - 2, s.Land.y + dip - 6);

            Over(screen, props);

            // over everything: the line, the float in flight, the fish in the air, the marks
            if (s.Flight is { } fly && tip is { } t0)
            {
                Vector2Int At(float k) => new(Mathf.RoundToInt(Mathf.Lerp(t0.x, s.Land.x, k)), Mathf.RoundToInt(Mathf.Lerp(t0.y, s.Land.y, k) - Mathf.Sin(k * Mathf.PI) * 30));
                for (var j = 1; j <= 4; j++)
                {
                    var p = At(Mathf.Max(0, fly - j * .06f));
                    Put(screen, p.x, p.y, Trail[j - 1]);
                }
                var fp = At(fly);
                Bres(screen, t0.x, t0.y, fp.x, fp.y, _ => Line);
                Blit(screen, Art.Texture("fish/float_" + floatId), fp.x - 2, fp.y - 6);
            }
            var line = s.Flash && (int)(q * 8) % 2 == 0 ? Pull : Line;
            if (tip is { } t1 && s.Dip != null) Sag(t1, new Vector2Int(s.Land.x, s.Land.y - 6), s.Sag);
            if (tip is { } t2 && s.Under is { } u2) Bres(screen, t2.x, t2.y, u2.x - 8, 86, _ => line);
            if (s.Lift is { } lift) Lift(s, lift, hand, tip, fr, q);
            if (s.Sparks && s.Held)
            {
                var (_, r) = FishPixels(s, fr);
                var spots = new[] { (held.x - 5, held.y + 4), (held.x + r.height + 4, held.y + 10), (held.x + 3, held.y - 6) };
                for (var i = 0; i < spots.Length; i++) Spark(spots[i].Item1, spots[i].Item2, new[] { 0, 1, 2, 1 }[((int)(q * 8) + i * 2) % 4]);
            }
            if (s.Excl) Mark("excl", CourierX + s.Lean - 3, Feet - 46 + new[] { 0, -3, -1, 0 }[Mathf.Min(3, (int)(s.Tau * 12))]);
            if (s.Doze)
                for (var i = 0; i < 3; i++)
                {
                    var ph = (clock * .5f + i / 3f) % 1;
                    if (ph < .85f) Mark("z", CourierX + 6 + Mathf.RoundToInt(ph * 8), Feet - 30 - Mathf.RoundToInt(ph * 16));
                }
            if (s.Tension >= 0) Tension(s);
            if ((bool)light["rain"]) Rainfall();

            Texture.SetPixels32(screen);
            Texture.Apply(false);
        }

        // ---- the sky and the sea
        void Sky(JObject light, float q)
        {
            var y = 0;
            foreach (var band in light["sky"]) y = Band(band, y);
            if ((bool)light["stars"])
                for (var i = 0; i < 30; i++)
                    if (((int)(q * 2) + i) % 5 != 0) Put(screen, (int)(Hash(i) * W), (int)(Hash(i + 50) * 38), Moonlight);
            if (light["moon"] is JArray moon)
            {
                var (mx, my) = ((int)moon[0], (int)moon[1]);
                Disc(mx, my, 5, Moonlight);
                Disc(mx + 2, my - 1, 4, Hex((string)light["sky"][0][0]));
            }
            if (light["sun"] is JObject sun)
                for (var i = 0; i < 3; i++) Disc((int)sun["at"][0], (int)sun["at"][1], 11 - i * 3, Hex((string)sun["rings"][i]));
            var cloud = light["cloud"];
            for (var i = 0; i < 3; i++)
            {
                var cx = ((int)(Hash(i) * W) + (int)(q * (1 + i * .5f))) % (W + 40) - 20;
                var cy = 6 + i * 8;
                Fill(screen, cx, cy, 20, 3, Hex((string)cloud[0]));
                Fill(screen, cx + 4, cy - 2, 10, 2, Hex((string)cloud[1]));
                Fill(screen, cx + 2, cy + 3, 16, 1, Hex((string)cloud[2]));
            }
            var hill = Hex((string)light["hill"]);
            for (var x = 0; x < 56; x++)
            {
                var h = Mathf.RoundToInt(5 * Mathf.Sin(x / 56f * Mathf.PI) + (x % 7 < 3 ? 1 : 0));
                if (h > 0) Fill(screen, x, Horizon - h, 1, h, hill);
            }
            y = Horizon;
            foreach (var band in light["sea"]) y = Band(band, y);
            var (far, near) = (Hex((string)light["glint"][0]), Hex((string)light["glint"][1]));
            for (var yy = Horizon + 2; yy < H; yy += 2)
                for (var i = 0; i < 3; i++)
                {
                    var dir = i % 2 == 1 ? 1 : -1;
                    var len = 2 + (int)(Hash(yy * 7 + i) * 3);
                    var gx = ((int)Mathf.Floor(Hash(yy * 3 + i) * W + Mathf.Floor(q * (2 + i)) * dir) % W + W) % W;
                    Fill(screen, gx, yy, len, 1, i > 0 ? far : near);
                }
            if (light["road"] is not JArray road) return;
            var roadX = light["sun"] is JObject s ? (int)s["at"][0] : (int)light["moon"][0];
            for (var yy = Horizon + 1; yy < H; yy += 2)
            {
                var k = (yy - Horizon) / (float)(H - Horizon);
                var w = 2 + Mathf.RoundToInt(k * 9) + ((int)(q * 4) + yy) % 3;
                var wob = ((int)(q * 3) + yy) % 3 - 1;
                Fill(screen, roadX - (w >> 1) + wob, yy, w, 1, Hex((string)road[yy % 4 == 1 ? 0 : 1]));
            }
        }

        int Band(JToken band, int y)
        {
            var h = (int)band[1];
            Fill(screen, 0, y, W, h, Hex((string)band[0]));
            return y + h;
        }

        // ---- the people and the rod
        // Draws an ant with its feet at (x, y) and returns where its hand is.
        Vector2Int Ant(Color32[] to, string id, string pose, float q, int x, int y)
        {
            var info = Shop.Ant.Cast["chars"][id]["poses"][pose];
            var frames = (int)info["frames"];
            var f = (int)(q * (int)info["fps"]) % frames;
            for (var dy = -1; dy <= 1; dy++)
            {
                var w = Mathf.RoundToInt(8 * Mathf.Sqrt(1 - dy * dy));
                for (var dx = -w; dx <= w; dx++) Mix(to, x - 2 + dx, y + dy, AntShadow, .28f);
            }
            var sheet = Art.Texture("chars/" + id);
            Blit(to, sheet, new RectInt(f * Cell, sheet.height - ((int)info["row"] + 1) * Cell, Cell, Cell), x - FeetX, y - FeetY);
            var hand = info["hand"][f];
            return new Vector2Int(x + (int)hand[0], y + (int)hand[1]);
        }

        Vector2Int RodLine(Color32[] to, Vector2Int hand, float theta, Color32 cane, Color32 node)
        {
            var tip = new Vector2Int(Mathf.RoundToInt(hand.x + Mathf.Cos(theta) * RodLength), Mathf.RoundToInt(hand.y + Mathf.Sin(theta) * RodLength));
            Bres(to, hand.x, hand.y, tip.x, tip.y, i => i % 7 == 6 ? node : cane);
            return tip;
        }

        Vector2Int RodBent(Color32[] to, Vector2Int hand, Vector2 target, float tens, Color32 cane, Color32 node)
        {
            var d = new Vector2(Mathf.Cos(-.95f), Mathf.Sin(-.95f));
            var toward = (target - (Vector2)hand).normalized;
            var dir = Vector2.Lerp(d, toward, .55f * tens).normalized;
            var len = RodLength * (1 - .14f * tens);
            var tip = hand + dir * len;
            var c = hand + d * len * .55f;
            var last = new Vector2Int(int.MinValue, 0);
            for (var i = 0; i <= 40; i++)
            {
                var s = i / 40f;
                var p = Vector2Int.RoundToInt((1 - s) * (1 - s) * (Vector2)hand + 2 * (1 - s) * s * c + s * s * tip);
                if (p != last) Put(to, p.x, p.y, i % 10 == 9 ? node : cane);
                last = p;
            }
            return Vector2Int.RoundToInt(tip);
        }

        void Sag(Vector2Int a, Vector2Int b, float sag)
        {
            var last = new Vector2Int(int.MinValue, 0);
            for (var i = 0; i <= 60; i++)
            {
                var s = i / 60f;
                var p = new Vector2Int(Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, s)), Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, s) + Mathf.Sin(s * Mathf.PI) * sag));
                if (p != last) Put(screen, p.x, p.y, Line);
                last = p;
            }
        }

        // ---- the fish
        (Texture2D tex, RectInt rect) FishPixels(Shot s, int frame)
        {
            var sprite = FishArt.Frame(s.Fish, s.Size, s.Morph, frame);
            var r = sprite.rect;
            return (sprite.texture, new RectInt((int)r.x, (int)r.y, (int)r.width, (int)r.height));
        }

        // The fish tumbling up out of the water along a curve into Satria's hand, shining as it turns.
        void Lift(Shot s, float k, Vector2Int hand, Vector2Int? tip, int fr, float q)
        {
            var p = .5f + .5f * Mathf.Sign(k - .5f) * Mathf.Pow(Mathf.Abs(2 * k - 1), 1.7f);
            Vector2 s0 = new(s.Land.x - 10, 80), s1 = new(112, 6), s2 = new(hand.x - 6, hand.y - 4);
            var at = Vector2Int.RoundToInt((1 - p) * (1 - p) * s0 + 2 * (1 - p) * p * s1 + p * p * s2);
            var rot = (int)(q * 8) % 4;
            var (tex, r) = FishPixels(s, fr);
            var (w, h) = rot % 2 == 0 ? (r.width, r.height) : (r.height, r.width);
            var (x, y) = (at.x - w / 2, at.y - h / 2);
            if (tip is { } t) Bres(screen, t.x, t.y, at.x, at.y, _ => Line);
            float? shine = k > .35f && k < .65f ? Mathf.Floor((k - .35f) / .3f * (w + 10)) - 5 : null;
            Blit(screen, tex, r, x, y, rot, null, shine);
            for (var i = 0; i < 4; i++)
            {
                var ph = (q * 1.5f + i / 4f) % 1;
                Fill(screen, x + 4 + i * 6, y + h + Mathf.RoundToInt(ph * 26), 1, 2, Foam);
            }
            if (k > .25f && k < .8f)
            {
                var spots = new[] { (x - 6, y + 3), (x + w + 4, y + 6), (x + 8, y - 6), (x + w - 4, y + h + 3) };
                for (var i = 0; i < spots.Length; i++) Spark(spots[i].Item1, spots[i].Item2, new[] { 1, 2, 3, 2 }[((int)(q * 8) + i) % 4]);
            }
        }

        // The fish lowered, dropped, and gone with a flick of its tail, a heart rising where it went in.
        void Release(Shot s, float tau, int fr, float q, Color32 shadow)
        {
            var ent = Entry;
            var (tex, r) = FishPixels(s, fr);
            if (tau >= .55f && tau < .85f)
            {
                var k = (tau - .55f) / .3f;
                Blit(screen, tex, r, CourierX + 10, Mathf.RoundToInt(Mathf.Lerp(Feet - 34, 80, k * k)), 1);
            }
            if (tau > .85f && tau < 2.1f)
            {
                var k = (tau - .85f) / 1.25f;
                if ((int)(q * 8) % 4 != 0 || k < .6f) Blit(screen, tex, r, Mathf.RoundToInt(ent.x + k * 60), 89, 0, shadow, null, true);
            }
            if (tau > .95f && tau < 2.2f) Mark("heart", ent.x + 2, Mathf.RoundToInt(80 - (tau - .95f) * 14));
        }

        // ---- the water's marks
        void Crown(Vector2Int at, float age, int n, float power)
        {
            if (age <= 0) return;
            for (var i = 0; i < n; i++)
            {
                var vx = (i - (n - 1) / 2f) * 9 * power;
                var vy = (26 + i % 3 * 9) * power;
                var y = at.y - vy * age + 70 * age * age;
                if (y <= at.y) Fill(screen, Mathf.FloorToInt(at.x + vx * age), Mathf.FloorToInt(y), 1, 2, i % 2 == 1 ? Foam : Spray);
            }
            for (var k = 0; k < 3; k++)
            {
                var a = age - k * .12f;
                if (a <= 0 || a >= .9f) continue;
                var rx = 2 + Mathf.RoundToInt(a * 12 * power);
                FlatRing(screen, at.x, at.y, rx, Mathf.Max(1, Mathf.RoundToInt(rx * .28f)), a < .45f ? Foam : Ripple);
            }
        }

        // the sea's own glow, stirred up at night
        void GlowBits(Vector2Int at, float age, int n, int seed)
        {
            if (age < 0 || age > 1.6f) return;
            for (var i = 0; i < n; i++)
            {
                if (age > .8f + Hash(i + seed) * .8f) continue;
                var gx = Mathf.RoundToInt(at.x + (Hash(i * 7 + seed) - .5f) * 26);
                var gy = Mathf.RoundToInt(at.y + (Hash(i * 3 + seed) - .5f) * 6 - age * 2 * Hash(i + 9));
                for (var dy = -1; dy <= 1; dy++)
                    for (var dx = -1; dx <= 1; dx++) Mix(screen, gx + dx, gy + dy, Glow, .35f);
                Put(screen, gx, gy, (int)(age * 8 + i) % 3 != 0 ? GlowPale : Glow);
            }
        }

        void Rings(JObject light)
        {
            for (var i = rings.Count - 1; i >= 0; i--)
            {
                var age = clock - rings[i].start;
                if (age > .6f) rings.RemoveAt(i);
                else FlatRing(screen, rings[i].at.x, rings[i].at.y, 2 + Mathf.RoundToInt(age * 8), 1, Foam);
            }
        }

        // The arc over the fish's shadow, filling green to red as the line tightens, and a pip for each good hold.
        void Tension(Shot s)
        {
            var c = new Vector2(s.Land.x - 22, s.Land.y - 18);
            const int Steps = 13;
            var lit = Mathf.RoundToInt(s.Tension * Steps);
            var colour = Arc[s.Tension > .66f ? 2 : s.Tension > .33f ? 1 : 0];
            for (var i = 0; i < Steps; i++)
            {
                var a = Mathf.PI + i / (Steps - 1f) * Mathf.PI;
                Put(screen, Mathf.RoundToInt(c.x + Mathf.Cos(a) * 7), Mathf.RoundToInt(c.y + Mathf.Sin(a) * 6), i < lit ? colour : Ink);
            }
            for (var i = 0; i < FishingView.Holds; i++) Fill(screen, (int)c.x - 6 + i * 4, (int)c.y + 2, 2, 2, i < s.Holds ? Line : Ink);
        }

        void Rainfall()
        {
            for (var i = 0; i < 40; i++)
            {
                var y = (int)(Hash(i + 7) * H + clock * 140) % (H + 6) - 3;
                var x = ((int)(Hash(i) * W) - y / 3 % W + W) % W;
                for (var j = 0; j < 3; j++) Mix(screen, x - j / 2, y - j, Rain, .45f);
            }
        }

        void Mark(string name, int x, int y) => Blit(screen, Art.Texture("fish/" + name), x, y);

        void Spark(int cx, int cy, int f)
        {
            if (f == 0) return;
            var tex = Art.Texture("fish/spark" + f);
            Blit(screen, tex, cx - tex.width / 2, cy - tex.height / 2);
        }

        // ---- pixels
        Color32[] Pixels(Texture2D tex)
        {
            if (!pixels.TryGetValue(tex, out var p)) pixels[tex] = p = tex.GetPixels32();
            return p;
        }

        void Blit(Color32[] to, Texture2D tex, int x, int y) => Blit(to, tex, new RectInt(0, 0, tex.width, tex.height), x, y);

        /// <summary>
        /// Copies <paramref name="r"/> (Unity's rect, bottom-up) of a texture with its top-left at (x, y), turned a
        /// quarter clockwise <paramref name="rot"/> times. A mono copy paints every pixel but the outline in one colour.
        /// </summary>
        void Blit(Color32[] to, Texture2D tex, RectInt r, int x, int y, int rot = 0, Color32? mono = null, float? shine = null, bool flip = false)
        {
            var src = Pixels(tex);
            var (w, h) = rot % 2 == 0 ? (r.width, r.height) : (r.height, r.width);
            for (var oy = 0; oy < h; oy++)
                for (var ox = 0; ox < w; ox++)
                {
                    var fx = flip ? w - 1 - ox : ox;
                    var (sx, sy) = rot switch // the source pixel, counted from the top-left
                    {
                        1 => (oy, r.height - 1 - fx),
                        2 => (r.width - 1 - fx, r.height - 1 - oy),
                        3 => (r.width - 1 - oy, fx),
                        _ => (fx, oy),
                    };
                    var c = src[(r.y + r.height - 1 - sy) * tex.width + r.x + sx];
                    if (c.a == 0) continue;
                    if (mono is { } m)
                    {
                        if (Same(c, Ink)) continue;
                        c = m;
                    }
                    else if (shine is { } sh && !Same(c, Ink) && !Same(c, Pupil))
                    {
                        var d = ox + oy * .6f - sh;
                        if (d >= 0 && d < 2) c = White;
                        else if (d >= 2 && d < 3) c = Color32.Lerp(c, White, .5f);
                    }
                    if (c.a == 255) Put(to, x + ox, y + oy, c);
                    else Mix(to, x + ox, y + oy, c, c.a / 255f);
                }
        }

        static void Over(Color32[] to, Color32[] layer)
        {
            for (var i = 0; i < to.Length; i++)
            {
                var p = layer[i];
                if (p.a == 255) to[i] = p;
                else if (p.a > 0) to[i] = Color32.Lerp(to[i], new Color32(p.r, p.g, p.b, 255), p.a / 255f);
            }
        }

        static void Put(Color32[] to, int x, int y, Color32 c)
        {
            if ((uint)x < W && (uint)y < H) to[y * W + x] = c;
        }

        // Paints over a pixel partly; on the empty layer it leaves the colour with that much cover.
        static void Mix(Color32[] to, int x, int y, Color32 c, float a)
        {
            if ((uint)x >= W || (uint)y >= H) return;
            var i = y * W + x;
            var under = to[i];
            if (under.a == 0) to[i] = new Color32(c.r, c.g, c.b, (byte)Mathf.RoundToInt(a * 255));
            else
            {
                var mixed = Color32.Lerp(under, c, a);
                mixed.a = under.a;
                to[i] = mixed;
            }
        }

        static void Fill(Color32[] to, int x, int y, int w, int h, Color32 c)
        {
            for (var j = 0; j < h; j++)
                for (var i = 0; i < w; i++) Put(to, x + i, y + j, c);
        }

        void Disc(int cx, int cy, int r, Color32 c)
        {
            for (var dy = -r; dy <= r; dy++)
            {
                var w = Mathf.RoundToInt(Mathf.Sqrt(r * r - dy * dy));
                Fill(screen, cx - w, cy + dy, w * 2 + 1, 1, c);
            }
        }

        static void FlatRing(Color32[] to, int cx, int cy, int rx, int ry, Color32 c)
        {
            for (var i = -rx; i <= rx; i++)
            {
                var h = Mathf.RoundToInt(ry * Mathf.Sqrt(Mathf.Max(0, 1 - i * i / (float)(rx * rx))));
                Put(to, cx + i, cy - h, c);
                Put(to, cx + i, cy + h, c);
            }
        }

        static void Bres(Color32[] to, int x0, int y0, int x1, int y1, System.Func<int, Color32> colour)
        {
            int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, e = dx + dy, i = 0;
            while (true)
            {
                Put(to, x0, y0, colour(i++));
                if (x0 == x1 && y0 == y1) break;
                var e2 = 2 * e;
                if (e2 >= dy) { e += dy; x0 += sx; }
                if (e2 <= dx) { e += dx; y0 += sy; }
            }
        }

        static float Hash(int n)
        {
            var s = System.Math.Sin(n * 127.1 + 311.7) * 43758.5453;
            return (float)(s - System.Math.Floor(s));
        }

        static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b;

        static Color32 Hex(string hex) => Art.Color(hex);
    }
}
