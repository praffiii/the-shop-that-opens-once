using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shop.Tests
{
    /// <summary>
    /// Villagers move like the sheet is drawn: they stroll at its own pace, the legs keeping the frames a second they were
    /// drawn for, and keeping a pose alone they do not flip round on every beat.
    /// </summary>
    public sealed class VillagerMotionTest
    {
        // how far an ant walking a long straight path gets in a second
        static IEnumerator Covered(bool strolls, System.Action<float> got)
        {
            var root = new GameObject("root");
            try
            {
                var ant = Ant.Create("mia", root.transform);
                ant.Strolls = strolls;
                ant.Feet = new Vector2(0, 0);
                _ = ant.Walk(new List<Vector2> { new(400, 0) });
                yield return null;
                var from = ant.Feet.x;
                for (var t = 0f; t < 1f; t += Time.deltaTime) yield return null;
                got(ant.Feet.x - from);
            }
            finally
            {
                Object.Destroy(root);
            }
        }

        [UnityTest]
        public IEnumerator AStrollingAntWalksAtItsSheetsPace()
        {
            const float pace = 3 * 10; // Mia's walk in chars.json: stride 3 px, 10 fps
            var strolled = 0f;
            yield return Covered(true, d => strolled = d);
            Assert.AreEqual(pace, strolled, 3f, "a villager strolls at stride x fps");
            var walked = 0f;
            yield return Covered(false, d => walked = d);
            Assert.AreEqual(Ant.Speed, walked, 3f, "the courier keeps his own speed");
        }

        [UnityTest]
        public IEnumerator AVillagerAloneNeverTurnsAround() => PostGameTest.Run(async main =>
        {
            Game.Phase = Phase.Midday;
            await main.Go("station", "from_square");
            // someone idling in a far corner: no company, the courier nowhere near
            var def = new Person { Id = "shopper", At = new Vector2(8, 8), Pose = "idle", Facing = 1 };
            var ant = main.Place.Bring(def.Id, def.At);
            Villager.Add(ant, def, main.Place);
            var facing = ant.Facing;
            for (var t = 0f; t < 30f; t += Time.deltaTime)
            {
                Assert.AreEqual(facing, ant.Facing, $"turned round after {t:0.0} s with nothing to turn to");
                await Awaitable.NextFrameAsync();
            }
        });
    }
}
