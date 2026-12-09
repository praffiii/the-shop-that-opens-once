using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Shop.Tests
{
    /// <summary>Satria's journal as a book: J opens it when he is free, and it shows the nights written and every fish caught.</summary>
    public sealed class BookTest
    {
        [UnityTest, Timeout(120000)]
        public IEnumerator JOpensTheBookOnlyWhenFree() => FishingTest.Run(async main =>
        {
            await FishingTest.Press(Key.J);
            Assert.IsTrue(main.Book.Open, "J opens the book");
            await FishingTest.Press(Key.J);
            await FishingTest.Until(() => !main.Book.Open, "the book shut again");

            await main.Cinema(true);
            await FishingTest.Press(Key.J);
            Assert.IsFalse(main.Book.Open, "Not in the middle of a scene");
            await main.Cinema(false);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator NightsWrittenFollowTheSave() => FishingTest.Run(async main =>
        {
            Game.StartChapter(4, Phase.Dusk);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, main.Book.WrittenNights());
            Game.StartChapter(Game.PostGame, Phase.Dusk);
            CollectionAssert.AreEqual(Enumerable.Range(1, 7), main.Book.WrittenNights());
            await Awaitable.NextFrameAsync();
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator CaughtFishShowInColour() => FishingTest.Run(async main =>
        {
            Catches.Add(FishData.Get("belanak"), FishSize.Sedang, 24, Morph.Normal, Bait.Cacing, "arlo", false);
            await FishingTest.Press(Key.J);
            Assert.AreEqual(BookSection.Ikan, main.Book.Section, "The book opens at the fish");
            Assert.AreEqual(FishArt.Frame("belanak", FishSize.Sedang, Morph.Normal, 0), main.Book.CellSprite(0), "A fish caught, in colour");
            Assert.AreEqual(FishArt.Ghost("sidat"), main.Book.CellSprite(7), "A fish not caught yet, in pencil");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator BookCentresOnWideCanvas() => FishingTest.Run(async main =>
        {
            await FishingTest.Press(Key.J);
            var canvas = new Vector2(800, 360);
            main.Book.Fit(canvas);
            var page = main.Book.GetComponentsInChildren<RectTransform>(true).First(p => p.name == "book");
            Assert.AreEqual(canvas / 2, Look.Pos(page) + page.sizeDelta / 2, "The book sits in the middle of the canvas");
            Assert.AreEqual(2, main.Book.Scale, "Whole art pixels");
            Assert.AreEqual(new Vector2(320, 180) * main.Book.Scale, page.sizeDelta);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator AResizedWindowLaysTheBookOutAgain() => FishingTest.Run(async main =>
        {
            await FishingTest.Press(Key.J);
            main.Book.Fit(Main.Size + new Vector2(160, 0)); // laid out for the window before it was resized
            var page = main.Book.GetComponentsInChildren<RectTransform>(true).First(p => p.name == "book");
            await FishingTest.Until(() => Look.Pos(page) + page.sizeDelta / 2 == Main.Size / 2, "the book in the middle of the window again");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheGoldTabWaitsForAMythic() => FishingTest.Run(async main =>
        {
            await FishingTest.Press(Key.J);
            var gold = Named<Image>(main.Book, "tab_legenda");
            Assert.AreEqual(3, main.Book.Sections, "Three sections before he is met");
            Assert.IsFalse(gold.gameObject.activeInHierarchy, "No gold tab before he is met");
            await TurnTo(main, Key.D, BookSection.Langka);
            await TurnTo(main, Key.D, BookSection.Malam);
            await FishingTest.Press(Key.J);
            await FishingTest.Until(() => !main.Book.Open, "the book shut");

            Catches.Meet(RajaMuara.Id, 12);
            await FishingTest.Press(Key.J);
            Assert.AreEqual(4, main.Book.Sections, "A fourth section once he is met");
            Assert.IsTrue(gold.gameObject.activeInHierarchy, "The gold tab shows");
            await TurnTo(main, Key.D, BookSection.Ikan);
            await TurnTo(main, Key.D, BookSection.Langka);
            await TurnTo(main, Key.D, BookSection.Legenda);
            await TurnTo(main, Key.D, BookSection.Malam);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheLegendaPageNamesTheDayAndTheSightings() => FishingTest.Run(async main =>
        {
            Catches.Meet(RajaMuara.Id, 12);
            Catches.Met(RajaMuara.Id).SeenAgain = 3;
            await FishingTest.Press(Key.J);
            await TurnTo(main, Key.A, BookSection.Malam);
            await TurnTo(main, Key.A, BookSection.Legenda);
            Assert.AreEqual(Lang.F("Day {0}", 12), Named<Text>(main.Book, "day").text, "The seal names the day he was met");
            Assert.AreEqual("3×", Named<Text>(main.Book, "count").text, "How often he was seen again");
            var tally = main.Book.GetComponentsInChildren<Image>().Count(i => i.name == "tally");
            Assert.AreEqual(3, tally, "A tally mark for each sighting");
            var king = Named<Image>(main.Book, "king");
            var first = king.sprite;
            await FishingTest.Until(() => king.sprite != first, "him swimming");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator ArlosLegendaLineFollowsLanguage() => FishingTest.Run(async main =>
        {
            var language = Lang.Current;
            try
            {
                Catches.Meet(RajaMuara.Id, 12);
                Lang.Current = 1 - language; // not the language the book was built in
                await FishingTest.Press(Key.J);
                await TurnTo(main, Key.A, BookSection.Malam);
                await TurnTo(main, Key.A, BookSection.Legenda);
                var line = Lang.F("Arlo: {0}", Lang.T("The old guardian of the estuary. He gave Father's hook back."));
                Assert.AreEqual(line, Named<Text>(main.Book, "arlo").text);
            }
            finally { Lang.Current = language; }
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheGoldPagesTurnInTheOrderTheyWereMet() => FishingTest.Run(async main =>
        {
            Catches.Meet(SiGigiBatu.Id, 14);
            Catches.Meet(RajaMuara.Id, 12);
            await FishingTest.Press(Key.J);
            await TurnTo(main, Key.D, BookSection.Langka);
            await TurnTo(main, Key.D, BookSection.Legenda);
            Assert.AreEqual(RajaMuara.Id, main.Book.Mythic, "Raja Muara's page first: he was met first");
            await TurnTo(main, Key.D, BookSection.Legenda);
            Assert.AreEqual(SiGigiBatu.Id, main.Book.Mythic, "Then Si Gigi Batu's");
            await TurnTo(main, Key.D, BookSection.Malam);
            await TurnTo(main, Key.A, BookSection.Legenda);
            Assert.AreEqual(SiGigiBatu.Id, main.Book.Mythic, "A turns back the same way");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator SiGigiBatusPageNamesTheDayHeWasMet() => FishingTest.Run(async main =>
        {
            Catches.Meet(RajaMuara.Id, 12);
            Catches.Meet(SiGigiBatu.Id, 14);
            await FishingTest.Press(Key.J);
            await TurnTo(main, Key.A, BookSection.Malam);
            await TurnTo(main, Key.A, BookSection.Legenda);
            Assert.AreEqual(SiGigiBatu.Id, main.Book.Mythic);
            Assert.AreEqual(Lang.F("Day {0}", 14), Named<Text>(main.Book, "gigi_day").text, "The seal names the day he was met");
            Assert.AreEqual(Lang.F("Arlo: {0}", Lang.T(SiGigiBatu.Leaving)), Named<Text>(main.Book, "gigi_arlo").text);
            Assert.IsFalse(Named<Text>(main.Book, "day").gameObject.activeInHierarchy, "Raja Muara's page is put away");
            var fin = Named<Image>(main.Book, "fin").rectTransform;
            var at = fin.anchoredPosition;
            await FishingTest.Until(() => fin.anchoredPosition != at, "his fin bobbing");
        });

        [Test]
        public void EveryLegendaWordHasItsIndonesian()
        {
            var language = Lang.Current;
            try
            {
                Lang.Current = 1;
                Lang.Missing.Clear();
                foreach (var word in Book.LegendaWords) Lang.T(word);
                CollectionAssert.IsEmpty(Lang.Missing);
            }
            finally { Lang.Current = language; }
        }

        static T Named<T>(Book book, string name) where T : Component => book.GetComponentsInChildren<T>(true).First(c => c.name == name);

        // a page turn with A or D, waited out
        static async Awaitable TurnTo(Main main, Key key, BookSection to)
        {
            await FishingTest.Press(key);
            Assert.AreEqual(to, main.Book.Section);
            var words = main.Book.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "words");
            await FishingTest.Until(() => words.gameObject.activeSelf, "the page turned");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator BookFollowsLanguage() => FishingTest.Run(async main =>
        {
            var language = Lang.Current;
            try
            {
                await FishingTest.Press(Key.J);
                Lang.Current = 1;
                var words = main.Book.GetComponentsInChildren<Text>().Select(t => t.text).ToList();
                Assert.Contains("Ikan Bellwood", words, "The heading reads in Indonesian");
            }
            finally { Lang.Current = language; }
        });
    }
}
