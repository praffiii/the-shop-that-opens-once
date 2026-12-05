using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Shop.Tests
{
    /// <summary>
    /// Si Gigi Batu's part of the post-game: Father's brass hook tied back on his rod, the first time Satria fishes with
    /// both, which opens the deep-sea mythics.
    /// </summary>
    public sealed class SiGigiBatuTest
    {
        [Test]
        public void TheHookIsFittedOnceOnFathersRod() => RajaMuaraTest.Saved(() =>
        {
            void Ready()
            {
                Catches.Raw = null;
                Game.StartChapter(Game.PostGame, Phase.Night);
                Catches.GiveRod(Game.Day - 1);
                if (!Game.Bag.Contains(RajaMuara.Hook)) Game.Bag.Add(RajaMuara.Hook); // the chapter keeps the bag
            }
            void Breaks(string what, System.Action change)
            {
                Ready();
                change();
                Assert.IsFalse(SiGigiBatu.FitDue, what);
            }
            Ready();
            Assert.IsTrue(SiGigiBatu.FitDue, "Father's rod chosen and the hook in the bag");
            Breaks("only in the post-game", () => Game.StartChapter(7, Phase.Night));
            Breaks("only on Father's rod", () => Catches.Rod = "bambu");
            Breaks("only with the hook", () => Game.Bag.Remove(RajaMuara.Hook));
            Breaks("only once", () => Catches.FitHook(Game.Day - 1));
        });

        [Test]
        public void HeRisesOnlyWhenEveryConditionHolds() => RajaMuaraTest.Saved(() =>
        {
            var sky = Sky.Now;
            try
            {
                void Ready()
                {
                    Catches.Raw = null;
                    Game.StartChapter(Game.PostGame, Phase.Night);
                    while (!Almanac.HighTide(Game.Day)) Game.Day++;
                    Catches.GiveRod(Game.Day - 1);
                    Catches.FitHook(Game.Day - 1);
                    Catches.Keep("belanak");
                    Catches.Bait = Bait.Ikan;
                    Sky.Show(WeatherMix.Of(Weather.Storm), Vector2.zero);
                }
                void Breaks(string what, System.Action change, bool dozing = false)
                {
                    Ready();
                    change();
                    Assert.IsFalse(SiGigiBatu.Rises(dozing), what);
                }
                Ready();
                Assert.IsTrue(SiGigiBatu.Rises(false), "every condition holds");
                Ready();
                Game.Phase = Phase.Dusk;
                Assert.IsTrue(SiGigiBatu.Rises(false), "from dusk");
                Breaks("only in the post-game", () => Game.StartChapter(7, Phase.Night));
                Breaks("not in the morning", () => Game.Phase = Phase.Morning);
                Breaks("not at midday", () => Game.Phase = Phase.Midday);
                Breaks("only in a storm", () => Sky.Show(WeatherMix.Of(Weather.Drizzle), Vector2.zero));
                Breaks("only at high tide", () => Game.Day++);
                Breaks("only with the hook fitted", () =>
                {
                    Catches.Raw = null;
                    Catches.GiveRod(Game.Day - 1);
                    Catches.Keep("belanak");
                    Catches.Bait = Bait.Ikan;
                });
                Breaks("only on Father's rod", () => Catches.Rod = "bambu");
                Breaks("not on worms", () => Catches.Bait = Bait.Cacing);
                Breaks("only while the whole fish is kept", () => Catches.Keep(null));
                Breaks("only with Satria awake", () => { }, dozing: true);
                Breaks("only till he is met", () => Catches.Meet(SiGigiBatu.Id, Game.Day - 1));
                Breaks("not again the day he got away", () => Catches.Escape(Game.Day));
                Ready();
                Catches.Escape(Game.Day - 1);
                Assert.IsTrue(SiGigiBatu.Rises(false), "another storm at high tide, he comes again");
            }
            finally { Sky.Show(sky, Vector2.zero); }
        });

        [Test]
        public void CalmTakesTheRainAway()
        {
            var storm = FishLight.Now(Phase.Night, 0, WeatherMix.Of(Weather.Storm), 4);
            Assert.Greater(FishingScene.Drops(storm, 0), 0);
            Assert.AreEqual(0, FishingScene.Drops(storm, 1));
            Assert.That(FishingScene.Drops(storm, .5f), Is.InRange(1, FishingScene.Drops(storm, 0) - 1));
        }

        [Test]
        public void CalmStillsTheStormSea()
        {
            var (scene, shot, storm) = (new FishingScene(), new Shot(), FishLight.Now(Phase.Night, 0, WeatherMix.Of(Weather.Storm), 4));
            int Colours(float calm)
            {
                shot.Clear();
                shot.Calm = calm;
                scene.Draw(shot, storm, "ayah", "merahputih", 0);
                var p = scene.Texture.GetPixels32(); // the scene is drawn top row first
                var seen = new HashSet<Color32>();
                for (var y = 136; y < FishingScene.H; y++) // the sea below the water line
                    for (var x = 0; x < FishingScene.W; x++) seen.Add(p[y * FishingScene.W + x]);
                return seen.Count;
            }
            Assert.Less(Colours(1), Colours(0) / 2, "glassy: the swell's lit faces, dark backs and foam gone");
        }

        [Test]
        public void TheEyeFillsTheFrame()
        {
            var (scene, shot, night) = (new FishingScene(), new Shot(), FishLight.Now(Phase.Night, 0, WeatherMix.Of(Weather.Storm), 4));
            shot.Clear();
            shot.Gigi = ("eye", 0, Vector2Int.zero);
            scene.Draw(shot, night, "ayah", "merahputih", 0);
            var (p, eye) = (scene.Texture.GetPixels32(), Art.Texture("fish/gigi_eye").GetPixels32()); // the scene top row first, the strip bottom row first
            var w = Art.Texture("fish/gigi_eye").width;
            for (var y = 0; y < FishingScene.H; y++)
                for (var x = 0; x < FishingScene.W; x++)
                    Assert.AreEqual(eye[(FishingScene.H - 1 - y) * w + x], p[y * FishingScene.W + x], $"({x}, {y})");
        }

        [Test]
        public void TheJettyStandsInFrontOfHim()
        {
            var (scene, shot, night) = (new FishingScene(), new Shot(), FishLight.Now(Phase.Night, 0, WeatherMix.Of(Weather.Clear), 4));
            Color32[] Drawn((string, int, Vector2Int)? gigi)
            {
                shot.Clear();
                shot.Gigi = gigi;
                scene.Draw(shot, night, "ayah", "merahputih", 0);
                return scene.Texture.GetPixels32();
            }
            var (bare, under) = (Drawn(null), Drawn(("shadow", 1, Vector2Int.zero))); // frame 1: under the jetty
            var post = 125 * FishingScene.W + 194; // the jetty's end post, in the water, inside his shape
            Assert.AreEqual(bare[post], under[post], "the post stands in front of him");
            var changed = 0;
            for (var i = 0; i < bare.Length; i++) if (!bare[i].Equals(under[i])) changed++;
            Assert.Greater(changed, 1000, "his shape darkens the sea round it");
        }

        [Test]
        public void HisLayersAndSoundsAreExported()
        {
            foreach (var layer in new[] { "fin", "shadow", "rise", "eye", "tail" })
            {
                var path = "fish/gigi_" + layer;
                Assert.IsTrue(Art.HasJson(path), path);
                var (j, tex) = (Art.Json(path), Art.Texture(path));
                Assert.IsNotNull(tex, path);
                Assert.AreEqual((int)j["frames"] * (int)j["w"], tex.width, $"{path}: its frames side by side");
                Assert.AreEqual((int)j["h"], tex.height, path);
                Assert.IsNotNull(j["x"], path);
                Assert.IsNotNull(j["y"], path);
            }
            var eye = Art.Json("fish/gigi_eye");
            Assert.AreEqual(FishingScene.W, (int)eye["w"], "the eye fills the frame");
            Assert.AreEqual(FishingScene.H, (int)eye["h"]);
            Assert.GreaterOrEqual((int)eye["frames"], 4, "the membrane rolls up in steps");
            Assert.IsNotNull(Art.Json("fish/gigi_rise")["corner"], "where the line and the brass hook sit in his jaw");
            Assert.IsNotNull(Art.Texture("fish/gigi_tooth"));
            foreach (var clip in new[] { "gigi_thrum", "gigi_surge", "gigi_jaws" })
                Assert.IsNotNull(Resources.Load<AudioClip>("Art/sound/" + clip), clip);
        }

        [Test]
        public void EveryHookLineHasItsIndonesian()
        {
            var language = Lang.Current;
            try
            {
                Lang.Current = 1;
                Lang.Missing.Clear();
                var (title, line, footer) = SiGigiBatu.FitCard;
                foreach (var words in new[] { title, line, footer, SiGigiBatu.Fitted, SiGigiBatu.HookedRod }) Lang.T(words);
                foreach (var words in SiGigiBatu.Tale) Lang.T(words);
                foreach (var words in new[] { SiGigiBatu.Fin, SiGigiBatu.Breath, SiGigiBatu.Jaws, SiGigiBatu.Leaving, SiGigiBatu.MetCard.Line, SiGigiBatu.MetCard.Footer }) Lang.T(words);
                CollectionAssert.IsEmpty(Lang.Missing);
            }
            finally { Lang.Current = language; }
        }

        // Raja Muara met yesterday, so the hook is in the bag, and Father's rod his since then and chosen
        static void Hooked()
        {
            Catches.GiveRod(Game.Day - 1);
            Catches.Meet(RajaMuara.Id, Game.Day - 1);
            RajaMuara.KeepHook();
        }

        // how many frames a gift card showed till the wait began
        static async Awaitable<int> GiftsTillTheWait(Main main)
        {
            var gifts = 0;
            await FishingTest.Open(main);
            while (main.Fishing.State is not FishingView.Beat.Waiting)
            {
                if (main.Fishing.Gift != null) gifts++;
                await Awaitable.NextFrameAsync();
            }
            return gifts;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheFirstCastFitsTheHook() => FishingTest.Run(async main =>
        {
            Main.Auto = false; // the card waits for Space
            Hooked();
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.Gift == SiGigiBatu.FitCard.Title, "the fitting card");
            Assert.AreEqual(Game.Day, Catches.HookDay, "fitted before the card, so a quit on it still counts");
            Assert.AreEqual(SiGigiBatu.Fitted, main.Fishing.Line, "Arlo says it");
            Assert.AreEqual(FishingView.Beat.Telling, main.Fishing.State, "nothing comes to the float meanwhile");
            await FishingTest.Press(Key.Space);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Waiting, "the wait after it");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheHookIsFittedOnlyOnce() => FishingTest.Run(async main =>
        {
            Hooked();
            Catches.FitHook(Game.Day - 1);
            Assert.AreEqual(0, await GiftsTillTheWait(main));
            Assert.AreEqual(Game.Day - 1, Catches.HookDay);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator AnotherRodFitsNothing() => FishingTest.Run(async main =>
        {
            Hooked();
            Catches.Rod = "bambu";
            Assert.AreEqual(0, await GiftsTillTheWait(main));
            Assert.AreEqual(0, Catches.HookDay, "it waits for Father's rod");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheCardWaitsForTheWave() => FishingTest.Run(async main =>
        {
            Main.Auto = false;
            Time.captureDeltaTime = .1f; // slow frames: the float lands while the opening wave is still crossing
            Hooked();
            await FishingTest.Open(main);
            await FishingTest.Until(() => main.Fishing.Gift != null, "the fitting card");
            Assert.IsTrue(FishingTest.Node(main, "shade").GetComponent<UnityEngine.UI.Image>().enabled, "the wave has gone before the card holds the view still");
        });

        [Test]
        public void TheTaleIsDueTheDayAfterTheFitting() => RajaMuaraTest.Saved(() =>
        {
            void Ready()
            {
                Catches.Raw = null;
                Game.StartChapter(Game.PostGame, Phase.Dusk);
                Catches.FitHook(Game.Day - 1);
            }
            void Breaks(string what, System.Action change, bool arlo = true, bool dozing = false)
            {
                Ready();
                change();
                Assert.IsFalse(SiGigiBatu.TaleDue(arlo, dozing), what);
            }
            Ready();
            Assert.IsTrue(SiGigiBatu.TaleDue(true, false), "the day after the fitting, Arlo here, Satria awake");
            Breaks("not without Arlo", () => { }, arlo: false);
            Breaks("not while Satria dozes", () => { }, dozing: true);
            Breaks("not on the fitting day", () => { Catches.Raw = null; Catches.FitHook(Game.Day); });
            Breaks("not before the hook is fitted", () => Catches.Raw = null);
            Breaks("only in the post-game", () => Game.StartChapter(7, Phase.Dusk));
            Breaks("once", Catches.TellTale);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheTaleIsToldAfterTheFirstCast() => FishingTest.Run(async main =>
        {
            Main.Auto = false; // the talk box waits for Space
            var said = new List<string>();
            main.Talk.Said += said.Add;
            try
            {
                Hooked();
                Catches.FitHook(Game.Day - 1);
                await FishingTest.Open(main);
                await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Telling && main.Talk.Open, "Arlo telling the tale");
                Assert.IsNull(main.Fishing.Biting, "no fish comes while he talks");
                await FishingTest.Press(Key.Escape);
                Assert.IsTrue(main.Fishing.Open, "Esc waits for the tale's end");
                await RajaMuaraTest.Through(main);
                CollectionAssert.AreEqual(SiGigiBatu.Tale, said);
                Assert.IsTrue(Catches.ToldGigi);
                await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Waiting, "the wait after it");
            }
            finally { main.Talk.Said -= said.Add; }
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheTaleIsToldOnce() => FishingTest.Run(async main =>
        {
            Hooked();
            Catches.FitHook(Game.Day - 1);
            Catches.TellTale();
            var telling = false;
            await FishingTest.Open(main);
            while (main.Fishing.State is not FishingView.Beat.Waiting)
            {
                telling |= main.Fishing.State == FishingView.Beat.Telling;
                await Awaitable.NextFrameAsync();
            }
            Assert.IsFalse(telling, "told already");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheTaleFitsTheTalkBox() => FishingTest.Run(async main =>
        {
            var language = Lang.Current;
            try
            {
                await main.Talk.Say("Arlo", "arlo", "Hm."); // Main.Auto: each Say returns after a frame
                var twoLines = main.Talk.BoxRect.height; // the box's least height holds two lines
                foreach (var lang in new[] { 0, 1 })
                {
                    Lang.Current = lang;
                    foreach (var line in SiGigiBatu.Tale)
                    {
                        await main.Talk.Say("Arlo", "arlo", line);
                        Assert.AreEqual(twoLines, main.Talk.BoxRect.height, $"{Lang.Names[lang]}: \"{Lang.T(line)}\" needs a third line");
                    }
                }
                main.Talk.Close();
            }
            finally { Lang.Current = language; }
        });
    }
}
