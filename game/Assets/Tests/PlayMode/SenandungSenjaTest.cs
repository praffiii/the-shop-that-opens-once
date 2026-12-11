using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Shop.Tests
{
    /// <summary>
    /// Senandung Senja, the ant mermaid who sings from the sea off the jetty's end at dusk in the post-game: when she
    /// comes, her song in place of the fishing music, the hint she leaves about a mythic not yet met, Arlo listening
    /// rather than telling a tale over her, her film, and her page in the journal.
    /// </summary>
    public sealed class SenandungSenjaTest
    {
        [Test]
        public void SheSingsTheFirstDuskAfterSiGigiBatuThenEveryFewDays() => MythsTest.InSky(() =>
        {
            MythsTest.Ready(Phase.Dusk, default);
            Assert.IsTrue(Senandung.Due(), "the first dusk after Si Gigi Batu");
            Game.Phase = Phase.Midday;
            Assert.IsFalse(Senandung.Due(), "only at dusk");
            Game.Phase = Phase.Dusk;
            Sky.Show(WeatherMix.Of(Weather.Drizzle), Vector2.zero);
            Assert.IsFalse(Senandung.Due(), "not in the rain");
            Sky.Show(default, Vector2.zero);
            var day = Game.Day;
            Senandung.Hear(day);
            Assert.AreEqual(1, Senandung.Heard);
            Assert.IsFalse(Senandung.Due(), "once a day");
            Game.Day = day + 1;
            Assert.IsFalse(Senandung.Due(), "not the next day");
            Game.Day = day + 5;
            Assert.IsTrue(Senandung.Due(), "again within a few days");
            var next = Enumerable.Range(day + 2, 3).First(d => { Game.Day = d; return Senandung.Due(); });
            Senandung.Hear(next);
            Assert.AreEqual(2, Senandung.Heard, "each song counted");
            Catches.Raw = null;
            Game.StartChapter(Game.PostGame, Phase.Dusk);
            Assert.IsFalse(Senandung.Due(), "never before Si Gigi Batu is met");
        });

        [Test]
        public void HerHintIsAboutTheFirstMythNotYetMet() => MythsTest.InSky(() =>
        {
            MythsTest.Ready(Phase.Dusk, default);
            Assert.AreEqual(Myths.NagaKabut.Hint, Senandung.Hint);
            Catches.Meet(Myths.NagaKabut.Id, Game.Day - 1);
            Assert.AreEqual(Myths.SiMataMalam.Hint, Senandung.Hint, "the next once he is met");
            foreach (var m in Myths.All) Catches.Meet(m.Id, Game.Day - 1);
            Assert.AreEqual(Senandung.AllMet, Senandung.Hint, "and her own line once all are met");
        });

        [Test]
        public void EverythingSheSaysHasItsIndonesian()
        {
            var language = Lang.Current;
            try
            {
                Lang.Current = 1;
                Lang.Missing.Clear();
                foreach (var words in Myths.All.Select(m => m.Hint).Concat(Senandung.Words)) Lang.T(words);
                CollectionAssert.IsEmpty(Lang.Missing);
            }
            finally { Lang.Current = language; }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator HerSongTakesTheMusicThenSheGivesAHintAndLeaves() => FishingTest.Run(async main =>
        {
            Main.Auto = false;
            Catches.Tell(Game.Day);
            Game.Seed = 1;
            while (Almanac.WeatherOn(Game.Seed, Game.Day) != Weather.Clear) Game.Seed++;
            Catches.GiveRod(Game.Day - 3);
            Catches.Meet(RajaMuara.Id, Game.Day - 3);
            Catches.TellTale();
            Catches.Meet(SiGigiBatu.Id, Game.Day - 1);
            Catches.TellMythTale(Game.Day);
            await Awaitable.NextFrameAsync();
            await FishingTest.Open(main);
            Assert.IsNotNull(main.Fishing.Singer, "she is on her rock");
            Assert.AreEqual(1, Senandung.Heard, "her song heard");
            await FishingTest.Until(() => Sound.Music == "senandung", "her song in place of the music");
            await FishingTest.Until(() => main.Fishing.Line == Senandung.Hint, "her hint once the song is over");
            Assert.AreEqual("fishing", Sound.Music, "the fishing music back");
            await FishingTest.Until(() => main.Fishing.Singer == null, "gone again");
        }, Phase.Dusk);

        // Her first song falls on the first dusk after Si Gigi Batu, the day Arlo's first mythic tale is due: he keeps
        // it for a cast after she has gone rather than talk over her (and hold her still for the whole tale).
        [UnityTest, Timeout(180000)]
        public IEnumerator ArloKeepsHisTaleTillHerSongIsOver() => FishingTest.Run(async main =>
        {
            Main.Auto = false;
            Catches.Tell(Game.Day);
            Game.Seed = 1;
            while (Almanac.WeatherOn(Game.Seed, Game.Day) != Weather.Clear) Game.Seed++;
            Catches.GiveRod(Game.Day - 3);
            Catches.Meet(RajaMuara.Id, Game.Day - 3);
            Catches.TellTale();
            Catches.Meet(SiGigiBatu.Id, Game.Day - 1);
            await Awaitable.NextFrameAsync();
            Assert.IsTrue(Myths.TaleDue(true, false), "his first mythic tale is due today");
            await FishingTest.Open(main);
            Assert.IsNotNull(main.Fishing.Singer, "she sings");
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Waiting, "the float waited on, no tale");
            var from = main.Fishing.Singer.Value;
            await FishingTest.Until(() => main.Fishing.Singer > from + 1, "her visit going on");
            Assert.AreEqual(0, Catches.Tales, "the tale kept for later");
        }, Phase.Dusk);

        // A fish caught while she sings gets no word from Arlo: he says nothing over her, and her hint is the next line.
        [UnityTest, Timeout(180000)]
        public IEnumerator ArloSaysNothingOverHerSong() => FishingTest.Run(async main =>
        {
            Main.Auto = false;
            Catches.Tell(Game.Day);
            Game.Seed = 1;
            while (Almanac.WeatherOn(Game.Seed, Game.Day) != Weather.Clear) Game.Seed++;
            Catches.GiveRod(Game.Day - 3);
            Catches.Meet(RajaMuara.Id, Game.Day - 3);
            Catches.TellTale();
            Catches.Meet(SiGigiBatu.Id, Game.Day - 1);
            Catches.TellMythTale(Game.Day);
            FishingView.NextBite = "belanak"; // before the view opens: the first cast flies by itself
            await Awaitable.NextFrameAsync();
            await FishingTest.Open(main);
            Assert.IsNotNull(main.Fishing.Singer, "she sings");
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Bite, "a bite while she sings");
            await FishingTest.Press(Key.Space);
            await FishingTest.Reel(main);
            await FishingTest.Until(() => main.Fishing.State == FishingView.Beat.Card, "the catch");
            await FishingTest.Until(() => !string.IsNullOrEmpty(main.Fishing.Line), "a word at last");
            Assert.AreEqual(Senandung.Hint, main.Fishing.Line, "her hint, nothing of Arlo's before it");
        }, Phase.Dusk);

        [UnityTest, Timeout(120000)]
        public IEnumerator HerPageCountsTheSongsHeard() => FishingTest.Run(async main =>
        {
            Catches.Meet(RajaMuara.Id, 12);
            Senandung.Hear(15);
            Senandung.Hear(18);
            await FishingTest.Press(Key.J);
            var words = main.Book.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "words");
            foreach (var to in new[] { BookSection.Malam, BookSection.Legenda }) // back past the nights to the last gold page
            {
                await FishingTest.Press(Key.A);
                Assert.AreEqual(to, main.Book.Section);
                await FishingTest.Until(() => words.gameObject.activeSelf, "the page turned");
            }
            Assert.AreEqual(Senandung.Id, main.Book.Mythic, "her page, the last met");
            Text Named(string name) => main.Book.GetComponentsInChildren<Text>(true).First(c => c.name == name);
            await FishingTest.Until(() => Named("myth_name").gameObject.activeInHierarchy, "the page turned");
            Assert.AreEqual(Lang.T(Senandung.Name), Named("myth_name").text);
            Assert.AreEqual(Lang.F("Day {0}", 15), Named("myth_day").text, "the day her song was first heard");
            Assert.AreEqual("2×", Named("myth_rod").text, "songs heard");
        });

        // one frame of her: seconds into her visit (null: not there), at a clear dusk
        static Color32[] Drawn(FishingScene scene, float? singer)
        {
            var shot = new Shot();
            shot.Clear();
            (shot.Singer, shot.Rod, shot.Land) = (singer, FishingView.RestRod, new Vector2Int(150, 147));
            scene.Draw(shot, FishLight.Now(Phase.Dusk, 0, default, 2), "ayah", "merahputih", 0);
            return scene.Texture.GetPixels32();
        }

        static int Changed(Color32[] a, Color32[] b) => a.Where((c, i) => !c.Equals(b[i]) && i % FishingScene.W >= 240).Count();

        [Test]
        public void SheSingsFromTheSeaThenLeapsBackIntoIt()
        {
            var parts = Art.Json("fish/senandung_senja_motion")["parts"].Select(p => (int)p).ToArray();
            Assert.AreEqual(new[] { 36, 156, 39, 60 }, parts, "coming up, singing, looking at Satria, her leap");
            Assert.AreEqual(0, Senandung.Frame(0), "coming up");
            Assert.AreEqual(36, Senandung.Frame(Senandung.Come), "then singing");
            Assert.AreEqual(Senandung.Frame(Senandung.Come + .5f), Senandung.Frame(Senandung.Come + Senandung.Song / 2 + .5f), "her song is her singing film twice");
            Assert.AreEqual(36 + 156, Senandung.Frame(Senandung.SongEnd), "the song over, she looks at Satria");
            Assert.AreEqual(36 + 156 + 39, Senandung.Frame(Senandung.SongEnd + Senandung.Speaking), "then leaps");
            Assert.AreEqual(36 + 156 + 39 + 59, Senandung.Frame(Senandung.Gone - .01f), "into the sea");
            Assert.AreEqual(-1, Senandung.Frame(Senandung.Gone), "then gone");
            Assert.IsTrue(Senandung.Singing(Senandung.Come + 1) && !Senandung.Singing(1) && !Senandung.Singing(Senandung.SongEnd), "notes only while she sings");
            var (scene, sea) = (new FishingScene(), (Color32[])null);
            sea = Drawn(scene, null);
            Assert.Greater(Changed(sea, Drawn(scene, Senandung.Come + 1)), 200, "her, treading water off the jetty's end");
            Assert.AreEqual(0, Changed(sea, Drawn(scene, Senandung.Gone)), "then only the sea: no rock at any hour");
        }
    }
}
