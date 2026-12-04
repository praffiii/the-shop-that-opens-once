using NUnit.Framework;

namespace Shop.Tests
{
    /// <summary>
    /// The post-game's clock: six minutes a phase, the light turning over a phase's last minute, the dial's hand creeping
    /// a step every minute and a half, a rest to a phase already gone waking tomorrow, and the days counting on from one
    /// visit to the next.
    /// </summary>
    public sealed class ClockTest
    {
        [Test]
        public void APhaseIsSixMinutes()
        {
            Assert.AreEqual(Phase.Morning, Clock.PhaseOf(0));
            Assert.AreEqual(Phase.Morning, Clock.PhaseOf(359.9f));
            Assert.AreEqual(Phase.Midday, Clock.PhaseOf(360));
            Assert.AreEqual(Phase.Night, Clock.PhaseOf(1439));
        }

        [Test]
        public void TheLightTurnsInThePhasesLastMinute()
        {
            Assert.AreEqual(0f, Clock.Turning(299));
            Assert.AreEqual(.5f, Clock.Turning(330), .01f);
            Assert.Greater(Clock.Turning(359.9f), .99f);
        }

        [Test]
        public void TheHandCreeps()
        {
            Assert.AreEqual(12, Clock.Step(0), "morning starts at the left");
            Assert.AreEqual(13, Clock.Step(90));
            Assert.AreEqual(0, Clock.Step(360), "midday at the top");
            Assert.AreEqual(11, Clock.Step(1350), "night starts at the right, three steps on");
        }

        [Test]
        public void RestingIsTodayOrTomorrow()
        {
            Assert.IsTrue(Clock.Tomorrow(Phase.Dusk, Phase.Morning));
            Assert.IsTrue(Clock.Tomorrow(Phase.Dusk, Phase.Dusk));
            Assert.IsFalse(Clock.Tomorrow(Phase.Dusk, Phase.Night));
        }

        [Test]
        public void TheDaysCountOnAcrossVisits()
        {
            var saved = Game.Raw;
            try
            {
                Game.NewGame();
                Game.StartChapter(Game.PostGame, Phase.Morning);
                Assert.AreEqual(9, Game.Day, "the first day after the story");
                Game.Save();
                Assert.IsTrue(Game.Load());
                Game.StartChapter(Game.PostGame, Phase.Morning);
                Assert.AreEqual(10, Game.Day, "back to Bellwood: the morning after");
                Game.StartChapter(3, Phase.Night);
                Assert.AreEqual(3, Game.Day, "in the story the day is the chapter");

                // what the build before the clock wrote at the Epilogue
                Game.Raw = "{\"chapter\":8,\"phase\":\"Morning\",\"checkpoint\":\"\",\"bag\":[],\"notes\":[],\"keptNotes\":[],\"flags\":[],\"kept\":[]}";
                Assert.IsTrue(Game.Load());
                Game.StartChapter(Game.PostGame, Phase.Morning);
                Assert.AreEqual(9, Game.Day);
            }
            finally
            {
                Game.Raw = saved;
                Game.NewGame();
            }
        }
    }
}
