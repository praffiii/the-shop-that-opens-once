using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Shop.Tests
{
    /// <summary>Fishing at the end of Arlo's jetty: it never moves the story, a fish on the line keeps the view open, and an idle rod lands commons.</summary>
    public sealed class FishingTest
    {
        const float Limit = 30f;
        static Keyboard keyboard;

        [UnityTest, Timeout(120000)]
        public IEnumerator FishingLeavesTheStoryAlone() => Run(async main =>
        {
            var (phase, checkpoint, raw) = (Game.Phase, Game.Checkpoint, Game.Raw);
            FishingView.NextBite = "belanak"; // before the view opens: the first cast flies by itself
            await Open(main);
            await Until(() => main.Fishing.State == FishingView.Beat.Bite, "a bite");
            await Press(Key.Space);
            await Reel(main);
            await Until(() => main.Fishing.State == FishingView.Beat.Card, "the catch card");
            await Press(Key.Space);
            await Until(() => main.Fishing.State == FishingView.Beat.Ready, "ready again");
            await Press(Key.Escape);
            await Until(() => !main.Fishing.Open && main.Place.Controls, "the jetty again");

            Assert.AreEqual(phase, Game.Phase);
            Assert.AreEqual(checkpoint, Game.Checkpoint);
            Assert.AreEqual(raw, Game.Raw);
            Assert.IsNotNull(Catches.Get("belanak"));
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator EscWaitsForTheFish() => Run(async main =>
        {
            FishingView.NextBite = "duri"; // before the view opens: the first cast flies by itself
            await Open(main);
            await Until(() => main.Fishing.State == FishingView.Beat.Bite, "a bite");
            await Press(Key.Space);
            await Until(() => main.Fishing.State == FishingView.Beat.Fighting, "the fight");
            await Press(Key.J);
            Assert.IsFalse(main.Book.Open, "J does not open the book on a fish on the line");
            await Press(Key.Escape);
            Assert.IsTrue(main.Fishing.Open && main.Fishing.Hooked, "Esc lets a hooked fish go");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator AResizedWindowLaysTheViewOutAgain() => Run(async main =>
        {
            Main.Auto = false; // no bite yet, so the scene does not shake
            await Open(main);
            main.Fishing.Fit(Main.Size + new Vector2(160, 0)); // laid out for the window before it was resized
            var scene = main.Fishing.GetComponentsInChildren<RawImage>(true).First(r => r.name == "scene").rectTransform;
            await Until(() => Look.Pos(scene) + scene.sizeDelta / 2 == Main.Size / 2, "the scene in the middle of the window again");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator AfkLandsOnlyCommons() => Run(async main =>
        {
            await Open(main);
            var (fought, faced) = (false, false);
            await Until(() =>
            {
                fought |= main.Fishing.State == FishingView.Beat.Fighting;
                faced |= main.Fishing.Dozing && main.Fishing.Panel != null;
                return FishData.All.Sum(s => Catches.Get(s.Id)?.Count ?? 0) >= 3;
            }, "three catches while dozing");
            Assert.IsFalse(fought, "A dozing Satria never reels on the bar");
            Assert.IsFalse(faced, "A dozing Satria pulls no faces");
            foreach (var s in FishData.All.Where(s => Catches.Get(s.Id) != null))
            {
                Assert.AreEqual(0, s.Star, s.Id);
                Assert.IsTrue(Catches.Get(s.Id).OnlyAfk, s.Id);
            }
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator EveryAnsweredFishIsReeledOnTheBar() => Run(async main =>
        {
            Main.Auto = false;
            FishingView.NextBite = "belanak"; // before the view opens: the first cast flies by itself
            await Open(main);
            await Until(() => main.Fishing.State == FishingView.Beat.Bite, "a bite");
            await Press(Key.Space);
            await Until(() => main.Fishing.State == FishingView.Beat.Fighting, "the fight");
            Assert.AreEqual(ReelKind.Common, main.Fishing.Bar.Kind);
            await Reel(main);
            await Until(() => main.Fishing.State == FishingView.Beat.Card, "the catch");
            Assert.IsNull(main.Fishing.Bar, "The bar goes with the fight");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator ABiteStartlesSatria() => Run(async main =>
        {
            Main.Auto = false;
            FishingView.NextBite = "belanak"; // before the view opens: the first cast flies by itself
            await Open(main);
            await Until(() => main.Fishing.State == FishingView.Beat.Bite, "a bite");
            Assert.AreEqual("kaget", main.Fishing.Panel);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator ANewSpeciesGladdensHimAndARepeatIsQuiet() => Run(async main =>
        {
            Main.Auto = false;
            await Open(main);
            foreach (var first in new[] { true, false })
            {
                await Catch(main, "belanak");
                Assert.AreEqual(first ? "senang" : null, main.Fishing.Panel, first ? "A new species" : "A repeat");
                await Until(() => main.Fishing.State == FishingView.Beat.Ready, "ready again");
            }
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator AStarCatchAmazesHim() => Run(async main =>
        {
            Main.Auto = false;
            await Open(main);
            await Catch(main, "duri");
            Assert.AreEqual("takjub", main.Fishing.Panel);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator AHitchDoesNotEatTheBite() => Run(async main =>
        {
            Main.Auto = false;
            FishingView.NextBite = "belanak"; // before the view opens: the first cast flies by itself
            await Open(main);
            await Until(() => main.Fishing.State == FishingView.Beat.Bite, "a bite");
            try
            {
                Time.captureDeltaTime = .4f; // two long frames, as a load can make
                await Awaitable.NextFrameAsync();
                await Awaitable.NextFrameAsync();
            }
            finally
            {
                Time.captureDeltaTime = 0;
            }
            await Press(Key.Space);
            await Until(() => main.Fishing.State != FishingView.Beat.Bite, "the bite answered or gone");
            Assert.AreEqual(FishingView.Beat.Fighting, main.Fishing.State, "the bite was still there to answer");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator ALostStarLetsHimDownAndLeavingClearsIt() => Run(async main =>
        {
            Main.Auto = false;
            Time.captureDeltaTime = 1 / 60f; // with the seeded dice, the fish fights the same way every run
            FishingView.NextBite = "duri"; // before the view opens: the first cast flies by itself
            await Open(main);
            await Until(() => main.Fishing.State == FishingView.Beat.Bite, "a bite");
            await Press(Key.Space);
            await Until(() => main.Fishing.State == FishingView.Beat.Fighting, "the fight");
            var held = false; // the zone kept away from the fish till it gets away
            while (main.Fishing.State == FishingView.Beat.Fighting)
            {
                var b = main.Fishing.Bar;
                var away = b != null && b.ZoneY + b.Zone / 2f > b.FishY + b.FishHeight / 2f;
                if (away != held) Hold(held = away);
                await Awaitable.NextFrameAsync();
            }
            Hold(false);
            Assert.AreEqual(FishingView.Beat.Ready, main.Fishing.State, "It got away");
            Assert.AreEqual("kecewa", main.Fishing.Panel);
            await Press(Key.Escape);
            await Until(() => !main.Fishing.Open && main.Place.Controls, "the jetty again");
            await Open(main);
            Assert.IsNull(main.Fishing.Panel, "No panel left from before");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator OnlyANewFishGetsATag() => Run(async main =>
        {
            var parts = main.Fishing.GetComponentsInChildren<RectTransform>(true);
            GameObject Part(string name) => parts.First(p => p.name == name).gameObject;
            var (tag, rise) = (Part("tag"), Part("rise"));
            Main.Auto = false; // at the player's own pace, so Satria stays awake to land them himself
            await Open(main);
            foreach (var first in new[] { true, false })
            {
                FishingView.NextBite = "belanak";
                await Press(Key.Space);
                await Until(() => main.Fishing.State == FishingView.Beat.Bite, "a bite");
                await Press(Key.Space);
                await Reel(main);
                await Until(() => main.Fishing.State == FishingView.Beat.Card, "the catch");
                Assert.AreEqual(first, tag.activeSelf, first ? "A new fish hangs a tag" : "A fish caught before has no tag");
                Assert.AreEqual(!first, rise.activeSelf, first ? "A new fish has no rising line" : "A fish caught before rises as a line");
                await Until(() => main.Fishing.State == FishingView.Beat.Ready, "the fish let go without a press");
            }
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheFirstCastIsWoundUpOnTheJetty() => Run(async main =>
        {
            Main.Auto = false;
            var curtain = main.GetComponentsInChildren<UnityEngine.UI.Image>(true).First(i => i.name == "Curtain");
            var courier = main.Place.Player;
            float Gap() => Vector3.Distance(main.View.transform.position, courier.transform.position);
            await AtTheEnd(main);
            Assert.IsFalse(main.Fishing.Open, "The first cast is wound up on the jetty");
            Assert.IsNotNull(courier.Held, "with the rod in his hand");
            var before = Gap();
            for (var i = 0; i < 10; i++) await Awaitable.NextFrameAsync();
            Assert.Less(Gap(), before, "The camera pushes in toward him");
            var swung = false;
            await Until(() => (swung |= courier.Pose == "cast") && main.Fishing.Open, "the cast thrown by itself, no key pressed");
            Assert.Greater(Clear(main), FishingScene.W * FishingScene.H / 2, "It opens mostly jetty, the wave only just coming"); // a frame or two in
            Assert.AreEqual(FishingView.Beat.Flying, main.Fishing.State, "The view opens on the throw, the float in flight");
            var (swept, covered) = (false, false);
            while (main.Fishing.State == FishingView.Beat.Flying)
            {
                swept |= Clear(main) is > 0 and < FishingScene.W * FishingScene.H;
                covered |= curtain.gameObject.activeSelf;
                await Awaitable.NextFrameAsync();
            }
            Assert.IsTrue(swept, "A wave sweeps the view in over the jetty");
            Assert.IsFalse(covered, "No cream curtain between them");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator LeavingSweepsBackAndSatriaWalksAtOnce() => Run(async main =>
        {
            Main.Auto = false;
            var courier = main.Place.Player;
            float Gap() => Vector3.Distance(main.View.transform.position, courier.transform.position);
            await Open(main);
            await Until(() => main.Fishing.State == FishingView.Beat.Waiting, "the float on the water");
            await Press(Key.Escape);
            var swept = false;
            while (main.Fishing.Open)
            {
                swept |= Clear(main) is > 0 and < FishingScene.W * FishingScene.H;
                await Awaitable.NextFrameAsync();
            }
            Assert.IsTrue(swept, "A wave sweeps the view back off the jetty");
            await Until(() => main.Place.Controls, "Satria free again");
            var free = Gap();
            await Until(() => courier.Held == null, "the rod put away");
            for (var i = 0; i < 20; i++) await Awaitable.NextFrameAsync();
            Assert.Greater(Gap(), free + .01f, "The camera eases back after he is free to walk");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator EscBeforeTheCastPutsTheRodAway() => Run(async main =>
        {
            await AtTheEnd(main);
            await Press(Key.Escape);
            await Until(() => main.Place.Controls && main.Place.Player.Held == null, "the rod put away");
            Assert.IsFalse(main.Fishing.Open, "No fishing view without a cast");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheSceneFillsTheScreenUnderItsKeys() => Run(async main =>
        {
            await Open(main);
            await Until(() => main.Fishing.State == FishingView.Beat.Waiting, "the float on the water");
            var parts = main.Fishing.GetComponentsInChildren<RectTransform>(true);
            var (picture, hints) = (parts.First(p => p.name == "scene"), parts.First(p => p.name == "hints"));
            Assert.AreEqual(Main.Size.y, picture.sizeDelta.y, "The sea fills the screen from top to bottom");
            Assert.IsTrue(hints.gameObject.activeInHierarchy, "The keys stay on screen");
            Assert.LessOrEqual(hints.sizeDelta.x, picture.sizeDelta.x, "The keys sit on the scene");
        });

        // ---- the AFK film
        static readonly Rect Whole = new(0, 1, 1, -1); // the scene's uvRect with the film off: all of it, top row first

        internal static RectTransform Node(Main main, string name) => main.Fishing.GetComponentsInChildren<RectTransform>(true).First(n => n.name == name);

        static RawImage Picture(Main main) => main.Fishing.GetComponentsInChildren<RawImage>(true).First(r => r.name == "scene");

        static int Scale => Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(Main.Size.x / FishingScene.W, Main.Size.y / FishingScene.H)));

        static bool Barred(RectTransform bar) => bar.gameObject.activeInHierarchy && bar.sizeDelta.y > 0;

        internal static async Awaitable Frames(float seconds)
        {
            for (var i = 0; i < Mathf.RoundToInt(seconds * 60); i++) await Awaitable.NextFrameAsync();
        }

        // Satria asleep on the jetty (sped up till then), then the game at its own pace, a frame a 60th of a second
        internal static async Awaitable Doze(Main main)
        {
            await Open(main);
            await Until(() => main.Fishing.Dozing, "Satria dozing off");
            (Main.Auto, Time.captureDeltaTime) = (false, 1 / 60f);
        }

        static (Vector3 min, Vector3 max) Corners(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return (c[0], c[2]);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator DozingRollsTheFilm() => Run(async main =>
        {
            await Doze(main);
            await Frames(1.5f);
            foreach (var bar in new[] { "bar top", "bar foot" })
            {
                Assert.IsTrue(Node(main, bar).gameObject.activeInHierarchy, bar);
                Assert.AreEqual(23 * Scale, Node(main, bar).sizeDelta.y, bar);
            }
            Assert.AreEqual(Lang.T("Arlo's Jetty"), Node(main, "caption").GetComponent<Text>().text);
            var (uv, crop) = (Picture(main).uvRect, main.Fishing.Film.Now.Crop);
            Assert.AreEqual(crop.yMin / FishingScene.H, uv.yMax, 1e-4f, "the scene's top edge shows the crop's top row (drawn top row first)");
            Assert.AreEqual(crop.xMin / FishingScene.W, uv.xMin, 1e-4f, "and its left edge the crop's left column");
            Assert.IsFalse(Node(main, "hints").gameObject.activeInHierarchy, "No keys over the film");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator AKeyGivesTheScreenBack() => Run(async main =>
        {
            await Doze(main);
            await Frames(1.2f);
            Assert.AreEqual(1f, main.Fishing.Film.Amount);
            var before = main.Fishing.State;
            await Press(Key.Q);
            await Frames(.4f);
            Assert.IsFalse(Barred(Node(main, "bar top")) || Barred(Node(main, "bar foot")), "the bars are gone");
            Assert.AreEqual(Whole, Picture(main).uvRect);
            Assert.IsTrue(Node(main, "hints").gameObject.activeInHierarchy, "the keys are back");
            Assert.AreNotEqual(FishingView.Beat.Casting, main.Fishing.State, $"the press only woke him (was {before})");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator AwakeThereIsNoFilm() => Run(async main =>
        {
            Main.Auto = false;
            FishingView.NextBite = "belanak"; // before the view opens: the first cast flies by itself
            await Open(main);
            bool Plain()
            {
                Assert.IsFalse(Node(main, "bar top").gameObject.activeInHierarchy, "no bars awake");
                Assert.AreEqual(Whole, Picture(main).uvRect, "the whole picture awake");
                return true;
            }
            await Until(() => Plain() && main.Fishing.State == FishingView.Beat.Bite, "a bite");
            await Press(Key.Space);
            await Reel(main);
            await Until(() => Plain() && main.Fishing.State == FishingView.Beat.Card, "the catch");
            Plain();
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheCatchIsASubtitleInTheFilm() => Run(async main =>
        {
            await Doze(main);
            await Until(() => main.Fishing.State == FishingView.Beat.Card, "a catch while dozing");
            await Awaitable.NextFrameAsync();
            StringAssert.StartsWith("+ ", Node(main, "subtitle").GetComponent<Text>().text);
            Assert.IsFalse(Node(main, "rise").gameObject.activeInHierarchy, "the line is a subtitle, not over the fish");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator AResizedWindowFitsTheFilm() => Run(async main =>
        {
            await Doze(main);
            await Frames(1.2f);
            main.Fishing.Fit(Main.Size + new Vector2(160, 0)); // laid out for the window before it was resized
            await Frames(.1f);
            var (window, scene) = (Corners(Node(main, "shade")), Corners(Picture(main).rectTransform));
            var px = (window.max.x - window.min.x) / Main.Size.x; // world units in a canvas px
            Assert.AreEqual(FishingScene.W * Scale * px, scene.max.x - scene.min.x, .01f, "the scene at the window's whole scale");
            Assert.AreEqual(scene.min.x - window.min.x, window.max.x - scene.max.x, px, "in the middle of the window");
            foreach (var part in new[] { "bar top", "soft" })
            {
                var c = Corners(Node(main, part));
                Assert.AreEqual(scene.min.x, c.min.x, .01f, $"the {part} starts where the scene does");
                Assert.AreEqual(scene.max.x, c.max.x, .01f, $"and ends where it does");
            }
            Assert.AreEqual(scene.max.y, Corners(Node(main, "bar top")).max.y, .01f, "the bar at the scene's top edge");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator ANewSessionStartsWithoutTheFilm() => Run(async main =>
        {
            await Doze(main);
            await Frames(1.2f);
            await Until(() => main.Fishing.State is FishingView.Beat.Waiting or FishingView.Beat.Ready, "the float waiting");
            await Press(Key.Escape); // wakes him
            await Press(Key.Escape); // and leaves
            await Until(() => !main.Fishing.Open && main.Place.Controls, "the jetty again");
            await AtTheEnd(main);
            await Until(() => main.Fishing.Open, "the fishing view again");
            Assert.IsFalse(Node(main, "bar top").gameObject.activeInHierarchy, "no bars on the new session's first frame");
            Assert.AreEqual(Whole, Picture(main).uvRect);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator WakingMidDissolveLeavesNoGhost() => Run(async main =>
        {
            await Doze(main);
            await Until(() => main.Fishing.Film.Was != null && main.Fishing.Film.WasAlpha is > .3f and < .8f, "half way through a dissolve");
            await Press(Key.Q);
            await Frames(.4f);
            Assert.IsFalse(Node(main, "rig out").gameObject.activeInHierarchy, "the outgoing shot is gone");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheFirstDozingCastGoesUnderWater() => Run(async main =>
        {
            var v = main.Fishing;
            await Doze(main);
            await Until(() => v.State == FishingView.Beat.Flying, "a cast thrown while dozing");
            await Until(() => v.State == FishingView.Beat.Waiting, "its float waiting");
            await Until(() => v.Below != null || v.State == FishingView.Beat.Bite, "under the water");
            Assert.AreEqual(FishingView.Beat.Waiting, v.State, "under the water before the bite");
            string biting = null;
            await Until(() =>
            {
                if (v.Below != null) biting = v.Biting;
                return v.State is FishingView.Beat.Landing or FishingView.Beat.Ready;
            }, "the strike");
            Assert.AreEqual(FishingView.Beat.Landing, v.State, "the fish is never lost");
            Assert.IsNull(v.Below, "landed on the surface");
            await Until(() => v.State == FishingView.Beat.Card, "the catch");
            Assert.IsNotNull(Catches.Get(biting), $"the fish seen under the water ({biting}) is the one landed");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator WakingBeforeTheStrikeComesUp() => Run(async main =>
        {
            var v = main.Fishing;
            await Doze(main);
            await Until(() => v.Below is > 1 and < 3, "a fish coming to the bait");
            var star = FishData.All.First(s => s.Star > 0).Id;
            FishingView.NextBite = star; // what the bite rolls if it rolls its own fish
            await Press(Key.Q);
            Assert.IsNull(v.Below, "back on the surface");
            await Until(() => v.State == FishingView.Beat.Bite, "the bite");
            Assert.AreEqual(star, v.Biting, "awake, the bite rolls its own fish instead of the one seen under the water");
            await Frames(.25f); // 15 frames: 2 s on the beat's clock at the run's 8x, past any dozing answer, inside the window's 30
            Assert.AreEqual(FishingView.Beat.Bite, v.State, "the bite waits for Space");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator LeavingCutsTheFilm() => Run(async main =>
        {
            await Doze(main);
            await Frames(1.2f);
            Time.timeScale = 1; // the film's third of a second out, at the game's own pace
            await Until(() => main.Fishing.State is FishingView.Beat.Waiting or FishingView.Beat.Ready, "the float waiting");
            await Press(Key.Escape); // wakes him
            await Press(Key.Escape); // and leaves
            await Until(() => main.Fishing.State == FishingView.Beat.Stowing, "the rod lifted to leave");
            await Awaitable.NextFrameAsync();
            Assert.AreEqual(0f, main.Fishing.Film.Amount, "no film over the wave going back");
            Assert.IsFalse(Barred(Node(main, "bar top")), "the bars are gone");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator WakingInTheCatchShowsItsLine() => Run(async main =>
        {
            await Doze(main);
            await Until(() => main.Fishing.State == FishingView.Beat.Card, "a catch while dozing");
            await Press(Key.Q);
            var rise = Node(main, "rise");
            Assert.IsTrue(rise.gameObject.activeInHierarchy, "awake, the catch's line rises over the fish");
            StringAssert.StartsWith("+ ", rise.GetComponent<Text>().text);
        });

        [Test]
        public void ShowingTheFilmAllocatesNothing()
        {
            var root = new GameObject("film test", typeof(RectTransform));
            try
            {
                var picture = Look.Node("scene", root.transform).gameObject.AddComponent<RawImage>();
                var tex = new Texture2D(4, 4);
                var layers = FilmLayers.Create(root.transform, picture, tex, tex);
                layers.Fit(new Rect(0, 0, FishingScene.W, FishingScene.H), 1);
                var (awake, dozing) = (new FishingFilm(), new FishingFilm());
                dozing.Step(1, true, new Cue { Beat = FishingView.Beat.Waiting, Land = new Vector2Int(262, 147), Light = "dusk" });
                foreach (var film in new[] { awake, dozing })
                {
                    TestDelegate show = () => layers.Show(film, "Arlo's Jetty\ndusk", null);
                    show(); // the caption laid out and the call compiled once
                    Assert.That(show, UnityEngine.TestTools.Constraints.ConstraintExtensions.AllocatingGCMemory(Is.Not), film == awake ? "awake" : "dozing");
                }
            }
            finally
            {
                UnityEngine.Object.Destroy(root);
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator WakingInTheStrikeReelsThatFish() => Run(async main =>
        {
            var v = main.Fishing;
            await Doze(main);
            await Until(() => v.State == FishingView.Beat.Bite && v.Below != null, "the strike under the water");
            var biting = v.Biting;
            await Press(Key.Q);
            await Until(() => v.State == FishingView.Beat.Fighting, "the fight");
            Assert.AreEqual(biting, v.Biting, "the same fish on the line");
        });

        [Test]
        public void AWaveSweepsBetweenTheJettyAndTheView()
        {
            const int W = FishingScene.W, Row = 90 * FishingScene.W;
            var foam = Art.Color("#dee8ff");
            Color32[] Draw(float wave, bool back)
            {
                var shot = new Shot();
                shot.Clear();
                (shot.Rod, shot.Land, shot.Dip, shot.Wave, shot.WaveBack) = (-1.15f, new Vector2Int(262, 147), 0, wave, back);
                var scene = new FishingScene();
                scene.Draw(shot, FishLight.All["dusk"], "bambu", "merahputih", .1f);
                return scene.Texture.GetPixels32();
            }
            var into = Draw(.5f, false);
            Assert.AreEqual(255, into[Row + 5].a, "Going in, the view is behind the wave");
            Assert.AreEqual(0, into[Row + W - 5].a, "and the jetty still shows ahead of it");
            Assert.Greater(Enumerable.Range(0, W).Count(x => into[Row + x].Equals(foam)), 10, "The wave is a band of foam");
            var back = Draw(.5f, true);
            Assert.AreEqual(0, back[Row + W - 5].a, "Leaving, it runs back right to left with the jetty behind it");
            Assert.AreEqual(255, back[Row + 5].a, "and the view still shows ahead of it");
            Assert.IsTrue(Draw(1, false).All(p => p.a == 255), "Gone by, it leaves the whole view");
            Assert.IsTrue(Draw(1, true).All(p => p.a == 0), "Gone back, it leaves the whole jetty");
        }

        [Test]
        public void TheFloatStandsCentredOnWhereItLands()
        {
            var land = new Vector2Int(262, 147);
            var shot = new Shot();
            shot.Clear();
            (shot.Rod, shot.Land, shot.Dip) = (-1.15f, land, 0);
            foreach (var id in FishData.Floats)
            {
                var scene = new FishingScene();
                scene.Draw(shot, FishLight.All["midday"], "bambu", id, .1f);
                var px = scene.Texture.GetPixels32(); // top row first
                // the outline is the darkest thing on the water (the light shades its ink, so not its exact colour)
                var outline = (from y in Enumerable.Range(land.y - 14, 18) from x in Enumerable.Range(land.x - 8, 17)
                               let p = px[y * FishingScene.W + x] where p.r + p.g + p.b < 160 select (x, y)).ToList();
                Assert.IsNotEmpty(outline, $"{id}: an outline on the water");
                Assert.AreEqual(2 * land.x, outline.Min(p => p.x) + outline.Max(p => p.x), $"{id}: centred on its landing point");
                Assert.AreEqual(land.y + 1, outline.Max(p => p.y), $"{id}: its foot just under the water line");
            }
        }

        [Test]
        public void EveryLightPaintsTheWholeScene()
        {
            float Top(Color32[] px) => (float)px.Take(FishingScene.W * 20).Average(p => p.r + p.g + p.b);
            var tops = FishLight.All.ToDictionary(l => l.Key, l =>
            {
                var shot = new Shot();
                shot.Clear();
                (shot.Rod, shot.Land, shot.Dip) = (-1.15f, new Vector2Int(262, 147), 0);
                var scene = new FishingScene();
                scene.Draw(shot, l.Value, "bambu", "merahputih", .1f);
                var px = scene.Texture.GetPixels32();
                Color32 At(Color32[] p) => p[60 * FishingScene.W + 241]; // the column's middle (the scene is drawn top row first)
                (shot.Bar, shot.BarIn) = (new ReelBar(ReelKind.Common, new System.Random(1)), 1);
                var barred = new FishingScene();
                barred.Draw(shot, l.Value, "bambu", "merahputih", .1f);
                Assert.AreNotEqual(At(px), At(barred.Texture.GetPixels32()), $"{l.Key}: the bar shows");
                Assert.AreEqual(FishingScene.W * FishingScene.H, px.Length, l.Key);
                Assert.AreEqual((320, 180), (FishingScene.W, FishingScene.H));
                Assert.IsTrue(px.All(p => p.a == 255), $"{l.Key}: every pixel painted");
                Assert.Greater(px.Distinct().Count(), 60, $"{l.Key}: a picture, not a fill");
                return Top(px);
            });
            Assert.AreEqual(6, tops.Count);
            Assert.Less(tops["night"], tops["midday"], "The night sky is darker than midday's");
            Assert.Less(tops["rain_night"], tops["rain"], "A wet night is darker than a wet day");
        }

        [Test]
        public void EachLightHasItsUnderwater()
        {
            foreach (var (id, l) in FishLight.All)
            {
                Assert.IsNotNull(l.Under, id);
                Assert.AreEqual((5, 4, 3, 3, 3), (l.Under.Deep.Length, l.Under.Sand.Length, l.Under.Weed.Length, l.Under.Wood.Length, l.Under.Wet.Length), id);
                Assert.GreaterOrEqual(l.Under.Rays.Length, 1, id);
                Assert.IsTrue(l.Under.Rays.All(r => r.Length == 3), id);
            }
            Assert.AreEqual((Color32)Art.Color("#8aa2f0"), FishLight.All["dusk"].Under.Deep[0]);
            Assert.AreEqual((Color32)Art.Color("#262f66"), FishLight.All["night"].Under.Deep[4]);
        }

        /// <summary>
        /// At dusk (or another phase) on the coast in the post-game, with an empty journal, seeded dice and a keyboard to
        /// press; everything put back after (also the tackle box's tests). Unless <paramref name="memory"/>, today's memory
        /// of Arlo's is already told, so a cast goes straight to the wait.
        /// </summary>
        internal static IEnumerator Run(Func<Main, Awaitable> test, Phase phase = Phase.Dusk, bool memory = false)
        {
            var settings = InputSystem.settings;
            var (editor, background) = (settings.editorInputBehaviorInPlayMode, settings.backgroundBehavior);
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>();
            var catches = Catches.Raw;
            Catches.Raw = null;
            FishingView.Seed = 7;
            try
            {
                yield return PostGameTest.Run(async main =>
                {
                    main.Story.Wrap();
                    Game.Phase = phase;
                    if (!memory) Catches.Tell(Game.Day);
                    await main.Go("coast", "from_square");
                    main.Place.Controls = true; // as the player walks in
                    await test(main);
                });
            }
            finally
            {
                (FishingView.NextBite, FishingView.Seed, Time.captureDeltaTime) = (null, null, 0);
                InputSystem.RemoveDevice(keyboard);
                settings.editorInputBehaviorInPlayMode = editor;
                settings.backgroundBehavior = background;
                Catches.Raw = catches;
            }
        }

        // at the end of the jetty, the rod out and the first cast winding up by itself
        static async Awaitable AtTheEnd(Main main)
        {
            Assert.IsTrue(await main.Place.WalkAndUse("fish_spot"), "Could not reach the end of the jetty");
            await Until(() => main.RodOut, "the rod out on the jetty");
        }

        // the first cast thrown from the jetty and the fishing view swept in, the float in flight
        internal static async Awaitable Open(Main main)
        {
            await AtTheEnd(main);
            await Until(() => main.Fishing.Open, "the fishing view");
        }

        // how many of the fishing view's pixels are clear, the world showing through
        static int Clear(Main main) => main.Fishing.GetComponentsInChildren<RawImage>(true).First(r => r.name == "scene").texture is Texture2D t
            ? t.GetPixels32().Count(p => p.a == 0) : 0;

        internal static void Hold(bool down) => InputSystem.QueueStateEvent(keyboard, down ? new KeyboardState(Key.Space) : new KeyboardState());

        /// <summary>Reels the fish in as an attentive player would: holding while the zone is below the fish.</summary>
        internal static async Awaitable Reel(Main main)
        {
            await Until(() => main.Fishing.State != FishingView.Beat.Bite, "the bite answered");
            var held = false;
            while (main.Fishing.State == FishingView.Beat.Fighting)
            {
                var b = main.Fishing.Bar;
                var hold = b != null && b.ZoneY + b.Zone / 2f < b.FishY + b.FishHeight / 2f;
                if (hold != held) Hold(held = hold);
                await Awaitable.NextFrameAsync();
            }
            if (held) Hold(false);
        }

        // casts for this fish, answers its bite and reels it in, ending on its catch; a ★ fish that slips away is cast for again
        static async Awaitable Catch(Main main, string fish)
        {
            for (var tries = 0; ; tries++)
            {
                Assert.Less(tries, 6, $"Never landed {fish}");
                FishingView.NextBite = fish;
                await Press(Key.Space);
                await Until(() => main.Fishing.State == FishingView.Beat.Bite, "a bite");
                await Press(Key.Space);
                await Reel(main);
                await Until(() => main.Fishing.State is FishingView.Beat.Card or FishingView.Beat.Ready, "landed or lost");
                if (main.Fishing.State == FishingView.Beat.Card) return;
            }
        }

        internal static async Awaitable Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Awaitable.NextFrameAsync();
        }

        internal static async Awaitable Until(Func<bool> done, string what)
        {
            var end = Time.realtimeSinceStartup + Limit;
            while (!done())
            {
                Assert.Less(Time.realtimeSinceStartup, end, $"Waited too long for {what}");
                await Awaitable.NextFrameAsync();
            }
        }
    }
}
