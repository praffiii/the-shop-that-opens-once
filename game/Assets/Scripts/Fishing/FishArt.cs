using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Shop
{
    /// <summary>
    /// The fish as sprites: a frame of a species' swim at a size word in a colour morph, and the pencil sketch the
    /// journal shows of a fish not caught yet. A morph tints every colour but the ones in fish/keep.json (the outline,
    /// eyes, teeth and glow); each recoloured strip is made once.
    /// </summary>
    public static class FishArt
    {
        const int Frames = 4;
        static readonly Color32 Ink = Hex("#2a1b22"), PencilDark = Hex("#8f7a58"), PencilMid = Hex("#c9b48c"), PencilLight = Hex("#f6ead0");
        static readonly Color32 Albino = Hex("#fff4f2"), Emas = Hex("#ffd86a"), Bayang = Hex("#3f2a5e"), White = Hex("#ffffff");

        static HashSet<Color32> keep;
        static readonly Dictionary<(string, FishSize, Morph), Texture2D> strips = new();
        static readonly Dictionary<string, Sprite> ghosts = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            keep = null;
            strips.Clear();
            ghosts.Clear();
        }

        static HashSet<Color32> Keep => keep ??= Art.Json("fish/keep")["colours"].Select(h => Hex((string)h)).ToHashSet();

        /// <summary>Frame 0-3 of a fish's swim, pivoted on its middle. A common fish has one size and no morph.</summary>
        public static Sprite Frame(string id, FishSize size, Morph morph, int frame)
        {
            var tex = Strip(id, size, morph);
            var w = tex.width / Frames;
            return Art.Sprite(tex, new RectInt(frame * w, 0, w, tex.height), new Vector2Int(w / 2, tex.height / 2));
        }

        /// <summary>The journal's pencil sketch of a fish: its outline in dark pencil, its dark parts mid, the rest paper.</summary>
        public static Sprite Ghost(string id)
        {
            if (ghosts.TryGetValue(id, out var ghost)) return ghost;
            var src = Strip(id, FishSize.Sedang, Morph.Normal);
            var tex = Recolour(src, c => c.Equals(Ink) ? PencilDark : Luminance(c) < .55f ? PencilMid : PencilLight);
            var w = tex.width / Frames;
            return ghosts[id] = Art.Sprite(tex, new RectInt(0, 0, w, tex.height), new Vector2Int(w / 2, tex.height / 2));
        }

        /// <summary>One colour in a morph: Albino and Bayang mix toward their tint, Emas toward gold and then a little white.</summary>
        public static Color Mix(Color c, Morph m)
        {
            var c32 = (Color32)c;
            if (m == Morph.Normal || Keep.Contains(c32)) return c;
            return m switch
            {
                Morph.Albino => Lerp(c32, Albino, .62f),
                Morph.Emas => Lerp(Lerp(c32, Emas, .5f), White, .12f),
                _ => Lerp(c32, Bayang, .45f),
            };
        }

        static Texture2D Strip(string id, FishSize size, Morph morph)
        {
            var s = FishData.Get(id);
            if (s.Star == 0) (size, morph) = (FishSize.Sedang, Morph.Normal);
            if (strips.TryGetValue((id, size, morph), out var tex)) return tex;
            var src = Art.Texture(s.Star > 0 ? $"fish/{id}_{size.ToString().ToLowerInvariant()}" : $"fish/{id}");
            return strips[(id, size, morph)] = morph == Morph.Normal ? src : Recolour(src, c => Mix(c, morph));
        }

        // a copy of the strip with each opaque colour mapped once
        static Texture2D Recolour(Texture2D src, System.Func<Color32, Color32> map)
        {
            var done = new Dictionary<Color32, Color32>();
            var pixels = src.GetPixels32();
            for (var i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                if (p.a == 0) continue;
                if (!done.TryGetValue(p, out var to)) done[p] = to = map(p);
                pixels[i] = to;
            }
            var tex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        // the mockups' mixHex: each channel rounded, as the art was judged
        static Color32 Lerp(Color32 a, Color32 b, float k) => new(Ch(a.r, b.r, k), Ch(a.g, b.g, k), Ch(a.b, b.b, k), a.a);
        static byte Ch(byte a, byte b, float k) => (byte)Mathf.RoundToInt(a + (b - a) * k);

        static float Luminance(Color32 c) => (.299f * c.r + .587f * c.g + .114f * c.b) / 255f;

        static Color32 Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : throw new System.ArgumentException(hex);
    }
}
