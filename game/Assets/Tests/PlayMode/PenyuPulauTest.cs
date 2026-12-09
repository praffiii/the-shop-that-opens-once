using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Shop.Tests
{
    /// <summary>
    /// Penyu Pulau, the fourth later mythic, the old turtle whose shell is the far island: the island breathing on the
    /// horizon, the birds leaving it in the held breath, the heavy bar, the island gone from the horizon the day it is
    /// met, and the coconut on the sand that sprouts a few days later.
    /// </summary>
    public sealed class PenyuPulauTest
    {
        // Raja Muara and Si Gigi Batu met, Father's rod with the brass hook, every tale and memory told: the cast goes
        // straight to the wait, at a clear midday
        static IEnumerator ClearMidday(System.Func<Main, Awaitable> test) => FishingTest.Run(async main =>
        {
            Main.Auto = false;
            Catches.Tell(Game.Day);
            Game.Seed = 1;
            while (Almanac.WeatherOn(Game.Seed, Game.Day) != Weather.Clear) Game.Seed++;
            Catches.GiveRod(Game.Day - 3);
            Catches.Meet(RajaMuara.Id, Game.Day - 3);
            Catches.FitHook(Game.Day - 2);
            Catches.TellTale();
            Catches.Meet(SiGigiBatu.Id, Game.Day - 1);
            Catches.TellMythTale(Game.Day);
            await Awaitable.NextFrameAsync();
            await test(main);
        }, Phase.Midday);

        [UnityTest, Timeout(180000)]
        public IEnumerator TheIslandBreathesThenItsBirdsFlyThenAHeavyBite() => ClearMidday(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Waiting, "the wait");
            Assert.AreSame(Myths.PenyuPulau, main.Fishing.Myth, "it comes to this cast");
            await FishingTest.Until(() => main.Fishing.Shot.MythBeat == MythPhase.Sign || main.Fishing.State != FishingView.Beat.Waiting, "the island breathing");
            Assert.AreEqual(MythPhase.Sign, main.Fishing.Shot.MythBeat);
            await FishingTest.Until(() => main.Fishing.Breath, "the held breath");
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "its bite");
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.Bar != null, "the bar");
            Assert.AreEqual(ReelKind.Heavy, main.Fishing.Bar.Kind, "it pulls heavily");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator AFullMeterMeetsItAndItsCoconutSproutsOnTheSand() => ClearMidday(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "its bite");
            await FishingTest.Press(Key.Space);
            await FishingTest.Reel(main);
            await FishingTest.Until(() => main.Fishing.Gift != null, "the met card");
            Assert.AreEqual("Penyu Pulau", main.Fishing.Gift);
            Assert.AreEqual(Game.Day, Catches.Met(Myths.PenyuPulau.Id)?.MetDay);
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Ready, "ready again");
            await FishingTest.Press(Key.Escape);
            await FishingTest.Until(() => !main.Fishing.Open && main.Place.Controls, "the jetty again");
            var world = main.Place.World;
            Assert.IsTrue(world.Shows(Myths.PenyuPulau.Trace), "a coconut washed up on the sand");
            Assert.IsFalse(world.Shows(Myths.PenyuPulau.Grows), "not sprouted yet");
            Assert.IsTrue(main.Place.Hotspots().Any(h => h.Id == "coconut"), "and it can be looked at");
            Game.Day += Myth.GrowDays;
            main.Place.FollowStory();
            Assert.IsFalse(world.Shows(Myths.PenyuPulau.Trace), "the coconut");
            Assert.IsTrue(world.Shows(Myths.PenyuPulau.Grows), "has sprouted");
            Assert.IsTrue(main.Place.Hotspots().Any(h => h.Id == "sprout"), "and the sprout can be looked at");
        });

        // one frame of it: its beat at t seconds into it, at a clear midday, the rod at rest
        static Color32[] Drawn(FishingScene scene, MythPhase? phase, float t)
        {
            var shot = new Shot();
            shot.Clear();
            (shot.Myth, shot.MythBeat, shot.MythT, shot.Rod, shot.Land) = (phase == null ? null : Myths.PenyuPulau, phase, t, FishingView.RestRod, new Vector2Int(262, 147));
            scene.Draw(shot, FishLight.Now(Phase.Midday, 0, default, 0), "ayah", "merahputih", 0);
            return scene.Texture.GetPixels32();
        }

        static int Changed(Color32[] a, Color32[] b, System.Func<int, int, bool> where) =>
            a.Where((c, i) => !c.Equals(b[i]) && where(i % FishingScene.W, i / FishingScene.W)).Count();

        // the far island on the horizon
        static bool Island(int x, int y) => x is >= 140 and < 214 && y is >= 58 and < FishingScene.Horizon;

        [Test]
        public void TheIslandBreathesOnTheHorizonThenItsBirdsFly()
        {
            var scene = new FishingScene();
            var bare = Drawn(scene, null, 0);
            Assert.Greater(Changed(bare, Drawn(scene, MythPhase.Sign, 2.4f), Island), 10, "the island risen with its breath");
            Assert.Greater(Changed(bare, Drawn(scene, MythPhase.Breath, 1.5f), (x, y) => y < 58), 3, "birds up off it");
        }

        [Test]
        public void TheIslandIsGoneTheDayItIsMet() => MythsTest.InSky(() =>
        {
            var scene = new FishingScene();
            MythsTest.Ready(Phase.Midday, default);
            var bare = Drawn(scene, null, 0);
            Assert.Greater(Changed(bare, Drawn(scene, MythPhase.Rise, 3), Island), 150, "it swam to the jetty");
            Catches.Meet(Myths.PenyuPulau.Id, Game.Day);
            Assert.Greater(Changed(bare, Drawn(scene, null, 0), Island), 150, "gone from the horizon the rest of the day");
            Game.Day++;
            Assert.AreEqual(0, Changed(bare, Drawn(scene, null, 0), Island), "and back the next");
        });
    }
}
