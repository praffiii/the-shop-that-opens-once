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
        /// <summary>How far each leans forward (px at the head; back is negative) and is squashed (1 none, under 1 flatter),
        /// and how far Satria has staggered toward the sea (px).</summary>
        /// <summary>Senandung Senja's rock off the jetty's end (the post-game's dusks), and seconds into her visit on it
        /// (null: she is not there).</summary>
        public bool Rock;
        public float? Singer;
        public float CourierLean, CourierSquash, CourierStep, ArloLean;
        /// <summary>Satria straining against a fish that is getting away: effort ticks at his head, sweat flicked off.</summary>
        public bool Strain;
        /// <summary>The courier's frame when the beat picks it (the cast's wind-up and throw), else by the clock; Arlo's too.</summary>
        public int? Frame, ArloFrame;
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
        /// <summary>The fish fighting under the water, and which way it swims (1 toward the jetty).</summary>
        public Vector2Int? Under;
        public int Facing;
        /// <summary>0-1 of the hooked fish's leap clear of the water, from where (on the water) and by how much (dx, height).</summary>
        public float? Leap;
        public Vector2Int LeapFrom;
        public Vector2 LeapBy;
        /// <summary>0-1 of the fish's tumble up out of the water.</summary>
        public float? Lift;
        public bool Held;
        /// <summary>Radians the held fish is curled as it flops in Satria's hand.</summary>
        public float Flop;
        /// <summary>Seconds since the fish was let back into the water (it goes in at 0.85 s, where it enters).</summary>
        public float? Drop;
        public bool Excl, Doze, Sparks;
        /// <summary>The catch bar while a fish fights on it, and how far it has slid in (0 hidden, 1 in place).</summary>
        public ReelBar Bar;
        public float BarIn;
        /// <summary>Satria's comic face panel (null for none), and its age and life in seconds.</summary>
        public string Panel;
        public float PanelAge, PanelLife;
        public string Fish;
        public FishSize Size;
        public Morph Morph;
        /// <summary>Seconds into the beat.</summary>
        public float Tau;
        /// <summary>The wave of foam that sweeps between the jetty and this view, 0-1 across the screen (null for none):
        /// going in it runs left to right with the view behind it; going back (WaveBack) right to left, the jetty behind it.</summary>
        public float? Wave;
        public bool WaveBack;
        /// <summary>Seconds into the AFK film's underwater shot (null on the surface): the jetty seen from under the water.</summary>
        public float? Below;
        /// <summary>Raja Muara in the water (null when he is not): how far he has drifted from his place beside the jetty's
        /// end (x) and the top row of his sprite (y); under the water line he takes the sea's colour.</summary>
        public Vector2Int? King;
        /// <summary>His eye: 0 ahead, 1 turned up at Satria, 2 shut; the brass hook still in his lip, and shining there.</summary>
        public int KingEye;
        public bool KingHook, KingShine;
        /// <summary>0-1 of the brass hook's arc from his lip to Satria's hand, and the hook held there once it lands.</summary>
        public float? HookFly;
        public bool HookHeld;
        /// <summary>The held breath: the sea stops (the scene's clock), and the lamp goes dark for a frame now and then.</summary>
        public bool Still, LampOut;
        /// <summary>Si Gigi Batu's tooth in the lantern post, once he is met.</summary>
        public bool Tooth;
        /// <summary>How far Raja Muara has passed under the jetty as a friend (0 to 1), or null.</summary>
        public float? Friend;
        /// <summary>Where Arlo stands when not at his own place (feet x): behind Satria, hauling on the rod with him.</summary>
        public int? ArloX;
        /// <summary>Si Gigi Batu's held breath and all that follows it, 0 to 1: the rain and the swell taken away, the
        /// lightning held, the storm's own dark sky kept.</summary>
        public float Calm;
        /// <summary>Si Gigi Batu's beat (null when he is not here), its seconds, his swim's phase (radians, summed from its
        /// speed) and how far the fight has lunged him from his place under the float (px).</summary>
        public GigiPhase? Gigi;
        public float GigiT, GigiSwim;
        /// <summary>Seconds since his bite, through the bite, the fight and the coil: the churn and the spray go on by it.</summary>
        public float GigiBite;
        public Vector2 GigiLunge;
        /// <summary>Arlo squashed (under 1) or stretched, as CourierSquash is Satria's.</summary>
        public float ArloSquash = 1;
        /// <summary>A later mythic (null when none is here), his beat and its seconds, and how far the fight has lunged
        /// his shadow from under the float (px).</summary>
        public Myth Myth;
        public MythPhase? MythBeat;
        public float MythT;
        public Vector2 MythLunge;

        public void Clear()
        {
            (Courier, Arlo, Frame, ArloFrame, Rod, Bend, Smear, RodDown) = ("idle", null, null, null, null, null, null, false);
            (CourierLean, CourierSquash, CourierStep, ArloLean, Strain) = (0, 1, 0, 0, false);
            (Dip, Flight, Sag, Under, Facing, Leap, Lift, Held, Flop, Drop) = (null, null, 6, null, 1, null, null, false, 0, null);
            (Excl, Doze, Sparks, Bar, BarIn, Panel) = (false, false, false, null, 0, null);
            (Wave, WaveBack, Below, Friend, Rock, Singer) = (null, false, null, null, false, null);
            (King, KingEye, KingHook, KingShine, HookFly, HookHeld, Still, LampOut, ArloX, Tooth) = (null, 0, false, false, null, false, false, false, null, false);
            (Calm, Gigi, GigiT, GigiBite, GigiSwim, GigiLunge, ArloSquash) = (0, null, 0, 0, 0, Vector2.zero, 1);
            (Myth, MythBeat, MythT, MythLunge) = (null, null, 0, Vector2.zero);
        }
    }

    /// <summary>
    /// The fishing view's picture: the whole screen at the world's own pixel size, 320 x 180, drawn on the CPU each
    /// frame as the mockup fishing-water.html draws it. The sky and coast come from <see cref="FishingSky"/>. The sea is a
    /// height field seen in perspective: each pixel's slope says whether it shows a lit face, a dark back or foam, and
    /// what it mirrors: the sky in the far water, the jetty, the ants and the lantern under the jetty, broken by the
    /// crests. On the water: the sun's or moon's road, rings, spray, plankton glowing at night, water striders, fish
    /// passing under, rain; then the jetty layer, a dragonfly, the line and the marks, and a soft bloom over the brights.
    /// </summary>
    public sealed partial class FishingScene
    {
        public const int W = 320, H = 180, Horizon = 72;
        /// <summary>The jetty's deck row, where the ants stand, and where the courier stands on it.</summary>
        public const int Feet = 120, CourierX = 176;
        // LanternX: the lantern post at the jetty's end; LampX: the lamp hanging off it over the sea
        const int Water = 133, JettyEnd = 198, ArloX = 116, LanternX = JettyEnd - 6, LampX = LanternX + 12;
        // the green boat moored on the near side: its bow-to-stern span and its waterline
        const int BoatX = 6, BoatW = 84, BoatLine = 156;
        static readonly int[] Rail = { 4, 42, 80 }; // the posts the rope rail hangs between
        public const int RodLength = 30;
        const int Cell = 40, FeetX = 20, FeetY = 37;
        /// <summary>Where a released fish goes back into the water.</summary>
        public static readonly Vector2Int Entry = new(CourierX + 22, 156);
        /// <summary>Where the held fish was last drawn, in scene px (top row first); the catch's tag hangs from it.</summary>
        public RectInt HeldAt { get; private set; }

        static readonly Color32 Dust = Hex("#ece4d4");
        static readonly Color32 WaveFoam = Hex("#dee8ff"), WaveCrest = Hex("#fffaf0");
        static readonly Color32 Ink = Hex("#2a1b22"), Pupil = Hex("#1b1016"), White = Hex("#ffffff"), LineColour = Hex("#fffaf0");
        static readonly Color32 Foam = Hex("#f2feff"), Spray = Hex("#b3f1f5"), Ripple = Hex("#c9d6ff"), Smear = Hex("#ffd9a0");
        static readonly Color32 Pull = Hex("#ff8a7a"), Lamp = Hex("#ffd86a"), AntShadow = new(60, 50, 110, 255);
        static readonly Color32 Glow = Hex("#9ff4ff"), GlowPale = Hex("#e6feff"), GlowEdge = Hex("#4fd8f0");
        // the world's jetty (village-south.js): boards bleached by the salt, rope, iron, and the green boat by it
        static readonly Color32[] Bleached = { Hex("#f6f0e2"), Hex("#ddd3bf"), Hex("#bfb29a"), Hex("#968a76"), Hex("#6c6356") };
        static readonly Color32[] Rope = { Hex("#fff1d2"), Hex("#e6c286"), Hex("#c99f66"), Hex("#9c774e") };
        static readonly Color32[] Wood = { Hex("#ffd9a0"), Hex("#eeb06e"), Hex("#cf8a4c"), Hex("#a8643a"), Hex("#7a452e") };
        static readonly Color32[] Iron = { Hex("#dfe4ee"), Hex("#aab3c5"), Hex("#7a8398"), Hex("#525970"), Hex("#353a4d") };
        static readonly Color32[] Hull = { Hex("#9ee6c4"), Hex("#5cc9a3"), Hex("#3aa287"), Hex("#2b7a6c") };
        static readonly Color32[] Furled = { Hex("#fffaf0"), Hex("#f5e6c8"), Hex("#e3cfa6") };
        static readonly Color32 PostDark = Hex("#4f2d25"), Catch = Hex("#8aa2f0"), Pennant = Hex("#f2545b"), PennantDark = Hex("#c4404a"), PennantLit = Hex("#ff6f8f");
        static readonly Color32 LampDark = Hex("#8a7a62"), LampGlass = Hex("#fff0a8"), LampCore = Hex("#fffbe6"), StriderBack = Hex("#3d2a2e"), Drop = Hex("#e6ecf8"), DropStreak = Hex("#c9d2ea");
        static readonly Color32[] Dragon = { Hex("#2a6f8a"), Hex("#3fb6c8"), Hex("#2f8fa8"), Hex("#7fe0f0") };
        static readonly Color32[] Trail = { Hex("#ffffff"), Hex("#fff0a8"), Hex("#ffd3a8"), Hex("#e79ab5") };
        static readonly Color32 BarFace = Hex("#fff1d2"), BarLight = Hex("#ffffff"), BarFoot = Hex("#e6cfa0"), Bubble = Hex("#e8f6ff");
        static readonly Color32 ZoneIn = Hex("#9cf08f"), ZoneOut = Hex("#6fcf72"), ZoneEdge = Hex("#2f8f4e"), ZoneLight = Hex("#c9f28c"), MeterBack = Hex("#5a4636");
        static readonly Color32[] Bands = { Hex("#c9ecff"), Hex("#a6dbff"), Hex("#84c3f5"), Hex("#6aa6e6"), Hex("#5288d2"), Hex("#3d6fc0") };
        static readonly Color32[] Meter = { Hex("#f2545b"), Hex("#ffd86a"), Hex("#7fe07a") };
        // Raja Muara: his shape in the bar and its eye; where his mouth sits beside the jetty's end (the mock's MOUTH)
        static readonly Color32 KingShade = Hex("#1f3550"), KingEye = Hex("#d9a443");
        // his pass as a friend: how deep, his shadow, his spots (mock B section 5)
        const int FriendY = 156;
        static readonly Color32 FriendShade = Hex("#1b2350"), FriendGlow = Hex("#7fe8ff"), FriendGlowPale = Hex("#d8fbff");
        const int KingMouthX = 214;
        // the fish in the bar's column, head first, as [body, belly] for a common and a ★ fish
        static readonly string[] Icon = { "..IIII.II", ".IebbbIbI", "IlllllbI.", ".IllllIbI", "..IIII.II" };
        static readonly Color32[][] IconColours = { new[] { Hex("#9fb4d8"), Hex("#e6eef8") }, new[] { Hex("#f2545b"), Hex("#ffb0b8") } };
        static readonly List<int> Posts = new();
        // the sea's waves, each [along v, along u, speed, height, bent]; one too fine for its row is faded out, so the far
        // water goes calm instead of turning to noise
        static readonly float[][] Waves = { new[] { 4.6f, 0, -1.4f, .5f, .9f }, new[] { 7.5f, 1.6f, -2.1f, .3f, 0 }, new[] { 11, -2.3f, 2.8f, .14f, 0 } };

        public readonly Texture2D Texture;
        /// <summary>The AFK film's blurred copy of the finished frame, under its focus band (filled only when asked for).</summary>
        public readonly Texture2D Soft;
        readonly Pixmap screen = new(W, H), props = new(W, H);
        // the rod's reel this frame (only Father's rod has one) and its lit pixel
        Color32? reel;
        Color32 reelLight;
        readonly Color32[] skyRows = new Color32[W * Horizon];
        readonly Dictionary<Texture2D, Color32[]> pixels = new();
        readonly List<(Vector2Int at, float start, int n, float power)> splashes = new();
        readonly List<(Vector2Int at, float start, float r)> rings = new();
        readonly List<(Vector2Int at, float start, int n)> glows = new();
        readonly List<(float start, string fish, int y, int dir, float speed)> passing = new();
        readonly (float x, float y, float v, float land)[] drops = new (float, float, float, float)[140];
        readonly (float x, float vx, float next, int y)[] striders = new (float, float, float, int)[3];
        Vector2 fly = new(96, 100), flyTo = new(96, 100);
        float flyNext, clock, lastPull;
        Vector2Int mouth; // where the line meets the fighting fish
        bool lampOut; // the lamp dark this frame (the held breath)
        readonly Dictionary<int, Color32[]> kingFrames = new(); // Raja Muara's frames, top row first
        Swing swing; // the fish hanging from the line as it is lifted
        // dust kicked off the boards and sweat flicked off Satria: where, how fast, how old, how long it lasts
        readonly List<(Vector2 p, Vector2 v, float age, float life, bool sweat)> bits = new();
        float lastStep, lastDust, lastSweat;
        readonly Dictionary<(Texture2D, RectInt), (Color32[] p, bool left)> sprites = new();
        readonly Vector3[] bloom = new Vector3[W / 4 * (H / 4)], bloomBlur = new Vector3[W / 4 * (H / 4)];
        readonly Color32[] blurred = new Color32[W * H], softAcross = new Color32[W * H];
        readonly float[] glowR = new float[W / 4 * (H / 4)], glowG = new float[W / 4 * (H / 4)], glowB = new float[W / 4 * (H / 4)], contrast = new float[256];
        readonly float[] rowR = new float[W / 4], rowG = new float[W / 4], rowB = new float[W / 4];
        float contrastFor = -1;
        // each screen column's two quarter-size neighbours and the weight between them, for the film's glow
        static readonly int[] QuarterX0 = new int[W], QuarterX1 = new int[W];
        static readonly float[] QuarterKx = new float[W];

        static FishingScene()
        {
            for (var x = JettyEnd - 6; x > -10; x -= 22) Posts.Add(x);
            for (var x = 0; x < W; x++)
            {
                var fx = Mathf.Clamp((x + .5f) / 4 - .5f, 0, W / 4 - 1);
                (QuarterX0[x], QuarterX1[x], QuarterKx[x]) = ((int)fx, Mathf.Min(W / 4 - 1, (int)fx + 1), fx - (int)fx);
            }
        }

        public FishingScene()
        {
            Texture = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Soft = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (var i = 0; i < drops.Length; i++) drops[i] = (Pix.Hash(i) * W, Pix.Hash(i + 9) * H, 150 + Pix.Hash(i + 4) * 60, LandAt(i + 2));
            for (var i = 0; i < striders.Length; i++) striders[i] = (40 + i * 90, 0, i * .7f, 160 + i * 6);
        }

        /// <summary>A crown of spray where something hits the water, <paramref name="after"/> seconds from now.</summary>
        public void Splash(Vector2Int at, int n, float power, float after = 0) => splashes.Add((at, clock + after, n, power));

        /// <summary>A ring spreading where the float twitched or a fish swam off.</summary>
        public void Ring(Vector2Int at, float reach = 10) => rings.Add((at, clock, reach));

        public void Clear()
        {
            splashes.Clear();
            rings.Clear();
            glows.Clear();
        }

        /// <summary>
        /// Draws a frame; <paramref name="dt"/> moves the scene's own clock on (sped up with the view's).
        /// <paramref name="film"/> (0-1) is how far the AFK film has come in, which grades the frame, and
        /// <paramref name="soft"/> the blur radius of <see cref="Soft"/> in px (0 leaves it as it was).
        /// </summary>
        public void Draw(Shot s, FishLight light, string rod, string floatId, float dt, float film = 0, float soft = 0)
        {
            if (s.Still) dt = 0; // the held breath: nothing on the sea moves
            clock += dt;
            var t = clock;
            var q = Mathf.Floor(t * 8) / 8;
            var fr = (int)(q * 8) % 4;

            if (s.Below is { } below) DrawUnder(s, light, floatId, below, t);
            else Surface(s, light, rod, floatId, dt, t, q, fr);
            Bloom(light);
            if (Lightning.Glare > 0 && s.Calm <= 0) Flash(Lightning.Glare);
            Grade(film);
            if (s.Panel != null) Panel(s);
            if (s.Bar != null) Bar(s, floatId, t); // over the bloom, so night and rain darken the sea, not the bar
            GigiEye(s); // over everything: the frame cannot hold him
            MythEye(s);
            if (s.Wave is { } wave) Wave(wave, s.WaveBack);

            Texture.SetPixels32(screen.P);
            Texture.Apply(false);
            if (soft > 0) Blur(Mathf.Max(1, Mathf.CeilToInt(soft)));
        }

        // the jetty above the water: sky, sea, the props, the float and the fish, the line and the marks
        void Surface(Shot s, FishLight light, string rod, string floatId, float dt, float t, float q, int fr)
        {
            var island = Island(s);
            FishingSky.Draw(screen, light, t, island.Lift, island.Gone);
            var (hand, tip, held) = Props(s, light, rod, t, q, fr);
            Sea(light, t, s.Calm);
            FishingSky.Surf(screen, light, t);
            if (light.Fog > 0) Fog(light, t);
            Passing(light, t, fr);
            if (s.Friend is { } friend) Friend(friend, t);
            PostFeet(t);
            if (light.Rain) Rain(dt, Drops(light, s.Calm), 2 + Pix.Round(light.Storm));
            Striders(light, dt);
            Marks(light);

            // Si Gigi Batu under the float, the jetty, the ants and the lamp's glow; a later mythic as well
            GigiUnder(s);
            MythUnder(s, light, t);
            SenandungRock(s, t);

            // the float, its rings, the bite and the fight on the water
            if (s.Dip is { } dip)
            {
                for (var k = 0; k < 2; k++) Ring(s.Land.x, s.Land.y + 1, 3 + (int)((q * 3 + k * 2.5f) % 7), k > 0 ? light.Hi : Foam);
                Float(floatId, s.Land.x, s.Land.y + dip);
                Plankton(light, s.Land.x, s.Land.y + 1, t * .7f % 1.6f, 4, (int)(t * .7f / 1.6f), 12);
            }
            for (var i = splashes.Count - 1; i >= 0; i--)
            {
                var (at, start, n, power) = splashes[i];
                var age = t - start;
                if (age > 2.2f) splashes.RemoveAt(i);
                else
                {
                    Crown(at, age, n, power);
                    Plankton(light, at.x, at.y, age, (int)(n * 2.6f), i * 7 + n, 30 * power);
                }
            }
            if (s.Under is { } under) Fight(s, light, under, fr, q, t);
            if (s.King is { } king) King(s, light, king, t);
            if (s.Lift == null) swing = null;
            if (s.Drop is { } drop) Release(s, light, drop, fr);

            screen.Over(props);
            Boat(t);
            if (light.Lamp > 0 && !s.LampOut) LampGlow(light.Lamp);
            Dragonfly(t, dt);
            Bits(s, t, dt);
            GigiMist(s);

            // over everything: the line, the float in flight, the fish in the air, the marks
            if (s.Flight is { } k1 && tip is { } t0)
            {
                Vector2Int At(float k) => new(Pix.Round(Mathf.Lerp(t0.x, s.Land.x, k)), Pix.Round(Mathf.Lerp(t0.y, s.Land.y, k) - Mathf.Sin(k * Mathf.PI) * 44));
                for (var j = 1; j <= 4; j++)
                {
                    var p = At(Mathf.Max(0, k1 - j * .05f));
                    screen.Put(p.x, p.y, Trail[j - 1]);
                }
                var fp = At(k1);
                screen.Line(t0.x, t0.y, fp.x, fp.y, LineColour);
                Float(floatId, fp.x, fp.y);
            }
            if (tip is { } t1 && s.Dip != null)
            {
                var top = FloatTop(floatId, s.Land.y);
                if (s.Sag <= 0) screen.Line(t1.x, t1.y, s.Land.x, top + 1, LineColour);
                else Sag(t1, new Vector2Int(s.Land.x, top), s.Sag);
            }
            if (tip is { } t2 && (s.Under != null || s.King != null && s.Bend != null && s.Dip == null)) // taut to the fish (to Raja Muara once the float is gone), red while it is out of the zone
            {
                var slack = s.Bar is { InZone: false };
                screen.Line(t2.x + (slack ? (int)(q * 16) % 2 : 0), t2.y, mouth.x, mouth.y, slack ? Pull : LineColour);
            }
            if (tip is { } t3)
            {
                GigiLine(t3);
                MythLine(t3);
            }
            if (s.Lift is { } lift) Lift(s, lift, hand, tip, fr, q, dt);
            if (s.King != null) Hook(s, hand, t);
            if (s.Sparks && s.Held)
            {
                var spots = new[] { (held.x - 6, held.y + 4), (held.xMax + 4, held.y + 10), (held.x + 3, held.y - 6) };
                for (var i = 0; i < spots.Length; i++) Spark(spots[i].Item1, spots[i].Item2, new[] { 0, 1, 2, 1 }[((int)(q * 8) + i * 2) % 4]);
            }
            if (s.Excl) Mark("excl", CourierX - 3, Feet - 48 + new[] { 0, -3, -1, 0 }[Mathf.Min(3, (int)(s.Tau * 12))]);
            if (s.Doze)
                for (var i = 0; i < 3; i++)
                {
                    var ph = (t * .5f + i / 3f) % 1;
                    if (ph < .85f) Mark("z", CourierX + 6 + Pix.Round(ph * 8), Feet - 30 - Pix.Round(ph * 16));
                }
        }

        // The wave of foam between the jetty and this view, as the mock draws it: rows two pixels deep, a wobbling front
        // with a dithered crest, a band of foam behind it, and behind that whatever the wave leaves; ahead of it the
        // picture is clear, so the world under the view shows through.
        void Wave(float p, bool back)
        {
            const float band = W * .34f;
            var clear = new Color32(0, 0, 0, 0);
            for (var y = 0; y < H; y++)
            {
                var row = y / 2;
                var front = Pix.Round(-band + (W + band * 2) * p + Mathf.Sin(row * 2 * .18f + p * 9) * 6.5f + Mathf.Sin(row * 2 * .44f) * 2.5f);
                var trail = Pix.Round(front - band * .55f);
                for (var i = 0; i < W; i++) // i runs the way the wave goes
                {
                    var at = y * W + (back ? W - 1 - i : i);
                    if (i < trail) { if (back) screen.P[at] = clear; }
                    else if (i < front - 3) screen.P[at] = WaveFoam;
                    else if (i < front || i == front && row % 2 == 0) screen.P[at] = WaveCrest;
                    else if (!back) screen.P[at] = clear;
                }
            }
        }

        // ---- the jetty, Arlo, Satria, the rod and the held fish, on their own layer so the sea can mirror it
        (Vector2Int hand, Vector2Int? tip, RectInt held) Props(Shot s, FishLight light, string rod, float t, float q, int fr)
        {
            props.Clear();
            foreach (var x in Posts)
                for (var y = Feet + 4; y < Water + 1; y++)
                {
                    var lit = Mathf.Sin(y * 1.15f + t * 4.2f + x * .9f) + Mathf.Sin(y * .45f - t * 2.6f) > 1.15f; // light thrown up off the water
                    props.Fill(x, y, 4, 1, lit ? Bleached[2] : Bleached[4]);
                    props.Put(x, y, lit ? Bleached[3] : PostDark);
                }
            props.Fill(0, Feet, JettyEnd, 1, Bleached[0]);
            props.Fill(0, Feet + 1, JettyEnd, 2, Bleached[1]);
            props.Fill(0, Feet + 3, JettyEnd, 1, Bleached[4]);
            for (var x = 3; x < JettyEnd; x += 9) props.Fill(x, Feet + 1, 1, 2, Bleached[3]); // the boards' seams
            for (var x = 0; x < JettyEnd; x++)
                if (Mathf.Sin(x * .32f - t * 3.4f) + Mathf.Sin(x * .11f + t * 1.7f) > 1.3f) props.Put(x, Feet + 4, Bleached[1]); // under the deck
            Railing();
            // a coil of rope on the boards, and the crate of the catch between Arlo and Satria
            props.Fill(60, Feet - 3, 9, 3, Rope[2]);
            props.Fill(61, Feet - 4, 7, 1, Rope[1]);
            props.Fill(62, Feet - 2, 5, 1, Rope[3]);
            props.Fill(63, Feet - 3, 3, 1, Rope[3]);
            props.Fill(137, Feet - 10, 15, 10, Ink);
            props.Fill(138, Feet - 9, 13, 8, Wood[2]);
            props.Fill(138, Feet - 9, 13, 1, Wood[1]);
            props.Fill(138, Feet - 6, 13, 1, Wood[4]);
            props.Fill(138, Feet - 2, 13, 1, Wood[3]);
            foreach (var (x, y, c) in new[] { (140, Feet - 11, Iron[0]), (144, Feet - 12, Catch), (148, Feet - 11, Iron[1]) })
            {
                props.Fill(x, y, 3, 2, c);
                props.Put(x + 3, y, Ink);
            }
            lampOut = s.LampOut;
            Lantern(light.Lamp >= .5f && !lampOut);
            if (s.Tooth) GigiTooth();

            var rodColours = Art.Json("fish/view")["rods"][rod];
            var (cane, node) = (Hex((string)rodColours[0]), Hex((string)rodColours[1]));
            (reel, reelLight) = (rodColours is JArray { Count: > 2 } ? Hex((string)rodColours[2]) : null, node);
            if (s.RodDown)
            {
                props.Line(CourierX - 30, Feet - 1, CourierX - 4, Feet - 2, cane, node, 7);
                Reel(new Vector2Int(CourierX - 9, Feet - 4)); // on top of the laid-down rod, by its grip
            }
            if (s.Arlo != null) Ant(props, "arlo", s.Arlo, s.ArloFrame, q, s.ArloX ?? ArloX, Feet, s.ArloLean, s.ArloSquash);
            var hand = Ant(props, "courier", s.Courier, s.Frame, q, CourierX + Pix.Round(s.CourierStep), Feet, s.CourierLean, s.CourierSquash);
            Vector2Int? tip = null;
            if (s.Smear != null)
                foreach (var th in s.Smear) RodLine(hand, th, Smear, Smear);
            if (s.Bend is { } bend)
            {
                Vector2 target = s.Lift != null || s.Held ? new Vector2(150, 50) : s.Under is { } u ? new Vector2(u.x - 8, u.y - 3) : s.Land;
                tip = RodBent(hand, target, bend, cane, node);
            }
            else if (s.Rod is { } theta) tip = RodLine(hand, theta, cane, node);
            var held = new RectInt();
            if (s.Held)
            {
                var (src, w, h, _) = Sprite(s, fr);
                var at = new Vector2Int(hand.x - h / 2, hand.y - w + 8);
                var flop = s.Flop;
                props.Turned(src, w, h, new Vector2(at.x + h / 2f, at.y + w / 2f), new Vector2(w / 2f, h / 2f), Mathf.PI / 2 + flop, u => flop * 8 * Sq((u / w - .5f) * 2));
                HeldAt = held = new RectInt(at.x, at.y, h, w);
            }
            return (hand, tip, held);
        }

        // Draws an ant with its feet at (x, y) and returns where its hand is. Row by row, as the mock's charDraw: the body
        // leans from the feet up (lean px at 34 rows up) and squashes or stretches over its feet.
        Vector2Int Ant(Pixmap to, string id, string pose, int? frame, float q, int x, int y, float lean = 0, float squash = 1)
        {
            var info = Shop.Ant.Cast["chars"][id]["poses"][pose];
            var frames = (int)info["frames"];
            var f = (frame ?? (int)(q * (int)info["fps"])) % frames;
            for (var dy = -1; dy <= 1; dy++)
            {
                var w = Mathf.RoundToInt(8 * Mathf.Sqrt(1 - dy * dy));
                for (var dx = -w; dx <= w; dx++) to.Mix(x - 2 + dx, y + dy, AntShadow, .28f);
            }
            var sheet = Art.Texture("chars/" + id);
            var cellTop = sheet.height - (int)info["row"] * Cell - 1; // the cell's top row in the texture, which counts up
            squash = Mathf.Clamp(squash, .78f, 1.22f);
            for (var d = -Mathf.CeilToInt(FeetY * 1.22f); d < Cell - FeetY; d++)
            {
                var src = d >= 0 ? d : Pix.Round(d / squash);
                if (FeetY + src < 0) continue;
                Blit(to, sheet, new RectInt(f * Cell, cellTop - (FeetY + src), Cell, 1), x - FeetX + (d < 0 ? Pix.Round(lean * -src / 34f) : 0), y + d);
            }
            var (hx, hy) = ((int)info["hand"][f][0], (int)info["hand"][f][1]);
            return new Vector2Int(x + hx + Pix.Round(lean * -hy / 34f), y + Pix.Round(hy * squash));
        }

        // Posts along the jetty with the rope rail sagging between them, as on the world's jetty.
        void Railing()
        {
            for (var k = 1; k < Rail.Length; k++)
                for (int x = Rail[k - 1] + 3, x1 = Rail[k] + 3; x <= x1; x++)
                {
                    var dip = Pix.Round(Mathf.Sin((x - Rail[k - 1] - 3f) / (x1 - Rail[k - 1] - 3) * Mathf.PI) * 3);
                    props.Put(x, Feet - 8 + dip, Rope[2]);
                    props.Put(x, Feet - 7 + dip, Rope[3]);
                }
            const int h = 13, y = Feet - h;
            foreach (var x in Rail)
            {
                props.Fill(x - 1, y - 1, 8, h + 1, Ink);
                props.Fill(x, y + 2, 6, h - 2, Bleached[2]);
                props.Fill(x, y + 2, 2, h - 2, Bleached[1]);
                props.Fill(x + 4, y + 2, 2, h - 2, Bleached[3]);
                props.Fill(x + 1, y, 4, 3, Bleached[0]);
                props.Fill(x, y + 5, 6, 2, Rope[2]);
                props.Fill(x, y + 5, 2, 1, Rope[1]);
                props.Fill(x, y + h - 2, 6, 2, Bleached[4]);
            }
        }

        // The lantern post at the jetty's end, its lamp hanging out over the sea; lit from dusk.
        void Lantern(bool lit)
        {
            const int x = LanternX, top = Feet - 32;
            props.Fill(x - 1, top, 7, 32, Ink);
            props.Fill(x, top + 2, 5, 30, Bleached[2]);
            props.Fill(x, top + 2, 2, 30, Bleached[1]);
            props.Fill(x + 4, top + 2, 1, 30, Bleached[3]);
            props.Fill(x, top + 1, 5, 2, Bleached[0]);
            props.Fill(x, top + 9, 5, 2, Rope[2]);
            props.Fill(x + 5, top + 4, 9, 2, Iron[3]); // the arm
            props.Put(x + 5, top + 4, Iron[2]);
            props.Put(x + 12, top + 6, Iron[3]);
            props.Fill(x + 10, top + 7, 5, 2, Iron[3]); // the lamp
            props.Fill(x + 10, top + 9, 5, 7, Iron[3]);
            props.Fill(x + 11, top + 10, 3, 5, lit ? LampGlass : LampDark);
            props.Put(x + 11, top + 10, lit ? LampCore : LampDark);
            props.Fill(x + 10, top + 16, 5, 1, Iron[4]);
            props.Fill(x + 11, top + 8, 3, 1, Iron[2]);
        }

        /// <summary>Where Si Gigi Batu's tooth is lodged: its root in the lantern post's sea edge, under the lamp.</summary>
        public static readonly RectInt Tooth = new(LanternX + 5, Feet - 11, 5, 6);
        // the fang hanging down and out to sea, its root column in the post's ink edge (the journal mock's gigi_tooth_small)
        static readonly string[] ToothRows = { "KKKK.", "HHHMK", "MHMSK", "KMSK.", ".KSK.", "..K.." };
        static readonly Color32 ToothHi = Hex("#fffaf0"), ToothMid = Hex("#eae0ca"), ToothShade = Hex("#b6aea6");

        void GigiTooth()
        {
            for (var y = 0; y < ToothRows.Length; y++)
                for (var x = 0; x < ToothRows[y].Length; x++)
                    if (ToothRows[y][x] switch { 'K' => Ink, 'H' => ToothHi, 'M' => ToothMid, 'S' => ToothShade, _ => (Color32?)null } is { } c)
                        props.Put(Tooth.x + x, Tooth.y + y, c);
        }

        // The lamp's warm glow on the air round it, laid on the picture after the props so the sea does not mirror it.
        void LampGlow(float lit)
        {
            const float r = 14, cx = LampX + .5f, cy = Feet - 19.5f;
            for (var y = (int)(cy - r); y <= cy + r; y++)
                for (var x = (int)(cx - r); x <= cx + r; x++)
                {
                    var a = .55f * lit * (1 - Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / r);
                    if (a <= 0 || (uint)x >= W || (uint)y >= H) continue;
                    var p = screen.P[y * W + x];
                    screen.P[y * W + x] = new Color32((byte)Mathf.Min(255, p.r + Lamp.r * a), (byte)Mathf.Min(255, p.g + Lamp.g * a), (byte)Mathf.Min(255, p.b + Lamp.b * a), p.a);
                }
        }

        // The green fishing boat moored on the near side, nearer than the jetty: green hull with a white sheer, its sail
        // furled on the boom, a red pennant, a basket of the catch in the bow, tied to the rail's last post. It rides
        // the swell a pixel up and down, its own reflection under it.
        void Boat(float t)
        {
            var bob = Pix.Round(Mathf.Sin(t * 1.6f) * .6f);
            const int bx = BoatX, bw = BoatW, mast = bx + 42;
            var line = BoatLine + bob;
            for (var x = bx; x < bx + bw; x++)
            {
                var u = (x - bx) / (float)bw;
                var top = 142 + bob + Pix.Round(2.5f * Mathf.Sin(Mathf.PI * u)) - Pix.Round(Mathf.Max(0, u - .78f) * 26) - Pix.Round(Mathf.Max(0, .08f - u) * 30);
                var bottom = line - Pix.Round(Mathf.Pow(Mathf.Max(0, u - .7f) * 3.2f, 2) * 2.4f) - Pix.Round(Mathf.Pow(Mathf.Max(0, .14f - u) * 7, 2) * 2);
                var end = x == bx || x == bx + bw - 1;
                for (var y = top - 1; y <= bottom; y++)
                {
                    int r = y - top, h = bottom - top;
                    var c = r < 0 || y == bottom || end ? Ink : r == 0 ? Hull[0] : r <= 2 ? Bleached[r - 1] : r == 3 || r >= h - 2 ? Hull[3]
                        : r % 4 == 2 ? Hull[2] : u > .8f ? Hull[0] : u < .16f ? Hull[2] : Hull[1];
                    screen.Put(x, y, c);
                }
                for (var k = 1; k <= 9; k++)
                    if ((x + k * 2) % 3 != 0) screen.Mix(x, bottom + k, k < 3 ? Hull[3] : Hull[2], .45f * (1 - k / 10f));
                if (x % 4 != 0 && x > bx + 3 && x < bx + bw - 6) screen.Put(x, line + 1, Foam);
            }
            foreach (var x in new[] { bx + 10, bx + 70 }) // cleats on the gunwale, and the painter up to the rail's post
            {
                screen.Fill(x, 140 + bob, 4, 2, Iron[3]);
                screen.Put(x + 1, 139 + bob, Iron[2]);
            }
            screen.Line(bx + 72, 140 + bob, Rail[^1] + 4, Feet - 7, Rope[2]);
            screen.Line(bx + 73, 140 + bob, Rail[^1] + 5, Feet - 7, Rope[3]);
            screen.Fill(mast - 1, 100 + bob, 3, 42, Wood[2]);
            screen.Fill(mast - 1, 100 + bob, 1, 42, Wood[1]);
            screen.Fill(mast + 1, 100 + bob, 1, 42, Wood[3]);
            screen.Fill(mast - 2, 99 + bob, 5, 1, Ink);
            screen.Line(bx + 5, 124 + bob, mast - 2, 120 + bob, Wood[3]); // the boom, the sail furled along it
            screen.Line(bx + 5, 125 + bob, mast - 2, 121 + bob, Wood[4]);
            for (var x = bx + 6; x < mast - 2; x++)
            {
                var y = Pix.Round(Mathf.Lerp(124, 120, (x - bx - 6f) / (mast - bx - 8))) + bob;
                var lump = 3 + ((x >> 2) & 1);
                for (var j = 1; j <= lump; j++) screen.Put(x, y - j, (x - bx) % 9 == 4 ? Rope[2] : j == lump ? Furled[0] : j == 1 ? Furled[2] : Furled[1]);
            }
            screen.Line(mast, 101 + bob, bx + bw - 2, 138 + bob, Rope[2]);
            screen.Line(mast, 102 + bob, bx + 2, 141 + bob, Rope[3]);
            screen.Fill(mast + 2, 99 + bob, 8, 2, Pennant);
            screen.Fill(mast + 2, 101 + bob, 5, 1, PennantDark);
            screen.Put(mast + 10, 100 + bob, Pennant);
            screen.Fill(mast + 2, 99 + bob, 2, 1, PennantLit);
            screen.Fill(bx + 60, 138 + bob, 11, 5, Ink); // the basket of the catch in the bow
            screen.Fill(bx + 61, 139 + bob, 9, 3, Wood[2]);
            screen.Fill(bx + 61, 139 + bob, 9, 1, Wood[1]);
            screen.Fill(bx + 62, 137 + bob, 3, 2, Iron[0]);
            screen.Fill(bx + 66, 137 + bob, 3, 2, Catch);
        }

        Vector2Int RodLine(Vector2Int hand, float theta, Color32 cane, Color32 node)
        {
            var tip = new Vector2Int(Pix.Round(hand.x + Mathf.Cos(theta) * RodLength), Pix.Round(hand.y + Mathf.Sin(theta) * RodLength));
            props.Line(hand.x, hand.y, tip.x, tip.y, cane, node, 7);
            Reel(UnderRod(hand, new Vector2(Mathf.Cos(theta), Mathf.Sin(theta))));
            return tip;
        }

        // A rod's reel, if it has one (Father's): 2 x 2 in brass, lit at its top left as the tackle box's icon draws it.
        void Reel(Vector2Int at)
        {
            if (reel is not { } c) return;
            props.Fill(at.x, at.y, 2, 2, c);
            props.Put(at.x, at.y, reelLight);
        }

        // where the reel hangs: a few px up the rod from the hand, under it
        static Vector2Int UnderRod(Vector2Int hand, Vector2 dir) => Vector2Int.RoundToInt((Vector2)hand + dir * 4) + new Vector2Int(0, 1);

        // The rod bowed toward what pulls it: the harder, the deeper the bend and the lower the tip.
        Vector2Int RodBent(Vector2Int hand, Vector2 target, float tens, Color32 cane, Color32 node)
        {
            var d = new Vector2(Mathf.Cos(-1f), Mathf.Sin(-1f));
            var dir = Vector2.Lerp(d, (target - (Vector2)hand).normalized, .65f * tens).normalized;
            var len = RodLength * (1 - .18f * tens);
            var tip = hand + dir * len;
            var c = hand + d * len * .6f;
            var last = new Vector2Int(int.MinValue, 0);
            for (var i = 0; i <= 50; i++)
            {
                var s = i / 50f;
                var p = Vector2Int.RoundToInt((1 - s) * (1 - s) * (Vector2)hand + 2 * (1 - s) * s * c + s * s * tip);
                if (p != last) props.Put(p.x, p.y, i % 12 == 11 ? node : cane);
                last = p;
            }
            Reel(UnderRod(hand, (c - (Vector2)hand).normalized));
            return Vector2Int.RoundToInt(tip);
        }

        void Sag(Vector2Int a, Vector2Int b, float sag)
        {
            var last = new Vector2Int(int.MinValue, 0);
            for (var i = 0; i <= 70; i++)
            {
                var s = i / 70f;
                var p = new Vector2Int(Pix.Round(Mathf.Lerp(a.x, b.x, s)), Pix.Round(Mathf.Lerp(a.y, b.y, s) + Mathf.Sin(s * Mathf.PI) * sag));
                if (p != last) screen.Put(p.x, p.y, LineColour);
                last = p;
            }
        }

        // ---- the sea's surface: a height field seen in perspective. Row r below the horizon lies at distance v; a
        // pixel's slope (dH/dv) decides what it mirrors: the sky higher up on faces turned to us, the deep on the backs.
        static float Slope(float u, float v, float t, float dvdr)
        {
            var s = 0f;
            foreach (var w in Waves)
            {
                var rows = 2 * Mathf.PI / (w[0] * dvdr);
                var lod = Mathf.Clamp01((rows - 2.5f) / 3);
                if (lod > 0) s += Mathf.Cos(w[0] * v + w[1] * u + w[2] * t + (w[4] > 0 ? Mathf.Sin(.9f * u + .3f * t) * 1.2f : 0)) * w[0] * w[3] * lod;
            }
            return s / 4;
        }

        /// <summary>How hard the swell runs in a light: calmer in a drizzle, higher and rougher in a storm.</summary>
        public static float Swell(FishLight L) => L.Rain ? .6f + L.Storm : 1;

        /// <summary>How many raindrops fall in a light: twice as many in a storm, and none in a whole calm.</summary>
        public static int Drops(FishLight L, float calm = 0) => L.Rain ? Pix.Round(70 * (1 + L.Storm) * (1 - calm)) : 0;

        /// <summary>The fog's veil in a light: pale, with the sky's horizon in it, more of it the darker the sky (no glowing fog at night).</summary>
        public static Color32 FogColour(FishLight L)
        {
            var sky = L.Sky[^1];
            return Pix.Mix(FogPale, sky, .35f + .5f * (1 - (sky.r * .3f + sky.g * .59f + sky.b * .11f) / 255));
        }

        static readonly Color32 FogPale = Hex("#e2e8f0");

        // The fog's veil over the far sea and the horizon: whole at the horizon, thinning to a quarter up the sky and to
        // nothing over the near water, in quarter steps, with thicker banks drifting through it.
        void Fog(FishLight L, float t)
        {
            var veil = FogColour(L);
            for (var y = 0; y < Horizon + 30; y++)
            {
                var at = y < Horizon ? Mathf.Lerp(1, .25f, (Horizon - y) / 40f) : 1 - (y - Horizon) / 30f;
                // the banks: long drifts in bands of rows, each its own length, place and speed
                var band = y / 5;
                var (len, at0, speed) = (.012f + .01f * Pix.Hash(band), Pix.Hash(band + 3) * 6.3f, .1f + .15f * Pix.Hash(band + 7));
                for (var x = 0; x < W; x++)
                {
                    var bank = Mathf.Clamp01(Mathf.Sin(x * len + t * speed + at0) * 1.6f - .6f);
                    var a = Mathf.Round(Mathf.Clamp01(at + .25f * bank) * L.Fog * 4) / 4;
                    if (a > 0) screen.P[y * W + x] = Pix.Mix(screen.P[y * W + x], veil, a);
                }
            }
        }

        // The lightning's flash on the picture (the screen's own flash is under the view).
        static readonly Color32 FlashColour = new(235, 240, 255, 255);

        void Flash(float glare)
        {
            for (var i = 0; i < screen.P.Length; i++) screen.P[i] = Pix.Mix(screen.P[i], FlashColour, glare);
        }

        void Sea(FishLight L, float t, float still)
        {
            System.Array.Copy(screen.P, skyRows, skyRows.Length);
            var p = screen.P;
            var road = L.Road;
            var roadX = L.Sun?.x ?? L.Moon?.x ?? -999;
            var calm = Mathf.Lerp(Swell(L), 0, still); // a whole calm leaves the sea glassy
            for (var y = Horizon; y < H; y++)
            {
                int r = y - Horizon;
                float k = r / (float)(H - Horizon), z = 1f / (r + 40), v = 3000 * z, dvdr = 3000 * z * z;
                var basis = L.Sea[k < .04f ? 0 : k < .14f ? 1 : k < .32f ? 2 : k < .62f ? 3 : 4];
                var far = Mathf.Clamp01((6 - 2 * Mathf.PI / (4.6f * dvdr)) / 4);
                var dash = 2 + y % 3;
                var drift = Mathf.Floor(t * (5 + y % 3 * 3)) * (y % 2 == 1 ? 1 : -1);
                var sky = k < .38f ? Mathf.Round((1 - k / .38f) * .6f * 4) / 4 : 0; // the far water mirrors the sky; the near water is the sea's own
                for (var x = 0; x < W; x++)
                {
                    var u = (x - 160) * z * 49;
                    var s = Mathf.Clamp(Slope(u, v, t, dvdr) * calm, -1, 1);
                    var c = basis;
                    if (sky > 0) c = Color32.Lerp(c, skyRows[Mathf.Clamp(Horizon - 1 - r - Pix.Round(s * 3), 0, Horizon - 1) * W + x], sky);
                    // the swell's lit faces and dark backs, in hard steps; foam on the nearest crests
                    if (s > .58f) c = Color32.Lerp(c, L.Hi, s > .82f ? .85f : .45f);
                    else if (s < -.66f) c = Color32.Lerp(c, L.Lo, s < -.88f ? .55f : .3f);
                    if (k > .55f && s > .93f) c = Color32.Lerp(c, Foam, .9f);
                    // far off, where the waves are too fine to draw, short dashes of glint and shade drift along the rows
                    var seg = Mathf.Floor((x + drift) / dash);
                    if (far > 0)
                    {
                        var hs = Pix.Hash(seg * 1.31 + y * 7.17);
                        if (hs > 1 - .14f * far) c = Color32.Lerp(c, L.Hi, .7f);
                        else if (hs < .07f * far) c = Color32.Lerp(c, L.Lo, .3f);
                    }
                    // the jetty, the ants and the lantern mirrored under the jetty, broken by the crests
                    if (y >= Water && s < .55f)
                    {
                        int sy = 2 * Water - y - 1 + Pix.Round(s * 1.5f), sx = x + Pix.Round(s * (2 + k * 3) + Mathf.Sin(y * .9f + t * 3) * k);
                        if (sy >= 0 && sx >= 0 && sx < W)
                        {
                            var m = props.P[sy * W + sx];
                            if (m.a > 0) c = Color32.Lerp(c, new Color32((byte)(m.r * .8f), (byte)(m.g * .8f), (byte)(m.b * .9f), 255), .58f - k * .2f);
                        }
                    }
                    // the road of light: wider toward us, made of the faces turned to the sun or the moon
                    if (road != null)
                    {
                        var dx = Mathf.Abs(x - roadX + Pix.Round(s * 3));
                        var w = (2.5f + k * 16 + (L.Stars > 0 ? 0 : 2)) * (L.Sun == null ? .4f + .6f * FishLight.Lit(L.MoonPhase) : 1); // a thin moon's road is narrow
                        if (dx < w)
                        {
                            var edge = dx / w;
                            var need = .05f + edge * .6f;
                            if (s > need || (far > .3f && Pix.Hash(seg * 2.13 + y * 3.7) > .25f + edge * .6f))
                                c = s > need + .35f || (far > .3f && edge < .35f) ? road[0] : s > need + .15f ? road[1] : road[2];
                            if (dx < w * .7f && Pix.Hash(x * 3.1 + y * 7.7 + Mathf.Floor(t * 6)) > .994f) c = White;
                        }
                    }
                    // the lantern's warm streak
                    if (L.Lamp >= .5f && !lampOut && y >= Water + 1)
                    {
                        var dx = Mathf.Abs(x - LampX + Pix.Round(s * 4));
                        var w = 1 + k * 4;
                        if (dx < w && s > -.2f && ((y + Mathf.FloorToInt(t * 4)) % 3 != 0 || s > .3f)) c = Color32.Lerp(c, Lamp, dx < w / 2 ? .75f : .4f);
                    }
                    if (L.Stars >= .5f && k < .5f && s > .35f && Pix.Hash(x * 1.7 + y * 3.3) > .992f) c = new Color32(255, 255, 230, 255); // a star caught on a wave
                    c.a = 255;
                    p[y * W + x] = c;
                }
            }
        }

        // the posts' feet in the water: their drowned part, a lip of foam rising and falling with the swell
        void PostFeet(float t)
        {
            for (var i = 0; i < Posts.Count; i++)
            {
                var x = Posts[i];
                var bob = Pix.Round(Mathf.Sin(t * 1.8f + i * 1.3f));
                screen.FillMix(x, Water + 1 + bob, 4, 7, PostDark, .35f);
                screen.Fill(x - 1, Water + bob, 6, 1, Foam);
                if (Mathf.FloorToInt(t * 3 + i) % 3 != 0) screen.Fill(x - 3, Water + 1 + bob, 2, 1, Ripple);
                if (Mathf.FloorToInt(t * 3 + i + 1) % 3 != 0) screen.Fill(x + 5, Water + 1 + bob, 2, 1, Ripple);
            }
        }

        // ---- the fish
        (Texture2D tex, RectInt rect) FishPixels(string fish, FishSize size, Morph morph, int frame)
        {
            var sprite = FishArt.Frame(fish, size, morph, frame);
            var r = sprite.rect;
            return (sprite.texture, new RectInt((int)r.x, (int)r.y, (int)r.width, (int)r.height));
        }

        (Texture2D tex, RectInt rect) FishPixels(Shot s, int frame) => FishPixels(s.Fish, s.Size, s.Morph, frame);

        // the shot's fish as pixels top row first, and whether its head (found by its eye) is on the left
        (Color32[] p, int w, int h, bool left) Sprite(Shot s, int frame)
        {
            var (tex, r) = FishPixels(s, frame);
            if (!sprites.TryGetValue((tex, r), out var o))
            {
                var all = Pixels(tex);
                var p = new Color32[r.width * r.height];
                int? eye = null;
                for (var y = 0; y < r.height; y++)
                    for (var x = 0; x < r.width; x++)
                    {
                        var c = p[y * r.width + x] = all[(r.y + r.height - 1 - y) * tex.width + r.x + x];
                        if (eye == null && c.a > 0 && Same(c, Pupil)) eye = x;
                    }
                sprites[(tex, r)] = o = (p, (eye ?? 0) < r.width / 2f);
            }
            return (o.p, r.width, r.height, o.left);
        }

        // fish passing under the surface now and then, as hints of what is down there
        void Passing(FishLight L, float t, int fr)
        {
            if (passing.Count == 0 || passing[^1].start + 6 < t)
            {
                var all = FishData.All;
                passing.Add((t, all[(int)(Pix.Hash(t) * all.Count) % all.Count].Id, 152 + (int)(Pix.Hash(t * 2) * 20), Pix.Hash(t * 3) > .5f ? 1 : -1, 14 + Pix.Hash(t * 4) * 10));
                if (passing.Count > 4) passing.RemoveAt(0);
            }
            foreach (var (start, fish, y, dir, speed) in passing)
            {
                var age = t - start;
                var x = dir > 0 ? -30 + age * speed : W + 30 - age * speed;
                if (x < -40 || x > W + 40) continue;
                var (tex, r) = FishPixels(fish, FishSize.Sedang, Morph.Normal, fr);
                Blit(screen, tex, r, Pix.Round(x), y, 0, L.Lo, dir < 0, .32f);
            }
        }

        // the fish's shadow swimming hard under the water, or thrown clear of it; spray off its back, a ring and a glow as it pulls
        void Fight(Shot s, FishLight L, Vector2Int at, int fr, float q, float t)
        {
            var (src, w, h, left) = Sprite(s, fr);
            var pivot = new Vector2(w / 2f, h / 2f);
            if (s.Leap is { } p)
            {
                Vector2 c = new(s.LeapFrom.x + s.LeapBy.x * p, s.LeapFrom.y - s.LeapBy.y * 4 * p * (1 - p));
                Vector2 v = new(s.LeapBy.x, -s.LeapBy.y * 4 * (1 - 2 * p)); // its velocity, up to the leap's length
                var ang = left ? Mathf.Atan2(-v.y, -v.x) : Mathf.Atan2(v.y, v.x);
                screen.Turned(src, w, h, c, pivot, ang, u => 3.5f * Mathf.Sin(t * 28 - u * .3f) * Mathf.Abs(u / w - .5f) * 2);
                mouth = Vector2Int.RoundToInt(Turn(c, pivot, ang, new Vector2(left ? 0 : w - 1, h / 2f)));
                return;
            }
            var calm = s.Bar is not { InZone: false };
            var swim = s.Facing > 0 ? -1 : 1; // up the bar is toward the jetty, to the left
            screen.Turned(src, w, h, new Vector2(at.x - 8, at.y - 1), pivot, swim > 0 == left ? Mathf.PI : 0,
                u => (calm ? 1.2f : 2.8f) * Mathf.Sin(t * (calm ? 9 : 20) - u * .35f) * Mathf.Abs(u / w - .5f) * 2, L.Lo, .5f);
            var e = mouth = new Vector2Int(at.x - 8, at.y - 3);
            if (Mathf.Floor(t / .45f) != lastPull)
            {
                lastPull = Mathf.Floor(t / .45f);
                rings.Add((e, t, 9));
                glows.Add((e, t, 8));
            }
            var pull = calm ? .5f : 1;
            for (var i = 0; i < 4; i++)
            {
                var ph = (q * 2.5f + i / 4f) % 1;
                screen.Put(Pix.Round(e.x + (i - 1.5f) * 3), e.y - Pix.Round(Mathf.Sin(ph * Mathf.PI) * 5 * pull), Foam);
            }
        }

        // The fish lifted out of the water along a curve into Satria's hand, hanging from the hook by its mouth: it swings
        // with every jerk of the line and fights in bursts, water running off its tail.
        void Lift(Shot s, float k, Vector2Int hand, Vector2Int? tip, int fr, float q, float dt)
        {
            var p = .5f + .5f * Mathf.Sign(k - .5f) * Mathf.Pow(Mathf.Abs(2 * k - 1), 1.7f);
            Vector2 s0 = new(s.Land.x - 6, s.Land.y - 2), s1 = new(200, 20), s2 = new(hand.x - 6, hand.y - 6);
            var at = (1 - p) * (1 - p) * s0 + 2 * (1 - p) * p * s1 + p * p * s2;
            (swing ??= new Swing()).Step(at, dt, .6f);
            if (tip is { } t) screen.Line(t.x, t.y, Pix.Round(at.x), Pix.Round(at.y), LineColour);
            var (src, w, h, left) = Sprite(s, fr);
            var th = swing.Angle;
            var ang = left ? Mathf.Atan2(Mathf.Cos(th), Mathf.Sin(th)) : Mathf.Atan2(-Mathf.Cos(th), -Mathf.Sin(th));
            var pivot = new Vector2(left ? 0 : w - 1, h / 2f);
            float Curl(float u) => swing.Curl((left ? u : w - u) / w);
            screen.Turned(src, w, h, at, pivot, ang, Curl);
            var tail = Turn(at, pivot, ang, new Vector2(left ? w - 1 : 0, h / 2f + Curl(left ? w - 1 : 0)));
            for (var i = 0; i < 4; i++)
            {
                var ph = (q * 1.5f + i / 4f) % 1;
                screen.Fill(Pix.Round(tail.x) + i % 2, Pix.Round(tail.y) + 2 + Pix.Round(ph * 34), 1, 2, Foam);
            }
            if (k > .25f && k < .8f)
            {
                var (x, y) = (Pix.Round(Mathf.Min(at.x, tail.x)), Pix.Round(Mathf.Min(at.y, tail.y)));
                var spots = new[] { (x - 6, y + 3), (x + w / 2 + 4, y + 6), (x + 8, y - 6), (x + 4, y + w + 3) };
                for (var i = 0; i < spots.Length; i++) Spark(spots[i].Item1, spots[i].Item2, new[] { 1, 2, 3, 2 }[((int)(q * 8) + i) % 4]);
            }
        }

        // Dust where Satria's feet are dragged toward the sea, and while he strains, effort ticks and sweat flicked off.
        void Bits(Shot s, float t, float dt)
        {
            var x = CourierX + Pix.Round(s.CourierStep);
            if ((s.CourierStep - lastStep) / Mathf.Max(dt, 1e-3f) > 10 && Mathf.Floor(t * 14) != lastDust)
            {
                lastDust = Mathf.Floor(t * 14);
                for (var i = 0; i < 2; i++)
                    bits.Add((new Vector2(x - 2 + (Pix.Hash(t + i) - .5f) * 4, Feet - 1 - Pix.Hash(t * 2 + i) * 2), new Vector2(-10 - Pix.Hash(t * 3 + i) * 25, -6 - Pix.Hash(t * 5 + i) * 10), 0, .4f, false));
            }
            lastStep = s.CourierStep;
            if (s.Strain)
            {
                if ((int)(t * 10) % 3 != 0)
                {
                    var (hx, hy) = (x + 10, Feet - 33);
                    screen.Fill(hx, hy - 2, 1, 2, Ink);
                    screen.Fill(hx + 2, hy + 1, 2, 1, Ink);
                    screen.Put(hx + 1, hy - 4, Ink);
                }
                if (Mathf.Floor(t * 3) != lastSweat)
                {
                    lastSweat = Mathf.Floor(t * 3);
                    bits.Add((new Vector2(x + 2, Feet - 32), new Vector2(-20 - Pix.Hash(t) * 30, -60), 0, 2, true));
                }
            }
            for (var i = bits.Count - 1; i >= 0; i--)
            {
                var (p, v, age, life, sweat) = bits[i];
                age += dt;
                if (sweat) v.y += 300 * dt;
                else v.x *= .92f;
                p += v * dt;
                if (age > life || sweat && p.y > Feet)
                {
                    bits.RemoveAt(i);
                    continue;
                }
                bits[i] = (p, v, age, life, sweat);
                if (sweat) screen.Put(Pix.Round(p.x), Pix.Round(p.y), Spray);
                else screen.FillMix(Pix.Round(p.x), Pix.Round(p.y), age < .15f ? 2 : 1, 1, Dust, 1 - age / life);
            }
        }

        // where a sprite point lands once the sprite is turned about its pivot to `at`
        static Vector2 Turn(Vector2 at, Vector2 pivot, float angle, Vector2 point)
        {
            var d = point - pivot;
            var (c, s) = (Mathf.Cos(angle), Mathf.Sin(angle));
            return at + new Vector2(d.x * c - d.y * s, d.x * s + d.y * c);
        }

        static float Sq(float v) => v * v;

        // The fish lowered, dropped, and gone with a flick of its tail, a heart rising where it went in.
        void Release(Shot s, FishLight L, float tau, int fr)
        {
            var (tex, r) = FishPixels(s, fr);
            if (tau >= .55f && tau < .85f)
            {
                var k = (tau - .55f) / .3f;
                Blit(screen, tex, r, CourierX + 12, Pix.Round(Mathf.Lerp(Feet - 30, Entry.y - 6, k * k)), 1);
            }
            if (tau > .85f && tau < 2.1f)
            {
                var k = (tau - .85f) / 1.25f;
                Blit(screen, tex, r, Pix.Round(Entry.x + k * 90), Entry.y + 2, 0, L.Lo, true, .45f);
            }
            if (tau > .95f && tau < 2.2f) Mark("heart", Entry.x + 2, Pix.Round(Entry.y - 8 - (tau - .95f) * 14));
        }

        // ---- on the water
        void Ring(int cx, int cy, int rx, Color32 c) => screen.FlatRing(cx, cy, rx, Mathf.Max(1, Pix.Round(rx * .28f)), c);

        void Crown(Vector2Int at, float age, int n, float power)
        {
            if (age <= 0) return;
            for (var i = 0; i < n; i++)
            {
                var vx = (i - (n - 1) / 2f) * 10 * power;
                var vy = (30 + i % 3 * 10) * power;
                var y = at.y - vy * age + 80 * age * age;
                if (y <= at.y) screen.Fill(Mathf.FloorToInt(at.x + vx * age), Mathf.FloorToInt(y), 1, i % 3 != 0 ? 2 : 1, i % 2 == 1 ? Foam : Spray);
            }
            for (var k = 0; k < 3; k++)
            {
                var a = age - k * .12f;
                if (a > 0 && a < 1) Ring(at.x, at.y, 2 + Pix.Round(a * 14 * power), a < .45f ? Foam : Ripple);
            }
        }

        // the sea's own light at night, stirred up by anything breaking the water
        void Plankton(FishLight L, int cx, int cy, float age, int n, int seed, float spread)
        {
            if (!L.Glow || age < 0 || age > 2.2f) return;
            for (var i = 0; i < n; i++)
            {
                if (age > 1 + Pix.Hash(i + seed) * 1.2f) continue;
                int gx = Pix.Round(cx + (Pix.Hash(i * 7 + seed) - .5f) * spread), gy = Pix.Round(cy + (Pix.Hash(i * 3 + seed) - .5f) * spread * .22f);
                var on = Mathf.FloorToInt(age * 9 + i) % 4;
                screen.Put(gx, gy, on != 0 ? Glow : GlowPale);
                if (on != 1) continue;
                screen.Put(gx - 1, gy, GlowEdge);
                screen.Put(gx + 1, gy, GlowEdge);
            }
        }

        // rings spreading and fading, and the glow some leave at night
        void Marks(FishLight L)
        {
            for (var i = rings.Count - 1; i >= 0; i--)
            {
                var (at, start, r) = rings[i];
                var k = (clock - start) / .9f;
                if (k > 1) rings.RemoveAt(i);
                else if (k >= 0) Ring(at.x, at.y, 1 + Pix.Round(k * r), k < .5f ? Foam : Ripple);
            }
            for (var i = glows.Count - 1; i >= 0; i--)
            {
                var (at, start, n) = glows[i];
                var age = clock - start;
                if (age > 2) glows.RemoveAt(i);
                else Plankton(L, at.x, at.y, age, n, at.x, 10);
            }
        }

        // water striders skating in spurts, a ring where each kicks off
        static readonly (int x, int y)[] StriderFeet = { (-4, -1), (4, -1), (-3, 1), (3, 1) };

        void Striders(FishLight L, float dt)
        {
            for (var i = 0; i < striders.Length; i++)
            {
                var (x, vx, next, y) = striders[i];
                if (clock > next)
                {
                    vx = (Pix.Hash(next * 13) > .5f ? 1 : -1) * (26 + Pix.Hash(next * 7) * 22);
                    next = clock + .9f + Pix.Hash(next * 3) * 1.6f;
                    rings.Add((new Vector2Int(Pix.Round(x), y), clock, 7));
                    if (L.Glow) glows.Add((new Vector2Int(Pix.Round(x), y), clock, 5));
                }
                x += vx * dt;
                vx *= Mathf.Pow(.06f, dt);
                if (x < 10 || x > W - 10) (x, vx) = (Mathf.Clamp(x, 10, W - 10), -vx);
                striders[i] = (x, vx, next, y);
                var (sx, b) = (Pix.Round(x), Mathf.Abs(vx) > 6 ? .25f : 0);
                foreach (var (fx, fy) in StriderFeet) screen.Put(sx + Pix.Round(fx * (1 + b)), y + fy, Foam); // the dimples where its feet press the water
                screen.Fill(sx - 1, y, 3, 1, Ink);
                screen.Put(sx + 2, y, StriderBack);
                screen.Line(sx - 1, y, sx - 4, y - 1, Ink);
                screen.Line(sx + 1, y, sx + 4, y - 1, Ink);
                screen.Line(sx, y, sx - 3, y + 1, Ink);
                screen.Line(sx + 1, y, sx + 3, y + 1, Ink);
            }
        }

        // a dragonfly darting about the jetty, hovering between darts
        void Dragonfly(float t, float dt)
        {
            if (t > flyNext)
            {
                flyTo = new Vector2(70 + Pix.Hash(t * 3.1) * 110, 88 + Pix.Hash(t * 5.3) * 22);
                flyNext = t + 1.4f + Pix.Hash(t) * 2;
            }
            var dir = flyTo.x >= fly.x ? 1 : -1;
            fly += (flyTo - fly) * Mathf.Min(1, dt * 6);
            int x = Pix.Round(fly.x + Mathf.Sin(t * 9) * .6f), y = Pix.Round(fly.y + Mathf.Sin(t * 7)), w = Mathf.FloorToInt(t * 30) % 2;
            for (var i = 0; i < 7; i++) screen.Put(x - dir * i, y, Dragon[i < 2 ? 0 : i % 2 == 1 ? 1 : 2]);
            screen.Put(x + dir, y, Dragon[3]);
            var wing = new Color32(230, 251, 255, 255);
            screen.Mix(x - dir * 2, y - 1 - w, wing, .8f);
            screen.Mix(x - dir * 3, y - 2 - w, wing, .8f);
            screen.Mix(x - dir * 3, y - 1 + w, wing, .8f);
            screen.Mix(x - dir * 4, y - 2 + w, wing, .8f);
        }

        // each drop falls to its own spot on the water and leaves a ring there
        static float LandAt(float n) => Horizon + 6 + Mathf.Floor(Pix.Hash(n) * (H - Horizon - 8));

        void Rain(float dt, int n, int streak)
        {
            for (var i = 0; i < n; i++)
            {
                var (x, y, v, land) = drops[i];
                y += v * dt;
                x -= v * .25f * dt;
                if (y >= land)
                {
                    if (x > 0 && x < W) rings.Add((new Vector2Int(Pix.Round(x), (int)land), clock, 2 + Mathf.Floor(Pix.Hash(v + clock) * 3) + Pix.Round((land - Horizon) / 40)));
                    (y, x, land) = (-4 - Pix.Hash(clock + v) * 30, Pix.Hash(clock * 7 + v) * (W + 50), LandAt(clock * 13 + v));
                }
                drops[i] = (x, y, v, land);
                screen.Put(Pix.Round(x), Pix.Round(y), Drop);
                screen.Fill(Pix.Round(x + 1), Pix.Round(y - streak), 1, streak, DropStreak);
            }
        }

        // Satria's face in its comic burst, the tail's tip on his cap: it pops in and shrinks out, startled with a shake and
        // two "!", glad or amazed with a bob, as the mock draws it.
        void Panel(Shot s)
        {
            var (age, left) = (s.PanelAge, s.PanelLife - s.PanelAge);
            var k = age < .05f ? .5f : age < .1f ? 1.15f : left < .06f ? .55f : left < .12f ? .85f : 1;
            var startled = s.Panel == "kaget";
            var shake = startled && age < .4f ? ((int)(age * 16) % 2 == 1 ? 1 : -1) : 0;
            var bob = s.Panel is "senang" or "takjub" ? new[] { 0, -1, 0, 1 }[(int)(age * 6) % 4] : 0;
            const int Tip = 86, TailX = 52, TailY = 72;
            var tex = Art.Texture("fish/panel_" + s.Panel);
            var (w, h) = (Pix.Round(tex.width * k), Pix.Round(tex.height * k));
            Blit(screen, tex, new RectInt(Pix.Round(CourierX - TailX * k) + shake, Pix.Round(Tip - TailY * k) + bob, w, h));
            if (startled && k == 1)
            {
                Mark("excl", CourierX + 30, Tip - 66 + new[] { 0, -3, -1, 0 }[Mathf.Min(3, (int)(age * 12))]);
                Mark("excl", CourierX + 39, Tip - 60 + new[] { 0, -2, -1, 0 }[Mathf.Min(3, (int)(age * 10))]);
            }
        }

        // A texture stretched to fill a rectangle, nearest pixel: the comic panel as it pops.
        void Blit(Pixmap to, Texture2D tex, RectInt dest)
        {
            var src = Pixels(tex);
            for (var oy = 0; oy < dest.height; oy++)
                for (var ox = 0; ox < dest.width; ox++)
                {
                    var (sx, sy) = (ox * tex.width / dest.width, oy * tex.height / dest.height);
                    var c = src[(tex.height - 1 - sy) * tex.width + sx];
                    if (c.a == 255) to.Put(dest.x + ox, dest.y + oy, c);
                    else if (c.a > 0) to.Mix(dest.x + ox, dest.y + oy, c, c.a / 255f);
                }
        }

        // The catch bar on the right, as the mock draws it: a cream frame, a column of water with the zone and the fish in
        // it, the meter beside it, and the float on top; it slides in from the right.
        void Bar(Shot s, string floatId, float t)
        {
            var b = s.Bar;
            const int W0 = 21, H0 = 76, ColH = ReelBar.Column;
            var x = 238 + Pix.Round((1 - s.BarIn) * 40);
            const int y = 22;
            var (cx, cy, mx) = (x + 3, y + 4, x + 15);
            screen.FillMix(x + 2, y + 2, W0, H0, Ink, .3f);
            screen.Fill(x, y + 1, W0, H0 - 2, Ink);
            screen.Fill(x + 1, y, W0 - 2, H0, Ink);
            screen.Fill(x + 1, y + 1, W0 - 2, H0 - 2, BarFace);
            screen.Fill(x + 2, y + 1, W0 - 4, 1, BarLight);
            screen.Fill(x + 1, y + H0 - 3, W0 - 2, 1, BarFoot);
            // the column of water, light at the top and deep at the bottom, bubbles rising
            screen.Fill(cx - 1, cy - 1, 12, ColH + 2, Ink);
            for (var i = 0; i < ColH; i++) screen.Fill(cx, cy + i, 10, 1, Bands[Mathf.Min(5, i * 6 / ColH)]);
            for (var i = 0; i < 3; i++)
            {
                var ph = (t * (.35f + i * .07f) + i * .27f) % 1;
                screen.Put(cx + 2 + i * 3, Pix.Round(cy + ColH - 2 - ph * (ColH - 4)), Bubble);
            }
            // the zone
            var (zh, zy) = (b.Zone, Pix.Round(cy + ColH - b.ZoneY - b.Zone));
            screen.FillMix(cx, zy, 10, zh, b.InZone ? ZoneIn : ZoneOut, .82f);
            screen.Fill(cx, zy, 10, 1, ZoneEdge);
            screen.Fill(cx, zy + zh - 1, 10, 1, ZoneEdge);
            screen.Fill(cx, zy + 1, 1, zh - 2, ZoneLight);
            if (b.InZone)
                for (var i = 0; i < 3; i++)
                    if ((int)(t * 10 + i * 3) % 4 == 0) screen.Put(cx + 2 + i * 3, zy + 2 + (i * 7 + (int)(t * 10)) % (zh - 4), BarLight);
            // the fish, wriggling, facing the way it swims; a mythic is a great dark shape, and warns of a lunge by
            // flashing the end it is about to throw itself at
            var colours = IconColours[b.Kind == ReelKind.Star ? 1 : 0];
            var (fx, fy) = (cx + (int)(t * 8) % 2, Pix.Round(cy + ColH - b.FishY - b.FishHeight));
            if (b.Mythical)
            {
                if (b.Warn && (int)(t * 8) % 2 == 0) screen.Fill(cx, b.LungeTo < ColH / 2f ? cy + ColH - 3 : cy, 10, 3, Pull);
                KingIcon(b, cx + (int)(t * 8) % 2 - 1, fy);
            }
            else
                for (var r = 0; r < Icon.Length; r++)
                    for (var i = 0; i < Icon[r].Length; i++)
                    {
                        var ch = Icon[r][b.Facing > 0 ? i : Icon[r].Length - 1 - i];
                        if (ch != '.') screen.Put(fx + i, fy + r, ch switch { 'I' => Ink, 'b' => colours[0], 'l' => colours[1], _ => White });
                    }
            // the meter, red to gold to green
            screen.Fill(mx - 1, cy - 1, 5, ColH + 2, Ink);
            screen.Fill(mx, cy, 3, ColH, MeterBack);
            var fh = Pix.Round(b.Meter * ColH);
            screen.Fill(mx, cy + ColH - fh, 3, fh, Meter[b.Meter < .33f ? 0 : b.Meter < .66f ? 1 : 2]);
            if (fh > 1) screen.Fill(mx, cy + ColH - fh, 3, 1, BarLight);
            Float(floatId, x + 10, y - 1);
        }

        // Raja Muara's silhouette in the bar's column, as the mock's: a great dark shape filling most of its width, its
        // head (and its gold eye) the way he swims
        void KingIcon(ReelBar b, int x, int y)
        {
            var h = b.FishHeight;
            for (var j = 0; j < h; j++)
            {
                var w = Pix.Round(4 * Mathf.Sin(Mathf.Min(1, j / (h * .8f)) * Mathf.PI) + (j > h * .8f ? 2 : 0));
                if (w > 0) screen.Fill(x + 5 - (w >> 1), y + (b.Facing > 0 ? j : h - 1 - j), w + 1, 1, KingShade);
            }
            screen.Put(x + 5, y + (b.Facing > 0 ? 3 : h - 4), KingEye);
        }

        // Raja Muara passing deep under the jetty as a friend, as mock B's friend(): his shadow in the night's blue, faint,
        // right to left, and the glowing spots along his flank twinkling
        void Friend(float k, float t)
        {
            var (src, w, h) = KingFrame((int)(t * 2.5f) % 4 + 12);
            int x0 = Pix.Round(Mathf.Lerp(340, 60, k)), top = FriendY - 30;
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                    if (src[y * w + x].a > 0) screen.Mix(x0 + x, top + y, FriendShade, .28f);
            for (var i = 0; i < 12; i++)
                screen.Put(x0 + 20 + i * 6, FriendY - 1 + i % 2, ((int)(t * 4) + i) % 3 != 0 ? FriendGlow : FriendGlowPale);
        }

        // frame f of his strip (fish/raja_muara), top row first
        (Color32[] src, int w, int h) KingFrame(int frame)
        {
            var art = Art.Json("fish/raja_muara");
            int w = (int)art["w"], h = (int)art["h"];
            if (!kingFrames.TryGetValue(frame, out var src))
            {
                var tex = Art.Texture("fish/raja_muara");
                var all = Pixels(tex);
                kingFrames[frame] = src = new Color32[w * h];
                for (var y = 0; y < h; y++)
                    for (var x = 0; x < w; x++) src[y * w + x] = all[(h - 1 - y) * tex.width + frame * w + x];
            }
            return (src, w, h);
        }

        // Raja Muara beside the jetty's end, as the mock's drawKing: where he is under the water he takes the sea's
        // colour, dithered over two rows; foam where his back breaks the surface; the sea's own light round him while he is up.
        void King(Shot s, FishLight L, Vector2Int at, float t)
        {
            var art = Art.Json("fish/raja_muara");
            var tip = new Vector2Int((int)art["mouth"][0], (int)art["mouth"][1]);
            var (src, w, h) = KingFrame((int)(t * 2.5f) % 4 + 4 * s.KingEye + (s.KingHook ? 0 : 12));
            int gx = KingMouthX - tip.x + at.x, gy = at.y - 14;
            mouth = new Vector2Int(gx + tip.x, gy + tip.y);
            var water = L.Sea[3];
            for (var y = 0; y < h; y++)
            {
                var under = gy + y > Water;
                var mix = (y + gy) % 2 == 1 ? .86f : .76f;
                for (var x = 0; x < w; x++)
                {
                    var c = src[y * w + x];
                    if (c.a == 0) continue;
                    screen.Put(gx + x, gy + y, under ? Color32.Lerp(c, water, mix) : c);
                }
            }
            if (gy >= Water) return; // all under: nothing breaks the surface
            var q8 = (int)(t * 8);
            for (var x = 0; x < w; x++)
            {
                var hit = false;
                for (var y = Water - gy - 1; y <= Water - gy + 1; y++)
                    if (y >= 0 && y < h && src[y * w + x].a > 0) hit = true;
                if (hit) screen.Put(gx + x, Water + 1 + ((x + q8) % 5 == 0 ? -1 : 0), (x + q8) % 4 != 0 ? GlowPale : Catch);
            }
            for (var i = 0; i < 16; i++)
            {
                var life = (t * .7f + Pix.Hash(i)) % 1;
                if (life < .8f) screen.Put(gx + (int)(Pix.Hash(i * 3) * 100), Water + 3 + (int)(Pix.Hash(i * 7) * 14) - Pix.Round(life * 3), (q8 + i) % 3 != 0 ? GlowPale : Glow);
            }
            if (s.KingShine) Spark(mouth.x + 1, mouth.y + 1, new[] { 1, 2, 3, 2 }[(int)(t * 10) % 4]);
        }

        // Father's brass hook leaving Raja Muara's lip on an arc into Satria's hand, and held up there, glinting.
        void Hook(Shot s, Vector2Int hand, float t)
        {
            if (s.HookFly is { } k)
            {
                var at = new Vector2Int(Pix.Round(Mathf.Lerp(mouth.x, hand.x, k)), Pix.Round(Mathf.Lerp(mouth.y, hand.y, k) - Mathf.Sin(k * Mathf.PI) * 26));
                Mark("hook_small", at.x, at.y);
                Spark(at.x + 3, at.y - 2, new[] { 1, 2, 1, 0 }[(int)(t * 10) % 4]);
            }
            if (s.HookHeld)
            {
                Mark("hook_small", hand.x, hand.y - 4);
                Spark(hand.x + 4, hand.y - 6, new[] { 0, 1, 2, 1 }[(int)(t * 8) % 4]);
            }
        }

        // A soft bloom: the brightest pixels at a quarter size, softened, and laid back over the scene as light.
        void Bloom(FishLight L)
        {
            const int Q = 4, BW = W / Q, BH = H / Q;
            var cut = L.Glow ? 190f : 242f; // at night the lamps and the moon bloom; by day only the sun
            for (var by = 0; by < BH; by++)
                for (var bx = 0; bx < BW; bx++)
                {
                    var sum = Vector3.zero;
                    for (var j = 0; j < Q; j++)
                        for (var i = 0; i < Q; i++)
                        {
                            var p = screen.P[(by * Q + j) * W + bx * Q + i];
                            if (p.r * .3f + p.g * .59f + p.b * .11f >= cut) sum += new Vector3(p.r, p.g, p.b);
                        }
                    bloom[by * BW + bx] = sum / (Q * Q * 255f);
                }
            BlurQuarter();
            var strength = L.Glow ? .5f : .3f;
            for (var y = 0; y < H; y++)
            {
                for (var x = 0; x < W; x++)
                {
                    var b = Quarter(x, y) * strength;
                    if (b.x + b.y + b.z < .004f) continue;
                    var i = y * W + x;
                    var p = screen.P[i];
                    screen.P[i] = new Color32((byte)(255 - (255 - p.r) * (1 - b.x)), (byte)(255 - (255 - p.g) * (1 - b.y)), (byte)(255 - (255 - p.b) * (1 - b.z)), 255); // screen blending
                }
            }
        }

        // the quarter-size buffer blurred a little across, then down
        void BlurQuarter()
        {
            const int BW = W / 4, BH = H / 4;
            for (var by = 0; by < BH; by++)
                for (var bx = 0; bx < BW; bx++)
                    bloomBlur[by * BW + bx] = (bloom[by * BW + Mathf.Max(0, bx - 1)] + 2 * bloom[by * BW + bx] + bloom[by * BW + Mathf.Min(BW - 1, bx + 1)]) / 4;
            for (var by = 0; by < BH; by++)
                for (var bx = 0; bx < BW; bx++)
                    bloom[by * BW + bx] = (bloomBlur[Mathf.Max(0, by - 1) * BW + bx] + 2 * bloomBlur[by * BW + bx] + bloomBlur[Mathf.Min(BH - 1, by + 1) * BW + bx]) / 4;
        }

        // the quarter-size buffer at a screen pixel, bilinear
        Vector3 Quarter(int x, int y)
        {
            const int Q = 4, BW = W / Q, BH = H / Q;
            var fy = Mathf.Clamp((y + .5f) / Q - .5f, 0, BH - 1);
            int y0 = (int)fy, y1 = Mathf.Min(BH - 1, y0 + 1);
            var fx = Mathf.Clamp((x + .5f) / Q - .5f, 0, BW - 1);
            int x0 = (int)fx, x1 = Mathf.Min(BW - 1, x0 + 1);
            float kx = fx - x0, ky = fy - y0;
            return Vector3.Lerp(Vector3.Lerp(bloom[y0 * BW + x0], bloom[y0 * BW + x1], kx), Vector3.Lerp(bloom[y1 * BW + x0], bloom[y1 * BW + x1], kx), ky);
        }

        // The AFK film's look, as the round 2 mock grades it: a little more contrast and colour, and a soft glow of the
        // whole frame screened over it. Only inside the film (ART.md's exception for it in GAME-CONTEXT.md). Plain
        // floats and tables, as this runs on every pixel of every frame of the film.
        void Grade(float film)
        {
            if (film <= 0) return;
            const int Q = 4, BW = W / Q, BH = H / Q;
            for (var by = 0; by < BH; by++) // the glow: the whole frame, averaged and blurred
                for (var bx = 0; bx < BW; bx++)
                {
                    int r = 0, g = 0, b = 0;
                    for (var j = 0; j < Q; j++)
                        for (var i = 0; i < Q; i++)
                        {
                            var p = screen.P[(by * Q + j) * W + bx * Q + i];
                            (r, g, b) = (r + p.r, g + p.g, b + p.b);
                        }
                    bloom[by * BW + bx] = new Vector3(r, g, b) / (Q * Q * 255f);
                }
            BlurQuarter();
            float glow = .22f * film, saturate = 1 + .12f * film;
            for (var i = 0; i < bloom.Length; i++)
            {
                var v = bloom[i] * 1.1f;
                (glowR[i], glowG[i], glowB[i]) = (Mathf.Min(v.x, 1) * glow, Mathf.Min(v.y, 1) * glow, Mathf.Min(v.z, 1) * glow);
            }
            if (film != contrastFor)
            {
                contrastFor = film;
                for (var i = 0; i < 256; i++) contrast[i] = (i / 255f - .5f) * (1 + .08f * film) + .5f;
            }
            for (var y = 0; y < H; y++)
            {
                var fy = Mathf.Clamp((y + .5f) / Q - .5f, 0, BH - 1);
                int r0 = (int)fy * BW, r1 = Mathf.Min(BH - 1, (int)fy + 1) * BW;
                float ky = fy - (int)fy, jy = 1 - ky;
                for (var bx = 0; bx < BW; bx++) // the glow's row, between its two quarter rows
                    (rowR[bx], rowG[bx], rowB[bx]) = (glowR[r0 + bx] * jy + glowR[r1 + bx] * ky, glowG[r0 + bx] * jy + glowG[r1 + bx] * ky, glowB[r0 + bx] * jy + glowB[r1 + bx] * ky);
                for (var x = 0; x < W; x++)
                {
                    int x0 = QuarterX0[x], x1 = QuarterX1[x];
                    float kx = QuarterKx[x], jx = 1 - kx;
                    float gr = rowR[x0] * jx + rowR[x1] * kx, gg = rowG[x0] * jx + rowG[x1] * kx, gb = rowB[x0] * jx + rowB[x1] * kx;
                    var at = y * W + x;
                    var p = screen.P[at];
                    float r = contrast[p.r], g = contrast[p.g], b = contrast[p.b];
                    var l = .2126f * r + .7152f * g + .0722f * b;
                    r = l + (r - l) * saturate;
                    g = l + (g - l) * saturate;
                    b = l + (b - l) * saturate;
                    r = r < 0 ? 0 : r > 1 ? 1 : r;
                    g = g < 0 ? 0 : g > 1 ? 1 : g;
                    b = b < 0 ? 0 : b > 1 ? 1 : b;
                    screen.P[at] = new Color32((byte)((r + gr * (1 - r)) * 255 + .5f), (byte)((g + gg * (1 - g)) * 255 + .5f), (byte)((b + gb * (1 - b)) * 255 + .5f), 255);
                }
            }
        }

        // Soft: the finished frame through a box blur of radius r, across then down, with running sums
        void Blur(int r)
        {
            var src = screen.P;
            var n = 2 * r + 1;
            var inv = (1 << 16) / n + 1; // divides a sum by n, as a multiply and a shift
            for (var y = 0; y < H; y++)
            {
                int sr = 0, sg = 0, sb = 0, row = y * W;
                for (var k = -r; k <= r; k++)
                {
                    var p = src[row + (k < 0 ? 0 : k)];
                    (sr, sg, sb) = (sr + p.r, sg + p.g, sb + p.b);
                }
                for (var x = 0; x < W; x++)
                {
                    softAcross[row + x] = new Color32((byte)(sr * inv >> 16), (byte)(sg * inv >> 16), (byte)(sb * inv >> 16), 255);
                    int ai = x + r + 1, di = x - r;
                    Color32 add = src[row + (ai < W ? ai : W - 1)], drop = src[row + (di > 0 ? di : 0)];
                    (sr, sg, sb) = (sr + add.r - drop.r, sg + add.g - drop.g, sb + add.b - drop.b);
                }
            }
            for (var x = 0; x < W; x++)
            {
                int sr = 0, sg = 0, sb = 0;
                for (var k = -r; k <= r; k++)
                {
                    var p = softAcross[(k < 0 ? 0 : k) * W + x];
                    (sr, sg, sb) = (sr + p.r, sg + p.g, sb + p.b);
                }
                for (var y = 0; y < H; y++)
                {
                    blurred[y * W + x] = new Color32((byte)(sr * inv >> 16), (byte)(sg * inv >> 16), (byte)(sb * inv >> 16), 255);
                    int ai = y + r + 1, di = y - r;
                    Color32 add = softAcross[(ai < H ? ai : H - 1) * W + x], drop = softAcross[(di > 0 ? di : 0) * W + x];
                    (sr, sg, sb) = (sr + add.r - drop.r, sg + add.g - drop.g, sb + add.b - drop.b);
                }
            }
            Soft.SetPixels32(blurred);
            Soft.Apply(false);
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

        // A float stands on (x, y): its middle column over x, its foot one row under the water line, whatever its size.
        void Float(string id, int x, int y)
        {
            var tex = Art.Texture("fish/float_" + id);
            Blit(screen, tex, x - tex.width / 2, FloatTop(id, y));
        }
        static int FloatTop(string id, int y) => y + 2 - Art.Texture("fish/float_" + id).height;

        void Blit(Pixmap to, Texture2D tex, int x, int y) => Blit(to, tex, new RectInt(0, 0, tex.width, tex.height), x, y);

        /// <summary>
        /// Copies <paramref name="r"/> (Unity's rect, bottom-up) of a texture with its top-left at (x, y), turned a
        /// quarter clockwise <paramref name="rot"/> times. A mono copy paints every pixel but the outline in one colour.
        /// </summary>
        void Blit(Pixmap to, Texture2D tex, RectInt r, int x, int y, int rot = 0, Color32? mono = null, bool flip = false, float cover = 1)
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
                    var a = c.a / 255f * cover;
                    if (a >= 1) to.Put(x + ox, y + oy, c);
                    else to.Mix(x + ox, y + oy, c, a);
                }
        }

        static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b;

        static Color32 Hex(string hex) => Art.Color(hex);
    }
}
