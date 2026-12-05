using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Shop.Tests
{
    /// <summary>
    /// The fishing view's sky in the post-game: its light follows the clock, turning over a phase's last minute with the
    /// sun setting into the sea.
    /// </summary>
    public sealed class FishingSkyTest
    {
        static FishLight L(string id) => FishLight.All[id];

        static void Between(Color32 a, Color32 b, Color32 c, string what)
        {
            Assert.That(c.r, Is.InRange(Mathf.Min(a.r, b.r), Mathf.Max(a.r, b.r)), what);
            Assert.That(c.g, Is.InRange(Mathf.Min(a.g, b.g), Mathf.Max(a.g, b.g)), what);
            Assert.That(c.b, Is.InRange(Mathf.Min(a.b, b.b), Mathf.Max(a.b, b.b)), what);
        }

        [Test]
        public void HalfwayThroughATurnTheLightLiesBetween()
        {
            var (dusk, night) = (L("dusk"), L("night"));
            var half = FishLight.Blend(dusk, night, .5f);
            for (var i = 0; i < dusk.Sky.Length; i++) Between(dusk.Sky[i], night.Sky[i], half.Sky[i], $"sky {i}");
            for (var i = 0; i < dusk.Sea.Length; i++) Between(dusk.Sea[i], night.Sea[i], half.Sea[i], $"sea {i}");
            Assert.AreNotEqual(dusk.Sky[0], half.Sky[0]);
            Assert.AreNotEqual(night.Sky[0], half.Sky[0]);
            Assert.That(half.Stars, Is.GreaterThan(0f).And.LessThan(1f), "The stars coming out");
            Assert.AreEqual("night", half.Name, "From half on it reads as the night");
            Assert.AreEqual("dusk", FishLight.Blend(dusk, night, .4f).Name);
        }

        [Test]
        public void TheSunSetsIntoTheSea()
        {
            var (dusk, night) = (L("dusk"), L("night"));
            var ys = new[] { 0f, .25f, .5f, .75f }.Select(f => FishLight.Blend(dusk, night, f).Sun?.y ?? 999).ToArray();
            for (var i = 1; i < ys.Length; i++) Assert.Greater(ys[i], ys[i - 1], "The sun going down");
            Assert.Greater(ys[3], FishingScene.Horizon, "Set by three quarters of the turn");
            var moon = new[] { .5f, .75f, 1f }.Select(f => FishLight.Blend(dusk, night, f).Moon?.y ?? 999).ToArray();
            Assert.Less(moon[1], moon[0], "The moon rising");
            Assert.AreEqual(night.Moon.Value.y, moon[2], "Up in its place");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheViewTurnsWithTheClock() => FishingTest.Run(async main =>
        {
            await FishingTest.Open(main);
            Clock.Seconds = Clock.Start(Phase.Night) - 30; // halfway through the dusk's last minute
            for (var i = 0; i < 3; i++) await Awaitable.NextFrameAsync();
            var sky = main.Fishing.Light.Sky[0];
            Assert.AreNotEqual(L("dusk").Sky[0], sky, "Still the dusk's sky halfway through the turn");
            Assert.AreNotEqual(L("night").Sky[0], sky, "Already the night's sky halfway through the turn");
            (Clock.Seconds, Clock.Speed) = (Clock.Start(Phase.Night) - .3f, 1); // the dusk's last moment
            while (Game.Phase != Phase.Night) await Awaitable.NextFrameAsync();
            Clock.Speed = 0;
            for (var i = 0; i < 3; i++) await Awaitable.NextFrameAsync();
            Assert.AreEqual("night", main.Fishing.Light.Name);
            while (main.Fishing.Open && main.Fishing.State != FishingView.Beat.Stowing) await FishingTest.Press(UnityEngine.InputSystem.Key.Escape);
            await FishingTest.Until(() => !main.Fishing.Open && main.Place.Controls, "the jetty again");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheFilmsCaptionTurnsWithTheLight() => FishingTest.Run(async main =>
        {
            await FishingTest.Doze(main);
            await FishingTest.Frames(7); // past the film's first caption
            var line = FishingTest.Node(main, "caption line").GetComponent<Text>();
            Assert.AreEqual(0f, line.color.a, "The first caption gone");
            (Clock.Seconds, Clock.Speed) = (Clock.Start(Phase.Night) - .3f, 1); // the dusk's last moment
            while (Game.Phase != Phase.Night) await Awaitable.NextFrameAsync();
            Clock.Speed = 0;
            for (var i = 0; i < 120 && line.color.a < .9f; i++) await Awaitable.NextFrameAsync();
            Assert.AreEqual(Lang.T("night"), line.text, "The film's caption turned to the night");
            Assert.Greater(line.color.a, .9f, "and shows again");
        });
    }
}
