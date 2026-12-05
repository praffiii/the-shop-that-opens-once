using System;
using System.Linq;
using NUnit.Framework;

namespace Shop.Tests
{
    /// <summary>Which fish bites: bait, phase and rain decide it, and a ★ fish comes about once in twelve bites.</summary>
    public sealed class FishTableTest
    {
        static readonly Bait[] Baits = (Bait[])Enum.GetValues(typeof(Bait));
        static readonly Phase[] Phases = (Phase[])Enum.GetValues(typeof(Phase));

        [Test]
        public void EveryBaitHasThreeCommonsAtEveryPhase()
        {
            foreach (var bait in Baits)
            foreach (var phase in Phases)
            {
                var commons = FishTable.Pool(bait, phase, raining: false, afk: false).Count(s => s.Star == 0);
                Assert.GreaterOrEqual(commons, 3, $"{bait} at {phase}");
            }
        }

        [Test]
        public void AWholeFishDrawsAsWorms()
        {
            foreach (var phase in Phases)
            foreach (var raining in new[] { false, true })
            foreach (var afk in new[] { false, true })
                CollectionAssert.AreEqual(FishTable.Pool(Bait.Cacing, phase, raining, afk), FishTable.Pool(Bait.Ikan, phase, raining, afk), $"{phase}, rain {raining}, afk {afk}");
        }

        [Test]
        public void AfkNeverBringsARareFish()
        {
            var rng = new Random(1);
            for (var i = 0; i < 10000; i++)
            {
                var s = FishTable.Bite(Baits[i % Baits.Length], Phases[i / Baits.Length % Phases.Length], i % 3 == 0, afk: true, rng);
                Assert.AreEqual(0, s.Star, s.Id);
            }
        }

        [Test]
        public void RainOnlyNeverComesDry()
        {
            foreach (var bait in Baits)
            foreach (var phase in Phases)
            foreach (var afk in new[] { false, true })
            {
                var ids = FishTable.Pool(bait, phase, raining: false, afk).Select(s => s.Id).ToList();
                CollectionAssert.DoesNotContain(ids, "sidat");
                CollectionAssert.DoesNotContain(ids, "gumpal");
                CollectionAssert.DoesNotContain(ids, "oarfish");
            }
        }

        [Test]
        public void RareComesAboutOnceInTwelve()
        {
            var rng = new Random(2);
            const int n = 120000;
            var rare = 0;
            for (var i = 0; i < n; i++)
                if (FishTable.Bite(Bait.Roti, Phase.Night, raining: false, afk: false, rng).Star > 0) rare++;
            Assert.AreEqual(FishTable.RareChance, rare / (float)n, 0.01f);
        }

        [Test]
        public void RollsFollowTheirWeights()
        {
            var s = FishData.Get("sungut");
            var rng = new Random(3);
            const int n = 100000;
            var sizes = new int[4];
            var morphs = new int[4];
            float[] factors = { .85f, 1f, 1.2f, 1.45f };
            for (var i = 0; i < n; i++)
            {
                var (size, cm, morph) = FishTable.Roll(s, rng);
                sizes[(int)size]++;
                morphs[(int)morph]++;
                var f = factors[(int)size];
                Assert.That(cm, Is.InRange(Mathf(s.Cm.x * f), Mathf(s.Cm.y * f)), $"{size} {cm}");
            }
            float[] sizeWeights = { .25f, .45f, .22f, .08f };
            float[] morphWeights = { .55f, .15f, .15f, .15f };
            for (var i = 0; i < 4; i++)
            {
                Assert.AreEqual(sizeWeights[i], sizes[i] / (float)n, 0.03f, ((FishSize)i).ToString());
                Assert.AreEqual(morphWeights[i], morphs[i] / (float)n, 0.03f, ((Morph)i).ToString());
            }
        }

        static int Mathf(float v) => UnityEngine.Mathf.RoundToInt(v);
    }
}
