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
    /// sun setting into the sea; the moon shows its day's shape; and the weather shows on the sea.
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

        // The night sky drawn under a moon, 0 new to 4 full.
        static (Pixmap sky, FishLight light) Night(int moon)
        {
            var light = FishLight.Now(Phase.Night, 0, default, moon);
            var sky = new Pixmap(FishingScene.W, FishingScene.Horizon);
            FishingSky.Draw(sky, light, 0);
            return (sky, light);
        }

        static float Luma(Color32 c) => c.r * .3f + c.g * .59f + c.b * .11f;

        // The moon's lit pixels: bright ones on its disc, left (-1) or right (1) of its middle, or anywhere (0).
        static int Lit(int moon, int side = 0)
        {
            var (sky, light) = Night(moon);
            var m = L("night").Moon.Value;
            var r = L("night").MoonRadius;
            var n = 0;
            for (var y = m.y - r; y <= m.y + r; y++)
                for (var x = m.x - r; x <= m.x + r; x++)
                    if ((x - m.x) * (x - m.x) + (y - m.y) * (y - m.y) <= r * r && Luma(sky.P[y * sky.W + x]) > 200 && (side == 0 || System.Math.Sign(x - m.x) == side)) n++;
            return n;
        }

        [Test]
        public void TheMoonWaxesAndWanes()
        {
            var lit = Enumerable.Range(0, 8).Select(k => Lit(k)).ToArray();
            Assert.AreEqual(0, lit[0], "No disc at the new moon");
            for (var k = 1; k <= 4; k++) Assert.Greater(lit[k], lit[k - 1], $"Waxing to day {9 + k}: {string.Join(", ", lit)}");
            for (var k = 5; k < 8; k++) Assert.Less(lit[k], lit[k - 1], $"Waning to day {9 + k}: {string.Join(", ", lit)}");
            Assert.AreEqual(0, Lit(2, -1), "The first quarter is lit on the right");
            Assert.AreEqual(0, Lit(6, 1), "The last quarter is lit on the left");
        }

        [Test]
        public void ANewMoonSkyIsDarkerAndStarrier()
        {
            var (dark, newMoon) = Night(0);
            var (bright, full) = Night(4);
            Assert.Less(Luma(newMoon.Sky[0]), Luma(full.Sky[0]), "The sky a step darker");
            var m = L("night").Moon.Value;
            var sky = Luma(L("night").Sky[^1]) + 5; // brighter than the sky's lightest band: a star, dim or bright
            int Stars(Pixmap p) => Enumerable.Range(0, p.P.Length).Count(i => Luma(p.P[i]) > sky && (Mathf.Abs(i % p.W - m.x) > 14 || Mathf.Abs(i / p.W - m.y) > 14)); // the moon's own light aside
            Assert.Greater(Stars(dark), Stars(bright) + 40, "More stars show");
            Assert.IsNull(newMoon.Road, "No moon's road on the sea");
            Assert.IsNotNull(full.Road);
        }

        static readonly WeatherMix Cloudy = WeatherMix.Of(Weather.Cloudy), Drizzle = WeatherMix.Of(Weather.Drizzle), Storm = WeatherMix.Of(Weather.Storm);

        // A frame of the fishing view in a light, the scene's clock a second in.
        static Color32[] Frame(FishLight light)
        {
            var shot = new Shot();
            shot.Clear();
            var scene = new FishingScene();
            scene.Draw(shot, light, "bambu", "merahputih", 1);
            return scene.Texture.GetPixels32(); // the scene is drawn top row first
        }

        static float Row(Color32[] frame, int y, System.Func<Color32, float> of) => Enumerable.Range(0, FishingScene.W).Average(x => of(frame[y * FishingScene.W + x]));

        [Test]
        public void ACloudyDayHidesTheSun()
        {
            foreach (var phase in new[] { Phase.Morning, Phase.Dusk, Phase.Night })
            {
                var light = FishLight.Now(phase, 0, Cloudy, 4);
                Assert.IsNull(light.Sun, $"No sun disc on a cloudy {phase}");
                Assert.IsNull(light.Moon, $"nor moon");
                Assert.IsNull(light.Road, $"nor road on the sea");
                Assert.IsNotNull(light.Deck, $"The cloud deck over a cloudy {phase}");
                Assert.AreEqual(1f, light.DeckCover);
                Assert.IsFalse(light.Rain, "No rain from a cloudy sky");
                Assert.AreEqual(phase.ToString().ToLowerInvariant(), light.Name);
                Assert.That(light.CumulusCover ?? new[] { 1f }, Is.All.EqualTo(1f), "Whole clouds, not half dissolved");
                Assert.That(light.StreakCover ?? new[] { 1f }, Is.All.EqualTo(1f), "Whole streaks");
            }
        }

        [Test]
        public void AStormRainsHarderOnARougherSea()
        {
            var (storm, drizzle, clear) = (FishLight.Now(Phase.Midday, 0, Storm, 4), FishLight.Now(Phase.Midday, 0, Drizzle, 4), FishLight.Now(Phase.Midday, 0, default, 4));
            Assert.IsTrue(storm.Rain);
            Assert.AreEqual(1f, storm.Storm);
            Assert.AreEqual(0f, drizzle.Storm);
            Assert.Greater(FishingScene.Swell(storm), FishingScene.Swell(drizzle), "A higher, rougher swell");
            Assert.Greater(FishingScene.Drops(storm), FishingScene.Drops(drizzle), "Heavier rain");
            Assert.AreEqual(0, FishingScene.Drops(clear));
            float Bright(Color32[] f) => f.Average(c => Luma(c));
            var dark = Bright(Frame(storm));
            Assert.Less(dark, Bright(Frame(drizzle)) - 10, "A darker sky and sea than a drizzle's");
            try
            {
                Lightning.Glare = .6f;
                Assert.Greater(Bright(Frame(storm)), dark + 40, "The lightning's flash over the sea");
            }
            finally { Lightning.Glare = 0; }
        }

        [Test]
        public void FogHidesTheHorizon()
        {
            var fog = FishLight.Now(Phase.Morning, 0, new WeatherMix(0, 0, 0, 1), 4);
            Assert.AreEqual(1f, fog.Fog);
            var veil = FishingScene.FogColour(fog);
            float Off(Color32 c) => Mathf.Abs(c.r - veil.r) + Mathf.Abs(c.g - veil.g) + Mathf.Abs(c.b - veil.b);
            var (foggy, clear) = (Frame(fog), Frame(FishLight.Now(Phase.Morning, 0, default, 4)));
            Assert.Less(Row(foggy, FishingScene.Horizon, Off), 40, "The horizon lost in the veil");
            Assert.Less(Row(foggy, FishingScene.Horizon, Off), Row(clear, FishingScene.Horizon, Off) - 40);
            Assert.AreEqual(Row(clear, FishingScene.H - 4, Off), Row(foggy, FishingScene.H - 4, Off), 1, "The near sea clear of it");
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
