using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shop.Tests
{
    /// <summary>The door back into Bellwood once the story is over: the title offers it, and the chapter behind it has no story in the way.</summary>
    public sealed class PostGameTest
    {
        const float TimeLimit = 60f;

        [Test]
        public void TitleOffersBackToBellwoodOnceEnded()
        {
            CollectionAssert.Contains(Main.TitleOptions(Game.Epilogue, ended: true, editor: false), Main.BackToBellwood);
            CollectionAssert.DoesNotContain(Main.TitleOptions(Game.Epilogue, ended: false, editor: false), Main.BackToBellwood);
            var atPostGame = Main.TitleOptions(Game.PostGame, ended: true, editor: false);
            CollectionAssert.Contains(atPostGame, Main.BackToBellwood);
            CollectionAssert.DoesNotContain(atPostGame, "Continue"); // the same place twice would be confusing

            // a finished player who began again: Back to Bellwood would save over that playthrough
            var again = Main.TitleOptions(3, ended: true, editor: false);
            CollectionAssert.DoesNotContain(again, Main.BackToBellwood);
            CollectionAssert.Contains(again, "Continue");
        }

        [Test]
        public void OldSaveOffersBackToBellwood()
        {
            // exactly what the build the friend played writes at the Epilogue
            var (saved, ended) = (Game.Raw, PlayerPrefs.GetInt(Main.EndedKey));
            try
            {
                Game.Raw = "{\"chapter\":8,\"phase\":\"Morning\",\"checkpoint\":\"\",\"bag\":[],\"notes\":[],\"keptNotes\":[],\"flags\":[],\"kept\":[]}";
                PlayerPrefs.SetInt(Main.EndedKey, 1);
                Assert.IsTrue(Game.Load());
                CollectionAssert.Contains(Main.TitleOptions(Game.SavedChapter(), true, false), Main.BackToBellwood);
            }
            finally { Game.Raw = saved; PlayerPrefs.SetInt(Main.EndedKey, ended); Game.NewGame(); }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator PostGameWakesWithEveryWayOpen() => Run(async main =>
        {
            Assert.AreEqual(Game.PostGame, Game.Chapter);
            Assert.AreEqual(Phase.Morning, Game.Phase);
            Assert.AreEqual("satria_home", main.Place.Def.Id);
            Assert.IsNull(main.Story.Closed("to_coast"));
            Assert.IsNull(main.Story.Closed("shop_door"));
            main.Talk.Picks.Enqueue("Dusk");
            await Use(main, "bed");
            Assert.AreEqual(Phase.Dusk, Game.Phase);
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator ArloFishesInThePostGame() => Run(async main =>
        {
            main.Story.Wrap();
            Game.Phase = Phase.Dusk;
            await main.Go("coast", "from_square");
            Assert.IsNotNull(main.Place.Who("arlo"));
            await main.Go("grove", "from_station");
            Assert.IsFalse(main.Place.World.Shows("shop"), "The shop stays gone");
            Assert.IsTrue(main.Place.World.Shows("shop_gone"));
            await main.Go("east", "from_square");
            Assert.IsTrue(main.Place.World.Shows("post_board"), "Satria's board stays up");
        });

        /// <summary>A seed whose days 9 to 11 are clear, so no test meets the weather by chance.</summary>
        internal const int ClearSeed = 4;

        /// <summary>Runs a test in the post-game, entered from the title as a finished player would (also the fishing tests').</summary>
        internal static IEnumerator Run(Func<Main, Awaitable> test)
        {
            var saved = Game.Raw;
            Main main = null;
            try
            {
                Main.Auto = true;
                Time.timeScale = 8f;
                Clock.Speed = 0; // the day stands still unless a test hurries it, so no test crosses a phase by chance
                main = new GameObject("Main").AddComponent<Main>();
                main.Talk.Picks.Enqueue("Quit"); // leaves the title
                var playing = Play(main, test);
                var end = Time.realtimeSinceStartup + TimeLimit;
                while (!playing.IsCompleted)
                {
                    Assert.Less(Time.realtimeSinceStartup, end, "The post-game test timed out");
                    yield return null;
                }
                playing.GetAwaiter().GetResult();
            }
            finally
            {
                if (main) UnityEngine.Object.Destroy(main.gameObject);
                Time.timeScale = 1f;
                Clock.Speed = 1f;
                Main.Auto = false;
                Game.Raw = saved;
            }
        }

        static async Awaitable Play(Main main, Func<Main, Awaitable> test)
        {
            while (main.Talk.Picks.Count > 0) await Awaitable.NextFrameAsync();
            Game.NewGame();
            Game.Seed = ClearSeed;
            await main.Begin(Game.PostGame);
            main.Talk.Close();
            main.Place.Controls = true;
            await test(main);
        }

        internal static async Awaitable Use(Main main, string id)
        {
            Assert.IsTrue(await main.Place.WalkAndUse(id), $"Could not reach {id}");
            while (!(main.Place.Controls && !main.Talk.Open)) await Awaitable.NextFrameAsync();
        }
    }
}
