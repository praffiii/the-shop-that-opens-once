using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Shop.Tests
{
    /// <summary>
    /// Lentera Laut, the third later mythic and the first met in awe: its lights under the far sea, the plankton's road
    /// and its song in the held breath, the gentle bar, its tail rising before the moon as it dives, and the glowing jar
    /// on the jetty bench.
    /// </summary>
    public sealed class LenteraLautTest
    {
        // Raja Muara and Si Gigi Batu met, Father's rod with the brass hook, every tale and memory told: the cast goes
        // straight to the wait, on a clear night under a full moon
        static IEnumerator FullMoon(System.Func<Main, Awaitable> test) => FishingTest.Run(async main =>
        {
            Main.Auto = false;
            while (Almanac.Moon(Game.Day) != 4) Game.Day++;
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
        public IEnumerator ItsLightsComeThenTheRoadAndTheSongThenAGentleBite() => FullMoon(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Waiting, "the wait");
            Assert.AreSame(Myths.LenteraLaut, main.Fishing.Myth, "it comes to this cast");
            await FishingTest.Until(() => main.Fishing.Shot.MythBeat == MythPhase.Sign || main.Fishing.State != FishingView.Beat.Waiting, "its lights");
            Assert.AreEqual(MythPhase.Sign, main.Fishing.Shot.MythBeat);
            await FishingTest.Until(() => main.Fishing.Breath, "the held breath");
            Assert.IsTrue(Sound.Hush, "the music hushed for its song");
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "its bite");
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.Bar != null, "the bar");
            Assert.AreEqual(ReelKind.Gentle, main.Fishing.Bar.Kind, "it pulls gently");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator AFullMeterMeetsItAndItLeavesTheJar() => FullMoon(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "its bite");
            await FishingTest.Press(Key.Space);
            await FishingTest.Reel(main);
            await FishingTest.Until(() => main.Fishing.Shot.MythBeat == MythPhase.Leave, "its leaving");
            await FishingTest.Until(() => main.Fishing.Gift != null, "the met card");
            Assert.AreEqual("Lentera Laut", main.Fishing.Gift);
            Assert.AreEqual(Game.Day, Catches.Met(Myths.LenteraLaut.Id)?.MetDay);
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Ready, "ready again");
            await FishingTest.Press(Key.Escape);
            await FishingTest.Until(() => !main.Fishing.Open && main.Place.Controls, "the jetty again");
            Assert.IsTrue(main.Place.World.Shows(Myths.LenteraLaut.Trace), "its jar on the bench");
            Assert.IsTrue(main.Place.World.Shows(Myths.LenteraLaut.Trace + "_lit_0"), "glowing in the night");
            Assert.IsTrue(main.Place.Hotspots().Any(h => h.Id == "jar"), "and it can be looked at");
        });

        // one frame of it: its beat at t seconds into it, on a clear full-moon night, the rod at rest
        static Color32[] Drawn(FishingScene scene, MythPhase? phase, float t)
        {
            var shot = new Shot();
            shot.Clear();
            (shot.Myth, shot.MythBeat, shot.MythT, shot.Rod, shot.Land) = (phase == null ? null : Myths.LenteraLaut, phase, t, FishingView.RestRod, new Vector2Int(262, 147));
            scene.Draw(shot, FishLight.Now(Phase.Night, 0, default, 4), "ayah", "merahputih", 0);
            return scene.Texture.GetPixels32();
        }

        static int Changed(Color32[] a, Color32[] b, System.Func<int, int, bool> where) =>
            a.Where((c, i) => !c.Equals(b[i]) && where(i % FishingScene.W, i / FishingScene.W)).Count();

        [Test]
        public void ItsLightsShowUnderTheFarSea()
        {
            var scene = new FishingScene();
            var (bare, lights) = (Drawn(scene, null, 0), Drawn(scene, MythPhase.Sign, 3));
            Assert.Greater(Changed(bare, lights, (x, y) => y is >= 72 and < 84 && x >= 220), 4, "lights under the horizon");
            Assert.AreEqual(0, Changed(bare, lights, (x, y) => y < 72), "none in the sky");
        }

        [Test]
        public void ThePlanktonLightsARoadToTheJetty()
        {
            var scene = new FishingScene();
            var (bare, road) = (Drawn(scene, null, 0), Drawn(scene, MythPhase.Breath, 2.5f));
            float Light(Color32[] p, int x0, int x1, int y0, int y1) =>
                Enumerable.Range(y0, y1 - y0).SelectMany(y => Enumerable.Range(x0, x1 - x0).Select(x => p[y * FishingScene.W + x])).Sum(c => c.g + c.b);
            Assert.Greater(Light(road, 205, 245, 150, 175), Light(bare, 205, 245, 150, 175) * 1.15f, "by the jetty's end");
            Assert.Greater(Light(road, 250, 270, 80, 90), Light(bare, 250, 270, 80, 90) * 1.05f, "and far out");
        }

        [Test]
        public void ItsTailRisesBeforeTheMoonAndDives()
        {
            var scene = new FishingScene();
            var tex = Art.Texture("fish/lentera_laut_leave");
            var px = tex.GetPixels32();
            // the fluke raised (frame 1) is where the drawing has it
            var at = Enumerable.Range(30, 60).SelectMany(y => Enumerable.Range(200, 100).Select(x => (x, y)))
                .First(p => px[(tex.height - 1 - p.y) * tex.width + FishingScene.W + p.x].a >= 128);
            var (bare, raised) = (Drawn(scene, null, 0), Drawn(scene, MythPhase.Leave, 1.8f));
            var want = px[(tex.height - 1 - at.y) * tex.width + FishingScene.W + at.x];
            int Off(Color32 c) => Mathf.Abs(c.r - want.r) + Mathf.Abs(c.g - want.g) + Mathf.Abs(c.b - want.b);
            var i = at.y * FishingScene.W + at.x;
            Assert.Less(Off(raised[i]), Off(bare[i]) / 2, $"the fluke raised: {want} drawn as {raised[i]} under the moon's light, over {bare[i]}");
            Assert.AreEqual(-1, FishingScene.DiveFrame(4), "then gone under");
        }

        [Test]
        public void ItsSongIsLongEnoughForTheHeldBreath()
        {
            var song = Resources.Load<AudioClip>("Art/sound/" + Myths.LenteraLaut.Song);
            Assert.IsNotNull(song);
            Assert.GreaterOrEqual(song.length, MythBeats.Breath + 1, "it sings through the breath and on into the bite");
        }
    }
}
