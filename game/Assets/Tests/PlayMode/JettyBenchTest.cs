using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shop.Tests
{
    /// <summary>The post-game's bench on Arlo's jetty: it rests Satria exactly like his bed, and he wakes sitting on it.</summary>
    public sealed class JettyBenchTest
    {
        [UnityTest, Timeout(120000)]
        public IEnumerator TheBenchRestsLikeTheBed() => PostGameTest.Run(async main =>
        {
            Game.Phase = Phase.Dusk;
            await main.Go("coast", "from_square");
            main.Place.Controls = true;
            Assert.IsTrue(main.Place.World.Shows("jetty_bench"), "The bench on the jetty");
            var bench = main.Place.Find("bench");
            Assert.IsNotNull(bench, "The bench can be used");
            Assert.IsFalse(main.Place.Walk.Walkable(bench.Position + new Vector2(0, -8)), "Feet keep off the bench");
            Assert.IsTrue(main.Place.Walk.Walkable(bench.Position + new Vector2(-20, -8)), "and pass beside it");

            main.Talk.Picks.Enqueue("Night");
            await PostGameTest.Use(main, "bench");
            Assert.AreEqual((Phase.Night, 9), (Game.Phase, Game.Day), "The night is still to come today");
            Assert.AreEqual("coast", main.Place.Def.Id, "He wakes where he sat");
            var courier = main.Place.Player;
            Assert.AreEqual("sit", courier.Pose, "He wakes sitting on the bench");
            Assert.Less(Vector2.Distance(courier.Feet, bench.Position), 2f, "on the bench");
            Assert.AreEqual(1, courier.Facing, "facing the sea");

            main.Talk.Picks.Enqueue("Morning");
            await PostGameTest.Use(main, "bench");
            Assert.AreEqual((Phase.Morning, 10, 0f), (Game.Phase, Game.Day, Clock.Seconds), "The morning is gone: tomorrow's");

            main.Talk.Picks.Enqueue("Not yet");
            var day = Game.Day;
            await PostGameTest.Use(main, "bench");
            Assert.AreEqual((Phase.Morning, day), (Game.Phase, Game.Day), "Not yet rests nobody");
        });

        [UnityTest, Timeout(120000)]
        public IEnumerator TheStoryHasNoBench() => PostGameTest.Run(async main =>
        {
            await main.Go("coast", "from_square");
            Game.StartChapter(7, Phase.Dusk); // the harness puts the save back after
            main.Place.FollowStory();
            Assert.IsFalse(main.Place.World.Shows("jetty_bench"), "No bench on the jetty in a story chapter");
            await main.Go("square", "from_coast");
            await main.Go("coast", "from_square");
            Assert.IsNull(main.Place.Find("bench"), "nor its use");
            Assert.IsTrue(main.Place.Walk.Walkable(new Vector2(511, 678)), "and the deck is free where it stands");
        });
    }
}
