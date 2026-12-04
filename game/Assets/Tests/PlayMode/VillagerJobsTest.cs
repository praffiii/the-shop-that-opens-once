using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shop.Tests
{
    /// <summary>
    /// A carrying villager works a job that ends: the pile at the pickup shrinks a load a lap, each load lands on its own
    /// spot at the drop, and with the laps done they keep one thing for the rest of the phase. It is all remembered for the
    /// phase, and in the post-game for the day.
    /// </summary>
    public sealed class VillagerJobsTest
    {
        static readonly Vector2 A = new(950, 628), B = new(562, 568); // Mia's way across the square, walkable

        // a porter carrying two sacks from A to B, setting the second on top of the first, then idling at A
        static Person Job() => new()
        {
            Id = "porter", Laps = 2,
            Round = new[]
            {
                new Stop { At = A, Pose = "lift", Facing = -1, Wait = .5f, Carry = true, Pile = new[] { new Vector3(960, 626, 0), new Vector3(960, 626, 7) } },
                new Stop { At = B, Pose = "lift", Facing = -1, Wait = .5f, Drops = new[] { new Vector3(552, 566, 0), new Vector3(552, 566, 7) } },
            },
            Then = new Stop { At = A, Pose = "idle", Facing = 1 },
        };

        static IEnumerator OnTheSquare(Func<Main, Awaitable> test) => PostGameTest.Run(async main =>
        {
            Villager.Forget();
            Game.Phase = Phase.Midday; // Mia's own round is the morning's
            await main.Go("square", "from_east");
            await test(main);
        });

        static Villager Add(Main main, Person def) => Villager.Add(main.Place.Bring(def.Id, def.Round[0].At), def, main.Place);

        static async Awaitable Until(Func<bool> done, string what, float seconds = 120)
        {
            for (var t = 0f; !done(); t += Time.deltaTime)
            {
                Assert.Less(t, seconds, "timed out waiting for " + what);
                await Awaitable.NextFrameAsync();
            }
        }

        [UnityTest]
        public IEnumerator AJobEndsAfterItsLaps() => OnTheSquare(async main =>
        {
            var def = Job();
            var v = Add(main, def);
            var ant = v.GetComponent<Ant>();
            await Until(() => v.Finished && !ant.Walking, "the job to end");
            Assert.AreEqual(2, v.LapsDone);
            for (var t = 0f; t < 20f; t += Time.deltaTime)
            {
                Assert.Less(Vector2.Distance(def.Then.At, ant.Feet), 2f, "they keep to what they do after");
                Assert.AreEqual("idle", ant.Pose);
                await Awaitable.NextFrameAsync();
            }
        });

        [UnityTest]
        public IEnumerator ThePileShrinksAndTheDropsFill() => OnTheSquare(async main =>
        {
            var def = Job();
            var v = Add(main, def);
            Assert.AreEqual((2, 0), (v.Piled, v.Dropped), "a full pile, nothing at the drop");
            await Until(() => v.LapsDone == 1, "the first lap");
            Assert.AreEqual((1, 1), (v.Piled, v.Dropped));
            await Until(() => v.LapsDone == 2, "the second lap");
            Assert.AreEqual((0, 2), (v.Piled, v.Dropped));
            for (var i = 0; i < 2; i++)
            {
                var spot = def.Round[1].Drops[i];
                var at = v.Laid(i).transform.localPosition; // Art.World: (x, h, -(y + h)), y the art row it is drawn on
                Assert.AreEqual(spot.x, at.x, .01f, $"drop {i} on its column");
                Assert.AreEqual(spot.y - spot.z, -at.z - at.y, .01f, $"drop {i} drawn its height up from its spot");
            }
            var (low, high) = (v.Laid(0).transform.localPosition, v.Laid(1).transform.localPosition);
            Assert.AreEqual(low.z, high.z, .01f, "the second sack stands where the first does");
            Assert.AreEqual(7f, high.y - low.y, .01f, "the second sack sits on the first");
        });

        // in the post-game a job lasts the day: walking out and back in finds it as it was, at any time of that day
        [UnityTest]
        public IEnumerator AJobLastsTheDay() => OnTheSquare(async main =>
        {
            var v = Add(main, Job());
            await Until(() => v.LapsDone == 1, "the first lap");
            Game.Phase = Phase.Dusk;
            await main.Go("east", "from_square");
            await main.Go("square", "from_east");
            v = Add(main, Job());
            Assert.AreEqual((1, 1, 1), (v.LapsDone, v.Piled, v.Dropped), "later the same day: the job where it was");
            Game.Day++;
            await main.Go("east", "from_square");
            await main.Go("square", "from_east");
            v = Add(main, Job());
            Assert.AreEqual((0, 2, 0), (v.LapsDone, v.Piled, v.Dropped), "the next day: the job anew");
        });

        [UnityTest]
        public IEnumerator TalkingMidJobKeepsTheLoads() => OnTheSquare(async main =>
        {
            var v = Add(main, Job());
            var ant = v.GetComponent<Ant>();
            await Until(() => v.Holding && ant.Walking, "a sack on its way");
            await Until(() => Vector2.Distance(ant.Feet, B) < 120, "near the drop");
            v.Talk(ant.Feet.x + 10);
            for (var t = 0f; t < 2f; t += Time.deltaTime) await Awaitable.NextFrameAsync();
            v.Done();
            Assert.AreEqual(2, v.Piled + v.Dropped + (v.Holding ? 1 : 0), "talking takes no sack and loses none");
            await Until(() => v.Finished, "the job to end");
            Assert.AreEqual((0, 2, false), (v.Piled, v.Dropped, v.Holding));
        });
    }
}
