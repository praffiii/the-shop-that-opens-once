using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Shop.Tests
{
    /// <summary>
    /// The three things lost at sea: the cast after Senandung Senja's song lifts the next of them, Satria carries it to
    /// its owner, who keeps it after a short scene, and her journal page ticks it off.
    /// </summary>
    public sealed class LostThingsTest
    {
        [Test]
        public void TheyComeUpInOrderOneAfterEachSongOnceTheLastIsHome() => MythsTest.InSky(() =>
        {
            MythsTest.Ready(Phase.Dusk, default);
            Game.Bag.Clear();
            Assert.IsFalse(LostThings.Due(), "not before her song");
            Senandung.Hear(Game.Day);
            Assert.IsTrue(LostThings.Due(), "the cast after her song");
            Assert.AreSame(LostThings.All[0], LostThings.Lift(Game.Day), "the letter first");
            CollectionAssert.Contains(Game.Bag, LostThings.All[0].Id);
            Assert.IsFalse(LostThings.Due(), "one a day");
            Game.Day++;
            Senandung.Hear(Game.Day);
            Assert.IsFalse(LostThings.Due(), "not while Satria still carries one");
            Assert.AreSame(LostThings.All[0], LostThings.Carried);
            Game.Bag.Clear();
            LostThings.KeepCarried();
            CollectionAssert.Contains(Game.Bag, LostThings.All[0].Id, "back in the bag with the post-game");
            LostThings.Return();
            Assert.IsNull(LostThings.Carried);
            Assert.IsTrue(LostThings.Due(), "the next once it is home");
            Catches.Reload();
            Assert.AreEqual((1, 1), (LostThings.Found, LostThings.Returned), "kept in the save");
            Assert.AreSame(LostThings.All[1], LostThings.Lift(Game.Day), "then the ring");
            LostThings.Return();
            Game.Day++;
            Senandung.Hear(Game.Day);
            Assert.AreSame(LostThings.All[2], LostThings.Lift(Game.Day), "then the whistle");
            LostThings.Return();
            Game.Day++;
            Senandung.Hear(Game.Day);
            Assert.IsFalse(LostThings.Due(), "three, and no more");
        });

        [Test]
        public void EverythingTheyAreHasItsIndonesian()
        {
            var language = Lang.Current;
            try
            {
                Lang.Current = 1;
                Lang.Missing.Clear();
                foreach (var words in LostThings.Words) Lang.T(words);
                CollectionAssert.IsEmpty(Lang.Missing);
            }
            finally { Lang.Current = language; }
        }

        [Test]
        public void EachHasItsArtAndItsSides()
        {
            foreach (var t in LostThings.All)
            {
                Assert.IsTrue(Keepsakes.All.ContainsKey(t.Id), t.Id);
                Assert.IsTrue(Art.Has(LostThings.Icon(t)), t.Id);
                foreach (var side in Keepsakes.All[t.Id].Sides)
                    foreach (var size in new[] { "xs", "sm", "lg" })
                        Assert.IsNotNull(Keepsakes.Art(t.Id, size, side.Variant), $"{t.Id} {size} {side.Variant}");
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator TheCastAfterHerSongLiftsTheLetter() => FishingTest.Run(async main =>
        {
            Catches.TellTale();
            Catches.Meet(SiGigiBatu.Id, Game.Day - 1);
            Catches.TellMythTale(Game.Day);
            Senandung.Hear(Game.Day); // her song heard earlier this dusk
            await FishingTest.Open(main);
            Assert.IsNull(main.Fishing.Singer, "her song is over");
            await FishingTest.Until(() => main.Fishing.Gift != null, "the card");
            Assert.AreEqual(LostThings.All[0].Name, main.Fishing.Gift);
            CollectionAssert.Contains(Game.Bag, LostThings.All[0].Id);
            Assert.AreEqual(1, LostThings.Found);
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator EachOwnerTakesTheirsHome() => FishingTest.Run(async main =>
        {
            var said = new List<string>();
            main.Talk.Said += said.Add;
            try
            {
                foreach (var (place, from) in new[] { ("station", "from_square"), ("east", "from_square"), ("station", "from_square") })
                {
                    var thing = LostThings.All[LostThings.Found];
                    LostThings.Lift(Game.Day);
                    await main.Go(place, from);
                    said.Clear();
                    await main.Story.Interact(thing.Owner);
                    CollectionAssert.DoesNotContain(Game.Bag, thing.Id, thing.Id);
                    CollectionAssert.AreEqual(thing.Thanks, said, thing.Owner);
                    Assert.IsNull(LostThings.Carried);
                    await main.Story.Interact(thing.Owner);
                    Assert.AreEqual(thing.Thanks.Length + 1, said.Count, "once only: then a word as on any day");
                }
                Assert.AreEqual(3, LostThings.Returned);
            }
            finally { main.Talk.Said -= said.Add; }
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator HerPageTicksWhatIsHome() => FishingTest.Run(async main =>
        {
            Catches.Meet(RajaMuara.Id, 12);
            Senandung.Hear(15);
            LostThings.Lift(15);
            LostThings.Return();
            LostThings.Lift(16);
            await FishingTest.Press(Key.J);
            var words = main.Book.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "words");
            foreach (var to in new[] { BookSection.Malam, BookSection.Legenda })
            {
                await FishingTest.Press(Key.A);
                Assert.AreEqual(to, main.Book.Section);
                await FishingTest.Until(() => words.gameObject.activeSelf, "the page turned");
            }
            Assert.AreEqual(Senandung.Id, main.Book.Mythic);
            T Named<T>(string name) where T : Component => main.Book.GetComponentsInChildren<T>(true).First(c => c.name == name);
            await FishingTest.Until(() => Named<Text>("lost_0").gameObject.activeInHierarchy, "the page turned");
            Assert.AreEqual(Lang.T(LostThings.All[0].Name), Named<Text>("lost_0").text);
            Assert.AreEqual(Lang.T(LostThings.All[1].Name), Named<Text>("lost_1").text, "found, on its way");
            Assert.AreEqual("?", Named<Text>("lost_2").text, "still in the sea");
            Assert.IsTrue(Named<Image>("lost_check_0").gameObject.activeSelf, "home");
            Assert.IsFalse(Named<Image>("lost_check_1").gameObject.activeSelf, "not yet home");
        });
    }
}
