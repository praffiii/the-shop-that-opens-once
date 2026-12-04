using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Shop.Tests
{
    /// <summary>
    /// The post-game's almanac: each day's weather comes from the saved seed and the day, never chosen, at its odds (a
    /// storm likelier on a high-tide day); the moon goes round in eight days, new on day 9 and full on day 13, the tide
    /// high on both; the radio's forecast is always tomorrow's weather; and the weather turns over the night's last
    /// minute, fog rolling in before dawn and lifting by midday.
    /// </summary>
    public sealed class AlmanacTest
    {
        static readonly Dictionary<Weather, string> Lines = new()
        {
            [Weather.Clear] = "Clear skies all day tomorrow, and a calm sea.",
            [Weather.Cloudy] = "Thick cloud from the west tomorrow, but no rain.",
            [Weather.Drizzle] = "Drizzle from first light tomorrow. Take an umbrella.",
            [Weather.Storm] = "A storm from the south tomorrow. Fishermen, moor your boats.",
            [Weather.Fog] = "Thick fog before dawn tomorrow, lifting by midday.",
        };

        static int DayWhen(int seed, System.Func<int, bool> fits)
        {
            for (var d = Game.PostGame; ; d++) if (fits(d)) return d;
        }

        [Test]
        public void TheSameDayHasTheSameWeather()
        {
            for (var d = 9; d < 60; d++) Assert.AreEqual(Almanac.WeatherOn(7, d), Almanac.WeatherOn(7, d));
            var a = Enumerable.Range(9, 60).Select(d => Almanac.WeatherOn(7, d));
            var b = Enumerable.Range(9, 60).Select(d => Almanac.WeatherOn(8, d));
            CollectionAssert.AreNotEqual(a, b, "another seed, other days");
        }

        [Test]
        public void TheOddsHold()
        {
            var ordinary = new Dictionary<Weather, int> { [Weather.Clear] = 45, [Weather.Cloudy] = 20, [Weather.Drizzle] = 15, [Weather.Storm] = 8, [Weather.Fog] = 12 };
            var high = new Dictionary<Weather, int> { [Weather.Clear] = 33, [Weather.Cloudy] = 20, [Weather.Drizzle] = 15, [Weather.Storm] = 20, [Weather.Fog] = 12 };
            foreach (var (tide, odds) in new[] { (false, ordinary), (true, high) })
            {
                var count = new Dictionary<Weather, int>();
                for (var seed = 1; seed <= 4; seed++)
                    for (int d = Game.PostGame, n = 0; n < 2500; d++)
                    {
                        if (Almanac.HighTide(d) != tide) continue;
                        var w = Almanac.WeatherOn(seed, d);
                        count[w] = count.GetValueOrDefault(w) + 1;
                        n++;
                    }
                foreach (var (w, p) in odds)
                    Assert.AreEqual(p, count.GetValueOrDefault(w) / 100f, 1.5f, $"{w} on {(tide ? "high-tide" : "ordinary")} days");
            }
        }

        [Test]
        public void TheMoonGoesRoundInEightDays()
        {
            Assert.AreEqual(0, Almanac.Moon(9), "new");
            Assert.AreEqual(4, Almanac.Moon(13), "full");
            Assert.AreEqual(0, Almanac.Moon(17));
            Assert.IsTrue(Almanac.HighTide(9));
            Assert.IsTrue(Almanac.HighTide(13));
            Assert.IsTrue(Almanac.HighTide(17));
            Assert.IsFalse(Almanac.HighTide(10));
        }

        [Test]
        public void TheRadioIsRight()
        {
            for (var d = 9; d <= 40; d++)
            {
                var lines = Almanac.Forecast(7, d);
                Assert.AreEqual(Lines[Almanac.WeatherOn(7, d + 1)], lines[0], $"day {d}");
                if (Almanac.HighTide(d + 1)) CollectionAssert.AreEqual(new[] { lines[0], "And a high tide tomorrow night." }, lines);
                else Assert.AreEqual(1, lines.Length);
            }
        }

        [Test]
        public void TheWeatherTurnsAtTheEndOfTheNight()
        {
            var storm = DayWhen(7, d => Almanac.WeatherOn(7, d) == Weather.Storm && Almanac.WeatherOn(7, d + 1) == Weather.Clear);
            Assert.AreEqual(1f, Almanac.Mix(7, storm, 1000).Storm);
            Assert.AreEqual(.5f, Almanac.Mix(7, storm, 1410).Storm, .01f);
            Assert.AreEqual(0f, Almanac.Mix(7, storm, 1440).Storm, .01f);

            var fog = DayWhen(7, d => Almanac.WeatherOn(7, d) == Weather.Fog && Almanac.WeatherOn(7, d - 1) != Weather.Fog);
            Assert.AreEqual(1f, Almanac.Mix(7, fog, 0).Fog);
            Assert.AreEqual(.5f, Almanac.Mix(7, fog, 300).Fog, .01f);
            Assert.AreEqual(0f, Almanac.Mix(7, fog, 360).Fog);
            Assert.AreEqual(.5f, Almanac.Mix(7, fog - 1, 1380).Fog, .01f, "it rolls in the night before");
            Assert.AreEqual(0f, Almanac.Mix(7, fog - 1, 1000).Fog);
        }

        [Test]
        public void TheSeedIsMadeOnceAndKept()
        {
            var saved = Game.Raw;
            try
            {
                Game.NewGame();
                Assert.AreEqual(0, Game.Seed, "no almanac before the post-game");
                Game.StartChapter(Game.PostGame, Phase.Morning);
                var seed = Game.Seed;
                Assert.AreNotEqual(0, seed);
                Game.Save();
                Assert.IsTrue(Game.Load());
                Game.StartChapter(Game.PostGame, Phase.Morning);
                Assert.AreEqual(seed, Game.Seed, "back to Bellwood: the same almanac");

                // a post-game save from before the almanac
                Game.Raw = "{\"chapter\":9,\"day\":11,\"phase\":\"Morning\",\"checkpoint\":\"\",\"bag\":[],\"notes\":[],\"keptNotes\":[],\"flags\":[],\"kept\":[]}";
                Assert.IsTrue(Game.Load());
                Game.StartChapter(Game.PostGame, Phase.Morning);
                Assert.AreNotEqual(0, Game.Seed);
            }
            finally
            {
                Game.Raw = saved;
                Game.NewGame();
            }
        }
    }
}
