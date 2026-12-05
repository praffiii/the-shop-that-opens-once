using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shop.Tests
{
    /// <summary>Every catch and the chosen tackle are kept at once, in their own key, across new games.</summary>
    public sealed class CatchesTest
    {
        static readonly Species Belanak = FishData.Get("belanak"), Sungut = FishData.Get("sungut");

        /// <summary>Runs a test on an empty journal and puts the player's own catches back after.</summary>
        static void Fresh(Action test)
        {
            var saved = Catches.Raw;
            try
            {
                Catches.Raw = null;
                test();
            }
            finally
            {
                Catches.Raw = saved;
            }
        }

        [Test]
        public void FirstCatchIsNewAndSaved() => Fresh(() =>
        {
            Assert.IsTrue(Catches.Add(Belanak, FishSize.Sedang, 25, Morph.Normal, Bait.Cacing, "arlo", false));
            Catches.Reload();
            var r = Catches.Get("belanak");
            Assert.AreEqual(1, r.Count);
            Assert.AreEqual(25, r.BestCm);
            Assert.AreEqual("arlo", r.Who);
            Assert.AreEqual(Game.Chapter, r.FirstChapter);
        });

        [Test]
        public void RecordsOnlyGrow() => Fresh(() =>
        {
            Catches.Add(Belanak, FishSize.Sedang, 25, Morph.Normal, Bait.Cacing, "arlo", false);
            Assert.IsFalse(Catches.Add(Belanak, FishSize.Sedang, 22, Morph.Normal, Bait.Cacing, "arlo", false));
            Assert.AreEqual(25, Catches.Get("belanak").BestCm);
            Catches.Add(Belanak, FishSize.Sedang, 31, Morph.Normal, Bait.Cacing, "arlo", false);
            Assert.AreEqual(31, Catches.Get("belanak").BestCm);
            Assert.AreEqual(3, Catches.Get("belanak").Count);
        });

        [Test]
        public void MorphsAccumulate() => Fresh(() =>
        {
            Catches.Add(Sungut, FishSize.Kecil, 20, Morph.Normal, Bait.Roti, "satria", false);
            Catches.Add(Sungut, FishSize.Besar, 33, Morph.Emas, Bait.Roti, "satria", false);
            CollectionAssert.AreEquivalent(new[] { Morph.Normal, Morph.Emas }, Catches.Get("sungut").Morphs);
            Assert.AreEqual(FishSize.Besar, Catches.Get("sungut").BestSize);
        });

        [Test]
        public void AfkFlagClearsOnAnActiveCatch() => Fresh(() =>
        {
            Catches.Add(Belanak, FishSize.Sedang, 25, Morph.Normal, Bait.Cacing, "satria", afk: true);
            Assert.IsTrue(Catches.Get("belanak").OnlyAfk);
            Catches.Add(Belanak, FishSize.Sedang, 26, Morph.Normal, Bait.Cacing, "satria", afk: false);
            Assert.IsFalse(Catches.Get("belanak").OnlyAfk);
        });

        [Test]
        public void NewGameKeepsTheCatches() => Fresh(() =>
        {
            Catches.Add(Belanak, FishSize.Sedang, 25, Morph.Normal, Bait.Cacing, "arlo", false);
            Game.NewGame();
            Catches.Reload();
            Assert.IsNotNull(Catches.Get("belanak"));
        });

        [Test]
        public void BrokenFishingKeyIsEmpty() => Fresh(() =>
        {
            Catches.Raw = "{not json";
            LogAssert.Expect(LogType.Warning, new Regex("fishing journal could not be read"));
            Assert.DoesNotThrow(Catches.Reload);
            Assert.IsNull(Catches.Get("belanak"));
            Assert.AreEqual(Bait.Cacing, Catches.Bait);
            Assert.AreEqual("bambu", Catches.Rod);
            Assert.AreEqual("merahputih", Catches.Float);
        });

        [Test]
        public void AJournalFromAnotherBuildKeepsWhatItKnows() => Fresh(() =>
        {
            // a later build's rod, float and bait, a colour this build does not have, and a record with no colours at all
            Catches.Raw = "{\"Fish\":{\"belanak\":{\"Count\":2,\"FirstBait\":\"Pelet\",\"Morphs\":[\"Normal\",\"Pelangi\"]},"
                + "\"duri\":{\"Count\":1,\"Morphs\":null}},\"Bait\":\"Pelet\",\"Rod\":\"daniel\",\"Float\":\"kaca\"}";
            Assert.DoesNotThrow(Catches.Reload);
            Assert.AreEqual(2, Catches.Get("belanak").Count, "the catches it knows are kept");
            CollectionAssert.AreEquivalent(new[] { Morph.Normal }, Catches.Get("belanak").Morphs);
            Assert.IsNotNull(Catches.Get("duri").Morphs);
            Assert.AreEqual(Bait.Cacing, Catches.Bait);
            Assert.AreEqual("bambu", Catches.Rod);
            Assert.AreEqual("merahputih", Catches.Float);
            Catches.Raw = "{\"Bait\":9}";
            Assert.AreEqual(Bait.Cacing, Catches.Bait, "a number that is no bait");
        });

        [Test]
        public void GearPersists() => Fresh(() =>
        {
            Catches.Bait = Bait.Udang;
            Catches.Rod = "merah";
            Catches.Keep("belanak");
            Catches.Reload();
            Assert.AreEqual(Bait.Udang, Catches.Bait);
            Assert.AreEqual("merah", Catches.Rod);
            Assert.AreEqual("belanak", Catches.Kept);
        });

        [Test]
        public void AWholeFishWithoutAKeptFishIsWorms() => Fresh(() =>
        {
            Catches.Keep("belanak");
            Catches.Bait = Bait.Ikan;
            Assert.AreEqual(Bait.Ikan, Catches.Bait);
            Catches.Keep(null);
            Assert.AreEqual(Bait.Cacing, Catches.Bait, "the kept fish was let go");
            Catches.Reload();
            Assert.AreEqual(Bait.Cacing, Catches.Bait, "saved as a whole fish, with no fish kept");
        });

        [Test]
        public void FathersRodIsGivenAndChosen() => Fresh(() =>
        {
            CollectionAssert.AreEqual(new[] { "bambu", "kayu", "merah" }, Catches.Rods);
            Catches.GiveRod(12);
            Catches.Reload();
            Assert.AreEqual(12, Catches.RodDay);
            Assert.AreEqual("ayah", Catches.Rod);
            CollectionAssert.AreEqual(new[] { "bambu", "kayu", "merah", "ayah" }, Catches.Rods);
        });

        [Test]
        public void AnOldKeyHasNoMemoriesAndNoRod() => Fresh(() =>
        {
            Catches.Raw = "{\"Fish\":{},\"Rod\":\"ayah\"}"; // a key from before the memories, or a rod chosen it never got
            Assert.AreEqual(0, Catches.Told);
            Assert.AreEqual(0, Catches.ToldDay);
            Assert.AreEqual(0, Catches.RodDay);
            Assert.AreEqual("bambu", Catches.Rod);
            Assert.IsNull(Catches.Met(RajaMuara.Id));
            Assert.AreEqual(0, Catches.EscapedDay);
        });

        [Test]
        public void AMythicMetAndANightEscapedAreKept() => Fresh(() =>
        {
            Catches.Escape(11);
            Catches.Meet(RajaMuara.Id, 12);
            Catches.Reload();
            Assert.AreEqual(12, Catches.Met(RajaMuara.Id).MetDay);
            Assert.AreEqual(0, Catches.Met(RajaMuara.Id).SeenAgain);
            Assert.AreEqual(11, Catches.EscapedDay);
        });

        [Test]
        public void TellingCountsAndKeepsTheDay() => Fresh(() =>
        {
            Catches.Tell(10);
            Catches.Tell(11);
            Catches.Reload();
            Assert.AreEqual(2, Catches.Told);
            Assert.AreEqual(11, Catches.ToldDay);
        });
    }
}
