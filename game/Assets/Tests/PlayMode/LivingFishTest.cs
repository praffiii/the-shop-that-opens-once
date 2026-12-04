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

        [Test]
        public void ASpringSettlesOnItsTarget()
        {
            var spring = new Spring();
            spring.Step(6, 130, 11, .02f);
            Assert.IsFalse(float.IsNaN(spring.Value));
            for (var t = .02f; t < 3; t += .02f) spring.Step(6, 130, 11, .02f);
            Assert.AreEqual(6, spring.Value, .05f);
        }

        [Test]
        public void ALineFromFarOffTheScreenIsCutNotWalked()
        {
            // a runaway end (what a NaN rounds to) must not walk a billion pixels to reach the picture
            var to = new Pixmap(40, 20);
            var c = new Color32(9, 9, 9, 255);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            to.Line(-1_000_000_000, 5, 10, 5, c); // far enough to take seconds, short of the overflow a NaN end hits
            Assert.Less(clock.ElapsedMilliseconds, 100, "the line was walked from far away");
            for (var x = 0; x < 40; x++) Assert.AreEqual(x <= 10 ? c : default, to.P[5 * 40 + x], $"x {x}");
        }

        [Test]
        public void ALongHitchCannotThrowABodyOrAFishOffTheScreen()
        {
            // a slow frame under the tests' sped-up clock is seconds long; nothing on a spring or a line may blow up on it
            var spring = new Spring();
            var swing = new Swing();
            for (var i = 0; i < 20; i++)
            {
                spring.Step(6, 240, 12, 3);
                swing.Step(new Vector2(100 + i * 40, 50), 30, .6f);
            }
            Assert.That(spring.Value, Is.InRange(-50, 50), "the spring stays near its target");
            Assert.IsFalse(float.IsNaN(swing.Angle) || float.IsInfinity(swing.Angle), "the swing stays a number");
        }

        [Test]
        public void ArloCanLookShocked()
        {
            var shot = new Shot();
            shot.Clear();
            shot.Arlo = "shocked";
            Assert.DoesNotThrow(() => new FishingScene().Draw(shot, FishLight.All["midday"], "bambu", "merahputih", .1f));
        }

        [Test]
        public void ALeaningAntKeepsItsFeetAndTipsItsHead()
        {
            // the same frame three times: upright, leaning forward, and with Satria stepped well away (what is behind him)
            Color32[] Draw(float lean, float step)
            {
                var shot = new Shot();
                shot.Clear();
                (shot.CourierLean, shot.CourierStep) = (lean, step);
                var scene = new FishingScene();
                scene.Draw(shot, FishLight.All["midday"], "bambu", "merahputih", .1f);
                return scene.Texture.GetPixels32(); // top row first, as the scene paints it
            }
            var (upright, leaning, behind) = (Draw(0, 0), Draw(8, 0), Draw(0, 60));
            const int W = FishingScene.W, X0 = FishingScene.CourierX - 24, X1 = FishingScene.CourierX + 24;
            int? Left(Color32[] ant, int y)
            {
                for (var x = X0; x < X1; x++)
                    if (!ant[y * W + x].Equals(behind[y * W + x])) return x;
                return null;
            }
            var top = FishingScene.Feet - 40;
            while (top < FishingScene.Feet && Left(upright, top) == null) top++;
            Assert.Less(top, FishingScene.Feet, "Satria stepped away from where he stood");
            Assert.That(Left(leaning, top) - Left(upright, top), Is.InRange(6, 8), "the head tips forward");
            for (var x = X0; x < X1; x++)
                Assert.AreEqual(upright[(FishingScene.Feet - 1) * W + x], leaning[(FishingScene.Feet - 1) * W + x], $"the feet stay at x {x}");
        }

        // a dusk frame of the jetty, or from under the water `below` seconds into the underwater shot
        static (Color32[] px, FishingScene scene, Shot shot) Frame(float? below)
        {
            var shot = new Shot();
            shot.Clear();
            (shot.Rod, shot.Land, shot.Dip) = (FishingView.RestRod, new Vector2Int(262, 147), 0);
            (shot.Fish, shot.Size, shot.Morph, shot.Below) = ("belanak", FishSize.Sedang, Morph.Normal, below);
            var scene = new FishingScene();
            scene.Draw(shot, FishLight.All["dusk"], "bambu", "merahputih", .1f);
            return (scene.Texture.GetPixels32(), scene, shot); // top row first
        }

        [Test]
        public void UnderTheWaterTheSurfaceIsGone()
        {
            var (above, _, _) = Frame(null);
            var (below, _, _) = Frame(3);
            const int W = FishingScene.W;
            int differ = 0, all = 0;
            for (var y = 50; y <= 170; y++)
                for (var x = 0; x < W; x++, all++)
                    if (!above[y * W + x].Equals(below[y * W + x])) differ++;
            Assert.GreaterOrEqual(differ, all * .6f, "most of the water looks different from under it");
            CollectionAssert.Contains(FishLight.All["dusk"].Under.Deep, below[100 * W + 5], "open water at the left edge");
        }

        [Test]
        public void TheFishIsWhereTheTimelineSaysUnderWater()
        {
            const float at = Underwater.Lead + .4f;
            var (px, scene, shot) = Frame(at);
            var centre = Underwater.Fish(at, scene.Mouth(shot)).Centre;
            var deep = FishLight.All["dusk"].Under.Deep;
            var near = 0;
            for (var y = 0; y < FishingScene.H; y++)
                for (var x = 0; x < FishingScene.W; x++)
                    if (Vector2.Distance(new Vector2(x + .5f, y + .5f), centre) <= 14 && System.Array.IndexOf(deep, px[y * FishingScene.W + x]) < 0) near++;
            Assert.GreaterOrEqual(near, 20, $"the fish's pixels round {centre}");
        }

        // a dusk scene drawn once at the clock's 0.1 s, with the film's grade and soft copy as given
        static FishingScene Filmed(float film, float soft)
        {
            var shot = new Shot();
            shot.Clear();
            (shot.Rod, shot.Land, shot.Dip) = (FishingView.RestRod, new Vector2Int(262, 147), 0);
            var scene = new FishingScene();
            scene.Draw(shot, FishLight.All["dusk"], "bambu", "merahputih", .1f, film, soft);
            return scene;
        }

        static float Brightness(Color32[] px)
        {
            var sum = 0f;
            foreach (var p in px) sum += p.r + p.g + p.b;
            return sum / px.Length;
        }

        static long Edges(Color32[] px)
        {
            long sum = 0;
            for (var y = 0; y < FishingScene.H; y++)
                for (var x = 1; x < FishingScene.W; x++)
                {
                    Color32 a = px[y * FishingScene.W + x], b = px[y * FishingScene.W + x - 1];
                    sum += Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
                }
            return sum;
        }

        [Test]
        public void TheSoftCopyLeavesThePictureAlone()
        {
            CollectionAssert.AreEqual(Filmed(0, 0).Texture.GetPixels32(), Filmed(0, 2).Texture.GetPixels32());
        }

        [Test]
        public void TheFilmGradeGlows()
        {
            // the mock's grade: more contrast and colour, under a soft glow of the whole frame that lifts it overall
            Assert.Greater(Brightness(Filmed(1, 0).Texture.GetPixels32()), Brightness(Filmed(0, 0).Texture.GetPixels32()) + 5);
        }

        [Test]
        public void TheSoftCopyIsSofter()
        {
            var scene = Filmed(1, 2);
            Assert.AreEqual((FishingScene.W, FishingScene.H, FilterMode.Bilinear), (scene.Soft.width, scene.Soft.height, scene.Soft.filterMode));
            Assert.Less(Edges(scene.Soft.GetPixels32()), Edges(scene.Texture.GetPixels32()) * .7f);
        }
    }
}
