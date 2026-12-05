using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Shop.Tests
{
    /// <summary>
    /// Raja Muara's part of the post-game: Arlo tells five memories of Daniel in the fishing view, one a day while Satria
    /// fishes awake beside him, and the fifth gives Satria Father's old rod.
    /// </summary>
    public sealed class RajaMuaraTest
    {
        [Test]
        public void AMemoryIsDueOncePerDayWithArloAwake() => Saved(() =>
        {
            Game.StartChapter(Game.PostGame, Phase.Dusk);
            Assert.IsTrue(RajaMuara.MemoryDue(true, false));
            Assert.IsFalse(RajaMuara.MemoryDue(false, false), "not without Arlo");
            Assert.IsFalse(RajaMuara.MemoryDue(true, true), "not while Satria dozes");
            Catches.Tell(Game.Day);
            Assert.IsFalse(RajaMuara.MemoryDue(true, false), "one a day");
            Game.Day++;
            Assert.IsTrue(RajaMuara.MemoryDue(true, false), "the next day, the next memory");
            for (var i = 1; i < RajaMuara.MemoryCount; i++) Catches.Tell(Game.Day - 1);
            Assert.AreEqual(5, Catches.Told);
            Assert.IsFalse(RajaMuara.MemoryDue(true, false), "five, then no more");
            Catches.Raw = null;
            Game.StartChapter(7, Phase.Dusk);
            Assert.IsFalse(RajaMuara.MemoryDue(true, false), "only in the post-game");
        });

        [Test]
        public void EveryMemoryLineHasItsIndonesian()
        {
            var language = Lang.Current;
            try
            {
                Lang.Current = 1;
                Lang.Missing.Clear();
                foreach (var line in Lines) Lang.T(line);
                var (title, line2, footer) = RajaMuara.RodCard;
                Lang.T(title);
                Lang.T(line2);
                Lang.T(footer);
                CollectionAssert.IsEmpty(Lang.Missing);
                Assert.AreEqual(RajaMuara.MemoryCount, RajaMuara.Memories.Length);
                Assert.AreEqual(1, RajaMuara.Memories.SelectMany(m => m).Count(l => l == RajaMuara.Gift), "one gift, in the fifth");
                CollectionAssert.Contains(RajaMuara.Memories[4], RajaMuara.Gift);
            }
            finally { Lang.Current = language; }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator EveryMemoryLineFitsTheTalkBox() => FishingTest.Run(async main =>
        {
            var language = Lang.Current;
            try
            {
                await main.Talk.Say("Arlo", "arlo", "Hm."); // Main.Auto: each Say returns after a frame
                var twoLines = main.Talk.BoxRect.height; // the box's least height holds two lines
                foreach (var lang in new[] { 0, 1 })
                {
                    Lang.Current = lang;
                    foreach (var line in Lines)
                    {
                        await main.Talk.Say("Arlo", "arlo", line);
                        Assert.AreEqual(twoLines, main.Talk.BoxRect.height, $"{Lang.Names[lang]}: \"{Lang.T(line)}\" needs a third line");
                    }
                }
                main.Talk.Close();
            }
            finally { Lang.Current = language; }
        });

        // every line Arlo says in the memories
        static string[] Lines => RajaMuara.Memories.SelectMany(m => m).Where(l => l != RajaMuara.Gift).ToArray();

        // The story's save and the fishing journal kept, the journal emptied for the test, and both put back after.
        static void Saved(Action test)
        {
            var (game, catches) = (Game.Raw, Catches.Raw);
            try
            {
                Catches.Raw = null;
                test();
            }
            finally
            {
                Game.Raw = game;
                Catches.Raw = catches;
                Game.NewGame();
            }
        }
    }
}
