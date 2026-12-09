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
            var b = Bar(ReelKind.Mythic, 1); // the lowest meter, so the fish is still on after 2.25 s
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
            foreach (var (kind, fill, drain) in new[] { (ReelKind.Common, 1.3f, 9f), (ReelKind.Star, 2.4f, 5f), (ReelKind.Mythic, 5f, 10f), (ReelKind.Deep, 8f, 7f) })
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
        public void AnAttentivePlayerLandsADeepFish()
        {
            var landed = Enumerable.Range(1, 10).Count(seed => Play(Bar(ReelKind.Deep, seed), 60));
            Assert.GreaterOrEqual(landed, 8);
        }

        [Test]
        public void ACarelessPlayerLosesADeepFish()
        {
            // never holding, always holding, and mashing at random: a mythic's bar forgives all three, the deep one none
            foreach (var (name, careless) in new (string, Func<ReelBar, System.Random, bool>)[] { ("never", (_, _) => false), ("always", (_, _) => true), ("mashing", (_, r) => r.Next(2) == 0) })
            {
                var landed = 0;
                for (var seed = 1; seed <= 10; seed++)
                {
                    var (b, r, hold) = (Bar(ReelKind.Deep, seed), new System.Random(seed * 31), false);
                    for (var t = 0f; t < 60 && !b.Lost && !b.Landed; t += Dt)
                    {
                        if (Mathf.Repeat(t, .3f) < Dt) hold = careless(b, r);
                        b.Step(Dt, hold);
                    }
                    if (b.Landed) landed++;
                }
                Assert.LessOrEqual(landed, 2, name);
            }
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
        [Test]
        public void ASerpentSwingsFromEndToEnd()
        {
            // Naga Kabut's line weaves: each new place he picks is in the other half of the column from where he is, so
            // over a fight he crosses it far more often than an estuary mythic's wandering
            int Swings(ReelKind kind) => Enumerable.Range(1, 10).Sum(seed =>
            {
                var b = Bar(kind, seed);
                var half = (ReelBar.Column - b.FishHeight) / 2f;
                var (high, swings) = (b.FishY > half, 0);
                for (var t = 0f; t < 60 && !b.Landed && !b.Lost; t += Dt)
                {
                    b.Step(Dt, Attentive(b));
                    if (Mathf.Abs(b.FishY - half) > 6 && b.FishY > half != high) (high, swings) = (!high, swings + 1);
                }
                return swings;
            });
            var (coil, mythic) = (Swings(ReelKind.Coil), Swings(ReelKind.Mythic));
            Assert.GreaterOrEqual(coil, 20, "he crosses the column again and again");
            Assert.Greater(coil, mythic * 2, $"far more than Raja Muara's {mythic}");
        }

        [Test]
        public void AnAttentivePlayerLandsASerpentButACarelessOneDoesNot()
        {
            Assert.GreaterOrEqual(Enumerable.Range(1, 10).Count(seed => Play(Bar(ReelKind.Coil, seed), 60)), 8);
            var never = Enumerable.Range(1, 10).Count(seed =>
            {
                var b = Bar(ReelKind.Coil, seed);
                for (var t = 0f; t < 60 && !b.Lost && !b.Landed; t += Dt) b.Step(Dt, false);
                return b.Landed;
            });
            Assert.LessOrEqual(never, 1);
        }

        [Test]
        public void ASquidJerksOneWayThenTheOther()
        {
            // Si Mata Malam's line jerks: each new place it picks is a quick snap the other way from its last
            var (snaps, turns) = (0, 0);
            foreach (var seed in Enumerable.Range(1, 10))
            {
                var b = Bar(ReelKind.Jerk, seed);
                var (fast, last) = (false, 0);
                for (var t = 0f; t < 60 && !b.Landed && !b.Lost; t += Dt)
                {
                    var was = b.FishY;
                    b.Step(Dt, Attentive(b));
                    var v = (b.FishY - was) / Dt;
                    if (Mathf.Abs(v) > 40 && !fast)
                    {
                        var way = v > 0 ? 1 : -1;
                        if (last != 0) turns += way != last ? 1 : 0;
                        (snaps, last) = (snaps + 1, way);
                    }
                    fast = Mathf.Abs(v) > 40;
                }
            }
            Assert.GreaterOrEqual(snaps, 30, "it snaps again and again");
            Assert.GreaterOrEqual(turns, (snaps - 10) * 8 / 10, "each snap the other way from the last");
        }

        [Test]
        public void AnAttentivePlayerLandsASquidButACarelessOneDoesNot()
        {
            Assert.GreaterOrEqual(Enumerable.Range(1, 10).Count(seed => Play(Bar(ReelKind.Jerk, seed), 60)), 8);
            var never = Enumerable.Range(1, 10).Count(seed =>
            {
                var b = Bar(ReelKind.Jerk, seed);
                for (var t = 0f; t < 60 && !b.Lost && !b.Landed; t += Dt) b.Step(Dt, false);
                return b.Landed;
            });
            Assert.LessOrEqual(never, 1);
        }

        [Test]
        public void AWhaleSwimsSlowAndHigh()
        {
            // Lentera Laut pulls gently: it drifts slowly, and only in the column's upper half, near the surface
            var (top, lowest) = (0f, float.MaxValue);
            foreach (var seed in Enumerable.Range(1, 10))
            {
                var b = Bar(ReelKind.Gentle, seed);
                for (var t = 0f; t < 60 && !b.Landed && !b.Lost; t += Dt)
                {
                    var was = b.FishY;
                    b.Step(Dt, Attentive(b));
                    (top, lowest) = (Mathf.Max(top, Mathf.Abs(b.FishY - was) / Dt), Mathf.Min(lowest, b.FishY));
                }
            }
            Assert.Less(top, 15, "never faster than 15 px a second");
            Assert.GreaterOrEqual(lowest, (ReelBar.Column - 20 - 3) * .5f - .01f, "never in the lower half");
        }

        [Test]
        public void AnAttentivePlayerLandsAWhaleButACarelessOneDoesNot()
        {
            Assert.GreaterOrEqual(Enumerable.Range(1, 10).Count(seed => Play(Bar(ReelKind.Gentle, seed), 60)), 9);
            var never = Enumerable.Range(1, 10).Count(seed =>
            {
                var b = Bar(ReelKind.Gentle, seed);
                for (var t = 0f; t < 60 && !b.Lost && !b.Landed; t += Dt) b.Step(Dt, false);
                return b.Landed;
            });
            Assert.LessOrEqual(never, 1);
        }

        [Test]
        public void ATurtleIsHeavyToLiftAndSlowToMove()
        {
            // Penyu Pulau is very heavy and slow: holding lifts the zone more slowly than for any other fish, it drifts
            // slowly, and even an attentive player needs a long while to bring it up
            float Lifted(ReelKind kind)
            {
                var b = Bar(kind, 1);
                var from = b.ZoneY;
                for (var t = 0f; t < .5f; t += Dt) b.Step(Dt, true);
                return b.ZoneY - from;
            }
            Assert.Less(Lifted(ReelKind.Heavy), Lifted(ReelKind.Common) * .8f, "holding lifts it slowly");
            var (top, took) = (0f, float.MaxValue);
            foreach (var seed in Enumerable.Range(1, 10))
            {
                var b = Bar(ReelKind.Heavy, seed);
                var t = 0f;
                for (; t < 60 && !b.Landed && !b.Lost; t += Dt)
                {
                    var was = b.FishY;
                    b.Step(Dt, Attentive(b));
                    top = Mathf.Max(top, Mathf.Abs(b.FishY - was) / Dt);
                }
                took = Mathf.Min(took, t);
            }
            Assert.Less(top, 12, "never faster than 12 px a second");
            Assert.Greater(took, 7, "a long pull every time");
        }

        [Test]
        public void AnAttentivePlayerLandsATurtleButACarelessOneDoesNot()
        {
            Assert.GreaterOrEqual(Enumerable.Range(1, 10).Count(seed => Play(Bar(ReelKind.Heavy, seed), 60)), 9);
            var never = Enumerable.Range(1, 10).Count(seed =>
            {
                var b = Bar(ReelKind.Heavy, seed);
                for (var t = 0f; t < 60 && !b.Lost && !b.Landed; t += Dt) b.Step(Dt, false);
                return b.Landed;
            });
            Assert.LessOrEqual(never, 1);
        }
    }
}
