using UnityEngine;
using Beat = Shop.FishingView.Beat;

namespace Shop
{
    /// <summary>What the fishing view tells the film's director each frame.</summary>
    public struct Cue
    {
        public Beat Beat;
        /// <summary>Seconds into the beat.</summary>
        public float Tau;
        public bool Arlo;
        /// <summary>Where the float landed.</summary>
        public Vector2Int Land;
        public string Light;
        public Vector2Int? Sun, Moon;
        /// <summary>Seconds into the underwater sequence, or null on the surface.</summary>
        public float? Below;
        /// <summary>The biting fish's mouth offset from its sprite's centre, facing right.</summary>
        public Vector2 Mouth;
    }

    /// <summary>One frame of a shot: where the camera looks in the 320x180 picture and the line in focus.</summary>
    public readonly struct Take
    {
        public readonly Vector2 Centre;
        public readonly float Zoom, Focus;
        public readonly bool Below;

        public Take(Vector2 centre, float zoom, float focus, bool below)
        {
            Centre = centre; Zoom = zoom; Focus = focus; Below = below;
        }

        /// <summary>The crop in art px, top row first, kept inside the picture.</summary>
        public Rect Crop
        {
            get
            {
                float w = FishingScene.W / Zoom, h = FishingScene.H / Zoom;
                var x = Mathf.Clamp(Centre.x - w / 2, 0, FishingScene.W - w);
                var y = Mathf.Clamp(Centre.y - h / 2, 0, FishingScene.H - h);
                return Rect.MinMaxRect(x, y, Mathf.Min(FishingScene.W, x + w), Mathf.Min(FishingScene.H, y + h));
            }
        }
    }

    /// <summary>
    /// The AFK film's director. While Satria dozes, it cuts the fishing view into shots, as in the approved round 2
    /// mock: a wide shot, then held shots of the jetty that dissolve into each other while the float waits, a hard cut
    /// for the bite and each catch beat, and every other cast under the water. With the film off the take is exactly
    /// the whole picture. It holds no Unity objects, so tests drive it directly.
    /// </summary>
    public sealed class FishingFilm
    {
        public const float In = 1, Out = .35f, Hold = 5, Fade = .75f, WideFirst = 2, MaxZoom = 2, CaptionSeconds = 5;
        public const int Bar = 23;

        /// <summary>How far the film has come in, 0 (awake play) to 1.</summary>
        public float Amount { get; private set; }
        /// <summary>Seconds since this film began.</summary>
        public float Clock { get; private set; }
        public Take Now { get; private set; } = Whole;
        /// <summary>The outgoing take during a dissolve, or null.</summary>
        public Take? Was { get; private set; }
        /// <summary>The outgoing take's alpha, 1 to 0 over the dissolve.</summary>
        public float WasAlpha { get; private set; }
        public string ShotName { get; private set; } = "wide";

        static readonly Take Whole = new(new Vector2(FishingScene.W / 2f, FishingScene.H / 2f), 1, 108, false);
        static readonly string[] Cycle = { "sleep", "arlo", "sky", "refl", "float" };

        bool dozing;
        Beat beat = Beat.Ready;
        int next, hold = -1, belowCalls;
        string was;
        float fadeFor;

        /// <summary>
        /// Called at the start of a cast's Waiting while dozing: true for the 1st, 3rd, 5th… call of this film, the
        /// casts that go under the water.
        /// </summary>
        public bool TakeBelow() => belowCalls++ % 2 == 0;

        public void Step(float dt, bool dozing, in Cue cue)
        {
            if (dozing && !this.dozing) (Clock, belowCalls) = (0, 0); // a new film
            this.dozing = dozing;
            Clock += dt;
            Amount = Mathf.Clamp01(Amount + (dozing ? dt / In : -dt / Out));

            var cut = cue.Beat != beat;
            if (cut && cue.Beat == Beat.Waiting) hold = -1;
            beat = cue.Beat;

            var key = Shot(cue, out var k);
            if (cut || cue.Below != null || !dozing) fadeFor = 0;
            else fadeFor = Mathf.Max(0, fadeFor - dt);
            ShotName = key;
            Now = Blend(Frame(key, k, cue));
            if (fadeFor > 0)
            {
                Was = Blend(Frame(was, 1, cue));
                WasAlpha = 1 - Ease(1 - fadeFor / Fade);
            }
            else (Was, WasAlpha) = (null, 0);
        }

        // the shot this cue asks for, and how far into it (0..1)
        string Shot(in Cue cue, out float k)
        {
            k = 0;
            if (cue.Below != null && dozing) return "under";
            switch (cue.Beat)
            {
                case Beat.Waiting:
                    if (!dozing || cue.Tau < WideFirst)
                    {
                        k = cue.Tau / WideFirst;
                        return "wide";
                    }
                    var i = Mathf.FloorToInt((cue.Tau - WideFirst) / Hold);
                    k = (cue.Tau - WideFirst - i * Hold) / Hold;
                    if (i != hold)
                    {
                        was = hold < 0 ? "wide" : ShotName;
                        hold = i;
                        fadeFor = Fade;
                        ShotName = Pick(cue);
                    }
                    return ShotName;
                case Beat.Bite: return "bite";
                case Beat.Landing:
                    k = cue.Tau / 1.5f;
                    return "land";
                case Beat.Card:
                    k = cue.Tau / 1.2f;
                    return "card";
                case Beat.Releasing:
                    k = cue.Tau / 2.2f;
                    return "rel";
                default: return "wide";
            }
        }

        // the next shot of the waiting cycle this jetty can show; the order carries on across casts
        string Pick(in Cue cue)
        {
            for (var n = 0; n < Cycle.Length; n++)
            {
                var key = Cycle[next++ % Cycle.Length];
                if (key == "arlo" && !cue.Arlo) continue;
                if (key == "sky" && cue.Sun == null && cue.Moon == null) continue;
                return key;
            }
            return "sleep";
        }

        // a shot's take at k, before the film's amount: the spec's table, eased, capped and with the handheld drift
        Take Frame(string key, float k, in Cue cue)
        {
            if (key == "under") return Under(cue);
            Vector3 a, b;
            float focus;
            var land = cue.Land;
            switch (key)
            {
                case "sleep":
                    (a, b, focus) = (new(FishingScene.CourierX + 7, FishingScene.Feet - 19, 2.6f), new(FishingScene.CourierX + 7, FishingScene.Feet - 20, 2.9f), 104);
                    break;
                case "arlo": (a, b, focus) = (new(114, 104, 2.4f), new(124, 103, 2.4f), 106); break;
                case "sky": (a, b, focus) = Sky(cue); break;
                case "refl": (a, b, focus) = (new(140, 150, 2.4f), new(196, 150, 2.4f), 150); break;
                case "float": (a, b, focus) = (new(land.x, land.y - 1, 3.2f), new(land.x, land.y - 1, 3.5f), land.y - 1); break;
                case "bite": (a, b, focus) = (new(land.x, land.y - 2, 3.4f), new(land.x, land.y - 2, 3.4f), land.y - 1); break;
                case "land": (a, b, focus) = (new(222, 98, 1.6f), new(224, 97, 1.7f), 98); break;
                case "card": (a, b, focus) = (new(188, 93, 2.4f), new(188, 92, 2.6f), 100); break;
                case "rel": (a, b, focus) = (new(196, 122, 2), new(210, 134, 2), 140); break;
                default: (a, b, focus) = (new(160, 90, 1), new(160, 91, 1.08f), 108); break;
            }
            var p = Vector3.Lerp(a, b, Ease(Mathf.Clamp01(k)));
            return new Take(new Vector2(p.x, p.y) + Drift(), Mathf.Min(p.z, MaxZoom), focus, false);
        }

        // a tilt up of 18 px to the sun or moon; a body high in the sky ends at the picture's top edge instead, so the
        // tilt (and the handheld drift) is never clamped away
        static (Vector3, Vector3, float) Sky(in Cue cue)
        {
            const float Top = FishingScene.H / (2 * MaxZoom) + 1;
            var body = cue.Sun ?? cue.Moon ?? new Vector2Int(160, 40);
            var (end, focus) = cue.Light switch
            {
                "dusk" => (new Vector2(250, 56), 62f),
                "night" => (new Vector2(246, 34), 22f),
                _ => (new Vector2(body.x - 10, body.y), (float)body.y),
            };
            end.y = Mathf.Max(end.y, Top);
            return (new(end.x, end.y + 18, 2), new(end.x, end.y, 2), focus);
        }

        // under the water: wide while the fish comes in, then close on the bait, leaning toward the fish once it strikes
        Take Under(in Cue cue)
        {
            var t = cue.Below ?? 0;
            if (t < Underwater.Approach)
                return new Take(new Vector2(170, 92) + Drift(), 1 + .05f * Ease(t / Underwater.Approach), Underwater.Hook.y, true);
            var follow = Ease(Mathf.Clamp01((t - Underwater.Lead) / .4f));
            var fish = Underwater.Fish(t, cue.Mouth).Centre;
            var centre = Vector2.Lerp(new Vector2(200, 96), fish, .7f * follow);
            return new Take(centre + Drift(), MaxZoom, Underwater.Hook.y, true);
        }

        Vector2 Drift() => new(Mathf.Sin(Clock * .31f) * 1.1f + Mathf.Sin(Clock * .83f) * .4f, Mathf.Sin(Clock * .47f) * .7f);

        // the shot eased back toward the whole picture by the film's amount
        Take Blend(Take s) =>
            new(Vector2.Lerp(Whole.Centre, s.Centre, Amount), Mathf.Lerp(1, s.Zoom, Amount), Mathf.Lerp(Whole.Focus, s.Focus, Amount), s.Below && dozing);

        static float Ease(float k) => k * k * (3 - 2 * k);
    }
}
