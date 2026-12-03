using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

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
            await Open(main);
            FishingView.NextBite = "belanak";
            await Press(Key.Space);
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
            await Open(main);
            FishingView.NextBite = "duri";
            await Press(Key.Space);
            await Until(() => main.Fishing.State == FishingView.Beat.Bite, "a bite");
            await Press(Key.Space);
            await Until(() => main.Fishing.State == FishingView.Beat.Fighting, "the fight");
            await Press(Key.Escape);
            Assert.IsTrue(main.Fishing.Open && main.Fishing.Hooked, "Esc lets a hooked fish go");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator AfkLandsOnlyCommons() => Run(async main =>
        {
            await Open(main);
            var (fought, faced) = (false, false);
            await Until(() =>
            {
                fought |= main.Fishing.State == FishingView.Beat.Fighting;
                faced |= main.Fishing.Panel != null;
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
            await Open(main);
            FishingView.NextBite = "belanak";
            await Press(Key.Space);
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
            await Open(main);
            FishingView.NextBite = "belanak";
            await Press(Key.Space);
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
            await Open(main);
            FishingView.NextBite = "belanak";
            await Press(Key.Space);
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
            await Open(main);
            FishingView.NextBite = "duri";
            await Press(Key.Space);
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
        public IEnumerator TheJettyDissolvesIntoTheView() => Run(async main =>
        {
            var curtain = main.GetComponentsInChildren<UnityEngine.UI.Image>(true).First(i => i.name == "Curtain");
            var view = main.Fishing.GetComponent<CanvasGroup>();
            var (covered, rising, falling, watching, last) = (false, 0, 0, true, 0f);
            async Awaitable Watch()
            {
                while (watching)
                {
                    covered |= curtain.gameObject.activeSelf;
                    var alpha = view ? view.alpha : 0f;
                    if (main.Fishing.Open && alpha is > 0f and < 1f)
                        if (alpha > last) rising++;
                        else if (alpha < last) falling++;
                    last = alpha;
                    await Awaitable.NextFrameAsync();
                }
            }
            _ = Watch();
            await Open(main);
            await Press(Key.Escape);
            await Until(() => !main.Fishing.Open && main.Place.Controls, "the jetty again");
            watching = false;

            Assert.IsFalse(covered, "No cream curtain between the jetty and the view");
            Assert.Greater(rising, 1, "The view fades in over the jetty");
            Assert.Greater(falling, 1, "The view fades out over the jetty");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheSceneFillsTheScreenUnderItsKeys() => Run(async main =>
        {
            await Open(main);
            var parts = main.Fishing.GetComponentsInChildren<RectTransform>(true);
            var (picture, hints) = (parts.First(p => p.name == "scene"), parts.First(p => p.name == "hints"));
            Assert.AreEqual(Main.Size.y, picture.sizeDelta.y, "The sea fills the screen from top to bottom");
            Assert.IsTrue(hints.gameObject.activeInHierarchy, "The keys stay on screen");
            Assert.LessOrEqual(hints.sizeDelta.x, picture.sizeDelta.x, "The keys sit on the scene");
        });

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

        /// <summary>At dusk on the coast in the post-game, with an empty journal and a keyboard to press; everything put back after (also the tackle box's tests).</summary>
        internal static IEnumerator Run(Func<Main, Awaitable> test)
        {
            var settings = InputSystem.settings;
            var (editor, background) = (settings.editorInputBehaviorInPlayMode, settings.backgroundBehavior);
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>();
            var catches = Catches.Raw;
            Catches.Raw = null;
            try
            {
                yield return PostGameTest.Run(async main =>
                {
                    main.Story.Wrap();
                    Game.Phase = Phase.Dusk;
                    await main.Go("coast", "from_square");
                    main.Place.Controls = true; // as the player walks in
                    await test(main);
                });
            }
            finally
            {
                FishingView.NextBite = null;
                InputSystem.RemoveDevice(keyboard);
                settings.editorInputBehaviorInPlayMode = editor;
                settings.backgroundBehavior = background;
                Catches.Raw = catches;
            }
        }

        static async Awaitable Open(Main main)
        {
            Assert.IsTrue(await main.Place.WalkAndUse("fish_spot"), "Could not reach the end of the jetty");
            await Until(() => main.Fishing.Open && main.Fishing.State == FishingView.Beat.Ready, "the fishing view");
        }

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
