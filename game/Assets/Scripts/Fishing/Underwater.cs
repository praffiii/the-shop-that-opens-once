using UnityEngine;

namespace Shop
{
    /// <summary>
    /// The AFK film's underwater shot as a timeline of the fish's moves, in the 320x180 picture's pixels (y down). It
    /// comes in from the left, circles the bait, nibbles twice, then strikes: a lunge, a run down and away shaking its
    /// head, and a pull-up head first under the float. Ported from the approved underwater mock.
    /// </summary>
    public static class Underwater
    {
        public const float Approach = 2.6f, Circle = 1f, Nibble = .9f, Strike = 1.7f;
        public const float Lead = Approach + Circle + 2 * Nibble; // 5.4 s before the bite, the sequence starts
        public const float Length = Lead + Strike;
        public const int Surface = 40, FloatX = 214, Deck = 176;
        public static readonly Vector2Int Hook = new(214, 110);

        const float Lunge = .18f, Run = .7f, Step = Mathf.PI / 12; // the fish turns in 15-degree steps

        public readonly struct Swim
        {
            public readonly Vector2 Centre;
            /// <summary>1 facing right (towards the bait), -1 facing left.</summary>
            public readonly int Face;
            /// <summary>Radians, y down, a whole multiple of π/12.</summary>
            public readonly float Angle;
            public readonly int Fps, Bob;
            public readonly bool Hooked;

            public Swim(Vector2 centre, int face, float angle, int fps, int bob, bool hooked)
            {
                Centre = centre; Face = face; Angle = Mathf.Round(angle / Step) * Step; Fps = fps; Bob = bob; Hooked = hooked;
            }
        }

        /// <summary>The two nibbles' times, for a sequence that starts at <paramref name="start"/>.</summary>
        public static float[] Nibbles(float start)
        {
            var first = start + Approach + Circle + .16f;
            return new[] { first, first + Nibble };
        }

        /// <summary>
        /// Where the fish is <paramref name="t"/> seconds into the sequence. <paramref name="mouth"/> is the mouth's
        /// offset from the sprite's centre when facing right.
        /// </summary>
        public static Swim Fish(float t, Vector2 mouth)
        {
            t = Mathf.Clamp(t, 0, Length);
            var wait = new Vector2(Hook.x - 7 - mouth.x, Hook.y - mouth.y); // its mouth just short of the bait
            if (t < Approach)
            {
                var k = t / Approach;
                var e = 1 - (1 - k) * (1 - k);
                return new Swim(new Vector2(Mathf.Lerp(-30, wait.x - 26, e), Mathf.Lerp(96, wait.y + 6, e) + Mathf.Sin(t * 2.2f) * 2),
                    1, 0, 8, 0, false);
            }
            if (t < Approach + Circle)
            {
                var k = (t - Approach) / Circle;
                return new Swim(new Vector2(Mathf.Lerp(wait.x - 26, wait.x, Ease(k)), wait.y + Mathf.Sin(k * Mathf.PI) * 5), 1, 0, 5, 0, false);
            }
            if (t < Lead)
            {
                var k = (t - Approach - Circle) % Nibble / Nibble;
                var nib = k < .35f ? Mathf.Sin(k / .35f * Mathf.PI) : 0;
                return new Swim(new Vector2(wait.x + nib * 7, wait.y), 1, 0, 5, nib > .6f ? 2 : 0, false);
            }
            var s = t - Lead;
            var bite = new Vector2(wait.x + 7, wait.y);
            if (s <= Lunge) return new Swim(new Vector2(bite.x + Ease(s / Lunge) * 2, bite.y), 1, 0, 16, 0, false);
            if (s < Run)
            {
                var k = Ease((s - Lunge) / (Run - Lunge));
                var shake = Mathf.FloorToInt(t * 14) % 2 == 1 ? .26f : -.26f;
                return new Swim(Vector2.Lerp(bite, bite + new Vector2(-46, 22), k), -1, -.35f * k + shake, 16, 12, true);
            }
            var p = (s - Run) / (Strike - Run);
            var end = new Vector2(FloatX - 14, Surface + 20);
            var swing = Mathf.FloorToInt(t * 10) % 2 == 1 ? .3f : -.3f;
            return new Swim(Vector2.Lerp(bite + new Vector2(-46, 22), end, p * p), -1, -.75f + swing, 20, 12, true);
        }

        /// <summary>The fish's mouth in picture pixels, turned with it.</summary>
        public static Vector2Int Mouth(in Swim s, Vector2 mouth)
        {
            var ox = mouth.x * s.Face;
            var cos = Mathf.Cos(s.Angle);
            var sin = Mathf.Sin(s.Angle);
            return new Vector2Int(Mathf.RoundToInt(s.Centre.x + ox * cos - mouth.y * sin),
                Mathf.RoundToInt(s.Centre.y + ox * sin + mouth.y * cos));
        }

        static float Ease(float k) => k * k * (3 - 2 * k);
    }
}
