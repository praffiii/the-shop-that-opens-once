using System;
using NUnit.Framework;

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
