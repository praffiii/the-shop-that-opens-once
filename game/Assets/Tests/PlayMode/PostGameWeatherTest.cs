using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shop.Tests
{
    /// <summary>
    /// The post-game's weather in the places: a cloudy day greys the light, a storm rains hard and darkens it with its own
    /// wind, fog lies pale over the place and lifts by midday, lightning strikes with thunder after and the storm drops under it, a story chapter keeps
    /// its own weather, and Daniel's radio tells tomorrow's.
    /// </summary>
    public sealed class PostGameWeatherTest
    {
        const int Seed = 7;

        // The almanac's first day with this weather, at this time of day, in this place.
        static async Awaitable On(Main main, Weather weather, float seconds, string place, string from)
        {
            Game.Seed = Seed;
            Game.Day = Game.PostGame;
            while (Almanac.WeatherOn(Seed, Game.Day) != weather) Game.Day++;
            Game.Phase = Clock.PhaseOf(seconds);
            Clock.Seconds = seconds;
            await main.Go(place, from);
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
        }

        static float Global(string name) => Shader.GetGlobalFloat(name);

        [UnityTest, Timeout(120000)]
        public IEnumerator ACloudyDayGreysTheSquare() => PostGameTest.Run(async main =>
        {
            await On(main, Weather.Cloudy, 400, "square", "from_east");
            Assert.AreEqual(1f, Sky.Now.Overcast);
            Assert.That(Global("_Rain"), Is.InRange(.3f, .6f), "The colours half drained under the cloud");
            Assert.IsFalse(Main.Raining, "No rain from a cloudy sky");
            Assert.AreEqual(0f, Global("_Storm"));
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator AStormDayRainsHard() => PostGameTest.Run(async main =>
        {
            await On(main, Weather.Storm, 400, "square", "from_east");
            Assert.IsTrue(Main.Raining);
            Assert.AreEqual(1f, Rain.Heavy, "The storm's rain");
            Assert.AreEqual(1f, Global("_Storm"));
            Assert.AreEqual("amb_storm", Sound.Ambience);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheStoryKeepsItsOwnWeather() => PostGameTest.Run(async main =>
        {
            await On(main, Weather.Storm, 400, "square", "from_east");
            await main.Begin(3, "", m => new Quiet(m));
            Assert.AreEqual(default(WeatherMix), Sky.Now);
            Assert.AreEqual(0f, Global("_Storm"));
            Assert.AreEqual(0f, Global("_Fog"));
            Assert.IsFalse(Main.Raining);
            Assert.AreEqual(0f, Rain.Heavy);
            for (var i = 0; i < 10; i++) await Awaitable.NextFrameAsync();
            Assert.AreEqual(default(WeatherMix), Sky.Now, "The post-game's weather came back in a story chapter");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator FogLiesOverTheSquareAndLiftsByMidday() => PostGameTest.Run(async main =>
        {
            await On(main, Weather.Fog, 0, "square", "from_east");
            Assert.AreEqual(1f, Global("_Fog"));
            var at = Shader.GetGlobalVector("_FogAt");
            Assert.Less(Vector2.Distance(main.Place.Actor("courier").Feet, at), 1f, "The fog thins round the courier");
            Clock.Seconds = 300;
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            Assert.That(Global("_Fog"), Is.InRange(.4f, .6f), "Lifting");
            Game.Phase = Phase.Midday;
            Clock.Seconds = 400;
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            Assert.AreEqual(0f, Global("_Fog"), "Gone by midday");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator LightningStrikesInAStorm() => PostGameTest.Run(async main =>
        {
            await On(main, Weather.Storm, 400, "square", "from_east");
            var (flashes, rolls) = (Lightning.Flashes, Lightning.Rolls);
            for (var end = Time.time + 25; Time.time < end && Lightning.Rolls == rolls;) await Awaitable.NextFrameAsync();
            Assert.Greater(Lightning.Flashes, flashes, "No lightning in 25 s of storm");
            Assert.Greater(Lightning.Rolls, rolls, "No thunder after the lightning");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheStormDropsUnderItsThunder() => PostGameTest.Run(async main =>
        {
            await On(main, Weather.Storm, 400, "square", "from_east");
            var (rolls, full) = (Lightning.Rolls, 0f);
            for (var end = Time.time + 25; Time.time < end && Lightning.Rolls == rolls;)
            {
                full = Sound.AmbienceVolume;
                await Awaitable.NextFrameAsync();
            }
            Assert.Greater(Lightning.Rolls, rolls, "No thunder in 25 s of storm");
            Assert.Greater(full, 0f, "The storm is sounding");
            Time.timeScale = 1; // the roll in real seconds, with no next strike before it is over
            for (var end = Time.unscaledTime + .6f; Time.unscaledTime < end;) await Awaitable.NextFrameAsync();
            Assert.That(Sound.AmbienceVolume, Is.LessThan(full * .8f), "The storm stays up over the thunder");
            for (var end = Time.unscaledTime + 4; Time.unscaledTime < end;) await Awaitable.NextFrameAsync();
            Assert.That(Sound.AmbienceVolume, Is.EqualTo(full).Within(.01f), "The storm comes back after the roll");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator NoLightningOnADrizzle() => PostGameTest.Run(async main =>
        {
            await On(main, Weather.Drizzle, 400, "square", "from_east");
            var flashes = Lightning.Flashes;
            for (var end = Time.time + 25; Time.time < end;) await Awaitable.NextFrameAsync();
            Assert.AreEqual(flashes, Lightning.Flashes);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheRadioGivesTomorrowsForecast() => PostGameTest.Run(async main =>
        {
            Game.Seed = Seed;
            Game.Day = 12; // tomorrow, day 13, is a full moon
            var said = new List<string>();
            main.Talk.Said += said.Add;
            await PostGameTest.Use(main, "radio");
            main.Talk.Said -= said.Add;
            CollectionAssert.AreEqual(Almanac.Forecast(Seed, 12), said);
            Assert.AreEqual(2, said.Count, "The high tide tomorrow night");
        });

        // A story chapter with nothing in it: Satria in the square at dusk.
        sealed class Quiet : Chapter
        {
            public Quiet(Main main) : base(main) { }
            public override Phase StartPhase => Phase.Dusk;
            public override Awaitable Start() => Go("square", "from_east");
        }
    }
}
