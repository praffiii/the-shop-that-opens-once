using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Shop.Tests
{
    /// <summary>
    /// Naga Kabut, the first of the mythics after Si Gigi Batu, and the frame they share (<see cref="Myths"/>,
    /// <see cref="MythBeats"/>): the tale, his sign in the fog, the held breath, the bite on the weaving bar, his rise,
    /// his gaze and his leaving, the card, the scale on the jetty's rail and the gold page.
    /// </summary>
    public sealed class NagaKabutTest
    {
        // Si Gigi Batu met yesterday, Father's rod with the brass hook, every tale and memory told: the cast goes straight
        // to the wait, on a foggy morning
        internal static IEnumerator FoggyMorning(System.Func<Main, Awaitable> test) => FishingTest.Run(async main =>
        {
            Main.Auto = false;
            Catches.Tell(Game.Day);
            Game.Seed = 1;
            while (Almanac.WeatherOn(Game.Seed, Game.Day) != Weather.Fog) Game.Seed++;
            Catches.GiveRod(Game.Day - 2);
            Catches.FitHook(Game.Day - 2);
            Catches.TellTale();
            Catches.Meet(SiGigiBatu.Id, Game.Day - 1);
            Catches.TellMythTale(Game.Day);
            await Awaitable.NextFrameAsync();
            Assert.GreaterOrEqual(Sky.Now.Fog, .5f, "the fog is in");
            await test(main);
        }, Phase.Morning);

        [UnityTest, Timeout(180000)]
        public IEnumerator HisSignComesThenTheHeldBreathThenTheBite() => FoggyMorning(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.Line == Myths.NagaKabut.Sign, "his sign in the fog");
            Assert.AreSame(Myths.NagaKabut, main.Fishing.Myth);
            await FishingTest.Until(() => main.Fishing.Shot.MythBeat == MythPhase.Sign, "his humps in the fog");
            Assert.IsFalse(main.Fishing.Breath, "the breath comes after the sign");
            await FishingTest.Until(() => main.Fishing.Breath, "the held breath");
            Assert.IsTrue(Sound.Hush, "the music hushed");
            Assert.AreEqual(Myths.NagaKabut.Breath, main.Fishing.Line, "Arlo whispers");
            var land = main.Fishing.Shot.Land;
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "his bite");
            Assert.Less(main.Fishing.Shot.Land.x, land.x + 1, "the float dragged aside, not under");
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.Bar != null, "the bar");
            Assert.AreEqual(ReelKind.Coil, main.Fishing.Bar.Kind, "his line weaves");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator AFullMeterMeetsHimAndHeLeavesHisScale() => FoggyMorning(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "his bite");
            await FishingTest.Press(Key.Space);
            await FishingTest.Reel(main);
            Assert.AreEqual(FishingView.Beat.Rising, main.Fishing.State, "reeled in, he rises");
            await FishingTest.Until(() => main.Fishing.Shot.MythBeat == MythPhase.Gaze, "his gaze");
            await FishingTest.Until(() => main.Fishing.Shot.MythBeat == MythPhase.Leave, "his leaving");
            await FishingTest.Until(() => main.Fishing.Gift != null, "the met card");
            Assert.AreEqual("Naga Kabut", main.Fishing.Gift);
            Assert.AreEqual(Game.Day, Catches.Met(Myths.NagaKabut.Id)?.MetDay, "met this morning");
            Assert.IsNull(Catches.Get(Myths.NagaKabut.Id), "never a catch");
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Ready, "ready again");
            Assert.IsFalse(Sound.Hush, "the music back");
            Assert.IsNull(main.Fishing.Myth);
            await FishingTest.Press(Key.Escape);
            await FishingTest.Until(() => !main.Fishing.Open && main.Place.Controls, "the jetty again");
            Assert.IsTrue(main.Place.World.Shows(Myths.NagaKabut.Trace), "his scale on the rail");
            Assert.IsTrue(main.Place.Hotspots().Any(h => h.Id == "scale"), "and it can be looked at");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator AnEmptyMeterLetsHimGoTillAnotherFog() => FoggyMorning(async main =>
        {
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "his bite");
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Fighting, "the fight");
            await FishingTest.Until(() => main.Fishing.State != FishingView.Beat.Fighting, "never reeling"); // his weave crosses any held zone
            Assert.AreEqual(FishingView.Beat.Diving, main.Fishing.State, "the meter empty, he gets away");
            Assert.AreEqual(Game.Day, Catches.EscapedDay);
            Assert.AreEqual(Myths.NagaKabut.Breath, main.Fishing.Line, "Arlo says nothing more");
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Ready, "ready again");
            Assert.IsNull(Catches.Met(Myths.NagaKabut.Id));
            await FishingTest.Press(Key.Space);
            Myth came = null;
            await FishingTest.Until(() => (came ??= main.Fishing.Myth) != null || main.Fishing.State == FishingView.Beat.Bite, "the next bite");
            Assert.IsNull(came, "not again today: an ordinary fish");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator ArloTellsHisTaleAfterTheFirstCast() => FishingTest.Run(async main =>
        {
            Main.Auto = false; // the talk box waits for Space
            var said = new List<string>();
            main.Talk.Said += said.Add;
            try
            {
                Catches.Tell(Game.Day);
                Catches.GiveRod(Game.Day - 2);
                Catches.FitHook(Game.Day - 2);
                Catches.TellTale();
                Catches.Meet(SiGigiBatu.Id, Game.Day - 1);
                await FishingTest.Open(main);
                await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Telling && main.Talk.Open, "Arlo telling the tale");
                await RajaMuaraTest.Through(main);
                CollectionAssert.AreEqual(Myths.NagaKabut.Tale, said);
                Assert.AreEqual(1, Catches.Tales);
                await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Waiting, "the wait after it");
            }
            finally { main.Talk.Said -= said.Add; }
        }, Phase.Morning); // a morning: at this dusk Senandung Senja sings, and he keeps it for her

        [UnityTest, Timeout(120000)]
        public IEnumerator HisTaleFitsTheTalkBox() => FishingTest.Run(async main =>
        {
            var language = Lang.Current;
            try
            {
                await main.Talk.Say("Arlo", "arlo", "Hm.");
                var twoLines = main.Talk.BoxRect.height;
                foreach (var lang in new[] { 0, 1 })
                {
                    Lang.Current = lang;
                    foreach (var line in Myths.All.SelectMany(m => m.Tale))
                    {
                        await main.Talk.Say("Arlo", "arlo", line);
                        Assert.AreEqual(twoLines, main.Talk.BoxRect.height, $"{Lang.Names[lang]}: \"{Lang.T(line)}\" needs a third line");
                    }
                }
                main.Talk.Close();
            }
            finally { Lang.Current = language; }
        });

        // one frame of him: his beat at t seconds into it, on a foggy morning, the rod at rest
        static Color32[] Drawn(FishingScene scene, MythPhase? phase, float t)
        {
            var shot = new Shot();
            shot.Clear();
            (shot.Myth, shot.MythBeat, shot.MythT, shot.Rod, shot.Land) = (phase == null ? null : Myths.NagaKabut, phase, t, FishingView.RestRod, new Vector2Int(262, 147));
            scene.Draw(shot, FishLight.Now(Phase.Morning, 0, MythsTest.Fog, 2), "ayah", "merahputih", 0);
            return scene.Texture.GetPixels32();
        }

        static int Changed(Color32[] a, Color32[] b) => a.Where((c, i) => !c.Equals(b[i])).Count();

        [Test]
        public void HeRisesOutOfTheFogAndTheSea()
        {
            var (scene, m) = (new FishingScene(), Myths.NagaKabut);
            var (bare, hushed) = (Drawn(scene, null, 0), Drawn(scene, MythPhase.Breath, 2));
            var (early, risen) = (Drawn(scene, MythPhase.Rise, 0), Drawn(scene, MythPhase.Rise, m.Up - .01f));
            MythsTest.Laid(m, FishingScene.MotionFrame(m, MythPhase.Rise, m.Up - .01f), bare, risen);
            Assert.Less(Changed(hushed, early), Changed(hushed, risen) / 3, "only the sea stirring as he starts, under the same hush");
        }

        [Test]
        public void HisFogClosesOverTheJettyAsHeGoes()
        {
            var scene = new FishingScene();
            var (bare, fog) = (Drawn(scene, null, 0), Drawn(scene, MythPhase.Leave, 2.4f));
            float Light(Color32[] p) => Enumerable.Range(112, 12).SelectMany(y => Enumerable.Range(150, 48).Select(x => p[y * FishingScene.W + x])).Sum(c => c.r + c.g + c.b);
            Assert.Greater(Light(fog), Light(bare) * 1.1f, "the jetty and its ants pale in his fog");
            var gone = Drawn(scene, MythPhase.Leave, Myths.NagaKabut.Leave);
            Assert.AreEqual(0, Enumerable.Range(0, FishingScene.W * 100).Count(i => i % FishingScene.W >= 228 && !gone[i].Equals(bare[i])), "then the fog lifts off an empty sky");
        }

        [Test]
        public void HisEyeFillsTheFrame()
        {
            var scene = new FishingScene();
            var g = 1;
            var p = Drawn(scene, MythPhase.Gaze, g);
            var tex = Art.Texture("fish/naga_kabut_gaze");
            var eye = tex.GetPixels32();
            var (w, frame, bob) = (FishingScene.W, MythBeats.GazeFrame(g), Pix.Round(Mathf.Sin(g * 1.3f) * 1.2f));
            for (var y = 4; y < FishingScene.H - 4; y += 7)
                for (var x = 0; x < w; x += 9)
                    Assert.AreEqual(eye[(tex.height - 1 - (y - bob)) * tex.width + frame * w + x], p[y * w + x], $"({x}, {y})");
            var ink = new Color32(42, 27, 34, 255);
            var cut = Drawn(scene, MythPhase.Gaze, MythBeats.Cut - .01f);
            Assert.Greater(cut.Count(c => c.Equals(ink)), cut.Length * 9 / 10, "the cut is dark between him and his eye");
        }

        [Test]
        public void TheFogThickensInTheHeldBreath()
        {
            var scene = new FishingScene();
            var (bare, breath) = (Drawn(scene, null, 0), Drawn(scene, MythPhase.Breath, 2));
            var lighthouse = 50 * FishingScene.W + 98;
            Assert.AreNotEqual(bare[lighthouse], breath[lighthouse], "the lighthouse gone into it");
            Assert.Greater(Changed(bare, breath), FishingScene.W * 60, "a veil over the sky and the far sea");
        }
    }
}
