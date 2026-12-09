using UnityEngine;

namespace Shop
{
    /// <summary>
    /// Senandung Senja in the fishing scene (<see cref="Senandung"/>): her rock off the jetty's end at the post-game's
    /// dusks, and her on it, baked from Gemini Neon's approved frames (ArtSource/mythics/senandung_senja.py:
    /// fish/senandung_rock, fish/senandung_senja); the notes of her song rising off her are drawn here.
    /// </summary>
    public sealed partial class FishingScene
    {
        static readonly Color32 Note = new(255, 236, 206, 255);

        void SenandungRock(Shot s, float t)
        {
            if (!s.Rock) return;
            Layer("senandung_rock", 0);
            var frame = s.Singer is { } g ? Senandung.Frame(g) : -1;
            if (frame < 0) return;
            Layer("senandung_senja", frame);
            if (frame > 3) return;
            for (var i = 0; i < 3; i++) // the notes of her song drifting up and away off her
            {
                var u = (t * .45f + i / 3f) % 1;
                var a = Mathf.Sin(u * Mathf.PI);
                if (a < .25f) continue;
                int x = Pix.Round(268 + u * 16 + Mathf.Sin(t * 2 + i) * 2), y = Pix.Round(92 - u * 24);
                for (var k = 0; k < 4; k++) screen.Mix(x + 1, y - k, Note, a); // the stem
                screen.Mix(x, y, Note, a);
                screen.Mix(x - 1, y, Note, a);
                screen.Mix(x, y + 1, Note, a);
                if (i == 1) screen.Mix(x + 2, y - 3, Note, a); // a flag on one
            }
        }

        // a baked layer's frame in its place in the scene
        void Layer(string name, int frame)
        {
            var (art, px, w, h, stride) = MythArt(name);
            int x0 = (int)art["x"], y0 = (int)art["y"];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var c = px[y * stride + frame * w + x];
                    if (c.a >= 128) screen.Put(x0 + x, y0 + y, c);
                }
        }
    }
}
