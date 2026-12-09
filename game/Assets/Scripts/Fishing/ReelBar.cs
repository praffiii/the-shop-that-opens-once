using UnityEngine;

namespace Shop
{
    public enum ReelKind { Common, Star, Mythic, Deep, Coil, Jerk, Gentle, Heavy }

    /// <summary>
    /// The catch bar beside the fishing scene, as the mock fishing-reel draws it: a column of water with a zone the player
    /// pushes up by holding and lets sink by letting go, and the fish moving in it. The meter fills while the fish's middle
    /// is in the zone and drains while it is out; full lands it, empty loses it. A ★ fish darts in a smaller zone; a mythic
    /// throws itself to the far end now and then, warned 0.8 s ahead; a deep-sea mythic is heavier and faster still; a serpent weaves from one end of the column to the other; a squid jerks one way, then the other; a whale drifts slowly near the top. Positions are px up from the column's floor.
    /// </summary>
    public sealed class ReelBar
    {
        public const int Column = 68;
        public const float StartMeter = .45f, MaxStep = .05f;
        const float Push = 150, Sink = 120, Damp = 2.5f, MaxSpeed = 60, WarnSeconds = .8f, LungeSeconds = .9f, AfterLunge = 1.4f;

        sealed class Settings
        {
            public int Zone, Height;
            public float Fill, Drain, Rate, Reach, Dart;
            public bool Weave; // each pick in the other half of the column, as a serpent's line weaves
            public bool Jerk; // each pick a quick snap the other way from the last, as a squid's arms pull in turn
            public bool High; // every pick in the column's upper half, as a whale swims near the surface
            public float Lift = 1; // how much of the hand's push lifts the zone: under 1 a heavy fish, slow to bring up
            public Vector2 Every;
            public Vector2? Lunge;
        }

        static readonly Settings Common = new() { Zone = 34, Fill = 1.3f, Drain = 9, Rate = .9f, Reach = 14, Every = new(1.2f, 2.2f), Height = 5 };
        static readonly Settings Star = new() { Zone = 24, Fill = 2.4f, Drain = 5, Rate = 2.2f, Reach = 30, Dart = .25f, Every = new(.7f, 1.5f), Height = 5 };
        static readonly Settings Mythic = new() { Zone = 30, Fill = 5, Drain = 10, Rate = 1.1f, Reach = 16, Every = new(1.2f, 2.2f), Lunge = new(2.6f, 4.2f), Height = 20 };
        static readonly Settings Deep = new() { Zone = 26, Fill = 8, Drain = 7, Rate = 1.5f, Reach = 34, Every = new(1, 1.8f), Lunge = new(1.8f, 3), Height = 20 };
        static readonly Settings Jerk = new() { Zone = 26, Fill = 7, Drain = 6, Rate = 1.6f, Reach = 26, Every = new(.7f, 1.2f), Height = 20, Jerk = true };
        static readonly Settings Gentle = new() { Zone = 30, Fill = 10, Drain = 7, Rate = .5f, Reach = 20, Every = new(2, 3), Height = 20, High = true };
        static readonly Settings Heavy = new() { Zone = 28, Fill = 14, Drain = 6, Rate = .4f, Reach = 24, Every = new(2.5f, 4), Height = 20, Lift = .6f };
        static readonly Settings Coil = new() { Zone = 28, Fill = 7, Drain = 8, Rate = 2.6f, Reach = 20, Every = new(.8f, 1.3f), Height = 20, Weave = true };

        readonly Settings k;
        readonly System.Random rng;
        float zoneV, target = 30, nextPick, tug = 3, fast;
        int way = 1;

        public ReelBar(ReelKind kind, System.Random rng)
        {
            (Kind, this.rng) = (kind, rng);
            k = kind switch { ReelKind.Star => Star, ReelKind.Mythic => Mythic, ReelKind.Deep => Deep, ReelKind.Coil => Coil, ReelKind.Jerk => Jerk, ReelKind.Gentle => Gentle, ReelKind.Heavy => Heavy, _ => Common };
        }

        /// <summary>A ★ fish fights on the bar as a ★; every other fish that bites is a common.</summary>
        public static ReelKind KindOf(Species fish) => fish.Star > 0 ? ReelKind.Star : ReelKind.Common;

        public ReelKind Kind { get; }
        /// <summary>A mythic of the estuary or the deep: too big to leap, drawn as the mythic silhouette.</summary>
        public bool Mythical => Kind is ReelKind.Mythic or ReelKind.Deep or ReelKind.Coil;
        public int Zone => k.Zone;
        public int FishHeight => k.Height;
        public float ZoneY { get; private set; } = 18;
        public float FishY { get; private set; } = 30;
        public int Facing { get; private set; } = 1;
        public float Meter { get; private set; } = StartMeter;
        public bool InZone { get; private set; }
        public bool Landed => Meter >= 1;
        public bool Lost => Meter <= 0;
        public bool Warn { get; private set; }
        public float? LungeTo { get; private set; }
        public bool Darted { get; private set; }

        float Top => Column - k.Height - 3;

        public void Step(float dt, bool holding)
        {
            if (Landed || Lost) return;
            dt = Mathf.Min(dt, MaxStep);
            Darted = false;

            // the zone has weight: it stops dead on the floor and bounces back a little off the top
            zoneV = Mathf.Clamp((zoneV + (holding ? Push * k.Lift : -Sink) * dt) * Mathf.Exp(-Damp * dt), -MaxSpeed, MaxSpeed);
            ZoneY += zoneV * dt;
            if (ZoneY < 0) (ZoneY, zoneV) = (0, 0);
            if (ZoneY > Column - k.Zone) (ZoneY, zoneV) = (Column - k.Zone, Mathf.Min(0, -zoneV * .2f));

            // the fish picks somewhere new now and then, or darts for an end
            if ((nextPick -= dt) <= 0)
            {
                nextPick = Range(k.Every);
                if (k.Jerk && ((way = -way) > 0 ? Top - FishY : FishY - 2) < k.Reach * .4f) way = -way; // no room that way
                var dart = rng.NextDouble() < k.Dart;
                target = dart ? (rng.NextDouble() < .5 ? 2 : Top)
                    : k.Jerk ? Mathf.Clamp(FishY + way * Mathf.Lerp(.55f, 1, (float)rng.NextDouble()) * k.Reach, 2, Top)
                    : k.Weave ? (FishY > Top / 2 ? 2 + (float)rng.NextDouble() * k.Reach : Top - (float)rng.NextDouble() * k.Reach)
                    : Mathf.Clamp(FishY + (float)(rng.NextDouble() * 2 - 1) * k.Reach, k.High ? Top * .5f : 2, Top);
                Darted = dart;
                if (k.Jerk) fast = .3f;
            }
            if (k.Lunge is { } lunge)
            {
                tug -= dt;
                if (tug < WarnSeconds && LungeTo == null) LungeTo = FishY > (Column - k.Height) / 2f ? 3 : Top;
                if (tug <= 0)
                {
                    (target, fast, nextPick, tug, Darted) = (LungeTo.Value, LungeSeconds, AfterLunge, Range(lunge), true);
                    LungeTo = null;
                }
                Warn = LungeTo != null;
            }
            fast -= dt;
            var was = FishY;
            FishY += (target - FishY) * (1 - Mathf.Exp(-k.Rate * (fast > 0 ? 4 : 1) * dt));
            if (Mathf.Abs(FishY - was) > .02f) Facing = FishY > was ? 1 : -1;

            var mid = FishY + k.Height / 2f;
            InZone = mid >= ZoneY && mid <= ZoneY + k.Zone;
            Meter = Mathf.Clamp01(Meter + (InZone ? dt / k.Fill : -dt / k.Drain));
        }

        float Range(Vector2 r) => Mathf.Lerp(r.x, r.y, (float)rng.NextDouble());
    }
}
