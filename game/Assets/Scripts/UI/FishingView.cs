using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Shop
{
    /// <summary>
    /// Fishing at the end of Arlo's jetty, on a screen of its own (<see cref="FishingScene"/>), which a wave of foam
    /// sweeps in over the jetty on the first throw (wound up there, see Main.GoFishing) and back off it on leaving: cast
    /// with Space or a click (held longer, farther), wait for the float to go under, answer the bite, and reel the fish in on the catch
    /// bar (<see cref="ReelBar"/>): hold to raise the zone, let go to let it sink, and keep the fish in it. The catch goes
    /// into <see cref="Catches"/> at once; a new or ★ fish is held up with a tag, any other rises as a line, and then
    /// it goes back to the sea by itself (Space sooner, or K keeps one).
    /// Left alone for 30 s, Satria dozes and the rod lands commons by itself. Nothing here moves the story or costs
    /// anything; Esc leaves while no fish is on the line. In the post-game, once a day, Arlo tells a memory of Daniel
    /// as the float lands (<see cref="RajaMuara"/>). While open it takes the keys and reads them itself, but for a talk
    /// box over it, which takes its own.
    /// </summary>
    public sealed class FishingView : MonoBehaviour
    {
        public enum Beat { Ready, Casting, Flying, Telling, Waiting, Bite, Landing, Fighting, Card, Releasing, Stowing, Rising, Diving }

        // Raja Muara: the held breath before his bite, its window, his rise to the gaze and the hook given back (from the
        // reel's end), and his dive when he gets away. KingDeep: his sprite's top row while he fights far under.
        const float KingBreath = 3, KingBite = 3, KingMet = 9, KingDive = 2.5f;
        const int KingDeep = 168, KingRisen = 114, HaulX = 158;
        // Si Gigi Batu: his fin's pass before the held breath, the breath, his bite's window, the coil and the met sequence
        // to its card (from the reel's end), his dive when he gets away; the calm coming in over the storm, and going back.
        const float GigiFin = 6, GigiBreath = 3, GigiBite = 3, GigiMet = GigiBeats.Coil + GigiBeats.Card, GigiDive = 2.5f, CalmIn = .5f, CalmBack = 2;

        // Seconds. Under Main.Auto the waits that do not wait on the player go 100 times faster.
        const float IdleSeconds = 30, ThrowSeconds = .3f, FlySeconds = .6f, SitSeconds = .45f, LongWait = 10, LiftSeconds = 1.5f;
        const float TagSeconds = 3, RiseSeconds = 1.2f, ReleaseSeconds = 2.2f, TalkGap = 40, TalkSeconds = 5, AfkAnswer = .3f;
        // The player's own time: the bite's answer, the cast's wind-up and the fight on the bar (and its slide in and out).
        const float BiteSeconds = 1.5f, BarSlide = .25f;
        static readonly Vector2 WaitRange = new(4, 14), UnderWait = new(8, 14);
        /// <summary>Where the float lands for each of the 3 cast steps.</summary>
        /// <summary>The rod and its smear in each third of the throw.</summary>
        static readonly float[] ThrowRod = { -1.9f, -.9f, -.35f };
        static readonly float[][] ThrowSmear = { new[] { -2.4f }, new[] { -2.2f, -1.6f }, new[] { -1.6f, -.9f } };
        static readonly Vector2Int[] Lands = { new(238, 151), new(262, 147), new(286, 144) };
        /// <summary>How long the wave of foam takes to cross the screen, and Satria to lift the rod onto his shoulder to leave.</summary>
        const float WaveSeconds = .26f, StowSeconds = .17f;
        /// <summary>The most of a frame the wave moves by, so a hitch slows it rather than skipping it.</summary>
        const float WaveFrame = 1 / 30f;
        /// <summary>The rod's angle at rest in his hand (radians, y down), on the jetty as here.</summary>
        public const float RestRod = -1.15f;
        const float BubbleWidth = 250, Margin = 8, TypeSpeed = 32, GiftBox = 30;
        const string Speaker = "<color=#2f6fae>Arlo:</color> ";
        internal static readonly Dictionary<FishSize, string> SizeWords = new() { [FishSize.Kecil] = "Small", [FishSize.Sedang] = "Medium", [FishSize.Besar] = "Large", [FishSize.Jumbo] = "Jumbo" };
        static readonly Dictionary<Morph, string> MorphWords = new() { [Morph.Albino] = "Albino", [Morph.Emas] = "Golden", [Morph.Bayang] = "Shadow" };

        /// <summary>For tests: the next fish to bite, whatever the table says; it clears as it bites.</summary>
        public static string NextBite;

        /// <summary>For tests: the seed of the fish's dice, so a fight goes the same way every run; null rolls them fresh.</summary>
        public static int? Seed;

        /// <summary>Arlo's line for a moment at the jetty (<see cref="JettyTalk"/>); null (or a null line) and he says nothing.</summary>
        public Func<JettyMoment, string> Talk;

        public Beat State { get; private set; }
        public bool Open => gameObject.activeSelf;
        /// <summary>A fish is on the line: Esc waits for it.</summary>
        public bool Hooked => State is Beat.Bite or Beat.Landing or Beat.Fighting;
        /// <summary>The catch bar while a fish fights on it, else null.</summary>
        public ReelBar Bar { get; private set; }
        /// <summary>Satria's face in a comic panel: "kaget", "senang", "takjub" or "kecewa", else null.</summary>
        public string Panel { get; private set; }
        /// <summary>Left alone long enough, Satria has nodded off and the rod fishes by itself.</summary>
        public bool Dozing => dozing;
        /// <summary>The AFK film's director (for tests); a new one each time the view opens.</summary>
        public FishingFilm Film => film;
        /// <summary>The light the view is drawn in this frame.</summary>
        public FishLight Light => light;
        /// <summary>Seconds into the underwater sequence of a dozing cast (<see cref="Underwater"/>), or null on the surface.</summary>
        public float? Below { get; private set; }
        /// <summary>The title of the card something given comes with (Father's rod), while it shows; else null.</summary>
        public string Gift { get; private set; }
        /// <summary>The fish on its way to the bait or on the line (for tests).</summary>
        public string Biting => shot.Fish;
        /// <summary>Raja Muara is the fish now, from the wait he rises in till he is gone again.</summary>
        public bool King => king;
        /// <summary>The held breath before he bites: the sea stands still and the music hushes.</summary>
        public bool Breath => breath;
        /// <summary>Si Gigi Batu is the fish now, from the wait he rises in till he is met or gone again.</summary>
        public bool Gigi => gigi;
        /// <summary>A later mythic is the fish now (<see cref="Myths"/>), from the wait he comes in till he is met or gone
        /// again; else null.</summary>
        public Myth Myth => myth;
        /// <summary>The calm his held breath lays over the storm (0 to 1): no rain, no swell, no lightning, no storm sound.</summary>
        public float Calm => calm;
        /// <summary>Arlo's last line in the bubble (English), for tests.</summary>
        public string Line { get; private set; }
        /// <summary>What the scene shows this frame, and seconds into the beat (for tests).</summary>
        public Shot Shot => shot;
        public float Tau => tau;
        /// <summary>Seconds into Senandung Senja's visit off the jetty's end, or null while she is not there.</summary>
        public float? Singer { get; private set; }
        /// <summary>Seconds into Raja Muara's pass under the jetty, or null while he is not passing.</summary>
        public float? Friend { get; private set; }

        FishingScene scene;
        readonly Shot shot = new();
        Image shade, bubble, book, spark;
        CanvasGroup group;
        RawImage picture;
        Text tagName, tagSize, stamp, rise, words;
        RectTransform tag, pin, hints, cast, leave, keep;
        Component[] catchParts;
        // the card a gift comes with: its icon in a slot, its title, line and gold footer, how long it has shown, and where it rests
        RectTransform gift, giftSlot;
        CanvasGroup giftFade;
        Image giftIcon;
        Text giftTitle, giftLine, giftFooter;
        float giftAge;
        float? giftOut; // 0-1 of the card's fade out once dismissed, null while it shows
        Vector2 giftAt;
        bool moment, isNew;
        Rect area;
        Vector2 laidOut;
        int scale;
        FishLight light;
        System.Random rng;
        bool arlo, dozing, woke, friendDue;
        float tau, idle, sinceTalk, talkLeft, held, barIn, panelAge, panelLife;
        // the hooked fish's leap (null between leaps), from where and by how much, and the held fish's flop
        float? leapT;
        float leapLength, nextLeap, flopAt, nextFlop, flopWay;
        Vector2Int leapFrom;
        Vector2 leapBy;
        // Satria's and Arlo's bodies on springs; whether the fish on the line is a ★ one, and whether the last got away
        Spring lean, squash, step, arloLean;
        // Si Gigi Batu's beats also move Arlo to and from the rod, squash him, and bend and swing the rod; the fight's
        // lunge, as the bar's fish runs, and its pull (1 out of the zone); and the beat posed last frame, for the kicks
        Spring arloX, arloSquash, rodTension, rodAngle, lungeX, lungeY, pull;
        (GigiPhase Phase, float T)? gigiWas;
        bool rare, lost;
        // the wave's way across the screen (null when none), and whether it is going back to the jetty
        float? waving;
        bool waveBack;
        string spoken, speaker = Speaker, voice = "arlo"; // the line typed out, and whose name and voice it has
        float typed;
        int lines;
        float[] twitches = Array.Empty<float>();
        // the AFK film: its director and layers, its caption, and the line in its bottom bar and how long it stays
        FishingFilm film = new();
        FilmLayers layers;
        string caption, subText, captioned;
        float subLeft;
        // Raja Muara is this cast's fish (or may be, till the held breath asks again), and the held breath is on
        bool king, breath;
        bool gaveHook; // Raja Muara gave Father's hook back this session: it is fitted another time
        // Si Gigi Batu is this cast's fish (or may be, till each re-ask), when in the wait his fin came, and the calm with
        // the way it is going (1 in, -1 back to the storm, 0 still)
        bool gigi;
        float? finFrom;
        float calm, swim, sinceBite;
        int calming;
        bool hooked; // he was on the line when he got away (the line jerks), not a missed bite (it just goes slack)
        // a later mythic is this cast's fish (or may be, till each re-ask), when in the wait his sign came, where the float
        // was then (Naga Kabut drags it aside), and the beat posed last frame, for the kicks
        Myth myth;
        float? signFrom;
        Vector2Int signLand;
        (MythPhase Phase, float T)? mythWas;
        // when a dozing cast's underwater sequence starts, in seconds into its Waiting (null for a surface cast)
        float? belowFrom;

        static float Speed => Main.Auto ? 100 : 1;

        public static FishingView Create(Transform parent)
        {
            var v = Look.Node("Fishing", parent).gameObject.AddComponent<FishingView>();
            v.group = v.gameObject.AddComponent<CanvasGroup>();
            v.scene = new FishingScene();
            v.shade = Look.Block("shade", v.transform, default, Look.Ink);
            v.picture = Look.Node("scene", v.transform).gameObject.AddComponent<RawImage>();
            v.picture.raycastTarget = false;
            v.picture.texture = v.scene.Texture;
            v.picture.uvRect = new Rect(0, 1, 1, -1); // the scene is drawn top row first
            v.layers = FilmLayers.Create(v.transform, v.picture, v.scene.Texture, v.scene.Soft);
            v.hints = (RectTransform)Look.Panel("panel", v.transform).transform; // the keys on a card of their own, over the sea
            v.hints.name = "hints";
            v.cast = Board.Keys(v.hints, new[] { ("Space", "Cast, answer a bite, hold to reel") });
            v.leave = Board.Keys(v.hints, new[] { ("Esc", "Leave") });
            v.keep = Board.Keys(v.hints, new[] { ("K", "Keep it") });
            v.pin = Look.Block("pin", v.transform, default, Art.Color("#fffaf0")).rectTransform;
            v.tag = (RectTransform)Look.Panel("panel", v.transform).transform;
            v.tag.name = "tag";
            v.tagName = Look.Label("", v.tag, new Rect(Margin, 5, 200, 12));
            v.tagSize = Look.Label("", v.tag, new Rect(Margin, 19, 200, 12), Look.Soft);
            v.stamp = Look.Label("NEW!", v.tag, default, Art.Color("#d8503f"));
            v.stamp.alignment = TextAnchor.MiddleCenter;
            v.stamp.fontSize = Look.FontSize * 2; // twice the font's grid, as crisp
            v.stamp.gameObject.AddComponent<Outline>().effectColor = Look.Cream;
            v.rise = Look.Label("", v.transform, default, Look.Cream);
            v.rise.name = "rise";
            v.rise.alignment = TextAnchor.UpperCenter;
            v.rise.fontSize = Look.FontSize * 2;
            v.rise.gameObject.AddComponent<Outline>().effectColor = Look.Ink;
            v.book = Look.Picture("book", v.transform, Art.Sprite(Art.Texture("fish/book")), 2);
            v.spark = Look.Picture("spark", v.transform, Art.Sprite(Art.Texture("fish/spark2")), 2);
            v.catchParts = new Component[] { v.tag, v.pin, v.rise, v.book, v.spark };
            v.HideCatch();
            v.gift = (RectTransform)Look.Panel("panel", v.transform).transform;
            v.gift.name = "gift";
            v.giftFade = v.gift.gameObject.AddComponent<CanvasGroup>();
            v.giftSlot = (RectTransform)Look.Panel("slot", v.gift, new Rect(0, 0, GiftBox, GiftBox)).transform;
            v.giftIcon = Look.Picture("art", v.giftSlot);
            v.giftTitle = Look.Label("", v.gift, new Rect(0, 0, 1, 12)); // given a width, they wrap
            v.giftLine = Look.Label("", v.gift, new Rect(0, 0, 1, 12));
            v.giftFooter = Look.Label("", v.gift, new Rect(0, 0, 1, 12), Art.Color("#a8732f"));
            v.gift.gameObject.SetActive(false);
            v.bubble = Look.Panel("panel", v.transform);
            v.words = Look.Label("", v.bubble.transform, new Rect(Margin, 4, BubbleWidth - 2 * Margin, 0));
            v.Talk = moment => JettyTalk.Line(Game.Chapter, Game.Phase, moment, v.lines++);
            v.gameObject.SetActive(false);
            return v;
        }

        /// <summary>While open the view takes the keys and reads them itself; a talk box over it (Arlo's memories) takes its own.</summary>
        public bool Handle() => Open && !Main.Instance.Talk.Open;

        /// <summary>
        /// Fishes till the player leaves (Esc while nothing is on the line), from the first throw: its reach (0-2, see
        /// <see cref="Reach"/>), thrown on the jetty. The view sweeps in on a wave of foam as the float flies, and stays
        /// up for the wave back (<see cref="SweepBack"/>).
        /// </summary>
        public async Awaitable Show(bool arloHere, System.Random random, int thrown)
        {
            (arlo, rng) = (arloHere, random);
            (friendDue, Friend) = (RajaMuara.Passes(rng), null);
            (idle, dozing, woke, sinceTalk, lines, Panel, Bar) = (0, false, false, TalkGap, 0, null, null);
            (lean, squash, step, arloLean, lost) = (default, new Spring { Value = 1 }, default, default, false);
            caption = null; // named afresh, in the language now
            Relight();
            (film, subText, subLeft, Below, belowFrom) = (new FishingFilm(), null, 0, null, null);
            (king, breath, Line, gaveHook) = (false, false, null, false);
            (gigi, finFrom, calm, calming) = (false, null, 0, 0);
            (myth, signFrom) = (null, null);
            Singer = Senandung.Due() ? 0 : null; // she comes up off the jetty's end to sing as the view comes in
            if (Singer != null)
            {
                Senandung.Hear(Game.Day);
                Sound.Mood("senandung", false, "coast");
            }
            layers.Hide();
            scene.Clear();
            shot.Land = Lands[1];
            Fit(Main.Size);
            HideCatch();
            bubble.gameObject.SetActive(false);
            Enter(Beat.Ready);
            (group.alpha, waving, waveBack) = (1, 0, false); // all jetty till the wave comes
            Sweeping(true);
            Pose();
            (shot.Wave, shot.WaveBack) = (0, false);
            scene.Draw(shot, light, Catches.Rod, Catches.Float, 0); // clear before the first frame shows the picture
            gameObject.SetActive(true);
            int? first = thrown;
            while (await Cast(first)) first = null;
        }

        /// <summary>The wave of foam back across the screen the other way, leaving the jetty clear behind it for Close.</summary>
        public async Awaitable SweepBack()
        {
            (waving, waveBack) = (0, true);
            Sweeping(true);
            while (waving < 1)
            {
                await Main.Frame();
                waving = Mathf.Min(1, waving.Value + Mathf.Min(Time.deltaTime, WaveFrame) * Speed / WaveSeconds);
            }
        }

        // While a wave is on screen the world shows round it: no ink behind the picture, no keys over it.
        void Sweeping(bool on)
        {
            shade.enabled = !on;
            hints.gameObject.SetActive(!on);
        }

        /// <summary>The throw's reach (0-2: near, middle, far) for how long the cast was wound up.</summary>
        static int Reach(float held) => held < .4f ? 0 : held < .8f ? 1 : 2;

        /// <summary>How far the rod has swung back (0-1) after the cast has been wound up so long.</summary>
        public static float WindBack(float held) => Ease(Mathf.Min(1, held / .56f));

        /// <summary>Space or the mouse held down: winding up a cast, or reeling.</summary>
        static bool Holding => Controls.Holding || Mouse.current?.leftButton.isPressed == true;

        public void Close() => gameObject.SetActive(false);

        void OnDisable() // however the view goes, the music, the storm's sound and its lightning come back
        {
            (gigi, calm, calming, myth) = (false, 0, 0, null);
            Unstill();
        }

        static void Unstill() => (Sound.Hush, Sound.Still, Lightning.Held) = (false, false, false);

        // One cast, from Ready back to Ready (or from a throw wound up on the jetty); false when the player leaves instead.
        async Awaitable<bool> Cast(int? thrown)
        {
            if (thrown is { } reach) shot.Land = Lands[reach];
            else
            {
                Enter(Beat.Ready);
                while (true)
                {
                    await Step();
                    if (Leaving) return await Stow();
                    if (dozing || Pressed) break;
                }

                held = 0;
                if (!dozing)
                {
                    Enter(Beat.Casting);
                    while (Holding)
                    {
                        await Step();
                        held += Time.deltaTime;
                    }
                }
                shot.Land = Lands[dozing ? 1 : Reach(held)];
                Sound.Play("cast");
            }
            Enter(Beat.Flying);
            await Until(ThrowSeconds + FlySeconds);
            Sound.Play("plop");
            scene.Splash(shot.Land, 8, 1);
            while (waving != null) await Step(); // slow frames can land the float under the wave: let it pass before
            // a card or a talk box holds the view still
            if (!gaveHook && SiGigiBatu.FitDue) await FitHook();
            if (Singer == null) // Arlo listens to Senandung Senja's song; his memory or tale waits for a cast after she has gone
            {
                if (RajaMuara.MemoryDue(arlo, dozing)) await Tell();
                if (SiGigiBatu.TaleDue(arlo, dozing)) await TellTale();
                if (Myths.TaleDue(arlo, dozing)) await TellMythTale();
            }

            Enter(Beat.Waiting);
            king = RajaMuara.Rises(arlo, dozing);
            (gigi, finFrom) = (SiGigiBatu.Rises(dozing), null);
            (myth, signFrom) = (gigi ? null : Myths.Rising(dozing), null);
            Species fish = null;
            (FishSize size, int cm, Morph morph) roll = default;
            float wait;
            belowFrom = null;
            if (dozing && film.TakeBelow()) // under the water: the fish is known now, seen coming to the bait before it bites
            {
                wait = Range(UnderWait);
                belowFrom = wait - Underwater.Lead;
                fish = NextFish();
                roll = FishTable.Roll(fish, rng);
                (shot.Fish, shot.Size, shot.Morph) = (fish.Id, roll.size, roll.morph);
                twitches = Underwater.Nibbles(belowFrom.Value);
            }
            else
            {
                wait = Range(WaitRange);
                twitches = rng.Next(2) == 0 ? new[] { Range(new Vector2(1, wait - .5f)) } : new[] { Range(new Vector2(1, wait / 2)), Range(new Vector2(wait / 2, wait - .5f)) };
            }
            if (gigi) (wait, twitches) = (Mathf.Max(wait, GigiFin + GigiBreath + 1), Array.Empty<float>()); // nothing touches the float: he is coming
            if (myth != null) (wait, twitches) = (Mathf.Max(wait, MythBeats.Sign + MythBeats.Breath + 1), Array.Empty<float>());
            var said = false;
            while (tau < wait)
            {
                var before = tau;
                await Step();
                if (Leaving) return await Stow();
                if (friendDue && tau >= 1 && myth == null) Pass(); // not with a mythic coming: Arlo has eyes only for it
                if (king && !breath && tau >= wait - KingBreath && (king = RajaMuara.Rises(arlo, dozing))) // asked again: the night may have turned
                {
                    (breath, Sound.Hush) = (true, true);
                    twitches = Array.FindAll(twitches, t => t < tau); // nothing touches the float now
                    Speak(RajaMuara.Hush);
                }
                // his fin, then the held breath, each asked again: the storm may have passed
                if (gigi && finFrom == null && tau >= wait - GigiBreath - GigiFin && (gigi = SiGigiBatu.Rises(dozing)))
                {
                    finFrom = tau;
                    Sound.Play("gigi_thrum");
                    if (arlo) Speak(SiGigiBatu.Fin);
                }
                if (gigi && !breath && tau >= wait - GigiBreath && (gigi = SiGigiBatu.Rises(dozing)))
                {
                    (breath, calming) = (true, 1);
                    (Sound.Hush, Sound.Still, Lightning.Held) = (true, true, true);
                    if (arlo) Speak(SiGigiBatu.Breath);
                }
                // a later mythic's sign, then the held breath, each asked again: the sky may have turned
                if (myth != null && signFrom == null && tau >= wait - MythBeats.Breath - MythBeats.Sign && MythStays())
                {
                    (signFrom, signLand) = (tau, shot.Land);
                    Sound.Play("rumble");
                    if (arlo) Speak(myth.Sign);
                }
                if (myth != null && !breath && tau >= wait - MythBeats.Breath && MythStays())
                {
                    (breath, Sound.Hush) = (true, true);
                    if (myth.Song != null) Sound.Play(myth.Song);
                    if (arlo) Speak(myth.Breath);
                }
                if (woke && belowFrom != null) (fish, belowFrom) = (null, null); // woken, back to the surface: the bite rolls its own fish
                Below = belowFrom is { } from && tau >= from ? tau - from : null;
                foreach (var t in twitches)
                    if (before < t && tau >= t)
                    {
                        Sound.Play("tick");
                        scene.Ring(shot.Land);
                    }
                if (!said && !king && !gigi && myth == null && tau > LongWait)
                {
                    said = true;
                    Say(JettyMoment.LongWait);
                }
            }

            if (king) return await Encounter();
            if (gigi) return await GigiEncounter();
            if (myth != null) return await MythEncounter();
            if (Singer == null && LostThings.Due()) return await LiftLost();
            if (fish == null) (fish, roll) = (NextFish(), default);
            if (belowFrom == null) roll = FishTable.Roll(fish, rng);
            var (size, cm, morph) = roll;
            (shot.Fish, shot.Size, shot.Morph, rare, lost) = (fish.Id, size, morph, fish.Star > 0, false);
            Enter(Beat.Bite);
            ShowPanel("kaget", 1.4f);
            Sound.Play("bite");
            scene.Splash(shot.Land, 6, .7f, .2f);
            var answered = false;
            var under = belowFrom != null; // the strike under the water: the rod answers once the fish has run with the bait, so
            // while he sleeps through it the window never runs out
            for (var left = BiteSeconds; (left > 0 || under) && !answered; left -= Mathf.Min(Time.deltaTime, ReelBar.MaxStep)) // a hitch eats no window
            {
                Below = under ? Underwater.Lead + tau : null;
                await Step();
                // woken in the strike, the fish is already on: he reels that one in
                answered = under && woke || (dozing ? tau >= (under ? Underwater.Strike : AfkAnswer) : Pressed);
                under &= dozing;
            }
            (Below, belowFrom) = (null, null);
            if (!answered)
            {
                scene.Ring(shot.Land); // it swims off
                return true;
            }
            if (!dozing && !await Fight(ReelBar.KindOf(fish))) // dozing, the rod lands its common by itself
            {
                scene.Ring(shot.Land);
                Enter(Beat.Ready);
                lost = true;
                if (fish.Star > 0) // a common slips away quietly
                {
                    ShowPanel("kecewa", 1.8f);
                    Sound.Play("snap");
                    Say(JettyMoment.LostRare);
                }
                return true;
            }

            Enter(Beat.Landing);
            Sound.Play("reel");
            scene.Splash(shot.Land + Vector2Int.up, 12, 1.4f);
            await Until(LiftSeconds);
            Sound.Play("land");

            var afk = dozing;
            isNew = Catches.Add(fish, size, cm, morph, Catches.Bait, arlo ? "arlo" : "satria", afk);
            moment = !afk && (isNew || fish.Star > 0); // a new or ★ fish has its moment; the rest only rise as a line
            Enter(Beat.Card);
            if (fish.Star > 0) ShowPanel("takjub", 1.8f);
            else if (isNew) ShowPanel("senang", 1.8f);
            ShowCatch(fish, size, cm, morph);
            var keeping = false;
            while (tau < (moment ? TagSeconds : RiseSeconds) && !Pressed)
            {
                await Step();
                if (!woke && Catches.Kept == null && Keyboard.current?.kKey.wasPressedThisFrame == true)
                {
                    keeping = true;
                    break;
                }
            }
            HideCatch();
            if (keeping)
            {
                Catches.Keep(fish.Id);
                Sound.Play("pop");
            }
            else
            {
                Enter(Beat.Releasing);
                scene.Splash(FishingScene.Entry, 6, .7f, .85f);
                await Until(ReleaseSeconds);
            }
            Enter(Beat.Ready);
            Say(JettyMoment.Caught);
            return true;
        }

        // Raja Muara's bite after the held breath: answered and reeled in, he rises to look at Satria and gives Father's
        // brass hook back, then sinks; missed or let go, he gets away till another clear night. None of it takes input
        // but the answer and the reel, and none of it is a catch.
        async Awaitable<bool> Encounter()
        {
            (breath, shot.Fish, rare, lost) = (false, null, false, false);
            Enter(Beat.Bite);
            ShowPanel("kaget", 1.4f);
            Sound.Play("rumble");
            var answered = false;
            for (var left = KingBite; left > 0 && !answered; left -= Mathf.Min(Time.deltaTime, ReelBar.MaxStep))
            {
                await Step();
                answered = Pressed;
            }
            if (!answered || !await Fight(ReelKind.Mythic)) return await GotAway();

            Enter(Beat.Rising);
            Sound.Play("reel");
            while (tau < KingMet)
            {
                var before = tau;
                await Step();
                bool At(float s) => before < s && tau >= s;
                if (At(1.6f)) Speak(RajaMuara.Gaze);
                if (At(5.3f)) Sound.Play("ting");
                if (At(5.6f))
                {
                    Sound.Play("dive");
                    scene.Ring(FishingScene.Entry, 20);
                    Speak(RajaMuara.Kept);
                }
            }
            Catches.Meet(RajaMuara.Id, Game.Day); // met, even if the game quits on the card
            RajaMuara.KeepHook();
            gaveHook = true;
            var (title, words, footer) = RajaMuara.HookCard;
            await ShowGift("fish/hook", title, words, footer);
            (king, Sound.Hush) = (false, false);
            Enter(Beat.Ready);
            return true;
        }

        // He dives with the brass hook still in his lip: a heavy ring, the line slack, and Arlo laughing it off.
        async Awaitable<bool> GotAway()
        {
            Enter(Beat.Diving);
            Sound.Play("dive");
            scene.Ring(shot.Land, 20);
            scene.Splash(shot.Land, 12, 1.4f);
            ShowPanel("kecewa", 1.8f);
            Speak(RajaMuara.Laugh);
            Catches.Escape(Game.Day);
            await Until(KingDive);
            (king, Sound.Hush, lost) = (false, false, true);
            Enter(Beat.Ready);
            return true;
        }

        // Si Gigi Batu's bite after the held breath, the whole fish on the hook taken first: answered and reeled in on the
        // Deep bar, he rises out of the sea with the brass hook in his jaw, looks at Satria with one eye, and sinks away;
        // missed or let go, he is gone till another storm. None of it is a catch, and the calm holds till it is over.
        async Awaitable<bool> GigiEncounter()
        {
            // eaten, however it ends; the hook back on worms, so a fish kept later is not on it without the player choosing
            Catches.Keep(null);
            Catches.Bait = Bait.Cacing;
            (breath, shot.Fish, rare, lost) = (false, null, false, false);
            Enter(Beat.Bite);
            ShowPanel("kaget", 1.4f);
            Sound.Play("rumble");
            scene.Splash(shot.Land, 14, 1.6f, .2f);
            var answered = false;
            for (var left = GigiBite; left > 0 && !answered; left -= Mathf.Min(Time.deltaTime, ReelBar.MaxStep))
            {
                await Step();
                answered = Pressed;
            }
            if (!answered) return await GigiAway(false);
            if (!await Fight(ReelKind.Deep)) return await GigiAway(true);

            // he coils under the float, then rises; the beats' sounds and Arlo's lines at the mock's times
            Enter(Beat.Rising);
            while (tau < GigiMet)
            {
                var before = tau;
                await Step();
                bool At(float r) => before < GigiBeats.Coil + r && tau >= GigiBeats.Coil + r;
                if (At(GigiBeats.Burst)) Sound.Play("gigi_surge");
                if (At(.6f) && arlo) Speak(SiGigiBatu.Jaws);
                if (At(GigiBeats.Snap)) Sound.Play("gigi_jaws");
                if (At(GigiBeats.SinkFrom)) Sound.Play("dive");
                if (At(6.45f) && arlo) Speak(SiGigiBatu.Leaving);
                if (At(GigiBeats.TailEnd)) Sound.Play("gigi_slap");
            }
            Catches.Meet(SiGigiBatu.Id, Game.Day); // met, even if the game quits on the card
            var (title, words, footer) = SiGigiBatu.MetCard;
            await ShowGift("fish/gigi_tooth", title, words, footer);
            (gigi, calming) = (false, -1);
            Enter(Beat.Ready);
            return true;
        }

        // He dives with the fish he took: off the line with a jerk that throws Satria back (hooked), or with a slack line
        // after a missed bite; Father's hook stays on it either way, and Arlo says nothing.
        async Awaitable<bool> GigiAway(bool wasHooked)
        {
            hooked = wasHooked;
            Enter(Beat.Diving);
            Sound.Play("dive");
            ShowPanel("kecewa", 1.8f);
            Catches.Escape(Game.Day);
            await Until(GigiDive);
            (gigi, calming, lost) = (false, -1, true);
            Enter(Beat.Ready);
            return true;
        }

        // A later mythic's bite after the held breath: answered and reeled in on his own bar, he rises out of the sea with
        // Father's brass hook in his jaw, looks into Satria's eyes, and leaves; missed or let go, he is gone till his sky
        // comes again. None of it is a catch.
        async Awaitable<bool> MythEncounter()
        {
            (breath, shot.Fish, rare, lost) = (false, null, false, false);
            Enter(Beat.Bite);
            ShowPanel("kaget", 1.4f);
            Sound.Play("rumble");
            scene.Splash(shot.Land, 14, 1.6f, .2f);
            var answered = false;
            for (var left = MythBeats.Bite; left > 0 && !answered; left -= Mathf.Min(Time.deltaTime, ReelBar.MaxStep))
            {
                await Step();
                answered = Pressed;
            }
            if (!answered) return await MythAway(false);
            if (!await Fight(myth.Reel)) return await MythAway(true);

            Enter(Beat.Rising);
            while (tau < MythBeats.Card(myth))
            {
                var before = tau;
                await Step();
                bool At(float s) => before < s && tau >= s;
                if (At(myth.Boom)) Sound.Play("gigi_surge"); // his breach, its sea thrown up in his film
                if (At(myth.Boom + .25f) && arlo) Speak(myth.Rise);
                if (At(MythBeats.GazeOut(myth))) Sound.Play("dive");
                if (At(MythBeats.GazeOut(myth) + .5f) && arlo) Speak(myth.Leaving);
            }
            Catches.Meet(myth.Id, Game.Day); // met, even if the game quits on the card
            var (title, words, footer) = myth.MetCard;
            await ShowGift("fish/" + myth.Id + "_icon", title, words, footer);
            (myth, Sound.Hush) = (null, false);
            Enter(Beat.Ready);
            return true;
        }

        // The cast after Senandung Senja's song: the line comes up heavy with the next thing the sea took, and it goes in
        // the bag for its owner. No bite and no fight, and not a catch.
        async Awaitable<bool> LiftLost()
        {
            (shot.Fish, rare, lost, Below, belowFrom) = (null, false, false, null, null);
            Sound.Play("reel");
            scene.Splash(shot.Land, 8, .9f);
            await Until(LiftSeconds);
            Sound.Play("land");
            var thing = LostThings.Lift(Game.Day); // in the bag, even if the game quits on the card
            await ShowGift(LostThings.Icon(thing), thing.Name, thing.Line, thing.Footer);
            Enter(Beat.Ready);
            return true;
        }

        // He goes with the line jerked off him (hooked) or slack after a missed bite; Father's hook stays on it, and
        // Arlo says nothing.
        async Awaitable<bool> MythAway(bool wasHooked)
        {
            hooked = wasHooked;
            Enter(Beat.Diving);
            Sound.Play("dive");
            scene.Ring(shot.Land, 20);
            ShowPanel("kecewa", 1.8f);
            Catches.Escape(Game.Day);
            await Until(MythBeats.Away);
            (myth, Sound.Hush, lost) = (null, false, true);
            Enter(Beat.Ready);
            return true;
        }

        // the mythic of this cast is still coming: asked again, as the sky and the hour may have turned
        bool MythStays()
        {
            if (!Myths.Rises(myth, dozing)) myth = null;
            return myth != null;
        }

        // Arlo tells the next mythic's tale, as he tells a memory: told only once its last line is said.
        async Awaitable TellMythTale()
        {
            Enter(Beat.Telling);
            var talk = Main.Instance.Talk;
            foreach (var line in Myths.NextTale.Tale) await talk.Say("Arlo", "arlo", line);
            talk.Close();
            Catches.TellMythTale(Game.Day);
        }

        // Father's brass hook tied back on his rod, once: the card, and Arlo's line with it when he is here. Fitted before
        // the card shows, so a game quit on the card counts it; the float waits on the water meanwhile, as for a memory.
        async Awaitable FitHook()
        {
            Enter(Beat.Telling);
            Catches.FitHook(Game.Day);
            if (arlo) Speak(SiGigiBatu.Fitted);
            var (title, words, footer) = SiGigiBatu.FitCard;
            await ShowGift("fish/hook", title, words, footer);
        }

        // Arlo tells the day's memory of Daniel, a line at a time in the talk box, the float on the water and nothing
        // coming to it. It counts as told only after its last line, so one cut short (the game quit) is told whole next time.
        async Awaitable Tell()
        {
            Enter(Beat.Telling);
            var talk = Main.Instance.Talk;
            foreach (var line in RajaMuara.Memories[Catches.Told])
                if (line != RajaMuara.Gift) await talk.Say("Arlo", "arlo", line);
                else
                {
                    talk.Close();
                    if (Catches.Owns(FishData.FathersRod)) continue; // given already, before a quit cut the memory short
                    Catches.GiveRod(Game.Day); // his from here, even if the game quits on the card
                    var (title, words, footer) = RajaMuara.RodCard;
                    await ShowGift("fish/tackle_rod_" + FishData.FathersRod, title, words, footer);
                }
            talk.Close();
            Catches.Tell(Game.Day);
        }

        // Arlo tells the tale of Si Gigi Batu, as he tells a memory: told only once its last line is said.
        async Awaitable TellTale()
        {
            Enter(Beat.Telling);
            var talk = Main.Instance.Talk;
            foreach (var line in SiGigiBatu.Tale) await talk.Say("Arlo", "arlo", line);
            talk.Close();
            Catches.TellTale();
        }

        /// <summary>
        /// The card something given comes with, as the mock's: at the scene's top right, its icon in a slot beside its
        /// title, a line and a gold footer (English, shown in the language now). It rises in and stays till Space or a click.
        /// </summary>
        async Awaitable ShowGift(string icon, string title, string line, string footer)
        {
            (Gift, giftAge, giftOut) = (title, 0, null);
            Look.SetSprite(giftIcon, Art.Sprite(Art.Texture(icon)), 2); // twice its size, as the journal by the catch
            Look.Move(giftIcon.rectTransform, (new Vector2(GiftBox, GiftBox) - giftIcon.rectTransform.sizeDelta) / 2);
            Look.SetText(giftTitle, title);
            Look.SetText(giftLine, line);
            Look.SetText(giftFooter, footer);
            gift.gameObject.SetActive(true);
            LayGift();
            Sound.Play("chime");
            for (var shown = 0f; ; shown += Time.deltaTime * Speed)
            {
                await Main.Frame(); // not Step: no wait's clock runs under the card
                if (Main.Auto ? shown >= TagSeconds : Controls.Interact || Controls.Click) break;
            }
            for (giftOut = 0; giftOut < 1; giftOut += Time.deltaTime * Speed / .4f) await Main.Frame(); // it fades out as it faded in
            giftOut = null;
            gift.gameObject.SetActive(false);
            Gift = null;
        }

        // The gift card laid out for the scene's size: 38% of its width, 3% in from its right and 5% down, as tall as its words.
        void LayGift()
        {
            var w = Mathf.Round(area.width * .38f);
            var textX = Margin + GiftBox + 6;
            var y = 6f;
            foreach (var t in new[] { giftTitle, giftLine, giftFooter })
            {
                Look.Place(t.rectTransform, new Rect(textX, y, w - textX - Margin, 12));
                var h = Mathf.Ceil(t.preferredHeight);
                Look.Resize(t.rectTransform, new Vector2(w - textX - Margin, h));
                y += h + 2;
            }
            var height = Mathf.Max(GiftBox + 2 * Margin, y + 4);
            Look.Move(giftSlot, new Vector2(Margin, Mathf.Round((height - GiftBox) / 2)));
            giftAt = new Vector2(area.xMax - Mathf.Round(area.width * .03f) - w, area.y + Mathf.Round(area.height * .05f));
            Look.Place(gift, new Rect(giftAt, new Vector2(w, height)));
        }

        // it fades in over 0.4 s, rising the last 4 px into place; dismissed, it fades out over 0.4 s
        void AnimateGift()
        {
            giftAge += Time.deltaTime;
            giftFade.alpha = giftOut is { } k ? 1 - Mathf.SmoothStep(0, 1, k) : Mathf.Clamp01(giftAge / .4f);
            Look.Move(gift, giftAt + new Vector2(0, Mathf.Round(4 * (1 - Ease(Mathf.Min(1, giftAge / .5f))))));
        }

        // The fight on the catch bar, in the player's own time; the bar slides in, and out again once it is settled.
        async Awaitable<bool> Fight(ReelKind kind)
        {
            Enter(Beat.Fighting);
            (Bar, barIn) = (new ReelBar(kind, rng), 0);
            var star = Bar.Kind == ReelKind.Star;
            (leapT, nextLeap) = (null, .9f);
            for (var t = 0f; !Bar.Landed && !Bar.Lost; t += Time.deltaTime)
            {
                await Step();
                barIn = Mathf.Min(1, barIn + Time.deltaTime / BarSlide);
                Bar.Step(Time.deltaTime, Holding);
                if (Bar.Darted) Sound.Play("reel_fast");
                // now and then it leaps clear of the water, a ★ fish more often and higher
                if (leapT == null && t > nextLeap && !Bar.Mythical) // he is too big to leap
                {
                    leapT = 0;
                    leapLength = star ? .72f : .56f;
                    leapFrom = new Vector2Int(Under().x - 8, shot.Land.y + 2);
                    leapBy = new Vector2((rng.Next(2) == 0 ? -1 : 1) * Range(new Vector2(10, 24)), star ? 28 : 17);
                    scene.Splash(leapFrom, 8, .8f);
                    scene.Splash(leapFrom + new Vector2Int(Mathf.RoundToInt(leapBy.x), 0), 8, .9f, leapLength * .86f);
                }
                else if (leapT != null && (leapT += Time.deltaTime) > leapLength)
                    (leapT, nextLeap) = (null, t + Range(star ? new Vector2(1.3f, 2.8f) : new Vector2(2.4f, 4.6f)));
            }
            leapT = null;
            var landed = Bar.Landed;
            while (barIn > 0)
            {
                await Step();
                barIn = Mathf.Max(0, barIn - Time.deltaTime / BarSlide);
            }
            Bar = null;
            return landed;
        }

        // Satria lifts the rod onto his shoulder to leave, as he holds it on the jetty when the wave has gone back.
        async Awaitable<bool> Stow()
        {
            film = new FishingFilm(); // leaving cuts the film: nothing of it over the wave going back
            (king, breath, gigi, calm, calming, myth) = (false, false, false, 0, 0, null);
            Unstill();
            Enter(Beat.Stowing);
            await Until(StowSeconds);
            return false;
        }

        // ---- the frame
        // Raja Muara passes under the jetty, once this session, a second into the first wait if the night still allows it
        // (it may have clouded over since the session began); Arlo greets him
        void Pass()
        {
            friendDue = false;
            if (!RajaMuara.CanPass) return;
            Friend = 0;
            Catches.SeeAgain(RajaMuara.Id);
            if (arlo) Speak(RajaMuara.Hello);
        }

        async Awaitable Step()
        {
            await Main.Frame();
            var dt = Time.deltaTime * Speed;
            tau += dt;
            sinceTalk += dt;
            if (Friend is { } f) Friend = f + dt < RajaMuara.PassSeconds ? f + dt : null; // on his own clock, whatever the float does
            if (Singer is { } g) // and Senandung Senja on hers: her song, then her hint at a mythic, the fishing music back
            {
                if (g < Senandung.SongEnd && g + dt >= Senandung.SongEnd)
                {
                    Sound.Mood("fishing", false, "coast");
                    Speak(Senandung.Hint, Senandung.Name);
                }
                Singer = g + dt < Senandung.Gone ? g + dt : null;
            }
            if (calming != 0) // the calm comes in quickly, and goes back slowly; once it is gone the storm is whole again
            {
                calm = Mathf.Clamp01(calm + calming * dt / (calming > 0 ? CalmIn : CalmBack));
                if (calming < 0 && calm == 0)
                {
                    calming = 0;
                    Unstill();
                }
            }
            if (waving is { } w && !waveBack) // the wave in, on the beats' clock so it is gone before the float lands
            {
                waving = w + Mathf.Min(Time.deltaTime, WaveFrame) * Speed / WaveSeconds;
                if (waving >= 1)
                {
                    (waving, shot.Wave) = (null, null);
                    Sweeping(false);
                }
            }
            if (talkLeft > 0 && (talkLeft -= dt) <= 0) bubble.gameObject.SetActive(false);
            woke = false;
            if (AnyInput)
            {
                idle = 0;
                if (dozing)
                {
                    (dozing, woke) = (false, true); // the press that wakes him does nothing else
                    // the film's subtitle goes with it; a catch he wakes to rises over the fish instead
                    if (State == Beat.Card && !moment && subText != null)
                    {
                        Rise(subText);
                        Hints(Catches.Kept == null);
                    }
                    (subText, subLeft) = (null, 0);
                }
            }
            else if (State is Beat.Ready or Beat.Waiting)
            {
                idle = breath ? 0 : idle + dt; // nobody dozes holding his breath
                if (idle >= IdleSeconds) (dozing, Panel) = (true, null); // asleep, the face he last pulled goes
            }
        }

        async Awaitable Until(float seconds)
        {
            while (tau < seconds) await Step();
        }

        void Enter(Beat beat)
        {
            (State, tau) = (beat, 0);
            if (dozing) return;
            // jolts: stretched and thrown forward by the bite, and back by the heave out of the water
            if (beat == Beat.Bite) (squash.Velocity, lean.Velocity) = (3, 70);
            if (beat == Beat.Landing) (squash.Velocity, lean.Velocity) = (2.6f, -70);
        }

        // One panel at a time, the new one replacing the old; none while Satria dozes.
        void ShowPanel(string mood, float life)
        {
            if (!dozing) (Panel, panelAge, panelLife) = (mood, 0, life);
        }

        void Update()
        {
            if (!Open) return;
            if (Main.Size != laidOut) Fit(Main.Size); // the window was resized
            if (Panel != null && (panelAge += Time.deltaTime) >= panelLife) Panel = null;
            if (gigi && State == Beat.Rising && Gift != null) tau += Time.deltaTime * Speed; // the met card: Arlo finishes, the sea settles
            Pose();
            if (waving is { } w) (shot.Wave, shot.WaveBack) = (Mathf.Min(1, w), waveBack);
            Relight();
            film.Step(Time.deltaTime, dozing, Cue());
            scene.Draw(shot, light, Catches.Rod, Catches.Float, Time.deltaTime * Speed, film.Amount, film.Amount > 0 ? SoftRadius(film.Now.Zoom) * film.Amount : 0);
            var shake = Vector2.right * (State == Beat.Bite && tau < .3f && film.Amount == 0 ? (int)(Time.time * 16) % 2 * 2 - 1 : 0);
            if (shot.Gigi is { } phase && film.Amount == 0) shake.x += Pix.Round(GigiBeats.Shake(phase, shot.GigiT) * Mathf.Sin(Time.time * 88)); // the jaws' slam, the tail's slap
            if (film.Amount == 0) shake += (Vector2)scene.MythShake(shot); // a mythic's breach, as his film shakes
            if (subLeft > 0 && (subLeft -= Time.deltaTime * Speed) <= 0) subText = null;
            layers.Show(film, caption, subText, shake * scale);
            if (waving == null) hints.gameObject.SetActive(film.Amount == 0); // no keys over the film
            if (State == Beat.Card) AnimateCatch();
            if (Gift != null) AnimateGift();
            if (bubble.gameObject.activeSelf && typed < spoken.Length) Type();
        }

        // The light now (it follows the post-game's clock), and the film's caption naming it.
        void Relight()
        {
            light = FishLight.Now();
            var named = light.Rain ? "rain" : light.Name;
            if (named == captioned && caption != null) return;
            captioned = named;
            var when = Lang.T(named);
            caption = Lang.T("Arlo's Jetty") + "\n" + (Game.Chapter is >= 1 and <= 7 ? when + " · " + Lang.F("Night {0}", Game.Chapter) : when);
        }

        // What the film's director is told this frame.
        Cue Cue() => new()
        {
            Beat = State, Tau = tau, Arlo = arlo, Land = shot.Land, Light = light.Name, Sun = light.Sun, Moon = light.Moon,
            Below = Below, Mouth = shot.Fish != null ? scene.Mouth(shot) : default,
        };

        // The blur under the focus band, in the picture's px: the mock's blur of (1.5 + 2.2·zoom) px at 960 wide, after
        // the crop's zoom, as the radius of a box blur that spreads as far.
        static float SoftRadius(float zoom) => (1.5f + 2.2f * zoom) / (3 * zoom) * 1.73f;

        // Arlo's line typed out with his voice's blips; the rest is laid out unseen, so no word jumps a line.
        void Type()
        {
            var was = (int)typed;
            typed = Mathf.Min(spoken.Length, typed + TypeSpeed * Settings.Pace * Time.deltaTime);
            var n = (int)typed;
            if (n > was && char.IsLetterOrDigit(spoken[n - 1])) Sound.Blip(voice, 1f + (char.ToLowerInvariant(spoken[n - 1]) * 7 % 9 - 4) * .025f);
            words.text = speaker + spoken[..n] + "<color=#00000000>" + spoken[n..] + "</color>";
        }

        // Who does what in the scene now, as the mockup choreographs each beat.
        void Pose()
        {
            var s = shot;
            s.Clear();
            s.Tooth = Catches.Met(SiGigiBatu.Id) != null;
            (s.Tau, s.Below, s.Friend) = (tau, Below, Friend is { } f ? f / RajaMuara.PassSeconds : null);
            s.Singer = Singer;
            (s.Panel, s.PanelAge, s.PanelLife) = (Panel, panelAge, panelLife);
            if (arlo) s.Arlo = State switch { Beat.Card => "cheer", Beat.Telling => "talk", _ => "fish" };
            var q = Mathf.Floor(Time.time * 8) / 8;
            switch (State)
            {
                case Beat.Ready:
                    s.Rod = RestRod;
                    break;
                case Beat.Stowing:
                    var lift = Mathf.Min(1, tau / StowSeconds);
                    (s.Courier, s.Frame, s.Rod) = ("cast", lift < .5f ? 0 : 1, Mathf.Lerp(-1.5f, -2.5f, lift));
                    break;
                case Beat.Casting: // the rod swung back over his shoulder, farther the longer it is held
                    var back = WindBack(held);
                    (s.Courier, s.Frame) = ("cast", back < .5f ? 0 : 1);
                    s.Rod = Mathf.Lerp(-1.4f, -2.6f, back);
                    break;
                case Beat.Flying when tau < ThrowSeconds: // and whipped out to sea
                    var step = Mathf.Min(2, (int)(tau / ThrowSeconds * 3));
                    (s.Courier, s.Frame) = ("cast", tau / ThrowSeconds < .45f ? 2 : 3);
                    (s.Rod, s.Smear) = (ThrowRod[step], ThrowSmear[step]);
                    break;
                case Beat.Flying:
                    s.Rod = -.45f;
                    s.Flight = Mathf.Min(1, (tau - ThrowSeconds) / FlySeconds);
                    break;
                case Beat.Telling: // sat down to the wait, listening, the float still on the water
                    (s.Courier, s.Rod, s.Dip) = ("sit", -.55f, 0);
                    break;
                case Beat.Waiting:
                    s.Courier = tau < SitSeconds ? "idle" : dozing ? "doze" : "sit";
                    s.Rod = dozing ? -.3f : -.55f;
                    s.Dip = Array.Exists(twitches, t => tau > t && tau < t + .25f) ? 2 : (int)(q * 2) % 4 == 1 && !breath ? 1 : 0;
                    (s.Still, s.LampOut) = (breath, breath && (int)(tau * 6) % 5 == 0); // the sea stopped, the lamp guttering
                    s.Sag = dozing ? 8 : 6;
                    s.Doze = dozing;
                    break;
                case Beat.Bite:
                    s.Courier = tau < .28f ? "jump" : "idle";
                    s.Bend = 1;
                    s.Excl = dozing; // awake, his startled face says it
                    if (tau < .25f) (s.Dip, s.Sag) = (3, 0);
                    else s.Under = Under();
                    break;
                case Beat.Fighting: // leaning back and winding in, the rod bowing as the fish pulls
                    s.Courier = "reel";
                    s.Bend = .55f + .45f * Mathf.Abs(Mathf.Sin(tau * 4.6f));
                    s.Under = Under();
                    (s.Bar, s.BarIn, s.Facing) = (Bar, barIn, Bar?.Facing ?? 1);
                    if (leapT is { } leap) (s.Leap, s.LeapFrom, s.LeapBy) = (leap / leapLength, leapFrom, leapBy);
                    break;
                case Beat.Landing:
                    var k = tau / LiftSeconds;
                    s.Bend = .6f;
                    s.Courier = k > .85f ? "inspect" : "reel";
                    if (k <= .85f) s.Lift = k / .85f;
                    else s.Held = true;
                    break;
                case Beat.Card:
                    (s.Courier, s.Held, s.Sparks, s.RodDown) = ("inspect", true, moment, true);
                    break;
                case Beat.Releasing:
                    (s.Courier, s.RodDown, s.Drop, s.Held) = ("crouch", true, tau, tau < .55f);
                    break;
            }
            if (king) KingPose(s);
            if (gigi) GigiPose(s);
            if (myth != null) MythPose(s);
            s.Calm = calm;
            if (s.Held) s.Flop = Flop();
            React(s);
        }

        // Raja Muara's beats, as mock B's frames: far under while he fights (drifting with the bar's fish) and Arlo hauling
        // behind Satria; risen to the gaze, his eye turned up at Satria, two blinks, the brass hook shining in his lip and
        // flying to Satria's hand; then he sinks. Getting away, he dives and the line goes slack.
        void KingPose(Shot s)
        {
            var t = tau;
            switch (State)
            {
                case Beat.Bite: // far under him, the line runs to the float, held down (mock B's frame 5)
                    (s.Under, s.King, s.KingHook, s.Excl, s.Dip, s.Sag) = (null, new Vector2Int(0, KingDeep), true, true, 2, 0);
                    break;
                case Beat.Fighting:
                    var drift = Bar is { } b ? 12 - Mathf.RoundToInt(b.FishY / (ReelBar.Column - b.FishHeight) * 24) : 0;
                    (s.Under, s.King, s.KingHook, s.Dip, s.Sag) = (null, new Vector2Int(drift, KingDeep), true, 2, 0);
                    if (arlo) (s.Arlo, s.ArloX) = ("haul", HaulX);
                    break;
                case Beat.Rising:
                    var sink = Mathf.Clamp01((t - 5.6f) / 2.2f);
                    var top = t < 5.6f ? Mathf.Lerp(KingDeep, KingRisen, Ease(Mathf.Min(1, t / 1.6f))) : Mathf.Lerp(KingRisen, KingDeep + 8, sink * sink);
                    s.King = new Vector2Int(Mathf.RoundToInt(6 * sink), Mathf.RoundToInt(top));
                    s.KingEye = t is >= 2.8f and < 3f or >= 3.4f and < 3.6f ? 2 : t >= 1.9f ? 1 : 0;
                    (s.KingHook, s.KingShine) = (t < 4.4f, t is >= 4f and < 4.4f);
                    if (t is >= 4.4f and < 5.3f) s.HookFly = (t - 4.4f) / .9f;
                    if (t < 4.4f) // still on the line, both of them on the rod
                    {
                        (s.Courier, s.Bend) = ("reel", .6f);
                        if (arlo) (s.Arlo, s.ArloX) = ("haul", HaulX);
                    }
                    else if (t < 5.3f) s.Rod = RestRod;
                    else (s.Courier, s.RodDown, s.HookHeld) = ("inspect", true, true);
                    break;
                case Beat.Diving:
                    (s.Rod, s.Dip, s.Sag) = (RestRod, 0, 14);
                    (s.King, s.KingHook) = (new Vector2Int(0, KingDeep + Mathf.RoundToInt(t * 12)), true);
                    if (arlo) s.Arlo = "talk";
                    break;
            }
        }

        // Si Gigi Batu's beat and its seconds now: the fin, the breath, the bite, the fight, the coil and the met sequence,
        // or his getting away (Lepas off the line, Slack after a missed bite); null between his beats.
        (GigiPhase Phase, float T)? GigiNow() => State switch
        {
            Beat.Waiting when breath => (GigiPhase.Breath, tau - (finFrom ?? tau) - GigiFin),
            Beat.Waiting when finFrom is { } came => (GigiPhase.Fin, tau - came),
            Beat.Bite => (GigiPhase.Bite, tau),
            Beat.Fighting => (GigiPhase.Fight, tau),
            Beat.Rising when tau < GigiBeats.Coil => (GigiPhase.Coil, tau),
            Beat.Rising => (GigiPhase.Rise, tau - GigiBeats.Coil),
            Beat.Diving => (hooked ? GigiPhase.Lepas : GigiPhase.Slack, tau),
            _ => null,
        };

        // Si Gigi Batu's beats, as the approved mock poses them (GigiBeats): his swim's wave summed from its speed, the
        // fight's lunge from where the bar's fish is, the float or the line to him, and who does what on the jetty.
        void GigiPose(Shot s)
        {
            if (GigiNow() is not { } now) return;
            var (phase, t) = now;
            var dt = Time.deltaTime * Speed;
            swim += GigiBeats.Speed(phase, t) * dt;
            sinceBite = phase == GigiPhase.Bite ? t : sinceBite + dt; // on through the fight and the coil
            if (phase == GigiPhase.Fight && Bar is { } b)
            {
                var k = b.FishY / (ReelBar.Column - b.FishHeight); // 0 the bar's top (toward the jetty) to 1 its foot
                lungeX.Step(19 - k * 24, 60, 14, dt);
                lungeY.Step(2.4f * Mathf.Sin(tau * 2.55f) + Mathf.Cos(tau * 4.4f), 60, 14, dt);
                pull.Step(b.InZone ? .3f : 1, 40, 12, dt);
            }
            else if (phase is GigiPhase.Bite or GigiPhase.Coil) // still at the float, or slowing back under it to rise
            {
                lungeX.Step(0, 60, 14, dt);
                lungeY.Step(0, 60, 14, dt);
            }
            (s.Gigi, s.GigiT, s.GigiBite, s.GigiSwim, s.GigiLunge) = (phase, t, sinceBite, swim, new Vector2(lungeX.Value, lungeY.Value));
            var c = GigiBeats.Cast(phase, t, pull.Value);
            (s.Courier, s.Frame, s.Strain) = (c.Courier, c.Frame, c.Strain);
            if (arlo) (s.Arlo, s.ArloFrame) = (c.Arlo, c.ArloFrame);
            switch (phase)
            {
                case GigiPhase.Breath: // the sea stopped; the float nibbled at the end
                    s.Dip = t > 2.55f && (int)(t * 14) % 2 == 0 ? 1 : 0;
                    break;
                case GigiPhase.Bite: // the float pulled under, then the line to him
                    (s.Under, s.Dip, s.Sag) = (null, t < .25f ? 3 : null, 0);
                    break;
                case GigiPhase.Fight or GigiPhase.Coil or GigiPhase.Rise or GigiPhase.Lepas: // the line runs to him
                    (s.Under, s.Dip) = (null, null);
                    break;
                case GigiPhase.Slack: // the float bobs back up on the slack line
                    (s.Dip, s.Sag) = (0, 14);
                    break;
            }
        }

        // A later mythic's beat and its seconds now: the sign, the breath, the bite, the fight and the met sequence, or his
        // getting away; null between his beats.
        (MythPhase Phase, float T)? MythNow() => State switch
        {
            Beat.Waiting when breath => (MythPhase.Breath, tau - (signFrom ?? tau) - MythBeats.Sign),
            Beat.Waiting when signFrom is { } came => (MythPhase.Sign, tau - came),
            Beat.Bite => (MythPhase.Bite, tau),
            Beat.Fighting => (MythPhase.Fight, tau),
            Beat.Rising => MythBeats.Met(myth, tau),
            Beat.Diving => (MythPhase.Away, tau),
            _ => null,
        };

        // A later mythic's beats (MythBeats): his shadow's lunge from where the bar's fish is, the float dragged aside or
        // under, the line to him, and who does what on the jetty.
        void MythPose(Shot s)
        {
            if (MythNow() is not { } now) return;
            var (phase, t) = now;
            var dt = Time.deltaTime * Speed;
            if (phase == MythPhase.Fight && Bar is { } b)
            {
                var k = b.FishY / (ReelBar.Column - b.FishHeight);
                lungeX.Step(14 - k * 22, 60, 14, dt);
                lungeY.Step(2 * Mathf.Sin(tau * 2.3f), 60, 14, dt);
                pull.Step(b.InZone ? .3f : 1, 40, 12, dt);
            }
            (s.Myth, s.MythBeat, s.MythT, s.MythLunge) = (myth, phase, t, new Vector2(lungeX.Value, lungeY.Value));
            var c = MythBeats.Cast(phase, MythBeats.React(myth, phase, t), pull.Value, myth.Awe, hooked);
            (s.Courier, s.Frame, s.Strain) = (c.Courier, c.Frame, c.Strain);
            if (arlo) (s.Arlo, s.ArloFrame) = (c.Arlo, c.ArloFrame);
            if (myth == Myths.NagaKabut && phase != MythPhase.Sign) // the float dragged aside in the held breath, not down
                s.Land = new Vector2Int(signLand.x - Pix.Round(14 * Mathf.SmoothStep(0, 1, phase == MythPhase.Breath ? t / MythBeats.Breath : 1)), signLand.y);
            if (myth == Myths.SiMataMalam) // the lantern gutters out in the held breath and stays out till the arms have gone under
                s.LampOut = phase switch
                {
                    MythPhase.Breath => t > 1.2f || (int)(t * 7) % 3 == 0,
                    MythPhase.Bite or MythPhase.Fight or MythPhase.Rise or MythPhase.Gaze => true,
                    MythPhase.Leave => t < 1.6f || t < 2.4f && (int)(t * 7) % 3 == 0,
                    _ => false,
                };
            switch (phase)
            {
                case MythPhase.Bite:
                    (s.Under, s.Dip, s.Sag) = (null, t < .25f ? 3 : null, 0);
                    break;
                case MythPhase.Fight or MythPhase.Rise or MythPhase.Gaze or MythPhase.Leave:
                    (s.Under, s.Dip) = (null, null);
                    break;
                case MythPhase.Away:
                    (s.Dip, s.Sag) = (0, 14);
                    break;
            }
        }

        // Satria's and Arlo's springs pulled to the beat's aims, shoved at its moments, and clamped as the mock clamps them;
        // the rod bent by the line's tension, or straight at its angle once the line is slack.
        void GigiReact(Shot s, GigiPhase phase, float t)
        {
            if (gigiWas == null) (arloX.Value, arloSquash.Value, rodTension.Value, rodAngle.Value) = (GigiBeats.ArloAt, 1, 0, -.55f);
            var kick = GigiBeats.Kick(phase, gigiWas is { } was && was.Phase == phase ? was.T : -1, t);
            gigiWas = (phase, t);
            Springs(s, GigiBeats.Aim(phase, t, pull.Value), kick);
        }

        // A later mythic's beats move the same springs as Si Gigi Batu's.
        void MythReact(Shot s, MythPhase phase, float t)
        {
            if (mythWas == null) (arloX.Value, arloSquash.Value, rodTension.Value, rodAngle.Value) = (GigiBeats.ArloAt, 1, 0, -.55f);
            t = MythBeats.React(myth, phase, t); // his breach at his film's
            var kick = MythBeats.Kick(phase, mythWas is { } was && was.Phase == phase ? was.T : -1, t, myth.Awe, hooked);
            mythWas = (phase, t);
            Springs(s, MythBeats.Aim(phase, t, pull.Value, myth.Awe, hooked), kick);
        }

        void Springs(Shot s, GigiAim a, GigiAim kick)
        {
            var dt = Time.deltaTime;
            var (k, d) = (GigiBeats.Stiff, GigiBeats.Damp);
            (lean.Velocity, squash.Velocity, step.Velocity, arloLean.Velocity) = (lean.Velocity + kick.Lean, squash.Velocity + kick.Squash, step.Velocity + kick.Step, arloLean.Velocity + kick.ArloLean);
            (arloSquash.Velocity, arloX.Velocity, rodTension.Velocity, rodAngle.Velocity) = (arloSquash.Velocity + kick.ArloSquash, arloX.Velocity + kick.ArloX, rodTension.Velocity + kick.RodTension, rodAngle.Velocity + kick.RodAngle);
            lean.Step(a.Lean, k.Lean, d.Lean, dt);
            squash.Step(a.Squash, k.Squash, d.Squash, dt);
            step.Step(a.Step, k.Step, d.Step, dt);
            arloLean.Step(a.ArloLean, k.ArloLean, d.ArloLean, dt);
            arloSquash.Step(a.ArloSquash, k.ArloSquash, d.ArloSquash, dt);
            arloX.Step(a.ArloX, k.ArloX, d.ArloX, dt);
            rodTension.Step(a.RodTension, k.RodTension, d.RodTension, dt);
            rodAngle.Step(a.RodAngle, k.RodAngle, d.RodAngle, dt);
            squash.Value = Mathf.Clamp(squash.Value, GigiBeats.MinSquash, GigiBeats.MaxSquash);
            arloSquash.Value = Mathf.Clamp(arloSquash.Value, GigiBeats.MinSquash, GigiBeats.MaxSquash);
            step.Value = Mathf.Clamp(step.Value, GigiBeats.MinStep, GigiBeats.MaxStep);
            arloX.Value = Mathf.Clamp(arloX.Value, GigiBeats.MinArloX, GigiBeats.MaxArloX);
            (s.CourierLean, s.CourierSquash, s.CourierStep) = (lean.Value, squash.Value, step.Value);
            if (arlo)
            {
                (s.ArloLean, s.ArloSquash, s.ArloX) = (arloLean.Value, arloSquash.Value, Mathf.RoundToInt(arloX.Value));
                if (Mathf.Abs(arloX.Value - a.ArloX) > 2.5f && s.Arlo is not ("startled" or "shield")) (s.Arlo, s.ArloFrame) = ("walk", null); // on his way
            }
            if (rodTension.Value > .05f) (s.Bend, s.Rod) = (Mathf.Clamp01(rodTension.Value), null);
            else (s.Bend, s.Rod) = (null, rodAngle.Value);
        }

        // How Satria and Arlo carry themselves through each beat, as the mock's frame: Satria pitched forward and dragged
        // toward the sea while the fish is free, digging in and leaning back while it is in the zone, heaving it out; Arlo
        // startled by a ★ bite, egging him on through its fight and cheering it out. Every move overshoots a little on a spring.
        void React(Shot s)
        {
            if (gigi && GigiNow() is { } now)
            {
                GigiReact(s, now.Phase, now.T);
                return;
            }
            if (myth != null && MythNow() is { } mn)
            {
                MythReact(s, mn.Phase, mn.T);
                return;
            }
            (gigiWas, mythWas, lungeX, lungeY, pull) = (null, null, default, default, default); // nothing of him carried to the next cast
            float t = Time.time, cl = 0, ct = 0, al = 0;
            switch (State)
            {
                case Beat.Waiting when !dozing:
                    cl = Mathf.Sin(t * 1.3f) * .6f;
                    break;
                case Beat.Bite when !dozing:
                    (cl, ct) = (3, 2);
                    if (rare && arlo) (s.Arlo, al) = ("shocked", -3);
                    break;
                case Beat.Fighting:
                    var calm = Bar is not { InZone: false };
                    ct = calm ? -2 : rare ? 5 : 3;
                    cl = calm ? -3 - 1.6f * Mathf.Abs(Mathf.Sin(t * 9)) : 4 + Mathf.Sin(t * 31) * .9f;
                    if (leapT != null) cl += 2;
                    s.Strain = !calm;
                    if (rare && arlo) (s.Arlo, al) = ("talk", Mathf.Sin(t * 7) * 1.5f);
                    break;
                case Beat.Landing when !dozing:
                    (ct, cl) = (tau < .35f ? -6 : -1, tau < .4f ? -7 : -1);
                    if (rare && arlo) s.Arlo = "cheer";
                    break;
                case Beat.Card:
                    (cl, al) = (-1 + Mathf.Sin(t * 5) * .8f, Mathf.Sin(t * 8) * 1.3f);
                    break;
                case Beat.Ready when lost && tau < 1.2f: // it got away
                    (s.Courier, cl) = ("tired", 3);
                    break;
            }
            var dt = Time.deltaTime;
            lean.Step(cl, 130, 11, dt);
            squash.Step(1, 240, 12, dt);
            step.Step(ct, 90, 12, dt);
            arloLean.Step(al, 130, 11, dt);
            (s.CourierLean, s.CourierSquash, s.CourierStep, s.ArloLean) = (lean.Value, squash.Value, step.Value, arlo ? arloLean.Value : 0);
        }

        // the fish under the water where it is on the bar: up the bar is toward the jetty
        Vector2Int Under()
        {
            var (y, h) = Bar is { } b ? (b.FishY, b.FishHeight) : (30f, 5);
            return new(shot.Land.x + 8 - Mathf.RoundToInt(y / (ReelBar.Column - h) * 36), shot.Land.y + 4 + Mathf.RoundToInt(Mathf.Sin(Time.time * 3.7f) * 2));
        }

        // the held fish slaps one way or the other every 1.2-2.2 s, curling to half a radian and back over 0.3 s
        float Flop()
        {
            var now = Time.time;
            if (now >= nextFlop) (flopAt, nextFlop, flopWay) = (now, now + Mathf.Lerp(1.2f, 2.2f, Pix.Hash(now)), Pix.Hash(now * 3.1f) < .5f ? -1 : 1);
            var k = (now - flopAt) / .3f;
            return k < 1 ? flopWay * .5f * Mathf.Sin(k * Mathf.PI) : 0;
        }

        internal static float Ease(float u) => 1 - Mathf.Pow(1 - u, 3);

        // the fish to bite: the test's pick, or the table's
        Species NextFish()
        {
            var fish = NextBite != null ? FishData.Get(NextBite) : FishTable.Bite(Catches.Bait, Game.Phase, Main.Raining, dozing, rng);
            NextBite = null;
            return fish;
        }

        float Range(Vector2 r) => Mathf.Lerp(r.x, r.y, (float)rng.NextDouble());

        // ---- the input: Space or a click; any key or click wakes a dozing Satria and does nothing else
        bool Pressed => !woke && (Controls.Interact || Controls.Click);
        bool Leaving => !woke && Controls.Cancel;

        static bool AnyInput => Keyboard.current?.anyKey.wasPressedThisFrame == true ||
                                Mouse.current is { } m && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame);

        // ---- the layout, the catch and Arlo's words
        /// <summary>Lays the view out on a canvas of this size: the scene at the largest whole scale, in the middle.</summary>
        public void Fit(Vector2 view)
        {
            laidOut = view;
            scale = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(view.x / FishingScene.W, view.y / FishingScene.H)));
            var size = new Vector2(FishingScene.W, FishingScene.H) * scale;
            area = new Rect(Mathf.Round((view.x - size.x) / 2), Mathf.Round((view.y - size.y) / 2), size.x, size.y);
            Look.Place(shade.rectTransform, new Rect(Vector2.zero, view));
            layers.Fit(area, scale);
            Look.Move(bubble.rectTransform, area.position + Vector2.one * Margin);
            if (Gift != null) LayGift();
            Hints(keep.gameObject.activeSelf);
        }

        // The keys in one row on a card at the foot of the scene: Space (or K while a catch is up) and Esc.
        void Hints(bool keeping)
        {
            keep.gameObject.SetActive(keeping);
            cast.gameObject.SetActive(!keeping);
            var first = keeping ? keep : cast;
            Look.Move(first, new Vector2(Margin, 3));
            Look.Move(leave, new Vector2(Margin + first.sizeDelta.x + 24, 3));
            var w = Margin + first.sizeDelta.x + 24 + leave.sizeDelta.x + Margin;
            Look.Place(hints, new Rect(Mathf.Round(area.center.x - w / 2), area.yMax - Margin - first.sizeDelta.y - 6, w, first.sizeDelta.y + 6));
        }

        // A new or ★ fish: a paper tag hangs from it (NEW! stamped on the first one) and a spark flies into the journal.
        // Any other catch: its name and size rise off it and fade. K keeps the fish while none is kept.
        void ShowCatch(Species fish, FishSize size, int cm, Morph morph)
        {
            var words = fish.Star == 0 ? Lang.F("{0} cm", cm)
                : morph == Morph.Normal ? Lang.F("{0} cm · {1}", cm, Lang.T(SizeWords[size]))
                : Lang.F("{0} cm · {1} · {2}", cm, Lang.T(SizeWords[size]), Lang.T(MorphWords[morph]));
            if (moment)
            {
                Look.SetText(tagName, fish.Name);
                Look.SetText(tagSize, words);
                var w = Mathf.Max(Look.Width(tagName), Look.Width(tagSize)) + 2 * Margin;
                Look.Resize(tag, new Vector2(w, 36));
                stamp.gameObject.SetActive(false);
                tag.gameObject.SetActive(true);
                pin.gameObject.SetActive(true);
            }
            else if (dozing) // in the film it is a subtitle, from the catch till shortly into the release
                (subText, subLeft) = ("+ " + Lang.T(fish.Name) + "  " + words, RiseSeconds + 20 / 12f);
            else Rise("+ " + Lang.T(fish.Name) + "  " + words);
            Hints(!dozing && Catches.Kept == null);
        }

        // the catch's line, rising over the fish in Satria's hand
        void Rise(string line)
        {
            rise.text = line;
            Look.Resize(rise.rectTransform, new Vector2(Look.Width(rise) + 4, Look.FontSize * 2 + 4));
            rise.gameObject.SetActive(true);
        }

        void HideCatch()
        {
            foreach (var part in catchParts) part.gameObject.SetActive(false);
            if (keep && keep.gameObject.activeSelf) Hints(false);
        }

        // The catch's moment by the clock of its beat: the tag drops and swings to rest, NEW! thumps on, the spark arcs
        // into the journal in the corner, which hops; or the line rises and fades.
        void AnimateCatch()
        {
            var fish = scene.HeldAt;
            var top = area.position + new Vector2(fish.xMax + 2, fish.y + 4) * scale; // the canvas point beside the fish
            if (!moment)
            {
                var r = Ease(Mathf.Min(1, tau / RiseSeconds));
                Look.Move(rise.rectTransform, area.position + new Vector2((fish.x + fish.xMax) / 2f, fish.y) * scale
                                              - new Vector2(rise.rectTransform.sizeDelta.x / 2, rise.rectTransform.sizeDelta.y + 2 + 10 * r));
                rise.color = new Color(rise.color.r, rise.color.g, rise.color.b, Mathf.Clamp01((RiseSeconds - tau) / .4f));
                return;
            }
            var drop = Ease(Mathf.Min(1, tau / .35f));
            var swing = Mathf.Round(Mathf.Sin(tau * 7) * Mathf.Exp(-tau * 2.2f) * 3);
            var at = top + new Vector2(10, 2 + 6 * drop + swing);
            Look.Move(tag, at);
            Look.Place(pin, new Rect(top.x, top.y + 2, at.x - top.x, 1)); // the string from the fish to the tag's hole
            if (isNew && tau > .45f)
            {
                if (!stamp.gameObject.activeSelf)
                {
                    stamp.gameObject.SetActive(true);
                    Sound.Play("chime");
                }
                var k = 1 + 1.2f * Mathf.Max(0, 1 - (tau - .45f) / .18f);
                Look.Place(stamp.rectTransform, new Rect(tag.sizeDelta.x - 34, -14, 64, Look.FontSize * 2 + 4));
                stamp.rectTransform.localScale = Vector3.one * k;
                stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, 10);
            }
            var corner = new Vector2(area.xMax - Margin - book.rectTransform.sizeDelta.x, area.yMax - Margin - book.rectTransform.sizeDelta.y);
            book.gameObject.SetActive(tau > .6f);
            var f = (tau - 1.9f) / .7f;
            spark.gameObject.SetActive(f is > 0 and < 1);
            if (f is > 0 and < 1)
            {
                var from = area.position + new Vector2(fish.center.x, fish.center.y) * scale;
                var p = Vector2.Lerp(from, corner + book.rectTransform.sizeDelta / 2, Ease(f)) - new Vector2(0, Mathf.Sin(f * Mathf.PI) * 40);
                Look.Move(spark.rectTransform, p - spark.rectTransform.sizeDelta / 2);
            }
            var hop = f is >= 1 and < 1.4f ? Mathf.Round(Mathf.Sin((f - 1) / .4f * Mathf.PI) * 4) : 0;
            Look.Move(book.rectTransform, corner - new Vector2(0, hop));
        }

        // Arlo says a line for the moment, when he is here, has been quiet a while, no fish is fighting and Senandung
        // Senja is not off the jetty's end (he listens to her).
        bool Say(JettyMoment moment)
        {
            if (!arlo || Talk == null || sinceTalk < TalkGap || State == Beat.Fighting || Singer != null) return false;
            var line = Talk(moment);
            if (string.IsNullOrEmpty(line)) return false;
            Speak(line);
            return true;
        }

        // Arlo (or Senandung Senja) says this line now, in his bubble (or the film's subtitle while Satria dozes).
        void Speak(string line, string who = null)
        {
            (Line, spoken, typed) = (line, Lang.T(line), 0);
            (speaker, voice) = who == null ? (Speaker, "arlo") : ($"<color=#b0487a>{Lang.T(who)}:</color> ", "senandung");
            if (dozing) // in the film his words are a subtitle, not a bubble
            {
                (subText, subLeft, sinceTalk) = ((who == null ? "Arlo" : Lang.T(who)) + ": " + spoken, TalkSeconds + spoken.Length / TypeSpeed, 0);
                return;
            }
            words.text = speaker + spoken; // sized for the whole line, then typed out
            Look.Place(bubble.rectTransform, new Rect(area.x + Margin, area.y + Margin, BubbleWidth, Mathf.Ceil(words.preferredHeight) + 10));
            words.text = speaker;
            bubble.gameObject.SetActive(true);
            (sinceTalk, talkLeft) = (0, TalkSeconds + spoken.Length / TypeSpeed);
        }
    }
}
