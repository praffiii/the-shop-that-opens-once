using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Shop.Tests
{
    /// <summary>
    /// Si Gigi Batu's part of the post-game: Father's brass hook tied back on his rod, the first time Satria fishes with
    /// both, which opens the deep-sea mythics.
    /// </summary>
    public sealed class SiGigiBatuTest
    {
        [Test]
        public void TheHookIsFittedOnceOnFathersRod() => RajaMuaraTest.Saved(() =>
        {
            void Ready()
            {
                Catches.Raw = null;
                Game.StartChapter(Game.PostGame, Phase.Night);
                Catches.GiveRod(Game.Day - 1);
                if (!Game.Bag.Contains(RajaMuara.Hook)) Game.Bag.Add(RajaMuara.Hook); // the chapter keeps the bag
            }
            void Breaks(string what, System.Action change)
            {
                Ready();
                change();
                Assert.IsFalse(SiGigiBatu.FitDue, what);
            }
            Ready();
            Assert.IsTrue(SiGigiBatu.FitDue, "Father's rod chosen and the hook in the bag");
            Breaks("only in the post-game", () => Game.StartChapter(7, Phase.Night));
            Breaks("only on Father's rod", () => Catches.Rod = "bambu");
            Breaks("only with the hook", () => Game.Bag.Remove(RajaMuara.Hook));
            Breaks("only once", () => Catches.FitHook(Game.Day - 1));
        });

        [Test]
        public void HeRisesOnlyWhenEveryConditionHolds() => RajaMuaraTest.Saved(() =>
        {
            var sky = Sky.Now;
            try
            {
                void Ready()
                {
                    Catches.Raw = null;
                    Game.StartChapter(Game.PostGame, Phase.Night);
                    while (!Almanac.HighTide(Game.Day)) Game.Day++;
                    Catches.GiveRod(Game.Day - 1);
                    Catches.FitHook(Game.Day - 1);
                    Catches.Keep("belanak");
                    Catches.Bait = Bait.Ikan;
                    Sky.Show(WeatherMix.Of(Weather.Storm), Vector2.zero);
                }
                void Breaks(string what, System.Action change, bool dozing = false)
                {
                    Ready();
                    change();
                    Assert.IsFalse(SiGigiBatu.Rises(dozing), what);
                }
                Ready();
                Assert.IsTrue(SiGigiBatu.Rises(false), "every condition holds");
                Ready();
                Game.Phase = Phase.Dusk;
                Assert.IsTrue(SiGigiBatu.Rises(false), "from dusk");
                Breaks("only in the post-game", () => Game.StartChapter(7, Phase.Night));
                Breaks("not in the morning", () => Game.Phase = Phase.Morning);
                Breaks("not at midday", () => Game.Phase = Phase.Midday);
                Breaks("only in a storm", () => Sky.Show(WeatherMix.Of(Weather.Drizzle), Vector2.zero));
                Breaks("only at high tide", () => Game.Day++);
                Breaks("only with the hook fitted", () =>
                {
                    Catches.Raw = null;
                    Catches.GiveRod(Game.Day - 1);
                    Catches.Keep("belanak");
                    Catches.Bait = Bait.Ikan;
                });
                Breaks("only on Father's rod", () => Catches.Rod = "bambu");
                Breaks("not on worms", () => Catches.Bait = Bait.Cacing);
                Breaks("only while the whole fish is kept", () => Catches.Keep(null));
                Breaks("only with Satria awake", () => { }, dozing: true);
                Breaks("only till he is met", () => Catches.Meet(SiGigiBatu.Id, Game.Day - 1));
                Breaks("not again the day he got away", () => Catches.Escape(Game.Day));
                Ready();
                Catches.Escape(Game.Day - 1);
                Assert.IsTrue(SiGigiBatu.Rises(false), "another storm at high tide, he comes again");
            }
            finally { Sky.Show(sky, Vector2.zero); }
        });

        [Test]
        public void CalmTakesTheRainAway()
        {
            var storm = FishLight.Now(Phase.Night, 0, WeatherMix.Of(Weather.Storm), 4);
            Assert.Greater(FishingScene.Drops(storm, 0), 0);
            Assert.AreEqual(0, FishingScene.Drops(storm, 1));
            Assert.That(FishingScene.Drops(storm, .5f), Is.InRange(1, FishingScene.Drops(storm, 0) - 1));
        }

        [Test]
        public void CalmStillsTheStormSea()
        {
            var (scene, shot, storm) = (new FishingScene(), new Shot(), FishLight.Now(Phase.Night, 0, WeatherMix.Of(Weather.Storm), 4));
            int Colours(float calm)
            {
                shot.Clear();
                shot.Calm = calm;
                scene.Draw(shot, storm, "ayah", "merahputih", 0);
                var p = scene.Texture.GetPixels32(); // the scene is drawn top row first
                var seen = new HashSet<Color32>();
                for (var y = 136; y < FishingScene.H; y++) // the sea below the water line
                    for (var x = 0; x < FishingScene.W; x++) seen.Add(p[y * FishingScene.W + x]);
                return seen.Count;
            }
            Assert.Less(Colours(1), Colours(0) / 2, "glassy: the swell's lit faces, dark backs and foam gone");
        }

        // one frame of him: his beat at t seconds into it, under the given light (night storm by default), the rod at rest
        static Color32[] Drawn(FishingScene scene, GigiPhase? phase, float t, FishLight? light = null, System.Action<Shot> also = null)
        {
            var shot = new Shot();
            shot.Clear();
            (shot.Gigi, shot.GigiT, shot.GigiSwim, shot.Rod, shot.Land) = (phase, t, t * 2.4f, FishingView.RestRod, new Vector2Int(262, 147));
            also?.Invoke(shot);
            scene.Draw(shot, light ?? FishLight.Now(Phase.Night, 0, WeatherMix.Of(Weather.Clear), 4), "ayah", "merahputih", 0);
            return scene.Texture.GetPixels32();
        }

        [Test]
        public void TheEyeFillsTheFrame()
        {
            var r = GigiBeats.EyeIn + .5f;
            var p = Drawn(new FishingScene(), GigiPhase.Rise, r);
            var (art, tex) = (Art.Json("fish/gigi_gaze"), Art.Texture("fish/gigi_gaze"));
            var (eye, w, h) = (tex.GetPixels32(), (int)art["w"], (int)art["h"]); // the strip bottom row first
            var (frame, dy) = (FishingScene.GazeFrame(r), Pix.Round(Mathf.Sin(.5f * 1.45f) * 1.6f));
            var streams = new HashSet<int> { 78, 134, 220, 276, 56, 258, 108, 181 }; // water running down his brow, the lamp's glint
            for (var y = 0; y < FishingScene.H; y++)
                for (var x = 0; x < FishingScene.W; x++)
                {
                    if (streams.Contains(x)) continue;
                    var ly = y - (int)art["y"] - dy;
                    Assert.AreEqual(eye[(h - 1 - ly) * tex.width + frame * w + x], p[y * FishingScene.W + x], $"({x}, {y})");
                }
        }

        [Test]
        public void TheEyeCutDipsThroughDark()
        {
            var scene = new FishingScene();
            var dark = Drawn(scene, GigiPhase.Rise, GigiBeats.EyeIn + .12f);
            var ink = new Color32(42, 27, 34, 255);
            for (var i = 0; i < dark.Length; i++) Assert.AreEqual(ink, dark[i], $"pixel {i}: the cut is dark between him and his eye");
            var before = Drawn(scene, GigiPhase.Rise, GigiBeats.EyeIn - .01f);
            Assert.Greater(System.Array.FindAll(before, c => !c.Equals(ink)).Length, before.Length / 2, "not dark before the cut");
        }

        [Test]
        public void TheHookStaysOnTheSlackLine()
        {
            // at midday: the lamp's glow, which flickers on the clock, is out
            var (scene, noon) = (new FishingScene(), FishLight.Now(Phase.Midday, 0, WeatherMix.Of(Weather.Clear), 4));
            var bare = Drawn(scene, null, 0, noon);
            var (art, tex) = (Art.Json("fish/gigi_hook"), Art.Texture("fish/gigi_hook").GetPixels32());
            int w = (int)art["w"], h = (int)art["h"];
            foreach (var r in new[] { GigiBeats.FadeEnd - .3f, GigiBeats.FadeEnd + .5f }) // as the tail fades, and after
            {
                var p = Drawn(scene, GigiPhase.Rise, r, noon);
                var end = FishingScene.FreeHook(r - GigiBeats.SinkFrom - .42f);
                int x0 = Pix.Round(end.x) + (int)art["x"] - (int)art["at"][0], y0 = Pix.Round(end.y) + (int)art["y"] - (int)art["at"][1];
                int painted = 0, shows = 0;
                for (var y = 0; y < h; y++)
                    for (var x = 0; x < w; x++)
                    {
                        if (tex[(h - 1 - y) * w + x].a < 128) continue;
                        painted++;
                        var i = (y0 + y) * FishingScene.W + x0 + x;
                        if (!p[i].Equals(bare[i])) shows++;
                    }
                Assert.Greater(painted, 5);
                Assert.GreaterOrEqual(shows, painted * .8f, $"Father's hook on the slack line at {r} s");
            }
        }

        [Test]
        public void TheJettyStandsInFrontOfHim()
        {
            var scene = new FishingScene();
            var (bare, under) = (Drawn(scene, null, 0), Drawn(scene, GigiPhase.Breath, 2.5f));
            var post = 125 * FishingScene.W + 194; // the jetty's end post, in the water, inside his shape
            Assert.AreEqual(bare[post], under[post], "the post stands in front of him");
            var changed = 0;
            for (var i = 0; i < bare.Length; i++) if (!bare[i].Equals(under[i])) changed++;
            Assert.Greater(changed, 1000, "his shape darkens the sea round it");
        }

        [Test]
        public void TheShadowStaysInTheSea()
        {
            var scene = new FishingScene();
            static void NoRod(Shot s) => s.Rod = null; // the line to him rises through the sky by design
            var bare = Drawn(scene, null, 0, also: NoRod);
            // the fin and the jerk's spray rise above the sea by design (and the bloom round them); the shadow never does
            foreach (var (phase, top) in new[] { (GigiPhase.Breath, 100), (GigiPhase.Fight, 100), (GigiPhase.Coil, 100), (GigiPhase.Slack, 100), (GigiPhase.Fin, 66), (GigiPhase.Lepas, 66) })
                foreach (var t in new[] { .3f, .7f, 1.6f })
                {
                    var p = Drawn(scene, phase, t, also: NoRod);
                    for (var i = 0; i < top * FishingScene.W; i++) Assert.AreEqual(bare[i], p[i], $"{phase} at {t} s: ({i % FishingScene.W}, {i / FishingScene.W})");
                }
        }

        [Test]
        public void TheFightGoesOnFromTheBite()
        {
            // a bite answered at 0.3 s: the fight's first frame is the bite's last, its wave, churn and spray going on
            var scene = new FishingScene();
            var bite = Drawn(scene, GigiPhase.Bite, .3f, also: s => s.GigiBite = .3f);
            var fight = Drawn(scene, GigiPhase.Fight, 0, also: s => (s.GigiBite, s.GigiSwim) = (.3f, .3f * 2.4f));
            CollectionAssert.AreEqual(bite, fight);
        }

        [Test]
        public void ClearForgetsHim()
        {
            var shot = new Shot { Gigi = GigiPhase.Rise, GigiT = 3, GigiBite = 2, GigiSwim = 9, GigiLunge = new Vector2(4, 2), ArloSquash = .8f };
            shot.Clear();
            Assert.IsNull(shot.Gigi);
            Assert.AreEqual(0, shot.GigiT);
            Assert.AreEqual(0, shot.GigiBite);
            Assert.AreEqual(0, shot.GigiSwim);
            Assert.AreEqual(Vector2.zero, shot.GigiLunge);
            Assert.AreEqual(1, shot.ArloSquash);
        }

        [Test]
        public void HeDrawsWithinTheFrameBudget()
        {
            var (scene, shot, night) = (new FishingScene(), new Shot(), FishLight.Now(Phase.Night, 0, WeatherMix.Of(Weather.Clear), 4));
            double Mean(GigiPhase? phase)
            {
                var watch = new System.Diagnostics.Stopwatch();
                for (var i = 0; i < 240; i++)
                {
                    shot.Clear();
                    (shot.Land, shot.Gigi, shot.GigiT, shot.GigiSwim, shot.Rod) = (new Vector2Int(262, 147), phase, i / 60f * (phase == GigiPhase.Rise ? 12 / 4f : 1), i / 25f, FishingView.RestRod);
                    watch.Start();
                    scene.Draw(shot, night, "ayah", "merahputih", 1 / 60f);
                    watch.Stop();
                }
                return watch.Elapsed.TotalMilliseconds / 240;
            }
            Mean(GigiPhase.Rise); // warm the art and the JIT
            var bare = Mean(null);
            foreach (var phase in new[] { GigiPhase.Rise, GigiPhase.Fight, GigiPhase.Fin })
            {
                var ms = Mean(phase);
                Debug.Log($"Si Gigi Batu {phase}: {ms:F2} ms a frame, bare {bare:F2} ms");
                Assert.LessOrEqual(ms, bare * 1.5 + 2, phase.ToString());
            }
        }

        [Test]
        public void TheCastHasItsNewPoses()
        {
            var chars = Art.Json("chars/chars")["chars"];
            foreach (var (id, pose, frames, fps) in new[]
                     {
                         ("courier", "knocked", 2, 2), ("courier", "rise", 2, 3), ("courier", "shield", 2, 4),
                         ("arlo", "startled", 2, 5), ("arlo", "shield", 2, 4),
                     })
            {
                var info = chars[id]["poses"][pose];
                Assert.IsNotNull(info, $"{id} {pose}");
                Assert.AreEqual(frames, (int)info["frames"], $"{id} {pose} frames");
                Assert.AreEqual(fps, (int)info["fps"], $"{id} {pose} fps");
                Assert.IsNotNull(info["hand"], $"{id} {pose} hand");
            }
            Assert.IsNotNull(chars["arlo"]["poses"]["shocked"], "Raja Muara's and the ★ fish's bites keep shocked");
        }

        [Test]
        public void HisBeatsPoseTheCastAsTheMock()
        {
            void Is(GigiPhase phase, float t, string courier, string arlo, float pull = 0, bool? strain = null)
            {
                var c = GigiBeats.Cast(phase, t, pull);
                Assert.AreEqual(courier, c.Courier, $"Satria at {phase} {t}");
                if (arlo != null) Assert.AreEqual(arlo, c.Arlo, $"Arlo at {phase} {t}");
                if (strain is { } s) Assert.AreEqual(s, c.Strain, $"straining at {phase} {t}");
            }
            Is(GigiPhase.Fin, 1, "idle", "startled");
            Is(GigiPhase.Breath, .5f, "idle", "talk");
            Is(GigiPhase.Bite, .2f, "reel", "startled");
            Is(GigiPhase.Fight, 2, "reel", "haul", .8f, true);
            Is(GigiPhase.Rise, .7f, "slip", "startled");
            Is(GigiPhase.Rise, 1.2f, "knocked", "startled");
            Is(GigiPhase.Rise, 7, "knocked", null);
            Is(GigiPhase.Rise, 8, "rise", "talk");
            Is(GigiPhase.Rise, 9, "idle", null);
            Is(GigiPhase.Rise, 10.5f, "shield", "shield");
            Is(GigiPhase.Rise, 12, "tired", "talk");
            Is(GigiPhase.Lepas, .1f, "slip", "startled");
            Is(GigiPhase.Lepas, 1.5f, "tired", "idle");
            Is(GigiPhase.Slack, .1f, "tired", null);
            Assert.AreNotEqual("startled", GigiBeats.Cast(GigiPhase.Slack, .1f, 0).Arlo, "nothing was hooked: no start");
        }

        [Test]
        public void TheSwimNeverJumps()
        {
            const float dt = 1 / 240f;
            foreach (var fight in new[] { .5f, 4, 30 })
                foreach (var away in new[] { false, true })
                {
                    var path = new List<(GigiPhase, float)> { (GigiPhase.Fin, 6), (GigiPhase.Breath, 3), (GigiPhase.Bite, 1), (GigiPhase.Fight, fight) };
                    if (away) path.Add((GigiPhase.Lepas, GigiBeats.Lepas));
                    else path.AddRange(new[] { (GigiPhase.Coil, GigiBeats.Coil), (GigiPhase.Rise, GigiBeats.Card) });
                    float last = -1;
                    foreach (var (phase, length) in path)
                        for (var t = 0f; t < length; t += dt)
                        {
                            var v = GigiBeats.Speed(phase, t);
                            Assert.IsFalse(float.IsNaN(v) || v < 0, $"{phase} {t}: {v}");
                            if (last >= 0) Assert.LessOrEqual(Mathf.Abs(v - last), 9.4f * dt * 60, $"{phase} {t}: the wave's speed jumps from {last} to {v}");
                            last = v;
                        }
                }
            Assert.AreEqual(GigiBeats.Speed(GigiPhase.Bite, 1), GigiBeats.Speed(GigiPhase.Fight, 0), "the bite ramps up to the fight's speed");
            Assert.AreEqual(GigiBeats.Speed(GigiPhase.Coil, GigiBeats.Coil), GigiBeats.Speed(GigiPhase.Rise, 0), "the coil slows to the rise's");
        }

        [Test]
        public void TheJawsAndTailShakeTheFrame()
        {
            Assert.AreEqual(0, GigiBeats.Shake(GigiPhase.Rise, 5));
            float Most(float from) { var m = 0f; for (var t = from; t < from + .1f; t += .01f) m = Mathf.Max(m, Mathf.Abs(GigiBeats.Shake(GigiPhase.Rise, t))); return m; }
            Assert.Greater(Most(GigiBeats.SnapEnd), .5f, "the jaws slam");
            Assert.Greater(Most(GigiBeats.TailEnd - .05f), .5f, "the tail slaps the sea");
            Assert.AreEqual(0, GigiBeats.Shake(GigiPhase.Rise, GigiBeats.FadeEnd));
        }

        [Test]
        public void WithoutArloOnlySatriaPlays()
        {
            foreach (GigiPhase phase in System.Enum.GetValues(typeof(GigiPhase)))
                for (var t = 0f; t < 13; t += .05f)
                {
                    var x = GigiBeats.Aim(phase, t, t % 1).ArloX;
                    Assert.That(x, Is.InRange(100f, 170f), $"Arlo's feet at {phase} {t}");
                }
        }

        [Test]
        public void HisLayersAndSoundsAreExported()
        {
            foreach (var layer in new[] { "head", "dorsal", "gaze", "lobe", "hook" })
            {
                var path = "fish/gigi_" + layer;
                Assert.IsTrue(Art.HasJson(path), path);
                var (j, tex) = (Art.Json(path), Art.Texture(path));
                Assert.AreEqual((int)j["frames"] * (int)j["w"], tex.width, $"{path}: its frames side by side");
                Assert.AreEqual((int)j["h"], tex.height, path);
                Assert.IsNotNull(j["x"], path);
                Assert.IsNotNull(j["y"], path);
            }
            var head = Art.Json("fish/gigi_head");
            Assert.AreEqual(19, ((Newtonsoft.Json.Linq.JArray)head["steps"]).Count, "his jaw's shut and gill steps");
            Assert.IsNotNull(head["corner"], "where the line and the brass hook sit in his jaw");
            var gaze = Art.Json("fish/gigi_gaze");
            Assert.AreEqual(FishingScene.W, (int)gaze["w"], "the eye fills the frame");
            Assert.GreaterOrEqual((int)gaze["h"] + (int)gaze["y"], FishingScene.H, "and its bob never shows the frame under it");
            Assert.AreEqual(22, (int)gaze["frames"], "8 pupil steps, then 14 of the membrane");
            Assert.Greater(((Newtonsoft.Json.Linq.JArray)Art.Json("fish/gigi_lobe")["angles"]).Count, 30, "the tail's sweep steps a pixel at a time");
            Assert.IsFalse(Art.HasJson("fish/gigi_shadow"), "the old strips are gone");
            Assert.IsNotNull(Art.Texture("fish/gigi_tooth"));
            foreach (var clip in new[] { "gigi_thrum", "gigi_surge", "gigi_jaws" })
                Assert.IsNotNull(Resources.Load<AudioClip>("Art/sound/" + clip), clip);
        }

        [Test]
        public void EveryHookLineHasItsIndonesian()
        {
            var language = Lang.Current;
            try
            {
                Lang.Current = 1;
                Lang.Missing.Clear();
                var (title, line, footer) = SiGigiBatu.FitCard;
                foreach (var words in new[] { title, line, footer, SiGigiBatu.Fitted, SiGigiBatu.HookedRod }) Lang.T(words);
                foreach (var words in SiGigiBatu.Tale) Lang.T(words);
                foreach (var words in new[] { SiGigiBatu.Fin, SiGigiBatu.Breath, SiGigiBatu.Jaws, SiGigiBatu.Leaving, SiGigiBatu.MetCard.Title, SiGigiBatu.MetCard.Line, SiGigiBatu.MetCard.Footer }) Lang.T(words);
                CollectionAssert.IsEmpty(Lang.Missing);
            }
            finally { Lang.Current = language; }
        }

        // Raja Muara met yesterday, so the hook is in the bag, and Father's rod his since then and chosen
        static void Hooked()
        {
            Catches.GiveRod(Game.Day - 1);
            Catches.Meet(RajaMuara.Id, Game.Day - 1);
            RajaMuara.KeepHook();
        }

        // how many frames a gift card showed till the wait began
        static async Awaitable<int> GiftsTillTheWait(Main main)
        {
            var gifts = 0;
            await FishingTest.Open(main);
            while (main.Fishing.State is not FishingView.Beat.Waiting)
            {
                if (main.Fishing.Gift != null) gifts++;
                await Awaitable.NextFrameAsync();
            }
            return gifts;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheFirstCastFitsTheHook() => FishingTest.Run(async main =>
        {
            Main.Auto = false; // the card waits for Space
            Hooked();
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.Gift == SiGigiBatu.FitCard.Title, "the fitting card");
            Assert.AreEqual(Game.Day, Catches.HookDay, "fitted before the card, so a quit on it still counts");
            Assert.AreEqual(SiGigiBatu.Fitted, main.Fishing.Line, "Arlo says it");
            Assert.AreEqual(FishingView.Beat.Telling, main.Fishing.State, "nothing comes to the float meanwhile");
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Waiting, "the wait after it");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheHookIsFittedOnlyOnce() => FishingTest.Run(async main =>
        {
            Hooked();
            Catches.FitHook(Game.Day - 1);
            Assert.AreEqual(0, await GiftsTillTheWait(main));
            Assert.AreEqual(Game.Day - 1, Catches.HookDay);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator AnotherRodFitsNothing() => FishingTest.Run(async main =>
        {
            Hooked();
            Catches.Rod = "bambu";
            Assert.AreEqual(0, await GiftsTillTheWait(main));
            Assert.AreEqual(0, Catches.HookDay, "it waits for Father's rod");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheCardWaitsForTheWave() => FishingTest.Run(async main =>
        {
            Main.Auto = false;
            Time.captureDeltaTime = .1f; // slow frames: the float lands while the opening wave is still crossing
            Hooked();
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.Gift != null, "the fitting card");
            Assert.IsTrue(FishingTest.Node(main, "shade").GetComponent<UnityEngine.UI.Image>().enabled, "the wave has gone before the card holds the view still");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheCardFadesOutWhenDismissed() => FishingTest.Run(async main =>
        {
            Main.Auto = false;
            Hooked();
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.Gift != null, "the fitting card");
            Time.captureDeltaTime = .02f; // even frames, so the fade is seen part way
            var fade = FishingTest.Node(main, "gift").GetComponent<CanvasGroup>();
            await FishingTest.Until(() => fade.alpha >= 1, "the card faded in");
            await FishingTest.Press(Key.Space);
            Assert.That(fade.alpha, Is.InRange(.01f, .99f), "fading out, not gone in a frame");
            Assert.IsNotNull(main.Fishing.Gift, "still the card while it fades");
            var end = Time.time + .6f;
            await FishingTest.Until(() => main.Fishing.Gift == null, "the card gone");
            Assert.Less(Time.time, end, "gone within 0.6 s");
            Time.captureDeltaTime = 0;
        });

        [Test]
        public void TheTaleIsDueTheDayAfterTheFitting() => RajaMuaraTest.Saved(() =>
        {
            void Ready()
            {
                Catches.Raw = null;
                Game.StartChapter(Game.PostGame, Phase.Dusk);
                Catches.FitHook(Game.Day - 1);
            }
            void Breaks(string what, System.Action change, bool arlo = true, bool dozing = false)
            {
                Ready();
                change();
                Assert.IsFalse(SiGigiBatu.TaleDue(arlo, dozing), what);
            }
            Ready();
            Assert.IsTrue(SiGigiBatu.TaleDue(true, false), "the day after the fitting, Arlo here, Satria awake");
            Breaks("not without Arlo", () => { }, arlo: false);
            Breaks("not while Satria dozes", () => { }, dozing: true);
            Breaks("not on the fitting day", () => { Catches.Raw = null; Catches.FitHook(Game.Day); });
            Breaks("not before the hook is fitted", () => Catches.Raw = null);
            Breaks("only in the post-game", () => Game.StartChapter(7, Phase.Dusk));
            Breaks("once", Catches.TellTale);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheTaleIsToldAfterTheFirstCast() => FishingTest.Run(async main =>
        {
            Main.Auto = false; // the talk box waits for Space
            var said = new List<string>();
            main.Talk.Said += said.Add;
            try
            {
                Hooked();
                Catches.FitHook(Game.Day - 1);
                await FishingTest.Open(main);
                await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Telling && main.Talk.Open, "Arlo telling the tale");
                Assert.IsNull(main.Fishing.Biting, "no fish comes while he talks");
                await FishingTest.Press(Key.Escape);
                Assert.IsTrue(main.Fishing.Open, "Esc waits for the tale's end");
                await RajaMuaraTest.Through(main);
                CollectionAssert.AreEqual(SiGigiBatu.Tale, said);
                Assert.IsTrue(Catches.ToldGigi);
                await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Waiting, "the wait after it");
            }
            finally { main.Talk.Said -= said.Add; }
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheTaleIsToldOnce() => FishingTest.Run(async main =>
        {
            Hooked();
            Catches.FitHook(Game.Day - 1);
            Catches.TellTale();
            var telling = false;
            await FishingTest.Open(main);
            while (main.Fishing.State is not FishingView.Beat.Waiting)
            {
                telling |= main.Fishing.State == FishingView.Beat.Telling;
                await Awaitable.NextFrameAsync();
            }
            Assert.IsFalse(telling, "told already");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheTaleFitsTheTalkBox() => FishingTest.Run(async main =>
        {
            var language = Lang.Current;
            try
            {
                await main.Talk.Say("Arlo", "arlo", "Hm."); // Main.Auto: each Say returns after a frame
                var twoLines = main.Talk.BoxRect.height; // the box's least height holds two lines
                foreach (var lang in new[] { 0, 1 })
                {
                    Lang.Current = lang;
                    foreach (var line in SiGigiBatu.Tale)
                    {
                        await main.Talk.Say("Arlo", "arlo", line);
                        Assert.AreEqual(twoLines, main.Talk.BoxRect.height, $"{Lang.Names[lang]}: \"{Lang.T(line)}\" needs a third line");
                    }
                }
                main.Talk.Close();
            }
            finally { Lang.Current = language; }
        });
        [UnityTest, Timeout(180000)]
        public IEnumerator AStormAtHighTideBringsTheFinThenTheHeldBreath() => StormAtHighTide(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.Line == SiGigiBatu.Fin, "the torn fin");
            Assert.IsTrue(main.Fishing.Gigi, "the fin is him");
            Assert.IsFalse(main.Fishing.Breath, "the breath comes after the fin");
            await FishingTest.Until(() => main.Fishing.Breath, "the held breath");
            await FishingTest.Until(() => main.Fishing.Calm >= 1, "the calm");
            Assert.IsTrue(Sound.Hush, "the music hushed");
            Assert.IsTrue(Sound.Still, "the storm's sound stilled");
            Assert.IsTrue(Lightning.Held, "no lightning");
            Assert.AreEqual(SiGigiBatu.Breath, main.Fishing.Line, "Arlo whispers");
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "his bite");
            Assert.IsTrue(main.Fishing.Gigi, "the bite is him");
            Assert.IsNull(Catches.Kept, "the fish on the hook eaten");
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.Bar != null, "the bar");
            Assert.AreEqual(ReelKind.Deep, main.Fishing.Bar.Kind);
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator AFullMeterMeetsHimWithoutACatch() => StormAtHighTide(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "his bite");
            await FishingTest.Press(Key.Space);
            await FishingTest.Reel(main);
            Assert.AreEqual(FishingView.Beat.Rising, main.Fishing.State, "reeled in, he rises");
            await FishingTest.Until(() => main.Fishing.Gift != null, "the met card");
            Assert.AreEqual("Si Gigi Batu", main.Fishing.Gift);
            Assert.AreEqual(Game.Day, Catches.Met(SiGigiBatu.Id)?.MetDay, "met tonight");
            Assert.IsNull(Catches.Get(SiGigiBatu.Id), "never a catch");
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Ready, "ready again");
            var end = Time.time + 3; // the game's own seconds: the fishing tests run it fast
            await FishingTest.Until(() => main.Fishing.Calm <= 0, "the calm gone");
            Assert.Less(Time.time, end, "the storm back within 3 s");
            Assert.IsFalse(Sound.Hush || Sound.Still || Lightning.Held, "the storm's sound, its lightning and the music back");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator AnEmptyMeterLetsHimGo() => StormAtHighTide(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "his bite");
            await FishingTest.Press(Key.Space);
            await RajaMuaraTest.Unreel(main);
            Assert.AreEqual(FishingView.Beat.Diving, main.Fishing.State, "the meter empty, he gets away");
            Assert.AreEqual(Game.Day, Catches.EscapedDay);
            Assert.AreNotEqual(RajaMuara.Laugh, main.Fishing.Line, "nobody laughs");
            Assert.AreEqual(SiGigiBatu.Breath, main.Fishing.Line, "Arlo says nothing more");
            Assert.IsNull(Catches.Kept, "the fish gone with him");
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Ready, "ready again");
            await FishingTest.Until(() => main.Fishing.Calm <= 0, "the calm gone");
            await FishingTest.Press(Key.Space);
            var gigi = false;
            await FishingTest.Until(() => (gigi |= main.Fishing.Gigi) || main.Fishing.State == FishingView.Beat.Bite, "the next bite");
            Assert.IsFalse(gigi, "not again today: an ordinary fish");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator AMissedBiteIsAnEscape() => StormAtHighTide(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "his bite");
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Diving, "him gone");
            Assert.AreEqual(Game.Day, Catches.EscapedDay);
            Assert.IsNull(Catches.Kept);
            Catches.Keep("belanak");
            Assert.AreEqual(Bait.Cacing, Catches.Bait, "the hook is back on worms: a fish kept later is not baited by itself");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator WormsBringAnOrdinaryFish() => StormAtHighTide(async main =>
        {
            Catches.Bait = Bait.Cacing;
            var (gigi, fin) = (false, false);
            await FishingTest.Open(main);
            while (main.Fishing.State != FishingView.Beat.Bite)
            {
                (gigi, fin) = (gigi | main.Fishing.Gigi, fin | main.Fishing.Line == SiGigiBatu.Fin);
                await Awaitable.NextFrameAsync();
            }
            Assert.IsFalse(gigi || main.Fishing.Gigi, "worms won't do for him");
            Assert.IsFalse(fin, "no fin");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator AStormThatPassesBeforeTheBreathBringsAFish() => StormAtHighTide(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.Line == SiGigiBatu.Fin, "the torn fin");
            while (Almanac.WeatherOn(Game.Seed, Game.Day) != Weather.Clear) Game.Seed++;
            var breath = false;
            await FishingTest.Until(() => (breath |= main.Fishing.Breath) || main.Fishing.State == FishingView.Beat.Bite, "a bite");
            Assert.IsFalse(breath, "the storm passed: no held breath");
            Assert.IsFalse(main.Fishing.Gigi, "an ordinary fish");
            Assert.AreEqual("belanak", Catches.Kept, "the bait not eaten by him");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator LeavingTheHeldBreathPutsTheStormBack() => StormAtHighTide(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.Breath, "the held breath");
            await FishingTest.Press(Key.Escape);
            await FishingTest.Until(() => !main.Fishing.Open, "the view closed");
            Assert.AreEqual(0, main.Fishing.Calm);
            Assert.IsFalse(Sound.Hush || Sound.Still || Lightning.Held, "the storm back at once");
            Assert.AreEqual("belanak", Catches.Kept);
            Assert.AreEqual(0, Catches.EscapedDay, "the day is not spent");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator ArloHaulsHisFight() => StormAtHighTide(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "his bite");
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Fighting, "the fight");
            var end = Time.time + 2;
            await FishingTest.Until(() => main.Fishing.Shot.Arlo == "haul", "Arlo hauling");
            Assert.Less(Time.time, end, "Arlo at the rod within 2 s");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator HeRisesAfterTheCoil() => StormAtHighTide(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "his bite");
            await FishingTest.Press(Key.Space);
            await FishingTest.Reel(main);
            await FishingTest.Until(() => main.Fishing.Tau >= .4f, "the coil");
            Assert.AreEqual(GigiPhase.Coil, main.Fishing.Shot.Gigi, "he coils before he rises");
            await FishingTest.Until(() => main.Fishing.Shot.Gigi == GigiPhase.Rise && main.Fishing.Shot.GigiT >= 1.2f, "the rise"); // the shot posed this frame
            Assert.AreEqual("knocked", main.Fishing.Shot.Courier, "Satria knocked back on the planks");
            await FishingTest.Until(() => main.Fishing.Gift != null, "the met card");
            Assert.GreaterOrEqual(main.Fishing.Tau, 12.15f, "the card after he is gone");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator TheTailSendsThemUnderTheirArms() => StormAtHighTide(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "his bite");
            await FishingTest.Press(Key.Space);
            await FishingTest.Reel(main);
            await FishingTest.Until(() => main.Fishing.Shot.Gigi == GigiPhase.Rise && main.Fishing.Shot.GigiT >= 10.5f, "the tail's slap");
            Assert.AreEqual("shield", main.Fishing.Shot.Courier, "Satria under his arm");
            Assert.AreEqual("shield", main.Fishing.Shot.Arlo, "and Arlo");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator AFishLostMidFightLeavesTheHookOnTheSlackLine() => StormAtHighTide(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "his bite");
            await FishingTest.Press(Key.Space);
            await RajaMuaraTest.Unreel(main);
            for (var i = 0; i < 2; i++) await Awaitable.NextFrameAsync(); // the scene posed for the new beat
            Assert.AreEqual(GigiPhase.Lepas, main.Fishing.Shot.Gigi, "the line jerked off him");
            Assert.IsNull(main.Fishing.Shot.Dip, "the line runs to him, not to the float");
            Assert.IsTrue(main.Fishing.Shot.Rod != null || main.Fishing.Shot.Bend != null, "the rod holds the line");
            await FishingTest.Until(() => main.Fishing.Tau >= 1.5f, "the recoil over");
            Assert.AreEqual("tired", main.Fishing.Shot.Courier, "Satria panting");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator AMissedBiteHasNoRecoil() => StormAtHighTide(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Diving, "him gone");
            for (var i = 0; i < 2; i++) await Awaitable.NextFrameAsync(); // the scene posed for the new beat
            Assert.AreEqual(GigiPhase.Slack, main.Fishing.Shot.Gigi, "nothing was hooked");
            while (main.Fishing.State == FishingView.Beat.Diving)
            {
                Assert.AreNotEqual("slip", main.Fishing.Shot.Courier, "no recoil");
                await Awaitable.NextFrameAsync();
            }
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator WithoutArloNoOneStandsBesideHim() => StormAtHighTide(async main =>
        {
            if (main.Place.Who("arlo") is { } arlo) arlo.Pose = "tend"; // off at his work
            await FishingTest.Open(main);
            async Awaitable Watch(System.Func<bool> till, string what)
            {
                await FishingTest.Until(() =>
                {
                    Assert.IsNull(main.Fishing.Shot.Arlo, $"no Arlo ({what})");
                    Assert.IsNull(main.Fishing.Shot.ArloX, $"no Arlo's place ({what})");
                    return till();
                }, what);
            }
            await Watch(() => main.Fishing.State == FishingView.Beat.Bite, "the fin, the breath and the bite");
            await FishingTest.Press(Key.Space);
            await Watch(() => main.Fishing.State == FishingView.Beat.Fighting, "the fight");
            await FishingTest.Reel(main);
            await Watch(() => main.Fishing.Tau >= 4, "the rise");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator TheMetCardLetsArloFinish() => StormAtHighTide(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "his bite");
            await FishingTest.Press(Key.Space);
            await FishingTest.Reel(main);
            await FishingTest.Until(() => main.Fishing.Gift != null, "the met card");
            var end = Time.time + 2.5f;
            await FishingTest.Until(() => Time.time > end, "the card a while");
            Assert.AreEqual("idle", main.Fishing.Shot.Arlo, "Arlo done talking, calm");
            Assert.That(main.Fishing.Shot.ArloX, Is.InRange(115, 117), "back at his place before the card goes");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator AFightLeavesNoLungeBehind() => StormAtHighTide(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "his bite");
            await FishingTest.Press(Key.Space);
            await RajaMuaraTest.Unreel(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Ready, "ready again");
            await Awaitable.NextFrameAsync();
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            foreach (var name in new[] { "lungeX", "lungeY", "pull" })
            {
                var spring = (Spring)typeof(FishingView).GetField(name, flags).GetValue(main.Fishing);
                Assert.AreEqual(0, spring.Value, name);
                Assert.AreEqual(0, spring.Velocity, name);
            }
        });

        [Test]
        public void TheTailSlapIsHeard() => Assert.IsNotNull(Resources.Load<AudioClip>("Art/sound/gigi_slap"), "gigi_slap");

        // A storm night at high tide in the post-game: the first seed whose day storms, Father's rod with the hook fitted
        // yesterday, the tale told and a whole fish on the hook, at the game's own pace so the waits are seen and nobody dozes.
        static IEnumerator StormAtHighTide(System.Func<Main, Awaitable> test, Phase phase = Phase.Night) => FishingTest.Run(async main =>
        {
            Main.Auto = false;
            while (!Almanac.HighTide(Game.Day)) Game.Day++;
            Catches.Tell(Game.Day); // the new day's memory told, so the cast goes straight to the wait
            Game.Seed = 1;
            while (Almanac.WeatherOn(Game.Seed, Game.Day) != Weather.Storm) Game.Seed++;
            Catches.GiveRod(Game.Day - 1);
            Catches.FitHook(Game.Day - 1);
            Catches.TellTale();
            Catches.Keep("belanak");
            Catches.Bait = Bait.Ikan;
            await Awaitable.NextFrameAsync();
            Assert.IsTrue(Sky.Stormy, "the day storms");
            Assert.IsTrue(Almanac.HighTide(Game.Day), "high tide");
            await test(main);
        }, phase);

        [Test]
        public void HisToothStaysInTheEndPost()
        {
            var scene = new FishingScene();
            var bare = Drawn(scene, null, 0);
            var met = Drawn(scene, null, 0, also: s => s.Tooth = true);
            var box = FishingScene.Tooth; // on the lantern post's sea side, under the lamp
            const int bloom = 12; // the night's bloom spreads its brights this far
            var lit = new RectInt(box.x - bloom, box.y - bloom, box.width + 2 * bloom, box.height + 2 * bloom);
            var inBox = 0;
            for (var y = 0; y < 133; y++) // above the sea; under it the tooth is mirrored
                for (var x = 0; x < FishingScene.W; x++)
                {
                    var i = y * FishingScene.W + x;
                    if (bare[i].Equals(met[i])) continue;
                    Assert.IsTrue(lit.Contains(new Vector2Int(x, y)), $"Only the tooth and its glow change: ({x}, {y})");
                    if (box.Contains(new Vector2Int(x, y))) inBox++;
                }
            Assert.Greater(inBox, 12, "The tooth is drawn");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator HisToothIsInTheJettyPostOnceMet() => FishingTest.Run(async main =>
        {
            var said = new List<string>();
            main.Talk.Said += said.Add;
            await main.Go("coast", "from_square", new Vector2(500, 700));
            Assert.IsFalse(main.Place.World.Shows("gigi_tooth"), "No tooth before he is met");
            Assert.IsFalse(main.Place.Hotspots().Any(h => h.Id == "tooth"), "Nothing to look at yet");

            Catches.Meet(SiGigiBatu.Id, Game.Day);
            await main.Go("coast", "from_square", new Vector2(500, 700));
            main.Place.Controls = true;
            Assert.IsTrue(main.Place.World.Shows("gigi_tooth"), "His tooth in the end post");
            await PostGameTest.Use(main, "tooth");
            CollectionAssert.Contains(said, SiGigiBatu.Tooth);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator HisToothIsInThePostWhenTheViewSweepsBack() => FishingTest.Run(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Waiting, "the float down");
            Catches.Meet(SiGigiBatu.Id, Game.Day); // met out there, as the fight ends
            await FishingTest.Press(Key.Escape);
            await FishingTest.Until(() => !main.Fishing.Open && main.Place.Controls, "the jetty again");
            Assert.IsTrue(main.Place.World.Shows("gigi_tooth"), "His tooth in the end post the moment the view sweeps back");
            Assert.IsTrue(main.Place.Hotspots().Any(h => h.Id == "tooth"), "And it can be looked at");
        });
    }
}
