using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Shop
{
    /// <summary>
    /// The fishing scene's light for a time of day or rain, from fish/view.json (written by ArtSource/fishing-view.js,
    /// which says what each part means). In the post-game the view's light is worked out each frame from the clock
    /// (<see cref="Now()"/>): over a phase's last minute it is a blend of this phase's and the next's.
    /// </summary>
    public sealed class FishLight
    {
        public sealed class Land
        {
            public Color32 Rock, Dark, Top, Tree, Rim, Wall;
            /// <summary>1 when the light comes from the right, 0 under cloud.</summary>
            public int Side;
        }

        /// <summary>The AFK film's underwater shot: the water's depth steps, the seabed, the posts and the light's shafts.</summary>
        public sealed class UnderLight
        {
            public Color32[] Deep, Sand, Weed, Wood, Wet;
            public Color32 Shell, Glint;
            /// <summary>[x, width, length] per shaft of light.</summary>
            public int[][] Rays;
        }

        /// <summary>Unique to the light's look, for the sky's caches; a blend's is "{from}>{to}@{step}".</summary>
        public string Id;
        /// <summary>The light this one reads as, for the caption and the film: its own id, or the nearer of a blend's two.</summary>
        public string Name;
        public Color32[] Sky, Sea, Road, Cloud;
        public Color32 Hi, Lo;
        public Vector2Int? Sun, Moon;
        public int SunRadius, MoonRadius;
        /// <summary>The moon's day, 0 new to 4 full and back to 7 (Almanac.Moon): its shape, halo and road follow its lit part.</summary>
        public int MoonPhase = 4;
        public Color32[] SunRings;
        /// <summary>The night's lights, 0 off to 1 lit: they come up and go out over a turn.</summary>
        public float Stars, Lamp, Beam, Cirrus;
        public bool Glow, Window, Rain;
        /// <summary>The weather's storm and fog, 0-1: heavier rain on a rougher sea and the lightning; a veil over the horizon.</summary>
        public float Storm, Fog;
        public Land Coast;
        public UnderLight Under;
        /// <summary>[seed, w, h, y, speed] per cumulus.</summary>
        public float[][] Cumulus;
        /// <summary>[y, x, length] per streak.</summary>
        public int[][] Streaks;
        public (int Edge, Color32 Colour)[] Deck;
        public (int X, int Width)[] Curtains;
        /// <summary>How much of each cumulus and streak, and of the deck and the curtains, shows (null and 1: all of it):
        /// in a blend, what one light has and the other lacks dissolves.</summary>
        public float[] CumulusCover, StreakCover;
        public float DeckCover = 1, CurtainCover = 1;

        /// <summary>A turn's palette steps: the blend's colours move in sixteenths.</summary>
        const int Steps = 16;

        static Dictionary<string, FishLight> all;

        /// <summary>Every light by its id: morning, midday, dusk, night, rain, rain_night.</summary>
        public static IReadOnlyDictionary<string, FishLight> All => all ??= ((JObject)Art.Json("fish/view")["light"]).Properties().ToDictionary(p => p.Name, p => Read(p.Name, (JObject)p.Value));

        /// <summary>The view's light now: this phase's, blended to the next's over the post-game clock's turn.</summary>
        public static FishLight Now()
        {
            var post = Game.Chapter == Game.PostGame;
            var turning = post && Clock.PhaseOf(Clock.Seconds) == Game.Phase ? Clock.Turning(Clock.Seconds) : 0;
            var weather = post ? Shop.Sky.Now : Main.Raining ? new WeatherMix(1, 1, 0, 0) : default;
            return Now(Game.Phase, turning, weather, post ? Almanac.Moon(Game.Day) : 4);
        }

        /// <summary>The light of a phase in a weather and a moon (0 new to 4 full), turning (0-1) toward the next phase.</summary>
        public static FishLight Now(Phase phase, float turning, WeatherMix weather, int moon)
        {
            var here = Moonlit(Of(phase, weather), moon);
            return turning > 0 ? Blend(here, Moonlit(Of(Clock.Next(phase), weather), moon), Mathf.SmoothStep(0, 1, turning)) : here;
        }

        /// <summary>How much of the moon is lit on its day: 0 new, 1 full.</summary>
        public static float Lit(int moon) => (1 - Mathf.Cos(moon / 8f * 2 * Mathf.PI)) / 2;

        /// <summary>Whether a pixel of a moon of radius r, (dx, dy) from its middle, is lit on its day: waxing from the right.</summary>
        public static bool Lit(int moon, int dx, int dy, int r)
        {
            if (moon % 8 == 0) return false;
            if (moon == 4) return true;
            var edge = Mathf.Cos(moon / 8f * 2 * Mathf.PI) * Mathf.Sqrt(Mathf.Max(0, r * r - dy * dy));
            return moon < 4 ? dx > edge : dx < -edge;
        }

        // A light with a moon, under the moon of the day: at new moon no disc or road and a darker sky, which a thin moon
        // darkens a little too (the mock's moon).
        static FishLight Moonlit(FishLight light, int moon)
        {
            if (light.Moon == null || moon == 4) return light;
            var m = (FishLight)light.MemberwiseClone();
            var lit = Lit(moon);
            (m.Id, m.MoonPhase) = ($"{light.Id}~{moon}", moon);
            if (moon == 0) (m.Moon, m.MoonRadius, m.Road) = (null, 0, null);
            if (lit < .5f)
            {
                var k = .9f + .2f * lit;
                m.Sky = light.Sky.Select(c => new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), 255)).ToArray();
            }
            return m;
        }

        // A phase's light in a weather: clouded over by the overcast, then turned to the rain's light by the rain, with the
        // storm's and the fog's strength for the scene to draw.
        static FishLight Of(Phase phase, WeatherMix weather)
        {
            var (light, wet) = (All[phase.ToString().ToLowerInvariant()], All[phase == Phase.Night ? "rain_night" : "rain"]);
            if (weather.Overcast > 0) light = Blend(light, Clouded(light, wet), weather.Overcast);
            if (weather.Rain > 0) light = Blend(light, wet, weather.Rain);
            if (weather.Storm <= 0 && weather.Fog <= 0) return light;
            var w = (FishLight)light.MemberwiseClone();
            (w.Storm, w.Fog) = (weather.Storm, weather.Fog);
            if (weather.Storm > 0) Darken(w, Mathf.Round(weather.Storm * 4) / 4);
            return w;
        }

        static readonly Color32 StormDark = new(24, 32, 58, 255);

        // A storm's light: sky, sea, clouds and land a step toward the storm's dark navy (the mock's), in quarter steps.
        static void Darken(FishLight w, float storm)
        {
            var k = .3f * storm;
            Color32 C(Color32 c) => Pix.Mix(c, StormDark, k);
            Color32[] Cs(Color32[] cs) => cs?.Select(C).ToArray();
            w.Id = $"{w.Id}~storm{storm}";
            (w.Sky, w.Sea, w.Cloud) = (Cs(w.Sky), Cs(w.Sea), Cs(w.Cloud));
            w.Deck = w.Deck?.Select(d => (d.Edge, C(d.Colour))).ToArray();
            var l = w.Coast;
            w.Coast = new Land { Rock = C(l.Rock), Dark = C(l.Dark), Top = C(l.Top), Tree = C(l.Tree), Rim = C(l.Rim), Wall = C(l.Wall), Side = l.Side };
        }

        // A cloudy day's light: halfway to the rain's, under the rain's cloud deck (tinted to the light's own clouds) and
        // clouds, with no sun, moon, road or stars, and no rain. It keeps the light's own lamps and reads as it.
        static FishLight Clouded(FishLight light, FishLight wet)
        {
            var c = Blend(light, wet, .5f);
            (c.Id, c.Name) = ($"{light.Id}~cloud", light.Name);
            (c.Sun, c.SunRadius, c.SunRings, c.Moon, c.MoonRadius, c.Road) = (null, 0, null, null, 0, null);
            (c.Stars, c.Cirrus, c.Rain, c.Curtains) = (0, 0, false, null);
            (c.Lamp, c.Beam, c.Glow, c.Window) = (light.Lamp, light.Beam, light.Glow, light.Window);
            c.Deck = wet.Deck.Select(d => (d.Edge, Pix.Mix(d.Colour, light.Cloud[1], .35f))).ToArray();
            c.DeckCover = 1;
            (c.Cumulus, c.CumulusCover, c.Streaks, c.StreakCover) = (wet.Cumulus, null, wet.Streaks, null); // whole, not half dissolved
            c.Coast.Side = 0;
            return c;
        }

        /// <summary>
        /// The light a fraction f of the way from a to b: the palettes in sixteenths, the sun and moon along their paths (one
        /// only a has sets into the sea, one only b has rises from it), the night's lights coming up late and going out
        /// early, and what only one light has dissolving. It reads as the nearer light.
        /// </summary>
        public static FishLight Blend(FishLight a, FishLight b, float f)
        {
            if (f <= 0) return a;
            if (f >= 1) return b;
            var step = Mathf.RoundToInt(f * Steps);
            var q = step / (float)Steps;
            var near = f < .5f ? a : b;
            Color32 C(Color32 x, Color32 y) => Pix.Mix(x, y, q);
            Color32[] Cs(Color32[] x, Color32[] y) => x == null ? y : y == null ? x : x.Select((c, i) => C(c, y[Mathf.Min(i, y.Length - 1)])).ToArray();
            // the night's lights: coming up over the turn's last part, going out over its first
            float Lights(float x, float y) => Mathf.Lerp(x, y, y > x ? Mathf.Clamp01((f - .4f) / .6f) : Mathf.Clamp01(f / .6f));
            var (sun, sunR) = Body(a.Sun, b.Sun, a.SunRadius, b.SunRadius, f);
            var (moon, moonR) = Body(a.Moon, b.Moon, a.MoonRadius, b.MoonRadius, f);
            var (deck, deckCover) = a.Deck != null && b.Deck != null && a.Deck.Length == b.Deck.Length
                ? (a.Deck.Select((d, i) => (Mathf.RoundToInt(Mathf.Lerp(d.Edge, b.Deck[i].Edge, q)), C(d.Colour, b.Deck[i].Colour))).ToArray(), Mathf.Lerp(a.DeckCover, b.DeckCover, q))
                : a.Deck != null ? (a.Deck, a.DeckCover * (1 - q)) : (b.Deck, b.DeckCover * q);
            return new FishLight
            {
                Id = $"{a.Id}>{b.Id}@{step}", Name = near.Name,
                Sky = Cs(a.Sky, b.Sky), Sea = Cs(a.Sea, b.Sea), Road = Cs(a.Road, b.Road), Cloud = Cs(a.Cloud, b.Cloud),
                Hi = C(a.Hi, b.Hi), Lo = C(a.Lo, b.Lo),
                Sun = sun, SunRadius = sunR, SunRings = Cs(a.SunRings, b.SunRings),
                Moon = moon, MoonRadius = moonR, MoonPhase = a.Moon != null ? a.MoonPhase : b.MoonPhase,
                Stars = Lights(a.Stars, b.Stars), Lamp = Lights(a.Lamp, b.Lamp), Beam = Lights(a.Beam, b.Beam),
                Cirrus = Mathf.Lerp(a.Cirrus, b.Cirrus, q),
                Glow = near.Glow, Window = near.Window, Rain = near.Rain,
                Storm = Mathf.Lerp(a.Storm, b.Storm, f), Fog = Mathf.Lerp(a.Fog, b.Fog, f),
                Coast = new Land
                {
                    Rock = C(a.Coast.Rock, b.Coast.Rock), Dark = C(a.Coast.Dark, b.Coast.Dark), Top = C(a.Coast.Top, b.Coast.Top),
                    Tree = C(a.Coast.Tree, b.Coast.Tree), Rim = C(a.Coast.Rim, b.Coast.Rim), Wall = C(a.Coast.Wall, b.Coast.Wall), Side = near.Coast.Side,
                },
                Under = new UnderLight
                {
                    Deep = Cs(a.Under.Deep, b.Under.Deep), Sand = Cs(a.Under.Sand, b.Under.Sand), Weed = Cs(a.Under.Weed, b.Under.Weed),
                    Wood = Cs(a.Under.Wood, b.Under.Wood), Wet = Cs(a.Under.Wet, b.Under.Wet),
                    Shell = C(a.Under.Shell, b.Under.Shell), Glint = C(a.Under.Glint, b.Under.Glint), Rays = near.Under.Rays,
                },
                Cumulus = a.Cumulus.Concat(b.Cumulus).ToArray(),
                CumulusCover = Covers(a.CumulusCover, a.Cumulus.Length, 1 - q).Concat(Covers(b.CumulusCover, b.Cumulus.Length, q)).ToArray(),
                Streaks = a.Streaks.Concat(b.Streaks).ToArray(),
                StreakCover = Covers(a.StreakCover, a.Streaks.Length, 1 - q).Concat(Covers(b.StreakCover, b.Streaks.Length, q)).ToArray(),
                Deck = deck, DeckCover = deckCover,
                Curtains = a.Curtains ?? b.Curtains,
                CurtainCover = a.Curtains != null && b.Curtains != null ? 1 : a.Curtains != null ? a.CurtainCover * (1 - q) : b.CurtainCover * q,
            };
        }

        static IEnumerable<float> Covers(float[] covers, int n, float k) => Enumerable.Range(0, n).Select(i => (covers?[i] ?? 1) * k);

        // A body's place and radius f of the way through a turn: moving along between two places, or setting into the sea
        // over the turn's first 70% (gone once under the horizon), or rising from it over the last 70%.
        static (Vector2Int?, int) Body(Vector2Int? from, Vector2Int? to, int rFrom, int rTo, float f)
        {
            if (from is { } a && to is { } b)
            {
                var e = Mathf.SmoothStep(0, 1, f);
                return (new Vector2Int(Pix.Round(Mathf.Lerp(a.x, b.x, e)), Pix.Round(Mathf.Lerp(a.y, b.y, e))), Pix.Round(Mathf.Lerp(rFrom, rTo, e)));
            }
            var (at, r, u) = from is { } s ? (s, rFrom, Mathf.Clamp01(f / .7f)) : to is { } t ? (t, rTo, 1 - Mathf.Clamp01((f - .3f) / .7f)) : (default, 0, 0f);
            if (r == 0) return (null, 0);
            var below = FishingScene.Horizon + r + 2;
            var y = Pix.Round(Mathf.Lerp(at.y, below, Mathf.SmoothStep(0, 1, u)));
            return y - r > FishingScene.Horizon ? (null, 0) : (new Vector2Int(at.x, y), r);
        }

        static FishLight Read(string id, JObject j)
        {
            Color32 C(JToken t) => Art.Color((string)t);
            Color32[] Cs(JToken t) => t is JArray a ? a.Select(C).ToArray() : null;
            var land = (JObject)j["land"];
            var sun = j["sun"] as JObject;
            var moon = j["moon"] as JArray;
            var under = (JObject)j["under"];
            return new FishLight
            {
                Id = id, Name = id,
                Sky = Cs(j["sky"]), Sea = Cs(j["sea"]), Road = Cs(j["road"]), Cloud = Cs(j["cloud"]),
                Hi = C(j["hi"]), Lo = C(j["lo"]),
                Sun = sun != null ? new Vector2Int((int)sun["at"][0], (int)sun["at"][1]) : null,
                SunRadius = sun != null ? (int)sun["r"] : 0,
                SunRings = sun != null ? Cs(sun["rings"]) : null,
                Moon = moon != null ? new Vector2Int((int)moon[0], (int)moon[1]) : null,
                MoonRadius = moon != null ? (int)moon[2] : 0,
                Stars = (bool)j["stars"] ? 1 : 0, Glow = (bool)j["glow"], Lamp = (bool)j["lamp"] ? 1 : 0, Beam = (bool)j["beam"] ? 1 : 0,
                Window = (bool)j["window"], Rain = (bool)j["rain"], Cirrus = (bool)j["cirrus"] ? 1 : 0,
                Coast = new Land { Rock = C(land["rock"]), Dark = C(land["dark"]), Top = C(land["top"]), Tree = C(land["tree"]), Rim = C(land["rim"]), Wall = C(land["wall"]), Side = (int)land["side"] },
                Cumulus = j["cumulus"].Select(c => c.Select(v => (float)v).ToArray()).ToArray(),
                Streaks = j["streaks"].Select(c => c.Select(v => (int)v).ToArray()).ToArray(),
                Deck = j["deck"] is JArray deck ? deck.Select(d => ((int)d[0], C(d[1]))).ToArray() : null,
                Curtains = j["curtains"] is JArray cur ? cur.Select(d => ((int)d[0], (int)d[1])).ToArray() : null,
                Under = new UnderLight
                {
                    Deep = Cs(under["deep"]), Sand = Cs(under["sand"]), Weed = Cs(under["weed"]), Wood = Cs(under["wood"]), Wet = Cs(under["wet"]),
                    Shell = C(under["shell"]), Glint = C(under["glint"]),
                    Rays = under["rays"].Select(r => r.Select(v => (int)v).ToArray()).ToArray(),
                },
            };
        }
    }
}
