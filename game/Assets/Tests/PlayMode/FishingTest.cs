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
            await Until(() => FishData.All.Sum(s => Catches.Get(s.Id)?.Count ?? 0) >= 3, "three catches while dozing");
            foreach (var s in FishData.All.Where(s => Catches.Get(s.Id) != null))
            {
                Assert.AreEqual(0, s.Star, s.Id);
                Assert.IsTrue(Catches.Get(s.Id).OnlyAfk, s.Id);
            }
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
