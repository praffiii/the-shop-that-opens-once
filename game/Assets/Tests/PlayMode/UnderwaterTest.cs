using NUnit.Framework;
using UnityEngine;

namespace Shop.Tests
{
    /// <summary>The fish's moves under the water: in from the left, two nibbles at the bait, the strike and the pull-up.</summary>
    public sealed class UnderwaterTest
    {
        static readonly Vector2 Mouth = new(18, 1);

        static Underwater.Swim At(float t) => Underwater.Fish(t, Mouth);

        [Test]
        public void TheFishSwimsInFromTheLeft()
        {
            Assert.AreEqual(-30f, At(0).Centre.x, 1e-4f);
            Assert.Greater(At(Underwater.Approach).Centre.x, 100f);
        }

        [Test]
        public void ItNibblesAtTheBait()
        {
            foreach (var t in Underwater.Nibbles(0))
                Assert.LessOrEqual(Vector2.Distance(Underwater.Mouth(At(t), Mouth), Underwater.Hook), 8f, $"t {t}");
        }

        [Test]
        public void ItIsHookedOnlyAfterTheLunge()
        {
            Assert.IsFalse(At(Underwater.Lead + .17f).Hooked);
            Assert.IsTrue(At(Underwater.Lead + .19f).Hooked);
        }

        [Test]
        public void ItTurnsInWholeSteps()
        {
            const float step = Mathf.PI / 12;
            for (var t = 0f; t < Underwater.Length; t += .01f)
            {
                var a = At(t).Angle / step;
                Assert.Less(Mathf.Abs(a - Mathf.Round(a)), 1e-4f, $"t {t}");
            }
        }

        [Test]
        public void ItEndsPulledUpUnderTheFloat()
        {
            var end = new Vector2(Underwater.FloatX - 14, Underwater.Surface + 20);
            Assert.Less(Vector2.Distance(At(Underwater.Length - .001f).Centre, end), 3f);
        }

        [Test]
        public void ItStaysUnderTheSurface()
        {
            for (var t = 0f; t < Underwater.Length; t += .01f)
                Assert.Greater(At(t).Centre.y, Underwater.Surface, $"t {t}");
        }
    }
}
