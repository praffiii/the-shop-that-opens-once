using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Shop.Tests
{
    /// <summary>
    /// Si Mata Malam, the second of the later mythics: its pale arm's tip under the lantern, the lantern going out and the
    /// ink spreading in the held breath, the jerking bar, its arms rising round the jetty, its eye, and the sucker rings
    /// on the lantern post.
    /// </summary>
    public sealed class SiMataMalamTest
    {
        // Raja Muara and Si Gigi Batu met, Father's rod with the brass hook, every tale and memory told: the cast goes
        // straight to the wait, on a clear night with no moon
        static IEnumerator MoonlessNight(System.Func<Main, Awaitable> test) => FishingTest.Run(async main =>
        {
            Main.Auto = false;
            while (Almanac.Moon(Game.Day) != 0) Game.Day++;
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
        }, Phase.Night);

        [UnityTest, Timeout(180000)]
        public IEnumerator ItsTipComesThenTheLanternGoesOutThenTheBite() => MoonlessNight(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Waiting, "the wait");
            Assert.AreSame(Myths.SiMataMalam, main.Fishing.Myth, "it comes to this cast");
            await FishingTest.Until(() => main.Fishing.Shot.MythBeat == MythPhase.Sign || main.Fishing.Myth == null || main.Fishing.State != FishingView.Beat.Waiting, "its sign under the lantern");
            Assert.AreEqual(MythPhase.Sign, main.Fishing.Shot.MythBeat, $"{main.Fishing.State}, {main.Fishing.Myth?.Id}, {Game.Phase}, moon {Almanac.Moon(Game.Day)}, rain {Sky.Now.Rain}, \"{main.Fishing.Line}\"");
            if (main.Fishing.Shot.Arlo != null) Assert.AreEqual(Myths.SiMataMalam.Sign, main.Fishing.Line, "Arlo sees it");
            Assert.IsFalse(main.Fishing.Shot.LampOut, "the lantern still lit");
            await FishingTest.Until(() => main.Fishing.Breath, "the held breath");
            if (main.Fishing.Shot.Arlo != null) Assert.AreEqual(Myths.SiMataMalam.Breath, main.Fishing.Line, "Arlo whispers");
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "its bite");
            Assert.IsTrue(main.Fishing.Shot.LampOut, "the lantern gone out");
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.Bar != null, "the bar");
            Assert.AreEqual(ReelKind.Jerk, main.Fishing.Bar.Kind, "its line jerks");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator AFullMeterMeetsItAndItLeavesItsRings() => MoonlessNight(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "its bite");
            await FishingTest.Press(Key.Space);
            await FishingTest.Reel(main);
            await FishingTest.Until(() => main.Fishing.Shot.MythBeat == MythPhase.Gaze, "its eye");
            await FishingTest.Until(() => main.Fishing.Gift != null, "the met card");
            Assert.AreEqual("Si Mata Malam", main.Fishing.Gift);
            Assert.IsFalse(main.Fishing.Shot.LampOut, "the lantern lit again");
            Assert.AreEqual(Game.Day, Catches.Met(Myths.SiMataMalam.Id)?.MetDay);
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Ready, "ready again");
            await FishingTest.Press(Key.Escape);
            await FishingTest.Until(() => !main.Fishing.Open && main.Place.Controls, "the jetty again");
            Assert.IsTrue(main.Place.World.Shows(Myths.SiMataMalam.Trace), "its rings on the lantern post");
            Assert.IsTrue(main.Place.Hotspots().Any(h => h.Id == "rings"), "and they can be looked at");
        });

        // one frame of it: its beat at t seconds into it, on a moonless night, the rod at rest
        static Color32[] Drawn(FishingScene scene, MythPhase? phase, float t)
        {
            var shot = new Shot();
            shot.Clear();
            (shot.Myth, shot.MythBeat, shot.MythT, shot.Rod, shot.Land) = (phase == null ? null : Myths.SiMataMalam, phase, t, FishingView.RestRod, new Vector2Int(262, 147));
            scene.Draw(shot, FishLight.Now(Phase.Night, 0, default, 0), "ayah", "merahputih", 0);
            return scene.Texture.GetPixels32();
        }

        static int Changed(Color32[] a, Color32[] b, System.Func<int, int, bool> where = null) =>
            a.Where((c, i) => !c.Equals(b[i]) && (where == null || where(i % FishingScene.W, i / FishingScene.W))).Count();

        static float Light(Color32[] p) => p.Sum(c => c.r + c.g + c.b);

        [Test]
        public void ItsTipCurlsUpUnderTheLantern()
        {
            var scene = new FishingScene();
            var (bare, early, up) = (Drawn(scene, null, 0), Drawn(scene, MythPhase.Sign, 1), Drawn(scene, MythPhase.Sign, 3));
            bool UnderTheLamp(int x, int y) => x is >= 196 and < 222 && y is >= 120 and < 152;
            Assert.AreEqual(0, Changed(bare, early, UnderTheLamp), "not yet");
            Assert.Greater(Changed(bare, up, UnderTheLamp), 25, "its tip up out of the sea");
        }

        [Test]
        public void TheInkSwallowsTheSeaInTheHeldBreath()
        {
            var scene = new FishingScene();
            var (bare, breath) = (Drawn(scene, null, 0), Drawn(scene, MythPhase.Breath, 2));
            var sea = Enumerable.Range(0, FishingScene.W * FishingScene.H).Where(i => i / FishingScene.W >= 140).ToArray();
            Assert.Less(Light(sea.Select(i => breath[i]).ToArray()), Light(sea.Select(i => bare[i]).ToArray()) * .7f, "the sea gone dark");
        }

        [Test]
        public void ItsArmsRiseEachOutOfItsOwnWater()
        {
            var (scene, m) = (new FishingScene(), Myths.SiMataMalam);
            var (bare, low, risen) = (Drawn(scene, null, 0), Drawn(scene, MythPhase.Rise, .25f), Drawn(scene, MythPhase.Rise, m.Up - .01f));
            MythsTest.Laid(m, FishingScene.MotionFrame(m, MythPhase.Rise, m.Up - .01f), bare, risen);
            // starting to rise, little of it is up out of the sea yet
            bool Sky(int x, int y) => y < 90;
            Assert.Less(Changed(bare, low, Sky), Changed(bare, risen, Sky) / 3, "low yet");
        }

        [Test]
        public void ItsBreachShakesTheFrameAsItsFilmDoes()
        {
            var (scene, m) = (new FishingScene(), Myths.SiMataMalam);
            var shake = Art.Json("fish/si_mata_malam_motion")["shake"];
            var i = Enumerable.Range(0, shake.Count()).First(k => (int)shake[k][0] != 0 && (int)shake[k][1] != 0);
            var shot = new Shot();
            shot.Clear();
            (shot.Myth, shot.MythBeat, shot.MythT) = (m, MythPhase.Rise, (i + .5f) / 15);
            Assert.AreEqual(new Vector2Int((int)shake[i][1], (int)shake[i][0]), scene.MythShake(shot), "sideways and up and down, as the film rolls");
            shot.MythBeat = MythPhase.Gaze;
            Assert.AreEqual(Vector2Int.zero, scene.MythShake(shot), "not under its eye");
        }
    }
}
