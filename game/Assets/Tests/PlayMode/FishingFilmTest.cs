using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Beat = Shop.FishingView.Beat;

namespace Shop.Tests
{
    /// <summary>The AFK film's director: which shot, where the crop is, and when it cuts or dissolves.</summary>
    public sealed class FishingFilmTest
    {
        const float Dt = 1 / 60f;

        static Cue Cue(Beat beat, float tau, string light = "dusk", bool arlo = true) => new()
        {
            Beat = beat, Tau = tau, Arlo = arlo, Land = new Vector2Int(262, 147), Light = light,
            Sun = FishLight.All[light].Sun, Moon = FishLight.All[light].Moon,
            Mouth = new Vector2(18, 1),
        };

        // steps one beat for its length, calling back after every frame
        static void Play(FishingFilm f, Beat beat, float seconds, bool dozing, System.Action<FishingFilm> each = null,
            string light = "dusk", bool arlo = true, float? below = null)
        {
            for (var t = 0f; t < seconds; t += Dt)
            {
                var c = Cue(beat, t, light, arlo);
                c.Below = below;
                f.Step(Dt, dozing, c);
                each?.Invoke(f);
            }
        }

        [Test]
        public void TheCropStaysInsideAndNeverPastTwoX()
        {
            foreach (var light in new[] { "morning", "midday", "dusk", "night", "rain", "rain_night" })
            {
                var f = new FishingFilm();
                void Check(FishingFilm x)
                {
                    var c = x.Now.Crop;
                    Assert.LessOrEqual(x.Now.Zoom, 2f, light);
                    Assert.GreaterOrEqual(c.xMin, 0f, light);
                    Assert.GreaterOrEqual(c.yMin, 0f, light);
                    Assert.LessOrEqual(c.xMax, 320f, light);
                    Assert.LessOrEqual(c.yMax, 180f, light);
                }
                for (var cast = 0; cast < 8; cast++)
                {
                    Play(f, Beat.Waiting, 15, true, Check, light, cast % 2 == 0, null);
                    Play(f, Beat.Bite, 1, true, Check, light);
                    Play(f, Beat.Landing, 1.5f, true, Check, light);
                    Play(f, Beat.Card, 1.2f, true, Check, light);
                    Play(f, Beat.Releasing, 2.2f, true, Check, light);
                }
                for (var t = 0f; t < Underwater.Length; t += Dt)
                {
                    var c = Cue(Beat.Waiting, t, light);
                    c.Below = t;
                    f.Step(Dt, true, c);
                    Check(f);
                }
            }
        }

        [Test]
        public void AwakeTheTakeIsTheWholePicture()
        {
            var f = new FishingFilm();
            void Whole(FishingFilm x)
            {
                Assert.AreEqual(new Rect(0, 0, 320, 180), x.Now.Crop);
                Assert.AreEqual(0f, x.Amount);
            }
            Play(f, Beat.Waiting, 12, false, Whole);
            Play(f, Beat.Bite, 1, false, Whole);
            Play(f, Beat.Fighting, 3, false, Whole);
            Play(f, Beat.Card, 2, false, Whole);
        }

        [Test]
        public void TheFilmComesInOverASecondAndGoesInAThird()
        {
            var f = new FishingFilm();
            Play(f, Beat.Waiting, .5f, true);
            Assert.AreEqual(.5f, f.Amount, .03f);
            Play(f, Beat.Waiting, .5f, true);
            Assert.AreEqual(1f, f.Amount, 1e-4f);
            Play(f, Beat.Waiting, .35f, false);
            Assert.AreEqual(0f, f.Amount, 1e-4f);
        }

        [Test]
        public void ArloIsSkippedWithoutHim()
        {
            var f = new FishingFilm();
            Play(f, Beat.Waiting, 60, true, x => Assert.AreNotEqual("arlo", x.ShotName), arlo: false);
            var seen = false;
            f = new FishingFilm();
            Play(f, Beat.Waiting, 60, true, x => seen |= x.ShotName == "arlo");
            Assert.IsTrue(seen);
        }

        [Test]
        public void NoSkyInTheRain()
        {
            var f = new FishingFilm();
            Play(f, Beat.Waiting, 60, true, x => Assert.AreNotEqual("sky", x.ShotName), "rain");
        }

        [Test]
        public void TheSkyShotTilts()
        {
            foreach (var light in new[] { "morning", "midday", "dusk", "night" })
            {
                var f = new FishingFilm();
                float lo = float.MaxValue, hi = float.MinValue;
                Play(f, Beat.Waiting, 30, true, x =>
                {
                    if (x.ShotName != "sky" || x.Amount < 1) return;
                    (lo, hi) = (Mathf.Min(lo, x.Now.Crop.y), Mathf.Max(hi, x.Now.Crop.y));
                }, light);
                Assert.GreaterOrEqual(hi - lo, 15f, $"{light}: the camera tilts up to the sky");
            }
        }

        [Test]
        public void TheOrderCarriesOnAcrossCasts()
        {
            var f = new FishingFilm();
            var holds = new List<string>();
            void Note(FishingFilm x)
            {
                if (x.ShotName != "wide" && (holds.Count == 0 || holds[^1] != x.ShotName)) holds.Add(x.ShotName);
            }
            Play(f, Beat.Waiting, 6.9f, true, Note);
            Assert.AreEqual(new[] { "sleep" }, holds.ToArray());
            Play(f, Beat.Bite, 1, true);
            holds.Clear();
            Play(f, Beat.Waiting, 6.9f, true, Note);
            Assert.AreEqual(new[] { "arlo" }, holds.ToArray());
        }

        [Test]
        public void OnlyWaitingShotsDissolve()
        {
            var f = new FishingFilm();
            Play(f, Beat.Waiting, FishingFilm.WideFirst + .2f, true);
            Assert.IsNotNull(f.Was, "the first hold dissolves in from the wide shot");
            f.Step(Dt, true, Cue(Beat.Bite, 0));
            Assert.IsNull(f.Was);
            Assert.AreEqual("bite", f.ShotName);
        }

        [Test]
        public void WakingUnderWaterCuts()
        {
            var f = new FishingFilm();
            Play(f, Beat.Waiting, 2, true, below: 3);
            Assert.IsTrue(f.Now.Below);
            var c = Cue(Beat.Waiting, 2);
            c.Below = 3;
            f.Step(Dt, false, c);
            Assert.IsFalse(f.Now.Below);
        }

        [Test]
        public void EveryOtherCastGoesUnderWater()
        {
            var f = new FishingFilm();
            Play(f, Beat.Waiting, .1f, true);
            Assert.AreEqual(new[] { true, false, true }, new[] { f.TakeBelow(), f.TakeBelow(), f.TakeBelow() });
            Play(f, Beat.Waiting, .5f, false);
            Play(f, Beat.Waiting, .1f, true);
            Assert.IsTrue(f.TakeBelow());
        }
    }
}
