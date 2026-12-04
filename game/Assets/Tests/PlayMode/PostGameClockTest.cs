using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shop.Tests
{
    /// <summary>
    /// The post-game's day runs by itself: the phases turn in order and the night rolls into the next day's morning, the
    /// light blends over a phase's last minute, the dial's hand follows the clock, and the clock stops for a talk but not
    /// for the fishing view.
    /// </summary>
    public sealed class PostGameClockTest
    {
        [UnityTest, Timeout(120000)]
        public IEnumerator TheDayTurnsByItself() => PostGameTest.Run(async main =>
        {
            var seen = new List<Phase> { Game.Phase };
            Clock.Speed = 60;
            while (Game.Day < 10)
            {
                if (seen[^1] != Game.Phase) seen.Add(Game.Phase);
                await Awaitable.NextFrameAsync();
            }
            seen.Add(Game.Phase);
            CollectionAssert.AreEqual(new[] { Phase.Morning, Phase.Midday, Phase.Dusk, Phase.Night, Phase.Morning }, seen);
            StringAssert.Contains("\"day\":10", Game.Raw, "The new day is saved");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheLightBlendsBeforeATurn() => PostGameTest.Run(async main =>
        {
            await main.Go("square", "from_east");
            Clock.Seconds = 340;
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            var clouds = Shader.GetGlobalFloat("_Clouds");
            Assert.That(clouds, Is.GreaterThan(.8f).And.LessThan(1f), "Morning's light turns toward midday's");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TalkStopsTheClock() => PostGameTest.Run(async main =>
        {
            Clock.Speed = 60;
            var use = PostGameTest.Use(main, "radio");
            while (!main.Talk.Open) await Awaitable.NextFrameAsync();
            var at = Clock.Seconds;
            for (var i = 0; i < 30 && main.Talk.Open; i++)
            {
                Assert.AreEqual(at, Clock.Seconds, "The clock runs on under the talk box");
                await Awaitable.NextFrameAsync();
            }
            await use;
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator FishingKeepsTheClock() => FishingTest.Run(async main =>
        {
            Clock.Speed = 60;
            await FishingTest.Open(main);
            var at = Clock.Seconds;
            for (var i = 0; i < 10; i++) await Awaitable.NextFrameAsync();
            Assert.Greater(Clock.Seconds, at, "The clock stops in the fishing view");
            // Esc lets a bite go or wakes Satria before it leaves
            while (main.Fishing.Open && main.Fishing.State != FishingView.Beat.Stowing) await FishingTest.Press(UnityEngine.InputSystem.Key.Escape);
            await FishingTest.Until(() => !main.Fishing.Open && main.Place.Controls, "the jetty again");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheHandFollowsTheClock() => PostGameTest.Run(async main =>
        {
            Clock.Seconds = 90;
            for (var i = 0; i < 60 && main.Hud.Dial.Shown != 13; i++) await Awaitable.NextFrameAsync();
            Assert.AreEqual(13, main.Hud.Dial.Shown, "A minute and a half into the morning, the hand is a step on");
        });
    }
}
