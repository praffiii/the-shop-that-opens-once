using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Shop.Tests
{
    /// <summary>The catch bar's rules: the zone's weight, the meter's rates, and fair fish for an attentive player.</summary>
    public sealed class ReelBarTest
    {
        const float Dt = .02f;

        static ReelBar Bar(ReelKind kind, int seed) => new(kind, new System.Random(seed));

        static bool Attentive(ReelBar b) => b.ZoneY + b.Zone / 2f < b.FishY + b.FishHeight / 2f;

        // steps an attentive player until the bar is over or the time runs out; true if it landed
        static bool Play(ReelBar b, float seconds)
        {
            for (var t = 0f; t < seconds && !b.Landed && !b.Lost; t += Dt) b.Step(Dt, Attentive(b));
            return b.Landed;
        }

        [Test]
        public void HoldingRaisesTheZoneAndLettingGoSinksIt()
        {
            var b = Bar(ReelKind.Mythic, 1); // the slowest meter, so the fish is still on after 2.25 s
            Assert.AreEqual(18, b.ZoneY);
            for (var i = 0; i < 5; i++) b.Step(.1f, true);
            Assert.Greater(b.ZoneY, 18);
            for (var i = 0; i < 40; i++) b.Step(.1f, false);
            Assert.AreEqual(0, b.ZoneY);
        }

        [Test]
        public void TheZoneNeverMovesFasterThanSixtyPixelsASecond()
        {
            var b = Bar(ReelKind.Common, 1);
            for (var t = 0f; t < 3; t += Dt)
            {
                var was = b.ZoneY;
                b.Step(Dt, true);
                Assert.LessOrEqual(Mathf.Abs(b.ZoneY - was), 60 * Dt + 1e-4f);
            }
        }

        [Test]
        public void TheMeterFillsAndDrainsAtTheKindsRates()
        {
            foreach (var (kind, fill, drain) in new[] { (ReelKind.Common, 1.3f, 9f), (ReelKind.Star, 2.4f, 5f), (ReelKind.Mythic, 5f, 10f) })
            {
                var b = Bar(kind, 7);
                for (var i = 0; i < 600 && !b.Landed && !b.Lost; i++)
                {
                    var was = b.Meter;
                    b.Step(Dt, i / 40 % 2 == 0);
                    if (b.Meter is <= 0 or >= 1) break;
                    Assert.AreEqual(b.InZone ? Dt / fill : -Dt / drain, b.Meter - was, 1e-5f, $"{kind} step {i}");
                }
            }
        }

        [Test]
        public void AHitchCannotLandOrLoseAFishInOneStep()
        {
            var b = Bar(ReelKind.Common, 3);
            b.Step(.5f, true);
            Assert.LessOrEqual(Mathf.Abs(b.Meter - ReelBar.StartMeter), ReelBar.MaxStep / 1.3f + 1e-5f);
            Assert.IsFalse(b.Landed || b.Lost);
        }

        [Test]
        public void ANeglectedCommonIsNotLostWithinFourSeconds()
        {
            for (var seed = 0; seed < 50; seed++)
            {
                var b = Bar(ReelKind.Common, seed);
                for (var i = 0; i < 200; i++) b.Step(Dt, false);
                Assert.IsFalse(b.Lost, $"seed {seed}");
            }
        }

        [Test]
        public void AnAttentivePlayerLandsEveryCommonQuickly()
        {
            for (var seed = 0; seed < 50; seed++) Assert.IsTrue(Play(Bar(ReelKind.Common, seed), 3), $"seed {seed}");
        }

        [Test]
        public void AnAttentivePlayerLandsMostStarFish()
        {
            var landed = Enumerable.Range(0, 50).Count(seed => Play(Bar(ReelKind.Star, seed), 12));
            Assert.GreaterOrEqual(landed, 40);
        }

        [Test]
        public void AMythicWarnsBeforeItLunges()
        {
            var b = Bar(ReelKind.Mythic, 5);
            bool Away() => !Attentive(b); // kept away from the fish, so it can neither land nor (before 4.5 s) be lost
            var t = 0f;
            while (!b.Warn)
            {
                b.Step(Dt, Away());
                t += Dt;
                Assert.Less(t, 10, "no warning");
            }
            var to = b.LungeTo.Value;
            Assert.That(to, Is.EqualTo(3).Or.EqualTo(ReelBar.Column - 20 - 3));
            var warned = 0f;
            while (b.Warn)
            {
                b.Step(Dt, Away());
                warned += Dt;
                Assert.Less(warned, 1, "the warning never ends");
            }
            Assert.AreEqual(.8f, warned, Dt + 1e-4f);
            Assert.IsTrue(b.Darted, "the lunge starts as the warning ends");
            var gap = Mathf.Abs(b.FishY - to);
            for (var s = 0f; s < .9f; s += Dt) b.Step(Dt, Away());
            Assert.Less(Mathf.Abs(b.FishY - to), gap / 2);
        }

        [Test]
        public void LandedAndLostAreFinal()
        {
            var b = Bar(ReelKind.Common, 2);
            Assert.IsTrue(Play(b, 5));
            var zone = b.ZoneY;
            for (var i = 0; i < 50; i++) b.Step(Dt, true);
            Assert.AreEqual(1, b.Meter);
            Assert.AreEqual(zone, b.ZoneY);
        }
    }
}
