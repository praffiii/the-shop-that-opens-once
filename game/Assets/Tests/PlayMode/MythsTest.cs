using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Shop.Tests
{
    /// <summary>
    /// The sea's mythics after Si Gigi Batu (<see cref="Myths"/>): Arlo's tales, one a day once Si Gigi Batu is met, and
    /// each mythic's sky and hour.
    /// </summary>
    public sealed class MythsTest
    {
        // the post-game with Si Gigi Batu met yesterday, Father's rod chosen and the hook fitted, in this sky and hour
        internal static void Ready(Phase phase, WeatherMix sky)
        {
            Catches.Raw = null;
            Game.StartChapter(Game.PostGame, phase);
            Catches.GiveRod(Game.Day - 2);
            Catches.FitHook(Game.Day - 2);
            Catches.Meet(SiGigiBatu.Id, Game.Day - 1);
            Sky.Show(sky, Vector2.zero);
        }

        internal static readonly WeatherMix Fog = new(0, 0, 0, 1);

        // the test with the sky put back as it was, and the saves as Saved keeps them
        internal static void InSky(System.Action test) => RajaMuaraTest.Saved(() =>
        {
            var sky = Sky.Now;
            try { test(); }
            finally { Sky.Show(sky, Vector2.zero); }
        });

        [Test]
        public void ArloTellsTheTalesOneADayAfterSiGigiBatu() => InSky(() =>
        {
            Ready(Phase.Morning, default);
            Assert.IsTrue(Myths.TaleDue(true, false), "the day after Si Gigi Batu");
            Assert.AreSame(Myths.All[0], Myths.NextTale, "in order");
            Assert.IsFalse(Myths.TaleDue(false, false), "only with Arlo here");
            Assert.IsFalse(Myths.TaleDue(true, true), "only with Satria awake");
            Catches.TellMythTale(Game.Day);
            Assert.IsFalse(Myths.TaleDue(true, false), "one a day");
            Game.Day++;
            Assert.AreEqual(Catches.Tales < Myths.All.Length, Myths.TaleDue(true, false), "the next, the next day, till all are told");
            Ready(Phase.Morning, default);
            Catches.Meet(SiGigiBatu.Id, Game.Day);
            Assert.IsFalse(Myths.TaleDue(true, false), "not the day Si Gigi Batu is met");
            Catches.Raw = null;
            Assert.IsFalse(Myths.TaleDue(true, false), "not before Si Gigi Batu");
        });

        [Test]
        public void TheTalesToldSurviveAReload() => InSky(() =>
        {
            Ready(Phase.Morning, default);
            Catches.TellMythTale(Game.Day);
            Catches.Reload();
            Assert.AreEqual(1, Catches.Tales);
            Assert.AreEqual(Game.Day, Catches.TaleDay);
        });

        [Test]
        public void NagaKabutRisesOnlyOnAFoggyMorning() => InSky(() =>
        {
            var naga = Myths.NagaKabut;
            void Breaks(string what, System.Action change, bool dozing = false)
            {
                Ready(Phase.Morning, Fog);
                change();
                Assert.IsFalse(Myths.Rises(naga, dozing), what);
            }
            Ready(Phase.Morning, Fog);
            Assert.IsTrue(Myths.Rises(naga, false), "every condition holds");
            Assert.AreSame(naga, Myths.Rising(false));
            Breaks("only in the morning", () => Game.Phase = Phase.Midday);
            Breaks("only in fog", () => Sky.Show(default, Vector2.zero));
            Breaks("only in the post-game", () => Game.StartChapter(7, Phase.Morning));
            Breaks("only after Si Gigi Batu", () =>
            {
                Catches.Raw = null;
                Catches.GiveRod(Game.Day - 2);
                Catches.FitHook(Game.Day - 2);
            });
            Breaks("only on Father's rod", () => Catches.Rod = "bambu");
            Breaks("only with Satria awake", () => { }, dozing: true);
            Breaks("only till he is met", () => Catches.Meet(naga.Id, Game.Day - 1));
            Breaks("not the day one got away", () => Catches.Escape(Game.Day));
            Ready(Phase.Morning, Fog);
            Catches.Bait = Bait.Cacing;
            Assert.IsTrue(Myths.Rises(naga, false), "any bait");
        });

        [Test]
        public void SiMataMalamRisesOnlyOnAMoonlessNightWithoutRain() => InSky(() =>
        {
            var squid = Myths.SiMataMalam;
            void NewMoon(WeatherMix sky)
            {
                Ready(Phase.Night, sky);
                while (Almanac.Moon(Game.Day) != 0) Game.Day++;
            }
            void Breaks(string what, System.Action change)
            {
                NewMoon(default);
                change();
                Assert.IsFalse(Myths.Rises(squid, false), what);
            }
            NewMoon(default);
            Assert.IsTrue(Myths.Rises(squid, false), "every condition holds");
            Assert.AreSame(squid, Myths.Rising(false));
            Breaks("only at night", () => Game.Phase = Phase.Dusk);
            Breaks("only with no moon", () => Game.Day++);
            Breaks("not in rain", () => Sky.Show(WeatherMix.Of(Weather.Drizzle), Vector2.zero));
            Breaks("not in a storm", () => Sky.Show(WeatherMix.Of(Weather.Storm), Vector2.zero));
            Breaks("only till it is met", () => Catches.Meet(squid.Id, Game.Day - 1));
            NewMoon(WeatherMix.Of(Weather.Cloudy));
            Assert.IsTrue(Myths.Rises(squid, false), "cloud is no rain");
        });

        [Test]
        public void LenteraLautRisesOnlyOnAClearFullMoonNight() => InSky(() =>
        {
            var whale = Myths.LenteraLaut;
            void FullMoon(WeatherMix sky)
            {
                Ready(Phase.Night, sky);
                while (Almanac.Moon(Game.Day) != 4) Game.Day++;
            }
            void Breaks(string what, System.Action change)
            {
                FullMoon(default);
                change();
                Assert.IsFalse(Myths.Rises(whale, false), what);
            }
            FullMoon(default);
            Assert.IsTrue(Myths.Rises(whale, false), "every condition holds");
            Assert.AreSame(whale, Myths.Rising(false));
            Breaks("only at night", () => Game.Phase = Phase.Dusk);
            Breaks("only under a full moon", () => Game.Day++);
            Breaks("only on a clear night", () => Sky.Show(WeatherMix.Of(Weather.Cloudy), Vector2.zero));
            Breaks("only till it is met", () => Catches.Meet(whale.Id, Game.Day - 1));
        });

        [Test]
        public void PenyuPulauRisesOnlyOnAClearMidday() => InSky(() =>
        {
            var turtle = Myths.PenyuPulau;
            void Breaks(string what, System.Action change)
            {
                Ready(Phase.Midday, default);
                change();
                Assert.IsFalse(Myths.Rises(turtle, false), what);
            }
            Ready(Phase.Midday, default);
            Assert.IsTrue(Myths.Rises(turtle, false), "every condition holds");
            Assert.AreSame(turtle, Myths.Rising(false));
            Breaks("only at midday", () => Game.Phase = Phase.Morning);
            Breaks("only on a clear day", () => Sky.Show(WeatherMix.Of(Weather.Cloudy), Vector2.zero));
            Breaks("only till it is met", () => Catches.Meet(turtle.Id, Game.Day - 1));
        });

        [Test]
        public void EveryMythHasItsIndonesian()
        {
            var language = Lang.Current;
            try
            {
                Lang.Current = 1;
                Lang.Missing.Clear();
                foreach (var m in Myths.All)
                {
                    foreach (var words in m.Tale) Lang.T(words);
                    foreach (var words in new[] { m.Name, m.Epithet, m.Weather, m.Sign, m.Breath, m.Rise, m.Leaving, m.TraceLabel, m.TraceText, m.TraceAt, m.GrownLabel ?? m.Name, m.MetCard.Line, m.MetCard.Footer })
                        Lang.T(words);
                }
                CollectionAssert.IsEmpty(Lang.Missing);
            }
            finally { Lang.Current = language; }
        }

        [Test]
        public void EveryMythsArtIsExported()
        {
            foreach (var m in Myths.All)
            {
                var (motion, sheet) = (Art.Json($"fish/{m.Id}_motion"), Art.Texture($"fish/{m.Id}_motion"));
                Assert.AreEqual(((int)motion["w"], (int)motion["h"]), (sheet.width, sheet.height), $"{m.Id}: his film's whole sheet, unshrunk");
                var parts = motion["parts"].Select(p => (int)p).ToArray();
                Assert.AreEqual(Mathf.RoundToInt(m.Up * 15), parts[0] + parts[1], $"{m.Id}: his rise and risen moments, as his film has them");
                Assert.AreEqual(Mathf.RoundToInt(m.Leave * 15), parts[2], $"{m.Id}: his leaving, as his film has it");
                Assert.Less(m.Boom, parts[0] / 15f, $"{m.Id}: his breach comes in his rise");
                Assert.Less(FishingScene.MotionFrame(m, MythPhase.Leave, m.Leave - .001f), parts.Sum(), $"{m.Id}: his leaving's last moment still on his film");
                foreach (var each in new[] { "frames", "lines", "shake" })
                    Assert.AreEqual(parts.Sum(), motion[each].Count(), $"{m.Id}: {each} for every frame");
                var gaze = Art.Json($"fish/{m.Id}_gaze");
                Assert.AreEqual(MythBeats.GazeFrames, (int)gaze["frames"], m.Id);
                Assert.AreEqual(MythBeats.GazeFrames * FishingScene.W, Art.Texture($"fish/{m.Id}_gaze").width, $"{m.Id}: full frames side by side");
                Assert.IsNotNull(Art.Texture($"fish/{m.Id}_icon"), m.Id);
                Assert.IsNotNull(Art.Texture($"book/{m.Id}_plate"), m.Id);
            }
            Assert.IsNotNull(Art.Texture("book/legenda_myth"));
        }

        [Test]
        public void HisFilmRunsFromTheReelsEndThroughHisLeaving()
        {
            var m = Myths.LenteraLaut;
            var up = Mathf.RoundToInt(m.Up * 15);
            Assert.AreEqual(0, FishingScene.MotionFrame(m, MythPhase.Rise, 0), "from the reel's end");
            Assert.AreEqual(15, FishingScene.MotionFrame(m, MythPhase.Rise, 1.01f), "15 frames a second");
            Assert.AreEqual(up - 1, FishingScene.MotionFrame(m, MythPhase.Gaze, 1), "his last risen moment held under his eye");
            Assert.AreEqual(up, FishingScene.MotionFrame(m, MythPhase.Leave, 0), "then his leaving");
            Assert.AreEqual(-1, FishingScene.MotionFrame(m, MythPhase.Leave, m.Leave), "and gone");
        }

        /// <summary>The pixel of his film's frame i (x from 228, above row 140: clear of the jetty, its ants and the float)
        /// that stands out most from the bare scene, and its colour as baked.</summary>
        internal static (int Index, Color32 Want) Standout(Myth m, int i, Color32[] bare)
        {
            var (art, tex) = (Art.Json($"fish/{m.Id}_motion"), Art.Texture($"fish/{m.Id}_motion"));
            var f = art["frames"][i].Select(v => (int)v).ToArray();
            var px = tex.GetPixels32();
            return Enumerable.Range(0, f[3]).SelectMany(y => Enumerable.Range(0, f[2]).Select(x => (x, y)))
                .Where(p => f[4] + p.x >= 228 && f[4] + p.x < FishingScene.W && f[5] + p.y < 140)
                .Select(p => ((f[5] + p.y) * FishingScene.W + f[4] + p.x, px[(tex.height - 1 - f[1] - p.y) * tex.width + f[0] + p.x]))
                .Where(p => p.Item2.a == 255)
                .OrderByDescending(p => Off(p.Item2, bare[p.Item1])).First();
        }

        internal static int Off(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);

        /// <summary>His film's frame is laid over the scene: its standout pixel drawn nearer its baked colour than the bare
        /// scene's (the scene's light and bloom still on it).</summary>
        internal static void Laid(Myth m, int i, Color32[] bare, Color32[] drawn)
        {
            var (at, want) = Standout(m, i, bare);
            Assert.Less(Off(drawn[at], want), Off(bare[at], want) / 2, $"{m.Id} frame {i}: {want} drawn as {drawn[at]} over {bare[at]}");
        }

        [Test]
        public void EachMythHasItsOwnIdAndTrace()
        {
            Assert.AreEqual(Myths.All.Length, Myths.All.Select(m => m.Id).Distinct().Count());
            Assert.AreEqual(Myths.All.Length, Myths.All.Select(m => m.Trace).Distinct().Count());
            Assert.IsFalse(Myths.All.Any(m => m.Id == SiGigiBatu.Id || m.Id == RajaMuara.Id));
        }
    }
}
