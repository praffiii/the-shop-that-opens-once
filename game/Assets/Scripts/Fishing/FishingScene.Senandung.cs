using UnityEngine;

namespace Shop
{
    /// <summary>
    /// Senandung Senja in the fishing scene (<see cref="Senandung"/>): her visit off the jetty's end at her post-game
    /// dusks, baked frame by frame from the approved mythics-in-motion mock (ArtSource/mythics/motion/senandung.py:
    /// fish/senandung_senja_motion); the notes of her song rising off her are drawn here.
    /// </summary>
    public sealed partial class FishingScene
    {
        static readonly Color32 Note = new(255, 236, 206, 255);

        void SenandungSings(Shot s, float t)
        {
            if (s.Singer is not { } g) return;
            Motion(Senandung.Id + "_motion", Senandung.Frame(g));
            if (!Senandung.Singing(g)) return;
            for (var i = 0; i < 3; i++) // the notes of her song drifting up and away off her
            {
                var u = (t * .45f + i / 3f) % 1;
                var a = Mathf.Sin(u * Mathf.PI);
                if (a < .25f) continue;
                int x = Pix.Round(270 + u * 14 + Mathf.Sin(t * 2 + i) * 2), y = Pix.Round(98 - u * 24);
                for (var k = 0; k < 4; k++) screen.Mix(x + 1, y - k, Note, a); // the stem
                screen.Mix(x, y, Note, a);
                screen.Mix(x - 1, y, Note, a);
                screen.Mix(x, y + 1, Note, a);
                if (i == 1) screen.Mix(x + 2, y - 3, Note, a); // a flag on one
            }
        }
    }
}
