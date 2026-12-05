using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shop.Tests
{
    /// <summary>
    /// The post-game's day runs by itself: the phases turn in order and the night rolls into the next day's morning, the
    /// light blends over a phase's last minute, the dial's hand follows the clock, the clock stops for a talk but not
    /// for the fishing view, at a turn the villagers walk off and on through the ways out, a job going on as it was, and
    /// resting till a time already gone today wakes tomorrow.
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
        public IEnumerator TheFishingThemePlaysOnAcrossATurn() => FishingTest.Run(async main =>
        {
            await FishingTest.Open(main);
            Clock.Seconds = 1079.5f; // the last half second of the dusk
            Clock.Speed = 1;
            while (Game.Phase != Phase.Night) await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            Assert.AreEqual("fishing", Sound.Music, "The night came in with the coast's music over the fishing");
            while (main.Fishing.Open && main.Fishing.State != FishingView.Beat.Stowing) await FishingTest.Press(UnityEngine.InputSystem.Key.Escape);
            await FishingTest.Until(() => !main.Fishing.Open && main.Place.Controls, "the jetty again");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator ArloWaitsTillSatriaStopsFishing() => FishingTest.Run(async main =>
        {
            var arlo = main.Place.Actor("arlo");
            var at = arlo.Feet;
            await FishingTest.Open(main);
            (Clock.Seconds, Clock.Speed) = (Clock.Start(Phase.Midday) - .3f, 1); // the morning's last moment
            while (Game.Phase != Phase.Midday) await Awaitable.NextFrameAsync();
            Clock.Speed = 0;
            for (var end = Time.time + 3; Time.time < end;) await Awaitable.NextFrameAsync();
            Assert.AreEqual("fish", main.Place.Who("arlo").Pose, "Arlo fishes on beside Satria in the view");
            Assert.Less(Vector2.Distance(at, arlo.Feet), 1f, "Arlo stays on the jetty while the view is open");
            while (main.Fishing.Open && main.Fishing.State != FishingView.Beat.Stowing) await FishingTest.Press(UnityEngine.InputSystem.Key.Escape);
            await FishingTest.Until(() => !main.Fishing.Open && main.Place.Controls, "the jetty again");
            Assert.AreEqual("tend", main.Place.Who("arlo").Pose, "Arlo off to his midday work once Satria stops");
            for (var end = Time.time + 3; Time.time < end;) await Awaitable.NextFrameAsync();
            Assert.Greater(Vector2.Distance(at, arlo.Feet), 4f, "and walking there");
        }, Phase.Morning);

        [UnityTest, Timeout(120000)]
        public IEnumerator VillagersWalkInAndOutByTheWaysOut() => PostGameTest.Run(async main =>
        {
            await main.Go("square", "from_east");
            var place = main.Place;
            var ways = place.Def.Hotspots.Where(h => h.ExitTo != null).Select(h => h.At + h.Spot).ToList();
            var mia = place.Actor("mia");
            var before = new HashSet<Ant>(place.People);
            var seen = before.ToDictionary(a => a, a => (first: a.Feet, last: a.Feet));
            void Track()
            {
                foreach (var a in place.People) seen[a] = seen.TryGetValue(a, out var s) ? (s.first, a.Feet) : (a.Feet, a.Feet);
            }
            Clock.Seconds = 350;
            Clock.Speed = 1;
            while (Game.Phase != Phase.Midday)
            {
                Track();
                await Awaitable.NextFrameAsync();
            }
            for (var end = Time.time + 30; Time.time < end; await Awaitable.NextFrameAsync()) Track();

            var after = new HashSet<Ant>(place.People);
            bool ByAWayOut(Vector2 at) => ways.Any(w => Vector2.Distance(w, at) < 12);
            foreach (var (a, (first, last)) in seen)
            {
                if (!before.Contains(a)) Assert.IsTrue(ByAWayOut(first), $"Someone came in at {first}, not by a way out");
                if (!after.Contains(a)) Assert.IsTrue(ByAWayOut(last), $"Someone went off at {last}, not by a way out");
            }
            Assert.IsTrue(seen.Keys.Any(a => !before.Contains(a)), "Nobody came out for midday");
            Assert.IsTrue(before.Any(a => !after.Contains(a)), "Nobody went home after the morning");
            Assert.AreSame(mia, place.Actor("mia"), "Mia stays herself");
            Assert.Less(Vector2.Distance(mia.Feet, new Vector2(562, 568)), 2f, "Mia goes on to her midday talk");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator AJobCarriesOverTheTurn() => PostGameTest.Run(async main =>
        {
            Villager.Forget();
            await main.Go("station", "from_square");
            var porter = main.Place.Actor("porter").GetComponent<Villager>();
            Clock.Speed = 1;
            while (porter.LapsDone < 1) await Awaitable.NextFrameAsync();
            Clock.Seconds = 359.5f;
            var job = (porter.LapsDone, porter.Piled);
            while (Game.Phase != Phase.Midday) await Awaitable.NextFrameAsync();
            Assert.AreSame(porter, main.Place.Actor("porter").GetComponent<Villager>(), "The porter stays himself");
            Assert.AreEqual(job, (porter.LapsDone, porter.Piled), "The job goes on where it was");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator RestingWakesTodayOrTomorrow() => PostGameTest.Run(async main =>
        {
            Game.Phase = Phase.Dusk;
            main.Talk.Picks.Enqueue("Night");
            await PostGameTest.Use(main, "bed");
            Assert.AreEqual((Phase.Night, 9), (Game.Phase, Game.Day), "The night is still to come today");
            main.Talk.Picks.Enqueue("Morning");
            await PostGameTest.Use(main, "bed");
            Assert.AreEqual((Phase.Morning, 10, 0f), (Game.Phase, Game.Day, Clock.Seconds), "The morning is gone: tomorrow's");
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
