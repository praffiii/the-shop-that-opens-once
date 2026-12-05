using System.Collections.Generic;
using UnityEngine;

namespace Shop
{
    /// <summary>
    /// Satria's rod in his hand on the jetty, drawn like the fishing view draws it (same length, cane and nodes) so the
    /// wind-up there reads as the same rod: a sprite pivoted on the hand, held at an angle (radians, y down, facing right).
    /// </summary>
    public static class WorldRod
    {
        const int Size = FishingScene.RodLength * 2 + 4;
        static readonly Dictionary<(string, int, int), Sprite> sprites = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => sprites.Clear();

        public static Sprite Sprite(string rod, float theta, int facing)
        {
            var key = (rod, Mathf.RoundToInt(theta * 20), facing);
            if (sprites.TryGetValue(key, out var sprite)) return sprite;
            var colours = Art.Json("fish/view")["rods"][rod];
            var (cane, node) = (Art.Color((string)colours[0]), Art.Color((string)colours[1]));
            var map = new Pixmap(Size, Size);
            const int c = Size / 2;
            var a = key.Item2 / 20f;
            map.Line(c, c, c + Pix.Round(Mathf.Cos(a) * facing * FishingScene.RodLength), c + Pix.Round(Mathf.Sin(a) * FishingScene.RodLength), cane, node, 7);
            if (colours is Newtonsoft.Json.Linq.JArray { Count: > 2 }) // a reel, as the fishing view hangs it: 4 px up the rod, under it
            {
                var at = Vector2Int.RoundToInt(new Vector2(c + Mathf.Cos(a) * facing * 4, c + Mathf.Sin(a) * 4 + 1));
                map.Fill(at.x, at.y, 2, 2, Art.Color((string)colours[2]));
                map.Put(at.x, at.y, node);
            }
            var rows = new Color32[map.P.Length]; // the texture counts its rows up
            for (var y = 0; y < Size; y++) System.Array.Copy(map.P, y * Size, rows, (Size - 1 - y) * Size, Size);
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(rows);
            tex.Apply();
            return sprites[key] = Art.Sprite(tex, new RectInt(0, 0, Size, Size), new Vector2Int(c, c));
        }
    }
}
