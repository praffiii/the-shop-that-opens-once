using NUnit.Framework;
using UnityEngine;

namespace Shop.Tests
{
    /// <summary>The fish's life: a sprite turned and bent pixel by pixel, and a fish hanging from the line like a pendulum.</summary>
    public sealed class LivingFishTest
    {
        // a w x h source where every pixel has its own colour: (x, y, 1, 255)
        static Color32[] Source(int w, int h)
        {
            var src = new Color32[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++) src[y * w + x] = new Color32((byte)x, (byte)y, 1, 255);
            return src;
        }

        static void AssertOnly(Pixmap to, System.Func<int, int, (int x, int y)?> expected)
        {
            for (var y = 0; y < to.H; y++)
                for (var x = 0; x < to.W; x++)
                {
                    var p = to.P[y * to.W + x];
                    var want = expected(x, y);
                    if (want is { } w) Assert.AreEqual(new Color32((byte)w.x, (byte)w.y, 1, 255), p, $"at ({x}, {y})");
                    else Assert.AreEqual(0, p.a, $"nothing at ({x}, {y})");
                }
        }

        [Test]
        public void AnUnturnedSpriteIsCopiedPixelForPixel()
        {
            var to = new Pixmap(40, 40);
            to.Turned(Source(6, 3), 6, 3, new Vector2(10, 10), Vector2.zero, 0);
            AssertOnly(to, (x, y) => x is >= 10 and < 16 && y is >= 10 and < 13 ? (x - 10, y - 10) : null);
        }

        [Test]
        public void TurningHalfWayRoundMirrorsBothWays()
        {
            var to = new Pixmap(40, 40);
            to.Turned(Source(6, 3), 6, 3, new Vector2(20, 20), new Vector2(3, 1.5f), Mathf.PI);
            AssertOnly(to, (x, y) => x is >= 17 and <= 22 && y is >= 19 and <= 21 ? (22 - x, 21 - y) : null);
        }

        [Test]
        public void ABendShiftsTheTailNotTheHead()
        {
            var to = new Pixmap(20, 6);
            to.Turned(Source(10, 1), 10, 1, Vector2.zero, Vector2.zero, 0, u => u >= 5 ? 2 : 0);
            AssertOnly(to, (x, y) => x < 5 && y == 0 || x is >= 5 and < 10 && y == 2 ? (x, 0) : null);
        }

        [Test]
        public void AHangingFishComesToRest()
        {
            var swing = new Swing();
            const float dt = 1 / 60f;
            for (var t = 0f; t < 6.2f; t += dt)
            {
                swing.Step(new Vector2(100 + 40 * Mathf.Min(1, t / .2f), 50), dt, 0);
                Assert.IsFalse(float.IsNaN(swing.Angle), $"at {t} s");
            }
            Assert.Less(Mathf.Abs(swing.Angle), .05f);
        }
    }
}
