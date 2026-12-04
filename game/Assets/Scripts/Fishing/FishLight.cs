using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Shop
{
    /// <summary>
    /// The fishing scene's light for a time of day or rain, from fish/view.json (written by ArtSource/fishing-view.js,
    /// which says what each part means).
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

        public string Id;
        public Color32[] Sky, Sea, Road, Cloud;
        public Color32 Hi, Lo;
        public Vector2Int? Sun, Moon;
        public int SunRadius, MoonRadius;
        public Color32[] SunRings;
        public bool Stars, Glow, Lamp, Beam, Window, Rain, Cirrus;
        public Land Coast;
        public UnderLight Under;
        /// <summary>[seed, w, h, y, speed] per cumulus.</summary>
        public float[][] Cumulus;
        /// <summary>[y, x, length] per streak.</summary>
        public int[][] Streaks;
        public (int Edge, Color32 Colour)[] Deck;
        public (int X, int Width)[] Curtains;

        static Dictionary<string, FishLight> all;

        /// <summary>Every light by its id: morning, midday, dusk, night, rain, rain_night.</summary>
        public static IReadOnlyDictionary<string, FishLight> All => all ??= ((JObject)Art.Json("fish/view")["light"]).Properties().ToDictionary(p => p.Name, p => Read(p.Name, (JObject)p.Value));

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
                Id = id,
                Sky = Cs(j["sky"]), Sea = Cs(j["sea"]), Road = Cs(j["road"]), Cloud = Cs(j["cloud"]),
                Hi = C(j["hi"]), Lo = C(j["lo"]),
                Sun = sun != null ? new Vector2Int((int)sun["at"][0], (int)sun["at"][1]) : null,
                SunRadius = sun != null ? (int)sun["r"] : 0,
                SunRings = sun != null ? Cs(sun["rings"]) : null,
                Moon = moon != null ? new Vector2Int((int)moon[0], (int)moon[1]) : null,
                MoonRadius = moon != null ? (int)moon[2] : 0,
                Stars = (bool)j["stars"], Glow = (bool)j["glow"], Lamp = (bool)j["lamp"], Beam = (bool)j["beam"],
                Window = (bool)j["window"], Rain = (bool)j["rain"], Cirrus = (bool)j["cirrus"],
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
