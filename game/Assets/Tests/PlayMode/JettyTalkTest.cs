using System;
using System.Linq;
using NUnit.Framework;

namespace Shop.Tests
{
    /// <summary>Arlo has something to say on every night, at every moment, and all of it in Indonesian too.</summary>
    public sealed class JettyTalkTest
    {
        static readonly int[] Chapters = { 1, 2, 3, 4, 5, 6, 7, Game.PostGame };
        static readonly Phase[] Phases = (Phase[])Enum.GetValues(typeof(Phase));
        static readonly JettyMoment[] Moments = (JettyMoment[])Enum.GetValues(typeof(JettyMoment));

        [Test]
        public void EveryNightHasLinesForEveryMoment()
        {
            foreach (var chapter in Chapters)
            foreach (var moment in Moments)
            foreach (var phase in Phases)
                for (var n = 0; n <= 2; n++)
                    Assert.IsFalse(string.IsNullOrWhiteSpace(JettyTalk.Line(chapter, phase, moment, n)), $"{chapter} {phase} {moment} {n}");
        }

        [Test]
        public void TheNightsOwnLinesAreThere()
        {
            Assert.That(Enumerable.Range(0, 24).Select(n => JettyTalk.Line(4, Phase.Night, JettyMoment.LongWait, n)), Has.Member("Rain like this, the fish get hungry."));
            Assert.That(Enumerable.Range(0, 24).Select(n => JettyTalk.Line(5, Phase.Night, JettyMoment.Caught, n)), Has.Member("A moon this big, the deep ones like to rise."));
        }

        [Test]
        public void EveryLineHasIndonesian()
        {
            var language = Lang.Current;
            try
            {
                Lang.Current = 1;
                Lang.Missing.Clear();
                foreach (var chapter in Chapters)
                foreach (var moment in Moments)
                foreach (var phase in Phases)
                    for (var n = 0; n < 24; n++) Lang.T(JettyTalk.Line(chapter, phase, moment, n));
                CollectionAssert.IsEmpty(Lang.Missing);
            }
            finally { Lang.Current = language; }
        }
    }
}
