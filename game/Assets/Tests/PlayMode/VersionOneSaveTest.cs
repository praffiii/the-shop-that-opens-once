using System;
using System.Collections;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shop.Tests
{
    /// <summary>
    /// A save written by v1.0.0 opens in this build from the title, as a returning player would open it: no day, no seed
    /// and no fishing journal in it, only the story's chapter, time, checkpoint, bag, notes and flags.
    /// </summary>
    public sealed class VersionOneSaveTest
    {
        const float TimeLimit = 90f;

        /// <summary>Every keepsake and post v1.0.0 could put in the bag (its Keepsakes.All and Post.All).</summary>
        static readonly string[] VersionOneBag =
        {
            "watch", "watch_clean", "watch_ticking", "bread", "damar_oil", "oil_lantern", "rabbit", "rabbit_mended",
            "chamomile", "red_thread", "button", "camera", "camera_clean", "rope", "mint", "mint_tea", "key", "key_turned",
            "register", "shoes", "shoes_mended", "ledger", "ledger_balanced", "savings_book", "musicbox", "musicbox_open",
            "letter", "letter_read", "photo", "shirt", "purse", "contract", "homekey", "biscuit", "contract_torn",
            "post_stamp", "post_chaff", "post_fish", "post_jumper", "post_mia", "post_needles", "post_rolls", "post_salt",
            "post_seeds", "post_tea", "post_umbrella",
        };

        const string KeptNote = "Helen sits on the bench at the platform's end every evening at dusk.";

        // v1.0.0's Game.Save, as it stands after the Epilogue's last checkpoint (home, at midday) with the credits seen
        static string Finished() => new JObject
        {
            ["chapter"] = 8,
            ["phase"] = "Midday",
            ["checkpoint"] = "home",
            ["bag"] = new JArray(new[] { "watch_ticking", "musicbox_open", "letter_read", "photo", "contract_torn", "homekey" }),
            ["notes"] = new JArray(KeptNote),
            ["keptNotes"] = new JArray(KeptNote),
            ["flags"] = new JArray("board_up"),
            ["kept"] = new JArray("delivered_post_mia", "delivered_post_tea", "said_Mia's letter"),
        }.ToString(Newtonsoft.Json.Formatting.None);

        [Test]
        public void EveryVersionOneKeepsakeStillHasItsArt()
        {
            foreach (var id in VersionOneBag)
            {
                Assert.IsTrue(Keepsakes.All.TryGetValue(id, out var k), $"{id} is still a keepsake");
                foreach (var side in k.Sides)
                    foreach (var size in new[] { "sm", "lg" })
                        Assert.IsNotNull(Keepsakes.Art(id, size, side.Variant), $"{id}'s {size} {side.Variant} art");
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator AFinishedSaveGoesBackToBellwoodAndFishes() => FromTitle(Finished(), true, "Back to Bellwood", async main =>
        {
            await Until(() => Game.Chapter == Game.PostGame && Exploring(main), "the post-game");
            Assert.AreEqual(Game.PostGame, Game.Day, "The first day after the story");
            Assert.AreNotEqual(0, Game.Seed, "The almanac's seed made");
            Assert.AreEqual(Phase.Morning, Game.Phase);
            CollectionAssert.AreEqual(new[] { "watch_ticking", "musicbox_open", "letter_read", "photo", "contract_torn", "homekey" }, Game.Bag, "The bag carried over");
            Assert.IsTrue(Game.Has("delivered_post_mia"), "Standing facts carried over");
            CollectionAssert.Contains(Game.Notes, KeptNote, "Kept notes carried over");
            var saved = JObject.Parse(Game.Raw);
            Assert.AreEqual(Game.PostGame, (int)saved["chapter"], "Saved as the post-game");
            Assert.AreEqual(Game.Seed, (int)saved["seed"], "with its seed");

            main.Story.Wrap();
            await main.Go("coast", "from_square");
            main.Place.Controls = true;
            Assert.IsTrue(await main.Place.WalkAndUse("fish_spot"), "Could not reach the end of the jetty");
            await Until(() => main.Fishing.Open, "the fishing view, with no journal before");
        });

        [UnityTest, Timeout(180000)]
        public IEnumerator AMidStorySaveContinuesAtItsCheckpoint() => FromTitle(new JObject
        {
            ["chapter"] = 4,
            ["phase"] = "Midday",
            ["checkpoint"] = "midday",
            ["bag"] = new JArray("watch_ticking", "rabbit_mended", "camera_clean"),
            ["notes"] = new JArray(KeptNote),
            ["keptNotes"] = new JArray(KeptNote),
            ["flags"] = new JArray(),
            ["kept"] = new JArray("delivered_post_mia"),
        }.ToString(Newtonsoft.Json.Formatting.None), false, "Continue", async main =>
        {
            await Until(() => main.Story != null && Exploring(main), "Night 4 picked up");
            Assert.AreEqual(4, Game.Chapter);
            Assert.AreEqual(4, Game.Day, "The day is the chapter's");
            Assert.AreEqual(Phase.Midday, Game.Phase);
            Assert.AreEqual("midday", Game.Checkpoint);
            CollectionAssert.AreEqual(new[] { "watch_ticking", "rabbit_mended", "camera_clean" }, Game.Bag);
            CollectionAssert.DoesNotContain(Main.TitleOptions(Game.SavedChapter(), false, false), Main.BackToBellwood, "No way back before the end");
        });

        string story, catches;
        int wasEnded;
        Main main;

        // The player's own save is taken aside before each test and put back after it, even after one that fails (a
        // failing UnityTest is dropped without its finally running).
        [SetUp]
        public void TakeAside() => (story, catches, wasEnded) = (Game.Raw, Catches.Raw, PlayerPrefs.GetInt(Main.EndedKey));

        [TearDown]
        public void PutBack()
        {
            if (main) UnityEngine.Object.Destroy(main.gameObject);
            Time.timeScale = 1f;
            Clock.Speed = 1f;
            Main.Auto = false;
            Game.Raw = story;
            Catches.Raw = catches;
            Catches.Reload();
            PlayerPrefs.SetInt(Main.EndedKey, wasEnded);
            Game.NewGame();
        }

        // Plants a v1.0.0 save (and its ended mark), opens the title and picks from it.
        IEnumerator FromTitle(string save, bool ended, string pick, Func<Main, Awaitable> test)
        {
            Game.Raw = save;
            Catches.Raw = null;
            Catches.Reload();
            PlayerPrefs.SetInt(Main.EndedKey, ended ? 1 : 0);
            Main.Auto = true;
            Time.timeScale = 8f;
            Clock.Speed = 0;
            main = new GameObject("Main").AddComponent<Main>();
            main.Talk.Picks.Enqueue(pick);
            var playing = test(main);
            var end = Time.realtimeSinceStartup + TimeLimit;
            while (!playing.IsCompleted)
            {
                Assert.Less(Time.realtimeSinceStartup, end, $"The old save timed out waiting for {waitingFor}");
                yield return null;
            }
            playing.GetAwaiter().GetResult();
        }

        static bool Exploring(Main main) => main.Place && main.Place.Controls && !main.Talk.Open && !main.Board.Open;

        static string waitingFor = "";

        static async Awaitable Until(Func<bool> done, string what)
        {
            waitingFor = what;
            while (!done()) await Awaitable.NextFrameAsync();
        }
    }
}
