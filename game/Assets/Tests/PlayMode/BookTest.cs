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
